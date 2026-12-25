// `bun run benchmark [options]`: takes the camera trip of the game, and prints its speed as JSON.
// `bun run benchmark --movie=trip.mp4`: saves the trip as a video. It needs ffmpeg and measures nothing.
// `bun run benchmark --measure=8 --view=768,768,900,0,60`: measures one view for 8 seconds in place of the trip.
// The options go to the game, such as `--size=1920x1080`. No check and no merge needs the benchmark.
import { mkdirSync, mkdtempSync, rmSync } from "node:fs";
import { tmpdir } from "node:os";
import { dirname, join, resolve } from "node:path";
import { benchmarkResult, movieSteps } from "./lib/benchmark.ts";
import { importAssets } from "./lib/import-assets.ts";
import { outOfSight, programPath, toolEnvironment } from "./lib/tools.ts";

// This only stops a game that hangs. A video needs more time than the trip.
const mostSeconds = 1800;
const project = join(import.meta.dirname, "..", "src", "Game");
const words = process.argv.slice(2);
const movie = words.find((word) => word.startsWith("--movie="))?.slice("--movie=".length);
const options = words.filter((word) => !word.startsWith("--movie="));
if (movie !== undefined && Bun.which("ffmpeg") === null) {
  console.error("A video needs the program ffmpeg. Install it, and try again.");
  process.exit(1);
}

const env = toolEnvironment();
// The normal output is only for the JSON.
const build = Bun.spawnSync([programPath("dotnet"), "build", project, "-v", "quiet"], { env });
if (build.exitCode !== 0) {
  console.error(build.stdout.toString() + build.stderr.toString());
  process.exit(1);
}
importAssets();
const godot = outOfSight(programPath("godot"));

function run(words: string[]): string {
  const game = Bun.spawnSync([...godot, "--path", project, ...words], {
    env,
    timeout: mostSeconds * 1000,
  });
  const output = game.stdout.toString() + game.stderr.toString();
  if (game.exitCode !== 0) {
    console.error(output);
    process.exit(1);
  }
  return output;
}

if (words.some((word) => word.startsWith("--measure="))) {
  const lines = run(["--", ...options]).split("\n");
  console.log(lines.filter((line) => /^(MEASURE|MEMORY|CLEANING|START)/.test(line)).join("\n"));
} else if (movie === undefined) {
  const output = run(["--", "--benchmark=1", ...options]);
  const result = benchmarkResult(output);
  if (result === null) {
    console.error(output);
    process.exit(1);
  }
  console.log(JSON.stringify(result, null, 2));
} else {
  const file = resolve(movie);
  mkdirSync(dirname(file), { recursive: true });
  const folder = mkdtempSync(join(tmpdir(), "terra-movie-"));
  let isDone = false;
  try {
    const steps = movieSteps(file, join(folder, "trip.avi"), options);
    run(steps.godot);
    isDone =
      Bun.spawnSync(["ffmpeg", ...steps.ffmpeg], { stdout: "inherit", stderr: "inherit" }).exitCode === 0;
  } finally {
    rmSync(folder, { recursive: true, force: true });
  }
  if (!isDone) process.exit(1);
  console.log(`Saved ${file} (${(Bun.file(file).size / 1e6).toFixed(1)} MB).`);
}
