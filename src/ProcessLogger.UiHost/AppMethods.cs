using System.Globalization;
using MindAttic.Components.Electron.Host;
using MindAttic.Export.Artifacts;
using MindAttic.Vault.Settings;
using ProcessLogger.Contract;
using ProcessLogger.Core.Data;
using ProcessLogger.Core.Logging;
using ProcessLogger.Core.Options;
using ProcessLogger.Core.Query;

namespace ProcessLogger.UiHost;

/// <summary>The contract's methods (contract.ts in the Electron app) over ProcessLogger.Core.</summary>
public sealed class AppMethods(
    ProcessEventQueryService processQueryService,
    FocusEventQueryService focusQueryService,
    ColumnValuesService columnValuesService,
    RepeatFailureGate failureGate,
    ISettingsStore<ProcessLoggerOptions> settingsStore,
    OpenVaultSettings openSettings,
    TourMode tour,
    ILogger<AppMethods> logger) : IProcessLoggerMethods
{
    private const int DefaultTake = 100;

    // The kit's saveFile dialog returns an exact path and already confirmed any overwrite.
    private static readonly ArtifactOptions ChosenFile = new() { Existing = ExistingArtifact.Overwrite, SanitizeName = false };

    public async Task<ProcessloggerProcessesQueryResult> ProcessesQueryAsync(ProcessloggerProcessesQueryParams parameters, CancellationToken cancellationToken)
    {
        var query = new ProcessEventQuery(
            Include: ReadFilter(parameters.Include, parameters.IncludeMode),
            Exclude: ReadFilter(parameters.Exclude, parameters.ExcludeMode),
            Take: (int)(parameters.Take ?? DefaultTake),
            SortBy: ReadSort(parameters.SortBy?.ToString(), ProcessEventSortColumn.OpenedUtc, parameters.Descending, out var descending),
            Descending: descending);

        var rows = await RunAsync(ProcessLoggerMethodNames.ProcessesQuery, () => processQueryService.QueryAsync(query, cancellationToken));
        return new ProcessloggerProcessesQueryResult(rows.Select(ToRow).ToList());
    }

    public async Task<ProcessloggerFocusQueryResult> FocusQueryAsync(ProcessloggerFocusQueryParams parameters, CancellationToken cancellationToken)
    {
        var query = new FocusEventQuery(
            Include: ReadFilter(parameters.Include, parameters.IncludeMode),
            Exclude: ReadFilter(parameters.Exclude, parameters.ExcludeMode),
            Take: (int)(parameters.Take ?? DefaultTake),
            SortBy: ReadSort(parameters.SortBy?.ToString(), FocusEventSortColumn.FocusedAtUtc, parameters.Descending, out var descending),
            Descending: descending);

        var rows = await RunAsync(ProcessLoggerMethodNames.FocusQuery, () => focusQueryService.QueryAsync(query, cancellationToken));
        return new ProcessloggerFocusQueryResult(rows.Select(ToRow).ToList());
    }

    public async Task<ProcessloggerColumnsValuesResult> ColumnsValuesAsync(ProcessloggerColumnsValuesParams parameters, CancellationToken cancellationToken)
    {
        var entity = parameters.Entity == ProcessloggerColumnsValuesParamsEntity.Focus ? "focus" : "process";
        return new ProcessloggerColumnsValuesResult(await columnValuesService.GetValuesAsync(entity, parameters.Column, cancellationToken));
    }

    public async Task<ProcessloggerExportCsvResult> ExportCsvAsync(ProcessloggerExportCsvParams parameters, CancellationToken cancellationToken)
    {
        var fileName = Path.GetFileName(parameters.Path);
        if (tour.Enabled) return new ProcessloggerExportCsvResult(fileName);
        try
        {
            await ArtifactWriter.WriteTextAsync(Path.GetDirectoryName(parameters.Path)!, fileName, parameters.Csv, ChosenFile);
            failureGate.Succeeded(ProcessLoggerMethodNames.ExportCsv);
            return new ProcessloggerExportCsvResult(fileName);
        }
        catch (IOException ex)
        {
            throw Fail(ProcessLoggerMethodNames.ExportCsv, JsonRpcErrorCodes.Internal, ex.Message);
        }
    }

    /// <summary>The cog: ProcessLogger's tab in MindAttic.Vault.Desktop, where the settings are edited and saved.</summary>
    public Task<ProcessloggerSettingsOpenResult> SettingsOpenAsync(ProcessloggerSettingsOpenParams parameters, CancellationToken cancellationToken)
    {
        if (tour.Enabled)
            return Task.FromResult(new ProcessloggerSettingsOpenResult("Tour: the refresh interval and theme are set in MindAttic Vault."));

        var message = openSettings(ProcessLoggerOptions.AppId)
            ? "Opened ProcessLogger's settings in MindAttic Vault. Saved changes apply when you switch back here."
            : $"MindAttic Vault isn't installed; edit {settingsStore.FilePath} instead.";
        return Task.FromResult(new ProcessloggerSettingsOpenResult(message));
    }

    /// <summary>An invalid filter (a bad regex) is the call's error.</summary>
    private async Task<T> RunAsync<T>(string method, Func<Task<T>> query)
    {
        try
        {
            var result = await query();
            failureGate.Succeeded(method);
            return result;
        }
        catch (ArgumentException ex)
        {
            throw Fail(method, JsonRpcErrorCodes.InvalidParams, ex.Message);
        }
    }

    /// <summary>The call's error, logged once until the method next succeeds (PL-T73).</summary>
    private HostMethodException Fail(string method, int code, string message)
    {
        if (failureGate.ShouldLog(method, message)) logger.LogWarning("Viewer {Action} failed: {Message}", method, message);
        return new HostMethodException(code, message);
    }

    /// <summary>Blank text is no filter; the mode defaults to partial text.</summary>
    private static TextFilter? ReadFilter(string? text, ProcessloggerProcessesQueryParamsIncludeMode? mode)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        return new TextFilter(text, mode is { } m ? Enum.Parse<TextFilterMode>(m.ToString()) : TextFilterMode.PartialText);
    }

    /// <summary>The column the database sorts by before taking the rows; a column the query service can't sort falls
    /// back to the default, newest first.</summary>
    private static TSort ReadSort<TSort>(string? sortBy, TSort fallback, bool? requestedDescending, out bool descending) where TSort : struct, Enum
    {
        if (Enum.TryParse<TSort>(sortBy, ignoreCase: false, out var col) && Enum.IsDefined(col))
        {
            descending = requestedDescending ?? true;
            return col;
        }
        descending = true;
        return fallback;
    }

    private static ProcessloggerProcessesQueryResultRowsItem ToRow(ProcessEvent e) => new(
        e.Id, e.ProcessId, e.ParentProcessId, e.ParentProcessName, e.Name, e.Title, e.Path, e.CommandLine,
        Enum.Parse<ProcessloggerProcessesQueryResultRowsItemSource>(e.Source.ToString()),
        Iso(e.OpenedUtc), e.ClosedUtc is { } closed ? Iso(closed) : null,
        e.DurationMs, e.PeakWorkingSetBytes, e.PeakPrivateBytes, e.FinalWorkingSetBytes, e.SampleCount);

    private static ProcessloggerFocusQueryResultRowsItem ToRow(FocusEvent e) => new(
        e.Id, e.ProcessId, e.ProcessName, e.WindowTitle,
        Iso(e.FocusedAtUtc), e.FocusLostAtUtc is { } lost ? Iso(lost) : null);

    private static string Iso(DateTime utc) =>
        DateTime.SpecifyKind(utc, DateTimeKind.Utc).ToString("O", CultureInfo.InvariantCulture);
}
