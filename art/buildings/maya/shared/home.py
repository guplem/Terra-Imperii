"""Beds, mats, cloth, tools of stone, wood and the animals of a home."""

import math

from . import palette as p


def mat(part, x, y, z, w, d, turn=0.0, color=None, trim=p.RED[0]):
    """A mat of palm leaves with two lines of color."""
    with part.placed(x, y, z, turn=turn):
        for k, (u0, u1, lift, tone) in enumerate(((-0.5, 0.5, 0.013, color or p.BASKET[2]), (-0.4, -0.33, 0.02, trim), (0.33, 0.4, 0.02, trim))):
            with part.solid():
                part.face([(w * u0, -d / 2, lift), (w * u1, -d / 2, lift), (w * u1, d / 2, lift), (w * u0, d / 2, lift)], part.pick(tone, 0.02))


def bed(part, x, y, z, turn=0.0, blanket=p.RED[0], stripe=p.CREAM, w=1.0, length=1.9):
    """A low frame of poles with a net of sticks, a mat and a cotton cloth. The head is at +y."""
    with part.placed(x, y, z, turn=turn):
        for sx in (-1, 1):
            for sy in (-1, 1):
                part.rod((sx * (w / 2 - 0.06), sy * (length / 2 - 0.1), 0), (sx * (w / 2 - 0.06), sy * (length / 2 - 0.1), 0.36), 0.05, p.WOOD, sides=6, end_color=p.CUT_WOOD)
            part.rod((sx * (w / 2 - 0.06), -length / 2, 0.3), (sx * (w / 2 - 0.06), length / 2, 0.3), 0.042, p.WOOD, sides=6)
        count = 9
        for i in range(count):
            v = -length / 2 + 0.06 + (length - 0.12) * i / (count - 1)
            part.rod((-w / 2 + 0.01, v, 0.345), (w / 2 - 0.01, v, 0.345), 0.03, p.PALE_WOOD, sides=5)
        part.box(0, 0, 0.368, w - 0.14, length - 0.1, 0.03, p.BASKET[2], bevel=0.0, bottom=True)
        part.box(0, -0.22, 0.396, w - 0.1, length - 0.72, 0.06, blanket, bevel=0.025, bottom=True)
        part.box(0, 0.12, 0.4, w - 0.09, 0.16, 0.066, stripe, bevel=0.0, bottom=True)
        part.box(0, length / 2 - 0.25, 0.396, w * 0.5, 0.22, 0.09, p.COTTON, bevel=0.03)


def bench(part, x, y, z, w, d, h=0.42, spots=True, cushion=p.RED[0], turn=0.0):
    """The wide plastered bench of a rich house. By day it is a seat, and at night a bed. A jaguar skin lies on it."""
    with part.placed(x, y, z, turn=turn):
        part.box(0, 0, 0, w, d, h, p.LIME, bevel=0.03)
        part.box(0, 0.0, h * 0.62, w + 0.06, d + 0.06, h * 0.3, p.RED, bevel=0.0, bottom=True)
        mat(part, 0, 0, h, w - 0.2, d - 0.16, trim=p.JADE)
        if spots:
            skin(part, w * 0.1, -0.02, h + 0.0135, min(1.3, w * 0.55), d * 0.62)
        if cushion:
            part.box(-w * 0.32, d * 0.12, h + 0.02, 0.5, 0.42, 0.13, cushion, bevel=0.05)


def skin(part, x, y, z, w, d, turn=0.0):
    """The skin of a jaguar."""
    with part.placed(x, y, z, turn=turn):
        shape = [(-0.5, -0.3), (-0.36, -0.5), (-0.26, -0.27), (0.2, -0.27), (0.32, -0.5), (0.44, -0.34), (0.4, -0.1), (0.56, -0.08), (0.56, 0.08), (0.4, 0.1), (0.44, 0.34), (0.32, 0.5), (0.2, 0.27), (-0.26, 0.27), (-0.36, 0.5), (-0.5, 0.3), (-0.42, 0.0)]
        with part.solid():
            part.face([(u * w, v * d, 0.012) for u, v in shape], p.JAGUAR)
        for k in range(14):
            u, v = -0.33 + (k * 0.283) % 0.7, -0.17 + (k * 0.127) % 0.34
            with part.solid():
                part.face([(u * w + math.cos(n * math.tau / 5) * 0.034, v * d + math.sin(n * math.tau / 5) * 0.03, 0.02) for n in range(5)], p.SPOTS)


def cloth(part, x, y, z, w=0.45, d=0.32, layers=3, colors=(p.COTTON[0], p.RED[0], p.BLUE_GREEN)):
    for i in range(layers):
        part.box(x + part.rng.uniform(-0.015, 0.015), y + part.rng.uniform(-0.015, 0.015), z + i * 0.078, w - i * 0.02, d - i * 0.015, 0.076, colors[i % len(colors)], bevel=0.0)


def hanging(part, x, y, z, w, h, base=p.COTTON[0], trim=p.RED[0], turn=0.0):
    """A cotton cloth that hangs over a pole at the height z, with bands and a row of diamonds."""
    with part.placed(x, y, z, turn=turn), part.solid():
        for side in (-1, 1):

            def plate(points, color, lift=0.0, side=side):
                part.face([(a, side * (0.036 + lift), b) for a, b in points][:: -side], color)

            shade = part.pick(base, 0.02)
            plate([(-w / 2, -h), (w / 2, -h), (w / 2, 0), (-w / 2, 0)], shade)
            for low, high, tone in ((0.88, 0.8, trim), (0.77, 0.73, p.BLUE_GREEN), (0.32, 0.26, trim)):
                plate([(-w / 2, -h * low), (w / 2, -h * low), (w / 2, -h * high), (-w / 2, -h * high)], tone, 0.007)
            count = max(2, round(w / 0.24))
            for i in range(count):
                u, k = w * ((i + 0.5) / count - 0.5), min(w / count * 0.4, h * 0.13)
                plate([(u, -h * 0.53 - k), (u + k, -h * 0.53), (u, -h * 0.53 + k), (u - k, -h * 0.53)], trim if i % 2 else p.BLUE_GREEN, 0.007)
        part.face([(-w / 2, -0.036, 0), (w / 2, -0.036, 0), (w / 2, 0.036, 0), (-w / 2, 0.036, 0)], base)


def axe(part, x, y, z, turn=0.0, tilt=14.0, length=0.95):
    """An axe with a blade of chert through its handle. It leans to the back."""
    with part.placed(x, y, z, turn=turn, tilt=-tilt):
        part.beam((0, 0, 0), (0, 0, length), 0.055, 0.05, p.PALE_WOOD, up=(0, 1, 0))
        part.box(0.05, 0, length - 0.2, 0.34, 0.05, 0.11, p.CHERT, bevel=0.0, bottom=True)
        part.box(0, 0, length - 0.24, 0.09, 0.085, 0.19, p.ROPE, bevel=0.0, bottom=True)


def stick(part, x, y, z, turn=0.0, tilt=10.0, length=1.5):
    """The digging stick of the farmer, with a point that the fire made hard."""
    with part.placed(x, y, z, turn=turn, tilt=-tilt):
        part.rod((0, 0, 0.2), (0, 0, length), 0.028, p.PALE_WOOD, sides=6)
        part.rod((0, 0, 0), (0, 0, 0.21), 0.008, p.CHARCOAL[0], sides=6, radius_b=0.03)


def wood_pile(part, x, y, z, length=0.9, across=5, rows=3, turn=0.0, radius=0.065):
    """Thin firewood in rows. It lies in the direction y, and each row rests on the one below."""
    with part.placed(x, y, z, turn=turn):
        for row in range(rows):
            for i in range(across - row):
                px = (i - (across - row - 1) / 2) * radius * 2
                shift = part.rng.uniform(-0.05, 0.05)
                level = radius * (1 + row * 1.7)
                part.rod((px, -length / 2 + shift, level), (px, length / 2 + shift, level), radius, p.BARK, sides=6, end_color=p.CUT_WOOD)


def rack(part, x, y, z, w=1.2, h=1.3, d=0.36, rows=3, thing=None, turn=0.0):
    """Shelves of poles, tied with vine. thing(part, x, y, z, n) puts one good on each place. The back is +y."""
    with part.placed(x, y, z, turn=turn):
        for sx in (-1, 1):
            for sy in (-1, 1):
                part.rod((sx * (w / 2 - 0.04), sy * (d / 2 - 0.04), 0), (sx * (w / 2 - 0.04), sy * (d / 2 - 0.04), h), 0.035, p.WOOD, sides=5)
        for row in range(rows):
            level = 0.14 + (h - 0.3) * row / max(1, rows - 1)
            part.box(0, 0, level, w, d, 0.045, p.PALE_WOOD, bevel=0.0, bottom=True)
            count = max(1, int((w - 0.14) / 0.3))
            for i in range(count if thing else 0):
                thing(part, (i - (count - 1) / 2) * 0.3, 0, level + 0.045, row * count + i)


def fence(part, points, z=0.0, h=0.7, every=0.16):
    """Sticks side by side, with one long tie."""
    for a, b in zip(points, points[1:]):
        count = max(1, round(math.dist(a, b) / every))
        for i in range(count + (b == points[-1])):
            t = i / count
            px, py = a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t
            part.rod((px, py, z), (px, py, z + h * part.rng.uniform(0.88, 1.08)), 0.032, p.PALE_WOOD, sides=5)
    part.bar([(*q, z + h * 0.6) for q in points], (0.09, 0.05), p.ROPE, up=(0, 0, 1))


def hive(part, x, y, z, turn=0.0, long=0.62):
    """A home for bees without a sting: a tube of clay with a plate on each end and a small hole. It lies on two stones."""
    with part.placed(x, y, z, turn=turn):
        for s in (-1, 1):
            part.box(s * long * 0.3, 0, 0, 0.12, 0.3, 0.12, p.LIMESTONE, bevel=0.0)
        part.rod((-long / 2, 0, 0.25), (long / 2, 0, 0.25), 0.14, p.CLAY[2], sides=9)
        for s in (-1, 1):
            part.rod((s * (long / 2 - 0.02), 0, 0.25), (s * (long / 2 + 0.03), 0, 0.25), 0.115, p.CREAM, sides=9)
        part.rod((0, -0.15, 0.25), (0, -0.128, 0.25), 0.03, p.BLACK, sides=6)


# --- animals ---------------------------------------------------------------------------------------------


def turkey(part, x, y, z, turn=0.0, size=1.0):
    """A turkey. It looks to -y."""
    dark, light = (0.27, 0.24, 0.25), (0.62, 0.45, 0.31)
    with part.placed(x, y, z, turn=turn, scale=size):
        for s in (-1, 1):
            part.beam((s * 0.06, 0.02, 0), (s * 0.05, 0.02, 0.2), 0.022, 0.022, p.OCHRE, ends=False)
        body = [((0, 0.24, 0.36), 0.06), ((0, 0.12, 0.31), 0.13), ((0, -0.04, 0.3), 0.145), ((0, -0.17, 0.35), 0.09), ((0, -0.21, 0.46), 0.045), ((0, -0.23, 0.56), 0.04), ((0, -0.29, 0.59), 0.03)]
        rings = [[(cx + math.cos(a) * r, cy + math.sin(a) * r * 0.25 * (1 if k < 4 else 0.4), cz + math.sin(a) * r) for a in (math.tau * i / 7 for i in range(7))] for k, ((cx, cy, cz), r) in enumerate(body)]
        part.loft(rings, lambda k, _s: part.pick([light, dark, dark, dark, p.BLUE_GREEN, p.RED[0], p.RED[0]][k], 0.05), bottom=True)
        fan = [(math.sin(math.radians(a)) * 0.24, 0.27, 0.36 + math.cos(math.radians(a)) * 0.24) for a in range(-80, 81, 32)]
        for a, b in zip(fan, fan[1:]):
            for way in (1, -1):
                part.face([(0, 0.2 + 0.008 * way, 0.3), (b[0], b[1] + 0.008 * way, b[2]), (a[0], a[1] + 0.008 * way, a[2])][::-way], part.pick(light, 0.08))


def dog(part, x, y, z, turn=0.0, color=(0.72, 0.52, 0.34)):
    """A small dog that sleeps in the shade, with its head on its legs. It looks to -y."""
    with part.placed(x, y, z, turn=turn):
        part.lump(0, 0.1, -0.02, (0.3, 0.52, 0.27), color, sides=9, rough=0.05, smooth=True, vary=0.03)
        part.lump(0.03, -0.24, 0.01, (0.17, 0.22, 0.17), color, sides=8, rough=0.05, smooth=True, vary=0.03)
        part.box(0.035, -0.35, 0.02, 0.075, 0.13, 0.08, tuple(v * 0.8 for v in color), bevel=0.024)
        for s in (-1, 1):
            part.lathe(0.03 + s * 0.06, -0.2, 0.13, [(0.035, 0), (0.005, 0.1)], tuple(v * 0.7 for v in color), sides=4)
            part.rod((s * 0.1, -0.05, 0.035), (s * 0.09, -0.34, 0.03), 0.032, color, sides=5)
        part.rod((0.1, 0.32, 0.035), (0.21, 0.08, 0.035), 0.025, color, sides=5, radius_b=0.012)
