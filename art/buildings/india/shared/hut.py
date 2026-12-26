"""One long hut under its curved roof, and the three steps of its building site.

A `Hut` knows its walls and its roof, so the ready building and its site always agree.
"""

import math

from mathutils import Vector

from kit import furniture, stages
from kit.mesh import EARTH

from . import palette as p, vault
from .walls import rectangle


class Hut:
    """A block around its own middle. x and y place it, turn is in degrees. The ridge follows its width.

    gaps holds (middle, half) of each door of the front, where the site has no post. bays is the number of spaces
    between the posts along the width and along the depth. front holds the places of the front posts when they are not even.
    """

    def __init__(self, w, d, h, rise, z=0.0, x=0.0, y=0.0, turn=0.0, gaps=(), bays=None, front=None, **roof):
        self.w, self.d, self.h, self.rise, self.z = w, d, h, rise, z
        self.x, self.y, self.turn, self.style = x, y, turn, roof
        self.gaps, self.bays, self.front = gaps, bays, front

    def at(self, part):
        return part.placed(self.x, self.y, self.z, turn=self.turn)

    @property
    def corners(self):
        return rectangle(-self.w / 2, -self.d / 2, self.w / 2, self.d / 2)

    def roof(self, part):
        with self.at(part):
            return vault.barrel(part, -self.w / 2, -self.d / 2, self.w / 2, self.d / 2, self.h, self.rise, **self.style)

    def marks(self):
        """The places of the posts around the walls."""
        across, deep = self.bays or (max(1, round(self.w / 2)), max(1, round(self.d / 2)))
        w, d = self.w / 2 - 0.12, self.d / 2 - 0.12
        long = [(-w + 2 * w * k / across, s * d) for k in range(across + 1) for s in (-1, 1)]
        long = [(x, y) for x, y in long if y > 0 or not any(abs(x - at) < half for at, half in self.gaps)]
        if self.front:
            long = [(x, y) for x, y in long if y > 0] + [(x, -d) for x in self.front]
        return long + [(s * w, -d + 2 * d * k / deep) for k in range(1, deep) for s in (-1, 1)]

    def posts(self, part):
        for x, y in self.marks():
            part.box(x, y, -self.z, 0.15, 0.15, self.h + self.z, p.TIMBER, bevel=0.0)
        w, d = self.w / 2, self.d / 2
        for s in (-1, 1):
            part.beam((-w - 0.15, s * (d - 0.12), self.h + 0.02), (w + 0.15, s * (d - 0.12), self.h + 0.02), 0.15, 0.14, p.TIMBER)
            part.beam((s * (w - 0.12), -d - 0.12, self.h - 0.1), (s * (w - 0.12), d + 0.12, self.h - 0.1), 0.15, 0.14, p.TIMBER)


def ground(part, points, z=0.02, soft=2, color=None):
    furniture.ground(part, points, z, color=color or p.GROUND, soft=soft, rings=3)


def floor(part, x0, y0, x1, y1, z, color=None, size=1.4):
    """A raised floor of beaten mud with a rim. People smear it again each week, so it is smooth."""
    part.box((x0 + x1) / 2, (y0 + y1) / 2, 0, x1 - x0, y1 - y0, z - 0.012, p.MUD_FOOT, bevel=0.0)
    furniture.paving(part, x0 + 0.02, y0 + 0.02, x1 - 0.02, y1 - 0.02, z, size, colors=color or p.GROUND[:2], made=EARTH)


# --- the building site ---------------------------------------------------------------------------------


def site(m, huts, lines=(), base=None, kind="mud", straw=2, extra=None):
    """The holes for the posts, then the frame with the first walls, then the high walls and the bent beams of the roof.

    lines holds (hut, from, to) in the frame of each hut for its walls. extra(part, share) draws more on the last two steps.
    straw is the number of rows of straw that lie on the front of the roof already, or None for a hut with another roof.
    """
    one, two, three = m.stages
    x0, y0, x1, y1 = base or bounds(huts)
    stages.marked(one, x0, y0, x1, y1, pile=False)
    middle = ((x0 + x1) / 2, (y0 + y1) / 2)
    wood, long, clay = middle[0] - (x1 - x0) * 0.17, min(3.0, (y1 - y0) * 0.4), middle[0] + (x1 - x0) * 0.16
    timber(one, wood, middle[1], long, 4)
    clay_heap(one, clay, middle[1] - 0.2)
    for hut in huts:
        with hut.at(one):
            for x, y in hut.marks():
                at = one.frame @ Vector((x, y, 0))
                covered = abs(at.x - wood) < 1.1 and abs(at.y - middle[1]) < long / 2 + 0.4
                if not covered and not (-1.6 < at.x - clay < 1.0 and abs(at.y - middle[1] + 0.2) < 0.9):
                    hole(one, x, y, 0.03 - hut.z)
    for part, share in ((two, 0.45), (three, 1.0)):
        ground(part, rectangle(x0 - 0.4, y0 - 0.4, x1 + 0.4, y1 + 0.4), 0.03, soft=0)
        for hut in huts:
            with hut.at(part):
                if hut.z > 0.05:
                    part.box(0, 0, -hut.z, hut.w + 0.5, hut.d + 0.5, hut.z, p.MUD_FOOT, bevel=0.0)
                hut.posts(part)
        for hut, a, b in lines:
            with hut.at(part):
                (woven if kind == "mud" else bricks)(part, a, b, hut.h - 0.18, share)
        if extra:
            extra(part, share)
    for hut in huts if straw is not None else ():
        with hut.at(three), three.placed(z=hut.h):
            vault.ribs(three, hut.w, hut.d, hut.rise, straw=straw, **hut.style)
    clay_heap(two, middle[0], y0 + 0.6)


def hole(part, x, y, z):
    """A hole for a post, with the earth that came out of it."""
    part.lathe(x, y, z, [(0.3, 0), (0.22, 0.09), (0.14, 0.1)], p.MUD_FOOT, sides=8, smooth=False, top=False)
    part.face([(x + math.cos(k * math.tau / 8) * 0.17, y + math.sin(k * math.tau / 8) * 0.17, z + 0.06) for k in range(8)], p.SOOT)


def woven(part, a, b, height, share):
    """Stakes with split bamboo between them. Mud covers the lower part, and at the end all but the top."""
    length = math.dist(a, b)
    upto = height * share
    with part.along(a, b):
        count = max(1, round(length / 0.55))
        for k in range(count + 1):
            part.box(min(length - 0.05, max(0.05, length * k / count)), 0.12, 0, 0.055, 0.055, height * (0.86 if share < 1 else 0.99), p.BAMBOO, bevel=0.0)
        for k in range(5):
            z = height * (0.14 + 0.17 * k)
            if z > upto * 0.8:
                part.box(length / 2, 0.12 + 0.012 * (-1) ** k, z, length - 0.02, 0.05, 0.07, p.BAMBOO, bevel=0.0, bottom=True)
        pieces = max(1, round(length / 1.3))
        for k in range(pieces):
            tall = upto * (part.rng.uniform(0.62, 0.98) if share < 1 else part.rng.uniform(0.8, 0.9))
            part.box(length * (k + 0.5) / pieces, 0.13, 0, length / pieces, 0.24, tall, p.MUD if k % 2 else [p.MUD_FOOT, p.MUD], bevel=0.0)


def bricks(part, a, b, height, share):
    """Courses of brick. A wall that is not ready ends in steps, because the work goes on."""
    length = math.dist(a, b)
    with part.along(a, b):
        pieces = max(1, round(length / 1.3))
        rows = max(2, round(height * share / 0.42))
        for k in range(pieces):
            mine = rows - (part.rng.randint(0, 2) if share < 1 else 0)
            for r in range(max(1, mine)):
                part.box(length * (k + 0.5) / pieces, 0.13, r * height * share / rows, length / pieces - 0.012, 0.26 - 0.03 * (r % 2), height * share / rows - 0.012, p.BRICK, bevel=0.0)


def bounds(huts):
    xs, ys = [], []
    for hut in huts:
        a = math.radians(hut.turn)
        for x, y in hut.corners:
            xs.append(hut.x + x * math.cos(a) - y * math.sin(a))
            ys.append(hut.y + x * math.sin(a) + y * math.cos(a))
    return min(xs), min(ys), max(xs), max(ys)


def timber(part, x, y, length=2.6, count=4, turn=8.0):
    """Trunks and canes that wait on two beams."""
    with part.placed(x, y, 0.03, turn=turn):
        for side in (-0.32, 0.32):
            part.box(0, side * length, 0, count * 0.3 + 0.2, 0.12, 0.1, p.DARK_TIMBER, bevel=0.0)
        for row in range(2):
            for k in range(count - row):
                u = (k - (count - row - 1) / 2) * 0.27
                part.rod((u, -length / 2 + part.rng.uniform(-0.1, 0.1), 0.215 + row * 0.198), (u, length / 2, 0.215 + row * 0.198), 0.12, p.TIMBER, sides=7, end_color=p.PALE_TIMBER[1])


def clay_heap(part, x, y, size=1.3):
    """Mud with straw for the walls, and a basket to carry it."""
    part.lump(x, y, 0, (size, size * 0.8, size * 0.3), p.MUD_FOOT, sides=9, rough=0.1)
    part.lathe(x - size * 0.8, y - size * 0.25, 0.03, [(0.17, 0), (0.26, 0.24)], p.BASKET, sides=8, smooth=False, top=False)
    part.lathe(x - size * 0.8, y - size * 0.25, 0.22, [(0.24, 0), (0.06, 0.12)], p.MUD_FOOT, sides=8)
