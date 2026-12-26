"""The bakery: a counter on the street, a table for the dough and a large brick oven."""

import math

from kit import furniture, palette as c, props, roofs, stages, walls

X0, X1, Y0, Y1, H = -4.6, 3.4, -2.6, 3.4, 3.1
OVEN = (4.35, 1.0)


def build(m):
    b = m.body
    corners = walls.rectangle(X0, Y0, X1, Y1)
    plaster = [(0.95, c.RED), (1.05, c.WHITE), (9, c.OCHRE)]
    front = [walls.gap(2.5, 3.2, 1.35, 1.0), walls.door(6.3, 1.15, 2.15, color=c.PALE_WOOD, trim=c.WOOD)]
    right = [walls.gap(3.6, 1.0, 0.75, 0.95, arch=True)]
    back = [walls.window(1.6, 0.8, 0.9, 1.35, shutter=c.TEAL), walls.window(6.0, 0.8, 0.9, 1.35, shutter=c.TEAL)]
    left = [walls.window(1.7, 0.8, 0.9, 1.35, shutter=c.TEAL), walls.window(4.3, 0.8, 0.9, 1.35, shutter=c.TEAL)]
    walls.enclosure(b, corners, H, [front, right, back, left], plaster, [(9, c.CREAM)])
    walls.plinth(b, corners, 0.28, skip=[(0, 5.6, 7.0)])
    walls.quoins(b, corners, H, (0, 1, 2, 3), color=c.BRICK, rise=0.45)
    for i, u, z in ((0, 4.75, 2.1), (3, 3.0, 1.6), (2, 3.8, 1.5), (1, 1.2, 1.5)):
        walls.bricks(b, corners[i], corners[(i + 1) % 4], u, z)
    roofs.gable_roof(m.roof, X0, Y0, X1, Y1, H, 1.85, col=0.5, row=0.66, wall=c.OCHRE)
    _shop(m)
    _oven(m)
    _yard(b)
    with b.indoors():
        furniture.paving(b, X0 + 0.2, Y0 + 0.2, X1 - 0.2, Y1 - 0.2, 0.12, 0.62, colors=[c.STONE[0], c.STONE[1], c.OCHRE])
    _room(m.interior)
    m.marker("Door", X0 + 6.3, Y0 - 1.0, 0)
    m.marker("Smoke", OVEN[0] + 0.35, OVEN[1] + 0.75, 4.5)
    m.work((2.25, 0.55, 0.12, 90), (-0.6, 0.95, 0.12, 0), (-2.1, Y0 + 0.75, 0.12, 0))
    m.marker("Store", -2.9, 1.6)
    stages.brick_site(m, stages.Shape(corners, H, 1.85, door=(0, 6.3)))
    # The oven belongs on the left, where the first camera of the game looks.
    m.mirror()
    # These stand between the things after the change.
    m.marker("StockFlour_2x2x1", 3.5, 2.5)
    m.marker("StockWater_2x2x1", 2.4, 2.5)
    m.marker("StockBread_3x1x2", 3.85, -1.1, turn=90)
    m.marker("StockWood_3x1x1_posts", 0.61, 2.12)
    m.marker("SiteWood", 2.407, -4.770, 0)  # the scaffold stands at the right
    m.marker("SiteStone", -0.243, -4.770, 0)


def _shop(m):
    """The open counter, its striped cloth and the sign with a loaf."""
    b, x = m.body, X0 + 2.5
    b.box(x, Y0 - 0.02, 0.9, 3.5, 0.75, 0.12, c.MARBLE, bevel=0.035, bottom=True)
    b.box(x, Y0 + 0.03, 2.33, 3.6, 0.2, 0.2, c.WOOD, bevel=0.03, bottom=True)
    for side in (-1.68, 1.68):
        b.box(x + side, Y0 + 0.05, 1.0, 0.15, 0.2, 1.36, c.WOOD, bevel=0.0)
        b.beam((x + side * 1.03, Y0, 1.75), (x + side * 1.03, Y0 - 1.35, 2.12), 0.05, 0.05, c.DARK_WOOD)
    props.awning(b, x - 1.85, x + 1.85, Y0 - 1.4, Y0 - 0.02, 2.12, 2.72, [c.RED, c.LINEN], stripes=10)
    for i in range(7):
        props.loaf(b, x - 1.35 + i * 0.44, Y0 - 0.16 + (i % 2) * 0.12, 1.02, 0.34)
    props.basket(b, x - 1.0, Y0 - 0.75, 0, 0.62, fill=c.BREAD)
    props.basket(b, x - 0.2, Y0 - 0.72, 0, 0.55, fill=c.BREAD)
    with b.placed(X0 + 5.35, Y0 - 0.55, 2.32):
        b.beam((0, 0.6, 0.42), (0, -0.4, 0.42), 0.06, 0.07, c.IRON)
        for y in (-0.22, 0.16):
            b.beam((0, y, 0.18), (0, y, 0.42), 0.025, 0.025, c.IRON, up=(0, 1, 0), ends=False)
        for side in (-1, 1):
            with b.placed(0, -0.03, 0, tilt=90, turn=90 * side):
                b.lathe(0, 0, 0, [(0.31, 0), (0.31, 0.05), (0.2, 0.12), (0.04, 0.13)], c.BREAD[2], sides=9)


def _oven(m):
    """A brick dome outside of the wall. Its mouth opens into the room."""
    b, (x, y) = m.body, OVEN
    b.box(x + 0.15, y, 0, 2.35, 2.7, 0.75, c.BRICK[1], bevel=0.05)
    b.box(x + 0.15, y, 0.75, 2.5, 2.85, 0.12, c.STONE, bevel=0.04)
    rows = [(1.16, 0), (1.18, 0.3), (1.08, 0.64), (0.82, 0.95), (0.45, 1.15), (0.2, 1.2)]
    with b.placed(x + 0.1, y, 0.87):
        b.lathe(0, 0, 0, rows, lambda r, s: b.pick(c.BRICK, 0.05), sides=14)
    # The chimney goes up beside the roof.
    with b.placed(x + 0.35, y + 0.75, 0.8):
        b.box(0, 0, 0, 0.8, 0.8, 3.0, c.OCHRE, bevel=0.05, taper=0.86)
        b.box(0, 0, 3.0, 0.86, 0.86, 0.14, c.BRICK, bevel=0.03, bottom=True)
        for sx in (-0.3, 0.3):
            for sy in (-0.3, 0.3):
                b.box(sx, sy, 3.14, 0.17, 0.17, 0.3, c.BRICK, bevel=0.0)
        b.box(0, 0, 3.44, 0.95, 0.95, 0.1, c.TILES[0], bevel=0.03, bottom=True)
        b.box(0, 0, 3.54, 0.6, 0.6, 0.14, c.TILES[2], bevel=0.05)
        b.box(0, 0, 3.12, 0.4, 0.4, 0.05, c.SOOT, bevel=0.0)
        for row, side in ((4, -1), (9, 1), (14, -1), (19, 0)):
            for k in range(2):
                b.box(side * 0.12 + k * 0.3 - 0.15, -0.385 + row * 0.0022, row * 0.13, 0.27, 0.06, 0.11, c.BRICK, bevel=0.0)


def _yard(b):
    props.log_pile(b, 4.6, -1.25, 0, length=1.3, across=5, rows=4, radius=0.1, turn=90)
    props.sack(b, X1 - 0.25, Y0 - 0.45, 0, 0.62)
    props.sack(b, X1 + 0.35, Y0 - 0.3, 0, 0.55, open_top=c.GRAIN)
    props.potted(b, X0 + 5.3, Y0 - 0.45, 0, 0.45)
    props.amphora(b, X0 - 0.4, Y0 + 0.6, 0, 0.85)
    props.amphora(b, X0 - 0.45, Y0 + 1.1, 0, 0.75)
    props.crate(b, X0 - 0.55, Y0 + 2.9, 0, 0.7, turn=8)


def _room(i):
    # The mouth of the oven.
    y = OVEN[1]
    i.box(X1 - 0.42, y, 0.12, 0.36, 1.9, 0.76, c.BRICK[1], bevel=0.03)
    i.box(X1 - 0.42, y, 0.88, 0.46, 2.0, 0.07, c.STONE, bevel=0.02)
    for k in range(7):
        a = math.pi * (k + 0.5) / 7
        with i.placed(X1 - 0.33, y + math.cos(a) * 0.62, 1.2 + math.sin(a) * 0.52, tilt=math.degrees(a) - 90):
            i.box(0, 0, -0.13, 0.12, 0.26, 0.26, c.BRICK, bevel=0.0, bottom=True)
    i.box(X1 + 0.05, y, 0.95, 0.3, 1.0, 0.04, c.SOOT, bevel=0.0)
    furniture.fire(i, X1 - 0.02, y, 0.98, 0.42)
    with i.glowing() as coal:
        coal.face([(X1 + 0.02, y + 0.5, 0.95), (X1 + 0.02, y - 0.5, 0.95), (X1 + 0.02, y - 0.5, 1.7), (X1 + 0.02, y + 0.5, 1.7)], c.EMBER)
    # The long table with dough, and the kneading trough.
    furniture.table(i, -0.6, 0.15, 0.12, 2.6, 0.95, 0.82, color=c.PALE_WOOD)
    for k in range(5):
        i.lump(-1.6 + k * 0.42, 0.2 - (k % 2) * 0.2, 0.94, (0.26, 0.26, 0.13), c.LINEN, sides=7, rough=0.05, smooth=True)
    i.box(0.42, 0.1, 0.94, 0.5, 0.5, 0.015, c.WHITE, bevel=0.0)
    i.rod((0.25, -0.08, 0.99), (0.7, 0.12, 0.99), 0.035, c.WOOD, sides=6)
    furniture.shelf(i, -0.7, 3.0, 0.12, w=2.3, h=2.0, d=0.42, rows=4, goods=lambda p, x, y_, z: props.loaf(p, x, y_, z, 0.3))
    with i.placed(-3.75, 0.8, 0.12, turn=90):
        i.lathe(0, 0, 0, [(0.4, 0), (0.55, 0.5), (0.58, 0.62), (0.5, 0.62), (0.46, 0.5)], c.STONE[0], sides=10, top=False)
        i.lathe(0, 0, 0.42, [(0.48, 0), (0.2, 0.09)], c.LINEN, sides=10)
        i.beam((-0.2, 0, 0.45), (0.25, 0, 1.15), 0.06, 0.06, c.WOOD)
    # The corner at the back and the wall behind the counter stay free: the game puts the flour, the water and the bread there.
    props.dolium(i, 1.3, 2.75, 0.12, 0.85)
    for k in range(2):
        props.tool(i, 2.55, 2.2 + k * 0.35, 0.12, "shovel", turn=-90, tilt=9, length=1.75)
    furniture.stool(i, 0.6, -1.7, 0.12)
