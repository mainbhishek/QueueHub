using System.Security.Claims;
using QueueHub.Application.Common.Exceptions;

namespace QueueHub.Api.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static Guid GetUserId(this ClaimsPrincipal user)
    {
        var raw = user.FindFirstValue("nameid")
            ?? user.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? user.FindFirstValue("sub");
        if (!Guid.TryParse(raw, out var id))
            throw new UnauthorizedAppException("Authenticated user id is missing.");
        return id;
    }

    public static Guid GetVenueId(this ClaimsPrincipal user)
    {
        var raw = user.FindFirstValue("venue_id");
        if (!Guid.TryParse(raw, out var id))
            throw new UnauthorizedAppException("Staff venue is missing.");
        return id;
    }
}
