import { expect, test } from "bun:test";
import { Glob } from "bun";

// These are not things of the world. They are the sky, signs for the player that must stay clear, or a part of a menu.
const outside = [
  "World/sky",
  "Play/area",
  "Play/mark",
  "Play/goal",
  "Moments/pulse",
  "Buildings/ghost",
  "Saves/round",
  "Saves/behind_page",
  "Saves/unknown_land",
  "Curtains/cloth",
  "Interface/gray",
];
// Small things that show only from very near, where the mist is too thin to see.
const near = ["Life/snowflake", "Life/splash", "Goods/steam"];

test("every thing of the world stands in the mist", async () => {
  const clear: string[] = [];
  for (const path of new Glob("**/*.gdshader").scanSync("src/Game")) {
    const name = path.replaceAll("\\", "/").replace(".gdshader", "");
    if (name.startsWith(".") || [...outside, ...near].includes(name)) continue;
    let text = await Bun.file(`src/Game/${path}`).text();
    // Two shaders of one look share their body in one of these files.
    for (const body of [
      "Land/foliage.gdshaderinc",
      "Land/terrain.gdshaderinc",
      "People/people.gdshaderinc",
      "Animals/animal.gdshaderinc",
      "Life/creature.gdshaderinc",
      "People/thing.gdshaderinc",
    ]) {
      if (text.includes(`${body.split("/")[1]}"`)) text += await Bun.file(`src/Game/${body}`).text();
    }
    if (!/air_at\(|mist_at\(/.test(text)) clear.push(name);
  }
  expect(clear).toEqual([]);
});

test("a color that leaves its range gives no flash of light", async () => {
  // At the border of a triangle smaller than a pixel, the card continues a color past its corners. Far below zero, `pow`
  // has no answer, and far over one, the light is huge. In both cases the glow draws a white ball for one picture.
  const text = await Bun.file("src/Game/Land/common.gdshaderinc").text();
  const body = /vec3 painted\(vec3 (\w+)\) \{\n([^}]*)\}/.exec(text);
  expect(body?.[2]).toMatch(new RegExp(`^\\s*${body?.[1]} = clamp\\(${body?.[1]}, 0\\.0, 1\\.0\\);`));
});

test("the wind never makes a plant longer when it is short and wide", async () => {
  // Grass that grows again has a small height and nearly its full width. One scale for all three axes multiplied the wind
  // by a hundred there, so the stalks lay as long stripes on the ground.
  const text = await Bun.file("src/Game/Land/foliage.gdshaderinc").text();
  const formula = /VERTEX \+= sway_of\(MODEL_MATRIX, push\);/.test(text)
    ? /vec3 sway_of\(mat4 (\w+), vec3 (\w+)\) \{([^}]*)\}/.exec(text)?.[3]
    : undefined;
  // Each axis has its own size, and a short plant moves less.
  expect(formula).toContain(
    "vec3 size = vec3(dot(model[0].xyz, model[0].xyz), dot(model[1].xyz, model[1].xyz), dot(model[2].xyz, model[2].xyz));",
  );
  expect(formula).toContain("push * mat3(model) / max(size, vec3(0.000001))");
  expect(formula).toContain("min(1.0, sqrt(size.y / max(size.x, 0.000001)))");
});
