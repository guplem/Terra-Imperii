// `bun run smoke-install`: the life of an installed game, from the files in `dist`. It installs a
// release, starts it, lets it update itself to a newer signed release, and starts the new version.
import { generateKeyPairSync } from "node:crypto";
import {
  copyFileSync,
  cpSync,
  existsSync,
  mkdirSync,
  mkdtempSync,
  readFileSync,
  realpathSync,
  rmSync,
  writeFileSync,
} from "node:fs";
import { tmpdir } from "node:os";
import { join } from "node:path";
import {
  assetName,
  gameProgram,
  hostPlatform,
  launcherAsset,
  launcherProgram,
  programFolder,
} from "./lib/build-plan.ts";
import { leaksOf } from "./lib/capture-log.ts";
import { licensesFile } from "./lib/licenses.ts";
import { checksumsText, signChecksums } from "./lib/release-files.ts";

const root = join(import.meta.dirname, "..");
const dist = join(root, "dist");
const work = mkdtempSync(join(tmpdir(), "terra-smoke-"));
const installed = join(work, "installed");
const windows = hostPlatform === "windows";
const { privateKey, publicKey } = generateKeyPairSync("ec", { namedCurve: "prime256v1" });

// Godot reads `override.cfg` beside the program, so one export can act as two versions.
function makeRelease(version: string): void {
  const folder = join(work, "releases", version);
  const game = join(work, `game-${version}`);
  mkdirSync(folder, { recursive: true });
  cpSync(join(dist, "game"), game, { recursive: true });
  writeFileSync(
    join(game, programFolder(hostPlatform), "override.cfg"),
    `[application]\nconfig/version="${version}"\n`,
  );
  const zip = join(folder, assetName(hostPlatform));
  const command = windows
    ? [`${process.env["SystemRoot"]}\\System32\\tar.exe`, "-a", "-cf", zip, "*"]
    : ["zip", "-qr", zip, "."];
  if (Bun.spawnSync(command, { cwd: game }).exitCode !== 0) throw new Error("The zip failed.");
  copyFileSync(join(dist, launcherAsset(hostPlatform)), join(folder, launcherAsset(hostPlatform)));
  const names = [assetName(hostPlatform), launcherAsset(hostPlatform)];
  const text = checksumsText(
    version,
    names.map((name) => ({ name, bytes: readFileSync(join(folder, name)) })),
  );
  writeFileSync(join(folder, "SHA256SUMS"), text);
  writeFileSync(join(folder, "SHA256SUMS.sig"), signChecksums(text, privateKey));
}

async function until(what: string, done: () => boolean): Promise<void> {
  const end = Date.now() + 60_000;
  while (!done()) {
    if (Date.now() > end) throw new Error(`This did not happen in one minute: ${what}`);
    await Bun.sleep(200);
  }
  console.log(`ok: ${what}`);
}

let latest = "0.0.1";
const server: Bun.Server<undefined> = Bun.serve({
  port: 0,
  fetch(request): Response {
    const path = new URL(request.url).pathname;
    if (path !== "/latest") return new Response(Bun.file(join(work, "releases", path)));
    const names = [assetName(hostPlatform), "SHA256SUMS", "SHA256SUMS.sig"];
    return Response.json({
      tag_name: `v${latest}`,
      assets: names.map((name) => ({ name, browser_download_url: `${server.url}${latest}/${name}` })),
    });
  },
});
const env = {
  ...process.env,
  TERRA_RELEASE_URL: `${server.url}0.0.1`,
  TERRA_INSTALL_DIR: installed,
  TERRA_SHORTCUT_DIR: work,
  TERRA_UPDATE_FEED: `${server.url}latest`,
  TERRA_UPDATE_TEST_KEY: publicKey.export({ format: "der", type: "spki" }).toString("base64"),
};
const version = (name: string, ...rest: string[]): string => join(installed, "versions", name, ...rest);

const mac = hostPlatform === "macos";
const shortcut = join(
  work,
  { windows: "Terra Imperii.lnk", linux: "terra-imperii.desktop", macos: "Terra Imperii.app" }[hostPlatform],
);
// The icon must not come from the folder of a version, because an update deletes that folder later.
// On macOS the shortcut is an app, and it has its own copy.
const macIcons = join(shortcut, "Contents", "Resources");
const lastingIcon = mac
  ? join(macIcons, "icon.icns")
  : join(installed, windows ? "TerraImperii.exe" : "TerraImperii.png");

// A pin that Windows made from the window of version 0.67 or older opens the program of one version.
const pin = join(work, "TaskBar", "Terra Imperii.lnk");
/** The program that the pin opens. With `change`, it opens this program from now on. */
function targetOfPin(change?: string): string {
  mkdirSync(join(work, "TaskBar"), { recursive: true });
  const quoted = (text: string): string => `'${text.replaceAll("'", "''")}'`;
  const script = [
    `$link = (New-Object -ComObject WScript.Shell).CreateShortcut(${quoted(pin)})`,
    ...(change === undefined ? [] : [`$link.TargetPath = ${quoted(change)}`, "$link.Save()"]),
    "[Console]::OutputEncoding = [Text.Encoding]::UTF8",
    "$link.TargetPath",
  ].join("; ");
  return Bun.spawnSync(["powershell.exe", "-NoProfile", "-Command", script]).stdout.toString().trim();
}

/** The path of the icon in the shortcut. With `change`, it puts this path there first. */
function iconOfShortcut(change?: string): string {
  if (mac) {
    const about = readFileSync(join(shortcut, "Contents", "Info.plist"), "utf8");
    return join(macIcons, `${/<key>CFBundleIconFile<\/key><string>(.*?)</.exec(about)?.[1] ?? ""}.icns`);
  }
  if (!windows) return /^Icon=(.*)$/m.exec(readFileSync(shortcut, "utf8"))?.[1] ?? "";
  const quoted = (text: string): string => `'${text.replaceAll("'", "''")}'`;
  const script = [
    `$link = (New-Object -ComObject WScript.Shell).CreateShortcut(${quoted(shortcut)})`,
    ...(change === undefined ? [] : [`$link.IconLocation = ${quoted(`${change},0`)}`, "$link.Save()"]),
    "[Console]::OutputEncoding = [Text.Encoding]::UTF8",
    "$link.IconLocation",
  ].join("; ");
  const answer = Bun.spawnSync(["powershell.exe", "-NoProfile", "-Command", script]);
  return answer.stdout.toString().trim().replace(/,0$/, "");
}

function checkShortcut(when: string): void {
  const icon = iconOfShortcut();
  if (icon.toLowerCase() !== lastingIcon.toLowerCase() || !existsSync(icon))
    throw new Error(`The shortcut ${when} has its icon from "${icon}", not from ${lastingIcon}.`);
  console.log(`ok: the shortcut ${when} has its icon`);
}

// One sentence of each part: the game, the maps, Godot, a library in Godot, .NET and a library in .NET.
function hasNotices(name: string): boolean {
  const file = version(name, licensesFile);
  const text = existsSync(file) ? readFileSync(file, "utf8") : "";
  return [
    "Required Notice: Copyright",
    "RESOLVE Ecoregions 2017",
    "Copyright (c) 2014-present Godot Engine contributors",
    "The FreeType Project",
    "Copyright (c) .NET Foundation and Contributors",
    "License notice for zlib",
    ...(windows ? ["MICROSOFT .NET LIBRARY"] : []),
    ...(hostPlatform === "macos" ? ["The Brenwill Workshop Ltd."] : []),
  ].every((notice) => text.includes(notice));
}

async function start(how = "check"): Promise<void> {
  const launcher = Bun.spawn(
    [join(installed, launcherProgram(hostPlatform)), "--headless", "--", `--quit-after-update-check=${how}`],
    { env, stdout: "pipe", stderr: "pipe" },
  );
  let output = "";
  // The log shows each line at once, so a game that hangs shows how far it came.
  const listen = async (stream: ReadableStream<Uint8Array>): Promise<void> => {
    const decoder = new TextDecoder();
    for await (const bytes of stream) {
      const text = decoder.decode(bytes, { stream: true });
      process.stdout.write(text);
      output += text;
    }
  };
  // The launcher ends at once, but the output ends only with the game.
  let limit: Timer | undefined;
  const tooLate = new Promise<never>((_, fail) => {
    limit = setTimeout(() => fail(new Error("The game did not close in one minute.")), 60_000);
  });
  await Promise.race([Promise.all([listen(launcher.stdout), listen(launcher.stderr)]), tooLate]);
  clearTimeout(limit);
  if ((await launcher.exited) !== 0) throw new Error("The launcher failed.");
  const leaks = leaksOf(output);
  if (leaks !== "") throw new Error(`The game leaves things in the memory: ${leaks}`);
}

try {
  makeRelease("0.0.1");
  makeRelease("0.0.2");
  makeRelease("1.0.0");
  const install = windows
    ? [
        "powershell.exe",
        "-NoProfile",
        "-ExecutionPolicy",
        "Bypass",
        "-File",
        join(root, "install", "install.ps1"),
      ]
    : ["sh", join(root, "install", "install.sh")];
  // Not spawnSync: the server of this script must answer the installer.
  if ((await Bun.spawn(install, { env, stdout: "inherit", stderr: "inherit" }).exited) !== 0) {
    throw new Error("The install failed.");
  }
  await until("the game is installed", () => existsSync(version("0.0.1")));
  if (!hasNotices("0.0.1")) throw new Error(`The installed game has no full ${licensesFile}.`);
  checkShortcut("of a new install");
  // The installer of version 0.57 and older made the shortcut like this.
  if (windows) {
    iconOfShortcut(version("0.0.1", gameProgram(hostPlatform)));
    targetOfPin(version("0.0.1", gameProgram(hostPlatform)));
  }
  latest = "0.0.2";
  await start();
  await until("the installed game starts and closes well", () => existsSync(version("0.0.1", ".healthy")));
  await until("the game installs the new version", () => existsSync(version("0.0.2")));
  if (!hasNotices("0.0.2")) throw new Error(`The updated game has no full ${licensesFile}.`);
  await start();
  await until("the next start opens the new version", () => existsSync(version("0.0.2", ".healthy")));
  // A major version never comes alone. After the click of the player, the game opens it by itself.
  latest = "1.0.0";
  await start();
  await Bun.sleep(3000);
  if (existsSync(version("1.0.0"))) throw new Error("A major version came without a click of the player.");
  await start("install");
  await until("the click installs the major version and opens it", () =>
    existsSync(version("1.0.0", ".healthy")),
  );
  checkShortcut("of an old install, after the next start,");
  if (windows) {
    // Windows writes a short path such as `RUNNER~1` in its long form.
    const launcher = realpathSync.native(join(installed, launcherProgram(hostPlatform)));
    const target = targetOfPin();
    if (target.toLowerCase() !== launcher.toLowerCase())
      throw new Error(`The pin opens "${target}", not ${launcher}.`);
    console.log("ok: an old pin in the task bar opens the launcher");
  }
  // The last game needs a moment to close its files.
  await Bun.sleep(3000);
} finally {
  await server.stop(true);
  rmSync(work, { recursive: true, force: true, maxRetries: 10, retryDelay: 500 });
}
