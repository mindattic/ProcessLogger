# Code ledger: ProcessLogger

Every tracked source file and the ticket in this repo's tree that accounts for it (MAT-T484; method:
`mindattic-agent-standard/docs/build-up.md`). Regenerate with
`tickets ledger ProcessLogger`. Rows marked `assigned`
are written by agents and kept on regeneration; a folder row (ending in `/`) covers every file under it.

**Accounted: 50 of 50 files (100%).** Unseated: 0. Unaccounted: 0.

## Assigned

| Path | Ticket | How | Note |
|---|---|---|---|
| `Directory.Build.props` | PL-T65 | assigned | Build settings for every project, with the host membrane |
| `ProcessLogger.Cli/ProcessLoggerHostedService.cs` | PL-T65 | assigned | Migrates, turns on WAL, starts and stops the watchers |
| `ProcessLogger.Cli/Program.cs` | PL-T65 | assigned | Logger composition root (built membrane); history named PL-T31 only |
| `ProcessLogger.Core/Capture/EtwProcessCaptureSource.cs` | PL-T57 | assigned | Kernel ETW trace source |
| `ProcessLogger.Core/Capture/IProcessCaptureSource.cs` | PL-T57 | assigned | Capture source contract |
| `ProcessLogger.Core/Capture/PendingProcess.cs` | PL-T57 | assigned | Merge and reconcile state (pre-tree PL-T19, T38) |
| `ProcessLogger.Core/Capture/ProcessLifecycleEvent.cs` | PL-T57 | assigned | Event record |
| `ProcessLogger.Core/Capture/ProcessNames.cs` | PL-T66 | assigned | Stored name form shared by capture and the viewer's filter |
| `ProcessLogger.Core/Capture/ProcessPathHeuristics.cs` | PL-T58 | assigned | Path out of the ETW command line |
| `ProcessLogger.Core/Capture/ProcessWatcherService.cs` | PL-T57 | assigned | The reconciler (pre-tree PL-T20, T23, T37, T38); writes peaks on stop but changes for the reconciler |
| `ProcessLogger.Core/Capture/WmiProcessCaptureSource.cs` | PL-T57 | assigned | WMI start and stop source |
| `ProcessLogger.Core/Data/CaptureSource.cs` | PL-T66 | assigned | Source flags used by capture, settings and the viewer |
| `ProcessLogger.Core/Data/FocusEvent.cs` | PL-T66 | assigned | Focus row schema |
| `ProcessLogger.Core/Data/Migrations/20260925155501_InitialCreate.cs` | PL-T66 | assigned | generated: EF migration |
| `ProcessLogger.Core/Data/Migrations/20260925155501_InitialCreate.Designer.cs` | PL-T66 | assigned | generated: EF migration |
| `ProcessLogger.Core/Data/Migrations/20260925200434_AddProcessEventTitle.cs` | PL-T66 | assigned | generated: EF migration (Title column) |
| `ProcessLogger.Core/Data/Migrations/20260925200434_AddProcessEventTitle.Designer.cs` | PL-T66 | assigned | generated: EF migration |
| `ProcessLogger.Core/Data/Migrations/ProcessLoggerDbContextModelSnapshot.cs` | PL-T66 | assigned | generated: EF snapshot |
| `ProcessLogger.Core/Data/ProcessEvent.cs` | PL-T66 | assigned | Process row schema |
| `ProcessLogger.Core/Data/ProcessLoggerDbContext.cs` | PL-T66 | assigned | Schema, indexes and WAL for writer and reader at once |
| `ProcessLogger.Core/Data/ProcessLoggerDbContextFactory.cs` | PL-T66 | assigned | Design-time factory for dotnet ef |
| `ProcessLogger.Core/Focus/FocusWatcherService.cs` | PL-T59 | assigned | Foreground hook to focus rows (pre-tree PL-T21, T37) |
| `ProcessLogger.Core/Focus/NativeFocusMethods.cs` | PL-T59 | assigned | WinEvent P/Invoke |
| `ProcessLogger.Core/Interop/NativeProcessMethods.cs` | PL-T56 | assigned | Process P/Invoke for WMI capture (T57) and the memory sampler (T58), one feature |
| `ProcessLogger.Core/Logging/OperationalLogPolicy.cs` | PL-T28 | assigned | One level policy for both writers of MindAttic.Log (EF and framework at Warning) |
| `ProcessLogger.Core/Memory/MemorySample.cs` | PL-T58 | assigned | Peak memory result |
| `ProcessLogger.Core/Memory/MemorySamplerService.cs` | PL-T58 | assigned | 50 ms memory sampler |
| `ProcessLogger.Core/Options/ProcessLoggerOptions.cs` | PL-T31 | assigned | Vault settings app |
| `ProcessLogger.Core/Query/FocusEventQuery.cs` | PL-T62 | assigned | Focus query record |
| `ProcessLogger.Core/Query/FocusEventQueryService.cs` | PL-T62 | assigned | Focus queries; the viewer passes its sort through since PL-T72 |
| `ProcessLogger.Core/Query/ProcessEventQuery.cs` | PL-T62 | assigned | Process query record |
| `ProcessLogger.Core/Query/ProcessEventQueryService.cs` | PL-T62 | assigned | Process queries; the viewer passes its sort through since PL-T72 |
| `ProcessLogger.Core/Query/TextFilter.cs` | PL-T62 | assigned | Include and exclude filter (pre-tree PL-T38) |
| `ProcessLogger.Frontend/App.xaml` | PL-T61 | assigned | Application markup |
| `ProcessLogger.Frontend/App.xaml.cs` | PL-T61 | assigned | Viewer root for E2, and E4 since PL-T9 wired MindAttic.Log; history named PL-T31 |
| `ProcessLogger.Frontend/AssemblyInfo.cs` | PL-T61 | assigned | WPF template ThemeInfo attribute |
| `ProcessLogger.Frontend/MainWindow.xaml` | PL-T61 | assigned | WebView2 host |
| `ProcessLogger.Frontend/MainWindow.xaml.cs` | PL-T61 | assigned | Bridge for queries, columns, CSV export and Vault settings; logs to MindAttic.Log (PL-T9, PL-T76) |
| `ProcessLogger.Frontend/wwwroot/app.js` | PL-T61 | assigned | Filters (T62), CSV (T68), refresh, theme and columns (T69): one feature (pre-tree PL-T37) |
| `ProcessLogger.Frontend/wwwroot/index.html` | PL-T61 | assigned | Viewer markup |
| `ProcessLogger.Frontend/wwwroot/styles.css` | PL-T71 | assigned | Hand-rolled tokens and controls Components web owns (debt) |
| `ProcessLogger.Tests/FakeCaptureSource.cs` | PL-T57 | assigned | Test double for the reconciler |
| `ProcessLogger.Tests/FocusEventQueryServiceTests.cs` | PL-T62 | assigned | Tests the viewer's focus queries (the SPEC cites it under PL-T59) |
| `ProcessLogger.Tests/LampSettingsTests.cs` | PL-T31 | assigned | Proves the Vault settings |
| `ProcessLogger.Tests/MindAtticLogIntegrationTests.cs` | PL-T67 | assigned | Proves the MindAttic.Log database and phase-1 move |
| `ProcessLogger.Tests/ProcessEventQueryServiceTests.cs` | PL-T62 | assigned | Tests the process queries |
| `ProcessLogger.Tests/ProcessWatcherServiceEdgeCaseTests.cs` | PL-T7 | assigned | The reconciler's edges: source filter, unknown stops, fill, duration, memory, shutdown, one row per PID |
| `ProcessLogger.Tests/ProcessWatcherServiceTests.cs` | PL-T57 | assigned | Proves the merged row and ETW path preference (pre-tree PL-T19) |
| `ProcessLogger.Tests/TestDbContextFactory.cs` | PL-T66 | assigned | Tests build the real schema with Migrate() (pre-tree PL-T22) |
| `run.ps1` | PL-T43 | assigned | Shared run menu wrapper (credited to MAT-T302, MAT-T68 outside the tree); -Force shim removed with PL-T44 |

## Every file

| Path | Status | Ticket | From | Other tickets in its history |
|---|---|---|---|---|
| `Directory.Build.props` | accounted | PL-T65 | assigned |  |
| `ProcessLogger.Cli/ProcessLoggerHostedService.cs` | accounted | PL-T65 | assigned |  |
| `ProcessLogger.Cli/Program.cs` | accounted | PL-T65 | assigned |  |
| `ProcessLogger.Core/Capture/EtwProcessCaptureSource.cs` | accounted | PL-T57 | assigned |  |
| `ProcessLogger.Core/Capture/IProcessCaptureSource.cs` | accounted | PL-T57 | assigned |  |
| `ProcessLogger.Core/Capture/PendingProcess.cs` | accounted | PL-T57 | assigned |  |
| `ProcessLogger.Core/Capture/ProcessLifecycleEvent.cs` | accounted | PL-T57 | assigned |  |
| `ProcessLogger.Core/Capture/ProcessNames.cs` | accounted | PL-T66 | assigned |  |
| `ProcessLogger.Core/Capture/ProcessPathHeuristics.cs` | accounted | PL-T58 | assigned |  |
| `ProcessLogger.Core/Capture/ProcessWatcherService.cs` | accounted | PL-T57 | assigned |  |
| `ProcessLogger.Core/Capture/WmiProcessCaptureSource.cs` | accounted | PL-T57 | assigned |  |
| `ProcessLogger.Core/Data/CaptureSource.cs` | accounted | PL-T66 | assigned |  |
| `ProcessLogger.Core/Data/FocusEvent.cs` | accounted | PL-T66 | assigned |  |
| `ProcessLogger.Core/Data/Migrations/20260925155501_InitialCreate.cs` | accounted | PL-T66 | assigned |  |
| `ProcessLogger.Core/Data/Migrations/20260925155501_InitialCreate.Designer.cs` | accounted | PL-T66 | assigned |  |
| `ProcessLogger.Core/Data/Migrations/20260925200434_AddProcessEventTitle.cs` | accounted | PL-T66 | assigned |  |
| `ProcessLogger.Core/Data/Migrations/20260925200434_AddProcessEventTitle.Designer.cs` | accounted | PL-T66 | assigned |  |
| `ProcessLogger.Core/Data/Migrations/ProcessLoggerDbContextModelSnapshot.cs` | accounted | PL-T66 | assigned |  |
| `ProcessLogger.Core/Data/ProcessEvent.cs` | accounted | PL-T66 | assigned |  |
| `ProcessLogger.Core/Data/ProcessLoggerDbContext.cs` | accounted | PL-T66 | assigned |  |
| `ProcessLogger.Core/Data/ProcessLoggerDbContextFactory.cs` | accounted | PL-T66 | assigned |  |
| `ProcessLogger.Core/Focus/FocusWatcherService.cs` | accounted | PL-T59 | assigned |  |
| `ProcessLogger.Core/Focus/NativeFocusMethods.cs` | accounted | PL-T59 | assigned |  |
| `ProcessLogger.Core/Interop/NativeProcessMethods.cs` | accounted | PL-T56 | assigned |  |
| `ProcessLogger.Core/Logging/OperationalLogPolicy.cs` | accounted | PL-T28 | assigned |  |
| `ProcessLogger.Core/Memory/MemorySample.cs` | accounted | PL-T58 | assigned |  |
| `ProcessLogger.Core/Memory/MemorySamplerService.cs` | accounted | PL-T58 | assigned |  |
| `ProcessLogger.Core/Options/ProcessLoggerOptions.cs` | accounted | PL-T31 | assigned |  |
| `ProcessLogger.Core/Query/FocusEventQuery.cs` | accounted | PL-T62 | assigned |  |
| `ProcessLogger.Core/Query/FocusEventQueryService.cs` | accounted | PL-T62 | assigned |  |
| `ProcessLogger.Core/Query/ProcessEventQuery.cs` | accounted | PL-T62 | assigned |  |
| `ProcessLogger.Core/Query/ProcessEventQueryService.cs` | accounted | PL-T62 | assigned |  |
| `ProcessLogger.Core/Query/TextFilter.cs` | accounted | PL-T62 | assigned |  |
| `ProcessLogger.Frontend/App.xaml` | accounted | PL-T61 | assigned |  |
| `ProcessLogger.Frontend/App.xaml.cs` | accounted | PL-T61 | assigned |  |
| `ProcessLogger.Frontend/AssemblyInfo.cs` | accounted | PL-T61 | assigned |  |
| `ProcessLogger.Frontend/MainWindow.xaml` | accounted | PL-T61 | assigned |  |
| `ProcessLogger.Frontend/MainWindow.xaml.cs` | accounted | PL-T61 | assigned |  |
| `ProcessLogger.Frontend/wwwroot/app.js` | accounted | PL-T61 | assigned |  |
| `ProcessLogger.Frontend/wwwroot/index.html` | accounted | PL-T61 | assigned |  |
| `ProcessLogger.Frontend/wwwroot/styles.css` | accounted | PL-T71 | assigned |  |
| `ProcessLogger.Tests/FakeCaptureSource.cs` | accounted | PL-T57 | assigned |  |
| `ProcessLogger.Tests/FocusEventQueryServiceTests.cs` | accounted | PL-T62 | assigned |  |
| `ProcessLogger.Tests/LampSettingsTests.cs` | accounted | PL-T31 | assigned |  |
| `ProcessLogger.Tests/MindAtticLogIntegrationTests.cs` | accounted | PL-T67 | assigned |  |
| `ProcessLogger.Tests/ProcessEventQueryServiceTests.cs` | accounted | PL-T62 | assigned |  |
| `ProcessLogger.Tests/ProcessWatcherServiceEdgeCaseTests.cs` | accounted | PL-T7 | assigned |  |
| `ProcessLogger.Tests/ProcessWatcherServiceTests.cs` | accounted | PL-T57 | assigned |  |
| `ProcessLogger.Tests/TestDbContextFactory.cs` | accounted | PL-T66 | assigned |  |
| `run.ps1` | accounted | PL-T43 | assigned |  |
