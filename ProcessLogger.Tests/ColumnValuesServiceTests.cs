using ProcessLogger.Core.Data;
using ProcessLogger.Core.Query;

namespace ProcessLogger.Tests;

public class ColumnValuesServiceTests
{
    private TestDbContextFactory _dbFactory = null!;
    private ColumnValuesService _service = null!;

    [SetUp]
    public async Task SetUp()
    {
        _dbFactory = new TestDbContextFactory();
        _service = new ColumnValuesService(new ProcessEventQueryService(_dbFactory), new FocusEventQueryService(_dbFactory));

        var baseTime = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        await using var db = await _dbFactory.CreateDbContextAsync();
        db.ProcessEvents.AddRange(
            new ProcessEvent { ProcessId = 10, Name = "a.exe", Source = CaptureSource.Etw, OpenedUtc = baseTime, DurationMs = 1234.5 },
            new ProcessEvent { ProcessId = 11, Name = "b.exe", Source = CaptureSource.Etw, OpenedUtc = baseTime.AddSeconds(1) });
        db.FocusEvents.Add(new FocusEvent { ProcessId = 1, ProcessName = "Game.exe", WindowTitle = "My Game", FocusedAtUtc = baseTime });
        await db.SaveChangesAsync();
    }

    [TearDown]
    public void TearDown() => _dbFactory.Dispose();

    [Test]
    public async Task ProcessTextColumn_ReturnsDistinctValues()
    {
        var values = await _service.GetValuesAsync("process", "Name");

        Assert.That(values, Is.EquivalentTo(new[] { "a.exe", "b.exe" }));
    }

    [Test]
    public async Task EnumColumn_ReturnsNames()
    {
        var values = await _service.GetValuesAsync("process", "Source");

        Assert.That(values, Is.EqualTo(new[] { nameof(CaptureSource.Etw) }));
    }

    [Test]
    public async Task NumberColumn_ReturnsInvariantText_AndKeepsNull()
    {
        var values = await _service.GetValuesAsync("process", "DurationMs");

        Assert.That(values, Is.EquivalentTo(new[] { "1234.5", null }));
    }

    [Test]
    public async Task FocusColumn_ReadsTheFocusLog()
    {
        var values = await _service.GetValuesAsync("focus", "WindowTitle");

        Assert.That(values, Is.EqualTo(new[] { "My Game" }));
    }

    [Test]
    public async Task UnknownColumn_ReturnsEmpty()
    {
        Assert.That(await _service.GetValuesAsync("process", "NoSuchColumn"), Is.Empty);
        Assert.That(await _service.GetValuesAsync("focus", "Name"), Is.Empty);
    }
}
