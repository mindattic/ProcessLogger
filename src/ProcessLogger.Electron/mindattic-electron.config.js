/** Options for `mindattic-electron` (build, dev, release); everything left out is the kit's default. */
export default {
  appName: "ProcessLogger",
  main: { bundle: [/^@mindattic\//] },
  builder: {
    appId: "com.mindattic.processlogger",
    icon: "../../assets/process.ico",
    config: { productName: "ProcessLogger", executableName: "ProcessLogger.Electron" },
  },
};
