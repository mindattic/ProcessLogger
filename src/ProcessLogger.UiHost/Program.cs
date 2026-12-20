using Microsoft.Data.Sqlite;
using MindAttic.Components.Electron.Host;
using MindAttic.Log.Extensions;
using MindAttic.Vault.Launch;
using MindAttic.Vault.Paths;
using MindAttic.Vault.Settings;
using ProcessLogger.Core.Data;
using ProcessLogger.Core.Logging;
using ProcessLogger.Core.Options;
using ProcessLogger.UiHost;

var settingsStore = JsonSettingsStore<ProcessLoggerOptions>.ForSettingsApp();

// ProcessLogger.Electron.exe --tour sets MINDATTIC_TOUR=1: the viewer shows a fresh demo database, never this machine's.
var tour = Environment.GetEnvironmentVariable("MINDATTIC_TOUR") == "1";
string databasePath;
if (tour)
{
    databasePath = TourDemoData.CreateDatabase(DateTime.UtcNow);
}
else
{
    databasePath = ProcessLoggerOptions.Load(store: settingsStore).EffectiveDatabasePath;
    Directory.CreateDirectory(Path.GetDirectoryName(databasePath)!);
}

var builder = WebApplication.CreateBuilder(args);
builder.AddElectronHost(host => host.SingleInstance = true);
builder.AddProcessLoggerContract(databasePath, settingsStore, appId => VaultSettings.Open(appId), tour);

// The viewer writes the same MindAttic.Log database as the logger, under the same level policy (PL-T9, PL-T73).
builder.Logging.AddOperationalLogPolicy();
builder.Services.AddMindAtticLog(o =>
{
    o.Application = "ProcessLogger";
    o.DbPath = VaultPaths.LoggingDbPath("ProcessLogger");
});

var app = builder.Build();
if (tour)
{
    app.Lifetime.ApplicationStopped.Register(() =>
    {
        SqliteConnection.ClearAllPools();
        try { Directory.Delete(Path.GetDirectoryName(databasePath)!, recursive: true); }
        catch (IOException) { /* a later tour starts a fresh folder anyway */ }
    });
}
app.MapElectronHost();
app.Run();
