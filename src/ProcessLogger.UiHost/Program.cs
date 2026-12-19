using Microsoft.EntityFrameworkCore;
using MindAttic.Components.Electron.Host;
using MindAttic.Log.Extensions;
using MindAttic.Vault.Paths;
using ProcessLogger.Contract;
using ProcessLogger.Core.Data;
using ProcessLogger.Core.Logging;
using ProcessLogger.Core.Options;
using ProcessLogger.Core.Query;
using ProcessLogger.UiHost;

var databasePath = ProcessLoggerOptions.Load().EffectiveDatabasePath;
Directory.CreateDirectory(Path.GetDirectoryName(databasePath)!);

var builder = WebApplication.CreateBuilder(args);
builder.AddElectronHost(host => host.SingleInstance = true);
builder.AddContract<IProcessLoggerMethods, AppMethods>();

// The viewer writes the same MindAttic.Log database as the logger, under the same level policy (PL-T9, PL-T73).
builder.Logging.AddOperationalLogPolicy();
builder.Services.AddMindAtticLog(o =>
{
    o.Application = "ProcessLogger";
    o.DbPath = VaultPaths.LoggingDbPath("ProcessLogger");
});
builder.Services.AddPooledDbContextFactory<ProcessLoggerDbContext>(o => o.UseSqlite($"Data Source={databasePath}"));
builder.Services.AddSingleton<ProcessEventQueryService>();
builder.Services.AddSingleton<FocusEventQueryService>();
builder.Services.AddSingleton<ColumnValuesService>();
builder.Services.AddSingleton<RepeatFailureGate>();
builder.Services.AddHostedService<SettingsStatePublisher>();

var app = builder.Build();
app.MapElectronHost();
app.Run();
