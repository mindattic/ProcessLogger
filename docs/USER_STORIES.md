---
codex: 1
project: ProcessLogger
code: PL
layer: stories
status: living
updated: 2026-10-12
---
<!-- GENERATED from MindAttic.Tickets/data/Tickets.db by `tickets db render`. Do not edit: this file is rewritten from the database; change stories and tickets with the tickets CLI. -->

# ProcessLogger — User Stories
> ✅ done (shipped & tested) · 🟡 partial · ⬜ planned. Every ✅ cites the test.

## Priority backlog
_Nothing recorded yet._

## Tickets
> Permanent log of every change and fix — this repo's ticket system. Rows are append-only: never
> delete or reword one; only move its Status (open → closed / wont-do) and fill in Ref. Status is
> a word, not a glyph, so tickets don't count toward the story index. Keep this section last.

| ID | Date | Type | Status | Summary | Ref |
|---|---|---|---|---|---|
| PL-T1 | 2026-10-12 | docs | closed | Start the permanent ticket log in USER_STORIES.md | — |
| PL-T2 | 2026-10-13 | chore | closed | Replace launch.bat with root deploy.ps1 (change-only republish to C:\Apps\ProcessLogger, generated deploy.bat) | deploy.ps1 |
| PL-T3 | 2026-10-14 | chore | wont-do | NUnit tests for ProcessPathHeuristics.TryExtractPathFromCommandLine and PendingProcess.Merge (internal, visible to ProcessLogger.Tests): quoted path with spaces, unterminated quote returns null, leading whitespace, unquoted path up to first space, bare exe name or relative path returns null, null/blank returns null; Merge ORs SourceSeen and fills only null ParentProcessId/Path/CommandLine without overwriting - these decide the Path and Source columns every ETW/WMI row gets | portfolio reset: audit nice-to-have test |
| PL-T4 | 2026-10-14 | chore | wont-do | NUnit tests for TextFilter/TextFilterExtensions (Query/TextFilter.cs): IsSet false for null filter, null/empty/whitespace Text; Matches false for null value or unset filter; PartialText and ExactString case-insensitive; Regex case-insensitive and anchored only when the pattern says so; document behavior for an invalid regex pattern (currently throws RegexParseException into the query) - the filter box in the UI goes straight through this | portfolio reset: audit nice-to-have test |
| PL-T5 | 2026-10-14 | chore | wont-do | NUnit tests for ProcessEventQueryService gaps: sort by ClosedUtc and DurationMs both directions with null values, Name sort is case-insensitive on mixed-case names (the SQLite lower() workaround), ascending OpenedUtc, Exclude-only and Regex exclude, Take applied after in-memory include/exclude filtering keeps sort order, GetDistinctValuesAsync returns each value once - existing tests cover only partial/exact/regex include, simple exclude, Take and three sorts | portfolio reset: audit nice-to-have test |
| PL-T6 | 2026-10-14 | chore | wont-do | NUnit tests for FocusEventQueryService gaps: sort by ProcessName (case-insensitive, rows with null ProcessName) and FocusLostAtUtc both directions, ascending FocusedAtUtc, Exact and Regex include, null ProcessName never matches an include but survives an exclude, Take after filtering, GetDistinctValuesAsync - only partial include, exclude and one sort are tested today | portfolio reset: audit nice-to-have test |
| PL-T7 | 2026-10-14 | chore | closed | NUnit tests for ProcessWatcherService gaps (with FakeCaptureSource): EnabledSources=Etw ignores events from a WMI source, stop for a never-seen PID writes nothing, second source fills a null Path from the first, DurationMs equals stop minus open, memory sample fields are written on stop, after Stop/Dispose further raised events are ignored, repeated start for the same PID never yields two rows - the dedupe/reconcile logic is the core of the logger | 94d0a53 |
| PL-T8 | 2026-10-14 | chore | wont-do | NUnit tests for MemorySamplerService: StopSampling for an unknown PID returns an empty sample with SampleCount 0, StartSampling the same PID twice keeps one tracker, sampling the current test process for ~200ms yields SampleCount>0 with PeakWorkingSet>=FinalWorkingSet and PeakPrivate>0, a non-existent PID yields an empty sample, Dispose cancels all trackers without throwing - peak memory columns come from here | portfolio reset: audit nice-to-have test |
| PL-T9 | 2026-10-14 | chore | closed | ProcessLogger.Frontend writes %TEMP%\processlogger-debug.log instead of MindAttic.Log; route it through MindAttic.Log at the Vault path | d7d41bb |
| PL-T10 | 2026-10-15 | chore | closed | Remove duplicate command copies (/quickload, /quicksave) now centralized at the user level (~/.claude/commands) | M.FLOW-T14 |
| PL-T11 | 2026-10-16 | chore | closed | install.ps1 adds this repo's 15 .prose/commands stubs for the shared global commands, so any LLM client finds them | mindattic-agent-standard/install.ps1 run 2026-10-16 |
| PL-T12 | 2026-10-16 | chore | closed | Bug hunt: run an exhaustive /bughunt over the whole repo and fix every real bug found (each fix under its own fix ticket), then hunt again; close this only when a full pass finds nothing | dd2a447 |
| PL-T13 | 2026-10-16 | chore | wont-do | Run the full unit test suite and fix every failure (each under its own fix ticket) until it passes; put the passing run in --ref. No test project: close this wont-do saying so | portfolio reset: generic test-run sweep |
| PL-T14 | 2026-10-16 | chore | wont-do | Clean up code and docs: remove dead code, stale comments and outdated or duplicated docs, and simplify where behaviour doesn't change (/simplify); tests stay green | portfolio reset: generic cleanup sweep |
| PL-T15 | 2026-10-16 | docs | closed | Bring README.md up to date with the code as it is now (what it is, setup, usage, commands, current state), following codex-standard/README-STYLE.md; README.htm regenerated if the repo has one | a195fa9 |
| PL-T16 | 2026-10-16 | docs | closed | Update USER_STORIES.md | — |
| PL-T17 | 2026-10-19 | chore | wont-do | Convert tracked source files to LF line endings via .gitattributes, per HOUSE-LAW-13 (low priority) | — |
| PL-T18 | 2026-10-19 | fix | closed | Unused System.Security.Cryptography.Xml package reference in ProcessLogger.Core pulls in vulnerable System.Security.Cryptography.Pkcs 10.0.12, failing dotnet build/restore via NuGet audit errors | dotnet build ProcessLogger.slnx |
| PL-T19 | 2026-10-19 | fix | closed | PendingProcess.Merge keeps whichever source's Path arrives first instead of preferring ETW's, contradicting the documented reconciler behavior (README/class docs) | ProcessWatcherServiceTests.BothSources_WmiFirst_StillPrefersEtwPath |
| PL-T20 | 2026-10-19 | fix | closed | ProcessWatcherService.PersistAsync only catches ArgumentException around Process.GetProcessById(...).ProcessName/.MainWindowTitle, so Win32Exception/InvalidOperationException silently drop a process event and (in HandleStopAsync) skip MemorySamplerService.StopSampling, leaking the tracker | dotnet test ProcessLogger.slnx |
| PL-T21 | 2026-10-19 | fix | closed | FocusWatcherService.OnWinEvent only catches ArgumentException around Process.GetProcessById(...).ProcessName inside a native WinEvent hook callback; an uncaught Win32Exception/InvalidOperationException (e.g. PID 0 Idle process, protected/elevated foreground windows) can crash the app | manual code review, FocusWatcherService.cs |
| PL-T22 | 2026-10-19 | fix | closed | TestDbContextFactory uses Database.EnsureCreated() instead of Migrate(), so the test suite never exercises the real EF Core migrations that production applies at startup | dotnet test ProcessLogger.slnx |
| PL-T23 | 2026-10-19 | fix | closed | ProcessWatcherService fires unserialized concurrent SaveChangesAsync per process event, causing SQLite 'database is locked' failures under event bursts | a728da4 |
| PL-T24 | 2026-10-19 | docs | closed | Update USER_STORIES.md | aa77ecd |
| PL-T25 | 2026-10-19 | chore | closed | Archive the fully-landed MindAttic.Log/CSV-export quicksave now that /quickload has resolved it | 55589a9 |
| PL-T26 | 2026-10-20 | docs | closed | Publish ProcessLogger docs to GitHub Pages via the shared Agency DocFX pipeline: run adopt-docs-site.ps1 (README.md as home page, docs/*.md as articles, API reference only where the code builds in CI), enable Pages with build_type=workflow, set the repo homepage URL, retire tools/build-readme.ps1 and README.htm, confirm the docs Actions run is green and https://mindattic.github.io/ProcessLogger/ returns 200. Depends on MAT-T8. | — |
| PL-T27 | 2026-10-22 | docs | closed | Update USER_STORIES.md | — |
| PL-T28 | 2026-10-23 | fix | closed | The logger's MindAttic.Log database grows ~1.7 GB a day: C:\Users\ryand\AppData\Roaming\MindAttic\Logging\ProcessLogger\MindAttic.Log.db holds 1,067,472 Information rows from 19 hours (2026-10-19T23:27Z..2026-10-20T18:32Z), 641,389 of them EF Core 'Executed DbCommand' lines (Microsoft.EntityFrameworkCore.Database.Command logged at Information for every insert) and ~426,000 per-process '+ [Source] Name' / '- Name ran ...ms' lines that duplicate the ProcessEvents rows already in processlogger.db; raise Microsoft.EntityFrameworkCore to Warning and drop the per-process lines to Debug so the operational log holds only lifecycle, warnings and errors, with a test that a captured process start/stop writes no Information row to MindAttic.Log (found by audit M.ORCH-T657) | e011ba8 |
| PL-T29 | 2026-10-23 | docs | closed | many billions of tokens | — |
| PL-T30 | 2026-10-24 | docs | closed | Update USER_STORIES.md | — |
| PL-T31 | 2026-10-31 | feature | closed | LAMP: move ProcessLogger's app-level settings and keys to MindAttic.Vault.Desktop (manifest, LoadOrSeed, shared named keys, cog opens Vault) | e8cfff5 LampSettingsTests (26/26) |
| PL-T32 | 2026-10-31 | docs | closed | README: replace the raw CRs the MAT-T68 rename wrote for '\r' in '\run.ps1' / '\run.bat' | 6c8698d |
| PL-T33 | 2026-10-31 | chore | closed | Vault tab named after the repo: SettingsApp DisplayName 'Process Logger' -> 'ProcessLogger' | M.VALT-T75 decd9a4 |
| PL-T34 | 2026-10-31 | chore | closed | Vault tab named after the repo: 'Process Logger' -> 'ProcessLogger' | M.VALT-T78 decd9a4 (manifest regenerated, no new commit) |
| PL-T35 | 2026-10-31 | docs | closed | Update USER_STORIES.md | — |
| PL-T36 | 2026-11-02 | docs | closed | Adopt MindAttic.Agency docs-site pipeline, publish README to GitHub Pages (HOUSE-LAW-14) | — |
| PL-T37 | 2026-11-02 | fix | closed | Bughunt sweep, two passes: find and fix real bugs across tracked source (user request 2026-11-02) | — |
| PL-T38 | 2026-11-02 | fix | closed | Fix the open items the 2026-11-02 bughunt left for decision (normalize process Name with .exe, upgrade late WMI start to Both) | — |
| PL-T39 | 2026-11-10 | chore | closed | Crash recovery: commit the command-catalog sync (.agent/commands/*.md) and regenerated docs/USER_STORIES.md left uncommitted by the session crash | — |
| PL-T40 | 2026-11-10 | chore | closed | Adopt the shared docs-site pipeline: turn on GitHub Pages | — |
| PL-T41 | 2026-11-17 | docs | closed | Update USER_STORIES.md | — |
| PL-T42 | 2026-11-24 | fix | wont-do | Hunt the whole repo for real bugs with no time limit and fix every confirmed one | portfolio reset: generic bughunt sweep |
| PL-T43 | 2026-11-26 | feature | closed | ProcessLogger: adopt (or confirm) the shared run menu over deploy-lib.ps1, run Redeploy, and confirm its exe lands and starts at R:\MindAttic\Apps\ProcessLogger\Debug and \Release; repoint anything in the repo still naming an old deploy path. Outcome: both builds exist under R: and launch | already done: abeaf18 (MAT-T302) run menu; exes in R:\MindAttic\Apps\ProcessLogger\Debug and \Release |
| PL-T44 | 2026-11-26 | chore | closed | Delete the old C:\Apps\ProcessLogger deploy now that R:\MindAttic\Apps\ProcessLogger runs from both Debug and Release. Outcome: the folder is gone | 6ccafa2 |
| PL-T45 | 2026-11-27 | feature | open | The MindAttic.Log database stops growing ~1.7 GB a day and the viewer logs there too | — |
| PL-T46 | 2026-11-27 | feature | open | ProcessLogger is proven and installed: the watcher's edge cases are covered by tests, it runs only from R:, and the docs state the truth | — |
| PL-T47 | 2026-11-27 | feature | closed | EF Core and per-process lines drop below Information in the operational log | children done |
| PL-T48 | 2026-11-27 | feature | closed | The viewer stops writing %TEMP%\processlogger-debug.log and logs to MindAttic.Log | children done |
| PL-T49 | 2026-11-27 | feature | closed | The watcher and reconciler behave correctly in every capture-source edge case, proven by tests | children done |
| PL-T50 | 2026-11-27 | feature | closed | ProcessLogger runs only from R:\MindAttic\Apps\ProcessLogger; no C: install is left | children done |
| PL-T51 | 2026-11-27 | feature | closed | MS-69 closes: the overview states the real limitations and the owner signs off | children done |
| PL-T52 | 2026-11-27 | docs | closed | docs/overview.md Limitations still says the viewer always opens the default database and ignores a custom DatabasePath; e8cfff5 (PL-T31) made the viewer honour it. Fix that line and check the rest of Limitations and Configuration against the code | 5205d15 |
| PL-T53 | 2026-11-29 | feature | closed | Replace the README-rendered GitHub Page with a marketing brochure (.github/brochure.json, shared Agency generator, MAT-T356) | a21825e |
| PL-T54 | 2026-11-29 | chore | closed | README.md becomes the standard short pointer to the repo's MindAttic docs wiki page; its full content moves to docs/overview.md, the wiki front page (MAT-T355) | — |
| PL-T55 | 2026-11-30 | feature | closed | Every process start and exit, even sub-second, and every foreground change, recorded locally | built |
| PL-T56 | 2026-11-30 | feature | closed | ETW and WMI reconciled, memory peaks, focus log | built |
| PL-T57 | 2026-11-30 | feature | closed | The ETW kernel trace and WMI both report starts and exits; two reports of one process within 250 ms become one row with source Both | built: ProcessWatcherService; 133c6e6 (PL-T38); ProcessWatcherServiceTests |
| PL-T58 | 2026-11-30 | feature | closed | Each row carries parent, path, command line, duration and memory peaks from the 50 ms sampler | built: ProcessEvent model, MemorySamplerService |
| PL-T59 | 2026-11-30 | feature | closed | Every foreground change is recorded with process and window title next to what was running | built: FocusWatcherService, FocusEventQueryServiceTests |
| PL-T60 | 2026-11-30 | feature | closed | A WebView2 viewer filters and sorts the record | built |
| PL-T61 | 2026-11-30 | feature | closed | Filter, sort and open the process and focus record | built |
| PL-T62 | 2026-11-30 | feature | closed | The viewer filters by name (either spelling), time and source, and sorts the results | built: ProcessLogger.Frontend, ProcessEventQueryService; 133c6e6 |
| PL-T63 | 2026-11-30 | feature | closed | The shared run menu publishes both apps to R: | built |
| PL-T64 | 2026-11-30 | feature | closed | Redeploy, Run Debug, Run Release | built |
| PL-T65 | 2026-12-01 | feature | closed | Built membrane (R17): the logger's host wires Vault settings, the database, MindAttic.Log and the process, memory and focus watchers into one elevated service | 7a29fc0, 0e0a345, 16d7d18, e8cfff5 |
| PL-T66 | 2026-12-01 | feature | closed | Built membrane: the record schema (rows, indexes, WAL, migrations, the stored name form) is the contract the logger writes and the viewer reads | 7a29fc0, 133c6e6, dd2a447 |
| PL-T67 | 2026-12-01 | feature | closed | As the owner, I want the logger's own lines written to MindAttic.Log's standalone database, with phase-1 rows moved out of processlogger.db, so that the record holds only processes | 0e0a345, 16d7d18 |
| PL-T68 | 2026-12-01 | feature | closed | As the owner, I want the viewer's current, filtered table exported to CSV through MindAttic.Export, so that I can take a slice elsewhere | 0e0a345 |
| PL-T69 | 2026-12-01 | feature | closed | As the owner, I want the viewer to auto-refresh, switch light and dark, keep resizable column widths and show a focus tab, so that the record stays readable while I work | 7a29fc0, 440cd5f |
| PL-T70 | 2026-12-01 | chore | closed | Abstract and rebuild the repo's quickload hook: point the hook setting at mindattic-agent-standard's shared copy and delete the drifted local copy | 172cb24 |
| PL-T71 | 2026-12-01 | chore | open | Abstract and rebuild the viewer's chrome: the hand-rolled light and dark tokens, settings modal, icon buttons, range slider and theme select come from MindAttic.Components web | — |
| PL-T72 | 2026-12-01 | chore | closed | Remove the query services' unused server-side SortBy (or wire it through), since the viewer sorts only the newest rows it fetched | bf75a80 |
| PL-T73 | 2026-12-01 | feature | open | Membrane of E4: quiet levels (PL-T47) and the viewer's move to MindAttic.Log (PL-T48) meet in the one log database both products write | — |
| PL-T74 | 2026-12-01 | feature | open | Membrane of E5: the edge-case proof (PL-T49), the R:-only install (PL-T50) and the true docs (PL-T51) meet in one install from R: whose behaviour the docs describe | — |
| PL-T75 | 2026-12-01 | feature | wont-do | Quiet log levels works as one: wire its stories together and prove the feature's acceptance end to end | — |
| PL-T76 | 2026-12-01 | fix | closed | The viewer's cog opens Vault.Desktop and its refresh interval and theme persist there, as PL-T31 claimed but never delivered | de774c6 |
| PL-T77 | 2026-12-01 | fix | wont-do | Fails on main: ProcessLogger.Tests.MindAtticLogIntegrationTests.CapturedStartAndStop_WriteNoInformationRow_UnderTheOperationalLogPolicy — no Information row from capture or EF Core Assert.That(Convert.ToInt64(info.ExecuteScalar()), Is.Zero) Expected: 0 But was: 1 (landed on main since the last green run: tickets PL-T28 in 58984e0 Quiet the operational log: EF Core and framework at Warning, per-process lines at Debug (PL-T28)) | superseded by PL-T78: bisected to 58984e0 |
| PL-T78 | 2026-12-01 | fix | closed | Fails on main: ProcessLogger.Tests.MindAtticLogIntegrationTests.CapturedStartAndStop_WriteNoInformationRow_UnderTheOperationalLogPolicy — no Information row from capture or EF Core Assert.That(Convert.ToInt64(info.ExecuteScalar()), Is.Zero) Expected: 0 But was: 1 (bisected to 58984e0 "Quiet the operational log: EF Core and framework at Warning, per-process lines at Debug (PL-T28)" on main, reopening PL-T28's work: fix what that commit changed so this passes again; bisected from the last green 9e04a2d in 1 steps) | passes on main@e011ba8 |
| PL-T79 | 2026-12-01 | fix | wont-do | Fails on main: ProcessLogger.Tests.ProcessWatcherServiceEdgeCaseTests.RepeatedStartsForOnePid_FromBothSourcesAndLate_NeverYieldTwoRows — Assert.That(rows, Has.Count.EqualTo(1)) Expected: property Count equal to 1 But was: 2 (landed on main since the last green run: tickets PL-T7 in 94d0a53 NUnit edge-case tests for the reconciling ProcessWatcherService (PL-T7)) | superseded by PL-T80: bisected to 94d0a53 |
| PL-T80 | 2026-12-01 | fix | closed | Fails on main: ProcessLogger.Tests.ProcessWatcherServiceEdgeCaseTests.RepeatedStartsForOnePid_FromBothSourcesAndLate_NeverYieldTwoRows — Assert.That(rows, Has.Count.EqualTo(1)) Expected: property Count equal to 1 But was: 2 (bisected to 94d0a53 "NUnit edge-case tests for the reconciling ProcessWatcherService (PL-T7)" on main, reopening PL-T7's work: fix what that commit changed so this passes again; bisected from the last green a7ec269 in 1 steps) | c25e5ce |
| PL-T81 | 2026-12-01 | fix | open | A process-name filter in the viewer is applied in the database, so a filtered query stops taking ~13.6 s and 3 s refreshes no longer overlap | — |
| PL-T82 | 2026-12-03 | chore | closed | Commit the regenerated docs/USER_STORIES.md before the workspace reset (MAT-T541) | 4ec374f |
| PL-T83 | 2026-12-03 | chore | open | Where a non-epic ticket filed without a parent is seated and flagged, so none enters the plan unseated; move its children to where they really belong | — |
| PL-T84 | 2026-12-03 | chore | closed | Where a non-epic ticket filed without a parent is seated and flagged, so none enters the plan unseated; move its children to where they really belong | children done |
