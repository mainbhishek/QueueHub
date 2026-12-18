using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using QueueHub.Application.Common.Interfaces;
using QueueHub.Domain.Entities;
using QueueHub.Infrastructure.Notifications;
using QueueHub.Infrastructure.Persistence;
using QueueHub.Infrastructure.Persistence.Repositories;
using QueueHub.Infrastructure.Security;

namespace QueueHub.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        services.Configure<TwilioOptions>(configuration.GetSection(TwilioOptions.SectionName));
        services.Configure<NotificationOptions>(configuration.GetSection(NotificationOptions.SectionName));
        services.AddDbContext<AppDbContext>(o =>
            o.UseSqlite(configuration.GetConnectionString("Default") ?? "Data Source=queuehub.db"));
        services.AddScoped<IVenueRepository, VenueRepository>();
        services.AddScoped<ICounterRepository, CounterRepository>();
        services.AddScoped<ITokenRepository, TokenRepository>();
        services.AddScoped<IStaffRepository, StaffRepository>();
        services.AddScoped<INotificationLogRepository, NotificationLogRepository>();
        services.AddSingleton<IPasswordHasher, BcryptPasswordHasher>();
        services.AddSingleton<IJwtTokenService, JwtTokenService>();
        services.AddHttpClient("twilio");
        services.AddScoped<INotificationSender, CompositeNotificationSender>();
        services.AddScoped<INotificationStatus>(sp => (CompositeNotificationSender)sp.GetRequiredService<INotificationSender>());
        return services;
    }

    public static async Task SeedAsync(AppDbContext db, IPasswordHasher hasher)
    {
        if (await db.Venues.AnyAsync()) return;

        var restaurant = new Venue
        {
            Id = Guid.Parse("11111111-1111-1111-1111-111111111111"),
            Name = "Spice Garden Restaurant",
            Slug = "spice-garden",
            Type = VenueTypes.Restaurant,
            City = "Pune",
            IsActive = true
        };
        var hospital = new Venue
        {
            Id = Guid.Parse("22222222-2222-2222-2222-222222222222"),
            Name = "CityCare Hospital",
            Slug = "citycare",
            Type = VenueTypes.Hospital,
            City = "Pune",
            IsActive = true
        };
        db.Venues.AddRange(restaurant, hospital);

        db.Counters.AddRange(
            new Counter { Id = Guid.Parse("a1111111-1111-1111-1111-111111111111"), VenueId = restaurant.Id, Name = "Dining hall", Prefix = "DIN", NextNumber = 1, IsOpen = true },
            new Counter { Id = Guid.Parse("a2222222-2222-2222-2222-222222222222"), VenueId = restaurant.Id, Name = "Takeaway", Prefix = "TKW", NextNumber = 1, IsOpen = true },
            new Counter { Id = Guid.Parse("b1111111-1111-1111-1111-111111111111"), VenueId = hospital.Id, Name = "OPD desk", Prefix = "OPD", NextNumber = 1, IsOpen = true },
            new Counter { Id = Guid.Parse("b2222222-2222-2222-2222-222222222222"), VenueId = hospital.Id, Name = "Lab collection", Prefix = "LAB", NextNumber = 1, IsOpen = true });

        db.StaffUsers.AddRange(
            new StaffUser
            {
                Id = Guid.Parse("c1111111-1111-1111-1111-111111111111"),
                VenueId = restaurant.Id,
                Email = "spice@queue.local",
                DisplayName = "Spice Garden Host",
                PasswordHash = hasher.Hash("Spice123!"),
                Role = StaffRoles.Staff
            },
            new StaffUser
            {
                Id = Guid.Parse("c2222222-2222-2222-2222-222222222222"),
                VenueId = hospital.Id,
                Email = "citycare@queue.local",
                DisplayName = "CityCare Desk",
                PasswordHash = hasher.Hash("Care123!"),
                Role = StaffRoles.Staff
            });

        await db.SaveChangesAsync();
    }
}
