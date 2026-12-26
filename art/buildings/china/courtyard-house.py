"""The home of a rich family: a gate, a court, the hall at the back, a kitchen beside the gate, and a tower that watches.

The house of the handbook has 20 x 26 m. This one has 15 x 18 m, and it keeps all of these parts.
"""

import math

from kit import furniture

from shared import frame, goods, palette as p, plants, tiles, walls
from shared.hall import Hall, ground, heap, site, terrace

X, Y0, Y1 = 7.35, -8.85, 8.85
F, UP = 0.13, 0.48  # the floors of the low rooms and of the hall
TILE = dict(col=0.62, row=2.0)
HALL = Hall(11.4, 4.6, 2.8, 1.75, z=UP, y=5.6, eave=1.0, side=0.6, bays=5, form="hip", tails=1.6, fine=False, **TILE)
# The roof of the wing ends just before the eave of the hall.
WING = Hall(5.7, 3.3, 2.5, 1.05, z=F, x=-5.5, y=-1.05, turn=90, eave=0.55, side=0.35, bays=3, fine=False, tails=1.8, wood=p.RED, **TILE)
KITCHEN = Hall(5.6, 3.3, 2.5, 1.05, z=F, x=5.5, y=-5.85, turn=-90, eave=0.55, side=0.4, bays=2, fine=False, tails=1.8, wood=p.RED, **TILE)
GATE = Hall(3.0, 1.7, 2.75, 0.62, z=0.0, y=Y0 + 0.55, eave=0.55, side=0.35, bays=1, fine=False, tails=0.6, crest=0.24, wood=p.RED, col=0.42, row=1.1)
TOWER = Hall(3.4, 3.4, 2.75, 1.0, z=F, x=-5.4, y=-6.95, eave=0.6, bays=1, form="hip", fine=False)


def build(m):
    b = m.body
    _court(b)
    _hall(b)
    _wing(b)
    _kitchen(b)
    _gate(b)
    _tower(b)
    r = m.roof
    for one in (HALL, WING, KITCHEN, GATE):
        one.roof(r)
    _upper_tower(r)
    _hall_rooms(m.interior)
    _side_rooms(m.interior)
    m.marker("Door", 0, Y0 - 1.2, 0)
    m.work((5.05, -5.3, F, 90), (0.0, 4.35, UP, 180), (-4.75, -2.1, F, -90), (1.7, -0.6, 0.05, 90))
    m.beds((-4.75, 6.65, UP + 0.35), (4.75, 6.65, UP + 0.35), (-6.1, 0.45, F + 0.35))
    m.marker("Store", 5.0, -7.75, F)
    _site(m)


def _court(b):
    ground(b, [(-X - 0.2, Y0 - 0.5), (0, Y0 - 1.3), (X + 0.2, Y0 - 0.5), (X + 0.35, 0), (X + 0.2, Y1 + 0.2), (-X - 0.2, Y1 + 0.2), (-X - 0.35, 0)], 0.02, soft=0)
    # Bricks on the ground from the gate to the hall, and across to the side rooms.
    furniture.paving(b, -1.0, Y0 + 1.6, 1.0, 2.2, 0.036, 0.67, colors=p.STONE)
    furniture.paving(b, -3.6, -1.1, -1.03, -0.1, 0.034, 0.67, colors=p.STONE)
    furniture.paving(b, 1.03, -5.2, 3.6, -4.2, 0.034, 0.67, colors=p.STONE)
    # The free walls between the houses.
    lime = [(0.4, p.EARTH_FOOT), (9, p.LIME)]
    side = X - 0.15
    for line in ([(-3.62, Y0 + 0.3), (-1.55, Y0 + 0.3)], [(1.55, Y0 + 0.3), (3.8, Y0 + 0.3)], [(side, -3.0), (side, Y1 - 0.15), (-side, Y1 - 0.15), (-side, 1.85)], [(-side, -3.95), (-side, -5.2)]):
        walls.yard(b, line, 2.05, 0.28, lime, step=2.6, fine=False)
    # A pond with a stone rim, bamboo, a rock and a table of stone.
    with b.placed(4.3, -0.4, 0):
        b.lathe(0, 0, 0, [(1.32, 0), (1.3, 0.24), (1.08, 0.26), (1.02, 0.1)], p.ROCK, sides=9, smooth=False, top=False, wobble=0.07)
        goods.disc(b, 0, 0, 0.13, 1.1, p.WATER, 9)
        for x, y in ((0.4, 0.35), (0.1, 0.55), (-0.45, -0.3), (0.55, -0.2)):
            goods.disc(b, x, y, 0.142, 0.19, p.LEAF, 6)
        b.lathe(0.42, 0.33, 0.14, [(0.03, 0), (0.1, 0.09), (0.02, 0.13)], p.rgb("E7B9AE"), sides=6)
    plants.rock(b, 5.95, 0.9, 0, (0.95, 0.8, 1.25))
    plants.rock(b, 5.6, 1.45, 0, (0.6, 0.55, 0.6))
    plants.bamboo(b, 6.35, -1.0, 0, 5, 3.6, 0.8)
    goods.jar(b, -3.1, 1.6, 0.02, 0.62, p.GLAZE, fill=p.WATER)


def _hall(b):
    """The hall stands on its terrace. Its front opens to the court between red posts."""
    y0 = HALL.y - 2.3
    terrace(b, -6.15, y0 - 1.0, 6.15, HALL.y + 2.55, UP)
    for k in range(2):
        b.box(0, y0 - 1.0 - 0.17 - k * 0.32, 0, 2.6, 0.34, UP - 0.16 * (k + 1), p.STONE, bevel=0.03)
    with HALL.at(b):
        w, d = 5.7, 2.3
        holes = [[walls.lattice(1.35, 1.5, 0.95, 0.95, 4), walls.lattice(3.3, 0.9, 0.95, 0.95, 4), walls.door(5.7, 1.7, 2.2), walls.lattice(8.1, 0.9, 0.95, 0.95, 4), walls.lattice(10.05, 1.5, 0.95, 0.95, 4)], [], [], []]
        walls.house(b, HALL.corners, HALL.h, holes, step=1.8)
        ring = HALL.corners
        frame.studs(b, ring[0], ring[1], [0.05, 2.35, 4.35, 7.05, 9.05, 11.35], HALL.h, (0.72,), skip=[(4.7, 6.7)])
        frame.studs(b, ring[1], ring[2], [0.05, 4.55], HALL.h)
        frame.studs(b, ring[3], ring[0], [0.05, 4.55], HALL.h)
        for x in (-2.75, 2.75):
            walls.inner(b, (x, -d + 0.27), (x, d - 0.27), HALL.h - 0.01, [walls.gap(1.0, 1.0, 2.05)])
        with b.indoors():
            furniture.boards(b, -w + 0.27, -d + 0.27, w - 0.27, d - 0.27, 0.007, 0.6, p.WOOD)
        # The posts of the veranda, with their brackets and the beam that carries the eave.
        top = HALL.h - 0.8 * HALL.rise / d - 0.2
        for x in (-5.5, -3.3, -1.35, 1.35, 3.3, 5.5):
            frame.column(b, x, -d - 0.78, 0, top - 0.5, 0.125)
            frame.bracket(b, x, -d - 0.78, top - 0.5, wide=0.95)
        b.beam((-6.0, -d - 0.78, top + 0.08), (6.0, -d - 0.78, top + 0.08), 0.17, 0.17, p.RED)
        for line in ((-5.5, -1.35), (1.35, 5.5)):
            frame.rail(b, [(x, -d - 0.78) for x in line], 0, 0.55, posts=2.2, cross=False)


def _room(b, one, holes, rail=()):
    with one.at(b):
        walls.house(b, one.corners, one.h, holes, step=1.8)
        ring = one.corners
        for n, (a, c) in enumerate(zip(ring, ring[1:] + ring[:1])):
            long = math.dist(a, c)
            frame.studs(b, a, c, [min(long - 0.05, max(0.05, long * k / one.bays)) for k in range(one.bays + 1)] if n % 2 == 0 else [0.05, long - 0.05], one.h, rail)
        with b.indoors():
            furniture.paving(b, -one.w / 2 + 0.26, -one.d / 2 + 0.26, one.w / 2 - 0.26, one.d / 2 - 0.26, 0.006, 1.6, colors=p.GROUND, made=furniture.EARTH)


def _wing(b):
    _room(b, WING, [[walls.lattice(1.1, 1.2, 0.85, 1.05, 5), walls.door(3.3, 1.2, 2.0), walls.lattice(4.75, 0.9, 0.85, 1.05, 4)], [], [], []])


def _kitchen(b):
    _room(b, KITCHEN, [[walls.door(2.15, 1.2, 2.0), walls.lattice(4.4, 1.2, 0.85, 1.05, 5)], [], [], []])


def _gate(b):
    """Two thick posts of wall, a red door of two leaves with rings, and a roof."""
    for s in (-1, 1):
        b.box(s * 1.28, GATE.y, 0, 0.44, 1.7, GATE.h, p.LIME, bevel=0.0)
        b.box(s * 1.28, GATE.y, 0, 0.5, 1.76, 0.4, p.STONE, bevel=0.03)
        with b.placed(s * 1.03, GATE.y + 0.12, 0.05, turn=s * -78 if s > 0 else 78):
            b.box(-s * 0.48, 0, 0, 0.94, 0.07, 2.2, p.RED[0], bevel=0.0, bottom=True)
            for z in (0.35, 1.7):
                for k in range(3):
                    b.box(-s * (0.18 + k * 0.29), 0, z, 0.07, 0.12, 0.07, p.BRONZE, bevel=0.0, bottom=True)
            b.lathe(-s * 0.72, -0.05, 1.05, [(0.08, 0), (0.08, 0.13)], p.BRONZE, sides=7, bottom=True)
    b.box(0, GATE.y + 0.1, 2.28, 2.5, 0.3, 0.24, p.RED, bevel=0.0, bottom=True)
    b.box(0, GATE.y, 0, 2.12, 1.7, 0.05, p.STONE[0], bevel=0.0)
    for y in (-0.75, 0.75):
        b.box(0, GATE.y + y, 2.52, 3.06, 0.2, 0.24, p.RED, bevel=0.0, bottom=True)


def _tower(b):
    with TOWER.at(b):
        walls.house(b, TOWER.corners, TOWER.h, [[walls.lattice(1.7, 0.7, 0.7, 1.35, 4)], [walls.door(2.4, 1.1, 2.0)], [], []], step=1.7)
        ring = TOWER.corners
        for n, (a, c) in enumerate(zip(ring, ring[1:] + ring[:1])):
            frame.studs(b, a, c, [0.05, 3.35] if n < 2 else [0.05, 1.7, 3.35], TOWER.h)
        with b.indoors():
            furniture.paving(b, -1.44, -1.44, 1.44, 1.44, 0.006, 1.5, colors=p.GROUND, made=furniture.EARTH)


def _upper_tower(r):
    """Two more floors, each one smaller, with a roof around each. A guard sees the whole street from the balcony."""
    with TOWER.at(r):
        roof = dict(fine=False, col=0.64, row=2.5)
        h = TOWER.h
        tiles.hipped(r, -1.7, -1.7, 1.7, 1.7, h, 0.85, eave=0.6, tails=0, cap=False, **roof)
        _floor(r, 1.3, h + 0.3, 2.15, 2)
        tiles.hipped(r, -1.3, -1.3, 1.3, 1.3, h + 2.45, 0.62, eave=0.55, tails=0, cap=False, **roof)
        _floor(r, 0.98, h + 2.6, 1.75, 1, False)
        tiles.hipped(r, -0.98, -0.98, 0.98, 0.98, h + 4.35, 0.85, eave=0.6, tails=0, **roof)


def _floor(r, half, z, tall, bars, balcony=True):
    r.box(0, 0, z, half * 2 - 0.1, half * 2 - 0.1, tall, p.LIME, bevel=0.0)
    deck = z + 0.5
    if balcony:
        r.box(0, 0, deck, half * 2 + 0.7, half * 2 + 0.7, 0.1, p.WOOD, bevel=0.0, bottom=True)
        line = half + 0.29
        frame.rail(r, [(-line, -line), (line, -line), (line, line), (-line, line), (-line, -line)], deck + 0.1, 0.42, posts=3.3, cross=False)
    low, high = (deck + 0.42, 0.78) if balcony else (z + 0.7, 0.6)
    for turn in range(4):
        with r.placed(turn=90 * turn):
            r.box(-half + 0.06, -half + 0.06, z, 0.17, 0.17, tall, p.RED, bevel=0.0)
            r.box(0, -half + 0.03, z + tall - 0.2, half * 2, 0.12, 0.2, p.RED, bevel=0.0, bottom=True)
            # Dark windows with bars on each side.
            wide = half * 0.86
            r.box(0, -half + 0.02, low, wide, 0.08, high, p.SOOT, bevel=0.0, bottom=True)
            for k in range(bars + 2):
                r.box(-wide / 2 + wide * k / (bars + 1), -half, low - 0.02, 0.07, 0.1, high + 0.04, p.RED, bevel=0.0)
            for level in (low - 0.08, low + high):
                r.box(0, -half, level, wide + 0.16, 0.12, 0.08, p.RED, bevel=0.0, bottom=True)


def _hall_rooms(i):
    # The hall: the master sits before a painted screen, and the guests sit on two rows of mats.
    goods.screen(i, 0, 7.2, UP, 2.6, 1.6)
    i.box(0, 6.35, UP, 2.1, 1.0, 0.22, p.LACQUER, bevel=0.0)
    i.box(0, 6.35, UP + 0.22, 1.95, 0.86, 0.035, p.BASKET[0], bevel=0.0)
    goods.low_table(i, 0, 5.45, UP, 1.3, 0.45, 0.3)
    goods.vase(i, -0.42, 5.45, UP + 0.3, 0.3)
    goods.bowl(i, 0.05, 5.45, UP + 0.3, 0.18, fill=p.MILLET[1])
    goods.bowl(i, 0.4, 5.42, UP + 0.3, 0.18, p.INK, fill=p.RED[1])
    for s in (-1, 1):
        goods.lamp(i, s * 1.45, 6.4, UP, 0.95)
        goods.mat(i, s * 1.95, 4.55, UP + 0.007, 0.85, 1.7)
        goods.low_table(i, s * 1.55, 4.6, UP, 0.8, 0.4, 0.26, turn=90)
        goods.bowl(i, s * 1.55, 4.42, UP + 0.26, 0.16)
        goods.bowl(i, s * 1.55, 4.8, UP + 0.26, 0.16, p.GLAZE[0])
        # The bedrooms.
        goods.bed(i, s * 4.75, 6.65, UP, cover=p.RED[1] if s < 0 else p.BLUE_GREEN, w=1.4, rich=True)
        goods.chest(i, s * 3.4, 7.2, UP, 0.95)
        goods.lamp(i, s * 3.65, 6.4, UP, 0.7)
        goods.mat(i, s * 4.3, 4.35, UP + 0.007, 1.6, 0.95, color=p.HEMP, edge=p.RED[0])
    goods.low_table(i, 4.3, 4.4, UP, 0.9, 0.42, 0.28)
    i.lathe(4.3, 4.45, UP + 0.29, [(0.13, 0), (0.14, 0.02), (0.02, 0.03)], p.BRONZE, sides=9, smooth=False)
    # A long zither (se) lies on its mat.
    with i.placed(-4.3, 4.38, UP + 0.02, turn=5):
        i.box(0, 0, 0.09, 1.35, 0.3, 0.09, p.WOOD, bevel=0.0, bottom=True)
        for s in (-1, 1):
            i.box(s * 0.55, 0, 0, 0.07, 0.28, 0.1, p.INK, bevel=0.0)
        for k in range(5):
            i.box(0, -0.11 + k * 0.055, 0.187, 1.2, 0.012, 0.012, p.SILK, bevel=0.0, bottom=True)


def _side_rooms(i):
    # The room of the writer, with a bed for the son and shelves full of rolls of bamboo strips.
    goods.bed(i, -6.1, 0.45, F, cover=p.GREEN, w=1.1)
    goods.mat(i, -5.9, -2.1, F + 0.006, 1.0, 1.4, turn=0)
    goods.low_table(i, -5.65, -2.1, F, 1.1, 0.45, 0.32, turn=90)
    for k in range(6):
        i.box(-5.65, -2.35 + k * 0.075, F + 0.33, 0.3, 0.06, 0.012, p.BAMBOO, bevel=0.0)
    i.box(-5.65, -1.75, F + 0.33, 0.13, 0.1, 0.03, p.INK, bevel=0.0)
    goods.shelf(i, -6.6, -2.95, F, 1.4, 1.45, 0.36, 3, _roll, 0.24, turn=90)
    goods.chest(i, -4.6, -3.35, F, 0.8, color=p.WOOD)
    # The kitchen at the gate.
    places, top = goods.stove(i, 6.35, -5.0, F, 1.9, 0.85, turn=90, pots=2, chimney=0.75)
    goods.steamer(i, 6.35, -5.0 + places[0], F + top, 3, 0.32)
    goods.pot(i, 6.35, -5.0 + places[1], F + top, p.MILLET[0])
    goods.table(i, 5.0, -3.75, F, 1.4, 0.6, 0.72)
    for k in range(3):
        goods.bun(i, 4.65 + k * 0.25, -3.8, F + 0.72, 0.19)
    i.lump(5.5, -3.75, F + 0.72, (0.3, 0.24, 0.13), p.LEAF, sides=6, small=True)
    goods.vat(i, 6.55, -7.0, F, 0.34, 0.62, fill=p.WATER)
    goods.jar(i, 6.6, -7.85, F, 0.72, lid=True)
    goods.sack(i, 5.95, -8.15, F, 0.6, fill=p.MILLET[1])
    # The foot of the tower: a ladder to the guard, spears in a stand and a drum.
    furniture.ladder(i, (-6.3, -6.45, F), (-6.3, -5.6, F + 2.6), 0.45, 8)
    with i.placed(-5.6, -8.15, F):
        for z in (0.35, 1.0):
            i.box(0, 0.05, z, 1.2, 0.07, 0.08, p.DARK_WOOD, bevel=0.0, bottom=True)
        for x in (-0.55, 0.55):
            i.box(x, 0.05, 0, 0.09, 0.3, 1.15, p.DARK_WOOD, bevel=0.0)
        for k in range(4):
            x = -0.33 + k * 0.22
            i.rod((x, -0.03, 0), (x, -0.01, 1.95), 0.022, p.PALE_WOOD, sides=5)
            i.lathe(x, -0.01, 1.93, [(0.02, 0), (0.05, 0.08), (0.005, 0.3)], p.IRON, sides=4)


def _roll(part, x, y, z, n):
    """A book: strips of bamboo that a cord holds, rolled up."""
    part.rod((x, y - 0.13, z + 0.075), (x, y + 0.13, z + 0.075), 0.075, p.BAMBOO, sides=6)
    part.rod((x, y - 0.03, z + 0.075), (x, y + 0.02, z + 0.075), 0.082, p.RED[0], sides=6)


def _site(m):
    h = (5.7, 2.3)
    a = [(HALL, (-h[0], -h[1]), (-0.9, -h[1])), (HALL, (0.9, -h[1]), (h[0], -h[1])), (HALL, h, (-h[0], h[1]))]
    for one in (WING, KITCHEN):
        w, d = one.w / 2, one.d / 2
        a += [(one, (w, -d), (w, d)), (one, (w, d), (-w, d)), (one, (-w, d), (-w, -d))]
    w = TOWER.w / 2
    a += [(TOWER, (-w, -w), (w, -w)), (TOWER, (-w, w), (-w, -w))]
    yards = [((X - 0.1, Y1 - 0.2), (X - 0.1, -2.8), 1.8), ((-X + 0.4, 3.0), (-X + 0.4, Y1 - 0.2), 1.8)]
    site(m, [HALL, WING, KITCHEN, TOWER, GATE], a, 1.6, tiled=False, yards=yards, base=(-X, Y0, X, Y1), coarse=2.3)
    heap(m.stages[2], 1.6, -1.0, 1.6)
