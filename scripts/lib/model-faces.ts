// Questions about the triangles of a model: what lies under a point, over it and beside it.

/** The highest face at a place that is lower than a height. */
export function topBelow(places: Float32Array, x: number, z: number, most: number): number {
  let top = -Infinity;
  for (let i = 0; i < places.length; i += 9) {
    const [ax, ay, az, bx, by, bz, cx, cy, cz] = places.subarray(i, i + 9) as unknown as number[] & {
      length: 9;
    };
    const area = (bz! - cz!) * (ax! - cx!) + (cx! - bx!) * (az! - cz!);
    if (Math.abs(area) < 1e-9) continue;
    const u = ((bz! - cz!) * (x - cx!) + (cx! - bx!) * (z - cz!)) / area;
    const v = ((cz! - az!) * (x - cx!) + (ax! - cx!) * (z - cz!)) / area;
    const y = u * ay! + v * by! + (1 - u - v) * cy!;
    if (u >= 0 && v >= 0 && u + v <= 1 && y < most) top = Math.max(top, y);
  }
  return top;
}

/**
 * The area of the flat faces at the height of the ground that have no texture, in square metres. Such a plate looks like
 * paper beside the painted land: a floor says what it is made of, and a yard is only an outline.
 */
export function plainGround(places: ArrayLike<number>, made: ArrayLike<number>, most = 0.06): number {
  let sum = 0;
  for (let i = 0; i < places.length; i += 9) {
    const [ax, ay, az, bx, by, bz, cx, cy, cz] = Array.from({ length: 9 }, (_, k) => places[i + k]!);
    const [low, high] = [Math.min(ay!, by!, cy!), Math.max(ay!, by!, cy!)];
    const double = (bz! - az!) * (cx! - ax!) - (bx! - ax!) * (cz! - az!);
    if (made[i / 3]! > 0.9 && double > 0 && low > -0.01 && high < most && high - low < 0.03)
      sum += double / 2;
  }
  return sum;
}

/** How far the lowest things of a model, up to a height, go over the edge of its yard, in metres. The yard has no hollow side. */
export function overYard(places: ArrayLike<number>, yard: ArrayLike<number>, most: number): number {
  const pieces: [x: number, z: number][][] = [];
  for (let i = 0; i < yard.length; i += 9)
    pieces.push([0, 3, 6].map((k): [number, number] => [yard[i + k]!, yard[i + k + 2]!]));
  const beside = (corners: [x: number, z: number][], x: number, z: number): number => {
    const [[ax, az], [bx, bz], [cx, cz]] = corners as [[number, number], [number, number], [number, number]];
    const side = Math.sign((bx - ax) * (cz - az) - (bz - az) * (cx - ax));
    return Math.max(
      ...corners.map(([px, pz], k) => {
        const [qx, qz] = corners[(k + 1) % 3]!;
        return (-side * ((qx - px) * (z - pz) - (qz - pz) * (x - px))) / Math.hypot(qx - px, qz - pz);
      }),
    );
  };
  let farthest = 0;
  for (let i = 0; i < places.length; i += 3) {
    if (places[i + 1]! >= most) continue;
    farthest = Math.max(
      farthest,
      Math.min(...pieces.map((piece) => beside(piece, places[i]!, places[i + 2]!))),
    );
  }
  return farthest;
}

/** The heights of the faces over and under a point that look up and have at least this area, in square metres. */
export function facesAt(triangles: ArrayLike<number>, x: number, z: number, area: number): number[] {
  const found: number[] = [];
  for (let i = 0; i < triangles.length; i += 9) {
    // One new list for each triangle made this four times slower.
    const [ax, az, bx] = [triangles[i]!, triangles[i + 2]!, triangles[i + 3]!];
    const [bz, cx, cz] = [triangles[i + 5]!, triangles[i + 6]!, triangles[i + 8]!];
    const double = (bz - az) * (cx - ax) - (bx - ax) * (cz - az);
    if (double < Math.max(1e-6, area * 2)) continue; // it is small, or it looks down or to a side
    const u = ((bz - az) * (x - ax) - (bx - ax) * (z - az)) / double;
    const v = ((z - az) * (cx - ax) - (x - ax) * (cz - az)) / double;
    if (u < 0 || v < 0 || u + v > 1) continue;
    const [ay, by, cy] = [triangles[i + 1]!, triangles[i + 4]!, triangles[i + 7]!];
    found.push(ay + (cy - ay) * u + (by - ay) * v);
  }
  return found;
}

/** True when an upright face of the body is this near, at the height just under the flame. */
export function hasWallNear(
  body: Float32Array,
  [x, y, z]: readonly [number, number, number],
  most: number,
): boolean {
  for (let i = 0; i < body.length; i += 9) {
    const [ax, ay, az, bx, by, bz, cx, cy, cz] = body.subarray(i, i + 9) as unknown as number[] & {
      length: 9;
    };
    const normal = [
      (by! - ay!) * (cz! - az!) - (bz! - az!) * (cy! - ay!),
      (bz! - az!) * (cx! - ax!) - (bx! - ax!) * (cz! - az!),
      (bx! - ax!) * (cy! - ay!) - (by! - ay!) * (cx! - ax!),
    ] as const;
    const size = Math.hypot(...normal);
    if (size < 1e-9 || Math.abs(normal[1]) > size * 0.5) continue;
    // The point goes straight to the plane of the face. Is it inside the three edges there, or just at an edge?
    const far = ((x - ax!) * normal[0] + (y - 0.2 - ay!) * normal[1] + (z - az!) * normal[2]) / size;
    if (far < 0 || far > most) continue;
    const p = [
      x - (normal[0] / size) * far,
      y - 0.2 - (normal[1] / size) * far,
      z - (normal[2] / size) * far,
    ];
    const corners = [
      [ax!, ay!, az!],
      [bx!, by!, bz!],
      [cx!, cy!, cz!],
    ];
    const isInside = corners.every((from, k) => {
      const to = corners[(k + 1) % 3]!;
      const [e, q] = [0, 1, 2].reduce<[number[], number[]]>(
        ([e, q], a) => [
          [...e, to[a]! - from[a]!],
          [...q, p[a]! - from[a]!],
        ],
        [[], []],
      );
      const turn =
        (e[1]! * q[2]! - e[2]! * q[1]!) * normal[0] +
        (e[2]! * q[0]! - e[0]! * q[2]!) * normal[1] +
        (e[0]! * q[1]! - e[1]! * q[0]!) * normal[2];
      return turn >= -0.02 * size * size;
    });
    if (isInside) return true;
  }
  return false;
}
