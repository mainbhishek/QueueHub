using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Components.Authorization;
using QueueHub.Web.Components;
using QueueHub.Web.Services;

var builder = WebApplication.CreateBuilder(args);
var publicBase = Environment.GetEnvironmentVariable("QUEUEHUB_PUBLIC_WEB_URL");
if (!string.IsNullOrWhiteSpace(publicBase))
    builder.Configuration["PublicBaseUrl"] = publicBase.Trim().TrimEnd('/');

builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.LoginPath = "/staff/login";
        o.AccessDeniedPath = "/staff/login";
    });
builder.Services.AddAuthorization();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<TokenStore>();
builder.Services.AddScoped<JwtAuthStateProvider>();
builder.Services.AddScoped<AuthenticationStateProvider>(sp => sp.GetRequiredService<JwtAuthStateProvider>());
builder.Services.AddScoped<AuthorizedHttpMessageHandler>();
builder.Services.AddScoped<QueueRealtimeService>();

var apiBaseUrl = builder.Configuration["ApiBaseUrl"] ?? "http://localhost:5500/";
builder.Services.AddScoped(sp =>
{
    var authHandler = sp.GetRequiredService<AuthorizedHttpMessageHandler>();
    authHandler.InnerHandler = new HttpClientHandler
    {
        ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
    };
    return new HttpClient(authHandler) { BaseAddress = new Uri(apiBaseUrl) };
});
builder.Services.AddScoped<QueueApiClient>();

var app = builder.Build();
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
if (!app.Environment.IsDevelopment()) app.UseHttpsRedirection();
app.Use(async (context, next) =>
{
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    context.Response.Headers["X-Frame-Options"] = "DENY";
    context.Response.Headers["Referrer-Policy"] = "no-referrer";
    context.Response.Headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";
    await next();
});
app.UseAntiforgery();
app.MapStaticAssets();
app.MapRazorComponents<App>().AddInteractiveServerRenderMode().AllowAnonymous();
app.Run();
