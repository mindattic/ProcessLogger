using System.IO;
using System.Windows;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MindAttic.Log.Extensions;
using MindAttic.Vault.Paths;
using ProcessLogger.Core.Data;
using ProcessLogger.Core.Logging;
using ProcessLogger.Core.Options;
using ProcessLogger.Core.Query;

namespace ProcessLogger.Frontend;

public partial class App : Application
{
    private ServiceProvider? _services;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var databasePath = ProcessLoggerOptions.Load().EffectiveDatabasePath;
        Directory.CreateDirectory(Path.GetDirectoryName(databasePath)!);

        var services = new ServiceCollection();
        // The viewer writes the same MindAttic.Log database as the logger, under the same level policy (PL-T9,
        // PL-T73); its rows are told apart by Category (ProcessLogger.Frontend.*).
        services.AddLogging(logging => logging.AddOperationalLogPolicy());
        services.AddMindAtticLog(o =>
        {
            o.Application = "ProcessLogger";
            o.DbPath = VaultPaths.LoggingDbPath("ProcessLogger");
        });
        services.AddPooledDbContextFactory<ProcessLoggerDbContext>(o => o.UseSqlite($"Data Source={databasePath}"));
        services.AddSingleton<ProcessEventQueryService>();
        services.AddSingleton<FocusEventQueryService>();
        services.AddSingleton<ColumnValuesService>();
        _services = services.BuildServiceProvider();

        var logger = _services.GetRequiredService<ILogger<App>>();
        DispatcherUnhandledException += (_, args) => logger.LogCritical(args.Exception, "Viewer crashed.");
        logger.LogInformation("Viewer started on {DatabasePath}.", databasePath);

        var window = new MainWindow(
            _services.GetRequiredService<ProcessEventQueryService>(),
            _services.GetRequiredService<FocusEventQueryService>(),
            _services.GetRequiredService<ColumnValuesService>(),
            _services.GetRequiredService<ILogger<MainWindow>>());
        window.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        // Disposing flushes the batched MindAttic.Log sink.
        _services?.Dispose();
        base.OnExit(e);
    }
}
