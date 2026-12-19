using Microsoft.EntityFrameworkCore;
using eventsynс.Domain.Entities;

namespace eventsynс.Domain.Repositories;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<Cost> Costs => Set<Cost>();
    public DbSet<Car> Cars => Set<Car>();
    public DbSet<Item> Items => Set<Item>();
    public DbSet<Activity> Activities => Set<Activity>();
    public DbSet<Event> Events => Set<Event>();
    public DbSet<MetricEntry> MetricEntries => Set<MetricEntry>();
    public DbSet<MetricSurvey> MetricSurveys => Set<MetricSurvey>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(AppDbContext).Assembly);

        modelBuilder.Entity<Event>().HasMany(e => e.MetricEntries).WithOne()
            .HasForeignKey(entry => entry.EventId).OnDelete(DeleteBehavior.Cascade);
        var metrics = modelBuilder.Entity<MetricEntry>();
        metrics.Property(entry => entry.Id).ValueGeneratedNever();
        metrics.HasIndex(entry => new { entry.EventId, entry.Action });
        metrics.HasIndex(entry => new { entry.EventId, entry.UserId })
            .IsUnique().HasFilter($"\"Action\" = {(int)MetricAction.InvitationOpened}");
        modelBuilder.Entity<MetricSurvey>().HasOne<Event>().WithMany()
            .HasForeignKey(survey => survey.EventId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<MetricSurvey>().HasIndex(survey => survey.EventId).IsUnique();
    }
}
