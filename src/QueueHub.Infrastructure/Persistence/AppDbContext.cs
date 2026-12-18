using Microsoft.EntityFrameworkCore;
using QueueHub.Domain.Entities;

namespace QueueHub.Infrastructure.Persistence;

public sealed class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Venue> Venues => Set<Venue>();
    public DbSet<Counter> Counters => Set<Counter>();
    public DbSet<DiningTable> DiningTables => Set<DiningTable>();
    public DbSet<QueueToken> Tokens => Set<QueueToken>();
    public DbSet<StaffUser> StaffUsers => Set<StaffUser>();
    public DbSet<NotificationLog> NotificationLogs => Set<NotificationLog>();
    public DbSet<GuestMessage> GuestMessages => Set<GuestMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Venue>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.Slug).IsUnique();
            e.Property(x => x.Name).HasMaxLength(120);
            e.Property(x => x.Slug).HasMaxLength(80);
            e.Property(x => x.Type).HasMaxLength(40);
            e.Property(x => x.City).HasMaxLength(80);
            e.HasMany(x => x.Counters).WithOne(x => x.Venue).HasForeignKey(x => x.VenueId);
        });

        modelBuilder.Entity<Counter>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).HasMaxLength(80);
            e.Property(x => x.Prefix).HasMaxLength(8);
        });

        modelBuilder.Entity<DiningTable>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.CounterId, x.Name }).IsUnique();
            e.Property(x => x.Name).HasMaxLength(20);
        });

        modelBuilder.Entity<QueueToken>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.CounterId, x.Sequence }).IsUnique();
            e.Property(x => x.TokenNumber).HasMaxLength(20);
            e.Property(x => x.CustomerName).HasMaxLength(80);
            e.Property(x => x.Phone).HasMaxLength(20);
            e.Property(x => x.NotifyChannel).HasMaxLength(20);
            e.Property(x => x.Status).HasMaxLength(20);
            e.Property(x => x.Notes).HasMaxLength(200);
            e.Property(x => x.Preferences).HasMaxLength(120);
            e.Property(x => x.Source).HasMaxLength(20);
            e.HasOne(x => x.Counter).WithMany().HasForeignKey(x => x.CounterId);
        });

        modelBuilder.Entity<GuestMessage>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Direction).HasMaxLength(20);
            e.Property(x => x.Body).HasMaxLength(500);
            e.HasIndex(x => new { x.TokenId, x.SentAtUtc });
        });

        modelBuilder.Entity<StaffUser>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.Email).IsUnique();
            e.Property(x => x.Email).HasMaxLength(256);
            e.Property(x => x.DisplayName).HasMaxLength(100);
            e.Property(x => x.Role).HasMaxLength(40);
            e.HasOne(x => x.Venue).WithMany().HasForeignKey(x => x.VenueId);
        });

        modelBuilder.Entity<NotificationLog>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Channel).HasMaxLength(20);
            e.Property(x => x.Phone).HasMaxLength(20);
            e.Property(x => x.Body).HasMaxLength(800);
            e.Property(x => x.Status).HasMaxLength(20);
            e.Property(x => x.Provider).HasMaxLength(40);
            e.HasIndex(x => x.SentAtUtc);
        });
    }
}
