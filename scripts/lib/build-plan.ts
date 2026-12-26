// Names and texts of a build. Installed games look for these asset names: never change them.
import { join } from "node:path";

export type Platform = "windows" | "linux" | "macos";

export function platformOf(system: NodeJS.Platform): Platform {
  if (system === "win32") return "windows";
  return system === "darwin" ? "macos" : "linux";
}

export const hostPlatform = platformOf(process.platform);

/** A Mac with Apple Silicon has another processor than the computers of the other systems. */
function processor(platform: Platform): "x64" | "arm64" {
  return platform === "macos" ? "arm64" : "x64";
}

export function assetName(platform: Platform): string {
  return `terra-imperii-${platform}-${processor(platform)}.zip`;
}

export function launcherAsset(platform: Platform): string {
  return `terra-imperii-launcher-${platform}-${processor(platform)}${platform === "windows" ? ".exe" : ""}`;
}

/** The launcher is a file of its own in a release, so its notices must be there too, and not only in the zip. */
export function licensesAsset(platform: Platform): string {
  return `terra-imperii-licenses-${platform}-${processor(platform)}.txt`;
}

/** What Godot exports. On macOS it is an app, which is a folder. */
export function gameProgram(platform: Platform): string {
  if (platform === "macos") return "TerraImperiiGame.app";
  return platform === "windows" ? "TerraImperiiGame.exe" : "TerraImperiiGame.x86_64";
}

/** The folder of the program itself. Godot reads `override.cfg` there. */
export function programFolder(platform: Platform): string {
  return platform === "macos" ? join(gameProgram(platform), "Contents", "MacOS") : ".";
}

/** The folder of the C# code in an exported game. */
export function codeFolder(platform: Platform): string {
  if (platform === "macos") {
    return join(gameProgram(platform), "Contents", "Resources", "data_Terra.Game_macos_arm64");
  }
  return `data_Terra.Game_${platform === "linux" ? "linuxbsd" : platform}_x86_64`;
}

export function launcherProgram(platform: Platform): string {
  return platform === "windows" ? "TerraImperii.exe" : "TerraImperii";
}

export function withVersion(settings: string, version: string): string {
  const line = /^config\/version=".*"$/m;
  if (!line.test(settings)) throw new Error("project.godot has no config/version line.");
  return settings.replace(line, `config/version="${version}"`);
}
