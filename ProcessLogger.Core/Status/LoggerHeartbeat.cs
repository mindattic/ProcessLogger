using System.Diagnostics;
using System.Text.Json;

namespace ProcessLogger.Core.Status;

/// <summary>
/// The logger's heartbeat file, <c>logger.json</c> beside the database (PL-T119): the running logger stamps it every
/// heartbeat and marks it stopped on a clean exit, so the viewer can tell a recording logger from a stopped one.
/// </summary>
public sealed record LoggerHeartbeat(int ProcessId, DateTime StartedUtc, DateTime LastBeatUtc, DateTime? StoppedUtc)
{
    public const string FileName = "logger.json";

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public static string PathFor(string databasePath) =>
        Path.Combine(Path.GetDirectoryName(Path.GetFullPath(databasePath))!, FileName);

    /// <summary>The heartbeat file, or null when the logger has never written one or it cannot be read.</summary>
    public static LoggerHeartbeat? Read(string databasePath)
    {
        try
        {
            using var stream = File.Open(PathFor(databasePath), FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            return JsonSerializer.Deserialize<LoggerHeartbeat>(stream, JsonOptions);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }
    }

    /// <summary>Writes through a temporary file so a reader never sees half a heartbeat.</summary>
    public void Write(string databasePath)
    {
        var path = PathFor(databasePath);
        var temp = path + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(this, JsonOptions));
        File.Move(temp, path, overwrite: true);
    }
}

public enum LoggerState
{
    Running,
    Stopped,
    NeverStarted,
}

/// <summary>Whether the logger is recording, as the viewer shows it.</summary>
public sealed record LoggerStatus(LoggerState State, DateTime? SinceUtc, string Message)
{
    /// <summary>Running needs a heartbeat no older than two intervals from a process that is still alive.</summary>
    public static LoggerStatus Evaluate(LoggerHeartbeat? beat, int heartbeatSeconds, DateTime nowUtc)
    {
        if (beat is null)
            return new(LoggerState.NeverStarted, null,
                "The logger has not run on this database: start ProcessLogger.Cli.exe or register it at logon (register-logon.ps1).");

        if (beat.StoppedUtc is { } stopped)
            return new(LoggerState.Stopped, stopped, $"The logger stopped at {stopped:yyyy-MM-dd HH:mm} UTC; nothing is being recorded.");

        var fresh = nowUtc - beat.LastBeatUtc <= TimeSpan.FromSeconds(heartbeatSeconds * 2);
        if (fresh && IsAlive(beat.ProcessId))
            return new(LoggerState.Running, beat.StartedUtc, $"Recording since {beat.StartedUtc:yyyy-MM-dd HH:mm} UTC.");

        return new(LoggerState.Stopped, beat.LastBeatUtc,
            $"The logger stopped without shutting down; last heartbeat {beat.LastBeatUtc:yyyy-MM-dd HH:mm} UTC. Nothing is being recorded.");
    }

    private static bool IsAlive(int processId)
    {
        try
        {
            using var process = Process.GetProcessById(processId);
            return !process.HasExited;
        }
        catch (ArgumentException)
        {
            return false;
        }
        catch (InvalidOperationException)
        {
            return false;
        }
        catch (System.ComponentModel.Win32Exception)
        {
            // HasExited on an elevated logger from the unelevated viewer is denied; it exists, so trust the heartbeat.
            return true;
        }
    }
}
