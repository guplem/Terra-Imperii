"""The home of a farmer: three long huts of mud under curved thatch, around a court where the women pound the rice."""

from shared import goods, palette as p, plants, walls
from shared.hut import Hut, bounds, floor, ground, site
from shared.shapes import lotus

F = 0.14
ROOF = dict(eave=0.42, side=0.4, prow=0.32, drop=0.26, layers=5, cell=1.25, finials=2, tips=2, roll=2.2)
BACK = Hut(5.8, 2.9, 2.3, 1.5, z=F, y=3.35, gaps=((0.0, 0.75),), **ROOF)
LEFT = Hut(4.3, 2.8, 2.3, 1.5, z=F, x=-3.75, y=-1.55, turn=90, gaps=((0.45, 0.75),), windows=(0.8, 0.0), **ROOF)
RIGHT = Hut(4.3, 2.8, 2.3, 1.5, z=F, x=3.75, y=-1.55, turn=-90, gaps=((-0.45, 0.75),), windows=(0.0, 0.8), **ROOF)
HUTS = (BACK, LEFT, RIGHT)
DOORS = {BACK: 0.0, LEFT: 0.45, RIGHT: -0.45}  # from the middle of the front wall
FRONT = -3.6


def build(m):
    b = m.body
    ground(b, [(-5.3, FRONT - 0.3), (0, FRONT - 0.8), (5.3, FRONT - 0.3), (5.6, 0), (4.4, 4.9), (0, 5.3), (-4.4, 4.9), (-5.6, 0)], 0.02)
    _huts(b)
    _court(b, m.interior)
    for hut in HUTS:
        hut.roof(m.roof)
    _rooms(m.interior)
    m.marker("Door", 0.1, FRONT - 1.0, 0)
    m.work((3.4, -1.15, F, 125), (-0.75, -0.65, 0.02, 180), (-1.0, 3.0, F, 180))
    m.beds((-2.1, 3.35, F + 0.37), (-3.95, -2.55, F + 0.37))
    m.marker("Store", 3.3, -2.3, F)
    _site(m)


def _huts(b):
    for hut in HUTS:
        with hut.at(b):
            w, d = hut.w / 2, hut.d / 2
            with b.placed(z=-F):
                floor(b, -w - 0.3, -d - 0.3, w + 0.3, d + 0.3, F - 0.005)
            # The windows look into the court, so their light shows from the street at night.
            windows = [walls.arch(u, 0.7, 0.8, 0.95, bars=1) for u in (1.2, 4.6)] if hut is BACK else []
            walls.house(b, hut.corners, hut.h, [[walls.door(w + DOORS[hut], 1.2, 1.95), *windows], [], [], []], step=2.0)
    # Painted lotus flowers on the two gables that look to the street.
    for hut in (LEFT, RIGHT):
        y = hut.y - hut.w / 2 - 0.02
        lotus(b, hut.x, y, F + 1.28, 0.42, color=p.LIME, ground=p.RED[0])
        for k in (-1, 1):
            lotus(b, hut.x + k * 0.86, y, F + 1.28, 0.24, color=p.LOTUS, heart=p.RED[0])


def _court(b, i):
    goods.mortar(i, -0.75, -1.35, 0.02)
    goods.mat(i, 0.95, 0.35, 0.02, 1.3, 0.9, turn=6)
    i.lump(0.95, 0.35, 0.03, (0.95, 0.6, 0.12), p.RICE, sides=9, rough=0.12, small=True)
    goods.tray(i, -1.45, -1.9, 0.02, 0.34, p.RICE)
    goods.pot(i, 1.65, 1.35, 0.02, 0.5, fill=p.WATER, ring=True)
    goods.pot(i, 1.15, 1.45, 0.02, 0.42, lid=True, ring=True)
    # The low wall to the street, and the cow of the family.
    walls.yard(b, [(-2.0, FRONT), (-0.75, FRONT)], 0.85)
    walls.yard(b, [(0.95, FRONT), (2.0, FRONT)], 0.85)
    plants.zebu(i, 0.9, -2.35, 0.02, 160, 0.72, lies=True)


def _rooms(i):
    # The room for sleep and for guests at the back.
    goods.cot(i, -2.1, 3.35, F, cover=p.BLUE)
    goods.chest(i, -0.55, 4.25, F, 0.85)
    goods.mat(i, 0.7, 3.75, F - 0.007, 1.3, 0.85)
    for x, fill in ((0.45, p.RICE), (0.95, p.SPICE[0])):
        goods.bowl(i, x, 3.75, F + 0.012, 0.24, fill=fill, foot=0.14)
    goods.shelf(i, 2.4, 3.35, F, 1.3, 1.1, 0.34, 2, lambda q, x, y, z, n: goods.pot(q, x, y, z, 0.3, p.CLAY if n % 2 else p.BLACK, sides=6), 0.36, turn=-90)
    # The kitchen on the right, with the rice of the year.
    goods.stove(i, 4.25, -0.6, F, turn=-90)
    goods.store_jar(i, 4.44, -2.98, F, 0.95)
    goods.store_jar(i, 3.6, -3.06, F, 0.8, lid=False, fill=p.RICE)
    goods.sack(i, 4.58, -2.05, F, 0.6, fill=p.GRAIN)
    goods.pot(i, 4.6, 0.08, F, 0.42, fill=p.WATER, ring=True)
    # The left hut: a bed, and the baskets of the cotton.
    goods.cot(i, -3.95, -2.55, F, cover=p.RED[0])
    goods.basket(i, -4.55, -0.1, F, 0.6, fill=p.COTTON, heaped=0.32)
    goods.basket(i, -3.88, 0.05, F, 0.5, fill=p.COTTON, heaped=0.3)
    goods.stool(i, -4.6, -0.85, F)


def _site(m):
    lines = []
    for hut in HUTS:
        w, d = hut.w / 2, hut.d / 2
        door = DOORS[hut]
        lines += [(hut, (-w, -d), (door - 0.65, -d)), (hut, (door + 0.65, -d), (w, -d)), (hut, (w, -d), (w, d)), (hut, (w, d), (-w, d)), (hut, (-w, d), (-w, -d))]
    site(m, HUTS, lines, base=bounds(HUTS))
