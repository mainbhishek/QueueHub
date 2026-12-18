using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QueueHub.Application.Queues;

namespace QueueHub.Api.Controllers;

[ApiController, Route("api/tokens"), AllowAnonymous]
public sealed class TokensController : ControllerBase
{
    private readonly IQueueService _queue;
    public TokensController(IQueueService queue) => _queue = queue;

    [HttpPost]
    public async Task<ActionResult<TokenDto>> Issue([FromBody] IssueTokenRequest request, CancellationToken ct)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);
        var token = await _queue.IssueAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = token.Id }, token);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<TokenDto>> Get(Guid id, CancellationToken ct)
        => Ok(await _queue.GetTokenAsync(id, ct));

    [HttpGet("{id:guid}/notifications")]
    public async Task<ActionResult<IReadOnlyList<NotificationLogDto>>> Notifications(Guid id, CancellationToken ct)
        => Ok(await _queue.ListTokenNotificationsAsync(id, ct));

    [HttpPost("{id:guid}/cancel")]
    public async Task<ActionResult<TokenDto>> Cancel(Guid id, CancellationToken ct)
        => Ok(await _queue.CancelAsync(id, ct));
}
