import "@mindattic/electron-react/styles.css";
import "@mindattic/electron-shell/styles.css";
import { defineApp, mountApp } from "@mindattic/electron-shell";
import contract from "../../contract";
import { ProcessesPage } from "./pages/ProcessesPage";

const app = defineApp({
  name: "ProcessLogger",
  pages: [{ id: "processes", title: "Processes", path: "/", component: ProcessesPage }],
});

mountApp(app, "#root", { contract, role: "electron" });
