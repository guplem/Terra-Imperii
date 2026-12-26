"""The red clay of the rivers: its colors, its heaps, and what hands make of it before the fire."""

import math

from kit.mesh import OPEN
from kit.palette import rgb

CLAY = [rgb(code) for code in ("B0573A", "BC6343", "A54E33", "B85D3D")]
WET = rgb("823A28")  # a fresh cut, and the clay on the table
DRY = [rgb(code) for code in ("C98A66", "D09570", "BF7F5C")]  # dry in the sun, and a dome that saw many fires
SOIL = rgb("B7714B")  # the trodden earth around a pit


def heap(part, x, y, z, size=1.0):
    """Lumps of clay, as the spade threw them."""
    r = part.rng
    part.lump(x, y, z - 0.04, (size, size * 0.85, size * 0.42), CLAY, sides=9, rough=0.12)
    for _ in range(round(6 * size)):
        a, far, big = r.uniform(0, math.tau), size * r.uniform(0.1, 0.5), size * r.uniform(0.16, 0.26)
        up = max(0.0, 0.36 * size * (1 - (far / (size * 0.52)) ** 2))
        part.lump(x + math.cos(a) * far, y + math.sin(a) * far * 0.85, z + up - 0.04, (big, big, big * 0.7), CLAY, sides=6, small=True)


def earth(part, x, y, wide, deep, z=0.02, seeds=2, count=26):
    """Red ground that many feet trod. Its border is soft."""
    r = part.rng
    waves = [(r.uniform(0.03, 0.08), k + 2, r.uniform(0, 6.28)) for k in range(seeds)]
    before = None
    for ring in range(3, -1, -1):
        k = ring / 3
        now = []
        for i in range(count):
            a = math.tau * i / count
            wave = 1 + sum(size * math.sin(n * a + turn) for size, n, turn in waves)
            now.append((x + math.cos(a) * wide * k * wave, y + math.sin(a) * deep * k * wave, 0.004 if ring == 3 else z))
        if before:
            for i in range(count):
                j = (i + 1) % count
                with part.floor_of(OPEN):
                    part.face([before[i], before[j], now[j], now[i]] if ring else [before[i], before[j], (x, y, z)], part.pick(SOIL, 0.02))
        before = now
