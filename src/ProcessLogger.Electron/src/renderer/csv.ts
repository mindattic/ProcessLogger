// The viewer's columns, row filter, sort and CSV as pure functions (from ProcessLogger.Frontend/wwwroot/app.js), so
// the grid, the export and test/csv.test.ts share one definition.

export type Entity = "process" | "focus";
export type Row = Readonly<Record<string, unknown>>;

/** "value": a checklist of every distinct value the database holds. "time": "within the last N minutes" buckets. */
export type ColumnKind = "value" | "time";

export interface ColumnDef {
  readonly col: string;
  readonly label: string;
  readonly width: number;
  readonly kind: ColumnKind;
  readonly fmt: (value: unknown) => string;
}

export interface ColumnFilter {
  /** The checked labels of a value column; null lets everything through. */
  readonly selected?: ReadonlySet<string> | null;
  /** A time column's age limit in minutes; null lets everything through. */
  readonly withinMinutes?: number | null;
}

export type ColumnFilters = Readonly<Record<string, ColumnFilter>>;

export interface Sort {
  readonly col: string;
  readonly desc: boolean;
}

export const BLANK = "(blank)";
export const TIME_PRESETS_MINUTES = [1, 2, 3, 4, 5, 10, 20, 30, 60] as const;

const isEmpty = (v: unknown) => v === null || v === undefined || v === "";
const asText = (v: unknown): string =>
  typeof v === "string" ? v : typeof v === "number" ? String(v) : JSON.stringify(v);
const fmtText = (v: unknown) => (isEmpty(v) ? BLANK : asText(v));
const fmtNumber = asText;
const fmtDuration = (v: unknown) => (isEmpty(v) ? BLANK : Math.round(Number(v)).toLocaleString());
const fmtKb = (v: unknown) => (isEmpty(v) ? "-" : Math.round(Number(v) / 1024).toLocaleString());

/**
 * .NET writes DateTime as e.g. "2026-09-25T18:44:26.9610000"; slicing the text (rather than going through a Date)
 * avoids any timezone reinterpretation of a value with no explicit offset.
 */
export function fmtTimestamp(iso: unknown): string {
  if (typeof iso !== "string" || !iso) return "";
  const [date, time = ""] = iso.split("T");
  return `${date ?? ""} ${time.slice(0, 12)}`;
}

/** Minutes since a UTC timestamp (these columns are UTC whether or not the text says so); null when unreadable. */
export function minutesAgo(iso: unknown, now: number = Date.now()): number | null {
  if (typeof iso !== "string" || !iso) return null;
  const time = new Date(iso.endsWith("Z") ? iso : `${iso}Z`).getTime();
  return Number.isNaN(time) ? null : (now - time) / 60000;
}

export interface EntityDef {
  readonly defaultSort: Sort;
  /** Columns the database sorts before it takes the top N; the rest order only the loaded rows. */
  readonly serverSort: readonly string[];
  readonly columns: readonly ColumnDef[];
}

export const ENTITIES: Readonly<Record<Entity, EntityDef>> = {
  process: {
    defaultSort: { col: "OpenedUtc", desc: true },
    serverSort: ["OpenedUtc", "ClosedUtc", "DurationMs", "Name", "PeakWorkingSetBytes"],
    columns: [
      { col: "Name", label: "Name", width: 140, kind: "value", fmt: fmtText },
      { col: "Title", label: "Title", width: 160, kind: "value", fmt: fmtText },
      { col: "ProcessId", label: "PID", width: 60, kind: "value", fmt: fmtNumber },
      { col: "ParentProcessName", label: "Parent", width: 120, kind: "value", fmt: fmtText },
      { col: "Path", label: "Path", width: 220, kind: "value", fmt: fmtText },
      { col: "OpenedUtc", label: "Opened (UTC)", width: 150, kind: "time", fmt: fmtTimestamp },
      { col: "ClosedUtc", label: "Closed (UTC)", width: 150, kind: "time", fmt: fmtTimestamp },
      { col: "DurationMs", label: "Duration (ms)", width: 100, kind: "value", fmt: fmtDuration },
      { col: "PeakWorkingSetBytes", label: "Peak WS (KB)", width: 100, kind: "value", fmt: fmtKb },
      { col: "FinalWorkingSetBytes", label: "Final WS (KB)", width: 100, kind: "value", fmt: fmtKb },
      { col: "SampleCount", label: "Samples", width: 70, kind: "value", fmt: fmtNumber },
      { col: "Source", label: "Source", width: 70, kind: "value", fmt: fmtText },
    ],
  },
  focus: {
    defaultSort: { col: "FocusedAtUtc", desc: true },
    serverSort: ["FocusedAtUtc", "FocusLostAtUtc", "ProcessName"],
    columns: [
      { col: "ProcessName", label: "Process", width: 140, kind: "value", fmt: fmtText },
      { col: "ProcessId", label: "PID", width: 60, kind: "value", fmt: fmtNumber },
      { col: "WindowTitle", label: "Window title", width: 280, kind: "value", fmt: fmtText },
      { col: "FocusedAtUtc", label: "Focused (UTC)", width: 150, kind: "time", fmt: fmtTimestamp },
      { col: "FocusLostAtUtc", label: "Lost (UTC)", width: 150, kind: "time", fmt: fmtTimestamp },
    ],
  },
};

/** The row field a column reads: Name -> name. */
export function field(col: string): string {
  return col.charAt(0).toLowerCase() + col.slice(1);
}

export function columnDef(entity: Entity, col: string): ColumnDef | undefined {
  return ENTITIES[entity].columns.find((c) => c.col === col);
}

export function isFilterActive(def: ColumnDef, filter: ColumnFilter | undefined): boolean {
  if (!filter) return false;
  return def.kind === "time" ? (filter.withinMinutes ?? null) !== null : (filter.selected ?? null) !== null;
}

export function rowPasses(entity: Entity, row: Row, filters: ColumnFilters, now: number = Date.now()): boolean {
  for (const [col, filter] of Object.entries(filters)) {
    const def = columnDef(entity, col);
    if (!def) continue;
    const raw = row[field(col)];
    if (def.kind === "time") {
      const within = filter.withinMinutes ?? null;
      if (within !== null) {
        const age = minutesAgo(raw, now);
        if (age === null || age > within) return false;
      }
    } else if (filter.selected && !filter.selected.has(def.fmt(raw))) {
      return false;
    }
  }
  return true;
}

/** Text compares case-insensitively (as the database's Name sort); empty values come first ascending. */
export function compareValues(a: unknown, b: unknown): number {
  const av = typeof a === "string" ? a.toLowerCase() : a;
  const bv = typeof b === "string" ? b.toLowerCase() : b;
  if (av === bv) return 0;
  if (av === null || av === undefined) return -1;
  if (bv === null || bv === undefined) return 1;
  return (av as number | string) < (bv as number | string) ? -1 : 1;
}

/** The rows the grid shows: the filtered rows in the sort order. The CSV export writes exactly these. */
export function visibleRows<R extends Row>(
  entity: Entity,
  rows: readonly R[],
  filters: ColumnFilters,
  sort: Sort,
  now: number = Date.now(),
): R[] {
  const key = field(sort.col);
  return rows
    .filter((r) => rowPasses(entity, r, filters, now))
    .sort((a, b) => (sort.desc ? -1 : 1) * compareValues(a[key], b[key]));
}

/** A checklist's labels in order: numbers by value (digit grouping ignored), the rest alphabetically. */
export function sortLabels(labels: Iterable<string>): string[] {
  const asNumber = (label: string) => (/^-?[\d.,\s']+$/.test(label) ? parseFloat(label.replace(/[^\d-]/g, "")) : NaN);
  return Array.from(new Set(labels)).sort((a, b) => {
    const na = asNumber(a);
    const nb = asNumber(b);
    if (!Number.isNaN(na) && !Number.isNaN(nb)) return na - nb;
    return a.localeCompare(b);
  });
}

export function csvCell(s: string): string {
  return /[",\r\n]/.test(s) ? `"${s.replace(/"/g, '""')}"` : s;
}

/** The rows as CSV: a header of column names, then each row's cells as the grid shows them. */
export function buildCsv(entity: Entity, rows: readonly Row[]): string {
  const columns = ENTITIES[entity].columns;
  const lines = [columns.map((c) => csvCell(c.col)).join(",")];
  for (const row of rows) lines.push(columns.map((c) => csvCell(c.fmt(row[field(c.col)]))).join(","));
  return lines.join("\r\n");
}
