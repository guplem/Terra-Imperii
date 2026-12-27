// Each file of the repository that holds the mark.
import { bitmapOf, packIcon } from "../program-face.ts";
import { type Coin, drawCoin, shrink } from "./large.ts";
import { pngOf } from "./png.ts";
import { smallDrawing, smallPixels } from "./small.ts";

export interface MarkFile {
  /** From the root of the repository. */
  readonly path: string;
  readonly bytes: Buffer;
}

/** Gold that many hands touched, on old terracotta. */
const coin: Coin = { bright: "f0c268", dark: "4a1d10", ground: "9c4426" };
const smallSizes = [16, 24, 32, 48];
const largeSizes = [64, 128, 256];

export function markFiles(): MarkFile[] {
  const large = drawCoin(1024, coin);
  // A phone makes empty places black, so its icon lies on the marble of the page.
  const phone = drawCoin(720, { ...coin, table: "f4eddf" });
  const pictures = [
    ...smallSizes.map((size) => ({ size, pixels: smallPixels(size) })),
    ...largeSizes.map((size) => ({ size, pixels: shrink(large, size) })),
  ].map(({ size, pixels }) => ({
    size,
    // Windows reads a PNG in an icon only for the largest size in all its places.
    bytes: size === 256 ? pngOf(size, pixels) : bitmapOf(size, pixels),
  }));
  const whole = pictures.at(-1)!.bytes;
  const file = (path: string, bytes: Buffer | string): MarkFile => ({ path, bytes: Buffer.from(bytes) });
  return [
    // The program and its shortcut in Windows.
    file("src/Game/icon.ico", packIcon(pictures)),
    // The window in Windows. Godot takes only 16 pixels and the largest picture, so no rich coin may be in it.
    file("src/Game/window.ico", packIcon(pictures.filter(({ size }) => size === 16 || size === 48))),
    // The window in Linux, which each desktop makes smaller.
    file("src/Game/icon.svg", smallDrawing(48)),
    // The menu of Linux.
    file("install/icon.png", whole),
    // The README and the top of the web page.
    file("site/media/mark.png", whole),
    // A tab has 16 pixels, or 32 on a fine screen. This drawing is sharp in both.
    file("site/media/icon.svg", smallDrawing(16)),
    file("site/media/favicon.ico", packIcon(pictures.filter(({ size }) => size === 16 || size === 32))),
    file("site/media/phone.png", pngOf(180, shrink(phone, 180))),
  ];
}
