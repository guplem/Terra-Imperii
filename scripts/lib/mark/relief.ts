// A relief is a picture of heights. Each shape rises from the ground of the coin, as if a stamp pressed it.
// The center of the coin is 0, 0, its edge is at 1, and y goes down, as in a picture.

/** The distance to the outline of a shape: below 0 inside, above 0 outside. */
export type Shape = (x: number, y: number) => number;

export const smooth = (from: number, to: number, value: number): number => {
  const share = Math.min(1, Math.max(0, (value - from) / (to - from)));
  return share * share * (3 - 2 * share);
};

/** How a shape rises: `flat` has a round border and a level top, `dome` rises to its middle. */
export interface Rise {
  readonly height: number;
  /** How wide the slope at the outline is. */
  readonly slope: number;
  /** The height of the ground below it. */
  readonly from?: number;
}

export interface Area {
  readonly left: number;
  readonly top: number;
  readonly right: number;
  readonly bottom: number;
}

export const box =
  (left: number, top: number, right: number, bottom: number, round = 0): Shape =>
  (x, y) => {
    const dx = Math.abs(x - (left + right) / 2) - (right - left) / 2 + round;
    const dy = Math.abs(y - (top + bottom) / 2) - (bottom - top) / 2 + round;
    return Math.hypot(Math.max(dx, 0), Math.max(dy, 0)) + Math.min(Math.max(dx, dy), 0) - round;
  };

export const disc =
  (cx: number, cy: number, radius: number): Shape =>
  (x, y) =>
    Math.hypot(x - cx, y - cy) - radius;

/** A shape with straight sides and no hollow corner. The points go around with the clock. */
export const polygon = (points: readonly (readonly [number, number])[]): Shape => {
  const sides = points.map(([x, y], index) => {
    const [nextX, nextY] = points[(index + 1) % points.length]!;
    const length = Math.hypot(nextX - x, nextY - y);
    return { x, y, outX: (nextY - y) / length, outY: -(nextX - x) / length };
  });
  return (x, y) =>
    sides.reduce((most, side) => Math.max(most, (x - side.x) * side.outX + (y - side.y) * side.outY), -9);
};

/** A pointed leaf from its stem at 0, 0 of its own place. It is the common part of two circles. */
export const leaf = (cx: number, cy: number, angle: number, length: number, width: number): Shape => {
  const cos = Math.cos(angle);
  const sin = Math.sin(angle);
  const half = length / 2;
  const radius = (half * half + (width / 2) ** 2) / width;
  return (x, y) => {
    const along = (x - cx) * cos + (y - cy) * sin - half;
    const across = Math.abs(-(x - cx) * sin + (y - cy) * cos);
    return Math.hypot(along, across + radius - width / 2) - radius;
  };
};

export class Relief {
  readonly heights: Float32Array;

  /** `reach` is how far the picture goes from the center to each side. */
  constructor(
    readonly size: number,
    readonly reach: number,
  ) {
    this.heights = new Float32Array(size * size);
  }

  /** Changes each height in an area. The area only saves time. */
  change(area: Area, next: (x: number, y: number, height: number) => number): void {
    const pixel = (place: number): number =>
      Math.min(this.size, Math.max(0, Math.round(((place + this.reach) / (2 * this.reach)) * this.size)));
    for (let row = pixel(area.top); row < pixel(area.bottom); row++) {
      const y = ((row + 0.5) / this.size) * 2 * this.reach - this.reach;
      for (let column = pixel(area.left); column < pixel(area.right); column++) {
        const x = ((column + 0.5) / this.size) * 2 * this.reach - this.reach;
        const at = row * this.size + column;
        this.heights[at] = next(x, y, this.heights[at]!);
      }
    }
  }

  /** Raises a shape. Where two shapes meet, the higher one shows. */
  raise(shape: Shape, area: Area, { height, slope, from = 0 }: Rise): void {
    this.change(area, (x, y, old) => {
      const inside = Math.min(1, -shape(x, y) / slope);
      if (inside <= 0) return old;
      // A quarter of a circle, so the border is round and catches the light.
      return Math.max(old, from + height * Math.sqrt(1 - (1 - inside) ** 2));
    });
  }

  /** Presses a shape down into what is there. */
  press(shape: Shape, area: Area, depth: number, slope: number): void {
    this.change(area, (x, y, old) => {
      const inside = Math.min(1, Math.max(0, -shape(x, y) / slope));
      return old - depth * inside * inside * (3 - 2 * inside);
    });
  }
}

/** The mean of the heights around each place. Three passes of a simple mean look like a soft lens. */
export function soften(heights: Float32Array, size: number, radius: number): Float32Array {
  let from = heights;
  for (let pass = 0; pass < 3; pass++)
    from = turned(rowMeans(turned(rowMeans(from, size, radius), size), size, radius), size);
  return from;
}

function rowMeans(heights: Float32Array, size: number, radius: number): Float32Array {
  const means = new Float32Array(heights.length);
  for (let row = 0; row < size; row++) {
    const at = (column: number): number => heights[row * size + Math.min(size - 1, Math.max(0, column))]!;
    let sum = 0;
    for (let column = -radius; column <= radius; column++) sum += at(column);
    for (let column = 0; column < size; column++) {
      means[row * size + column] = sum / (2 * radius + 1);
      sum += at(column + radius + 1) - at(column - radius);
    }
  }
  return means;
}

function turned(heights: Float32Array, size: number): Float32Array {
  const result = new Float32Array(heights.length);
  for (let row = 0; row < size; row++)
    for (let column = 0; column < size; column++) result[column * size + row] = heights[row * size + column]!;
  return result;
}
