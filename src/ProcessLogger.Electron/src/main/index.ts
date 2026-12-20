import { createApp } from "@mindattic/electron-main";

void createApp({
  name: "processlogger",
  title: "ProcessLogger",
  bridgeRole: "electron",
  window: { width: 1200, height: 700 },
  backend: {
    appName: "ProcessLogger",
    devPath: "../ProcessLogger.UiHost/bin/Debug/net10.0-windows/ProcessLogger.UiHost.exe",
    discoveryTimeoutMs: 90_000,
  },
});
