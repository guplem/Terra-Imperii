"""The house of a family: two rooms of mud brick, a yard, and a kitchen under a round roof of straw."""

import math

from shared import goods, ground, palette as e, plants, roofs, straw, walls
from shared.outline import rim, surface

X0, X1, Y0, Y1, H, F = -3.7, 1.5, -0.7, 3.5, 2.6, 0.1
CORNERS = walls.rectangle(X0, Y0, X1, Y1)
YARD = [(X0 + 0.1, -4.2), (3.95, -4.2), (3.95, 1.9), (X0 + 0.1, 1.9)]
DOOR = 1.5  # from the left corner of the house
KITCHEN = (2.55, -2.35, 1.3)
FOOT = [(0.5, e.HEMATITE), (0.58, e.OCHRE), (9, e.MUD)]
ROOM = [(0.95, e.HEMATITE), (1.04, e.WHITE), (9, e.OCHRE)]


def build(m):
    b = m.body
    holes = [
        [walls.door(DOOR, 1.05, 2.0, F), walls.window(4.0, 0.55, 0.5, 1.6)],
        [walls.window(2.6, 0.55, 0.5, 1.6)],
        [walls.window(1.3, 0.55, 0.5, 1.6), walls.window(3.8, 0.55, 0.5, 1.6)],
        [walls.window(2.1, 0.55, 0.5, 1.6)],
    ]
    walls.enclosure(b, CORNERS, H, holes, FOOT, ROOM, step=1.3)
    walls.worn(b, CORNERS[3], CORNERS[0], 3.2, 1.2)
    walls.worn(b, CORNERS[0], CORNERS[1], 2.85, 1.0, rows=3)
    with b.indoors():
        surface(b, CORNERS, F, e.FLOOR, inset=walls.THICK - 0.02)
        walls.partition(b, (-0.95, Y0 + 0.3), (-0.95, Y1 - 0.3), H - 0.01, [walls.gap(2.75, 1.05, 2.0)], ROOM)
    _yard(b, m.roof)
    _roof(m.roof)
    _rooms(m.interior)
    m.marker("Door", -0.55, -5.1, 0)
    m.work((2.0, -3.05, 0.03, 135), (-2.95, -2.45, 0.03, 0))
    m.beds((-0.32, 0.64, F + 0.38), (0.66, 0.64, F + 0.38))
    m.marker("Store", -2.2, 1.5, F)
    _site(m.stages)


def _yard(b, r):
    ground.yard(b, [(YARD[0][0] + 0.15, -4.0), (3.8, -4.0), (3.8, Y0 + 0.1), (YARD[0][0] + 0.15, Y0 + 0.1)], 0.03, soft=0)
    ground.yard(b, [(1.4, Y0 + 0.1), (3.8, Y0 + 0.1), (3.8, 1.7), (1.4, 1.7)], 0.03, soft=0)
    ground.yard(b, [(-1.6, -4.0), (-1.9, -4.9), (-0.55, -5.3), (0.9, -4.9), (0.5, -4.0)], 0.022)
    # The wall of the yard stops at the house. Its back piece hides in the wall of the house.
    rim(b, YARD, 0, 1.05, e.MUD, thick=0.24, lean=0.03, gaps=[(0, 2.35, 3.75), (2, 2.55, 7.35), (3, 0.05, 2.45)], bands=[(0.32, e.HEMATITE)], step=2.4, wave=0.03)
    for x in (-1.32, 0.22):
        b.box(x, -4.06, 0, 0.36, 0.4, 1.3, e.MUD, bevel=0.05)
        b.lathe(x, -4.06, 1.28, [(0.17, 0), (0.15, 0.14), (0.03, 0.3)], e.HEMATITE, sides=8)
    x, y, size = KITCHEN
    straw.shade(b, r, x, y, size, h=2.12, rise=1.15, posts=5, turn=52, layers=3, points=16)
    ground.side_ladder(b, X1, 0.75, H + roofs.UP + roofs.EDGE)
    goods.quern(b, -2.95, -3.0, 0.03)
    goods.basket(b, -2.3, -3.35, 0.03, 0.42, fill=e.SORGHUM)
    goods.jar(b, -3.2, -1.2, 0.03, 0.85)
    goods.jar(b, 1.05, -1.05, 0.03, 0.72, painted=True)
    for x, y in ((3.55, 1.35), (-3.95, -4.45), (4.2, -3.4)):
        plants.grass(b, x, y, 0.0, 0.5)


def _roof(r):
    roofs.flat_roof(r, CORNERS, H, cap=e.HEMATITE)
    z = H + roofs.UP
    goods.bed(r, 0.2, 2.6, z, turn=90, blanket=e.COTTON[0], w=0.85, length=1.75)
    # Red sorghum dries in the sun.
    goods.mat(r, -2.1, 1.4, z, 1.9, 1.5, border=e.BLUE)
    for i in range(9):
        r.lathe(-2.7 + (i % 3) * 0.6, 0.95 + (i // 3) * 0.45, z + 0.02, [(0.16, 0), (0.12, 0.07), (0.03, 0.11)], e.SORGHUM, sides=6, wobble=0.1)
    goods.basket(r, 0.95, 0.1, z, 0.45, fill=e.MILLET, count=4)


def _rooms(i):
    x, y, _ = KITCHEN
    goods.griddle(i, x + 0.05, y - 0.05, 0.03, size=0.72)
    goods.flat_breads(i, x + 0.75, y + 0.3, 0.03)
    goods.pot(i, x - 0.15, y + 0.85, 0.03, 0.44, fill=e.MILLET[0])
    goods.pot(i, x + 0.72, y - 0.6, 0.03, 0.34)
    # The first room: bins of clay for the grain, and mats for guests.
    for k, tone in enumerate((e.SORGHUM, e.MILLET)):
        i.lathe(-3.0, 1.75 + k * 0.95, F, [(0.36, 0), (0.42, 0.25), (0.38, 0.72), (0.31, 0.74)], e.MUD_PALE, sides=9, top=False)
        i.lathe(-3.0, 1.75 + k * 0.95, F + 0.62, [(0.35, 0), (0.08, 0.13)], tone, sides=9)
    goods.mat(i, -2.05, 0.75, F, 1.2, 0.8)
    goods.stool(i, -2.95, 0.45, F)
    goods.shelf(i, -1.9, Y1 - 0.56, F, w=1.1, h=1.15, rows=3, goods=lambda p, px, py, z, n: goods.cup(p, px, py, z, 0.22) if n % 3 else goods.pot(p, px, py, z, 0.24, sides=6))
    # The room to sleep.
    goods.bed(i, -0.32, 0.64, F, blanket=e.BLUE, w=0.85)
    goods.bed(i, 0.66, 0.64, F, blanket=e.HEMATITE, w=0.8)
    goods.chest(i, 0.65, 2.85, F, 0.75)
    goods.jar(i, -0.05, 2.9, F, 0.6, painted=True)


def _site(parts):
    one, two, three = parts
    ground.marked(one, X0, YARD[0][1], YARD[1][0], Y1)
    door = [(0, DOOR - 0.6, DOOR + 0.6)]
    for part, share in ((two, 0.5), (three, 1.0)):
        ground.yard(part, [(X0 - 0.4, -4.5), (4.3, -4.5), (4.3, Y1 + 0.5), (X0 - 0.4, Y1 + 0.5)], 0.03)
        ground.brick_walls(part, CORNERS, H, share, door)
    ground.stack(two, 2.6, -2.4)
    ground.beams(three, CORNERS, H)
    x, y, size = KITCHEN
    for part in (two, three):
        for k in range(5):
            a = 0.9 + k * 1.2566
            part.rod((x + size * 0.9 * math.cos(a), y + size * 0.9 * math.sin(a), 0), (x + size * 0.9 * math.cos(a), y + size * 0.9 * math.sin(a), 2.12), 0.065, e.ACACIA, sides=6)
    straw.ribs(three, x, y, 2.12, size * 0.9, 1.15, count=10, rings=2, bulge=0.3)
    ground.brick_walls(three, YARD, 0.9, 1.0, [(0, 2.4, 3.7), (1, 5.8, 6.1), (2, 0, 7.55), (3, 0, 6.1)], wide=1.6, thick=0.28)

