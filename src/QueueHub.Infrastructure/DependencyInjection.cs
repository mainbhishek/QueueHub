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
        services.AddScoped<ITableRepository, TableRepository>();
        services.AddScoped<ITokenRepository, TokenRepository>();
        services.AddScoped<IStaffRepository, StaffRepository>();
        services.AddScoped<INotificationLogRepository, NotificationLogRepository>();
        services.AddScoped<IGuestMessageRepository, GuestMessageRepository>();
        services.AddSingleton<IPasswordHasher, BcryptPasswordHasher>();
        services.AddSingleton<IJwtTokenService, JwtTokenService>();
        services.AddSingleton<IPublicSiteLinks, PublicSiteLinks>();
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

    public static async Task EnsureCatalogAsync(AppDbContext db, IPasswordHasher hasher)
    {
        var dining = await db.Counters.FirstOrDefaultAsync(x => x.Id == Guid.Parse("a1111111-1111-1111-1111-111111111111"));
        if (dining is not null) dining.UsesTables = true;

        var hotelId = Guid.Parse("33333333-3333-3333-3333-333333333333");
        if (!await db.Venues.AnyAsync(x => x.Id == hotelId))
        {
            db.Venues.Add(new Venue
            {
                Id = hotelId,
                Name = "Harbour Hotel",
                Slug = "harbour-hotel",
                Type = VenueTypes.Hotel,
                City = "Pune",
                IsActive = true
            });
        }

        var restaurantCounterId = Guid.Parse("e1111111-1111-1111-1111-111111111111");
        if (!await db.Counters.AnyAsync(x => x.Id == restaurantCounterId))
        {
            db.Counters.Add(new Counter
            {
                Id = restaurantCounterId,
                VenueId = hotelId,
                Name = "Hotel restaurant",
                Prefix = "HRS",
                NextNumber = 1,
                IsOpen = true,
                UsesTables = true
            });
        }

        var receptionId = Guid.Parse("e2222222-2222-2222-2222-222222222222");
        if (!await db.Counters.AnyAsync(x => x.Id == receptionId))
        {
            db.Counters.Add(new Counter
            {
                Id = receptionId,
                VenueId = hotelId,
                Name = "Reception",
                Prefix = "RCP",
                NextNumber = 1,
                IsOpen = true
            });
        }

        if (!await db.StaffUsers.AnyAsync(x => x.Email == "admin@queue.local"))
        {
            db.StaffUsers.Add(new StaffUser
            {
                Id = Guid.Parse("c4444444-4444-4444-4444-444444444444"),
                VenueId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
                Email = "admin@queue.local",
                DisplayName = "QueueHub Admin",
                PasswordHash = hasher.Hash("Admin123!"),
                Role = StaffRoles.Admin
            });
        }

        if (!await db.StaffUsers.AnyAsync(x => x.Email == "harbour@queue.local"))
        {
            db.StaffUsers.Add(new StaffUser
            {
                Id = Guid.Parse("c3333333-3333-3333-3333-333333333333"),
                VenueId = hotelId,
                Email = "harbour@queue.local",
                DisplayName = "Harbour Hotel Host",
                PasswordHash = hasher.Hash("Hotel123!"),
                Role = StaffRoles.Staff
            });
        }

        await db.SaveChangesAsync();
        await EnsureTablesAsync(db, Guid.Parse("11111111-1111-1111-1111-111111111111"), Guid.Parse("a1111111-1111-1111-1111-111111111111"),
        [
            ("d1111111-1111-1111-1111-111111111111", "T1", 2),
            ("d1111111-1111-1111-1111-111111111112", "T2", 2),
            ("d1111111-1111-1111-1111-111111111113", "T3", 4),
            ("d1111111-1111-1111-1111-111111111114", "T4", 4),
            ("d1111111-1111-1111-1111-111111111115", "T5", 6),
            ("d1111111-1111-1111-1111-111111111116", "T6", 8)
        ]);
        await EnsureTablesAsync(db, hotelId, restaurantCounterId,
        [
            ("f1111111-1111-1111-1111-111111111111", "H1", 2),
            ("f1111111-1111-1111-1111-111111111112", "H2", 2),
            ("f1111111-1111-1111-1111-111111111113", "H3", 4),
            ("f1111111-1111-1111-1111-111111111114", "H4", 6),
            ("f1111111-1111-1111-1111-111111111115", "H5", 8)
        ]);
        foreach (var counter in await db.Counters.Where(x => x.UsesTables && x.TurnMinutes < 10).ToListAsync())
            counter.TurnMinutes = 45;
        foreach (var counter in await db.Counters.Where(x => !x.UsesTables && x.TurnMinutes <= 0).ToListAsync())
            counter.TurnMinutes = 4;
        await db.SaveChangesAsync();
        await SeatExistingDiningTokensAsync(db);
    }

    private static async Task EnsureTablesAsync(AppDbContext db, Guid venueId, Guid counterId, (string Id, string Name, int Capacity)[] tables)
    {
        foreach (var table in tables)
        {
            var id = Guid.Parse(table.Id);
            if (await db.DiningTables.AnyAsync(x => x.Id == id)) continue;
            db.DiningTables.Add(new DiningTable
            {
                Id = id,
                VenueId = venueId,
                CounterId = counterId,
                Name = table.Name,
                Capacity = table.Capacity,
                IsOpen = true
            });
        }
        await db.SaveChangesAsync();
    }

    private static async Task SeatExistingDiningTokensAsync(AppDbContext db)
    {
        var tableCounters = await db.Counters.Where(x => x.UsesTables).Select(x => x.Id).ToListAsync();
        var serving = await db.Tokens
            .Where(x => tableCounters.Contains(x.CounterId) && x.Status == TokenStatuses.Serving && x.TableId == null)
            .OrderBy(x => x.Sequence)
            .ToListAsync();
        foreach (var token in serving)
        {
            var table = await db.DiningTables
                .Where(x => x.CounterId == token.CounterId && x.IsOpen && !x.IsCleaning && x.CurrentTokenId == null && x.Capacity >= token.PartySize)
                .OrderBy(x => x.Capacity).ThenBy(x => x.Name)
                .FirstOrDefaultAsync();
            if (table is null) continue;
            token.TableId = table.Id;
            table.CurrentTokenId = token.Id;
        }
        await db.SaveChangesAsync();
    }
}
