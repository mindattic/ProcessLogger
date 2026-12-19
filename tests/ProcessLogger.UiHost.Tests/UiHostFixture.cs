using System.Net.WebSockets;
using System.Text.Json.Nodes;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MindAttic.Components.Electron.Host.Testing;
using MindAttic.Vault.Settings;
using ProcessLogger.Core.Data;
using ProcessLogger.Core.Options;
using ProcessLogger.UiHost;

namespace ProcessLogger.UiHost.Tests;

/// <summary>The UiHost on an in-memory Electron host, over a throwaway file-backed SQLite database (migrated as
/// production does) and a throwaway Vault settings file, with Vault.Desktop never launched.</summary>
internal sealed class UiHostFixture : IAsyncDisposable
{
    public static readonly DateTime BaseTime = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

    private int _nextId = 100;

    private UiHostFixture(string directory, JsonSettingsStore<ProcessLoggerOptions> settingsStore, ElectronTestHost host, WebSocket socket)
    {
        Directory = directory;
        SettingsStore = settingsStore;
        Host = host;
        Socket = socket;
    }

    public string Directory { get; }
    public JsonSettingsStore<ProcessLoggerOptions> SettingsStore { get; }
    public ElectronTestHost Host { get; }
    public WebSocket Socket { get; }

    public static async Task<UiHostFixture> StartAsync()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"processlogger-uihost-tests-{Guid.NewGuid():N}");
        System.IO.Directory.CreateDirectory(directory);
        var databasePath = Path.Combine(directory, "processlogger.db");
        await SeedAsync(databasePath);

        var settingsStore = new JsonSettingsStore<ProcessLoggerOptions>(Path.Combine(directory, "settings"));
        var host = await ElectronTestHost.StartAsync(
            configure: o => { o.AppName = "ProcessLogger"; o.HostName = "ProcessLogger.UiHost"; },
            build: b => b.AddProcessLoggerContract(databasePath, settingsStore, _ => false));
        var (socket, _) = await host.HelloAsync(role: "electron");
        return new UiHostFixture(directory, settingsStore, host, socket);
    }

    private static async Task SeedAsync(string databasePath)
    {
        await using var db = new ProcessLoggerDbContext(ProcessLoggerDbContext.BuildOptions(databasePath));
        await db.Database.MigrateAsync();
        db.ProcessEvents.AddRange(
            new ProcessEvent { ProcessId = 10, Name = "notepad.exe", Source = CaptureSource.Etw, OpenedUtc = BaseTime, DurationMs = 1500 },
            new ProcessEvent { ProcessId = 11, Name = "chrome.exe", Source = CaptureSource.Wmi, OpenedUtc = BaseTime.AddSeconds(1) },
            new ProcessEvent { ProcessId = 12, Name = "code.exe", Source = CaptureSource.Both, OpenedUtc = BaseTime.AddSeconds(2), ClosedUtc = BaseTime.AddSeconds(5) });
        db.FocusEvents.AddRange(
            new FocusEvent { ProcessId = 1, ProcessName = "Game.exe", WindowTitle = "My Game", FocusedAtUtc = BaseTime },
            new FocusEvent { ProcessId = 2, ProcessName = "WindowsTerminal.exe", WindowTitle = "Terminal", FocusedAtUtc = BaseTime.AddSeconds(1), FocusLostAtUtc = BaseTime.AddSeconds(3) });
        await db.SaveChangesAsync();
    }

    /// <summary>Calls a method and returns its response frame (result or error), skipping notifications.</summary>
    public async Task<JsonObject> CallAsync(string method, JsonObject? parameters = null)
    {
        var id = _nextId++;
        var request = new JsonObject { ["jsonrpc"] = "2.0", ["id"] = id, ["method"] = method, ["params"] = parameters ?? new JsonObject() };
        await ElectronTestHost.SendAsync(Socket, request.ToJsonString());
        while (true)
        {
            var frame = (JsonObject)(await ElectronTestHost.ReceiveAsync(Socket, Timeout)).Message!;
            if (frame["id"]?.GetValue<int>() == id) return frame;
        }
    }

    /// <summary>The result of a call that must succeed.</summary>
    public async Task<JsonObject> ResultAsync(string method, JsonObject? parameters = null)
    {
        var frame = await CallAsync(method, parameters);
        Assert.That(frame["error"], Is.Null, () => $"{method} failed: {frame["error"]}");
        return (JsonObject)frame["result"]!;
    }

    /// <summary>The next notification named <paramref name="method"/>.</summary>
    public async Task<JsonObject> NotificationAsync(string method)
    {
        while (true)
        {
            var frame = (JsonObject)(await ElectronTestHost.ReceiveAsync(Socket, Timeout)).Message!;
            if (frame["id"] is null && frame["method"]?.GetValue<string>() == method) return (JsonObject)frame["params"]!;
        }
    }

    public async ValueTask DisposeAsync()
    {
        Socket.Dispose();
        await Host.DisposeAsync();
        SqliteConnection.ClearAllPools();
        System.IO.Directory.Delete(Directory, recursive: true);
    }
}
