// The mark for 16 to 48 pixels. A small copy of the rich coin is only a spot, so this is its own drawing: the edge of the
// coin and a thick temple with three columns. It uses a grid of 16 units, and each side lies between two pixels.

interface Paint {
  readonly from: string;
  readonly to: string;
}

type Part =
  | { readonly kind: "disc"; readonly radius: number; readonly paint: Paint }
  | {
      readonly kind: "sides";
      readonly points: readonly (readonly [number, number])[];
      readonly paint: Paint;
    };

// Darker than the light on the large coin, so the edge stays clear on a white task bar.
const gold: Paint = { from: "#eab552", to: "#a0672a" };
const red: Paint = { from: "#7c2c17", to: "#a54727" };
const light: Paint = { from: "#fff3cf", to: "#f0c878" };
const shadow: Paint = { from: "#d9a45c", to: "#b06f32" };
const paints = { gold, red, light, shadow };

/** The measures of the temple in pixels, chosen by eye for each size. A side in the middle of a pixel is a grey line. */
interface Temple {
  readonly edge: number;
  readonly top: number;
  /** Where the roof ends and the beam below it begins. */
  readonly eaves: number;
  readonly beam: number;
  readonly floor: number;
  readonly bottom: number;
  readonly roofWidth: number;
  readonly baseWidth: number;
  readonly column: number;
  readonly gap: number;
  /** How wide each row of the roof is, from the top. At 16 pixels a slope is a grey lump, but steps are sharp. */
  readonly steps?: readonly number[];
  /** From 32 pixels there is room for a hollow in the roof, and for lines of shadow below the roof and on the steps. */
  readonly hollow?: { readonly top: number; readonly bottom: number; readonly width: number };
  readonly lines?: readonly number[];
}

const temples: Record<number, Temple> = {
  16: {
    edge: 1,
    top: 2,
    eaves: 5,
    beam: 6,
    floor: 11,
    bottom: 13,
    roofWidth: 12,
    baseWidth: 10,
    column: 2,
    gap: 1,
    steps: [2, 6, 10],
  },
  24: {
    edge: 1.5,
    top: 3,
    eaves: 8,
    beam: 9,
    floor: 17,
    bottom: 19,
    roofWidth: 18,
    baseWidth: 16,
    column: 2,
    gap: 3,
  },
  32: {
    edge: 2,
    top: 4,
    eaves: 10,
    beam: 12,
    floor: 22,
    bottom: 25,
    roofWidth: 24,
    baseWidth: 20,
    column: 4,
    gap: 3,
    hollow: { top: 6.6, bottom: 9, width: 9.6 },
    lines: [10],
  },
  48: {
    edge: 3,
    top: 6,
    eaves: 15,
    beam: 18,
    floor: 33,
    bottom: 38,
    roofWidth: 36,
    baseWidth: 32,
    column: 6,
    gap: 5,
    hollow: { top: 9.3, bottom: 13, width: 15 },
    lines: [15, 35],
  },
};

/** The parts from the back to the front. An SVG also shows at other sizes, and there `steps` would look like stairs. */
function partsFor(size: number, canStep: boolean): Part[] {
  const temple = temples[size];
  if (temple === undefined) throw new Error(`The small mark has no drawing for ${size} pixels.`);
  const unit = 16 / size;
  const shape = (paint: Paint, ...points: (readonly [number, number])[]): Part => ({
    kind: "sides",
    points: points.map(([x, y]) => [8 + x * unit, y * unit]),
    paint,
  });
  const block = (middle: number, width: number, top: number, bottom: number, paint = light): Part => {
    const [left, right] = [middle - width / 2, middle + width / 2];
    return shape(paint, [left, top], [right, top], [right, bottom], [left, bottom]);
  };
  const {
    edge,
    top,
    eaves,
    beam,
    floor,
    bottom,
    roofWidth,
    baseWidth,
    column,
    gap,
    hollow,
    lines = [],
    steps,
  } = temple;
  // Wide eaves say "a roof" where the slope has only three rows.
  const beamWidth = steps === undefined ? column * 3 + gap * 2 + 2 : roofWidth;
  const roof = roofWidth / 2;
  return [
    { kind: "disc", radius: 8, paint: gold },
    { kind: "disc", radius: 8 - edge * unit, paint: red },
    ...(steps !== undefined && canStep
      ? steps.map((width, row) => block(0, width, top + row, top + row + 1))
      : [shape(light, [0, top], [roof, eaves], [-roof, eaves])]),
    block(0, beamWidth, eaves, beam),
    ...[-1, 0, 1].map((side) => block(side * (column + gap), column, beam, floor)),
    block(0, baseWidth, floor, bottom),
    ...(hollow === undefined
      ? []
      : [shape(red, [0, hollow.top], [hollow.width / 2, hollow.bottom], [-hollow.width / 2, hollow.bottom])]),
    ...lines.map((line) => block(0, line < floor ? beamWidth : baseWidth, line, line + 1, shadow)),
  ];
}

export function smallDrawing(size: number): string {
  const parts = partsFor(size, false);
  const name = (paint: Paint): string => Object.entries(paints).find(([, each]) => each === paint)![0];
  const slopes = Object.entries(paints).map(
    ([id, { from, to }]) =>
      `<linearGradient id="${id}" gradientUnits="userSpaceOnUse" x1="0" y1="0" x2="0" y2="16"><stop stop-color="${from}"/><stop offset="1" stop-color="${to}"/></linearGradient>`,
  );
  const shapes = parts.map((part) =>
    part.kind === "disc"
      ? `<circle cx="8" cy="8" r="${part.radius}" fill="url(#${name(part.paint)})"/>`
      : `<path d="M${part.points.map((point) => point.join(" ")).join("L")}z" fill="url(#${name(part.paint)})"/>`,
  );
  return `<svg xmlns="http://www.w3.org/2000/svg" width="128" height="128" viewBox="0 0 16 16"><defs>${slopes.join("")}</defs>${shapes.join("")}</svg>\n`;
}

const inside = (part: Part, x: number, y: number): boolean =>
  part.kind === "disc"
    ? Math.hypot(x - 8, y - 8) < part.radius
    : part.points.every(([fromX, fromY], index) => {
        const [toX, toY] = part.points[(index + 1) % part.points.length]!;
        return (toX - fromX) * (y - fromY) - (toY - fromY) * (x - fromX) >= 0;
      });

/** The same drawing as pixels: four numbers for each, from the top left. */
export function smallPixels(size: number): Uint8Array {
  const parts = partsFor(size, true);
  const samples = 8;
  const pixels = new Uint8Array(size * size * 4);
  const channel = (color: string, at: number): number =>
    Number.parseInt(color.slice(1 + at * 2, 3 + at * 2), 16);
  for (let index = 0; index < size * size; index++) {
    const sum = [0, 0, 0];
    let cover = 0;
    for (let sample = 0; sample < samples * samples; sample++) {
      const x = (((index % size) + ((sample % samples) + 0.5) / samples) / size) * 16;
      const y = ((Math.floor(index / size) + (Math.floor(sample / samples) + 0.5) / samples) / size) * 16;
      const part = parts.findLast((each) => inside(each, x, y));
      if (part === undefined) continue;
      cover++;
      for (let at = 0; at < 3; at++) {
        const from = channel(part.paint.from, at);
        sum[at]! += from + (channel(part.paint.to, at) - from) * (y / 16);
      }
    }
    if (cover === 0) continue;
    pixels.set(
      [...sum.map((value) => Math.round(value / cover)), Math.round((cover / samples ** 2) * 255)],
      index * 4,
    );
  }
  return pixels;
}
