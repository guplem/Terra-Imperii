"""Round roofs of straw: a steep cone in a few thick layers, and the grass huts of the hunters."""

import math

from mathutils import Vector

from . import palette as p


def cone(part, x, y, z, r, rise, eave=0.5, layers=4, points=24, colors=None, top="pot"):
    """A steep pointed roof. z is the top of the wall. Each layer hangs over the next lower one with a ragged edge."""
    rng, colors = part.rng, colors or p.THATCH
    slope = rise / r
    wide, low = r + eave, z - eave * slope

    def ring(t, more=0.0, ragged=0.0, lift=0.0, count=points):
        out, up = wide * (1 - t) + more, low + (rise + eave * slope) * t + lift
        result = []
        for i in range(count):
            a, fall = math.tau * i / count, rng.uniform(-ragged, ragged)
            result.append((x + math.cos(a) * (out + fall * 0.4), y + math.sin(a) * (out + fall * 0.4), up + fall))
        return result

    under = [(math.cos(-math.tau * i / 12), math.sin(-math.tau * i / 12)) for i in range(12)]
    part.loft([[(x + a * k, y + b * k, h) for a, b in under] for k, h in ((wide - 0.06, low - 0.015), (wide * 0.5, low + (rise + eave * slope) * 0.5 - 0.16))], p.OLD_THATCH[2], smooth=False)
    for n in range(layers):
        a, b = n / layers, min(0.97, (n + 1.25) / layers)
        shades = [part.pick(colors, 0.055) for _ in range(points)]
        rings = [ring(a, -0.09, 0, 0.0), ring(a, 0.05, 0.06, -0.05), ring(a + 0.03, 0.09, 0.02, 0.06), ring(b, 0.03, 0.0, 0.0)]
        tone = (0.6, 0.86, 1.0)
        part.loft(rings, lambda k, s, tone=tone, shades=shades: tuple(tone[min(k, 2)] * v for v in shades[s]), smooth=False, top=n == layers - 1)
    tip = low + (rise + eave * slope) * 0.955
    part.lathe(x, y, tip, [(wide * 0.045, 0), (wide * 0.075 + 0.07, 0.01), (wide * 0.06 + 0.07, 0.09), (0.1, 0.24)], p.ROPE, sides=9, smooth=False)
    if top == "pot":
        # An old pot closes the tip, so the rain does not follow the pole.
        part.lathe(x, y, tip + 0.18, [(0.13, 0), (0.23, 0.1), (0.21, 0.24), (0.1, 0.33), (0.13, 0.4)], p.CLAY[0], sides=9)
        part.rod((x, y, tip + 0.5), (x, y, tip + 0.8), 0.028, p.BEAM, sides=5)


def poles(part, x, y, z, r, rise, count=12, eave=0.4, rings=3):
    """The poles of a round roof before the straw comes. They meet over the middle."""
    slope = rise / r
    for i in range(count):
        a = math.tau * (i + 0.5) / count
        k = r + eave
        part.beam((x + math.cos(a) * k, y + math.sin(a) * k, z - eave * slope), (x - math.cos(a) * 0.05, y - math.sin(a) * 0.05, z + rise), 0.07, 0.08, p.STICKS)
    for n in range(rings):
        t = 0.05 + n * 0.3
        around = [math.tau * (i + 0.5) / count for i in range(count)]
        part.bar([(x + math.cos(a) * r * (1 - t), y + math.sin(a) * r * (1 - t), z + rise * t + 0.06) for a in around], (0.045, 0.045), p.ROPE, closed=True, up=(0, 0, 1))


def round_wall(part, x, y, r, h, gate, color, foot=p.GRAY, thick=0.3, points=26, foot_high=0.42, turn=-90.0, inner=p.MUD_PALE, share=1.0, posts=True, windows=(), sill=(1.2, 1.68)):
    """A round wall of mud on a foot of stones. gate is the width of the door, which looks to `turn` (degrees).

    windows holds the numbers of the pieces of the wall with a small window, and sill its low and high edge.
    """
    half = gate / 2 / r
    start, span = math.radians(turn) + half, math.tau - half * 2
    way = [(math.cos(start + span * i / points), math.sin(start + span * i / points)) for i in range(points + 1)]
    tones = [part.pick(color, 0.02) for _ in way]
    ragged = [h * (part.rng.uniform(0.78, 1.1) * share if share < 1 else 1) for _ in way]

    def ring(k, level):
        return [(x + a * k, y + b * k, level if level < h else top) for (a, b), top in zip(way, ragged)]

    levels = [0.02, *(sill if windows else (h * 0.5 * share,)), h]

    def skin(k, color, flip):
        rows = [ring(k, z) for z in levels]
        for n in range(len(levels) - 1):
            for i in range(points):
                if i in windows and n == 1:
                    continue
                quad = [rows[n][i], rows[n][i + 1], rows[n + 1][i + 1], rows[n + 1][i]]
                sides = [Vector((*way[j], 0)) * flip for j in (i, i + 1, i + 1, i)]
                part.face(quad[::flip], color(i), sides[::flip])

    skin(r, lambda i: tones[i], 1)
    with part.indoors():
        shade = part.pick(inner, 0.02)
        skin(r - thick, lambda _i: shade, -1)
        out, near = ring(r, h), ring(r - thick, h)
        for i in range(points):
            part.face([out[i], out[i + 1], near[i + 1], near[i]], p.CUT)
        for i, flip in ((0, -1), (points, 1)):
            (a, b), t = way[i], ragged[i]
            part.face([(x + a * r, y + b * r, 0.02), (x + a * (r - thick), y + b * (r - thick), 0.02), (x + a * (r - thick), y + b * (r - thick), t), (x + a * r, y + b * r, t)][::flip], tones[0])
    for i in windows:
        _window(part, x, y, r, way[i], way[i + 1], sill, thick, tones[i])
    rows = 2
    for row in range(rows):  # the foot of stones
        a, b = foot_high * row / rows, foot_high * (row + 1) / rows - 0.01
        for i in range(points):
            out = 0.1 - row * 0.035 + part.rng.uniform(-0.015, 0.015)
            (ax, ay), (bx, by) = way[i], way[i + 1]
            shade, k = part.pick(foot, 0.05), r + out
            with part.solid():
                part.face([(x + ax * k, y + ay * k, a), (x + bx * k, y + by * k, a), (x + bx * k, y + by * k, b), (x + ax * k, y + ay * k, b)], shade)
                part.face([(x + ax * k, y + ay * k, b), (x + bx * k, y + by * k, b), (x + bx * (r - 0.02), y + by * (r - 0.02), b), (x + ax * (r - 0.02), y + ay * (r - 0.02), b)], shade)
                if i in (0, points - 1):
                    e, f = way[0] if i == 0 else way[-1]
                    part.face([(x + e * k, y + f * k, a), (x + e * k, y + f * k, b), (x + e * (r - 0.02), y + f * (r - 0.02), b), (x + e * (r - 0.02), y + f * (r - 0.02), a)][:: 1 if i == 0 else -1], shade)
    for i in range(3, points - 1, 5) if posts else ():  # the posts show in the mud
        a, b = way[i]
        part.rod((x + a * (r - 0.01), y + b * (r - 0.01), foot_high - 0.05), (x + a * (r - 0.01), y + b * (r - 0.01), ragged[i] - 0.01), 0.075, p.BEAM, sides=5)


def _window(part, x, y, r, one, two, sill, thick, color):
    """The hole of a small window in a round wall, with a frame of sticks and a bar."""
    (low, high), way = sill, (Vector(one) + Vector(two)).normalized()
    wide = (Vector(two) - Vector(one)).length * r
    turn = math.degrees(math.atan2(way.y, way.x)) + 90
    far = r * (Vector(one) + Vector(two)).length / 2
    with part.placed(x + way.x * far, y + way.y * far, 0, turn=turn):  # -y looks out
        a, inner = wide / 2, wide / 2 * (r - thick) / r
        for s in (-1, 1):
            side = [(s * a, 0, low), (s * inner, thick, low), (s * inner, thick, high), (s * a, 0, high)]
            part.face(side[:: 1 if s < 0 else -1], color)
        part.face([(-a, 0, low), (a, 0, low), (inner, thick, low), (-inner, thick, low)], color)
        part.face([(-a, 0, high), (-inner, thick, high), (inner, thick, high), (a, 0, high)], color)
        for z in (low, high):
            part.box(0, 0.02, z - 0.05, wide + 0.26, 0.2, 0.1, p.BEAM, bevel=0.0, bottom=True)
        for s in (-1, 0, 1):
            part.box(s * a, 0.02, low + 0.04, 0.09 if s else 0.055, 0.15 if s else 0.055, high - low - 0.08, p.BEAM, bevel=0.0)
        part.windows.append((part.frame @ Vector((0, thick * 0.7, (low + high) / 2)), part.frame.to_3x3() @ Vector((0, -1, 0)), wide, high - low))
