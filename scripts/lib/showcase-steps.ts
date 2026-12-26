// The commands that turn the video of the game into the files of the page.
import { clipFadeSeconds, type Item } from "./showcase-item.ts";

export const fadeSeconds = 0.8;
const sceneFadeSeconds = 0.5;
const lastFrame = 1 / 30;

/** The words for Godot. Each picture of the video is the same part of a second, also on a slow computer. */
export function gameWords(item: Item, movie: string, script: string, language: string | undefined): string[] {
  const words = ["--audio-driver", "Dummy", "--write-movie", movie, "--fixed-fps", "30", "--"];
  // The driver without sound gives a silent video, and only the trailer has sound.
  if (item.kind === "trailer") return [...words.slice(2), "--size=1920x1080", ...item.options];
  // An item for each language shows the panels. Any other one shows only the world.
  const panels = language === undefined ? ["--panels=no"] : [`--language=${language}`];
  const size = item.isMiddle === true || item.isWide === true ? ["--size=1920x1080"] : [];
  return [...words, `--robot=${script}`, ...panels, ...size, ...item.options];
}

/** Two thirds of a large film are as sharp as a normal film, and the things in the middle are nearer. */
const middle = "crop=1280:720";

export function pictureWords(item: Item, from: string, at: number, to: string): string[] {
  const size = `scale=${item.width}:-2:flags=lanczos`;
  return [
    ...["-ss", at.toFixed(3), "-i", from, "-frames:v", "1"],
    ...["-vf", item.isMiddle === true ? `${middle},${size}` : size],
    ...["-c:v", "libwebp", "-quality", `${item.quality}`, "-compression_level", "6", to],
  ];
}

export function shareWords(from: string, at: number, to: string): string[] {
  return [
    ...["-ss", at.toFixed(3), "-i", from, "-frames:v", "1"],
    ...["-vf", "scale=1200:-2:flags=lanczos,crop=1200:630", "-q:v", "4", to],
  ];
}

/** The part of the first screen that an upright phone shows. The style of the page has its middle at 45% of the width. */
const phone = { size: "crop=720:1080:(iw-ow)*0.45:0", rate: 1100 };

/** The last part of the video. Its last moments fade into the moments before its start, so nobody sees the cut. */
export function loopWords(item: Item, movie: string, length: number, to: string, isPhone = false): string[] {
  const { seconds } = item.video!;
  const rate = isPhone ? phone.rate : item.video!.rate;
  const size = isPhone
    ? phone.size
    : item.isMiddle === true
      ? middle
      : `scale=${item.isWide === true ? "1920:1080" : "1280:720"}:flags=lanczos`;
  const start = length - lastFrame - seconds - fadeSeconds;
  if (start < 0)
    throw new Error(`The game gave ${length.toFixed(1)} s for the loop ${item.name}. It is too short.`);
  const filter = [
    `[0:v]${size},fps=30,split[a][b]`,
    `[a]trim=0:${fadeSeconds},setpts=PTS-STARTPTS[start]`,
    `[b]trim=${fadeSeconds}:${(seconds + fadeSeconds).toFixed(2)},setpts=PTS-STARTPTS[rest]`,
    `[rest][start]xfade=transition=fade:duration=${fadeSeconds}:offset=${(seconds - fadeSeconds).toFixed(2)},format=yuv420p[v]`,
  ].join(";");
  return [
    ...["-ss", start.toFixed(3), "-i", movie, "-filter_complex", filter, "-map", "[v]", "-an"],
    ...["-c:v", "libx264", "-preset", "veryslow", "-crf", "21"],
    ...["-maxrate", `${rate}k`, "-bufsize", `${rate * 2}k`],
    ...["-map_metadata", "-1", "-movflags", "+faststart", to],
  ];
}

/** A film of a clip. The loop shows its last `seconds`. */
export type FilmedClip = Omit<FilmedScene, "at">;

/** Puts the clips of a loop one after the other. The result is large and sharp, because `loopWords` makes it small. */
export function joinWords(clips: readonly FilmedClip[], to: string): string[] {
  const parts: string[] = [];
  let end = 0;
  for (const [i, { seconds }] of clips.entries()) {
    parts.push(`[${i}:v]setpts=PTS-STARTPTS,fps=30,settb=1/30,format=yuv420p[clip${i}]`);
    if (i > 0) {
      const from = i === 1 ? "clip0" : `film${i - 1}`;
      parts.push(
        `[${from}][clip${i}]xfade=transition=fade:duration=${clipFadeSeconds}:offset=${(end - clipFadeSeconds).toFixed(3)}[film${i}]`,
      );
      end -= clipFadeSeconds;
    }
    end += seconds;
  }
  const inputs = clips.flatMap(({ file, length, seconds }) => {
    const start = length - lastFrame - seconds;
    if (start < 0) throw new Error(`The clip ${file} has only ${length.toFixed(1)} s. It is too short.`);
    return ["-ss", start.toFixed(3), "-t", `${seconds}`, "-i", file];
  });
  const last = clips.length === 1 ? "clip0" : `film${clips.length - 1}`;
  return [
    ...inputs,
    ...["-filter_complex", parts.join(";"), "-map", `[${last}]`],
    ...["-c:v", "libx264", "-preset", "fast", "-crf", "10", to],
  ];
}

/** A film of a scene, and its place in the trailer. */
export interface FilmedScene {
  readonly file: string;
  /** The length of the whole film. The trailer shows its last `seconds`. */
  readonly length: number;
  readonly at: number;
  readonly seconds: number;
}

/** The part that puts each scene over the trip. A scene that begins before the end of the last one covers it. */
function sceneFilter(scenes: readonly FilmedScene[]): string {
  const parts = ["[0:v]setpts=PTS-STARTPTS,scale=1280:-2:flags=lanczos[trip0]"];
  for (const [i, { at, seconds }] of scenes.entries()) {
    const next = scenes[i + 1];
    const isCovered = next !== undefined && next.at < at + seconds;
    const end = isCovered
      ? ""
      : `,fade=t=out:st=${(seconds - sceneFadeSeconds).toFixed(2)}:d=${sceneFadeSeconds}:alpha=1`;
    parts.push(
      `[${i + 1}:v]setpts=PTS-STARTPTS,scale=1280:-2:flags=lanczos,format=yuva420p,fade=t=in:d=${sceneFadeSeconds}:alpha=1${end},setpts=PTS+${at}/TB[scene${i}]`,
      `[trip${i}][scene${i}]overlay=eof_action=pass[trip${i + 1}]`,
    );
  }
  return `${parts.join(";")};[trip${scenes.length}]format=yuv420p[v]`;
}

/**
 * The trip, without the dark seconds in which the game loads, and with a soft start and end of the sound. The scenes lie
 * over the picture, and the sound of the trip goes on below them.
 */
export function trailerWords(
  item: Item,
  movie: string,
  to: string,
  scenes: readonly FilmedScene[] = [],
): string[] {
  const { rate } = item.video!;
  const films = scenes.flatMap(({ file, length, seconds }) => {
    const start = length - lastFrame - seconds;
    if (start < 0) throw new Error(`The scene ${file} has only ${length.toFixed(1)} s. It is too short.`);
    return ["-ss", start.toFixed(3), "-i", file];
  });
  return [
    ...["-ss", "3", "-i", movie, ...films],
    ...["-filter_complex", sceneFilter(scenes), "-map", "[v]", "-map", "0:a"],
    ...["-af", "afade=t=in:d=1,afade=t=out:st=57:d=2,loudnorm=I=-18:TP=-2", "-ar", "48000"],
    ...["-c:v", "libx264", "-preset", "slow", "-crf", "23"],
    ...["-maxrate", `${rate}k`, "-bufsize", `${rate * 2}k`],
    ...["-c:a", "aac", "-b:a", "128k", "-map_metadata", "-1", "-movflags", "+faststart", to],
  ];
}
