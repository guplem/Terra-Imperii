"""Branches as they come from the tree: bent, with bark, and tied with rope. No board and no nail."""

import math

from mathutils import Vector

from kit import palette as c

from . import palette as p


def branch(part, a, b, size, color=None, bend=0.05, thin=0.8, sides=6, parts=3):
    """A pole that is a little bent and thinner at its end."""
    a, b, r = Vector(a), Vector(b), part.rng
    long = (b - a).length
    points = []
    for i in range(parts + 1):
        t = i / parts
        off = 0 if i in (0, parts) else bend * long
        points.append(a.lerp(b, t) + Vector((r.uniform(-off, off), r.uniform(-off, off), r.uniform(-off, off) * (abs((b - a).z) < long * 0.5))))
    sizes = [size * (1 + (thin - 1) * i / parts) for i in range(parts + 1)]
    part.bar(points, sizes, color or c.BARK, sides=sides)


def fork(part, x, y, top, size=0.085, turn=0.0, color=None, bend=0.03):
    """A post that ends in two arms. A beam lies between them, with its lowest side at `top`."""
    branch(part, (x, y, -0.05), (x, y, top), size, color, bend=bend, thin=0.85, sides=7)
    dx, dy = math.cos(math.radians(turn)), math.sin(math.radians(turn))
    for side in (-1, 1):
        a = (x, y, top - 0.12)
        part.bar([a, (x + dx * side * 0.12, y + dy * side * 0.12, top + 0.0), (x + dx * side * 0.135, y + dy * side * 0.135, top + 0.09)], [size * 0.75, size * 0.6, size * 0.45], color or c.BARK, sides=5)


def tie(part, place, way, size, turns=3):
    """Rope around a pole at this place. `way` is the direction of the pole."""
    place, way = Vector(place), Vector(way).normalized()
    for k in range(turns):
        middle = place + way * (k - (turns - 1) / 2) * 0.034
        part.rod(middle - way * 0.016, middle + way * 0.016, size, p.ROPE, sides=7)


def woven(part, a, b, low, high, posts=None, row=0.15, size=0.05):
    """A screen of sticks: long ones go in front of one post and behind the next."""
    a, b, r = Vector((*a, 0)), Vector((*b, 0)), part.rng
    long = (b - a).length
    count = posts or max(2, round(long / 0.42))
    way = (b - a).normalized()
    out = Vector((way.y, -way.x, 0))
    for i in range(count + 1):
        spot = a.lerp(b, i / count)
        part.rod(spot + Vector((0, 0, low - 0.04)), spot + Vector((r.uniform(-0.02, 0.02), 0, high + r.uniform(0.03, 0.14))), 0.028, c.BARK, sides=5, end_color=c.PALE_WOOD)
    rows = max(2, round((high - low) / row))
    for k in range(rows):
        z = low + (high - low) * (k + 0.5) / rows
        side = 1 if k % 2 else -1
        points = [a.lerp(b, i / count) + out * side * (1 if i % 2 else -1) * 0.035 + Vector((0, 0, z + r.uniform(-0.012, 0.012))) for i in range(count + 1)]
        points[0] -= way * r.uniform(0.02, 0.1)
        points[-1] += way * r.uniform(0.02, 0.1)
        part.bar(points, (size, row * 0.72), (c.PALE_WOOD, c.WOOD, c.PALE_WOOD, c.STRAW)[k % 4], up=(0, 0, 1))


def stones(part, spots, size=0.3, color=None):
    """Stones from the field, each at its place (x, y) or (x, y, size)."""
    r = part.rng
    for spot in spots:
        big = (spot[2] if len(spot) > 2 else size) * r.uniform(0.85, 1.15)
        part.lump(spot[0], spot[1], -0.03, (big, big * r.uniform(0.75, 1), big * 0.62), color or p.FIELD_STONE, sides=7, rough=0.1, smooth=big > 0.35)
