// `bun run capture [file.png] [options]`: saves a picture of the game and checks the cost of the scene.
// The options go to the game, such as `--seed=2` or `--view=400,300,95,75,22` (x, z, zoom, turn, tilt).
// `--f3=1` opens the text of F3, `--f3=2` also draws its shapes in the world, and `--select=17` selects the thing with this number.
// A cloud machine has no graphics card: run it as `xvfb-run bun run capture`.
import { mkdirSync } from "node:fs";
import { dirname, join, resolve } from "node:path";
import { hasError, leaksOf, secondsText } from "./lib/capture-log.ts";
import { gameOptions } from "./lib/game-options.ts";
import { importAssets } from "./lib/import-assets.ts";
import { giveWay, outOfSight, programPath, toolEnvironment } from "./lib/tools.ts";

giveWay();

// This stops a game that hangs. With no graphics card, a first start needs one or two minutes, because it prepares the shaders.
const mostSeconds = 240;
const limits = { triangles: 1_500_000, drawCalls: 1500 };
const project = join(import.meta.dirname, "..", "src", "Game");
const words = process.argv.slice(2);
const options = gameOptions(words.filter((word) => word.startsWith("--")));
const names = words.filter((word) => !word.startsWith("--"));
const file = resolve(names[0] ?? join(import.meta.dirname, "..", "captures", "game.png"));
mkdirSync(dirname(file), { recursive: true });

const seconds: Record<string, number> = {};
let last = performance.now();
function lap(): number {
  const before = last;
  last = performance.now();
  return (last - before) / 1000;
}
const env = toolEnvironment();
const build = Bun.spawnSync([programPath("dotnet"), "build", project, "-v", "quiet"], {
  stdout: "inherit",
  env,
});
if (build.exitCode !== 0) process.exit(1);
seconds["build"] = lap();
const godot = outOfSight(programPath("godot"));
importAssets();
seconds["import"] = lap();
const game = Bun.spawnSync(
  [...godot, "--audio-driver", "Dummy", "--path", project, "--", `--capture=${file}`, ...options],
  {
    env,
    timeout: mostSeconds * 1000,
  },
);
const output = game.stdout.toString() + game.stderr.toString();
console.log(secondsText(seconds, output, lap()));
if (game.exitedDueToTimeout) console.error(`The game did not close in ${mostSeconds} seconds.`);
const cost = /CAPTURE triangles=(\d+) drawCalls=(\d+)/.exec(output);
if (game.exitCode !== 0 || cost === null || hasError(output) || leaksOf(output) !== "") {
  console.error(output);
  process.exit(1);
}
const [triangles, drawCalls] = [Number(cost[1]), Number(cost[2])];
console.log(`${file}: ${triangles} triangles, ${drawCalls} draw calls.`);
if (triangles > limits.triangles || drawCalls > limits.drawCalls) {
  console.error(`The scene is too heavy. The limits are ${JSON.stringify(limits)}.`);
  process.exit(1);
}
