using eventsynс.Application.Interfaces.Auth;
using eventsynс.Application.Interfaces.Events;
using eventsynс.Application.Interfaces.Users;
using eventsynс.Application.Services.Auth;
using eventsynс.Application.Services.Events;
using eventsynс.Application.Services.Users;

namespace eventsynс.Application.Extensions;

internal static class ApplicationServiceExtensions
{
    internal static void AddApplicationServices(this IServiceCollection services)
    {
        services.AddScoped<IEventService, EventService>();
        services.AddScoped<IImageService, ImageService>();
        services.AddScoped<ICostService, CostService>();
        services.AddScoped<IItemService, ItemService>();
        services.AddScoped<IActivityService, ActivityService>();
        services.AddScoped<ICarService, CarService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<ITelegramAuthValidator, TelegramAuthValidatorService>();

        services.AddTelegramNotifications();
    }
}
