/** Options for `mindattic-electron` (build, dev, release); everything left out is the kit's default. */
export default {
  appName: "ProcessLogger",
  main: { bundle: [/^@mindattic\//] },
  builder: {
    appId: "com.mindattic.processlogger",
    config: { productName: "ProcessLogger", executableName: "ProcessLogger.Electron" },
  },
};
