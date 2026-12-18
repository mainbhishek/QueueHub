using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using QueueHub.Web.Models;

namespace QueueHub.Web.Services;

public sealed class TokenStore
{
    private const string TokenKey = "queuehub.access_token";
    private const string ProfileKey = "queuehub.profile";
    private readonly ProtectedSessionStorage _storage;
    private string? _accessToken;
    private StaffProfile? _profile;

    public TokenStore(ProtectedSessionStorage storage) => _storage = storage;

    public async Task SaveAsync(string token, StaffProfile profile)
    {
        _accessToken = token;
        _profile = profile;
        await _storage.SetAsync(TokenKey, token);
        await _storage.SetAsync(ProfileKey, profile);
    }

    public async Task<string?> GetTokenAsync()
    {
        if (!string.IsNullOrWhiteSpace(_accessToken)) return _accessToken;
        try
        {
            var result = await _storage.GetAsync<string>(TokenKey);
            if (result.Success && !string.IsNullOrWhiteSpace(result.Value))
            {
                _accessToken = result.Value;
                return _accessToken;
            }
        }
        catch { }
        return null;
    }

    public async Task<StaffProfile?> GetProfileAsync()
    {
        if (_profile is not null) return _profile;
        try
        {
            var result = await _storage.GetAsync<StaffProfile>(ProfileKey);
            if (result.Success && result.Value is not null)
            {
                _profile = result.Value;
                return _profile;
            }
        }
        catch { }
        return null;
    }

    public async Task ClearAsync()
    {
        _accessToken = null;
        _profile = null;
        await _storage.DeleteAsync(TokenKey);
        await _storage.DeleteAsync(ProfileKey);
    }
}
