namespace eventsynс.Startup;

internal sealed class AnalyticsMigrationState
{
    internal string Phase { get; set; } = "disabled";
    internal string? Failure { get; set; }
}
