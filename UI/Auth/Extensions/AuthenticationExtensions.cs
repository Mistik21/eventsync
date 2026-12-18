using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace eventsynс.UI.Auth.Extensions;

internal static class AuthenticationExtensions
{
    internal static void AddEventSyncAuthentication(this IServiceCollection services)
    {
        const string authenticationScheme = "EventSync";

        services.AddAuthentication(authenticationScheme)
            .AddPolicyScheme(authenticationScheme, null, options =>
            {
                options.ForwardDefaultSelector = context =>
                    context.Request.Headers.ContainsKey(TelegramSessionHandler.HeaderName)
                        ? TelegramSessionHandler.SchemeName
                        : CookieAuthenticationDefaults.AuthenticationScheme;
            })
            .AddScheme<AuthenticationSchemeOptions, TelegramSessionHandler>(TelegramSessionHandler.SchemeName, null)
            .AddCookie(options =>
            {
                options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                options.Events = new SessionCookieEvents();
            });
        services.AddAuthorization();
    }
}
