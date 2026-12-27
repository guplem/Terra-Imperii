// The programs that build the game, with fixed versions. `scripts/setup.ts` installs them, and
// `scripts/run-tool.ts` runs them. All copies of the repository share one tools folder.
import { createHash } from "node:crypto";
import { createReadStream, existsSync } from "node:fs";
import { constants, homedir, setPriority } from "node:os";
import { dirname, join } from "node:path";
import tools from "../tools.json" with { type: "json" };

export const toolNames = ["dotnet", "godot", "templates", "blender"] as const;
export type ToolName = (typeof toolNames)[number];

export interface Hashes {
  readonly sha256?: string;
  readonly sha512?: string;
}
export interface Download extends Hashes {
  readonly url: string;
  readonly program: string;
}

export function toolsHome(): string {
  return process.env["TERRA_TOOLS"] ?? join(homedir(), ".terra-imperii", "tools");
}

/** No names mean every tool that this system has. */
export function parseToolNames(
  names: readonly string[],
  platform: NodeJS.Platform = process.platform,
): ToolName[] {
  const all = toolNames.filter((name) => name !== "blender" || platform !== "darwin");
  const wanted = new Set<string>(names.length === 0 ? all : names);
  for (const name of wanted) {
    if (!(toolNames as readonly string[]).includes(name)) {
      throw new Error(`Unknown tool "${name}". Choose from: ${toolNames.join(", ")}.`);
    }
  }
  if (wanted.has("templates")) wanted.add("godot");
  return toolNames.filter((name) => wanted.has(name));
}

export function downloadOf(name: ToolName, platform: NodeJS.Platform = process.platform): Download {
  if (platform === "win32") return tools[name].windows;
  if (platform === "linux") return tools[name].linux;
  if (platform === "darwin") {
    // The models come finished in the repository, so nobody needs Blender to build the game on a Mac.
    if (name === "blender") throw new Error("The setup has no Blender for macOS.");
    return tools[name].macos;
  }
  throw new Error(`The build tools run on Windows, Linux and macOS, not on ${platform}.`);
}

/** The folder where Godot keeps its own data. On macOS it is beside the app, because nothing may change inside an app. */
export function godotFolder(program: string): string {
  const folder = dirname(program);
  return folder.endsWith(join(".app", "Contents", "MacOS")) ? join(folder, "..", "..", "..") : folder;
}

export function toolFolder(home: string, name: ToolName): string {
  return join(home, `${name}-${tools[name].version}`);
}

export function programPath(name: ToolName, home = toolsHome()): string {
  return join(toolFolder(home, name), downloadOf(name).program);
}

export function outOfSightRunner(home = toolsHome()): string {
  return join(home, "out-of-sight", "OutOfSight.exe");
}

// The start of a command that opens no window in front of the person. Windows needs a runner for that
// (scripts/out-of-sight). A Linux machine of an agent has no person at its screen.
// A Mac has no such runner, so there each command shows its window.
export function outOfSight(
  program: string,
  { platform = process.platform, home = toolsHome(), env = process.env } = {},
): string[] {
  if (platform !== "win32" || env["TERRA_SHOW"] === "1") return [program];
  const runner = outOfSightRunner(home);
  if (!existsSync(runner)) throw new Error(`${runner} is missing. Run: bun run setup`);
  return [runner, program];
}

export async function fileMatches(file: string, expected: Hashes): Promise<boolean> {
  const [algorithm, wanted] =
    expected.sha512 === undefined ? ["sha256", expected.sha256] : ["sha512", expected.sha512];
  if (wanted === undefined) return false;
  const hash = createHash(algorithm);
  for await (const chunk of createReadStream(file)) hash.update(chunk as Buffer);
  return hash.digest("hex") === wanted;
}

// The person uses this computer while an agent works. This program, and each program that it starts, gives way to them.
export function giveWay(): void {
  setPriority(constants.priority.PRIORITY_BELOW_NORMAL);
}

// Godot starts `dotnet` by itself, so it must find our copy first.
export function toolEnvironment(home = toolsHome()): Record<string, string | undefined> {
  const dotnet = toolFolder(home, "dotnet");
  const separator = process.platform === "win32" ? ";" : ":";
  // On Windows the variable can be named `Path`.
  const pathName = Object.keys(process.env).find((key) => key.toUpperCase() === "PATH") ?? "PATH";
  return {
    ...process.env,
    [pathName]: `${dotnet}${separator}${process.env[pathName] ?? ""}`,
    DOTNET_ROOT: dotnet,
    DOTNET_CLI_TELEMETRY_OPTOUT: "1",
    DOTNET_NOLOGO: "1",
    // .NET leaves helper processes open to compile faster the next time. Godot waits for them forever.
    MSBUILDDISABLENODEREUSE: "1",
    DOTNET_CLI_USE_MSBUILD_SERVER: "0",
    UseSharedCompilation: "false",
  };
}
