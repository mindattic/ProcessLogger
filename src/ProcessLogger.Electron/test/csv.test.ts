// The viewer's row filter, sort and CSV (PL-T110). Run only when the owner asks (golden rule): npm test.
import assert from "node:assert/strict";
import { test } from "node:test";
import {
  BLANK,
  buildCsv,
  csvCell,
  fmtTimestamp,
  minutesAgo,
  rowPasses,
  sortLabels,
  visibleRows,
} from "../src/renderer/csv.ts";

const NOW = Date.parse("2026-12-19T12:00:00Z");

void test("csvCell quotes only cells with a quote, comma or line break", () => {
  assert.equal(csvCell("plain"), "plain");
  assert.equal(csvCell("a,b"), '"a,b"');
  assert.equal(csvCell('say "hi"'), '"say ""hi"""');
  assert.equal(csvCell("two\nlines"), '"two\nlines"');
});

void test("fmtTimestamp slices the text without a timezone shift", () => {
  assert.equal(fmtTimestamp("2026-09-25T18:44:26.9610000"), "2026-09-25 18:44:26.961");
  assert.equal(fmtTimestamp(null), "");
});

void test("minutesAgo reads a timestamp without an offset as UTC", () => {
  assert.equal(minutesAgo("2026-12-19T11:50:00", NOW), 10);
  assert.equal(minutesAgo("not a time", NOW), null);
});

void test("a value filter keeps rows whose label is checked, blanks included", () => {
  const filters = { Title: { selected: new Set([BLANK]) } };
  assert.equal(rowPasses("process", { title: null }, filters, NOW), true);
  assert.equal(rowPasses("process", { title: "Notepad" }, filters, NOW), false);
});

void test("a time filter keeps rows within the minutes", () => {
  const filters = { OpenedUtc: { withinMinutes: 5 } };
  assert.equal(rowPasses("process", { openedUtc: "2026-12-19T11:58:00" }, filters, NOW), true);
  assert.equal(rowPasses("process", { openedUtc: "2026-12-19T11:50:00" }, filters, NOW), false);
  assert.equal(rowPasses("process", { openedUtc: null }, filters, NOW), false);
});

void test("visibleRows sorts text case-insensitively", () => {
  const rows = [{ name: "b" }, { name: "A" }, { name: "c" }];
  const sorted = visibleRows("process", rows, {}, { col: "Name", desc: false }, NOW);
  assert.deepEqual(
    sorted.map((r) => r.name),
    ["A", "b", "c"],
  );
});

void test("sortLabels orders grouped numbers by value", () => {
  assert.deepEqual(sortLabels(["1,200", "30", "5", "5"]), ["5", "30", "1,200"]);
});

void test("buildCsv writes the column names, then each row as shown", () => {
  const csv = buildCsv("focus", [
    {
      processName: "code",
      processId: 7,
      windowTitle: "a, b",
      focusedAtUtc: "2026-12-19T11:00:00.0000000",
      focusLostAtUtc: null,
    },
  ]);
  assert.equal(
    csv,
    'ProcessName,ProcessId,WindowTitle,FocusedAtUtc,FocusLostAtUtc\r\ncode,7,"a, b",2026-12-19 11:00:00.000,',
  );
});
