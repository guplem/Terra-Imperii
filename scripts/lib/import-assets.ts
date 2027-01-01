import { join } from "node:path";
import { programPath, toolEnvironment } from "./tools.ts";

const project = join(import.meta.dirname, "..", "..", "src", "Game");

function runGodot(): number | null {
  const command = [programPath("godot"), "--headless", "--path", project, "--import"];
  // Its progress goes to the error output, so a script can print only its result.
  return Bun.spawnSync(command, { stdout: 2, stderr: "inherit", env: toolEnvironment() }).exitCode;
}

// On Windows, Godot crashes now and then: between two fonts, or while it closes after good work. Once, both came in one
// build. Each run keeps what the one before made, so the third has nearly nothing to do, and a real error fails each time.
const mostRuns = 3;

// Godot converts the pictures, models and sounds to its own format.
export function importAssets(run: () => number | null = runGodot): void {
  let code: number | null = null;
  for (let i = 1; i <= mostRuns; i++) {
    code = run();
    if (code === 0) return;
    console.warn(`WARNING: run ${i} of the import of Godot ended with code ${code}.`);
  }
  throw new Error(`The import of Godot failed ${mostRuns} times, with code ${code}.`);
}
