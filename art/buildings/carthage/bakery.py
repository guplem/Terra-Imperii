"""The bread yard: tall ovens of clay under a sail, a mill that a person turns, and a counter to the street."""

from shared import goods, ground, palette as p, roofs, walls
from shared.line import basin, fence

X0, XM, X1, Y0, Y1, H = -4.7, 0.2, 4.6, -3.2, 3.6, 2.75
F = 0.1
ROOM = walls.rectangle(X0, Y0, XM, Y1)
STORE = walls.rectangle(X0, 0.3, X0 + 3.0, Y1)
OVENS = [(1.35, 2.55, 1.0), (2.65, 2.7, 1.12), (3.85, 2.45, 0.98)]
SHOP = 1.7
TOP = H + roofs.UP


def build(m):
    b = m.body
    front = [walls.gap(SHOP, 2.1, 1.2, 0.95), walls.door(4.05, 1.05, 2.05, F, sign=None)]
    walls.enclosure(b, ROOM, H, [front, [walls.gap(3.2, 1.1, 2.1, F)], [walls.window(1.4), walls.window(3.6)], [walls.window(2.0), walls.window(5.0)]], step=1.6, foot=1.4)
    walls.post(b, ROOM[3], ROOM[0], 3.4, H - 0.35)
    walls.post(b, ROOM[2], ROOM[3], 2.5, H - 0.35)
    with b.indoors():
        ground.red_floor(b, X0 + 0.3, Y0 + 0.3, XM - 0.3, Y1 - 0.3, F, chips=0.6)
    fence(b, [(XM - 0.05, Y1 - 0.18), (X1 - 0.18, Y1 - 0.18), (X1 - 0.18, Y0 + 0.4), (3.55, Y0 + 0.4)], 1.5, foot=p.SANDSTONE[1])
    fence(b, [(2.0, Y0 + 0.4), (XM - 0.05, Y0 + 0.4)], 1.5, foot=p.SANDSTONE[1])
    _front(b)
    _yard(m)
    _roof(m.roof)
    _room(m.interior)
    m.marker("Door", X0 + 4.05, Y0 - 1.0, 0)
    m.work((2.6, 1.4, 0.03, 180), (-3.35, 1.55, F, 180), (-3.1, Y0 + 0.95, F, 0), (1.2, -0.55, 0.03, 180))
    m.marker("Store", -1.2, 1.9, F)
    _site(m.stages)


def _front(b):
    ground.yard(b, [(X0, Y0 + 0.2), (X0 - 0.2, Y0 - 1.1), (-1.5, Y0 - 1.8), (2.5, Y0 - 1.6), (X1, Y0 - 0.8), (X1, Y0 + 0.6)], soft=1)
    x = X0 + SHOP
    b.box(x, Y0 + 0.1, 0.87, 2.5, 0.8, 0.11, p.SANDSTONE[0], bevel=0.03, bottom=True)
    b.box(x, Y0 + 0.08, 2.14, 2.6, 0.34, 0.16, p.SANDSTONE[1], bevel=0.0, bottom=True)
    # Flat breads in piles, and small round cakes.
    for k, count in enumerate((4, 3, 5)):
        for n in range(count):
            goods.loaf(b, x - 0.85 + k * 0.42 + b.rng.uniform(-0.02, 0.02), Y0 - 0.02, 0.98 + n * 0.052, 0.36)
    for k in range(6):
        b.lathe(x + 0.45 + (k % 3) * 0.2, Y0 - 0.1 + (k // 3) * 0.2, 0.98, [(0.08, 0), (0.08, 0.035), (0.05, 0.05)], p.BREAD[2], sides=7)
    for side in (-1.3, 1.3):
        roofs.pole(b, x + side, Y0 - 1.3, 0, 2.12)
    roofs.sail(b, [(x - 1.35, Y0 - 1.35, 2.1), (x + 1.35, Y0 - 1.35, 2.1), (x + 1.35, Y0 - 0.02, 2.55), (x - 1.35, Y0 - 0.02, 2.55)], sag=0.12)
    goods.basket(b, x - 0.75, Y0 - 0.5, 0.02, 0.6, fill=p.BREAD)
    goods.basket(b, x + 0.35, Y0 - 0.48, 0.02, 0.5, fill=[p.GRAIN])
    ground.planter(b, 0.75, Y0 - 0.05, 0, 0.45)


def _yard(m):
    b = m.body
    ground.yard(b, [(XM, Y0 + 0.5), (X1 - 0.3, Y0 + 0.5), (X1 - 0.3, Y1 - 0.3), (XM, Y1 - 0.3)], 0.03, soft=0)
    for x, y, size in OVENS:
        goods.tannur(b, x, y, 0.03, size, burns=True)
    # The sail gives shade to the bakers. Its poles stay in the open view.
    roofs.canopy(m.roof, 0.6, 1.0, 4.14, 3.2, 0.03, 2.35, 0.35, poles=b)
    # The mill: a round stone turns on another one, on a stand of stone.
    b.lathe(1.2, 0.35, 0.03, [(0.42, 0), (0.4, 0.42), (0.5, 0.45), (0.5, 0.52)], p.SANDSTONE[1], sides=11, smooth=False)
    b.lathe(1.2, 0.35, 0.55, [(0.34, 0), (0.34, 0.12)], p.RUBBLE[1], sides=11, smooth=False)
    b.lathe(1.2, 0.35, 0.68, [(0.33, 0), (0.3, 0.16), (0.12, 0.18), (0.09, 0.1)], p.RUBBLE[3], sides=11, smooth=False)
    b.beam((1.42, 0.35, 0.78), (1.42, 0.35, 1.12), 0.045, 0.045, p.CEDAR, up=(0, 1, 0))
    b.lathe(1.2, 0.35, 0.78, [(0.09, 0), (0.03, 0.06)], p.GRAIN, sides=7)
    goods.table(b, 3.75, 0.35, 0.03, 0.7, 1.3, 0.7)
    for k in range(4):
        b.lump(3.7, -0.1 + k * 0.29, 0.73, (0.25, 0.25, 0.13), p.LINEN, sides=7, rough=0.05, smooth=True, small=True)
    basin(b, 3.6, -1.75, 0.03, 1.3, 0.8, 0.55, turn=90, level=0.16)
    goods.pot(b, 4.1, -0.75, 0.03, 0.4)
    for k in range(9):
        row = 0 if k < 4 else 1 if k < 7 else 2
        n = k if k < 4 else k - 4 if k < 7 else k - 7
        b.rod((0.55, -1.65 + n * 0.17 + row * 0.085, 0.11 + row * 0.145), (1.6, -1.65 + n * 0.17 + row * 0.085, 0.11 + row * 0.145), 0.08, p.CEDAR, sides=6, end_color=p.PALE_WOOD[1])


def _roof(r):
    hole = dict(w=0.5, h=0.6, z=1.1)
    walls.upper(r, STORE, H, 2.35, [[walls.window(1.5, 0.85, 1.75, 0.28, bars=0, shutter=p.BLUE)], [walls.window(1.7, **hole)], [walls.window(1.5, **hole)], [walls.window(1.7, **hole)]], posts=(0, 3))
    roofs.terrace(r, ROOM, H, 0.5, beams=0)
    roofs.terrace(r, STORE, H + 2.35, 0.35)
    goods.rug(r, -1.75, -1.6, TOP, 2.3, 1.7, turn=3, color=p.LINEN[1], trim=p.PURPLE, inner=p.LINEN[0])
    for x, y, size in ((-2.2, -1.5, 1.0), (-1.2, -1.8, 0.8)):
        r.lathe(x, y, TOP + 0.03, [(size * 0.5, 0), (size * 0.34, size * 0.16), (size * 0.08, size * 0.32)], p.GRAIN, sides=9, wobble=0.06)
    goods.jar(r, -4.2, -1.4, TOP, 0.9, tilt=-8, turn=90)
    goods.jar(r, -4.2, -1.85, TOP, 0.85, tilt=-8, turn=90)
    goods.basket(r, -0.7, 2.6, TOP, 0.6, fill=[p.GRAIN])
    ground.planter(r, -2.2, 1.0, H + 2.35 + roofs.UP, 0.5)


def _room(i):
    goods.table(i, -3.35, 0.65, F, 1.9, 0.85, 0.75)
    for k in range(6):
        i.lump(-4.05 + (k % 3) * 0.36, 0.5 + (k // 3) * 0.3, F + 0.75, (0.25, 0.25, 0.13), p.LINEN, sides=7, rough=0.05, smooth=True, small=True)
    i.rod((-2.95, 0.4, F + 0.785), (-2.6, 0.75, F + 0.785), 0.035, p.CEDAR, sides=6)
    goods.shelf(i, -3.1, 3.03, F, w=1.9, h=1.75, rows=4, goods=lambda q, x, y, z, n: goods.loaf(q, x, y, z, 0.3) if n % 3 else goods.bowl(q, x, y, z, 0.26))
    # The trough for the dough, and the flour.
    basin(i, -0.75, 0.55, F, 1.2, 0.62, 0.5, turn=90, color=p.CLAY, fill=p.LINEN[0], level=0.12, rim=0.09)
    for k in range(3):
        goods.basket(i, -4.05 + k * 0.6, -0.75, F, 0.5, fill=[p.GRAIN if k % 2 else p.LINEN[0]])
    goods.rack(i, -0.45, -1.3, F, count=3, size=0.9, turn=-90)
    goods.stool(i, -2.0, -1.2, F, turn=20)


def _site(parts):
    one, two, three = parts
    ground.marked(one, X0, Y0, X1, Y1)
    doors = [(0, 3.5, 4.6), (1, 2.6, 3.8)]
    for part, share in ((two, 0.5), (three, 1.0)):
        ground.yard(part, [(X0 - 0.4, Y0 - 0.4), (X1 + 0.4, Y0 - 0.4), (X1 + 0.4, Y1 + 0.4), (X0 - 0.4, Y1 + 0.4)], 0.03)
        ground.post_walls(part, ROOM, H, share, doors)
        fence(part, [(XM, Y1 - 0.18), (X1 - 0.18, Y1 - 0.18), (X1 - 0.18, Y0 + 0.4), (3.55, Y0 + 0.4)], 0.6 if part is two else 1.35, color=p.RUBBLE[0])
        fence(part, [(2.0, Y0 + 0.4), (XM, Y0 + 0.4)], 0.6 if part is two else 1.35, color=p.RUBBLE[0])
    ground.heaps(two, -2.4, 0.2)
    for x, y, size in OVENS:
        three.lathe(x, y, 0.03, [(0.5 * size, 0), (0.48 * size, 0.45 * size), (0.36 * size, 0.46 * size), (0.36 * size, 0.0)], p.MUDBRICK, sides=11, smooth=False, top=False)
    ground.beams(three, X0, Y0, XM, Y1, H)
