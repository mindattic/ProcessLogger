using Microsoft.Extensions.DependencyInjection;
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

    /// <summary>The names of Serilog's <c>SerilogLoggerProvider</c> (its alias and its type), which MindAttic.Log
    /// writes through; a rule names a provider by either.</summary>
    public static readonly IReadOnlyList<string> SerilogProviderNames =
    [
        "Serilog",
        "Serilog.Extensions.Logging.SerilogLoggerProvider",
    ];

    /// <summary>Information and above in general; <see cref="QuietCategories"/> at Warning.</summary>
    /// <remarks>
    /// Each quiet rule is added twice: once for every provider and once scoped to Serilog. Serilog's
    /// <c>AddSerilog(ILoggingBuilder)</c> registers its own provider-scoped rule (minimum Trace), and a
    /// provider-scoped rule outranks every unscoped one, so without the scoped copies the MindAttic.Log database
    /// would still receive EF Core's Information lines (found by PL-T9's recorded run).
    /// </remarks>
    public static ILoggingBuilder AddOperationalLogPolicy(this ILoggingBuilder logging)
    {
        logging.SetMinimumLevel(LogLevel.Information);
        logging.Services.Configure<LoggerFilterOptions>(options =>
        {
            foreach (var category in QuietCategories)
            {
                options.Rules.Add(new LoggerFilterRule(null, category, LogLevel.Warning, null));
                foreach (var provider in SerilogProviderNames)
                    options.Rules.Add(new LoggerFilterRule(provider, category, LogLevel.Warning, null));
            }
        });
        return logging;
    }
}
