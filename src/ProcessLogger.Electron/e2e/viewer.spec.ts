// The WPF viewer's behaviour (ProcessLogger.Frontend: wwwroot/app.js, MainWindow.xaml.cs), checked on the Electron
// viewer. docs/ELECTRON-PORT.md, "Parity", lists each behaviour with the test here that covers it.
import { execFileSync } from "node:child_process";
import {
  copyFileSync,
  existsSync,
  mkdirSync,
  mkdtempSync,
  readdirSync,
  readFileSync,
  rmSync,
  writeFileSync,
} from "node:fs";
import { tmpdir } from "node:os";
import { basename, dirname, join, resolve } from "node:path";
import { fileURLToPath } from "node:url";
import {
  attachConsoles,
  attachScreenshots,
  launchApp,
  testFailed,
  type AppFolders,
  type LaunchedApp,
} from "@mindattic/electron-testing/playwright";
import { expect, test, type Locator } from "@playwright/test";

const APP = resolve(dirname(fileURLToPath(import.meta.url)), "..");
/** TourDemoData seeds exactly these many rows. */
const PROCESS_ROWS = 160;
const FOCUS_ROWS = 60;
/** Long enough that only a button press or a header click re-queries during a test. */
const NO_AUTO_REFRESH = 600;

const PROCESS_COLUMNS = [
  "Name",
  "Title",
  "PID",
  "Parent",
  "Path",
  "Opened (UTC)",
  "Closed (UTC)",
  "Duration (ms)",
  "Peak WS (KB)",
  "Final WS (KB)",
  "Samples",
  "Source",
];
const FOCUS_COLUMNS = ["Process", "PID", "Window title", "Focused (UTC)", "Lost (UTC)"];
const CSV_HEADER =
  "Name,Title,ProcessId,ParentProcessName,Path,OpenedUtc,ClosedUtc,DurationMs,PeakWorkingSetBytes,FinalWorkingSetBytes,SampleCount,Source";

type Prefix = "process" | "focus";

let folders: AppFolders;
let viewer: LaunchedApp;

const temp = () => join(folders.root, "temp");
/** Where the backend, under the moved profile, keeps its settings and the logger's database. */
const dataFolder = () => join(folders.localAppData, "MindAttic", "ProcessLogger");

/** Folders for one viewer. Windows gives .NET the profile's own folder whatever LOCALAPPDATA says, so the whole profile
 * moves: Main and the backend then agree on where the discovery file is, and nothing of this machine is read. */
function makeFolders(): AppFolders {
  const root = mkdtempSync(join(tmpdir(), "processlogger-e2e-"));
  const made = {
    root,
    userData: join(root, "user-data"),
    localAppData: join(root, "home", "AppData", "Local"),
    roaming: join(root, "roaming"),
  };
  for (const folder of [made.userData, made.localAppData, join(root, "home", "AppData", "Roaming"), made.roaming])
    mkdirSync(folder, { recursive: true });
  return made;
}

const removeFolders = () => {
  rmSync(folders.root, { recursive: true, force: true, maxRetries: 20, retryDelay: 250 });
};

/** Saves the settings as MindAttic Vault does; the backend watches the file. */
function saveSettings(refreshIntervalSeconds: number, theme: "System" | "Light" | "Dark" = "Dark"): void {
  mkdirSync(dataFolder(), { recursive: true });
  writeFileSync(join(dataFolder(), "settings.json"), JSON.stringify({ refreshIntervalSeconds, theme }));
}

const backendRuns = () =>
  /ProcessLogger\.UiHost/i.test(execFileSync("tasklist", ["/fo", "csv", "/nh"], { encoding: "utf8" }));

/** Starts the built viewer and waits for its first rows. */
async function openViewer(...args: string[]): Promise<LaunchedApp> {
  await expect
    .poll(backendRuns, { message: "Close ProcessLogger first: its backend runs once per user.", timeout: 20_000 })
    .toBe(false);
  mkdirSync(temp(), { recursive: true });
  const launched = await launchApp({
    appPath: APP,
    folders,
    args,
    env: { USERPROFILE: join(folders.root, "home"), TEMP: temp(), TMP: temp() },
    timeoutMs: 60_000,
  });
  try {
    await expect(launched.window.locator("#process-table")).toHaveAttribute("aria-rowcount", "101", {
      timeout: 90_000,
    });
  } catch (error) {
    console.log(launched.mainConsole.slice(-20).join("\n"));
    await launched.close();
    throw error;
  }
  return launched;
}

const byId = (id: string) => viewer.window.locator(`#${id}`);
const grid = (prefix: Prefix) => byId(`${prefix}-table`);
const popover = () => viewer.window.locator(".pl-col-filter");

/** How many rows the grid holds; it draws only those in view, and counts its header row. */
const rowCount = async (prefix: Prefix) => Number(await grid(prefix).getAttribute("aria-rowcount")) - 1;
const expectRows = (prefix: Prefix, count: number) =>
  expect(grid(prefix)).toHaveAttribute("aria-rowcount", String(count + 1));

const columnIndex = (prefix: Prefix, label: string) =>
  (prefix === "process" ? PROCESS_COLUMNS : FOCUS_COLUMNS).indexOf(label) + 1;
/** The drawn cells of one column, top to bottom. */
const cells = (prefix: Prefix, label: string) =>
  grid(prefix).locator(`[role=gridcell][aria-colindex="${String(columnIndex(prefix, label))}"]`);
const firstCell = (prefix: Prefix, label: string) =>
  grid(prefix).locator(`[data-index="0"] [aria-colindex="${String(columnIndex(prefix, label))}"]`);

const header = (prefix: Prefix, label: string) => grid(prefix).getByRole("button", { name: label, exact: true });
const filterButton = (prefix: Prefix, label: string) =>
  grid(prefix).getByRole("button", { name: `Filter ${label}`, exact: true });
const expectSort = (prefix: Prefix, label: string, glyph: "▲" | "▼" | "") =>
  expect(header(prefix, label).locator(".pl-sort-glyph")).toHaveText(glyph);

async function pick(selectId: string, option: string): Promise<void> {
  await byId(selectId).click();
  await viewer.window.getByRole("option", { name: option, exact: true }).click();
  await expect(byId(selectId)).toContainText(option);
}

/** Answers the next save dialogs without showing one, and keeps the last request in the main process. */
const answerSaveDialog = (path: string | null) =>
  viewer.app.evaluate(({ dialog }, filePath) => {
    dialog.showSaveDialog = ((_window: unknown, options: unknown) => {
      (globalThis as { saveRequest?: unknown }).saveRequest = options;
      return Promise.resolve({ canceled: filePath === null, filePath: filePath ?? "" });
    }) as typeof dialog.showSaveDialog;
  }, path);
const saveRequest = () => viewer.app.evaluate(() => (globalThis as { saveRequest?: unknown }).saveRequest ?? {});

/** Every drawn cell of the locator passes. */
async function expectEvery(cellsOf: Locator, pattern: RegExp): Promise<void> {
  await expect(async () => {
    const texts = await cellsOf.allTextContents();
    expect(texts.length).toBeGreaterThan(0);
    for (const text of texts) expect(text).toMatch(pattern);
  }).toPass({ timeout: 15_000 });
}

// eslint-disable-next-line no-empty-pattern -- Playwright reads the fixtures it needs from this pattern.
test.afterEach(async ({}, testInfo) => {
  if (!testFailed(testInfo)) return;
  await attachScreenshots(testInfo, viewer.app);
  await attachConsoles(testInfo, viewer);
});

// One viewer for the whole group: each test puts back what it changed, and a failure starts a fresh one.
test.describe("the viewer on the demo database (--tour)", () => {
  test.beforeAll(async () => {
    test.setTimeout(180_000);
    folders = makeFolders();
    saveSettings(NO_AUTO_REFRESH);
    viewer = await openViewer("--tour");
  });
  test.afterAll(async () => {
    await viewer.close();
    removeFolders();
  });

  test("opens as ProcessLogger at 1200 x 700 on the Processes tab, newest first", async () => {
    const { app, window } = viewer;
    expect(await window.title()).toBe("ProcessLogger");
    expect(await app.evaluate(({ BrowserWindow }) => BrowserWindow.getAllWindows()[0]?.getSize())).toEqual([1200, 700]);
    await expect(window.getByRole("tab")).toHaveText(["Processes", "Focus"]);
    await expect(window.getByRole("tab", { name: "Processes" })).toHaveAttribute("aria-selected", "true");
    await expect(grid("process").locator(".ma-datagrid__sort .ma-datagrid__header-text")).toHaveText(PROCESS_COLUMNS);
    await expectSort("process", "Opened (UTC)", "▼");
    const opened = await cells("process", "Opened (UTC)").allTextContents();
    expect(opened).toEqual([...opened].sort().reverse());
    expect(opened[0]).toMatch(/^\d{4}-\d\d-\d\d \d\d:\d\d:\d\d\.\d{3}$/);
    await expect(byId("logger-status")).toHaveText("Logger running");
    await expect(byId("logger-status")).toHaveAttribute("title", /^Recording since /);
  });

  test("include, exclude and match filter the names on Refresh", async () => {
    await pick("process-take", "500");
    await byId("process-refresh").click();
    await expectRows("process", PROCESS_ROWS);

    await byId("process-include").fill("chrome");
    await byId("process-refresh").click();
    await expectEvery(cells("process", "Name"), /^chrome\.exe$/);
    const chrome = await rowCount("process");

    await byId("process-include").fill("");
    await byId("process-exclude").fill("chrome");
    await byId("process-refresh").click();
    await expectRows("process", PROCESS_ROWS - chrome);

    await byId("process-exclude").fill("");
    await byId("process-include").fill("chrom");
    await pick("process-match-mode", "Exact string");
    await byId("process-refresh").click();
    await expect(grid("process")).toContainText("No rows");
    await byId("process-include").fill("chrome.exe");
    await byId("process-refresh").click();
    await expectRows("process", chrome);

    await pick("process-match-mode", "Regex");
    await byId("process-include").fill("^(chrome|git)\\.exe$");
    await byId("process-refresh").click();
    await expectEvery(cells("process", "Name"), /^(chrome|git)\.exe$/);
    const both = await rowCount("process");
    expect(both).toBeGreaterThan(chrome);

    await byId("process-include").fill("(");
    await byId("process-refresh").click();
    await expect(byId("process-error")).toHaveText(/^Invalid filter: .+/);
    await expectRows("process", both);

    await byId("process-include").fill("");
    await pick("process-match-mode", "Partial text");
    await pick("process-take", "100");
    await byId("process-refresh").click();
    await expect(byId("process-error")).toBeEmpty();
    await expectRows("process", 100);
  });

  test("Last offers the WPF row counts and cuts the rows", async () => {
    await byId("process-take").click();
    await expect(viewer.window.getByRole("option")).toHaveText(["50", "100", "200", "500", "1000"]);
    await viewer.window.getByRole("option", { name: "50", exact: true }).click();
    await byId("process-refresh").click();
    await expectRows("process", 50);
    await pick("process-take", "100");
    await byId("process-refresh").click();
    await expectRows("process", 100);
  });

  test("a header click sorts the whole record, a second flips it, and Reset sort goes back to newest first", async () => {
    const newest = await firstCell("process", "Opened (UTC)").textContent();

    await header("process", "Name").click();
    await expectSort("process", "Name", "▼");
    await expectSort("process", "Opened (UTC)", "");
    await expect(firstCell("process", "Name")).toHaveText("Spotify.exe");
    await header("process", "Name").click();
    await expectSort("process", "Name", "▲");
    await expect(firstCell("process", "Name")).toHaveText("chrome.exe");

    // The heaviest of all the rows, not of the newest 50.
    await pick("process-take", "500");
    await header("process", "Peak WS (KB)").click();
    await expectRows("process", PROCESS_ROWS);
    const heaviest = (await firstCell("process", "Peak WS (KB)").textContent()) ?? "";
    await pick("process-take", "50");
    await byId("process-refresh").click();
    await expectRows("process", 50);
    await expect(firstCell("process", "Peak WS (KB)")).toHaveText(heaviest);

    await expect(header("process", "Peak WS (KB)")).toHaveAttribute("title", /^Sort: the database orders/);
    await expect(header("process", "PID")).toHaveAttribute("title", /^Sort: orders only the rows loaded/);
    // A column the database can't sort orders the loaded rows.
    await header("process", "PID").click();
    await expectSort("process", "PID", "▼");
    await expect(async () => {
      const pids = (await cells("process", "PID").allTextContents()).map(Number);
      expect(pids).toEqual([...pids].sort((a, b) => b - a));
    }).toPass({ timeout: 15_000 });

    await pick("process-take", "100");
    await byId("process-reset-sort").click();
    await expectSort("process", "Opened (UTC)", "▼");
    await expectSort("process", "PID", "");
    await expectRows("process", 100);
    await expect(firstCell("process", "Opened (UTC)")).toHaveText(newest ?? "");
  });

  test("a column's checklist filters by the values the record holds", async () => {
    await filterButton("process", "Name").click();
    await expect(popover().getByRole("checkbox")).toHaveCount(12);
    await expect(popover().getByRole("checkbox", { checked: true })).toHaveCount(12);

    await popover().getByRole("textbox", { name: "Search values" }).fill("POWER");
    await expect(popover().getByRole("checkbox")).toHaveCount(1);
    await popover().getByRole("textbox", { name: "Search values" }).fill("");

    await popover().getByRole("button", { name: "None", exact: true }).click();
    await expect(grid("process")).toContainText("No rows");
    // The label takes the click: the box itself is drawn over its input.
    await popover().getByText("notepad.exe", { exact: true }).click();
    await expect(popover().getByRole("checkbox", { name: "notepad.exe" })).toBeChecked();
    await viewer.window.keyboard.press("Escape");
    await expect(popover()).toHaveCount(0);
    await expectEvery(cells("process", "Name"), /^notepad\.exe$/);
    await expect(filterButton("process", "Name")).toHaveClass(/ma-btn--selected/);

    await filterButton("process", "Name").click();
    await popover().getByRole("button", { name: "All", exact: true }).click();
    await expectRows("process", 100);
    // A click outside closes it, as in the WPF viewer.
    await byId("process-include").click();
    await expect(popover()).toHaveCount(0);
    await expect(filterButton("process", "Name")).not.toHaveClass(/ma-btn--selected/);
  });

  test("a time column filters by the last minutes", async () => {
    await pick("process-take", "500");
    await byId("process-refresh").click();
    await expectRows("process", PROCESS_ROWS);

    await filterButton("process", "Opened (UTC)").click();
    await expect(popover().getByRole("radio")).toHaveCount(10);
    for (const label of ["Any time", ...[1, 2, 3, 4, 5, 10, 20, 30, 60].map((m) => `Within ${String(m)} min`)])
      await expect(popover().getByText(label, { exact: true })).toBeVisible();
    await popover().getByText("Within 60 min", { exact: true }).click();
    await expect.poll(() => rowCount("process")).toBeLessThan(PROCESS_ROWS);
    expect(await rowCount("process")).toBeGreaterThan(0);
    await expect(filterButton("process", "Opened (UTC)")).toHaveClass(/ma-btn--selected/);

    await popover().getByText("Any time", { exact: true }).click();
    await expectRows("process", PROCESS_ROWS);
    await viewer.window.keyboard.press("Escape");
    await pick("process-take", "100");
    await byId("process-refresh").click();
    await expectRows("process", 100);
  });

  test("the Focus tab has its own filters, and each tab keeps its state", async () => {
    const { window } = viewer;
    await byId("process-include").fill("kept");
    await window.getByRole("tab", { name: "Focus" }).click();
    await expectRows("focus", FOCUS_ROWS);
    await expect(byId("process-table")).toBeHidden();
    await expect(grid("focus").locator(".ma-datagrid__sort .ma-datagrid__header-text")).toHaveText(FOCUS_COLUMNS);
    await expectSort("focus", "Focused (UTC)", "▼");

    await byId("focus-take").click();
    await expect(window.getByRole("option")).toHaveText(["50", "100", "200", "500"]);
    await window.getByRole("option", { name: "50", exact: true }).click();
    await byId("focus-refresh").click();
    await expectRows("focus", 50);

    await byId("focus-include").fill("Code");
    await byId("focus-refresh").click();
    await expectEvery(cells("focus", "Process"), /^Code$/);
    await byId("focus-include").fill("");
    await byId("focus-exclude").fill("Code");
    await byId("focus-refresh").click();
    await expectEvery(cells("focus", "Process"), /^(?!Code$)/);

    await header("focus", "Process").click();
    await expect(firstCell("focus", "Process")).toHaveText("notepad");
    await byId("focus-reset-sort").click();
    await expectSort("focus", "Focused (UTC)", "▼");

    await filterButton("focus", "Process").click();
    await expect(popover().getByRole("checkbox")).toHaveCount(5);
    await window.keyboard.press("Escape");

    await byId("focus-exclude").fill("");
    await pick("focus-take", "100");
    await byId("focus-refresh").click();
    await expectRows("focus", FOCUS_ROWS);
    await window.getByRole("tab", { name: "Processes" }).click();
    await expect(byId("process-include")).toHaveValue("kept");
    await byId("process-include").fill("");
  });

  test("Export CSV suggests the WPF file name, and a cancelled dialog does nothing", async () => {
    await answerSaveDialog(null);
    await byId("process-export-csv").click();
    await expect.poll(saveRequest).toMatchObject({
      title: "Export to CSV",
      defaultPath: expect.stringMatching(/^processlogger-process-\d{4}-\d\d-\d\d\.csv$/),
      filters: [{ name: "CSV", extensions: ["csv"] }],
    });
    await expect(byId("process-export-status")).toBeEmpty();

    // A tour says what it would do and writes nothing.
    const file = join(temp(), "tour.csv");
    await answerSaveDialog(file);
    await byId("process-export-csv").click();
    await expect(byId("process-export-status")).toHaveText("Exported to tour.csv.");
    expect(existsSync(file)).toBe(false);
  });

  test("the cog names the current settings and reports in the top bar", async () => {
    await expect(byId("settings-btn")).toHaveAttribute(
      "title",
      `Settings in MindAttic Vault (auto-refresh every ${String(NO_AUTO_REFRESH)}s, dark theme)`,
    );
    await byId("settings-btn").click();
    await expect(byId("settings-status")).toHaveText(
      "Tour: the refresh interval and theme are set in MindAttic Vault.",
    );
  });

  test("saved settings apply at once: the theme, and the auto-refresh that re-queries by itself", async () => {
    const root = viewer.window.locator("html");
    await expect(root).toHaveAttribute("data-theme", "dark");
    saveSettings(1, "Light");
    await expect(byId("settings-btn")).toHaveAttribute("title", /every 1s, light theme/);
    await expect(root).toHaveAttribute("data-theme", "light");

    await byId("process-include").fill("chrome");
    await expectEvery(cells("process", "Name"), /^chrome\.exe$/);
    await byId("process-include").fill("");
    await expectRows("process", 100);

    saveSettings(NO_AUTO_REFRESH);
    await expect(root).toHaveAttribute("data-theme", "dark");
  });
});

// A tour never writes a file or reads a heartbeat, so these run without --tour, on a copy of the demo database put
// where the logger's own would be. The cog isn't clicked here: it would open the real MindAttic Vault.
test.describe("the viewer on a logger's database", () => {
  let nameWidth: string | null;

  test.beforeAll(async () => {
    test.setTimeout(300_000);
    folders = makeFolders();
    saveSettings(1);
    viewer = await openViewer("--tour");

    const handle = grid("process").getByRole("separator", { name: "Resize Name" });
    const before = Number(await handle.getAttribute("aria-valuenow"));
    const box = await handle.boundingBox();
    if (!box) throw new Error("The Name column has no resize handle.");
    const [x, y] = [box.x + box.width / 2, box.y + box.height / 2];
    await viewer.window.mouse.move(x, y);
    await viewer.window.mouse.down();
    await viewer.window.mouse.move(x + 80, y, { steps: 4 });
    await viewer.window.mouse.up();
    nameWidth = await handle.getAttribute("aria-valuenow");
    expect(Number(nameWidth)).toBeGreaterThan(before + 40);

    const tour = readdirSync(temp()).find((name) => name.startsWith("ProcessLogger-tour-"));
    if (!tour) throw new Error("The tour made no demo database.");
    // The -wal file holds rows not yet moved into the database.
    for (const name of readdirSync(join(temp(), tour)).filter((n) => !n.endsWith("-shm")))
      copyFileSync(
        join(temp(), tour, name),
        join(dataFolder(), name.replace("processlogger-tour.db", "processlogger.db")),
      );
    await viewer.close();
    viewer = await openViewer();
  });
  test.afterAll(async () => {
    await viewer.close();
    removeFolders();
  });

  test("a column's width is kept across restarts", async () => {
    await expect(grid("process").getByRole("separator", { name: "Resize Name" })).toHaveAttribute(
      "aria-valuenow",
      nameWidth ?? "",
    );
  });

  test("Export CSV writes the rows on screen, filtered and sorted, and says when it can't", async () => {
    await byId("process-include").fill("chrome");
    await byId("process-refresh").click();
    await expectEvery(cells("process", "Name"), /^chrome\.exe$/);
    const count = await rowCount("process");
    const newest = await firstCell("process", "Opened (UTC)").textContent();

    const file = join(temp(), "rows.csv");
    await answerSaveDialog(file);
    await byId("process-export-csv").click();
    await expect(byId("process-export-status")).toHaveText(`Exported to ${basename(file)}.`);
    const [head, ...lines] = readFileSync(file, "utf8")
      .replace(/^\uFEFF/, "")
      .trimEnd()
      .split(/\r?\n/);
    expect(head).toBe(CSV_HEADER);
    expect(lines).toHaveLength(count);
    for (const line of lines) expect(line).toMatch(/^chrome\.exe,/);
    expect(lines[0]).toContain(newest ?? "");

    // A folder that can't be made: its parent is the file just written.
    await answerSaveDialog(join(file, "rows.csv"));
    await byId("process-export-csv").click();
    await expect(byId("process-export-status")).toHaveText(/^Export failed: .+/);

    await byId("process-include").fill("");
    await byId("process-refresh").click();
    await expectRows("process", 100);
  });

  test("the logger's status follows its heartbeat", async () => {
    await expect(byId("logger-status")).toHaveText("Logger stopped");
    await expect(byId("logger-status")).toHaveAttribute("title", /^The logger has not run on this database/);
    const now = new Date().toISOString();
    writeFileSync(
      join(dataFolder(), "logger.json"),
      JSON.stringify({ ProcessId: process.pid, StartedUtc: now, LastBeatUtc: now, StoppedUtc: null }),
    );
    await expect(byId("logger-status")).toHaveText("Logger running");
  });
});
