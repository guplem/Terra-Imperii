"""The pots, the furniture and the food of the Greeks. Their vases are orange and black, and that alone names them."""

import math

from kit import props

from . import palette as g

AMPHORA = [(0.09, 0), (0.12, 0.05), (0.24, 0.36), (0.26, 0.55), (0.18, 0.72), (0.09, 0.8), (0.085, 0.93), (0.13, 1.0)]


def disc(part, x, y, z, r, color, sides=8):
    """What a pot holds, seen from the top."""
    with part.solid():
        part.face([(x + math.cos(math.tau * i / sides) * r, y + math.sin(math.tau * i / sides) * r, z) for i in range(sides)], color)


def vase(part, x, y, z, size=0.6, kind="amphora", wet=False, sides=None, turn=0.0):
    """A painted vase with a band of figures. wet leaves it in the color of raw clay."""
    s, sides = size, sides or (6 if size < 0.45 else 8)
    clay, black = (part.pick(g.WET_CLAY), None) if wet else (part.pick(g.CLAY), g.BLACK)
    if kind == "krater":  # the wide bowl where wine meets water
        profile = [(0.2, 0), (0.12, 0.1), (0.14, 0.16), (0.36, 0.42), (0.4, 0.66), (0.36, 0.82), (0.46, 0.92), (0.4, 0.9)]
        paint = [0, 1, 0, 1, 0, 1, 0]
    elif kind == "jug":
        profile = [(0.14, 0), (0.22, 0.22), (0.22, 0.45), (0.09, 0.66), (0.09, 0.8), (0.14, 0.92)]
        paint = [0, 1, 0, 1, 0]
    elif kind == "oil":  # the slim bottle for oil (lekythos)
        profile = [(0.1, 0), (0.05, 0.05), (0.13, 0.12), (0.14, 0.52), (0.045, 0.64), (0.045, 0.82), (0.08, 0.96)]
        paint = [0, 0, 1, 0, 0, 1]
    else:
        profile, paint = AMPHORA, [0, 1, 0, 1, 0, 0, 1]
    tones = [(black if black and p else clay) for p in paint]
    part.lathe(x, y, z, [(r * s, h * s) for r, h in profile], lambda r, _s: tones[min(r, len(tones) - 1)], sides=sides, top=False)
    mouth, top = profile[-1] if kind != "krater" else (0.41, 0.88)
    disc(part, x, y, z + (top - 0.05) * s, mouth * 0.96 * s, g.SOOT if not wet else g.WET_CLAY[1], sides)
    if s > 0.3 and kind != "oil":
        low, high, out, neck = {"krater": (0.66, 0.84, 0.42, 0.36), "jug": (0.45, 0.84, 0.23, 0.07)}.get(kind, (0.62, 0.92, 0.23, 0.07))
        for side in ((-1, 1) if kind != "jug" else (1,)):
            with part.placed(x, y, z, turn=turn):
                bend = [(out * 0.98, low), (out, high), (neck, high)]
                if s >= 0.95:  # a large vase has a rounder handle
                    step = min(0.07, (out - neck) / 2)
                    bend[1:2] = [(out, high - step * 1.3), (out - step, high)]
                part.bar([(side * a * s, 0, h * s) for a, h in bend], (0.045 * s, 0.045 * s), tones[-1], up=(0, 1, 0), ends=False)


def cup(part, x, y, z, size=0.2):
    part.lathe(x, y, z, [(size * 0.25, 0), (size * 0.1, size * 0.2), (size * 0.5, size * 0.5)], g.CLAY[1], sides=6, top=False)
    disc(part, x, y, z + size * 0.42, size * 0.4, g.BLACK, 6)


def jar(part, x, y, z, size=0.8, color=None, turn=0.0, sides=7):
    """A plain jar for wine or oil with a pointed foot. It leans in sand or on a wall."""
    shade, s = part.pick(color or g.JAR), size
    part.lathe(x, y, z, [(r * s, h * s) for r, h in ((0.05, 0), (0.2, 0.36), (0.24, 0.6), (0.16, 0.74), (0.07, 0.8), (0.1, 1.0))], lambda *_: shade, sides=sides)
    with part.placed(x, y, z, turn=turn):
        for side in (-1, 1):
            part.beam((side * 0.2 * s, 0, 0.68 * s), (side * 0.08 * s, 0, 0.94 * s), 0.045 * s, 0.045 * s, shade, ends=False)


def pithos(part, x, y, z, size=1.4, lid=True, fill=None, sides=10, bands=True, sunk=0.0):
    """A jar as tall as a person. sunk is the share of it that is in the ground, and nobody draws that part."""
    shade, s = part.pick(g.JAR), size
    dark = tuple(v * 0.88 for v in shade)
    rows = [(0.16, 0), (0.34, 0.24), (0.42, 0.52), (0.38, 0.74), (0.27, 0.88), (0.25, 0.92), (0.33, 0.95), (0.33, 1.0), (0.25, 1.0)]
    if sunk:
        k = next(n for n, row in enumerate(rows) if row[1] > sunk)
        (r0, h0), (r1, h1) = rows[k - 1], rows[k]
        rows = [(r0 + (r1 - r0) * (sunk - h0) / (h1 - h0), sunk), *rows[k:]]
        z -= sunk * s
    rim = len(rows) - 5
    part.lathe(x, y, z, [(r * s, h * s) for r, h in rows], lambda r, _s: dark if r in (rim, rim + 1) else shade, sides=sides, top=False)
    if bands:
        for r, h in ((0.408, 0.42), (0.408, 0.64)):
            if h < sunk + 0.05:
                continue
            part.lathe(x, y, z + h * s, [(r * s, 0), ((r + 0.026) * s, 0.03 * s), ((r - 0.004) * s, 0.06 * s)], dark, sides=sides, smooth=False, top=False)
    if lid:
        part.lathe(x, y, z + 1.0 * s, [(0.35 * s, 0), (0.32 * s, 0.06 * s)], g.LIMESTONE[1], sides=sides, smooth=False)
        part.box(x, y, z + 1.05 * s, 0.13 * s, 0.13 * s, 0.09 * s, g.LIMESTONE[1], bevel=0.0)
    else:
        disc(part, x, y, z + 0.94 * s, 0.27 * s, fill or g.SOOT, sides)


def basket(part, x, y, z, size=0.5, fill=None, count=5):
    """A basket with a heap of round things in it."""
    s, fill = size, fill or g.OLIVES
    part.lathe(x, y, z, [(0.34 * s, 0), (0.45 * s, 0.38 * s), (0.5 * s, 0.46 * s)], g.STRAW[1], sides=8, smooth=False, top=False)
    disc(part, x, y, z + 0.4 * s, 0.46 * s, tuple(v * 0.8 for v in (fill[0] if isinstance(fill, list) else fill)))
    for i in range(count):
        a, d = i * 2.4, 0.3 * s * math.sqrt(i / count)
        part.lump(x + math.cos(a) * d, y + math.sin(a) * d, z + 0.39 * s, (0.3 * s, 0.3 * s, 0.25 * s), fill, sides=5, rough=0.05, smooth=True, small=True)


def sack(part, x, y, z, size=0.6, fill=None):
    props.sack(part, x, y, z, size, color=g.WOOL[1], open_top=fill)


def loaf(part, x, y, z, size=0.28):
    """A round loaf, cut in four like the Greek one."""
    part.lathe(x, y, z, [(size * 0.46, 0), (size * 0.5, size * 0.14), (size * 0.3, size * 0.32)], part.pick(g.BREAD), sides=8)
    for turn in (20, 110):
        with part.placed(x, y, z + size * 0.29, turn=turn):
            part.box(0, 0, 0, size * 0.56, size * 0.05, size * 0.05, g.BREAD[1], bevel=0.0)


# --- furniture -----------------------------------------------------------------------------------------


def couch(part, x, y, z, turn=0.0, blanket=g.PURPLE, w=0.92, length=1.9, stripe=g.YELLOW):
    """A high couch with a pillow at +y. The Greeks sleep on it, and eat on it too."""
    with part.placed(x, y, z, turn=turn):
        for sx in (-1, 1):
            for sy in (-1, 1):
                part.box(sx * (w / 2 - 0.06), sy * (length / 2 - 0.06), 0, 0.12, 0.12, 0.42 if sy < 0 else 0.66, g.DARK_WOOD, bevel=0.0, taper=1.15)
        part.box(0, 0, 0.27, w - 0.05, length - 0.04, 0.1, g.WOOD, bevel=0.0, bottom=True)
        part.box(0, -0.02, 0.37, w - 0.08, length - 0.1, 0.12, g.WOOL, bevel=0.0)
        part.box(0, -length * 0.13, 0.41, w - 0.03, length * 0.66, 0.1, blanket, bevel=0.03)
        part.box(0, -length * 0.13, 0.3, w + 0.01, length * 0.6, 0.12, blanket, bevel=0.0, bottom=True)
        for k in (-1, 1):
            part.box(0, -length * 0.13 + k * length * 0.2, 0.32, w + 0.03, 0.09, 0.2, stripe, bevel=0.0, bottom=True)
        part.box(0, length / 2 - 0.24, 0.48, w * 0.76, 0.3, 0.17, g.CREAM, bevel=0.0, taper=0.85)


def chair(part, x, y, z, turn=0.0, seat=g.BAND):
    """The klismos: legs that curve out, and a round board for the shoulders. The person looks to -y."""
    with part.placed(x, y, z, turn=turn):
        for sx in (-1, 1):
            part.beam((sx * 0.19, -0.17, 0.42), (sx * 0.24, -0.29, 0), 0.05, 0.05, g.WOOD, ends=False)
            part.beam((sx * 0.19, 0.17, 0.42), (sx * 0.24, 0.32, 0), 0.05, 0.05, g.WOOD, ends=False)
            part.beam((sx * 0.19, 0.17, 0.4), (sx * 0.21, 0.3, 0.86), 0.05, 0.05, g.WOOD, ends=False)
        part.box(0, 0, 0.38, 0.44, 0.42, 0.06, g.WOOD, bevel=0.0, bottom=True)
        part.box(0, 0, 0.44, 0.4, 0.38, 0.06, seat, bevel=0.024)
        back = [(-0.25, 0.2), (-0.14, 0.29), (0.14, 0.29), (0.25, 0.2)]
        part.loft([[(px, py, h) for px, py in [*back, *[(a * 0.86, b + 0.045) for a, b in back[::-1]]]] for h in (0.74, 0.92)], lambda *_: g.WOOD[1], smooth=False, bottom=True)


def stool(part, x, y, z, turn=0.0, seat=None):
    """A light stool with four round legs (diphros)."""
    with part.placed(x, y, z, turn=turn):
        for sx in (-1, 1):
            for sy in (-1, 1):
                part.beam((sx * 0.15, sy * 0.13, 0.38), (sx * 0.17, sy * 0.15, 0), 0.05, 0.05, g.DARK_WOOD, ends=False)
        part.box(0, 0, 0.36, 0.42, 0.36, 0.07, seat or g.WOOD, bevel=0.024, bottom=True)


def table(part, x, y, z, w=1.0, d=0.5, h=0.62, turn=0.0, color=None):
    """Three legs, so it stands on a floor that is not flat."""
    with part.placed(x, y, z, turn=turn):
        part.box(0, 0, h - 0.06, w, d, 0.06, color or g.WOOD, bevel=0.024, bottom=True)
        for px, py in ((-w / 2 + 0.1, -d / 2 + 0.09), (-w / 2 + 0.1, d / 2 - 0.09), (w / 2 - 0.12, 0)):
            part.beam((px, py, h - 0.05), (px * 1.05, py * 1.1, 0), 0.07, 0.07, g.DARK_WOOD, ends=False)


def bench(part, x, y, z, w=2.0, d=0.6, h=0.78, turn=0.0, color=None):
    """A strong table for work or for sale."""
    with part.placed(x, y, z, turn=turn):
        part.box(0, 0, h - 0.08, w, d, 0.08, color or g.PALE_WOOD, bevel=0.024, bottom=True)
        for sx in (-1, 1):
            part.box(sx * (w / 2 - 0.14), 0, 0, 0.1, d * 0.84, h - 0.07, g.WOOD, bevel=0.0)
        part.box(0, 0, h * 0.28, w - 0.3, 0.07, 0.09, g.WOOD, bevel=0.0, bottom=True)


def chest(part, x, y, z, w=0.9, turn=0.0, paint=g.YELLOW):
    with part.placed(x, y, z, turn=turn):
        for sx in (-1, 1):
            part.box(sx * (w / 2 - 0.05), 0, 0, 0.11, 0.48, 0.44, g.DARK_WOOD, bevel=0.0)
        part.box(0, 0, 0.07, w - 0.04, 0.44, 0.35, g.WOOD, bevel=0.0, bottom=True)
        part.box(0, 0, 0.2, w * 0.56, 0.47, 0.12, paint, bevel=0.0, bottom=True)
        part.box(0, 0, 0.43, w + 0.06, 0.54, 0.09, g.WOOD, bevel=0.03, bottom=True)


def shelf(part, x, y, z, w=1.4, h=1.4, d=0.34, rows=3, goods=None, step=0.36):
    """Boards against a wall (its back is +y). goods(part, x, y, z, n) puts one thing on it."""
    with part.placed(x, y, z):
        for sx in (-1, 1):
            part.box(sx * (w / 2 - 0.04), 0, 0, 0.08, d, h, g.WOOD, bevel=0.0)
        count = max(1, int(w / step))
        for row in range(rows):
            level = 0.12 + (h - 0.18) * row / max(1, rows - 1)
            part.box(0, 0, level, w, d, 0.05, g.PALE_WOOD, bevel=0.0, bottom=True)
            for i in range(count if goods else 0):
                goods(part, (i - (count - 1) / 2) * (w - 0.36) / max(1, count - 1), 0, level + 0.05, row * count + i)


def rug(part, x, y, z, w, d, turn=0.0, color=g.PURPLE, border=g.WOOL[0], heart=g.YELLOW):
    with part.placed(x, y, z, turn=turn):
        for i, (k, tone) in enumerate(((0.0, color), (0.1, border), (0.17, color), (0.34, heart))):
            a, b, h = w / 2 - k, d / 2 - k, 0.012 + i * 0.0065
            if a > 0.05 and b > 0.05:
                with part.solid():
                    part.face([(-a, -b, h), (a, -b, h), (a, b, h), (-a, b, h)], part.pick(tone, 0.02))


def meander(part, x0, x1, y, z, size=0.2, color=g.CREAM):
    """The line that hooks over and over, painted on a face that looks to -y. It is the sign of the Greeks."""
    count = max(1, round((x1 - x0) / size))
    s = (x1 - x0) / count
    for k in range(count):
        a = x0 + k * s
        for u, v, wide, tall in ((0, 0.84, 0.84, 0.16), (0.68, 0.3, 0.16, 0.54), (0.32, 0.3, 0.36, 0.16), (0, 0, 0.16, 0.84), (0.16, 0, 0.84, 0.16)):
            p, q, low, high = a + u * s, a + (u + wide) * s, z + v * s, z + (v + tall) * s
            with part.solid():
                part.face([(p, y, low), (q, y, low), (q, y, high), (p, y, high)], color)


def loom(part, x, y, z, turn=0.0, cloth=g.PURPLE):
    """An upright loom. Weights of clay pull the threads, and the cloth grows from the top. The weaver stands at -y."""
    with part.placed(x, y, z, turn=turn):
        for sx in (-1, 1):
            part.beam((sx * 0.72, -0.12, 0), (sx * 0.72, 0.16, 1.95), 0.09, 0.09, g.WOOD, up=(0, 1, 0))
        part.rod((-0.86, 0.12, 1.86), (0.86, 0.12, 1.86), 0.06, g.PALE_WOOD, sides=7)
        part.rod((-0.8, -0.06, 0.92), (0.8, -0.06, 0.92), 0.035, g.PALE_WOOD, sides=6)
        rows, tones = [(1.82, 0.05), (1.62, 0.03), (1.52, 0.02), (1.1, -0.04)], [part.pick(tone) for tone in (g.WOOL[0], g.YELLOW, cloth)]
        part.bar([(0, b, up) for up, b in rows], (1.16, 0.035), lambda k, _: tones[min(k, 2)], up=(0, 1, 0))
        for k in range(6):
            px = -0.5 + k * 0.2
            part.beam((px, -0.04, 1.1), (px, -0.09, 0.34), 0.025, 0.02, g.WOOL[1], up=(0, 1, 0), ends=False)
            part.box(px, -0.09, 0.2, 0.1, 0.07, 0.15, g.JAR, bevel=0.0, bottom=True, taper=0.7)


def quern(part, x, y, z, turn=0.0):
    """The mill of Olynthus: a flat stone on a table, and a stone with a hopper that a long bar swings over it.

    The miller stands at -y and pushes the bar to the left and to the right.
    """
    with part.placed(x, y, z, turn=turn):
        part.box(0, 0.05, 0, 1.15, 0.8, 0.58, g.MUD_PALE, bevel=0.03)
        part.box(0, 0.05, 0.58, 1.05, 0.7, 0.1, g.LAVA, bevel=0.024)
        part.box(0.06, 0.05, 0.68, 0.52, 0.5, 0.15, g.LAVA, bevel=0.024)
        part.box(0.06, 0.05, 0.8, 0.3, 0.26, 0.05, g.GRAIN, bevel=0.0)
        part.beam((0.02, 0.62, 0.9), (0.1, -0.95, 0.9), 0.07, 0.07, g.PALE_WOOD)
        part.box(0.02, 0.6, 0, 0.12, 0.12, 0.98, g.WOOD, bevel=0.0)
        for px, py in ((-0.42, -0.12), (-0.36, 0.2), (0.46, -0.05)):
            part.lathe(px, py, 0.675, [(0.11, 0), (0.02, 0.05)], g.FLOUR, sides=6)


def dome_oven(part, x, y, z, size=1.2):
    """A dome of clay with a mouth at -y. Its fire burns inside, and then the bread takes its place."""
    s, up = size, 0.4
    with part.placed(x, y, z):
        part.lathe(0, 0, 0, [(0.6 * s, 0), (0.6 * s, up)], g.LIMESTONE, sides=12, smooth=False)
        part.lathe(0, 0, up, [(0.54 * s, 0), (0.53 * s, 0.24 * s), (0.42 * s, 0.5 * s), (0.22 * s, 0.66 * s), (0.09 * s, 0.7 * s)], lambda *_: part.pick(g.MUD_DARK, 0.03), sides=12)
        part.box(0, -0.47 * s, up - 0.02, 0.52 * s, 0.26 * s, 0.42 * s, g.MUD_DARK, bevel=0.03)
        part.box(0, -0.56 * s, up + 0.01, 0.34 * s, 0.1 * s, 0.3 * s, g.SOOT, bevel=0.0)
        part.box(0, -0.6 * s, up + 0.01, 0.26 * s, 0.05 * s, 0.1 * s, g.EMBER, bevel=0.0)
        part.box(0, -0.68 * s, up - 0.1, 0.6 * s, 0.22 * s, 0.09, g.LIMESTONE, bevel=0.0, bottom=True)


def hearth(part, flame, x, y, z, size=0.8):
    """A square of stones on the floor with a fire, and a pot over it on three legs."""
    for sx, sy, w, d in ((0, -1, 1.0, 0.18), (0, 1, 1.0, 0.18), (-1, 0, 0.18, 0.64), (1, 0, 0.18, 0.64)):
        part.box(x + sx * size * 0.41, y + sy * size * 0.41, z, w * size, d * size, 0.17, g.LIMESTONE, bevel=0.0)
    part.box(x, y, z, size * 0.66, size * 0.66, 0.05, g.SOOT, bevel=0.0)
    for k in range(3):
        a = k * 1.05
        part.rod((x - math.cos(a) * 0.2, y - math.sin(a) * 0.2, z + 0.08), (x + math.cos(a) * 0.2, y + math.sin(a) * 0.2, z + 0.12), 0.04, g.SOOT, sides=5, end_color=g.EMBER)
    for k, (h, w) in enumerate(((0.42, 0.13), (0.3, 0.1), (0.34, 0.1))):
        a = k * 2.1
        flame.lathe(x + math.cos(a) * 0.08, y + math.sin(a) * 0.08, z + 0.1, [(w * 0.7, 0), (w, h * 0.3), (0.01, h)], (g.EMBER, g.FLAME, g.EMBER)[k], sides=5, smooth=False)
    for k in range(3):
        a = k * 2.094 + 0.5
        part.beam((x + math.cos(a) * 0.3, y + math.sin(a) * 0.3, z + 0.05), (x + math.cos(a) * 0.17, y + math.sin(a) * 0.17, z + 0.62), 0.04, 0.04, g.BRONZE, ends=False)
    part.lathe(x, y, z + 0.56, [(0.1, 0), (0.22, 0.1), (0.22, 0.24), (0.25, 0.27)], g.BRONZE, sides=9, bottom=True, top=False)
    part.lathe(x, y, z + 0.76, [(0.21, 0), (0.05, 0.01)], g.GRAIN[1], sides=9)


def lamp(part, x, y, z, h=1.15):
    part.lathe(x, y, z, [(0.16, 0), (0.05, 0.06), (0.022, 0.12), (0.02, h), (0.12, h + 0.05)], g.BRONZE, sides=6)
    part.lathe(x, y, z + h + 0.05, [(0.05, 0), (0.05, 0.05), (0.01, 0.17)], g.EMBER, sides=5)


def shield(part, x, y, z, size=0.88, turn=0.0, tilt=-12.0, color=g.BAND, sign=g.CREAM):
    """A round shield with a bronze rim that hangs or leans on a wall behind it (+y)."""
    with part.placed(x, y, z, turn=turn, tilt=90 + tilt):
        r = size / 2
        part.lathe(0, 0, 0, [(r, 0), (r, 0.03), (r * 0.86, 0.05), (r * 0.5, 0.12), (r * 0.1, 0.14)], lambda ring, _s: g.BRONZE if ring < 2 else color, sides=14, bottom=True)
        for k in range(3):
            a = k * 2.094 + math.pi / 2
            with part.placed(math.cos(a) * r * 0.32, math.sin(a) * r * 0.32, 0.115, turn=math.degrees(a)):
                part.box(0, 0, 0, r * 0.5, r * 0.17, 0.03, sign, bevel=0.0)
