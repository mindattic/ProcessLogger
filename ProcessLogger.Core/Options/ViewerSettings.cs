namespace ProcessLogger.Core.Options;

/// <summary>The viewer's share of the Vault settings, as the page applies them (PL-T76).</summary>
public sealed record ViewerSettings(int RefreshSeconds, string Theme)
{
    public static ViewerSettings Read()
    {
        var options = ProcessLoggerOptions.Load();
        return new ViewerSettings(options.EffectiveRefreshIntervalSeconds, options.EffectiveTheme);
    }
}
