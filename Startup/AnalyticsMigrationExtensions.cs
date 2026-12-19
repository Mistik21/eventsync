using eventsynс.Domain.Repositories;
using eventsynс.PostgresMigrations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;

namespace eventsynс.Startup;

internal static class AnalyticsMigrationExtensions
{
    internal static async Task ApplyAnalyticsMigrationAsync(this WebApplication app)
    {
        if (!app.Configuration.GetValue<bool>("Analytics:ApplyMigrationOnStartup"))
            return;

        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var state = app.Services.GetRequiredService<AnalyticsMigrationState>();
        state.Phase = "read_history";
        try
        {
            var migrations = db.Database.GetMigrations().ToArray();
            var index = Array.FindIndex(migrations, id => id.EndsWith("_" + nameof(AddProductAnalytics), StringComparison.Ordinal));
            if (index < 1)
            {
                state.Phase = "migration_missing_from_image";
                app.Logger.LogError("The product analytics migration is missing from this build");
                return;
            }

            var migration = migrations[index];
            if ((await db.Database.GetAppliedMigrationsAsync()).Contains(migration))
            {
                state.Phase = "already_applied";
                return;
            }

            state.Phase = "apply_schema";
            // Apply just the additive analytics migration to the existing EventSync schema.
            await using var transaction = await db.Database.BeginTransactionAsync();
            await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(783625116)");
            var history = db.GetService<IHistoryRepository>();
            await db.Database.ExecuteSqlRawAsync(history.GetCreateIfNotExistsScript());
            var script = db.GetService<IMigrator>().GenerateScript(migrations[index - 1], migration,
                MigrationsSqlGenerationOptions.Idempotent | MigrationsSqlGenerationOptions.NoTransactions);
            await db.Database.ExecuteSqlRawAsync(script);
            await transaction.CommitAsync();
            state.Phase = "applied";
            app.Logger.LogInformation("Applied the product analytics migration");
        }
        catch (Exception exception) when (exception is NpgsqlException or InvalidOperationException or TimeoutException or ArgumentException)
        {
            state.Failure = exception is PostgresException postgres
                ? postgres.SqlState
                : exception.GetType().Name;
            app.Logger.LogError(exception, "Could not apply the product analytics migration");
        }
    }
}
