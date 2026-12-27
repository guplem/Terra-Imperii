// The light on the coin: it turns heights into the colors of old, touched metal.
import { edgeOf } from "./coin.ts";
import { type Relief, smooth, soften } from "./relief.ts";

export type Color = readonly [number, number, number];

export interface Metal {
  /** Where hands touched the coin for a long time. */
  readonly bright: Color;
  /** In the hollows, where nobody touched it. */
  readonly dark: Color;
  /** The ground between the shapes. */
  readonly ground: Color;
}

/** A color such as `b4512f`, as light: twice the number is twice the light. */
export const lightOf = (hex: string): Color => {
  const part = (at: number): number => {
    const value = Number.parseInt(hex.slice(at, at + 2), 16) / 255;
    return value <= 0.04045 ? value / 12.92 : ((value + 0.055) / 1.055) ** 2.4;
  };
  return [part(0), part(2), part(4)];
};

export const mix = (one: Color, other: Color, share: number): Color => [
  one[0] + (other[0] - one[0]) * share,
  one[1] + (other[1] - one[1]) * share,
  one[2] + (other[2] - one[2]) * share,
];

// The light comes from the top left, as in all icons of Windows.
const sun = [-0.5, -0.62, 0.605] as const;

/** Light and cover (0 to 1) for each place, four numbers each. The colors are already multiplied by the cover. */
export function lightRelief(relief: Relief, metal: Metal): Float32Array {
  const { size, reach, heights } = relief;
  const unit = (2 * reach) / size;
  const near = soften(heights, size, Math.round(0.012 / unit));
  const far = soften(heights, size, Math.round(0.045 / unit));
  const at = (column: number, row: number): number =>
    heights[Math.min(size - 1, Math.max(0, row)) * size + Math.min(size - 1, Math.max(0, column))]!;
  const result = new Float32Array(size * size * 4);
  for (let row = 0; row < size; row++) {
    for (let column = 0; column < size; column++) {
      const x = (column + 0.5) * unit - reach;
      const y = (row + 0.5) * unit - reach;
      const cover = smooth(unit, -unit, Math.hypot(x, y) - edgeOf(Math.atan2(y, x)));
      if (cover === 0) continue;
      const index = row * size + column;
      const height = heights[index]!;
      const slopeX = (at(column + 1, row) - at(column - 1, row)) / (2 * unit);
      const slopeY = (at(column, row + 1) - at(column, row - 1)) / (2 * unit);
      const length = Math.hypot(slopeX, slopeY, 1);
      const [nx, ny, nz] = [-slopeX / length, -slopeY / length, 1 / length];
      const toSun = nx * sun[0] + ny * sun[1] + nz * sun[2];

      // A shape between this place and the light throws a shadow.
      let shade = 0;
      for (let step = 1; step <= 14; step++) {
        const way = (step * 0.011) / unit;
        const over = at(Math.round(column + sun[0] * way), Math.round(row + sun[1] * way)) - height;
        shade = Math.max(shade, (over - step * 0.011 * 0.72) / 0.02);
      }
      const lit = 1 - 0.62 * Math.min(1, shade);

      // The eye looks from straight above. What it sees in the metal is the sky or the table, by the slope.
      const mirrorY = 2 * nz * ny;
      const mirrorX = 2 * nz * nx;
      const sky = smooth(0.75, -0.75, mirrorY * 0.8 + mirrorX * 0.5);
      const half = [sun[0], sun[1], sun[2] + 1];
      const halfLength = Math.hypot(...half);
      const shine = Math.max(0, (nx * half[0]! + ny * half[1]! + nz * half[2]!) / halfLength);

      const hollow =
        smooth(0.001, 0.03, far[index]! - height) * 0.75 + smooth(0, 0.012, near[index]! - height) * 0.45;
      const raised = Math.max(smooth(0.066, 0.1, height), smooth(0.93, 0.96, Math.hypot(x, y)));
      const color = mix(mix(metal.ground, metal.bright, raised), metal.dark, Math.min(1, hollow));
      // The lamp stands near, so the far side of the coin is darker.
      const lamp = 1.08 - 0.2 * (x + y);
      const light = (0.1 + 0.62 * sky + 0.82 * Math.max(0, toSun) * lit) * lamp;
      const spark = (0.35 + 0.65 * raised) * lit * (0.55 * shine ** 26 + 0.5 * shine ** 120);
      for (let part = 0; part < 3; part++) {
        const glow = spark * (0.45 + 0.55 * [1, 0.86, 0.6][part]!);
        // Light that goes from metal to metal gets more red, so a shadow on gold is warm.
        result[index * 4 + part] = (color[part]! * light ** [0.85, 1.05, 1.35][part]! + glow * 0.55) * cover;
      }
      result[index * 4 + 3] = cover;
    }
  }
  return result;
}
