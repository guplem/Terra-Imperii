// `bun run check [fast]`: every check, at the same time where they do not touch the same files.
// `fast` leaves out the tests.
import { pythonWithNumpy } from "./lib/python.ts";
import { giveWay, programPath, toolEnvironment } from "./lib/tools.ts";

giveWay();

const fast = process.argv.includes("fast");
const env = toolEnvironment();
const dotnet = programPath("dotnet");
const coverage = ["/p:CollectCoverage=true", "/p:Threshold=85", "/p:ThresholdType=line"];

async function run(name: string, command: string[]): Promise<boolean> {
  const started = performance.now();
  const child = Bun.spawn(command, { env, stdout: "pipe", stderr: "pipe" });
  const output = (
    await Promise.all([new Response(child.stdout).text(), new Response(child.stderr).text()])
  ).join("");
  const ok = (await child.exited) === 0;
  console.log(`${ok ? "ok  " : "FAIL"} ${name} (${((performance.now() - started) / 1000).toFixed(1)} s)`);
  if (!ok) console.log(output);
  return ok;
}

// Only Windows can run these files. Its own check measures them.
const windowsOnly = process.platform === "win32" ? [] : ["StartShortcut.cs", "ShellLink.cs", "TaskBar.cs"];
// .NET writes the files in `obj` in each build, so nobody can test them. `%2c` is a comma for MSBuild.
const unmeasured = ["obj/**/*.cs", ...windowsOnly].map((name) => `**/${name}`).join("%2c");

const test = (area: string): string[] => [
  dotnet,
  "test",
  `test/unit/${area}`,
  "--no-build",
  ...coverage,
  `/p:ExcludeByFile=${unmeasured}`,
  `/p:Include=[Terra.${area}]*`,
];
const python = fast ? undefined : pythonWithNumpy();
const needsMusicTests = process.env["CI"] !== undefined && process.platform === "linux";
if (!fast && python === undefined) {
  // CI installs numpy on Linux. A silent skip there would hide a broken synthesizer.
  console.log(
    `${needsMusicTests ? "FAIL" : "skip"} music, map, people and building tests: no Python with numpy (docs/setup.md)`,
  );
  if (needsMusicTests) process.exit(1);
}
const first = await Promise.all([
  run("build", [dotnet, "build", "Terra.Game.sln", "-v", "quiet"]),
  run("types", ["bunx", "tsc"]),
  run("text format", ["bunx", "prettier", "--check", "--log-level", "warn", "."]),
  run("repository rules", ["bun", "scripts/check-repo.ts"]),
  run("commit titles", ["bun", "scripts/check-commits.ts"]),
  // The check gives way to the person, so on a full computer a good test can wait for minutes. This limit is only for a
  // test that hangs.
  run("script tests", ["bun", "test", "--timeout", "600000"]),
  ...(python === undefined
    ? []
    : [
        run("music tests", [python, "-B", "-m", "unittest", "discover", "-s", "test/unit/music"]),
        run("map tests", [python, "-B", "-m", "unittest", "discover", "-s", "test/unit/maps"]),
        run("people tests", [python, "-B", "-m", "unittest", "discover", "-s", "test/unit/people"]),
        run("building tests", [python, "-B", "-m", "unittest", "discover", "-s", "test/unit/buildings"]),
        run("animal tests", [python, "-B", "-m", "unittest", "discover", "-s", "test/unit/animals"]),
      ]),
]);
const second = first[0]
  ? await Promise.all([
      run("C# format", [dotnet, "format", "Terra.Game.sln", "--verify-no-changes", "--no-restore"]),
      ...(fast
        ? []
        : [
            run("rule tests", test("Sim")),
            run("new food tests", [dotnet, "test", "test/unit/Goods", "--no-build"]),
            run("play tests", test("Play")),
            run("update tests", test("Updates")),
            run("network tests", test("Net")),
            run("computer players", ["bun", "scripts/rivals.ts", "quick"]),
            run("game tests", [dotnet, "test", "test/unit/Game", "--no-build"]),
          ]),
    ])
  : [];
process.exit([...first, ...second].every(Boolean) ? 0 : 1);
