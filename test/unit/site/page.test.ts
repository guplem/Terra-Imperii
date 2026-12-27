import { expect, test } from "bun:test";
import { readdirSync, readFileSync } from "node:fs";
import { join } from "node:path";
import { outputs } from "../../../scripts/lib/showcase-item.ts";
import { showcase } from "../../../scripts/lib/showcase-list.ts";
import films from "../../../site/media.json";

const site = join(import.meta.dirname, "..", "..", "..", "site");
const read = (file: string) => readFileSync(join(site, file), "utf8");
const page = read("index.html");
const script = read("page.js");
const all = (pattern: RegExp, text = page) => [...text.matchAll(pattern)].map((match) => match[1] ?? "");
const themes = page.split('<article class="theme').slice(1);

function spanish(): Record<string, string> {
  const window: { spanish: Record<string, string> } = { spanish: {} };
  new Function("window", read("spanish.js"))(window);
  return window.spanish;
}

test("each text of the page has a Spanish one, and no Spanish text is left over", () => {
  const ofScript = all(/^ {4}"?([\w.-]+)"?: "/gm, script.slice(0, script.indexOf("const root")));
  const keys = [...all(/data-(?:t|alt|label)="([^"]+)"/g), ...ofScript, "page.title", "page.about"];
  expect(Object.keys(spanish()).sort()).toEqual([...new Set(keys)].sort());
});

test("the page tells few themes, and each one has a picture with a short line", () => {
  expect(themes.length).toBeGreaterThan(0);
  expect(themes.length).toBeLessThanOrEqual(12);
  for (const theme of themes) {
    const lines = all(/<figcaption data-t="([^"]+)"/g, theme);
    expect(lines.length).toBeGreaterThan(0);
    expect(lines.length).toBeLessThanOrEqual(5);
    for (const line of lines) expect(spanish()[line]!.length).toBeLessThan(90);
  }
});

test("each picture and film of a theme comes from the list of the showcase", () => {
  const made = new Set(showcase.flatMap((item) => outputs(item).map(({ file }) => file)));
  const shown = all(/(?:src|data-loop|poster)="media\/([^"]+)"/g, page.slice(page.indexOf("<header")));
  expect(shown.filter((file) => file !== "mark.png" && !made.has(file))).toEqual([]);
});

test("no picture and no film stays when its entry of the showcase is gone", () => {
  const made = new Set(showcase.flatMap((item) => outputs(item).map(({ file }) => file)));
  const kept = [
    ...readdirSync(join(site, "media")).filter((file) => file.endsWith(".webp")),
    ...Object.keys(films),
  ];
  expect(kept.filter((file) => !made.has(file))).toEqual([]);
});

test("the film behind the title has no control, and the others have theirs inside their frame", () => {
  const header = page.slice(page.indexOf('<header class="hero"'), page.indexOf("</header>"));
  expect(all(/<button[^>]*data-(\w+)=/g, header)).toEqual(["language", "language"]);
  expect(script).toContain('make("button", "touch", frame)');
});
