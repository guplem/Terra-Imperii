"""Things with wheels."""

import math

from . import palette as c, props


def cart(b, load=True):
    """A cart with two wheels. It rests on its pole."""
    with b.placed(0, 0, 0.62, roll=6):
        b.box(0, 0, 0, 1.7, 0.95, 0.08, c.PALE_WOOD, bevel=0.0, bottom=True)
        for y in (-0.47, 0.47):
            for z in (0.12, 0.3):
                b.box(0, y, z, 1.7, 0.05, 0.12, c.WOOD, bevel=0.0, bottom=True)
            for x in (-0.8, 0, 0.8):
                b.box(x, y * 1.04, 0, 0.07, 0.07, 0.46, c.DARK_WOOD, bevel=0.0)
        b.beam((0.7, 0, 0.02), (2.2, 0, -0.35), 0.09, 0.09, c.WOOD)
        if load:
            for k in range(3):
                props.sack(b, -0.5 + k * 0.5, 0.02, 0.08, 0.6, open_top=(c.GRAIN, None, c.FRUIT[1])[k])
    for y in (-0.6, 0.6):
        wheel(b, -0.05, y, 0.5, 0.5)
    b.rod((-0.05, -0.68, 0.5), (-0.05, 0.68, 0.5), 0.05, c.DARK_WOOD, sides=6)


def wheel(b, x, y, z, r):
    """A wheel with spokes that turns around y."""
    count = 15
    at = [(x + math.cos(k * math.tau / count) * r, y, z + math.sin(k * math.tau / count) * r) for k in range(count)]
    b.bar(at, (0.08, 0.09), c.WOOD, closed=True, up=(0, 1, 0))
    for k in range(0, count, 3):
        b.beam((x, y, z), at[k], 0.05, 0.05, c.PALE_WOOD, up=(0, 1, 0), ends=False)
    b.rod((x, y - 0.07, z), (x, y + 0.07, z), 0.1, c.DARK_WOOD, sides=7)
