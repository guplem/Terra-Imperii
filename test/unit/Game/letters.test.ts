import { expect, test } from "bun:test";
import { readdirSync, readFileSync } from "node:fs";
import { join } from "node:path";

const root = join(import.meta.dirname, "..", "..", "..");
const fonts = join(root, "src", "Game", "Interface", "Fonts");
const files = readdirSync(fonts).filter((name) => name.endsWith(".ttf"));

/** All letters that a font can draw, from its table "cmap" in format 4 or 12. */
function lettersOf(file: string): Set<number> {
  const data = readFileSync(join(fonts, file));
  const letters = new Set<number>();
  let cmap = 0;
  for (let i = 0; i < data.readUInt16BE(4); i++)
    if (data.toString("latin1", 12 + i * 16, 16 + i * 16) === "cmap")
      cmap = data.readUInt32BE(12 + i * 16 + 8);
  for (let i = 0; i < data.readUInt16BE(cmap + 2); i++) {
    const at = cmap + data.readUInt32BE(cmap + 4 + i * 8 + 4);
    if (data.readUInt16BE(at) === 4) {
      const size = data.readUInt16BE(at + 6);
      for (let part = 0; part < size; part += 2)
        for (
          let code = data.readUInt16BE(at + 16 + size + part);
          code <= data.readUInt16BE(at + 14 + part);
          code++
        )
          letters.add(code);
    } else if (data.readUInt16BE(at) === 12)
      for (let part = 0; part < data.readUInt32BE(at + 12); part++) {
        const from = at + 16 + part * 12;
        for (let code = data.readUInt32BE(from); code <= data.readUInt32BE(from + 4); code++)
          letters.add(code);
      }
  }
  return letters;
}

function allFiles(folder: string, end: string): string[] {
  return readdirSync(join(root, folder), { recursive: true, encoding: "utf8" })
    .filter((name) => name.endsWith(end) && !name.includes(".godot"))
    .map((name) => join(root, folder, name));
}

test("the interface asks for no font of the computer", () => {
  const guilty = allFiles("src/Game", ".cs").filter((file) =>
    readFileSync(file, "utf8").includes("SystemFont"),
  );
  expect(guilty).toEqual([]);
});

// The marks are for the names of Aksum, Egypt, the Maya and China, in the usual way to write them.
test("each font has all letters of the texts and of the names of all peoples", () => {
  const texts = [
    ...allFiles("src/Play/Words", ".json"),
    ...allFiles("src/Play/Civilizations", ".cs"),
    ...allFiles("docs/civilizations", ".md"),
  ].map((file) => readFileSync(file, "utf8"));
  const names = "ḥḫṣṭḍṇṛśšžčġǧʾʿʼāēīōūǎěǐǒǔñçŁńŹł";
  // These signs stand only in the documents.
  const others = "↔²³";
  const wanted = new Set(
    [...texts.join(""), ...names].filter((letter) => letter > " " && !others.includes(letter)),
  );
  expect(files.length).toBeGreaterThan(1);
  for (const file of files) {
    const has = lettersOf(file);
    expect({ file, missing: [...wanted].filter((letter) => !has.has(letter.codePointAt(0)!)) }).toEqual({
      file,
      missing: [],
    });
  }
});

test("each font has its license beside it", () => {
  const licenses = readdirSync(fonts).filter((name) => name.endsWith("-OFL.txt"));
  for (const file of files)
    expect(licenses.some((name) => file.startsWith(name.replace("-OFL.txt", "")))).toBe(true);
});
