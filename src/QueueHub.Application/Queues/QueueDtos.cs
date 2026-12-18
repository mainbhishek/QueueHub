using System.ComponentModel.DataAnnotations;

namespace QueueHub.Application.Queues;

public sealed class VenueDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public IReadOnlyList<CounterDto> Counters { get; set; } = Array.Empty<CounterDto>();
}

public sealed class CounterDto
{
    public Guid Id { get; set; }
    public Guid VenueId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Prefix { get; set; } = string.Empty;
    public bool IsOpen { get; set; }
    public int WaitingCount { get; set; }
    public string? NowServing { get; set; }
    public int EstimatedWaitMinutes { get; set; }
    public bool UsesTables { get; set; }
    public int FreeTables { get; set; }
    public int LargestTable { get; set; }
    public bool OnlineJoinOpen { get; set; } = true;
    public int TurnMinutes { get; set; }
}

public sealed class DiningTableDto
{
    public Guid Id { get; set; }
    public Guid CounterId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Capacity { get; set; }
    public bool IsOpen { get; set; }
    public bool IsCleaning { get; set; }
    public Guid? CurrentTokenId { get; set; }
    public string? TokenNumber { get; set; }
    public string? CustomerName { get; set; }
    public int PartySize { get; set; }
    public string Status { get; set; } = "Free";
}

public sealed class TokenDto
{
    public Guid Id { get; set; }
    public Guid CounterId { get; set; }
    public Guid VenueId { get; set; }
    public string VenueName { get; set; } = string.Empty;
    public string VenueSlug { get; set; } = string.Empty;
    public string CounterName { get; set; } = string.Empty;
    public string TokenNumber { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string NotifyChannel { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public int PeopleAhead { get; set; }
    public int Position { get; set; }
    public int EstimatedWaitMinutes { get; set; }
    public string? NowServing { get; set; }
    public int PartySize { get; set; }
    public bool UsesTables { get; set; }
    public string? TableName { get; set; }
    public int TableCapacity { get; set; }
    public DateTime IssuedAtUtc { get; set; }
    public DateTime? CalledAtUtc { get; set; }
}

public sealed class TokenLookupRequest
{
    [Required, MaxLength(20)] public string TokenNumber { get; set; } = string.Empty;
    [Required, MinLength(10), MaxLength(20)] public string Phone { get; set; } = string.Empty;
}

public sealed class TokenLookupResult
{
    public Guid Id { get; set; }
    public string TokenNumber { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
}

public sealed class IssueTokenRequest
{
    [Required] public Guid CounterId { get; set; }
    [Required, MinLength(2), MaxLength(80)] public string CustomerName { get; set; } = string.Empty;
    [Required, MinLength(8), MaxLength(20)] public string Phone { get; set; } = string.Empty;
    [Required, MaxLength(20)] public string NotifyChannel { get; set; } = "WhatsApp";
    [Range(1, 12)] public int PartySize { get; set; } = 1;
}

public sealed class SeatPartyRequest
{
    public Guid? TableId { get; set; }
}

public sealed class WalkInRequest
{
    [Required, MinLength(2), MaxLength(80)] public string CustomerName { get; set; } = string.Empty;
    [Required, MinLength(8), MaxLength(20)] public string Phone { get; set; } = string.Empty;
    [Required, MaxLength(20)] public string NotifyChannel { get; set; } = "WhatsApp";
    [Range(1, 12)] public int PartySize { get; set; } = 1;
}

public sealed class PartySizeRequest
{
    [Range(1, 12)] public int PartySize { get; set; }
}

public sealed class OnlineJoinRequest
{
    public bool Open { get; set; }
}

public sealed class SaveTableRequest
{
    [Required, MaxLength(20)] public string Name { get; set; } = string.Empty;
    [Range(1, 20)] public int Capacity { get; set; } = 2;
    public bool IsOpen { get; set; } = true;
}

public sealed class WaitQuoteDto
{
    public Guid CounterId { get; set; }
    public int PartySize { get; set; }
    public int EstimatedWaitMinutes { get; set; }
    public int FreeTables { get; set; }
}

public sealed class DisplayBoardDto
{
    public Guid CounterId { get; set; }
    public Guid VenueId { get; set; }
    public string VenueName { get; set; } = string.Empty;
    public string VenueSlug { get; set; } = string.Empty;
    public string CounterName { get; set; } = string.Empty;
    public string? NowServing { get; set; }
    public int WaitingCount { get; set; }
    public bool UsesTables { get; set; }
    public int FreeTables { get; set; }
    public int EstimatedWaitMinutes { get; set; }
    public bool OnlineJoinOpen { get; set; } = true;
    public IReadOnlyList<string> SeatedTables { get; set; } = Array.Empty<string>();
    public IReadOnlyList<string> NextTokens { get; set; } = Array.Empty<string>();
    public IReadOnlyList<TokenDto> Waiting { get; set; } = Array.Empty<TokenDto>();
}

public sealed class NotificationStatusDto
{
    public bool LiveDeliveryEnabled { get; set; }
    public bool WhatsAppReady { get; set; }
    public bool SmsReady { get; set; }
    public string Mode { get; set; } = "Demo";
    public string Detail { get; set; } = string.Empty;
}

public sealed class NotificationLogDto
{
    public Guid Id { get; set; }
    public string Channel { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string Provider { get; set; } = string.Empty;
    public DateTime SentAtUtc { get; set; }
}

public sealed class LoginRequest
{
    [Required, EmailAddress] public string Email { get; set; } = string.Empty;
    [Required] public string Password { get; set; } = string.Empty;
}

public sealed class AuthResponse
{
    public string AccessToken { get; set; } = string.Empty;
    public DateTime ExpiresAtUtc { get; set; }
    public Guid UserId { get; set; }
    public Guid VenueId { get; set; }
    public string Email { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string VenueName { get; set; } = string.Empty;
}
