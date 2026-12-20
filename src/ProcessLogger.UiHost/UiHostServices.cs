using Microsoft.EntityFrameworkCore;
using MindAttic.Components.Electron.Host;
using MindAttic.Vault.Settings;
using ProcessLogger.Contract;
using ProcessLogger.Core.Data;
using ProcessLogger.Core.Logging;
using ProcessLogger.Core.Options;
using ProcessLogger.Core.Query;

namespace ProcessLogger.UiHost;

/// <summary>Opens an app's tab in MindAttic.Vault.Desktop; false when Vault isn't installed.</summary>
public delegate bool OpenVaultSettings(string appId);

/// <summary>A tour (MINDATTIC_TOUR=1): the demo database, and export and the settings cog do nothing real.</summary>
public sealed record TourMode(bool Enabled);

public static class UiHostServices
{
    /// <summary>The contract and what it runs on: the logger's database, its Vault settings file and the link that
    /// opens that file's tab in Vault.Desktop.</summary>
    public static WebApplicationBuilder AddProcessLoggerContract(
        this WebApplicationBuilder builder,
        string databasePath,
        ISettingsStore<ProcessLoggerOptions> settingsStore,
        OpenVaultSettings openSettings,
        bool tour = false)
    {
        builder.Services.AddSingleton(new TourMode(tour));
        builder.Services.AddSingleton(new LoggerDatabase(databasePath));
        builder.AddContract<IProcessLoggerMethods, AppMethods>();
        builder.Services.AddPooledDbContextFactory<ProcessLoggerDbContext>(o => o.UseSqlite($"Data Source={databasePath}"));
        builder.Services.AddSingleton<ProcessEventQueryService>();
        builder.Services.AddSingleton<FocusEventQueryService>();
        builder.Services.AddSingleton<ColumnValuesService>();
        builder.Services.AddSingleton<RepeatFailureGate>();
        builder.Services.AddSingleton(settingsStore);
        builder.Services.AddSingleton(openSettings);
        builder.Services.AddHostedService<SettingsStatePublisher>();
        builder.Services.AddHostedService<LoggerStatusPublisher>();
        return builder;
    }
}
