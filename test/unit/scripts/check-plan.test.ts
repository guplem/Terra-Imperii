import { expect, test } from "bun:test";
import { readdirSync, readFileSync } from "node:fs";
import { join } from "node:path";
import { allChecks, buildsFor, chosen, parts, readChoice } from "../../../scripts/lib/check-plan.ts";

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
