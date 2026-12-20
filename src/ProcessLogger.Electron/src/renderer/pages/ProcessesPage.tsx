import { useCallback } from "react";
import { EventTab, type EventQuery } from "../components/EventTab";
import { host } from "../host";

type ProcessSort = NonNullable<Parameters<ReturnType<typeof useProcessQuery>["call"]>[0]["sortBy"]>;

const useProcessQuery = () => host.useHostCall("processlogger.processes.query");

/** The Processes tab: every process the logger recorded, newest first. */
export function ProcessesPage() {
  const processes = useProcessQuery();
  const { call } = processes;
  const query = useCallback(
    async ({ sortBy, ...params }: EventQuery) =>
      (await call({ ...params, sortBy: sortBy as ProcessSort | undefined }))?.rows,
    [call],
  );
  return (
    <EventTab
      prefix="process"
      takeOptions={[50, 100, 200, 500, 1000]}
      query={query}
      queryError={processes.error ? `Invalid filter: ${processes.error.message}` : undefined}
    />
  );
}
