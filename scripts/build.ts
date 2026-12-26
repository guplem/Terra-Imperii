// `bun run build [--version X.Y.Z] [--only game|launcher]`: exports the game for this system and puts three files in `dist`:
// the zip of the game, the launcher, and the license notices of both. An export for the other system runs on that system.
import {
  mkdirSync,
  readdirSync,
  readFileSync,
  renameSync,
  rmSync,
  writeFileSync,
  copyFileSync,
  existsSync,
} from "node:fs";
import { join } from "node:path";
import { parseArgs } from "node:util";
import {
  assetName,
  codeFolder,
  gameProgram,
  hostPlatform,
  launcherAsset,
  launcherProgram,
  licensesAsset,
  programFolder,
  withVersion,
} from "./lib/build-plan.ts";
import { importAssets } from "./lib/import-assets.ts";
import { licensesFile, licensesText, noticesOf } from "./lib/licenses.ts";
import { faceProblems } from "./lib/program-face.ts";
import { giveWay, programPath, toolEnvironment } from "./lib/tools.ts";

giveWay();

const { values } = parseArgs({
  options: { version: { type: "string", default: "0.0.0" }, only: { type: "string" } },
});
const root = join(import.meta.dirname, "..");
const dist = join(root, "dist");
const game = join(dist, "game");

const env = toolEnvironment();
if (hostPlatform === "windows") {
  // The native compiler finds Visual Studio with vswhere, which is not in PATH.
  const name = Object.keys(env).find((key) => key.toUpperCase() === "PATH")!;
  env[name] = `${env[name]};${process.env["ProgramFiles(x86)"]}\\Microsoft Visual Studio\\Installer`;
}

// Without this check, a changed setting of Godot could bring back the icon and the name of the engine.
function checkFace(program: string, unused: readonly number[] = []): void {
  if (hostPlatform !== "windows") return;
  const icon = readFileSync(join(root, "src", "Game", "icon.ico"));
  const problems = faceProblems(readFileSync(program), icon, unused);
  if (problems.length > 0) throw new Error(`${program} looks wrong in Windows. ${problems.join(" ")}`);
}

function run(command: readonly string[], cwd = root): void {
  const result = Bun.spawnSync([...command], { cwd, stdout: "inherit", stderr: "inherit", env });
  if (result.exitCode !== 0) throw new Error(`${command.join(" ")} failed with code ${result.exitCode}.`);
}

function exportGame(): void {
  const godot = programPath("godot");
  const project = join(root, "src", "Game");
  const settings = join(project, "project.godot");
  const original = readFileSync(settings, "utf8");
  writeFileSync(settings, withVersion(original, values.version));
  try {
    importAssets();
    run([
      godot,
      "--headless",
      "--path",
      project,
      "--export-release",
      hostPlatform,
      join(game, gameProgram(hostPlatform)),
    ]);
  } finally {
    writeFileSync(settings, original);
  }
  // Godot can end with code 0 after a failed C# build. The files show the truth.
  const code = join(game, codeFolder(hostPlatform));
  for (const file of [join(game, gameProgram(hostPlatform)), join(code, "Terra.Game.dll")]) {
    if (!existsSync(file)) throw new Error(`Godot did not export ${file}.`);
  }
  // Godot takes only the sizes that it knows. Windows makes this one from the next size.
  checkFace(join(game, gameProgram(hostPlatform)), [24]);
  // A Linux program holds no icon, so the installer needs it as a file.
  copyFileSync(join(root, "install", "icon.png"), join(game, "icon.png"));
  if (hostPlatform === "macos") keepAppleSilicon();
  writeFileSync(join(game, licensesFile), licensesText(noticesOf(root, join(code, "Terra.Game.deps.json"))));
}

// Godot has only one template for macOS, for both processors of a Mac. Without the parts for Intel the download is much
// smaller. This breaks the signature, and a Mac starts no program without one, so sign it again. "-" needs no certificate.
function keepAppleSilicon(): void {
  const app = join(game, gameProgram("macos"));
  const folder = join(game, programFolder("macos"));
  for (const name of readdirSync(folder)) {
    const program = join(folder, name);
    run(["lipo", program, "-thin", "arm64", "-output", `${program}.arm64`]);
    renameSync(`${program}.arm64`, program);
  }
  rmSync(join(app, "Contents", "Resources", "data_Terra.Game_macos_x86_64"), { recursive: true });
  run(["codesign", "--force", "--sign", "-", app]);
}

function zipGame(): void {
  const target = join(dist, assetName(hostPlatform));
  if (hostPlatform === "windows")
    run([`${process.env["SystemRoot"]}\\System32\\tar.exe`, "-a", "-cf", target, "*"], game);
  else run(["zip", "-qr", target, "."], game);
}

function publishLauncher(): void {
  const out = join(dist, "launcher");
  const runtime = { windows: "win-x64", linux: "linux-x64", macos: "osx-arm64" }[hostPlatform];
  run([programPath("dotnet"), "publish", "src/Launcher", "-c", "Release", "-r", runtime, "-o", out]);
  checkFace(join(out, launcherProgram(hostPlatform)));
  copyFileSync(join(out, launcherProgram(hostPlatform)), join(dist, launcherAsset(hostPlatform)));
}

mkdirSync(dist, { recursive: true });
if (values.only !== "launcher") {
  rmSync(game, { recursive: true, force: true });
  mkdirSync(game);
  exportGame();
  rmSync(join(dist, assetName(hostPlatform)), { force: true });
  zipGame();
  copyFileSync(join(game, licensesFile), join(dist, licensesAsset(hostPlatform)));
}
if (values.only !== "game") publishLauncher();
console.log(`Built ${values.version} for ${hostPlatform} in ${dist}.`);
