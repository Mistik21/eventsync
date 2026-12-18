using eventsynс.Application.Interfaces.Notifications;
using eventsynс.Application.Services.Notifications;

namespace eventsynс.Application.Extensions;

internal static class TelegramNotificationExtensions
{
    internal static void AddTelegramNotifications(this IServiceCollection services)
    {
        services.AddHttpClient<ITelegramNotificationService, TelegramNotificationService>(
                client => client.Timeout = TimeSpan.FromSeconds(20))
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false })
            .RemoveAllLoggers();
    }
}
