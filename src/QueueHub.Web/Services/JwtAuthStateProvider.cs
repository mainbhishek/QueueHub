using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using QueueHub.Web.Models;

namespace QueueHub.Web.Services;

public sealed class JwtAuthStateProvider : AuthenticationStateProvider
{
    private readonly TokenStore _tokenStore;
    private readonly ClaimsPrincipal _anonymous = new(new ClaimsIdentity());

    public JwtAuthStateProvider(TokenStore tokenStore) => _tokenStore = tokenStore;

    public override async Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        var token = await _tokenStore.GetTokenAsync();
        if (string.IsNullOrWhiteSpace(token)) return new AuthenticationState(_anonymous);

        var principal = CreatePrincipal(token);
        if (principal is null)
        {
            await _tokenStore.ClearAsync();
            return new AuthenticationState(_anonymous);
        }
        return new AuthenticationState(principal);
    }

    public async Task SignInAsync(string token, StaffProfile profile)
    {
        await _tokenStore.SaveAsync(token, profile);
        var principal = CreatePrincipal(token) ?? _anonymous;
        NotifyAuthenticationStateChanged(Task.FromResult(new AuthenticationState(principal)));
    }

    public async Task SignOutAsync()
    {
        await _tokenStore.ClearAsync();
        NotifyAuthenticationStateChanged(Task.FromResult(new AuthenticationState(_anonymous)));
    }

    private static ClaimsPrincipal? CreatePrincipal(string token)
    {
        try
        {
            var handler = new JwtSecurityTokenHandler { MapInboundClaims = false };
            var jwt = handler.ReadJwtToken(token);
            if (jwt.ValidTo < DateTime.UtcNow.AddMinutes(-1))
                return null;

            var claims = jwt.Claims.Select(NormalizeClaim).ToList();
            if (!claims.Any(c => c.Type == ClaimTypes.Role))
            {
                var role = jwt.Claims.FirstOrDefault(c => c.Type is "role" or "roles")?.Value;
                if (!string.IsNullOrWhiteSpace(role))
                    claims.Add(new Claim(ClaimTypes.Role, role));
            }

            var identity = new ClaimsIdentity(claims, authenticationType: "QueueHub",
                nameType: ClaimTypes.Name, roleType: ClaimTypes.Role);
            return new ClaimsPrincipal(identity);
        }
        catch
        {
            return null;
        }
    }

    private static Claim NormalizeClaim(Claim claim) => claim.Type switch
    {
        "role" or "roles" => new Claim(ClaimTypes.Role, claim.Value),
        "unique_name" or "name" => new Claim(ClaimTypes.Name, claim.Value),
        "nameid" or "sub" => new Claim(ClaimTypes.NameIdentifier, claim.Value),
        "email" => new Claim(ClaimTypes.Email, claim.Value),
        _ => claim
    };
}
