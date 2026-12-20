import "@mindattic/electron-react/styles.css";
import "@mindattic/electron-shell/styles.css";
import { createRoot } from "react-dom/client";
import { createBridge } from "@mindattic/electron-react";
import { defineApp, ShellRoot } from "@mindattic/electron-shell";
import contract from "../../contract";
import { ViewerPage } from "./pages/ViewerPage";

const app = defineApp({ name: "ProcessLogger" });

const root = document.querySelector("#root");
if (!root) throw new Error("ProcessLogger: #root is missing from index.html.");

/** The kit's providers around the one viewer page: no sidebar or page routing, as the WPF window had none. */
createRoot(root).render(
  <ShellRoot app={app} bridge={createBridge({ role: "electron" })} contract={contract}>
    <ViewerPage />
  </ShellRoot>,
);
