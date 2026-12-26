import { afterEach, expect, test } from "bun:test";
import { mkdirSync, mkdtempSync, rmSync, writeFileSync } from "node:fs";
import { tmpdir } from "node:os";
import { dirname, join } from "node:path";
import {
  downloadOf,
  fileMatches,
  godotFolder,
  outOfSight,
  outOfSightRunner,
  parseToolNames,
  toolFolder,
  toolNames,
} from "../../../scripts/lib/tools.ts";

const folders: string[] = [];
afterEach(() => folders.splice(0).forEach((folder) => rmSync(folder, { recursive: true, force: true })));

test("no names means every tool that the system has", () => {
  expect(parseToolNames([], "linux")).toEqual([...toolNames]);
  expect(parseToolNames([], "darwin")).toEqual(["dotnet", "godot", "templates"]);
});

test("the names pick the tools, in install order and once", () => {
  expect(parseToolNames(["godot", "dotnet", "godot"])).toEqual(["dotnet", "godot"]);
});

test("templates bring Godot with them, because they live inside its folder", () => {
  expect(parseToolNames(["templates"])).toEqual(["godot", "templates"]);
});

test("an unknown name is an error that lists the valid names", () => {
  expect(() => parseToolNames(["unity"])).toThrow(/unity.*dotnet, godot, templates, blender/);
});

test("the folder of a tool names its version, so a new version never reuses an old install", () => {
  expect(toolFolder("/tools", "blender")).toMatch(/blender-\d+\.\d+\.\d+$/);
});

test("a Mac gets its own tools, and a clear answer for the one that it has not", () => {
  expect(downloadOf("dotnet", "darwin").url).toContain("osx-arm64");
  expect(downloadOf("godot", "darwin").url).toContain("macos");
  expect(() => downloadOf("blender", "darwin")).toThrow(/Blender.*macOS/);
});

test("Godot keeps its data beside its app on a Mac, and beside its program on other systems", () => {
  expect(godotFolder(join("tools", "Godot.app", "Contents", "MacOS", "Godot"))).toBe("tools");
  expect(godotFolder(join("tools", "godot"))).toBe("tools");
});

test("a download is accepted only when its hash matches", async () => {
  const folder = mkdtempSync(join(tmpdir(), "terra-tools-"));
  folders.push(folder);
  const file = join(folder, "a.txt");
  writeFileSync(file, "abc");
  const sha256 = "ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad";
  expect(await fileMatches(file, { sha256 })).toBe(true);
  expect(await fileMatches(file, { sha256: sha256.replace("b", "c") })).toBe(false);
  expect(await fileMatches(file, {})).toBe(false);
});

function homeWithRunner(): string {
  const home = mkdtempSync(join(tmpdir(), "terra-tools-"));
  folders.push(home);
  mkdirSync(dirname(outOfSightRunner(home)));
  writeFileSync(outOfSightRunner(home), "");
  return home;
}

test("on Windows a program starts through the runner that hides its windows", () => {
  const home = homeWithRunner();
  expect(outOfSight("godot.exe", { platform: "win32", home, env: {} })).toEqual([
    outOfSightRunner(home),
    "godot.exe",
  ]);
});

test("on Linux a program starts alone", () => {
  expect(outOfSight("godot", { platform: "linux", home: "/none", env: {} })).toEqual(["godot"]);
});

test("TERRA_SHOW=1 starts a program alone, so that a person sees its windows", () => {
  const env = { TERRA_SHOW: "1" };
  expect(outOfSight("godot.exe", { platform: "win32", home: "/none", env })).toEqual(["godot.exe"]);
});

test("a missing runner stops the command, and never shows a window", () => {
  expect(() => outOfSight("godot.exe", { platform: "win32", home: "/none", env: {} })).toThrow(
    /OutOfSight\.exe.*bun run setup/,
  );
});
