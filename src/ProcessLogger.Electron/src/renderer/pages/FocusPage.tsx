import { useCallback } from "react";
import { EventTab, type EventQuery } from "../components/EventTab";
import { host } from "../host";

type FocusSort = NonNullable<Parameters<ReturnType<typeof useFocusQuery>["call"]>[0]["sortBy"]>;

const useFocusQuery = () => host.useHostCall("processlogger.focus.query");

/** The Focus tab: every change of the foreground window, newest first. */
export function FocusPage() {
  const focus = useFocusQuery();
  const { call } = focus;
  const query = useCallback(
    async ({ sortBy, ...params }: EventQuery) =>
      (await call({ ...params, sortBy: sortBy as FocusSort | undefined }))?.rows,
    [call],
  );
  return (
    <EventTab
      prefix="focus"
      takeOptions={[50, 100, 200, 500]}
      query={query}
      queryError={focus.error ? `Invalid filter: ${focus.error.message}` : undefined}
    />
  );
}
