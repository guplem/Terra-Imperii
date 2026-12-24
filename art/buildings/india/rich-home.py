"""The home of a merchant: a gate between two stores, a court, flat roofs, a room with a balcony over the gate, and a pavilion.

The house of the handbook has 16 x 14 m. This one has 13 x 12 m, and it keeps all of these parts.
"""

import math

from kit import furniture

from shared import frame, goods, palette as p, vault, walls
from shared.hut import Hut, clay_heap, ground, site
from shared.shapes import disc, lotus

X, Y0, Y1 = 6.6, -6.0, 6.0
CX, CY0, CY1 = 3.3, -2.8, 2.2  # the court
F, H = 0.14, 2.7  # the floor and the walls
SIDE = walls.THICK - 0.065  # a wall of the rooms stands 2 cm before the wall of the court, so no gap shows
ROOF = 0.24  # the thickness of a flat roof
GATE = 1.15  # half of the passage
DECK = F + H + ROOF
UPPER = Hut(2.9, 4.0, 2.1, 1.5, z=DECK, y=Y0 + 1.6, turn=-90, eave=0.38, side=0.4, prow=0.4, drop=0.25, layers=6, cell=0.8, windows=(0.8, 1.15), finials=2, wall=p.LIME, bays=(1, 1))
PAVILION = Hut(3.5, 2.5, 2.05, 1.25, z=DECK, x=3.9, y=4.1, eave=0.36, side=0.3, prow=0.3, drop=0.22, layers=5, cell=0.8, wall=None, finials=2, tips=2, bays=(1, 1))
OUTER = walls.rectangle(-X, Y0, X, Y1)
COURT = [(-CX, CY0), (-CX, CY1), (CX, CY1), (CX, CY0)]  # it turns right, so its walls look into the court
RED_FOOT = [(0.42, p.BRICK[0]), (0.54, p.RED[0]), (99, p.LIME)]


def build(m):
    b = m.body
    ground(b, [(-X - 0.3, Y0 - 0.4), (0, Y0 - 1.3), (X + 0.3, Y0 - 0.4), (X + 0.5, 0), (X + 0.3, Y1 + 0.3), (-X - 0.3, Y1 + 0.3), (-X - 0.5, 0)], 0.02, soft=0)
    _walls(b)
    _gate(b)
    _court(b)
    _veranda(b)
    _terrace(m.roof)
    _upper(m.roof)
    _pavilion(m.roof)
    _stores(m.interior)
    _hall(m.interior)
    _wings(m.interior, m.flame)
    m.marker("Door", 0, Y0 - 1.2, 0)
    m.work((-4.55, 0.3, F, -90), (0.0, 3.35, F, 180), (4.75, -0.9, F, 90), (2.0, -1.35, 0.04, 90))
    m.beds((-5.1, 4.2, F + 0.37), (-3.6, 4.2, F + 0.37), (5.2, 4.2, F + 0.37))
    m.marker("Store", -3.0, -4.4, F)
    _site(m)


def _walls(b):
    with b.indoors():
        for box in ((-X + 0.2, Y0 + 0.2, -GATE, CY0), (GATE, Y0 + 0.2, X - 0.2, CY0), (-X + 0.2, CY0, -CX, CY1), (CX, CY0, X - 0.2, CY1), (-X + 0.2, CY1, X - 0.2, Y1 - 0.2)):
            furniture.paving(b, *box, F, 1.7, colors=p.TERRACE)
    with b.placed(z=F):
        arch = lambda u, w=0.75: walls.arch(u, w, 1.0, 1.05, color=p.RED[0])  # noqa: E731
        gate = walls.gap(X, GATE * 2, 2.45)
        holes = [[arch(1.7), arch(3.9), gate, arch(X * 2 - 3.9), arch(X * 2 - 1.7)], [arch(5.7), arch(10.1)], [arch(2.0), arch(X * 2 - 2.0)], [arch(1.9), arch(6.3)]]
        walls.house(b, OUTER, H, holes, RED_FOOT, walls.LIME_ROOM, step=2.0)
        side, back = CY1 - CY0, CX * 2
        door = lambda u: walls.door(u, 1.15, 2.05, color=p.RED)  # noqa: E731
        window = lambda u: walls.arch(u, 0.8, 1.0, 1.05, color=p.RED[0])  # noqa: E731
        hall = [window(1.2), walls.door(CX, 1.6, 2.15, color=p.RED), window(back - 1.2)]
        inner = [[arch(0.95), door(side - 1.6)], hall, [door(1.6), arch(side - 0.95)], [walls.gap(CX, GATE * 2, 2.45)]]
        walls.house(b, COURT, H, inner, RED_FOOT, walls.LIME_ROOM, step=2.0)
        room = walls.LIME_ROOM
        for s in (-1, 1):
            x = s * (GATE + 0.12)
            walls.inner(b, (x, Y0 + 0.02), (x, CY0 - 0.02), H - 0.01, [walls.gap(1.7, 1.05, 2.05)], room)
            walls.inner(b, (s * (X - 0.24), CY0 - SIDE), (s * (GATE + 0.1), CY0 - SIDE), H - 0.012, (), room)
            # The walls of the court are open at their corners, on the side of the rooms. The inner walls cover that.
            walls.inner(b, (s * (X - 0.24), CY1 + SIDE), (s * (CX - 0.3), CY1 + SIDE), H - 0.012, (), room)
            walls.inner(b, (s * 2.45, CY1 + 0.24), (s * 2.45, Y1 - 0.24), H - 0.012, [walls.gap(1.2, 1.0, 2.05)], room)


def _gate(b):
    """The red gate stands open. A lotus on each side wishes good luck."""
    y = Y0 + 0.13
    for s in (-1, 1):
        b.box(s * GATE, y, F, 0.2, 0.42, 2.45, p.RED, bevel=0.0)
        with b.placed(s * (GATE - 0.1), Y0 + 0.31, F + 0.02, turn=90 if s < 0 else -90):
            for k in range(3):
                b.box(-s * (0.18 + k * 0.33), 0, 0, 0.32, 0.07, 2.3, p.RED, bevel=0.0, bottom=True)
            for z in (0.4, 1.75):
                b.box(-s * 0.51, 0, z, 0.94, 0.11, 0.12, p.COPPER, bevel=0.0, bottom=True)
        lotus(b, s * 1.77, Y0 - 0.02, F + 1.55, 0.3, color=p.LOTUS, ground=p.BLUE)
    b.box(0, y, F + 2.42, 2.7, 0.44, 0.24, p.RED, bevel=0.0, bottom=True)
    b.box(0, (Y0 + CY0) / 2 - 0.1, 0, GATE * 2 - 0.02, CY0 - Y0 + 0.6, F - 0.004, p.SANDSTONE[0], bevel=0.0)
    b.box(0, Y0 - 0.62, 0, 2.0, 0.3, 0.07, p.SANDSTONE, bevel=0.0)


def _court(b):
    furniture.paving(b, -CX, CY0, CX, CY1, 0.04, 1.1, colors=[p.BRICK[0], p.BRICK[1]])
    # A pool with lotus flowers.
    b.lathe(-1.35, -0.95, 0.03, [(0.95, 0), (0.95, 0.26), (0.78, 0.26), (0.76, 0.1)], p.SANDSTONE, sides=8, smooth=False, top=False, spin=math.pi / 8)
    disc(b, -1.35, -0.95, 0.17, 0.84, p.WATER, 8)
    for x, y in ((-1.6, -0.75), (-1.05, -1.1), (-1.35, -1.35)):
        disc(b, x, y, 0.182, 0.2, p.LEAF[1], 7)
        b.lathe(x + 0.04, y, 0.18, [(0.03, 0), (0.12, 0.09), (0.03, 0.15)], p.LOTUS, sides=7, smooth=False)
    goods.pot(b, 2.9, 1.75, 0.04, 0.5)
    b.lump(2.9, 1.75, 0.4, (0.62, 0.62, 0.7), p.LEAF, sides=8, rough=0.2)
    # The ladder to the roof, and the goods that came today.
    frame.ladder(b, (-2.75, -1.5, 0.04), (-2.75, CY0 + 0.16, DECK + 0.6), 0.5, 10)
    goods.bench(b, 2.8, -1.35, 0.04, 0.75, 1.5, 0.32)
    for k in range(4):
        b.rod((2.5, -1.85 + k * 0.33, 0.45), (3.1, -1.85 + k * 0.33, 0.45), 0.09, p.CLOTH[k + 1], sides=7)
    goods.pot(b, -2.85, 1.7, 0.04, 0.55, fill=p.WATER, ring=True)


def _veranda(b):
    """Four painted pillars carry the roof before the hall."""
    b.box(0, CY1 - 0.62, 0, CX * 2 - 1.9, 1.2, F - 0.008, p.SANDSTONE[1], bevel=0.0)
    for x in (-2.1, -0.95, 0.95, 2.1):
        frame.pillar(b, x, CY1 - 1.08, F, H - 0.1, 0.12)
    b.beam((-CX + 0.02, CY1 - 1.08, F + H - 0.02), (CX - 0.02, CY1 - 1.08, F + H - 0.02), 0.2, 0.18, p.RED)


def _terrace(r):
    """Flat roofs of beams, mats and beaten lime. A low wall goes around them, and a railing stands over the court."""
    z, low = DECK - 0.012, F + H
    over = 0.1
    for x0, y0, x1, y1 in ((-X - over, Y0 - over, X + over, CY0), (-X - over, CY0, -CX, CY1 - 1.25), (CX, CY0, X + over, CY1 - 1.25), (-X - over, CY1 - 1.25, X + over, Y1 + over)):
        r.box((x0 + x1) / 2, (y0 + y1) / 2, low, x1 - x0, y1 - y0, ROOF - 0.02, p.TIMBER[0], bevel=0.0, bottom=True)
        furniture.paving(r, x0 + 0.02, y0 + 0.02, x1 - 0.02, y1 - 0.02, z, 1.7, colors=p.TERRACE)
    # The ends of the beams show under the roof.
    for k in range(14):
        x = -X + 0.3 + (X * 2 - 0.6) * k / 13
        for y in (Y0 - 0.19, Y1 + 0.19):
            r.box(x, y, low + 0.03, 0.13, 0.24, 0.14, p.DARK_TIMBER, bevel=0.0, bottom=True)
    wall = [(9, p.LIME)]
    top = r.placed(z=DECK - 0.02)
    with top:
        walls.yard(r, [(-2.02, Y0 + 0.06), (-X + 0.05, Y0 + 0.06), (-X + 0.05, Y1 - 0.05), (X - 0.05, Y1 - 0.05), (X - 0.05, Y0 + 0.06), (2.02, Y0 + 0.06)][::-1], 0.5, 0.22, wall, 3.0, p.RED[0])
    a, c = CX + 0.1, CY1 - 1.38 + 0.1
    frame.railing(r, [(2.02, CY0 - 0.1), (a, CY0 - 0.1), (a, c + 0.02), (-a, c + 0.02), (-a, CY0 - 0.1), (-3.16, CY0 - 0.1)], DECK - 0.015, 0.62, step=1.1, bars=2)
    # The gap is the way from the ladder to the roof.
    frame.railing(r, [(-2.34, CY0 - 0.1), (-2.02, CY0 - 0.1)], DECK - 0.015, 0.62, step=1.1, bars=2)
    # Life on the roof: seeds that dry, pots and a bed for hot nights.
    goods.mat(r, -4.9, -4.4, DECK - 0.01, 1.7, 1.2, turn=5)
    r.lump(-4.9, -4.4, DECK, (1.2, 0.8, 0.12), p.SPICE[0], sides=9, rough=0.1, small=True)
    goods.cot(r, -4.6, 4.2, DECK - 0.012, cover=p.COTTON, turn=90)
    for x, y in ((5.9, -5.3), (4.9, -5.35), (-5.9, 1.4)):
        goods.pot(r, x, y, DECK - 0.012, 0.5)
        r.lump(x, y, DECK + 0.36, (0.62, 0.62, 0.6), p.LEAF, sides=7, rough=0.2, small=True)


def _upper(r):
    """The room over the gate. From its balcony the family sees the whole street."""
    with r.placed(0, UPPER.y, DECK - 0.02):
        w, d, h = UPPER.d / 2, UPPER.w / 2, UPPER.h + 0.02
        r.box(0, 0, 0, w * 2, d * 2, h, p.LIME, bevel=0.0)
        for x, y in ((-w, -d), (w, -d), (w, d), (-w, d)):
            r.box(x * 0.985, y * 0.985, 0, 0.2, 0.2, h, p.RED, bevel=0.0)
        for turn, half, at in ((0, d, (-1.3, 0.0, 1.3)), (90, w, (-0.7, 0.7)), (180, d, (-1.1, 1.1)), (-90, w, (-0.7, 0.7))):
            for x in at:
                with r.placed(turn=turn), r.placed(x, -half, 0):
                    # One door leads to the balcony, and one to the terrace beside the ladder.
                    if (turn, x) in ((0, 0.0), (-90, 0.7)):
                        vault.gable_door(r, 1.0, 1.75)
                    else:
                        vault.gable_window(r, 0.72, 1.0, z=0.95)
    UPPER.roof(r)
    y = Y0 - 0.55
    r.box(0, y + 0.05, DECK - 0.17, 4.3, 1.1, 0.15, p.TIMBER, bevel=0.0, bottom=True)
    for x in (-1.9, -0.65, 0.65, 1.9):
        r.beam((x, Y0 + 0.02, DECK - 0.85), (x, y - 0.36, DECK - 0.2), 0.13, 0.15, p.RED, up=(1, 0, 0))
    frame.railing(r, [(-2.02, Y0 - 0.08), (-2.02, y - 0.38), (2.02, y - 0.38), (2.02, Y0 - 0.08)], DECK - 0.03, 0.66, color=p.RED, step=0.8, bars=2, medals=True)


def _pavilion(r):
    """An open roof on painted posts, for the evening wind."""
    with PAVILION.at(r):
        w, d, h = PAVILION.w / 2 - 0.12, PAVILION.d / 2 - 0.12, PAVILION.h
        for x in (-w, w):
            for y in (-d, d):
                frame.pillar(r, x, y, -0.01, h - 0.06, 0.095, foot=False)
            r.beam((x, -d - 0.16, h - 0.01), (x, d + 0.16, h - 0.01), 0.14, 0.13, p.TIMBER)
        for y in (-d, d):
            r.beam((-w - 0.2, y, h + 0.03), (w + 0.2, y, h + 0.03), 0.14, 0.13, p.RED)
        goods.rug(r, 0, 0, -0.008, 2.2, 1.5)
        for x in (-0.6, 0.6):
            r.rod((x - 0.3, 0.42, 0.13), (x + 0.3, 0.42, 0.13), 0.12, p.CLOTH[1] if x < 0 else p.CLOTH[3], sides=7, end_color=p.COTTON)
    PAVILION.roof(r)


def _stores(i):
    for k, (x, y) in enumerate(((-5.84, -5.24), (-4.92, -5.28), (-5.84, -4.28))):
        goods.store_jar(i, x, y, F, 0.95 if k % 2 else 1.05, lid=k != 1, fill=p.RICE)
    goods.sack(i, -4.2, -5.35, F, 0.62, fill=p.GRAIN)
    goods.sack(i, -3.5, -5.4, F, 0.62)
    goods.shelf(i, -4.2, -3.25, F, 1.7, 1.25, 0.36, 3, lambda q, x, y, z, n: goods.pot(q, x, y, z, 0.29, p.CLAY if n % 3 else p.BLACK, lid=n % 3 == 0, sides=5), 0.42)
    # The room where the merchant shows his cloth.
    goods.shelf(i, 6.1, -4.4, F, 2.2, 1.3, 0.4, 3, lambda q, x, y, z, n: q.box(x, y, z, 0.36, 0.3, 0.2, p.CLOTH[(n * 5 + 1) % 6], bevel=0.03), 0.42, turn=-90)
    goods.mat(i, 3.9, -4.5, F + 0.006, 1.7, 1.1, color=p.COTTON)
    goods.chest(i, 2.4, -5.35, F, 0.95)
    goods.bench(i, 3.9, -3.3, F, 1.5, 0.45, 0.34)
    for k in range(3):
        i.rod((3.4 + k * 0.45, -3.47, F + 0.42), (3.4 + k * 0.45, -3.13, F + 0.42), 0.08, p.CLOTH[k + 1], sides=7)


def _hall(i):
    goods.rug(i, 0, 4.35, F + 0.002, 2.6, 1.9)
    i.box(0, 5.35, F, 2.3, 0.75, 0.3, p.TIMBER, bevel=0.02)
    i.box(0, 5.35, F + 0.3, 2.2, 0.66, 0.08, p.COTTON, bevel=0.03)
    for x, tone in ((-0.8, p.RED[0]), (0.0, p.GOLD), (0.8, p.BLUE)):
        i.rod((x - 0.3, 5.55, F + 0.49), (x + 0.3, 5.55, F + 0.49), 0.12, tone, sides=7, end_color=p.COTTON)
    for x, fill in ((-0.55, p.RICE), (0.0, p.SPICE[0]), (0.55, p.MANGO[0])):
        goods.bowl(i, x, 4.45, F + 0.035, 0.26, p.COPPER, fill, foot=0.16)
    for s in (-1, 1):
        goods.lamp(i, s * 1.7, 5.4, F, 0.8)
    goods.cot(i, -5.1, 4.2, F, cover=p.RED[0], rich=True)
    goods.cot(i, -3.6, 4.2, F, cover=p.BLUE, rich=True)
    goods.chest(i, -4.35, 5.4, F, 0.75)
    goods.cot(i, 5.2, 4.2, F, cover=p.GOLD, rich=True, w=1.2)
    goods.chest(i, 3.6, 5.4, F, 0.95)
    # A harp with a bent neck and seven strings stands beside the bed.
    with i.placed(3.05, 4.3, F, turn=20):
        i.lump(0, 0, 0, (0.5, 0.26, 0.24), p.RED, sides=8, rough=0.03, small=True)
        line = [(0.18, 0.14), (0.35, 0.22), (0.47, 0.4), (0.52, 0.62), (0.51, 0.82), (0.44, 0.98)]
        i.bar([(a, 0, c) for a, c in line], 0.03, p.TIMBER, sides=5)
        for k in range(7):
            i.beam((-0.16 + k * 0.047, 0, 0.2), ((0.455, 0.49, 0.51, 0.515, 0.515, 0.505, 0.485)[k], 0, 0.94 - k * 0.08), 0.012, 0.012, p.COTTON, up=(0, 1, 0), ends=False)


def _wings(i, flame):
    # The kitchen: two stoves at the outer wall, water and the mortar.
    goods.stove(i, flame, -5.65, 0.35, F, turn=90)
    goods.stove(i, flame, -5.65, -0.7, F, turn=90, fill=p.SPICE[0])
    goods.mortar(i, -4.2, 1.45, F, pestle=False)
    goods.store_jar(i, -5.9, 1.65, F, 0.85, lid=False, fill=p.WATER)
    goods.firewood(i, -5.7, -2.0, F, 0.7, 4, 3, turn=90)
    goods.shelf(i, -4.2, -2.35, F, 1.2, 1.1, 0.34, 2, lambda q, x, y, z, n: goods.bowl(q, x, y, z, 0.26), 0.44, turn=180)
    # The room of the letters: a low desk, and leaves of palm with writing.
    goods.mat(i, 4.85, -0.95, F + 0.006, 0.9, 1.0)
    goods.bench(i, 5.65, -0.95, F, 0.5, 1.2, 0.32)
    for k in range(4):
        i.box(5.65, -1.33 + k * 0.15, F + 0.32, 0.34, 0.09, 0.02, p.HUSK, bevel=0.0)
    goods.pot(i, 5.68, -0.52, F + 0.32, 0.14, p.BLACK, sides=6)
    goods.shelf(i, 6.12, 1.0, F, 1.4, 1.25, 0.34, 3, _leaves, 0.5, turn=-90)


def _leaves(part, x, y, z, n):
    """A letter: strips of palm leaf between two boards, with a cord around them."""
    part.box(x, y, z, 0.1, 0.26, 0.1, p.HUSK, bevel=0.0)
    part.box(x, y, z, 0.106, 0.04, 0.106, p.RED[0] if n % 2 else p.BLUE, bevel=0.0)


def _site(m):
    house = Hut(X * 2, Y1 - Y0, H, 1.0, z=F, gaps=((0.0, GATE + 0.05),))
    w, d = X, (Y1 - Y0) / 2
    lines = [(house, (-w, -d), (-GATE, -d)), (house, (GATE, -d), (w, -d)), (house, (w, -d), (w, d)), (house, (w, d), (-w, d)), (house, (-w, d), (-w, -d)), (house, (-CX, CY0), (-CX, CY1)), (house, (CX, CY1), (CX, CY0)), (house, (-CX, CY1), (-0.8, CY1)), (house, (0.8, CY1), (CX, CY1)), (house, (-GATE, CY0), (-CX, CY0)), (house, (CX, CY0), (GATE, CY0))]

    def roofs(part, share):
        if share < 1:
            return
        # Beams for the flat roofs, and the frames of the two rooms that will stand on them.
        z = F + H + 0.1
        for k in range(12):
            x = -X + 0.4 + (X * 2 - 0.8) * k / 11
            for a, c in ((Y0 - 0.2, CY0 + 0.2), (CY1 - 0.2, Y1 + 0.2)):
                part.beam((x, a, z), (x, c, z), 0.14, 0.16, p.PALE_TIMBER)
        for hut in (UPPER, PAVILION):
            with hut.at(part):
                hut.posts(part)
                with part.placed(z=hut.h):
                    vault.ribs(part, hut.w, hut.d, hut.rise, step=1.5, **hut.style)

    site(m, [house], lines, base=(-X, Y0, X, Y1), kind="brick", straw=None, extra=roofs)
    clay_heap(m.stages[1], 0, -0.6)
