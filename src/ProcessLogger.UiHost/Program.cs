using MindAttic.Components.Electron.Host;
using MindAttic.Log.Extensions;
using MindAttic.Vault.Launch;
using MindAttic.Vault.Paths;
using MindAttic.Vault.Settings;
using ProcessLogger.Core.Logging;
using ProcessLogger.Core.Options;
using ProcessLogger.UiHost;

var settingsStore = JsonSettingsStore<ProcessLoggerOptions>.ForSettingsApp();
var databasePath = ProcessLoggerOptions.Load(store: settingsStore).EffectiveDatabasePath;
Directory.CreateDirectory(Path.GetDirectoryName(databasePath)!);

var builder = WebApplication.CreateBuilder(args);
builder.AddElectronHost(host => host.SingleInstance = true);
builder.AddProcessLoggerContract(databasePath, settingsStore, appId => VaultSettings.Open(appId));

// The viewer writes the same MindAttic.Log database as the logger, under the same level policy (PL-T9, PL-T73).
builder.Logging.AddOperationalLogPolicy();
builder.Services.AddMindAtticLog(o =>
{
    o.Application = "ProcessLogger";
    o.DbPath = VaultPaths.LoggingDbPath("ProcessLogger");
});

var app = builder.Build();
app.MapElectronHost();
app.Run();
