"""The court of a noble: a hall on six great posts, with painted walls, behind a ditch, a bank, a fence of trunks and a gatehouse.

The real hall had 200 to 300 square metres. This one is smaller,
so that the whole court takes about the same ground as the Roman town house of the game."""

import math

from kit import furniture
from kit.mesh import EARTH

from shared import goods, ground, paint, palette as p, thatch, walls

X, Y0, Y1, H, F = 6.6, -0.6, 6.8, 2.75, 0.08
CORNERS = walls.rectangle(-X, Y0, X, Y1)
CY = (Y0 + Y1) / 2
GREAT = [(x, y) for x in (-3.3, 0.35, 3.7) for y in (CY - 1.75, CY + 1.75)]
GATE = -7.6
BED = -5.32
WAY, SIDE = 1.45, 2.35  # x of the inner and of the outer posts of the gatehouse
TWELVE = [(x, y) for x in (-SIDE, -WAY, WAY, SIDE) for y in (GATE - 0.75, GATE, GATE + 0.75)]
FENCE = [(-SIDE, GATE), (-6.2, GATE + 0.1), (-8.1, GATE + 1.6), (-8.5, -2.4), (-6.8, -0.75)]  # it ends at the corner of the hall
BANK = [(2.75, GATE - 0.75), (6.6, GATE - 0.6), (9.0, GATE + 1.2), (9.35, -2.4), (7.9, -0.3)]
DITCH = (
    [(2.75, GATE - 1.1), (6.75, GATE - 0.95), (9.35, GATE + 1.0), (9.75, -2.4), (8.35, 0.0)],
    [(2.75, GATE - 1.85), (7.0, GATE - 1.7), (9.95, GATE + 0.6), (10.4, -2.4), (8.85, 0.35)],
)


def build(m):
    b = m.body
    gate = walls.door(X, 1.7, 2.2, F, color=p.RED, trim=p.OAK, step=False, leaves=2, open=82)
    front = [walls.shutter(1.5, 0.7, 0.7, 1.2, p.BLUE), walls.shutter(3.3, 0.7, 0.7, 1.2, p.BLUE), gate, walls.shutter(9.9, 0.7, 0.7, 1.2, p.BLUE), walls.shutter(11.7, 0.7, 0.7, 1.2, p.BLUE)]
    ends = [walls.shutter(3.7, 0.7, 0.7, 1.2, p.BLUE)]
    paint_out = [(0.55, p.RED), (0.62, p.SOOT), (9, p.CREAM)]
    paint_in = [(0.8, p.RED), (0.88, p.YELLOW), (9, p.CREAM)]
    walls.daub(b, CORNERS, H, [front, ends, [], ends], paint_out, paint_in, thick=0.28, every=2.2)
    with b.placed(-X, Y0, 0):
        for low, high in ((0.25, 5.4), (7.8, 2 * X - 0.25)):
            b.box((low + high) / 2, -0.033, 2.1, high - low, 0.066, 0.4, p.OAK, bevel=0.0, bottom=True)
            paint.frieze(b, low, high, 2.12, 0.36, y=-0.075)
    with b.indoors():
        ground.floor(b, CORNERS, F, inset=0.14)
        for x, y in GREAT:
            b.rod((x, y, 0), (x, y, H + 0.3), 0.2, p.OAK, sides=8, end_color=p.PALE_OAK[0])
            b.rod((x, y, 1.5), (x, y, 1.8), 0.215, p.RED, sides=8)
            b.rod((x, y, 1.8), (x, y, 1.9), 0.215, p.YELLOW, sides=8)
    _porch(b)
    _court(b)
    _roof(m.roof)
    _hall(m.interior)
    m.marker("Door", 0, GATE - 1.7, 0)
    m.work((-4.6, -4.6, 0.02, 90), (3.9, -4.7, 0.02, 0), (1.95, CY - 0.62, F, 90), (-1.9, CY - 1.3, F, 180), (5.25, 0.85, F, 90))
    m.beds((BED, 1.0, F + 0.35, 90), (BED, 3.1, F + 0.35, 90), (BED, 5.4, F + 0.35, 90))
    m.marker("Store", 5.3, 5.5, F)
    ground.house_site(m, CORNERS, H, _main(), door=(0, X, 1.9), inner=GREAT, pit=(4.9, 1.2), trunks=(-1.5, 3.2), row=0.62, upto=0.3)
    _site(m.stages)


def _main():
    return thatch.Roof(-X, Y0, X, Y1, H, pitch=1.14, eave=0.85, side=0.85, form="gablet", share=0.62, thick=0.34)


def _front():
    """The porch, in a frame that is turned to the front: x goes to the back."""
    return thatch.Roof(-1.2, -1.5, 3.4, 1.5, 2.72, pitch=1.2, eave=0.45, side=0.35, form="gable", thick=0.26)


def _porch(b):
    for x in (-1.35, 1.35):
        b.rod((x, Y0 - 1.95, 0), (x, Y0 - 1.95, 2.72), 0.16, p.OAK, sides=8)
        for z, tall, tone in ((0.5, 0.3, p.BLUE), (0.8, 0.1, p.YELLOW), (1.7, 0.3, p.RED), (2.0, 0.1, p.YELLOW)):
            b.rod((x, Y0 - 1.95, z), (x, Y0 - 1.95, z + tall), 0.175, tone, sides=8)
        paint.shield(b, x * 1.62, Y0 - 0.32, 0.02, 1.3, p.BLUE if x < 0 else p.YELLOW, p.YELLOW if x < 0 else p.RED, tilt=-12)
        b.beam((x, Y0 - 2.1, 2.72), (x, Y0 - 0.02, 2.72), 0.18, 0.18, p.OAK)
    b.box(0, Y0 - 0.95, 0, 2.3, 1.9, 0.09, p.PALE_OAK, bevel=0.03)


def _roof(r):
    roof = _main()
    roof.straw(r, 1.25, cut=(-1.7, 1.7, Y0 - 0.45))
    roof.cap(r, 0.75)
    roof.rafters(r, step=2.2)
    top = roof.length(1.0)
    for way in (-1, 1):
        # The small gable on the top is closed with painted boards.
        with r.placed(roof.cx + way * (top - 0.3), roof.cy, 0, turn=90 * way):
            low = roof.low + (roof.top - roof.low) * roof.share - 0.1
            wide = roof.run * (1 - roof.share) * 0.86
            paint.plate(r, [(-wide, low), (wide, low), (0, low + wide * roof.pitch)], -0.05, 0.05, p.RED)
            paint.rosette(r, 0, low + wide * roof.pitch * 0.36, wide * 0.36, y=-0.062, rim=p.YELLOW)
    roof.boards(r, p.YELLOW, cross=0.55, wide=0.24, tip=p.RED)
    porch = _front()
    with r.placed(0, Y0 - 1.0, 0, turn=90):
        porch.straw(r, 0.75)
        porch.cap(r, 0.5, rods=False)
        porch.gable(r, -1.1, -1, p.CREAM, thick=0.14, hole=False)
        porch.boards(r, p.RED, ways=(-1,), cross=0.45, wide=0.2, tip=p.YELLOW)
    with r.placed(0, Y0 - 2.1, 0):
        paint.rosette(r, 0, 3.42, 0.42, y=-0.02)
    # Beams go across the hall over the great posts, up to the straw.
    for x in (-3.3, 0.35, 3.7):
        for y in (CY - 1.75, CY + 1.75):
            r.rod((x, y, H + 0.32), (x, y, roof.under(y) - 0.2), 0.19, p.OAK, sides=7)
        r.beam((x, CY - 2.1, roof.under(CY - 1.75) - 0.32), (x, CY + 2.1, roof.under(CY - 1.75) - 0.32), 0.2, 0.22, p.OAK)


def _court(b):
    ground.yard(b, [(-1.3, GATE - 1.9), (1.3, GATE - 1.9), (1.7, GATE + 0.4), (6.0, GATE + 0.8), (7.6, -5.0), (6.9, Y0 + 0.4), (-6.9, Y0 + 0.4), (-7.6, -5.0), (-6.0, GATE + 0.8), (-1.7, GATE + 0.4)], 0.02, soft=1)
    for k in (-1, 1):
        line = [(x * k, y) for x, y in FENCE]
        _palisade(b, line)
        outer = [(-x * k, y) for x, y in BANK]
        ground.bank(b, outer if k > 0 else outer[::-1], 0.42, 1.0)
        # Dark earth outside the bank is the ditch. The model cannot go under the ground.
        near, far = DITCH
        for q in zip(near, far, far[1:], near[1:]):
            with b.floor_of(EARTH):
                b.face([(x * k, y, 0.012) for x, y in q][::k], b.pick(p.DARK_EARTH, 0.03))
    _gatehouse(b)
    # The left side: spears, shields and a post for practice. The right side: wine for the guests of the lord.
    for i, (x, y) in enumerate(((-6.9, -4.2), (-6.9, -5.1))):
        paint.shield(b, x, y, 0.02, 1.2, [p.RED, p.BLUE][i], [p.YELLOW, p.CREAM][i], turn=90, tilt=-14)
    b.rod((-7.15, -5.7, 0), (-7.15, -5.7, 1.35), 0.06, p.OAK, sides=5)
    b.rod((-7.15, -3.6, 0), (-7.15, -3.6, 1.35), 0.06, p.OAK, sides=5)
    b.rod((-7.15, -5.9, 1.05), (-7.15, -3.4, 1.05), 0.05, p.OAK, sides=5)
    for y in (-3.8, -5.5):
        goods.spear(b, -6.95, y, 0.0, 2.3, turn=90, tilt=7)
    goods.barrel(b, 5.9, -5.7, 0, 1.0)
    goods.barrel(b, 6.7, -5.2, 0, 1.0)
    goods.barrel(b, 5.0, -5.9, 0, 0.9, lying=True, turn=80)
    for x, y in ((6.85, -3.9), (6.6, -3.45)):
        goods.amphora(b, x, y, 0, 0.95)
    goods.table(b, 3.9, -5.35, 0.02, 1.2, 0.6, 0.72)
    goods.pot(b, 3.65, -5.35, 0.74, 0.28)
    goods.cauldron(b, 4.15, -5.35, 0.74, 0.4, p.MADDER)
    b.rod((-4.0, -4.6, 0), (-4.0, -4.6, 1.75), 0.11, p.PALE_OAK, sides=7)
    b.beam((-4.0, -5.1, 1.35), (-4.0, -4.1, 1.35), 0.1, 0.1, p.OAK)
    b.lathe(-4.0, -4.6, 1.72, [(0.1, 0), (0.16, 0.12), (0.12, 0.3), (0.03, 0.36)], p.STRAW[0], sides=7)


def _palisade(b, line, sides=5, every=0.5, r=0.225):
    """Trunks beside each other with sharp ends, and a rail that holds them."""
    for (x0, y0), (x1, y1) in zip(line, line[1:]):
        length = math.dist((x0, y0), (x1, y1))
        count = max(1, round(length / every))
        with b.along((x0, y0), (x1, y1)):
            for i in range(count):
                tall = 1.5 + b.rng.uniform(-0.09, 0.09)
                shade = b.pick(p.OAK, 0.08)
                b.lathe(length * (i + 0.5) / count, 0, 0, [(r, 0), (r, tall), (0.02, tall + 0.28)], shade, sides=sides, smooth=False, top=False, spin=0.4)
            for side in (-0.22, 0.22):
                b.beam((0, side, 1.05), (length, side, 1.05), 0.07, 0.12, p.PALE_OAK)


def _gatehouse(b):
    """Twelve posts, as in the farms of the nobles. The inner ones hold the open gate."""
    for x, y in TWELVE:
        b.rod((x, y, 0), (x, y, 2.55), 0.14, p.OAK, sides=6)
    for x in (-SIDE, SIDE):
        b.beam((x, GATE - 0.88, 2.6), (x, GATE + 0.88, 2.6), 0.17, 0.17, p.OAK)
    for x in (-WAY, WAY):
        b.rod((x, GATE - 0.75, 1.5), (x, GATE - 0.75, 1.8), 0.155, p.RED, sides=7)
        b.beam((x, GATE - 0.82, 2.6), (x, GATE + 1.0, 2.6), 0.17, 0.17, p.OAK)
        with b.placed(x * 0.87, GATE + 0.12, 0.08, turn=90 + 4 * (x > 0)):
            for i in range(4):
                b.box(0.2 + i * 0.29, 0, 0, 0.27, 0.06, 1.75, p.BLUE, bevel=0.0, bottom=True)
            for z in (0.3, 1.35):
                b.box(0.63, 0, z, 1.1, 0.12, 0.12, p.OAK, bevel=0.0, bottom=True)
    for y in (GATE - 0.75, GATE + 0.75):
        b.beam((-2.6, y, 2.77), (2.6, y, 2.77), 0.17, 0.18, p.OAK)
    # A board with signs over the way in, two horns of war, and a floor for a guard.
    with b.placed(0, GATE - 0.86, 0):
        b.box(0, 0, 2.62, 3.1, 0.07, 0.62, p.RED, bevel=0.0, bottom=True)
        paint.frieze(b, -1.5, 1.5, 2.72, 0.42, y=-0.045, colors=(p.BLUE, p.YELLOW))
    for i in range(9):
        b.box(-2.32 + i * 0.58, GATE, 2.86, 0.57, 1.56, 0.06, p.PALE_OAK, bevel=0.0, bottom=True)
    for x in (-SIDE, SIDE):
        goods.carnyx(b, x, GATE - 0.93, 1.75, 1.8)
    with b.placed(0, 0, 2.9):
        walls.woven(b, (-2.4, GATE + 0.86), (2.4, GATE + 0.86), 0.6, bay=1.2, row=0.2)


def _hall(i):
    # The long fire in the middle, with iron stands and a cauldron for all.
    for x in (-1.9, -1.1):
        furniture.hearth(i, x, CY, F, 0.45, stones=7)
    goods.tripod(i, -1.9, CY, F, high=1.6, wide=0.66, pan=0.72, fill=p.GRAIN[0])
    goods.firedog(i, -0.45, CY, F, 1.0, turn=90)
    # The seat of the lord looks at the fire.
    i.box(2.75, CY, F, 1.3, 2.4, 0.2, p.PALE_OAK, bevel=0.04)
    i.box(2.95, CY, F + 0.2, 0.62, 0.8, 0.34, p.OAK, bevel=0.03)
    i.box(3.22, CY, F + 0.2, 0.12, 0.9, 1.15, p.RED, bevel=0.03)
    goods.checked(i, 2.93, CY, F + 0.5, 0.6, 0.7, 0.07, p.WOAD, p.WELD)
    with i.placed(3.14, CY, F + 0.98, turn=-90):
        paint.arms(i, 0, 0, 0.2, y=-0.012)
    # Low tables and furs for the guests.
    for y, turn in ((CY - 1.05, 2), (CY + 1.2, -3)):
        goods.table(i, 0.55 if y < CY else -1.1, y, F, 2.4 if y > CY else 1.1, 0.55, 0.36, turn=turn)
    for k, x in enumerate((-1.6, -1.05, -0.6)):
        goods.pot(i, x, CY + 1.2, F + 0.36, 0.24, fill=[p.MADDER, p.GRAIN[0], p.MEAT[0]][k])
    goods.pot(i, 0.3, CY - 1.05, F + 0.36, 0.22)
    goods.pot(i, 0.8, CY - 1.05, F + 0.36, 0.26, fill=p.MADDER)
    goods.hides(i, -1.4, CY + 2.05, F, 1.5, 1.1, turn=80)
    goods.hides(i, 1.35, CY + 2.0, F, 1.4, 1.1, turn=95)
    # The family sleeps at the left end, behind a screen of woven branches.
    walls.woven(i, (-4.2, Y0 + 0.4), (-4.2, 1.7), 1.6, bay=0.85, row=0.4)
    walls.woven(i, (-4.2, 3.5), (-4.2, Y1 - 0.4), 1.6, bay=0.85, row=0.4)
    goods.bed(i, BED, 1.0, F, p.MADDER, p.WELD, turn=90, fur=True)
    goods.bed(i, BED, 3.1, F, p.WOAD, p.WOOL, turn=90)
    goods.bed(i, BED, 5.4, F, p.GREEN, p.WELD, turn=90)
    goods.chest(i, -5.9, 4.25, F, 0.7, turn=90, color=p.RED)
    # The stores at the right end.
    goods.barrel(i, 5.9, 4.4, F, 1.0)
    for k in range(2):
        goods.amphora(i, 5.95, 0.5 + k * 0.5, F, 0.9)
    goods.chest(i, 4.6, 0.1, F, 0.95)
    # Shields hang on the back wall.
    for k, x in enumerate((-2.6, -1.55, 1.55, 2.6)):
        paint.shield(i, x, Y1 - 0.36, 1.0, 1.2, [p.RED, p.BLUE, p.YELLOW, p.RED][k], [p.YELLOW, p.CREAM, p.RED, p.CREAM][k], tilt=0)
    _feast(i)
    i.beam((-3.2, Y1 - 0.31, 1.75), (3.2, Y1 - 0.31, 1.75), 0.06, 0.09, p.OAK)
    goods.carnyx(i, 0.0, Y1 - 0.62, F, 1.8)


def _feast(i):
    """Meat turns over the second fire. At the right end stand the wine, a long table and the lyre of the singer."""
    for y in (CY - 0.62, CY + 0.62):
        i.beam((-1.1, y, F), (-1.1, y, F + 0.86), 0.05, 0.05, p.IRON)
    i.beam((-1.1, CY - 0.8, F + 0.88), (-1.1, CY + 0.8, F + 0.88), 0.035, 0.035, p.IRON)
    i.lathe(-1.1, CY, F + 0.72, [(0.05, 0), (0.17, 0.08), (0.2, 0.18), (0.14, 0.3), (0.04, 0.34)], p.MEAT, sides=8)
    goods.table(i, 5.15, 3.1, F, 1.9, 0.6, 0.42, turn=90)
    goods.cauldron(i, 5.15, 3.1, F + 0.42, 0.62, p.MADDER)
    goods.pot(i, 5.15, 2.45, F + 0.42, 0.24)
    goods.pot(i, 5.15, 3.75, F + 0.42, 0.26, fill=p.GRAIN[0])
    for x, y in ((-2.25, CY + 1.85), (-0.6, CY + 1.9), (1.15, CY - 1.75)):
        i.lump(x, y, F, (0.62, 0.56, 0.24), p.STRAW, sides=8, rough=0.1, small=True)
    with i.placed(3.85, Y1 - 0.345, 1.15):
        i.box(0, 0, 0, 0.42, 0.12, 0.34, p.PALE_OAK, bevel=0.05, bottom=True)
        for k in (-1, 1):
            i.beam((k * 0.17, 0, 0.3), (k * 0.24, 0, 0.78), 0.05, 0.06, p.OAK)
        i.beam((-0.33, 0, 0.76), (0.33, 0, 0.76), 0.06, 0.06, p.GOLD)
        for k in range(4):
            i.beam((-0.12 + k * 0.08, -0.075, 0.12), (-0.12 + k * 0.08, -0.04, 0.76), 0.014, 0.014, p.WOOL, ends=False)


def _site(parts):
    """The court grows with the hall: holes, a part of the fence, then all of it."""
    one, two, three = parts
    for x, y in TWELVE:
        one.lathe(x, y, 0.0, [(0.32, 0), (0.26, 0.12), (0.17, 0.12), (0.14, 0.015)], p.DARK_EARTH, sides=8, smooth=False)
        for part in (two, three):
            part.rod((x, y, 0), (x, y, 2.55), 0.14, p.OAK, sides=6, end_color=p.PALE_OAK[0])
    ground.timber(one, 4.6, -4.4, 3.0, 5, 12)
    # The trunks of the fence come one after the other, and the earth of the ditch grows to a bank.
    for part, count, high in ((two, 3, 0.22), (three, 5, 0.4)):
        for k in (-1, 1):
            _palisade(part, [(x * k, y) for x, y in FENCE[:count]], sides=4, every=0.66, r=0.31)
            outer = [(-x * k, y) for x, y in BANK[:count]]
            ground.bank(part, outer if k > 0 else outer[::-1], high, 1.0)
    for k in (-1, 1):
        ground.timber(two, 7.0 * k, -2.6, 2.2, 4, 85)
