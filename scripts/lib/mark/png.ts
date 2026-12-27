// Writes and reads a square PNG, so the icon needs no other program.
import { crc32, deflateSync, inflateSync } from "node:zlib";

const signature = Buffer.from([0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a]);

function chunk(name: string, data: Buffer): Buffer {
  const body = Buffer.concat([Buffer.from(name), data]);
  const [length, sum] = [Buffer.alloc(4), Buffer.alloc(4)];
  length.writeUInt32BE(data.length);
  sum.writeUInt32BE(crc32(body));
  return Buffer.concat([length, body, sum]);
}

export function pngOf(size: number, pixels: Uint8Array): Buffer {
  const head = Buffer.alloc(13);
  head.writeUInt32BE(size, 0);
  head.writeUInt32BE(size, 4);
  // 8 bits for each color, and red, green, blue and cover.
  head.set([8, 6], 8);
  const wide = size * 4;
  const rows = Buffer.alloc(size * (wide + 1));
  for (let row = 0; row < size; row++) {
    const start = row * (wide + 1);
    // Filter 1 keeps only the difference from the pixel on the left. That packs smaller.
    rows[start] = 1;
    for (let at = 0; at < wide; at++) {
      const left = at < 4 ? 0 : pixels[row * wide + at - 4]!;
      rows[start + 1 + at] = pixels[row * wide + at]! - left;
    }
  }
  const data = deflateSync(rows, { level: 9 });
  return Buffer.concat([signature, chunk("IHDR", head), chunk("IDAT", data), chunk("IEND", Buffer.alloc(0))]);
}

/** Reads only a picture that `pngOf` wrote. */
export function pixelsOf(png: Buffer): Uint8Array {
  const size = png.readUInt32BE(16);
  const rows = inflateSync(png.subarray(41, 41 + png.readUInt32BE(33)));
  const wide = size * 4;
  const pixels = new Uint8Array(size * wide);
  for (let row = 0; row < size; row++) {
    const start = row * (wide + 1);
    if (rows[start] !== 1) throw new Error("This picture has another form. Run `bun run icon`.");
    for (let at = 0; at < wide; at++) {
      const left = at < 4 ? 0 : pixels[row * wide + at - 4]!;
      pixels[row * wide + at] = rows[start + 1 + at]! + left;
    }
  }
  return pixels;
}
