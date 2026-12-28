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
const near = ["Life/snowflake", "Life/splash"];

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
