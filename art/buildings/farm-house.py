"""The farm: a long house, a barn with hay, a kitchen garden and a yard with a cart."""

import math

from kit import carts, furniture, joinery, palette as c, props, roofs, stages, walls

HX0, HX1, HY0, HY1, H = -5.4, 2.0, -0.2, 5.0, 2.8
BX0, BX1, BY0, BY1, BH = 2.0, 6.4, -3.4, 5.0, 3.4


def build(m):
    b = m.body
    yard = [(-6.2, -5.4), (0, -6.1), (6.6, -5.2), (6.9, -2), (2.2, -0.3), (-5.2, -0.2), (-6.6, -2.5)]
    furniture.ground(b, yard, 0.02)
    _house(m)
    _barn(m)
    _pergola(b)
    _garden(b)
    _yard(b)
    with b.indoors():
        furniture.boards(b, HX0 + 0.2, HY0 + 0.2, HX1 - 0.2, HY1 - 0.2, 0.12, 0.42)
        furniture.ground(b, walls.rectangle(BX0 + 0.3, BY0 + 0.02, BX1 - 0.3, BY1 - 0.3), 0.06, color=c.STRAW[1], soft=0, rings=4)
    _home(m.interior)
    _hay(m.interior)
    m.marker("Door", 0.2, -5.6, 0)
    m.work((-2.3, -4.0, 0.02, -90), (4.2, -1.6, 0.06, 0), (-4.4, 3.45, 0.12, 180), (5.1, 1.2, 0.06, 90))
    m.beds((0.2, 3.7, 0.59), (1.2, 3.7, 0.59))
    m.marker("Store", 4.2, 2.6, 0.06)
    m.marker("StockGrain_5x2x2_each3", 2.95, 0.3, 0.06, 90)
    m.marker("StockStoneFieldTools_1x1x3", 2.68, -2.2, 0.06, 90)
    m.marker("StockWoodFieldTools_1x1x3", 3.2, -2.2, 0.06, 90)
    # The goods of iron.
    m.marker("StockMetalFieldTools_1x1x3", 3.72, -2.18, 0.06, 90)
    house = stages.Shape(walls.rectangle(HX0, HY0, HX1, HY1), H, 1.5, door=(0, 3.6))
    barn = stages.Shape(walls.rectangle(BX0, BY0, BX1, BY1), BH, 1.35, "y")
    stages.brick_site(m, house, barn, scaffold=((0, 0), (1, 1)))


def _house(m):
    b = m.body
    corners = walls.rectangle(HX0, HY0, HX1, HY1)
    plaster = [(0.8, c.STONE[2]), (9, c.WHITE)]
    blue = dict(shutter=c.BLUE)
    front = [walls.window(1.3, 0.85, 0.95, 1.2, **blue), walls.door(3.6, 1.15, 2.1, color=c.BLUE), walls.window(5.9, 0.85, 0.95, 1.2, **blue)]
    back = [walls.window(1.9, 0.75, 0.8, 1.3, **blue), walls.window(5.4, 0.75, 0.8, 1.3, **blue)]
    walls.enclosure(b, corners, H, [front, [], back, [walls.window(2.6, 0.75, 0.8, 1.3, **blue)]], plaster, [(9, c.CREAM)])
    walls.plinth(b, corners, 0.3, skip=[(0, 2.8, 4.4), (1, 0, 9)])
    walls.quoins(b, corners, H, (0, 3), rise=0.45, size=0.46, bevel=0.0)
    for i, u, z in ((0, 4.8, 1.75), (3, 1.2, 1.0), (3, 4.1, 1.8), (2, 3.7, 1.3)):
        walls.bricks(b, corners[i], corners[(i + 1) % 4], u, z, color=c.STONE)
    roofs.gable_roof(m.roof, HX0, HY0, HX1 - 0.12, HY1, H, 1.5, col=0.56, row=0.74, wall=c.WHITE, join=2)


def _barn(m):
    b = m.body
    corners = walls.rectangle(BX0, BY0, BX1, BY1)
    stone = [(1.5, c.STONE[0]), (9, c.OCHRE)]
    gate = walls.gap(2.2, 2.6, 2.75, 0.0, arch=True)
    right = [walls.slit(1.6, z=2.1), walls.gap(4.2, 1.3, 1.2, 1.3), walls.slit(6.8, z=2.1)]
    walls.enclosure(b, corners, BH, [[gate], right, [walls.slit(2.2, z=2.2)], []], stone, [(9, c.OCHRE)], thick=0.32)
    walls.plinth(b, corners, 0.34, skip=[(0, 0.8, 3.6), (3, 0, 5.2)])
    walls.quoins(b, corners, BH, (0, 1, 2), rise=0.46, size=0.5, bevel=0.0)
    with b.along(corners[0], corners[1]):
        joinery.voussoirs(b, gate, c.STONE, count=11, size=0.3)
    with b.along(corners[1], corners[2]):
        joinery.frame(b, right[1], 0.32, c.DARK_WOOD)
    for i, u, z in ((1, 2.9, 1.7), (1, 5.8, 1.8), (2, 3.4, 1.9)):
        walls.bricks(b, corners[i], corners[(i + 1) % 4], u, z)
    with m.roof.placed((BX0 + BX1) / 2, (BY0 + BY1) / 2, 0, turn=-90):
        half, wide = (BY1 - BY0) / 2, (BX1 - BX0) / 2
        roofs.gable_roof(m.roof, -half, -wide, half, wide, BH, 1.35, col=0.56, row=0.76, wall=c.OCHRE, eave=0.4, join=2)


def _pergola(b):
    y = HY0 - 1.9
    xs = (HX0 + 0.5, HX0 + 3.0, HX0 + 5.4)
    for x in xs:
        furniture.post(b, x, y, 0, 2.25, 0.15, brace=0.35)
    b.beam((xs[0] - 0.4, y, 2.3), (xs[2] + 0.4, y, 2.3), 0.13, 0.14, c.WOOD)
    for k in range(7):
        x = xs[0] - 0.2 + k * (xs[2] - xs[0] + 0.4) / 6
        b.beam((x, y - 0.35, 2.41), (x, HY0 + 0.05, 2.41), 0.08, 0.09, c.WOOD)
    props.vine(b, [(xs[0], y), (xs[1] - 0.3, y + 0.8), (xs[1] + 0.4, y + 0.2), (xs[2] - 0.6, y + 1.0)], 2.44, leaves=16)
    b.rod((xs[0] - 0.12, y - 0.1, 0), (xs[0] - 0.05, y - 0.12, 2.4), 0.05, c.BARK, sides=5, radius_b=0.03)
    furniture.paving(b, HX0 + 0.1, y - 0.1, HX0 + 5.8, HY0, 0.03, 0.95)
    furniture.table(b, HX0 + 1.5, y + 0.85, 0.03, 1.4, 0.7)
    furniture.bench(b, HX0 + 1.5, y + 0.3, 0.03, 1.3)
    props.pot(b, HX0 + 1.3, y + 0.85, 0.78, 0.24)
    props.loaf(b, HX0 + 1.75, y + 0.85, 0.78, 0.3)
    props.amphora(b, HX0 + 4.7, HY0 - 0.35, 0.03, 0.85)


def _garden(b):
    """Rows of vegetables behind a low fence of sticks."""
    x0, x1, y0, y1 = -6.2, -2.9, -5.4, -2.75
    for k in range(4):
        y = y0 + 0.4 + k * 0.62
        b.loft([[(x0 + 0.2, y - 0.24, 0.0), (x1 - 0.2, y - 0.24, 0.0), (x1 - 0.2, y + 0.24, 0.0), (x0 + 0.2, y + 0.24, 0.0)], [(x0 + 0.3, y - 0.12, 0.13), (x1 - 0.3, y - 0.12, 0.13), (x1 - 0.3, y + 0.12, 0.13), (x0 + 0.3, y + 0.12, 0.13)]], c.BARK[1], smooth=False)
        for n in range(6):
            size = b.rng.uniform(0.26, 0.38)
            tall = 1.7 if k == 1 else 0.8
            b.lump(x0 + 0.5 + n * 0.46, y, 0.1, (size, size, size * tall), [c.LEAF[(k + 1) % 4], c.LEAF[k % 4]], sides=6, rough=0.22, vary=0.07, small=True)
    _fence(b, [(x0, y1), (x0, y0), (x1, y0), (x1, y1 - 0.9)])


def _fence(b, points):
    for n, (p, q) in enumerate(zip(points, points[1:])):
        count = max(1, round(math.dist(p, q) / 1.05))
        for k in range(1 if n else 0, count + 1):  # two sides share the post of their corner
            x, y = (p[j] + (q[j] - p[j]) * k / count for j in (0, 1))
            b.box(x, y, 0, 0.09, 0.09, b.rng.uniform(0.72, 0.86), c.WOOD, bevel=0.0, taper=0.8)
        for z in (0.32, 0.6):
            b.beam((*p, z), (*q, z + b.rng.uniform(-0.03, 0.03)), 0.045, 0.06, c.PALE_WOOD, ends=False)  # the posts hide the ends


def _yard(b):
    with b.placed(-0.4, -4.4, 0.02, turn=24):
        carts.cart(b)
    # A stack of hay around a pole.
    for low, wide, tall in ((0.0, 1.0, 0.95), (0.6, 0.86, 0.8), (1.12, 0.6, 0.8)):
        b.lathe(5.4, -4.8, low, [(wide * 0.86, 0), (wide, 0.07), (wide * 0.93, tall * 0.5), (wide * 0.35, tall)], lambda *_: b.pick(c.STRAW[0], 0.035), sides=13, top=low > 1, wobble=0.07, smooth=False)
    b.rod((5.4, -4.8, 1.7), (5.42, -4.8, 2.25), 0.04, c.WOOD, sides=5)
    props.tool(b, 4.5, -4.35, 0, "rake", turn=40, tilt=16, length=1.4)
    # A house for the hens, on legs.
    with b.placed(1.55, -1.1, 0, turn=-8):
        for x in (-0.4, 0.4):
            for y in (-0.3, 0.3):
                b.box(x, y, 0, 0.08, 0.08, 0.5, c.DARK_WOOD, bevel=0.0)
        b.box(0, 0, 0.45, 1.0, 0.8, 0.6, c.PALE_WOOD, bevel=0.0, bottom=True)
        b.box(0.1, -0.41, 0.52, 0.28, 0.03, 0.36, c.SOOT, bevel=0.0)
        for side in (-1, 1):
            b.beam((-0.62, side * 0.52, 0.98), (-0.62, 0, 1.38), 0.05, 0.05, c.WOOD)
            b.face([(-0.65 * side, -0.55 * side, 1.0), (0.65 * side, -0.55 * side, 1.0), (0.65 * side, 0, 1.42), (-0.65 * side, 0, 1.42)], c.STRAW[side])
            b.face([(0.5 * side, -0.4 * side, 1.05), (0.5 * side, 0.4 * side, 1.05), (0.5 * side, 0, 1.36)], c.PALE_WOOD[0])
        b.beam((0.1, -0.42, 0.52), (0.1, -1.05, 0.03), 0.24, 0.03, c.WOOD)
    props.log_pile(b, HX0 - 0.5, 2.2, 0, length=1.6, across=4, rows=3, radius=0.12)
    props.barrel(b, BX1 + 0.45, -2.4, 0, 0.95)
    props.bush(b, HX0 - 0.5, 4.6, 0, 0.8)
    props.bush(b, BX1 + 0.6, 4.4, 0, 0.7)


def _home(i):
    walls.partition(i, (-0.7, HY0 + 0.28), (-0.7, HY1 - 0.28), H - 0.01, [walls.gap(1.3, 1.0, 2.1, 0.12)], [(9, c.CREAM)])
    i.box(-4.55, 4.3, 0.12, 1.6, 0.75, 0.75, c.STONE[1], bevel=0.04)
    i.box(-4.55, 4.3, 0.87, 1.7, 0.85, 0.08, c.BRICK[1], bevel=0.03)
    furniture.fire(i, -4.8, 4.3, 0.95, 0.45)
    props.pot(i, -4.15, 4.3, 0.95, 0.34, c.IRON)
    furniture.table(i, -2.9, 2.1, 0.12, 2.0, 0.85, color=c.PALE_WOOD)
    furniture.bench(i, -2.9, 2.85, 0.12, 1.8)
    furniture.bench(i, -2.9, 1.35, 0.12, 1.8)
    props.loaf(i, -3.4, 2.1, 0.87, 0.3)
    props.basket(i, -2.8, 2.1, 0.87, 0.36)
    furniture.shelf(i, -2.2, 4.5, 0.12, w=1.8, h=1.7, rows=4, goods=lambda p, x, y, z: props.jar(p, x, y, z, 0.27))
    props.dolium(i, -4.8, 0.7, 0.12, 0.85)
    props.sack(i, -4.0, 0.5, 0.12, 0.62, open_top=c.GRAIN)
    furniture.bed(i, 0.1, 3.65, 0.12, blanket=c.BLUE, w=0.95)
    furniture.bed(i, 1.15, 3.65, 0.12, blanket=c.OCHRE, w=0.95)
    furniture.rug(i, 0.7, 1.7, 0.12, 1.5, 1.0, color=c.TEAL, inner=c.OCHRE)
    furniture.chest(i, 1.0, 0.6, 0.12, 0.95, turn=180)


def _hay(i):
    # Loose hay at the back and a stall for the ox on the right. The game puts the grain and the tools on the left.
    i.lump(3.5, 3.9, 0.05, (2.4, 1.7, 1.5), c.STRAW, sides=11, rough=0.12)
    i.lump(5.1, 4.0, 0.05, (1.8, 1.5, 1.0), c.STRAW, sides=9, rough=0.12)
    for y in (0.0, 2.4):
        i.box(4.75, y, 0.05, 0.13, 0.13, 1.35, c.WOOD, bevel=0.0)
        i.box(5.95, y, 0.05, 0.13, 0.13, 1.35, c.WOOD, bevel=0.0)
        for z in (0.55, 1.1):
            i.beam((4.6, y, z), (6.05, y, z), 0.07, 0.1, c.PALE_WOOD)
    i.box(5.75, 1.2, 0.05, 0.5, 1.6, 0.45, c.WOOD, bevel=0.0)
    i.lump(5.75, 1.2, 0.4, (0.45, 1.5, 0.25), c.STRAW, sides=8)
    # The plough and the tools.
    with i.placed(5.2, -1.6, 0.06, turn=70):
        i.beam((-0.2, 0, 0.12), (1.7, 0, 0.6), 0.09, 0.1, c.WOOD)
        i.beam((-0.55, 0, 0.08), (0.45, 0, 0.05), 0.12, 0.11, c.DARK_WOOD)
        i.beam((-0.45, 0, 0.1), (-0.85, 0, 0.95), 0.07, 0.07, c.PALE_WOOD)
        i.box(0.5, 0, 0.0, 0.32, 0.12, 0.1, c.IRON, bevel=0.0)
    for k, kind in enumerate(("hoe", "rake", "shovel")):
        props.tool(i, 5.95, -0.9 + k * 0.32, 0.06, kind, turn=-90, tilt=8, length=1.45)
