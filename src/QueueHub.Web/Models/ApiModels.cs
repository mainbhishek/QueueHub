using System.ComponentModel.DataAnnotations;

namespace QueueHub.Web.Models;

public sealed class VenueDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public List<CounterDto> Counters { get; set; } = new();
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
    public string Notes { get; set; } = string.Empty;
    public string Preferences { get; set; } = string.Empty;
    public string Source { get; set; } = string.Empty;
    public DateTime? ReservedForUtc { get; set; }
    public DateTime? CheckedInAtUtc { get; set; }
    public DateTime IssuedAtUtc { get; set; }
    public DateTime? CalledAtUtc { get; set; }
}

public sealed class GuestMessageDto
{
    public Guid Id { get; set; }
    public Guid TokenId { get; set; }
    public string Direction { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public DateTime SentAtUtc { get; set; }
}

public sealed class QueueReportDto
{
    public int CompletedVisits { get; set; }
    public int Covers { get; set; }
    public int NoShows { get; set; }
    public int Reservations { get; set; }
    public int AverageWaitMinutes { get; set; }
    public int HistoricalWaitMinutes { get; set; }
    public string PosNote { get; set; } = string.Empty;
}

public sealed class GuestHistoryDto
{
    public string Phone { get; set; } = string.Empty;
    public int Visits { get; set; }
    public string? LastNotes { get; set; }
    public string? LastPreferences { get; set; }
    public List<TokenDto> Recent { get; set; } = new();
}

public sealed class TokenLookupResult
{
    public Guid Id { get; set; }
    public string TokenNumber { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
}

public sealed class SavedToken
{
    public Guid Id { get; set; }
    public string TokenNumber { get; set; } = string.Empty;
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
    public List<string> SeatedTables { get; set; } = new();
    public List<string> NextTokens { get; set; } = new();
    public List<TokenDto> Waiting { get; set; } = new();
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

public sealed class AuthResponseDto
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

public sealed class LoginFormModel
{
    [Required, EmailAddress] public string Email { get; set; } = string.Empty;
    [Required] public string Password { get; set; } = string.Empty;
}

public sealed class WaitQuoteDto
{
    public Guid CounterId { get; set; }
    public int PartySize { get; set; }
    public int EstimatedWaitMinutes { get; set; }
    public int FreeTables { get; set; }
    public int HistoricalWaitMinutes { get; set; }
}

public sealed class WalkInFormModel
{
    public string CustomerName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string NotifyChannel { get; set; } = "WhatsApp";
    public int PartySize { get; set; } = 2;
    public string Notes { get; set; } = string.Empty;
    public string Preferences { get; set; } = string.Empty;
    public DateTime ReservedForLocal { get; set; } = DateTime.Now.AddHours(1);
}

public sealed class JoinFormModel
{
    [Required] public Guid CounterId { get; set; }
    [Required, MinLength(2), MaxLength(80)] public string CustomerName { get; set; } = string.Empty;
    [Required, MinLength(10), MaxLength(15)] public string Phone { get; set; } = string.Empty; // 10-digit or with country code
    [Required] public string NotifyChannel { get; set; } = "WhatsApp";
    [Range(1, 12)] public int PartySize { get; set; } = 2;
    [MaxLength(200)] public string Notes { get; set; } = string.Empty;
    [MaxLength(120)] public string Preferences { get; set; } = string.Empty;
    public DateTime ReservedForLocal { get; set; } = DateTime.Now.AddHours(2);
}

public sealed class VenueSetupModel
{
    public string Name { get; set; } = string.Empty;
    public string Type { get; set; } = "Restaurant";
    public string City { get; set; } = string.Empty;
    public string CounterName { get; set; } = string.Empty;
    public string Prefix { get; set; } = "A";
    public bool UsesTables { get; set; }
    public string StaffEmail { get; set; } = string.Empty;
    public string StaffPassword { get; set; } = string.Empty;
    public string StaffName { get; set; } = string.Empty;
}

public sealed class StaffProfile
{
    public Guid UserId { get; set; }
    public Guid VenueId { get; set; }
    public string Email { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string VenueName { get; set; } = string.Empty;
}

public sealed class ApiClientException : Exception
{
    public int StatusCode { get; }
    public ApiClientException(int statusCode, string message) : base(message) => StatusCode = statusCode;
}
