"""What fills an Indian house: round clay pots, stoves of mud, low beds with a net of rope, mats and baskets.

People sit on mats and on low stools. Nobody has a chair or a high table.
"""

import math

from kit import furniture

from . import palette as p
from .frame import stand
from .shapes import disc

TAU = math.tau


# --- pots ------------------------------------------------------------------------------------------------


def pot(part, x, y, z, size=0.45, color=None, fill=None, lid=False, ring=False, sides=8):
    """The round water pot (ghata) with a narrow neck and a wide lip. ring puts it on a ring of straw."""
    s, shade = size, part.pick(color or p.CLAY)
    if ring:
        stand(part, x, y, z, 0.32 * s)
        z += 0.04
    band = tuple(v * 0.84 for v in shade)
    part.lathe(x, y, z, [(0.2 * s, 0), (0.44 * s, 0.22 * s), (0.5 * s, 0.46 * s), (0.36 * s, 0.7 * s), (0.2 * s, 0.8 * s), (0.31 * s, 0.94 * s)], lambda r, _: band if r == 2 else shade, sides=sides, top=False)
    if lid:
        part.lathe(x, y, z + 0.9 * s, [(0.33 * s, 0), (0.3 * s, 0.06 * s), (0.06 * s, 0.1 * s), (0.07 * s, 0.2 * s)], lambda *_: shade, sides=sides, smooth=False)
    else:
        disc(part, x, y, z + 0.88 * s, 0.26 * s, fill or p.SOOT, sides)


def vat(part, x, y, z, r=0.4, h=0.6, color=None, fill=None, level=0.86):
    """A wide open pot."""
    shade = part.pick(color or p.CLAY)
    part.lathe(x, y, z, [(r * 0.62, 0), (r * 0.98, h * 0.5), (r, h * 0.92), (r * 1.1, h), (r * 0.9, h), (r * 0.86, h * 0.7)], lambda *_: shade, sides=10, top=False)
    disc(part, x, y, z + h * level, r * 0.9, fill or p.SOOT, 10)


def store_jar(part, x, y, z, size=1.0, lid=True, color=None, fill=None):
    """A jar as high as a child, with a cord pattern around its shoulder."""
    s, shade = size, part.pick(color or p.CLAY, 0.04)
    dark = tuple(v * 0.8 for v in shade)
    part.lathe(x, y, z, [(0.22 * s, 0), (0.42 * s, 0.3 * s), (0.45 * s, 0.58 * s), (0.41 * s, 0.72 * s), (0.24 * s, 0.9 * s), (0.31 * s, s)], lambda r, _: dark if r == 2 else shade, sides=10, top=False)
    if lid:
        part.lathe(x, y, z + 0.985 * s, [(0.34 * s, 0), (0.3 * s, 0.05 * s), (0.07 * s, 0.08 * s), (0.08 * s, 0.15 * s)], p.TIMBER, sides=8, smooth=False)
    else:
        disc(part, x, y, z + 0.95 * s, 0.27 * s, fill or p.SOOT, 10)


def bowl(part, x, y, z, size=0.2, color=None, fill=None, foot=0.0):
    """A bowl. With foot it stands on a high foot, as the Greeks saw it at an Indian meal."""
    s, shade = size, part.pick(color or p.BLACK)
    if foot:
        part.lathe(x, y, z, [(0.36 * s, 0), (0.12 * s, 0.12 * s), (0.1 * s, foot)], lambda *_: shade, sides=7)
        z += foot
    part.lathe(x, y, z, [(0.22 * s, 0), (0.5 * s, 0.34 * s)], lambda *_: shade, sides=8, smooth=False, top=False)
    disc(part, x, y, z + 0.23 * s, 0.4 * s, fill or p.RICE, 8)


def basket(part, x, y, z, size=0.5, fill=None, heaped=0.2, things=None, count=7):
    """A basket of split bamboo. things is the color of round things in it."""
    s = size
    part.lathe(x, y, z, [(0.34 * s, 0), (0.48 * s, 0.4 * s), (0.52 * s, 0.48 * s)], p.BASKET, sides=9, smooth=False, top=False)
    part.lathe(x, y, z + 0.38 * s, [(0.46 * s, 0), (0.1 * s, heaped * s)], fill or p.OLD_THATCH[2], sides=9, smooth=False)
    for k in range(count if things else 0):
        a, d = k * 2.4, 0.32 * s * math.sqrt(k / count)
        part.lump(x + math.cos(a) * d, y + math.sin(a) * d, z + 0.4 * s + heaped * s * (0.75 - d / s * 1.6), (0.24 * s, 0.24 * s, 0.2 * s), things, sides=6, rough=0.05, smooth=True, small=True)


def tray(part, x, y, z, r=0.36, fill=None, tilt=0.0):
    """A flat round tray. People throw the rice up in it, and the wind takes the husks."""
    with part.placed(x, y, z, tilt=tilt):
        part.lathe(0, 0, 0, [(r * 0.92, 0), (r, 0.07), (r * 0.93, 0.07), (r * 0.88, 0.03)], p.BASKET, sides=10, smooth=False, top=False, bottom=True)
        disc(part, 0, 0, 0.032, r * 0.9, fill or p.BASKET[1], 10)


def sack(part, x, y, z, size=0.62, fill=None, color=None):
    """A sack. A cord closes it, or it stands open and shows its grain."""
    s, shade = size, part.pick(color or p.SACK)
    neck = [(0.36 * s, 0.76 * s), (0.41 * s, 0.8 * s), (0.36 * s, 0.86 * s)] if fill else [(0.3 * s, 0.74 * s), (0.1 * s, 0.84 * s), (0.1 * s, 0.88 * s), (0.2 * s, 1.0 * s)]
    part.lathe(x, y, z, [(0.36 * s, 0), (0.45 * s, 0.16 * s), (0.43 * s, 0.52 * s), *neck], lambda *_: shade, sides=8, wobble=0.08, spin=part.rng.uniform(0, 1), top=not fill)
    if fill:
        part.lathe(x, y, z + 0.76 * s, [(0.37 * s, 0), (0.08 * s, 0.14 * s)], lambda *_: fill, sides=8)


# --- the room --------------------------------------------------------------------------------------------


def mat(part, x, y, z, w=1.1, d=0.8, turn=0.0, color=None, edge=p.RED[0]):
    """A mat of reeds with a colored edge."""
    with part.placed(x, y, z, turn=turn), part.solid():
        for k, (shade, lift) in enumerate(((edge, 0.012), (color or p.BASKET[0], 0.02))):
            a, b = w / 2 - k * 0.07, d / 2 - k * 0.07
            part.face([(-a, -b, lift), (a, -b, lift), (a, b, lift), (-a, b, lift)], part.pick(shade, 0.03))


def cot(part, x, y, z, turn=0.0, cover=p.BLUE, w=1.0, length=1.95, rich=False):
    """A bed: a frame on four turned feet with a net of rope, a mat, a cover and a round pillow. Its head is at +y."""
    with part.placed(x, y, z, turn=turn):
        wood = p.RED if rich else p.TIMBER
        for sx in (-1, 1):
            for sy in (-1, 1):
                part.lathe(sx * (w / 2 - 0.05), sy * (length / 2 - 0.06), 0, [(0.075, 0), (0.045, 0.16), (0.07, 0.28), (0.06, 0.45)], wood, sides=5)
            part.box(sx * (w / 2 - 0.05), 0, 0.29, 0.08, length - 0.12, 0.09, wood, bevel=0.0, bottom=True)
        for sy in (-1, 1):
            part.box(0, sy * (length / 2 - 0.06), 0.285, w - 0.1, 0.08, 0.09, wood, bevel=0.0, bottom=True)
        part.box(0, 0, 0.33, w - 0.16, length - 0.18, 0.045, p.BASKET[0], bevel=0.0, bottom=True)
        part.box(0, -length * 0.12, 0.37, w - 0.14, length * 0.6, 0.09, cover, bevel=0.04)
        part.box(0, length * 0.14, 0.375, w - 0.13, 0.18, 0.095, p.GOLD if rich else p.COTTON, bevel=0.0)
        part.rod((-w * 0.32, length / 2 - 0.27, 0.45), (w * 0.32, length / 2 - 0.27, 0.45), 0.085, p.COTTON, sides=7, end_color=p.RED[0])


def stool(part, x, y, z, size=0.42, h=0.24, turn=0.0, color=None):
    """A low stool with a woven seat."""
    with part.placed(x, y, z, turn=turn):
        for sx in (-1, 1):
            for sy in (-1, 1):
                part.box(sx * (size / 2 - 0.04), sy * (size / 2 - 0.04), 0, 0.07, 0.07, h, p.DARK_TIMBER, bevel=0.0)
        part.box(0, 0, h - 0.05, size - 0.03, size - 0.03, 0.07, color or p.BASKET, bevel=0.02, bottom=True)


def bench(part, x, y, z, w=1.4, d=0.7, h=0.4, turn=0.0, color=None):
    """A low table for goods and food."""
    with part.placed(x, y, z, turn=turn):
        part.box(0, 0, h - 0.06, w, d, 0.06, color or p.TIMBER, bevel=0.02, bottom=True)
        for sx in (-1, 1):
            for sy in (-1, 1):
                part.box(sx * (w / 2 - 0.1), sy * (d / 2 - 0.09), 0, 0.09, 0.09, h - 0.06, p.DARK_TIMBER, bevel=0.0)


def chest(part, x, y, z, w=0.9, turn=0.0, color=None):
    with part.placed(x, y, z, turn=turn):
        part.box(0, 0, 0, w, 0.52, 0.42, color or p.TIMBER, bevel=0.0)
        part.box(0, 0, 0.42, w + 0.05, 0.57, 0.12, color or p.TIMBER, bevel=0.04)
        for sx in (-0.3, 0.3):
            part.box(sx * w, 0, 0, 0.07, 0.585, 0.555, p.COPPER, bevel=0.0)


def shelf(part, x, y, z, w=1.4, h=1.3, d=0.36, rows=3, put=None, step=0.36, turn=0.0):
    """An open rack against a wall (its back is +y). put(part, x, y, z, n) sets one thing on it."""
    with part.placed(x, y, z, turn=turn):
        for sx in (-1, 1):
            for sy in (-1, 1):
                part.box(sx * (w / 2 - 0.04), sy * (d / 2 - 0.04), 0, 0.07, 0.07, h, p.DARK_TIMBER, bevel=0.0)
        n = 0
        for row in range(rows):
            level = 0.14 + (h - 0.3) * row / max(1, rows - 1)
            part.box(0, 0, level, w - 0.04, d - 0.02, 0.04, p.TIMBER, bevel=0.0, bottom=True)
            count = max(1, int((w - 0.16) / step))
            for k in range(count if put else 0):
                put(part, (k - (count - 1) / 2) * step, 0, level + 0.04, n)
                n += 1


def lamp(part, x, y, z, h=0.7):
    """A small oil lamp on a foot of copper."""
    part.lathe(x, y, z, [(0.15, 0), (0.05, 0.06), (0.028, 0.12), (0.028, h - 0.08), (0.06, h - 0.05), (0.13, h), (0.12, h + 0.02)], p.COPPER, sides=7)
    part.lathe(x, y, z + h + 0.02, [(0.045, 0), (0.05, 0.05), (0.008, 0.17)], p.EMBER, sides=5)


# --- fire and food ---------------------------------------------------------------------------------------


def flames(part, x, y, z, size=0.4):
    for k, (h, w, shade) in enumerate(((0.8, 0.28, p.EMBER), (0.55, 0.22, p.FLAME), (0.6, 0.2, p.EMBER))):
        a = k * 2.1
        part.lathe(x + math.cos(a) * size * 0.16, y + math.sin(a) * size * 0.16, z, [(w * size * 0.7, 0), (w * size, h * size * 0.3), (0.01, h * size)], shade, sides=5, smooth=False)


def stove(part, flame, x, y, z, turn=0.0, r=0.34, h=0.34, fill=p.RICE, holds=True):
    """A stove of mud (chulli): a wall like a horseshoe that carries one pot. The fire goes in at its mouth (-y)."""
    with part.placed(x, y, z, turn=turn):
        shade = part.pick(p.MUD_FOOT, 0.02)
        count, gap = 9, 0.62
        at = [math.radians(-90) + gap + (TAU - 2 * gap) * k / count for k in range(count + 1)]
        ring = lambda a, d, up: (math.cos(a) * d, math.sin(a) * d, up)
        with part.solid():
            for a, b in zip(at, at[1:]):
                part.face([ring(a, r + 0.12, 0), ring(b, r + 0.12, 0), ring(b, r + 0.07, h), ring(a, r + 0.07, h)], shade)
                part.face([ring(b, r - 0.06, 0), ring(a, r - 0.06, 0), ring(a, r - 0.06, h), ring(b, r - 0.06, h)], p.SOOT)
                part.face([ring(a, r - 0.06, h), ring(a, r + 0.07, h), ring(b, r + 0.07, h), ring(b, r - 0.06, h)], tuple(v * 1.06 for v in shade))
            for a, flip in ((at[0], 1), (at[-1], -1)):
                part.face([ring(a, r - 0.06, 0), ring(a, r + 0.12, 0), ring(a, r + 0.07, h), ring(a, r - 0.06, h)][::flip], shade)
        disc(part, 0, 0, 0.012, r - 0.05, p.SOOT, 9)
        for k in (-1, 1):
            part.rod((k * 0.09, -r - 0.42, 0.035), (k * 0.03, 0.05, 0.075), 0.035, p.BARK, sides=5, end_color=p.EMBER)
        fire = part if flame is None else flame
        before, fire.frame = fire.frame, part.frame
        flames(fire, 0, -0.08, 0.05, 0.34)
        fire.frame = before
        if holds:
            # The belly of the pot is wider than the hole, so the rim of the stove carries it.
            cooking(part, 0, 0, h - 0.1, r * 0.98, fill)


def cooking(part, x, y, z, r=0.33, fill=p.RICE):
    """A round pot, black from the smoke. It rests with its belly in the ring of a stove."""
    part.lathe(x, y, z, [(r * 0.5, 0), (r * 0.9, 0.09), (r * 1.06, 0.2), (r * 0.86, 0.32), (r * 0.72, 0.36), (r * 0.86, 0.43)], p.BLACK, sides=10, bottom=True, top=False)
    disc(part, x, y, z + 0.4, r * 0.78, fill, 10)


def mortar(part, x, y, z, r=0.27, h=0.5, pestle=True, fill=p.RICE):
    """A block of wood with a hollow. A woman lifts the long pestle and lets it fall on the rice."""
    part.lathe(x, y, z, [(r * 0.85, 0), (r * 0.62, h * 0.35), (r, h * 0.85), (r, h), (r * 0.72, h), (r * 0.6, h * 0.8)], p.TIMBER, sides=9, smooth=False, top=False)
    disc(part, x, y, z + h * 0.84, r * 0.66, fill, 9)
    if pestle:
        part.rod((x - 0.02, y, z + h * 0.8), (x + 0.24, y + 0.05, z + h * 0.8 + 1.15), 0.04, p.PALE_TIMBER, sides=6, end_color=p.IRON)


def ladle(part, x, y, z, turn=0.0, length=0.9):
    """A long spoon that rests in a pan. z is the height of the juice, and its handle goes up to +y."""
    with part.placed(x, y, z, turn=turn):
        part.rod((0, 0, -0.03), (0, length * 0.86, length * 0.5), 0.022, p.PALE_TIMBER, sides=5)
        part.lathe(0, 0, -0.06, [(0.05, 0), (0.11, 0.09)], p.COPPER, sides=7, smooth=False)


def firewood(part, x, y, z, length=0.8, across=5, rows=3, turn=0.0):
    """Split wood between two stakes on each side."""
    with part.placed(x, y, z, turn=turn):
        for row in range(rows):
            for k in range(across - row % 2):
                u = (k - (across - row % 2 - 1) / 2) * 0.17
                part.rod((u, -length / 2, 0.08 + row * 0.145), (u, length / 2, 0.08 + row * 0.145), 0.082, p.BARK, sides=5, end_color=p.PALE_TIMBER)
        for side in (-1, 1):
            for v in (-0.25, 0.25):
                part.box(side * (across * 0.085 + 0.05), v * length, 0, 0.06, 0.06, rows * 0.15 + 0.12, p.TIMBER, bevel=0.0)


def hung(part, a, b, z, colors, drop=0.8, wide=0.6, stripe=None):
    """Cloth over a pole from a to b. z is the top of the pole."""
    length = math.dist(a, b)
    with part.along(a, b, z):
        for k, shade in enumerate(colors):
            u, tall = length * (k + 0.5) / len(colors), drop * part.rng.uniform(0.86, 1.05)
            for side in (-1, 1):
                part.box(u, side * 0.055, -tall, wide, 0.03, tall + 0.03, shade, bevel=0.0, bottom=True)
                if stripe:
                    part.box(u, side * 0.055, -tall + 0.07, wide + 0.006, 0.042, 0.07, stripe, bevel=0.0, bottom=True)
            part.box(u, 0, -0.004, wide, 0.14, 0.034, shade, bevel=0.0)


def garland(part, a, b, sag=0.25, count=9, size=0.11, colors=None):
    """Flowers on a string between two points. It hangs in a curve."""
    colors, line = colors or p.GARLAND, []
    for k in range(count + 1):
        t = k / count
        q = tuple(m + (n - m) * t for m, n in zip(a, b))
        q = (q[0], q[1], q[2] - sag * 4 * t * (1 - t))
        part.lump(q[0], q[1], q[2] - size * 0.45, (size, size, size * 0.95), colors[k % len(colors)], sides=5, rough=0.06, small=True)
        line.append(q)
    part.bar(line, 0.013, p.STEM, sides=3, ends=False)


def rug(part, x, y, z, w, d, turn=0.0):
    with part.placed(x, y, z, turn=turn):
        furniture.rug(part, 0, 0, 0, w, d, p.RED[0], p.GOLD, p.BLUE)
