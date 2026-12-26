// `bun run showcase [name...]`: makes the pictures and the videos of the web page and the README again, from the game.
// The list is in scripts/lib/showcase-list.ts. A file that looks the same as before stays as it was.
//
// Then open `captures/showcase/sheet.jpg`: it shows each file before and after. Always look at it, because a script cannot
// see if a person stands in front of the camera. When all is good, run `bun run showcase --publish`.
// It needs ffmpeg and a graphics card.
import { copyFileSync, existsSync, mkdirSync, mkdtempSync, rmSync, statSync, writeFileSync } from "node:fs";
import { tmpdir } from "node:os";
import { basename, join } from "node:path";
import { importAssets } from "./lib/import-assets.ts";
import { outputs, type Clip, type Item } from "./lib/showcase-item.ts";
import { showcase } from "./lib/showcase-list.ts";
import { change, contrast, ffmpeg, look, secondsOf } from "./lib/showcase-look.ts";
import { drawSheet, type Made } from "./lib/showcase-sheet.ts";
import { publish } from "./lib/showcase-publish.ts";
import {
  gameWords,
  joinWords,
  loopWords,
  pictureWords,
  shareWords,
  trailerWords,
  type FilmedScene,
} from "./lib/showcase-steps.ts";
import { checksum, downloadMedia, readChecksums, writeChecksums } from "./lib/site-media.ts";
import { outOfSight, programPath, toolEnvironment } from "./lib/tools.ts";

const root = join(import.meta.dirname, "..");
const site = join(root, "site");
const media = join(site, "media");
const project = join(root, "src", "Game");
const results = join(root, "captures", "showcase");
const mostSeconds = 1800;
const leastContrast = 8;
const posterOfTrailer = 46; // seconds: the town at dusk
// Two runs of the same game are almost equal. A new mist changes about 9 of 100 points, so the limit is far below that.
const leastChange = 0.02;

const names = process.argv.slice(2);
if (names.includes("--publish")) {
  await publish(root, results);
  process.exit(0);
}
const unknown = names.find((name) => !showcase.some((item) => item.name === name));
if (unknown !== undefined) {
  fail(`There is no "${unknown}". Choose from: ${showcase.map((item) => item.name).join(", ")}.`);
}
for (const program of ["ffmpeg", "ffprobe"]) {
  if (Bun.which(program) === null)
    fail(`The showcase needs the program ${program}. Install it, and try again.`);
}

function fail(why: string): never {
  console.error(why);
  process.exit(1);
}

const env = toolEnvironment();
const build = Bun.spawnSync([programPath("dotnet"), "build", project, "-v", "quiet"], { env });
if (build.exitCode !== 0) fail(build.stdout.toString() + build.stderr.toString());
importAssets();
const godot = outOfSight(programPath("godot"));
await downloadMedia(site).catch((error: unknown) =>
  console.warn(`WARNING: an old video is missing. ${error}`),
);

const work = mkdtempSync(join(tmpdir(), "terra-showcase-"));
rmSync(results, { recursive: true, force: true });
mkdirSync(results, { recursive: true });

// It ends with the first program, so its last words do not matter.
function startGuest(item: Item): Bun.Subprocess | undefined {
  if (item.guest === undefined) return undefined;
  const script = join(work, `${item.name}-guest.txt`);
  writeFileSync(script, item.guest.steps.join("\n"));
  const words = ["--audio-driver", "Dummy", "--path", project, "--", `--robot=${script}`];
  return Bun.spawn([...godot, ...words, "--size=640x360", ...item.guest.options], {
    env,
    stdout: "ignore",
    stderr: "ignore",
  });
}

function film(item: Item, language?: string): string {
  const id = language === undefined ? item.name : `${item.name}-${language}`;
  const [movie, script] = [join(work, `${id}.avi`), join(work, `${id}.txt`)];
  writeFileSync(script, item.steps.join("\n"));
  const words = gameWords(item, movie, script, language);
  const guest = startGuest(item);
  const game = Bun.spawnSync([...godot, "--path", project, ...words], { env, timeout: mostSeconds * 1000 });
  guest?.kill();
  const output = game.stdout.toString() + game.stderr.toString();
  const isDone = game.exitCode === 0 && (item.kind === "trailer" || output.includes("ROBOT done"));
  if (!isDone || !existsSync(movie)) throw new Error(`The game failed.\n${output.slice(-2500)}`);
  return movie;
}

/** The games of the short scenes in the trailer. They have the size of the trip. */
function filmScenes(item: Item): FilmedScene[] {
  return (item.scenes ?? []).map(({ at, seconds, options, steps }, i) => {
    const file = film({
      ...item,
      ...{ name: `${item.name}-${i}`, kind: "loop" },
      options: ["--size=1920x1080", ...options],
      steps,
    });
    return { file, length: secondsOf(file), at, seconds };
  });
}

/** The games of the clips of a loop, joined to one film. */
function filmClips(item: Item, clips: readonly Clip[], language?: string): string {
  const films = clips.map(({ seconds, options, steps }, i) => {
    const file = film({ ...item, name: `${item.name}-${i}`, options, steps }, language);
    return { file, length: secondsOf(file), seconds };
  });
  const joined = join(work, `${item.name}-${language ?? "all"}-joined.mkv`);
  ffmpeg(joinWords(films, joined));
  for (const { file } of films) rmSync(file);
  return joined;
}

function make(item: Item): void {
  for (const language of item.languages ?? [undefined]) {
    const id = language === undefined ? item.name : `${item.name}-${language}`;
    const [first, video] = [join(results, `${id}.webp`), join(results, `${id}.mp4`)];
    const movie = item.clips === undefined ? film(item, language) : filmClips(item, item.clips, language);
    const length = secondsOf(movie);
    if (item.video === undefined) ffmpeg(pictureWords(item, movie, length - 0.2, first));
    else {
      const isLoop = item.kind === "loop";
      const scenes = filmScenes(item);
      ffmpeg(isLoop ? loopWords(item, movie, length, video) : trailerWords(item, movie, video, scenes));
      if (item.isWide === true)
        ffmpeg(loopWords(item, movie, length, join(results, `${id}-phone.mp4`), true));
      for (const { file } of scenes) rmSync(file);
      // A loop begins with this picture, so nothing jumps when it starts. The trailer begins dark.
      const at = isLoop ? length - item.video.seconds - 1 / 30 : 3 + posterOfTrailer;
      ffmpeg(pictureWords(item, movie, at, first));
      if (item.isShared === true) ffmpeg(shareWords(movie, at, join(results, "share.jpg")));
    }
    rmSync(movie);
  }
}

const made: Made[] = [];
const problems: string[] = [];
for (const item of showcase.filter(({ name }) => names.length === 0 || names.includes(name))) {
  const started = performance.now();
  try {
    make(item);
  } catch (error) {
    problems.push(`${item.name}: ${error instanceof Error ? error.message : error}`);
    continue;
  }
  for (const { file, mostKilobytes } of outputs(item)) {
    const [now, before] = [join(results, file), join(media, file)];
    if (!existsSync(now)) {
      problems.push(`${file} is missing.`);
      continue;
    }
    const found = problems.length;
    const kilobytes = Math.round(statSync(now).size / 1000);
    const points = look(now);
    if (contrast(points) < leastContrast) problems.push(`${file} is empty: it has almost one color.`);
    if (kilobytes > mostKilobytes)
      problems.push(`${file} has ${kilobytes} KB. The limit is ${mostKilobytes} KB.`);
    const share = existsSync(before) ? change(look(before), points) : 1;
    const note = `${kilobytes} KB, ${(share * 100).toFixed(1)}% changed`;
    made.push({ file, isNew: share >= leastChange && problems.length === found, note });
    console.log(`${file}: ${note}`);
  }
  console.log(`${item.name}: ${Math.round((performance.now() - started) / 1000)} s`);
}

drawSheet(made, media, results, work);
rmSync(work, { recursive: true, force: true });
const sums = readChecksums(site);
const news = made.filter(({ isNew }) => isNew).map(({ file }) => file);
for (const file of news) {
  copyFileSync(join(results, file), join(media, file));
  if (file.endsWith(".mp4")) sums[basename(file)] = checksum(await Bun.file(join(media, file)).bytes());
}
writeChecksums(site, sums);
console.log(news.length === 0 ? "Nothing looks different." : `New in site/media: ${news.join(", ")}.`);
if (problems.length > 0)
  fail(`These have a problem, so the page keeps the old ones:\n${problems.join("\n")}`);
console.log(
  `Open ${join(results, "sheet.jpg")} and look at each picture. Then run: bun run showcase --publish`,
);
