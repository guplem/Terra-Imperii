"""Broad collars and necklaces."""

import math

from kit.mesh import FIXED, rgb
from kit.weights import torso

from .garments import GOLD, _front, outline

OVER = 0.015  # metres from the chest to the beads: over a tunic, its sleeves and the straps of a dress

TURQUOISE, RED = rgb("3E9C98"), rgb("B4483A")


def _rows(s, reach, steps, sides, wide=0.078):
    """Rings from the neck out over the chest. They lie high on the shoulders and low on the chest."""
    rings = []
    for i in range(steps + 1):
        t = i / steps
        ring = []
        for k in range(sides):
            a = math.tau * k / sides
            flat = abs(math.sin(a)) ** 1.5
            z = (1.388 - reach * t) * (1 - flat) + (1.392 - 0.013 * t) * flat
            _, ry, cy = outline(s, min(z, 1.376))
            x, y = math.sin(a) * (0.066 + wide * t), cy - math.cos(a) * (max(ry, 0.064) + 0.016)
            # The chest is more square than a circle, so the beads follow the cloth where it stands out more.
            is_back = y > cy
            chest, _ = _front(s, x, min(z, 1.376), OVER + (0.004 if is_back else 0), back=is_back)  # a sleeve goes far back in a step
            ring.append((x, max(y, chest) if is_back else min(y, chest), z + 0.004))
        rings.append(ring)
    return rings


def collar(skin, s):
    """The broad collar of Egypt: rows of beads in three colors."""
    rings = _rows(s, 0.135, skin.by_level(4, 2, 1, 1), skin.by_level(16, 10, 6, 4))
    colors = (GOLD, TURQUOISE, RED, TURQUOISE) if skin.level == 0 else (GOLD, TURQUOISE) if skin.level == 1 else (TURQUOISE,)

    def shade(row, side):
        light = 1.0 - 0.10 * (side % 2)
        return tuple(c * light for c in colors[row])

    skin.loft(rings[::-1], torso, FIXED, lambda r, i: shade(len(rings) - 2 - r, i))


def necklace(skin, s):
    """A row of large beads on the chest."""
    if skin.level > 1:
        return
    count = skin.by_level(16, 10)
    outer = _rows(s, 0.105, 4, count, wide=0.052)
    skin.loft([outer[4], outer[3]], torso, FIXED, lambda r, i: GOLD if i % 2 else TURQUOISE)
