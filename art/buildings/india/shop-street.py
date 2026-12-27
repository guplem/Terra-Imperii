"""A part of the shop street: three open shops under three curved roofs. One cooks rice, one sells cloth, one sells spices and sugar."""

from kit import props

from shared import goods, palette as p, walls
from shared.hut import Hut, bounds, floor, ground, site

F = 0.16
D = 3.4  # the depth of a shop
Y = 1.6
ROOF = dict(bays=(2, 1), side=0.35, prow=0.4, drop=0.22, layers=5, cell=1.1, tips=2, roll=1.9)
# Their ridges go away from the street, so each gable is a sign.
RICE = Hut(D, 2.8, 2.35, 1.35, z=F, x=-3.6, y=Y, turn=-90, eave=0.2, windows=(0.0, 0.9), finials=2, **ROOF)
CLOTH = Hut(D + 0.3, 3.3, 2.95, 1.7, z=F, x=0.0, y=Y, turn=-90, eave=0.26, windows=(0.0, 1.15), finials=2, wall=p.LIME, **ROOF)
SPICE = Hut(D, 2.8, 2.35, 1.35, z=F, x=3.6, y=Y, turn=-90, eave=0.2, windows=(0.0, 0.9), finials=2, **ROOF)
SHOPS = (RICE, CLOTH, SPICE)
CANVAS = ([p.RED[0], p.COTTON], [p.BLUE, p.COTTON], [p.GOLD, p.COTTON])


def build(m):
    b = m.body
    ground(b, [(-5.4, -3.0), (0, -3.5), (5.4, -3.0), (5.6, 0.4), (5.2, 3.8), (0, 4.0), (-5.2, 3.8), (-5.6, 0.4)], 0.02)
    for shop, canvas in zip(SHOPS, CANVAS):
        _shop(b, shop, canvas)
        shop.roof(m.roof)
    _rice(m.interior)
    _cloth(m.interior)
    _spice(m.interior)
    m.marker("Door", 0, -3.5, 0)
    m.work((-3.3, 0.55, F, -90), (0.1, 1.3, F, 0), (3.3, 1.2, F, 0), (-1.85, -1.6, 0.02, 180))
    m.marker("Store", 0.4, 1.95, F)
    _site(m)


def _shop(b, shop, canvas):
    """Three walls, two posts and a low counter. The awning shades the buyers."""
    w, d, h = shop.d / 2, shop.w / 2, shop.h
    with b.placed(shop.x, shop.y, 0):
        floor(b, -w - 0.12, -d - 0.15, w + 0.12, d + 0.15, F - 0.006)
        with b.placed(0, 0, F):
            bands = walls.lime(0.35) if shop is CLOTH else walls.mud(h)
            walls.open_house(b, [(w, -d), (w, d), (-w, d), (-w, -d)], h, outside=bands)
            for s in (-1, 1):
                b.box(s * (w - 0.1), -d - 0.02, 0, 0.18, 0.2, h, p.TIMBER if shop is not CLOTH else p.RED, bevel=0.0)
            b.box(0, -d + 0.02, h - 0.2, w * 2, 0.16, 0.18, p.TIMBER, bevel=0.0, bottom=True)
            front, back = -d - 1.5, -d - 0.06
            props.awning(b, -w + 0.05, w - 0.05, front, back, 1.98, 2.24 if shop is not CLOTH else 2.62, canvas, stripes=6, rows=2, valance=0.2)
            for s in (-1, 1):
                b.rod((s * (w - 0.16), front + 0.03, -F), (s * (w - 0.16), front + 0.03, 2.0), 0.04, p.BAMBOO, sides=5)


def _rice(i):
    """Hot rice from two round stoves, in bowls on a high foot."""
    x, y = RICE.x, RICE.y - D / 2
    for deep, fill in ((0.62, p.RICE), (1.62, p.SPICE[0])):
        goods.stove(i, x - 0.64, y + deep, F, turn=90, r=0.33, fill=fill)
    goods.bench(i, x - 0.3, y - 0.72, 0.02, 1.6, 0.5, 0.42)
    for k in range(4):
        goods.bowl(i, x - 0.9 + k * 0.4, y - 0.72, 0.44, 0.24, fill=(p.RICE, p.RICE, p.SPICE[0], p.RICE)[k], foot=0.1)
    goods.sack(i, x - 0.82, y + 2.8, F, 0.62, fill=p.RICE)
    goods.sack(i, x - 0.2, y + 2.8, F, 0.6)
    goods.store_jar(i, x + 0.72, y + 2.74, F, 0.8, lid=False, fill=p.WATER)
    goods.firewood(i, x + 0.8, y + 1.85, F, 0.55, 4, 3, turn=90)


def _cloth(i):
    """White cotton and red, blue and gold veils. New cloth hangs on a pole, and the rest lies in rolls."""
    x, y = CLOTH.x, CLOTH.y - CLOTH.w / 2
    i.box(x - 0.42, y + 0.5, F, 1.8, 0.8, 0.34, p.TIMBER, bevel=0.02)
    # Two heaps of rolls. The upper rolls lie in the gaps between the lower ones.
    for n, u in enumerate((-1.13, -0.4)):
        for k in range(3):
            i.rod((x + u + k * 0.19, y + 0.22, F + 0.43), (x + u + k * 0.19, y + 0.8, F + 0.43), 0.09, p.CLOTH[(k + n) % 4], sides=7)
        for k in range(2):
            i.rod((x + u + 0.095 + k * 0.19, y + 0.25, F + 0.575), (x + u + 0.095 + k * 0.19, y + 0.77, F + 0.575), 0.085, p.CLOTH[(k + n + 3) % 4], sides=7)
    i.rod((x - 1.35, y + 3.1, F + 2.1), (x + 1.35, y + 3.1, F + 2.1), 0.035, p.BAMBOO, sides=5)
    for s in (-1, 1):
        i.box(x + s * 1.3, y + 3.1, F, 0.08, 0.08, 2.14, p.DARK_TIMBER, bevel=0.0)
        i.box(x + s * 1.3, y + 3.1, F, 0.1, 0.5, 0.07, p.DARK_TIMBER, bevel=0.0)
    goods.hung(i, (x - 1.15, y + 3.1), (x + 0.1, y + 3.1), F + 2.13, [p.COTTON, p.RED[0]], 1.3, 0.55, p.GOLD)
    goods.shelf(i, x - 1.18, y + 2.2, F, 1.3, 1.25, 0.36, 3, lambda q, u, v, z, n: q.box(u, v, z, 0.3, 0.26, 0.16, p.CLOTH[n % 6], bevel=0.03), 0.36, turn=90)
    goods.chest(i, x + 1.02, y + 2.85, F, 0.7, turn=0)


def _spice(i):
    """Open sacks of spice, cakes of brown sugar, mangoes and garlands."""
    x, y = SPICE.x, SPICE.y - D / 2
    for k, fill in enumerate(p.SPICE):
        goods.sack(i, x - 1.0 + k * 0.43, y - 0.62, 0.02, 0.46, fill=fill)
    i.box(x - 0.4, y + 0.45, F, 1.4, 0.62, 0.36, p.TIMBER, bevel=0.02)
    for k in range(9):
        i.lathe(x - 0.96 + (k % 3) * 0.24, y + 0.24 + (k // 3) * 0.21, F + 0.36, [(0.11, 0), (0.1, 0.06), (0.04, 0.11)], p.SUGAR, sides=6)
    goods.basket(i, x - 0.12, y + 0.62, F + 0.36, 0.36, fill=p.MANGO[2], things=p.MANGO, count=6)
    goods.basket(i, x + 0.08, y + 0.3, F + 0.36, 0.36, fill=p.GARLAND[0], things=p.GARLAND, count=6)
    goods.garland(i, (x - 1.12, y + 0.2, F + 2.1), (x + 1.12, y + 0.2, F + 2.1), 0.18, 9)
    goods.shelf(i, x + 0.95, y + 2.2, F, 1.4, 1.25, 0.34, 3, lambda q, u, v, z, n: goods.pot(q, u, v, z, 0.28, p.CLAY if n % 3 else p.BLACK, lid=n % 2 == 0, sides=6), 0.33, turn=-90)
    goods.store_jar(i, x - 0.74, y + 2.72, F, 0.85)
    goods.sack(i, x - 0.05, y + 2.8, F, 0.58)


def _site(m):
    lines = []
    for shop in SHOPS:
        w, d = shop.w / 2, shop.d / 2
        lines += [(shop, (w, d), (-w, d)), (shop, (-w, d), (-w, -d)), (shop, (-w, -d), (w, -d))]
    x0, _, x1, y1 = bounds(SHOPS)
    site(m, SHOPS, lines, base=(x0, -2.4, x1, y1))
