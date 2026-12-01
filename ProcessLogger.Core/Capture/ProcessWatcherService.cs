using System.Collections.Concurrent;
using System.ComponentModel;
using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ProcessLogger.Core.Data;
using ProcessLogger.Core.Memory;
using ProcessLogger.Core.Options;

namespace ProcessLogger.Core.Capture;

/// <summary>
/// Owns whichever capture source(s) are enabled and reconciles their events: if both the ETW and
/// WMI sources report the same PID within <see cref="ProcessLoggerOptions.ReconcileWindowMs"/> of
/// each other, they're merged into a single row (<see cref="CaptureSource.Both"/>, preferring
/// ETW's richer path/command line); otherwise the row reflects whichever single source reported
/// it. The same PID-keyed matching closes the correct open row on stop instead of duplicating it.
/// </summary>
public sealed class ProcessWatcherService : IDisposable
{
    private readonly TimeSpan _reconcileWindow;
    private readonly IReadOnlyList<IProcessCaptureSource> _sources;
    private readonly IDbContextFactory<ProcessLoggerDbContext> _dbContextFactory;
    private readonly MemorySamplerService _memorySampler;
    private readonly ILogger<ProcessWatcherService> _logger;
    private readonly ConcurrentDictionary<int, PendingProcess> _active = new();

    /// <summary>Which sources had reported each recently exited PID. The WMI source runs ~1-2s
    /// behind ETW, so for a short-lived process its start can arrive after ETW already reported the
    /// exit; without this, that late start would open a second, duplicate row for the same process.</summary>
    private readonly ConcurrentDictionary<int, ClosedProcess> _recentlyClosed = new();
    private static readonly TimeSpan LateStartGrace = TimeSpan.FromSeconds(10);

    /// <summary>How far after the first source's start a late report from the other source still counts as
    /// confirming the same process (WMI runs ~1-2s behind ETW), upgrading the already-written row to Both.</summary>
    private static readonly TimeSpan LateConfirmWindow = TimeSpan.FromSeconds(5);

    private sealed record ClosedProcess(CaptureSource Seen, PendingProcess Entry);
    private readonly SemaphoreSlim _writeGate = new(1, 1);

    public ProcessWatcherService(
        IEnumerable<IProcessCaptureSource> allSources,
        ProcessLoggerOptions options,
        IDbContextFactory<ProcessLoggerDbContext> dbContextFactory,
        MemorySamplerService memorySampler,
        ILogger<ProcessWatcherService> logger)
    {
        _sources = allSources.Where(s => options.EnabledSources.HasFlag(s.Source)).ToList();
        _reconcileWindow = TimeSpan.FromMilliseconds(options.ReconcileWindowMs);
        _dbContextFactory = dbContextFactory;
        _memorySampler = memorySampler;
        _logger = logger;

        if (_sources.Count == 0)
        {
            _logger.LogWarning("No capture sources are enabled; ProcessLogger will record nothing.");
        }
    }

    public void Start()
    {
        foreach (var source in _sources)
        {
            source.ProcessStarted += OnProcessStarted;
            source.ProcessStopped += OnProcessStopped;
            source.Start();
        }
    }

    private void OnProcessStarted(object? sender, ProcessLifecycleEvent evt)
    {
        var entry = new PendingProcess(evt);
        if (!_active.ContainsKey(evt.ProcessId)
            && _recentlyClosed.TryGetValue(evt.ProcessId, out var closed)
            && IsLateConfirmation(closed.Entry, evt))
        {
            // A late report of a process that has already exited and been recorded - not a new
            // process (a genuinely reused PID would be reported outside this window, or under a
            // different image name). If it's the other source confirming the row for the first
            // time, mark it Both; if it's the same source repeating itself (e.g. WMI re-delivering
            // a start it already contributed), there's nothing left to do - either way, it's not a
            // second row.
            if ((closed.Seen & evt.Source) == 0)
            {
                lock (closed.Entry.Gate)
                {
                    closed.Entry.Merge(evt);
                }
                _ = UpgradeSourceQuietlyAsync(closed.Entry);
            }
            return;
        }

        if (_active.TryAdd(evt.ProcessId, entry))
        {
            BeginTracking(entry);
            return;
        }

        if (!_active.TryGetValue(evt.ProcessId, out var existing))
        {
            return;
        }

        bool sameSourceAgain;
        lock (existing.Gate)
        {
            sameSourceAgain = (existing.SourceSeen & evt.Source) != 0;
        }

        if (sameSourceAgain)
        {
            // The same source reporting a start for a PID it already reported means the old
            // process exited without a stop we saw (WMI can drop events) and Windows reused its
            // PID. Merging would silently swallow the new process; track it as its own row.
            if (_active.TryUpdate(evt.ProcessId, entry, existing))
            {
                _memorySampler.StopSampling(evt.ProcessId);
                BeginTracking(entry);
            }
            return;
        }

        bool bothSeen;
        lock (existing.Gate)
        {
            existing.Merge(evt);
            bothSeen = existing.SourceSeen == CaptureSource.Both;
        }

        if (bothSeen)
        {
            // Persists now if the reconcile window is still open; if the row was already written as
            // single-source (the other source confirmed late), this upgrades it to Both.
            _ = UpgradeSourceQuietlyAsync(existing);
        }
    }

    private static bool IsLateConfirmation(PendingProcess entry, ProcessLifecycleEvent evt)
    {
        string name;
        lock (entry.Gate)
        {
            name = entry.Name;
        }
        return (evt.TimestampUtc - entry.OpenedUtc).Duration() <= LateConfirmWindow
               && ProcessNames.SameImage(name, evt.Name);
    }

    /// <summary>Makes the persisted row's Source match what the entry has seen so far (a late second
    /// source turns a single-source row into Both). Logs rather than throws.</summary>
    private async Task UpgradeSourceQuietlyAsync(PendingProcess entry)
    {
        try
        {
            var dbId = await GetOrCreatePersistTask(entry);
            CaptureSource seen;
            lock (entry.Gate)
            {
                seen = entry.SourceSeen;
            }

            await _writeGate.WaitAsync();
            try
            {
                await using var db = await _dbContextFactory.CreateDbContextAsync();
                var row = await db.ProcessEvents.FindAsync(dbId);
                if (row is null || (row.Source | seen) == row.Source)
                {
                    return;
                }
                row.Source |= seen;
                await db.SaveChangesAsync();
            }
            finally
            {
                _writeGate.Release();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to record the second capture source for PID {ProcessId}.", entry.ProcessId);
        }
    }

    private void OnProcessStopped(object? sender, ProcessLifecycleEvent evt)
    {
        if (!_active.TryRemove(evt.ProcessId, out var entry))
        {
            // A stop for a process we never saw start — it was already running before this
            // watcher launched. Nothing to close out.
            return;
        }

        CaptureSource seen;
        lock (entry.Gate)
        {
            seen = entry.SourceSeen;
        }
        var closed = new ClosedProcess(seen, entry);
        _recentlyClosed[evt.ProcessId] = closed;
        _ = ForgetClosedAsync(evt.ProcessId, closed);

        // Stop sampling now, at the exit, not after the persist completes: by then the PID may
        // already belong to a new process whose own sampler this would tear down.
        var sample = _memorySampler.StopSampling(evt.ProcessId);
        _ = HandleStopAsync(entry, evt, sample);
    }

    /// <summary>Starts memory sampling at the process's start (so a process that lives shorter than
    /// the reconcile window still gets samples) and schedules its reconcile-and-persist.</summary>
    private void BeginTracking(PendingProcess entry)
    {
        _recentlyClosed.TryRemove(entry.ProcessId, out _);
        _memorySampler.StartSampling(entry.ProcessId);
        _ = ScheduleFinalizeAsync(entry);
    }

    private async Task ForgetClosedAsync(int processId, ClosedProcess closed)
    {
        await Task.Delay(LateStartGrace);
        _recentlyClosed.TryRemove(new KeyValuePair<int, ClosedProcess>(processId, closed));
    }

    private async Task ScheduleFinalizeAsync(PendingProcess entry)
    {
        await Task.Delay(_reconcileWindow);
        await PersistQuietlyAsync(entry);
    }

    /// <summary>Awaits the shared persist task for a fire-and-forget caller that doesn't need the
    /// resulting row id, logging (instead of losing as an unobserved task exception) any failure
    /// - e.g. the database being briefly unavailable.</summary>
    private async Task PersistQuietlyAsync(PendingProcess entry)
    {
        try
        {
            await GetOrCreatePersistTask(entry);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to persist process start for PID {ProcessId}.", entry.ProcessId);
        }
    }

    private async Task HandleStopAsync(PendingProcess entry, ProcessLifecycleEvent stopEvt, MemorySample sample)
    {
        long dbId;
        try
        {
            dbId = await GetOrCreatePersistTask(entry);
        }
        catch (Exception ex)
        {
            // The row was never written, so there's nothing to close out.
            _logger.LogError(ex, "Failed to persist process start before recording exit for PID {ProcessId}.", entry.ProcessId);
            return;
        }

        await _writeGate.WaitAsync();
        try
        {
            await using var db = await _dbContextFactory.CreateDbContextAsync();
            var row = await db.ProcessEvents.FindAsync(dbId);
            if (row is null)
            {
                return;
            }

            row.ClosedUtc = stopEvt.TimestampUtc;
            row.DurationMs = (stopEvt.TimestampUtc - entry.OpenedUtc).TotalMilliseconds;
            row.PeakWorkingSetBytes = sample.PeakWorkingSetBytes;
            row.PeakPrivateBytes = sample.PeakPrivateBytes;
            row.FinalWorkingSetBytes = sample.FinalWorkingSetBytes;
            row.SampleCount = sample.SampleCount;

            await db.SaveChangesAsync();

            // Debug, not Information (PL-T28): the row just written already says this, and at Information these
            // per-process lines filled the operational log at ~1.7 GB a day.
            _logger.LogDebug("- {Name} (PID {ProcessId}) ran {DurationMs:F0}ms, peak WS {PeakWorkingSetBytes} bytes, {SampleCount} samples",
                entry.Name, entry.ProcessId, row.DurationMs, row.PeakWorkingSetBytes, row.SampleCount);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to record process exit for PID {ProcessId}.", entry.ProcessId);
        }
        finally
        {
            _writeGate.Release();
        }
    }

    /// <summary>
    /// Lazily starts (once) and returns the shared insert task for this process, so every caller
    /// racing to finalize the same <see cref="PendingProcess"/> awaits one insert, not several.
    /// </summary>
    private Task<long> GetOrCreatePersistTask(PendingProcess entry)
    {
        lock (entry.Gate)
        {
            entry.PersistTask ??= PersistAsync(entry);
            return entry.PersistTask;
        }
    }

    private async Task<long> PersistAsync(PendingProcess entry)
    {
        string? parentName = null;
        if (entry.ParentProcessId is int parentPid)
        {
            try
            {
                using var parent = Process.GetProcessById(parentPid);
                parentName = parent.ProcessName;
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or Win32Exception)
            {
                // ArgumentException: no such PID at all. InvalidOperationException: it exited
                // between the lookup and reading this property. Win32Exception: it's a protected/
                // elevated process we can't query as this user. All three are best-effort misses,
                // not failures.
            }
        }

        // Best-effort: a console/background process never gets a main window, and even a GUI one
        // may not have created its window yet by the time the reconcile window elapses.
        string? title = null;
        try
        {
            using var process = Process.GetProcessById(entry.ProcessId);
            var mainWindowTitle = process.MainWindowTitle;
            title = string.IsNullOrEmpty(mainWindowTitle) ? null : mainWindowTitle;
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or Win32Exception)
        {
            // Already exited (or inaccessible) by the time we looked it up.
        }

        var row = new ProcessEvent
        {
            ProcessId = entry.ProcessId,
            ParentProcessId = entry.ParentProcessId,
            ParentProcessName = parentName,
            Name = entry.Name,
            Title = title,
            Path = entry.Path,
            CommandLine = entry.CommandLine,
            Source = entry.SourceSeen,
            OpenedUtc = entry.OpenedUtc,
        };

        await _writeGate.WaitAsync();
        try
        {
            await using var db = await _dbContextFactory.CreateDbContextAsync();
            db.ProcessEvents.Add(row);
            await db.SaveChangesAsync();
        }
        finally
        {
            _writeGate.Release();
        }

        // Debug (PL-T28): duplicates the ProcessEvents row; see HandleStopAsync.
        _logger.LogDebug("+ [{Source}] {Name} (PID {ProcessId}, parent {ParentName})",
            entry.SourceSeen, entry.Name, entry.ProcessId, parentName ?? "?");

        return row.Id;
    }

    public void Stop()
    {
        foreach (var source in _sources)
        {
            source.ProcessStarted -= OnProcessStarted;
            source.ProcessStopped -= OnProcessStopped;
            source.Stop();
        }
    }

    public void Dispose()
    {
        Stop();
        foreach (var source in _sources)
        {
            source.Dispose();
        }
        _writeGate.Dispose();
    }
}
