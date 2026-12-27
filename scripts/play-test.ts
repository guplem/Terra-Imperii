// `bun run play-test [name]`: a robot plays the game with real mouse and key events. Each file in `test/play` is one
// game. A file with the same name in `test/play/guests` is a second program that plays at the same time.
// It needs a screen, so it is not a part of `bun run check`.
import { existsSync, mkdtempSync, readdirSync, readFileSync, rmSync, writeFileSync } from "node:fs";
import { tmpdir } from "node:os";
import { basename, join } from "node:path";
import { importAssets } from "./lib/import-assets.ts";
import { endOf, playedWell, playTestOf, robotArguments } from "./lib/play-games.ts";
import { giveWay, outOfSight, programPath, toolEnvironment } from "./lib/tools.ts";

giveWay();

const root = join(import.meta.dirname, "..");
const folder = join(root, "test", "play");
const project = join(root, "src", "Game");
const wanted = process.argv[2];
const env = toolEnvironment();
const built = Bun.spawnSync([programPath("dotnet"), "build", project, "-v", "quiet"], {
  stdout: "inherit",
  env,
});
if (built.exitCode !== 0) process.exit(1);
importAssets();
const godot = outOfSight(programPath("godot"));
let failed = false;

// Only a game that hangs needs so long. A cloud machine with three games at once needed 7 minutes for the longest one.
const MOST_SECONDS = 900;

interface Played {
  ok: boolean;
  output: string;
}

async function start(script: string, options: string[], isShared: boolean): Promise<Played> {
  const from = performance.now();
  const game = Bun.spawn([...godot, ...robotArguments({ project, script, options, isShared })], {
    env,
    timeout: MOST_SECONDS * 1000,
    stdout: "pipe",
    stderr: "pipe",
  });
  const output = (
    await Promise.all([new Response(game.stdout).text(), new Response(game.stderr).text()])
  ).join("");
  const code = await game.exited;
  const end = endOf(game.signalCode, (performance.now() - from) / 1000, MOST_SECONDS);
  return { ok: playedWell(code, output), output: `${output}\n${end}` };
}

/** Plays one script. A script can need options of the game, and a line `restart` starts the game again. */
async function play(script: string, isShared: boolean): Promise<Played> {
  const { games, options } = playTestOf(readFileSync(script, "utf8"));
  if (games.length === 1) return start(script, options, isShared);

  // Only a game that starts again needs to keep a choice. It never touches the settings of the person.
  const temporary = mkdtempSync(join(tmpdir(), "terra-play-"));
  options.push(`--settings=${join(temporary, "settings.cfg")}`);
  let output = "";
  let ok = true;
  for (const [number, steps] of games.entries()) {
    const part = join(temporary, `${number}.txt`);
    writeFileSync(part, steps);
    const played = await start(part, options, isShared);
    output += played.output;
    ok = played.ok;
    if (!ok) break;
  }
  rmSync(temporary, { recursive: true });
  return { ok, output };
}

for (const file of readdirSync(folder).filter((name) => name.endsWith(".txt"))) {
  const name = basename(file, ".txt");
  if (wanted !== undefined && wanted !== name) continue;
  const guest = join(folder, "guests", file);
  const scripts = [join(folder, file), ...(existsSync(guest) ? [guest] : [])];
  const from = performance.now();
  const games = await Promise.all(scripts.map((script) => play(script, scripts.length > 1)));
  const ok = games.every((game) => game.ok);
  console.log(`${ok ? "ok  " : "FAIL"} ${name} in ${Math.round((performance.now() - from) / 1000)} s`);
  if (!ok) console.log(games.map((game) => game.output).join("\n--- the guest ---\n"));
  failed ||= !ok;
}
process.exit(failed ? 1 : 0);
