using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ProcessLogger.Core.Options;
using ProcessLogger.Core.Status;

namespace ProcessLogger.Cli;

/// <summary>
/// Stamps <see cref="LoggerHeartbeat"/> every heartbeat and marks it stopped on a clean exit (PL-T119). On start it
/// warns about the time nothing was recorded since the previous run's last heartbeat.
/// </summary>
internal sealed class HeartbeatService(ProcessLoggerOptions options, ILogger<HeartbeatService> logger) : BackgroundService
{
    private readonly string _databasePath = options.EffectiveDatabasePath;
    private readonly DateTime _startedUtc = DateTime.UtcNow;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromSeconds(options.EffectiveHeartbeatSeconds);
        var previous = LoggerHeartbeat.Read(_databasePath);
        if (previous is not null)
        {
            var lastSeen = previous.StoppedUtc ?? previous.LastBeatUtc;
            if (_startedUtc - lastSeen > interval * 2)
                logger.LogWarning("The logger was not recording from {LastSeenUtc:u} to {StartedUtc:u} ({Gap}); the previous run {How}.",
                    lastSeen, _startedUtc, _startedUtc - lastSeen,
                    previous.StoppedUtc is null ? "ended without shutting down" : "was stopped");
        }

        using var timer = new PeriodicTimer(interval);
        do
        {
            Beat(stoppedUtc: null);
        }
        while (await WaitAsync(timer, stoppingToken));
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        await base.StopAsync(cancellationToken);
        Beat(DateTime.UtcNow);
        logger.LogWarning("The logger is stopping; nothing is recorded until it starts again.");
    }

    private void Beat(DateTime? stoppedUtc)
    {
        try
        {
            new LoggerHeartbeat(Environment.ProcessId, _startedUtc, DateTime.UtcNow, stoppedUtc).Write(_databasePath);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(ex, "Could not write the heartbeat file {Path}.", LoggerHeartbeat.PathFor(_databasePath));
        }
    }

    private static async Task<bool> WaitAsync(PeriodicTimer timer, CancellationToken stoppingToken)
    {
        try
        {
            return await timer.WaitForNextTickAsync(stoppingToken);
        }
        catch (OperationCanceledException)
        {
            return false;
        }
    }
}
