using ProcessLogger.Contract;

namespace ProcessLogger.UiHost;

/// <summary>The contract's methods (contract.ts in the Electron app); the bodies come with the UiHost feature.</summary>
public sealed class AppMethods : IProcessLoggerMethods
{
    public Task<ProcessloggerProcessesQueryResult> ProcessesQueryAsync(ProcessloggerProcessesQueryParams parameters, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<ProcessloggerFocusQueryResult> FocusQueryAsync(ProcessloggerFocusQueryParams parameters, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<ProcessloggerColumnsValuesResult> ColumnsValuesAsync(ProcessloggerColumnsValuesParams parameters, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<ProcessloggerExportCsvResult> ExportCsvAsync(ProcessloggerExportCsvParams parameters, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<ProcessloggerSettingsOpenResult> SettingsOpenAsync(ProcessloggerSettingsOpenParams parameters, CancellationToken cancellationToken) =>
        throw new NotImplementedException();
}
