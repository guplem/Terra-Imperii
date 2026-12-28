// `bun run check [fast] [part]`: every check, or one part of them, at the same time where they do not touch the same files.
// `fast` leaves out the tests. `bun run check mine` runs only what your change can break. `scripts/lib/check-plan.ts` has
// the list.
import { existsSync } from "node:fs";
import { allChecks, buildsFor, chosen, mine, readChoice } from "./lib/check-plan.ts";
import { pythonWithNumpy } from "./lib/python.ts";
import { giveWay, programPath, toolEnvironment } from "./lib/tools.ts";

giveWay();

const words = process.argv.slice(2);
const isMine = words.length === 1 && words[0] === "mine";
const { fast, choice } = readChoice(isMine ? [] : words);
const env = toolEnvironment();
const dotnet = programPath("dotnet");

async function run(name: string, command: readonly string[]): Promise<boolean> {
  const started = performance.now();
  const child = Bun.spawn([...command], { env, stdout: "pipe", stderr: "pipe" });
  const output = (
    await Promise.all([new Response(child.stdout).text(), new Response(child.stderr).text()])
  ).join("");
  const ok = (await child.exited) === 0;
  console.log(`${ok ? "ok  " : "FAIL"} ${name} (${((performance.now() - started) / 1000).toFixed(1)} s)`);
  if (!ok) console.log(output);
  return ok;
}

async function build(commands: readonly (readonly string[])[]): Promise<boolean> {
  // One after the other, because two builds of the same project write the same files.
  for (const command of commands) if (!(await run("build", command))) return false;
  return true;
}

/** The files that differ from `main`, also those that nobody committed yet. */
function changedFiles(): string[] {
  const git = (...args: string[]): string => {
    const { stdout, stderr, exitCode } = Bun.spawnSync(["git", ...args]);
    if (exitCode !== 0) throw new Error(stderr.toString());
    return stdout.toString();
  };
  const start = git("merge-base", "origin/main", "HEAD").trim();
  // `--no-renames` gives both names of a file that moved.
  const changed = git("diff", "--name-only", "--no-renames", "-z", start);
  return [
    ...new Set(`${changed}${git("ls-files", "--others", "--exclude-standard", "-z")}`.split("\0")),
  ].filter(Boolean);
}

const usesPython = !fast && (choice === "all" || choice === "scripts");
const python = usesPython ? pythonWithNumpy() : undefined;
if (usesPython && python === undefined) {
  // CI installs numpy on Linux. A silent skip there would hide a broken synthesizer.
  const isNeeded = process.env["CI"] !== undefined && process.platform === "linux";
  console.log(
    `${isNeeded ? "FAIL" : "skip"} music, map, people and building tests: no Python with numpy (docs/setup.md)`,
  );
  if (isNeeded) process.exit(1);
}

const all = allChecks({ dotnet, python, platform: process.platform });
const { checks, builds } = isMine
  ? mine(all, changedFiles(), dotnet, existsSync)
  : { checks: chosen(all, choice, fast), builds: buildsFor(choice, dotnet) };
const building = build(builds);
// `waitsFor` names a check that stands before it in the list.
const running = new Map<string, Promise<boolean>>();
for (const check of checks) {
  const first = check.waitsFor === undefined ? undefined : running.get(check.waitsFor);
  const start = async (): Promise<boolean> => {
    if (check.afterBuild === true && !(await building)) return false;
    await first;
    return run(check.name, check.command);
  };
  running.set(check.name, start());
}
const results = await Promise.all([building, ...running.values()]);
process.exit(results.every(Boolean) ? 0 : 1);
