"""Jars, bread, beer, fish, linen and tools of the Egyptians, and their furniture."""

import math

from kit import props

from . import palette as e


def jar(part, x, y, z, size=0.7, color=None, painted=False, stand=True, sides=8):
    """A tall jar with a round foot, in a ring that holds it. The painted one has the blue flowers of Amarna."""
    s, shade = size, part.pick(color or (e.LINEN[1] if painted else e.CLAY))
    up = 0.07 * s if stand else 0.0
    if stand:
        part.lathe(x, y, z, [(0.18 * s, 0), (0.125 * s, 0.13 * s)], e.CLAY[1], sides=sides, smooth=False, top=False)
    dark = tuple(v * 0.86 for v in shade)
    rows = [shade, e.BLUE_CLAY if painted else shade, e.RED if painted else shade, e.BLUE_CLAY if painted else dark, shade]
    profile = [(0.08 * s, 0), (0.22 * s, 0.22 * s), (0.26 * s, 0.5 * s), (0.235 * s, 0.64 * s), (0.12 * s, 0.8 * s), (0.15 * s, 0.97 * s)]
    part.lathe(x, y, z + up, profile, lambda r, _s: rows[min(r, 4)], sides=sides, top=False)
    part.lathe(x, y, z + up + 0.93 * s, [(0.14 * s, 0), (0.03 * s, 0.01)], lambda *_: e.SOOT, sides=sides)


def seal(part, x, y, z, size=0.8, color=None):
    """A closed jar of beer or wine, with a cap of mud."""
    jar(part, x, y, z, size, color)
    part.lathe(x, y, z + size, [(0.17 * size, 0), (0.15 * size, 0.1 * size), (0.05 * size, 0.17 * size)], e.SILT, sides=7)


def bowl(part, x, y, z, size=0.3, color=None, fill=None):
    shade = part.pick(color or e.CLAY)
    part.lathe(x, y, z, [(size * 0.25, 0), (size * 0.5, size * 0.38)], shade, sides=8, top=False)
    part.lathe(x, y, z + size * 0.26, [(size * 0.42, 0), (size * 0.12, size * (0.2 if fill else 0.01))], fill or e.SOOT, sides=8)


def cone_loaf(part, x, y, z, size=0.3):
    """The tall bread that comes out of a mold."""
    part.lathe(x, y, z, [(size * 0.36, 0), (size * 0.33, size * 0.3), (size * 0.08, size)], part.pick(e.BREAD), sides=7)


def flat_loaf(part, x, y, z, size=0.26):
    part.lathe(x, y, z, [(size * 0.5, 0), (size * 0.5, size * 0.12), (size * 0.32, size * 0.24)], part.pick(e.BREAD), sides=8)


def mold(part, x, y, z, size=0.3):
    """An empty mold for bread, with its mouth up."""
    part.lathe(x, y, z, [(size * 0.16, 0), (size * 0.38, size * 0.95)], part.pick(e.CLAY), sides=7, top=False)
    part.lathe(x, y, z + size * 0.88, [(size * 0.35, 0), (size * 0.1, 0.005)], e.SOOT, sides=7)


def basket(part, x, y, z, size=0.5, fill=None, count=6):
    props.basket(part, x, y, z, size, fill=fill or e.DATES, count=count)


def heap(part, x, y, z, size, color):
    """Grain or fruit in a pile."""
    part.lathe(x, y, z, [(size * 0.5, 0), (size * 0.34, size * 0.16), (size * 0.08, size * 0.32)], color, sides=9, wobble=0.06)


def fish(part, x, y, z, size=0.4, turn=0.0, color=(0.62, 0.70, 0.72)):
    with part.placed(x, y, z, turn=turn, scale=size):
        shape = [(0.0, -0.5), (0.15, -0.2), (0.12, 0.14), (0.03, 0.32), (0.16, 0.52), (-0.16, 0.52), (-0.03, 0.32), (-0.12, 0.14), (-0.15, -0.2)]
        shade = part.pick(color, 0.06)
        part.loft([[(px, py, 0) for px, py in shape], [(px * 0.55, py * 0.96, 0.13) for px, py in shape]], lambda *_: shade, smooth=False)


def cloth(part, x, y, z, w=0.4, d=0.3, layers=3, colors=e.LINEN):
    """Linen that is folded in a pile."""
    for i in range(layers):
        part.box(x + part.rng.uniform(-0.02, 0.02), y + part.rng.uniform(-0.02, 0.02), z + i * 0.075, w - i * 0.02, d - i * 0.015, 0.07, colors[i % len(colors)] if isinstance(colors, list) else colors, bevel=0.0)


def rug(part, x, y, z, w, d, turn=0.0, border=e.RED, color=None):
    """A mat on the floor: a stripe of color around woven reeds."""
    with part.placed(x, y, z, turn=turn):
        for i, (k, tone) in enumerate(((0.0, color or e.MAT[0]), (0.09, border), (0.15, color or e.MAT[1]))):
            a, b, h = w / 2 - k, d / 2 - k, 0.012 + i * 0.0065
            if a > 0.03 and b > 0.03:
                with part.solid():
                    part.face([(-a, -b, h), (a, -b, h), (a, b, h), (-a, b, h)], part.pick(tone, 0.02))


def scroll(part, x, y, z, length=0.36, r=0.045, turn=0.0):
    with part.placed(x, y, z, turn=turn):
        part.rod((-length / 2, 0, r), (length / 2, 0, r), r, e.SCROLL, sides=6, end_color=e.MUD_DARK)


def quern(part, x, y, z, turn=0.0):
    """A stone for grinding grain on a base of mud. The worker kneels at its high end."""
    with part.placed(x, y, z, turn=turn):
        part.box(0, 0, 0, 0.5, 0.82, 0.3, e.MUD_DARK, bevel=0.04)
        with part.placed(0, 0, 0.3, tilt=8):
            part.box(0, 0, -0.05, 0.38, 0.66, 0.11, e.DARK_STONE, bevel=0.03)
            part.rod((-0.17, 0.12, 0.1), (0.17, 0.12, 0.1), 0.05, e.GRANITE, sides=6)
            part.lathe(0, -0.13, 0.055, [(0.13, 0), (0.03, 0.05)], e.LINEN[0], sides=7)


# --- fire ----------------------------------------------------------------------------------------------


def oven(part, x, y, z, size=0.9, turn=0.0, fire=None):
    """A round oven of clay. It is open at the top and has a hole for the fire at -y."""
    s = size
    with part.placed(x, y, z, turn=turn):
        part.lathe(0, 0, 0, [(0.5 * s, 0), (0.49 * s, 0.3 * s), (0.4 * s, 0.85 * s), (0.36 * s, 0.98 * s), (0.27 * s, 0.98 * s), (0.27 * s, 0.7 * s)], e.WET_BRICKS, sides=10, top=False, wobble=0.02)
        part.lathe(0, 0, 0.72 * s, [(0.28 * s, 0), (0.1 * s, 0.02)], e.SOOT, sides=8)
        part.box(0, -0.45 * s, 0, 0.42 * s, 0.22 * s, 0.36 * s, e.MUD_DARK, bevel=0.03)
        part.box(0, -0.53 * s, 0.03, 0.26 * s, 0.1 * s, 0.25 * s, e.SOOT, bevel=0.0)
    if fire:
        flames(part, x, y, z + 0.72 * s, 0.34 * s)
        # The coal goes dark with the fire.
        with part.placed(x, y, z, turn=turn), part.glowing() as coal:
            coal.lathe(0, 0, 0.72 * s + 0.012, [(0.27 * s, 0), (0.1 * s, 0.02)], lambda *_: e.EMBER, sides=8)


def flames(part, x, y, z, size):
    with part.burning(x, y, z + size * 0.6) as fire:
        for i, (h, w, shade) in enumerate(((1.6, 0.6, e.EMBER), (1.1, 0.45, e.YELLOW), (1.2, 0.42, e.EMBER))):
            a = i * 2.1
            fire.lathe(x + math.cos(a) * size * 0.3, y + math.sin(a) * size * 0.3, z, [(w * size * 0.7, 0), (w * size, h * size * 0.3), (0.01, h * size)], shade, sides=5, smooth=False)


# --- furniture -----------------------------------------------------------------------------------------


def bed(part, x, y, z, turn=0.0, blanket=e.BLUE, w=0.95, length=1.9):
    """A low bed on the feet of a lion, with a board at the feet and a rest for the head. The head is at +y."""
    with part.placed(x, y, z, turn=turn):
        for sx in (-1, 1):
            for sy in (-1, 1):
                part.box(sx * (w / 2 - 0.06), sy * (length / 2 - 0.12), 0, 0.09, 0.15, 0.27, e.WOOD, bevel=0.0)
            part.box(sx * (w / 2 - 0.05), 0, 0.25, 0.09, length, 0.09, e.WOOD, bevel=0.0, bottom=True)
        part.box(0, 0, 0.27, w - 0.12, length - 0.06, 0.09, e.LINEN, bevel=0.024, bottom=True)
        part.box(0, -length / 2 + 0.02, 0.27, w, 0.07, 0.42, e.WOOD, bevel=0.0)
        for i, tone in enumerate((e.GOLD, blanket, e.GOLD)):
            part.box((i - 1) * w * 0.28, -length / 2 + 0.02, 0.4, w * 0.2, 0.1, 0.2, tone, bevel=0.0)
        part.box(0, -0.18, 0.34, w - 0.08, length * 0.55, 0.06, blanket, bevel=0.03)
        part.box(0, 0.24, 0.345, w - 0.07, 0.14, 0.066, e.WHITE, bevel=0.0)
        part.box(0, length / 2 - 0.25, 0.35, 0.12, 0.1, 0.13, e.WOOD, bevel=0.0)
        part.box(0, length / 2 - 0.25, 0.47, 0.32, 0.11, 0.05, e.WOOD, bevel=0.02)


def stool(part, x, y, z, turn=0.0, seat=e.LINEN):
    """A white stool with crossed bars, the usual seat of a house."""
    with part.placed(x, y, z, turn=turn):
        for sx in (-1, 1):
            for sy in (-1, 1):
                part.box(sx * 0.17, sy * 0.15, 0, 0.05, 0.05, 0.36, e.LIME, bevel=0.0)
        for sy in (-1, 1):
            part.box(0, sy * 0.15, 0.12, 0.3, 0.035, 0.04, e.LIME, bevel=0.0, bottom=True)
        part.box(0, 0, 0.35, 0.44, 0.4, 0.06, seat, bevel=0.024, bottom=True)


def table(part, x, y, z, w=0.9, d=0.55, h=0.5, turn=0.0, color=e.WOOD):
    with part.placed(x, y, z, turn=turn):
        part.box(0, 0, h - 0.06, w, d, 0.06, color, bevel=0.024, bottom=True)
        for sx in (-1, 1):
            for sy in (-1, 1):
                part.box(sx * (w / 2 - 0.08), sy * (d / 2 - 0.08), 0, 0.07, 0.07, h - 0.05, e.PALM_WOOD, bevel=0.0)


def offering(part, x, y, z, size=0.8):
    """A stand with one foot, with bread, a jar and a lotus for the gods."""
    s = size
    part.lathe(x, y, z, [(0.26 * s, 0), (0.1 * s, 0.14 * s), (0.09 * s, 0.7 * s), (0.42 * s, 0.86 * s), (0.42 * s, 0.94 * s)], e.LIMESTONE[0], sides=9, smooth=False)
    top = z + 0.94 * s
    for dx, dy in ((-0.2, 0.05), (0.02, 0.14)):
        cone_loaf(part, x + dx * s, y + dy * s, top, 0.26 * s)
    jar(part, x + 0.22 * s, y - 0.02, top, 0.34 * s, color=e.BLUE, stand=False, sides=6)
    flat_loaf(part, x - 0.02, y - 0.18 * s, top, 0.24 * s)


def chest(part, x, y, z, w=0.8, turn=0.0, paint=e.BLUE):
    """A white chest with a painted edge and a lid like a small roof."""
    with part.placed(x, y, z, turn=turn):
        part.box(0, 0, 0.06, w, 0.46, 0.36, e.LIME, bevel=0.0, bottom=True)
        for sx in (-1, 1):
            part.box(sx * (w / 2 - 0.04), 0, 0, 0.1, 0.49, 0.43, e.WOOD, bevel=0.0)
        part.box(0, 0, 0.2, w * 0.6, 0.49, 0.12, paint, bevel=0.0, bottom=True)
        part.box(0, 0, 0.42, w + 0.06, 0.54, 0.11, e.WOOD, bevel=0.05, bottom=True)


def shelf(part, x, y, z, w=1.3, h=1.3, d=0.32, rows=3, goods=None, turn=0.0):
    """Boards on low walls of mud against a wall (its back is +y). goods(part, x, y, z, n) puts one thing on it."""
    with part.placed(x, y, z, turn=turn):
        for sx in (-1, 1):
            part.box(sx * (w / 2 - 0.06), 0, 0, 0.13, d, h, e.MUD_PALE, bevel=0.03)
        for row in range(rows):
            level = 0.1 + (h - 0.16) * row / max(1, rows - 1)
            part.box(0, 0.0, level, w - 0.05, d - 0.02, 0.05, e.WOOD, bevel=0.0, bottom=True)
            count = max(1, int(w / 0.34))
            for i in range(count if goods and (row < rows - 1 or h < 1.5) else 0):
                goods(part, (i - (count - 1) / 2) * (w - 0.4) / max(1, count - 1), 0, level + 0.05, row * count + i)


def hoe(part, x, y, z, turn=0.0, tilt=14.0):
    """The Egyptian hoe: a handle and a blade of wood, with a rope between them. Its head is on the ground."""
    with part.placed(x, y, z, turn=turn, tilt=-tilt):
        part.beam((0, 0, 0), (0, 0, 1.4), 0.05, 0.05, e.WOOD, up=(0, 1, 0))
        part.beam((0, 0, 0.6), (0, -0.05, 1.3), 0.05, 0.05, e.WOOD, up=(0, 1, 0))
        part.beam((0, 0, 1.38), (0, -0.52, 0.86), 0.13, 0.05, e.PALM_WOOD, up=(0, 1, 1))
        part.beam((0, -0.02, 1.02), (0, -0.36, 1.02), 0.025, 0.025, e.LINEN, ends=False)


def scoop(part, x, y, z, turn=0.0, tilt=12.0):
    """A flat shovel of wood for grain. It leans to the back."""
    with part.placed(x, y, z, turn=turn, tilt=-tilt):
        part.beam((0, 0, 0.36), (0, 0, 1.35), 0.045, 0.045, e.PALM_WOOD, up=(0, 1, 0))
        part.box(0, 0, 0, 0.26, 0.05, 0.4, e.WOOD, bevel=0.02, bottom=True)


def fan_palm(part, x, y, z, turn=0.0):
    """A broom of palm leaves that leans on a wall."""
    with part.placed(x, y, z, turn=turn, tilt=-14):
        part.beam((0, 0, 0.3), (0, 0, 1.25), 0.04, 0.04, e.PALM_WOOD, up=(0, 1, 0))
        for i in range(5):
            part.beam((0, 0, 0.36), ((i - 2) * 0.07, 0, 0), 0.05, 0.03, e.REED, up=(0, 1, 0))
