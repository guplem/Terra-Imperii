// `bun run check [fast] [part]`: every check, or one part of them, at the same time where they do not touch the same files.
// `fast` leaves out the tests. `scripts/lib/check-plan.ts` has the list.
import { allChecks, buildsFor, chosen, readChoice, type Check } from "./lib/check-plan.ts";
import { pythonWithNumpy } from "./lib/python.ts";
import { giveWay, programPath, toolEnvironment } from "./lib/tools.ts";

giveWay();

const { fast, choice } = readChoice(process.argv.slice(2));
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

async function build(): Promise<boolean> {
  // One after the other, because two builds of the same project write the same files.
  for (const command of buildsFor(choice, dotnet)) if (!(await run("build", command))) return false;
  return true;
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

const checks = chosen(allChecks({ dotnet, python, platform: process.platform }), choice, fast);
const start = (list: readonly Check[]): Promise<boolean>[] =>
  list.map((check) => run(check.name, check.command));
const [built, ...first] = await Promise.all([
  build(),
  ...start(checks.filter((check) => check.afterBuild !== true)),
]);
const second = built ? await Promise.all(start(checks.filter((check) => check.afterBuild === true))) : [];
process.exit([built, ...first, ...second].every(Boolean) ? 0 : 1);
