// `bun run setup [dotnet] [godot] [templates] [blender]`: installs the build tools, all of them when
// no name is given. It needs no administrator. It skips a tool that is already there.
import { existsSync, mkdirSync, readdirSync, readFileSync, renameSync, rmSync, writeFileSync } from "node:fs";
import { basename, dirname, join } from "node:path";
import { linkFolder } from "./lib/link-folder.ts";
import { buildOutOfSight } from "./lib/out-of-sight.ts";
import {
  downloadOf,
  fileMatches,
  godotFolder,
  parseToolNames,
  programPath,
  toolFolder,
  toolsHome,
} from "./lib/tools.ts";

function run(command: readonly string[]): void {
  const result = Bun.spawnSync([...command], { stdout: "inherit", stderr: "inherit" });
  if (result.exitCode !== 0) throw new Error(`${command[0]} failed with code ${result.exitCode}.`);
}

function extract(archive: string, folder: string): void {
  // The tar of Windows also opens zip files. The tar of Git Bash does not, so name the path.
  if (process.platform === "win32")
    run([`${process.env["SystemRoot"]}\\System32\\tar.exe`, "-xf", archive, "-C", folder]);
  else if (/\.(zip|tpz)$/.test(archive)) run(["unzip", "-q", archive, "-d", folder]);
  else run(["tar", "-xf", archive, "-C", folder]);
}

const home = toolsHome();
// First, because every command that opens Godot needs it.
if (process.platform === "win32") buildOutOfSight(home);
for (const name of parseToolNames(process.argv.slice(2))) {
  const program = programPath(name, home);
  if (existsSync(program)) {
    console.log(`${name}: already installed.`);
    continue;
  }
  const download = downloadOf(name);
  const folder = toolFolder(home, name);
  const work = `${folder}.${process.pid}.tmp`;
  rmSync(work, { recursive: true, force: true });
  mkdirSync(join(work, "files"), { recursive: true });
  try {
    const archive = join(work, basename(download.url));
    console.log(`${name}: downloading ${download.url}`);
    run(["curl", "-fsSL", "--retry", "3", "-o", archive, download.url]);
    if (!(await fileMatches(archive, download)))
      throw new Error(`${name}: the downloaded file has a wrong hash.`);
    extract(archive, join(work, "files"));
    rmSync(folder, { recursive: true, force: true });
    renameSync(join(work, "files"), folder);
  } finally {
    rmSync(work, { recursive: true, force: true });
  }
  if (!existsSync(program)) throw new Error(`${name}: ${program} is missing after the install.`);
  console.log(`${name}: installed in ${folder}`);
}

// `_sc_` makes Godot keep its data in its own folder, so the templates need no system folder.
const godot = godotFolder(programPath("godot", home));
if (existsSync(godot)) writeFileSync(join(godot, "_sc_"), "");
const templates = dirname(programPath("templates", home));
if (existsSync(templates)) {
  // The archive holds each platform that Godot knows. We export for three, and only a Mac exports for macOS.
  const needed =
    process.platform === "darwin"
      ? /^(version\.txt|icudt_godot\.dat|macos\.zip)$/
      : /^(version\.txt|icudt_godot\.dat|(windows|linux)_release[._]x86_64.*)$/;
  for (const file of readdirSync(templates)) {
    if (!needed.test(file)) rmSync(join(templates, file), { recursive: true });
  }
  const version = readFileSync(join(templates, "version.txt"), "utf8").trim();
  linkFolder(templates, join(godot, "editor_data", "export_templates", version));
}
