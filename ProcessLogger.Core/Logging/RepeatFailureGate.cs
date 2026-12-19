namespace ProcessLogger.Core.Logging;

/// <summary>Auto-refresh repeats a failing viewer action every few seconds; the same failure is logged once until
/// that action next succeeds, so a filter left invalid cannot grow the log (PL-T73).</summary>
public sealed class RepeatFailureGate
{
    private readonly Dictionary<string, string> _lastFailure = new();
    private readonly Lock _gate = new();

    /// <summary>Records <paramref name="message"/> as the action's latest failure; true unless it repeats the last one.</summary>
    public bool ShouldLog(string action, string message)
    {
        lock (_gate)
        {
            var repeat = _lastFailure.TryGetValue(action, out var last) && last == message;
            _lastFailure[action] = message;
            return !repeat;
        }
    }

    /// <summary>The action succeeded, so its next failure is logged again.</summary>
    public void Succeeded(string action)
    {
        lock (_gate)
        {
            _lastFailure.Remove(action);
        }
    }
}
