using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using QueueHub.Api.Hubs;
using QueueHub.Api.Middleware;
using QueueHub.Application;
using QueueHub.Application.Common.Interfaces;
using QueueHub.Infrastructure;
using QueueHub.Infrastructure.Persistence;
using QueueHub.Infrastructure.Security;

var builder = WebApplication.CreateBuilder(args);
ApplyDeliveryEnvironment(builder.Configuration);
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddSignalR();
builder.Services.AddScoped<IQueueRealtime, SignalRQueueRealtime>();
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "QueueHub API",
        Version = "v1",
        Description = "Realtime token queues for restaurants and hospitals, with WhatsApp/SMS alerts."
    });
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Paste JWT access token."
    });
    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = []
    });
});

var jwt = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>()
    ?? throw new InvalidOperationException("Jwt configuration is missing.");
if (string.IsNullOrWhiteSpace(jwt.Key) || jwt.Key.Length < 32)
    throw new InvalidOperationException("Jwt:Key must be at least 32 characters.");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
{
    options.MapInboundClaims = false;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateIssuerSigningKey = true,
        ValidateLifetime = true,
        ValidIssuer = jwt.Issuer,
        ValidAudience = jwt.Audience,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
        ClockSkew = TimeSpan.FromMinutes(1),
        RoleClaimType = "role",
        NameClaimType = "unique_name"
    };
});
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("sensitive", context => RateLimitPartition.GetFixedWindowLimiter(
        ClientKey(context),
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 12, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
    options.AddPolicy("public-write", context => RateLimitPartition.GetFixedWindowLimiter(
        ClientKey(context),
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 30, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
});
builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});
var webOrigins = new List<string> { "https://localhost:7501", "http://localhost:5501" };
var publicWebUrl = builder.Configuration["PublicWebUrl"];
if (!string.IsNullOrWhiteSpace(publicWebUrl))
    webOrigins.Add(publicWebUrl.Trim().TrimEnd('/'));
builder.Services.AddCors(o => o.AddPolicy("BlazorClient", p =>
    p.WithOrigins(webOrigins.Distinct(StringComparer.OrdinalIgnoreCase).ToArray())
        .AllowAnyHeader().AllowAnyMethod().AllowCredentials()));

var app = builder.Build();
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
    await db.Database.EnsureCreatedAsync();
    await QueueHub.Infrastructure.Persistence.SchemaPatch.ApplyAsync(db);
    await QueueHub.Infrastructure.DependencyInjection.SeedAsync(db, hasher);
    await QueueHub.Infrastructure.DependencyInjection.EnsureCatalogAsync(db, hasher);
}

app.UseMiddleware<ExceptionHandlingMiddleware>();
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
if (!app.Environment.IsDevelopment()) app.UseHttpsRedirection();
app.Use(async (context, next) =>
{
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    context.Response.Headers["X-Frame-Options"] = "DENY";
    context.Response.Headers["Referrer-Policy"] = "no-referrer";
    context.Response.Headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";
    await next();
});
app.UseCors("BlazorClient");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapHub<QueueLiveHub>("/hubs/queue").AllowAnonymous();
app.MapGet("/", () => Results.Redirect("/swagger")).AllowAnonymous();
app.Run();

static string ClientKey(HttpContext context) =>
    context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

static void ApplyDeliveryEnvironment(ConfigurationManager configuration)
{
    void Map(string envName, string key)
    {
        var value = Environment.GetEnvironmentVariable(envName);
        if (!string.IsNullOrWhiteSpace(value)) configuration[key] = value;
    }

    Map("TWILIO_ACCOUNT_SID", "Twilio:AccountSid");
    Map("TWILIO_AUTH_TOKEN", "Twilio:AuthToken");
    Map("TWILIO_WHATSAPP_FROM", "Twilio:WhatsAppFrom");
    Map("TWILIO_SMS_FROM", "Twilio:SmsFrom");
    Map("QUEUEHUB_PUBLIC_WEB_URL", "PublicWebUrl");
}

public partial class Program;
