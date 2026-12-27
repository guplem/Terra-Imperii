import { expect, test } from "bun:test";
import { readFileSync } from "node:fs";
import { join } from "node:path";
import { flickers, leastGap, type Faces } from "../../../scripts/lib/flicker.ts";
import { allModels } from "../../../scripts/lib/model-sets.ts";
import { facesOf, readModel } from "../../../scripts/lib/models.ts";

const root = join(import.meta.dirname, "..", "..", "..");
const models = join(root, "src", "Game", "Buildings", "Models");
const names = allModels(join(root, "art", "buildings"));
const open = (name: string, parts: readonly string[]): Record<string, Faces> => {
  const bytes = readFileSync(join(models, `${name}.glb`));
  return Object.fromEntries(parts.map((part) => [part, facesOf(bytes, [part])]));
};
const bridges = names.filter((name) => name.endsWith("bridge"));
const buildings = names.filter((name) => !name.startsWith("road-") && !bridges.includes(name));

/** A square of one metre that looks up. */
function square(y: number, color: number, slope = 0, flip = false): Faces {
  const [a, b, c, d] = [
    [0, y, 0],
    [0, y, 1],
    [1, y + slope, 1],
    [1, y + slope, 0],
  ];
  const corners = flip ? [a, c, b, a, d, c] : [a, b, c, a, c, d];
  return { places: corners.flatMap((corner) => corner!), colors: Array<number>(18).fill(color) };
}

test("two faces of two colors flicker when they are nearer than the safe distance", () => {
  const near = flickers({ One: square(0, 0.2), Two: square(leastGap * 0.9, 0.8) });
  expect(near.reduce((sum, { area }) => sum + area, 0)).toBeCloseTo(1);
  expect(near[0]!.parts.toSorted()).toEqual(["One", "Two"]);
  expect(flickers({ One: square(0, 0.2), Two: square(leastGap * 1.1, 0.8) })).toEqual([]);
});

test("only the strip where two faces cross can flicker", () => {
  const strip = flickers({ One: square(0, 0.2), Two: square(-0.025, 0.8, 0.05) });
  expect(strip.reduce((sum, { area }) => sum + area, 0)).toBeCloseTo(0.2);
});

test("nobody sees two faces of one color, two faces back to back, or a face inside a thing", () => {
  expect(flickers({ One: square(0, 0.5), Two: square(0, 0.51) })).toEqual([]);
  expect(flickers({ One: square(0, 0.2), Two: square(0, 0.8, 0, true) })).toEqual([]);
  const lid = square(0.02, 0.5);
  const wide = {
    places: Array.from(lid.places, (v, i) => (i % 3 === 1 ? v : v * 9 - 4)),
    colors: lid.colors,
  };
  const hidden = { One: square(0, 0.2), Two: square(0, 0.8), Lid: wide };
  expect(flickers(hidden)).toEqual([]);
  expect(flickers(hidden, ["Lid"]).length).toBeGreaterThan(0);
});

// A face of this list means: move it by leastGap or more, or leave it out. The places are x, y, z in Godot.
test.each(buildings)("no face of %s flickers", (name) => {
  const ready = ["Body", "Roof", "Interior", "Flame"];
  expect(words(flickers(open(name, ready), ["Roof", "Interior", "Flame"]))).toEqual([]);
  for (const stage of ["Stage1", "Stage2", "Stage3"])
    expect(words(flickers(open(name, [stage])))).toEqual([]);
});

test.each(names.filter((name) => name.startsWith("road-")))("no face of %s flickers", (name) => {
  for (const piece of ["Near1", "Near2", "Near3", "Far", "End"])
    expect(words(flickers(open(name, [piece])))).toEqual([]);
});

// The pieces of one span lie together in the game.
test("no face of a bridge of stone flickers", () => {
  const facesOver = (span: string[]) => words(flickers(open("stone-bridge", span), span));
  for (const number of [1, 2]) {
    const teeth = number === 1 ? ["FirstTooth"] : ["Tooth", "LastTooth"];
    const over = [`Arch${number}`, `Wall${number}`, ...teeth, "Band", "Fill", `Road${number}`];
    expect(facesOver([`Pier${number}`])).toEqual([]);
    expect(facesOver([...over, `Rail${number}`])).toEqual([]);
  }
  expect(facesOver(["RampWall", "RampBand", "RampFill", "RampRoad", "RampRail"])).toEqual([]);
  for (const alone of ["Heads", "Abutment", "Centre", "Stage", "Sled"])
    expect(facesOver([alone])).toEqual([]);
});

test.each(bridges.filter((name) => name !== "stone-bridge"))("no face of %s flickers", (name) => {
  for (const number of [1, 2, 3]) {
    const kind = number === 3 ? 1 : number;
    const span = [`Piles${kind}`, `Cap${kind}`, "Beams", `Floor${number}`, `Rail${number}`];
    expect(words(flickers(open(name, span), span))).toEqual([]);
  }
  expect(words(flickers(open(name, ["RampFloor", "RampRail", "Heads"])))).toEqual([]);
});

test("no face of a tool in a hand flickers", () => {
  const bytes = readFileSync(join(root, "src", "Game", "People", "Models", "tools.glb"));
  for (const tool of Object.keys(readModel(bytes).pieces))
    expect(words(flickers({ [tool]: facesOf(bytes, [tool]) }))).toEqual([]);
});

function words(found: ReturnType<typeof flickers>): string[] {
  return found.map(({ parts, place, area, gap }) => {
    const at = place.map((value) => value.toFixed(2)).join(", ");
    return `${parts.join(" and ")} at ${at}: ${(area * 1e4).toFixed(0)} cm2, ${(gap * 1000).toFixed(1)} mm apart`;
  });
}
