"""The granary: bins of clay on stones, each with a hat of straw that keeps out the rain, and large jars in the shade.

The jars are Meroitic. The bins follow later ones of the Sudan, because no dig shows a whole granary: that is our choice.
"""

import math

from shared import goods, ground, palette as e, plants, straw, walls

F = 0.03
# x, y, radius, height of the wall, the way to its hatch, the grain
BINS = [(-4.1, 2.5, 1.35, 2.25, 25, e.SORGHUM), (-0.7, 3.4, 1.5, 2.5, 5, e.MILLET), (2.9, 2.9, 1.3, 2.15, -20, e.SORGHUM), (-4.7, -1.4, 1.15, 2.05, 60, e.MILLET)]
FENCE = [(-1.25, -5.2), (-4.4, -4.6), (-6.35, -2.4), (-6.5, 1.6), (-5.5, 4.5), (-2.6, 5.6), (1.6, 5.7), (4.7, 4.9), (6.3, 2.2), (6.4, -1.6), (4.7, -4.3), (1.25, -5.2)]
SHADE = (4.0, -1.6, 1.75)
UP = 0.42  # the floor of a bin


def build(m):
    b = m.body
    ground.yard(b, [(p[0] * 0.98, p[1] * 0.98) for p in reversed(FENCE)], F, soft=0)
    ground.yard(b, [(-1.3, -5.0), (-1.8, -6.1), (0, -6.6), (1.8, -6.1), (1.3, -5.0)], 0.022)
    straw.screen(b, FENCE, 1.25)
    _gate(b)
    for n, (x, y, r, h, turn, grain) in enumerate(BINS):
        _bin(b, x, y, r, h, turn, plain=False)
        straw.dome(m.roof, x, y, h + 0.05, r, 1.35 + r * 0.3, eave=0.32, layers=4, points=22, bulge=0.22, tip="knot")
        m.interior.lathe(x, y, h - 0.4, [(r * 0.82, 0), (r * 0.5, 0.14), (r * 0.1, 0.27)], grain, sides=12, wobble=0.03)
        goods.pot(m.interior, x + r * 0.3, y - r * 0.2, h - 0.27, 0.26, black=False)
    _shade(m)
    _floor(b)
    m.marker("Door", 0, -6.2, 0)
    m.work((-0.85, 1.0, F, 180), (3.25, -1.9, F, 90), (-3.0, 0.35, F, 210), (-1.2, -2.35, F, 48))
    m.marker("Store", 1.5, 0.3, F)
    _site(m.stages)


def _gate(b):
    """Two posts and a beam, with the horns of the best ox of the city."""
    for s in (-1, 1):
        b.rod((s * 1.2, -5.2, 0), (s * 1.17, -5.2, 2.5), 0.11, e.ACACIA, sides=7, radius_b=0.09)
        b.lathe(s * 1.19, -5.2, 1.1, [(0.125, 0), (0.13, 0.02), (0.13, 0.32), (0.12, 0.34)], e.HEMATITE, sides=7, top=False, smooth=False)
    b.rod((-1.6, -5.2, 2.42), (1.6, -5.2, 2.42), 0.09, e.ACACIA, sides=7)
    b.box(0, -5.32, 2.24, 0.24, 0.16, 0.42, e.HORN, bevel=0.03, taper=0.8, bottom=True)
    for s in (-1, 1):
        b.bar([(s * 0.08, -5.32, 2.6), (s * 0.34, -5.32, 2.64), (s * 0.5, -5.32, 2.76), (s * 0.56, -5.32, 2.93), (s * 0.55, -5.32, 3.15)], [0.055, 0.049, 0.041, 0.03, 0.01], e.HORN)
        b.box(s * 0.05, -5.41, 2.5, 0.05, 0.03, 0.05, e.BLACK, bevel=0.0, bottom=True)


def _bin(part, x, y, r, h, turn, share=1.0, plain=True):
    """One bin. The floor of trunks lies on stones, so no mouse and no water comes in."""
    with part.placed(x, y, 0, turn=turn):
        for i in range(6):
            a = math.tau * i / 6 + 0.5
            part.lathe(math.cos(a) * r * 0.76, math.sin(a) * r * 0.76, 0, [(0.23, 0), (0.17, 0.2), (0.27, 0.27)], e.BLACK_STONE if i % 2 else e.DARK_SANDSTONE, sides=7, smooth=False)
        part.lathe(0, 0, 0.26, [(r * 1.04, 0), (r * 1.06, 0.03), (r * 1.06, 0.13), (r, 0.16)], e.ACACIA, sides=14, smooth=False, bottom=True)
        tall = UP + (h - UP) * share
        line = lambda z: r * (0.9 + 0.13 * math.sin(math.pi * min(1, (z - UP) / (h - UP) * 0.8 + 0.1)))  # noqa: E731
        levels = [UP + (tall - UP) * i / 5 for i in range(6)]
        shades = [e.MUD, e.MUD_PALE, e.MUD, e.MUD_PALE, e.MUD]
        part.lathe(0, 0, 0, [(line(z), z) for z in levels], lambda i, _s: part.pick(e.MUD_BRICKS if plain else shades[min(i, 4)], 0.02), sides=16, top=False, smooth=not plain)
        rim = line(tall)
        part.lathe(0, 0, 0, [(rim, tall), (rim - 0.16, tall + 0.001), (r * 0.8, UP + 0.05)], e.CUT, sides=16, smooth=False)
        if plain:
            return
        # Lines and a row of diamonds, painted with the fingers on wet clay.
        z = UP + (h - UP) * 0.7
        for level, tone in ((z - 0.24, e.WHITE), (z + 0.24, e.HEMATITE)):
            straw.band(part, 0, 0, level, line(level) + 0.004, tone, 0.035, sides=16)
        for i in range(16):
            a = math.tau * (i + 0.5) / 16
            with part.placed(math.cos(a) * (line(z) * 0.985 + 0.004), math.sin(a) * (line(z) * 0.985 + 0.004), 0, turn=math.degrees(a) + 90):
                walls.diamond(part, 0, z, 0.12, e.WHITE if i % 2 else e.HEMATITE)
        # The hatch, where the grain comes out.
        part.box(0, -line(1.0) + 0.06, UP + 0.16, 0.66, 0.24, 0.66, e.HEMATITE, bevel=0.03, bottom=True)
        part.box(0, -line(1.0) - 0.05, UP + 0.24, 0.46, 0.1, 0.5, e.WOOD, bevel=0.0, bottom=True)
        part.box(0, -line(1.0) - 0.11, UP + 0.44, 0.56, 0.07, 0.07, e.ACACIA, bevel=0.0, bottom=True)


def _shade(m):
    x, y, r = SHADE
    b = m.body
    straw.shade(b, m.roof, x, y, r, h=2.15, rise=1.25, posts=6, turn=0, layers=4, points=22)
    for k, (dx, dy, s) in enumerate(((0.68, 0.62, 1.12), (0.92, -0.5, 1.0), (-0.38, 1.12, 0.95))):
        goods.big_jar(b, x + dx, y + dy, F, s, lid=k != 1)
    # The person who counts sits here, with a cup for each load.
    i = m.interior
    goods.mat(i, x - 0.7, y - 0.35, F, 0.9, 1.1, border=e.BLUE)
    goods.table(i, x + 0.05, y - 0.5, F, 0.4, 0.8, 0.36)
    for k in range(3):
        goods.cup(i, x + 0.05, y - 0.75 + k * 0.25, F + 0.36, 0.17, fill=(e.SORGHUM[0], e.MILLET[0], None)[k])


def _floor(b):
    ground.ladder(b, (-2.05, 1.05, F), (-1.3, 1.95, 2.3))
    goods.mat(b, -0.35, -2.7, F, 2.3, 1.7, border=e.HEMATITE)
    goods.heap(b, -0.75, -2.75, F + 0.02, 1.15, e.SORGHUM)
    goods.heap(b, 0.35, -2.55, F + 0.02, 0.8, e.MILLET)
    for x, y, tone in ((1.55, -3.6, e.SORGHUM), (2.1, -3.95, e.MILLET), (-2.75, -3.6, e.SORGHUM), (1.2, 1.35, e.MILLET)):
        goods.basket(b, x, y, F, 0.55, fill=tone)
    # Bundles of sorghum lean on the fence.
    for x, y in ((5.82, 0.6), (5.78, 1.35), (5.62, 2.1)):
        for k in range(6):
            a = k * 2.4
            foot, head = (x + math.cos(a) * 0.13, y + math.sin(a) * 0.13, F), (x + 0.3 + math.cos(a) * 0.2, y + 0.12 + math.sin(a) * 0.2, 1.12 + (k % 3) * 0.09)
            b.beam(foot, head, 0.05, 0.05, e.DRY_GRASS, ends=False)
            b.lathe(*head, [(0.03, -0.05), (0.09, 0.06), (0.07, 0.2), (0.02, 0.28)], e.SORGHUM, sides=5)
        b.lathe(x + 0.15, y + 0.06, 0.5, [(0.19, 0), (0.2, 0.02), (0.2, 0.08), (0.19, 0.1)], e.ROPE, sides=7, smooth=False)
    goods.jar(b, -5.35, 0.65, F, 0.9)
    goods.jar(b, -5.65, 0.05, F, 0.75, painted=True)
    for x, y in ((-6.7, -0.4), (2.9, 5.65), (6.7, 0.4), (-4.9, -4.5)):
        plants.grass(b, x, y, 0, 0.6)


def _site(parts):
    one, two, three = parts
    ground.round_yard(one, 0, 0, 6.7, 0.03, squash=0.88, count=14, soft=1)
    ground.pegs(one, FENCE[::2])
    ground.drying(one, 0.8, -1.6, 6, 4)
    ground.pit(one, -3.0, -1.6)
    for part, share in ((one, 0), (two, 0.5), (three, 1.0)):
        if share:
            ground.round_yard(part, 0, 0, 6.7, 0.03, squash=0.88, count=14, soft=1)
        for x, y, r, h, turn, _ in BINS:
            if share:
                _bin(part, x, y, r, h, turn, share)
            else:
                for i in range(6):
                    a = math.tau * i / 6 + 0.5
                    part.lathe(x + math.cos(a) * r * 0.76, y + math.sin(a) * r * 0.76, 0, [(0.23, 0), (0.17, 0.2), (0.27, 0.27)], e.DARK_SANDSTONE, sides=7, smooth=False)
    x, y, r = SHADE
    ground.stack(two, 1.0, -2.6)
    straw.screen(two, FENCE[1:5], 1.25)
    straw.screen(three, FENCE[1:9], 1.25)
    for x, y, r, h, *_ in BINS:
        straw.ribs(three, x, y, h, r - 0.1, 1.3 + r * 0.3, count=8, rings=2, bulge=0.22)
