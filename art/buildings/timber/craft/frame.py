"""Rooms of squared posts and beams. Mud fills the walls, stones from the field keep the wood dry, and straw covers all."""

import bisect
import contextlib
import math
from dataclasses import dataclass, field, replace

from kit import furniture, palette as c, props, stages, walls

from shared import palette as p, sticks, straw, yard

FLOOR = 0.12  # the height of the floor of beaten earth
THICK = 0.28
OUT = 0.08  # how far a post stands before the mud
FAINT = p.DRY  # the inside, where the smoke did not reach yet

# A family changes its straw often, and a workshop waits longer. So homes are gold from far, and works are gray and brown.
WEATHERED = [c.rgb(code) for code in ("AD9160", "A08A60", "B99C66")]
AGED = {"NEW": WEATHERED, "OLD": p.GRAY, "GRAY": p.GRAY}


@contextlib.contextmanager
def _age(is_old):
    """The straw of another age, for one roof."""
    before = {name: getattr(p, name) for name in AGED}
    try:
        for name, colors in AGED.items() if is_old else ():
            setattr(p, name, colors)
        yield
    finally:
        for name, colors in before.items():
            setattr(p, name, colors)


def door(u, w=1.1, h=2.0, **style):
    return walls.door(u, w, h, FLOOR, **{"color": c.WOOD, "trim": c.DARK_WOOD, "step": False, **style})


def window(u, w=0.75, h=0.75, z=1.2):
    return walls.window(u, w, h, z, shutter=c.PALE_WOOD, trim=c.DARK_WOOD, sill=False)


@dataclass
class Room:
    """Four walls. `openings` has a list for each side: front, right, back, left. `bays` is the usual way between two posts."""

    x0: float
    y0: float
    x1: float
    y1: float
    height: float
    openings: list = field(default_factory=lambda: [[], [], [], []])
    bays: float = 1.8
    foot: float = 0.0  # it stands on a base of this height

    @property
    def corners(self):
        return walls.rectangle(self.x0, self.y0, self.x1, self.y1)

    def sides(self):
        """The number of each side, its two ends and its length."""
        corners = self.corners
        for i in range(4):
            a, e = corners[i], corners[(i + 1) % 4]
            yield i, a, e, math.dist(a, e)

    def posts(self, side, length):
        """The places of the posts between two corners: beside each wide opening, and never before a window."""
        holes = self.openings[side]
        found = []
        for u in sorted(u for o in holes if o.kind == "gap" for u in (o.low - 0.02, o.high + 0.02)):
            if found and u - found[-1] < 0.3:
                found[-1] = (found[-1] + u) / 2  # one post stands between two openings
            else:
                found.append(u)
        count = max(1, round(length / self.bays))
        for k in range(1, count):
            u = length * k / count
            if all(abs(u - q) > 0.75 for q in found) and not any(o.low - 0.3 < u < o.high + 0.3 for o in holes):
                found.append(u)
        return sorted(u for u in found if 0.35 < u < length - 0.35)

    # --- what one part of the model shows ---------------------------------------------------------------

    def draw(self, b, share=1.0):
        """The ready room. The floor belongs to the script, because each work has its own."""
        self.stones(b)
        self.mud(b, share)
        self.timber(b)

    def stones(self, b):
        if self.foot:
            return
        skip = [(i, o.low - 0.1, o.high + 0.1) for i, holes in enumerate(self.openings) for o in holes if o.z <= FLOOR + 0.01]
        walls.plinth(b, self.corners, 0.24, out=0.1, stone=0.62, color=p.FIELD_STONE, skip=skip)
        for side, a, e, _length in self.sides():
            with b.along(a, e):
                for o in self.openings[side]:
                    if o.kind == "door":
                        b.lump(o.u, -0.32, -0.05, (o.w + 0.3, 0.62, 0.17), p.FIELD_STONE[2], sides=9, rough=0.06, small=True)

    def mud(self, b, share=1.0, plain=False):
        holes = [[replace(o, kind="gap") for o in side] if plain else side for side in self.openings]
        high = self.height * share
        with b.placed(0, 0, self.foot):
            low = [] if self.foot else [(0.4, p.WET)]
            walls.enclosure(b, self.corners, high, holes, [*low, (high * 0.62, p.MUD[:3]), (9, p.MUD[1:])], [(9, FAINT)], thick=THICK, step=2.4 if plain else 0.9, cut=p.TOP)
            if share == 1 and not plain:
                self._straws(b)

    def timber(self, b, beams=True):
        """Posts at the corners and in the walls, a beam on them, and short beams that keep the corners square."""
        h = self.height
        with b.placed(0, 0, self.foot):
            for i, (x, y) in enumerate(self.corners):
                sx, sy = (1 if i in (0, 3) else -1), (1 if i < 2 else -1)
                b.box(x + sx * (0.13 - OUT), y + sy * (0.13 - OUT), 0, 0.26, 0.26, h - 0.01, c.WOOD, bevel=0.03)
            for side, a, e, length in self.sides():
                with b.along(a, e):
                    for u in self.posts(side, length):
                        b.box(u, 0.03, 0, 0.19, 0.22, h - 0.02, c.WOOD, bevel=0.025)
                    if not beams:
                        continue
                    more = 0.0 if side in (0, 2) else -0.1
                    b.beam((-more, 0.06, h - 0.1 - 0.03 * (side % 2)), (length + more, 0.06, h - 0.1 - 0.03 * (side % 2)), 0.3, 0.2, c.DARK_WOOD, bevel=0.02)
                    self._braces(b, side, length)

    def _braces(self, b, side, length):
        h, holes = self.height, self.openings[side]
        for end, way in ((0.12, 1), (length - 0.12, -1)):
            reach = sorted((end, end + way * 0.95))
            if any(o.low - 0.2 < reach[1] and o.high + 0.2 > reach[0] for o in holes) or any(reach[0] < u < reach[1] for u in self.posts(side, length)):
                continue
            b.beam((end, -0.02, h - 1.05), (end + way * 0.9, -0.02, h - 0.2), 0.12, 0.09, c.WOOD, ends=False)

    def _straws(self, b):
        """Single straws show in the mud."""
        r = b.rng
        for side, a, e, length in self.sides():
            with b.along(a, e):
                for _ in range(round(length * 2.2)):
                    u, z, long = r.uniform(0.4, length - 0.4), r.uniform(0.45, self.height - 0.4), r.uniform(0.06, 0.13)
                    if any(o.low - 0.35 < u < o.high + 0.35 and o.z - 0.3 < z < o.z + o.h + 0.3 for o in self.openings[side]):
                        continue
                    lean = r.uniform(-0.07, 0.07)
                    with b.solid():
                        b.face([(u - long, -0.022, z - lean), (u + long, -0.022, z + lean - 0.012), (u + long, -0.022, z + lean + 0.012), (u - long, -0.022, z - lean + 0.02)], b.pick(p.NEW, 0.05))

    def roof(self, part, rise, eave=0.48, ridge=0.72, layers=5, points=54, old=False):
        """Straw over the whole room. The ridge follows the longer side. Gives the roof with the frame that it needs."""
        half_x, half_y = (self.x1 - self.x0) / 2, (self.y1 - self.y0) / 2
        turned = half_y > half_x
        wide, deep = (half_y, half_x) if turned else (half_x, half_y)
        return Straw(part, ((self.x0 + self.x1) / 2, (self.y0 + self.y1) / 2, self.foot, 90 if turned else 0), wide, deep, self.height, rise, eave, ridge, layers, points, old)


class Long(straw.Roof):
    """The bundles have the same width around the whole edge. A round roof puts most of them into its corners."""

    def __init__(self, part, **sizes):
        super().__init__(part, **sizes)
        fine, (x, y) = 720, (self.wide + self.eave, self.deep + self.eave)
        line = []
        for i in range(fine + 1):
            u, v = math.cos(math.tau * i / fine), math.sin(math.tau * i / fine)
            line.append((math.copysign(abs(u) ** self.power, u) * x, math.copysign(abs(v) ** self.power, v) * y))
        self.ways = [0.0]
        for a, e in zip(line, line[1:]):
            self.ways.append(self.ways[-1] + math.dist(a, e))

    def at(self, a, t, out=0.0):
        far = (a / math.tau % 1) * self.ways[-1]
        i = bisect.bisect_right(self.ways, far) - 1
        step = (far - self.ways[i]) / (self.ways[i + 1] - self.ways[i])
        return super().at(math.tau * (i + step) / (len(self.ways) - 1), t, out)


class Straw:
    """A long roof with steep ends, as a carpenter makes it for straw."""

    def __init__(self, part, place, wide, deep, z, rise, eave, ridge, layers, points, old=False):
        self.old = old
        self.place = place
        self.sizes = dict(wide=wide, deep=deep, z=z, rise=rise, eave=eave, ridge=ridge, layers=layers, points=points, power=0.2, sag=0.05)
        self.part = part

    def _on(self, part):
        x, y, z, turn = self.place
        return part.placed(x, y, z, turn=turn)

    def draw(self):
        with self._on(self.part), _age(self.old):
            Long(self.part, **self.sizes).draw()

    def poles(self, part, count):
        with self._on(part):
            Long(part, **self.sizes).poles(part, count=count)


# --- the site ---------------------------------------------------------------------------------------------


def site(model, rooms, roofs, more=None, poles=14):
    """First the marks and the holes, then the posts with woven walls, then the mud and the wood of the roof.

    `more(part, stage)` draws the open part of a building with the same three steps.
    """
    one, two, three = model.stages
    boxes = [(room.x0, room.y0, room.x1, room.y1) for room in rooms]
    x0, y0, x1, y1 = (pick(box[i] for box in boxes) for i, pick in enumerate((min, min, max, max)))
    stages.marked(one, x0, y0, x1, y1, pile=False, earth=False)
    for room in rooms:
        for side, a, e, length in room.sides():
            with one.along(a, e):
                for u in (0.05, *room.posts(side, length)):
                    yard.hole(one, u, 0.05)
        room.stones(two)
        room.timber(two, beams=False)
        woven(two, room)
        room.stones(three)
        room.mud(three, plain=True)
        room.timber(three)
        x, y = (room.x0 + room.x1) / 2, (room.y0 + room.y1) / 2
        props.log_pile(one, x, y, 0.02, length=2.0, across=4, rows=2, radius=0.12, stakes=False)
        straw.bundle(two, x - 0.4, y, 0.02, 0.85)
        straw.bundle(two, x + 0.1, y + 0.25, 0.02, 0.85, turn=40)
    for roof in roofs:
        roof.poles(three, poles)
    for number, part in enumerate(model.stages, 1):
        if more:
            more(part, number)


def woven(part, room):
    """Sticks between the posts. The mud comes on them later."""
    for side, a, e, length in room.sides():
        marks = [0.1, *room.posts(side, length), length - 0.1]
        way = ((e[0] - a[0]) / length, (e[1] - a[1]) / length)
        for low, high in zip(marks, marks[1:]):
            if high - low < 0.5 or any(o.z < 1 and o.low < high - 0.1 and o.high > low + 0.1 for o in room.openings[side]):
                continue
            ends = [(a[0] + way[0] * u - way[1] * 0.12, a[1] + way[1] * u + way[0] * 0.12) for u in (low + 0.12, high - 0.12)]
            sticks.woven(part, *ends, 0.1 + room.foot, 1.1 + room.foot, posts=2, row=0.25)


# --- small things that every room of this time has ----------------------------------------------------------


def earth_floor(b, room, z=FLOOR):
    """Beaten earth, a little darker than the walls."""
    with b.indoors():
        furniture.ground(b, walls.rectangle(room.x0 + THICK - 0.05, room.y0 + THICK - 0.05, room.x1 - THICK + 0.05, room.y1 - THICK + 0.05), z, soft=0, rings=4)


def hearth(part, x, y, z, size=0.55):
    """A low ring of clay with a fire. Its smoke goes out through the straw."""
    part.lathe(x, y, z - 0.02, [(size * 1.15, 0), (size * 1.1, 0.16), (size * 0.92, 0.2), (size * 0.84, 0.08)], p.WET, sides=13, wobble=0.04, top=False)
    part.lathe(x, y, z + 0.03, [(size * 0.86, 0), (0.05, 0.03)], c.SOOT, sides=11)
    furniture.fire(part, x, y, z + 0.06, size * 0.95)


def log_bench(part, x, y, z, w=1.4, turn=0.0, high=0.32):
    """Half of a trunk on two short pieces."""
    with part.placed(x, y, z, turn=turn):
        part.box(0, 0, high - 0.1, w, 0.34, 0.1, c.PALE_WOOD, bevel=0.03, bottom=True)
        for side in (-1, 1):
            part.box(side * w * 0.36, 0, 0, 0.16, 0.28, high - 0.1, c.BARK, bevel=0.02)
