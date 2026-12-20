import { useEffect, useState } from "react";
import { Badge, Button, Tabs, useTheme } from "@mindattic/electron-react";
import { host } from "../host";
import "../viewer.css";
import { FocusPage } from "./FocusPage";
import { ProcessesPage } from "./ProcessesPage";

const DEFAULT_REFRESH_SECONDS = 3;

/** The window: the settings cog and its status over the Processes and Focus tabs (ProcessLogger.Frontend index.html). */
export function ViewerPage() {
  const settings = host.useHostState("processlogger.settings");
  const loggerStatus = host.useHostState("processlogger.logger");
  const openSettings = host.useHostCall("processlogger.settings.open");
  const { setTheme } = useTheme();
  const [status, setStatus] = useState("");

  const theme = settings?.theme;
  useEffect(() => {
    if (theme) setTheme(theme);
  }, [theme, setTheme]);

  const seconds = settings && settings.refreshSeconds > 0 ? settings.refreshSeconds : DEFAULT_REFRESH_SECONDS;
  const onSettings = async () => {
    const result = await openSettings.call({});
    if (result) setStatus(result.message);
  };

  return (
    <div className="pl-viewer">
      <div className="pl-topbar">
        {loggerStatus && (
          <Badge
            id="logger-status"
            className="pl-logger-status"
            kind={loggerStatus.state === "Running" ? "good" : "bad"}
            title={loggerStatus.message}
          >
            {loggerStatus.state === "Running" ? "Logger running" : "Logger stopped"}
          </Badge>
        )}
        <span className="pl-status" id="settings-status" role="status">
          {openSettings.error ? openSettings.error.message : status}
        </span>
        <Button
          id="settings-btn"
          iconOnly
          icon={"\u2699"}
          label={
            settings
              ? `Settings in MindAttic Vault (auto-refresh every ${String(seconds)}s, ${settings.theme} theme)`
              : "Settings in MindAttic Vault"
          }
          onClick={() => void onSettings()}
        />
      </div>
      <Tabs
        className="pl-tabs"
        label="Views"
        keepMounted
        items={[
          { key: "process", label: "Processes", content: <ProcessesPage /> },
          { key: "focus", label: "Focus", content: <FocusPage /> },
        ]}
      />
    </div>
  );
}
