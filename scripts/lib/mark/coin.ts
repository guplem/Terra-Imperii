// The shapes on the coin: a round edge, a wreath of laurel and the front of a temple.
import { type Area, box, disc, leaf, polygon, Relief, smooth } from "./relief.ts";

const around = (x: number, y: number, reach: number): Area => ({
  left: x - reach,
  top: y - reach,
  right: x + reach,
  bottom: y + reach,
});

/** An old stamp never made a perfect circle. */
export function edgeOf(angle: number): number {
  return (
    1 + 0.006 * Math.sin(2 * angle + 0.7) + 0.004 * Math.sin(5 * angle + 2) + 0.002 * Math.sin(11 * angle)
  );
}

export function coinRelief(size: number, reach: number): Relief {
  const relief = new Relief(size, reach);
  const everywhere = around(0, 0, 1.05);
  const outline = (x: number, y: number): number => Math.hypot(x, y) - edgeOf(Math.atan2(y, x));
  relief.raise(outline, everywhere, { height: 0.06, slope: 0.05 });
  // The edge stands above the ground, so the ground becomes a shallow bowl.
  relief.raise((x, y) => Math.max(outline(x, y), 0.925 - Math.hypot(x, y)), everywhere, {
    height: 0.075,
    slope: 0.042,
    from: 0.04,
  });
  drawWreath(relief);
  drawTemple(relief);
  // Years of use left soft bumps, so the metal is never a perfect plane.
  relief.change(
    everywhere,
    (x, y, old) => old + 0.0032 * bumps(x * 9, y * 9) + 0.0011 * bumps(x * 30, y * 30),
  );
  return relief;
}

const ground = 0.05;

/** Soft random numbers from -1 to 1. The same place always gives the same number. */
function bumps(x: number, y: number): number {
  const corner = (column: number, row: number): number => {
    let number = Math.imul(column, 374761393) + Math.imul(row, 668265263);
    number = Math.imul(number ^ (number >>> 13), 1274126177);
    return ((number ^ (number >>> 16)) >>> 0) / 2147483648 - 1;
  };
  const [column, row] = [Math.floor(x), Math.floor(y)];
  const [right, down] = [smooth(0, 1, x - column), smooth(0, 1, y - row)];
  const upper = corner(column, row) * (1 - right) + corner(column + 1, row) * right;
  const lower = corner(column, row + 1) * (1 - right) + corner(column + 1, row + 1) * right;
  return upper * (1 - down) + lower * down;
}

function drawWreath(relief: Relief): void {
  const middle = 0.785;
  for (const side of [-1, 1]) {
    // Each branch starts at the bottom and ends beside the top. 0 is the bottom.
    const place = (turn: number, radius: number): [number, number] => [
      side * Math.sin(turn) * radius,
      Math.cos(turn) * radius,
    ];
    relief.raise(
      (x, y) => {
        const turn = Math.atan2(x * side, y);
        return turn < 0.1 || turn > 2.92 ? 1 : Math.abs(Math.hypot(x, y) - middle) - 0.013;
      },
      around(0, 0, 0.9),
      { height: 0.03, slope: 0.013, from: ground },
    );
    const pairs = 15;
    for (let pair = 0; pair < pairs; pair++) {
      const turn = 0.19 + (pair / (pairs - 1)) * 2.57;
      const [x, y] = place(turn, middle);
      // The way along the branch, seen as an angle of the picture.
      const along = Math.atan2(-Math.sin(turn), side * Math.cos(turn));
      const young = 1 - 0.22 * (pair / (pairs - 1));
      for (const lean of [-1, 1]) {
        drawLeaf(relief, x, y, along + lean * 0.6, 0.215 * young, 0.09 * young, 0.055);
      }
    }
    const [tipX, tipY] = place(2.84, middle);
    drawLeaf(relief, tipX, tipY, side > 0 ? Math.PI + 0.12 : -0.12, 0.15, 0.062, 0.055);
  }
  drawRibbon(relief, middle);
}

/** The ribbon that holds the two branches: two loops, two ends and a knot. */
function drawRibbon(relief: Relief, y: number): void {
  for (const side of [-1, 1]) {
    const angle = side > 0 ? -0.5 : Math.PI + 0.5;
    const area = around(0, y, 0.24);
    const loop = leaf(0, y, angle, 0.19, 0.105);
    relief.raise(loop, area, { height: 0.07, slope: 0.03, from: ground });
    relief.press(leaf(side * 0.035, y - 0.02, angle, 0.115, 0.042), area, 0.05, 0.012);
    relief.raise(leaf(0, y, side > 0 ? 0.62 : Math.PI - 0.62, 0.15, 0.05), area, {
      height: 0.062,
      slope: 0.02,
      from: ground,
    });
  }
  relief.raise(disc(0, y, 0.036), around(0, y, 0.04), { height: 0.088, slope: 0.034, from: ground });
}

function drawLeaf(
  relief: Relief,
  x: number,
  y: number,
  angle: number,
  length: number,
  width: number,
  height: number,
): void {
  const area = around(x, y, length + 0.02);
  relief.raise(leaf(x, y, angle, length, width), area, { height, slope: width * 0.5, from: ground });
  // The line along the middle of a leaf.
  relief.press(leaf(x, y, angle, length * 0.9, width * 0.2), area, 0.018, width * 0.1);
}

function drawTemple(relief: Relief): void {
  const raise = (
    left: number,
    top: number,
    right: number,
    bottom: number,
    height: number,
    slope = 0.012,
  ): void =>
    relief.raise(
      box(left, top, right, bottom, 0.006),
      { left, top, right, bottom },
      { height, slope, from: ground },
    );

  // Three steps, each one nearer and wider.
  raise(-0.455, 0.315, 0.455, 0.365, 0.06);
  raise(-0.485, 0.36, 0.485, 0.415, 0.075);
  raise(-0.515, 0.41, 0.515, 0.47, 0.09);

  // The room behind the columns, with its open door.
  raise(-0.27, -0.12, 0.27, 0.32, 0.014, 0.01);
  relief.press(
    box(-0.066, -0.02, 0.066, 0.33),
    { left: -0.07, top: -0.02, right: 0.07, bottom: 0.315 },
    0.03,
    0.012,
  );

  for (const x of [-0.39, -0.145, 0.145, 0.39]) drawColumn(relief, x);

  // The beam, its small blocks, and the roof with its triangle.
  raise(-0.485, -0.215, 0.485, -0.155, 0.08);
  raise(-0.47, -0.265, 0.47, -0.21, 0.066);
  for (let block = -6; block <= 6; block++)
    raise(block * 0.073 - 0.017, -0.262, block * 0.073 + 0.017, -0.215, 0.082, 0.008);
  const roof = polygon([
    [-0.565, -0.262],
    [0, -0.575],
    [0.565, -0.262],
  ]);
  const roofArea = { left: -0.56, top: -0.575, right: 0.56, bottom: -0.262 };
  relief.raise(roof, roofArea, { height: 0.1, slope: 0.018, from: ground });
  const field = polygon([
    [-0.4, -0.302],
    [0, -0.522],
    [0.4, -0.302],
  ]);
  relief.press(field, roofArea, 0.07, 0.014);
  relief.raise(disc(0, -0.375, 0.052), around(0, -0.375, 0.06), {
    height: 0.075,
    slope: 0.03,
    from: ground + 0.02,
  });
  for (const side of [-1, 1])
    drawLeaf(relief, side * 0.07, -0.335, side > 0 ? -0.12 : Math.PI + 0.12, 0.17, 0.045, 0.06);

  // The ornaments on the three corners of the roof.
  for (const [x, y] of [
    [0, -0.6],
    [-0.535, -0.3],
    [0.535, -0.3],
  ] as const) {
    relief.raise(disc(x, y, 0.036), around(x, y, 0.04), { height: 0.1, slope: 0.034, from: ground });
  }
}

function drawColumn(relief: Relief, x: number): void {
  const top = -0.115;
  const bottom = 0.285;
  const half = 0.058;
  relief.change({ left: x - half, top, right: x + half, bottom }, (px, py, old) => {
    // A column gets a little thinner to its top.
    const width = half - 0.009 * (1 - (py - top) / (bottom - top));
    const across = (px - x) / width;
    if (Math.abs(across) >= 1) return old;
    const round = Math.sqrt(1 - across * across);
    const flutes = 0.007 * Math.abs(Math.sin((Math.asin(across) / Math.PI) * 5 * Math.PI));
    return Math.max(old, ground + 0.018 + 0.072 * round - flutes);
  });
  const part = (reach: number, from: number, to: number, height: number): void =>
    relief.raise(
      box(x - reach, from, x + reach, to, 0.01),
      { left: x - reach, top: from, right: x + reach, bottom: to },
      { height, slope: 0.013, from: ground },
    );
  part(0.082, -0.158, -0.128, 0.098);
  part(0.068, -0.132, -0.104, 0.092);
  part(0.07, 0.268, 0.294, 0.092);
  part(0.082, 0.288, 0.32, 0.098);
}
