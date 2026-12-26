"""Floors, stairs and trees, and the three steps of a building site with walls of posts and rubble."""

import math

from kit import furniture, props, stages
from kit.mesh import STONE

from . import palette as p


def yard(part, points, z=0.02, color=None, soft=2, rings=3):
    furniture.ground(part, points, z, color=color or p.EARTH, soft=soft, rings=rings)


def red_floor(part, x0, y0, x1, y1, z, size=1.4, chips=0.42):
    """The floor of Carthage: red mortar with rows of small white stones. chips is the distance between them."""
    nx, ny = max(1, round((x1 - x0) / size)), max(1, round((y1 - y0) / size))
    for i in range(nx):
        for j in range(ny):
            a, b, c, d = x0 + (x1 - x0) * i / nx, x0 + (x1 - x0) * (i + 1) / nx, y0 + (y1 - y0) * j / ny, y0 + (y1 - y0) * (j + 1) / ny
            with part.floor_of(STONE):
                part.face([(a, c, z), (b, c, z), (b, d, z), (a, d, z)], part.pick(p.RED_FLOOR[0], 0.02))
    if not chips:
        return
    r, edge, h = part.rng, 0.18, z + 0.007
    with part.solid():
        across, along = max(1, round((x1 - x0 - 2 * edge) / chips)), max(1, round((y1 - y0 - 2 * edge) / chips))
        for i in range(across + 1):
            for j in range(along + 1):
                x = x0 + edge + (x1 - x0 - 2 * edge) * i / across + r.uniform(-0.04, 0.04) + (chips * 0.25 if j % 2 else -chips * 0.25) * (0 < i < across)
                y, s, t = y0 + edge + (y1 - y0 - 2 * edge) * j / along + r.uniform(-0.04, 0.04), r.uniform(0.028, 0.045), r.uniform(0, 1.5)
                points = [(x + math.cos(t + k * math.tau / 3) * s, y + math.sin(t + k * math.tau / 3) * s, h) for k in range(3)]
                part.face(points, p.CHIP)


def stair(part, x, y, way, width, height, count, run=0.27, z=0.0, color=None):
    """A solid stair. It starts at (x, y) and goes up along `way`, a direction in degrees."""
    with part.placed(x, y, z, turn=way):
        for i in range(count):
            part.box(run * (i + 0.5), 0, 0, run + 0.004, width, height / count * (i + 1), color or [p.LIME, p.LIME_WARM], bevel=0.0)


# --- trees ---------------------------------------------------------------------------------------------


def tree(part, x, y, z, size=1.0, fruit=p.FRUIT, leaves=p.LEAF, tall=1.25, count=7):
    """A small round tree with fruit: a pomegranate, a fig or an olive."""
    s, r = size, part.rng
    part.rod((x, y, z), (x + 0.08 * s, y, z + tall * s), 0.1 * s, p.CEDAR, sides=6, radius_b=0.07 * s)
    crown = []
    for k in range(4):
        a, far = k * 2.1, 0.42 * s if k else 0
        place = (x + 0.08 * s + math.cos(a) * far, y + math.sin(a) * far, z + (tall - 0.22 + (0.4 if k == 0 else k * 0.1)) * s)
        crown.append(place)
        part.lump(*place, (1.1 * s, 1.1 * s, 0.85 * s), leaves, sides=7, rough=0.16, vary=0.06)
    for k in range(count if fruit else 0):
        cx, cy, cz = crown[1 + k % 3]
        a = k * 2.4
        part.lump(cx + math.cos(a) * 0.44 * s, cy + math.sin(a) * 0.44 * s, cz + r.uniform(0.2, 0.4) * s, (0.16 * s, 0.16 * s, 0.17 * s), fruit, sides=5, rough=0.05, smooth=True, small=True)


def planter(part, x, y, z, size=0.5, fruit=None, leaves=p.LEAF):
    """A large jar with a plant."""
    shade = part.pick(p.PALE_CLAY)
    part.lathe(x, y, z, [(0.28 * size, 0), (0.5 * size, 0.45 * size), (0.36 * size, 0.85 * size), (0.42 * size, size)], lambda *_: shade, sides=7, top=False)
    part.lump(x, y, z + size * 0.85, (size * 1.2, size * 1.2, size * 1.2), leaves, sides=7, rough=0.2, vary=0.09)
    for k in range(3 if fruit else 0):
        a = k * 1.7
        part.lump(x + math.cos(a) * size * 0.54, y + math.sin(a) * size * 0.54, z + size * (1.1 + 0.15 * (k % 2)), (size * 0.22,) * 3, fruit, sides=5, rough=0.05, smooth=True, small=True)


# --- the building site -----------------------------------------------------------------------------------


def marked(part, x0, y0, x1, y1):
    """Stakes and ropes, long stones for the posts, rubble and a pit of white lime."""
    yard(part, [(x0 - 0.5, y0 - 0.5), ((x0 + x1) / 2, y0 - 0.8), (x1 + 0.5, y0 - 0.5), (x1 + 0.7, (y0 + y1) / 2), (x1 + 0.5, y1 + 0.5), ((x0 + x1) / 2, y1 + 0.7), (x0 - 0.5, y1 + 0.5), (x0 - 0.7, (y0 + y1) / 2)], 0.03)
    stages.marked(part, x0 + 0.4, y0 + 0.4, x1 - 0.4, y1 - 0.4, pile=False, earth=False)
    x, y, w = (x0 + x1) / 2, (y0 + y1) / 2, x1 - x0
    for k in range(5):
        part.box(x - w * 0.18 + (k % 3) * 0.4 + (k // 3) * 0.2, y + 0.3, 0.03 + (k // 3) * 0.31, 0.34, 1.5, 0.3, p.SANDSTONE, bevel=0.03, jitter=0.02)
    for k in range(9):
        a = k * 2.4
        part.lump(x + w * 0.2 + math.cos(a) * 0.17 * math.sqrt(k), y + 0.5 + math.sin(a) * 0.17 * math.sqrt(k), 0.02, (0.46, 0.4, 0.34), p.RUBBLE, sides=5, small=True)
    part.lathe(x + w * 0.14, y - (y1 - y0) * 0.24, 0.02, [(0.75, 0), (0.7, 0.16), (0.56, 0.17), (0.5, 0.08)], p.EARTH, sides=11, smooth=False, top=False, wobble=0.04)
    part.lathe(x + w * 0.14, y - (y1 - y0) * 0.24, 0.03, [(0.55, 0.05), (0.15, 0.09)], p.CHIP, sides=11)


def post_walls(part, corners, height, share=1.0, doors=(), thick=0.34, bay=1.35):
    """Posts of long stones with rubble between them. With share under 1 the rubble is lower than the posts.

    doors holds (side, from, to).
    """
    for n in range(len(corners)):
        a, b = corners[n], corners[(n + 1) % len(corners)]
        length, at, spans = math.dist(a, b), 0.0, []
        for _side, low, high in sorted(d for d in doors if d[0] == n):
            spans.append((at, low))
            at = high
        spans.append((at, length))
        with part.along(a, b):
            for low, high in spans:
                if high - low < 0.4:
                    continue
                count = max(1, round((high - low) / bay))
                for i in range(count + 1):
                    u = low + 0.15 + (high - low - 0.3) * i / count
                    if not (n and i == 0 and low == 0) and not (n == len(corners) - 1 and i == count):
                        part.box(u, thick / 2 + 0.01, 0, 0.3, thick + 0.05, height * (min(1.0, share * 1.5)), p.SANDSTONE, bevel=0.0)
                    if i == count:
                        continue
                    wide, tall = (high - low - 0.3) / count - 0.3, height * (share * part.rng.uniform(0.7, 1.15) if share < 1 else 1.0)
                    rows = max(2, round(tall / 0.52))
                    for row in range(rows):
                        part.box(u + 0.15 + wide / 2, thick / 2 + (row % 2) * 0.014, tall * row / rows, wide + 0.02, thick - 0.03, tall / rows - 0.012, p.RUBBLE, bevel=0.0)


def beams(part, x0, y0, x1, y1, z, planks=0.5):
    """Beams of cedar over the walls, and the first boards of the floor above."""
    count = max(2, round((y1 - y0) / 0.95))
    for k in range(count):
        y = y0 + 0.3 + (y1 - y0 - 0.6) * k / (count - 1)
        part.box((x0 + x1) / 2, y, z - 0.015, x1 - x0 + 0.24, 0.15, 0.17, p.CEDAR, bevel=0.0, bottom=True)
    count = max(2, round((x1 - x0) / 0.5))
    for k in range(count if planks else 0):
        deep = (y1 - y0) * planks - part.rng.uniform(0, 0.4)
        part.box(x0 + (x1 - x0) * (k + 0.5) / count, y1 - deep / 2, z + 0.155, (x1 - x0) / count - 0.03, deep, 0.05, p.PALE_WOOD, bevel=0.0, bottom=True)


def scaffold(part, a, b, height):
    stages.boards(part, a, b, height)


def heaps(part, x, y):
    """Stones, a basket of lime and boards that wait."""
    for k in range(5):
        part.box(x - 0.5 + (k % 3) * 0.38, y, 0.03 + (k // 3) * 0.3, 0.33, 0.9, 0.29, p.SANDSTONE, bevel=0.0, jitter=0.02)
    props.basket(part, x + 0.85, y - 0.2, 0.03, 0.55, fill=[p.CHIP], count=4)
    props.plank_pile(part, x + 0.2, y + 1.3, 0.03, length=1.8, width=0.8, rows=2, turn=88)
