using QueueHub.Application.Common.Exceptions;
using QueueHub.Application.Common.Interfaces;
using QueueHub.Application.Queues;

namespace QueueHub.Application.Auth;

public interface IAuthService
{
    Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default);
}

public sealed class AuthService : IAuthService
{
    private readonly IStaffRepository _staff;
    private readonly IVenueRepository _venues;
    private readonly IPasswordHasher _hasher;
    private readonly IJwtTokenService _jwt;

    public AuthService(IStaffRepository staff, IVenueRepository venues, IPasswordHasher hasher, IJwtTokenService jwt)
    {
        _staff = staff;
        _venues = venues;
        _hasher = hasher;
        _jwt = jwt;
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        var user = await _staff.GetByEmailAsync(request.Email.Trim().ToLowerInvariant(), ct)
            ?? throw new UnauthorizedAppException("Invalid email or password.");
        if (!_hasher.Verify(request.Password, user.PasswordHash))
            throw new UnauthorizedAppException("Invalid email or password.");
        var venue = await _venues.GetByIdAsync(user.VenueId, ct);
        return new AuthResponse
        {
            AccessToken = _jwt.CreateToken(user),
            ExpiresAtUtc = DateTime.UtcNow.AddHours(8),
            UserId = user.Id,
            VenueId = user.VenueId,
            Email = user.Email,
            DisplayName = user.DisplayName,
            Role = user.Role,
            VenueName = venue?.Name ?? string.Empty
        };
    }
}
