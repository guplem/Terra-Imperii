import { expect, test } from "bun:test";
import { existsSync, readFileSync, statSync } from "node:fs";
import { join } from "node:path";

const root = join(import.meta.dirname, "..", "..", "..");
const read = (path: string) => readFileSync(join(root, path), "utf8");
const style = read("site/style.css");
const value = (name: string) => new RegExp(`--${name}: (#[0-9a-f]{6});`).exec(style)?.[1] ?? "none";

// The name on the page, and the name in the palette of Rome.
const colors = {
  marble: "Ground",
  "marble-shade": "GroundShade",
  bronze: "Border",
  "bronze-light": "BorderLight",
  "bronze-dark": "BorderDark",
  terracotta: "Band",
  "terracotta-dark": "BandDark",
  ink: "Ink",
  "soft-ink": "SoftInk",
  stone: "ButtonLight",
  active: "ButtonActive",
  paper: "Field",
};

test("the page has the colors of the game", () => {
  const rome = read("src/Play/Civilizations/Rome.cs");
  const ofGame = Object.entries(colors).map(([name, key]) => [
    name,
    `#${new RegExp(`\\b${key} = "([0-9a-f]{6})"`).exec(rome)?.[1]}`,
  ]);
  expect(Object.keys(colors).map((name) => [name, value(name)])).toEqual(ofGame);
});

test("the page has the letters of the game, small enough for a slow line, with their licenses", () => {
  const files = [...style.matchAll(/url\("(letters\/[^"]+)"\)/g)].map((match) => match[1] ?? "");
  expect(files.length).toBe(2);
  for (const file of files) expect(statSync(join(root, "site", file)).size).toBeLessThan(60_000);
  for (const name of ["AlegreyaSans-OFL.txt", "CormorantGaramond-OFL.txt"]) {
    expect(existsSync(join(root, "site/letters", name))).toBe(true);
  }
  expect(read("site/index.html")).toContain("font-src 'self'");
});

/** How far apart two colors are, as the rules for easy reading measure it. */
function contrast(one: string, two: string): number {
  const light = (color: string) => {
    const [red = 0, green = 0, blue = 0] = [1, 3, 5].map((at) => {
      const part = Number.parseInt(color.slice(at, at + 2), 16) / 255;
      return part <= 0.04045 ? part / 12.92 : ((part + 0.055) / 1.055) ** 2.4;
    });
    return 0.2126 * red + 0.7152 * green + 0.0722 * blue;
  };
  const [low = 0, high = 0] = [light(one), light(two)].sort((a, b) => a - b);
  return (high + 0.05) / (low + 0.05);
}

test("each text of the page is easy to read on its ground", () => {
  const pairs = [
    ["ink", "marble-shade"],
    ["soft-ink", "marble-shade"],
    ["terracotta-dark", "marble-shade"],
    ["ink", "active"],
    ["paper", "terracotta"],
    ["marble", "night"],
  ];
  for (const [text = "", ground = ""] of pairs) {
    expect([text, ground, contrast(value(text), value(ground)) >= 4.5]).toEqual([text, ground, true]);
  }
});
