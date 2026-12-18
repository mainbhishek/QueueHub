using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using QueueHub.Application.Queues;
using QueueHub.Infrastructure.Notifications;

namespace QueueHub.Api.Controllers;

[ApiController, Route("api/notifications"), AllowAnonymous]
public sealed class NotificationsController : ControllerBase
{
    private readonly IQueueService _queue;
    private readonly TwilioOptions _twilio;

    public NotificationsController(IQueueService queue, IOptions<TwilioOptions> twilio)
    {
        _queue = queue;
        _twilio = twilio.Value;
    }

    [HttpGet("status")]
    public ActionResult<NotificationStatusDto> Status() => Ok(_queue.GetNotificationStatus());

    [HttpPost("inbound")]
    public async Task<IActionResult> Inbound(CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(_twilio.AuthToken))
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new { error = "Phone replies need Twilio keys and a public webhook URL." });

        var form = await Request.ReadFormAsync(ct);
        if (!IsValidTwilioSignature(form))
            return Unauthorized(new { error = "Twilio signature is missing or invalid." });

        var from = form["From"].ToString();
        var body = form["Body"].ToString();
        await _queue.ReceiveInboundAsync(from, body, ct);
        return Content("<Response></Response>", "text/xml");
    }

    private bool IsValidTwilioSignature(IFormCollection form)
    {
        var signature = Request.Headers["X-Twilio-Signature"].ToString();
        if (string.IsNullOrWhiteSpace(signature)) return false;
        var url = $"{Request.Scheme}://{Request.Host}{Request.Path}{Request.QueryString}";
        var payload = new StringBuilder(url);
        foreach (var key in form.Keys.OrderBy(x => x, StringComparer.Ordinal))
            payload.Append(key).Append(form[key]);
        using var hmac = new HMACSHA1(Encoding.UTF8.GetBytes(_twilio.AuthToken));
        var hash = Convert.ToBase64String(hmac.ComputeHash(Encoding.UTF8.GetBytes(payload.ToString())));
        var expected = Encoding.UTF8.GetBytes(hash);
        var actual = Encoding.UTF8.GetBytes(signature);
        return expected.Length == actual.Length && CryptographicOperations.FixedTimeEquals(expected, actual);
    }
}
