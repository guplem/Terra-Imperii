"""The animals of Kush: cattle that live, and lions, elephants, frogs and birds of the soul in stone. Each one looks to -y."""

import math

from . import palette as e


def _barrel(part, spine, color, sides=8, belly=None):
    """A body over a line of (y, z, half width, half height), from the front to the back."""
    rings = []
    for y, z, w, h in spine:
        rings.append([(math.cos(a) * w, y, z + math.sin(a) * h) for a in (math.tau * i / sides for i in range(sides))])
    part.loft(rings[::-1], lambda _r, s: belly if belly and math.sin(math.tau * (s + 0.5) / sides) < -0.6 else color, bottom=True)


def cow(part, x, y, z=0.0, turn=0.0, size=1.0, coat=None, horns=True, graze=False, rope=False):
    """A lean cow with long horns, the pride of each family."""
    coat = coat or part.pick(e.COATS[0], 0.05)
    dark = tuple(v * 0.8 for v in coat)
    with part.placed(x, y, z, turn=turn, scale=size):
        _barrel(part, [(-0.72, 1.05, 0.13, 0.2), (-0.5, 1.02, 0.25, 0.33), (0.0, 0.96, 0.3, 0.35), (0.5, 1.0, 0.28, 0.32), (0.76, 1.06, 0.14, 0.2)], coat, belly=e.WHITE)
        low = -0.62 if graze else 0.0
        neck, head = (0, -0.62, 1.12), (0, -1.02, 1.36 + low)
        part.rod(neck, head, 0.17, coat, sides=7, radius_b=0.11)
        if rope:
            a, b = ([p + (q - p) * t for p, q in zip(neck, head)] for t in (0.4, 0.52))
            part.rod(a, b, 0.175, e.ROPE, sides=7)
        with part.placed(0, head[1], head[2], tilt=38 if graze else 14):
            part.loft([[(-w, y0, -h), (w, y0, -h), (w * 0.8, y0, h), (-w * 0.8, y0, h)] for y0, w, h in ((-0.42, 0.075, 0.07), (-0.2, 0.1, 0.1), (0.1, 0.12, 0.13))][::-1], lambda *_: coat, smooth=False, bottom=True)
            part.box(0, -0.42, -0.06, 0.13, 0.06, 0.11, e.BLACK, bevel=0.0, bottom=True)
            for s in (-1, 1):
                part.lump(s * 0.19, 0.04, 0.02, (0.2, 0.08, 0.09), dark, sides=5, small=True)
                part.box(s * 0.1, -0.12, 0.03, 0.03, 0.05, 0.05, e.BLACK, bevel=0.0, bottom=True)
                if horns:
                    part.bar([(s * 0.07, 0.02, 0.1), (s * 0.24, 0.02, 0.2), (s * 0.31, 0.01, 0.36), (s * 0.27, -0.02, 0.62)], [0.04, 0.035, 0.028, 0.008], e.HORN, sides=5)
        for sx in (-1, 1):
            for py in (-0.5, 0.52):
                part.rod((sx * 0.17, py, 0.85), (sx * 0.17, py + 0.02, 0.4), 0.085, coat, sides=6, radius_b=0.05)
                part.rod((sx * 0.17, py + 0.02, 0.42), (sx * 0.17, py - 0.01, 0.0), 0.047, dark, sides=5)
        part.beam((0, 0.78, 1.15), (0.03, 0.88, 0.5), 0.04, 0.04, dark)
        part.lump(0.03, 0.89, 0.36, (0.09, 0.09, 0.2), e.BLACK, sides=5, small=True)


def lion(part, x, y, z=0.0, turn=0.0, size=1.0, stone=None):
    """A lion that sits, with its paws in front. It keeps watch at the water and at the house of its god."""
    stone = stone or e.SANDSTONE[2]
    mane = tuple(v * 0.86 for v in stone)
    with part.placed(x, y, z, turn=turn, scale=size):
        # The back rises from the hips to the neck.
        _barrel(part, [(-0.32, 0.86, 0.2, 0.26), (-0.12, 0.62, 0.25, 0.36), (0.2, 0.42, 0.28, 0.38), (0.42, 0.3, 0.2, 0.28)], stone)
        for s in (-1, 1):
            part.rod((s * 0.15, -0.28, 0.72), (s * 0.16, -0.36, 0.0), 0.1, stone, sides=6, radius_b=0.075)
            part.box(s * 0.16, -0.43, 0, 0.17, 0.24, 0.11, stone, bevel=0.03)
            part.lump(s * 0.27, 0.2, 0.0, (0.24, 0.56, 0.5), stone, sides=7, small=True, rough=0.03, smooth=True)
            part.box(s * 0.29, -0.1, 0, 0.15, 0.4, 0.1, stone, bevel=0.03)
        with part.placed(0, -0.36, 1.12):
            part.loft([[(math.cos(a) * r, y0, math.sin(a) * r + 0.02) for a in (math.tau * i / 10 for i in range(10))] for y0, r in ((0.2, 0.2), (0.06, 0.33), (-0.08, 0.3))], lambda *_: mane, smooth=False, bottom=True)
            part.box(0, -0.12, -0.15, 0.32, 0.22, 0.34, stone, bevel=0.06, bottom=True)
            part.box(0, -0.27, -0.14, 0.2, 0.16, 0.17, stone, bevel=0.04, bottom=True)
            part.box(0, -0.35, -0.02, 0.09, 0.04, 0.05, e.BLACK_STONE[0], bevel=0.0, bottom=True)
            for s in (-1, 1):
                part.box(s * 0.09, -0.235, 0.06, 0.05, 0.03, 0.05, e.BLACK_STONE[0], bevel=0.0, bottom=True)
                part.lump(s * 0.18, -0.04, 0.24, (0.13, 0.09, 0.13), stone, sides=6, small=True)
        part.rod((0.2, 0.52, 0.08), (0.36, 0.1, 0.07), 0.04, mane, sides=5)


def soul(part, x, y, z=0.0, turn=0.0, size=1.0):
    """The soul of a dead person: a bird with the head of a human and folded wings, with the sun over it. It stands at tombs."""
    with part.placed(x, y, z, turn=turn, scale=size):
        part.box(0, 0.05, 0, 0.62, 0.8, 0.62, e.SANDSTONE, bevel=0.03)
        part.box(0, 0.05, 0.62, 0.7, 0.88, 0.08, e.PALE_STONE, bevel=0.024, bottom=True)
        with part.placed(0, 0, 0.7):
            _barrel(part, [(-0.14, 0.62, 0.15, 0.2), (0.0, 0.48, 0.2, 0.26), (0.2, 0.3, 0.17, 0.2), (0.44, 0.12, 0.08, 0.07)], e.WHITE)
            for s in (-1, 1):
                wing = [(s * 0.2, -0.06, 0.66), (s * 0.23, 0.1, 0.3), (s * 0.1, 0.52, 0.06), (s * 0.12, 0.3, 0.42)]
                for (a, b), tone in (((wing[0], wing[1]), e.HEMATITE), ((wing[1], wing[2]), e.OCHRE)):
                    part.beam(a, b, 0.05, 0.24, tone, up=(0, 0.5, 1))
                part.rod((s * 0.08, -0.06, 0.32), (s * 0.08, -0.08, 0), 0.035, e.OCHRE, sides=5)
            part.lump(0, -0.12, 0.76, (0.25, 0.26, 0.32), e.SKIN, sides=8, rough=0.02, smooth=True)
            part.lump(0, -0.06, 0.84, (0.29, 0.27, 0.27), e.BLACK, sides=8, rough=0.02, smooth=True)
            part.rod((0, -0.1, 1.22), (0, -0.03, 1.22), 0.15, e.GOLD, sides=10)


def elephant(part, x, y, z=0.0, turn=0.0, size=1.0, stone=None):
    """A small elephant of stone, as at the end of a wall in Musawwarat."""
    stone = stone or e.GRANITE[2]
    pale = tuple(min(1, v * 1.08) for v in stone)
    with part.placed(x, y, z, turn=turn, scale=size):
        part.box(0, 0.05, 0, 0.95, 1.75, 0.22, e.PALE_STONE, bevel=0.03)
        with part.placed(0, 0, 0.22):
            _barrel(part, [(-0.42, 0.98, 0.24, 0.28), (-0.2, 0.92, 0.36, 0.38), (0.25, 0.9, 0.4, 0.4), (0.62, 0.84, 0.34, 0.36), (0.78, 0.78, 0.2, 0.22)], stone, sides=9)
            for s in (-1, 1):
                for py in (-0.25, 0.5):
                    part.rod((s * 0.22, py, 0.8), (s * 0.22, py, 0), 0.16, stone, sides=7, radius_b=0.135)
                ear = [(s * 0.2, -0.5, 1.34), (s * 0.44, -0.3, 1.3), (s * 0.5, -0.24, 1.0), (s * 0.36, -0.36, 0.76), (s * 0.2, -0.5, 0.9)]
                with part.solid():
                    part.face(ear[::s], pale)
                    part.face([(a + s * 0.02, b + 0.05, c) for a, b, c in ear][::-s], stone)
                part.rod((s * 0.12, -0.72, 0.86), (s * 0.17, -1.0, 0.8), 0.045, e.PALE_STONE[2], sides=5, radius_b=0.02)
                part.box(s * 0.19, -0.7, 1.12, 0.04, 0.06, 0.05, e.BLACK_STONE[0], bevel=0.0, bottom=True)
            part.lump(0, -0.58, 0.78, (0.48, 0.5, 0.62), stone, sides=8, rough=0.03, smooth=True)
            trunk = [(0, -0.78, 1.0), (0, -0.87, 0.78), (0, -0.91, 0.55), (0, -0.92, 0.32), (0, -1.0, 0.12)]
            part.bar(trunk, [0.135, 0.12, 0.103, 0.086, 0.066], stone, sides=7)


def frog(part, x, y, z=0.0, turn=0.0, size=1.0):
    """The frog brings the rain. Such frogs sat around the basin of Basa."""
    tone = e.BLUE_GLAZE
    with part.placed(x, y, z, turn=turn, scale=size):
        part.box(0, 0.02, 0, 0.66, 0.74, 0.12, e.PALE_STONE, bevel=0.024)
        with part.placed(0, 0, 0.12):
            _barrel(part, [(-0.3, 0.34, 0.13, 0.09), (-0.16, 0.32, 0.21, 0.16), (0.1, 0.2, 0.24, 0.2), (0.3, 0.1, 0.13, 0.1)], tone)
            for s in (-1, 1):
                part.lump(s * 0.12, -0.18, 0.38, (0.13, 0.13, 0.13), e.PALE_STONE[2], sides=6, small=True)
                part.rod((s * 0.17, -0.14, 0.26), (s * 0.2, -0.24, 0), 0.05, tone, sides=5)
                part.lump(s * 0.24, 0.16, 0.0, (0.17, 0.38, 0.24), tone, sides=6, small=True)
