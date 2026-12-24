"""Banyans and holy fig trees, bananas, sugar cane, and the humped cattle of the reliefs."""

import math

from . import palette as p


def banyan(part, x, y, z=0.0, size=1.0, seed=3, color=None, roots=True, heads=7):
    """A wide low crown. New roots hang from its branches and reach the ground."""
    with part.placed(x, y, z, scale=size), part.seeded(seed):
        r = part.rng
        part.lathe(0, 0, 0, [(0.5, 0), (0.3, 0.3), (0.26, 1.2), (0.32, 1.7)], p.BARK, sides=8, wobble=0.1)
        for k in range(heads):
            a = k * math.tau / (heads - 1) + r.uniform(-0.15, 0.15)
            d = 0.0 if k == heads - 1 else 1.3
            q = (math.cos(a) * d, math.sin(a) * d, 2.35 + r.uniform(-0.1, 0.12) + (0.55 if not d else 0))
            part.rod((math.cos(a) * 0.12, math.sin(a) * 0.12, 1.5), q, 0.12, p.BARK, sides=5, radius_b=0.07)
            wide = 2.0 if d else 2.3
            part.lump(q[0], q[1], q[2] - 0.35, (wide, wide, 1.25), color or p.LEAF, sides=8, rough=0.15, vary=0.05, small=True)
            if roots and d and k % 2 == 0:
                part.rod((q[0] * 0.8, q[1] * 0.8, 0), (q[0] * 0.72, q[1] * 0.72, 2.3), 0.055, p.BARK, sides=5, radius_b=0.03)


def banana(part, x, y, z=0.0, size=1.0, leaves=7, seed=5):
    """A thick green stem and long leaves that bend down."""
    with part.placed(x, y, z, scale=size), part.seeded(seed):
        r = part.rng
        part.rod((0, 0, 0), (0.04, 0, 1.25), 0.13, p.CANE, sides=7, radius_b=0.08)
        for k in range(leaves):
            a, up = k * 2.4, r.uniform(0.35, 0.75) if k < leaves - 1 else 0.95
            _leaf(part, (0.04, 0, 1.2), a, 1.15 + r.uniform(-0.1, 0.15), up, 0.2, p.LEAF)


def _leaf(part, foot, turn, long, up, wide, color):
    """A long leaf in three pieces, seen from both sides."""
    ax, ay = math.cos(turn), math.sin(turn)
    line = [(0, 0.0), (0.36, up * 0.75), (0.7, up * 0.8), (1.0, up * 0.35)]
    shade = part.pick(color, 0.06)
    with part.solid():
        spots = []
        for (t, h), w in zip(line, (0.25, 1.0, 0.85, 0.05)):
            q = (foot[0] + ax * t * long, foot[1] + ay * t * long, foot[2] + h * long)
            spots.append(((q[0] + ay * wide * w, q[1] - ax * wide * w, q[2]), (q[0] - ay * wide * w, q[1] + ax * wide * w, q[2])))
        for (a, b), (c, d) in zip(spots, spots[1:]):
            part.face([a, c, d, b], shade)
            part.face([tuple(v - (0.014 if n == 2 else 0) for n, v in enumerate(q)) for q in (b, d, c, a)], tuple(v * 0.82 for v in shade))


def cane(part, x, y, z=0.0, count=5, tall=2.3, seed=7):
    """A clump of sugar cane: thick stems with rings, and leaves like swords."""
    with part.placed(x, y, z), part.seeded(seed):
        r = part.rng
        for k in range(count):
            a, d = k * 2.4, 0.2 * math.sqrt(k / count)
            bx, by, h = math.cos(a) * d, math.sin(a) * d, tall * r.uniform(0.6, 0.78)
            tx, ty = bx * 1.7 + r.uniform(-0.05, 0.05), by * 1.7 + r.uniform(-0.05, 0.05)
            part.rod((bx, by, 0), (tx, ty, h), 0.042, p.CANE, sides=5, radius_b=0.032)
            for j in range(4):
                _leaf(part, (tx, ty, h - 0.12 * j), a + j * 1.9, tall * 0.34, r.uniform(0.75, 1.15), 0.05, p.CANE_LEAF)


def bundle(part, x, y, z, length=1.7, turn=0.0, count=7, r=0.045):
    """Cut cane on the ground with a rope around it."""
    with part.placed(x, y, z, turn=turn):
        spots = [(0, 0)] + [(math.cos(k * math.tau / 6), math.sin(k * math.tau / 6)) for k in range(6)]
        for k, (u, v) in enumerate(spots[:count]):
            shift = part.rng.uniform(-0.09, 0.09)
            part.rod((-length / 2 + shift, u * r * 1.9, r * 2.7 + v * r * 1.75), (length / 2 + shift, u * r * 1.9, r * 2.7 + v * r * 1.75), r, p.CANE, sides=5, end_color=p.JUICE)
        for s in (-0.28, 0.28):
            part.rod((s * length - 0.03, 0, r * 2.7), (s * length + 0.03, 0, r * 2.7), r * 3.0, p.OLD_THATCH, sides=8)


def zebu(part, x, y, z, turn=0.0, size=1.0, lies=False, seed=4):
    """The humped ox or cow. It looks to +x. A lying one has its legs under it."""
    with part.placed(x, y, z - (0.5 * size if lies else 0), turn=turn, scale=size), part.seeded(seed):
        shade = part.pick(p.ZEBU, 0.02)
        dark = tuple(v * 0.72 for v in shade)
        body = ((-0.82, 0.1, 0.95), (-0.76, 0.23, 0.93), (-0.4, 0.3, 0.88), (0.1, 0.32, 0.86), (0.5, 0.28, 0.9), (0.72, 0.18, 1.0), (0.98, 0.13, 1.16), (1.06, 0.11, 1.2))
        part.loft([[(u, math.cos(k * math.tau / 8) * r, h + math.sin(k * math.tau / 8) * r * 1.12) for k in range(8)] for u, r, h in body], lambda *_: shade, bottom=True)
        # The hump over the shoulders, and the fold of skin under the neck.
        part.lathe(0.38, 0, 1.1, [(0.2, 0), (0.17, 0.14), (0.06, 0.26)], lambda *_: shade, sides=7)
        part.beam((0.6, 0, 0.78), (0.98, 0, 1.0), 0.05, 0.22, shade)
        # The head, the ears and the horns.
        part.loft([[(u, math.cos(k * math.tau / 6) * r, h + math.sin(k * math.tau / 6) * r * 1.1) for k in range(6)] for u, r, h in ((0.98, 0.13, 1.26), (1.12, 0.14, 1.25), (1.34, 0.085, 1.1), (1.42, 0.07, 1.05))], lambda r, _: dark if r == 2 else shade, bottom=True)
        for s in (-1, 1):
            part.beam((1.05, s * 0.1, 1.3), (1.0, s * 0.3, 1.24), 0.1, 0.035, dark)
            part.bar([(1.06, s * 0.07, 1.36), (1.06, s * 0.15, 1.47), (1.07, s * 0.17, 1.57), (1.1, s * 0.13, 1.68)], [0.032, 0.027, 0.02, 0.007], p.BLACK, sides=5)
            for u in (-0.58, 0.42):
                if lies:
                    # The upper leg is under the belly, and the lower one is folded beside it.
                    back = u < 0
                    part.lump(u, s * 0.24, 0.48, (0.5 if back else 0.36, 0.2, 0.36 if back else 0.28), shade, sides=7, rough=0.02, smooth=True, small=True)
                    part.rod((u - 0.05, s * 0.33, 0.565), (u + 0.36, s * 0.3, 0.55), 0.065, shade, sides=6, radius_b=0.045)
                    part.rod((u + 0.35, s * 0.3, 0.55), (u + 0.43, s * 0.295, 0.548), 0.05, p.BLACK, sides=6, radius_b=0.04)
                else:
                    part.beam((u, s * 0.17, 0.75), (u + 0.02, s * 0.17, 0.0), 0.12, 0.13, shade, up=(1, 0, 0))
                    part.box(u + 0.02, s * 0.17, 0, 0.135, 0.14, 0.09, p.BLACK, bevel=0.0)
        part.rod((-0.8, 0, 1.08), (-0.92, 0.02, 0.62), 0.022, dark, sides=4)
        part.lump(-0.92, 0.02, 0.5, (0.08, 0.08, 0.16), p.BLACK, sides=5, small=True)
