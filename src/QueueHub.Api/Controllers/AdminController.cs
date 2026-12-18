using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QueueHub.Application.Queues;

namespace QueueHub.Api.Controllers;

[ApiController, Route("api/admin"), Authorize(Roles = "Admin")]
public sealed class AdminController : ControllerBase
{
    private readonly IQueueService _queue;
    public AdminController(IQueueService queue) => _queue = queue;

    [HttpGet("venues")]
    public async Task<ActionResult<IReadOnlyList<VenueDto>>> Venues(CancellationToken ct)
        => Ok(await _queue.ListVenuesAsync(ct));

    [HttpPost("venues")]
    public async Task<ActionResult<VenueDto>> CreateVenue([FromBody] CreateVenueRequest request, CancellationToken ct)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);
        return Ok(await _queue.CreateVenueAsync(request, ct));
    }

    [HttpPost("venues/{venueId:guid}/counters")]
    public async Task<ActionResult<CounterDto>> CreateCounter(Guid venueId, [FromBody] CreateCounterRequest request, CancellationToken ct)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);
        return Ok(await _queue.CreateCounterAsync(venueId, request, ct));
    }

    [HttpPost("venues/{venueId:guid}/staff")]
    public async Task<ActionResult<AuthResponse>> CreateStaff(Guid venueId, [FromBody] CreateStaffRequest request, CancellationToken ct)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);
        return Ok(await _queue.CreateStaffAsync(venueId, request, ct));
    }
}
