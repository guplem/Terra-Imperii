"""Goods, tools and plants: the small things that make a place look used."""

import math

from . import palette as c


def amphora(part, x, y, z, size=0.8, color=None, handles=True):
    shade = part.pick(color or c.CLAY)
    s = size
    profile = [(0.05 * s, 0), (0.17 * s, 0.2 * s), (0.23 * s, 0.5 * s), (0.18 * s, 0.68 * s), (0.07 * s, 0.78 * s), (0.065 * s, 0.92 * s), (0.1 * s, 0.98 * s)]
    part.lathe(x, y, z, profile, lambda *_: shade, sides=8, top=False)
    part.face([(x + math.cos(i * math.tau / 8) * 0.1 * s, y + math.sin(i * math.tau / 8) * 0.1 * s, z + 0.97 * s) for i in range(8)], c.SOOT)
    if handles:
        for side in (-1, 1):
            line = ((0.165, 0.66), (0.185, 0.82), (0.145, 0.9), (0.05, 0.9)) if s >= 0.95 else ((0.17, 0.66), (0.165, 0.9), (0.05, 0.9))
            part.bar([(x + side * out * s, y, z + up * s) for out, up in line], (0.03 * s, 0.035 * s), lambda *_: shade, up=(0, 1, 0), ends=False)


def pot(part, x, y, z, size=0.4, color=None, fill=None, sides=8):
    """A wide pot. fill is the color of what it holds."""
    shade, s = part.pick(color or c.CLAY), size
    part.lathe(x, y, z, [(0.28 * s, 0), (0.5 * s, 0.35 * s), (0.46 * s, 0.7 * s), (0.34 * s, 0.86 * s), (0.42 * s, 1.0 * s)], lambda *_: shade, sides=sides, top=False)
    part.lathe(x, y, z + 0.9 * s, [(0.4 * s, 0), (0.1 * s, 0.1 * s if fill else 0.01)], lambda *_: fill or c.SOOT, sides=sides)


def jar(part, x, y, z, size=0.25, color=None):
    """A very simple pot, for shelves with many of them."""
    shade, s = part.pick(color or c.CLAY + [c.OCHRE, c.TEAL]), size
    part.lathe(x, y, z, [(0.3 * s, 0), (0.5 * s, 0.45 * s), (0.28 * s, 0.85 * s), (0.36 * s, s)], lambda *_: shade, sides=5)


def dolium(part, x, y, z, size=1.0, lid=True):
    """A very large storage jar."""
    shade, s = part.pick(c.CLAY), size
    part.lathe(x, y, z, [(0.25 * s, 0), (0.48 * s, 0.35 * s), (0.5 * s, 0.6 * s), (0.36 * s, 0.92 * s), (0.3 * s, 0.96 * s), (0.36 * s, 1.04 * s)], lambda *_: shade, sides=9, top=not lid)
    if lid:
        part.lathe(x, y, z + 1.04 * s, [(0.37 * s, 0), (0.34 * s, 0.06 * s), (0.07 * s, 0.08 * s), (0.06 * s, 0.15 * s)], c.WOOD[1], sides=8, smooth=False)


def sack(part, x, y, z, size=0.6, color=None, open_top=None):
    """A sack that stands. open_top is the color of the grain or flour in it."""
    s, r = size, part.rng
    shade = part.pick(color or c.SACK)
    neck = [(0.3 * s, 0.82 * s), (0.34 * s, 0.9 * s)] if open_top else [(0.1 * s, 0.86 * s), (0.17 * s, 1.02 * s)]
    part.lathe(x, y, z, [(0.32 * s, 0), (0.42 * s, 0.22 * s), (0.38 * s, 0.6 * s), *neck], lambda *_: shade, sides=8, wobble=0.07, spin=r.uniform(0, 1), top=not open_top)
    if open_top:
        part.lathe(x, y, z + 0.82 * s, [(0.31 * s, 0), (0.08 * s, 0.13 * s)], lambda *_: open_top, sides=8)


def sack_pile(part, x, y, z, across=3, rows=2, size=0.75, turn=0.0):
    """Sacks that lie on each other."""
    with part.placed(x, y, z, turn=turn):
        for row in range(rows):
            for i in range(across - row):
                px = (i - (across - row - 1) / 2) * size * 0.62
                shade = part.pick(c.SACK)
                with part.placed(px, part.rng.uniform(-0.04, 0.04), row * size * 0.32, turn=90 + part.rng.uniform(-8, 8)):
                    half = size / 2
                    rings = []
                    for t, k in ((-1, 0.45), (-0.7, 0.95), (0.7, 1.0), (1, 0.4)):
                        ring = [(-t * half, math.cos(a) * size * 0.31 * k, size * 0.19 + math.sin(a) * size * 0.2 * k) for a in (math.tau * n / 7 for n in range(7))]
                        rings.append(ring[::-1])
                    part.loft(rings, lambda *_, shade=shade: shade, bottom=True)


def basket(part, x, y, z, size=0.5, fill=None, count=7):
    """A basket with round things in it, such as fruit or bread."""
    s = size
    part.lathe(x, y, z, [(0.36 * s, 0), (0.46 * s, 0.4 * s), (0.5 * s, 0.42 * s), (0.49 * s, 0.5 * s)], c.STRAW[1], sides=9, smooth=False, top=False)
    base = fill if isinstance(fill, tuple) else (fill or c.FRUIT)[0]
    part.lathe(x, y, z + 0.4 * s, [(0.47 * s, 0), (0.12 * s, 0.1 * s)], lambda *_: tuple(v * 0.8 for v in base), sides=9)
    for i in range(count):
        a, d = i * 2.4, 0.33 * s * math.sqrt(i / count)
        part.lump(x + math.cos(a) * d, y + math.sin(a) * d, z + 0.41 * s, (0.23 * s, 0.23 * s, 0.2 * s), part.pick(fill or c.FRUIT), sides=5, rough=0.05, smooth=True)


def crate(part, x, y, z, size=0.6, turn=0.0, height=None, fill=None):
    """A wooden box with corner posts. With fill it is open and holds goods."""
    s, h = size, height or size * 0.8
    with part.placed(x, y, z, turn=turn):
        part.box(0, 0, 0, s * 0.94, s * 0.94, h * 0.96, fill or c.PALE_WOOD, bevel=0.0)
        for px in (-1, 1):
            for py in (-1, 1):
                part.box(px * s * 0.45, py * s * 0.45, 0, s * 0.13, s * 0.13, h + 0.02, c.WOOD, bevel=0.0)
        for level in (0.12, 0.88):
            for py in (-1, 1):
                part.box(0, py * s * 0.47, h * level - 0.04, s * 0.8, 0.04, 0.09, c.WOOD, bevel=0.0, bottom=True)
                part.box(py * s * 0.47, 0, h * level - 0.04, 0.04, s * 0.8, 0.09, c.WOOD, bevel=0.0, bottom=True)


def barrel(part, x, y, z, size=0.9):
    r, h = size * 0.34, size
    part.lathe(x, y, z, [(r * 0.82, 0), (r, h * 0.3), (r, h * 0.7), (r * 0.82, h)], c.WOOD[1], sides=9)
    for level, k in ((0.12, 0.92), (0.82, 0.95)):
        part.lathe(x, y, z + h * level, [(r * k, 0), (r * (k + 0.03), 0.01), (r * (k + 0.03), 0.07), (r * k, 0.08)], c.IRON, sides=9, top=False)


def loaf(part, x, y, z, size=0.26):
    """The round Roman bread."""
    part.lathe(x, y, z, [(size * 0.45, 0), (size * 0.5, size * 0.12), (size * 0.36, size * 0.3), (size * 0.08, size * 0.34)], part.pick(c.BREAD), sides=8)


def log_pile(part, x, y, z, length=2.4, across=5, rows=3, radius=0.15, turn=0.0, stakes=True):
    """Logs in rows, with the cut ends to the sides."""
    with part.placed(x, y, z, turn=turn):
        for row in range(rows):
            for i in range(across - row):
                px = (i - (across - row - 1) / 2) * radius * 2.05
                shift, size = part.rng.uniform(-0.12, 0.12), radius * part.rng.uniform(0.88, 1.04)
                part.rod((px, -length / 2 + shift, radius + row * radius * 1.78), (px, length / 2 + shift, radius + row * radius * 1.78), size, c.BARK, sides=7, end_color=c.PALE_WOOD)
        if stakes:
            for sx in (-1, 1):
                for sy in (-0.3, 0.3):
                    part.box(sx * (across * radius + 0.1), sy * length, 0, 0.1, 0.1, rows * radius * 1.9, c.WOOD, bevel=0.0)


def plank_pile(part, x, y, z, length=2.6, width=0.9, rows=4, turn=0.0):
    with part.placed(x, y, z, turn=turn):
        for sy in (-0.35, 0.35):
            part.box(0, sy * length, 0, width, 0.1, 0.1, c.DARK_WOOD, bevel=0.0)
        for row in range(rows):
            for i in range(3):
                px = (i - 1) * width / 3
                part.box(px, part.rng.uniform(-0.07, 0.07), 0.1 + row * 0.085, width / 3 - 0.02, length, 0.07, c.PALE_WOOD, bevel=0.0)


def tool(part, x, y, z, kind, turn=0.0, tilt=12.0, length=1.2):
    """A tool that leans to the back: axe, pick, hammer, shovel, hoe, rake or broom."""
    with part.placed(x, y, z, turn=turn, tilt=-tilt):
        part.beam((0, 0, 0), (0, 0, length), 0.045, 0.045, c.PALE_WOOD, up=(0, 1, 0))
        top = length - 0.05
        if kind == "axe":
            part.box(0.09, 0, top - 0.16, 0.2, 0.04, 0.17, c.IRON, bevel=0.0, bottom=True)
        elif kind == "pick":
            part.bar([(-0.34, 0, top - 0.13), (-0.16, 0, top - 0.03), (0, 0, top), (0.16, 0, top - 0.03), (0.34, 0, top - 0.13)], [(0.02, 0.05), (0.05, 0.05), (0.06, 0.05), (0.05, 0.05), (0.02, 0.05)], c.IRON, up=(0, 1, 0))
        elif kind == "hammer":
            part.box(0, 0, top - 0.12, 0.28, 0.12, 0.13, c.IRON, bevel=0.0, bottom=True)
        elif kind in ("shovel", "hoe"):
            part.box(0, -0.02, top - 0.05, 0.22, 0.035, 0.3, c.IRON, bevel=0.0, bottom=True)
        else:
            for i in range(5):
                part.beam((0, 0, top), ((i - 2) * 0.08, 0, top + 0.28), 0.035, 0.03, c.STRAW if kind == "broom" else c.WOOD, up=(0, 1, 0))


def bush(part, x, y, z, size=0.7, color=None, tall=1.0):
    for i in range(3):
        a = i * 2.1 + part.rng.uniform(0, 1)
        d = size * (0.0 if i == 0 else 0.3)
        k = size * (1.0 if i == 0 else 0.66)
        part.lump(x + math.cos(a) * d, y + math.sin(a) * d, z, (k, k, k * 0.95 * tall), color or c.LEAF, sides=6, smooth=False, rough=0.16, vary=0.08)


def potted(part, x, y, z, size=0.5, tall=1.3):
    """A clay pot with a green plant."""
    pot(part, x, y, z, size)
    part.lump(x, y, z + size * 0.85, (size * 1.15, size * 1.15, size * tall), c.LEAF, sides=7, rough=0.2, vary=0.09)


def cypress(part, x, y, z, tall=4.2, wide=0.95):
    part.rod((x, y, z), (x, y, z + tall * 0.18), 0.09, c.BARK, sides=6)
    w = wide / 2
    part.lathe(x, y, z + tall * 0.1, [(w * 0.5, 0), (w, tall * 0.18), (w * 0.86, tall * 0.42), (w * 0.52, tall * 0.68), (0.03, tall * 0.9)], c.LEAF[3], sides=8, wobble=0.13, smooth=False)


def vine(part, points, z, leaves=16, spread=0.35, grapes=True):
    """Leaves on a pergola, along a list of (x, y)."""
    r = part.rng
    for i in range(leaves):
        t = i / max(1, leaves - 1) * (len(points) - 1)
        n = min(int(t), len(points) - 2)
        a, b, k = points[n], points[n + 1], t - n
        x, y = a[0] + (b[0] - a[0]) * k, a[1] + (b[1] - a[1]) * k
        size = r.uniform(0.38, 0.6)
        part.lump(x + r.uniform(-spread, spread), y + r.uniform(-spread, spread), z + r.uniform(-0.1, 0.06), (size, size, size * 0.42), c.LEAF, sides=5, rough=0.25, vary=0.09)
        if grapes and i % 4 == 1:
            part.lathe(x, y, z - 0.3, [(0.02, 0), (0.08, 0.12), (0.09, 0.24)], c.FRUIT[2], sides=5, top=False)


def awning(part, x0, x1, y0, y1, z0, z1, colors, stripes=8, sag=0.12, valance=0.22, rows=3):
    """Striped cloth from the high back line (y1, z1) to the low front line (y0, z0)."""
    grid = []
    for r in range(rows + 1):
        t = r / rows
        dip = math.sin(math.pi * t) * sag
        grid.append([(x0 + (x1 - x0) * i / stripes, y0 + (y1 - y0) * t, z0 + (z1 - z0) * t - dip) for i in range(stripes + 1)])
    tones = [part.pick(colors[i % len(colors)], 0.02) for i in range(stripes)]
    part.sheet(grid, lambda r, i: tones[i])
    wide = (x1 - x0) / stripes
    for i in range(stripes):
        a, b = x0 + wide * i, x0 + wide * (i + 1)
        points = [(a, y0, z0), (a, y0, z0 - valance * 0.7), ((a + b) / 2, y0 - 0.02, z0 - valance), (b, y0, z0 - valance * 0.7), (b, y0, z0)]
        part.face(points, tones[i])
        part.face([(p[0], p[1] + 0.02, p[2]) for p in points][::-1], tuple(v * 0.85 for v in tones[i]))


def pennant(part, x, y, z, w=0.6, h=1.3, color=c.RED, trim=c.YELLOW):
    """A hanging cloth with a pointed end, seen from the front and the back."""
    for shade, k, lift in ((trim, 1.0, 0.0), (color, 0.8, 0.012)):
        points = [(x - w / 2 * k, 0, z - (1 - k) * h * 0.3), (x - w / 2 * k, 0, z - h * 0.8), (x, 0, z - h * (0.86 + 0.14 * k)), (x + w / 2 * k, 0, z - h * 0.8), (x + w / 2 * k, 0, z - (1 - k) * h * 0.3)]
        part.face([(p[0], y - lift, p[2]) for p in points], shade)
        part.face([(p[0], y + 0.015 + lift, p[2]) for p in points][::-1], shade)
