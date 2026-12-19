using System.Globalization;
using System.Linq.Expressions;
using ProcessLogger.Core.Data;

namespace ProcessLogger.Core.Query;

/// <summary>Every distinct value of one viewer column, for the column's "known values" filter list. Values are
/// invariant text: enums by name, numbers in the invariant culture, null kept as null.</summary>
public sealed class ColumnValuesService(ProcessEventQueryService processQueryService, FocusEventQueryService focusQueryService)
{
    /// <param name="entity">"focus" for the focus log; anything else is the process log.</param>
    /// <param name="column">The column's property name; an unknown column has no values.</param>
    public Task<IReadOnlyList<string?>> GetValuesAsync(string entity, string column, CancellationToken cancellationToken = default) =>
        entity == "focus"
            ? GetFocusValuesAsync(column, cancellationToken)
            : GetProcessValuesAsync(column, cancellationToken);

    private Task<IReadOnlyList<string?>> GetProcessValuesAsync(string column, CancellationToken ct) => column switch
    {
        "Name" => Process(e => e.Name, ct),
        "Title" => Process(e => e.Title, ct),
        "ProcessId" => Process(e => e.ProcessId, ct),
        "ParentProcessName" => Process(e => e.ParentProcessName, ct),
        "Path" => Process(e => e.Path, ct),
        "DurationMs" => Process(e => e.DurationMs, ct),
        "PeakWorkingSetBytes" => Process(e => e.PeakWorkingSetBytes, ct),
        "FinalWorkingSetBytes" => Process(e => e.FinalWorkingSetBytes, ct),
        "SampleCount" => Process(e => e.SampleCount, ct),
        "Source" => Process(e => e.Source, ct),
        _ => Task.FromResult<IReadOnlyList<string?>>([]),
    };

    private Task<IReadOnlyList<string?>> GetFocusValuesAsync(string column, CancellationToken ct) => column switch
    {
        "ProcessName" => Focus(e => e.ProcessName, ct),
        "ProcessId" => Focus(e => e.ProcessId, ct),
        "WindowTitle" => Focus(e => e.WindowTitle, ct),
        _ => Task.FromResult<IReadOnlyList<string?>>([]),
    };

    private async Task<IReadOnlyList<string?>> Process<TValue>(Expression<Func<ProcessEvent, TValue>> selector, CancellationToken ct) =>
        ToText(await processQueryService.GetDistinctValuesAsync(selector, ct));

    private async Task<IReadOnlyList<string?>> Focus<TValue>(Expression<Func<FocusEvent, TValue>> selector, CancellationToken ct) =>
        ToText(await focusQueryService.GetDistinctValuesAsync(selector, ct));

    private static IReadOnlyList<string?> ToText<TValue>(IReadOnlyList<TValue> values) =>
        values.Select(v => v switch
        {
            null => null,
            Enum e => e.ToString(),
            IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
            _ => v.ToString(),
        }).ToList();
}
