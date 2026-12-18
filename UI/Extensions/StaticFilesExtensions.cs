namespace eventsynс.UI.Extensions;

internal static class StaticFilesExtensions
{
    internal static void UseEventSyncStaticFiles(this WebApplication app)
    {
        const string reactAssetsPath = "/react/assets";

        app.UseWhen(context => context.Request.Path.StartsWithSegments(reactAssetsPath),
            assets => assets.UseResponseCompression());
        app.UseStaticFiles(new StaticFileOptions
        {
            OnPrepareResponse = context =>
            {
                if (context.Context.Request.Path.StartsWithSegments(reactAssetsPath))
                    context.Context.Response.Headers.CacheControl = "public,max-age=31536000,immutable";
            }
        });
    }
}
