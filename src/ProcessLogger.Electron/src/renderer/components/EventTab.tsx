import { useCallback, useEffect, useRef, useState } from "react";
import { saveFile, useConnectionState } from "@mindattic/electron-react";
import { buildCsv, ENTITIES, visibleRows, type ColumnFilters, type Entity, type Row, type Sort } from "../csv";
import { host } from "../host";
import { EventTable } from "./EventTable";
import { DEFAULT_FILTER, FilterBar, type FilterValues, type MatchMode } from "./FilterBar";

const DEFAULT_REFRESH_SECONDS = 3;

export interface EventQuery {
  readonly include: string;
  readonly exclude: string;
  readonly includeMode: MatchMode;
  readonly excludeMode: MatchMode;
  readonly take: number;
  /** Only a column the database can sort; the others order the loaded rows. */
  readonly sortBy: string | undefined;
  readonly descending: boolean;
}

export interface EventTabProps {
  readonly prefix: Entity;
  readonly takeOptions: readonly number[];
  /** Runs the tab's query; undefined when it failed. */
  readonly query: (params: EventQuery) => Promise<readonly Row[] | undefined>;
  /** The latest query's failure. */
  readonly queryError: string | undefined;
}

/** One tab of the viewer (index.html section#tab-<prefix>): its filter bar, its grid, export and auto-refresh. */
export function EventTab({ prefix, takeOptions, query, queryError }: EventTabProps) {
  const entity = ENTITIES[prefix];
  const settings = host.useHostState("processlogger.settings");
  const connected = useConnectionState().state === "open";
  const exportCsv = host.useHostCall("processlogger.export.csv");
  const [filter, setFilter] = useState<FilterValues>(DEFAULT_FILTER);
  const [sort, setSort] = useState<Sort>(entity.defaultSort);
  const [columnFilters, setColumnFilters] = useState<ColumnFilters>({});
  const [rows, setRows] = useState<readonly Row[]>();
  const [exportStatus, setExportStatus] = useState<string>();

  const refresh = useCallback(
    async (s: Sort = sort) => {
      const result = await query({
        include: filter.include,
        exclude: filter.exclude,
        includeMode: filter.matchMode,
        excludeMode: filter.matchMode,
        take: filter.take,
        sortBy: entity.serverSort.includes(s.col) ? s.col : undefined,
        descending: s.desc,
      });
      if (result) setRows(result);
    },
    [query, filter, sort, entity],
  );

  const latest = useRef(refresh);
  useEffect(() => {
    latest.current = refresh;
  }, [refresh]);

  const seconds = settings && settings.refreshSeconds > 0 ? settings.refreshSeconds : DEFAULT_REFRESH_SECONDS;
  useEffect(() => {
    if (!connected) return;
    void latest.current();
    const timer = setInterval(() => void latest.current(), seconds * 1000);
    return () => {
      clearInterval(timer);
    };
  }, [seconds, connected]);

  const sortBy = (next: Sort) => {
    setSort(next);
    void refresh(next);
  };

  const shown = visibleRows(prefix, rows ?? [], columnFilters, sort);

  const onExport = async () => {
    setExportStatus("");
    const stamp = new Date().toISOString().slice(0, 10);
    const path = await saveFile({
      title: "Export to CSV",
      defaultPath: `processlogger-${prefix}-${stamp}.csv`,
      filters: [{ name: "CSV", extensions: ["csv"] }],
    });
    if (!path) return;
    const saved = await exportCsv.call({ entity: prefix, path, csv: buildCsv(prefix, shown) });
    if (saved) setExportStatus(`Exported to ${saved.fileName}.`);
  };

  return (
    <section id={`tab-${prefix}`} className="pl-tab">
      <FilterBar
        prefix={prefix}
        takeOptions={takeOptions}
        value={filter}
        onChange={setFilter}
        onRefresh={() => void refresh()}
        onResetSort={() => {
          sortBy(entity.defaultSort);
        }}
        onExportCsv={() => void onExport()}
        error={connected ? queryError : undefined}
        exportStatus={exportCsv.error ? `Export failed: ${exportCsv.error.message}` : exportStatus}
      />
      <EventTable
        prefix={prefix}
        rows={shown}
        loading={rows === undefined}
        sort={sort}
        onSortChange={sortBy}
        filters={columnFilters}
        onFiltersChange={setColumnFilters}
      />
    </section>
  );
}
