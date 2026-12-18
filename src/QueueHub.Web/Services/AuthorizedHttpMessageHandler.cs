namespace QueueHub.Web.Services;

public sealed class AuthorizedHttpMessageHandler : DelegatingHandler
{
    private readonly TokenStore _tokenStore;
    public AuthorizedHttpMessageHandler(TokenStore tokenStore) => _tokenStore = tokenStore;

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var token = await _tokenStore.GetTokenAsync();
        if (!string.IsNullOrWhiteSpace(token))
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        return await base.SendAsync(request, cancellationToken);
    }
}
