using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QueueHub.Api.Extensions;
using QueueHub.Application.Queues;

namespace QueueHub.Api.Controllers;

[ApiController, Route("api/staff"), Authorize(Roles = "Staff,Admin")]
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

    [HttpGet("counters/{counterId:guid}/tables")]
    public async Task<ActionResult<IReadOnlyList<DiningTableDto>>> Tables(Guid counterId, CancellationToken ct)
        => Ok(await _queue.ListTablesAsync(counterId, User.GetVenueId(), ct));

    [HttpPost("counters/{counterId:guid}/walk-in")]
    public async Task<ActionResult<TokenDto>> WalkIn(Guid counterId, [FromBody] WalkInRequest request, CancellationToken ct)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);
        return Ok(await _queue.WalkInAsync(counterId, request, User.GetVenueId(), ct));
    }

    [HttpPost("counters/{counterId:guid}/reserve")]
    public async Task<ActionResult<TokenDto>> Reserve(Guid counterId, [FromBody] ReserveRequest request, CancellationToken ct)
    {
        request.CounterId = counterId;
        if (!ModelState.IsValid) return ValidationProblem(ModelState);
        return Ok(await _queue.ReserveAsync(request, ct, staffBooking: true, staffVenueId: User.GetVenueId()));
    }

    [HttpGet("counters/{counterId:guid}/report")]
    public async Task<ActionResult<QueueReportDto>> Report(Guid counterId, CancellationToken ct)
        => Ok(await _queue.GetReportAsync(counterId, User.GetVenueId(), ct));

    [HttpGet("guests")]
    public async Task<ActionResult<GuestHistoryDto>> Guest([FromQuery] string phone, CancellationToken ct)
        => Ok(await _queue.GetGuestHistoryAsync(phone, User.GetVenueId(), ct));

    [HttpPost("counters/{counterId:guid}/online-join")]
    public async Task<ActionResult<CounterDto>> OnlineJoin(Guid counterId, [FromBody] OnlineJoinRequest request, CancellationToken ct)
        => Ok(await _queue.SetOnlineJoinAsync(counterId, request.Open, User.GetVenueId(), ct));

    [HttpPost("counters/{counterId:guid}/tables")]
    public async Task<ActionResult<DiningTableDto>> AddTable(Guid counterId, [FromBody] SaveTableRequest request, CancellationToken ct)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);
        return Ok(await _queue.AddTableAsync(counterId, request, User.GetVenueId(), ct));
    }

    [HttpPut("tables/{tableId:guid}")]
    public async Task<ActionResult<DiningTableDto>> UpdateTable(Guid tableId, [FromBody] SaveTableRequest request, CancellationToken ct)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);
        return Ok(await _queue.UpdateTableAsync(tableId, request, User.GetVenueId(), ct));
    }

    [HttpPost("tables/{tableId:guid}/cleaning")]
    public async Task<ActionResult<DiningTableDto>> Cleaning(Guid tableId, [FromBody] OnlineJoinRequest request, CancellationToken ct)
        => Ok(await _queue.SetTableCleaningAsync(tableId, request.Open, User.GetVenueId(), ct));

    [HttpPost("tokens/{tokenId:guid}/party-size")]
    public async Task<ActionResult<TokenDto>> PartySize(Guid tokenId, [FromBody] PartySizeRequest request, CancellationToken ct)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);
        return Ok(await _queue.UpdatePartySizeAsync(tokenId, request.PartySize, User.GetVenueId(), ct));
    }

    [HttpPost("tokens/{tokenId:guid}/seat")]
    public async Task<ActionResult<TokenDto>> Seat(Guid tokenId, [FromBody] SeatPartyRequest? request, CancellationToken ct)
        => Ok(await _queue.SeatAsync(tokenId, request?.TableId, User.GetVenueId(), ct));

    [HttpPost("tokens/{tokenId:guid}/complete")]
    public async Task<ActionResult<TokenDto>> Complete(Guid tokenId, CancellationToken ct)
        => Ok(await _queue.CompleteAsync(tokenId, User.GetVenueId(), ct));

    [HttpPost("tokens/{tokenId:guid}/skip")]
    public async Task<ActionResult<TokenDto>> Skip(Guid tokenId, CancellationToken ct)
        => Ok(await _queue.SkipAsync(tokenId, User.GetVenueId(), ct));

    [HttpPost("tokens/{tokenId:guid}/recall")]
    public async Task<ActionResult<TokenDto>> Recall(Guid tokenId, CancellationToken ct)
        => Ok(await _queue.RecallAsync(tokenId, User.GetVenueId(), ct));

    [HttpPost("tokens/{tokenId:guid}/check-in")]
    public async Task<ActionResult<TokenDto>> CheckIn(Guid tokenId, CancellationToken ct)
        => Ok(await _queue.CheckInAsync(tokenId, User.GetVenueId(), ct));

    [HttpPost("tokens/{tokenId:guid}/no-show")]
    public async Task<ActionResult<TokenDto>> NoShow(Guid tokenId, CancellationToken ct)
        => Ok(await _queue.MarkNoShowAsync(tokenId, User.GetVenueId(), ct));

    [HttpPost("tokens/{tokenId:guid}/notes")]
    public async Task<ActionResult<TokenDto>> Notes(Guid tokenId, [FromBody] NotesRequest request, CancellationToken ct)
        => Ok(await _queue.UpdateNotesAsync(tokenId, request, User.GetVenueId(), ct));

    [HttpGet("tokens/{tokenId:guid}/messages")]
    public async Task<ActionResult<IReadOnlyList<GuestMessageDto>>> Messages(Guid tokenId, CancellationToken ct)
        => Ok(await _queue.ListMessagesAsync(tokenId, User.GetVenueId(), ct));

    [HttpPost("tokens/{tokenId:guid}/messages")]
    public async Task<ActionResult<GuestMessageDto>> SendMessage(Guid tokenId, [FromBody] GuestMessageRequest request, CancellationToken ct)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);
        return Ok(await _queue.SendHostMessageAsync(tokenId, request.Body, User.GetVenueId(), ct));
    }

    [HttpGet("notifications")]
    public async Task<ActionResult<IReadOnlyList<NotificationLogDto>>> Notifications(CancellationToken ct)
        => Ok(await _queue.ListNotificationsAsync(User.GetVenueId(), ct));
}
