using QueueHub.Application.Common.Exceptions;
using QueueHub.Application.Common.Interfaces;
using QueueHub.Domain.Entities;
using System.Text.RegularExpressions;

namespace QueueHub.Application.Queues;

public interface IQueueService
{
    Task<IReadOnlyList<VenueDto>> ListVenuesAsync(CancellationToken ct = default);
    Task<VenueDto> GetVenueAsync(string slug, CancellationToken ct = default);
    Task<TokenDto> IssueAsync(IssueTokenRequest request, CancellationToken ct = default, bool staffWalkIn = false, bool autoSeat = true, bool onSite = false);
    Task<TokenDto> ReserveAsync(ReserveRequest request, CancellationToken ct = default, bool staffBooking = false, Guid? staffVenueId = null);
    Task<TokenDto> CheckInAsync(Guid tokenId, Guid? staffVenueId, CancellationToken ct = default);
    Task<TokenDto> KioskCheckInAsync(KioskCheckInRequest request, CancellationToken ct = default);
    Task<TokenDto> MarkNoShowAsync(Guid tokenId, Guid staffVenueId, CancellationToken ct = default);
    Task<TokenDto> UpdateNotesAsync(Guid tokenId, NotesRequest request, Guid staffVenueId, CancellationToken ct = default);
    Task<IReadOnlyList<GuestMessageDto>> ListMessagesAsync(Guid tokenId, Guid? staffVenueId, CancellationToken ct = default);
    Task<GuestMessageDto> SendGuestMessageAsync(Guid tokenId, string body, CancellationToken ct = default);
    Task<GuestMessageDto> SendHostMessageAsync(Guid tokenId, string body, Guid staffVenueId, CancellationToken ct = default);
    Task<GuestMessageDto?> ReceiveInboundAsync(string phone, string body, CancellationToken ct = default);
    Task<QueueReportDto> GetReportAsync(Guid counterId, Guid staffVenueId, CancellationToken ct = default);
    Task<GuestHistoryDto> GetGuestHistoryAsync(string phone, Guid staffVenueId, CancellationToken ct = default);
    Task<VenueDto> CreateVenueAsync(CreateVenueRequest request, CancellationToken ct = default);
    Task<CounterDto> CreateCounterAsync(Guid venueId, CreateCounterRequest request, CancellationToken ct = default);
    Task<AuthResponse> CreateStaffAsync(Guid venueId, CreateStaffRequest request, CancellationToken ct = default);
    Task<TokenDto> WalkInAsync(Guid counterId, WalkInRequest request, Guid staffVenueId, CancellationToken ct = default);
    Task<WaitQuoteDto> QuoteWaitAsync(Guid counterId, int partySize, CancellationToken ct = default);
    Task<TokenDto> GetTokenAsync(Guid id, CancellationToken ct = default);
    Task<TokenLookupResult> LookupAsync(TokenLookupRequest request, CancellationToken ct = default);
    Task<DisplayBoardDto> GetBoardAsync(Guid counterId, CancellationToken ct = default);
    Task<TokenDto?> CallNextAsync(Guid counterId, Guid staffVenueId, CancellationToken ct = default);
    Task<IReadOnlyList<DiningTableDto>> ListTablesAsync(Guid counterId, Guid staffVenueId, CancellationToken ct = default);
    Task<TokenDto> SeatAsync(Guid tokenId, Guid? tableId, Guid staffVenueId, CancellationToken ct = default);
    Task<TokenDto> UpdatePartySizeAsync(Guid tokenId, int partySize, Guid staffVenueId, CancellationToken ct = default);
    Task<CounterDto> SetOnlineJoinAsync(Guid counterId, bool open, Guid staffVenueId, CancellationToken ct = default);
    Task<DiningTableDto> AddTableAsync(Guid counterId, SaveTableRequest request, Guid staffVenueId, CancellationToken ct = default);
    Task<DiningTableDto> UpdateTableAsync(Guid tableId, SaveTableRequest request, Guid staffVenueId, CancellationToken ct = default);
    Task<DiningTableDto> SetTableCleaningAsync(Guid tableId, bool cleaning, Guid staffVenueId, CancellationToken ct = default);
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
    private readonly ITableRepository _tables;
    private readonly ITokenRepository _tokens;
    private readonly INotificationLogRepository _logs;
    private readonly IGuestMessageRepository _messages;
    private readonly IStaffRepository _staff;
    private readonly IPasswordHasher _hasher;
    private readonly INotificationSender _sender;
    private readonly INotificationStatus _notifyStatus;
    private readonly IQueueRealtime _realtime;
    private readonly IPublicSiteLinks _links;

    public QueueService(
        IVenueRepository venues,
        ICounterRepository counters,
        ITableRepository tables,
        ITokenRepository tokens,
        INotificationLogRepository logs,
        IGuestMessageRepository messages,
        IStaffRepository staff,
        IPasswordHasher hasher,
        INotificationSender sender,
        INotificationStatus notifyStatus,
        IQueueRealtime realtime,
        IPublicSiteLinks links)
    {
        _venues = venues;
        _counters = counters;
        _tables = tables;
        _tokens = tokens;
        _logs = logs;
        _messages = messages;
        _staff = staff;
        _hasher = hasher;
        _sender = sender;
        _notifyStatus = notifyStatus;
        _realtime = realtime;
        _links = links;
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

    public async Task<TokenDto> IssueAsync(IssueTokenRequest request, CancellationToken ct = default, bool staffWalkIn = false, bool autoSeat = true, bool onSite = false)
    {
        var counter = await _counters.GetByIdAsync(request.CounterId, ct)
            ?? throw new NotFoundException("Counter not found.");
        if (!counter.IsOpen) throw new ValidationAppException("This counter is closed.");
        if (!staffWalkIn && !onSite && !counter.OnlineJoinOpen)
            throw new ValidationAppException("Online joining is paused. Please see the host.");
        if (request.NotifyChannel is not (NotifyChannels.WhatsApp or NotifyChannels.Sms))
            throw new ValidationAppException("Notify channel must be WhatsApp or SMS.");

        var partySize = counter.UsesTables ? request.PartySize : 1;
        if (counter.UsesTables)
        {
            if (partySize is < 1 or > 12)
                throw new ValidationAppException("Enter how many people are in the party.");
            var tables = await _tables.ListByCounterAsync(counter.Id, ct);
            var largest = tables.Where(x => x.IsOpen).Select(x => x.Capacity).DefaultIfEmpty(0).Max();
            if (largest == 0)
                throw new ValidationAppException("No tables are open at this counter.");
            if (partySize > largest)
                throw new ValidationAppException($"The largest table seats {largest}. Please ask the host for help.");
        }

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
            PartySize = partySize,
            Notes = CleanText(request.Notes, 200),
            Preferences = CleanText(request.Preferences, 120),
            Source = staffWalkIn ? TokenSources.WalkIn : request.FromKiosk || onSite ? TokenSources.Kiosk : TokenSources.Online,
            CheckedInAtUtc = DateTime.UtcNow,
            IssuedAtUtc = DateTime.UtcNow
        };
        await _tokens.AddAsync(token, ct);
        await _counters.SaveChangesAsync(ct);

        var dto = await MapTokenAsync(token, ct, includePrivate: false);
        await NotifyAsync(token, BuildIssuedMessage(dto), ct);
        if (counter.UsesTables)
        {
            if (autoSeat)
                await SeatOpenTablesAsync(counter, ct);
            var latest = await MapTokenAsync(token, ct, includePrivate: staffWalkIn);
            if (latest.Status == TokenStatuses.Waiting)
            {
                if (latest.PeopleAhead <= 1)
                    await NotifyAsync(token, $"{token.TokenNumber}: you are almost next at {dto.CounterName}. Please stay nearby.", ct);
                await _realtime.BroadcastCounterAsync(counter.Id, ct);
                await _realtime.NotifyTokenAsync(token.Id, latest, ct);
            }
            return staffWalkIn ? await MapTokenAsync(token, ct, includePrivate: true) : latest;
        }
        if (dto.PeopleAhead <= 1)
            await NotifyAsync(token, $"{token.TokenNumber}: you are almost next at {dto.CounterName}. Please stay nearby.", ct);
        await _realtime.BroadcastCounterAsync(counter.Id, ct);
        await _realtime.NotifyTokenAsync(token.Id, dto, ct);
        return staffWalkIn ? await MapTokenAsync(token, ct, includePrivate: true) : dto;
    }

    public async Task<TokenDto> WalkInAsync(Guid counterId, WalkInRequest request, Guid staffVenueId, CancellationToken ct = default)
    {
        await RequireStaffCounter(counterId, staffVenueId, ct);
        return await IssueAsync(new IssueTokenRequest
        {
            CounterId = counterId,
            CustomerName = request.CustomerName,
            Phone = request.Phone,
            NotifyChannel = request.NotifyChannel,
            PartySize = request.PartySize,
            Notes = request.Notes,
            Preferences = request.Preferences
        }, ct, staffWalkIn: true, autoSeat: false);
    }

    public async Task<WaitQuoteDto> QuoteWaitAsync(Guid counterId, int partySize, CancellationToken ct = default)
    {
        var counter = await _counters.GetByIdAsync(counterId, ct) ?? throw new NotFoundException("Counter not found.");
        var size = counter.UsesTables ? Math.Clamp(partySize, 1, 12) : 1;
        var tables = counter.UsesTables ? await _tables.ListByCounterAsync(counter.Id, ct) : Array.Empty<DiningTable>();
        return new WaitQuoteDto
        {
            CounterId = counter.Id,
            PartySize = size,
            EstimatedWaitMinutes = await QuoteMinutesAsync(counter, size, null, ct),
            FreeTables = tables.Count(CanSeat),
            HistoricalWaitMinutes = await HistoricalWaitMinutesAsync(counter.Id, ct)
        };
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
        var serving = active.Where(x => x.Status == TokenStatuses.Serving).OrderByDescending(x => x.CalledAtUtc).ToList();
        var waiting = active.Where(x => x.Status == TokenStatuses.Waiting).OrderBy(x => x.Sequence).ToList();
        var tables = counter.UsesTables ? await _tables.ListByCounterAsync(counterId, ct) : Array.Empty<DiningTable>();
        var seated = new List<string>();
        foreach (var table in tables.Where(x => x.CurrentTokenId is not null).OrderBy(x => x.Name))
        {
            var token = serving.FirstOrDefault(x => x.Id == table.CurrentTokenId);
            if (token is not null) seated.Add($"{table.Name} · {token.TokenNumber} · party {token.PartySize} · seats {table.Capacity}");
        }
        return new DisplayBoardDto
        {
            CounterId = counter.Id,
            VenueId = counter.VenueId,
            VenueName = venue?.Name ?? string.Empty,
            VenueSlug = venue?.Slug ?? string.Empty,
            CounterName = counter.Name,
            NowServing = counter.UsesTables
                ? (seated.Count == 0 ? null : string.Join(", ", seated.Take(2)))
                : serving.FirstOrDefault()?.TokenNumber,
            WaitingCount = waiting.Count,
            UsesTables = counter.UsesTables,
            FreeTables = tables.Count(CanSeat),
            EstimatedWaitMinutes = await QuoteMinutesAsync(counter, counter.UsesTables ? 2 : 1, null, ct),
            OnlineJoinOpen = counter.OnlineJoinOpen,
            SeatedTables = seated,
            NextTokens = waiting.Take(5).Select(x => counter.UsesTables ? $"{x.TokenNumber} · {x.PartySize}" : x.TokenNumber).ToList(),
            Waiting = Array.Empty<TokenDto>()
        };
    }

    public async Task<TokenDto?> CallNextAsync(Guid counterId, Guid staffVenueId, CancellationToken ct = default)
    {
        var counter = await RequireStaffCounter(counterId, staffVenueId, ct);
        if (counter.UsesTables)
            return await SeatNextFittingPartyAsync(counter, ct);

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

    public async Task<IReadOnlyList<DiningTableDto>> ListTablesAsync(Guid counterId, Guid staffVenueId, CancellationToken ct = default)
    {
        await RequireStaffCounter(counterId, staffVenueId, ct);
        var tables = await _tables.ListByCounterAsync(counterId, ct);
        var active = await _tokens.ListActiveByCounterAsync(counterId, ct);
        return tables.Select(table =>
        {
            var token = table.CurrentTokenId is Guid tokenId ? active.FirstOrDefault(x => x.Id == tokenId) : null;
            return new DiningTableDto
            {
                Id = table.Id,
                CounterId = table.CounterId,
                Name = table.Name,
                Capacity = table.Capacity,
                IsOpen = table.IsOpen,
                IsCleaning = table.IsCleaning,
                CurrentTokenId = table.CurrentTokenId,
                TokenNumber = token?.TokenNumber,
                CustomerName = token?.CustomerName,
                PartySize = token?.PartySize ?? 0,
                Status = TableStatus(table)
            };
        }).ToList();
    }

    public async Task<TokenDto> SeatAsync(Guid tokenId, Guid? tableId, Guid staffVenueId, CancellationToken ct = default)
    {
        var token = await RequireStaffToken(tokenId, staffVenueId, ct);
        if (token.Status != TokenStatuses.Waiting)
            throw new ConflictException("Only a waiting party can be seated.");
        var counter = token.Counter ?? await _counters.GetByIdAsync(token.CounterId, ct)
            ?? throw new NotFoundException("Counter not found.");
        if (!counter.UsesTables)
            throw new ConflictException("This counter does not use tables.");

        var table = tableId is Guid id
            ? await RequireFreeTableAsync(id, counter.Id, token.PartySize, ct)
            : await FindBestTableAsync(counter.Id, token.PartySize, ct)
                ?? throw new ConflictException($"No free table seats a party of {token.PartySize}.");

        await SeatPartyAsync(counter, token, table, ct);
        return await MapTokenAsync(token, ct, includePrivate: true);
    }

    public async Task<TokenDto> UpdatePartySizeAsync(Guid tokenId, int partySize, Guid staffVenueId, CancellationToken ct = default)
    {
        var token = await RequireStaffToken(tokenId, staffVenueId, ct);
        var counter = token.Counter ?? await RequireCounterAsync(token.CounterId, ct);
        if (!counter.UsesTables)
            throw new ConflictException("Party size applies to dining tables.");
        if (token.Status is not (TokenStatuses.Waiting or TokenStatuses.Serving or TokenStatuses.Reserved))
            throw new ConflictException("Only a reserved, waiting, or seated party can change size.");
        if (partySize is < 1 or > 12)
            throw new ValidationAppException("Enter how many people are in the party.");

        var tables = await _tables.ListByCounterAsync(counter.Id, ct);
        var largest = tables.Where(x => x.IsOpen).Select(x => x.Capacity).DefaultIfEmpty(0).Max();
        if (partySize > largest)
            throw new ValidationAppException($"The largest table seats {largest}.");

        if (token.Status == TokenStatuses.Serving && token.TableId is Guid tableId)
        {
            var current = await _tables.GetByIdAsync(tableId, ct);
            if (current is not null && current.Capacity < partySize)
                throw new ConflictException($"Table {current.Name} seats {current.Capacity}. Move the party before increasing the size.");
        }

        token.PartySize = partySize;
        await _tokens.SaveChangesAsync(ct);
        if (token.Status == TokenStatuses.Waiting)
            await SeatOpenTablesAsync(counter, ct);
        await _realtime.BroadcastCounterAsync(counter.Id, ct);
        var dto = await MapTokenAsync(token, ct, includePrivate: true);
        await _realtime.NotifyTokenAsync(token.Id, await MapTokenAsync(token, ct, includePrivate: false), ct);
        return dto;
    }

    public async Task<CounterDto> SetOnlineJoinAsync(Guid counterId, bool open, Guid staffVenueId, CancellationToken ct = default)
    {
        var counter = await RequireStaffCounter(counterId, staffVenueId, ct);
        counter.OnlineJoinOpen = open;
        await _counters.SaveChangesAsync(ct);
        await _realtime.BroadcastCounterAsync(counter.Id, ct);
        var venue = await _venues.GetByIdAsync(counter.VenueId, ct) ?? throw new NotFoundException("Venue not found.");
        var mapped = await MapVenueAsync(venue, ct);
        return mapped.Counters.First(x => x.Id == counter.Id);
    }

    public async Task<DiningTableDto> AddTableAsync(Guid counterId, SaveTableRequest request, Guid staffVenueId, CancellationToken ct = default)
    {
        var counter = await RequireStaffCounter(counterId, staffVenueId, ct);
        if (!counter.UsesTables)
            throw new ConflictException("This counter does not use tables.");
        var name = request.Name.Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(name))
            throw new ValidationAppException("Enter a table name.");
        if (request.Capacity is < 1 or > 20)
            throw new ValidationAppException("Table seats must be between 1 and 20.");
        var existing = await _tables.ListByCounterAsync(counter.Id, ct);
        if (existing.Any(x => x.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
            throw new ConflictException($"Table {name} already exists.");

        var table = new DiningTable
        {
            Id = Guid.NewGuid(),
            VenueId = counter.VenueId,
            CounterId = counter.Id,
            Name = name,
            Capacity = request.Capacity,
            IsOpen = request.IsOpen
        };
        await _tables.AddAsync(table, ct);
        await _tables.SaveChangesAsync(ct);
        if (table.IsOpen)
            await SeatOpenTablesAsync(counter, ct);
        await _realtime.BroadcastCounterAsync(counter.Id, ct);
        return MapTable(table, null);
    }

    public async Task<DiningTableDto> UpdateTableAsync(Guid tableId, SaveTableRequest request, Guid staffVenueId, CancellationToken ct = default)
    {
        var table = await RequireStaffTable(tableId, staffVenueId, ct);
        if (request.Capacity is < 1 or > 20)
            throw new ValidationAppException("Table seats must be between 1 and 20.");
        if (table.CurrentTokenId is Guid tokenId)
        {
            var seated = await _tokens.GetByIdAsync(tokenId, ct);
            if (seated is not null && request.Capacity < seated.PartySize)
                throw new ConflictException($"This table is seating a party of {seated.PartySize}.");
            if (!request.IsOpen)
                throw new ConflictException("Free the table before closing it.");
        }

        var name = string.IsNullOrWhiteSpace(request.Name) ? table.Name : request.Name.Trim().ToUpperInvariant();
        var siblings = await _tables.ListByCounterAsync(table.CounterId, ct);
        if (siblings.Any(x => x.Id != table.Id && x.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
            throw new ConflictException($"Table {name} already exists.");

        table.Name = name;
        table.Capacity = request.Capacity;
        table.IsOpen = request.IsOpen;
        if (!table.IsOpen) table.IsCleaning = false;
        await _tables.SaveChangesAsync(ct);
        if (CanSeat(table))
            await SeatOpenTablesAsync(await RequireCounterAsync(table.CounterId, ct), ct);
        await _realtime.BroadcastCounterAsync(table.CounterId, ct);
        var token = table.CurrentTokenId is Guid id ? await _tokens.GetByIdAsync(id, ct) : null;
        return MapTable(table, token);
    }

    public async Task<DiningTableDto> SetTableCleaningAsync(Guid tableId, bool cleaning, Guid staffVenueId, CancellationToken ct = default)
    {
        var table = await RequireStaffTable(tableId, staffVenueId, ct);
        if (!table.IsOpen)
            throw new ConflictException("Open the table before changing cleaning.");
        if (table.CurrentTokenId is not null)
            throw new ConflictException("Guests are still seated at this table.");
        table.IsCleaning = cleaning;
        await _tables.SaveChangesAsync(ct);
        if (!cleaning)
            await SeatOpenTablesAsync(await RequireCounterAsync(table.CounterId, ct), ct);
        await _realtime.BroadcastCounterAsync(table.CounterId, ct);
        return MapTable(table, null);
    }

    public async Task<TokenDto> CompleteAsync(Guid tokenId, Guid staffVenueId, CancellationToken ct = default)
    {
        var token = await RequireStaffToken(tokenId, staffVenueId, ct);
        if (token.Status != TokenStatuses.Serving)
            throw new ConflictException("Only the serving token can be completed.");
        token.Status = TokenStatuses.Completed;
        token.CompletedAtUtc = DateTime.UtcNow;
        var freed = await ReleaseTableAsync(token, ct);
        if (freed is not null) freed.IsCleaning = true;
        await _tokens.SaveChangesAsync(ct);
        await _tables.SaveChangesAsync(ct);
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
        var wasServing = token.Status == TokenStatuses.Serving;
        token.Status = TokenStatuses.Skipped;
        token.CompletedAtUtc = DateTime.UtcNow;
        var freed = wasServing ? await ReleaseTableAsync(token, ct) : null;
        if (freed is not null) freed.IsCleaning = true;
        await _tokens.SaveChangesAsync(ct);
        await _tables.SaveChangesAsync(ct);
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
        var recent = await _logs.ListByTokenAsync(token.Id, ct);
        if (recent.Any(x => x.Body.Contains("reminder", StringComparison.OrdinalIgnoreCase) && x.SentAtUtc > DateTime.UtcNow.AddSeconds(-30)))
            throw new ConflictException("A reminder was already sent. Wait a moment before recalling again.");
        var counter = await _counters.GetByIdAsync(token.CounterId, ct);
        var table = token.TableId is Guid tableId ? await _tables.GetByIdAsync(tableId, ct) : null;
        var destination = table is null ? counter?.Name : $"Table {table.Name}";
        await NotifyAsync(token, $"{token.TokenNumber}: reminder — please proceed to {destination}.", ct);
        await _realtime.BroadcastCounterAsync(token.CounterId, ct);
        await _realtime.NotifyTokenAsync(token.Id, await MapTokenAsync(token, ct, includePrivate: false), ct);
        return await MapTokenAsync(token, ct, includePrivate: true);
    }

    public async Task<TokenDto> CancelAsync(Guid tokenId, CancellationToken ct = default)
    {
        var token = await _tokens.GetByIdAsync(tokenId, ct) ?? throw new NotFoundException("Token not found.");
        if (token.Status is not (TokenStatuses.Waiting or TokenStatuses.Reserved))
            throw new ConflictException("Only a waiting party or a reservation can be cancelled.");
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
        var list = await _tokens.ListHostBookAsync(counterId, ct);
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
        var link = _links.TokenUrl(token.Id);
        if (!string.IsNullOrWhiteSpace(link) && !body.Contains(link, StringComparison.OrdinalIgnoreCase))
            body = $"{body} Track: {link}";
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
            var tables = c.UsesTables ? await _tables.ListByCounterAsync(c.Id, ct) : Array.Empty<DiningTable>();
            var freeTables = tables.Count(CanSeat);
            mapped.Add(new CounterDto
            {
                Id = c.Id,
                VenueId = c.VenueId,
                Name = c.Name,
                Prefix = c.Prefix,
                IsOpen = c.IsOpen,
                WaitingCount = waitingCount,
                NowServing = active.FirstOrDefault(x => x.Status == TokenStatuses.Serving)?.TokenNumber,
                EstimatedWaitMinutes = await QuoteMinutesAsync(c, c.UsesTables ? 2 : 1, null, ct),
                UsesTables = c.UsesTables,
                FreeTables = freeTables,
                LargestTable = tables.Where(x => x.IsOpen).Select(x => x.Capacity).DefaultIfEmpty(0).Max(),
                OnlineJoinOpen = c.OnlineJoinOpen,
                TurnMinutes = TurnMinutes(c)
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
        var table = t.TableId is Guid tableId ? await _tables.GetByIdAsync(tableId, ct) : null;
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
            EstimatedWaitMinutes = t.Status != TokenStatuses.Waiting || counter is null ? 0 : await QuoteMinutesAsync(counter, t.PartySize, t.Sequence, ct),
            NowServing = serving?.TokenNumber,
            PartySize = t.PartySize,
            UsesTables = counter?.UsesTables == true,
            TableName = table?.Name,
            TableCapacity = table?.Capacity ?? 0,
            Notes = t.Notes,
            Preferences = t.Preferences,
            Source = string.IsNullOrWhiteSpace(t.Source) ? TokenSources.Online : t.Source,
            ReservedForUtc = t.ReservedForUtc,
            CheckedInAtUtc = t.CheckedInAtUtc,
            IssuedAtUtc = t.IssuedAtUtc,
            CalledAtUtc = t.CalledAtUtc
        };
    }

    private async Task<TokenDto?> SeatNextFittingPartyAsync(Counter counter, CancellationToken ct)
    {
        var waiting = (await _tokens.ListActiveByCounterAsync(counter.Id, ct))
            .Where(x => x.Status == TokenStatuses.Waiting)
            .OrderBy(x => x.Sequence)
            .ToList();
        foreach (var party in waiting)
        {
            var table = await FindBestTableAsync(counter.Id, party.PartySize, ct);
            if (table is null) continue;
            await SeatPartyAsync(counter, party, table, ct);
            return await MapTokenAsync(party, ct, includePrivate: true);
        }

        if (waiting.Count == 0) return null;
        throw new ConflictException("No free table fits the waiting parties. Free a larger table or wait for one.");
    }

    private async Task<List<TokenDto>> SeatOpenTablesAsync(Counter counter, CancellationToken ct)
    {
        var seated = new List<TokenDto>();
        while (true)
        {
            var waiting = (await _tokens.ListActiveByCounterAsync(counter.Id, ct))
                .Where(x => x.Status == TokenStatuses.Waiting)
                .OrderBy(x => x.Sequence)
                .ToList();
            QueueToken? party = null;
            DiningTable? table = null;
            foreach (var candidate in waiting)
            {
                table = await FindBestTableAsync(counter.Id, candidate.PartySize, ct);
                if (table is null) continue;
                party = candidate;
                break;
            }
            if (party is null || table is null) return seated;
            await SeatPartyAsync(counter, party, table, ct);
            seated.Add(await MapTokenAsync(party, ct, includePrivate: true));
        }
    }

    private async Task SeatPartyAsync(Counter counter, QueueToken party, DiningTable table, CancellationToken ct)
    {
        party.Status = TokenStatuses.Serving;
        party.CalledAtUtc = DateTime.UtcNow;
        party.TableId = table.Id;
        table.CurrentTokenId = party.Id;
        await _tokens.SaveChangesAsync(ct);
        await _tables.SaveChangesAsync(ct);
        await NotifyAsync(party, $"{party.TokenNumber}: your table is ready. Party of {party.PartySize}, please go to Table {table.Name}.", ct);
        await NotifyUpcomingAsync(counter.Id, ct);
        await _realtime.BroadcastCounterAsync(counter.Id, ct);
        await _realtime.NotifyTokenAsync(party.Id, await MapTokenAsync(party, ct, includePrivate: false), ct);
    }

    private async Task<DiningTable?> FindBestTableAsync(Guid counterId, int partySize, CancellationToken ct)
        => (await _tables.ListByCounterAsync(counterId, ct))
            .Where(x => CanSeat(x) && x.Capacity >= partySize)
            .OrderBy(x => x.Capacity)
            .ThenBy(x => x.Name)
            .FirstOrDefault();

    private async Task<int> QuoteMinutesAsync(Counter counter, int partySize, int? sequence, CancellationToken ct)
    {
        var turn = TurnMinutes(counter);
        var active = await _tokens.ListActiveByCounterAsync(counter.Id, ct);
        if (!counter.UsesTables)
        {
            var waitingAhead = sequence is int seq
                ? active.Count(x => x.Status == TokenStatuses.Waiting && x.Sequence < seq)
                : active.Count(x => x.Status == TokenStatuses.Waiting);
            var serving = active.Any(x => x.Status == TokenStatuses.Serving);
            if (waitingAhead == 0 && !serving) return 0;
            return Math.Max(turn, waitingAhead * turn);
        }

        var tables = (await _tables.ListByCounterAsync(counter.Id, ct)).Where(x => x.IsOpen).ToList();
        if (tables.Count == 0) return turn;
        var readyAt = new Dictionary<Guid, int>();
        foreach (var table in tables)
        {
            if (CanSeat(table)) readyAt[table.Id] = 0;
            else if (table.IsCleaning) readyAt[table.Id] = Math.Min(10, turn);
            else
            {
                var seated = active.FirstOrDefault(x => x.Id == table.CurrentTokenId);
                var elapsed = seated?.CalledAtUtc is DateTime called
                    ? Math.Max(0, (int)(DateTime.UtcNow - called).TotalMinutes)
                    : 0;
                readyAt[table.Id] = Math.Max(5, turn - elapsed);
            }
        }

        int Seat(int size)
        {
            var choice = tables
                .Where(x => x.Capacity >= size && readyAt.ContainsKey(x.Id))
                .OrderBy(x => readyAt[x.Id])
                .ThenBy(x => x.Capacity)
                .FirstOrDefault();
            if (choice is null) return turn;
            var wait = readyAt[choice.Id];
            readyAt[choice.Id] = wait + turn;
            return wait;
        }

        foreach (var party in active.Where(x => x.Status == TokenStatuses.Waiting && (sequence is null || x.Sequence < sequence)).OrderBy(x => x.Sequence))
            Seat(party.PartySize);
        var model = Seat(Math.Max(1, partySize));
        var historical = await HistoricalWaitMinutesAsync(counter.Id, ct);
        if (historical <= 0) return model;
        return (int)Math.Round(model * 0.6 + historical * 0.4);
    }

    private async Task<int> HistoricalWaitMinutesAsync(Guid counterId, CancellationToken ct)
    {
        var completed = await _tokens.ListCompletedSinceAsync(counterId, DateTime.UtcNow.AddDays(-14), ct);
        var waits = completed
            .Where(x => x.CalledAtUtc is not null)
            .Select(x => Math.Max(0, (int)(x.CalledAtUtc!.Value - (x.CheckedInAtUtc ?? x.IssuedAtUtc)).TotalMinutes))
            .ToList();
        return waits.Count < 5 ? 0 : (int)Math.Round(waits.Average());
    }

    private async Task<DiningTable> RequireStaffTable(Guid tableId, Guid staffVenueId, CancellationToken ct)
    {
        var table = await _tables.GetByIdAsync(tableId, ct) ?? throw new NotFoundException("Table not found.");
        if (table.VenueId != staffVenueId)
            throw new ForbiddenAppException("This table belongs to another venue.");
        return table;
    }

    private static DiningTableDto MapTable(DiningTable table, QueueToken? token) => new()
    {
        Id = table.Id,
        CounterId = table.CounterId,
        Name = table.Name,
        Capacity = table.Capacity,
        IsOpen = table.IsOpen,
        IsCleaning = table.IsCleaning,
        CurrentTokenId = table.CurrentTokenId,
        TokenNumber = token?.TokenNumber,
        CustomerName = token?.CustomerName,
        PartySize = token?.PartySize ?? 0,
        Status = TableStatus(table)
    };

    private static bool CanSeat(DiningTable table)
        => table.IsOpen && !table.IsCleaning && table.CurrentTokenId is null;

    private static string TableStatus(DiningTable table)
        => !table.IsOpen ? "Closed" : table.CurrentTokenId is not null ? "Seated" : table.IsCleaning ? "Cleaning" : "Free";

    private static int TurnMinutes(Counter counter)
        => counter.TurnMinutes > 0 ? counter.TurnMinutes : counter.UsesTables ? 45 : 4;

    private async Task<DiningTable> RequireFreeTableAsync(Guid tableId, Guid counterId, int partySize, CancellationToken ct)
    {
        var table = await _tables.GetByIdAsync(tableId, ct) ?? throw new NotFoundException("Table not found.");
        if (table.CounterId != counterId) throw new ConflictException("That table belongs to another counter.");
        if (!table.IsOpen) throw new ConflictException("That table is closed.");
        if (table.IsCleaning) throw new ConflictException($"Table {table.Name} is being cleaned.");
        if (table.CurrentTokenId is not null) throw new ConflictException($"Table {table.Name} is still occupied.");
        if (table.Capacity < partySize) throw new ConflictException($"Table {table.Name} seats {table.Capacity}, which is too small for this party.");
        return table;
    }

    private async Task<DiningTable?> ReleaseTableAsync(QueueToken token, CancellationToken ct)
    {
        if (token.TableId is not Guid tableId) return null;
        var table = await _tables.GetByIdAsync(tableId, ct);
        token.TableId = null;
        if (table is not null && table.CurrentTokenId == token.Id)
            table.CurrentTokenId = null;
        return table;
    }

    private async Task<Counter> RequireCounterAsync(Guid counterId, CancellationToken ct)
        => await _counters.GetByIdAsync(counterId, ct) ?? throw new NotFoundException("Counter not found.");

    private static string BuildIssuedMessage(TokenDto dto)
        => dto.UsesTables
            ? $"{dto.TokenNumber}: token issued at {dto.VenueName} / {dto.CounterName} for a party of {dto.PartySize}. People ahead: {dto.PeopleAhead}."
            : $"{dto.TokenNumber}: token issued at {dto.VenueName} / {dto.CounterName}. People ahead: {dto.PeopleAhead}.";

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

    public async Task<TokenDto> ReserveAsync(ReserveRequest request, CancellationToken ct = default, bool staffBooking = false, Guid? staffVenueId = null)
    {
        var counter = staffVenueId is Guid venueId
            ? await RequireStaffCounter(request.CounterId, venueId, ct)
            : await _counters.GetByIdAsync(request.CounterId, ct) ?? throw new NotFoundException("Counter not found.");
        if (!counter.IsOpen) throw new ValidationAppException("This counter is closed.");
        if (request.NotifyChannel is not (NotifyChannels.WhatsApp or NotifyChannels.Sms))
            throw new ValidationAppException("Notify channel must be WhatsApp or SMS.");
        var when = request.ReservedForUtc.Kind == DateTimeKind.Unspecified
            ? DateTime.SpecifyKind(request.ReservedForUtc, DateTimeKind.Local).ToUniversalTime()
            : request.ReservedForUtc.ToUniversalTime();
        if (when < DateTime.UtcNow.AddMinutes(-15) || when > DateTime.UtcNow.AddDays(30))
            throw new ValidationAppException("Choose a reservation time from now up to 30 days ahead.");

        var partySize = counter.UsesTables ? request.PartySize : 1;
        if (counter.UsesTables)
        {
            if (partySize is < 1 or > 12)
                throw new ValidationAppException("Enter how many people are in the party.");
            var tables = await _tables.ListByCounterAsync(counter.Id, ct);
            var largest = tables.Where(x => x.IsOpen).Select(x => x.Capacity).DefaultIfEmpty(0).Max();
            if (largest == 0) throw new ValidationAppException("No tables are open at this counter.");
            if (partySize > largest)
                throw new ValidationAppException($"The largest table seats {largest}. Please ask the host for help.");
        }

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
            Status = TokenStatuses.Reserved,
            PartySize = partySize,
            Notes = CleanText(request.Notes, 200),
            Preferences = CleanText(request.Preferences, 120),
            Source = TokenSources.Reservation,
            ReservedForUtc = when,
            IssuedAtUtc = DateTime.UtcNow
        };
        await _tokens.AddAsync(token, ct);
        await _counters.SaveChangesAsync(ct);
        await NotifyAsync(token, $"{token.TokenNumber}: reservation saved for {when.ToLocalTime():ddd d MMM, h:mm tt}. Check in at the door when you arrive.", ct);
        await _realtime.BroadcastCounterAsync(counter.Id, ct);
        return await MapTokenAsync(token, ct, includePrivate: staffBooking);
    }

    public async Task<TokenDto> CheckInAsync(Guid tokenId, Guid? staffVenueId, CancellationToken ct = default)
    {
        var token = staffVenueId is Guid venueId
            ? await RequireStaffToken(tokenId, venueId, ct)
            : await _tokens.GetByIdAsync(tokenId, ct) ?? throw new NotFoundException("Token not found.");
        if (token.Status != TokenStatuses.Reserved)
            throw new ConflictException("Only a reservation can be checked in.");
        var counter = token.Counter ?? await RequireCounterAsync(token.CounterId, ct);
        token.Status = TokenStatuses.Waiting;
        token.Sequence = counter.NextNumber++;
        token.CheckedInAtUtc = DateTime.UtcNow;
        await _tokens.SaveChangesAsync(ct);
        await _counters.SaveChangesAsync(ct);
        await NotifyAsync(token, $"{token.TokenNumber}: you are checked in at {counter.Name}. Please keep this page open.", ct);
        await _realtime.BroadcastCounterAsync(counter.Id, ct);
        var dto = await MapTokenAsync(token, ct, includePrivate: staffVenueId is not null);
        await _realtime.NotifyTokenAsync(token.Id, await MapTokenAsync(token, ct, includePrivate: false), ct);
        return dto;
    }

    public async Task<TokenDto> KioskCheckInAsync(KioskCheckInRequest request, CancellationToken ct = default)
    {
        var venue = await _venues.GetBySlugAsync(request.VenueSlug, ct) ?? throw new NotFoundException("Venue not found.");
        var phone = NormalizePhone(request.Phone);
        var reserved = await _tokens.FindReservedByPhoneAsync(venue.Id, phone, ct)
            ?? throw new NotFoundException("No reservation matches that mobile number.");
        return await CheckInAsync(reserved.Id, null, ct);
    }

    public async Task<TokenDto> MarkNoShowAsync(Guid tokenId, Guid staffVenueId, CancellationToken ct = default)
    {
        var token = await RequireStaffToken(tokenId, staffVenueId, ct);
        if (token.Status != TokenStatuses.Reserved)
            throw new ConflictException("Only a reservation can be marked as a no-show.");
        token.Status = TokenStatuses.NoShow;
        token.CompletedAtUtc = DateTime.UtcNow;
        await _tokens.SaveChangesAsync(ct);
        await NotifyAsync(token, $"{token.TokenNumber}: this reservation was marked as a no-show.", ct);
        await _realtime.BroadcastCounterAsync(token.CounterId, ct);
        return await MapTokenAsync(token, ct, includePrivate: true);
    }

    public async Task<TokenDto> UpdateNotesAsync(Guid tokenId, NotesRequest request, Guid staffVenueId, CancellationToken ct = default)
    {
        var token = await RequireStaffToken(tokenId, staffVenueId, ct);
        token.Notes = CleanText(request.Notes, 200);
        token.Preferences = CleanText(request.Preferences, 120);
        await _tokens.SaveChangesAsync(ct);
        await _realtime.BroadcastCounterAsync(token.CounterId, ct);
        return await MapTokenAsync(token, ct, includePrivate: true);
    }

    public async Task<IReadOnlyList<GuestMessageDto>> ListMessagesAsync(Guid tokenId, Guid? staffVenueId, CancellationToken ct = default)
    {
        if (staffVenueId is Guid venueId) await RequireStaffToken(tokenId, venueId, ct);
        else _ = await _tokens.GetByIdAsync(tokenId, ct) ?? throw new NotFoundException("Token not found.");
        return (await _messages.ListByTokenAsync(tokenId, ct)).Select(MapMessage).ToList();
    }

    public async Task<GuestMessageDto> SendGuestMessageAsync(Guid tokenId, string body, CancellationToken ct = default)
    {
        var token = await _tokens.GetByIdAsync(tokenId, ct) ?? throw new NotFoundException("Token not found.");
        if (token.Status is TokenStatuses.Cancelled or TokenStatuses.Completed or TokenStatuses.Skipped or TokenStatuses.NoShow)
            throw new ConflictException("This visit is closed.");
        return await StoreMessageAsync(token, MessageDirections.Guest, body, ct);
    }

    public async Task<GuestMessageDto> SendHostMessageAsync(Guid tokenId, string body, Guid staffVenueId, CancellationToken ct = default)
    {
        var token = await RequireStaffToken(tokenId, staffVenueId, ct);
        var message = await StoreMessageAsync(token, MessageDirections.Host, body, ct);
        await NotifyAsync(token, $"{token.TokenNumber}: host message — {message.Body}", ct);
        return message;
    }

    public async Task<GuestMessageDto?> ReceiveInboundAsync(string phone, string body, CancellationToken ct = default)
    {
        var digits = new string((phone ?? string.Empty).Where(char.IsDigit).ToArray());
        if (digits.Length < 10 || string.IsNullOrWhiteSpace(body)) return null;
        var token = await _tokens.FindLatestOpenByPhoneAsync(digits, ct);
        if (token is null) return null;
        return await StoreMessageAsync(token, MessageDirections.Guest, body, ct);
    }

    public async Task<QueueReportDto> GetReportAsync(Guid counterId, Guid staffVenueId, CancellationToken ct = default)
    {
        await RequireStaffCounter(counterId, staffVenueId, ct);
        var since = DateTime.UtcNow.AddDays(-14);
        var tokens = await _tokens.ListVenueSinceAsync(staffVenueId, since, ct);
        var scoped = tokens.Where(x => x.CounterId == counterId).ToList();
        var completed = scoped.Where(x => x.Status == TokenStatuses.Completed).ToList();
        var waits = completed.Where(x => x.CalledAtUtc is not null)
            .Select(x => Math.Max(0, (int)(x.CalledAtUtc!.Value - (x.CheckedInAtUtc ?? x.IssuedAtUtc)).TotalMinutes))
            .ToList();
        return new QueueReportDto
        {
            CompletedVisits = completed.Count,
            Covers = completed.Sum(x => Math.Max(1, x.PartySize)),
            NoShows = scoped.Count(x => x.Status == TokenStatuses.NoShow),
            Reservations = scoped.Count(x => x.Source == TokenSources.Reservation || x.ReservedForUtc is not null),
            AverageWaitMinutes = waits.Count == 0 ? 0 : (int)Math.Round(waits.Average()),
            HistoricalWaitMinutes = await HistoricalWaitMinutesAsync(counterId, ct)
        };
    }

    public async Task<GuestHistoryDto> GetGuestHistoryAsync(string phone, Guid staffVenueId, CancellationToken ct = default)
    {
        var digits = NormalizePhone(phone);
        var history = await _tokens.ListHistoryByPhoneAsync(staffVenueId, digits, ct);
        var recent = new List<TokenDto>();
        foreach (var token in history)
            recent.Add(await MapTokenAsync(token, ct, includePrivate: true));
        var latest = history.FirstOrDefault();
        return new GuestHistoryDto
        {
            Phone = digits,
            Visits = history.Count(x => x.Status == TokenStatuses.Completed),
            LastNotes = latest?.Notes,
            LastPreferences = latest?.Preferences,
            Recent = recent
        };
    }

    public async Task<VenueDto> CreateVenueAsync(CreateVenueRequest request, CancellationToken ct = default)
    {
        var type = request.Type.Trim();
        if (type is not (VenueTypes.Restaurant or VenueTypes.Hospital or VenueTypes.Hotel))
            throw new ValidationAppException("Venue type must be Restaurant, Hospital, or Hotel.");
        var name = request.Name.Trim();
        if (name.Length < 2) throw new ValidationAppException("Enter a venue name.");
        var slug = await UniqueSlugAsync(string.IsNullOrWhiteSpace(request.Slug) ? name : request.Slug, ct);
        var venue = new Venue
        {
            Id = Guid.NewGuid(),
            Name = name,
            Slug = slug,
            Type = type,
            City = request.City.Trim(),
            IsActive = true
        };
        await _venues.AddAsync(venue, ct);
        var dining = type is VenueTypes.Restaurant or VenueTypes.Hotel;
        var counter = new Counter
        {
            Id = Guid.NewGuid(),
            VenueId = venue.Id,
            Name = type == VenueTypes.Hospital ? "OPD desk" : type == VenueTypes.Hotel ? "Hotel restaurant" : "Dining hall",
            Prefix = type == VenueTypes.Hospital ? "OPD" : type == VenueTypes.Hotel ? "HRS" : "DIN",
            NextNumber = 1,
            IsOpen = true,
            UsesTables = dining,
            TurnMinutes = dining ? 45 : 4
        };
        await _counters.AddAsync(counter, ct);
        await _venues.SaveChangesAsync(ct);
        if (dining)
        {
            await _tables.AddAsync(new DiningTable { Id = Guid.NewGuid(), VenueId = venue.Id, CounterId = counter.Id, Name = "T1", Capacity = 2, IsOpen = true }, ct);
            await _tables.AddAsync(new DiningTable { Id = Guid.NewGuid(), VenueId = venue.Id, CounterId = counter.Id, Name = "T2", Capacity = 4, IsOpen = true }, ct);
            await _tables.SaveChangesAsync(ct);
        }
        return await MapVenueAsync(venue, ct);
    }

    public async Task<CounterDto> CreateCounterAsync(Guid venueId, CreateCounterRequest request, CancellationToken ct = default)
    {
        var venue = await _venues.GetByIdAsync(venueId, ct) ?? throw new NotFoundException("Venue not found.");
        var prefix = request.Prefix.Trim().ToUpperInvariant();
        if (prefix.Length is < 1 or > 8) throw new ValidationAppException("Prefix must be 1 to 8 characters.");
        var existing = await _counters.ListByVenueAsync(venue.Id, ct);
        if (existing.Any(x => x.Prefix.Equals(prefix, StringComparison.OrdinalIgnoreCase)))
            throw new ConflictException($"Prefix {prefix} is already used at this venue.");
        var counter = new Counter
        {
            Id = Guid.NewGuid(),
            VenueId = venue.Id,
            Name = request.Name.Trim(),
            Prefix = prefix,
            NextNumber = 1,
            IsOpen = true,
            UsesTables = request.UsesTables,
            TurnMinutes = request.TurnMinutes > 0 ? request.TurnMinutes : request.UsesTables ? 45 : 4
        };
        await _counters.AddAsync(counter, ct);
        await _counters.SaveChangesAsync(ct);
        var mapped = await MapVenueAsync(venue, ct);
        return mapped.Counters.First(x => x.Id == counter.Id);
    }

    public async Task<AuthResponse> CreateStaffAsync(Guid venueId, CreateStaffRequest request, CancellationToken ct = default)
    {
        var venue = await _venues.GetByIdAsync(venueId, ct) ?? throw new NotFoundException("Venue not found.");
        var email = request.Email.Trim().ToLowerInvariant();
        if (await _staff.GetByEmailAsync(email, ct) is not null)
            throw new ConflictException("That staff email is already in use.");
        var user = new StaffUser
        {
            Id = Guid.NewGuid(),
            VenueId = venue.Id,
            Email = email,
            DisplayName = request.DisplayName.Trim(),
            PasswordHash = _hasher.Hash(request.Password),
            Role = StaffRoles.Staff
        };
        await _staff.AddAsync(user, ct);
        await _staff.SaveChangesAsync(ct);
        return new AuthResponse
        {
            UserId = user.Id,
            VenueId = venue.Id,
            Email = user.Email,
            DisplayName = user.DisplayName,
            Role = user.Role,
            VenueName = venue.Name
        };
    }

    private async Task<GuestMessageDto> StoreMessageAsync(QueueToken token, string direction, string body, CancellationToken ct)
    {
        var text = CleanText(body, 500);
        if (text.Length == 0) throw new ValidationAppException("Enter a message.");
        var counter = token.Counter ?? await RequireCounterAsync(token.CounterId, ct);
        var message = new GuestMessage
        {
            Id = Guid.NewGuid(),
            TokenId = token.Id,
            VenueId = counter.VenueId,
            Direction = direction,
            Body = text,
            SentAtUtc = DateTime.UtcNow
        };
        await _messages.AddAsync(message, ct);
        await _messages.SaveChangesAsync(ct);
        await _realtime.BroadcastCounterAsync(token.CounterId, ct);
        await _realtime.NotifyTokenAsync(token.Id, await MapTokenAsync(token, ct, includePrivate: false), ct);
        return MapMessage(message);
    }

    private async Task<string> UniqueSlugAsync(string value, CancellationToken ct)
    {
        var slug = Regex.Replace(value.Trim().ToLowerInvariant(), "[^a-z0-9]+", "-").Trim('-');
        if (string.IsNullOrWhiteSpace(slug)) slug = "venue";
        var candidate = slug;
        var n = 2;
        while (await _venues.SlugExistsAsync(candidate, ct))
            candidate = $"{slug}-{n++}";
        return candidate;
    }

    private static GuestMessageDto MapMessage(GuestMessage message) => new()
    {
        Id = message.Id,
        TokenId = message.TokenId,
        Direction = message.Direction,
        Body = message.Body,
        SentAtUtc = message.SentAtUtc
    };

    private static string CleanText(string? value, int max)
    {
        var text = (value ?? string.Empty).Trim();
        return text.Length <= max ? text : text[..max];
    }
}
