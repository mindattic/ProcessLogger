import { useEffect } from "react";
import { EmptyState } from "@mindattic/electron-react";
import { host } from "../host";

/** The UiHost as one: the settings state path and both queries answered by the logger's database. */
export function HomePage() {
  const settings = host.useHostState("processlogger.settings");
  const processes = host.useHostCall("processlogger.processes.query");
  const focus = host.useHostCall("processlogger.focus.query");
  const connected = settings !== undefined;

  useEffect(() => {
    if (!connected) return;
    void processes.call({ take: 5 });
    void focus.call({ take: 5 });
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [connected]);

  if (!settings) return <EmptyState title="ProcessLogger" description="Connecting to the backend..." />;

  const latest = processes.data?.rows[0];
  const count = (rows: readonly unknown[] | undefined) => (rows ? String(rows.length) : "...");
  const error = processes.error ?? focus.error;
  return (
    <EmptyState
      title="ProcessLogger"
      description={[
        `Auto-refresh every ${String(settings.refreshSeconds)}s, ${settings.theme} theme.`,
        error
          ? `Query failed: ${error.message}`
          : `${count(processes.data?.rows)} latest processes, ${count(focus.data?.rows)} latest focus changes` +
            (latest ? `; newest ${latest.name} at ${latest.openedUtc}.` : "."),
      ].join(" ")}
    />
  );
}
