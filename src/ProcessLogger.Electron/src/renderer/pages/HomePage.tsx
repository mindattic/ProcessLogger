import { EmptyState } from "@mindattic/electron-react";
import { host } from "../host";

export function HomePage() {
  const settings = host.useHostState("processlogger.settings");
  return (
    <EmptyState
      title="ProcessLogger"
      description={
        settings
          ? `Auto-refresh every ${settings.refreshSeconds}s, ${settings.theme} theme.`
          : "Connecting to the backend..."
      }
    />
  );
}
