---
layer: plan
status: living
ticket: PL-T95
---
# ProcessLogger: Electron port, callers and inventory

The viewer `ProcessLogger.Frontend.exe` (a WPF window around WebView2 serving `wwwroot/` on
`https://processlogger.local/`) becomes `ProcessLogger.Electron.exe` with its backend
`resources\backend\ProcessLogger.UiHost.exe` (MAT-T732, `mindattic-agent-standard/docs/ELECTRON-STANDARD.md`).
It is a shape-B app: the page's own HTML/JS moves over during the shell swap, and the WebView2 messages below become
contract calls. The background logger `ProcessLogger.Cli.exe` has no UI and is not part of the port.

Searched on 2026-12-19: the workspace `D:\Projects\MindAttic` (no `.gitignore`, generated docs and ticket dumps
left out), `R:\Apps` shortcuts, Auto.GamePlay's TourGroup and MindAttic.Scheduler's job files.

## Callers

| Caller | Where | What it uses | Verdict |
|---|---|---|---|
| Auto.GamePlay TourGroup entry `ProcessLogger` | `Auto.GamePlay/tours/mindattic.tourgroup.json:888-916` | `kind: "app"`, `exe: "ProcessLogger.Frontend.exe"`, stops by DOM id and by tab text (table below) | **repointed**: `kind: "electron"`, `exe: "ProcessLogger.Electron.exe"`, stops unchanged (a task in Auto.GamePlay, filed with the Release feature) |
| Start-menu shortcut `R:\Apps\MindAttic Apps\ProcessLogger.lnk` | target `R:\Apps\ProcessLogger\ProcessLogger.Frontend.exe`, made by `mindattic-agent-standard/shared/refresh-shortcuts.ps1:64` from run.ps1's `Exe` | the exe name | **kept**: regenerated once run.ps1's override says `Exe = 'ProcessLogger.Electron.exe'` (Release feature, this repo) |
| run.ps1 override | `run.ps1:11,13,37-38` | `Exe = 'ProcessLogger.Frontend.exe'`, `Plan` publishing Cli + Frontend | **repointed** in this repo: `.agent/publish.json` `kind: electron` with `beside` the Cli (and the WPF project until parity), override `Exe = 'ProcessLogger.Electron.exe'` |
| MindAttic.Media.Capture tray exclusions | `MindAttic.Media.Capture/src/MindAttic.Media.Capture.Tray/MindAtticApps.cs:18` | the folder name `ProcessLogger` (the deploy folder and the repo folder) | **kept**: matches any exe under `R:\Apps\ProcessLogger\`, the Electron exe included |
| MindAttic.Vault settings tab | `ProcessLogger.Core/Options/ProcessLoggerOptions.cs:13,17` (`[SettingsApp("ProcessLogger")]`), `MindAttic.Vault/MindAttic.Vault.Ecosystem.Tests/Ecosystem.cs:27` | app id `ProcessLogger`; the viewer calls `VaultSettings.Open(AppId)` | **kept**: the UiHost reads the same options and opens the same tab |
| MindAttic.Log | `ProcessLogger.Frontend/App.xaml.cs:31-35` | application `ProcessLogger`, categories `ProcessLogger.Frontend.*` | **kept**: the UiHost logs under `ProcessLogger`; its categories become `ProcessLogger.UiHost.*` (MindAttic.Log.Reader filters by application, not category) |
| WebView2 user data | `ProcessLogger.Frontend/MainWindow.xaml.cs:92-95` | `%LOCALAPPDATA%\MindAttic\ProcessLogger\WebView2` | **kept** for the WPF app until it is deleted; Electron uses its own userData, nothing else reads it |

Not found anywhere: command-line switches (the viewer takes none), named pipes, mutexes (WPF allows several viewers;
Electron adds the kit's single-instance lock), an `x://` protocol, app-bus source names, MindAttic.Scheduler jobs,
Orchestrator or Launcher references to the exe. No **shim** is needed: no compiled binary names
`ProcessLogger.Frontend.exe`.

### Ids a tour names

The page is already HTML, so its ids carry over as they are (`ProcessLogger.Frontend/wwwroot/index.html`).

| Stop | Element | Kept as |
|---|---|---|
| `Focus`, `Processes` | tab buttons by text (`index.html:16-17`, no id) | accessible names `Focus` / `Processes` |
| `process-include=...` | `#process-include` (`index.html:22`) | same id |
| `process-refresh` | `#process-refresh` (`index.html:36`) | same id |
| `process-match-mode>Regex`, `>Partial text` | `#process-match-mode` select (`index.html:25`) | same id, same option texts |
| `process-take>500` | `#process-take` select (`index.html:32`) | same id, same option texts |
| `focus-include=Code` | `#focus-include` (`index.html:79`) | same id |
| `focus-refresh` | `#focus-refresh` (`index.html:93`) | same id |

Other ids the script uses and that stay: `settings-status`, `settings-btn`, `tab-process`, `tab-focus`,
`process-exclude`, `process-reset-sort`, `process-export-csv`, `process-error`, `process-export-status`,
`process-table`, and their `focus-*` twins.

## Windows and views

| File | Lines | Notes |
|---|---|---|
| `ProcessLogger.Frontend/MainWindow.xaml` | 11 | one `WebView2` named `Browser`; title `ProcessLogger`, `Width="1200" Height="700"`, no min size |
| `ProcessLogger.Frontend/App.xaml` | 4 | no resources |
| `ProcessLogger.Frontend/wwwroot/index.html` | 122 | two tabs (Processes, Focus), each a filter bar and a table |
| `ProcessLogger.Frontend/wwwroot/app.js` | 591 | filters, column popovers, sort, CSV export, refresh timer, theme |
| `ProcessLogger.Frontend/wwwroot/styles.css` | 336 | own styles; moves to the kit's CSS class contract and tokens |

`createApp({ window: { width: 1200, height: 700 } })`, title `ProcessLogger`. WPF sets no minimum, so none is set.
F12 opens dev tools in Debug only (`MainWindow.xaml.cs:102-107`); Electron's dev build has its own.

## Page to host messages (become contract calls)

The page posts `{ action, ... }` with `window.chrome.webview.postMessage` (`app.js:8-10`); `MainWindow.OnMessage`
(`MainWindow.xaml.cs:117-164`) dispatches them.

| `action` | Sent from | Payload | Host side | Contract |
|---|---|---|---|---|
| `queryProcesses` | `app.js:150` | `include`, `exclude`, `includeMode`, `excludeMode`, `take`, `sortBy`, `descending` | `HandleQueryProcessesAsync` (`:166`), `ProcessEventQueryService.QueryAsync` | `processlogger.processes.query` returns rows |
| `queryFocus` | `app.js:150` | same | `HandleQueryFocusAsync` (`:188`), `FocusEventQueryService.QueryAsync` | `processlogger.focus.query` returns rows |
| `getColumnValues` | `app.js:319` | `entity` (`process`/`focus`), `column` | `HandleGetColumnValuesAsync` (`:236`) | `processlogger.columns.values` returns the distinct values |
| `exportCsv` | `app.js:196` | `entity`, `csv`, `suggestedName` | `HandleExportCsvAsync` (`:280`): Save dialog, `ArtifactWriter.WriteTextAsync` | `processlogger.export.csv`: the kit's `saveFile` dialog picks the path (a cancel never calls the host), the UiHost writes the file and returns its name |
| `ready` | `app.js:589` | none | sets `_pageReady`, pushes settings | dropped: the renderer reads the `processlogger.settings` state path on connect |
| `openSettings` | `app.js:578` | none | `HandleOpenSettingsAsync` (`:85`), `VaultSettings.Open` | `processlogger.settings.open` returns the status message |
| `jsError` | `app.js:13,16` | `message`, `source` | logs an error | dropped: the kit's renderer error reporting logs it |

## Host to page calls (become results, state and events)

`PostAsync` runs `window.processLogger.<fn>(json)` (`MainWindow.xaml.cs:303-307`).

| Function | Pushed when | Becomes |
|---|---|---|
| `onProcessRows`, `onFocusRows` | after a query | the result of `processes.query` / `focus.query` |
| `onColumnValues` | after `getColumnValues` | the result of `columns.values` |
| `onExportSaved` | after a save | the result of `export.csv` |
| `onError` | an invalid filter (`ArgumentException`), a failed export, a handler that threw | the call's JSON-RPC error; the once-per-message logging (`_lastLoggedError`, PL-T73) stays in the UiHost |
| `applySettings` | page ready, and window activation when the Vault settings changed | state path `processlogger.settings` (`refreshSeconds`, `theme`), published at start and patched when the Vault settings file changes |
| `onSettingsStatus` | after `openSettings` | the result of `settings.open` |

## Parity

Every behaviour of the WPF viewer (`wwwroot/app.js`, `MainWindow.xaml.cs`), where the Electron app does it, and what
checks it. **e2e** is a test in `src/ProcessLogger.Electron/e2e/viewer.spec.ts` (`npm run test:e2e` in
`src/ProcessLogger.Electron`, with ProcessLogger closed), **host** is `tests/ProcessLogger.UiHost.Tests/AppMethodsTests.cs`,
**unit** is `src/ProcessLogger.Electron/test/csv.test.ts`. A box is ticked when its check has passed on the built app;
the spec was written with PL-T115 and has not been run yet, so none is ticked.

### Window and tabs

| Done | WPF viewer | Electron viewer | Checked by |
|---|---|---|---|
| [ ] | One window titled `ProcessLogger`, 1200 x 700 | `src/main/index.ts` | e2e "opens as ProcessLogger..." |
| [ ] | `Processes` and `Focus` tabs, Processes first; each keeps its filters, sort and rows | `ViewerPage.tsx` (`Tabs`, `keepMounted`) | e2e "the Focus tab has its own filters..." |
| [ ] | Logger running or stopped, with the reason as tooltip, read on every refresh (`onLoggerStatus`) | `ViewerPage.tsx`, `LoggerStatusPublisher.cs` | e2e "the logger's status follows its heartbeat" |
| [ ] | Script errors are logged (`jsError`) | the kit's renderer error reporting | no test; read in the code only |

### Filter bar (both tabs)

| Done | WPF viewer | Electron viewer | Checked by |
|---|---|---|---|
| [ ] | Include and Exclude by name, blank means no filter | `FilterBar.tsx`, `AppMethods.ReadFilter` | e2e "include, exclude and match..."; host |
| [ ] | Match: Partial text, Exact string, Regex | `FilterBar.tsx` | e2e "include, exclude and match..."; host |
| [ ] | An invalid regex shows `Invalid filter: ...` and keeps the rows; it clears once the query works | `EventTab.tsx`, `AppMethods.Fail` | e2e "include, exclude and match..."; host |
| [ ] | Last: 50, 100 (default), 200, 500, and 1000 on Processes only | `ProcessesPage.tsx`, `FocusPage.tsx` | e2e "Last offers..." and "the Focus tab..." |
| [ ] | Refresh queries now with what the bar says | `EventTab.tsx` | e2e "include, exclude and match..." |
| [ ] | Reset sort: back to newest first | `EventTab.tsx` | e2e "a header click sorts..." |

### Grid (both tabs)

| Done | WPF viewer | Electron viewer | Checked by |
|---|---|---|---|
| [ ] | The same columns in the same order, newest first; UTC times to the millisecond, memory in KB, `(blank)` for nothing | `csv.ts` `ENTITIES` | e2e "opens as ProcessLogger..."; unit |
| [ ] | A header click sorts descending, a second flips it, with ▼ or ▲ | `EventTable.tsx` | e2e "a header click sorts..." |
| [ ] | The database sorts the whole record before it takes the rows; other columns order the loaded rows, and the tooltip says which | `csv.ts` `serverSort`, `AppMethods.ReadSort` | e2e "a header click sorts..."; host |
| [ ] | ▾ opens a checklist of every value the record holds: search, All, None; the button shows an active filter | `EventTable.tsx` `ValueFilter`, `ColumnValuesService` | e2e "a column's checklist..."; unit; host |
| [ ] | On a time column ▾ offers Any time or within 1, 2, 3, 4, 5, 10, 20, 30, 60 minutes | `EventTable.tsx` `TimeFilter` | e2e "a time column filters..."; unit |
| [ ] | A click outside closes the filter list | the kit's `Popover` | e2e "a column's checklist..." |
| [ ] | Dragging a header's edge resizes the column, and the width survives a restart | the kit's `DataGrid` (`persistKey`) | e2e "a column's width is kept..." |

### Export, settings and refresh

| Done | WPF viewer | Electron viewer | Checked by |
|---|---|---|---|
| [ ] | Export CSV opens a Save dialog titled `Export to CSV` suggesting `processlogger-<tab>-<date>.csv`; cancelling does nothing | `EventTab.tsx`, the kit's `saveFile` | e2e "Export CSV suggests..." |
| [ ] | The file holds the rows on screen, filtered and sorted, then `Exported to <file>.` | `csv.ts` `buildCsv`, `AppMethods.ExportCsvAsync` | e2e "Export CSV writes..."; unit; host |
| [ ] | A failed write shows `Export failed: ...` | `EventTab.tsx`, `AppMethods.ExportCsvAsync` | e2e "Export CSV writes..." |
| [ ] | Both tabs re-query by themselves every few seconds (Vault setting, 3 s by default) | `EventTab.tsx`, `SettingsStatePublisher.cs` | e2e "saved settings apply at once..." (Processes; Focus shares the code) |
| [ ] | Theme from Vault: System, Light or Dark. WPF applied a change when its window was activated; Electron applies it when the file is saved | `ViewerPage.tsx`, `SettingsStatePublisher.cs` | e2e "saved settings apply at once..." (Light, Dark); host |
| [ ] | The cog's tooltip names the interval and theme | `ViewerPage.tsx` | e2e "the cog names..." |
| [ ] | The cog opens ProcessLogger's tab in MindAttic Vault and says so, or names the file to edit when Vault isn't installed | `AppMethods.SettingsOpenAsync` | host (Vault not installed); **owner**: click the cog outside a tour, since a test would open the real Vault |
| [ ] | A failure that repeats on every refresh is logged once | `AppMethods.Fail`, `RepeatFailureGate` | `ProcessLogger.Tests/RepeatFailureGateTests.cs` |

### Differences

Found by reading both versions. Each needs the owner's yes, or a fix, before the WPF viewer goes.

| Accepted | WPF viewer | Electron viewer |
|---|---|---|
| [ ] | Text in the grid can be selected and copied; rows can't be selected | Text can be selected and copied too. Also, a click selects a row, Shift+click or Ctrl+click several, and Ctrl+C copies the selected rows as tab-separated lines |
| [ ] | Several viewers can be open at once | One: a second start focuses the first |
| [ ] | No smallest window size; columns shrink to 40 px | The kit's 640 x 400 smallest window; columns shrink to 48 px |
| [ ] | A checklist change shows in the grid when the list closes | It shows at once |
| [ ] | Columns stay in order | They can also be dragged into another order, which is kept |

### Sign-off

- [ ] Every row above is ticked or accepted, and `ProcessLogger.Frontend` can be deleted (PL-T116).
  Owner: ________  Date: ________
