import { expect, test } from "bun:test";
import { mkdirSync, mkdtempSync, readFileSync, rmSync } from "node:fs";
import { tmpdir } from "node:os";
import { join } from "node:path";
import { lengthOf, outputs } from "../../../scripts/lib/showcase-item.ts";
import { showcase } from "../../../scripts/lib/showcase-list.ts";
import { change, contrast } from "../../../scripts/lib/showcase-look.ts";
import { refusal } from "../../../scripts/lib/showcase-publish.ts";
import {
  gameWords,
  joinWords,
  loopWords,
  pictureWords,
  trailerWords,
} from "../../../scripts/lib/showcase-steps.ts";
import { assetName, checksum, downloadMedia, writeChecksums } from "../../../scripts/lib/site-media.ts";

test("a small noise is no change for the eye, and another picture is", () => {
  const before = new Uint8Array([10, 100, 200, 250]);
  expect(change(before, new Uint8Array([14, 95, 205, 245]))).toBe(0);
  expect(change(before, new Uint8Array([10, 180, 200, 250]))).toBe(0.25);
  expect(change(before, new Uint8Array([10, 100]))).toBe(1);
});

test("a picture of one color is empty", () => {
  expect(contrast(new Uint8Array(100).fill(40))).toBe(0);
  expect(contrast(new Uint8Array([0, 255, 0, 255]))).toBeGreaterThan(100);
});

test("a loop takes the end of the video, and refuses a video that is too short", () => {
  const loop = showcase.find(({ name }) => name === "family")!;
  const words = loopWords(loop, "game.avi", 20, "family.mp4");
  expect(Number(words[words.indexOf("-ss") + 1])).toBeCloseTo(20 - loop.video!.seconds - 0.83, 1);
  expect(() => loopWords(loop, "game.avi", 5, "family.mp4")).toThrow("too short");
});

test("the clips of a loop follow each other, and each one is the end of its game", () => {
  const clips = [
    { file: "field.avi", length: 20, seconds: 4, options: [], steps: [] },
    { file: "mill.avi", length: 9, seconds: 4, options: [], steps: [] },
    { file: "oven.avi", length: 9, seconds: 4, options: [], steps: [] },
  ];
  const words = joinWords(clips, "bread.mkv").join(" ");
  expect(words).toContain("-ss 15.967 -t 4 -i field.avi -ss 4.967 -t 4 -i mill.avi");
  expect(words).toContain("offset=3.400[film1]");
  expect(words).toContain("offset=6.800[film2]");
  expect(lengthOf(clips)).toBeCloseTo(10.8);
  expect(() => joinWords([{ ...clips[0]!, length: 3 }], "bread.mkv")).toThrow("too short");
});

test("the clips of each loop are long enough for the film and its soft start", () => {
  const loops = showcase.filter(({ clips }) => clips !== undefined);
  expect(loops.length).toBeGreaterThan(3);
  for (const item of loops)
    expect(() => loopWords(item, "joined.mkv", lengthOf(item.clips!), "a.mp4")).not.toThrow();
});

test("an entry of the middle films a larger picture and cuts it to the size of the page", () => {
  const land = { ...showcase.find(({ name }) => name === "land")!, isMiddle: true };
  expect(gameWords(land, "game.avi", "robot.txt", undefined)).toContain("--size=1920x1080");
  expect(pictureWords(land, "game.avi", 3, "land.webp").join(" ")).toContain("crop=1280:720,scale=1280");
  expect(loopWords(land, "game.avi", 20, "land.mp4").join(" ")).toContain("[0:v]crop=1280:720,fps");
});

test("the film of the first screen is large, and a phone gets only the part that it shows", () => {
  const hero = showcase.find(({ name }) => name === "hero")!;
  expect(gameWords(hero, "game.avi", "robot.txt", undefined)).toContain("--size=1920x1080");
  expect(loopWords(hero, "game.avi", 20, "hero.mp4").join(" ")).toContain("scale=1920:1080");
  expect(loopWords(hero, "game.avi", 20, "hero-phone.mp4", true).join(" ")).toContain("crop=720:1080");
  expect(outputs(hero).map(({ file }) => file)).toContain("hero-phone.mp4");
});

test("the scenes of the trailer lie over the trip, and nobody sees the trip between two of them", () => {
  const trailer = showcase.find(({ kind }) => kind === "trailer")!;
  const scenes = [
    { file: "bridge.avi", length: 20, at: 24, seconds: 5 },
    { file: "flock.avi", length: 9, at: 28.5, seconds: 5 },
  ];
  const words = trailerWords(trailer, "trip.avi", "trailer.mp4", scenes);
  const filter = words[words.indexOf("-filter_complex") + 1]!;
  // Each scene is the end of its game.
  expect(words.join(" ")).toContain("-ss 14.967 -i bridge.avi -ss 3.967 -i flock.avi");
  // The second one comes over the first one, so only the last one goes away softly.
  expect(filter.match(/fade=t=in/g)).toHaveLength(2);
  expect(filter.match(/fade=t=out/g)).toHaveLength(1);
  // The sound is the one of the trip.
  expect(words.join(" ")).toContain("-map 0:a");
  expect(() => trailerWords(trailer, "trip.avi", "t.mp4", [{ ...scenes[0]!, length: 4 }])).toThrow(
    "too short",
  );
});

test("only a clean copy of main can publish, after a sheet", () => {
  const good = { isInMain: true, changed: ["site/media/day.webp", "site/media.json"], hasSheet: true };
  expect(refusal(good)).toBeNull();
  expect(refusal({ ...good, hasSheet: false })).toContain("sheet");
  expect(refusal({ ...good, isInMain: false })).toContain("not in origin/main");
  expect(refusal({ ...good, changed: ["site/index.html"] })).toContain("site/index.html");
});

test("the page gets exactly the videos of its commit", async () => {
  const site = mkdtempSync(join(tmpdir(), "terra-site-"));
  try {
    mkdirSync(join(site, "media"));
    const video = new TextEncoder().encode("video");
    writeChecksums(site, { "day.mp4": checksum(video) });
    await expect(downloadMedia(site, async () => new Uint8Array([1]))).rejects.toThrow("checksum");
    const asked: string[] = [];
    const download = async (name: string) => (asked.push(name), video);
    expect(await downloadMedia(site, download)).toEqual(["day.mp4"]);
    expect(await downloadMedia(site, download)).toEqual([]);
    expect(asked).toEqual([assetName("day.mp4", checksum(video))]);
    expect(readFileSync(join(site, "media", "day.mp4"), "utf8")).toBe("video");
  } finally {
    rmSync(site, { recursive: true, force: true });
  }
});
