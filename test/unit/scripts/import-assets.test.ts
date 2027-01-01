import { expect, test } from "bun:test";
import { importAssets } from "../../../scripts/lib/import-assets.ts";

function importWith(...codes: number[]): number {
  let runs = 0;
  importAssets(() => codes[runs++] ?? 0);
  return runs;
}

test("a good import runs one time", () => {
  expect(importWith(0)).toBe(1);
});

test("one crash of Godot does not stop the build", () => {
  expect(importWith(5, 0)).toBe(2);
});

test("a crash in the work and a crash at the end do not stop the build", () => {
  expect(importWith(5, 5, 0)).toBe(3);
});

test("a third failure stops the build", () => {
  expect(() => importWith(5, 5, 5)).toThrow(/code 5/);
});
