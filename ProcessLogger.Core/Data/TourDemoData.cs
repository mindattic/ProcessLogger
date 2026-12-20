using Microsoft.EntityFrameworkCore;

namespace ProcessLogger.Core.Data;

/// <summary>The demo database a tour (MINDATTIC_TOUR=1) shows: plausible, invented process and focus rows from the
/// last two hours, so every TourGroup stop (chrome, code, msedge, Focus on Code) has rows and nothing of this machine
/// is on screen.</summary>
public static class TourDemoData
{
    private sealed record DemoApp(string Name, string Path, string? Parent, long WorkingSetMb);

    private static readonly DemoApp[] Apps =
    [
        new("chrome.exe", @"C:\Program Files\Google\Chrome\Application\chrome.exe", "chrome.exe", 180),
        new("code.exe", @"C:\Program Files\Microsoft VS Code\Code.exe", "code.exe", 240),
        new("msedge.exe", @"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe", "msedge.exe", 150),
        new("explorer.exe", @"C:\Windows\explorer.exe", null, 120),
        new("notepad.exe", @"C:\Windows\System32\notepad.exe", "explorer.exe", 20),
        new("powershell.exe", @"C:\Windows\System32\WindowsPowerShell\v1.0\powershell.exe", "explorer.exe", 70),
        new("git.exe", @"C:\Program Files\Git\cmd\git.exe", "code.exe", 12),
        new("dotnet.exe", @"C:\Program Files\dotnet\dotnet.exe", "code.exe", 95),
        new("node.exe", @"C:\Program Files\nodejs\node.exe", "code.exe", 85),
        new("conhost.exe", @"C:\Windows\System32\conhost.exe", "powershell.exe", 8),
        new("SearchHost.exe", @"C:\Windows\SystemApps\SearchHost.exe", null, 60),
        new("Spotify.exe", @"C:\Program Files\Spotify\Spotify.exe", "explorer.exe", 210),
    ];

    private static readonly (int ProcessId, string Name, string Title)[] FocusWindows =
    [
        (4120, "Code", "README.md - demo-project - Visual Studio Code"),
        (4120, "Code", "Program.cs - demo-project - Visual Studio Code"),
        (4120, "Code", "Terminal - demo-project - Visual Studio Code"),
        (5308, "chrome", "Release notes - Google Chrome"),
        (6012, "msedge", "Documentation - Microsoft Edge"),
        (1244, "explorer", "Downloads"),
        (7720, "notepad", "notes.txt - Notepad"),
    ];

    /// <summary>A fresh demo database in its own temp folder, migrated and seeded; returns its path.</summary>
    public static string CreateDatabase(DateTime nowUtc)
    {
        var folder = Path.Combine(Path.GetTempPath(), "ProcessLogger-tour-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        var databasePath = Path.Combine(folder, "processlogger-tour.db");

        using var db = new ProcessLoggerDbContext(ProcessLoggerDbContext.BuildOptions(databasePath));
        db.Database.Migrate();
        Seed(db, nowUtc);
        return databasePath;
    }

    /// <summary>Adds 160 process rows and 60 focus rows spread over the two hours before <paramref name="nowUtc"/>.</summary>
    public static void Seed(ProcessLoggerDbContext db, DateTime nowUtc)
    {
        var random = new Random(93);
        for (var i = 0; i < 160; i++)
        {
            var app = Apps[random.Next(Apps.Length)];
            var opened = nowUtc.AddSeconds(-random.Next(10, 7200));
            var running = random.Next(4) == 0;
            var closedBy = (int)Math.Min(900_000, (nowUtc - opened).TotalMilliseconds);
            var durationMs = running ? (double?)null : random.Next(200, Math.Max(201, closedBy));
            var peak = app.WorkingSetMb * 1024 * 1024 + random.Next(0, 64) * 1024 * 1024L;
            db.ProcessEvents.Add(new ProcessEvent
            {
                ProcessId = random.Next(1000, 60000),
                ParentProcessId = app.Parent is null ? null : random.Next(1000, 60000),
                ParentProcessName = app.Parent,
                Name = app.Name,
                Path = app.Path,
                Source = random.Next(3) == 0 ? CaptureSource.Both : CaptureSource.Etw,
                OpenedUtc = opened,
                ClosedUtc = durationMs is { } ms ? opened.AddMilliseconds(ms) : null,
                DurationMs = durationMs,
                PeakWorkingSetBytes = peak,
                PeakPrivateBytes = peak / 2,
                FinalWorkingSetBytes = running ? null : peak * 3 / 4,
                SampleCount = random.Next(1, 120),
            });
        }

        var focusedAt = nowUtc.AddMinutes(-100);
        for (var i = 0; i < 60; i++)
        {
            // Code is in front about half the time, as on a working day.
            var window = random.Next(2) == 0 ? FocusWindows[random.Next(3)] : FocusWindows[random.Next(FocusWindows.Length)];
            var lostAt = focusedAt.AddSeconds(random.Next(15, 180));
            db.FocusEvents.Add(new FocusEvent
            {
                ProcessId = window.ProcessId,
                ProcessName = window.Name,
                WindowTitle = window.Title,
                FocusedAtUtc = focusedAt,
                FocusLostAtUtc = i == 59 ? null : lostAt,
            });
            focusedAt = lostAt;
        }

        db.SaveChanges();
    }
}
