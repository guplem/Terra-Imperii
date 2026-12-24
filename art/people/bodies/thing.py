"""A `Thing` is a small mesh with one bone. The tools, the loads and the weapons draw into it."""

import math

import numpy as np

from kit.bar import is_flat, rings_along
from kit.mesh import FIXED, Skin, ellipse


class Thing:
    """A small mesh with one bone."""

    def __init__(self, bone):
        self.skin = Skin(0)
        self.bone = lambda *_: {bone: 1.0}

    def loft(self, rings, color, **more):
        self.skin.loft(rings, self.bone, FIXED, color, **more)

    def rod(self, a, b, r, color, sides=6, r2=None):
        a, b = np.asarray(a, float), np.asarray(b, float)
        way = (b - a) / np.linalg.norm(b - a)
        side = np.cross((0, 1, 0) if abs(way[1]) < 0.9 else (1, 0, 0), way)
        side /= np.linalg.norm(side)
        other = np.cross(way, side)
        turn = [math.tau * i / sides for i in range(sides)]
        rings = [[p + (side * math.cos(t) + other * math.sin(t)) * s for t in turn] for p, s in ((a, r), (b, r2 or r))]
        self.loft(rings, color, start=True, end=True, crease=(0, 1))

    def bar(self, points, size, color, sides=6, closed=False, up=None, ends=True):
        """One bent piece along a path: a rope, a border, a bow. `rings_along` explains the sizes and `up`.

        Use it for each thing that has no joint in the real world. A chain of `rod` shows cracks.
        """
        rings, corners = rings_along(points, size, sides, closed, up)
        ends = ends and not closed
        self.loft(rings, color, start=ends, end=ends, crease=corners, loop=closed, ribs=is_flat(size))

    def path(self, points, r, color, sides=4):
        self.bar(points, r, color, sides)

    def lathe(self, profile, color, sides=9, at=(0, 0, 0), **more):
        rings = [ellipse(sides, r, r, at[0], at[1], at[2] + z) for r, z in profile]
        self.loft(rings, color, **more)

    def plate(self, outline, thick, color, edge=None):
        """A flat piece in the plane of y and z. `edge` is the color of the first side, which is sharp."""
        count = len(outline)
        left = [(thick / 2 * (0.15 if i < 2 and edge else 1), y, z) for i, (y, z) in enumerate(outline)]
        right = [(-x, y, z) for x, y, z in left]
        area = sum(a[1] * b[2] - b[1] * a[2] for a, b in zip(left, left[1:] + left[:1]))
        if area < 0:
            left, right = left[::-1], right[::-1]
        self.skin.patch(left, self.bone, FIXED, color)
        self.skin.patch(right[::-1], self.bone, FIXED, color)
        for i in range(count):
            j = (i + 1) % count
            sharp = edge if edge and (i == 0 if area >= 0 else i == count - 2) else color
            self.skin.patch([left[j], left[i], right[i], right[j]], self.bone, FIXED, sharp)

    def box(self, center, size, color, bevel=0.015):
        x, y, z = center
        a, b, h = (v / 2 for v in size)

        def ring(w, d, height):
            c = bevel
            return [(x + px, y + py, z + height) for px, py in ((-w + c, -d), (w - c, -d), (w, -d + c), (w, d - c), (w - c, d), (-w + c, d), (-w, d - c), (-w, -d + c))]

        c = bevel
        self.loft([ring(a - c, b - c, -h), ring(a, b, -h + c), ring(a, b, h - c), ring(a - c, b - c, h)], color, flat=True, start=True, end=True)
