"""The first home: a round wall of mud on a stone foot, a steep roof of straw with an old pot on its tip, and two small terraces."""

import math

from kit import furniture

from shared import goods, ground, palette as p, plants, thatch

R, H, F = 2.45, 2.28, 0.06
RISE, EAVE = 2.35, 0.42
GATE = 1.1
FENCE = [(-1.0, -4.2), (-2.95, -3.95), (-4.05, -2.7), (-4.1, -0.7), (-3.8, 1.0)]


def build(m):
    b = m.body
    ground.yard(b, [(-3.9, -1.0), (-4.0, -3.7), (-1.0, -4.7), (1.6, -4.5), (3.4, -3.6), (3.6, 1.6), (0.6, 3.1), (-3.0, 2.6)], 0.024)
    thatch.round_wall(b, 0, 0, R, H, GATE, p.MUD, windows=(5, 20))
    with b.indoors():
        ground.round_floor(b, 0, 0, R - 0.06, F)
    _door(b)
    thatch.cone(m.roof, 0, 0, H + 0.08, R, RISE, EAVE, points=38)
    _yard(b)
    _room(m.interior)
    m.marker("Door", 0, -R - 1.1, 0)
    m.work((0.0, -1.0, F, 180), (-2.15, -2.05, 0.024, -40))
    m.beds((-1.35, 0.3, F + 0.37), (1.35, 0.3, F + 0.37))
    m.marker("Store", 0.0, 1.0, F)
    _site(m.stages)


def _door(b):
    y = -math.sqrt(R * R - 0.36)
    for s in (-1, 1):
        b.box(s * 0.62, y + 0.12, 0, 0.17, 0.4, 2.04, p.BEAM, bevel=0.0)
    b.box(0, y + 0.14, 2.02, 1.5, 0.36, 0.17, p.BEAM, bevel=0.0, bottom=True)
    b.box(0, -R - 0.1, 0, 1.3, 0.62, 0.09, p.FLAG, bevel=0.03)
    with b.placed(-0.52, y + 0.25, F + 0.01, turn=98):  # the door of split wood stands open
        for k in range(3):
            b.box(0.17 + k * 0.33, 0, 0, 0.32, 0.055, 1.96, p.WOOD, bevel=0.0, bottom=True)
        for z in (0.35, 1.45):
            b.box(0.5, 0, z, 0.96, 0.1, 0.09, p.BEAM, bevel=0.0, bottom=True)


def _yard(b):
    ground.dry_wall(b, FENCE, 0.85, 0.44, rows=3, step=0.6)
    ground.terrace(b, [(3.05, -3.5), (4.85, -3.1), (4.95, -1.0), (3.05, -1.0)], 0.36, rows=2, gap=0.42)
    ground.terrace(b, [(3.05, -0.78), (4.95, -0.78), (4.7, 1.5), (3.05, 1.9)], 0.72, rows=3, gap=0.42)
    goods.mill(b, -2.75, -2.6, 0.02, turn=140, flour=p.TEFF[1])
    goods.basket(b, -1.65, -3.35, 0.02, 0.5, fill=p.TEFF[0])
    goods.jar(b, 1.75, -2.55, 0.02, 0.82)
    goods.jar(b, 2.35, -2.35, 0.02, 0.66, color=p.CLAY[1])
    for x, y in ((-3.3, 1.7), (2.2, 2.4), (-2.0, 2.75), (2.75, -3.75)):
        plants.grass(b, x, y, 0, 0.5)


def _room(i):
    furniture.hearth(i, 0, 0.05, F, 0.38, stones=7)
    goods.pot(i, 0.0, 0.05, F + 0.3, 0.36)
    for k in range(3):  # the three stones that carry the pot
        a = math.tau * k / 3 + 0.5
        i.lump(math.cos(a) * 0.17, 0.05 + math.sin(a) * 0.17, F, (0.16, 0.16, 0.31), p.GRAY, sides=5, small=True)
    goods.bed(i, -1.36, 0.3, F, blanket=p.RED, w=0.85, length=1.75)
    goods.bed(i, 1.36, 0.3, F, blanket=p.BLUE, w=0.85, length=1.75)
    goods.jar(i, -0.42, 1.78, F, 0.7)
    goods.basket(i, 0.32, 1.72, F, 0.46, lid=True)
    goods.stool(i, 0.85, -1.05, F, turn=20)
    goods.breads(i, -1.0, -1.25, F, 3, 0.48)


def _site(parts):
    one, two, three = parts
    ground.round_floor(one, 0, 0, R + 1.0, 0.03, p.EARTH, rings=3)
    one.lathe(0, 0, 0.02, [(R + 0.12, 0), (R + 0.08, 0.2), (R - 0.3, 0.2), (R - 0.34, 0)], p.GRAY, sides=22, smooth=False, top=False, wobble=0.012)
    ground.stones(one, 0.8, 0.5)
    ground.wood(one, -0.9, 0.2, 2.2, 4)
    for part, share in ((two, 0.55), (three, 1.0)):
        ground.round_floor(part, 0, 0, R + 0.9, 0.03, p.EARTH, rings=3)
        thatch.round_wall(part, 0, 0, R, H, GATE, p.MUD, share=share, points=26 if share == 1 else 22, windows=(5, 20) if share == 1 else ())
        ground.terrace(part, [(3.05, -3.5), (4.85, -3.1), (4.95, -1.0), (3.05, -1.0)], 0.36, rows=2, grow=False)
    ground.heaps(two, -0.4, 0.4)
    for s in (-1, 1):
        three.box(s * 0.62, -R + 0.2, 0, 0.17, 0.4, 2.04, p.BEAM, bevel=0.0)
    three.box(0, -R + 0.2, 2.02, 1.5, 0.36, 0.17, p.BEAM, bevel=0.0, bottom=True)
    thatch.poles(three, 0, 0, H + 0.04, R, RISE - 0.1, count=12, eave=EAVE)
    three.rod((0, 0, 0), (0, 0, H + RISE), 0.08, p.BEAM, sides=6)
    ground.terrace(three, [(3.05, -0.7), (4.95, -0.7), (4.7, 1.5), (3.05, 1.9)], 0.72, rows=3, grow=False)
