"""What fills the rooms: wine jars, loaves, tablets, silver, rugs with lozenges, and furniture with turned legs."""

import math

from kit import props

from . import palette as p


def jar(part, x, y, z, size=0.9, color=None, seal=True, sides=8, stand=True):
    """A storage jar for wine or beer. A cap of clay with a seal closes it, and a ring of clay holds its foot."""
    s, shade = size, part.pick(color or p.PALE_CLAY)
    if stand:
        part.lathe(x, y, z, [(0.24 * s, 0), (0.125 * s, 0.1 * s)], p.CLAY[1], sides=sides, smooth=False, top=False)
    up = 0.05 * s if stand else 0
    dark = tuple(v * 0.84 for v in shade)
    shape = [(0.1 * s, 0), (0.24 * s, 0.24 * s), (0.29 * s, 0.52 * s), (0.27 * s, 0.62 * s), (0.13 * s, 0.82 * s), (0.17 * s, 0.94 * s)]
    part.lathe(x, y, z + up, shape, lambda r, _s: dark if r == 2 else shade, sides=sides, top=False)
    if seal:
        part.lathe(x, y, z + up + 0.9 * s, [(0.18 * s, 0), (0.16 * s, 0.09 * s), (0.06 * s, 0.12 * s)], p.RED, sides=6)
    else:
        part.lathe(x, y, z + up + 0.9 * s, [(0.15 * s, 0), (0.03 * s, 0.01)], p.SOOT, sides=sides)


def vat(part, x, y, z, size=1.0, fill=p.GRAIN[0], color=None):
    """A wide open jar for the mash of the beer."""
    s, shade = size, part.pick(color or p.CLAY)
    part.lathe(x, y, z, [(0.3 * s, 0), (0.46 * s, 0.3 * s), (0.44 * s, 0.6 * s), (0.5 * s, 0.68 * s), (0.42 * s, 0.7 * s), (0.4 * s, 0.6 * s)], shade, sides=10, top=False)
    part.lathe(x, y, z + 0.6 * s, [(0.42 * s, 0), (0.1 * s, 0.03 * s)], fill, sides=10)


def pot(part, x, y, z, size=0.3, color=None, sides=6):
    s, shade = size, part.pick(color or p.CLAY)
    part.lathe(x, y, z, [(0.26 * s, 0), (0.48 * s, 0.4 * s), (0.26 * s, 0.82 * s), (0.34 * s, s)], lambda *_: shade, sides=sides, top=False)
    part.lathe(x, y, z + 0.88 * s, [(0.3 * s, 0), (0.05 * s, 0.01)], p.SOOT, sides=sides)


def bowl(part, x, y, z, size=0.3, color=None, fill=None):
    """A wide flat bowl, the drinking cup of the Persians."""
    shade = part.pick(color or p.CLAY)
    part.lathe(x, y, z, [(size * 0.22, 0), (size * 0.5, size * 0.32)], shade, sides=8, top=False)
    part.lathe(x, y, z + size * 0.22, [(size * 0.42, 0), (size * 0.1, size * (0.22 if fill else 0.012))], fill or p.SOOT, sides=8)


def loaf(part, x, y, z, size=0.28, kind=0):
    """The tablets name thirteen kinds of loaves. These are three: a ring, a long one and a flat one."""
    shade = part.pick(p.BREAD)
    if kind % 3 == 0:
        part.lathe(x, y, z, [(size * 0.5, 0), (size * 0.52, size * 0.16), (size * 0.34, size * 0.3), (size * 0.14, size * 0.2)], shade, sides=8)
    elif kind % 3 == 1:
        part.lump(x, y, z, (size * 0.62, size * 1.15, size * 0.42), shade, sides=7, rough=0.05, small=True)
    else:
        part.lathe(x, y, z, [(size * 0.56, 0), (size * 0.56, size * 0.09), (size * 0.44, size * 0.14)], shade, sides=8)


def basket(part, x, y, z, size=0.5, fill=None, count=6):
    props.basket(part, x, y, z, size, fill=fill or p.APPLE, count=count)


def sack(part, x, y, z, size=0.6, open_top=None):
    props.sack(part, x, y, z, size, color=p.SACK, open_top=open_top)


def heap(part, x, y, z, w, d, h, color=p.GRAIN):
    """A soft hill of grain."""
    rings = [[(x + math.cos(a) * w * r, y + math.sin(a) * d * r, z + h * k) for a in (math.tau * n / 12 for n in range(12))] for r, k in ((0.5, 0), (0.33, 0.55), (0.14, 0.93), (0.03, 1.0))]
    part.loft(rings, color, smooth=False, vary=0.03)


# --- tablets and silver --------------------------------------------------------------------------------


def tablet(part, x, y, z, size=0.16, turn=0.0, flat=True):
    """A small pillow of clay with lines of signs and a seal."""
    with part.placed(x, y, z, turn=turn):
        if flat:
            part.box(0, 0, 0, size, size * 0.72, size * 0.28, p.TABLET, bevel=0.0, taper=0.88)
            for k in (-1, 1):
                part.box(0, k * size * 0.16, size * 0.2, size * 0.6, size * 0.06, size * 0.1, p.SOIL[0], bevel=0.0)
        else:
            part.box(0, 0, 0, size, size * 0.3, size * 0.8, p.TABLET, bevel=0.0)


def tablets(part, x, y, z, turn=0.0, w=1.5, h=1.75, rows=4, d=0.36):
    """The archive: boards of cedar with rows of tablets that stand, each with a label. Its back is +y."""
    with part.placed(x, y, z, turn=turn):
        for side in (-1, 1):
            part.box(side * (w / 2 - 0.04), 0, 0, 0.08, d, h, p.CEDAR, bevel=0.0)
        for row in range(rows):
            level = 0.08 + (h - 0.14) * row / (rows - 1)
            part.box(0, 0, level, w - 0.03, d - 0.02, 0.05, p.PALE_WOOD, bevel=0.0, bottom=True)
            if row == rows - 1:
                continue
            count = round((w - 0.3) / 0.21)
            for k in range(count):
                if part.rng.random() < 0.88:
                    part.box((k - (count - 1) / 2) * 0.21, part.rng.uniform(-0.03, 0.03), level + 0.05, 0.16, 0.13, part.rng.uniform(0.17, 0.24), p.TABLET, bevel=0.0)


def shelf(part, x, y, z, w=1.3, h=1.4, d=0.36, rows=3, goods=None, turn=0.0):
    """Boards against a wall (its back is +y). goods(part, x, y, z, n) puts one thing on it."""
    with part.placed(x, y, z, turn=turn):
        for side in (-1, 1):
            part.box(side * (w / 2 - 0.04), 0, 0, 0.08, d, h, p.CEDAR, bevel=0.0)
        for row in range(rows):
            level = 0.1 + (h - 0.16) * row / max(1, rows - 1)
            part.box(0, 0, level, w - 0.03, d - 0.02, 0.05, p.PALE_WOOD, bevel=0.0, bottom=True)
            count = max(1, int(w / 0.36))
            for k in range(count if goods and (row < rows - 1 or h < 1.55) else 0):
                goods(part, (k - (count - 1) / 2) * (w - 0.42) / max(1, count - 1), 0, level + 0.05, row * count + k)


def silver(part, x, y, z, rows=3, turn=0.0, color=p.SILVER):
    """Bars of silver in a pile."""
    with part.placed(x, y, z, turn=turn):
        for row in range(rows):
            for k in range(rows + 1 - row):
                part.box((k - (rows - row) / 2) * 0.17, 0, row * 0.083, 0.145, 0.4, 0.085, color, bevel=0.0, taper=0.8)


def horn(part, x, y, z, size=0.3, turn=0.0, color=p.GOLD):
    """A cup that ends in the front of an animal. It lies on its bend."""
    with part.placed(x, y, z, turn=turn, scale=size):
        # The last ring is the mouth, and its end is the wine.
        bend = [(0.55, 0, 0.2), (0.33, 0, 0.2), (0.1, 0, 0.25), (-0.17, 0, 0.38), (-0.5, 0, 0.62)]
        part.bar(bend, [0.11, 0.14, 0.18, 0.23, 0.3], lambda k, _: p.WINE if k == len(bend) - 1 else color, sides=7)
        part.box(0.6, 0, 0.0, 0.24, 0.2, 0.34, color, bevel=0.0)


def balance(part, x, y, z, high=0.8, turn=0.0):
    """Two pans of bronze on a beam. The treasury weighs its silver."""
    with part.placed(x, y, z, turn=turn):
        part.lathe(0, 0, 0, [(0.16, 0), (0.05, 0.07), (0.035, high)], p.BRONZE, sides=6, smooth=False)
        part.beam((-0.42, 0, high - 0.05), (0.42, 0, high - 0.05), 0.05, 0.06, p.BRONZE)
        for side in (-1, 1):
            for k in (-1, 1):
                part.rod((side * 0.4, 0, high - 0.05), (side * 0.4 + k * 0.13, 0, high * 0.42), 0.012, p.BRONZE, sides=3)
            part.lathe(side * 0.4, 0, high * 0.36, [(0.07, 0), (0.18, 0.07), (0.14, 0.05)], p.GOLD, sides=8, smooth=False)


# --- fire ----------------------------------------------------------------------------------------------


def flames(part, x, y, z, size):
    for k, (h, w, shade) in enumerate(((1.7, 0.6, p.EMBER), (1.1, 0.45, p.YELLOW), (1.3, 0.42, p.EMBER))):
        a = k * 2.1
        part.lathe(x + math.cos(a) * size * 0.3, y + math.sin(a) * size * 0.3, z, [(w * size * 0.7, 0), (w * size, h * size * 0.3), (0.01, h * size)], shade, sides=5, smooth=False)


def oven(part, x, y, z, size=0.9, turn=0.0, flame=None):
    """A round clay oven, open at the top. The flat breads stick to its wall. The hole for the air is at -y."""
    s = size
    with part.placed(x, y, z, turn=turn):
        part.lathe(0, 0, 0, [(0.52 * s, 0), (0.5 * s, 0.35 * s), (0.42 * s, 0.74 * s), (0.36 * s, 0.86 * s), (0.27 * s, 0.86 * s), (0.3 * s, 0.6 * s)], p.BRICKS, sides=11, top=False, wobble=0.015)
        part.lathe(0, 0, 0.6 * s, [(0.32 * s, 0), (0.1 * s, 0.03)], p.EMBER, sides=9)
        part.box(0, -0.45 * s, 0, 0.38 * s, 0.2 * s, 0.32 * s, p.MUD_DARK, bevel=0.0)
        part.box(0, -0.51 * s, 0.02, 0.22 * s, 0.1 * s, 0.21 * s, p.SOOT, bevel=0.0)
    if flame is not None:
        flames(flame, x, y, z + 0.61 * s, 0.26 * s)


def dome_oven(part, x, y, z, size=1.3, turn=0.0, lit=True):
    """A large oven of bricks with a round top and a mouth at -y. The bread bakes on its hot floor."""
    s = size
    with part.placed(x, y, z, turn=turn):
        part.box(0, 0, 0, s, s * 1.05, 0.5, p.MUD_DARK, bevel=0.03)
        part.lathe(0, 0.02 * s, 0.5, [(0.48 * s, 0), (0.48 * s, 0.16 * s), (0.4 * s, 0.36 * s), (0.24 * s, 0.52 * s), (0.12 * s, 0.56 * s), (0.12 * s, 0.62 * s), (0.08 * s, 0.62 * s)], p.BRICKS, sides=12, smooth=False)
        for side in (-1, 1):
            part.box(side * 0.24 * s, -0.42 * s, 0.5, 0.12 * s, 0.2 * s, 0.32 * s, p.MUD_PALE, bevel=0.0)
        part.box(0, -0.42 * s, 0.5 + 0.3 * s, 0.62 * s, 0.22 * s, 0.1 * s, p.MUD_PALE, bevel=0.0, bottom=True)
        part.box(0, -0.4 * s, 0.505, 0.36 * s, 0.14 * s, 0.3 * s, p.SOOT, bevel=0.0)
        if lit:
            part.box(0, -0.45 * s, 0.505, 0.3 * s, 0.08 * s, 0.09 * s, p.EMBER, bevel=0.0)


def lamp(part, x, y, z, h=1.1, fire=None):
    """A tall stand of bronze in steps, as on the reliefs of Persepolis. fire is the part of the flame."""
    part.lathe(x, y, z, [(0.2, 0), (0.17, 0.06), (0.05, 0.12), (0.045, h * 0.55), (0.1, h * 0.6), (0.05, h * 0.65), (0.05, h - 0.16), (0.19, h)], p.BRONZE, sides=7, crease={2})
    flames(fire or part, x, y, z + h - 0.005, 0.14)


# --- furniture -----------------------------------------------------------------------------------------


def _leg(part, x, y, z, h, color=p.CEDAR):
    """A turned leg: rings and a round foot."""
    part.lathe(x, y, z, [(0.06, 0), (0.032, h * 0.24), (0.058, h * 0.55), (0.045, h)], color, sides=5, smooth=False, top=False)


def rug(part, x, y, z, w, d, turn=0.0, color=p.RED, trim=p.CREAM, inner=p.BLUE, signs=0):
    """A knotted rug: borders, and a row of lozenges in its field."""
    with part.placed(x, y, z, turn=turn):
        for k, (less, tone) in enumerate(((0.0, color), (0.09, trim), (0.14, color), (0.26, inner))):
            a, b, h = w / 2 - less, d / 2 - less, 0.012 + k * 0.0065
            if a > 0.04 and b > 0.04:
                with part.solid():
                    part.face([(-a, -b, h), (a, -b, h), (a, b, h), (-a, b, h)], part.pick(tone, 0.02))
        long, high = max(0.1, d - 0.62), min(0.3, w / 2 - 0.3)
        for k in range(signs):
            cy, half = -long / 2 + long * (k + 0.5) / signs, min(long / signs * 0.46, high * 1.4)
            for less, tone, lift in ((1.0, trim, 0.038), (0.55, color, 0.0445)):
                with part.solid():
                    part.face([(0, cy - half * less, lift), (high * less, cy, lift), (0, cy + half * less, lift), (-high * less, cy, lift)], tone)


def bed(part, x, y, z, turn=0.0, blanket=p.BLUE, w=0.95, length=1.9):
    """A bed on turned legs. The head is at +y."""
    with part.placed(x, y, z, turn=turn):
        for side in (-1, 1):
            for end in (-1, 1):
                _leg(part, side * (w / 2 - 0.07), end * (length / 2 - 0.07), 0, 0.3)
        part.box(0, 0, 0.27, w, length, 0.1, p.CEDAR, bevel=0.0, bottom=True)
        part.box(0, length / 2 - 0.03, 0.36, w, 0.06, 0.3, p.CEDAR, bevel=0.0, bottom=True)
        part.box(0, 0, 0.36, w - 0.08, length - 0.14, 0.12, p.LINEN, bevel=0.024)
        part.rod((-w * 0.36, length / 2 - 0.24, 0.55), (w * 0.36, length / 2 - 0.24, 0.55), 0.11, p.RED, sides=7, end_color=p.YELLOW)
        part.box(0, -0.16, 0.39, w - 0.02, length * 0.62, 0.125, blanket, bevel=0.03)
        part.box(0, 0.28, 0.395, w - 0.01, 0.16, 0.13, p.CREAM, bevel=0.0)


def couch(part, x, y, z, turn=0.0, length=1.8, cloth=p.RED):
    """A bench on turned legs with a rug and round pillows. A guest looks to -y."""
    with part.placed(x, y, z, turn=turn):
        for side in (-1, 1):
            for end in (-1, 1):
                _leg(part, side * (length / 2 - 0.08), end * 0.26, 0, 0.3)
        part.box(0, 0, 0.27, length, 0.7, 0.09, p.CEDAR, bevel=0.0, bottom=True)
        part.box(0, 0, 0.35, length - 0.06, 0.66, 0.11, cloth, bevel=0.024)
        part.box(0, -0.33, 0.24, length * 0.86, 0.04, 0.2, p.YELLOW, bevel=0.0, bottom=True)
        for side in (-1, 1):
            part.rod((side * (length / 2 - 0.18), -0.24, 0.55), (side * (length / 2 - 0.18), 0.26, 0.55), 0.1, p.BLUE, sides=8, end_color=p.YELLOW)


def table(part, x, y, z, w=1.1, d=0.65, h=0.7, turn=0.0, color=p.PALE_WOOD):
    with part.placed(x, y, z, turn=turn):
        part.box(0, 0, h - 0.07, w, d, 0.07, color, bevel=0.024, bottom=True)
        for sx in (-1, 1):
            for sy in (-1, 1):
                part.box(sx * (w / 2 - 0.09), sy * (d / 2 - 0.09), 0, 0.08, 0.08, h - 0.06, p.CEDAR, bevel=0.0)


def stool(part, x, y, z, turn=0.0, seat=p.RED):
    with part.placed(x, y, z, turn=turn):
        for sx in (-1, 1):
            for sy in (-1, 1):
                part.box(sx * 0.16, sy * 0.14, 0, 0.055, 0.055, 0.36, p.CEDAR, bevel=0.0)
        part.box(0, 0, 0.35, 0.44, 0.4, 0.07, seat, bevel=0.024, bottom=True)


def chest(part, x, y, z, w=0.85, turn=0.0, color=p.CEDAR):
    """A chest with a band of bronze and a seal of clay on its rope."""
    with part.placed(x, y, z, turn=turn):
        part.box(0, 0, 0, w, 0.48, 0.42, color, bevel=0.0)
        part.box(0, 0, 0.42, w + 0.05, 0.53, 0.09, color, bevel=0.03)
        for k in (-1, 1):
            part.box(k * w * 0.3, 0, 0.02, 0.07, 0.505, 0.4, p.BRONZE, bevel=0.0, bottom=True)
        part.box(0, -0.25, 0.3, 0.1, 0.05, 0.1, p.RED, bevel=0.0, bottom=True)
