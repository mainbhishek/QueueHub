namespace QueueHub.Domain.Entities;

public class Venue
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string Type { get; set; } = VenueTypes.Restaurant;
    public string City { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public ICollection<Counter> Counters { get; set; } = new List<Counter>();
}

public class Counter
{
    public Guid Id { get; set; }
    public Guid VenueId { get; set; }
    public Venue? Venue { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Prefix { get; set; } = "A";
    public int NextNumber { get; set; } = 1;
    public bool IsOpen { get; set; } = true;
    public bool UsesTables { get; set; }
    public bool OnlineJoinOpen { get; set; } = true;
    public int TurnMinutes { get; set; } = 4;
}

public class DiningTable
{
    public Guid Id { get; set; }
    public Guid VenueId { get; set; }
    public Guid CounterId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Capacity { get; set; }
    public bool IsOpen { get; set; } = true;
    public bool IsCleaning { get; set; }
    public Guid? CurrentTokenId { get; set; }
}

public class QueueToken
{
    public Guid Id { get; set; }
    public Guid CounterId { get; set; }
    public Counter? Counter { get; set; }
    public string TokenNumber { get; set; } = string.Empty;
    public int Sequence { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string NotifyChannel { get; set; } = NotifyChannels.WhatsApp;
    public string Status { get; set; } = TokenStatuses.Waiting;
    public int PartySize { get; set; } = 1;
    public Guid? TableId { get; set; }
    public string Notes { get; set; } = string.Empty;
    public string Preferences { get; set; } = string.Empty;
    public string Source { get; set; } = TokenSources.Online;
    public DateTime? ReservedForUtc { get; set; }
    public DateTime? CheckedInAtUtc { get; set; }
    public DateTime IssuedAtUtc { get; set; }
    public DateTime? CalledAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
}

public class GuestMessage
{
    public Guid Id { get; set; }
    public Guid TokenId { get; set; }
    public Guid VenueId { get; set; }
    public string Direction { get; set; } = MessageDirections.Guest;
    public string Body { get; set; } = string.Empty;
    public DateTime SentAtUtc { get; set; }
}

public class StaffUser
{
    public Guid Id { get; set; }
    public Guid VenueId { get; set; }
    public Venue? Venue { get; set; }
    public string Email { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string Role { get; set; } = StaffRoles.Staff;
}

public class NotificationLog
{
    public Guid Id { get; set; }
    public Guid TokenId { get; set; }
    public string Channel { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string Provider { get; set; } = string.Empty;
    public DateTime SentAtUtc { get; set; }
}

public static class VenueTypes
{
    public const string Restaurant = "Restaurant";
    public const string Hospital = "Hospital";
    public const string Hotel = "Hotel";
}

public static class TokenStatuses
{
    public const string Reserved = "Reserved";
    public const string Waiting = "Waiting";
    public const string Serving = "Serving";
    public const string Completed = "Completed";
    public const string Skipped = "Skipped";
    public const string Cancelled = "Cancelled";
    public const string NoShow = "NoShow";
}

public static class TokenSources
{
    public const string Online = "Online";
    public const string WalkIn = "WalkIn";
    public const string Reservation = "Reservation";
    public const string Kiosk = "Kiosk";
}

public static class MessageDirections
{
    public const string Guest = "Guest";
    public const string Host = "Host";
}

public static class NotifyChannels
{
    public const string WhatsApp = "WhatsApp";
    public const string Sms = "SMS";
}

public static class StaffRoles
{
    public const string Staff = "Staff";
    public const string Admin = "Admin";
}
