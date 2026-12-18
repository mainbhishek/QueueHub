using QueueHub.Application.Common.Exceptions;
using QueueHub.Application.Common.Interfaces;
using QueueHub.Domain.Entities;

namespace QueueHub.Application.Queues;

public interface IQueueService
{
    Task<IReadOnlyList<VenueDto>> ListVenuesAsync(CancellationToken ct = default);
    Task<VenueDto> GetVenueAsync(string slug, CancellationToken ct = default);
    Task<TokenDto> IssueAsync(IssueTokenRequest request, CancellationToken ct = default);
    Task<TokenDto> GetTokenAsync(Guid id, CancellationToken ct = default);
    Task<TokenLookupResult> LookupAsync(TokenLookupRequest request, CancellationToken ct = default);
    Task<DisplayBoardDto> GetBoardAsync(Guid counterId, CancellationToken ct = default);
    Task<TokenDto?> CallNextAsync(Guid counterId, Guid staffVenueId, CancellationToken ct = default);
    Task<TokenDto> CompleteAsync(Guid tokenId, Guid staffVenueId, CancellationToken ct = default);
    Task<TokenDto> SkipAsync(Guid tokenId, Guid staffVenueId, CancellationToken ct = default);
    Task<TokenDto> RecallAsync(Guid tokenId, Guid staffVenueId, CancellationToken ct = default);
    Task<TokenDto> CancelAsync(Guid tokenId, CancellationToken ct = default);
    Task<IReadOnlyList<TokenDto>> ListActiveAsync(Guid counterId, Guid staffVenueId, CancellationToken ct = default);
    Task<IReadOnlyList<NotificationLogDto>> ListNotificationsAsync(Guid venueId, CancellationToken ct = default);
    Task<IReadOnlyList<NotificationLogDto>> ListTokenNotificationsAsync(Guid tokenId, CancellationToken ct = default);
    NotificationStatusDto GetNotificationStatus();
}

public sealed class QueueService : IQueueService
{
    private readonly IVenueRepository _venues;
    private readonly ICounterRepository _counters;
    private readonly ITokenRepository _tokens;
    private readonly INotificationLogRepository _logs;
    private readonly INotificationSender _sender;
    private readonly INotificationStatus _notifyStatus;
    private readonly IQueueRealtime _realtime;

    public QueueService(
        IVenueRepository venues,
        ICounterRepository counters,
        ITokenRepository tokens,
        INotificationLogRepository logs,
        INotificationSender sender,
        INotificationStatus notifyStatus,
        IQueueRealtime realtime)
    {
        _venues = venues;
        _counters = counters;
        _tokens = tokens;
        _logs = logs;
        _sender = sender;
        _notifyStatus = notifyStatus;
        _realtime = realtime;
    }

    public async Task<IReadOnlyList<VenueDto>> ListVenuesAsync(CancellationToken ct = default)
    {
        var venues = await _venues.ListActiveAsync(ct);
        var result = new List<VenueDto>();
        foreach (var v in venues) result.Add(await MapVenueAsync(v, ct));
        return result;
    }

    public async Task<VenueDto> GetVenueAsync(string slug, CancellationToken ct = default)
    {
        var venue = await _venues.GetBySlugAsync(slug.Trim(), ct) ?? throw new NotFoundException("Venue not found.");
        return await MapVenueAsync(venue, ct);
    }

    public async Task<TokenDto> IssueAsync(IssueTokenRequest request, CancellationToken ct = default)
    {
        var counter = await _counters.GetByIdAsync(request.CounterId, ct)
            ?? throw new NotFoundException("Counter not found.");
        if (!counter.IsOpen) throw new ValidationAppException("This counter is closed.");
        if (request.NotifyChannel is not (NotifyChannels.WhatsApp or NotifyChannels.Sms))
            throw new ValidationAppException("Notify channel must be WhatsApp or SMS.");

        var seq = counter.NextNumber++;
        var token = new QueueToken
        {
            Id = Guid.NewGuid(),
            CounterId = counter.Id,
            Sequence = seq,
            TokenNumber = $"{counter.Prefix}-{seq:000}",
            CustomerName = request.CustomerName.Trim(),
            Phone = NormalizePhone(request.Phone),
            NotifyChannel = request.NotifyChannel,
            Status = TokenStatuses.Waiting,
            IssuedAtUtc = DateTime.UtcNow
        };
        await _tokens.AddAsync(token, ct);
        await _counters.SaveChangesAsync(ct);

        var dto = await MapTokenAsync(token, ct, includePrivate: false);
        await NotifyAsync(token, BuildIssuedMessage(dto), ct);
        if (dto.PeopleAhead <= 1)
            await NotifyAsync(token, $"{token.TokenNumber}: you are almost next at {dto.CounterName}. Please stay nearby.", ct);
        await _realtime.BroadcastCounterAsync(counter.Id, ct);
        await _realtime.NotifyTokenAsync(token.Id, dto, ct);
        return dto;
    }

    public async Task<TokenDto> GetTokenAsync(Guid id, CancellationToken ct = default)
    {
        var token = await _tokens.GetByIdAsync(id, ct) ?? throw new NotFoundException("Token not found.");
        return await MapTokenAsync(token, ct, includePrivate: false);
    }

    public async Task<TokenLookupResult> LookupAsync(TokenLookupRequest request, CancellationToken ct = default)
    {
        var number = request.TokenNumber.Trim().ToUpperInvariant();
        var phone = NormalizePhone(request.Phone);
        var token = await _tokens.FindByNumberAndPhoneAsync(number, phone, ct)
            ?? throw new NotFoundException("No token matches that number and mobile.");
        return new TokenLookupResult { Id = token.Id, TokenNumber = token.TokenNumber, Status = token.Status };
    }

    public async Task<DisplayBoardDto> GetBoardAsync(Guid counterId, CancellationToken ct = default)
    {
        var counter = await _counters.GetByIdAsync(counterId, ct) ?? throw new NotFoundException("Counter not found.");
        var venue = await _venues.GetByIdAsync(counter.VenueId, ct);
        var active = await _tokens.ListActiveByCounterAsync(counterId, ct);
        var serving = active.FirstOrDefault(x => x.Status == TokenStatuses.Serving);
        var waiting = active.Where(x => x.Status == TokenStatuses.Waiting).OrderBy(x => x.Sequence).ToList();
        return new DisplayBoardDto
        {
            CounterId = counter.Id,
            VenueId = counter.VenueId,
            VenueName = venue?.Name ?? string.Empty,
            VenueSlug = venue?.Slug ?? string.Empty,
            CounterName = counter.Name,
            NowServing = serving?.TokenNumber,
            WaitingCount = waiting.Count,
            NextTokens = waiting.Take(5).Select(x => x.TokenNumber).ToList(),
            Waiting = Array.Empty<TokenDto>()
        };
    }

    public async Task<TokenDto?> CallNextAsync(Guid counterId, Guid staffVenueId, CancellationToken ct = default)
    {
        var counter = await RequireStaffCounter(counterId, staffVenueId, ct);
        var current = await _tokens.GetServingAsync(counterId, ct);
        if (current is not null)
        {
            current.Status = TokenStatuses.Completed;
            current.CompletedAtUtc = DateTime.UtcNow;
        }

        var next = await _tokens.GetNextWaitingAsync(counterId, ct);
        if (next is null)
        {
            await _tokens.SaveChangesAsync(ct);
            await _realtime.BroadcastCounterAsync(counterId, ct);
            return null;
        }

        next.Status = TokenStatuses.Serving;
        next.CalledAtUtc = DateTime.UtcNow;
        await _tokens.SaveChangesAsync(ct);

        var dto = await MapTokenAsync(next, ct, includePrivate: true);
        await NotifyAsync(next, $"{next.TokenNumber}: your turn now. Please proceed to {counter.Name}.", ct);
        await NotifyUpcomingAsync(counterId, ct);
        await _realtime.BroadcastCounterAsync(counterId, ct);
        await _realtime.NotifyTokenAsync(next.Id, await MapTokenAsync(next, ct, includePrivate: false), ct);
        if (current is not null)
            await _realtime.NotifyTokenAsync(current.Id, await MapTokenAsync(current, ct, includePrivate: false), ct);
        return dto;
    }

    public async Task<TokenDto> CompleteAsync(Guid tokenId, Guid staffVenueId, CancellationToken ct = default)
    {
        var token = await RequireStaffToken(tokenId, staffVenueId, ct);
        if (token.Status != TokenStatuses.Serving)
            throw new ConflictException("Only the serving token can be completed.");
        token.Status = TokenStatuses.Completed;
        token.CompletedAtUtc = DateTime.UtcNow;
        await _tokens.SaveChangesAsync(ct);
        await _realtime.BroadcastCounterAsync(token.CounterId, ct);
        var dto = await MapTokenAsync(token, ct, includePrivate: true);
        await _realtime.NotifyTokenAsync(token.Id, await MapTokenAsync(token, ct, includePrivate: false), ct);
        return dto;
    }

    public async Task<TokenDto> SkipAsync(Guid tokenId, Guid staffVenueId, CancellationToken ct = default)
    {
        var token = await RequireStaffToken(tokenId, staffVenueId, ct);
        if (token.Status is not (TokenStatuses.Waiting or TokenStatuses.Serving))
            throw new ConflictException("Only waiting or serving tokens can be skipped.");
        token.Status = TokenStatuses.Skipped;
        token.CompletedAtUtc = DateTime.UtcNow;
        await _tokens.SaveChangesAsync(ct);
        await NotifyAsync(token, $"{token.TokenNumber}: you were skipped. Please check with staff.", ct);
        await _realtime.BroadcastCounterAsync(token.CounterId, ct);
        var dto = await MapTokenAsync(token, ct, includePrivate: true);
        await _realtime.NotifyTokenAsync(token.Id, await MapTokenAsync(token, ct, includePrivate: false), ct);
        return dto;
    }

    public async Task<TokenDto> RecallAsync(Guid tokenId, Guid staffVenueId, CancellationToken ct = default)
    {
        var token = await RequireStaffToken(tokenId, staffVenueId, ct);
        if (token.Status != TokenStatuses.Serving)
            throw new ConflictException("Only the serving token can be recalled.");
        var counter = await _counters.GetByIdAsync(token.CounterId, ct);
        await NotifyAsync(token, $"{token.TokenNumber}: reminder — please proceed to {counter?.Name}.", ct);
        await _realtime.BroadcastCounterAsync(token.CounterId, ct);
        await _realtime.NotifyTokenAsync(token.Id, await MapTokenAsync(token, ct, includePrivate: false), ct);
        return await MapTokenAsync(token, ct, includePrivate: true);
    }

    public async Task<TokenDto> CancelAsync(Guid tokenId, CancellationToken ct = default)
    {
        var token = await _tokens.GetByIdAsync(tokenId, ct) ?? throw new NotFoundException("Token not found.");
        if (token.Status != TokenStatuses.Waiting)
            throw new ConflictException("Only waiting tokens can be cancelled.");
        token.Status = TokenStatuses.Cancelled;
        token.CompletedAtUtc = DateTime.UtcNow;
        await _tokens.SaveChangesAsync(ct);
        await _realtime.BroadcastCounterAsync(token.CounterId, ct);
        var dto = await MapTokenAsync(token, ct, includePrivate: false);
        await _realtime.NotifyTokenAsync(token.Id, dto, ct);
        return dto;
    }

    public async Task<IReadOnlyList<TokenDto>> ListActiveAsync(Guid counterId, Guid staffVenueId, CancellationToken ct = default)
    {
        await RequireStaffCounter(counterId, staffVenueId, ct);
        var list = await _tokens.ListActiveByCounterAsync(counterId, ct);
        var mapped = new List<TokenDto>();
        foreach (var t in list) mapped.Add(await MapTokenAsync(t, ct, includePrivate: true));
        return mapped;
    }

    public async Task<IReadOnlyList<NotificationLogDto>> ListNotificationsAsync(Guid venueId, CancellationToken ct = default)
        => (await _logs.ListRecentAsync(venueId, 40, ct)).Select(x => new NotificationLogDto
        {
            Id = x.Id,
            Channel = x.Channel,
            Phone = x.Phone,
            Body = x.Body,
            Status = x.Status,
            Provider = x.Provider,
            SentAtUtc = x.SentAtUtc
        }).ToList();

    public async Task<IReadOnlyList<NotificationLogDto>> ListTokenNotificationsAsync(Guid tokenId, CancellationToken ct = default)
    {
        _ = await _tokens.GetByIdAsync(tokenId, ct) ?? throw new NotFoundException("Token not found.");
        return (await _logs.ListByTokenAsync(tokenId, ct)).Select(x => new NotificationLogDto
        {
            Id = x.Id,
            Channel = x.Channel,
            Phone = MaskPhone(x.Phone),
            Body = x.Body,
            Status = x.Status,
            Provider = x.Provider,
            SentAtUtc = x.SentAtUtc
        }).ToList();
    }

    public NotificationStatusDto GetNotificationStatus()
    {
        var status = _notifyStatus.GetStatus();
        return new NotificationStatusDto
        {
            LiveDeliveryEnabled = status.LiveDeliveryEnabled,
            WhatsAppReady = status.WhatsAppReady,
            SmsReady = status.SmsReady,
            Mode = status.Mode,
            Detail = status.Detail
        };
    }

    private async Task NotifyUpcomingAsync(Guid counterId, CancellationToken ct)
    {
        var waiting = (await _tokens.ListActiveByCounterAsync(counterId, ct))
            .Where(x => x.Status == TokenStatuses.Waiting)
            .OrderBy(x => x.Sequence)
            .Take(1)
            .ToList();
        foreach (var t in waiting)
            await NotifyAsync(t, $"{t.TokenNumber}: you are next. Please be ready.", ct);
    }

    private async Task NotifyAsync(QueueToken token, string body, CancellationToken ct)
    {
        var status = "Sent";
        var provider = "DemoOutbox";
        try
        {
            var result = await _sender.SendAsync(token.NotifyChannel, token.Phone, body, ct);
            status = result.Status;
            provider = result.Provider;
        }
        catch
        {
            status = "Failed";
        }

        await _logs.AddAsync(new NotificationLog
        {
            Id = Guid.NewGuid(),
            TokenId = token.Id,
            Channel = token.NotifyChannel,
            Phone = token.Phone,
            Body = body,
            Status = status,
            Provider = provider,
            SentAtUtc = DateTime.UtcNow
        }, ct);
        await _logs.SaveChangesAsync(ct);
    }

    private async Task<Counter> RequireStaffCounter(Guid counterId, Guid staffVenueId, CancellationToken ct)
    {
        var counter = await _counters.GetByIdAsync(counterId, ct) ?? throw new NotFoundException("Counter not found.");
        if (counter.VenueId != staffVenueId)
            throw new ForbiddenAppException("This counter belongs to another venue.");
        return counter;
    }

    private async Task<QueueToken> RequireStaffToken(Guid tokenId, Guid staffVenueId, CancellationToken ct)
    {
        var token = await _tokens.GetByIdAsync(tokenId, ct) ?? throw new NotFoundException("Token not found.");
        var counter = await _counters.GetByIdAsync(token.CounterId, ct) ?? throw new NotFoundException("Counter not found.");
        if (counter.VenueId != staffVenueId)
            throw new ForbiddenAppException("This token belongs to another venue.");
        token.Counter = counter;
        return token;
    }

    private async Task<VenueDto> MapVenueAsync(Venue v, CancellationToken ct)
    {
        var counters = await _counters.ListByVenueAsync(v.Id, ct);
        var mapped = new List<CounterDto>();
        foreach (var c in counters)
        {
            var active = await _tokens.ListActiveByCounterAsync(c.Id, ct);
            var waitingCount = active.Count(x => x.Status == TokenStatuses.Waiting);
            var servingNow = active.Any(x => x.Status == TokenStatuses.Serving);
            mapped.Add(new CounterDto
            {
                Id = c.Id,
                VenueId = c.VenueId,
                Name = c.Name,
                Prefix = c.Prefix,
                IsOpen = c.IsOpen,
                WaitingCount = waitingCount,
                NowServing = active.FirstOrDefault(x => x.Status == TokenStatuses.Serving)?.TokenNumber,
                EstimatedWaitMinutes = waitingCount == 0 && !servingNow ? 0 : Math.Max(1, waitingCount) * 4
            });
        }
        return new VenueDto
        {
            Id = v.Id,
            Name = v.Name,
            Slug = v.Slug,
            Type = v.Type,
            City = v.City,
            Counters = mapped
        };
    }

    private async Task<TokenDto> MapTokenAsync(QueueToken t, CancellationToken ct, bool includePrivate)
    {
        var counter = t.Counter ?? await _counters.GetByIdAsync(t.CounterId, ct);
        var venue = counter is null ? null : await _venues.GetByIdAsync(counter.VenueId, ct);
        var serving = await _tokens.GetServingAsync(t.CounterId, ct);
        var ahead = t.Status == TokenStatuses.Waiting
            ? await _tokens.CountWaitingAheadAsync(t.CounterId, t.Sequence, ct)
            : 0;
        return new TokenDto
        {
            Id = t.Id,
            CounterId = t.CounterId,
            VenueId = counter?.VenueId ?? Guid.Empty,
            VenueName = venue?.Name ?? string.Empty,
            VenueSlug = venue?.Slug ?? string.Empty,
            CounterName = counter?.Name ?? string.Empty,
            TokenNumber = t.TokenNumber,
            CustomerName = t.CustomerName,
            Phone = includePrivate ? t.Phone : MaskPhone(t.Phone),
            NotifyChannel = t.NotifyChannel,
            Status = t.Status,
            PeopleAhead = ahead,
            Position = t.Status == TokenStatuses.Waiting ? ahead + 1 : 0,
            EstimatedWaitMinutes = t.Status != TokenStatuses.Waiting ? 0 : ahead == 0 ? 1 : ahead * 4,
            NowServing = serving?.TokenNumber,
            IssuedAtUtc = t.IssuedAtUtc,
            CalledAtUtc = t.CalledAtUtc
        };
    }

    private static string BuildIssuedMessage(TokenDto dto)
        => $"{dto.TokenNumber}: token issued at {dto.VenueName} / {dto.CounterName}. People ahead: {dto.PeopleAhead}.";

    private static string NormalizePhone(string phone)
    {
        var digits = new string(phone.Where(char.IsDigit).ToArray());
        if (digits.Length < 10) throw new ValidationAppException("Enter a valid mobile number.");
        return digits;
    }

    private static string MaskPhone(string phone)
    {
        if (string.IsNullOrWhiteSpace(phone) || phone.Length < 4) return "****";
        return new string('*', Math.Max(0, phone.Length - 4)) + phone[^4..];
    }
}
