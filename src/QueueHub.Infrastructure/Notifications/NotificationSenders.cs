using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using QueueHub.Application.Common.Interfaces;
using QueueHub.Domain.Entities;

namespace QueueHub.Infrastructure.Notifications;

public sealed class TwilioOptions
{
    public const string SectionName = "Twilio";
    public string AccountSid { get; set; } = string.Empty;
    public string AuthToken { get; set; } = string.Empty;
    public string WhatsAppFrom { get; set; } = string.Empty;
    public string SmsFrom { get; set; } = string.Empty;
}

public sealed class NotificationOptions
{
    public const string SectionName = "Notifications";
    public string OutboxPath { get; set; } = "App_Data/notifications";
}

public sealed class CompositeNotificationSender : INotificationSender, INotificationStatus
{
    private readonly NotificationOptions _outbox;
    private readonly TwilioOptions _twilio;
    private readonly IHttpClientFactory _http;
    private readonly ILogger<CompositeNotificationSender> _logger;

    public CompositeNotificationSender(
        IOptions<NotificationOptions> outbox,
        IOptions<TwilioOptions> twilio,
        IHttpClientFactory http,
        ILogger<CompositeNotificationSender> logger)
    {
        _outbox = outbox.Value;
        _twilio = twilio.Value;
        _http = http;
        _logger = logger;
    }

    public NotificationStatusDto GetStatus()
    {
        var whatsApp = IsTwilioConfigured(NotifyChannels.WhatsApp);
        var sms = IsTwilioConfigured(NotifyChannels.Sms);
        var live = whatsApp || sms;
        return new NotificationStatusDto
        {
            LiveDeliveryEnabled = live,
            WhatsAppReady = whatsApp,
            SmsReady = sms,
            Mode = live ? "Live" : "Demo",
            Detail = live
                ? "Turn alerts are saved on the live token page and sent to the customer phone. Guest replies reach the host after the Twilio inbound webhook points at a public API URL."
                : "Turn alerts and host chat stay on the token page and staff console. A real phone text, including a guest reply by SMS, starts after Twilio keys and a public webhook URL are added."
        };
    }

    public async Task<NotificationSendResult> SendAsync(string channel, string phone, string body, CancellationToken ct = default)
    {
        await WriteOutboxAsync(channel, phone, body, "DemoOutbox", ct);

        if (!IsTwilioConfigured(channel))
            return new NotificationSendResult { Provider = "DemoOutbox", Status = "Sent" };

        try
        {
            await SendTwilioAsync(channel, phone, body, ct);
            await WriteOutboxAsync(channel, phone, body, "Twilio", ct);
            return new NotificationSendResult { Provider = "Twilio", Status = "Sent" };
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Twilio send failed for {Phone}; demo outbox already recorded.", phone);
            return new NotificationSendResult { Provider = "DemoOutbox", Status = "Sent" };
        }
    }

    private bool IsTwilioConfigured(string channel)
    {
        if (string.IsNullOrWhiteSpace(_twilio.AccountSid) || string.IsNullOrWhiteSpace(_twilio.AuthToken))
            return false;
        return channel == NotifyChannels.WhatsApp
            ? !string.IsNullOrWhiteSpace(_twilio.WhatsAppFrom)
            : !string.IsNullOrWhiteSpace(_twilio.SmsFrom);
    }

    private async Task SendTwilioAsync(string channel, string phone, string body, CancellationToken ct)
    {
        var client = _http.CreateClient("twilio");
        var from = channel == NotifyChannels.WhatsApp ? _twilio.WhatsAppFrom : _twilio.SmsFrom;
        var to = channel == NotifyChannels.WhatsApp ? ToWhatsApp(phone) : ToE164(phone);
        var payload = new Dictionary<string, string>
        {
            ["From"] = from,
            ["To"] = to,
            ["Body"] = body
        };
        using var content = new FormUrlEncodedContent(payload);
        var url = $"https://api.twilio.com/2010-04-01/Accounts/{_twilio.AccountSid}/Messages.json";
        using var request = new HttpRequestMessage(HttpMethod.Post, url) { Content = content };
        var basic = Convert.ToBase64String(Encoding.ASCII.GetBytes($"{_twilio.AccountSid}:{_twilio.AuthToken}"));
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic", basic);
        using var response = await client.SendAsync(request, ct);
        if (!response.IsSuccessStatusCode)
        {
            var text = await response.Content.ReadAsStringAsync(ct);
            throw new InvalidOperationException($"Twilio {(int)response.StatusCode}: {text}");
        }
    }

    private async Task WriteOutboxAsync(string channel, string phone, string body, string provider, CancellationToken ct)
    {
        var dir = Path.GetFullPath(_outbox.OutboxPath);
        Directory.CreateDirectory(dir);
        var record = new
        {
            sentAtUtc = DateTime.UtcNow,
            channel,
            phone,
            body,
            provider
        };
        var file = Path.Combine(dir, $"{DateTime.UtcNow:yyyyMMddHHmmssfff}-{phone}.json");
        await File.WriteAllTextAsync(file, JsonSerializer.Serialize(record, new JsonSerializerOptions { WriteIndented = true }), ct);
        await File.AppendAllTextAsync(Path.Combine(dir, "outbox.log"),
            $"{DateTime.UtcNow:o} [{provider}/{channel}] {phone}: {body}{Environment.NewLine}", ct);
    }

    private static string ToE164(string phone)
    {
        var digits = new string(phone.Where(char.IsDigit).ToArray());
        if (digits.Length == 10) digits = "91" + digits;
        return "+" + digits;
    }

    private static string ToWhatsApp(string phone) => "whatsapp:" + ToE164(phone);
}
