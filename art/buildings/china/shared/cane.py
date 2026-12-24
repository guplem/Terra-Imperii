"""A roof of split bamboo: half canes with the hollow side up and down in turn, so that they lock."""

import math

from mathutils import Vector

from . import palette as p, tiles


def slope(part, one, wide=0.23, joints=4):
    """`one` is a tiles.Slope. Each cane has a small step at its joints."""
    count = round((one.right - one.left) / wide)
    size, long = (one.right - one.left) / count, one.high - one.low
    arc = [(-1.0, 0.0), (-0.45, 0.9), (0.45, 0.9), (1.0, 0.0)]
    lean = [Vector((s, 0, t + 0.4)).normalized() for s, t in arc]
    for k in range(count):
        x, more = one.left + (k + 0.5) * size, part.rng.uniform(0.0, 0.14)
        shade = part.pick(p.BAMBOO, 0.07)
        with part.solid():
            for j in range(joints):
                v0 = one.low - (more if j == 0 else 0)
                a, b = v0 if j == 0 else one.low + long * j / joints, one.low + long * (j + 1) / joints
                b += 0.05 if j < joints - 1 else 0  # it goes under the next piece, so no light comes in
                tone = tuple(m * (0.94 + 0.05 * ((j + k) % 3)) for m in shade)
                f = [(x + s * size * 0.5, a, t * size * 0.55 + 0.012) for s, t in arc]
                g = [(x + s * size * 0.5, b, t * size * 0.5) for s, t in arc]
                for m in range(3):
                    quad = [f[m], f[m + 1], g[m + 1], g[m]]
                    turn = [one.u * n.x + one.v * n.y + one.out * n.z for n in (lean[m], lean[m + 1], lean[m + 1], lean[m])]
                    part.face([one.origin + one.u * q[0] + one.v * q[1] + one.out * q[2] for q in quad], tone, turn)
                part.face([one.origin + one.u * q[0] + one.v * q[1] + one.out * q[2] for q in f[::-1]], tuple(m * (0.72 if j else 0.5) for m in shade))


def gable(part, x0, y0, x1, y1, z, rise, eave=0.7, side=0.55, wall=p.LIME, thick=0.28, ends=(True, True)):
    middle = (y0 + y1) / 2
    pitch = rise / (middle - y0)
    a, b = x0 - side, x1 + side
    front, back = tiles.Pitch((x0, y0), 90, pitch, z), tiles.Pitch((x1, y1), -90, pitch, z)
    slopes = [tiles.Slope(front, [(a, y0 - eave), (b, y0 - eave), (b, middle), (a, middle)]), tiles.Slope(back, [(b, y1 + eave), (a, y1 + eave), (a, middle), (b, middle)])]
    for one in slopes:
        slope(part, one)
        tiles.deck(part, one, 0.8, p.BAMBOO, bare=(2,), wood=p.GREEN_BAMBOO)
        # Two long canes tie the roof down.
        for t in (0.3, 0.72):
            v = one.low + (one.high - one.low) * t
            q = [one.origin + one.u * u + one.v * v + one.out * 0.17 for u in (one.left - 0.05, one.right + 0.05)]
            part.rod(*q, 0.045, p.GREEN_BAMBOO, sides=5)
    top = z + rise + tiles.SLAB + 0.12
    part.beam((a - 0.1, middle, z + rise + 0.1), (b + 0.1, middle, z + rise + 0.1), 0.3, 0.2, p.DARK_WOOD)
    for s, h in ((-0.17, 0), (0.17, 0), (0, 0.16)):
        part.rod((a - 0.15, middle + s, top + h), (b + 0.15, middle + s, top + h), 0.105, p.BAMBOO, sides=7, end_color=p.SOOT)
    ties = max(3, round((b - a) / 1.6))
    for k in range(ties):
        x = a + 0.3 + (b - a - 0.6) * k / (ties - 1)
        ring = [(x, middle + math.cos(t) * 0.31, top + 0.05 + math.sin(t) * 0.24) for t in (math.pi * n / 5 for n in range(6))]
        part.bar(ring, (0.035, 0.07), p.DARK_WOOD, up=(1, 0, 0))
    for wanted, m, q in zip(ends, ((x0, y1), (x1, y0)), ((x0, y0), (x1, y1))):
        if wanted and wall:
            tiles.upper(part, [front, back], m, q, z, thick, wall)
    return slopes
