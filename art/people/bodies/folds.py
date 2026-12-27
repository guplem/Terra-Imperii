"""Soft folds of cloth. Only level 0 has them: from farther away a fold is smaller than a pixel.

A fold is a valley between two broad ridges, and no two are equal. Some begin at the belt, and others only lower down.
All folds go into the body, never out of it, so that armor, aprons and cloaks still fit over the cloth.
"""

import math
from dataclasses import dataclass

import numpy as np

from kit.mesh import TRIM, smooth

COUNT = 9  # folds around the body


def _chance(seed, number, salt):
    """Between 0 and 1, and the same in each build."""
    return math.modf(abs(math.sin(seed * 12.9898 + number * 78.233 + salt * 37.719) * 43758.5453))[0]


@dataclass(frozen=True)
class Folds:
    """`deep` is the part of the width that the deepest fold takes at the hem, and `gather` the part at the top, where a belt or a
    pin holds the cloth together.
    """

    deep: float
    gather: float = 0.0
    seed: float = 1.0
    count: int = COUNT

    def line(self, share, striped=False):
        """The points of one row: where each is around the body, from 0 to 1, and how deep it is. `share` is 0 at the top and 1 at the hem."""
        middles = []
        for i in range(self.count):
            # A fold leans a little to one side on its way down.
            lean = (_chance(self.seed, i, 3) - 0.5) * 0.36 * share
            middles.append((i + 0.5 + (_chance(self.seed, i, 1) - 0.5) * 0.34 + lean) / self.count)
        points = []
        for i, middle in enumerate(middles):
            after = middles[(i + 1) % self.count] + (i + 1) // self.count
            gap = after - middle
            points += [(middle, self._valley(i, share)), (middle + gap * 0.27, 0.06 * self.deep * share), (middle + gap * 0.73, 0.0)]
        # The last two points would be behind the stripe.
        return [(0.0, 0.0), *((0.035 + 0.93 * u, inward) for u, inward in points[:-2]), (1.0, 0.0)] if striped else points

    def _valley(self, i, share):
        start = 0.42 * _chance(self.seed, i, 4) if i % 3 else 0.0
        long = smooth(start - 0.05, 1.0, share) ** 0.7
        size = 0.50 + 0.50 * _chance(self.seed, i, 2)
        return size * (self.deep * long + self.gather * (1 - share) * (1.0 if i % 2 else 0.45))


def even(sides, striped=False):
    """A row of cloth with no folds."""
    return [(i / sides, 0.0) for i in range(sides + striped)]


def ring(line, rx, ry, cy, z, power=2.2, stripe=0.0, lift=0.0):
    """The points of one row around the body, from the front to the left hand.

    With a `stripe`, the first and the last point are that many metres beside the middle of the front. So the last face of
    the row is the stripe, and it gets another color. A strip of its own over the cloth would sink into it in a step.
    """
    first = math.asin(min(stripe / rx, 0.9) ** (power / 2)) / math.tau
    points = []
    for u, inward in line:
        a = math.tau * (first + (1 - 2 * first) * u)
        s, c = math.sin(a), math.cos(a)
        x = math.copysign(abs(s) ** (2 / power), s) * rx * (1 - inward)
        y = -math.copysign(abs(c) ** (2 / power), c) * ry * (1 - inward)
        # The bottom of a fold hangs a little higher at the hem.
        points.append((x, cy + y, z + lift * inward))
    return points


def tones(line, dark=2.2):
    """How bright each point of a row is. A fold is a soft shadow more than a shape."""
    return [1 - dark * inward for _, inward in line]


def line_of(skin, folds, share, striped=False, sides=(16, 10, 6, 4)):
    """The points of one row of cloth, for each level. Only level 0 has folds."""
    return folds.line(share, striped) if folds and skin.level == 0 else even(skin.by_level(*sides), striped)


@dataclass(frozen=True)
class Stripe:
    """A band of another color down the front. `half` is its width to each side, in metres."""

    half: float
    low: float
    high: float
    slot: int = TRIM

    def over(self, slot, heights, count):
        """The slot of each face of a row, for cloth with rows at these heights and `count` points in each."""
        return lambda row, side: self.slot if side == count - 1 and self.low < (heights[row] + heights[row + 1]) / 2 < self.high else slot
