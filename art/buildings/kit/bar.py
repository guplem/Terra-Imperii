"""The rings of a bar that follows a path. The people use this file too, so it has only plain math.

`loft` puts a skin over the rings. Neighbor pieces share a ring, so a bent bar has no cracks and no hidden ends.
"""

import math

SHARP = 50  # degrees: a path that turns more than this at one point has a corner there, not a curve
FOLDED = 120  # degrees: after a turn like this the bar goes back through itself


def _add(a, b, size=1.0):
    return tuple(p + q * size for p, q in zip(a, b))


def _dot(a, b):
    return sum(p * q for p, q in zip(a, b))


def _cross(a, b):
    return (a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0])


def _unit(a):
    size = math.sqrt(_dot(a, a))
    if size < 1e-6:
        raise ValueError("A bar needs different points, no turn back, and a top that is not along its path.")
    return tuple(p / size for p in a)


def _across(a, way):
    """The part of `a` that is square to the direction `way`."""
    return _unit(_add(a, way, -_dot(a, way)))


def _spun(a, b, angle):
    return _add(tuple(p * math.cos(angle) for p in a), b, math.sin(angle))


def _carried(top, a, b):
    """The top after a turn of the path from `a` to `b`, with no other turn."""
    half = _unit(_add(a, b))
    turned = _add(top, a, -2 * _dot(top, a))
    return _across(_add(turned, half, -2 * _dot(turned, half)), b)


def _tops(ways, pieces, closed, up):
    """The direction of the top at each point. With no `up`, the top moves along the path and turns as little as possible."""
    if up is not None:
        return [_across(up, way) for way in ways]
    # This axis of the world is never along the path at its start.
    first = min(((1, 0, 0), (0, 1, 0), (0, 0, 1)), key=lambda axis: abs(_dot(axis, ways[0])))
    tops = [_across(first, ways[0])]
    for i, piece in enumerate(pieces):
        tops.append(_carried(_carried(tops[-1], ways[i], piece), piece, ways[(i + 1) % len(ways)]))
    if not closed:
        return tops
    # After one round the top can point another way. Each ring takes the same share of the difference.
    last = tops.pop()
    rest = math.atan2(_dot(last, _cross(ways[0], tops[0])), _dot(last, tops[0]))
    return [_spun(top, _cross(way, top), -rest * i / len(tops)) for i, (top, way) in enumerate(zip(tops, ways))]


def rings_along(points, size, sides=6, closed=False, up=None):
    """The rings, and the numbers of those at a sharp corner.

    `size` is the radius of a round bar, or (width, height) of a flat one. A list gives one size for each point.
    `up` is the direction of the top of the bar, where the height is. Do not repeat the first point of a closed path.
    """
    points = [tuple(float(v) for v in p) for p in points]
    count = len(points)
    sizes = size if isinstance(size, list) else [size] * count
    if len(sizes) != count:
        raise ValueError("A bar needs one size for each point.")
    pieces = [_unit(_add(q, p, -1)) for p, q in zip(points, points[1:] + points[:1])][: None if closed else count - 1]
    before = [pieces[i - 1] if closed or i else pieces[0] for i in range(count)]
    after = [pieces[i] if closed or i < count - 1 else pieces[-1] for i in range(count)]
    ways = [_unit(_add(a, b)) for a, b in zip(before, after)]
    rings, corners = [], []
    for i, top in enumerate(_tops(ways, pieces, closed, up)):
        side = _cross(top, ways[i])
        # The ring lies on the middle line of the angle. It is wider there, so that the thickness of both pieces stays.
        half = _dot(ways[i], after[i])
        bend = _add(after[i], before[i], -1)
        if half < 1 - 1e-9:
            bend = _unit(bend)
        if half < math.cos(math.radians(FOLDED / 2)):
            raise ValueError("The path of a bar folds back.")
        if half < math.cos(math.radians(SHARP / 2)):
            corners.append(i)
        ring = []
        for across, high in _section(sizes[i], sides):
            out = _add(tuple(v * across for v in side), top, high)
            ring.append(_add(points[i], _add(out, bend, _dot(out, bend) * (1 / half - 1))))
        rings.append(ring)
    return rings, corners


def _section(size, sides):
    if isinstance(size, tuple):
        w, h = size[0] / 2, size[1] / 2
        return [(-w, -h), (w, -h), (w, h), (-w, h)]
    return [(math.cos(math.tau * i / sides) * size, math.sin(math.tau * i / sides) * size) for i in range(sides)]


def is_flat(size):
    return isinstance(size[0] if isinstance(size, list) else size, tuple)
