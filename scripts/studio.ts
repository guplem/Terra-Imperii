// `bun run studio`: makes the opening of the studio from art/studio/: the shapes and times for the picture, and the melody.
// `--wav` also writes the melody with no loss beside its score.
import { join } from "node:path";
import { pythonWithNumpy } from "./lib/python.ts";

const python = pythonWithNumpy();
if (python === undefined || Bun.which("ffmpeg") === null) {
  console.error("The opening needs Python with numpy, and ffmpeg. See docs/setup.md.");
  process.exit(1);
}
const script = join(import.meta.dirname, "..", "art", "studio", "build.py");
const result = Bun.spawnSync([python, "-B", script, ...process.argv.slice(2)], {
  stdout: "inherit",
  stderr: "inherit",
});
process.exit(result.exitCode);
