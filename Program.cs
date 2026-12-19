using eventsynс.Startup;
using eventsynс.UI.Extensions;

var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args,
    WebRootPath = Path.Combine(Directory.GetCurrentDirectory(), "UI", "wwwroot")
});

builder.Services.AddEventSyncServices(builder.Configuration);

var app = builder.Build();
await app.ApplyAnalyticsMigrationAsync();

app.UseExceptionHandler();
app.UseHttpsRedirection();
app.UseEventSyncStaticFiles();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers().RequireAuthorization();

app.Run();
