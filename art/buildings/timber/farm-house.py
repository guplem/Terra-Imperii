"""The farm: a long house, a barn with hay, a kitchen garden and a yard with a cart, all of timber, mud and straw."""

from kit import carts, furniture, lamps, palette as c, props, walls

from craft import frame
from craft.frame import FLOOR as F, Room
from shared import palette as p, sticks, straw, yard

HOUSE = Room(-5.4, -0.2, 1.85, 5.0, 2.5, [
    [frame.window(1.3, 0.85), frame.door(3.6, 1.15), frame.window(5.9, 0.85)],
    [],
    [frame.window(1.9), frame.window(5.4)],
    [frame.window(2.6)],
])
BARN = Room(2.08, -3.4, 6.4, 5.0, 2.95, [
    [walls.gap(2.15, 2.6, 2.6, 0.0)],
    [walls.slit(1.6, z=1.9, h=0.6), walls.gap(4.2, 1.3, 1.1, 1.3), walls.slit(6.8, z=1.9, h=0.6)],
    [walls.slit(2.2, z=1.9, h=0.6)],
    [],
], bays=1.6)
HX0, HY0, HX1, HY1 = HOUSE.x0, HOUSE.y0, HOUSE.x1, HOUSE.y1
BX0, BY0, BX1, BY1 = BARN.x0, BARN.y0, BARN.x1, BARN.y1


def build(m):
    b = m.body
    furniture.ground(b, [(-6.2, -5.4), (0, -6.1), (6.6, -5.2), (6.9, -2), (2.2, -0.3), (-5.2, -0.2), (-6.6, -2.5)], 0.02)
    HOUSE.draw(b)
    BARN.draw(b)
    frame.earth_floor(b, HOUSE)
    with b.indoors():
        furniture.ground(b, walls.rectangle(BX0 + 0.26, BY0 + 0.02, BX1 - 0.26, BY1 - 0.26), 0.06, color=c.STRAW[1], soft=0, rings=4)
    roofs = [HOUSE.roof(m.roof, 1.75, layers=4, points=40), BARN.roof(m.roof, 1.75, layers=4, points=40, old=True)]
    for roof in roofs:
        roof.draw()
    _pergola(b)
    _garden(b)
    _yard(b)
    with m.porch.placed(BX0 + 0.06, BY0 - 0.08, 0):
        m.porch.light(*lamps.bowl(m.porch, 1.7), way=(0, -1, 0))
    _home(m.interior)
    _hay(m.interior)
    m.marker("Door", 0.2, -5.6, 0)
    m.work((-2.3, -4.0, 0.02, -90), (4.2, -1.6, 0.06, 0), (-4.4, 3.3, F, 180), (5.1, 1.2, 0.06, 90))
    m.beds((0.05, 3.65, 0.59), (1.05, 3.65, 0.59))
    m.marker("Store", 4.2, 2.6, 0.06)
    m.marker("StockGrain_5x2x2_each3", 2.99, 0.3, 0.06, 90)
    m.marker("StockStoneFieldTools_1x1x3", 2.75, -2.2, 0.06, 90)
    m.marker("StockWoodFieldTools_1x1x3", 3.27, -2.2, 0.06, 90)
    m.marker("SiteWood_4x1x4", 4.2, -7.3, 0)
    m.marker("SiteClay_3x1x2", 1.5, -7.2, 0)
    # The goods of iron.
    m.marker("StockMetalFieldTools_1x1x3", 3.70, -2.21, 0.06, 90)
    frame.site(m, [HOUSE, BARN], roofs, poles=9)


def _pergola(b):
    """A vine gives shade to a table before the door."""
    y = HY0 - 1.9
    xs = (HX0 + 0.5, HX0 + 3.0, HX0 + 5.4)
    for x in xs:
        sticks.fork(b, x, y, 2.2, 0.075, turn=0, bend=0.012)
    sticks.branch(b, (xs[0] - 0.4, y, 2.27), (xs[2] + 0.4, y, 2.29), 0.065, bend=0.005, sides=5)
    for k in range(6):
        x = xs[0] - 0.2 + k * (xs[2] - xs[0] + 0.4) / 5
        sticks.branch(b, (x, y - 0.35, 2.36), (x, HY0 - 0.02, 2.33), 0.045, c.WOOD, bend=0.006, sides=4, parts=1)
    props.vine(b, [(xs[0], y), (xs[1] - 0.3, y + 0.8), (xs[1] + 0.4, y + 0.2), (xs[2] - 0.6, y + 1.0)], 2.42, leaves=9)
    furniture.table(b, HX0 + 1.5, y + 0.85, 0.02, 1.4, 0.7, color=c.PALE_WOOD)
    frame.log_bench(b, HX0 + 1.5, y + 0.3, 0.02, 1.3, high=0.4)
    props.pot(b, HX0 + 1.3, y + 0.85, 0.77, 0.24)
    props.loaf(b, HX0 + 1.75, y + 0.85, 0.77, 0.3)
    props.amphora(b, HX0 + 4.75, HY0 - 0.4, 0.02, 0.8)


def _garden(b):
    """Rows of vegetables behind a low fence of sticks."""
    x0, x1, y0, y1 = -6.2, -2.9, -5.4, -2.75
    for k in range(4):
        y = y0 + 0.4 + k * 0.62
        low = [(x0 + 0.2, y - 0.24, 0.0), (x1 - 0.2, y - 0.24, 0.0), (x1 - 0.2, y + 0.24, 0.0), (x0 + 0.2, y + 0.24, 0.0)]
        high = [(x0 + 0.3, y - 0.12, 0.13), (x1 - 0.3, y - 0.12, 0.13), (x1 - 0.3, y + 0.12, 0.13), (x0 + 0.3, y + 0.12, 0.13)]
        b.loft([low, high], c.BARK[1], smooth=False)
        for n in range(6):
            size, tall = b.rng.uniform(0.26, 0.38), 1.7 if k == 1 else 0.8
            b.lump(x0 + 0.5 + n * 0.46, y, 0.1, (size, size, size * tall), [c.LEAF[(k + 1) % 4], c.LEAF[k % 4]], sides=6, rough=0.22, vary=0.07, small=True)
    for a, e in (((x0, y1), (x0, y0)), ((x0 + 0.1, y0), (x1, y0)), ((x1, y0 + 0.1), (x1, y1 - 0.9))):
        sticks.woven(b, a, e, 0.05, 0.62, posts=2, row=0.22)


def _yard(b):
    with b.placed(-0.4, -4.4, 0.02, turn=24):
        carts.cart(b)
    # A stack of hay around a pole.
    for low, wide, tall in ((0.0, 1.0, 0.95), (0.6, 0.86, 0.8), (1.12, 0.6, 0.8)):
        b.lathe(5.4, -4.8, low, [(wide * 0.86, 0), (wide, 0.07), (wide * 0.93, tall * 0.5), (wide * 0.35, tall)], lambda *_: b.pick(p.NEW, 0.035), sides=13, top=low > 1, wobble=0.07, smooth=False)
    b.rod((5.4, -4.8, 1.7), (5.42, -4.8, 2.25), 0.04, c.WOOD, sides=5)
    # A house for the hens, on legs, with a roof of straw.
    with b.placed(1.25, -1.3, 0, turn=-8):
        for x in (-0.4, 0.4):
            for y in (-0.3, 0.3):
                b.box(x, y, 0, 0.08, 0.08, 0.5, c.DARK_WOOD, bevel=0.0)
        b.box(0, 0, 0.45, 1.0, 0.8, 0.55, p.MUD, bevel=0.03, bottom=True)
        b.box(0.1, -0.41, 0.52, 0.28, 0.03, 0.34, c.SOOT, bevel=0.0)
        b.lathe(0, 0, 0.94, [(0.78, 0), (0.76, 0.06), (0.4, 0.32), (0.1, 0.46)], p.OLD, sides=9, smooth=False, bottom=True, wobble=0.05)
        b.beam((0.1, -0.42, 0.52), (0.1, -1.05, 0.03), 0.24, 0.03, c.WOOD)
    props.log_pile(b, HX0 - 0.5, 2.2, 0, length=1.6, across=4, rows=3, radius=0.12)
    yard.basket(b, BX1 + 0.42, -2.4, 0, 0.6, fill=c.LEAF[0])
    props.bush(b, HX0 - 0.5, 4.6, 0, 0.8)
    props.bush(b, BX1 + 0.6, 4.4, 0, 0.7)


def _home(i):
    walls.partition(i, (-0.7, HY0 + 0.26), (-0.7, HY1 - 0.26), HOUSE.height - 0.1, [walls.gap(1.3, 1.0, 2.0, F)], [(9, p.DRY)], cut=p.TOP)
    frame.hearth(i, -4.45, 4.15, F, 0.45)
    props.pot(i, -3.75, 4.45, F, 0.34, c.SOOT)
    furniture.table(i, -2.9, 2.1, F, 2.0, 0.75, color=c.PALE_WOOD)
    for y in (2.85, 1.35):
        frame.log_bench(i, -2.9, y, F, 1.8, high=0.38)
    props.loaf(i, -3.4, 2.1, 0.87, 0.3)
    yard.basket(i, -2.8, 2.1, 0.87, 0.34, fill=c.FRUIT[0])
    furniture.shelf(i, -2.2, 4.5, F, w=1.7, h=1.5, rows=3, goods=lambda part, x, y, z: props.jar(part, x, y, z, 0.27))
    yard.basket(i, -4.75, 0.65, F, 0.66, fill=c.GRAIN)
    yard.basket(i, -4.0, 0.5, F, 0.55, fill=c.FRUIT[3])
    for x, tone in ((0.05, c.BLUE), (1.05, c.OCHRE)):
        furniture.bed(i, x, 3.65, F, blanket=tone, w=0.92)
    i.lump(0.6, 1.7, F - 0.02, (1.5, 1.0, 0.05), p.HIDE, sides=11, rough=0.12, small=True)
    furniture.chest(i, 0.95, 0.6, F, 0.95, turn=180, color=c.PALE_WOOD)


def _hay(i):
    # Loose hay at the back and a stall for the ox on the right. The game puts the grain and the tools on the left.
    i.lump(3.5, 3.85, 0.05, (2.2, 1.7, 1.5), c.STRAW, sides=11, rough=0.12)
    i.lump(5.05, 3.95, 0.05, (1.8, 1.4, 1.0), c.STRAW, sides=9, rough=0.12)
    for y in (0.0, 2.4):
        for x in (4.75, 5.95):
            i.box(x, y, 0.05, 0.13, 0.13, 1.35, c.WOOD, bevel=0.0)
        for z in (0.55, 1.1):
            i.beam((4.6, y, z), (6.05, y, z), 0.07, 0.1, c.PALE_WOOD)
    i.box(5.75, 1.2, 0.05, 0.5, 1.6, 0.45, c.WOOD, bevel=0.0)
    i.lump(5.75, 1.2, 0.4, (0.45, 1.5, 0.25), c.STRAW, sides=8)
    # The plough is one strong branch, with a point that the fire made hard.
    with i.placed(5.2, -1.6, 0.06, turn=70):
        sticks.branch(i, (-0.2, 0, 0.12), (1.7, 0, 0.6), 0.055, c.WOOD, bend=0.01)
        i.beam((-0.55, 0, 0.08), (0.62, 0, 0.04), 0.12, 0.11, c.DARK_WOOD)
        sticks.branch(i, (-0.45, 0, 0.1), (-0.85, 0, 0.95), 0.04, c.PALE_WOOD, bend=0.01)
    straw.bundle(i, 5.85, -0.65, 0.06, 0.8)
