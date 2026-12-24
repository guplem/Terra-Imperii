"""What fills a Chinese house: mats and low tables, gray pots, the stove with its steamers, mills and baskets.

Nobody has a chair. People sit on mats and on low platforms.
"""

import math

from . import palette as p
from .shapes import prism

TAU = math.tau


def disc(part, x, y, z, r, color, sides=8):
    part.face([(x + math.cos(k * TAU / sides) * r, y + math.sin(k * TAU / sides) * r, z) for k in range(sides)], part.pick(color, 0.03))


# --- pots ------------------------------------------------------------------------------------------------


def jar(part, x, y, z, size=0.5, color=None, fill=None, lid=False, sides=8):
    """A round jar with a short neck (guan)."""
    s, shade = size, part.pick(color or p.POT)
    band = tuple(v * 0.86 for v in shade)
    part.lathe(x, y, z, [(0.24 * s, 0), (0.44 * s, 0.32 * s), (0.45 * s, 0.56 * s), (0.27 * s, 0.84 * s), (0.31 * s, 0.96 * s)], lambda r, _: band if r == 1 else shade, sides=sides, top=False)
    if lid:
        part.lathe(x, y, z + 0.94 * s, [(0.33 * s, 0), (0.12 * s, 0.1 * s), (0.05 * s, 0.17 * s)], p.WOOD, sides=sides, smooth=False)
    else:
        disc(part, x, y, z + 0.88 * s, 0.29 * s, fill or p.SOOT, sides)


def vat(part, x, y, z, r=0.4, h=0.6, color=None, fill=None, level=0.85):
    """A wide open pot (gang)."""
    shade = part.pick(color or p.POT)
    part.lathe(x, y, z, [(r * 0.7, 0), (r * 0.98, h * 0.55), (r, h * 0.94), (r * 1.08, h), (r * 0.9, h), (r * 0.86, h * 0.7)], lambda *_: shade, sides=10, top=False)
    disc(part, x, y, z + h * level, r * 0.92, fill or p.SOOT, 10)


def bowl(part, x, y, z, size=0.2, color=None, fill=None):
    s, shade = size, part.pick(color or p.LACQUER)
    part.lathe(x, y, z, [(0.22 * s, 0), (0.5 * s, 0.36 * s)], lambda *_: shade, sides=7, smooth=False, top=False)
    disc(part, x, y, z + 0.24 * s, 0.4 * s, fill or p.INK, 7)


def vase(part, x, y, z, size=0.5, color=None):
    """A bronze or glazed bottle for wine (hu)."""
    s, shade = size, part.pick(color or p.BRONZE)
    part.lathe(x, y, z, [(0.24 * s, 0), (0.2 * s, 0.1 * s), (0.36 * s, 0.4 * s), (0.3 * s, 0.6 * s), (0.13 * s, 0.78 * s), (0.17 * s, s)], lambda *_: shade, sides=8)


def basket(part, x, y, z, size=0.5, fill=None, heaped=True, sides=9):
    s = size
    part.lathe(x, y, z, [(0.34 * s, 0), (0.48 * s, 0.42 * s), (0.51 * s, 0.5 * s)], p.BASKET, sides=sides, smooth=False, top=False)
    part.lathe(x, y, z + 0.42 * s, [(0.47 * s, 0), (0.1 * s, (0.2 if heaped else 0.02) * s)], fill or p.OLD_THATCH[2], sides=sides, smooth=False)


def tray(part, x, y, z, r=0.42, fill=None, sides=10, things=None, count=8, worms=0):
    """A round flat tray of split bamboo. things is the color of the small round things on it."""
    part.lathe(x, y, z, [(r * 0.94, 0), (r, 0.07), (r * 0.93, 0.07), (r * 0.9, 0.035)], p.BASKET, sides=sides, smooth=False, top=False, bottom=True)
    disc(part, x, y, z + 0.036, r * 0.92, fill or p.BASKET[1], sides)
    for k in range(count if things else 0):
        a, d = k * 2.4, r * 0.74 * math.sqrt((k + 0.4) / count)
        part.lathe(x + math.cos(a) * d, y + math.sin(a) * d, z + 0.036, [(0.055, 0), (0.06, 0.03), (0.02, 0.07)], things, sides=5)
    for k in range(worms):
        # Fat white worms lie on the leaves.
        a, d, w = k * 2.4 + 0.3, r * 0.76 * math.sqrt((k + 0.4) / worms), k * 1.7
        ax, ay = x + math.cos(a) * d, y + math.sin(a) * d
        part.beam((ax, ay, z + 0.055), (ax + math.cos(w) * 0.15, ay + math.sin(w) * 0.15, z + 0.055), 0.055, 0.05, p.SILK)


def sack(part, x, y, z, size=0.62, fill=None):
    """A sack of hemp. A rope closes it, or it stands open and shows its grain."""
    s, shade = size, part.pick(p.SACK)
    if fill:
        neck = [(0.35 * s, 0.76 * s), (0.4 * s, 0.8 * s), (0.36 * s, 0.86 * s)]
    else:
        neck = [(0.3 * s, 0.74 * s), (0.1 * s, 0.84 * s), (0.1 * s, 0.88 * s), (0.2 * s, 1.0 * s)]
    tones = lambda r, _: tuple(v * 0.6 for v in shade) if not fill and r == 4 else shade
    part.lathe(x, y, z, [(0.36 * s, 0), (0.45 * s, 0.16 * s), (0.43 * s, 0.52 * s), *neck], tones, sides=8, wobble=0.08, spin=part.rng.uniform(0, 1), top=not fill)
    if fill:
        part.lathe(x, y, z + 0.78 * s, [(0.36 * s, 0), (0.08 * s, 0.13 * s)], lambda *_: fill, sides=8)


def measure(part, x, y, z, size=0.4, fill=None):
    """The square box that measures grain (dou)."""
    s = size
    part.box(x, y, z, s, s, s * 0.62, p.PALE_WOOD, bevel=0.0, taper=1.15)
    w = s * 0.5
    part.face([(x - w, y - w, z + s * 0.63), (x + w, y - w, z + s * 0.63), (x + w, y + w, z + s * 0.63), (x - w, y + w, z + s * 0.63)], fill or p.MILLET[0])


# --- the room -------------------------------------------------------------------------------------------


def mat(part, x, y, z, w=1.1, d=0.9, turn=0.0, color=None, edge=p.INK):
    """A mat of reeds with a cloth edge."""
    with part.placed(x, y, z, turn=turn), part.solid():
        for k, (shade, lift) in enumerate(((edge, 0.012), (color or p.BASKET[0], 0.02))):
            a, b = w / 2 - k * 0.07, d / 2 - k * 0.07
            part.face([(-a, -b, lift), (a, -b, lift), (a, b, lift), (-a, b, lift)], part.pick(shade, 0.03))


def low_table(part, x, y, z, w=1.0, d=0.5, h=0.3, turn=0.0, color=None):
    """A lacquer table for people who sit on the floor. Its feet bend."""
    color = color or p.LACQUER
    with part.placed(x, y, z, turn=turn):
        part.box(0, 0, h - 0.05, w, d, 0.05, color, bevel=0.0, bottom=True)
        part.face([(-w / 2 + 0.06, -d / 2 + 0.06, h + 0.007), (w / 2 - 0.06, -d / 2 + 0.06, h + 0.007), (w / 2 - 0.06, d / 2 - 0.06, h + 0.007), (-w / 2 + 0.06, d / 2 - 0.06, h + 0.007)], p.INK)
        for side in (-1, 1):
            part.box(side * (w / 2 - 0.09), 0, 0, 0.07, d * 0.86, h - 0.05, p.INK, bevel=0.0)


def table(part, x, y, z, w=1.6, d=0.75, h=0.75, turn=0.0, color=None):
    """A high table for work."""
    with part.placed(x, y, z, turn=turn):
        part.box(0, 0, h - 0.08, w, d, 0.08, color or p.WOOD, bevel=0.025, bottom=True)
        for sx in (-1, 1):
            for sy in (-1, 1):
                part.box(sx * (w / 2 - 0.12), sy * (d / 2 - 0.1), 0, 0.09, 0.09, h - 0.08, p.DARK_WOOD, bevel=0.0)
            part.box(sx * (w / 2 - 0.12), 0, h * 0.35, 0.05, d - 0.25, 0.07, p.DARK_WOOD, bevel=0.0, bottom=True)


def bed(part, x, y, z, turn=0.0, cover=p.BLUE_GREEN, w=1.15, length=2.0, rich=False):
    """A low platform with a mat, a rolled quilt and a hard pillow. Its head is at +y."""
    with part.placed(x, y, z, turn=turn):
        wood = p.LACQUER if rich else p.WOOD
        part.box(0, 0, 0.2, w, length, 0.1, wood, bevel=0.0, bottom=True)
        for sx in (-1, 1):
            for sy in (-1, 0, 1):
                part.box(sx * (w / 2 - 0.07), sy * (length / 2 - 0.08), 0, 0.12, 0.14, 0.2, p.DARK_WOOD, bevel=0.0)
        part.box(0, 0, 0.3, w - 0.08, length - 0.08, 0.05, p.BASKET[0], bevel=0.0)
        part.box(0, -length * 0.13, 0.34, w - 0.12, length * 0.6, 0.12, cover, bevel=0.05)
        part.box(0, length * 0.13, 0.35, w - 0.11, 0.2, 0.125, p.SILK if rich else p.HEMP, bevel=0.0)
        part.box(0, length / 2 - 0.27, 0.35, w * 0.48, 0.19, 0.12, p.INK if rich else p.HEMP, bevel=0.03)
        if rich:
            # Low screens stand on the back and at the head.
            part.box(0, length / 2 - 0.02, 0.3, w, 0.06, 0.62, wood, bevel=0.0)
            part.box(-w / 2 + 0.02, 0, 0.3, 0.06, length, 0.62, wood, bevel=0.0)
            part.box(0, length / 2 - 0.045, 0.4, w - 0.16, 0.06, 0.42, p.SILK, bevel=0.0)


def screen(part, x, y, z, w=1.8, h=1.35, turn=0.0, color=p.SILK):
    """A standing screen with clouds."""
    with part.placed(x, y, z, turn=turn):
        for side in (-1, 1):
            part.box(side * w * 0.38, 0, 0, 0.12, 0.5, 0.14, p.INK, bevel=0.03)
        part.box(0, 0, 0.12, w, 0.07, h - 0.12, p.LACQUER, bevel=0.0, bottom=True)
        for face in (-1, 1):
            with part.placed(turn=0 if face < 0 else 180):
                part.face([(-w / 2 + 0.1, -0.045, 0.24), (w / 2 - 0.1, -0.045, 0.24), (w / 2 - 0.1, -0.045, h - 0.1), (-w / 2 + 0.1, -0.045, h - 0.1)], color)
                for k, (cx, cz, side) in enumerate(((-0.2, 0.36, 1), (0.16, 0.7, -1))):
                    cloud(part, cx * w, -0.055, cz * h, 0.17 * w, (p.BLUE_GREEN, p.LACQUER)[k], side)


def cloud(part, x, y, z, size, color, tail=1):
    """A painted cloud: three round heads on a flat foot, and a long thin tail. It looks to -y."""
    s = size
    with part.solid():
        for u, r in ((-0.52, 0.3), (0.0, 0.46), (0.5, 0.32)):
            part.face([(x + (u + math.cos(k * math.pi / 6) * r) * s, y, z + math.sin(k * math.pi / 6) * r * s) for k in range(7)], color)
        points = [(-0.8, 0.0), (-0.6, -0.12), (0.7, -0.12), (1.7, 0.1), (0.8, 0.0)]
        part.face([(x + u * s * tail, y, z + v * s) for u, v in points][::tail], color)


def chest(part, x, y, z, w=0.95, turn=0.0, color=None):
    with part.placed(x, y, z, turn=turn):
        for side in (-1, 1):
            part.box(side * w * 0.36, 0, 0, 0.12, 0.5, 0.1, p.INK, bevel=0.0)
        part.box(0, 0, 0.1, w, 0.56, 0.42, color or p.LACQUER, bevel=0.0, bottom=True)
        part.box(0, 0, 0.52, w + 0.06, 0.62, 0.1, p.INK, bevel=0.03, bottom=True)
        part.box(0, -0.285, 0.34, 0.12, 0.03, 0.14, p.BRONZE, bevel=0.0, bottom=True)


def lamp(part, x, y, z, h=0.75):
    """A bronze lamp on one foot, as a goose stands."""
    part.lathe(x, y, z, [(0.16, 0), (0.13, 0.05), (0.03, 0.1), (0.028, h - 0.06), (0.13, h - 0.02), (0.15, h + 0.04)], p.BRONZE, sides=7)
    part.lathe(x, y, z + h + 0.04, [(0.05, 0), (0.05, 0.05), (0.008, 0.17)], p.EMBER, sides=5)


def shelf(part, x, y, z, w=1.5, h=1.5, d=0.42, rows=3, put=None, step=0.4, turn=0.0, color=None):
    """An open rack. put(part, x, y, z, n) sets one thing on it."""
    with part.placed(x, y, z, turn=turn):
        for sx in (-1, 1):
            for sy in (-1, 1):
                part.box(sx * (w / 2 - 0.04), sy * (d / 2 - 0.04), 0, 0.07, 0.07, h, color or p.DARK_WOOD, bevel=0.0)
        n = 0
        for row in range(rows):
            level = 0.16 + (h - 0.24) * row / max(1, rows - 1) - (0.0 if row < rows - 1 else 0.1)
            part.box(0, 0, level, w - 0.04, d - 0.02, 0.04, p.WOOD, bevel=0.0, bottom=True)
            count = max(1, int((w - 0.2) / step))
            for k in range(count if put else 0):
                put(part, (k - (count - 1) / 2) * step, 0, level + 0.04, n)
                n += 1


def tool(part, x, y, z, kind="hoe", turn=0.0, tilt=14.0, length=1.4):
    """A tool that leans to the back (+y). Put a wall or a rail behind it."""
    with part.placed(x, y, z, turn=turn, tilt=-tilt):
        part.rod((0, 0, 0), (0, 0, length), 0.028, p.PALE_WOOD, sides=5)
        if kind == "hoe":
            part.beam((0, 0.03, length - 0.05), (0, -0.24, length - 0.13), 0.17, 0.035, p.IRON)
        elif kind == "spade":
            part.box(0, 0, length - 0.02, 0.2, 0.035, 0.28, p.IRON, bevel=0.0, bottom=True)
        elif kind == "fork":
            for k in (-1, 0, 1):
                part.beam((k * 0.02, 0, length - 0.02), (k * 0.1, -0.02, length + 0.3), 0.03, 0.03, p.WOOD)
        elif kind == "broom":
            part.lathe(0, 0, length - 0.05, [(0.04, 0), (0.12, 0.34)], p.OLD_THATCH, sides=6, smooth=False)
        elif kind == "paddle":
            part.box(0, 0, length - 0.05, 0.15, 0.04, 0.34, p.PALE_WOOD, bevel=0.0, bottom=True)


# --- fire and food ----------------------------------------------------------------------------------------


def flames(part, x, y, z, size=0.4):
    for k, (h, w, shade) in enumerate(((0.8, 0.28, p.EMBER), (0.55, 0.22, p.FLAME), (0.6, 0.2, p.EMBER))):
        a = k * 2.1
        part.lathe(x + math.cos(a) * size * 0.16, y + math.sin(a) * size * 0.16, z, [(w * size * 0.7, 0), (w * size, h * size * 0.3), (0.01, h * size)], shade, sides=5, smooth=False)


def stove(part, flame, x, y, z, length=1.9, deep=0.85, h=0.62, turn=0.0, pots=2, chimney=1.5):
    """The clay stove (zao): a long block with a mouth at its front, holes for pots on it, and a chimney at the end.

    It lies along x, its mouth looks to -x. The cook stands before its long side (-y).
    """
    with part.placed(x, y, z, turn=turn):
        half = deep / 2
        shade = part.pick(p.EARTH_WALL, 0.02)
        side = 0.3
        front = -length / 2
        # Two walls and a lintel leave a mouth for the fire.
        for s in (-1, 1):
            part.box(front + 0.18, s * (half - (half - side / 2) / 2), 0, 0.36, half - side / 2, h, shade, bevel=0.0)
        part.box(front + 0.18, 0, 0.36, 0.36, side + 0.02, h - 0.36, shade, bevel=0.0, bottom=True)
        part.box(0.18, 0, 0, length - 0.36, deep, h, shade, bevel=0.0)
        part.box(0, 0, h - 0.005, length + 0.1, deep + 0.1, 0.07, p.EARTH_FOOT, bevel=0.02, bottom=True)
        part.box(front + 0.34, 0, 0.0, 0.05, side, 0.36, p.SOOT, bevel=0.0)
        part.lathe(front + 0.16, 0, 0.0, [(0.14, 0.01), (0.05, 0.06)], p.SOOT, sides=7)
        for k in (-1, 1):
            part.rod((front - 0.28, k * 0.05, 0.035), (front + 0.22, k * 0.02, 0.07), 0.035, p.BARK, sides=5, end_color=p.EMBER)
        # A red line and a curl on the long side.
        part.box(0.1, -half - 0.004, h * 0.72, length - 0.5, 0.02, 0.05, p.RED[0], bevel=0.0, bottom=True)
        if chimney:
            part.box(length / 2 - 0.12, 0, h, 0.26, 0.3, chimney, shade, bevel=0.0, taper=0.8)
            part.box(length / 2 - 0.12, 0, h + chimney - 0.02, 0.3, 0.34, 0.08, p.EARTH_FOOT, bevel=0.0, bottom=True)
            part.box(length / 2 - 0.12, 0, h + chimney + 0.052, 0.14, 0.16, 0.012, p.SOOT, bevel=0.0)
        # The flames are a part of their own, so they take the place of the stove with them.
        fire = part if flame is None else flame
        before, fire.frame = fire.frame, part.frame
        flames(fire, front + 0.13, 0, 0.05, 0.42)
        fire.frame = before
        first, last = front + 0.42, length / 2 - (0.64 if chimney else 0.5)
        places = [first + (last - first) * k / max(1, pots - 1) for k in range(pots)]
        for u in places:
            part.lathe(u, 0, h + 0.06, [(0.3, 0), (0.33, 0.07), (0.3, 0.08)], p.IRON, sides=9, smooth=False, top=False)
        return places, h + 0.14


def pot(part, x, y, top, fill):
    """An iron pot that hangs in a ring of the stove. top is the height that `stove` returns."""
    vat(part, x, y, top - 0.08, 0.34, 0.24, p.IRON, fill=fill)


def steamer(part, x, y, z, layers=3, r=0.32, lid=True, buns=True):
    """Round boxes of bamboo on a pot. The steam goes up through all of them."""
    for k in range(layers):
        part.lathe(x, y, z + k * 0.17, [(r, 0), (r, 0.13), (r * 1.05, 0.135), (r * 1.05, 0.165)], [p.BASKET, p.BAMBOO][k % 2], sides=10, smooth=False)
    top = z + layers * 0.17
    if lid:
        part.lathe(x, y, top, [(r * 1.02, 0), (r * 0.72, 0.13), (r * 0.12, 0.2), (r * 0.12, 0.25)], p.BASKET, sides=10, smooth=False)
    elif buns:
        for k in range(6):
            a = k * TAU / 5
            d = r * 0.58 if k < 5 else 0
            bun(part, x + math.cos(a) * d, y + math.sin(a) * d, top, 0.17)


def bun(part, x, y, z, size=0.18):
    part.lathe(x, y, z, [(size * 0.45, 0), (size * 0.5, size * 0.22), (size * 0.32, size * 0.5), (size * 0.05, size * 0.6)], part.pick(p.BUN, 0.02), sides=7)


def quern(part, x, y, z, turn=0.0, r=0.42):
    """A round hand mill on a table with a rim. Its upper stone has two holes and a handle."""
    with part.placed(x, y, z, turn=turn):
        for k in range(4):
            a = k * TAU / 4 + TAU / 8
            part.box(math.cos(a) * r * 0.95, math.sin(a) * r * 0.95, 0, 0.1, 0.1, 0.5, p.DARK_WOOD, bevel=0.0)
        part.lathe(0, 0, 0.48, [(r * 1.5, 0), (r * 1.55, 0.13), (r * 1.45, 0.13), (r * 1.42, 0.06)], p.WOOD, sides=12, smooth=False, top=False, bottom=True)
        disc(part, 0, 0, 0.545, r * 1.44, p.FLOUR, 12)
        part.lathe(0, 0, 0.545, [(r, 0), (r, 0.13)], p.STONE[1], sides=12, smooth=False)
        part.lathe(0, 0, 0.69, [(r, 0), (r, 0.13), (r * 0.9, 0.16)], p.STONE[2], sides=12, smooth=False)
        for side in (-1, 1):
            disc(part, side * r * 0.36, 0.05, 0.858, r * 0.17, p.MILLET[0], 6)
        part.rod((0, -r * 0.78, 0.84), (0, -r * 0.78, 1.08), 0.03, p.PALE_WOOD, sides=6)


def trip_hammer(part, x, y, z, turn=0.0, fill=p.MILLET[2]):
    """A beam with a hammer of stone at one end. A person steps on the other end, and it falls into the mortar.

    The person stands at -x, the mortar is at +x.
    """
    with part.placed(x, y, z, turn=turn):
        part.lathe(1.05, 0, 0, [(0.36, 0), (0.38, 0.28), (0.27, 0.3), (0.13, 0.12)], p.STONE, sides=9, smooth=False, top=False)
        disc(part, 1.05, 0, 0.17, 0.2, fill, 8)
        for side in (-1, 1):
            part.box(-0.05, side * 0.2, 0, 0.2, 0.12, 0.42, p.DARK_WOOD, bevel=0.0)
        part.rod((-0.05, -0.27, 0.34), (-0.05, 0.27, 0.34), 0.04, p.WOOD, sides=6)
        part.beam((-1.05, 0, 0.13), (1.22, 0, 0.61), 0.15, 0.12, p.WOOD)
        part.rod((1.05, 0, 0.57), (1.05, 0, 0.28), 0.09, p.STONE[0], sides=7)
        # Two posts with a bar, to hold on.
        for side in (-1, 1):
            part.box(-0.62, side * 0.4, 0, 0.09, 0.09, 1.0, p.WOOD, bevel=0.0)
        part.box(-0.62, 0, 0.98, 0.09, 0.95, 0.08, p.WOOD, bevel=0.0, bottom=True)


def fan(part, x, y, z, turn=0.0):
    """The winnowing machine: a crank turns a fan in a round box, and the wind blows the husks out of the long end (+x)."""
    with part.placed(x, y, z, turn=turn):
        for u in (-0.62, 0.05, 1.0):
            for side in (-0.27, 0.27):
                part.box(u, side, 0, 0.08, 0.08, 0.72, p.DARK_WOOD, bevel=0.0)
        ring = [(math.cos(k * TAU / 12) * 0.5 - 0.3, math.sin(k * TAU / 12) * 0.5 + 0.92) for k in range(12)]
        prism(part, ring, -0.25, 0.25, p.PALE_WOOD)
        part.box(0.55, 0, 0.66, 1.0, 0.5, 0.5, p.PALE_WOOD, bevel=0.0, bottom=True)
        part.box(1.056, 0, 0.72, 0.02, 0.4, 0.38, p.SOOT, bevel=0.0, bottom=True)
        part.box(0.45, 0, 1.15, 0.38, 0.38, 0.32, p.WOOD, bevel=0.0, taper=1.55)
        part.face([(0.2, -0.24, 1.478), (0.7, -0.24, 1.478), (0.7, 0.24, 1.478), (0.2, 0.24, 1.478)], p.MILLET[0])
        part.box(0.45, -0.3, 0.52, 0.3, 0.16, 0.2, p.PALE_WOOD, bevel=0.0, bottom=True)
        part.rod((-0.3, -0.25, 0.92), (-0.3, -0.4, 0.92), 0.035, p.IRON, sides=6)
        part.beam((-0.3, -0.38, 0.92), (-0.13, -0.38, 1.08), 0.05, 0.04, p.IRON, up=(0, 1, 0))
        part.rod((-0.13, -0.38, 1.08), (-0.13, -0.56, 1.08), 0.03, p.PALE_WOOD, sides=6)


def barrow(part, x, y, z, turn=0.0, load=True):
    """The wheelbarrow, an invention of the Han: one large wheel in the middle carries the whole load. It looks to +x."""
    with part.placed(x, y, z, turn=turn):
        r, at = 0.42, [(math.cos(k * TAU / 15) * 0.42, math.sin(k * TAU / 15) * 0.42 + 0.42) for k in range(15)]
        part.bar([(a, 0, b) for a, b in at], (0.07, 0.08), p.DARK_WOOD, closed=True, up=(0, 1, 0))
        for k in range(0, 15, 3):
            part.beam((0, 0, r), (at[k][0], 0, at[k][1]), 0.045, 0.045, p.WOOD, up=(0, 1, 0), ends=False)
        part.rod((0, -0.2, r), (0, 0.2, r), 0.05, p.DARK_WOOD, sides=6)
        for side in (-1, 1):
            part.beam((0.62, side * 0.17, 0.5), (-1.35, side * 0.3, 0.56), 0.07, 0.08, p.WOOD)
            part.box(-0.62, side * 0.25, 0, 0.07, 0.07, 0.52, p.WOOD, bevel=0.0)
            part.box(-0.1, side * 0.36, 0.56, 1.25, 0.34, 0.05, p.PALE_WOOD, bevel=0.0, bottom=True)
            part.box(-0.1, side * 0.13, 0.56, 1.1, 0.05, 0.36, p.WOOD, bevel=0.0, bottom=True)
        if load:
            for k in range(2):
                sack(part, -0.42 + k * 0.6, -0.36, 0.61, 0.48, fill=p.MILLET[k])
                sack(part, -0.42 + k * 0.6, 0.36, 0.61, 0.48)


def firewood(part, x, y, z, length=0.8, across=5, rows=3, turn=0.0):
    """Split wood between two stakes on each side."""
    with part.placed(x, y, z, turn=turn):
        for row in range(rows):
            for k in range(across - row % 2):
                u = (k - (across - row % 2 - 1) / 2) * 0.17
                part.rod((u, -length / 2, 0.08 + row * 0.145), (u, length / 2, 0.08 + row * 0.145), 0.082, p.BARK, sides=5, end_color=p.PALE_WOOD)
        for side in (-1, 1):
            for v in (-0.25, 0.25):
                part.box(side * (across * 0.085 + 0.05), v * length, 0, 0.06, 0.06, rows * 0.15 + 0.12, p.WOOD, bevel=0.0)


def bucket(part, x, y, z, size=0.36, fill=p.WATER, handle=True):
    s = size
    part.lathe(x, y, z, [(0.38 * s, 0), (0.48 * s, 0.85 * s)], p.PALE_WOOD, sides=9, smooth=False, top=False)
    part.lathe(x, y, z + 0.3 * s, [(0.41 * s, 0), (0.425 * s, 0), (0.437 * s, 0.1 * s), (0.42 * s, 0.1 * s)], p.IRON, sides=9, smooth=False, top=False)
    disc(part, x, y, z + 0.66 * s, 0.45 * s, fill, 9)
    if handle:
        for side in (-1, 1):
            part.beam((x + side * 0.46 * s, y, z + 0.72 * s), (x + side * 0.42 * s, y, z + 1.25 * s), 0.03, 0.05, p.WOOD, ends=False)
        part.beam((x - 0.46 * s, y, z + 1.25 * s), (x + 0.46 * s, y, z + 1.25 * s), 0.04, 0.04, p.WOOD)


def hung(part, a, b, z, colors, drop=0.8, wide=0.62):
    """Cloth or leaves over a pole from a to b."""
    length = math.dist(a, b)
    count = len(colors)
    with part.along(a, b, z):
        for k, shade in enumerate(colors):
            u = length * (k + 0.5) / count
            tall = drop * part.rng.uniform(0.86, 1.05)
            for side in (-1, 1):
                part.box(u, side * 0.055, -tall, wide, 0.03, tall + 0.05, shade, bevel=0.0, bottom=True)
            part.box(u, 0, 0.035, wide, 0.13, 0.03, shade, bevel=0.0)
