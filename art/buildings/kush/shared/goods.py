"""Pots, cups, food, cotton and tools of Kush, and its furniture."""

import math

from kit import props

from . import palette as e


def jar(part, x, y, z, size=0.8, color=None, painted=False, sides=9):
    """A tall jar for beer or water: a round body and a narrow neck. The painted one has bands of white and red."""
    s, shade = size, part.pick(color or e.CLAY)
    tones = [shade, e.WHITE if painted else shade, e.HEMATITE if painted else shade, e.WHITE if painted else shade, shade, shade]
    profile = [(0.1 * s, 0), (0.24 * s, 0.17 * s), (0.31 * s, 0.4 * s), (0.29 * s, 0.52 * s), (0.2 * s, 0.68 * s), (0.105 * s, 0.76 * s), (0.13 * s, 0.98 * s)]
    part.lathe(x, y, z, profile, lambda r, _s: tones[min(r, 5)], sides=sides, top=False)
    part.lathe(x, y, z + 0.94 * s, [(0.12 * s, 0), (0.03 * s, 0.01)], lambda *_: e.SOOT, sides=sides)


def pot(part, x, y, z, size=0.4, fill=None, black=True, sides=8):
    """A round black pot, made by hand, with a white line cut into it."""
    s, shade = size, part.pick(e.BLACK_CLAY if black else e.CLAY)
    line = e.WHITE if black else e.HEMATITE
    profile = [(0.2 * s, 0), (0.46 * s, 0.22 * s), (0.52 * s, 0.46 * s), (0.5 * s, 0.56 * s), (0.36 * s, 0.76 * s), (0.42 * s, 0.88 * s)]
    part.lathe(x, y, z, profile, lambda r, _s: line if r == 2 else shade, sides=sides, top=False)
    part.lathe(x, y, z + 0.78 * s, [(0.4 * s, 0), (0.1 * s, 0.12 * s if fill else 0.01)], lambda *_: fill or e.SOOT, sides=sides)


def cup(part, x, y, z, size=0.2, color=None, fill=None):
    """The thin painted cup of Meroe."""
    s = size
    part.lathe(x, y, z, [(0.28 * s, 0), (0.48 * s, 0.35 * s), (0.5 * s, 0.6 * s), (0.52 * s, 0.85 * s)], lambda r, _s: e.HEMATITE if r == 1 else (color or e.FINE_CLAY), sides=7, top=False)
    part.lathe(x, y, z + 0.7 * s, [(0.5 * s, 0), (0.1 * s, 0.01)], lambda *_: fill or e.SOOT, sides=7)


def big_jar(part, x, y, z, size=1.1, sunk=0.0, lid=True):
    """A storage jar as high as a child. It stands in a ring of mud."""
    s, shade = size, part.pick(e.CLAY)
    part.lathe(x, y, z, [(0.5 * s, 0), (0.44 * s, 0.13), (0.3 * s, 0.14)], e.MUD_DARK, sides=9, smooth=False, top=False)
    dark = tuple(v * 0.86 for v in shade)
    part.lathe(x, y, z - sunk, [(0.26 * s, 0.02), (0.46 * s, 0.3 * s), (0.48 * s, 0.6 * s), (0.45 * s, 0.68 * s), (0.27 * s, 0.94 * s), (0.31 * s, 1.02 * s)], lambda r, _s: dark if r == 2 else shade, sides=10, top=not lid)
    if lid:
        part.lathe(x, y, z - sunk + 1.02 * s, [(0.33 * s, 0), (0.3 * s, 0.06), (0.08 * s, 0.09), (0.07 * s, 0.17)], e.THATCH[2], sides=9, smooth=False)


def basket(part, x, y, z, size=0.5, fill=None, count=6):
    """A woven basket with a line of color. fill is a list of colors for round things."""
    s = size
    tones = [e.MAT[0], e.HEMATITE, e.MAT[1]]
    part.lathe(x, y, z, [(0.33 * s, 0), (0.43 * s, 0.22 * s), (0.47 * s, 0.32 * s), (0.51 * s, 0.5 * s)], lambda r, _s: tones[r % 3], sides=9, smooth=False, top=False)
    base = fill[0] if isinstance(fill, list) else fill or e.SOOT
    part.lathe(x, y, z + 0.38 * s, [(0.47 * s, 0), (0.12 * s, 0.14 * s if fill else 0.01)], lambda *_: tuple(v * 0.9 for v in base), sides=9)
    for i in range(count if fill else 0):
        a, d = i * 2.4, 0.32 * s * math.sqrt(i / count)
        part.lump(x + math.cos(a) * d, y + math.sin(a) * d, z + 0.4 * s, (0.25 * s, 0.25 * s, 0.22 * s), part.pick(fill), sides=5, rough=0.08, smooth=True, small=True)


def heap(part, x, y, z, size, color, rough=0.06):
    """Grain, ore or charcoal in a pile."""
    part.lathe(x, y, z, [(size * 0.5, 0), (size * 0.36, size * 0.15), (size * 0.08, size * 0.32)], color, sides=9, wobble=rough)


def lumps(part, x, y, z, size, color, count=8):
    """A pile of rough pieces, such as ore, charcoal or slag."""
    part.lathe(x, y, z, [(size * 0.48, 0), (size * 0.33, size * 0.17), (size * 0.1, size * 0.28)], color, sides=8, wobble=0.1, smooth=False)
    for i in range(count):
        a, d = i * 2.4, size * 0.46 * math.sqrt((i + 0.4) / count)
        k = size * part.rng.uniform(0.17, 0.27)
        part.lump(x + math.cos(a) * d, y + math.sin(a) * d, z + max(0, size * (0.2 - 0.42 * d / size)), (k, k, k * 0.8), color, sides=5, small=True, rough=0.2)


def cloth(part, x, y, z, w=0.45, d=0.32, layers=3, colors=(e.COTTON[0], e.BLUE, e.COTTON[1])):
    """Cotton cloth that is folded in a pile."""
    for i in range(layers):
        part.box(x + part.rng.uniform(-0.02, 0.02), y + part.rng.uniform(-0.02, 0.02), z + i * 0.08, w - i * 0.02, d - i * 0.015, 0.075, colors[i % len(colors)], bevel=0.0)


def hanging(part, x, y, z, w, h, ground=e.COTTON[0], stripe=e.BLUE, pattern=True, fringe=True):
    """Cloth that hangs from a line at the height z, seen from both sides: a stripe, a row of diamonds and a fringe."""
    with part.solid():
        for side in (-1, 1):
            shade = part.pick(ground, 0.02) if side < 0 else tuple(v * 0.92 for v in ground)

            def plate(points, color, lift=0.0, side=side):
                part.face([(x + a, y + side * (0.012 + lift), z + b) for a, b in points][:: -side], color)

            plate([(-w / 2, -h), (w / 2, -h), (w / 2, 0), (-w / 2, 0)], shade)
            if stripe:
                plate([(-w / 2, -h * 0.94), (w / 2, -h * 0.94), (w / 2, -h * 0.84), (-w / 2, -h * 0.84)], stripe, 0.007)
            count = max(2, round(w / 0.26))
            for i in range(count if pattern else 0):
                u, k = w * ((i + 0.5) / count - 0.5), min(w / count * 0.42, h * 0.13)
                plate([(u, -h * 0.7 - k), (u + k, -h * 0.7), (u, -h * 0.7 + k), (u - k, -h * 0.7)], e.DEEP_BLUE if i % 2 else e.RED, 0.007)
    for i in range(round(w / 0.14) if fringe else 0):
        part.box(x - w / 2 + 0.07 + i * 0.14, y, z - h - 0.1, 0.05, 0.022, 0.11, stripe or ground, bevel=0.0, bottom=True)


def mat(part, x, y, z, w, d, turn=0.0, border=e.HEMATITE, color=None):
    """A mat on the floor with a border and a line of diamonds."""
    with part.placed(x, y, z, turn=turn):
        for i, (k, tone) in enumerate(((0.0, border), (0.07, color or e.MAT[0]))):
            a, b, h = w / 2 - k, d / 2 - k, 0.013 + i * 0.0065
            with part.solid():
                part.face([(-a, -b, h), (a, -b, h), (a, b, h), (-a, b, h)], part.pick(tone, 0.02))
        count = max(2, round(max(w, d) / 0.4))
        for i in range(count):
            u = max(w, d) * ((i + 0.5) / count - 0.5) * 0.86
            cx, cy = (u, 0) if w >= d else (0, u)
            with part.solid():
                part.face([(cx, cy - 0.11, 0.026), (cx + 0.11, cy, 0.026), (cx, cy + 0.11, 0.026), (cx - 0.11, cy, 0.026)], border)


# --- fire and food ---------------------------------------------------------------------------------------


def flames(part, x, y, z, size):
    with part.burning(x, y, z + size * 0.6) as fire:
        for i, (h, w, tone) in enumerate(((1.6, 0.6, e.EMBER), (1.1, 0.45, e.YELLOW), (1.2, 0.42, e.EMBER))):
            a = i * 2.1
            fire.lathe(x + math.cos(a) * size * 0.3, y + math.sin(a) * size * 0.3, z, [(w * size * 0.7, 0), (w * size, h * size * 0.3), (0.01, h * size)], tone, sides=5, smooth=False)


def griddle(part, x, y, z, size=0.62, bread=True):
    """A flat plate of clay on three stones over a fire. Kush baked its sorghum bread on it."""
    for i in range(3):
        a = i * math.tau / 3 + math.pi / 2
        part.lump(x + math.cos(a) * size * 0.4, y + math.sin(a) * size * 0.4, z - 0.02, (0.22, 0.22, 0.27), e.BLACK_STONE, sides=6, small=True)
    part.lathe(x, y, z, [(size * 0.42, 0.005), (size * 0.1, 0.05)], e.CHARCOAL, sides=8)
    flames(part, x, y, z + 0.04, 0.12)
    part.lathe(x, y, z + 0.23, [(size * 0.5, 0), (size * 0.56, 0.05), (size * 0.5, 0.055), (size * 0.48, 0.035)], e.BLACK_CLAY[0], sides=11, smooth=False, bottom=True)
    if bread:
        part.lathe(x + 0.02, y, z + 0.265, [(size * 0.36, 0), (size * 0.33, 0.025)], e.BREAD, sides=9)


def flat_breads(part, x, y, z, count=4, size=0.4):
    """Breads on a plate of straw."""
    part.lathe(x, y, z, [(size * 0.56, 0), (size * 0.62, 0.025)], e.MAT, sides=10, smooth=False)
    for i in range(count):
        part.lathe(x + part.rng.uniform(-0.02, 0.02), y + part.rng.uniform(-0.02, 0.02), z + 0.022 + i * 0.029, [(size * 0.5, 0), (size * 0.47, 0.03)], e.BREAD, sides=9, bottom=True)


def quern(part, x, y, z, turn=0.0):
    """A stone for grinding, with the grain on it. The worker kneels at the end +y."""
    with part.placed(x, y, z, turn=turn):
        part.box(0, 0, 0, 0.46, 0.72, 0.2, e.MUD_DARK, bevel=0.04)
        with part.placed(0, 0, 0.21, tilt=7):
            part.box(0, 0, -0.06, 0.34, 0.6, 0.11, e.BLACK_STONE, bevel=0.03)
            part.rod((-0.15, 0.1, 0.1), (0.15, 0.1, 0.1), 0.05, e.DARK_SANDSTONE, sides=6)
            part.lathe(0, -0.13, 0.052, [(0.11, 0), (0.03, 0.05)], e.SORGHUM[1], sides=7)


# --- furniture -------------------------------------------------------------------------------------------


def bed(part, x, y, z, turn=0.0, blanket=e.BLUE, w=0.95, length=1.9):
    """The bed of the Sudan: a frame of wood with a net of leather, on four turned legs. The head is at +y."""
    with part.placed(x, y, z, turn=turn):
        for sx in (-1, 1):
            for sy in (-1, 1):
                part.lathe(sx * (w / 2 - 0.05), sy * (length / 2 - 0.07), 0, [(0.05, 0), (0.07, 0.1), (0.045, 0.2), (0.075, 0.32), (0.06, 0.46)], e.ACACIA[0], sides=6)
            part.rod((sx * (w / 2 - 0.05), -length / 2 + 0.03, 0.36), (sx * (w / 2 - 0.05), length / 2 - 0.03, 0.36), 0.045, e.ACACIA, sides=6)
        for sy in (-1, 1):
            part.rod((-w / 2 + 0.03, sy * (length / 2 - 0.07), 0.36), (w / 2 - 0.03, sy * (length / 2 - 0.07), 0.36), 0.045, e.ACACIA, sides=6)
        # The net shows at the feet, where the blanket ends.
        for i in range(5):
            v = -length / 2 + 0.14 + i * 0.1
            part.beam((-w / 2 + 0.06, v, 0.36), (w / 2 - 0.06, v, 0.36), 0.035, 0.02, e.LEATHER, ends=False)
        part.box(0, 0.24, 0.35, w - 0.13, length - 0.68, 0.075, blanket, bevel=0.03, bottom=True)
        part.box(0, -0.2, 0.352, w - 0.12, 0.13, 0.082, e.WHITE, bevel=0.0, bottom=True)
        part.box(0, length / 2 - 0.27, 0.42, w * 0.55, 0.22, 0.09, e.COTTON, bevel=0.04)


def stool(part, x, y, z, seat=e.LEATHER, size=0.4):
    """A low stool with a seat of leather."""
    for i in range(4):
        a = math.tau * i / 4 + math.pi / 4
        part.beam((x + math.cos(a) * size * 0.52, y + math.sin(a) * size * 0.52, z), (x + math.cos(a) * size * 0.4, y + math.sin(a) * size * 0.4, z + 0.34), 0.05, 0.05, e.ACACIA, ends=False)
    part.box(x, y, z + 0.32, size, size, 0.07, seat, bevel=0.024, bottom=True)


def chest(part, x, y, z, w=0.8, turn=0.0):
    """A wooden box with small plates of ivory and a dark edge."""
    with part.placed(x, y, z, turn=turn):
        part.box(0, 0, 0.05, w, 0.46, 0.38, e.WOOD, bevel=0.0, bottom=True)
        for sx in (-1, 1):
            part.box(sx * (w / 2 - 0.05), 0, 0, 0.12, 0.49, 0.44, e.ACACIA, bevel=0.0)
        part.box(0, 0, 0.43, w + 0.05, 0.53, 0.09, e.ACACIA, bevel=0.03, bottom=True)
        for i in range(3):
            with part.solid():
                u, k = (i - 1) * w * 0.22, 0.065
                part.face([(u, -0.238, 0.24 - k), (u + k, -0.238, 0.24), (u, -0.238, 0.24 + k), (u - k, -0.238, 0.24)], e.HORN)


def shelf(part, x, y, z, w=1.2, h=1.2, d=0.32, rows=3, goods=None, turn=0.0):
    """Benches of mud against a wall (its back is +y), like steps. goods(part, x, y, z, n) puts one thing on each place."""
    with part.placed(x, y, z, turn=turn):
        for sx in (-1, 1):
            part.box(sx * (w / 2 - 0.06), 0, 0, 0.12, d, h, e.MUD_PALE, bevel=0.03)
        for row in range(rows):
            level = 0.08 + (h - 0.13) * row / max(1, rows - 1)
            part.box(0, 0, level, w - 0.06, d - 0.02, 0.055, e.WOOD, bevel=0.0, bottom=True)
            count = max(1, int(w / 0.34))
            for i in range(count if goods else 0):
                goods(part, (i - (count - 1) / 2) * (w - 0.4) / max(1, count - 1), 0, level + 0.055, row * count + i)


def table(part, x, y, z, w=0.9, d=0.55, h=0.5, turn=0.0):
    with part.placed(x, y, z, turn=turn):
        part.box(0, 0, h - 0.06, w, d, 0.06, e.WOOD, bevel=0.024, bottom=True)
        for sx in (-1, 1):
            for sy in (-1, 1):
                part.box(sx * (w / 2 - 0.08), sy * (d / 2 - 0.08), 0, 0.08, 0.08, h - 0.05, e.ACACIA, bevel=0.0)


def tool(part, x, y, z, kind, turn=0.0, tilt=12.0, length=1.2):
    props.tool(part, x, y, z, kind, turn=turn, tilt=tilt, length=length)


def bellows(part, x, y, z, turn=0.0):
    """A clay pot with a loose skin and a stick on it. The worker pumps the stick, and the air goes out at -y."""
    with part.placed(x, y, z, turn=turn):
        part.lathe(0, 0, 0, [(0.2, 0), (0.25, 0.13), (0.23, 0.22)], e.CLAY, sides=9, top=False)
        part.lathe(0, 0, 0.21, [(0.25, 0), (0.24, 0.05), (0.13, 0.13), (0.05, 0.21)], e.LEATHER, sides=9, wobble=0.05)
        part.beam((0, 0, 0.36), (0, 0.04, 1.05), 0.04, 0.04, e.WOOD, up=(0, 1, 0))
