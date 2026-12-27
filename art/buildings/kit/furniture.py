"""Floors, furniture, fires and columns."""

import math

from . import palette as c
from .mesh import EARTH, OPEN, STONE


def paving(part, x0, y0, x1, y1, z, size=0.6, colors=None, check=None, border=None, gap=0.0, made=STONE):
    """A floor of square tiles. check holds two color lists that alternate. A floor of clay is `made` of EARTH."""
    nx, ny = max(1, round((x1 - x0) / size)), max(1, round((y1 - y0) / size))
    dx, dy = (x1 - x0) / nx, (y1 - y0) / ny
    for i in range(nx):
        for j in range(ny):
            pick = colors or c.STONE
            if check:
                pick = check[(i + j) % 2]
            if border and (i in (0, nx - 1) or j in (0, ny - 1)):
                pick = border
            a, b = x0 + dx * i + gap, y0 + dy * j + gap
            with part.floor_of(made):
                part.face([(a, b, z), (x0 + dx * (i + 1) - gap, b, z), (x0 + dx * (i + 1) - gap, y0 + dy * (j + 1) - gap, z), (a, y0 + dy * (j + 1) - gap, z)], part.pick(pick, 0.045))


def boards(part, x0, y0, x1, y1, z, width=0.35, color=None):
    """A wooden floor. The boards follow y, in two pieces of different length."""
    count = max(1, round((x1 - x0) / width))
    for i in range(count):
        a, b = x0 + (x1 - x0) * i / count, x0 + (x1 - x0) * (i + 1) / count
        cut = y0 + (y1 - y0) * part.rng.uniform(0.3, 0.7)
        for low, high in ((y0, cut), (cut, y1)):
            part.face([(a, low, z), (b, low, z), (b, high, z), (a, high, z)], part.pick(color or c.WOOD, 0.08))


def _soft(points, times=2):
    """Rounds a polygon: each pass cuts its corners."""
    for _ in range(times):
        cut = []
        for a, b in zip(points, points[1:] + points[:1]):
            cut += [tuple(p + (q - p) * k for p, q in zip(a, b)) for k in (0.22, 0.78)]
        points = cut
    return points


def ground(part, points, z=0.02, color=None, rings=3, soft=2, floor=None, made=EARTH, own=False):
    """Beaten earth. In a room, or with soft=0 inside the walls of a yard, it is a floor and ends exactly at the points.

    Under the open sky it is a yard: only its form goes into the file, with some stones at its edge. The game draws the
    trodden earth there, because a plate would look like paper on uneven land. `floor` says it when the usual answer is wrong.
    With `own`, the yard keeps its color, because it is no earth.
    """
    r, rough = part.rng, 0.03 if soft else 0.0
    made = OPEN if made == EARTH and not part.inside else made
    is_floor = part.inside or z > 0.1 or (soft == 0 and not part.site) if floor is None else floor
    points = [tuple(p) for p in _soft(points, soft)]
    x, y = sum(p[0] for p in points) / len(points), sum(p[1] for p in points) / len(points)
    tone = part.pick(color or c.EARTH, 0.0)
    before = None
    for ring in range(rings, -1, -1):
        k = ring / rings
        edge = ring == rings and soft
        now = [(x + (p[0] - x) * k * r.uniform(1 - rough, 1 + rough), y + (p[1] - y) * k * r.uniform(1 - rough, 1 + rough), 0.004 if edge else z) for p in points]
        if before is None and not is_floor:
            part.yard(now, tone if own else None)
        if before:
            for i in range(len(points)):
                j = (i + 1) % len(points)
                shade = part.pick(tone, 0.006)
                if is_floor:
                    with part.floor_of(made):
                        part.face([before[i], before[j], now[j], now[i]] if ring else [before[i], before[j], (x, y, z)], shade)
        before = now
    for _ in range(len(points) // 2 if soft else 0):
        p, k, size = r.choice(points), r.uniform(0.5, 1.02), r.uniform(0.09, 0.2)
        part.lump(x + (p[0] - x) * k, y + (p[1] - y) * k, 0, (size, size, size * 0.6), c.STONE, sides=5, small=True)


def rug(part, x, y, z, w, d, color=c.RED, trim=c.YELLOW, inner=c.TEAL):
    for i, (shade, k) in enumerate(((color, 0.0), (trim, 0.12), (color, 0.18), (inner, 0.34))):
        a, b, h = w / 2 - k, d / 2 - k, z + 0.012 + i * 0.006
        if a > 0.05 and b > 0.05:
            part.face([(x - a, y - b, h), (x + a, y - b, h), (x + a, y + b, h), (x - a, y + b, h)], part.pick(shade, 0.02))


def table(part, x, y, z, w=1.5, d=0.8, h=0.75, turn=0.0, color=None, stone=False):
    with part.placed(x, y, z, turn=turn):
        color = color or (c.MARBLE if stone else c.WOOD)
        part.box(0, 0, h - 0.07, w, d, 0.07, color, bevel=0.025, bottom=True)
        for sx in (-1, 1):
            if stone:
                part.box(sx * w * 0.34, 0, 0, 0.14, d * 0.8, h - 0.07, color, bevel=0.03)
                continue
            for sy in (-1, 1):
                part.box(sx * (w / 2 - 0.1), sy * (d / 2 - 0.1), 0, 0.09, 0.09, h - 0.07, c.DARK_WOOD, bevel=0.0)
            part.box(sx * (w / 2 - 0.1), 0, h * 0.3, 0.05, d - 0.2, 0.06, c.DARK_WOOD, bevel=0.0, bottom=True)


def bench(part, x, y, z, w=1.3, d=0.34, h=0.45, turn=0.0, color=None):
    with part.placed(x, y, z, turn=turn):
        part.box(0, 0, h - 0.06, w, d, 0.06, color or c.WOOD, bevel=0.025, bottom=True)
        for side in (-1, 1):
            part.box(side * w * 0.38, 0, 0, 0.08, d * 0.8, h - 0.06, c.DARK_WOOD, bevel=0.0)


def stool(part, x, y, z, size=0.36, h=0.42):
    part.lathe(x, y, z + h - 0.07, [(size / 2, 0), (size / 2 + 0.02, 0.04), (size / 2 - 0.02, 0.07)], c.WOOD[0], sides=8, bottom=True, smooth=False)
    for i in range(3):
        a = i * math.tau / 3
        part.beam((x + math.cos(a) * size * 0.45, y + math.sin(a) * size * 0.45, z), (x + math.cos(a) * size * 0.25, y + math.sin(a) * size * 0.25, z + h - 0.05), 0.05, 0.05, c.DARK_WOOD, ends=False)


def bed(part, x, y, z, turn=0.0, blanket=c.RED, w=1.0, length=1.95, rich=False):
    """A bed with its head at +y."""
    with part.placed(x, y, z, turn=turn):
        wood = c.DARK_WOOD if rich else c.WOOD
        for sx in (-1, 1):
            for sy in (-1, 1):
                part.box(sx * (w / 2 - 0.05), sy * (length / 2 - 0.05), 0, 0.1, 0.1, 0.52 if sy < 0 else 0.92, wood, bevel=0.0)
        part.box(0, 0, 0.24, w - 0.04, length - 0.1, 0.12, wood, bevel=0.0, bottom=True)
        part.box(0, length / 2 - 0.05, 0.4, w - 0.12, 0.06, 0.45, wood, bevel=0.0)
        part.box(0, 0, 0.36, w - 0.1, length - 0.16, 0.14, c.LINEN, bevel=0.024)
        part.box(0, length / 2 - 0.32, 0.47, w * 0.66, 0.34, 0.14, c.WHITE, bevel=0.05)
        part.box(0, -length * 0.14, 0.42, w - 0.03, length * 0.62, 0.12, blanket, bevel=0.05)
        part.box(0, length * 0.13, 0.43, w - 0.02, 0.16, 0.128, c.YELLOW if rich else c.LINEN, bevel=0.0)


def straw_bed(part, x, y, z, turn=0.0, blanket=c.OCHRE):
    with part.placed(x, y, z, turn=turn):
        part.lump(0, 0, 0, (1.25, 2.35, 0.26), c.STRAW, sides=11, rough=0.1)
        part.box(0, -0.3, 0.12, 0.92, 1.1, 0.17, blanket, bevel=0.07, jitter=0.04)
        part.box(0, 0.62, 0.17, 0.5, 0.3, 0.15, c.LINEN, bevel=0.06)


def shelf(part, x, y, z, w=1.4, h=1.6, d=0.36, rows=3, goods=None, turn=0.0):
    """An open rack against a wall (its back is +y). goods(part, x, y, z) puts one thing on it."""
    with part.placed(x, y, z, turn=turn):
        for sx in (-1, 1):
            part.box(sx * (w / 2 - 0.03), 0, 0, 0.07, d, h, c.DARK_WOOD, bevel=0.0)
        for row in range(rows):
            level = 0.12 + (h - 0.2) * row / max(1, rows - 1) if rows > 1 else h * 0.5
            part.box(0, 0, level, w, d, 0.05, c.WOOD, bevel=0.0, bottom=True)
            if goods and row < rows - (h > 1.75):
                count = max(1, int(w / 0.36))
                for i in range(count):
                    goods(part, (i - (count - 1) / 2) * (w - 0.3) / max(1, count - 1), 0, level + 0.05)


def chest(part, x, y, z, w=0.9, turn=0.0, color=None):
    with part.placed(x, y, z, turn=turn):
        part.box(0, 0, 0, w, 0.5, 0.42, color or c.WOOD, bevel=0.0)
        part.box(0, 0, 0.42, w + 0.05, 0.55, 0.14, color or c.WOOD, bevel=0.06)
        for sx in (-0.3, 0.3):
            part.box(sx * w, -0.01, 0.0, 0.07, 0.56, 0.575, c.BRONZE, bevel=0.0)


def fire(part, x, y, z, size=0.5):
    """Burning wood. The game hides the flames while the fire is out: `burning` puts them into a part of their own."""
    for i in range(4):
        a = i * math.pi / 4 + 0.3
        dx, dy = math.cos(a) * size * 0.5, math.sin(a) * size * 0.5
        part.rod((x - dx, y - dy, z + 0.04), (x + dx, y + dy, z + 0.09), 0.045, c.SOOT, sides=5, end_color=c.EMBER)
    with part.burning(x, y, z + 0.06 + size * 0.35) as flame:
        for i, (h, w, shade) in enumerate(((0.75, 0.3, c.EMBER), (0.5, 0.24, c.YELLOW), (0.55, 0.22, c.EMBER))):
            a = i * 2.1
            flame.lathe(x + math.cos(a) * size * 0.14, y + math.sin(a) * size * 0.14, z + 0.06, [(w * size * 0.7, 0), (w * size, h * size * 0.3), (0.01, h * size)], shade, sides=5, smooth=False)


def hearth(part, x, y, z, radius=0.5, stones=9):
    """A ring of stones with a fire."""
    for i in range(stones):
        a = math.tau * i / stones
        part.lump(x + math.cos(a) * radius, y + math.sin(a) * radius, z - 0.02, (0.3, 0.3, 0.2), c.STONE, sides=5)
    part.lathe(x, y, z, [(radius * 0.85, 0.01), (radius * 0.3, 0.05)], c.SOOT, sides=9)
    fire(part, x, y, z + 0.04, radius * 0.9)


def column(part, x, y, z, h=3.0, r=0.2, color=None, base=c.DARK_RED, sides=10, leaves=False):
    """A round column that swells in the middle. base paints its low part, as in Pompeii."""
    shade = part.pick(color or c.MARBLE, 0.02)
    foot = r * 1.45
    part.box(x, y, z, foot * 2, foot * 2, r * 0.45, shade, bevel=0.0)
    split = h * 0.34 if base else h * 0.33
    cap = r * (2.0 if leaves else 0.95)
    profile = [(r * 1.32, r * 0.45), (r * 1.34, r * 0.7), (r * 1.04, r * 0.86), (r * 1.03, split), (r * 0.99, split), (r * 0.86, h - cap - r * 0.35)]
    dark = part.pick(base, 0.02) if base else shade
    part.lathe(x, y, z, profile, lambda ring, _: dark if 2 <= ring < 4 and base else shade, sides=sides, top=False)
    neck = h - cap - r * 0.35
    if leaves:
        part.lathe(x, y, z + neck, [(r * 0.87, 0), (r * 0.98, r * 0.1), (r * 0.9, r * 0.25), (r * 0.95, r * 1.2), (r * 1.3, r * 1.95)], shade, sides=sides, top=False)
        for row, (count, low, tall, lean) in enumerate(((8, 0.25, 0.85, 0.5), (4, 0.95, 1.0, 0.75))):
            for i in range(count):
                a = math.tau * (i + 0.5) / count
                with part.placed(x + math.cos(a) * r * 0.95, y + math.sin(a) * r * 0.95, z + neck + r * low, turn=math.degrees(a) + 90):
                    w, t = r * 0.32, r * tall
                    points = [(-w, 0, 0), (w, 0, 0), (w * 0.9, -r * 0.16, t * 0.65), (0, -r * lean, t), (-w * 0.9, -r * 0.16, t * 0.65)]
                    part.face(points, tuple(min(1, v * 1.03) for v in shade))
                    part.face([(p[0], p[1] + 0.02, p[2] - 0.01) for p in points][::-1], tuple(v * 0.8 for v in shade))
    else:
        part.lathe(x, y, z + neck, [(r * 0.88, 0), (r * 1.0, r * 0.12), (r * 0.9, r * 0.28), (r * 1.3, r * 0.85)], shade, sides=sides, top=False)
    part.box(x, y, z + h - r * 0.45, r * 2.8, r * 2.8, r * 0.45, shade, bevel=0.0, bottom=True)


def post(part, x, y, z, h, size=0.16, color=None, brace=0.0, stone=True):
    """A wooden post on a stone foot. brace adds two short diagonal beams along x."""
    if stone:
        part.box(x, y, z, size * 2, size * 2, 0.16, c.STONE, bevel=0.03)
    part.box(x, y, z + (0.14 if stone else 0), size, size, h - (0.14 if stone else 0), color or c.WOOD, bevel=0.025)
    for side in (-1, 1):
        if brace:
            part.beam((x, y, z + h - brace), (x + side * brace, y, z + h - 0.02), size * 0.6, size * 0.6, color or c.WOOD)


def lamp(part, x, y, z):
    """A bronze stand with an oil lamp. The game draws its flame."""
    part.lathe(x, y, z, [(0.17, 0), (0.05, 0.06), (0.02, 0.12), (0.018, 1.1), (0.12, 1.16), (0.13, 1.2)], c.BRONZE, sides=6)
    part.light(x, y, z + 1.2)


def ladder(part, foot, head, width=0.42, steps=7):
    for side in (-0.5, 0.5):
        shift = side * width
        part.beam((foot[0] + shift, foot[1], foot[2]), (head[0] + shift, head[1], head[2]), 0.06, 0.06, c.PALE_WOOD)
    for i in range(1, steps):
        t = i / steps
        p = [a + (b - a) * t for a, b in zip(foot, head)]
        part.beam((p[0] - width / 2, p[1], p[2]), (p[0] + width / 2, p[1], p[2]), 0.045, 0.045, c.WOOD, ends=False)


def steps(part, x, y, z, width, count, rise=0.2, run=0.32, color=None):
    """Stairs that go down to -y from the edge y, at the height z of the floor."""
    for i in range(count):
        height = z - rise * (i + 1) + (rise if count == 1 else 0)
        if height > 0.01:
            part.box(x, y - run * (i + 0.5), 0, width, run + 0.02, height, color or c.STONE, bevel=0.035)
