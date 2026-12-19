using eventsynс.Domain.Repositories;
using eventsynс.PostgresMigrations;
using Microsoft.EntityFrameworkCore;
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
        try
        {
            var pending = (await db.Database.GetPendingMigrationsAsync()).ToArray();
            if (pending.Length == 0)
                return;

            if (pending.Length != 1 || !pending[0].EndsWith("_" + nameof(AddProductAnalytics), StringComparison.Ordinal))
            {
                app.Logger.LogError("Cannot initialize analytics because other database migrations are pending: {PendingMigrations}",
                    string.Join(", ", pending));
                return;
            }

            await db.Database.MigrateAsync(pending[0]);
            app.Logger.LogInformation("Applied the product analytics migration");
        }
        catch (Exception exception) when (exception is NpgsqlException or InvalidOperationException or TimeoutException)
        {
            app.Logger.LogError(exception, "Could not apply the product analytics migration");
        }
    }
}
