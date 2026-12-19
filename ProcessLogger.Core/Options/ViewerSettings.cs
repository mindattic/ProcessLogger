using MindAttic.Vault.Settings;

namespace ProcessLogger.Core.Options;

/// <summary>The viewer's share of the Vault settings, as the page applies them (PL-T76).</summary>
public sealed record ViewerSettings(int RefreshSeconds, string Theme)
{
    public static ViewerSettings Read(ISettingsStore<ProcessLoggerOptions>? store = null)
    {
        var options = ProcessLoggerOptions.Load(store: store);
        return new ViewerSettings(options.EffectiveRefreshIntervalSeconds, options.EffectiveTheme);
    }
}
