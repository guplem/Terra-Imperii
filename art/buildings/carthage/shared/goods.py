"""What fills the rooms: long jars, bread, shells, purple cloth, goods from the sea, and furniture of cedar and ivory."""

import math

from kit import props

from . import palette as p
from .line import basin


def jar(part, x, y, z, size=0.9, color=None, tilt=0.0, turn=0.0, sides=7, seal=False):
    """The long jar of the Punic traders: narrow, with no neck, and with two small ears on its shoulders."""
    s, shade = size, part.pick(color or p.PALE_CLAY)
    with part.placed(x, y, z, turn=turn, tilt=tilt):
        shape = [(0.05 * s, 0), (0.13 * s, 0.14 * s), (0.155 * s, 0.45 * s), (0.17 * s, 0.76 * s), (0.1 * s, 0.9 * s), (0.115 * s, 0.98 * s)]
        part.lathe(0, 0, 0, shape, lambda *_: shade, sides=sides, top=False)
        part.lathe(0, 0, 0.93 * s, [(0.105 * s, 0), (0.03 * s, 0.05 * s if seal else 0.004)], p.CHIP if seal else p.SOOT, sides=sides)
        for side in (-1, 1):
            part.box(side * 0.18 * s, 0, 0.62 * s, 0.05 * s, 0.05 * s, 0.13 * s, shade, bevel=0.0, bottom=True)


def rack(part, x, y, z, count=5, size=0.95, turn=0.0, rows=1, seal=True):
    """Long jars cannot stand alone, so a frame of cedar holds them."""
    step = size * 0.4
    wide = count * step + 0.1
    with part.placed(x, y, z, turn=turn):
        for row in range(rows):
            for k in range(count):
                jar(part, (k - (count - 1) / 2) * step, row * step, 0.0, size * part.rng.uniform(0.95, 1.03), seal=seal, sides=6)
        for line in (-0.5, rows - 0.5):
            part.box(0, line * step, size * 0.36, wide, 0.05, 0.07, p.CEDAR, bevel=0.0, bottom=True)
            for side in (-1, 1):
                part.box(side * wide / 2, line * step, 0, 0.07, 0.07, size * 0.5, p.DARK_CEDAR, bevel=0.0)


def pot(part, x, y, z, size=0.35, color=None, fill=None, sides=7):
    """A round pot with a red band, for a shelf or a table."""
    s, shade = size, part.pick(color or p.PALE_CLAY)
    shape = [(0.25 * s, 0), (0.46 * s, 0.35 * s), (0.42 * s, 0.62 * s), (0.22 * s, 0.84 * s), (0.3 * s, s)]
    part.lathe(x, y, z, shape, lambda r, _s: p.RED if r == 1 and not color else shade, sides=sides, top=False)
    part.lathe(x, y, z + 0.9 * s, [(0.26 * s, 0), (0.06 * s, 0.06 * s if fill else 0.005)], lambda *_: fill or p.SOOT, sides=sides)


def bowl(part, x, y, z, size=0.3, color=None, fill=None):
    shade = part.pick(color or p.CLAY)
    part.lathe(x, y, z, [(size * 0.25, 0), (size * 0.5, size * 0.36)], shade, sides=8, top=False)
    part.lathe(x, y, z + size * 0.25, [(size * 0.42, 0), (size * 0.12, size * (0.2 if fill else 0.012))], fill or p.SOOT, sides=8)


def loaf(part, x, y, z, size=0.3):
    """A flat round bread."""
    part.lathe(x, y, z, [(size * 0.5, 0), (size * 0.5, size * 0.1), (size * 0.36, size * 0.17)], part.pick(p.BREAD), sides=8)


def basket(part, x, y, z, size=0.5, fill=None, count=6):
    props.basket(part, x, y, z, size, fill=fill or p.FIG, count=count)


def shell(part, x, y, z, size=0.2, color=None):
    """The snail that gives the purple: a round body with a long tail and spines."""
    shade = part.pick(color or p.SHELL, 0.03)
    with part.placed(x, y, z, turn=part.rng.uniform(0, 360)):
        rings = []
        for along, r in ((0.55, 0.05), (0.08, 0.26), (-0.28, 0.4), (-0.52, 0.12)):
            rings.append([(along * size, math.cos(a) * r * size, max(0.0, (0.3 + math.sin(a) * r) * size)) for a in (math.tau * k / 5 for k in range(5))])
        part.loft([ring[::-1] for ring in rings], lambda r, _s: shade, smooth=False, bottom=True)


def shells(part, x, y, z, size=(1.6, 1.2, 0.6), count=22):
    """The heap of broken shells beside each dye workshop: some soft hills, and whole shells on them."""
    wide, deep, high = size
    hills = [(0.0, 0.0, 1.0), (0.26, 0.2, 0.62), (-0.22, -0.26, 0.6), (0.2, -0.28, 0.5)]
    for dx, dy, k in hills:
        with part.placed(x + dx * wide, y + dy * deep, z):
            rings = [[(math.cos(a) * r * k * wide * part.rng.uniform(0.92, 1.08), math.sin(a) * r * k * deep * part.rng.uniform(0.92, 1.08), h * k * high) for a in (math.tau * n / 9 for n in range(9))] for r, h in ((0.5, 0.0), (0.36, 0.45), (0.16, 0.86), (0.04, 0.96))]
            part.loft(rings, p.SHELL_DUST, smooth=False, vary=0.04)
    for k in range(count):
        a, far = k * 2.4, 0.12 + 0.4 * math.sqrt((k + 0.5) / count)
        slope = max(0.0, 0.95 - far * 1.95) * high
        shell(part, x + math.cos(a) * far * wide, y + math.sin(a) * far * deep, z + slope, 0.24, p.PURPLES[3] if k % 5 == 0 else None)


def fish(part, x, y, z, size=0.4, turn=0.0, color=None):
    with part.placed(x, y, z, turn=turn, scale=size):
        shape = [(0.0, -0.5), (0.15, -0.2), (0.12, 0.14), (0.03, 0.32), (0.16, 0.52), (-0.16, 0.52), (-0.03, 0.32), (-0.12, 0.14), (-0.15, -0.2)]
        shade = part.pick(color or p.FISH, 0.05)
        part.loft([[(a, b, 0) for a, b in shape], [(a * 0.55, b * 0.96, 0.13) for a, b in shape]], lambda *_: shade, smooth=False)


def egg(part, x, y, z, size=0.2, band=p.RED):
    """A painted egg of an ostrich, in a small ring."""
    part.lathe(x, y, z, [(size * 0.3, 0), (size * 0.24, size * 0.16)], p.CLAY[2], sides=7, top=False)
    part.lathe(x, y, z + size * 0.08, [(size * 0.2, 0), (size * 0.42, size * 0.35), (size * 0.42, size * 0.62), (size * 0.27, size * 0.95), (size * 0.05, size * 1.08)], lambda r, _s: band if r == 1 else p.IVORY, sides=8)


def tusk(part, x, y, z, size=1.0, turn=0.0):
    """Ivory from the south. It lies on its bend."""
    with part.placed(x, y, z, turn=turn):
        line = [(-0.5, 0.16, 0.06), (-0.33, 0.06, 0.057), (-0.12, 0.005, 0.052), (0.12, 0.0, 0.045), (0.34, 0.06, 0.036), (0.55, 0.2, 0.012)]
        part.bar([(a * size, b * size, r * size) for a, b, r in line], [r * size for *_, r in line], p.IVORY)


def ingots(part, x, y, z, rows=2, color=p.SILVER, turn=0.0):
    """Bars of metal in rows."""
    with part.placed(x, y, z, turn=turn):
        for row in range(rows):
            for k in range(3 - row):
                part.box((k - (2 - row) / 2) * 0.17, 0, row * 0.085, 0.14, 0.38, 0.08, color, bevel=0.0, taper=0.8)


def cloth(part, x, y, z, w=0.42, d=0.32, layers=3, colors=None):
    """Folded cloth in a pile."""
    colors = colors or p.PURPLES
    for k in range(layers):
        part.box(x + part.rng.uniform(-0.015, 0.015), y + part.rng.uniform(-0.015, 0.015), z + k * 0.08, w - k * 0.015, d - k * 0.012, 0.075, colors[k % len(colors)], bevel=0.0)


def rolls(part, x, y, z, colors, length=0.6, r=0.1, turn=0.0):
    """Rolls of cloth beside each other."""
    with part.placed(x, y, z, turn=turn):
        for k, tone in enumerate(colors):
            px = (k - (len(colors) - 1) / 2) * r * 2.06
            part.rod((px, -length / 2, r), (px, length / 2, r), r, tone, sides=7, end_color=p.LINEN[0])


def rope(part, x, y, z, r=0.3, rows=3):
    """A coil of rope."""
    for row in range(rows):
        k = r * (1 - row * 0.05)
        part.lathe(x, y, z + row * 0.075, [(k, 0), (k + 0.02, 0.035), (k, 0.075), (k - 0.09, 0.075)], p.ROPE, sides=10, smooth=False, top=row < 0)
    part.lathe(x, y, z + 0.012, [(r * 0.8, 0), (r * 0.1, 0.004)], p.SOOT, sides=10)


def anchor(part, x, y, z, turn=0.0, size=1.0):
    """A wooden anchor that lies on its arms, with a bar of lead."""
    with part.placed(x, y, z - 0.028 * size, turn=turn, scale=size):
        part.beam((0, -0.75, 0.09), (0, 0.75, 0.09), 0.11, 0.12, p.DARK_CEDAR)
        part.beam((-0.5, 0.6, 0.16), (0.5, 0.6, 0.16), 0.12, 0.16, p.SOOT)
        for side in (-1, 1):
            part.beam((0, -0.72, 0.1), (side * 0.42, -0.32, 0.1), 0.1, 0.12, p.DARK_CEDAR)
            part.box(side * 0.4, -0.34, 0.03, 0.1, 0.16, 0.15, p.BRONZE, bevel=0.0)


# --- fire ----------------------------------------------------------------------------------------------


def tannur(part, x, y, z, size=0.9, turn=0.0, flame=None, ring=True):
    """The oven for flat bread: a tall ring of clay, open at the top, with a hole for the air at -y. The breads stick to its wall."""
    s = size
    with part.placed(x, y, z, turn=turn):
        part.lathe(0, 0, 0, [(0.5 * s, 0), (0.5 * s, 0.3 * s), (0.43 * s, 0.75 * s), (0.36 * s, 0.95 * s), (0.27 * s, 0.95 * s), (0.3 * s, 0.65 * s)], p.MUDBRICK, sides=11, top=False, wobble=0.015)
        if ring:
            part.lathe(0, 0, 0.36 * s, [(0.5 * s, 0), (0.525 * s, 0.02), (0.525 * s, 0.1 * s), (0.485 * s, 0.13 * s)], p.CLAY[0], sides=11, smooth=False, top=False)
        part.lathe(0, 0, 0.66 * s, [(0.32 * s, 0), (0.1 * s, 0.03)], lambda *_: p.EMBER, sides=9)
        part.box(0, -0.45 * s, 0, 0.36 * s, 0.16 * s, 0.3 * s, p.CLAY[0], bevel=0.0)
        part.box(0, -0.5 * s, 0.02, 0.22 * s, 0.1 * s, 0.2 * s, p.SOOT, bevel=0.0)
    if flame is not None:
        flames(flame, x, y, z + 0.67 * s, 0.26 * s)


def flames(part, x, y, z, size):
    for k, (h, w, shade) in enumerate(((1.7, 0.6, p.EMBER), (1.1, 0.45, p.YELLOW), (1.3, 0.42, p.EMBER))):
        a = k * 2.1
        part.lathe(x + math.cos(a) * size * 0.3, y + math.sin(a) * size * 0.3, z, [(w * size * 0.7, 0), (w * size, h * size * 0.3), (0.01, h * size)], shade, sides=5, smooth=False)


def burner(part, x, y, z, h=1.0, fire=None):
    """A stand of bronze for incense or for light. `fire` is the part that holds the fire: a home gives its `Flame`."""
    part.lathe(x, y, z, [(0.2, 0), (0.17, 0.06), (0.05, 0.1), (0.04, h * 0.5), (0.08, h * 0.54), (0.04, h * 0.58), (0.045, h - 0.12), (0.2, h)], p.BRONZE, sides=8, crease={2, 6})
    flames(fire or part, x, y, z + h - 0.005, 0.15)


# --- furniture -----------------------------------------------------------------------------------------


def bed(part, x, y, z, turn=0.0, blanket=p.BLUE, w=0.95, length=1.9):
    """A bed of cedar with plates of ivory on its boards. The head is at +y."""
    with part.placed(x, y, z, turn=turn):
        for side in (-1, 1):
            for end, tall in ((-1, 0.5), (1, 0.8)):
                part.box(side * (w / 2 - 0.05), end * (length / 2 - 0.05), 0, 0.1, 0.1, tall, p.CEDAR, bevel=0.0)
        part.box(0, 0, 0.2, w - 0.04, length - 0.1, 0.13, p.CEDAR, bevel=0.0, bottom=True)
        for end, low, tall in ((-1, 0.2, 0.26), (1, 0.3, 0.42)):
            part.box(0, end * (length / 2 - 0.05), low, w - 0.15, 0.06, tall, p.CEDAR, bevel=0.0, bottom=True)
            for k in (-1, 0, 1):
                part.box(k * w * 0.25, end * (length / 2 - 0.05), low + tall * 0.3, w * 0.16, 0.085, tall * 0.5, p.IVORY, bevel=0.0, bottom=True)
        part.box(0, 0, 0.33, w - 0.1, length - 0.18, 0.12, p.LINEN, bevel=0.0)
        part.box(0, length / 2 - 0.3, 0.44, w * 0.68, 0.3, 0.12, p.LINEN[2], bevel=0.04)
        part.box(0, -0.2, 0.38, w - 0.03, length * 0.58, 0.115, blanket, bevel=0.04)
        part.box(0, 0.26, 0.385, w - 0.02, 0.14, 0.12, p.LINEN, bevel=0.0)


def chest(part, x, y, z, w=0.85, turn=0.0, color=p.CEDAR):
    with part.placed(x, y, z, turn=turn):
        part.box(0, 0, 0, w, 0.46, 0.42, color, bevel=0.0)
        part.box(0, 0, 0.42, w + 0.05, 0.51, 0.09, color, bevel=0.03)
        for k in (-1, 0, 1):
            part.box(k * w * 0.29, 0, 0.13, w * 0.18, 0.485, 0.17, p.IVORY, bevel=0.0, bottom=True)


def bath(part, x, y, z, turn=0.0, length=1.25):
    """The red bath that each house of Kerkouane had. The person sits in it."""
    basin(part, x, y, z, length, 0.74, 0.62, turn=turn, color=p.RED_FLOOR, level=0.2, rim=0.1)
    with part.placed(x, y, z, turn=turn):
        part.box(-length / 2 - 0.12, 0, 0, 0.3, 0.6, 0.3, p.RED_FLOOR, bevel=0.03)


def table(part, x, y, z, w=1.2, d=0.7, h=0.72, turn=0.0, color=p.PALE_WOOD):
    with part.placed(x, y, z, turn=turn):
        part.box(0, 0, h - 0.07, w, d, 0.07, color, bevel=0.024, bottom=True)
        for sx in (-1, 1):
            for sy in (-1, 1):
                part.box(sx * (w / 2 - 0.1), sy * (d / 2 - 0.1), 0, 0.08, 0.08, h - 0.06, p.CEDAR, bevel=0.0)


def stool(part, x, y, z, turn=0.0, seat=p.BLUE):
    with part.placed(x, y, z, turn=turn):
        for sx in (-1, 1):
            for sy in (-1, 1):
                part.box(sx * 0.16, sy * 0.14, 0, 0.055, 0.055, 0.36, p.CEDAR, bevel=0.0)
        part.box(0, 0, 0.35, 0.44, 0.4, 0.07, seat, bevel=0.024, bottom=True)


def shelf(part, x, y, z, w=1.3, h=1.4, d=0.34, rows=3, goods=None, turn=0.0):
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


def rug(part, x, y, z, w, d, turn=0.0, color=p.PURPLE, trim=p.LINEN[0], inner=p.BLUE):
    with part.placed(x, y, z, turn=turn):
        for k, (less, tone) in enumerate(((0.0, color), (0.1, trim), (0.15, color), (0.32, inner))):
            a, b, h = w / 2 - less, d / 2 - less, 0.012 + k * 0.0065
            if a > 0.04 and b > 0.04:
                with part.solid():
                    part.face([(-a, -b, h), (a, -b, h), (a, b, h), (-a, b, h)], part.pick(tone, 0.02))


def oar(part, a, b, color=p.PALE_WOOD):
    """An oar from its handle a to its blade b."""
    part.rod(a, b, 0.032, color, sides=5)
    way = [(q - o) for o, q in zip(a, b)]
    near = [q - v * 0.2 for q, v in zip(b, way)]
    part.beam(near, b, 0.17, 0.045, p.BLUE)

