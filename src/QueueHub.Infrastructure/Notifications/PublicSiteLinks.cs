using Microsoft.Extensions.Configuration;
using QueueHub.Application.Common.Interfaces;

namespace QueueHub.Infrastructure.Notifications;

public sealed class PublicSiteLinks : IPublicSiteLinks
{
    public PublicSiteLinks(IConfiguration configuration)
    {
        var configured = configuration["PublicWebUrl"];
        SiteBaseUrl = string.IsNullOrWhiteSpace(configured)
            ? "http://localhost:5501"
            : configured.Trim().TrimEnd('/');
    }

    public string SiteBaseUrl { get; }

    public string TokenUrl(Guid tokenId) => $"{SiteBaseUrl}/t/{tokenId}";
}
