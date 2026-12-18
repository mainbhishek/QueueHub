using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QueueHub.Application.Queues;

namespace QueueHub.Api.Controllers;

[ApiController, Route("api/venues"), AllowAnonymous]
public sealed class VenuesController : ControllerBase
{
    private readonly IQueueService _queue;
    public VenuesController(IQueueService queue) => _queue = queue;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<VenueDto>>> List(CancellationToken ct)
        => Ok(await _queue.ListVenuesAsync(ct));

    [HttpGet("{slug}")]
    public async Task<ActionResult<VenueDto>> Get(string slug, CancellationToken ct)
        => Ok(await _queue.GetVenueAsync(slug, ct));
}
