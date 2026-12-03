---
layer: release
status: living
---
# ProcessLogger — Release charter

> The one finish line this repo is working toward. Every open ticket in this repo sits under one of the epics
> below, and every epic is part of the milestone. Work that does not fit is out of scope until this milestone is
> reached (owner, 2026-11-27, MAT-T319).

## 1. What this is
A pair of small Windows apps that catch whatever stole focus: an elevated logger records every process start and
exit (ETW + WMI, reconciled) and every foreground change to SQLite, and a WebView2 viewer filters it.

## 2. The milestone: ProcessLogger 1.0, lean and on R: {#milestone}
- **Milestone:** MS-69, "Lean logger: quiet operational log, trusted reconciler, R:-only deploy"
- **Published means:** internal tool deployed to `<Release folder>\ProcessLogger` (`R:\Apps\ProcessLogger` here) by
  `run.ps1` (`/release`).
- **The natural stopping point:** capture and viewing already work. What is left is that it can run for weeks
  (its operational log no longer grows ~1.7 GB a day), both apps log to MindAttic.Log, the reconciler's edge
  cases are tested, and the old C: deploy is gone. Then it is done.

## 3. Done when (acceptance checks)
1. build — `ProcessLogger.slnx` builds clean on main.
2. exists — `<Release folder>\ProcessLogger\ProcessLogger.Cli.exe`, and `C:\Apps\ProcessLogger` does
   not exist.
3. signoff — the logger runs a day and its MindAttic.Log database holds only lifecycle, warning and error rows.

## 4. Epics, in priority order
| Priority | Epic (ticket) | What it delivers | Features |
|---|---|---|---|
| 900 | PL-T45 Lean operational log | Log volume fixed; viewer on MindAttic.Log | PL-T47 Quiet log levels (990), PL-T48 Viewer logs to MindAttic.Log (980) |
| 800 | PL-T46 Trust and tidy | Reconciler tests, R:-only deploy, true README | PL-T49 Reconciler tests (890), PL-T50 R:-only deploy (880), PL-T51 README current (870) |

## 5. Out of scope (not before this milestone)
- Extra unit-test coverage beyond the watcher (path heuristics, text filter, query-service sorts, memory sampler:
  PL-T3..T6, T8) — audit nice-to-haves; current tests cover the core.
- New capture sources, alerts or remote viewing.
- Generic sweeps: full test runs, /simplify cleanups, exhaustive bughunts.

## 6. Current verified state
- Shared run menu; Debug and Release exes on R: (abeaf18, MAT-T302).
- Late second-source upgrade to `Both`, `.exe` names (133c6e6, PL-T38); bughunt fixes (440cd5f, PL-T37).
- Settings in a per-machine Vault app; viewer honours a custom database file (e8cfff5, PL-T31).

## 7. Decision record
- 2026-11-27 — charter drafted from README/code/tickets; Legion vote: Approve, unanimous among voters that answered (plurality quorum reached), no dissent (9 of 9).
- Triage: 13 open → done 1 (PL-T43), duplicate 0, wont-do 8, kept 4 (PL-T28, T9, T7, T44), new 1 (PL-T52 README limitations).
- 2026-11-30 — MAT-T360 consolidation (MAT-T394): 12 open → done 0, superseded 0, wont-do 0, kept 12; PL-T51 and T52 now target docs/overview.md. Spec: built 6, active 5, next milestones 0 — MS-69 is the finished product. Permanent rejections moved to docs/SPEC.md §2.2.
