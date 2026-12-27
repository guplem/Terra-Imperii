import { expect, test } from "bun:test";
import { readdirSync, readFileSync } from "node:fs";
import { join } from "node:path";

const source = join(import.meta.dirname, "..", "..", "..", "src");
const models = join(source, "Game", "Animals", "Models");

interface Gltf {
  readonly nodes: { name: string; mesh?: number; extras?: { clips?: string } }[];
  readonly meshes: { primitives: { indices: number }[] }[];
  readonly accessors: { count: number }[];
  readonly animations: { name: string }[];
}

function readGltf(name: string): Gltf {
  const file = readFileSync(join(models, name));
  return JSON.parse(file.subarray(20, 20 + file.readUInt32LE(12)).toString("utf8")) as Gltf;
}

const files = readdirSync(models).filter((name) => name.endsWith(".glb"));
const acts = [
  .../enum Act\b[^{]*{([^}]*)}/
    .exec(readFileSync(join(source, "Play", "Life", "Habit.cs"), "utf8"))![1]!
    .matchAll(/^\s*([A-Z]\w*)/gm),
].map((match) => match[1]!);

// A wild animal does not need the movements of a pet, and a dog does not wash itself. An animal that works never runs. Nobody
// hunts the animals of a farm, so they never fall.
const WILD = acts.slice(0, acts.indexOf("Trot"));
const TAME = WILD.filter((act) => act !== "Fall");
const SHEEP = ["ram.glb", "ewe.glb", "lamb.glb"];
const WAYS = ["Walk", "Trot", "Gallop", "LieDown", "Rest", "StandUp"];
const DOG = ["Stand", ...WAYS, "SitDown", "Sit", "GetUp", "Greet", "Bark"];
const CAT = [...DOG.filter((act) => act !== "Bark"), "Wash", "Creep", "Jump"];
const WORKING = TAME.filter((act) => act !== "Gallop" && act !== "Leap");

function actsOf(name: string): string[] {
  if (name === "ox.glb" || name === "donkey.glb") {
    return WORKING;
  }
  if (SHEEP.includes(name)) {
    return TAME;
  }
  return name === "cat.glb" ? CAT : name.endsWith("dog.glb") ? DOG : WILD;
}

test.each(files)("%s has a movement for each thing that it does", (name) => {
  const file = readGltf(name);
  const facts = file.nodes.find((node) => node.extras?.clips !== undefined)!.extras!;
  expect(file.animations.map((clip) => clip.name).sort()).toEqual(actsOf(name).sort());
  expect(Object.keys(JSON.parse(facts.clips!) as object).sort()).toEqual(actsOf(name).sort());
});

function trianglesOf(name: string): number[] {
  const file = readGltf(name);
  return [0, 1, 2, 3].map((level) => {
    const node = file.nodes.find((one) => one.mesh !== undefined && one.name.endsWith(`${level}`))!;
    return file.accessors[file.meshes[node.mesh!]!.primitives[0]!.indices]!.count / 3;
  });
}

test.each(["ox.glb", "donkey.glb"])("%s is not heavier than a doe", (name) => {
  const doe = trianglesOf("doe.glb");
  for (const [level, triangles] of trianglesOf(name).entries()) {
    expect(triangles).toBeLessThanOrEqual(doe[level]!);
  }
});

test.each(files)("%s is not heavier than a person", (name) => {
  const triangles = trianglesOf(name);
  for (const [level, most] of [5200, 2100, 700, 350].entries()) {
    expect(triangles[level]).toBeLessThanOrEqual(most);
  }
});
