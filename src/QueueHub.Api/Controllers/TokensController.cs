using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using QueueHub.Application.Queues;

namespace QueueHub.Api.Controllers;

[ApiController, Route("api/tokens"), AllowAnonymous]
public sealed class TokensController : ControllerBase
{
    private readonly IQueueService _queue;
    public TokensController(IQueueService queue) => _queue = queue;

    [HttpPost]
    [EnableRateLimiting("public-write")]
    public async Task<ActionResult<TokenDto>> Issue([FromBody] IssueTokenRequest request, CancellationToken ct)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);
        var token = request.FromKiosk
            ? await _queue.IssueAsync(request, ct, staffWalkIn: false, autoSeat: false, onSite: true)
            : await _queue.IssueAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = token.Id }, token);
    }

    [HttpPost("reserve")]
    [EnableRateLimiting("public-write")]
    public async Task<ActionResult<TokenDto>> Reserve([FromBody] ReserveRequest request, CancellationToken ct)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);
        var token = await _queue.ReserveAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = token.Id }, token);
    }

    [HttpPost("kiosk-check-in")]
    [EnableRateLimiting("public-write")]
    public async Task<ActionResult<TokenDto>> KioskCheckIn([FromBody] KioskCheckInRequest request, CancellationToken ct)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);
        return Ok(await _queue.KioskCheckInAsync(request, ct));
    }

    [HttpGet("{id:guid}/messages")]
    public async Task<ActionResult<IReadOnlyList<GuestMessageDto>>> Messages(Guid id, CancellationToken ct)
        => Ok(await _queue.ListMessagesAsync(id, null, ct));

    [HttpPost("{id:guid}/messages")]
    [EnableRateLimiting("public-write")]
    public async Task<ActionResult<GuestMessageDto>> SendMessage(Guid id, [FromBody] GuestMessageRequest request, CancellationToken ct)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);
        return Ok(await _queue.SendGuestMessageAsync(id, request.Body, ct));
    }

    [HttpPost("lookup")]
    [EnableRateLimiting("sensitive")]
    public async Task<ActionResult<TokenLookupResult>> Lookup([FromBody] TokenLookupRequest request, CancellationToken ct)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);
        return Ok(await _queue.LookupAsync(request, ct));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<TokenDto>> Get(Guid id, CancellationToken ct)
        => Ok(await _queue.GetTokenAsync(id, ct));

    [HttpGet("{id:guid}/notifications")]
    public async Task<ActionResult<IReadOnlyList<NotificationLogDto>>> Notifications(Guid id, CancellationToken ct)
        => Ok(await _queue.ListTokenNotificationsAsync(id, ct));

    [HttpPost("{id:guid}/cancel")]
    [EnableRateLimiting("public-write")]
    public async Task<ActionResult<TokenDto>> Cancel(Guid id, CancellationToken ct)
        => Ok(await _queue.CancelAsync(id, ct));
}
