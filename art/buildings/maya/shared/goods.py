"""Pots, tools of stone, cloth and furniture of the Maya. They have no metal and no wheel."""

import math

from . import palette as p


def jar(part, x, y, z, size=0.7, color=None, band=p.CREAM, fill=None, sides=9):
    """A round water jar with a short neck and a painted band."""
    s, shade = size, part.pick(color or p.CLAY)
    profile = [(0.16 * s, 0), (0.38 * s, 0.2 * s), (0.45 * s, 0.42 * s), (0.42 * s, 0.56 * s), (0.2 * s, 0.76 * s), (0.18 * s, 0.86 * s), (0.27 * s, 0.98 * s)]
    part.lathe(x, y, z, profile, lambda r, _s: band if r == 2 and band else shade, sides=sides, top=False)
    part.lathe(x, y, z + 0.9 * s, [(0.205 * s, 0), (0.05 * s, 0.01)], lambda *_: fill or p.BLACK, sides=sides)


def pot(part, x, y, z, size=0.45, color=None, fill=None, heap=0.12, sides=9):
    """A wide cooking pot."""
    s, shade = size, part.pick(color or p.CLAY)
    part.lathe(x, y, z, [(0.2 * s, 0), (0.46 * s, 0.24 * s), (0.5 * s, 0.46 * s), (0.4 * s, 0.68 * s), (0.47 * s, 0.8 * s)], lambda *_: shade, sides=sides, top=False)
    part.lathe(x, y, z + 0.7 * s, [(0.405 * s, 0), (0.1 * s, heap * s if fill else 0.01)], lambda *_: fill or p.BLACK, sides=sides)


def bowl(part, x, y, z, size=0.3, color=None, fill=None, sides=8):
    s, shade = size, part.pick(color or p.ORANGE_CLAY)
    part.lathe(x, y, z, [(0.22 * s, 0), (0.44 * s, 0.2 * s), (0.5 * s, 0.4 * s)], lambda r, _s: shade if r else p.RED[0], sides=sides, top=False)
    part.lathe(x, y, z + 0.27 * s, [(0.455 * s, 0), (0.1 * s, 0.12 * s if fill else 0.01)], lambda *_: fill or p.RED[2], sides=sides)


def vase(part, x, y, z, size=0.3, color=None, lid=True):
    """The round box on three flat feet, with a lid. This form is the fashion of the years after 378."""
    s, shade = size, part.pick(color or p.ORANGE_CLAY)
    for k in range(3):
        a = k * math.tau / 3 + 0.5
        with part.placed(x + math.cos(a) * 0.3 * s, y + math.sin(a) * 0.3 * s, z, turn=math.degrees(a)):
            part.box(0, 0, 0, 0.09 * s, 0.24 * s, 0.24 * s, shade, bevel=0.0)
    part.lathe(x, y, z + 0.2 * s, [(0.4 * s, 0), (0.38 * s, 0.22 * s), (0.39 * s, 0.4 * s), (0.42 * s, 0.6 * s)], lambda r, _s: p.CREAM if r == 1 else shade, sides=9, bottom=True, top=not lid)
    if lid:
        part.lathe(x, y, z + 0.8 * s, [(0.45 * s, 0), (0.36 * s, 0.13 * s), (0.07 * s, 0.18 * s), (0.1 * s, 0.32 * s)], lambda *_: shade, sides=9, smooth=False)


def basket(part, x, y, z, size=0.5, fill=None, count=6, small=0.24):
    """A woven basket with a red line. fill is a color, or a list of colors for round things."""
    s = size
    tones = [p.BASKET[0], p.RED[0], p.BASKET[1]]
    part.lathe(x, y, z, [(0.38 * s, 0), (0.45 * s, 0.26 * s), (0.47 * s, 0.34 * s), (0.5 * s, 0.52 * s)], lambda r, _s: tones[r % 3], sides=9, smooth=False, top=False)
    base = fill[0] if isinstance(fill, list) else fill or p.BLACK
    part.lathe(x, y, z + 0.42 * s, [(0.475 * s, 0), (0.12 * s, 0.13 * s if fill else 0.01)], lambda *_: tuple(v * 0.92 for v in base), sides=9)
    for i in range(count if isinstance(fill, list) else 0):
        a, d = i * 2.4, 0.3 * s * math.sqrt(i / count)
        part.lump(x + math.cos(a) * d, y + math.sin(a) * d, z + 0.43 * s, (small * s, small * s, small * s), part.pick(fill), sides=5, rough=0.08, smooth=True, small=True)


def pack(part, x, y, z, size=0.55, fill=None, turn=0.0):
    """The tall basket that people carry on the back, with the strap for the forehead."""
    with part.placed(x, y, z, turn=turn):
        s = size
        part.lathe(0, 0, 0, [(0.26 * s, 0), (0.36 * s, 0.5 * s), (0.42 * s, 1.0 * s)], p.BASKET, sides=8, smooth=False, top=False)
        part.lathe(0, 0, 0.92 * s, [(0.4 * s, 0), (0.1 * s, 0.14 * s)], lambda *_: fill or p.BASKET[1], sides=8)
        for side in (-1, 1):
            part.beam((side * 0.18 * s, -0.24 * s, 0.3 * s), (side * 0.16 * s, -0.45 * s, 0.86 * s), 0.05, 0.02, p.RED[0], ends=False)
        part.beam((-0.18 * s, -0.47 * s, 0.86 * s), (0.18 * s, -0.47 * s, 0.86 * s), 0.02, 0.08, p.RED[0])


# --- maize, and other food -------------------------------------------------------------------------------


def ear(part, x, y, z, turn=0.0, length=0.2, color=None, tilt=0.0):
    """One ear of maize that lies, with a bit of its dry leaf."""
    with part.placed(x, y, z, turn=turn, tilt=tilt):
        part.rod((0, -length / 2, 0.035), (0, length / 2, 0.035), 0.036, color or p.MAIZE, sides=5, radius_b=0.017)
        part.rod((0, -length * 0.85, 0.03), (0, -length * 0.42, 0.034), 0.012, p.HUSK, sides=4, radius_b=0.036)


def ears(part, x, y, z, wide=1.0, deep=0.5, rows=3, turn=0.0):
    """Ears of maize in a stack, with the tips to the front."""
    with part.placed(x, y, z, turn=turn):
        for row in range(rows):
            count = max(1, round(wide / 0.085) - row)
            for i in range(count):
                px = (i - (count - 1) / 2) * 0.083
                tone = part.pick(p.MAIZE, 0.05)
                part.rod((px, deep / 2, 0.04 + row * 0.068), (px, -deep / 2 + part.rng.uniform(-0.03, 0.03), 0.04 + row * 0.068), 0.041, tone, sides=5, radius_b=0.024)


def braid(part, x, y, z, long=0.8):
    """Ears of maize that hang from a beam on their own dry leaves. z is the height of the beam."""
    part.beam((x, y, z - long), (x, y, z), 0.035, 0.035, p.HUSK, ends=False)
    for i in range(round(long / 0.09)):
        a = i * 2.2
        dx, dy = math.cos(a), math.sin(a)
        top = z - 0.1 - i * 0.085
        part.rod((x + dx * 0.02, y + dy * 0.02, top), (x + dx * 0.075, y + dy * 0.075, top - 0.16), 0.032, p.MAIZE, sides=5, radius_b=0.014)


def squash(part, x, y, z, size=0.3, color=None):
    shade = part.pick(color or p.SQUASH)
    part.lathe(x, y, z, [(0.2 * size, 0), (0.48 * size, 0.16 * size), (0.5 * size, 0.42 * size), (0.26 * size, 0.66 * size), (0.06 * size, 0.62 * size), (0.05 * size, 0.82 * size)], lambda r, s: p.LEAF[1] if r == 4 else tuple(v * (0.88 if s % 2 else 1.0) for v in shade), sides=8, smooth=False)


def tamales(part, x, y, z, size=0.42, count=7):
    """Steamed maize dough in green leaves, on a flat basket."""
    part.lathe(x, y, z, [(0.44 * size, 0), (0.5 * size, 0.1 * size)], p.BASKET, sides=9, smooth=False)
    for i in range(count):
        a, d = i * 2.4, 0.3 * size * math.sqrt(i / count)
        tone = p.HUSK[0] if i % 3 else p.LEAF[2]
        with part.placed(x + math.cos(a) * d, y + math.sin(a) * d, z + 0.09 * size + (0.05 if i < 2 else 0), turn=i * 50):
            part.box(0, 0, 0, 0.09, 0.16, 0.065, tone, bevel=0.024)


def metate(part, x, y, z, turn=0.0, dough=True, high=0.24):
    """The grinding stone on three feet. The worker kneels at the end +y and rolls a stone over the soft maize."""
    with part.placed(x, y, z, turn=turn):
        for u, v, tall in ((-0.13, 0.22, high), (0.13, 0.22, high), (0, -0.24, high * 0.62)):
            part.rod((u, v, 0), (u, v, tall), 0.05, p.DARK_STONE[1], sides=5)
        with part.placed(0, 0, high * 0.86, tilt=11):
            part.box(0, 0, -0.03, 0.42, 0.68, 0.1, p.DARK_STONE[0], bevel=0.028, bottom=True)
            part.rod((-0.25, 0.06, 0.105), (0.25, 0.06, 0.105), 0.048, p.LIMESTONE[3], sides=7)
            if dough:
                part.lathe(0, -0.15, 0.065, [(0.12, 0), (0.04, 0.05)], p.DOUGH, sides=7)


# --- fire ------------------------------------------------------------------------------------------------


def flames(part, x, y, z, size):
    with part.burning(x, y, z + size * 0.6) as fire:
        for i, (h, w, tone) in enumerate(((1.6, 0.6, p.EMBER), (1.1, 0.45, p.FLAME), (1.2, 0.42, p.EMBER))):
            a = i * 2.1
            fire.lathe(x + math.cos(a) * size * 0.3, y + math.sin(a) * size * 0.3, z, [(w * size * 0.7, 0), (w * size, h * size * 0.3), (0.01, h * size)], tone, sides=5, smooth=False)


def hearth(part, x, y, z, fill=None, size=0.52, pan=True):
    """Three stones hold a round pot over the fire. All Maya homes have this hearth."""
    for i in range(3):
        a = i * math.tau / 3 + 0.5
        part.lump(x + math.cos(a) * 0.29, y + math.sin(a) * 0.29, z - 0.02, (0.31, 0.31, 0.32), p.DARK_STONE, sides=7, small=True, rough=0.1)
    part.lathe(x, y, z, [(0.34, 0.006), (0.1, 0.04)], p.ASH[0], sides=9)
    for i in range(3):
        a = i * math.tau / 3 + 1.55
        part.rod((x + math.cos(a) * 0.62, y + math.sin(a) * 0.62, z + 0.05), (x + math.cos(a) * 0.1, y + math.sin(a) * 0.1, z + 0.06), 0.042, p.BARK, sides=5, end_color=p.EMBER)
    flames(part, x, y, z + 0.05, 0.12)
    if pan:
        # A smaller pot sinks deeper between the stones.
        pot(part, x, y, z + 0.145 + 0.3 * (size - 0.52), size, color=p.CHARCOAL[1], fill=fill)


def burner(part, x, y, z, size=0.6, lit=True):
    """A stand of clay with a small face, for the smoke of tree resin."""
    s = size
    part.lathe(x, y, z, [(0.3 * s, 0), (0.2 * s, 0.1 * s), (0.18 * s, 0.62 * s), (0.36 * s, 0.82 * s), (0.4 * s, 1.0 * s)], lambda r, _s: p.RED[0] if r == 3 else p.CLAY[2], sides=9, smooth=False, top=False)
    part.lathe(x, y, z + 0.9 * s, [(0.375 * s, 0), (0.1 * s, 0.06 * s)], p.CHARCOAL, sides=9)
    for side in (-1, 1):
        part.box(x + side * 0.075 * s, y - 0.185 * s, z + 0.4 * s, 0.06 * s, 0.05 * s, 0.06 * s, p.CREAM, bevel=0.0, bottom=True)
        part.box(x + side * 0.22 * s, y - 0.06 * s, z + 0.34 * s, 0.09 * s, 0.09 * s, 0.14 * s, p.JADE, bevel=0.0, bottom=True)
    part.box(x, y - 0.2 * s, z + 0.3 * s, 0.07 * s, 0.09 * s, 0.14 * s, p.CLAY[1], bevel=0.0, bottom=True)
    if lit:
        for k in range(3):
            part.lump(x + math.cos(k * 2.1) * 0.12 * s, y + math.sin(k * 2.1) * 0.12 * s, z + 0.93 * s, (0.16 * s, 0.16 * s, 0.13 * s), p.EMBER if k == 0 else p.CREAM, sides=5, small=True)
