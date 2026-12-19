using ProcessLogger.Contract;
using ProcessLogger.UiHost;
using MindAttic.Components.Electron.Host;

var builder = WebApplication.CreateBuilder(args);
builder.AddElectronHost(host => host.SingleInstance = true);
builder.AddContract<IProcessLoggerMethods, AppMethods>();

var app = builder.Build();
app.MapElectronHost();
app.Run();
