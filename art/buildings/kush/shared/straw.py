"""Straw: round roofs in thick layers, walls of bent sticks, and the shade that stands on posts."""

import math

from . import palette as e


def dome(part, x, y, z, r, rise, eave=0.4, layers=6, points=26, bulge=0.45, bands=0, tip=None, under=True, colors=None, flat=0.12):
    """A round roof. bulge 0 is a cone, and 1 is a beehive. bands are ropes around it, and tip is `sun` or `knot`.

    z is the top of the wall. The straw hangs `eave` metres over it and a little down.
    """
    rng, colors = part.rng, colors or e.THATCH
    wide, drop = r + eave, eave * (0.8 - bulge * 0.35)

    def out(t):
        line = 1 - t
        arch = math.sqrt(max(0.0, 1 - t * t))
        return max(flat, wide * (line * (1 - bulge) + arch * bulge))

    def up(t):
        return z - drop + (rise + drop) * t

    def ring(t, more=0.0, ragged=0.0, lower=0.0):
        size, result = out(t) + more, []
        for i in range(points):
            a, fall = math.tau * i / points, rng.uniform(-ragged, ragged)
            k = size * (1 + fall * 0.25)
            result.append((x + math.cos(a) * k, y + math.sin(a) * k, up(t) - lower + fall))
        return result

    if under:
        # The under side is dark straw, and people under the eave see it.
        rows = [[(x + math.cos(-math.tau * i / 12) * k, y + math.sin(-math.tau * i / 12) * k, h) for i in range(12)] for k, h in ((out(0) - 0.05, up(0) - 0.01), (out(0.5) - 0.12, up(0.5) - 0.12))]
        part.loft(rows, e.OLD_THATCH[2], smooth=False)
    for n in range(layers):
        a, b = n / layers, min(1.0, (n + 1.2) / layers)
        shades = [part.pick(colors, 0.05) for _ in range(points)]
        rings = [ring(a, -0.08, 0, 0.0), ring(a, 0.05, 0.05, 0.05), ring(a + 0.045, 0.07, 0.015, -0.03), ring(b, 0.0, 0.0, -0.02)]
        tone = (0.62, 0.88, 1.0)
        part.loft(rings, lambda k, s, tone=tone, shades=shades: tuple(tone[min(k, 2)] * v for v in shades[s]), top=n == layers - 1, crease={1, 2})
    for n in range(bands):
        t = (n + 0.62) / layers
        band(part, x, y, up(t), out(t) + 0.1, size=0.06, sides=points)
    top = z + rise
    if tip == "sun":
        part.lathe(x, y, top - 0.05, [(0.2, 0), (0.22, 0.1), (0.1, 0.22)], e.ROPE, sides=8, smooth=False)
        part.rod((x, y - 0.05, top + 0.4), (x, y + 0.05, top + 0.4), 0.27, e.GOLD, sides=12)
        part.rod((x, y - 0.07, top + 0.4), (x, y + 0.07, top + 0.4), 0.17, e.RED, sides=10)
    elif tip == "knot":
        part.lathe(x, y, top - 0.06, [(flat + 0.05, 0), (flat * 0.7 + 0.04, 0.12), (flat * 0.6 + 0.02, 0.18), (flat + 0.06, 0.4), (0.03, 0.46)], lambda k, _s: e.ROPE if k == 1 else colors[1], sides=8, smooth=False)


def band(part, x, y, z, r, color=e.ROPE, size=0.045, sides=14):
    """A rope around a round thing."""
    part.lathe(x, y, z, [(r - size, -size), (r + size * 0.6, -size * 0.6), (r + size * 0.6, size * 0.8), (r - size, size)], lambda *_: color, sides=sides, top=False, smooth=False)


def withies(part, x, y, r, h, gate=None, rows=3, sticks=26, color=None, inner=e.OLD_THATCH, thick=0.12, turn=-90.0, z=0.02):
    """A round wall of straw between bent sticks. gate is the width of the door, which looks to `turn` (degrees)."""
    half = (gate / 2 / r) if gate else 0.0
    start = math.radians(turn) + half
    span = math.tau - half * 2
    points = [(math.cos(start + span * i / sticks), math.sin(start + span * i / sticks)) for i in range(sticks + 1)]
    if not gate:
        points = points[:-1]
    levels = [z + (h - z) * i / 3 for i in range(4)]
    tones = [part.pick(color or e.THATCH, 0.04) for _ in points]
    shade = lambda k, s: tuple(v * (0.86 + 0.05 * k) for v in tones[s % len(tones)])  # noqa: E731
    part.loft([[(x + a * r, y + b * r, level) for a, b in points] for level in levels], shade, closed=not gate, top=False)
    with part.indoors():
        near = r - thick
        part.loft([[(x + a * near, y + b * near, level) for a, b in reversed(points)] for level in (z, h * 0.5, h)], inner, closed=not gate, top=False)
        ring = points + ([points[0]] if not gate else [])
        for (a, b), (c, d) in zip(ring, ring[1:]):
            part.face([(x + a * r, y + b * r, h), (x + c * r, y + d * r, h), (x + c * near, y + d * near, h), (x + a * near, y + b * near, h)], e.CUT)
    for i in range(1 if gate else 0, len(points) - (1 if gate else 0), 2):
        a, b = points[i]
        part.beam((x + a * (r + 0.02), y + b * (r + 0.02), 0), (x + a * (r + 0.02), y + b * (r + 0.02), h - 0.01), 0.05, 0.05, e.STICKS, ends=False)
    for n in range(rows):
        level = z + (h - z) * (n + 0.6) / rows
        part.bar([(x + a * (r + 0.045), y + b * (r + 0.045), level) for a, b in points], (0.035, 0.07), e.ROPE, closed=not gate, up=(0, 0, 1))
    if gate:
        for a, b in (points[0], points[-1]):
            part.rod((x + a * (r - 0.05), y + b * (r - 0.05), 0), (x + a * (r - 0.05), y + b * (r - 0.05), h + 0.02), 0.075, e.ACACIA, sides=6)


def shade(body, roof, x, y, r, h=2.15, rise=1.0, posts=5, turn=20.0, layers=4, points=22, tip="knot", eave=0.35, z=0.0):
    """A round straw roof on forked posts. The posts belong to the body, and the game can hide the straw."""
    for i in range(posts):
        a = math.radians(turn) + math.tau * i / posts
        px, py = x + math.cos(a) * r * 0.9, y + math.sin(a) * r * 0.9
        body.rod((px, py, z), (px + body.rng.uniform(-0.04, 0.04), py, h), 0.07, e.ACACIA, sides=6, radius_b=0.055)
        for side in (-1, 1):
            body.rod((px, py, h - 0.22), (px - math.sin(a) * 0.17 * side, py + math.cos(a) * 0.17 * side, h + 0.02), 0.04, e.ACACIA, sides=5)
    dome(roof, x, y, h + 0.06, r, rise, eave, layers=layers, points=points, bulge=0.3, tip=tip)
    band(roof, x, y, h + 0.02, r * 0.9 + 0.02, e.ACACIA[0], 0.06, sides=posts * 3)


def ribs(part, x, y, z, r, rise, count=12, rings=3, bulge=0.45):
    """The bent sticks of a round roof before the straw comes. z and r are the top of the wall or the posts that carry them."""

    def at(t, a):
        k = r * ((1 - t) * (1 - bulge) + math.sqrt(max(0.0, 1 - t * t)) * bulge)
        return (x + math.cos(a) * max(k, 0.06), y + math.sin(a) * max(k, 0.06), z + rise * t)

    for i in range(count):
        a = math.tau * i / count
        part.bar([at(t, a) for t in (0.0, 0.35, 0.7, 0.97)], 0.034, e.STICKS, sides=3)
    for n in range(rings):
        part.bar([at(n * 0.32, math.tau * i / count) for i in range(count)], (0.04, 0.06), e.ROPE, closed=True, up=(0, 0, 1))


def screen(part, points, h=1.3, z=0.0, color=None):
    """A fence of straw mats between sticks, along a list of (x, y)."""
    for (x0, y0), (x1, y1) in zip(points, points[1:]):
        length = math.dist((x0, y0), (x1, y1))
        with part.along((x0, y0), (x1, y1), z):
            count = max(1, round(length / 0.42))
            for i in range(count):
                w = length / count
                part.box(w * (i + 0.5), 0, 0, w - 0.006, 0.07, h + part.rng.uniform(-0.07, 0.07), color or e.THATCH, bevel=0.0)
            for level in (0.3, 0.72):
                part.box(length / 2, 0, h * level, length, 0.13, 0.05, e.ROPE, bevel=0.0, bottom=True)
            part.rod((0, 0, 0), (0, 0, h + 0.16), 0.05, e.ACACIA, sides=5)
    x, y = points[-1]
    part.rod((x, y, z), (x, y, z + h + 0.16), 0.05, e.ACACIA, sides=5)
