"""The sheepfold: a yard inside a fence of woven sticks, an open shelter with straw, and the room of the shepherd.

The middle of the yard stays free, because the game puts the sheep there.
"""

import math

from kit import furniture, lamps, palette as c, props, walls

from craft import cloth, frame
from craft.frame import FLOOR as F, Room
from shared import palette as p, sticks, yard

X, Y0, Y1 = 6.3, -4.9, 5.2  # the yard
ROOM = Room(-6.3, 1.5, -2.35, 5.2, 2.4, [[frame.window(1.05), frame.door(2.85, 1.05, 1.95)], [], [frame.window(2.0)], []])
SHELTER = (-1.75, 2.3, 6.1, 5.0, 2.0)
GATE = (-1.35, 1.35)
RUNS = [((-X, Y0), (GATE[0], Y0)), ((GATE[1], Y0), (X, Y0)), ((X, Y0), (X, Y1)), ((X, Y1), (ROOM.x1 + 0.1, Y1)), ((-X, ROOM.y0 - 0.1), (-X, Y0))]


def build(m):
    b = m.body
    furniture.ground(b, [(-6.8, -5.3), (-1.8, -6.0), (1.8, -6.0), (6.8, -5.3), (7.0, 1), (6.7, 5.6), (-6.7, 5.6), (-7.0, 1)], 0.02)
    _fence(b, ready=True)
    _gate(b)
    # The torch hangs on the gate. A stand on the ground would be in the way of the sheep.
    with m.porch.placed(GATE[0], Y0 - 0.11, 0):
        m.porch.light(*lamps.torch(m.porch, 1.25), way=(0, -1, 0))
    ROOM.draw(b)
    frame.earth_floor(b, ROOM)
    roof = ROOM.roof(m.roof, 1.35, eave=0.36, layers=4, points=42, old=True)
    roof.draw()
    _bed(m.interior)
    _shelter(b)
    # The front is open, so nobody needs to look through this roof. It stays when the roof of the room goes away.
    _cover(b).draw()
    _hay(m.interior)
    _yard(b)
    m.marker("Door", 0, -5.9, 0)
    m.work((2.4, 0.75, 0.02, 90))
    m.marker("Store", -3.7, 3.1, F)
    m.marker("StockWool_3x2x2_each4", -5.15, 2.46, 0.13)
    m.marker("SiteWood_4x1x3", 5.0, -6.9, 0)
    m.marker("SiteStraw_2x1x2", 2.5, -6.9, 0)
    frame.site(m, [ROOM], [roof], _open, poles=8)


def _cover(part):
    x0, y0, x1, y1, h = SHELTER
    return Room(x0, y0, x1, y1, h).roof(part, 1.15, eave=0.34, ridge=0.85, layers=4, points=46, old=True)


def _open(part, stage):
    if stage == 1:
        for a, e in RUNS:
            for k in range(3):
                yard.hole(part, a[0] + (e[0] - a[0]) * k / 2, a[1] + (e[1] - a[1]) * k / 2, 0.2)
        return
    _fence(part, high=0.55 if stage == 2 else 1.0)
    _shelter(part, ready=stage == 3, simple=True)
    if stage == 3:
        _cover(part).poles(part, count=8)


def _fence(b, high=1.0, ready=False):
    """Hurdles: posts in the ground, and long sticks woven between them."""
    for a, e in RUNS:
        length = math.dist(a, e)
        count = max(1, round(length / 2.4))
        way = ((e[0] - a[0]) / length, (e[1] - a[1]) / length)
        for k in range(count + 1):
            u = length * k / count
            sticks.branch(b, (a[0] + way[0] * u, a[1] + way[1] * u, -0.05), (a[0] + way[0] * u, a[1] + way[1] * u, 1.2), 0.075, bend=0.01, sides=6 if ready else 4, parts=3 if ready else 1)
            if k < count:
                low, top = u + 0.1, u + length / count - 0.1
                sticks.woven(b, (a[0] + way[0] * low, a[1] + way[1] * low), (a[0] + way[0] * top, a[1] + way[1] * top), 0.05, high, posts=2, row=0.23 if ready else 0.45, size=0.045)


def _gate(b):
    for x in GATE:
        b.box(x, Y0, 0, 0.22, 0.22, 1.75, c.WOOD, bevel=0.04)
        sticks.stones(b, [(x - 0.16, Y0 + 0.1), (x + 0.15, Y0 + 0.12), (x, Y0 - 0.18)], 0.26)
    # The gate is open: it stands inside, beside the way.
    with b.placed(GATE[1] - 0.05, Y0 + 0.36, 0.08, turn=82):
        for z in (0.12, 0.45, 0.78):
            sticks.branch(b, (0.05, 0, z), (2.1, 0, z), 0.04, c.PALE_WOOD, bend=0.006)
        for x in (0.1, 2.05):
            b.box(x, 0, 0, 0.1, 0.1, 1.05, c.WOOD, bevel=0.0, bottom=True)
        b.beam((0.12, 0.05, 0.14), (2.0, 0.05, 0.82), 0.04, 0.09, c.WOOD)


def _bed(i):
    """The bed, the crook and the jars of the shepherd. The wool lies below the window."""
    x0, y1 = ROOM.x0, ROOM.y1
    furniture.bed(i, x0 + 0.78, y1 - 1.3, F, blanket=c.OCHRE, w=0.9)
    i.lump(-3.7, 3.3, F - 0.02, (1.3, 0.9, 0.05), p.HIDE, sides=11, rough=0.12, small=True)
    furniture.shelf(i, -3.5, y1 - 0.5, F, w=1.2, h=1.3, rows=3, goods=lambda part, x, y, z: props.jar(part, x, y, z, 0.24))
    sticks.branch(i, (ROOM.x1 - 0.5, 2.2, F), (ROOM.x1 - 0.36, 2.2, 1.85), 0.03, c.PALE_WOOD, bend=0.01)


def _shelter(b, ready=True, simple=False):
    x0, y0, x1, y1, h = SHELTER
    for k, x in enumerate((x0 + 0.2, x0 + 2.75, x0 + 5.2, x1 - 0.2)):
        for y in (y0, y1 - 0.15):
            if simple:
                sticks.branch(b, (x, y, -0.05), (x, y, h - 0.02), 0.085, bend=0.01, sides=5, parts=1)
                continue
            sticks.stones(b, [(x, y)], 0.34)
            sticks.fork(b, x, y, h - 0.05, 0.085, bend=0.01)
    if ready:
        for y in (y0, y1 - 0.15):
            sticks.branch(b, (x0 - 0.05, y, h), (x1 + 0.05, y, h + 0.02), 0.08, bend=0.004, sides=7)
        for a, e in ((x0 + 0.3, x0 + 2.65), (x0 + 2.85, x0 + 5.1), (x0 + 5.3, x1 - 0.3)):
            sticks.woven(b, (a, y1 - 0.15), (e, y1 - 0.15), 1.05, h - 0.12, posts=2 if simple else 4, row=0.45 if simple else 0.2)
        with b.indoors():
            furniture.ground(b, walls.rectangle(x0 + 0.1, y0 + 0.05, x1 - 0.1, y1 - 0.25), 0.045, color=c.STRAW[1], soft=0, rings=4)


def _hay(i):
    # A long rack with hay at the wall, and straw to lie on.
    y1 = SHELTER[3] - 0.15
    for x in (0.2, 2.2, 4.2):
        i.box(x, y1 - 0.5, 0.05, 0.1, 0.5, 0.95, c.WOOD, bevel=0.0)
    for y, z in ((y1 - 0.78, 0.95), (y1 - 0.28, 0.98), (y1 - 0.5, 0.42)):
        i.beam((0.0, y, z), (4.4, y, z), 0.07, 0.09, c.PALE_WOOD)
    for k in range(9):
        x = 0.35 + k * 0.46
        i.beam((x, y1 - 0.52, 0.42), (x, y1 - 0.78, 0.95), 0.035, 0.035, c.PALE_WOOD, ends=False)
    for k in range(4):
        i.lump(0.75 + k * 1.0, y1 - 0.5, 0.55, (1.15, 0.42, 0.55), c.STRAW, sides=8, rough=0.16)
    i.lump(5.35, y1 - 0.75, 0.04, (1.1, 1.0, 0.85), c.STRAW, sides=9, rough=0.14)
    for x, y in ((-0.8, 3.4), (2.0, 3.1), (4.3, 3.3)):
        i.lump(x, y, 0.03, (1.3, 0.9, 0.16), c.STRAW, sides=8, rough=0.16, small=True)


def _yard(b):
    # The trough with water is one hollow trunk, against the left fence.
    with b.placed(-5.35, -1.6, 0.02, turn=90):
        for y in (-0.3, 0.3):
            b.box(0, y, 0.06, 2.5, 0.12, 0.38, c.BARK, bevel=0.04)
        for x in (-1.2, 1.2):
            b.box(x, 0, 0.06, 0.12, 0.6, 0.36, c.BARK, bevel=0.03)
        b.box(0, 0, 0, 2.3, 0.5, 0.14, c.WOOD, bevel=0.0)
        b.face([(-1.14, -0.24, 0.35), (1.14, -0.24, 0.35), (1.14, 0.24, 0.35), (-1.14, 0.24, 0.35)], c.WATER)
    # The place of the shears: a low bench with a fleece, and baskets with wool.
    frame.log_bench(b, 3.35, 0.75, 0.02, 1.5, turn=90, high=0.36)
    b.lump(3.35, 0.75, 0.37, (0.5, 1.05, 0.2), cloth.WOOL, sides=9, rough=0.12, smooth=True)
    yard.basket(b, 4.35, 1.35, 0.02, 0.72, fill=cloth.WOOL)
    yard.basket(b, 4.5, 0.45, 0.02, 0.62, fill=cloth.WOOL)
    # A line with fleeces to dry, along the right fence.
    for y in (-3.9, -0.9):
        sticks.fork(b, 5.2, y, 1.64, 0.06, turn=0, bend=0.01)
    sticks.branch(b, (5.2, -4.05, 1.68), (5.2, -0.75, 1.68), 0.035, c.PALE_WOOD, bend=0.004)
    for k, y in enumerate((-3.35, -2.4, -1.45)):
        cloth.fleece(b, 5.2, y, 1.72, 0.72, cloth.WOOL[k])
    frame.log_bench(b, -5.3, ROOM.y0 - 0.45, 0.02, 1.3, high=0.4)
    props.pot(b, -4.25, ROOM.y0 - 0.4, 0.02, 0.4)
    yard.block(b, ROOM.x1 + 0.1, ROOM.y0 - 0.45, 0.4, 0.2)
