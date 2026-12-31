// Runs the real install script in temporary folders, with a small release from a server on this computer.
import { createHash, randomBytes } from "node:crypto";
import { mkdirSync, mkdtempSync, readFileSync, readdirSync, rmSync, writeFileSync } from "node:fs";
import { createServer, type Server } from "node:http";
import type { AddressInfo } from "node:net";
import { tmpdir } from "node:os";
import { join } from "node:path";
import { assetName, hostPlatform, launcherAsset } from "../../../../scripts/lib/build-plan.ts";
import { TerminalScreen } from "./terminal-screen.ts";

const root = join(import.meta.dirname, "..", "..", "..", "..");
export const windows = process.platform === "win32";

export type ReleaseOptions = {
  megabytes: number;
  /** The time of the download of the city. */
  milliseconds: number;
  /** A server that does not tell the size. */
  hideSize?: boolean;
  damaged?: boolean;
  /** The newest release has no files for this system. The one before has them. */
  incomplete?: boolean;
  /** A small file that is unpacked before the city, so a test can hold it while the city is unpacked. */
  smallFirst?: boolean;
};

export class FakeRelease {
  readonly work = mkdtempSync(join(tmpdir(), "terra-installer-"));
  readonly installed = join(this.work, "installed");
  readonly temporary = join(this.work, "temporary");
  sent = 0;
  /** The last part of the download waits as long as this is true. */
  isHeld: () => boolean = () => false;
  private server: Server | undefined;

  constructor(private readonly options: ReleaseOptions) {
    const game = join(this.work, "game");
    mkdirSync(game);
    mkdirSync(this.temporary);
    // Random bytes, so the zip does not become small.
    const pack = randomBytes(options.megabytes * 1_000_000);
    writeFileSync(join(game, "game.pck"), pack);
    writeFileSync(join(game, "icon.png"), "icon");
    if (options.smallFirst === true) writeFileSync(join(game, "a.txt"), "small");
    if (process.platform === "darwin") {
      const resources = join(game, "TerraImperiiGame.app", "Contents", "Resources");
      mkdirSync(resources, { recursive: true });
      writeFileSync(join(resources, "icon.icns"), "icon");
    }
    const zip = join(this.work, assetName(hostPlatform));
    const command = windows
      ? [`${process.env["SystemRoot"]}\\System32\\tar.exe`, "-a", "-cf", zip, "*"]
      : ["zip", "-qr", zip, "."];
    if (Bun.spawnSync(command, { cwd: game }).exitCode !== 0) throw new Error("The zip failed.");
    writeFileSync(join(this.work, launcherAsset(hostPlatform)), "launcher");
    const sums = [assetName(hostPlatform), launcherAsset(hostPlatform)].map(
      (name) =>
        `${createHash("sha256")
          .update(readFileSync(join(this.work, name)))
          .digest("hex")}  ${name}\n`,
    );
    writeFileSync(join(this.work, "SHA256SUMS"), `# version 0.0.1\n${sums.join("")}`);
    if (options.damaged === true) writeFileSync(join(this.work, launcherAsset(hostPlatform)), "changed");
  }

  async start(): Promise<void> {
    this.server = createServer((request, response) => {
      const path = (request.url ?? "").slice(1);
      if (this.options.incomplete === true && !path.startsWith("before/")) {
        response.end(path === "releases" ? this.list : `# version 0.0.2\n${"0".repeat(64)}  other.zip\n`);
        return;
      }
      const name = path.replace("before/", "");
      const bytes = readFileSync(join(this.work, name));
      if (this.options.hideSize !== true) response.setHeader("Content-Length", bytes.length);
      if (name !== assetName(hostPlatform)) {
        response.end(bytes);
        return;
      }
      const parts = Math.max(1, Math.round(this.options.milliseconds / 50));
      const size = Math.ceil(bytes.length / parts);
      const next = (at: number): void => {
        if (response.destroyed) return;
        if (at + size >= bytes.length && this.isHeld()) {
          setTimeout(() => next(at), 50);
          return;
        }
        response.write(bytes.subarray(at, at + size));
        this.sent = Math.min(bytes.length, at + size);
        if (at + size < bytes.length) setTimeout(() => next(at + size), 50);
        else response.end();
      };
      next(0);
    });
    await new Promise<void>((done) => this.server?.listen(0, "127.0.0.1", done));
  }

  private get address(): string {
    return `http://127.0.0.1:${(this.server?.address() as AddressInfo).port}`;
  }

  // As GitHub writes it: the newest release first.
  private get list(): string {
    const release = (folder: string, names: string[]): object => ({
      assets: names.map((name) => ({ name, browser_download_url: `${this.address}/${folder}/${name}` })),
    });
    return JSON.stringify([
      release("newest", ["SHA256SUMS", "other.zip"]),
      release("before", ["SHA256SUMS", launcherAsset(hostPlatform), assetName(hostPlatform)]),
      release("oldest", [assetName(hostPlatform)]),
    ]);
  }

  get env(): Record<string, string | undefined> {
    const { NO_COLOR: _color, TERRA_PLAIN: _plain, ...rest } = process.env;
    return {
      ...rest,
      TERRA_RELEASE_URL: this.address,
      TERRA_RELEASE_LIST: `${this.address}/releases`,
      TERRA_INSTALL_DIR: this.installed,
      TERRA_SHORTCUT_DIR: this.work,
      HOME: this.work,
      LOCALAPPDATA: this.work,
      TEMP: this.temporary,
      TMP: this.temporary,
      TMPDIR: this.temporary,
      LC_ALL: "C.UTF-8",
      TERM: "xterm-256color",
      COLORTERM: "truecolor",
    };
  }

  leftovers(): string[] {
    const own = readdirSync(this.temporary).filter((name) => /^(terra-|tmp)/.test(name));
    const versions = join(this.installed, "versions");
    return [...own, ...readdirSync(versions).filter((name) => name.endsWith(".tmp"))];
  }

  close(): void {
    this.server?.closeAllConnections();
    this.server?.close();
    rmSync(this.work, { recursive: true, force: true, maxRetries: 10, retryDelay: 200 });
  }
}

// A program that starts from another program can inherit "ignore Ctrl+C". A player in a terminal does not have this.
const hearCtrlC = [
  `Add-Type -Namespace Test -Name Keys -MemberDefinition '[DllImport("kernel32.dll")] public static extern bool SetConsoleCtrlHandler(IntPtr handler, bool add);'`,
  "[void][Test.Keys]::SetConsoleCtrlHandler([IntPtr]::Zero, $false)",
].join("; ");

/** The command as the player types it: the script comes through a pipe. */
export const installScript = join(root, "install", windows ? "install.ps1" : "install.sh");

export function installCommand(
  shell = windows ? "powershell.exe" : "sh",
  ctrlC = false,
  script = installScript,
): string[] {
  if (!windows) return ["sh", "-c", `cat '${script}' | ${shell}`];
  const install = `Get-Content -Raw '${script}' | iex`;
  const command = ctrlC ? `${hearCtrlC}; ${install}` : install;
  return [shell, "-NoProfile", "-ExecutionPolicy", "Bypass", "-Command", command];
}

export type Seen = { at: number; screen: TerminalScreen; sent: number; output: string };

export async function runInTerminal(
  release: FakeRelease,
  options: {
    columns?: number;
    rows?: number;
    env?: Record<string, string>;
    command?: string[];
    /** Looks at the screen after each piece of output, and never at half a picture. */
    look?: (seen: Seen, terminal: Bun.Terminal) => void;
  } = {},
): Promise<{ screen: TerminalScreen; output: string; code: number }> {
  const columns = options.columns ?? 80;
  const rows = options.rows ?? 24;
  const screen = new TerminalScreen(columns, rows);
  const decoder = new TextDecoder();
  const started = performance.now();
  let output = "";
  const child = Bun.spawn(options.command ?? installCommand(), {
    env: { ...release.env, ...options.env },
    terminal: {
      cols: columns,
      rows,
      data(terminal, bytes) {
        const text = decoder.decode(bytes, { stream: true });
        output += text;
        for (const piece of text.split(/(?<=\x1b\[\?2026l)/)) {
          screen.write(piece);
          if (!screen.isWhole) continue;
          options.look?.({ at: performance.now() - started, screen, sent: release.sent, output }, terminal);
        }
      },
    },
  });
  const code = await child.exited;
  // The last output can arrive a moment after the end of the program.
  await Bun.sleep(300);
  child.terminal?.close();
  return { screen, output, code };
}
