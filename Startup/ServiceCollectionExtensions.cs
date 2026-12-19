using eventsynс.Application.Extensions;
using eventsynс.Application.Services.Analytics;
using eventsynс.Domain;
using eventsynс.Domain.Repositories;
using eventsynс.Domain.Repositories.Interfaces;
using eventsynс.UI.Auth.Extensions;
using eventsynс.UI.ExceptionHandling;
using Microsoft.EntityFrameworkCore;

namespace eventsynс.Startup;

internal static class ServiceCollectionExtensions
{
    internal static void AddEventSyncServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddApplicationServices();
        services.AddS3EventImageStorage();

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IEventRepository, EventRepository>();
        services.AddHttpContextAccessor();
        services.AddScoped<AnalyticsService>();
        services.AddSingleton<AnalyticsMigrationState>();

        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("DefaultConnection")));

        services.AddEventSyncAuthentication();
        services.AddControllers();
        services.AddProblemDetails();
        services.AddExceptionHandler<GlobalExceptionHandler>();
        services.AddResponseCompression(options => options.EnableForHttps = true);
    }
}
