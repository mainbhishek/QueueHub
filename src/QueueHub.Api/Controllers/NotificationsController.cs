using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QueueHub.Application.Queues;

namespace QueueHub.Api.Controllers;

[ApiController, Route("api/notifications"), AllowAnonymous]
public sealed class NotificationsController : ControllerBase
{
    private readonly IQueueService _queue;
    public NotificationsController(IQueueService queue) => _queue = queue;

    [HttpGet("status")]
    public ActionResult<NotificationStatusDto> Status() => Ok(_queue.GetNotificationStatus());
}
