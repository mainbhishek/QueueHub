using System.Net.Http.Json;
using System.Text.Json;
using QueueHub.Web.Models;

namespace QueueHub.Web.Services;

public sealed class QueueApiClient
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };
    private readonly HttpClient _http;
    public QueueApiClient(HttpClient http) => _http = http;

    public Task<AuthResponseDto> LoginAsync(LoginFormModel m) =>
        SendAsync<AuthResponseDto>(() => _http.PostAsJsonAsync("api/auth/login", new { m.Email, m.Password }));

    public async Task<IReadOnlyList<VenueDto>> GetVenuesAsync() =>
        await SendAsync<List<VenueDto>>(() => _http.GetAsync("api/venues"));

    public Task<VenueDto> GetVenueAsync(string slug) =>
        SendAsync<VenueDto>(() => _http.GetAsync($"api/venues/{Uri.EscapeDataString(slug)}"));

    public Task<TokenDto> IssueTokenAsync(JoinFormModel m) =>
        SendAsync<TokenDto>(() => _http.PostAsJsonAsync("api/tokens", new
        {
            m.CounterId,
            m.CustomerName,
            m.Phone,
            m.NotifyChannel
        }));

    public Task<TokenDto> GetTokenAsync(Guid id) =>
        SendAsync<TokenDto>(() => _http.GetAsync($"api/tokens/{id}"));

    public Task<TokenLookupResult> LookupTokenAsync(string tokenNumber, string phone) =>
        SendAsync<TokenLookupResult>(() => _http.PostAsJsonAsync("api/tokens/lookup", new { tokenNumber, phone }));

    public async Task<IReadOnlyList<NotificationLogDto>> GetTokenNotificationsAsync(Guid id) =>
        await SendAsync<List<NotificationLogDto>>(() => _http.GetAsync($"api/tokens/{id}/notifications"));

    public Task<NotificationStatusDto> GetNotificationStatusAsync() =>
        SendAsync<NotificationStatusDto>(() => _http.GetAsync("api/notifications/status"));

    public Task<TokenDto> CancelTokenAsync(Guid id) =>
        SendAsync<TokenDto>(() => _http.PostAsync($"api/tokens/{id}/cancel", null));

    public Task<DisplayBoardDto> GetBoardAsync(Guid counterId) =>
        SendAsync<DisplayBoardDto>(() => _http.GetAsync($"api/boards/{counterId}"));

    public async Task<IReadOnlyList<TokenDto>> GetActiveAsync(Guid counterId) =>
        await SendAsync<List<TokenDto>>(() => _http.GetAsync($"api/staff/counters/{counterId}"));

    public Task<TokenDto?> CallNextAsync(Guid counterId) =>
        SendNullableAsync<TokenDto>(() => _http.PostAsync($"api/staff/counters/{counterId}/call-next", null));

    public Task<TokenDto> CompleteAsync(Guid tokenId) =>
        SendAsync<TokenDto>(() => _http.PostAsync($"api/staff/tokens/{tokenId}/complete", null));

    public Task<TokenDto> SkipAsync(Guid tokenId) =>
        SendAsync<TokenDto>(() => _http.PostAsync($"api/staff/tokens/{tokenId}/skip", null));

    public Task<TokenDto> RecallAsync(Guid tokenId) =>
        SendAsync<TokenDto>(() => _http.PostAsync($"api/staff/tokens/{tokenId}/recall", null));

    public async Task<IReadOnlyList<NotificationLogDto>> GetNotificationsAsync() =>
        await SendAsync<List<NotificationLogDto>>(() => _http.GetAsync("api/staff/notifications"));

    private async Task<T> SendAsync<T>(Func<Task<HttpResponseMessage>> send)
    {
        var response = await send();
        var body = await response.Content.ReadAsStringAsync();
        if (!response.IsSuccessStatusCode)
            throw new ApiClientException((int)response.StatusCode, ExtractError(body, response.ReasonPhrase));
        var data = JsonSerializer.Deserialize<T>(body, JsonOptions);
        if (data is null) throw new ApiClientException(500, "Empty API response.");
        return data;
    }

    private async Task<T?> SendNullableAsync<T>(Func<Task<HttpResponseMessage>> send) where T : class
    {
        var response = await send();
        var body = await response.Content.ReadAsStringAsync();
        if (!response.IsSuccessStatusCode)
            throw new ApiClientException((int)response.StatusCode, ExtractError(body, response.ReasonPhrase));
        if (string.IsNullOrWhiteSpace(body) || body == "null") return null;
        return JsonSerializer.Deserialize<T>(body, JsonOptions);
    }

    private static string ExtractError(string body, string? fallback)
    {
        try
        {
            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.TryGetProperty("error", out var err)) return err.GetString() ?? fallback ?? "Request failed.";
            if (doc.RootElement.TryGetProperty("errors", out var errors) && errors.ValueKind == JsonValueKind.Object)
            {
                var messages = errors.EnumerateObject()
                    .SelectMany(p => p.Value.ValueKind == JsonValueKind.Array
                        ? p.Value.EnumerateArray().Select(v => v.GetString())
                        : new[] { p.Value.GetString() })
                    .Where(v => !string.IsNullOrWhiteSpace(v));
                var joined = string.Join(" ", messages);
                if (!string.IsNullOrWhiteSpace(joined)) return joined;
            }
            if (doc.RootElement.TryGetProperty("title", out var title)) return title.GetString() ?? fallback ?? "Request failed.";
        }
        catch { }
        return string.IsNullOrWhiteSpace(body) ? (fallback ?? "Request failed.") : body;
    }
}
