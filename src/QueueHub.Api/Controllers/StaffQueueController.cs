using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QueueHub.Api.Extensions;
using QueueHub.Application.Queues;

namespace QueueHub.Api.Controllers;

[ApiController, Route("api/staff"), Authorize(Roles = "Staff")]
public sealed class StaffQueueController : ControllerBase
{
    private readonly IQueueService _queue;
    public StaffQueueController(IQueueService queue) => _queue = queue;

    [HttpGet("counters/{counterId:guid}")]
    public async Task<ActionResult<IReadOnlyList<TokenDto>>> Active(Guid counterId, CancellationToken ct)
        => Ok(await _queue.ListActiveAsync(counterId, User.GetVenueId(), ct));

    [HttpPost("counters/{counterId:guid}/call-next")]
    public async Task<ActionResult<TokenDto?>> CallNext(Guid counterId, CancellationToken ct)
        => Ok(await _queue.CallNextAsync(counterId, User.GetVenueId(), ct));

    [HttpPost("tokens/{tokenId:guid}/complete")]
    public async Task<ActionResult<TokenDto>> Complete(Guid tokenId, CancellationToken ct)
        => Ok(await _queue.CompleteAsync(tokenId, User.GetVenueId(), ct));

    [HttpPost("tokens/{tokenId:guid}/skip")]
    public async Task<ActionResult<TokenDto>> Skip(Guid tokenId, CancellationToken ct)
        => Ok(await _queue.SkipAsync(tokenId, User.GetVenueId(), ct));

    [HttpPost("tokens/{tokenId:guid}/recall")]
    public async Task<ActionResult<TokenDto>> Recall(Guid tokenId, CancellationToken ct)
        => Ok(await _queue.RecallAsync(tokenId, User.GetVenueId(), ct));

    [HttpGet("notifications")]
    public async Task<ActionResult<IReadOnlyList<NotificationLogDto>>> Notifications(CancellationToken ct)
        => Ok(await _queue.ListNotificationsAsync(User.GetVenueId(), ct));
}
