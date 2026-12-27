"""A house as the Chinese build it: first the terrace, then the frame of wood, then the roof, and the walls at the end.

A `Hall` knows its frame and its roof, so the ready building and its site always agree.
"""

import math

from kit import furniture, stages
from kit.mesh import EARTH

from . import frame, palette as p, tiles, walls
from .shapes import prism


class Hall:
    """A block around its own middle. x and y place it, turn is in degrees. The ridge follows its width."""

    def __init__(self, w, d, h, rise, z=0.0, x=0.0, y=0.0, turn=0.0, bays=3, eave=0.8, side=0.65, form="gable", **style):
        self.w, self.d, self.h, self.rise, self.z = w, d, h, rise, z
        self.x, self.y, self.turn, self.bays = x, y, turn, bays
        self.eave, self.side, self.form, self.style = eave, side, form, style

    def at(self, part):
        return part.placed(self.x, self.y, self.z, turn=self.turn)

    @property
    def corners(self):
        return walls.rectangle(-self.w / 2, -self.d / 2, self.w / 2, self.d / 2)

    @property
    def marks(self):
        return [-self.w / 2 + self.w * k / self.bays for k in range(self.bays + 1)]

    def roof(self, part):
        box = (-self.w / 2, -self.d / 2, self.w / 2, self.d / 2, self.h, self.rise, self.eave)
        with self.at(part):
            if self.form == "gable":
                return tiles.gable(part, *box, self.side, **self.style)
            return tiles.hipped(part, *box, **self.style)

    def slopes(self):
        """The planes of the roof with no tiles, for the site."""
        x0, y0, x1, y1 = -self.w / 2, -self.d / 2, self.w / 2, self.d / 2
        if self.form != "gable":
            return tiles.hipped(None, x0, y0, x1, y1, self.h, self.rise, self.eave, draw=False)
        pitch = self.rise / (self.d / 2)
        a, b, f, k = x0 - self.side, x1 + self.side, y0 - self.eave, y1 + self.eave
        front, back = tiles.Pitch((x0, y0), 90, pitch, self.h), tiles.Pitch((x1, y1), -90, pitch, self.h)
        return [tiles.Slope(front, [(a, f), (b, f), (b, 0), (a, 0)]), tiles.Slope(back, [(b, k), (a, k), (a, 0), (b, 0)])]

    def eaves(self, part, out=0.62, marks=None, sides=(1, 1), color=None):
        """Arms under the eaves with a long beam on them. The numbers of `sides` say whether front and back have them."""
        under = self.h - out * self.rise / (self.d / 2) - 0.2
        for wanted, side in zip(sides, (-1, 1)):
            if wanted:
                for x in marks or [max(-self.w / 2 + 0.1, min(self.w / 2 - 0.1, x)) for x in self.marks]:
                    frame.reach(part, x, side * self.d / 2, under, 0 if side < 0 else 180, out + 0.1, color)
                y = side * (self.d / 2 + out)
                part.beam((-self.w / 2 - 0.4, y, under + 0.05), (self.w / 2 + 0.4, y, under + 0.05), 0.13, 0.13, color or p.RED)

    def posts(self, part, color=None):
        for y in (-self.d / 2 + 0.14, self.d / 2 - 0.14):
            for x in self.marks:
                x = max(-self.w / 2 + 0.14, min(self.w / 2 - 0.14, x))
                part.box(x, y, 0, 0.42, 0.42, 0.13, p.STONE, bevel=0.0)
                part.rod((x, y, 0.12), (x, y, self.h - 0.02), 0.12, color or p.PALE_WOOD, sides=6)

    def beams(self, part, color=None):
        """The beams on the posts, and a short beam with a post over each long one: the form of the roof."""
        wood, w, d = color or p.PALE_WOOD, self.w / 2, self.d / 2
        for y in (-d + 0.14, d - 0.14):
            part.beam((-w - 0.2, y, self.h - 0.08), (w + 0.2, y, self.h - 0.08), 0.17, 0.2, wood)
        for x in self.marks:
            x = max(-w + 0.14, min(w - 0.14, x))
            if self.form != "gable" and abs(x) > w - d * 0.6:
                part.beam((x, -d - 0.1, self.h + 0.02), (x, d + 0.1, self.h + 0.02), 0.15, 0.17, wood)
                continue
            part.beam((x, -d - 0.1, self.h + 0.02), (x, d + 0.1, self.h + 0.02), 0.16, 0.2, wood)
            half = self.rise * 0.5
            part.beam((x, -d * 0.5, self.h + half - 0.1), (x, d * 0.5, self.h + half - 0.1), 0.15, 0.17, wood)
            for y in (-d * 0.46, d * 0.46):
                part.box(x, y, self.h + 0.1, 0.14, 0.14, half - 0.26, wood, bevel=0.0)
            part.box(x, 0, self.h + half - 0.03, 0.14, 0.14, max(0.1, half - 0.18), wood, bevel=0.0)

    def rafters(self, part, step=0.75, tiled=0.0):
        """Rafters and battens, and tiles on the lowest rows when `tiled` is over 0."""
        for one in self.slopes():
            out = one.pitch.out
            for (u, low), high in tiles.lines(one.points, step, 0.12):
                a, b = (one.pitch.at + one.pitch.along * u + one.pitch.up * v for v in (low + 0.03, high - 0.05))
                part.beam(one.pitch.on(*a) - out * 0.04, one.pitch.on(*b) - out * 0.04, 0.09, 0.09, p.PALE_WOOD, up=out)
            for (v, low), high in tiles.lines([(v, -u) for u, v in one.points], 0.9, 0.2):
                a, b = (one.pitch.at + one.pitch.along * -u + one.pitch.up * v for u in (low + 0.02, high - 0.02))
                part.beam(one.pitch.on(*a) + out * 0.05, one.pitch.on(*b) + out * 0.05, 0.11, 0.06, p.WOOD, up=out)


def terrace(part, x0, y0, x1, y1, z, edge=True, color=None, skip=()):
    """A platform of beaten earth with a rim of flat stones. skip lists sides (front, right, back, left) with no rim."""
    if edge:
        ring = walls.rectangle(x0, y0, x1, y1)
        for n, (a, b) in enumerate(zip(ring, ring[1:] + ring[:1])):
            if n in skip:
                continue
            length = math.dist(a, b)
            count = max(1, round(length / 1.45))
            with part.along(a, b):
                for k in range(count):
                    part.box(length * (k + 0.5) / count, 0.16, 0, length / count - 0.012, 0.36, z, p.STONE, bevel=0.0)
    furniture.paving(part, x0 + 0.3, y0 + 0.3, x1 - 0.3, y1 - 0.3, z - 0.012, 1.5, colors=color or p.GROUND[:2], made=EARTH)
    if not edge:
        prism(part, [(x0, 0), (x1, 0), (x1, z - 0.02), (x0, z - 0.02)], y0, y1, color or p.EARTH_WALL)


def ground(part, points, z=0.02, soft=1, color=None):
    furniture.ground(part, points, z, color=color or p.GROUND, soft=soft, rings=3)


# --- the building site ---------------------------------------------------------------------------------


def rammed(part, a, b, height, z=0.0, thick=0.3, form=False, coarse=1.0):
    """A wall of beaten earth on the way up. With form, boards and poles still hold its last layer."""
    length = math.dist(a, b)
    with part.along(a, b, z):
        rows, count = max(1, round(height / 0.3 / coarse)), max(1, round(length / 1.6 / coarse))
        for r in range(rows):
            for k in range(count):
                part.box(length * (k + 0.5) / count, thick / 2, height * r / rows, length / count, thick - 0.02 * (r % 2), height / rows - 0.004, [p.EARTH_WALL, p.EARTH_LINE][r % 2], bevel=0.0)
        if form:
            for side in (-0.05, thick + 0.05):
                for k in range(2):
                    part.box(length / 2, side, height - 0.42 + k * 0.23, length + 0.1, 0.05, 0.22, p.PALE_WOOD, bevel=0.0, bottom=True)
            poles = max(1, round(length / 2.2))
            for k in range(poles + 1):
                for side in (-0.12, thick + 0.12):
                    part.rod((0.15 + (length - 0.3) * k / poles, side, 0), (0.15 + (length - 0.3) * k / poles, side, height + 0.35), 0.05, p.WOOD, sides=5)


def site(m, halls, lines=(), low=1.5, tiled=True, yards=(), base=None, solid=True, coarse=1.0):
    """All three steps: the marked terrace with the stone feet, the frame of wood, and then the rafters and the first walls.

    lines holds (hall, from, to) in the frame of each hall for its walls. yards holds (from, to, height) of the free walls.
    Without `solid` no earth fills the space under a raised floor. `coarse` saves triangles on a large site.
    """
    one, two, three = m.stages
    x0, y0, x1, y1 = base or _bounds(halls)
    stages.marked(one, x0, y0, x1, y1, pile=False)
    for hall in halls:
        with hall.at(one):
            z = -hall.z
            for y in (-hall.d / 2 + 0.14, hall.d / 2 - 0.14):
                for x in hall.marks:
                    x = max(-hall.w / 2 + 0.14, min(hall.w / 2 - 0.14, x))
                    one.lathe(x, y, z + 0.03, [(0.27, 0), (0.27, 0.12), (0.18, 0.18)], p.STONE, sides=8, smooth=False)
    timber(one, (x0 + x1) / 2 - (x1 - x0) * 0.16, (y0 + y1) / 2, min(3.2, (y1 - y0) * 0.45), 4)
    heap(one, (x0 + x1) / 2 + (x1 - x0) * 0.2, (y0 + y1) / 2 - 0.3)
    for part in (two, three):
        ground(part, walls.rectangle(x0 - 0.4, y0 - 0.4, x1 + 0.4, y1 + 0.4), 0.03, soft=0)
        for hall in halls:
            if solid and hall.z > 0.15:
                w, d = hall.w / 2 + 0.25, hall.d / 2 + 0.25
                with hall.at(part), part.placed(z=-hall.z):
                    prism(part, [(-w, 0.0), (w, 0.0), (w, hall.z), (-w, hall.z)], -d, d, p.EARTH_WALL)
            with hall.at(part):
                hall.posts(part)
                hall.beams(part)
        for hall, a, b in lines:
            with hall.at(part):
                rammed(part, a, b, low * (0.45 if part is two else 1.0), form=part is two, coarse=coarse)
        for a, b, height in yards:
            rammed(part, a, b, height * (0.45 if part is two else 0.9), form=part is two, coarse=coarse)
    for hall in halls:
        with hall.at(three):
            hall.rafters(three, 0.75 * coarse)
            if tiled:
                _first_tiles(three, hall)
    heap(two, x1 - 1.1, y0 + 0.5)


def _first_tiles(part, hall):
    """The lowest row of tiles lies at the eave of the front."""
    front = hall.slopes()[0]
    low = min(q[1] for q in front.points)
    f = front.pitch
    left, right = front.left + 0.1, front.right - 0.1
    k = 0.95 if hall.form != "gable" else 0.0
    corners = [f.at + f.along * u + f.up * v for u, v in ((left, low), (right, low), (right - k, low + 0.95), (left + k, low + 0.95))]
    tiles.cover(part, tiles.Slope(f, [tuple(q) for q in corners]), fine=False)


def _bounds(halls):
    xs, ys = [], []
    for hall in halls:
        a = math.radians(hall.turn)
        for x, y in hall.corners:
            xs.append(hall.x + x * math.cos(a) - y * math.sin(a))
            ys.append(hall.y + x * math.sin(a) + y * math.cos(a))
    return min(xs), min(ys), max(xs), max(ys)


def timber(part, x, y, length=2.8, count=4, turn=82.0):
    with part.placed(x, y, 0.03, turn=turn - 90):
        for side in (-0.32, 0.32):
            part.box(0, side * length, 0, count * 0.3 + 0.3, 0.12, 0.1, p.DARK_WOOD, bevel=0.0)
        for row in range(2):
            for k in range(count - row):
                u = (k - (count - row - 1) / 2) * 0.29
                part.rod((u, -length / 2 + part.rng.uniform(-0.1, 0.1), 0.23 + row * 0.24), (u, length / 2, 0.23 + row * 0.24), 0.13, p.WOOD, sides=7, end_color=p.PALE_WOOD[1])


def heap(part, x, y, size=1.5):
    """Earth for the walls, a rammer and a basket."""
    part.lump(x, y, 0, (size, size * 0.8, size * 0.32), p.EARTH_LINE, sides=9, rough=0.1)
    with part.placed(x + size * 0.72, y - size * 0.36, 0.03):
        part.rod((0, 0, 0), (0, 0, 0.22), 0.13, p.STONE, sides=7)
        part.rod((0, 0, 0.2), (0, 0, 1.15), 0.035, p.PALE_WOOD, sides=5)
    part.lathe(x - size * 0.72, y - size * 0.3, 0.02, [(0.17, 0), (0.25, 0.26)], p.BASKET, sides=8, smooth=False, top=False)
    part.lathe(x - size * 0.72, y - size * 0.3, 0.22, [(0.23, 0), (0.06, 0.12)], p.EARTH_LINE, sides=8)
