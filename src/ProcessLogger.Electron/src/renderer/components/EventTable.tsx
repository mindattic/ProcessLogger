import { useMemo, useRef, useState } from "react";
import { Button, Checkbox, IconButton, Popover, Radio, RadioGroup, Textbox } from "@mindattic/electron-react";
import { DataGrid, type DataGridColumn } from "@mindattic/electron-react/rich";
import {
  ENTITIES,
  TIME_PRESETS_MINUTES,
  columnDef,
  compareValues,
  field,
  isFilterActive,
  sortLabels,
  type ColumnDef,
  type ColumnFilter,
  type ColumnFilters,
  type Entity,
  type Row,
  type Sort,
} from "../csv";
import { host } from "../host";
import "../viewer.css";

export interface EventTableProps {
  readonly prefix: Entity;
  /** The rows to show, already filtered and sorted (visibleRows). */
  readonly rows: readonly Row[];
  /** No query has returned yet. */
  readonly loading: boolean;
  readonly sort: Sort;
  /** A header click: the column to sort by and its direction. */
  readonly onSortChange: (sort: Sort) => void;
  readonly filters: ColumnFilters;
  readonly onFiltersChange: (filters: ColumnFilters) => void;
}

/**
 * A tab's event grid: a header click sorts (a new column newest or largest first, the same column flips), each
 * header's filter button opens a checklist of the column's values or, for times, "within the last N minutes".
 * Column order and widths persist per tab.
 */
export function EventTable({ prefix, rows, loading, sort, onSortChange, filters, onFiltersChange }: EventTableProps) {
  const entity = ENTITIES[prefix];
  const anchor = useRef<HTMLElement | null>(null);
  const [openCol, setOpenCol] = useState<string | null>(null);
  const [knownValues, setKnownValues] = useState<Readonly<Record<string, readonly string[]>>>({});
  const columnValues = host.useHostCall("processlogger.columns.values");

  const setFilter = (col: string, filter: ColumnFilter) => {
    onFiltersChange({ ...filters, [col]: filter });
  };

  const openFilter = (def: ColumnDef, button: HTMLElement) => {
    if (openCol === def.col) {
      setOpenCol(null);
      return;
    }
    anchor.current = button;
    setOpenCol(def.col);
    if (def.kind === "value" && !knownValues[def.col]) {
      void columnValues.call({ entity: prefix, column: def.col }).then((result) => {
        if (result) setKnownValues((known) => ({ ...known, [def.col]: sortLabels(result.values.map(def.fmt)) }));
      });
    }
  };

  const columns = useMemo<DataGridColumn<Row>[]>(
    () =>
      entity.columns.map((def) => ({
        key: def.col,
        width: def.width,
        sortable: false,
        filterable: false,
        value: (row: Row) => row[field(def.col)],
        format: def.fmt,
        compare: compareValues,
        header: (
          <span className="pl-th">
            <button
              type="button"
              tabIndex={-1}
              className="ma-datagrid__sort"
              title={
                entity.serverSort.includes(def.col)
                  ? "Sort: the database orders the whole record, then the top rows load"
                  : "Sort: orders only the rows loaded"
              }
              onClick={() => {
                onSortChange(sort.col === def.col ? { col: def.col, desc: !sort.desc } : { col: def.col, desc: true });
              }}
            >
              <span className="ma-datagrid__header-text">{def.label}</span>
              <span className="pl-sort-glyph" aria-hidden="true">
                {sort.col === def.col ? (sort.desc ? "\u25BC" : "\u25B2") : ""}
              </span>
            </button>
            <IconButton
              size="sm"
              icon={"\u25BE"}
              label={`Filter ${def.label}`}
              selected={isFilterActive(def, filters[def.col])}
              onPointerDown={(e) => {
                e.stopPropagation();
              }}
              onClick={(e) => {
                openFilter(def, e.currentTarget);
              }}
            />
          </span>
        ),
      })),
    // eslint-disable-next-line react-hooks/exhaustive-deps
    [entity, sort, filters, openCol, knownValues],
  );

  const openDef = openCol ? columnDef(prefix, openCol) : undefined;
  return (
    <>
      <DataGrid
        id={`${prefix}-table`}
        className="pl-grid"
        rows={rows}
        columns={columns}
        rowKey={(row) => String(row.id)}
        showFilters={false}
        selectionMode="multiple"
        persistKey={`processlogger-columns-${prefix}`}
        label={prefix === "process" ? "Processes" : "Focus"}
        emptyText={loading ? "Loading..." : "No rows"}
      />
      <Popover
        anchor={anchor}
        open={openDef !== undefined}
        onClose={() => {
          setOpenCol(null);
        }}
        matchWidth={false}
        className="pl-col-filter"
      >
        {openDef?.kind === "time" && (
          <TimeFilter
            value={filters[openDef.col]?.withinMinutes ?? null}
            onChange={(withinMinutes) => {
              setFilter(openDef.col, { withinMinutes });
            }}
          />
        )}
        {openDef?.kind === "value" && (
          <ValueFilter
            key={openDef.col}
            values={knownValues[openDef.col]}
            selected={filters[openDef.col]?.selected ?? null}
            onChange={(selected) => {
              setFilter(openDef.col, { selected });
            }}
          />
        )}
      </Popover>
    </>
  );
}

interface ValueFilterProps {
  /** Every label the column has held; undefined while loading. */
  readonly values: readonly string[] | undefined;
  readonly selected: ReadonlySet<string> | null;
  readonly onChange: (selected: ReadonlySet<string> | null) => void;
}

/** An Excel-style checklist: search, All, None, and one check box per value. Everything checked is no filter. */
function ValueFilter({ values, selected, onChange }: ValueFilterProps) {
  const [search, setSearch] = useState("");
  const all = values ?? [];
  const shown = search ? all.filter((v) => v.toLowerCase().includes(search.toLowerCase())) : all;
  const toggle = (v: string, checked: boolean) => {
    const next = new Set(selected ?? all);
    if (checked) next.add(v);
    else next.delete(v);
    onChange(next.size === all.length ? null : next);
  };
  return (
    <div className="pl-col-filter__body">
      <Textbox placeholder="Search values..." value={search} onValueChange={setSearch} aria-label="Search values" />
      <div className="pl-col-filter__actions">
        <Button
          size="sm"
          onClick={() => {
            onChange(null);
          }}
        >
          All
        </Button>
        <Button
          size="sm"
          onClick={() => {
            onChange(new Set());
          }}
        >
          None
        </Button>
      </div>
      <div className="pl-col-filter__list">
        {values === undefined
          ? "Loading..."
          : all.length === 0
            ? "(no values yet)"
            : shown.map((v) => (
                <Checkbox
                  key={v}
                  checked={selected === null || selected.has(v)}
                  onCheckedChange={(c) => {
                    toggle(v, c);
                  }}
                >
                  {v}
                </Checkbox>
              ))}
      </div>
    </div>
  );
}

interface TimeFilterProps {
  readonly value: number | null;
  readonly onChange: (withinMinutes: number | null) => void;
}

/** "Any time" or within one of the preset minute counts. */
function TimeFilter({ value, onChange }: TimeFilterProps) {
  return (
    <RadioGroup
      className="pl-col-filter__body"
      value={value === null ? "any" : String(value)}
      onValueChange={(v) => {
        onChange(v === "any" ? null : Number(v));
      }}
    >
      <Radio value="any">Any time</Radio>
      {TIME_PRESETS_MINUTES.map((m) => (
        <Radio key={m} value={String(m)}>
          {`Within ${String(m)} min`}
        </Radio>
      ))}
    </RadioGroup>
  );
}
