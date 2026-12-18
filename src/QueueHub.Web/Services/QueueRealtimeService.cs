using Microsoft.AspNetCore.SignalR.Client;
using QueueHub.Web.Models;

namespace QueueHub.Web.Services;

public sealed class QueueRealtimeService : IAsyncDisposable
{
    private readonly string _hubUrl;
    private HubConnection? _connection;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private bool _wired;

    public event Func<Guid, Task>? QueueChanged;
    public event Func<TokenDto, Task>? TokenUpdated;

    public QueueRealtimeService(IConfiguration config)
    {
        var api = config["ApiBaseUrl"] ?? "http://localhost:5500/";
        _hubUrl = api.TrimEnd('/') + "/hubs/queue";
    }

    public async Task EnsureConnectedAsync()
    {
        await _gate.WaitAsync();
        try
        {
            if (_connection is { State: HubConnectionState.Connected }) return;
            _connection ??= new HubConnectionBuilder()
                .WithUrl(_hubUrl)
                .WithAutomaticReconnect()
                .Build();

            if (!_wired)
            {
                _connection.On<Guid>("queueChanged", async id =>
                {
                    if (QueueChanged is not null) await QueueChanged.Invoke(id);
                });
                _connection.On<Guid>("queuePulse", async id =>
                {
                    if (QueueChanged is not null) await QueueChanged.Invoke(id);
                });
                _connection.On<TokenDto>("tokenUpdated", async token =>
                {
                    if (TokenUpdated is not null) await TokenUpdated.Invoke(token);
                });
                _wired = true;
            }

            if (_connection.State == HubConnectionState.Disconnected)
                await _connection.StartAsync();
        }
        finally { _gate.Release(); }
    }

    public async Task JoinCounterAsync(Guid counterId)
    {
        await EnsureConnectedAsync();
        if (_connection is not null)
            await _connection.InvokeAsync("JoinCounter", counterId);
    }

    public async Task JoinTokenAsync(Guid tokenId)
    {
        await EnsureConnectedAsync();
        if (_connection is not null)
            await _connection.InvokeAsync("JoinToken", tokenId);
    }

    public async Task JoinVenueAsync(Guid venueId)
    {
        await EnsureConnectedAsync();
        if (_connection is not null)
            await _connection.InvokeAsync("JoinVenue", venueId);
    }

    public async ValueTask DisposeAsync()
    {
        if (_connection is not null)
            await _connection.DisposeAsync();
        _gate.Dispose();
    }
}
