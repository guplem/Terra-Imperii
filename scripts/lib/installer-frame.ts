// The picture of the installers, as both scripts must draw it. The tests compare each script with this model.
type Thing = { sprite: string; period: number; loop: number; x: number; y: number };
type Sprite = { hold: number; poses: string[][] };
export type Frieze = {
  rows: string;
  colors: Map<string, string>;
  sprites: Map<string, Sprite>;
  things: Thing[];
};

/** The scripts begin this many pixels left of the window, so that nothing appears in one jump. */
const before = 60;

export function readFrieze(art: string): Frieze {
  const frieze: Frieze = { rows: "", colors: new Map(), sprites: new Map(), things: [] };
  let sprite: Sprite = { hold: 1, poses: [[]] };
  for (const line of art.split("\n")) {
    if (line === "" || line.startsWith("#")) continue;
    const [kind = "", name = "", ...rest] = line.split(" ");
    const [a = 0, b = 0, c = 0, d = 0] = rest.map(Number);
    if (kind === "color") frieze.colors.set(name, rest[0] ?? "");
    else if (kind === "rows") frieze.rows = name;
    else if (kind === "place") frieze.things.push({ sprite: name, period: a, loop: b, x: c, y: d });
    else if (kind === "sprite") frieze.sprites.set(name, (sprite = { hold: a, poses: [[]] }));
    else if (kind === "-") sprite.poses.push([]);
    else if (kind !== "end") sprite.poses.at(-1)?.push(line);
  }
  return frieze;
}

/** The steps that a thing has made at this beat. One step is one pixel. */
export function stepsAt(period: number, beat: number): number {
  return period === 0 ? 0 : Math.floor(beat / period);
}

/** The letter of the color of each pixel, line by line. */
export function frameAt(frieze: Frieze, beat: number, wide: number): string[] {
  const cells = [...frieze.rows].map((letter) => Array.from({ length: wide }, () => letter));
  for (const thing of frieze.things) {
    const sprite = frieze.sprites.get(thing.sprite);
    if (sprite === undefined) continue;
    const steps = stepsAt(thing.period, beat);
    const left = ((thing.x + steps) % thing.loop) - before;
    const pose = sprite.poses[Math.floor(steps / sprite.hold) % sprite.poses.length] ?? [];
    pose.forEach((line, down) => {
      [...line].forEach((letter, across) => {
        const row = cells[thing.y + down];
        const x = left + across;
        if (letter !== "." && row !== undefined && x >= 0 && x < wide) row[x] = letter;
      });
    });
  }
  return cells.map((row) => row.join(""));
}
