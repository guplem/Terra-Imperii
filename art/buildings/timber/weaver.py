"""The weaver: a wide opening shows the loom to the street, and long cloths in the colors of wool dry beside the house."""

from kit import furniture, palette as c, walls

from craft import cloth, frame
from craft.frame import FLOOR as F, Room
from shared import palette as p, sticks, yard

HOUSE = Room(-4.5, -2.3, 1.9, 3.3, 2.75, [
    [walls.gap(2.15, 2.7, 2.25, F), frame.window(5.05)],
    [frame.door(1.35, 1.05), frame.window(4.0)],
    [frame.window(1.6), frame.window(4.8)],
    [frame.window(2.8)],
])
X0, Y0, X1, Y1 = HOUSE.x0, HOUSE.y0, HOUSE.x1, HOUSE.y1
LOOM = (-2.35, 1.75)


def build(m):
    b = m.body
    furniture.ground(b, [(-5.0, -3.6), (-1, -4.2), (3.0, -4.1), (5.2, -3.3), (5.3, 1), (5.0, 3.6), (1.5, 3.7), (-4.9, 3.7), (-5.2, 0)], 0.02)
    HOUSE.draw(b)
    frame.earth_floor(b, HOUSE)
    roof = HOUSE.roof(m.roof, 2.1, old=True)
    roof.draw()
    _front(b)
    _line(b)
    _vats(b)
    _loom(m.interior)
    _things(m.interior)
    m.marker("Door", X0 + 2.15, Y0 - 1.0, 0)
    m.work((-2.35, 0.62, F, 180), (0.25, -0.3, F, 60))
    m.marker("Store", 0.4, 1.6, F)
    m.marker("StockWool_2x2x1", 0.82, 2.2, 0.13)
    m.marker("StockClothes_2x2x1", -0.45, 2.2, 0.13)
    m.marker("SiteWood_4x1x4", 2.6, -5.0, 0)
    m.marker("SiteStraw_2x1x2", -0.4, -4.9, 0)
    frame.site(m, [HOUSE], [roof], _open)


def _open(part, stage):
    if stage > 1:
        _poles(part)


def _front(b):
    x = X0 + 2.15
    b.lump(x, Y0 - 0.3, -0.05, (2.8, 0.7, 0.16), p.FIELD_STONE[2], sides=11, rough=0.05, small=True)
    b.beam((-0.3, Y0 + 0.05, 2.32), (-0.3, Y0 - 1.0, 2.32), 0.07, 0.08, c.DARK_WOOD)
    with b.placed(-0.3, Y0 - 0.6, 0, turn=90):
        cloth.hang(b, 0, 0, 2.3, 0.62, 1.05, c.RED, c.YELLOW)
    frame.log_bench(b, 1.1, Y0 - 0.42, 0.02, 1.2, high=0.4)
    cloth.folded(b, 1.1, Y0 - 0.42, 0.42, 3)
    yard.basket(b, X0 + 0.25, Y0 - 0.45, 0.02, 0.62, fill=cloth.WOOL)


def _poles(b):
    for x in (3.0, 4.6):
        for y in (-2.9, 1.0):
            sticks.fork(b, x, y, 2.33, 0.07, turn=0, bend=0.012)
        sticks.branch(b, (x, -3.15, 2.4), (x, 1.25, 2.4), 0.045, c.PALE_WOOD, bend=0.004)


def _line(b):
    """Cloths over two high rods in the yard. They tell the work from far."""
    _poles(b)
    looks = [
        (3.0, [(-2.2, 0.95, 1.55, 0, 3), (-1.05, 1.0, 1.75, 3, 1), (0.2, 1.05, 1.5, 1, 3)]),
        (4.6, [(-2.15, 1.0, 1.7, 2, 0), (-0.95, 0.95, 1.45, 4, 3), (0.2, 1.0, 1.65, 5, 2)]),
    ]
    for x, cloths in looks:
        with b.placed(x, 0, 0, turn=90):
            for y, wide, long, tone, edge in cloths:
                cloth.hang(b, y, 0, 2.44, wide, long, cloth.DYES[tone], cloth.DYES[edge])


def _vats(b):
    """Two hollow trunks with color, behind the cloths."""
    for x, y, size, tone in ((3.15, 2.35, 0.6, c.RED), (4.4, 2.5, 0.52, c.TEAL)):
        b.lathe(x, y, 0.02, [(size * 0.95, 0), (size, size * 0.95), (size * 0.84, size * 0.98), (size * 0.82, size * 0.7)], c.BARK, sides=12, smooth=False, top=False, wobble=0.03)
        b.lathe(x, y, 0.02 + size * 0.78, [(size * 0.85, 0), (0.05, 0.01)], tone, sides=12)
    sticks.branch(b, (3.0, 2.0, 0.42), (3.42, 2.9, 1.2), 0.035, c.PALE_WOOD)


def _loom(i):
    """Threads hang from a beam, and weights of clay pull them down. The cloth grows from the top."""
    x, y = LOOM
    wide, high = 2.3, 2.1
    top = y + 0.36
    for side in (-1, 1):
        k = x + side * wide / 2
        i.beam((k, y - 0.1, F), (k, y + 0.42, F + high), 0.12, 0.12, c.WOOD)
        i.beam((k, y + 0.42, F + high - 0.06), (k, y + 0.62, F), 0.08, 0.08, c.WOOD)
        i.beam((k, y + 0.14, F + 0.95), (k, y - 0.2, F + 1.0), 0.06, 0.06, c.PALE_WOOD)
    i.rod((x - wide / 2 - 0.16, top, F + high), (x + wide / 2 + 0.16, top, F + high), 0.08, c.PALE_WOOD, sides=7)
    cloth.hang(i, x, top - 0.11, F + high, 1.7, 0.95, c.RED, c.YELLOW)
    i.rod((x - wide / 2 - 0.1, y - 0.2, F + 1.0), (x + wide / 2 + 0.1, y - 0.2, F + 1.0), 0.032, c.PALE_WOOD, sides=5)
    for k in range(16):
        u = x - 0.82 + 1.64 * k / 15
        i.beam((u, y + 0.04, F + 0.26), (u, top - 0.12, F + high - 0.94), 0.026, 0.016, c.LINEN, up=(0, 1, 0), ends=False)
        i.box(u, y + 0.04, F + 0.09 + (k % 2) * 0.03, 0.085, 0.1, 0.19, c.CLAY, bevel=0.0, taper=0.62, bottom=True)


def _things(i):
    # A place to spin at the window, with wool and yarn.
    yard.block(i, 0.95, -0.75, F + 0.42, 0.19)
    yard.basket(i, 1.25, -1.45, F, 0.55, fill=cloth.WOOL)
    # Yarn in all colors on the back wall, and a shelf with finished clothes.
    i.rod((-0.7, Y1 - 0.42, 1.95), (1.35, Y1 - 0.42, 1.95), 0.03, c.WOOD, sides=5)
    for x in (-0.6, 1.25):
        i.beam((x, Y1 - 0.24, 1.93), (x, Y1 - 0.46, 1.93), 0.05, 0.05, c.WOOD)
    for k, tone in enumerate(cloth.DYES):
        i.lathe(-0.42 + k * 0.32, Y1 - 0.42, 1.44, [(0.04, 0), (0.09, 0.1), (0.07, 0.38), (0.045, 0.54)], i.pick(tone, 0.04), sides=6)
    furniture.shelf(i, X0 + 0.5, -0.6, F, w=1.5, h=1.5, rows=3, turn=90, goods=lambda part, x, y, z: part.box(x, y, z, 0.27, 0.24, 0.15, cloth.DYES, bevel=0.0))
