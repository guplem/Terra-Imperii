"""The first mill: under a round roof of straw, an animal turns two heavy stones. The grain waits in the room behind."""

import math

from kit import furniture, lamps, palette as c, props, walls

from craft import frame
from craft.frame import FLOOR as F, Room
from shared import palette as p, sticks, straw, yard

R, CX, CY, H = 3.35, -2.0, -1.0, 2.45
ROOM = Room(1.1, -2.2, 5.0, 3.6, 2.6, [
    [frame.window(2.75)],
    [frame.door(2.9, 1.3, 2.05), frame.window(4.9)],
    [frame.window(1.9)],
    [frame.window(1.0), walls.gap(3.6 + 1.0 + 0.2, 1.2, 2.05, 0.08)],
])
POSTS = [(CX + math.cos(a) * R, CY + math.sin(a) * R) for a in (math.radians(22.5 + 45 * k) for k in range(8))]


def build(m):
    b = m.body
    _ring(b, ready=True)
    ROOM.draw(b)
    frame.earth_floor(b, ROOM)
    roof = ROOM.roof(m.roof, 1.6, old=True)
    roof.draw()
    with m.roof.placed(CX, CY, 0):
        _cone(m.roof).draw()
    with b.indoors():
        _stones(b)
    _tools(m.interior)
    _grain(m.interior)
    _yard(b)
    with m.porch.placed(POSTS[6][0], POSTS[6][1] - 0.04, 0):
        m.porch.light(*lamps.bowl(m.porch, 1.6), way=(0, -1, 0))
    m.marker("Door", CX, CY - R - 1.15, 0)
    m.work((CX, CY - 2.0, 0.08, 90), (CX, CY + 2.1, 0.08, -90), (3.0, 0.4, F, 180))
    m.marker("Store", 3.45, 1.4)
    m.marker("StockGrain_2x2x1", 4.07, 2.7)
    m.marker("StockFlour_3x3x2", 3.85, -1.12)
    m.marker("SiteWood_4x1x3", 3.7, -4.2, 0)
    m.marker("SiteStraw_2x1x2", 1.6, -5.4, 0)
    m.marker("SiteStone_2x1x1", 4.3, -5.5, 0)
    frame.site(m, [ROOM], [roof], _open, poles=8)


def _cone(part):
    return straw.Roof(part, R + 0.05, R + 0.05, H + 0.1, 2.15, eave=0.5, ridge=0.08, points=40, layers=5, power=1.0, sag=0.0)


def _open(part, stage):
    """The round part has no walls: only posts, a beam and the poles of the roof."""
    if stage == 1:
        for x, y in POSTS:
            yard.hole(part, x, y)
        return
    _ring(part, beams=stage == 3)
    if stage == 3:
        with part.placed(CX, CY, 0):
            _cone(part).poles(part, count=8)


def _ring(b, beams=True, ready=False):
    for n, (x, y) in enumerate(POSTS):
        sticks.stones(b, [(x, y)], 0.42)
        sticks.fork(b, x, y, H - 0.06, 0.1, turn=22.5 + 45 * n + 90, bend=0.012)
    for n, (a, e) in enumerate(zip(POSTS, POSTS[1:] + POSTS[:1])):
        if beams:
            sticks.branch(b, (*a, H + 0.02 * (n % 2)), (*e, H + 0.02 * (n % 2)), 0.085, bend=0.006, sides=7)
        # Low screens keep the wind from the flour. The front and the way to the grain stay open.
        if n in (1, 2, 3, 4, 6):
            way = ((e[0] - a[0]) / math.dist(a, e), (e[1] - a[1]) / math.dist(a, e))
            sticks.woven(b, (a[0] + way[0] * 0.16, a[1] + way[1] * 0.16), (e[0] - way[0] * 0.16, e[1] - way[1] * 0.16), 0.06, 0.95, posts=4 if ready else 2, row=0.18 if ready else 0.4)


def _stones(i):
    """A ring of rock, and on it a stone like an hourglass that turns with a beam."""
    ring = [(CX + math.cos(a) * (R + 0.1), CY + math.sin(a) * (R + 0.1)) for a in (math.tau * k / 16 for k in range(16))]
    furniture.ground(i, ring, 0.08, color=c.EARTH[1], soft=0, rings=4)
    x, y = CX, CY
    i.lathe(x, y, 0.08, [(1.0, 0), (1.04, 0.22), (0.96, 0.44)], p.FIELD_STONE, sides=13, smooth=False, wobble=0.04)
    i.lathe(x, y, 0.5, [(0.93, 0), (0.6, 0.05)], c.GRAIN, sides=12)
    i.lathe(x, y, 0.54, [(0.66, 0), (0.7, 0.12), (0.42, 0.52), (0.42, 0.68), (0.64, 1.02), (0.62, 1.12), (0.54, 1.12), (0.3, 0.9)], p.FIELD_STONE[3], sides=12, crease={1, 5, 6})
    i.lathe(x, y, 1.5, [(0.48, 0), (0.12, 0.12)], c.GRAIN, sides=11)
    for turn in (28, 208):
        with i.placed(x, y, 1.14, turn=turn):
            i.beam((0.32, 0, 0), (1.95, 0, 0), 0.13, 0.13, c.WOOD, bevel=0.025)
            i.beam((1.85, 0, -0.4), (1.85, 0, 0.06), 0.08, 0.08, c.DARK_WOOD, up=(0, 1, 0))
            i.beam((1.85, -0.35, -0.4), (1.85, 0.35, -0.4), 0.07, 0.07, c.DARK_WOOD)
            sticks.tie(i, (0.46, 0, 0), (1, 0, 0), 0.11, turns=3)
    # The path of the animals is worn into the floor.
    for k in range(18):
        a, e = math.tau * k / 18, math.tau * (k + 1) / 18
        i.face([(x + math.cos(t) * r, y + math.sin(t) * r, 0.092) for t, r in ((a, 1.5), (a, 2.2), (e, 2.2), (e, 1.5))], i.pick(c.EARTH[2], 0.03))


def _tools(i):
    props.sack(i, CX - 2.55, CY - 0.6, 0.08, 0.65)
    props.sack(i, CX - 2.5, CY + 0.15, 0.08, 0.6, open_top=c.WHITE)
    yard.basket(i, CX + 1.2, CY - 2.35, 0.08, 0.6, fill=c.STRAW)
    straw.bundle(i, CX - 1.4, CY + 2.55, 0.08, 0.8, turn=20)


def _grain(i):
    # A bin of woven sticks with loose grain.
    x, y = 2.45, 2.65
    for a, e in (((x - 1.0, y - 0.62), (x + 1.0, y - 0.62)), ((x - 1.02, y + 0.6), (x - 1.02, y - 0.6)), ((x + 1.02, y - 0.6), (x + 1.02, y + 0.6))):
        sticks.woven(i, a, e, F + 0.02, F + 0.85, posts=4, row=0.17)
    i.lump(x, y + 0.02, 0.2, (1.8, 1.1, 1.0), c.GRAIN, sides=10, rough=0.05, smooth=True)
    # Beside the bin and at the front wall there is free room: the game puts the grain and the flour there.
    furniture.table(i, 1.95, 0.95, F, 1.0, 0.6, color=c.PALE_WOOD)
    i.lathe(1.85, 0.95, 0.87, [(0.22, 0), (0.26, 0.1), (0.24, 0.1), (0.2, 0.03)], c.WOOD[1], sides=10)
    yard.basket(i, 4.4, 1.35, F, 0.7, fill=c.GRAIN)


def _yard(b):
    # A trough from one trunk, for the animals.
    with b.placed(-5.75, -2.7, 0, turn=80):
        b.box(0, 0, 0.1, 1.5, 0.5, 0.36, c.BARK, bevel=0.05)
        b.lump(0, 0, 0.36, (1.3, 0.4, 0.2), c.STRAW, sides=8, rough=0.15)
        for x in (-0.5, 0.5):
            b.box(x, 0, 0, 0.16, 0.6, 0.14, p.FIELD_STONE, bevel=0.03)
    props.sack(b, CX + 1.75, CY - R - 0.2, 0, 0.65)
    yard.basket(b, 2.2, ROOM.y0 - 0.5, 0, 0.55, fill=c.GRAIN)
    yard.block(b, 4.4, ROOM.y0 - 0.45, 0.42, 0.22)
    # A worn stone from the mill leans no more: it lies beside the way.
    b.lathe(CX - 1.95, CY - R - 0.2, -0.02, [(0.52, 0), (0.54, 0.12), (0.5, 0.22), (0.12, 0.22)], p.FIELD_STONE[1], sides=11, smooth=False)
