// `bun run icon`: makes the icon files of the programs from `src/Game/icon.svg`. Run it after a change of that drawing.
import { copyFileSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from "node:fs";
import { tmpdir } from "node:os";
import { join } from "node:path";
import { bitmapOf, packIcon } from "./lib/program-face.ts";
import { programPath } from "./lib/tools.ts";

const game = join(import.meta.dirname, "..", "src", "Game");
const work = mkdtempSync(join(tmpdir(), "terra-icon-"));
const sizes = [16, 24, 32, 48, 64, 128, 256];
try {
  const script = join(import.meta.dirname, "lib", "icon-pictures.gd");
  const command = [programPath("godot"), "--headless", "--path", work, "--script", script, "--"];
  const result = Bun.spawnSync([...command, join(game, "icon.svg"), work, ...sizes.map(String)]);
  if (result.exitCode !== 0) throw new Error(`Godot could not draw the icon: ${result.stderr.toString()}`);
  const pictures = sizes.map((size) => ({
    size,
    // Windows reads a PNG in an icon only for the largest size in all its places.
    bytes:
      size === 256
        ? readFileSync(join(work, "256.png"))
        : bitmapOf(size, readFileSync(join(work, `${size}.rgba`))),
  }));
  writeFileSync(join(game, "icon.ico"), packIcon(pictures));
  copyFileSync(join(work, "256.png"), join(import.meta.dirname, "..", "install", "icon.png"));
  console.log(`Wrote icon.ico with ${sizes.join(", ")} pixels, and install/icon.png.`);
} finally {
  rmSync(work, { recursive: true, force: true });
}
