// Each light of a building comes from a fire or a lamp of its model.
import { expect, test } from "bun:test";
import { readFileSync } from "node:fs";
import { join } from "node:path";
import { facesAt, hasWallNear, topBelow } from "../../../scripts/lib/model-faces.ts";
import { allModels } from "../../../scripts/lib/model-sets.ts";
import { readModel, trianglesOf, type Model } from "../../../scripts/lib/models.ts";

const root = join(import.meta.dirname, "..", "..", "..");
const models = join(root, "src", "Game", "Buildings", "Models");
const names = allModels(join(root, "art", "buildings")).filter((name) => !/^road-|bridge$|grave$/.test(name));
// Each home has a fire, and it can go out.
const homes = [
  ...["hut", "timber/house", "brick-house", "egypt/house", "egypt/villa"],
  ...["carthage/house", "carthage/mansion", "greece/house", "greece/porch-house"],
  ...["celts/house", "celts/hall"],
  ...["kush/hut", "kush/house"],
  ...["persia/house", "persia/mansion"],
  ...["china/farm-home", "china/courtyard-house"],
  ...["india/village-home", "india/rich-home"],
  ...["aksum/hut", "aksum/town-house"],
  ...["maya/house", "maya/palace"],
];
const markersOf = (name: string): Model["markers"] =>
  readModel(readFileSync(join(models, `${name}.glb`))).markers;
const withFire = names.filter((name) => /Fire1/.test(Object.keys(markersOf(name)).join()));

// It does not know which thing is the hearth, so it does not see a fire on a table.
test.each(withFire)("the fire of %s lies on something", (name) => {
  const bytes = readFileSync(join(models, `${name}.glb`));
  const flame = trianglesOf(bytes, ["Flame"]);
  const [body, things] = [trianglesOf(bytes, ["Body"]), trianglesOf(bytes, ["Body", "Interior"])];
  // The pan or the griddle of a workshop lies over its fire. A home has no floor there.
  const allowed = homes.includes(name) ? [] : ["under a floor"];
  expect(fireFaults(flame, body, things).filter((fault) => !allowed.includes(fault))).toEqual([]);
  // The same fire at two heights over its place: at most one of them can find a new support, such as a pot.
  const moved = (up: number) => flame.map((v, i) => (i % 3 === 1 ? v + up : v));
  const faults = [0.3, 0.7].flatMap((up) => fireFaults(moved(up), body, things));
  expect(faults).toContain("in the air");
});

test("each home has a fire", () => {
  expect(homes.filter((name) => !withFire.includes(name))).toEqual([]);
});

test.each(names)("each lamp of %s stands or hangs on something", (name) => {
  const bytes = readFileSync(join(models, `${name}.glb`));
  const places = trianglesOf(bytes, ["Body", "Interior"]);
  const markers = Object.entries(markersOf(name));
  for (const [lamp, [x, y, z]] of markers.filter(([marker]) => /^(Room)?Lamp/.test(marker)))
    expect([lamp, y - topBelow(places, x, z, y + 0.03) < 0.08]).toEqual([lamp, true]);

  // A house with windows is lit in the evening, so somebody needs a lamp to find its door.
  if (markers.some(([marker]) => marker === "Window1") || "Bed1" in markersOf(name)) {
    const [door, lamp] = [markersOf(name)["Door"]!, markersOf(name)["Lamp1"]!];
    expect(lamp).toBeDefined();
    expect(Math.hypot(lamp[0] - door[0], lamp[2] - door[2])).toBeLessThan(4.5);

    // The lamp is no part of the body. So this finds the wall behind it, or the ground under a stand of 0.95 m.
    // A wall of mud has cracks, so it looks at three points.
    const body = trianglesOf(bytes, ["Body"]);
    const over = lamp[1] - Math.max(0, topBelow(body, lamp[0], lamp[2], lamp[1]));
    expect(
      [-0.06, 0, 0.06].some((aside) => hasWallNear(body, [lamp[0] + aside, lamp[1], lamp[2]], 0.32)) ||
        Math.abs(over - 0.95) < 0.08,
    ).toBe(true);
  }
  if ("Bed1" in markersOf(name)) expect(markersOf(name)["RoomLamp1"]).toBeDefined();
});

/** What is wrong with a fire. Each of its flames is a few triangles, and the lowest point of a triangle can be high. */
function fireFaults(flame: ArrayLike<number>, body: ArrayLike<number>, things: ArrayLike<number>): string[] {
  const faults = new Set<string>();
  const points = Array.from({ length: flame.length / 3 }, (_, i) => [0, 1, 2].map((k) => flame[i * 3 + k]!));
  for (const [x, y, z] of points as [number, number, number][]) {
    // A floor has large faces. The lid of an oven is small.
    if (facesAt(body, x, z, 0.3).some((height) => height > y && height < y + 0.5))
      faults.add("under a floor");
    const lowest = Math.min(
      ...points.filter((p) => Math.hypot(p[0]! - x, p[2]! - z) < 0.5).map((p) => p[1]!),
    );
    if (y > lowest + 0.01) continue;
    const under = facesAt(things, x, z, 0).filter((height) => height < y + 0.05);
    if (y - Math.max(0, ...under) > 0.12) faults.add("in the air");
  }
  return [...faults];
}
