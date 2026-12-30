"""The brick kiln: a chamber of brick over a fire, a shed where the wet bricks dry, and a trough where feet mix the clay."""

import math

from kit import furniture, palette as c, props, roofs, stages, walls

KX, KY, KW, KD, KH = 2.35, 1.35, 3.7, 3.3, 2.15  # the chamber
SX0, SX1, SY0, SY1 = -4.35, -0.55, -0.9, 3.7  # the posts of the shed
LOW, RISE = 2.15, 0.85
ROW = 0.215  # one row of bricks
RAW = [tuple(v * k for v in c.DAUB) for k in (0.98, 0.9, 1.06)]  # dry clay before the fire
WET = tuple(v * 0.72 for v in c.CLAY[1])


def build(m):
    b = m.body
    furniture.ground(b, [(-4.8, -3.6), (0, -4.3), (4.6, -3.6), (4.8, 0), (4.6, 3.6), (0, 4.2), (-4.8, 4.0)], 0.02)
    _chamber(b, KH)
    _mouth(b, fire=True)
    _load(b)
    _shed(b)
    roofs.board_roof(m.roof, SX0, SY0, SX1, SY1, LOW, RISE, eave=0.5, side=0.35)
    _racks(m.interior)
    _bench(b, m.interior)
    _trough(b)
    _things(b)
    m.marker("Door", -0.2, -4.2, 0)
    m.work((-1.7, -1.0, 0.02, 180), (KX, -1.75, 0.02, 180), (-3.6, -1.75, 0.02, 180))
    m.marker("Store", 0.1, -2.3, 0.02)
    m.marker("Corner1", -5, -5, 0)
    m.marker("Corner2", 5, 5, 0)
    m.marker("Smoke", KX, KY, KH + 0.5)
    m.marker("StockClay_2x1x2", -3.9, -3.35, 0.02)
    m.marker("StockBricks_3x2x4", 3.75, -3.2, 0.02)
    m.marker("StockWood_3x1x2_posts", 0.95, -3.1, 0, 90)
    m.marker("SiteWood_3x1x3", 2.7, -5.6, 0)
    m.marker("SiteClay_4x1x2", -2.2, -5.6, 0)
    _site(m.stages)


def _site(parts):
    """First the marks and the pit of the fire, then half of the chamber and the posts, then all but the roof and the bricks."""
    one, two, three = parts
    stages.marked(one, SX0, SY0, KX + KW / 2, SY1, pile=False)
    _chamber(one, ROW * 2)
    for part in (two, three):
        furniture.ground(part, [(-4.8, -3.6), (4.6, -3.6), (4.6, 3.6), (-4.8, 4.0)], 0.02)
        _shed(part, beams=part is three)
    _chamber(two, ROW * 6)
    _chamber(three, KH)
    _mouth(three)
    for part, x, y in ((one, -1.6, 0.6), (two, -2.4, 1.0)):
        part.lump(x, y, 0, (1.5, 1.2, 0.5), [WET, c.CLAY[1]], sides=9, rough=0.12)
    props.tool(one, -0.4, 0.3, 0.03, "shovel", tilt=-14, length=1.3)
    props.plank_pile(two, -2.4, 2.8, 0.03, length=2.2, rows=3, turn=4)


def _corners(z):
    """The walls lean in a little, because the load presses them out."""
    lean = 0.07 * z
    return walls.rectangle(KX - KW / 2 + lean, KY - KD / 2 + lean, KX + KW / 2 - lean, KY + KD / 2 - lean)


def _chamber(b, high):
    """Rows of brick with clay between them. Each row begins half a brick later than the last one."""
    rows = round(high / ROW)
    r = b.rng
    core = [[(x, y, z) for x, y in _inside(z, 0.05)] for z in (0, rows * ROW - 0.03)]
    b.loft(core, c.CUT, smooth=False)
    for row in range(rows):
        z = row * ROW
        corners = _corners(z)
        for side in range(4):
            a, e = corners[side], corners[(side + 1) % 4]
            length = math.dist(a, e)
            count = round(length / 0.46)
            step = length / count
            with b.along(a, e):
                for i in range(count + row % 2):
                    low, top = max(0, (i - (row % 2) * 0.5) * step), min(length, (i + 1 - (row % 2) * 0.5) * step)
                    if side == 0 and z < 1.0 and abs((low + top) / 2 - length / 2) < 0.62:
                        continue  # the mouth of the fire
                    b.box((low + top) / 2, 0.09, z, top - low - 0.018, 0.2 + r.uniform(-0.012, 0.012), ROW - 0.018, c.BRICK, bevel=0.0)
    if high == KH:
        # Buttresses of clay hold the corners.
        for x, y in _corners(0):
            sx, sy = math.copysign(0.13, x - KX), math.copysign(0.13, y - KY)
            b.box(x + sx * 0.2, y + sy * 0.2, 0, 0.62, 0.62, 1.25, RAW, bevel=0.05, taper=0.86)
            b.box(x + sx * 0.2 - sx * 0.4, y + sy * 0.2 - sy * 0.4, 1.24, 0.5, 0.5, 0.12, c.TILES, bevel=0.02)


def _inside(z, more):
    x0, y0 = _corners(z)[0]
    x1, y1 = _corners(z)[2]
    return walls.rectangle(x0 + more, y0 + more, x1 - more, y1 - more)


def _mouth(b, fire=False):
    """An arch over the fire. The hot air goes up through the floor of the chamber."""
    y, wide, tall = KY - KD / 2, 0.52, 0.52
    foot = 0.4
    arch = [(KX + math.cos(a) * wide, foot + math.sin(a) * tall) for a in (math.pi * k / 9 for k in range(10))]
    b.face([(KX - wide, y - 0.012, 0.03), (KX + wide, y - 0.012, 0.03), *((x, y - 0.012, z) for x, z in arch)], c.SOOT)
    for k in range(9):
        a = math.pi * (k + 0.5) / 9
        with b.placed(KX, y - 0.05, foot):
            p, q = (math.cos(a) * (wide - 0.02), math.sin(a) * (tall - 0.02)), (math.cos(a) * (wide + 0.24), math.sin(a) * (tall + 0.24))
            b.beam((p[0], 0, p[1]), (q[0], 0, q[1]), 0.17, 0.2, c.BRICK[k % 4], up=(0, 1, 0))
    for side in (-1, 1):
        b.box(KX + side * (wide + 0.11), y - 0.05, 0, 0.24, 0.2, foot, c.BRICK[side], bevel=0.0)
    if fire:
        furniture.fire(b, KX, y - 0.2, 0.03, 0.52)
        b.lump(KX + 0.15, y - 0.62, 0.0, (1.0, 0.5, 0.12), [c.SOOT], sides=8, rough=0.1)


def _load(b):
    """Old tiles close the top of the full kiln. The heat goes out between them."""
    x0, y0 = _corners(KH)[0]
    x1, y1 = _corners(KH)[2]
    # Clay between the wall and the tiles keeps the heat in.
    b.box(KX, KY, KH - 0.12, x1 - x0 - 0.2, y1 - y0 - 0.2, 0.14, RAW, bevel=0.0)
    rows, across = 5, 7
    for row in range(rows):
        for i in range(across):
            x = x0 + 0.42 + (x1 - x0 - 0.84) * i / (across - 1)
            y = y0 + 0.45 + (y1 - y0 - 0.9) * row / (rows - 1)
            high = 0.34 - 0.055 * (abs(i - (across - 1) / 2) ** 1.5) - 0.05 * abs(row - (rows - 1) / 2)
            with b.placed(x, y, KH - 0.04, turn=b.rng.uniform(-9, 9)):
                b.box(0, 0, 0, 0.4, 0.5, max(0.07, high + b.rng.uniform(-0.03, 0.03)), c.TILES, bevel=0.025)


def _shed(b, beams=True):
    for x in (SX0, (SX0 + SX1) / 2, SX1):
        for y, high in ((SY0, LOW), (SY1, LOW + RISE)):
            furniture.post(b, x, y, 0, high - 0.12, 0.15, color=c.WOOD, stone=False)
    if beams:
        for y, z in ((SY0, LOW - 0.1), (SY1, LOW + RISE - 0.1)):
            b.beam((SX0 - 0.3, y, z), (SX1 + 0.3, y, z), 0.14, 0.15, c.WOOD, bevel=0.02)


def _racks(i):
    """Wet bricks stand on their long side, with air between them. The ones at the back are nearly dry."""
    for n, y in enumerate((3.2, 2.35, 1.5)):
        for row in range((4, 3, 2)[n]):
            for k in range(11):
                x = SX0 + 0.4 + k * 0.3 + (0.08 if row % 2 else 0)
                i.box(x, y, 0.05 + row * 0.175, 0.11, 0.36, 0.165, RAW[(k + n) % 3] if n < 2 else c.CLAY[(k + row) % 3], bevel=0.0)
        i.box((SX0 + SX1) / 2, y, 0.02, SX1 - SX0 - 0.35, 0.44, 0.03, c.PALE_WOOD, bevel=0.0)


def _bench(b, i):
    """The table where a hand presses the clay into a frame of wood."""
    x, y = -1.7, -0.2
    furniture.table(b, x, y, 0.02, 1.7, 0.75, color=c.PALE_WOOD)
    i.lump(x - 0.5, y + 0.05, 0.78, (0.5, 0.45, 0.24), [WET, c.CLAY[1]], sides=8, rough=0.12, small=True)
    for dx, dy, w, d in ((0, -0.13, 0.46, 0.03), (0, 0.13, 0.46, 0.03), (-0.22, 0, 0.03, 0.26), (0.22, 0, 0.03, 0.26), (0.02, 0, 0.03, 0.26)):
        i.box(x + 0.2 + dx, y - 0.08 + dy, 0.775, w, d, 0.1, c.WOOD, bevel=0.0)
    i.box(x + 0.09, y - 0.08, 0.78, 0.17, 0.2, 0.08, c.CLAY[0], bevel=0.0)
    props.pot(i, x + 0.65, y + 0.15, 0.775, 0.22, fill=c.WATER)


def _trough(b):
    """A flat pit with boards around it, for the clay and the water."""
    x, y = -3.45, -0.35
    for dx, dy, w, d in ((0, -0.5, 1.4, 0.08), (0, 0.5, 1.4, 0.08), (-0.68, 0, 0.08, 1.0), (0.68, 0, 0.08, 1.0)):
        b.box(x + dx, y + dy, 0, w, d, 0.24, c.WOOD, bevel=0.0)
    b.box(x, y, 0.02, 1.3, 0.94, 0.12, WET, bevel=0.0)
    b.lump(x + 0.15, y + 0.1, 0.1, (0.7, 0.5, 0.2), [WET, c.CLAY[1]], sides=8, rough=0.14, small=True)


def _things(b):
    props.tool(b, SX0 - 0.1, SY0 - 0.35, 0, "shovel", turn=20, tilt=10, length=1.3)
    props.amphora(b, -2.55, SY0 - 0.25, 0.02, 0.62)
    # Tiles from the last fire lean at the wall of the kiln.
    for k in range(7):
        with b.placed(4.45, 0.2 + k * 0.17, 0.02, turn=0):
            b.box(0.12, 0, 0, 0.44, 0.045, 0.5, c.TILES[k % 6], bevel=0.0)
    for k, (x, y) in enumerate(((1.0, 3.75), (1.4, 3.85), (1.15, 3.8))):
        b.box(x, y, 0.02 + (k == 2) * 0.17, 0.36, 0.22, 0.16, c.BRICK[k], bevel=0.0)
    props.bush(b, 4.4, 3.7, 0, 0.6)
    props.bush(b, -4.7, 4.0, 0, 0.5)
