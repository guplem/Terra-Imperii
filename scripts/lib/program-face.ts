// What Windows shows of a program file: its icon and its names. Windows keeps both inside the file.
export const gameName = "Terra Imperii";

export interface IconPicture {
  readonly size: number;
  readonly bytes: Uint8Array;
}

/** The `.ico` format is a list of pictures, one for each size. */
export function packIcon(pictures: readonly IconPicture[]): Buffer {
  const head = Buffer.alloc(6 + 16 * pictures.length);
  head.writeUInt16LE(1, 2);
  head.writeUInt16LE(pictures.length, 4);
  let at = head.length;
  pictures.forEach(({ size, bytes }, index) => {
    const entry = 6 + 16 * index;
    // One byte holds a size, and 0 means 256.
    head.writeUInt8(size % 256, entry);
    head.writeUInt8(size % 256, entry + 1);
    head.writeUInt16LE(1, entry + 4);
    head.writeUInt16LE(32, entry + 6);
    head.writeUInt32LE(bytes.length, entry + 8);
    head.writeUInt32LE(at, entry + 12);
    at += bytes.length;
  });
  return Buffer.concat([head, ...pictures.map((picture) => picture.bytes)]);
}

export function picturesOf(icon: Buffer): IconPicture[] {
  return Array.from({ length: icon.readUInt16LE(4) }, (_, index) => {
    const entry = 6 + 16 * index;
    const start = icon.readUInt32LE(entry + 12);
    return {
      size: icon.readUInt8(entry) || 256,
      bytes: icon.subarray(start, start + icon.readUInt32LE(entry + 8)),
    };
  });
}

/** The picture of one size as Windows wants it below 256 pixels: rows from the bottom up, then an empty mask. */
export function bitmapOf(size: number, rgba: Uint8Array): Buffer {
  const head = Buffer.alloc(40);
  head.writeUInt32LE(40, 0);
  head.writeInt32LE(size, 4);
  // The height counts the mask too.
  head.writeInt32LE(size * 2, 8);
  head.writeUInt16LE(1, 12);
  head.writeUInt16LE(32, 14);
  const pixels = Buffer.alloc(size * size * 4);
  for (let y = 0; y < size; y++) {
    for (let x = 0; x < size; x++) {
      const from = (y * size + x) * 4;
      const to = ((size - 1 - y) * size + x) * 4;
      pixels.set([rgba[from + 2]!, rgba[from + 1]!, rgba[from]!, rgba[from + 3]!], to);
    }
  }
  return Buffer.concat([head, pixels, Buffer.alloc(Math.ceil(size / 32) * 4 * size)]);
}

/** A text of the version block, such as `FileDescription`. The task manager shows that one as the name. */
export function wordOf(program: Buffer, key: string): string | undefined {
  // The number 1 before the key means "a text". Other parts of a program can hold the same word.
  const name = Buffer.concat([Buffer.from([1, 0]), Buffer.from(`${key}\0`, "utf16le")]);
  const found = program.indexOf(name);
  if (found < 0) return undefined;
  let start = found + name.length;
  // Empty bytes fill the place up to the next group of four.
  while (program.readUInt16LE(start) === 0) start += 2;
  let end = start;
  while (program.readUInt16LE(end) !== 0) end += 2;
  return program.toString("utf16le", start, end);
}

/** What a player would see wrong in the search, the folder or the task manager. Godot leaves out some `unused` sizes. */
export function faceProblems(program: Buffer, icon: Buffer, unused: readonly number[] = []): string[] {
  const missing = picturesOf(icon).filter(
    ({ size, bytes }) => !unused.includes(size) && !program.includes(bytes),
  );
  return [
    ...missing.map((picture) => `The icon of ${picture.size} pixels is not in the program.`),
    ...["FileDescription", "ProductName"]
      .map((key) => ({ key, word: wordOf(program, key) }))
      .filter(({ word }) => word !== gameName)
      .map(({ key, word }) => `${key} is "${word}", not "${gameName}".`),
  ];
}
