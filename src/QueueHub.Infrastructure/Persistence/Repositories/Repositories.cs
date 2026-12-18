using Microsoft.EntityFrameworkCore;
using QueueHub.Application.Common.Interfaces;
using QueueHub.Domain.Entities;
using QueueHub.Infrastructure.Persistence;

namespace QueueHub.Infrastructure.Persistence.Repositories;

public sealed class VenueRepository : IVenueRepository
{
    private readonly AppDbContext _db;
    public VenueRepository(AppDbContext db) => _db = db;

    public async Task<IReadOnlyList<Venue>> ListActiveAsync(CancellationToken ct = default)
        => await _db.Venues.Where(x => x.IsActive).OrderBy(x => x.Type).ThenBy(x => x.Name).ToListAsync(ct);

    public Task<Venue?> GetBySlugAsync(string slug, CancellationToken ct = default)
    {
        var normalized = slug.Trim().ToLowerInvariant();
        return _db.Venues.FirstOrDefaultAsync(x => x.IsActive && x.Slug.ToLower() == normalized, ct);
    }

    public Task<Venue?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => _db.Venues.FirstOrDefaultAsync(x => x.Id == id, ct);

    public Task<bool> SlugExistsAsync(string slug, CancellationToken ct = default)
    {
        var normalized = slug.Trim().ToLowerInvariant();
        return _db.Venues.AnyAsync(x => x.Slug.ToLower() == normalized, ct);
    }

    public async Task AddAsync(Venue venue, CancellationToken ct = default)
        => await _db.Venues.AddAsync(venue, ct);

    public Task SaveChangesAsync(CancellationToken ct = default) => _db.SaveChangesAsync(ct);
}

public sealed class CounterRepository : ICounterRepository
{
    private readonly AppDbContext _db;
    public CounterRepository(AppDbContext db) => _db = db;

    public Task<Counter?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => _db.Counters.FirstOrDefaultAsync(x => x.Id == id, ct);

    public async Task<IReadOnlyList<Counter>> ListByVenueAsync(Guid venueId, CancellationToken ct = default)
        => await _db.Counters.Where(x => x.VenueId == venueId)
            .OrderBy(x => x.Prefix == "LAB" || x.Prefix == "TKW" || x.Prefix == "RCP" ? 1 : 0)
            .ThenBy(x => x.Name)
            .ToListAsync(ct);

    public async Task AddAsync(Counter counter, CancellationToken ct = default)
        => await _db.Counters.AddAsync(counter, ct);

    public Task SaveChangesAsync(CancellationToken ct = default) => _db.SaveChangesAsync(ct);
}

public sealed class TableRepository : ITableRepository
{
    private readonly AppDbContext _db;
    public TableRepository(AppDbContext db) => _db = db;

    public Task<DiningTable?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => _db.DiningTables.FirstOrDefaultAsync(x => x.Id == id, ct);

    public async Task<IReadOnlyList<DiningTable>> ListByCounterAsync(Guid counterId, CancellationToken ct = default)
        => await _db.DiningTables.Where(x => x.CounterId == counterId)
            .OrderBy(x => x.Capacity).ThenBy(x => x.Name)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<DiningTable>> ListByVenueAsync(Guid venueId, CancellationToken ct = default)
        => await _db.DiningTables.Where(x => x.VenueId == venueId)
            .OrderBy(x => x.Name)
            .ToListAsync(ct);

    public async Task AddAsync(DiningTable table, CancellationToken ct = default)
        => await _db.DiningTables.AddAsync(table, ct);

    public Task SaveChangesAsync(CancellationToken ct = default) => _db.SaveChangesAsync(ct);
}

public sealed class TokenRepository : ITokenRepository
{
    private readonly AppDbContext _db;
    public TokenRepository(AppDbContext db) => _db = db;

    public Task<QueueToken?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => _db.Tokens.Include(x => x.Counter).FirstOrDefaultAsync(x => x.Id == id, ct);

    public Task<QueueToken?> FindByNumberAndPhoneAsync(string tokenNumber, string phone, CancellationToken ct = default)
        => _db.Tokens.Include(x => x.Counter)
            .Where(x => x.TokenNumber == tokenNumber && x.Phone == phone)
            .OrderByDescending(x => x.IssuedAtUtc)
            .FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<QueueToken>> ListActiveByCounterAsync(Guid counterId, CancellationToken ct = default)
        => await _db.Tokens.Include(x => x.Counter)
            .Where(x => x.CounterId == counterId && (x.Status == TokenStatuses.Waiting || x.Status == TokenStatuses.Serving))
            .OrderBy(x => x.Sequence)
            .ToListAsync(ct);

    public Task<QueueToken?> GetServingAsync(Guid counterId, CancellationToken ct = default)
        => _db.Tokens.Include(x => x.Counter)
            .FirstOrDefaultAsync(x => x.CounterId == counterId && x.Status == TokenStatuses.Serving, ct);

    public Task<QueueToken?> GetNextWaitingAsync(Guid counterId, CancellationToken ct = default)
        => _db.Tokens.Include(x => x.Counter)
            .Where(x => x.CounterId == counterId && x.Status == TokenStatuses.Waiting)
            .OrderBy(x => x.Sequence)
            .FirstOrDefaultAsync(ct);

    public Task<int> CountWaitingAheadAsync(Guid counterId, int sequence, CancellationToken ct = default)
        => _db.Tokens.CountAsync(x => x.CounterId == counterId && x.Status == TokenStatuses.Waiting && x.Sequence < sequence, ct);

    public async Task<IReadOnlyList<QueueToken>> ListHostBookAsync(Guid counterId, CancellationToken ct = default)
        => await _db.Tokens.Include(x => x.Counter)
            .Where(x => x.CounterId == counterId && (x.Status == TokenStatuses.Waiting || x.Status == TokenStatuses.Serving || x.Status == TokenStatuses.Reserved))
            .OrderBy(x => x.Status == TokenStatuses.Reserved ? 0 : x.Status == TokenStatuses.Waiting ? 1 : 2)
            .ThenBy(x => x.ReservedForUtc ?? x.IssuedAtUtc)
            .ThenBy(x => x.Sequence)
            .ToListAsync(ct);

    public async Task<QueueToken?> FindReservedByPhoneAsync(Guid venueId, string phone, CancellationToken ct = default)
    {
        var tail = phone.Length <= 10 ? phone : phone[^10..];
        return await (
            from token in _db.Tokens.Include(x => x.Counter)
            join counter in _db.Counters on token.CounterId equals counter.Id
            where counter.VenueId == venueId && token.Status == TokenStatuses.Reserved
                  && (token.Phone == phone || token.Phone.EndsWith(tail) || phone.EndsWith(token.Phone))
            orderby token.ReservedForUtc
            select token).FirstOrDefaultAsync(ct);
    }

    public async Task<IReadOnlyList<QueueToken>> ListHistoryByPhoneAsync(Guid venueId, string phone, CancellationToken ct = default)
    {
        var tail = phone.Length <= 10 ? phone : phone[^10..];
        return await (
            from token in _db.Tokens.Include(x => x.Counter)
            join counter in _db.Counters on token.CounterId equals counter.Id
            where counter.VenueId == venueId && (token.Phone == phone || token.Phone.EndsWith(tail) || phone.EndsWith(token.Phone))
            orderby token.IssuedAtUtc descending
            select token).Take(20).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<QueueToken>> ListCompletedSinceAsync(Guid counterId, DateTime sinceUtc, CancellationToken ct = default)
        => await _db.Tokens.Where(x => x.CounterId == counterId && x.Status == TokenStatuses.Completed && x.CompletedAtUtc >= sinceUtc)
            .OrderByDescending(x => x.CompletedAtUtc)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<QueueToken>> ListVenueSinceAsync(Guid venueId, DateTime sinceUtc, CancellationToken ct = default)
        => await (
            from token in _db.Tokens.Include(x => x.Counter)
            join counter in _db.Counters on token.CounterId equals counter.Id
            where counter.VenueId == venueId && token.IssuedAtUtc >= sinceUtc
            orderby token.IssuedAtUtc descending
            select token).ToListAsync(ct);

    public async Task<QueueToken?> FindLatestOpenByPhoneAsync(string phone, CancellationToken ct = default)
    {
        var tail = phone.Length <= 10 ? phone : phone[^10..];
        return await _db.Tokens.Include(x => x.Counter)
            .Where(x => (x.Phone == phone || x.Phone.EndsWith(tail) || phone.EndsWith(x.Phone))
                && (x.Status == TokenStatuses.Reserved || x.Status == TokenStatuses.Waiting || x.Status == TokenStatuses.Serving))
            .OrderByDescending(x => x.IssuedAtUtc)
            .FirstOrDefaultAsync(ct);
    }

    public async Task AddAsync(QueueToken token, CancellationToken ct = default) => await _db.Tokens.AddAsync(token, ct);

    public Task SaveChangesAsync(CancellationToken ct = default) => _db.SaveChangesAsync(ct);
}

public sealed class StaffRepository : IStaffRepository
{
    private readonly AppDbContext _db;
    public StaffRepository(AppDbContext db) => _db = db;

    public Task<StaffUser?> GetByEmailAsync(string email, CancellationToken ct = default)
        => _db.StaffUsers.FirstOrDefaultAsync(x => x.Email == email, ct);

    public Task<StaffUser?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => _db.StaffUsers.FirstOrDefaultAsync(x => x.Id == id, ct);

    public async Task AddAsync(StaffUser user, CancellationToken ct = default)
        => await _db.StaffUsers.AddAsync(user, ct);

    public Task SaveChangesAsync(CancellationToken ct = default) => _db.SaveChangesAsync(ct);
}

public sealed class GuestMessageRepository : IGuestMessageRepository
{
    private readonly AppDbContext _db;
    public GuestMessageRepository(AppDbContext db) => _db = db;

    public async Task AddAsync(GuestMessage message, CancellationToken ct = default)
        => await _db.GuestMessages.AddAsync(message, ct);

    public async Task<IReadOnlyList<GuestMessage>> ListByTokenAsync(Guid tokenId, CancellationToken ct = default)
        => await _db.GuestMessages.Where(x => x.TokenId == tokenId).OrderBy(x => x.SentAtUtc).ToListAsync(ct);

    public Task SaveChangesAsync(CancellationToken ct = default) => _db.SaveChangesAsync(ct);
}

public sealed class NotificationLogRepository : INotificationLogRepository
{
    private readonly AppDbContext _db;
    public NotificationLogRepository(AppDbContext db) => _db = db;

    public async Task AddAsync(NotificationLog log, CancellationToken ct = default)
        => await _db.NotificationLogs.AddAsync(log, ct);

    public async Task<IReadOnlyList<NotificationLog>> ListRecentAsync(Guid venueId, int take, CancellationToken ct = default)
    {
        var query =
            from log in _db.NotificationLogs
            join token in _db.Tokens on log.TokenId equals token.Id
            join counter in _db.Counters on token.CounterId equals counter.Id
            where counter.VenueId == venueId
            orderby log.SentAtUtc descending
            select log;
        return await query.Take(take).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<NotificationLog>> ListByTokenAsync(Guid tokenId, CancellationToken ct = default)
        => await _db.NotificationLogs.Where(x => x.TokenId == tokenId).OrderByDescending(x => x.SentAtUtc).ToListAsync(ct);

    public Task SaveChangesAsync(CancellationToken ct = default) => _db.SaveChangesAsync(ct);
}
