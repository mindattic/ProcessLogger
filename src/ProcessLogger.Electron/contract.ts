import { defineContract, t } from "@mindattic/electron-bridge/contract";

const matchMode = t.enum(["PartialText", "ExactString", "Regex"]);

/** A tab's filter bar: include and exclude text, how they match, how many rows and the database sort. */
const queryParams = <S extends string>(sortColumns: readonly [S, ...S[]]) =>
  t.object({
    include: t.optional(t.string()),
    exclude: t.optional(t.string()),
    includeMode: t.optional(matchMode),
    excludeMode: t.optional(matchMode),
    take: t.optional(t.integer().describe("Rows to load; 100 when left out.")),
    sortBy: t.optional(t.enum(sortColumns).describe("A column the database sorts by before it takes the rows.")),
    descending: t.optional(t.boolean()),
  });

const processRow = t.object({
  id: t.integer(),
  processId: t.integer(),
  parentProcessId: t.nullable(t.integer()),
  parentProcessName: t.nullable(t.string()),
  name: t.string(),
  title: t.nullable(t.string()),
  path: t.nullable(t.string()),
  commandLine: t.nullable(t.string()),
  source: t.enum(["None", "Etw", "Wmi", "Both"]),
  openedUtc: t.string().describe("ISO 8601 UTC time."),
  closedUtc: t.nullable(t.string().describe("ISO 8601 UTC time.")),
  durationMs: t.nullable(t.number()),
  peakWorkingSetBytes: t.nullable(t.integer()),
  peakPrivateBytes: t.nullable(t.integer()),
  finalWorkingSetBytes: t.nullable(t.integer()),
  sampleCount: t.integer(),
});

const focusRow = t.object({
  id: t.integer(),
  processId: t.integer(),
  processName: t.nullable(t.string()),
  windowTitle: t.nullable(t.string()),
  focusedAtUtc: t.string().describe("ISO 8601 UTC time."),
  focusLostAtUtc: t.nullable(t.string().describe("ISO 8601 UTC time.")),
});

const entity = t.enum(["process", "focus"]);

/**
 * The one contract both sides are typed by: the renderer's host hooks and the UiHost's methods. Each method replaces
 * a WebView2 message of ProcessLogger.Frontend (docs/ELECTRON-PORT.md); an invalid filter or a failed export is the
 * call's error.
 */
export default defineContract({
  name: "ProcessLogger",
  namespace: "ProcessLogger.Contract",
  methods: {
    "processlogger.processes.query": {
      params: queryParams(["OpenedUtc", "ClosedUtc", "DurationMs", "Name", "PeakWorkingSetBytes"]),
      result: t.object({ rows: t.array(processRow) }),
      description: "The process rows the filter keeps, sorted and cut to take (was queryProcesses).",
    },
    "processlogger.focus.query": {
      params: queryParams(["FocusedAtUtc", "FocusLostAtUtc", "ProcessName"]),
      result: t.object({ rows: t.array(focusRow) }),
      description: "The focus rows the filter keeps, sorted and cut to take (was queryFocus).",
    },
    "processlogger.columns.values": {
      params: t.object({ entity, column: t.string().describe("A column of the entity's table, e.g. Name.") }),
      result: t.object({
        values: t.array(t.nullable(t.string())).describe("Every distinct value the database holds, as invariant text."),
      }),
      description: "The distinct values of one column, for its checklist filter (was getColumnValues).",
    },
    "processlogger.export.csv": {
      params: t.object({
        entity,
        path: t.string().describe("The file the kit's saveFile dialog returned; it already confirmed any overwrite."),
        csv: t.string().describe("The rows the tab shows, as CSV."),
      }),
      result: t.object({ fileName: t.string() }),
      description: "Writes the CSV to the chosen file (was exportCsv; the WPF Save dialog becomes the kit's saveFile).",
    },
    "processlogger.settings.open": {
      params: t.object({}),
      result: t.object({ message: t.string() }),
      description: "Opens ProcessLogger's tab in MindAttic Vault, or says which file to edit (was openSettings).",
    },
  },
  state: {
    "processlogger.settings": t.object({
      refreshSeconds: t.integer().describe("Auto-refresh interval of both tabs."),
      theme: t.enum(["light", "dark", "system"]),
    }),
    "processlogger.logger": t.object({
      state: t.enum(["Running", "Stopped", "NeverStarted"]),
      sinceUtc: t.nullable(t.string().describe("ISO 8601 UTC time: when it started recording, or stopped.")),
      message: t.string(),
    }),
  },
});
