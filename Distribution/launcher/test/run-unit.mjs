// Bundles and runs the launcher's unit tests with Node's test runner (no Electron needed).
import { build } from "esbuild";
import { spawnSync } from "child_process";
import * as path from "path";
import { fileURLToPath } from "url";
const here = path.dirname(fileURLToPath(import.meta.url));
const out = path.join(here, "..", "build-test", "update-verify.test.cjs");
await build({ entryPoints: [path.join(here, "update-verify.test.ts")], bundle: true, platform: "node", target: "node20", outfile: out, logLevel: "warning" });
process.exit(spawnSync(process.execPath, ["--test", out], { stdio: "inherit" }).status ?? 1);
