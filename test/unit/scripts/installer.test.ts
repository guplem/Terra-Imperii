import { afterEach, describe, expect, test } from "bun:test";
import { closeSync, existsSync, mkdirSync, openSync, readdirSync, writeFileSync } from "node:fs";
import { join } from "node:path";
import { frameAt, readFrieze } from "../../../scripts/lib/installer-frame.ts";
import { drawnFrames } from "./installer/drawn-frames.ts";
import {
  FakeRelease,
  installCommand,
  type ReleaseOptions,
  runInTerminal,
  windows,
} from "./installer/run-installer.ts";

const root = join(import.meta.dirname, "..", "..", "..");
// On a full computer, a hidden terminal can need many seconds.
const limit = 120_000;
const shells = windows ? ["powershell.exe", "pwsh.exe"].filter((name) => Bun.which(name) !== null) : ["sh"];
const block = /[\u2580\u2584]/;

let release: FakeRelease | undefined;
async function released(options: Partial<ReleaseOptions> = {}): Promise<FakeRelease> {
  release = new FakeRelease({ megabytes: 6, milliseconds: 4000, ...options });
  await release.start();
  return release;
}
afterEach(() => {
  release?.close();
  release = undefined;
});
const game = (of: FakeRelease): string => join(of.installed, "versions", "0.0.1", "game.pck");

for (const shell of shells) {
  const command = installCommand(shell);

  describe(`the installer in ${shell}`, () => {
    test(
      "draws a moving picture with the true progress",
      async () => {
        const from = await released();
        const pictures = new Set<string>();
        const steps = new Set<string>();
        const tooMuch: string[] = [];
        const wrongBar: string[] = [];
        let numbers = 0;
        // A slow computer draws few pictures, so the download waits for them and not for a time.
        from.isHeld = () => pictures.size <= 8 || numbers <= 5;
        const { screen, code } = await runInTerminal(from, {
          command,
          look: ({ screen: now, sent }) => {
            const text = now.text();
            if (block.test(text)) pictures.add(JSON.stringify(now.cells.slice(0, 10)));
            const step = /^(Downloading the game|Checking|Unpacking|Terra Imperii .* ready)/m.exec(text)?.[1];
            if (step !== undefined) steps.add(step);
            const megabytes = /Downloading the game +(\d+) of 6 MB/.exec(text)?.[1];
            if (megabytes !== undefined) numbers++;
            // The download is the first 84 parts of 100 in the bar.
            const percent = /(\d+)%/.exec(text)?.[1];
            if (megabytes !== undefined && Math.abs(Number(percent) - Number(megabytes) * 14) > 9)
              wrongBar.push(`${percent}% at ${megabytes} MB`);
            if (megabytes !== undefined && Number(megabytes) > sent / 1e6 + 0.5) tooMuch.push(megabytes);
          },
        });
        expect(code).toBe(0);
        expect(pictures.size).toBeGreaterThan(8);
        expect([...steps][0]).toBe("Downloading the game");
        expect(numbers).toBeGreaterThan(5);
        expect(tooMuch).toEqual([]);
        expect(wrongBar).toEqual([]);
        expect(screen.text()).toContain("100%");
        expect(screen.text()).toContain("Terra Imperii 0.0.1 is ready.");
        expect(screen.cursorShown).toBe(true);
        expect(screen.ink + screen.paper).toBe("");
        expect(existsSync(game(from))).toBe(true);
        expect(from.leftovers()).toEqual([]);
      },
      limit,
    );

    test(
      "draws each beat, one after the other, also when one picture is slow",
      async () => {
        const from = await released({ milliseconds: 6000 });
        const drawn = await drawnFrames(from, shell, 120, 6, 25);
        const frieze = readFrieze(await Bun.file(join(root, "art", "installer", "frieze.txt")).text());
        const rgb = (letter: string): string =>
          `2;${[0, 2, 4].map((at) => parseInt((frieze.colors.get(letter) ?? "").slice(at, at + 2), 16)).join(";")}`;
        const model = (beat: number): string[] =>
          frameAt(frieze, beat, 119).map((row) => [...row].map(rgb).join(" "));
        // The last pictures show how the temple comes in.
        const same = drawn.findIndex(({ pixels }, beat) => pixels.join() !== model(beat).join());
        expect(same).toBeGreaterThan(20);
        const moving = drawn.slice(0, same);
        // A picture never comes sooner than its beat, not even after a slow one.
        const time = (moving.at(-1)?.at ?? 0) - (moving[0]?.at ?? 0);
        expect(time).toBeGreaterThan((same - 1) * 190 + 300);
        if (windows) {
          const beats = moving.map(({ at }) => Math.floor(at / 200));
          expect(new Set(beats).size).toBe(beats.length);
        }
      },
      limit,
    );

    test(
      "invents no number when the server does not tell the size",
      async () => {
        const from = await released({ hideSize: true });
        const texts: string[] = [];
        const downloading = (): string[] => texts.filter((text) => text.includes("Downloading the game"));
        from.isHeld = () => downloading().length <= 5;
        const { code } = await runInTerminal(from, {
          command,
          look: ({ screen }) => texts.push(screen.text()),
        });
        const downloads = downloading();
        expect(code).toBe(0);
        expect(downloads.length).toBeGreaterThan(5);
        expect(downloads.filter((text) => /[1-9]\d*%| of \d/.test(text))).toEqual([]);
      },
      limit,
    );

    test(
      "gives the terminal back after Ctrl+C, and leaves no file",
      async () => {
        const from = await released({ milliseconds: 90_000 });
        let stopped = false;
        const started = performance.now();
        const { screen, code } = await runInTerminal(from, {
          command: installCommand(shell, true),
          look: ({ screen: now }, terminal) => {
            if (stopped || !/Downloading the game +\d/.test(now.text())) return;
            stopped = true;
            terminal.write("\x03");
          },
        });
        expect(stopped).toBe(true);
        expect(performance.now() - started).toBeLessThan(40_000);
        expect(code).not.toBe(0);
        expect(screen.cursorShown).toBe(true);
        expect(screen.ink + screen.paper).toBe("");
        expect(from.leftovers()).toEqual([]);
        expect(existsSync(game(from))).toBe(false);
      },
      limit,
    );

    test(
      "refuses a damaged file, and says it below the picture",
      async () => {
        const from = await released({ milliseconds: 300, damaged: true });
        const { screen, code } = await runInTerminal(from, { command });
        const lines = screen.lines();
        const fault = lines.findIndex((line) => line.includes("is damaged. Try again."));
        expect(code).not.toBe(0);
        expect(lines.findLastIndex((line) => block.test(line))).toBeGreaterThanOrEqual(0);
        expect(fault).toBeGreaterThan(lines.findLastIndex((line) => block.test(line)));
        expect(screen.cursorShown).toBe(true);
        expect(readdirSync(join(from.installed, "versions"))).toEqual([]);
      },
      limit,
    );

    test(
      "goes on with plain lines when the picture fails",
      async () => {
        const from = await released();
        let narrow = false;
        const { screen, output, code } = await runInTerminal(from, {
          command,
          columns: 100,
          look: ({ screen: now }, terminal) => {
            if (narrow || !/Downloading the game +\d/.test(now.text())) return;
            narrow = true;
            // Too narrow for any picture, so the drawing gives up.
            terminal.resize(22, 24);
          },
        });
        expect(narrow).toBe(true);
        expect(code).toBe(0);
        expect(output).toContain("Unpacking the game...");
        expect(screen.cursorShown).toBe(true);
        expect(existsSync(game(from))).toBe(true);
      },
      limit,
    );

    test(
      "repairs a damaged game",
      async () => {
        const from = await released({ milliseconds: 100 });
        mkdirSync(join(from.installed, "versions", "0.0.1"), { recursive: true });
        writeFileSync(join(from.installed, "versions", "0.0.1", "old.txt"), "old");
        const child = Bun.spawn(command, { env: from.env, stdout: "ignore", stderr: "ignore" });
        expect(await child.exited).toBe(0);
        expect(readdirSync(join(from.installed, "versions", "0.0.1")).sort()).toEqual([
          ...(process.platform === "darwin" ? ["TerraImperiiGame.app"] : []),
          "game.pck",
          "icon.png",
        ]);
        expect(from.leftovers()).toEqual([]);
      },
      limit,
    );

    test(
      "writes plain lines with no control signs into a file",
      async () => {
        const from = await released({ milliseconds: 100 });
        const child = Bun.spawn(command, { env: from.env, stdout: "pipe", stderr: "pipe" });
        const output = (await new Response(child.stdout).text()).replaceAll("\r\n", "\n");
        expect(await child.exited).toBe(0);
        expect(output.trim().split("\n")).toEqual([
          "Downloading the list of files...",
          "Downloading the game...",
          "Downloading the launcher...",
          "Checking each file...",
          "Unpacking the game...",
          `Adding the game to ${windows ? "the Start menu" : "your applications"}...`,
          `Terra Imperii 0.0.1 is ready. Open it from ${windows ? "the Start menu" : "your applications"}.`,
        ]);
      },
      limit,
    );
  });
}

test.if(windows)(
  "a game that is open stays complete",
  async () => {
    const from = await released({ milliseconds: 100 });
    const old = join(from.installed, "versions", "0.0.1");
    mkdirSync(old, { recursive: true });
    const names = ["a.txt", "b.txt", "z.txt"];
    for (const name of names) writeFileSync(join(old, name), "old");
    const open = openSync(join(old, "z.txt"), "r");
    try {
      // With no `-Command`, as in a window of "Run". A program must read the failure here too.
      const [shell = "", ...rest] = installCommand();
      const child = Bun.spawn([shell, ...rest.filter((word) => word !== "-Command")], {
        env: from.env,
        stdout: "ignore",
        stderr: "pipe",
      });
      expect(await new Response(child.stderr).text()).toContain("Close Terra Imperii");
      expect(await child.exited).toBe(1);
      expect(readdirSync(old).sort()).toEqual(names);
      expect(from.leftovers()).toEqual([]);
    } finally {
      closeSync(open);
    }
  },
  limit,
);

// An antivirus reads new files, and Windows moves no folder with an open file in it.
async function installWithHeldFile(
  holdMilliseconds: number,
): Promise<{ from: FakeRelease; said: string; code: number }> {
  const from = await released({ megabytes: 60, milliseconds: 100, smallFirst: true });
  const versions = join(from.installed, "versions");
  const child = Bun.spawn(installCommand(), { env: from.env, stdout: "pipe", stderr: "pipe" });
  const fault = new Response(child.stderr).text();
  let held: number | undefined;
  const search = setInterval(() => {
    const fresh = existsSync(versions)
      ? readdirSync(versions).find((name) => name.endsWith(".tmp"))
      : undefined;
    if (held !== undefined || fresh === undefined) return;
    try {
      held = openSync(join(versions, fresh, "a.txt"), "r");
    } catch {
      // The installer still writes it. The next look tries again.
    }
  }, 1);
  const letGo = (): void => {
    clearInterval(search);
    if (held !== undefined) closeSync(held);
    held = undefined;
  };
  try {
    let said = "";
    let wasHeld = false;
    const decoder = new TextDecoder();
    for await (const bytes of child.stdout) {
      said += decoder.decode(bytes, { stream: true });
      if (wasHeld || !said.includes("Adding the game")) continue;
      wasHeld = held !== undefined;
      expect(wasHeld).toBe(true);
      setTimeout(letGo, holdMilliseconds);
    }
    return { from, said: said + (await fault), code: await child.exited };
  } finally {
    letGo();
  }
}

test.if(windows)(
  "waits for a program that holds a new file for a moment",
  async () => {
    const { from, said, code } = await installWithHeldFile(2000);
    expect(said).toContain("Terra Imperii 0.0.1 is ready.");
    expect(code).toBe(0);
    expect(readdirSync(join(from.installed, "versions"))).toEqual(["0.0.1"]);
  },
  limit,
);

test.if(windows)(
  "says what to do when a program never lets go of a new file",
  async () => {
    const { from, said, code } = await installWithHeldFile(60_000);
    // Windows PowerShell breaks the lines of an error at any letter.
    expect(said.replaceAll(/\s/g, "")).toContain("Waitaminute,thenrunthiscommandagain.");
    expect(code).toBe(1);
    expect(existsSync(join(from.installed, "versions", "0.0.1"))).toBe(false);
  },
  limit,
);

test.if(windows)(
  "a player at the prompt reads plain words, and nothing stays in the session",
  async () => {
    const from = await released({ milliseconds: 300, damaged: true });
    const install = installCommand("powershell.exe").at(-1) ?? "";
    let typed = 0;
    const { screen, output } = await runInTerminal(from, {
      command: ["powershell.exe", "-NoProfile", "-ExecutionPolicy", "Bypass"],
      columns: 160,
      rows: 40,
      look: ({ screen: now }, terminal) => {
        const prompts = now.lines().filter((line) => /^PS .*>/.test(line)).length;
        if (typed === 0 && prompts === 1) {
          typed = 1;
          terminal.write(`${install}\r`);
        }
        if (typed === 1 && prompts === 2) {
          typed = 2;
          terminal.write('"left: $art$state$ErrorActionPreference"; exit\r');
        }
      },
    });
    expect(output).toContain("is damaged. Try again. Terra Imperii is not installed.");
    expect(output).not.toContain("CategoryInfo");
    expect(screen.text()).toContain("left: Continue");
  },
  limit,
);

test("TERRA_PLAIN=1 shows plain lines in a terminal too", async () => {
  const from = await released({ milliseconds: 100 });
  const { output, code } = await runInTerminal(from, { env: { TERRA_PLAIN: "1" } });
  expect(code).toBe(0);
  expect(output).toContain("Unpacking the game...");
  expect(output).not.toMatch(block);
}, 120_000);

// Programs with the names of the ones on a Mac give the answers, so this needs no Mac.
test.if(!windows)("a Mac that cannot play hears it before the download", async () => {
  const from = await released({ milliseconds: 100 });
  const answers = join(from.work, "answers");
  mkdirSync(answers);
  const refusal = async (chip: string, system: string): Promise<string> => {
    for (const [name, answer] of Object.entries({ uname: "Darwin", sysctl: chip, sw_vers: system }))
      writeFileSync(join(answers, name), `#!/bin/sh\necho ${answer}\n`, { mode: 0o755 });
    const env = { ...from.env, PATH: `${answers}:${process.env["PATH"]}` };
    const child = Bun.spawn(installCommand(), { env, stdout: "ignore", stderr: "pipe" });
    const said = await new Response(child.stderr).text();
    expect(await child.exited).toBe(1);
    return said;
  };
  expect(await refusal("0", "15.1")).toContain("needs a Mac with Apple Silicon");
  expect(await refusal("1", "14.7.2")).toContain("needs macOS 15 or newer");
  expect(from.sent).toBe(0);
  expect(existsSync(from.installed)).toBe(false);
});

test("a release with no files for this system leads to the newest one that has them", async () => {
  const from = await released({ milliseconds: 100, incomplete: true });
  const child = Bun.spawn(installCommand(), { env: from.env, stdout: "pipe", stderr: "ignore" });
  const said = await new Response(child.stdout).text();
  expect(await child.exited).toBe(0);
  expect(said).toContain("Terra Imperii 0.0.1 is ready.");
  expect(readdirSync(join(from.installed, "versions"))).toEqual(["0.0.1"]);
}, 120_000);
