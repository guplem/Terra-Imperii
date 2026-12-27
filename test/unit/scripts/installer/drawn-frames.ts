// Reads each picture that the real script draws, pixel by pixel. For this, a copy of the script gets two more lines:
// one that is slow at one beat, and on Windows one that writes each picture into a file.
import { readFileSync, writeFileSync } from "node:fs";
import { join } from "node:path";
import { type FakeRelease, installCommand, installScript, runInTerminal, windows } from "./run-installer.ts";
import { TerminalScreen } from "./terminal-screen.ts";

export type Drawn = { at: number; pixels: string[] };

function changed(text: string, from: string, to: string): string {
  if (text.split(from).length !== 2) throw new Error(`The script must have this line one time: ${from}`);
  return text.replace(from, () => to);
}

function scriptWithSlowBeat(slowBeat: number): string {
  const script = readFileSync(installScript, "utf8");
  if (!windows)
    return changed(
      script,
      "    fflush()\n",
      `    fflush()\n    if (beat == ${slowBeat}) system("sleep 0.7")\n`,
    );
  const slow = changed(
    script,
    "        $fresh--\n",
    `        $fresh--\n        if ($beat -eq ${slowBeat}) { [Threading.Thread]::Sleep(700) }\n`,
  );
  const write = "        $Host.UI.Write($out.ToString())\n";
  const note =
    '        [IO.File]::AppendAllText($env:TERRA_FRAMES, "$($clock.Elapsed.TotalMilliseconds.ToString([Globalization.CultureInfo]::InvariantCulture))|" + [Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes($out.ToString())) + "`n")\n';
  return changed(slow, write, note + write);
}

/** The color of each pixel, line by line: `53;90;112` for one of them. */
function pixelsOf(picture: string, columns: number): string[] {
  const screen = new TerminalScreen(columns, 14);
  // eslint-disable-next-line no-control-regex
  screen.write(picture.replace(/^\x1b\[\d+A\r/, "").replaceAll("\n", "\r\n"));
  return screen.cells.slice(0, 10).flatMap((row) => {
    const cells = row.slice(0, columns - 1);
    return [
      cells.map((cell) => (cell.letter === " " ? cell.paper : cell.ink)).join(" "),
      cells.map((cell) => cell.paper).join(" "),
    ];
  });
}

/**
 * Installs, and gives at least so many pictures of the download. A slow computer leaves out late pictures, so the download
 * waits for them and not for a time.
 */
export async function drawnFrames(
  release: FakeRelease,
  shell: string,
  columns: number,
  slowBeat: number,
  least: number,
): Promise<Drawn[]> {
  const script = join(release.work, windows ? "slow.ps1" : "slow.sh");
  const file = join(release.work, "frames.txt");
  writeFileSync(script, scriptWithSlowBeat(slowBeat));
  writeFileSync(file, "");
  const starts: number[] = [];
  release.isHeld = () => starts.length < least;
  const { output, code } = await runInTerminal(release, {
    columns,
    rows: 30,
    env: { TERRA_FRAMES: file },
    command: installCommand(shell, false, script),
    look: ({ at, output: all }) => {
      for (let count = all.split("\x1b[?2026h").length - 1; starts.length < count;) starts.push(at);
    },
  });
  if (code !== 0) throw new Error(`The install failed: ${output}`);
  if (windows)
    return readFileSync(file, "utf8")
      .trim()
      .split("\n")
      .map((line) => {
        const [at = "", picture = ""] = line.split("|");
        const text = Buffer.from(picture, "base64").toString("utf8").replace("\x1b[?2026h", "");
        return { at: Number(at), pixels: pixelsOf(text, columns) };
      });
  return output
    .split("\x1b[?2026h")
    .slice(1)
    .map((picture, index) => ({
      at: starts[index] ?? 0,
      pixels: pixelsOf(picture.split("\x1b[?2026l")[0] ?? "", columns),
    }));
}
