import kit from "@mindattic/electron-build/eslint";
import { defineConfig } from "eslint/config";

/** The kit's config; main, preload and tests are type-checked with tsconfig.node.json, the renderer with tsconfig.json. */
export default defineConfig(kit, {
  files: ["src/main/**/*.ts", "src/preload/**/*.ts", "test/**/*.ts", "e2e/**/*.ts", "playwright.config.ts"],
  languageOptions: {
    parserOptions: { projectService: false, project: "./tsconfig.node.json", tsconfigRootDir: import.meta.dirname },
  },
});
