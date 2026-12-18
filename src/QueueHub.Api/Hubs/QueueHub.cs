using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using QueueHub.Application.Common.Interfaces;

namespace QueueHub.Api.Hubs;

[AllowAnonymous]
public sealed class QueueLiveHub : Hub
{
    public Task JoinCounter(Guid counterId)
        => Groups.AddToGroupAsync(Context.ConnectionId, CounterGroup(counterId));

    public Task JoinToken(Guid tokenId)
        => Groups.AddToGroupAsync(Context.ConnectionId, TokenGroup(tokenId));

    public Task JoinVenue(Guid venueId)
        => Groups.AddToGroupAsync(Context.ConnectionId, VenueGroup(venueId));

    public static string CounterGroup(Guid id) => $"counter:{id}";
    public static string TokenGroup(Guid id) => $"token:{id}";
    public static string VenueGroup(Guid id) => $"venue:{id}";
}

public sealed class SignalRQueueRealtime : IQueueRealtime
{
    private readonly IHubContext<QueueLiveHub> _hub;
    public SignalRQueueRealtime(IHubContext<QueueLiveHub> hub) => _hub = hub;

    public async Task BroadcastCounterAsync(Guid counterId, CancellationToken ct = default)
    {
        await _hub.Clients.Group(QueueLiveHub.CounterGroup(counterId))
            .SendAsync("queueChanged", counterId, ct);
        await _hub.Clients.All.SendAsync("queuePulse", counterId, ct);
    }

    public Task NotifyTokenAsync(Guid tokenId, object payload, CancellationToken ct = default)
        => _hub.Clients.Group(QueueLiveHub.TokenGroup(tokenId)).SendAsync("tokenUpdated", payload, ct);
}
