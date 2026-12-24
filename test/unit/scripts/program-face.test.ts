import { expect, test } from "bun:test";
import { bitmapOf, faceProblems, packIcon, picturesOf, wordOf } from "../../../scripts/lib/program-face.ts";

const icon = packIcon([
  { size: 16, bytes: Buffer.from("small picture") },
  { size: 256, bytes: Buffer.from("large picture") },
]);

// Windows fills the place after each key up to the next group of four bytes.
const word = (key: string, value: string): Buffer => {
  const name = Buffer.concat([Buffer.from([1, 0]), Buffer.from(`${key}\0`, "utf16le")]);
  return Buffer.concat([name, Buffer.alloc(4 - (name.length % 4)), Buffer.from(`${value}\0`, "utf16le")]);
};

const program = (name: string, ...pictures: string[]): Buffer =>
  Buffer.concat([
    Buffer.from(`code ${pictures.join(" ")}   `),
    // Another part of the program can use the same word.
    Buffer.from("SystemProductName\0BaseBoardProduct\0", "utf16le"),
    word("FileDescription", name),
    word("ProductName", name),
  ]);

test("an icon gives back each picture with its size", () => {
  expect(picturesOf(icon).map(({ size, bytes }) => `${size} ${Buffer.from(bytes)}`)).toEqual([
    "16 small picture",
    "256 large picture",
  ]);
});

test("a small picture starts with its lowest row, and its colors begin with blue", () => {
  const red = [255, 0, 0, 255];
  const green = [0, 255, 0, 128];
  const bitmap = bitmapOf(2, Uint8Array.from([...red, ...red, ...green, ...green]));
  expect([...bitmap.subarray(40, 44), ...bitmap.subarray(48, 52)]).toEqual([0, 255, 0, 128, 0, 0, 255, 255]);
});

test("a program with our icon and our name has no problem", () => {
  expect(faceProblems(program("Terra Imperii", "small picture", "large picture"), icon)).toEqual([]);
});

test("a size that the engine leaves out is no problem", () => {
  expect(faceProblems(program("Terra Imperii", "large picture"), icon, [16])).toEqual([]);
});

test("a program with the face of the engine is refused", () => {
  const engine = program("Godot Engine", "large picture");
  expect(wordOf(engine, "FileDescription")).toBe("Godot Engine");
  expect(faceProblems(engine, icon)).toEqual([
    "The icon of 16 pixels is not in the program.",
    'FileDescription is "Godot Engine", not "Terra Imperii".',
    'ProductName is "Godot Engine", not "Terra Imperii".',
  ]);
});
