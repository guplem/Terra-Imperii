"""The mill and steam kitchen: grain becomes flour at the left, and steam bakes the bread at the right. The front is open."""

from kit import furniture

from shared import frame, goods, palette as p, tiles, walls
from shared.hall import Hall, ground, heap, site, terrace, timber

F = 0.2
HALL = Hall(12.8, 6.2, 3.05, 2.05, z=F, y=0.45, eave=0.95, side=0.7, bays=4, wood=p.RED, wall=p.EARTH_WALL)
X, D = 6.4, 3.1


def build(m):
    b = m.body
    ground(b, [(-7.0, -4.3), (0, -5.0), (7.0, -4.3), (7.3, 0), (6.9, 4.0), (0, 4.3), (-6.9, 4.0), (-7.3, 0)], 0.02)
    terrace(b, -X - 0.4, HALL.y - D - 0.75, X + 0.4, HALL.y + D + 0.35, F)
    b.box(0.2, HALL.y - D - 0.95, 0, 2.6, 0.42, 0.1, p.STONE, bevel=0.02)
    _house(b)
    _outside(b)
    _roof(m.roof)
    _mill(m.interior)
    _kitchen(m.interior)
    m.marker("Door", 0.2, -4.6, 0)
    m.work((3.2, 0.85, F, 180), (-4.55, 0.1, F, 180), (-3.45, 2.2, F, 90), (1.0, 0.15, F, -90))
    m.marker("Store", -0.2, 2.3, F)
    _site(m)


def _house(b):
    with HALL.at(b):
        # Earth walls at the back and at the sides. The front has only posts, brackets and a low rail.
        ring = [(X, -D), (X, D), (-X, D), (-X, -D)]
        holes = [[walls.lattice(2.2, 1.2, 0.8, 1.2, 6), walls.lattice(4.4, 1.0, 0.8, 1.2, 5)], [walls.lattice(u, 1.2, 0.7, 1.75, 6) for u in (1.6, 6.4, 11.2)], [walls.lattice(2.0, 1.2, 0.8, 1.2, 6)]]
        walls.open_house(b, ring, HALL.h, holes, walls.layers(HALL.h), walls.EARTH_ROOM)
        for k, (a, c) in enumerate(zip(ring, ring[1:])):
            long = 12.8 if k == 1 else 6.2
            count = 4 if k == 1 else 2
            frame.studs(b, a, c, [min(long - 0.05, max(0.05, long * n / count)) for n in range(count + 1)], HALL.h)
        for x in HALL.marks:
            x = max(-X + 0.12, min(X - 0.12, x))
            frame.column(b, x, -D + 0.13, 0, HALL.h - 0.7, 0.14)
            frame.bracket(b, x, -D + 0.13, HALL.h - 0.7, wide=1.25)
        b.beam((-X - 0.3, -D + 0.13, HALL.h - 0.1), (X + 0.3, -D + 0.13, HALL.h - 0.1), 0.2, 0.2, p.RED)
        b.beam((-X, -D + 0.13, HALL.h - 0.86), (X, -D + 0.13, HALL.h - 0.86), 0.11, 0.17, p.RED)
        frame.rail(b, [(-X + 0.2, -D + 0.13), (-3.35, -D + 0.13)], 0, 0.7)
        frame.rail(b, [(3.35, -D + 0.13), (X - 0.2, -D + 0.13)], 0, 0.7)
        with b.indoors():
            furniture.paving(b, -X + 0.27, -D + 0.05, X - 0.27, D - 0.27, 0.006, 1.6, colors=p.GROUND, made=furniture.EARTH)


def _roof(r):
    HALL.roof(r)
    # The steam leaves through a long raised roof over the stove.
    tiles.lantern(r, 3.2, HALL.y, F + HALL.h + HALL.rise + 0.36, 3.2, 1.0, 0.5, 0.44)


def _mill(i):
    goods.quern(i, -4.55, 1.35, F, turn=0, r=0.5)
    goods.trip_hammer(i, -2.2, 2.2, F, turn=0)
    goods.fan(i, -4.7, -1.55, F, turn=0)
    i.lump(-3.0, -1.55, F, (0.9, 0.7, 0.12), p.OLD_THATCH, sides=8, rough=0.15, small=True)
    for k, (x, y) in enumerate(((-5.75, 0.6), (-5.75, 1.3), (-5.7, 2.0), (-5.75, 2.75), (-5.05, 2.85))):
        goods.sack(i, x, y, F, 0.64, fill=p.MILLET[0] if k in (1, 4) else None)
    goods.measure(i, -3.6, 0.35, F, 0.36, fill=p.FLOUR)
    goods.basket(i, -5.85, -0.3, F, 0.5, fill=p.FLOUR)


def _kitchen(i):
    # One long stove with four pots. Towers of steamers stand on them.
    places, top = goods.stove(i, 3.45, 2.1, F, length=4.5, deep=0.95, h=0.66, pots=4, chimney=0)
    for n, u in enumerate(places):
        x = 3.45 + u
        if n == 3:
            goods.pot(i, x, 2.1, F + top, p.WATER)
        else:
            goods.steamer(i, x, 2.1, F + top, (4, 3, 5)[n], 0.36, lid=n != 1)
    # The table for the dough, with flour and round buns in rows.
    goods.table(i, 0.15, 0.15, F, 1.9, 0.85, 0.78, turn=90)
    i.box(0.15, 0.3, F + 0.785, 0.6, 1.2, 0.012, p.FLOUR, bevel=0.0)
    for k in range(8):
        goods.bun(i, 0.02 + (k % 2) * 0.26, 0.02 + (k // 2) * 0.24, F + 0.797, 0.19)
    i.lump(0.15, -0.5, F + 0.78, (0.42, 0.34, 0.2), p.BUN[0], sides=8, rough=0.06, smooth=True, small=True)
    # Shelves for bowls, jars of water, firewood and noodles that dry on a rod.
    goods.shelf(i, 5.85, -0.55, F, 1.9, 1.5, 0.4, 3, lambda q, x, y, z, n: goods.bowl(q, x, y, z, 0.28) if n % 3 else goods.jar(q, x, y, z, 0.28), 0.42, turn=-90)
    goods.vat(i, 0.55, 3.0, F, 0.38, 0.7, fill=p.WATER)
    goods.jar(i, -0.35, 3.1, F, 0.7, lid=True)
    goods.firewood(i, 5.75, -1.6, F, 0.9, 5, 3, turn=0)
    for x in (2.1, 4.1):
        i.box(x, -0.5, F, 0.5, 0.09, 0.07, p.DARK_WOOD, bevel=0.0)
        i.box(x, -0.5, F, 0.08, 0.08, 1.5, p.DARK_WOOD, bevel=0.0)
    i.rod((1.9, -0.5, F + 1.5), (4.3, -0.5, F + 1.5), 0.035, p.BAMBOO, sides=6)
    for k in range(9):
        x = 2.28 + k * 0.2
        for side in (-1, 1):
            i.box(x, -0.5 + side * 0.045, F + 0.62 + 0.1 * (k % 2), 0.13, 0.025, 0.92 - 0.1 * (k % 2), p.BUN, bevel=0.0, bottom=True)
        i.box(x, -0.5, F + 1.535, 0.13, 0.115, 0.02, p.BUN[0], bevel=0.0)


def _outside(b):
    # A stand sells the bread to the street.
    goods.table(b, 4.9, -3.85, 0.02, 2.2, 0.75, 0.72)
    goods.steamer(b, 4.15, -3.85, 0.74, 2, 0.3, lid=False)
    goods.steamer(b, 4.9, -3.85, 0.74, 1, 0.3, lid=False)
    goods.steamer(b, 5.62, -3.85, 0.74, 3, 0.3)
    goods.barrow(b, -4.4, -4.1, 0.02, turn=0)
    goods.jar(b, -6.35, -2.95, F, 0.55, lid=True)


def _site(m):
    a = [(HALL, (X, -D), (X, D)), (HALL, (X, D), (-X, D)), (HALL, (-X, D), (-X, -D))]
    site(m, [HALL], a, 1.9)
    timber(m.stages[1], -1.5, -1.0, 3.0, 4, 6)
    heap(m.stages[2], 3.2, -1.2, 1.3)
