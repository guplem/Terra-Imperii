"""The face of near: eyes with lids, brows, a nose, and lips. All of it lies on the real skin of the head."""

import math

import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

from kit.mesh import EYE, HAIR, IRIS, SKIN, rgb
from kit.weights import fixed

HEAD = fixed("Head")
# The lids put the eye in the shade. These colors are above 1, so that the eye stays clear and alive.
WHITE_OF_EYE = tuple(c * 1.18 for c in rgb("F6EDE2"))
PUPIL = rgb("241812")
LASH = (0.42, 0.30, 0.28)  # a part of the color of the skin
EYE_X, EYE_HEIGHT = 0.041, 0.137


class Drape:
    """Finds the skin in front of the head, so that nothing floats over it and nothing sinks into it."""

    def __init__(self, skin, first, face):
        from .head import place

        self.face, self.place = face, place
        self.tree = BVHTree.FromPolygons([tuple(p) for p in skin.points], [f[0] for f in skin.faces[first:]])

    def __call__(self, x, height, out=0.0):
        start = self.place(self.face, (x, -1.0, height))
        hit = self.tree.ray_cast(Vector(start), Vector((0, 1, 0)))[0]
        return np.array((start[0], hit.y - out * self.face.size, start[2]))


def add_face(skin, face, on):
    for sign in (1, -1):
        _eye(skin, face, on, sign)
        _brow(skin, face, on, sign)
    _nose(skin, face, on)
    _mouth(skin, face, on)
    if face.old:
        _lines(skin, on)


def strip(skin, on, lines, slot, color, sign=1, weigh=HEAD):
    """Skin between lines of points (x, height, out). The lines go from the inner end to the outer one, the top first."""
    rings = [[on(x * sign, h, out) for x, h, out in line] for line in lines]
    skin.loft(rings, weigh, slot, color, closed=False, flip=sign > 0)


def _eye(skin, face, on, sign):
    e = face.eyes * 1.14
    # The border of the open eye, from the inner corner: over it and under it.
    upper = [(-0.0190, -0.0020), (-0.0135, 0.0082), (-0.0035, 0.0122), (0.0080, 0.0116), (0.0160, 0.0068), (0.0200, 0.0005)]
    lower = [(-0.0190, -0.0020), (-0.0125, -0.0092), (-0.0015, -0.0128), (0.0090, -0.0110), (0.0160, -0.0060), (0.0200, 0.0005)]
    droop = 0.0018 if face.old else 0.0

    # The eye is one round ball, so it does not follow the skin.
    middle = on(EYE_X * sign, EYE_HEIGHT, 0.0)
    # It turns to the side a little, as the head does there.
    lean = (on((EYE_X + 0.024) * sign, EYE_HEIGHT)[1] - on((EYE_X - 0.016) * sign, EYE_HEIGHT)[1]) / 0.040 * 0.75 / face.size

    def ball(dx, dy, out):
        far = (dx / 0.024) ** 2 + (dy / 0.020) ** 2
        return middle + np.array((dx * sign * e, -(0.0046 - 0.0042 * far) - out + dx * e * lean, dy * e)) * face.size

    # The upper lid lies lower on a calm face.
    upper = [(dx, dy * face.lid if dy > 0.001 else dy) for dx, dy in upper]

    def edge(points, wide, high, out, lift=0.0):
        return [ball(dx * wide, dy * high + lift, out) for dx, dy in points]

    corners = edge(upper, 1.04, 1.04, 0) + edge(lower[1:-1][::-1], 1.04, 1.04, 0)
    _fan(skin, ball(0, 0, 0), corners, WHITE_OF_EYE, sign, EYE)
    # A little of the iris goes under the upper lid, as in a calm face.
    look = (-0.0010, 0.0006)
    for r, high, out, color, sides in ((0.0126, 1.02, 0.0007, face.iris, 12), (0.0078, 1.04, 0.0013, PUPIL, 8)):
        ring = [ball(look[0] + math.cos(a) * r, look[1] + math.sin(a) * r * high, out) for a in (math.tau * i / sides for i in range(sides))]
        _fan(skin, ball(look[0], look[1], out), ring[::-1], color, sign)
    x = 0.0040 * sign  # the light comes from the same side in both eyes
    shine = [ball(look[0] + x + math.cos(a) * 0.0031, look[1] + 0.0046 + math.sin(a) * 0.0034, 0.0019) for a in (math.tau * i / 6 for i in range(6))]
    _fan(skin, sum(shine) / 6, shine[::-1], (2.5, 2.5, 2.5), sign)

    def skin_near(points, wide, high):
        return [on((EYE_X + dx * wide * e) * sign, EYE_HEIGHT + dy * high * e, -0.0004) for dx, dy in points]

    top = [skin_near(upper, 1.22, 1.75), edge(upper, 1.10, 1.22 - droop * 60, 0.0036, -droop), edge(upper, 1.04, 0.98, 0.0040, -droop), edge(upper, 1.0, 0.84, 0.0014, -droop)]
    shades = [(0.95, 0.88, 0.86), (0.90, 0.80, 0.77), LASH]
    skin.loft(top, HEAD, SKIN, lambda row, _: shades[row], closed=False, flip=sign > 0)
    under = [edge(lower, 1.0, 0.90, 0.0010), edge(lower, 1.06, 1.08, 0.0024), skin_near(lower, 1.16, 1.50)]
    shades_under = [(0.80, 0.66, 0.62), (0.96, 0.90, 0.88)]
    skin.loft(under, HEAD, SKIN, lambda row, _: shades_under[row], closed=False, flip=sign > 0)


def _fan(skin, center, ring, color, sign, slot=IRIS):
    """A soft round face. The ring goes with the clock for the eye at +x."""
    ring = ring if sign < 0 else ring[::-1]
    skin.loft([ring, [center] * len(ring)], HEAD, slot, color)


def _brow(skin, face, on, sign):
    b = face.brow
    line = [(0.017, 0.1690, 0.75), (0.030, 0.1735, 1.0), (0.044, 0.1750, 0.9), (0.056, 0.1715, 0.6), (0.064, 0.1660, 0.15)]
    if face.old:
        line = [(x, h - 0.002 * i / 2, t) for i, (x, h, t) in enumerate(line)]
    high = 0.0030 + b * 0.55
    rows = [
        [(x, h + high * t, 0.0008) for x, h, t in line],
        [(x, h + high * t * 0.4, 0.0030 + b * 0.22 * t) for x, h, t in line],
        [(x, h - high * t, 0.0008) for x, h, t in line],
    ]
    strip(skin, on, rows, HAIR, lambda row, _: (1.0,) * 3 if row == 0 else (0.86, 0.84, 0.84), sign)


def _nose(skin, face, on):
    n = face.nose * 0.92
    # Height, half width at the skin, how far the ridge comes out, half width of the ridge.
    rows = [
        (0.150, 0.0070, 0.0002, 0.0030),
        (0.132, 0.0090, 0.0065, 0.0036),
        (0.113, 0.0115, 0.0135, 0.0045),
        (0.099, 0.0160, 0.0195, 0.0066),
        (0.0895, 0.0175, 0.0205, 0.0072),
        (0.0830, 0.0150, 0.0130, 0.0060),
    ]
    rings = []
    for i, (h, wide, out, ridge) in enumerate(rows):
        wide, ridge, out = wide * (0.55 + 0.45 * n), ridge * (0.55 + 0.45 * n), out * n
        h = 0.150 - (0.150 - h) * (0.80 + 0.20 * n)
        middle = on(0, h)[1]
        ring = []
        for x, share in ((-wide, -0.02), (-(wide + ridge) / 2, 0.62), (-ridge, 0.97), (ridge, 0.97), ((wide + ridge) / 2, 0.62), (wide, -0.02)):
            p = on(x, h)
            if share < 0:
                p[1] += 0.0006
            else:
                p[1] = p[1] * (1 - share) + (middle - out * face.size) * share
            ring.append(p)
        rings.append(ring)
    end = rows[-1][0]
    h = 0.150 - (0.150 - end + 0.004) * (0.80 + 0.20 * n)
    rings.append([on(p[0] / face.size * 0.75, h, -0.0004) for p in rings[-1]])

    def shade(row, _):
        return ((1.0, 0.98, 0.97), (1.0, 0.97, 0.96), (1.0, 0.95, 0.93), (1.0, 0.92, 0.89), (0.95, 0.83, 0.80), (0.74, 0.58, 0.55))[row]

    skin.loft(rings, HEAD, SKIN, shade, closed=False, flip=True)


def _mouth(skin, face, on):
    w = 0.0250 * (0.92 if face.old else 1.0)
    lips, dark = face.lips, tuple(c * 0.62 for c in face.lips)
    full = 0.6 if face.old else 0.82
    # A small smile: the corners are higher than the middle.
    line = [(-1.0, 0.0062), (-0.62, 0.0018), (-0.22, 0.0), (0.0, -0.0004), (0.22, 0.0), (0.62, 0.0018), (1.0, 0.0062)]
    peak = [0.0, 0.0036, 0.0062, 0.0050, 0.0062, 0.0036, 0.0]
    thick = [0.0, 0.0044, 0.0074, 0.0080, 0.0074, 0.0044, 0.0]
    base = 0.0585
    rows = [
        [(x * w, base + h + p * full + 0.0004, 0.0004) for (x, h), p in zip(line, peak)],
        [(x * w, base + h + p * full * 0.35, 0.0006 + p * 0.30) for (x, h), p in zip(line, peak)],
        [(x * w, base + h - 0.0002, 0.0007) for x, h in line],
        [(x * w, base + h - 0.0012 - t * full * 0.30, 0.0006 + t * 0.32) for (x, h), t in zip(line, thick)],
        [(x * w, base + h - 0.0012 - t * full, 0.0002) for (x, h), t in zip(line, thick)],
    ]
    colors = [tuple(c * 0.94 for c in lips), dark, tuple(c * 0.98 for c in lips), lips]
    strip(skin, on, rows, SKIN, lambda row, _: colors[row])


def _lines(skin, on):
    """The lines of age: from the nose to the mouth, at the eyes, and on the forehead."""
    shade = (0.80, 0.69, 0.66)
    for sign in (1, -1):
        for line, wide in (
            ([(0.0195, 0.088), (0.0275, 0.076), (0.0325, 0.062), (0.0330, 0.052)], 0.0016),
            ([(0.0665, 0.141), (0.0720, 0.1445), (0.0765, 0.1465)], 0.0011),
            ([(0.0665, 0.136), (0.0725, 0.1345), (0.0770, 0.1320)], 0.0011),
        ):
            thick = [0.35, *[1.0] * (len(line) - 2), 0.2]
            rows = [[(x + (wide * t if x < 0.05 else 0), h + (0 if x < 0.05 else wide * t), 0.0006) for (x, h), t in zip(line, thick)],
                    [(x - (wide * t if x < 0.05 else 0), h - (0 if x < 0.05 else wide * t), 0.0006) for (x, h), t in zip(line, thick)]]  # fmt: skip
            skin.loft([[on(x * sign, h, o) for x, h, o in row] for row in rows], HEAD, SKIN, shade, closed=False, flip=(sign > 0) != (line[0][0] > 0.05))
