import { expect, test } from "bun:test";
import { readFileSync } from "node:fs";
import { join } from "node:path";
import { allModels, sourceFiles } from "../../../scripts/lib/model-sets.ts";
import { readModel, sourcesMark } from "../../../scripts/lib/models.ts";

const root = join(import.meta.dirname, "..", "..", "..");
const models = join(root, "src", "Game", "Buildings", "Models");
const art = join(root, "art", "buildings");
const graves = allModels(art).filter((name) => name.endsWith("grave"));

test.each(graves)("%s is a small grave with room for the visitors before it", (name) => {
  const { pieces, sources } = readModel(readFileSync(join(models, `${name}.glb`)));
  expect(sources).toBe(
    sourcesMark(
      Object.fromEntries(sourceFiles(art, name).map((file) => [file, readFileSync(join(art, file), "utf8")])),
    ),
  );
  expect(Object.keys(pieces).sort()).toEqual(["Far", "Mound", "Stone"]);
  expect(pieces["Far"]!.triangles).toBeLessThan(60);
  expect(pieces["Mound"]!.triangles + pieces["Stone"]!.triangles).toBeLessThan(1500);
  for (const { low, high } of Object.values(pieces)) {
    // The first visitor stands 1.35 m before the middle, and the others stand beside it. A person is 1.7 m tall.
    expect(high[2]).toBeLessThan(0.85);
    expect(Math.max(-low[0], high[0])).toBeLessThan(0.75);
    expect(low[2]).toBeGreaterThan(-1);
    expect(high[1]).toBeLessThan(1.6);
  }
});
