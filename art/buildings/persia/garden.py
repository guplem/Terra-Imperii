"""The walled garden: fruit trees in straight rows, water in channels of stone, and a pavilion where the shade is."""

import math

from kit.mesh import EARTH

from shared import columns, goods, ground, paint, palette as p, plants, roofs, walls

X, Y0, Y1 = 10.2, -9.6, 9.6
F = 0.42  # the floor of the pavilion
PX, PY0, PY1, PH = 3.9, 5.3, 8.9, 3.75
FRONT = [(x, PY0 + 0.4) for x in (-3.4, -1.25, 1.25, 3.4)]
GATE = 1.45
WAY = 1.55  # from the middle to the channels beside the path


def build(m):
    b = m.body
    ground.yard(b, [(-X, Y0), (X, Y0), (X, Y1), (-X, Y1)], 0.02, color=p.EARTH, soft=0, rings=4)
    _walls(b)
    _water(b)
    _trees(b)
    _pavilion(b)
    _roof(m.roof)
    _rooms(m.interior)
    m.marker("Door", 0, Y0 - 1.0, 0)
    m.work((-5.2, -5.35, 0.03, 180), (5.2, 0.2, 0.03, 180), (0, 7.0, F, 0), (-2.2, 7.05, F, 0))
    m.marker("Store", 8.2, 7.4, 0.02)
    _site(m.stages)


def _walls(b, height=1.75):
    line = [(GATE, Y0), (X, Y0), (X, Y1), (-X, Y1), (-X, Y0), (-GATE, Y0)]
    walls.yard_wall(b, line, height, step=5)
    for n, (a, c) in enumerate(zip(line, line[1:])):
        count = 3 if n in (0, 4) else 6
        for k in range(count):
            t = (k + 0.5) / count
            x, y = a[0] + (c[0] - a[0]) * t, a[1] + (c[1] - a[1]) * t
            b.box(x, y, 0, 0.62, 0.62, height + 0.16, p.MUD_PALE, bevel=0.024)
    for s in (-1, 1):
        b.box(s * (GATE + 0.1), Y0, 0, 0.95, 1.15, 2.75, p.MUD, bevel=0.03)
        b.box(s * (GATE + 0.1), Y0 - 0.58, 0.5, 0.42, 0.1, 1.7, p.PLASTER, bevel=0.0, bottom=True)
        with b.placed(s * 0.98, Y0 + 0.3, 0.06, turn=90 + s * -8):
            for k in range(3):
                b.box(0.17 + k * 0.32, 0, 0, 0.31, 0.06, 2.35, p.CEDAR, bevel=0.0, bottom=True)
            for level in (0.4, 1.8):
                b.box(0.49, 0, level, 0.94, 0.11, 0.08, p.BRONZE, bevel=0.0, bottom=True)
    b.box(0, Y0, 2.72, 3.95, 1.0, 0.24, p.CEDAR, bevel=0.024, bottom=True)
    b.box(0, Y0 - 0.1, 0, 1.95, 1.4, 0.06, p.PALE_STONE, bevel=0.024)


def _water(b):
    """Channels with a square basin at each crossing divide the garden into two plots, as in Pasargadae."""
    low, high = -7.7, 3.9
    for s in (-1, 1):
        for y in (low, -1.9, high):
            ground.basin(b, s * WAY, y, 0, 1.0, 1.0, 0.24)
        ground.channel(b, (s * WAY, low + 0.5), (s * WAY, -2.4), block=2.6)
        ground.channel(b, (s * WAY, -1.4), (s * WAY, high - 0.5), block=2.6)
        for y in (low, high):
            ground.channel(b, *sorted(((s * (WAY + 0.5), y), (s * 8.75, y))), block=2.9)
            ground.basin(b, s * 9.05, y, 0, 0.8, 0.8, 0.2)
    ground.paving(b, -0.95, Y0 + 0.7, 0.95, PY0 - 1.15, 0.045, 1.25)
    ground.channel(b, (-WAY + 0.5, high), (WAY - 0.5, high))
    ground.slab(b, 0, high, 0, 1.5, 0.8, 0.17)


def _trees(b):
    kinds = [(p.APPLE, p.LEAF), (p.POMEGRANATE, p.CYPRESS[1:2]), (p.QUINCE, p.PLANE), (p.FIG, p.LEAF)]
    for s in (-1, 1):
        for i, x in enumerate((4.05, 6.35, 8.6)):
            for j, y in enumerate((-6.2, -4.0, -0.4, 2.0)):
                fruit, leaves = kinds[j if s > 0 else 3 - j]
                k = b.rng.uniform(0.98, 1.12)
                with b.floor_of(EARTH):
                    b.face([(s * x + math.cos(t) * 0.5, y + math.sin(t) * 0.5, 0.045) for t in (math.tau * n / 7 for n in range(7))], p.SOIL[j % 2])
                plants.fruit_tree(b, s * x, y, 0.03, k, fruit, leaves, count=3)
        a, c = sorted((s * (WAY + 0.45), s * 9.5))
        for y0, y1 in ((-7.15, -2.65), (-1.45, 3.35)):
            roofs.floor(b, a, y0, c, y1, 0.034, p.MEADOW, 1.3)  # clover
        plants.bed(b, s * 5.75, -2.05, 0.02, 6.6, 0.7, rows=4, step=0.7, flowers=True)
        for x in (3.4, 6.05, 8.7):
            plants.cypress(b, s * x, Y0 + 0.95, 0, 4.1, 0.9, sides=6)
        for y in (6.4, 8.6):
            plants.cypress(b, s * 9.2, y, 0, 5.2, 1.05, sides=6)
        plants.plane(b, s * 6.5, 6.9, 0, 1.05)


def _pavilion(b):
    b.box(0, (PY0 + PY1) / 2, 0, 2 * PX + 0.5, PY1 - PY0 + 0.5, F - 0.012, p.PALE_STONE, bevel=0.03)
    for k in range(2):
        b.box(0, PY0 - 0.42 - 0.3 * k, 0, 3.0, 0.34, F - 0.14 * (k + 1), p.PALE_STONE, bevel=0.024)
    with b.indoors():
        ground.paving(b, -PX + 0.05, PY0 + 0.05, PX - 0.05, PY1 - 0.05, F, 1.3, p.RED_FLOOR)
        back = [walls.gap(1.43, 1.1, 1.2, F + 0.9), walls.gap(2 * PX - 1.47, 1.1, 1.2, F + 0.9)]
        walls.partition(b, (PX - 0.02, PY1 - 0.17), (0.02 - PX, PY1 - 0.17), PH - 0.1, back, thick=0.32, bands=[(F + 0.75, p.RED), (F + 0.87, p.CREAM), (9, p.PLASTER)])
        for s in (-1, 1):
            walls.partition(b, (s * (PX - 0.16), PY0 + 1.5), (s * (PX - 0.16), PY1 - 0.2), PH - 0.1, thick=0.32, bands=[(F + 0.75, p.RED), (F + 0.87, p.CREAM), (9, p.PLASTER)])
    for x, y in FRONT:
        columns.column(b, x, y, F, PH - F, 0.15, rich=True)


def _roof(r):
    columns.beam(r, (-PX, FRONT[0][1]), (PX, FRONT[0][1]), PH, 0.32, 0.22)
    paint.lozenges(r, -PX + 0.1, PX - 0.1, FRONT[0][1] - 0.17, PH + 0.02, 0.18, size=0.36)
    roofs.flat(r, -PX, PY0 + 0.15, PX, PY1, PH + 0.22, wall=p.CEDAR[1])
    r.box(0, (PY0 + PY1) / 2 + 1.3, PH - 0.12, 2 * PX, 0.3, 0.35, p.CEDAR, bevel=0.0, bottom=True)
    for s in (-1, 1):
        r.box(s * (PX - 0.16), (PY0 + PY1) / 2 + 0.6, PH - 0.11, 0.3, 2.4, 0.345, p.CEDAR, bevel=0.0, bottom=True)
    roofs.flat(r, -GATE - 0.6, Y0 - 0.6, GATE + 0.6, Y0 + 0.6, 2.96, out=0.3, wall=p.CEDAR[1])


def _rooms(i):
    goods.couch(i, 0, 8.1, F, length=2.0)
    goods.rug(i, 0, 6.95, F, 3.2, 1.7, turn=0, signs=0)
    goods.table(i, 1.45, 7.9, F, 0.7, 0.7, 0.45)
    goods.bowl(i, 1.35, 7.95, F + 0.45, 0.42, color=p.SILVER, fill=p.POMEGRANATE[0])
    goods.horn(i, 1.55, 7.65, F + 0.45, 0.26, turn=60)
    goods.couch(i, -2.95, 7.4, F, turn=90, length=1.6, cloth=p.BLUE)
    goods.jar(i, 3.2, 8.2, F, 0.8)
    goods.jar(i, 3.2, 7.5, F, 0.7, color=p.CLAY)
    # The gardeners leave their baskets and jars in the corner behind the planes.
    goods.basket(i, 7.5, 8.7, 0.02, 0.62, fill=p.APPLE, count=8)
    goods.basket(i, 8.15, 8.75, 0.02, 0.6, fill=p.QUINCE, count=8)
    goods.jar(i, 6.8, 8.75, 0.02, 0.75, color=p.CLAY, seal=False)
    ground.ladder(i, (-5.2, -4.85, 0.02), (-5.65, -4.3, 1.75), 0.42, 6)
    goods.basket(i, -5.1, -3.2, 0.02, 0.5, fill=p.QUINCE, count=6)
    goods.basket(i, 5.2, 0.7, 0.02, 0.5, fill=p.POMEGRANATE, count=6)


def _site(parts):
    one, two, three = parts
    ground.marked(one, -X, Y0, X, Y1, FRONT, 0.15)
    for part, height in ((two, 0.8), (three, 1.75)):
        ground.yard(part, [(-X, Y0), (X, Y0), (X, Y1), (-X, Y1)], 0.02, soft=0)
        line = [(GATE + 0.3, Y0 - 0.2), (X, Y0 - 0.2), (X, Y1), (-X, Y1), (-X, Y0 - 0.2), (-GATE - 0.3, Y0 - 0.2)]
        ground.brick_walls(part, line, height, 0.999 if part is two else 1.0, closed=False, bay=2.6, row=0.45)
        part.box(0, (PY0 + PY1) / 2, 0, 2 * PX + 0.5, PY1 - PY0 + 0.5, F - 0.012, p.PALE_STONE, bevel=0.03)
        for s in (-1, 1):
            ground.channel(part, (s * WAY, -7.6), (s * WAY, 3.8), block=2.9)
            for x in (4.05, 6.35, 8.6):
                for y in (-6.2, -4.0, -0.4, 2.0):
                    part.lathe(s * x, y, 0.02, [(0.55, 0), (0.45, 0.1), (0.1, 0.06)], p.SOIL, sides=7)
                    if part is three:
                        part.rod((s * x, y, 0.05), (s * x, y, 0.85), 0.035, p.BARK, sides=4)
                        part.lump(s * x, y, 0.55, (0.6, 0.6, 0.7), p.LEAF, sides=5, small=True)
    for x, y in FRONT:
        columns.base(two, x, y, F, 0.15)
        columns.column(three, x, y, F, PH - F - 0.1, 0.13, sides=8)
    ground.brick_walls(three, [(PX, PY1 - 0.3), (-PX, PY1 - 0.3)], PH - 0.1, 1.0, closed=False)
    ground.heaps(two, 0, 1.0)
    for s in (-1, 1):
        plants.cypress(three, s * 9.2, 8.6, 0, 3.0, 0.8)
    columns.beam(three, (-PX, FRONT[0][1]), (PX, FRONT[0][1]), PH - 0.1, 0.3, 0.22)
