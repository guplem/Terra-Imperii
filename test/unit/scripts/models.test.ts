import { expect, test } from "bun:test";
import { readdirSync, readFileSync } from "node:fs";
import { join } from "node:path";
import { allModels, buildScript, sourceFiles } from "../../../scripts/lib/model-sets.ts";
import {
  facesOf,
  modelNames,
  pickModels,
  readModel,
  sourcesMark,
  trianglesOf,
  type Model,
} from "../../../scripts/lib/models.ts";
import { overYard, plainGround, topBelow } from "../../../scripts/lib/model-faces.ts";
import { Walk } from "../../../scripts/lib/walk.ts";

const root = join(import.meta.dirname, "..", "..", "..");
const models = join(root, "src", "Game", "Buildings", "Models");
const art = join(root, "art", "buildings");
const all = allModels(art);
const roads = all.filter((name) => name.startsWith("road-"));
// `graves.test.ts` looks at the graves, and `model-lights.test.ts` at the fires and the lamps.
const names = all.filter(
  (name) => !roads.includes(name) && !name.endsWith("bridge") && !name.endsWith("grave"),
);
const small = [
  ...["brick-house", "hut", "market-stalls", "well", "wood-camp"],
  ...["humble/hut", "humble/field", "humble/chopping-place", "humble/well", "humble/shrine"],
  "timber/house",
  ...["egypt/house", "egypt/market", "egypt/well"],
  ...["celts/house", "celts/well"],
  ...["carthage/house", "carthage/market"],
  ...["greece/house", "greece/stoa"],
  ...["kush/hut", "kush/house"],
  ...["persia/house"],
  ...["china/farm-home", "china/well"],
  ...["india/village-home", "india/ring-well", "india/shop-street"],
  ...["maya/house", "maya/market"],
  ...["aksum/hut", "aksum/town-house", "aksum/tusk-camp"],
];
const roomless = [
  ...["well", "humble/well", "egypt/well", "celts/well", "kush/hafir", "china/well", "india/ring-well"],
  ...["aksum/reservoir", "maya/reservoir"],
];
const withRooms = names.filter((name) => !roomless.includes(name));
const markersOf = (name: string): Model["markers"] =>
  readModel(readFileSync(join(models, `${name}.glb`))).markers;
const withFire = names.filter((name) => /Fire1/.test(Object.keys(markersOf(name)).join()));
const sleepers: Record<string, number> = {
  ...{
    hut: 2,
    "brick-house": 3,
    domus: 3,
    "farm-house": 2,
    "humble/hut": 2,
    "timber/house": 2,
    "timber/farm-house": 2,
  },
  ...{ "egypt/house": 2, "egypt/villa": 3 },
  ...{ "carthage/house": 2, "carthage/mansion": 3 },
  ...{ "greece/house": 2, "greece/porch-house": 3 },
  ...{ "celts/house": 2, "celts/hall": 3 },
  ...{ "kush/hut": 2, "kush/house": 2 },
  // The riders of the post station sleep there.
  ...{ "persia/house": 2, "persia/mansion": 3, "persia/post-station": 3 },
  ...{ "china/farm-home": 2, "china/courtyard-house": 3 },
  ...{ "india/village-home": 2, "india/rich-home": 3 },
  ...{ "aksum/hut": 2, "aksum/town-house": 2 },
  ...{ "maya/house": 2, "maya/palace": 3 },
};

// A building that is a tower, with the height of its top and of its highest floor. The pyramids of the Maya stood over the
// trees of the forest, and their rooms are on the top. No other building may be so high, else it hides its neighbors.
const towers: Record<string, { top: number; floor: number }> = { "maya/temple": { top: 12.5, floor: 6.3 } };

// The rules that come need these numbers. The people who work there come first, then the guests or the pupils.
const people: Record<string, number> = {
  school: 9,
  baths: 13,
  theater: 44,
  // Ten or two before the posts, and then one at the table for each worker.
  ...{ "training-ground": 14, "humble/training-clearing": 4 },
  // Four sellers and eight guests, and the people who pray: more in a temple than at a shrine. `BuildingKinds` in the rules has the same numbers.
  ...{ "market-stalls": 12, "egypt/market": 12, temple: 16, "egypt/temple": 16, "humble/shrine": 9 },
  "humble/square": 3,
  ...{ "timber/school": 9, "timber/temple": 12 },
};

// A good in the building or beside its site, with the form of the stack. art/buildings/AGENTS.md explains it.
const stock =
  /^(Stock|Site)[A-Z][A-Za-z]+(_\d+x\d+x\d+(_posts)?(_(apart|each|bend|blocks)\d+)*(_staggered)?(_hung|_upright)?(_then\d)?)?$/;

// These places lie in a pool. A walk ends at the height of its water, over the feet of the guest.
const pools: Record<string, { water: number; places: string[] }> = {
  baths: { water: 0.64, places: ["Work6", "Work7", "Work8", "Work11", "Work12", "Work13"] },
};

test("each script is a model, but the shared tools are not", () => {
  expect(modelNames(["well.py", "build.py", "kit", "hut.py", "preview.py", "scenery.py"])).toEqual([
    "hut",
    "well",
  ]);
});

test("a civilization has a folder, and its name is a part of the name of each model", () => {
  expect(modelNames(["well.py", "build.py", "shared"], "egypt/")).toEqual(["egypt/well"]);
  expect(all).toContain("well");
  expect(all).toContain("egypt/well");
  expect(buildScript("well")).toBe("build.py");
  expect(buildScript("egypt/well")).toBe("egypt/build.py");
});

test("the mark of a model covers the tools of its own set and the kit, and nothing of another set", () => {
  const roman = sourceFiles(art, "well");
  const egyptian = sourceFiles(art, "egypt/well");
  expect(roman).toContain("kit/mesh.py");
  expect(roman.filter((file) => file.startsWith("egypt/"))).toEqual([]);
  expect(egyptian).toEqual(expect.arrayContaining(["egypt/well.py", "egypt/build.py", "kit/mesh.py"]));
  expect(egyptian).toContain("egypt/shared/palette.py");
  expect(egyptian).not.toContain("build.py");
});

test("the first Greek set has its eight buildings", () => {
  expect(all.filter((name) => name.startsWith("greece/")).sort()).toEqual(
    ["bakery", "house", "oil-press", "porch-house", "pottery", "stoa", "store", "temple"].map(
      (name) => `greece/${name}`,
    ),
  );
});

test("the first Persian set has its eight buildings", () => {
  expect(all.filter((name) => name.startsWith("persia/")).sort()).toEqual(
    ["altar-hall", "bakery", "garden", "granary", "house", "mansion", "post-station", "treasury"].map(
      (name) => `persia/${name}`,
    ),
  );
});

test("the first Chinese set has its eight buildings", () => {
  const names = ["courtyard-house", "farm-home", "granary", "mountain-shrine", "paper-workshop"];
  expect(all.filter((name) => name.startsWith("china/")).sort()).toEqual(
    [...names, "silkworm-house", "steam-kitchen", "well"].map((name) => `china/${name}`),
  );
});

test("the first Indian set has its eight buildings", () => {
  const names = ["rich-home", "ring-well", "shop-street", "shrine", "storehouse", "sugar-house"];
  expect(all.filter((name) => name.startsWith("india/")).sort()).toEqual(
    [...names, "village-home", "weaving-house"].map((name) => `india/${name}`),
  );
});

test("the first Aksumite set has its eight buildings", () => {
  const names = ["bread-kitchen", "holy-place", "hut", "ivory-workshop", "jar-cellar", "reservoir"];
  expect(all.filter((name) => name.startsWith("aksum/")).sort()).toEqual(
    [...names, "town-house", "tusk-camp"].map((name) => `aksum/${name}`),
  );
});

test("the first Maya set has its eight buildings", () => {
  const names = ["cookhouse", "house", "lime-kiln", "market", "palace", "reservoir", "round-store", "temple"];
  expect(all.filter((name) => name.startsWith("maya/")).sort()).toEqual(names.map((name) => `maya/${name}`));
});

test("no name builds every model, and an unknown name is an error", () => {
  expect(pickModels(["hut", "well"], [])).toEqual(["hut", "well"]);
  expect(pickModels(["hut", "well"], ["well"])).toEqual(["well"]);
  expect(() => pickModels(["hut", "well"], ["castle"])).toThrow(/castle.*hut, well/);
});

test("each building has its file, and each file has its script", () => {
  const files = readdirSync(models, { recursive: true, encoding: "utf8" });
  const found = files.filter((file) => file.endsWith(".glb")).map((file) => file.replaceAll("\\", "/"));
  expect(found.sort()).toEqual(all.map((name) => `${name}.glb`).sort());
});

test.each(names)("%s fits the game", (name) => {
  const bytes = readFileSync(join(models, `${name}.glb`));
  const model = readModel(bytes);
  expectParts(model, name);
  expectMarkers(model, name);
  expectSize(model, name);
  expectStages(model);
  // A wrong mark means: run `bun run models` and commit the result.
  expect(model.sources).toBe(sourcesMark(sourcesOf(name)));
});

// The person asked for few banners, where a real city had them, and none that is higher than its house. (#360) They also asked for
// the one of the square: it says where the city deals with its neighbors. (#538)
test("only the store, the temple, the market, the training ground and the square have a banner", () => {
  const longest = 1.2;
  const withBanner = names.filter((name) => "Banner1" in markersOf(name));
  expect(withBanner.sort()).toEqual([
    ...["egypt/granary", "egypt/market", "egypt/temple", "humble/square"],
    ...["market-stalls", "store", "temple", "timber/store", "timber/temple", "training-ground", "warehouse"],
  ]);
  for (const name of withBanner) {
    const { markers, pieces } = readModel(readFileSync(join(models, `${name}.glb`)));
    const places = Object.entries(markers).filter(([marker]) => marker.startsWith("Banner"));
    expect(places.length).toBeLessThanOrEqual(2);
    const top = Math.max(pieces["Body"]!.high[1], pieces["Roof"]!.high[1]);
    for (const [, [, y]] of places) expect(y).toBeWithin(longest + 0.8, top);
  }
});

// The person did not like the flat plates below the buildings. (#479)
test("a plate with no texture counts, and a floor of earth or a thing over the ground does not", () => {
  const plate = (y: number): number[] => [0, y, 0, 0, y, 2, 2, y, 0];
  expect(plainGround(plate(0.02), [1, 1, 1])).toBeCloseTo(2);
  expect(plainGround(plate(0.02), [0.75, 0.75, 0.75])).toBe(0);
  expect(plainGround(plate(0.4), [1, 1, 1])).toBe(0);
  expect(plainGround([0, 0.02, 0, 2, 0.02, 0, 0, 0.02, 2], [1, 1, 1])).toBe(0);
});

test.each(names)("no flat plate lies below %s", (name) => {
  const bytes = readFileSync(join(models, `${name}.glb`));
  for (const part of ["Body", "Interior", "Stage1", "Stage2", "Stage3"]) {
    const { places, made } = facesOf(bytes, [part]);
    // A mat, a hide on the floor of a tent and the water of a pit are no plate.
    expect(plainGround(places, made)).toBeLessThan(part === "Interior" ? 10 : 8);
  }
});

test("a floor that is larger than its yard goes over the edge, and a roof does not count", () => {
  const yard = [0, 0, 0, 4, 0, 0, 4, 0, 4, 0, 0, 0, 4, 0, 4, 0, 0, 4];
  expect(overYard([1, 0.02, 1, 3.9, 0.02, 0.1, 0.1, 0.02, 3.9], yard, 0.24)).toBe(0);
  expect(overYard([1, 0.02, 1, 4.5, 0.02, 2, 2, 0.02, 2], yard, 0.24)).toBeCloseTo(0.5);
  expect(overYard([1, 2, 1, 4.5, 2, 2, 2, 2, 2], yard, 0.24)).toBe(0);
});

test.each(names)("no floor and no foot goes over the yard of %s", (name) => {
  const bytes = readFileSync(join(models, `${name}.glb`));
  const yard = trianglesOf(bytes, ["Yard"]);
  expect(yard.length).toBeGreaterThan(0);
  expect(overYard(trianglesOf(bytes, ["Body", "Interior"]), yard, 0.24)).toBeLessThan(0.02);
});

test.each(names)("no pole of the builders of %s stands in the air on a slope", (name) => {
  const bytes = readFileSync(join(models, `${name}.glb`));
  const corners = trianglesOf(bytes, ["Stage1", "Stage2", "Stage3"]);
  // Beside the floor of the site, a foot goes deep into the land.
  const feet: number[] = [];
  for (let i = 0; i < corners.length; i += 3)
    if (corners[i + 1]! > -1.4) feet.push(corners[i]!, corners[i + 1]!, corners[i + 2]!);
  expect(overYard(feet, trianglesOf(bytes, ["Yard"]), 0.06)).toBeLessThan(0.1);
});

test.each(names)("a person can walk to each place of work of %s", (name) => {
  const bytes = readFileSync(join(models, `${name}.glb`));
  const { markers } = readModel(bytes);
  const walk = new Walk(
    trianglesOf(bytes, ["Body", "Roof", "Interior", "Yard"]),
    name in towers ? towers[name]!.floor + 3.6 : undefined,
  );
  const places = Object.entries(markers).filter(([place]) => /^(Door|Store|Work\d+)$/.test(place));
  const pool = pools[name];
  const goals = places.map(([place, [x, y, z]]) => {
    if (!pool?.places.includes(place)) return [place, [x, y, z]];
    expect(y).toBeLessThan(pool.water);
    return [place, [x, pool.water, z]];
  });
  expect(walk.unreachable(markers["Door"]!, Object.fromEntries(goals))).toEqual([]);
});

test.each(names.filter((name) => name in sleepers))("who sleeps in %s lies on the bed", (name) => {
  const bytes = readFileSync(join(models, `${name}.glb`));
  const places = trianglesOf(bytes, ["Body", "Interior"]);
  for (const [marker, place] of Object.entries(readModel(bytes).markers)) {
    if (!marker.startsWith("Bed")) continue;
    // A body sinks a little into the blanket.
    const top = topBelow(places, place[0], place[2], place[1] + 0.4);
    expect(top - place[1]).toBeWithin(-0.03, 0.17);
  }
});

test.each(roads)("the pieces of %s fit after each other in any order", (name) => {
  const bytes = readFileSync(join(models, `${name}.glb`));
  const { pieces, sources } = readModel(bytes);
  expect(sources).toBe(sourcesMark(sourcesOf(name)));
  expect(Object.keys(pieces).sort()).toEqual(["End", "Far", "Near1", "Near2", "Near3"]);
  expect(pieces["Far"]!.triangles).toBeLessThan(130);
  const edges = ["Near1", "Near2", "Near3"].flatMap((piece) => {
    expect(pieces[piece]!.triangles).toBeLessThan(1200);
    const values = trianglesOf(bytes, [piece]);
    return [0, 4].map((end) => {
      const points = new Set<string>();
      for (let i = 0; i < values.length; i += 3)
        if (Math.abs(values[i + 2]! - end) < 1e-4)
          points.add(`${values[i]!.toFixed(3)} ${values[i + 1]!.toFixed(3)}`);
      return [...points].sort();
    });
  });
  expect(edges[0]!.length).toBeGreaterThan(5);
  for (const edge of edges) expect(edge).toEqual(edges[0]!);
});

function sourcesOf(name: string): Record<string, string> {
  return Object.fromEntries(
    sourceFiles(art, name).map((file) => [file, readFileSync(join(art, file), "utf8")]),
  );
}

/** The site of a building stands where the building will stand, and never higher than it. */
function expectStages({ pieces }: Model): void {
  const [body, top] = [pieces["Body"]!, Math.max(pieces["Body"]!.high[1], pieces["Roof"]!.high[1])];
  for (const stage of ["Stage1", "Stage2", "Stage3"]) expect(pieces[stage]!.high[1]).toBeLessThan(top + 0.05);
  const last = pieces["Stage3"]!;
  for (const side of [0, 2] as const) {
    // The things of the yard come last, and the game draws the ground of the site.
    expect(last.high[side] - last.low[side]).toBeGreaterThan((body.high[side] - body.low[side]) * 0.55);
    expect(Math.abs(last.high[side] + last.low[side] - body.high[side] - body.low[side])).toBeLessThan(4);
  }
}

function expectParts(model: Model, name: string): void {
  const { pieces } = model;
  const rooms = withRooms.includes(name) ? ["Interior"] : [];
  const flame = withFire.includes(name) ? ["Flame"] : [];
  expect(Object.keys(pieces).sort()).toEqual([
    "Body",
    ...flame,
    ...rooms,
    "Roof",
    "Stage1",
    "Stage2",
    "Stage3",
    "Yard",
  ]);
  expect(pieces["Body"]!.triangles + pieces["Roof"]!.triangles).toBeLessThan(
    small.includes(name) ? 5000 : 12_000,
  );
  for (const part of ["Interior", "Stage1", "Stage2", "Stage3"])
    expect(pieces[part]?.triangles ?? 0).toBeLessThan(5000);
  expect(Object.values(pieces).every((piece) => piece.painted)).toBe(true);
  expect([model.materials, model.images]).toEqual([1, 0]);
}

function expectMarkers({ markers, pieces }: Model, name: string): void {
  const windows = Object.keys(markers).filter((marker) => marker.startsWith("Window"));
  expect(windows).toEqual(windows.map((_, i) => `Window${i + 1}`));
  const found = Object.keys(markers).filter((marker) => !windows.includes(marker));
  const works = found.filter((marker) => marker.startsWith("Work"));
  const beds = found.filter((marker) => marker.startsWith("Bed"));
  const goods = found.filter((marker) => stock.test(marker));
  const numbered = [
    "Mat",
    "Seat",
    "Stand",
    "Corner",
    "Fire",
    "YardFire",
    "Lamp",
    "RoomLamp",
    "Banner",
  ].flatMap((kind) => {
    const some = found.filter((marker) => marker.startsWith(kind));
    expect(some).toEqual(some.map((_, i) => `${kind}${i + 1}`));
    return some;
  });
  expect([0, 2]).toContain(numbered.filter((marker) => marker.startsWith("Corner")).length);
  // Each good has one first place, and the next ones say their turn: 2, 3 and so on. So the game never chooses between two.
  for (const places of Map.groupBy(goods, (marker) => marker.split("_")[0]).values()) {
    const turns = places.map((marker) => Number(/_then(\d)$/.exec(marker)?.[1] ?? 1)).sort();
    expect(turns).toEqual(places.map((_, index) => index + 1));
  }
  expect(works).toEqual(works.map((_, i) => `Work${i + 1}`));
  expect(works.length).toBeGreaterThan(0);
  if (name in people) expect(works.length).toBe(people[name]!);
  expect(beds.length).toBe(sleepers[name] ?? 0);
  const smoke = found.filter((marker) => marker === "Smoke");
  expect(found.sort()).toEqual([...beds, "Door", ...goods, ...numbered, ...smoke, "Store", ...works].sort());
  // The front looks to +Z, so people come from there.
  expect(markers["Door"]![2]).toBeGreaterThan(0);
  const { low, high } = pieces["Body"]!;
  for (const [marker, [x, y, z]] of Object.entries(markers)) {
    // The corners are the site and not a place in the model. The goods stay on the own ground, as `StockPlaceTests` says.
    if (/^(Corner|Smoke|Stock|Site|Fire|YardFire|Lamp|RoomLamp|Banner)/.test(marker)) continue;
    expect(x).toBeWithin(low[0] - 1, high[0] + 1);
    expect(z).toBeWithin(low[2] - 1, high[2] + 2);
    expect(y).toBeWithin(0, marker.startsWith("Window") ? 3 : (towers[name]?.floor ?? 2));
  }
}

function expectSize({ pieces }: Model, name: string): void {
  const { low, high } = pieces["Body"]!;
  // The ground is at zero. Stones can sink a little.
  expect(low[1]).toBeWithin(-0.1, 0.05);
  // People are 1.7 m tall: a roof is over their heads, and only a building of the list is a tower.
  const top = pieces["Roof"]!.high[1];
  expect(top).toBeWithin(2.5, towers[name]?.top ?? 10);
  for (const side of [0, 2] as const) {
    const [from, to] = [low[side], high[side]];
    expect(to - from).toBeWithin(3, 22);
    // The origin is in the middle, so the game can turn a building on its site.
    expect(Math.abs(from + to)).toBeLessThan(name === "temple" ? 3.5 : 3);
  }
}
