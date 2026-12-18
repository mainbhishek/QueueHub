using QueueHub.Domain.Entities;

namespace QueueHub.Application.Common.Interfaces;

public interface IVenueRepository
{
    Task<IReadOnlyList<Venue>> ListActiveAsync(CancellationToken ct = default);
    Task<Venue?> GetBySlugAsync(string slug, CancellationToken ct = default);
    Task<Venue?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<bool> SlugExistsAsync(string slug, CancellationToken ct = default);
    Task AddAsync(Venue venue, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}

public interface ICounterRepository
{
    Task<Counter?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<Counter>> ListByVenueAsync(Guid venueId, CancellationToken ct = default);
    Task AddAsync(Counter counter, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}

public interface ITableRepository
{
    Task<DiningTable?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<DiningTable>> ListByCounterAsync(Guid counterId, CancellationToken ct = default);
    Task<IReadOnlyList<DiningTable>> ListByVenueAsync(Guid venueId, CancellationToken ct = default);
    Task AddAsync(DiningTable table, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}

public interface ITokenRepository
{
    Task<QueueToken?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<QueueToken?> FindByNumberAndPhoneAsync(string tokenNumber, string phone, CancellationToken ct = default);
    Task<IReadOnlyList<QueueToken>> ListActiveByCounterAsync(Guid counterId, CancellationToken ct = default);
    Task<QueueToken?> GetServingAsync(Guid counterId, CancellationToken ct = default);
    Task<QueueToken?> GetNextWaitingAsync(Guid counterId, CancellationToken ct = default);
    Task<int> CountWaitingAheadAsync(Guid counterId, int sequence, CancellationToken ct = default);
    Task<IReadOnlyList<QueueToken>> ListHostBookAsync(Guid counterId, CancellationToken ct = default);
    Task<QueueToken?> FindReservedByPhoneAsync(Guid venueId, string phone, CancellationToken ct = default);
    Task<IReadOnlyList<QueueToken>> ListHistoryByPhoneAsync(Guid venueId, string phone, CancellationToken ct = default);
    Task<IReadOnlyList<QueueToken>> ListCompletedSinceAsync(Guid counterId, DateTime sinceUtc, CancellationToken ct = default);
    Task<IReadOnlyList<QueueToken>> ListVenueSinceAsync(Guid venueId, DateTime sinceUtc, CancellationToken ct = default);
    Task<QueueToken?> FindLatestOpenByPhoneAsync(string phone, CancellationToken ct = default);
    Task AddAsync(QueueToken token, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}

public interface IGuestMessageRepository
{
    Task AddAsync(GuestMessage message, CancellationToken ct = default);
    Task<IReadOnlyList<GuestMessage>> ListByTokenAsync(Guid tokenId, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}

public interface IStaffRepository
{
    Task<StaffUser?> GetByEmailAsync(string email, CancellationToken ct = default);
    Task<StaffUser?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task AddAsync(StaffUser user, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}

public interface INotificationLogRepository
{
    Task AddAsync(NotificationLog log, CancellationToken ct = default);
    Task<IReadOnlyList<NotificationLog>> ListRecentAsync(Guid venueId, int take, CancellationToken ct = default);
    Task<IReadOnlyList<NotificationLog>> ListByTokenAsync(Guid tokenId, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}

public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string hash);
}

public interface IJwtTokenService
{
    string CreateToken(StaffUser user);
}

public sealed class NotificationSendResult
{
    public string Provider { get; set; } = "DemoOutbox";
    public string Status { get; set; } = "Sent";
}

public interface INotificationSender
{
    Task<NotificationSendResult> SendAsync(string channel, string phone, string body, CancellationToken ct = default);
}

public sealed class NotificationStatusDto
{
    public bool LiveDeliveryEnabled { get; set; }
    public bool WhatsAppReady { get; set; }
    public bool SmsReady { get; set; }
    public string Mode { get; set; } = "Demo";
    public string Detail { get; set; } = string.Empty;
}

public interface INotificationStatus
{
    NotificationStatusDto GetStatus();
}

public interface IQueueRealtime
{
    Task BroadcastCounterAsync(Guid counterId, CancellationToken ct = default);
    Task NotifyTokenAsync(Guid tokenId, object payload, CancellationToken ct = default);
}

public interface IPublicSiteLinks
{
    string TokenUrl(Guid tokenId);
    string SiteBaseUrl { get; }
}
