using Microsoft.Extensions.Logging;

namespace ProcessLogger.Core.Logging;

/// <summary>
/// The one level policy both products' operational log follows (PL-T28, PL-T73): lifecycle, warnings and errors
/// only. Set in code, not only in <c>appsettings.json</c>: the elevated logger was often started from another
/// folder, never read that file, and logged every EF Core command at Information (~1.7 GB a day).
/// </summary>
public static class OperationalLogPolicy
{
    /// <summary>Categories that log per-query or framework chatter at Information; they log Warning and above.</summary>
    public static readonly IReadOnlyList<string> QuietCategories =
    [
        "Microsoft",
        "Microsoft.EntityFrameworkCore",
        "System",
    ];

    /// <summary>Information and above in general; <see cref="QuietCategories"/> at Warning.</summary>
    public static ILoggingBuilder AddOperationalLogPolicy(this ILoggingBuilder logging)
    {
        logging.SetMinimumLevel(LogLevel.Information);
        foreach (var category in QuietCategories)
            logging.AddFilter(category, LogLevel.Warning);
        return logging;
    }
}
