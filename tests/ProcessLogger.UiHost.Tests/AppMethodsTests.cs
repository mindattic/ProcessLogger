using System.Text.Json.Nodes;
using MindAttic.Components.Electron.Host;
using ProcessLogger.Contract;
using ProcessLogger.Core.Options;

namespace ProcessLogger.UiHost.Tests;

public class AppMethodsTests
{
    private UiHostFixture _fixture = null!;

    [SetUp]
    public async Task SetUp() => _fixture = await UiHostFixture.StartAsync();

    [TearDown]
    public async Task TearDown() => await _fixture.DisposeAsync();

    private static string?[] Names(JsonObject result, string key) =>
        result["rows"]!.AsArray().Select(r => r![key]?.GetValue<string>()).ToArray();

    [Test]
    public async Task ProcessesQuery_DefaultsToNewestFirst_AsIsoUtcRows()
    {
        var result = await _fixture.ResultAsync(ProcessLoggerMethodNames.ProcessesQuery);

        Assert.That(Names(result, "name"), Is.EqualTo(new[] { "code.exe", "chrome.exe", "notepad.exe" }));
        var code = result["rows"]![0]!;
        Assert.That(code["openedUtc"]!.GetValue<string>(), Is.EqualTo("2026-01-01T00:00:02.0000000Z"));
        Assert.That(code["closedUtc"]!.GetValue<string>(), Is.EqualTo("2026-01-01T00:00:05.0000000Z"));
        Assert.That(code["source"]!.GetValue<string>(), Is.EqualTo("Both"));
    }

    [Test]
    public async Task ProcessesQuery_IncludeAndExclude_PartialTextByDefault()
    {
        var result = await _fixture.ResultAsync(ProcessLoggerMethodNames.ProcessesQuery,
            new JsonObject { ["include"] = "o", ["exclude"] = "CHROME" });

        Assert.That(Names(result, "name"), Is.EqualTo(new[] { "code.exe", "notepad.exe" }));
    }

    [Test]
    public async Task ProcessesQuery_BlankInclude_IsNoFilter()
    {
        var result = await _fixture.ResultAsync(ProcessLoggerMethodNames.ProcessesQuery, new JsonObject { ["include"] = "  " });

        Assert.That(result["rows"]!.AsArray(), Has.Count.EqualTo(3));
    }

    [Test]
    public async Task ProcessesQuery_RegexMode()
    {
        var result = await _fixture.ResultAsync(ProcessLoggerMethodNames.ProcessesQuery,
            new JsonObject { ["include"] = "^(code|notepad)\\.exe$", ["includeMode"] = "Regex" });

        Assert.That(Names(result, "name"), Is.EqualTo(new[] { "code.exe", "notepad.exe" }));
    }

    [Test]
    public async Task ProcessesQuery_InvalidRegex_IsTheCallsError()
    {
        var frame = await _fixture.CallAsync(ProcessLoggerMethodNames.ProcessesQuery,
            new JsonObject { ["include"] = "(", ["includeMode"] = "Regex" });

        Assert.That(frame["result"], Is.Null);
        Assert.That(frame["error"]!["code"]!.GetValue<int>(), Is.EqualTo(JsonRpcErrorCodes.InvalidParams));
        Assert.That(frame["error"]!["message"]!.GetValue<string>(), Is.Not.Empty);
    }

    [Test]
    public async Task ProcessesQuery_Take_CutsTheRows()
    {
        var result = await _fixture.ResultAsync(ProcessLoggerMethodNames.ProcessesQuery, new JsonObject { ["take"] = 2 });

        Assert.That(Names(result, "name"), Is.EqualTo(new[] { "code.exe", "chrome.exe" }));
    }

    [Test]
    public async Task ProcessesQuery_SortByName_Ascending()
    {
        var result = await _fixture.ResultAsync(ProcessLoggerMethodNames.ProcessesQuery,
            new JsonObject { ["sortBy"] = "Name", ["descending"] = false });

        Assert.That(Names(result, "name"), Is.EqualTo(new[] { "chrome.exe", "code.exe", "notepad.exe" }));
    }

    [Test]
    public async Task ProcessesQuery_WithoutSortColumn_FallsBackToNewestFirst()
    {
        var result = await _fixture.ResultAsync(ProcessLoggerMethodNames.ProcessesQuery, new JsonObject { ["descending"] = false });

        Assert.That(Names(result, "name"), Is.EqualTo(new[] { "code.exe", "chrome.exe", "notepad.exe" }));
    }

    [Test]
    public async Task FocusQuery_FiltersAndMapsRows()
    {
        var result = await _fixture.ResultAsync(ProcessLoggerMethodNames.FocusQuery, new JsonObject { ["include"] = "terminal" });

        var rows = result["rows"]!.AsArray();
        Assert.That(rows, Has.Count.EqualTo(1));
        Assert.That(rows[0]!["windowTitle"]!.GetValue<string>(), Is.EqualTo("Terminal"));
        Assert.That(rows[0]!["focusLostAtUtc"]!.GetValue<string>(), Is.EqualTo("2026-01-01T00:00:03.0000000Z"));
    }

    [Test]
    public async Task ColumnsValues_KnownColumn_ReturnsInvariantText()
    {
        var result = await _fixture.ResultAsync(ProcessLoggerMethodNames.ColumnsValues,
            new JsonObject { ["entity"] = "process", ["column"] = "Source" });

        Assert.That(result["values"]!.AsArray().Select(v => v!.GetValue<string>()), Is.EquivalentTo(new[] { "Etw", "Wmi", "Both" }));
    }

    [Test]
    public async Task ColumnsValues_UnknownColumn_IsEmpty()
    {
        var result = await _fixture.ResultAsync(ProcessLoggerMethodNames.ColumnsValues,
            new JsonObject { ["entity"] = "focus", ["column"] = "NoSuchColumn" });

        Assert.That(result["values"]!.AsArray(), Is.Empty);
    }

    [Test]
    public async Task ExportCsv_WritesTheFile_AndReturnsItsName()
    {
        var path = Path.Combine(_fixture.Directory, "export.csv");

        var result = await _fixture.ResultAsync(ProcessLoggerMethodNames.ExportCsv,
            new JsonObject { ["entity"] = "process", ["path"] = path, ["csv"] = "Name\nnotepad.exe\n" });

        Assert.That(result["fileName"]!.GetValue<string>(), Is.EqualTo("export.csv"));
        Assert.That(File.ReadAllText(path), Is.EqualTo("Name\nnotepad.exe\n"));
    }

    [Test]
    public async Task SettingsOpen_WithoutVault_NamesTheSettingsFile()
    {
        var result = await _fixture.ResultAsync(ProcessLoggerMethodNames.SettingsOpen);

        Assert.That(result["message"]!.GetValue<string>(), Does.Contain(_fixture.SettingsStore.FilePath));
    }

    [Test]
    public async Task SettingsState_SnapshotThenPatchedWhenTheFileChanges()
    {
        await _fixture.ResultAsync("state.subscribe", new JsonObject { ["paths"] = new JsonArray(ProcessLoggerStatePaths.Settings) });
        var snapshot = await _fixture.NotificationAsync("state.snapshot");
        Assert.That(snapshot["value"]!["refreshSeconds"]!.GetValue<int>(), Is.EqualTo(3));
        Assert.That(snapshot["value"]!["theme"]!.GetValue<string>(), Is.EqualTo("system"));

        _fixture.SettingsStore.Save(new ProcessLoggerOptions { RefreshIntervalSeconds = 7, Theme = "Dark" });

        var patch = await _fixture.NotificationAsync("state.patch");
        Assert.That(patch["path"]!.GetValue<string>(), Is.EqualTo(ProcessLoggerStatePaths.Settings));
        Assert.That(_fixture.Host.Service<IElectronState>().Get<ProcessloggerSettingsState>(ProcessLoggerStatePaths.Settings),
            Is.EqualTo(new ProcessloggerSettingsState(7, ProcessloggerSettingsStateTheme.Dark)));
    }
}
