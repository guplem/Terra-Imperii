import { expect, test } from "bun:test";
import { existsSync, readFileSync } from "node:fs";
import { join } from "node:path";
import { outputs } from "../../../scripts/lib/showcase-item.ts";
import { showcase } from "../../../scripts/lib/showcase-list.ts";
import { readChecksums } from "../../../scripts/lib/site-media.ts";

const site = join(import.meta.dirname, "..", "..", "..", "site");
const read = (name: string) => readFileSync(join(site, name), "utf8");
// The comment at the top has examples.
const page = read("index.html").replace(/<!--.*?-->/gs, "");

test("each text of the page has a Spanish one, and no Spanish text is lost", () => {
  const holder: { spanish: Record<string, string> } = { spanish: {} };
  new Function("window", read("spanish.js"))(holder);
  const used = [...page.matchAll(/data-(?:t|alt|label)="([^"]+)"/g)].map((match) => match[1] ?? "");
  const ofScript = [
    "page.title",
    "page.about",
    "soon",
    "play",
    "loop.stop",
    "loop.move",
    "copied",
    "not-copied",
  ];
  expect(Object.keys(holder.spanish).sort()).toEqual([...new Set([...used, ...ofScript])].sort());
});

// A video is not in the repository. The workflow downloads each one of media.json before it publishes the page.
const videos = Object.keys(readChecksums(site)).map((file) => `media/${file}`);

test("the page loads only its own files, and they exist", () => {
  const loaded = [...page.matchAll(/(?:src|poster|data-loop)="([^"]+)"|<link[^>]*href="([^"]+)"/g)].map(
    (match) => match[1] ?? match[2] ?? "",
  );
  expect(loaded.length).toBeGreaterThan(8);
  expect(loaded.filter((file) => !videos.includes(file) && !existsSync(join(site, file)))).toEqual([]);
});

test("each feature of the showcase has a lazy picture, a title and a text", () => {
  const features = page.match(/<article class="feature">.*?<\/article>/gs) ?? [];
  expect(features.length).toBeGreaterThan(0);
  for (const feature of features) {
    expect(feature).toMatch(/<img[^>]*loading="lazy"/);
    expect(feature).toMatch(/<h3 data-t=/);
    expect(feature).toMatch(/<p data-t=/);
    // The picture is the first moment of its loop.
    const loop = /data-loop="(media\/[^"]+)\.mp4"/.exec(feature)?.[1];
    if (loop !== undefined) expect(feature).toContain(`src="${loop}.webp"`);
  }
});

test("one command makes every picture and video that the page and the README show", () => {
  const made = showcase.flatMap(outputs).map(({ file }) => file);
  const readme = readFileSync(join(site, "..", "README.md"), "utf8");
  const shown = [page, readme, read("page.js")].flatMap(
    (text) => text.match(/(?<=media\/)[\w-]+\.(?:webp|jpg|mp4)/g) ?? [],
  );
  expect([...new Set(shown)].filter((file) => !made.includes(file))).toEqual([]);
  expect(made.filter((file) => file.endsWith(".mp4")).sort()).toEqual(
    videos.map((path) => path.slice(6)).sort(),
  );
});

// page.js loads the picture of an element with data-picture from a file that has the language in its name.
test("each picture that follows the language has a file for both languages", () => {
  const followed = [...page.matchAll(/data-picture="([^"]+)"/g)].map((match) => match[1] ?? "");
  expect(followed.length).toBeGreaterThan(0);
  const files = followed.flatMap((name) => ["en", "es"].map((language) => `media/${name}-${language}.webp`));
  expect(files.filter((file) => !existsSync(join(site, file)))).toEqual([]);
});
