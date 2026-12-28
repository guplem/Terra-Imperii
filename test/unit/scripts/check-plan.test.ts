import { expect, test } from "bun:test";
import { readdirSync, readFileSync } from "node:fs";
import { join } from "node:path";
import { allChecks, buildsFor, chosen, mine, parts, readChoice } from "../../../scripts/lib/check-plan.ts";

const root = join(import.meta.dirname, "..", "..", "..");
const checks = allChecks({ dotnet: "dotnet", python: "python", platform: "linux" });
const names = (choice: Parameters<typeof chosen>[1], fast = false): string[] =>
  chosen(checks, choice, fast).map((check) => check.name);

test("the parts together have each check once", () => {
  expect(parts.flatMap((part) => names(part)).sort()).toEqual(checks.map((check) => check.name).sort());
  expect(names("all")).toEqual(checks.map((check) => check.name));
});

test("GitHub runs each part on Linux, and the tests that touch the system on Windows too", () => {
  const workflow = readFileSync(join(root, ".github", "workflows", "checks.yml"), "utf8");
  const jobs = [...workflow.matchAll(/\{ part: (\w+), os: (\w+)-latest \}/g)].map(([, part, os]) => [
    part,
    os,
  ]);
  expect(jobs).toEqual([...parts.map((part) => [part, "ubuntu"]), ["windows", "windows"]]);
  expect(names("windows")).toEqual(["play tests", "update tests", "network tests", "script tests"]);
});

test("each folder with tests in C# or Python has a check", () => {
  const commands = checks.map((check) => check.command.join(" ")).join("\n");
  // `bun test` finds its own files.
  const folders = readdirSync(join(root, "test", "unit")).filter((name) =>
    readdirSync(join(root, "test", "unit", name)).some((file) => /\.(cs|py)$/.test(file)),
  );
  expect(folders.length).toBeGreaterThan(8);
  for (const folder of folders) expect(commands).toMatch(new RegExp(`test/unit/${folder}( |$)`, "m"));
});

test("a part builds each project that it tests", () => {
  for (const choice of [...parts, "windows"] as const) {
    const built = buildsFor(choice, "dotnet").map((command) => command[2]);
    for (const check of chosen(checks, choice, false)) {
      const project = check.command[1] === "test" && check.afterBuild === true ? check.command[2] : undefined;
      if (project !== undefined && !built.includes("Terra.Game.sln")) expect(built).toContain(project);
    }
  }
});

test("a fast check leaves out the slow tests, and a wrong word is an error", () => {
  expect(names("all", true)).not.toContain("rule tests");
  expect(names("all", true)).toContain("script tests");
  expect(readChoice(["fast", "style"])).toEqual({ fast: true, choice: "style" });
  expect(readChoice([])).toEqual({ fast: false, choice: "all" });
  expect(() => readChoice(["rulez"])).toThrow(/Usage/);
});

test("the check of my change runs only what the files can break, and measures no coverage", () => {
  const plan = (...files: string[]): string[] =>
    mine(checks, files, "dotnet").checks.map((check) => check.name);
  const always = ["repository rules", "commit titles"];
  expect(plan("docs/look.md")).toEqual(["text format", ...always]);
  expect(plan("src/Sim/Homes/Hut.cs")).toEqual([...always, "C# format", "rule tests", "play tests"]);
  expect(plan("src/Play/Texts.cs")).toEqual([...always, "C# format", "play tests"]);
  expect(plan("src/Game/People/Walk.cs")).toEqual([...always, "C# format", "game tests"]);
  expect(plan("src/Sim/Cities/Mayor.cs")).toContain("computer players");
  expect(plan("test/unit/Net/WarTests.cs")).toEqual([...always, "C# format", "network tests"]);
  expect(plan("scripts/next-issue.ts")).toEqual(["types", "text format", ...always, "script tests"]);
  expect(plan("art/music/songs.py")).toEqual([...always, "script tests", "music tests"]);
  // The script tests look at the built models.
  expect(plan("src/Game/Buildings/Models/hut.glb")).toContain("script tests");
  const commands = mine(checks, ["src/Sim/Homes/Hut.cs"], "dotnet").checks.map((check) =>
    check.command.join(" "),
  );
  expect(commands.join(" ")).not.toContain("Coverage");
  // The long tests wait for GitHub.
  expect(commands).toContain("dotnet test test/unit/Sim --no-build --filter Time!=Long");
  expect(commands).toContain(
    "dotnet format Terra.Game.sln --verify-no-changes --no-restore --include src/Sim/Homes/Hut.cs",
  );
});

test("the check of my change builds only what it needs", () => {
  const builds = (...files: string[]): (string | undefined)[] =>
    mine(checks, files, "dotnet").builds.map((command) => command[2]);
  expect(builds("docs/look.md")).toEqual([]);
  // The whole solution also proves that no other project breaks.
  expect(builds("src/Sim/Homes/Hut.cs")).toEqual(["Terra.Game.sln"]);
});

test("a file that can break everything runs every check", () => {
  for (const file of ["Directory.Build.props", "package.json", "scripts/lib/check-plan.ts"])
    expect(mine(checks, [file], "dotnet").checks).toEqual([...checks]);
});

test("a long test runs one time, on Linux, and never on Windows", () => {
  const long = checks.filter((check) => check.command.includes("Time=Long")).map((check) => check.name);
  expect(long).toEqual(["long rule tests", "long play tests"]);
  expect(names("long")).toEqual(["long rule tests"]);
  expect(names("windows").join(" ")).not.toContain("long");
  for (const name of ["rule tests", "play tests"]) {
    expect(checks.find((check) => check.name === name)?.command).toContain("Time!=Long");
    // Both use the same program, so the list has the short ones first, and the long ones wait.
    const after = checks.findIndex((check) => check.waitsFor === name);
    expect(checks[after]?.name).toBe(`long ${name}`);
    expect(names("all").indexOf(name)).toBeLessThan(after);
  }
});
