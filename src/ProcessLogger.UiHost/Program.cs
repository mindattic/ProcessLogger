using ProcessLogger.Contract;
using ProcessLogger.UiHost;
using MindAttic.Components.Electron.Host;

var builder = WebApplication.CreateBuilder(args);
builder.AddElectronHost(host => host.SingleInstance = true);
builder.AddContract<IProcessLoggerMethods, AppMethods>();

var app = builder.Build();
app.MapElectronHost();
app.Services.GetRequiredService<IElectronState>().Set(
    ProcessLoggerStatePaths.AppStatus,
    new AppStatusState(DateTimeOffset.UtcNow.ToString("O"), 0));
app.Run();
