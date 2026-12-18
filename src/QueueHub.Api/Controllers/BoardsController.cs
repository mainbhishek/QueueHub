using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QueueHub.Application.Queues;

namespace QueueHub.Api.Controllers;

[ApiController, Route("api/boards"), AllowAnonymous]
public sealed class BoardsController : ControllerBase
{
    private readonly IQueueService _queue;
    public BoardsController(IQueueService queue) => _queue = queue;

    [HttpGet("{counterId:guid}")]
    public async Task<ActionResult<DisplayBoardDto>> Get(Guid counterId, CancellationToken ct)
        => Ok(await _queue.GetBoardAsync(counterId, ct));

    [HttpGet("{counterId:guid}/quote")]
    public async Task<ActionResult<WaitQuoteDto>> Quote(Guid counterId, [FromQuery] int partySize, CancellationToken ct)
        => Ok(await _queue.QuoteWaitAsync(counterId, partySize <= 0 ? 2 : partySize, ct));
}
