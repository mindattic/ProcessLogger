using System.Globalization;
using System.Text.Json;
using MindAttic.Components.Electron.Host;
using MindAttic.Vault.Settings;
using ProcessLogger.Contract;
using ProcessLogger.Core.Logging;
using ProcessLogger.Core.Options;
using ProcessLogger.Core.Status;

namespace ProcessLogger.UiHost;

/// <summary>The database the logger records to; its heartbeat file sits beside it.</summary>
public sealed record LoggerDatabase(string Path);

/// <summary>Publishes the processlogger.logger state path: whether the logger is recording, read from its heartbeat
/// file on every auto-refresh as the WPF viewer's getLoggerStatus did (PL-T119, PL-T120); a stopped logger is logged
/// once per stop, not every refresh. A tour's demo database shows a running logger.</summary>
public sealed class LoggerStatusPublisher(
    IElectronState state,
    LoggerDatabase database,
    ISettingsStore<ProcessLoggerOptions> settingsStore,
    RepeatFailureGate failureGate,
    TourMode tour,
    ILogger<LoggerStatusPublisher> logger) : BackgroundService
{
    private const string Action = "loggerStatus";
    private ProcessloggerLoggerState? _published;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var started = DateTime.UtcNow;
        while (!stoppingToken.IsCancellationRequested)
        {
            var refreshSeconds = ProcessLoggerOptions.MinRefreshIntervalSeconds;
            try
            {
                var options = ProcessLoggerOptions.Load(store: settingsStore);
                refreshSeconds = options.EffectiveRefreshIntervalSeconds;
                Publish(tour.Enabled
                    ? new LoggerStatus(LoggerState.Running, started, $"Recording since {started:yyyy-MM-dd HH:mm} UTC.")
                    : LoggerStatus.Evaluate(LoggerHeartbeat.Read(database.Path), options.EffectiveHeartbeatSeconds, DateTime.UtcNow));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
            {
                logger.LogWarning(ex, "Could not read the Vault settings.");
            }

            try
            {
                await Task.Delay(TimeSpan.FromSeconds(refreshSeconds), stoppingToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }

    private void Publish(LoggerStatus status)
    {
        if (status.State == LoggerState.Running)
            failureGate.Succeeded(Action);
        else if (failureGate.ShouldLog(Action, $"{status.State} {status.SinceUtc:O}"))
            logger.LogWarning("The logger is not recording: {Status}", status.Message);

        var published = new ProcessloggerLoggerState(
            Enum.Parse<ProcessloggerLoggerStateState>(status.State.ToString()),
            status.SinceUtc?.ToString("O", CultureInfo.InvariantCulture),
            status.Message);
        if (published == _published) return;
        _published = published;
        state.Set(ProcessLoggerStatePaths.Logger, published);
    }
}
