import { Button, FormRow, Select, Textbox } from "@mindattic/electron-react";
import type { Entity } from "../csv";
import "../viewer.css";

export type MatchMode = "PartialText" | "ExactString" | "Regex";

export interface FilterValues {
  readonly include: string;
  readonly exclude: string;
  readonly matchMode: MatchMode;
  readonly take: number;
}

export const DEFAULT_FILTER: FilterValues = { include: "", exclude: "", matchMode: "PartialText", take: 100 };

const MATCH_OPTIONS = [
  { value: "PartialText" as const, label: "Partial text" },
  { value: "ExactString" as const, label: "Exact string" },
  { value: "Regex" as const, label: "Regex" },
];

export interface FilterBarProps {
  readonly prefix: Entity;
  /** The row counts the Last list offers. */
  readonly takeOptions: readonly number[];
  readonly value: FilterValues;
  readonly onChange: (value: FilterValues) => void;
  readonly onRefresh: () => void;
  readonly onResetSort: () => void;
  readonly onExportCsv: () => void;
  readonly error?: string | undefined;
  readonly exportStatus?: string | undefined;
}

/** A tab's filter bar: include and exclude text, how they match, how many rows, and refresh, reset sort and export. */
export function FilterBar({
  prefix,
  takeOptions,
  value,
  onChange,
  onRefresh,
  onResetSort,
  onExportCsv,
  error,
  exportStatus,
}: FilterBarProps) {
  const set = (patch: Partial<FilterValues>) => {
    onChange({ ...value, ...patch });
  };
  return (
    <div className="pl-filter-bar">
      <FormRow label="Include:" controlId={`${prefix}-include`}>
        <Textbox
          value={value.include}
          onValueChange={(include) => {
            set({ include });
          }}
        />
      </FormRow>
      <FormRow label="Exclude:" controlId={`${prefix}-exclude`}>
        <Textbox
          value={value.exclude}
          onValueChange={(exclude) => {
            set({ exclude });
          }}
        />
      </FormRow>
      <FormRow label="Match:" controlId={`${prefix}-match-mode`}>
        <Select
          options={MATCH_OPTIONS}
          value={value.matchMode}
          onValueChange={(matchMode) => {
            set({ matchMode });
          }}
        />
      </FormRow>
      <FormRow label="Last:" controlId={`${prefix}-take`}>
        <Select
          options={takeOptions.map((n) => ({ value: n, label: String(n) }))}
          value={value.take}
          onValueChange={(take) => {
            set({ take });
          }}
        />
      </FormRow>
      <Button id={`${prefix}-refresh`} onClick={onRefresh}>
        Refresh
      </Button>
      <Button id={`${prefix}-reset-sort`} title="Sort by newest first" onClick={onResetSort}>
        Reset sort
      </Button>
      <Button id={`${prefix}-export-csv`} title="Export the filtered, sorted rows below to CSV" onClick={onExportCsv}>
        Export CSV
      </Button>
      <span className="pl-filter-error" id={`${prefix}-error`} role="alert">
        {error ?? ""}
      </span>
      <span className="pl-status" id={`${prefix}-export-status`} role="status">
        {exportStatus ?? ""}
      </span>
    </div>
  );
}
