using System.Text.Json;
using MindAttic.Components.Electron.Host;
using MindAttic.Vault.Settings;
using ProcessLogger.Contract;
using ProcessLogger.Core.Options;

namespace ProcessLogger.UiHost;

/// <summary>Publishes the processlogger.settings state path at start and patches it when Vault.Desktop saves a
/// change to ProcessLogger's settings file (PL-T76; the WPF viewer re-read it on window activation).</summary>
public sealed class SettingsStatePublisher(
    IElectronState state, ISettingsStore<ProcessLoggerOptions> settingsStore, ILogger<SettingsStatePublisher> logger) : IHostedService, IDisposable
{
    private readonly Lock _gate = new();
    private ViewerSettings? _published;
    private FileSystemWatcher? _watcher;

    public Task StartAsync(CancellationToken cancellationToken)
    {
        Publish();

        var filePath = settingsStore.FilePath;
        var directory = Path.GetDirectoryName(filePath)!;
        Directory.CreateDirectory(directory);
        _watcher = new FileSystemWatcher(directory, Path.GetFileName(filePath))
        {
            NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName | NotifyFilters.Size,
        };
        _watcher.Changed += (_, _) => Publish();
        _watcher.Created += (_, _) => Publish();
        _watcher.Renamed += (_, _) => Publish();
        _watcher.EnableRaisingEvents = true;
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        if (_watcher is not null) _watcher.EnableRaisingEvents = false;
        return Task.CompletedTask;
    }

    public void Dispose() => _watcher?.Dispose();

    /// <summary>Re-reads the settings and patches the state path only when they changed; a failed read (the file
    /// mid-save) keeps the last value.</summary>
    private void Publish()
    {
        lock (_gate)
        {
            ViewerSettings settings;
            try
            {
                settings = ViewerSettings.Read(settingsStore);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
            {
                logger.LogWarning(ex, "Could not read the Vault settings.");
                return;
            }
            if (settings == _published) return;
            _published = settings;
            state.Set(ProcessLoggerStatePaths.Settings, new ProcessloggerSettingsState(
                settings.RefreshSeconds,
                Enum.Parse<ProcessloggerSettingsStateTheme>(settings.Theme, ignoreCase: true)));
        }
    }
}
