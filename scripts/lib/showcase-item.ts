// What an entry of scripts/lib/showcase-list.ts can say, and the files that it makes.

/** The last `seconds` of a game of its own, for the trailer. */
export interface Scene {
  readonly at: number;
  readonly seconds: number;
  readonly options: readonly string[];
  readonly steps: readonly string[];
}

/** A moment of a loop that shows more than one. It is the last `seconds` of a game of its own. */
export type Clip = Omit<Scene, "at">;

/** Two clips of a loop follow each other softly. */
export const clipFadeSeconds = 0.6;

/** The length of the loop that these clips give. `loopWords` needs its last moments for the fade into the start. */
export const lengthOf = (clips: readonly Clip[]): number =>
  clips.reduce((sum, { seconds }) => sum + seconds, 0) - (clips.length - 1) * clipFadeSeconds;

export interface Item {
  readonly name: string;
  readonly kind: "picture" | "loop" | "trailer";
  /** The options of the game: the scene, the hour and the season. AGENTS.md explains them. */
  readonly options: readonly string[];
  /** What the robot does: it goes to the view and waits for the right moment. */
  readonly steps: readonly string[];
  /**
   * For a trailer: short scenes of other games. Each one lies over the trip from the second `at`. Two of them follow each
   * other softly when the next one begins half a second before the end of the last one.
   */
  readonly scenes?: readonly Scene[];
  /** For a loop: its moments one after the other, in place of `options` and `steps`. */
  readonly clips?: readonly Clip[];
  /** A second program plays in the same city. These are its options and its steps. */
  readonly guest?: { readonly options: readonly string[]; readonly steps: readonly string[] };
  /** The width of the picture, or of the first picture of a video. */
  readonly width: number;
  /** The quality of a picture, from 0 to 100. */
  readonly quality: number;
  /** The largest weight of a picture, in kilobytes. */
  readonly mostKilobytes: number;
  /** For a loop or a trailer. `rate` is in kilobits for each second. */
  readonly video?: { readonly seconds: number; readonly rate: number; readonly mostKilobytes: number };
  /** For a loop that fills the first screen: 1920 wide, and `<name>-phone.mp4` with the part that an upright phone shows. */
  readonly isWide?: boolean;
  /** One file for each language, such as `citizen-en.webp`. Only these show the panels and their words. */
  readonly languages?: readonly string[];
  /** Shows only the middle of the film, 1.5 times larger. An animal runs away from a camera that is really so near. */
  readonly isMiddle?: boolean;
  /** Makes `share.jpg` too, for a link in a chat. */
  readonly isShared?: boolean;
}

export interface Output {
  readonly file: string;
  readonly mostKilobytes: number;
}

/** The files of `site/media` that an entry makes. */
export function outputs(item: Item): Output[] {
  const { name, mostKilobytes } = item;
  const names = item.languages?.map((language) => `${name}-${language}`) ?? [name];
  return [
    ...names.map((id) => ({ file: `${id}.webp`, mostKilobytes })),
    ...names.flatMap((id) =>
      item.video === undefined ? [] : [{ file: `${id}.mp4`, mostKilobytes: item.video.mostKilobytes }],
    ),
    ...(item.isWide === true ? [{ file: `${name}-phone.mp4`, mostKilobytes: 1800 }] : []),
    ...(item.isShared === true ? [{ file: "share.jpg", mostKilobytes: 250 }] : []),
  ];
}

// Values that entries of more than one file of the list use.
export const town = ["--scene=town", "--citizens=100", "--play-for=60"];
export const picture = { kind: "picture", width: 1280, quality: 78, mostKilobytes: 200 } as const;
export const loop = { kind: "loop", width: 1280, quality: 74, mostKilobytes: 200 } as const;
/** The panels are part of these films. A small window makes their words larger. */
export const panels = { ...loop, languages: ["en", "es"] } as const;
/** The plates of the first steps and of the wishes cover the town, and the news would lie over the picture. */
export const quiet = ["wait 1", "notices closed", "click part:HintSkip", "wait 1"];
/** A town with the work of the day, and nobody else on the map. */
export const workTown = ["--scene=town", "--citizens=100", "--neighbor=0"];
/** On the second day, when the sheep eat on the free grass and the shepherd watches them. */
export const flock = ["--scene=town", "--citizens=100", "--play-for=1086", "--time=16"];
