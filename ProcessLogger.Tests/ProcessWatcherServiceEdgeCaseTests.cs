using System.Threading;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using ProcessLogger.Core.Capture;
using ProcessLogger.Core.Data;
using ProcessLogger.Core.Memory;
using ProcessLogger.Core.Options;

namespace ProcessLogger.Tests;

/// <summary>PL-T7: the reconciler's edges - source filtering, unknown stops, cross-source fill, duration,
/// memory fields, events after shutdown, and one row per process however often it is reported.</summary>
public class ProcessWatcherServiceEdgeCaseTests
{
    private const int ReconcileWindowMs = 30;
    private static readonly TimeSpan Settle = TimeSpan.FromMilliseconds(200);
    private static int _pidCounter = 200_000;

    private TestDbContextFactory _dbFactory = null!;
    private FakeCaptureSource _etw = null!;
    private FakeCaptureSource _wmi = null!;
    private MemorySamplerService _memorySampler = null!;
    private ProcessWatcherService? _watcher;

    [SetUp]
    public void SetUp()
    {
        _dbFactory = new TestDbContextFactory();
        _etw = new FakeCaptureSource(CaptureSource.Etw);
        _wmi = new FakeCaptureSource(CaptureSource.Wmi);
        _memorySampler = new MemorySamplerService(NullLogger<MemorySamplerService>.Instance);
    }

    [TearDown]
    public void TearDown()
    {
        _watcher?.Dispose();
        _etw.Dispose();
        _wmi.Dispose();
        _memorySampler.Dispose();
        _dbFactory.Dispose();
    }

    private ProcessWatcherService StartWatcher(CaptureSource enabled = CaptureSource.Both)
    {
        _watcher = new ProcessWatcherService(
            [_etw, _wmi],
            new ProcessLoggerOptions { EnabledSources = enabled, ReconcileWindowMs = ReconcileWindowMs },
            _dbFactory,
            _memorySampler,
            NullLogger<ProcessWatcherService>.Instance);
        _watcher.Start();
        return _watcher;
    }

    private static ProcessLifecycleEvent Started(int pid, CaptureSource source, DateTime at, string name = "edge.exe",
        string? path = null, string? commandLine = null) =>
        new(ProcessLifecycleKind.Started, pid, null, name, path, commandLine, at, source);

    private static ProcessLifecycleEvent Stopped(int pid, CaptureSource source, DateTime at, string name = "edge.exe") =>
        new(ProcessLifecycleKind.Stopped, pid, null, name, null, null, at, source);

    private static int NextPid() => Interlocked.Increment(ref _pidCounter);

    private async Task<List<ProcessEvent>> GetRowsAsync()
    {
        await using var db = await _dbFactory.CreateDbContextAsync();
        return await db.ProcessEvents.AsNoTracking().ToListAsync();
    }

    [Test]
    public async Task EnabledSourcesEtw_IgnoresEventsFromAWmiSource()
    {
        StartWatcher(CaptureSource.Etw);
        var pid = NextPid();
        var opened = DateTime.UtcNow;

        _wmi.RaiseStart(Started(pid, CaptureSource.Wmi, opened));
        _wmi.RaiseStop(Stopped(pid, CaptureSource.Wmi, opened.AddMilliseconds(50)));
        await Task.Delay(Settle);

        Assert.That(await GetRowsAsync(), Is.Empty);
    }

    [Test]
    public async Task StopForANeverSeenPid_WritesNothing()
    {
        StartWatcher();

        _etw.RaiseStop(Stopped(NextPid(), CaptureSource.Etw, DateTime.UtcNow));
        _wmi.RaiseStop(Stopped(NextPid(), CaptureSource.Wmi, DateTime.UtcNow));
        await Task.Delay(Settle);

        Assert.That(await GetRowsAsync(), Is.Empty);
    }

    [Test]
    public async Task SecondSource_FillsANullPathFromTheFirst()
    {
        StartWatcher();
        var pid = NextPid();
        var opened = DateTime.UtcNow;

        // ETW first with no path (it can miss one), then WMI with its own resolved path.
        _etw.RaiseStart(Started(pid, CaptureSource.Etw, opened, path: null, commandLine: null));
        _wmi.RaiseStart(Started(pid, CaptureSource.Wmi, opened, path: @"C:\Tools\edge.exe", commandLine: "edge.exe --flag"));
        await Task.Delay(Settle);

        var rows = await GetRowsAsync();
        Assert.That(rows, Has.Count.EqualTo(1));
        Assert.That(rows[0].Source, Is.EqualTo(CaptureSource.Both));
        Assert.That(rows[0].Path, Is.EqualTo(@"C:\Tools\edge.exe"));
        Assert.That(rows[0].CommandLine, Is.EqualTo("edge.exe --flag"));
    }

    [Test]
    public async Task DurationMs_EqualsStopMinusOpen()
    {
        StartWatcher();
        var pid = NextPid();
        var opened = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);
        var closed = opened.AddMilliseconds(1234.5);

        _etw.RaiseStart(Started(pid, CaptureSource.Etw, opened));
        await Task.Delay(ReconcileWindowMs * 2);
        _etw.RaiseStop(Stopped(pid, CaptureSource.Etw, closed));
        await Task.Delay(Settle);

        var rows = await GetRowsAsync();
        Assert.That(rows, Has.Count.EqualTo(1));
        Assert.That(rows[0].OpenedUtc, Is.EqualTo(opened));
        Assert.That(rows[0].ClosedUtc, Is.EqualTo(closed));
        Assert.That(rows[0].DurationMs, Is.EqualTo((closed - opened).TotalMilliseconds).Within(0.001));
    }

    [Test]
    public async Task MemorySampleFields_AreWrittenOnStop()
    {
        StartWatcher();
        // This test process is alive and readable, so the real sampler takes real samples of it.
        var pid = Environment.ProcessId;
        var opened = DateTime.UtcNow;

        _etw.RaiseStart(Started(pid, CaptureSource.Etw, opened, name: "testhost.exe"));
        await Task.Delay(400); // several 50 ms sampler ticks
        _etw.RaiseStop(Stopped(pid, CaptureSource.Etw, DateTime.UtcNow, name: "testhost.exe"));
        await Task.Delay(Settle);

        var rows = await GetRowsAsync();
        Assert.That(rows, Has.Count.EqualTo(1));
        var row = rows[0];
        Assert.That(row.SampleCount, Is.GreaterThan(0));
        Assert.That(row.PeakWorkingSetBytes, Is.GreaterThan(0));
        Assert.That(row.PeakPrivateBytes, Is.GreaterThan(0));
        Assert.That(row.FinalWorkingSetBytes, Is.GreaterThan(0));
        Assert.That(row.FinalWorkingSetBytes, Is.LessThanOrEqualTo(row.PeakWorkingSetBytes));
    }

    [Test]
    public async Task AfterStop_FurtherRaisedEventsAreIgnored()
    {
        StartWatcher().Stop();

        _etw.RaiseStart(Started(NextPid(), CaptureSource.Etw, DateTime.UtcNow));
        _wmi.RaiseStart(Started(NextPid(), CaptureSource.Wmi, DateTime.UtcNow));
        await Task.Delay(Settle);

        Assert.That(await GetRowsAsync(), Is.Empty);
    }

    [Test]
    public async Task AfterDispose_FurtherRaisedEventsAreIgnored()
    {
        StartWatcher().Dispose();
        _watcher = null; // already disposed

        _etw.RaiseStart(Started(NextPid(), CaptureSource.Etw, DateTime.UtcNow));
        _wmi.RaiseStart(Started(NextPid(), CaptureSource.Wmi, DateTime.UtcNow));
        await Task.Delay(Settle);

        Assert.That(await GetRowsAsync(), Is.Empty);
    }

    [Test]
    public async Task RepeatedStartsForOnePid_FromBothSourcesAndLate_NeverYieldTwoRows()
    {
        StartWatcher();
        var pid = NextPid();
        var opened = DateTime.UtcNow;

        // Inside the reconcile window: both sources.
        _etw.RaiseStart(Started(pid, CaptureSource.Etw, opened));
        _wmi.RaiseStart(Started(pid, CaptureSource.Wmi, opened));
        await Task.Delay(ReconcileWindowMs * 2);

        // After the row is written: the process exits, then WMI's start arrives again late (it runs 1-2 s behind).
        _etw.RaiseStop(Stopped(pid, CaptureSource.Etw, opened.AddMilliseconds(100)));
        _wmi.RaiseStart(Started(pid, CaptureSource.Wmi, opened.AddMilliseconds(10)));
        await Task.Delay(Settle);

        var rows = await GetRowsAsync();
        Assert.That(rows, Has.Count.EqualTo(1));
        Assert.That(rows[0].Source, Is.EqualTo(CaptureSource.Both));
        Assert.That(rows[0].ClosedUtc, Is.Not.Null);
    }

    [Test]
    public async Task LateSecondSourceAfterExit_UpgradesTheSingleSourceRowInsteadOfAddingOne()
    {
        StartWatcher();
        var pid = NextPid();
        var opened = DateTime.UtcNow;

        _etw.RaiseStart(Started(pid, CaptureSource.Etw, opened));
        await Task.Delay(ReconcileWindowMs * 2); // written as Etw alone
        _etw.RaiseStop(Stopped(pid, CaptureSource.Etw, opened.AddMilliseconds(80)));
        await Task.Delay(50);
        _wmi.RaiseStart(Started(pid, CaptureSource.Wmi, opened.AddMilliseconds(5)));
        await Task.Delay(Settle);

        var rows = await GetRowsAsync();
        Assert.That(rows, Has.Count.EqualTo(1));
        Assert.That(rows[0].Source, Is.EqualTo(CaptureSource.Both));
    }
}
