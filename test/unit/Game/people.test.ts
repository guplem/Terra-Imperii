import { expect, test } from "bun:test";
import { readFileSync } from "node:fs";
import { join } from "node:path";

const people = join(import.meta.dirname, "..", "..", "..", "src", "Game", "People");

interface Gltf {
  readonly bytes: Buffer;
  readonly nodes: {
    name: string;
    mesh?: number;
    extras?: { clips?: string; options?: string; armor?: string };
  }[];
  readonly meshes: { primitives: { indices: number; attributes: { POSITION: number } }[] }[];
  readonly accessors: { count: number; bufferView: number; byteOffset?: number; componentType: number }[];
  readonly bufferViews: { byteOffset?: number; byteStride?: number }[];
  readonly animations?: { name: string }[];
}

function readGltf(name: string): Gltf {
  const file = readFileSync(join(people, "Models", name));
  const end = 20 + file.readUInt32LE(12);
  const facts = JSON.parse(file.subarray(20, end).toString("utf8")) as Omit<Gltf, "bytes">;
  return { ...facts, bytes: file.subarray(end + 8) };
}

function namesOf(file: string, list: string): string[] {
  const code = readFileSync(join(people, file), "utf8");
  const body = new RegExp(`enum ${list}\\b[^{]*{([^}]*)}`).exec(code)![1]!;
  return [...body.matchAll(/^\s*([A-Z]\w*)/gm)].map((match) => match[1]!);
}

const body = readGltf("people.glb");
const facts = body.nodes.find((node) => node.extras?.clips !== undefined)!.extras!;
const optionsOf = (file: Gltf): Record<string, string[]> =>
  JSON.parse(file.nodes.find((node) => node.extras?.options !== undefined)!.extras!.options!) as Record<
    string,
    string[]
  >;
const armor = JSON.parse(facts.armor!) as Record<string, string[]>;
// The Romans and the other peoples. Each file has the same six figures.
const peoples = ["people", "egypt", "greece", "carthage"].map((name) => ({
  name,
  file: name === "people" ? body : readGltf(`${name}.glb`),
}));

function trianglesOf(name: string, file = body): number {
  const node = file.nodes.find((one) => one.name === name)!;
  return file.meshes[node.mesh!]!.primitives.reduce(
    (sum, part) => sum + file.accessors[part.indices]!.count / 3,
    0,
  );
}

const chosenByCrowd = [
  "IdleTool",
  "WalkTool",
  "HoldArms",
  "HoldShoulder",
  "CarryArms",
  "CarryShoulder",
  "ShieldArm",
  "BriskWalk",
  "BriskWalkTool",
  "BriskCarryShoulder",
  "BriskCarryArms",
  "BriskPull",
  "BriskLead",
];

test("each move of the game has its animation", () => {
  const clips = JSON.parse(facts.clips!) as Record<string, { kind?: string }>;
  const names = Object.keys(clips).sort();
  expect(body.animations!.map((animation) => animation.name).sort()).toEqual(names);
  const kinds = [...new Set(names.map((name) => clips[name]!.kind ?? name))];
  // A spear or a bow has its own arms in some moves of combat. The crowd finds them by the end of the name.
  const moves = namesOf("PersonView.cs", "Move");
  const armed = kinds.filter((name) => !moves.includes(name) && /(Spear|Bow)$/.test(name));
  for (const name of armed) expect(moves).toContain(name.replace(/(Spear|Bow)$/, ""));
  expect(kinds.sort()).toEqual([...moves, ...chosenByCrowd, ...armed].sort());
});

// `Manners.cs` says which people use which version. Each version exists, and somebody uses it.
test("each kind of person has each of its own animations", () => {
  const code = readFileSync(join(people, "Manners.cs"), "utf8");
  const manners = [...code.matchAll(/new\("(\w+)", "(\w+)", [\d.]+f?\)/g)].map(([, walk, rest]) => [
    walk!,
    rest!,
  ]);
  const versions = Object.values(JSON.parse(facts.clips!) as Record<string, { kind?: string; who?: string }>)
    .filter((clip) => clip.who !== undefined)
    .map((clip) => `${clip.kind} ${clip.who}`);
  const wanted = manners.flatMap(([walk, rest]) => [
    ...["Walk", "WalkTool", "CarryShoulder", "CarryArms", "Pull", "Lead"].flatMap((kind) => [
      `${kind} ${walk}`,
      `Brisk${kind} ${walk}`,
    ]),
    ...[
      "Idle",
      "IdleFold",
      "Talk",
      "Sit",
      "IdleTool",
      "HoldArms",
      "HoldShoulder",
      "HoldPoles",
      "HoldRope",
      "Run",
      "Swim",
    ].map((kind) => `${kind} ${rest}`),
  ]);
  expect(versions.sort()).toEqual([...new Set(wanted)].sort());
});

// The build measures the hit on the poses. The effects of the game wait for a whole number of `Progress`.
test("a tool hits at the start of its animation", () => {
  const clips = JSON.parse(facts.clips!) as Record<string, { hit?: number }>;
  for (const name of ["Chop", "DigStone", "Shovel", "Hammer", "Hoe"]) {
    const { hit } = clips[name]!;
    expect(hit).toBeDefined();
    expect(Math.min(hit!, 1 - hit!)).toBeLessThan(0.035);
  }
});

test("the rules and the animations have the same times for each attack", () => {
  const code = readFileSync(join(people, "..", "..", "Sim", "Combat", "AttackTimes.cs"), "utf8");
  const table: Record<string, number[]> = {};
  for (const [, attacks, times] of code.matchAll(
    /^\s*(Attack\.\w+(?: or Attack\.\w+)*) => new\(([\d, ]+)\)/gm,
  )) {
    for (const attack of attacks!.split(" or ")) table[attack.slice(7)] = times!.split(",").map(Number);
  }
  const clips = JSON.parse(facts.clips!) as Record<
    string,
    { times?: number[]; stride: number; milliseconds?: number }
  >;
  const drawn = Object.entries(clips).flatMap(([name, { times }]) => (times ? [[name, times]] : []));
  expect(drawn.length).toBe(9);
  // The rules know the sling, and its animation comes with the screen of combat.
  const { Sling, ...animated } = table;
  expect(Sling).toBeDefined();
  expect(Object.fromEntries(drawn)).toEqual(animated);
  const dodge = Number(/DodgeMillimetres = (\d+)/.exec(code)![1]);
  const seconds = Number(/DodgeMilliseconds = (\d+)/.exec(code)![1]);
  for (const end of ["Front", "Back", "Left", "Right"]) {
    expect(clips[`Dodge${end}`]!.stride * 1000).toBe(dodge);
    expect(clips[`Dodge${end}`]!.milliseconds).toBe(seconds);
  }
});

test("the bow bends in the game as in the art scripts", () => {
  const art = readFileSync(join(people, "..", "..", "..", "art", "people", "bodies", "weapons.py"), "utf8");
  const game = readFileSync(join(people, "Gear.cs"), "utf8");
  const [, brace] = /^BOW, BRACE = [\d.]+, ([\d.]+)/m.exec(art)!;
  const [, tip] = /^TIP = ([\d.]+)/m.exec(art)!;
  const [, pull, deeper, lower] = /^FULL_PULL, DEEPER, LOWER = ([\d.]+), ([\d.]+), ([\d.]+)/m.exec(art)!;
  const wanted = { Brace: brace, BowTip: tip, FullPull: pull, Deeper: deeper, Lower: lower };
  for (const [name, value] of Object.entries(wanted))
    expect(Number(new RegExp(`float ${name} = ([\\d.]+)f`).exec(game)![1])).toBe(Number(value));
});

test("each tool and each load has its model", () => {
  const models = readGltf("tools.glb").nodes.map((node) => node.name);
  const wanted = [
    ...namesOf("PersonView.cs", "Tool"),
    ...namesOf("PersonView.cs", "Load"),
    ...namesOf("PersonView.cs", "LeftHand"),
    "String",
  ];
  // A long thing, such as a log of a bridge, moves with its own place and is no model of the crowd.
  expect(models.sort()).toEqual(wanted.filter((name) => name !== "None" && !name.startsWith("Long")).sort());
});

test("the game knows each figure and each option of the models", () => {
  const wear = namesOf("Look.cs", "Wear");
  for (const { file } of peoples) {
    const options = optionsOf(file);
    expect(Object.keys(options)).toEqual(namesOf("Look.cs", "Figure"));
    for (const option of Object.values(options).flat()) expect(wear).toContain(option);
  }
  for (const piece of Object.values(armor).flat()) expect(wear).toContain(piece);
});

// All the options count, because the graphics card reads the hidden ones too.
test.each([5800, 1700, 700, 250, 120])("level %# of each figure has less than %d triangles", (limit) => {
  const level = [5800, 1700, 700, 250, 120].indexOf(limit);
  for (const { file } of peoples) {
    for (const figure of Object.keys(optionsOf(file))) {
      expect(trianglesOf(`${figure}${level}`, file)).toBeLessThan(limit);
    }
  }
});

test.each([2000, 1050, 420, 200])("level %# of the armor has less than %d triangles", (limit) => {
  const level = [2000, 1050, 420, 200].indexOf(limit);
  expect(Object.keys(armor)).toEqual(["Man", "Woman", "OldMan", "OldWoman"]);
  for (const figure of Object.keys(armor)) expect(trianglesOf(`${figure}Armor${level}`)).toBeLessThan(limit);
});

/** The lowest and the highest point of each triangle. */
function heightsOf(file: Gltf, name: string): [number, number][] {
  const start = (index: number): number =>
    (file.bufferViews[file.accessors[index]!.bufferView]!.byteOffset ?? 0) +
    (file.accessors[index]!.byteOffset ?? 0);
  const mesh = file.meshes[file.nodes.find((one) => one.name === name)!.mesh!]!;
  return mesh.primitives.flatMap(({ indices, attributes }) => {
    const { count, componentType } = file.accessors[indices]!;
    const step = file.bufferViews[file.accessors[attributes.POSITION]!.bufferView]!.byteStride ?? 12;
    const heights = Array.from({ length: count }, (_, i) => {
      const point =
        componentType === 5125
          ? file.bytes.readUInt32LE(start(indices) + i * 4)
          : file.bytes.readUInt16LE(start(indices) + i * 2);
      return file.bytes.readFloatLE(start(attributes.POSITION) + point * step + 4);
    });
    return Array.from({ length: count / 3 }, (_, i): [number, number] => {
      const corners = heights.slice(i * 3, i * 3 + 3);
      return [Math.min(...corners), Math.max(...corners)];
    });
  });
}

// From far a figure has few points, so a leg with only one row of them is not there at all. A gap of a hand is too small to see there.
test("no figure has a large gap between the ground and the head, at each level and in the shadow", () => {
  const gaps: string[] = [];
  for (const { name, file } of peoples) {
    for (const figure of Object.keys(optionsOf(file))) {
      for (const level of [0, 1, 2, 3, 4]) {
        let top = 0.12;
        for (const [low, high] of heightsOf(file, `${figure}${level}`).sort((a, b) => a[0] - b[0])) {
          if (low > top + 0.08)
            gaps.push(`${name} ${figure}${level}: ${top.toFixed(2)} to ${low.toFixed(2)}`);
          top = Math.max(top, high);
        }
      }
    }
  }
  expect(gaps).toEqual([]);
});
