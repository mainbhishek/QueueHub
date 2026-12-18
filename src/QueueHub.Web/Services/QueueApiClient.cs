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
            m.NotifyChannel,
            m.PartySize,
            m.Notes,
            m.Preferences,
            FromKiosk = false
        }));

    public Task<TokenDto> KioskIssueAsync(JoinFormModel m) =>
        SendAsync<TokenDto>(() => _http.PostAsJsonAsync("api/tokens", new
        {
            m.CounterId,
            m.CustomerName,
            m.Phone,
            m.NotifyChannel,
            m.PartySize,
            m.Notes,
            m.Preferences,
            FromKiosk = true
        }));

    public Task<TokenDto> ReserveAsync(JoinFormModel m) =>
        SendAsync<TokenDto>(() => _http.PostAsJsonAsync("api/tokens/reserve", new
        {
            m.CounterId,
            m.CustomerName,
            m.Phone,
            m.NotifyChannel,
            m.PartySize,
            m.Notes,
            m.Preferences,
            ReservedForUtc = ToUtc(m.ReservedForLocal)
        }));

    public Task<TokenDto> KioskCheckInAsync(string slug, string phone) =>
        SendAsync<TokenDto>(() => _http.PostAsJsonAsync("api/tokens/kiosk-check-in", new { venueSlug = slug, phone }));

    public async Task<IReadOnlyList<GuestMessageDto>> GetGuestMessagesAsync(Guid id) =>
        await SendAsync<List<GuestMessageDto>>(() => _http.GetAsync($"api/tokens/{id}/messages"));

    public Task<GuestMessageDto> SendGuestMessageAsync(Guid id, string body) =>
        SendAsync<GuestMessageDto>(() => _http.PostAsJsonAsync($"api/tokens/{id}/messages", new { body }));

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

    public Task<WaitQuoteDto> GetQuoteAsync(Guid counterId, int partySize) =>
        SendAsync<WaitQuoteDto>(() => _http.GetAsync($"api/boards/{counterId}/quote?partySize={partySize}"));

    public async Task<IReadOnlyList<TokenDto>> GetActiveAsync(Guid counterId) =>
        await SendAsync<List<TokenDto>>(() => _http.GetAsync($"api/staff/counters/{counterId}"));

    public Task<TokenDto?> CallNextAsync(Guid counterId) =>
        SendNullableAsync<TokenDto>(() => _http.PostAsync($"api/staff/counters/{counterId}/call-next", null));

    public async Task<IReadOnlyList<DiningTableDto>> GetTablesAsync(Guid counterId) =>
        await SendAsync<List<DiningTableDto>>(() => _http.GetAsync($"api/staff/counters/{counterId}/tables"));

    public Task<TokenDto> WalkInAsync(Guid counterId, WalkInFormModel form) =>
        SendAsync<TokenDto>(() => _http.PostAsJsonAsync($"api/staff/counters/{counterId}/walk-in", new
        {
            form.CustomerName,
            form.Phone,
            form.NotifyChannel,
            form.PartySize,
            form.Notes,
            form.Preferences
        }));

    public Task<TokenDto> StaffReserveAsync(Guid counterId, WalkInFormModel form) =>
        SendAsync<TokenDto>(() => _http.PostAsJsonAsync($"api/staff/counters/{counterId}/reserve", new
        {
            CounterId = counterId,
            form.CustomerName,
            form.Phone,
            form.NotifyChannel,
            form.PartySize,
            form.Notes,
            form.Preferences,
            ReservedForUtc = ToUtc(form.ReservedForLocal)
        }));

    public Task<QueueReportDto> GetReportAsync(Guid counterId) =>
        SendAsync<QueueReportDto>(() => _http.GetAsync($"api/staff/counters/{counterId}/report"));

    public Task<GuestHistoryDto> GetGuestHistoryAsync(string phone) =>
        SendAsync<GuestHistoryDto>(() => _http.GetAsync($"api/staff/guests?phone={Uri.EscapeDataString(phone)}"));

    public Task<TokenDto> CheckInAsync(Guid tokenId) =>
        SendAsync<TokenDto>(() => _http.PostAsync($"api/staff/tokens/{tokenId}/check-in", null));

    public Task<TokenDto> NoShowAsync(Guid tokenId) =>
        SendAsync<TokenDto>(() => _http.PostAsync($"api/staff/tokens/{tokenId}/no-show", null));

    public Task<TokenDto> UpdateNotesAsync(Guid tokenId, string notes, string preferences) =>
        SendAsync<TokenDto>(() => _http.PostAsJsonAsync($"api/staff/tokens/{tokenId}/notes", new { notes, preferences }));

    public async Task<IReadOnlyList<GuestMessageDto>> GetStaffMessagesAsync(Guid tokenId) =>
        await SendAsync<List<GuestMessageDto>>(() => _http.GetAsync($"api/staff/tokens/{tokenId}/messages"));

    public Task<GuestMessageDto> SendHostMessageAsync(Guid tokenId, string body) =>
        SendAsync<GuestMessageDto>(() => _http.PostAsJsonAsync($"api/staff/tokens/{tokenId}/messages", new { body }));

    public async Task<IReadOnlyList<VenueDto>> GetAdminVenuesAsync() =>
        await SendAsync<List<VenueDto>>(() => _http.GetAsync("api/admin/venues"));

    public Task<VenueDto> CreateVenueAsync(VenueSetupModel model) =>
        SendAsync<VenueDto>(() => _http.PostAsJsonAsync("api/admin/venues", new { model.Name, model.Type, model.City }));

    public Task<CounterDto> CreateCounterAsync(Guid venueId, VenueSetupModel model) =>
        SendAsync<CounterDto>(() => _http.PostAsJsonAsync($"api/admin/venues/{venueId}/counters", new
        {
            Name = model.CounterName,
            model.Prefix,
            model.UsesTables,
            TurnMinutes = model.UsesTables ? 45 : 4
        }));

    public Task<AuthResponseDto> CreateStaffAsync(Guid venueId, VenueSetupModel model) =>
        SendAsync<AuthResponseDto>(() => _http.PostAsJsonAsync($"api/admin/venues/{venueId}/staff", new
        {
            Email = model.StaffEmail,
            Password = model.StaffPassword,
            DisplayName = model.StaffName
        }));

    private static DateTime ToUtc(DateTime local)
    {
        if (local == default)
            throw new ApiClientException(400, "Choose a reservation time.");
        return DateTime.SpecifyKind(local, DateTimeKind.Local).ToUniversalTime();
    }

    public Task<CounterDto> SetOnlineJoinAsync(Guid counterId, bool open) =>
        SendAsync<CounterDto>(() => _http.PostAsJsonAsync($"api/staff/counters/{counterId}/online-join", new { open }));

    public Task<DiningTableDto> AddTableAsync(Guid counterId, string name, int capacity) =>
        SendAsync<DiningTableDto>(() => _http.PostAsJsonAsync($"api/staff/counters/{counterId}/tables", new { name, capacity, isOpen = true }));

    public Task<DiningTableDto> UpdateTableAsync(Guid tableId, string name, int capacity, bool isOpen) =>
        SendAsync<DiningTableDto>(() => _http.PutAsJsonAsync($"api/staff/tables/{tableId}", new { name, capacity, isOpen }));

    public Task<DiningTableDto> SetTableCleaningAsync(Guid tableId, bool cleaning) =>
        SendAsync<DiningTableDto>(() => _http.PostAsJsonAsync($"api/staff/tables/{tableId}/cleaning", new { open = cleaning }));

    public Task<TokenDto> UpdatePartySizeAsync(Guid tokenId, int partySize) =>
        SendAsync<TokenDto>(() => _http.PostAsJsonAsync($"api/staff/tokens/{tokenId}/party-size", new { partySize }));

    public Task<TokenDto> SeatAsync(Guid tokenId, Guid? tableId = null) =>
        SendAsync<TokenDto>(() => _http.PostAsJsonAsync($"api/staff/tokens/{tokenId}/seat", new { tableId }));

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
