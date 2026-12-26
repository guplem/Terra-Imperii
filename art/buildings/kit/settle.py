"""Moves faces apart that lie in one plane, because they flicker in the game.

Two pieces often end in the same plane, such as a door post and its wall. The card then shows one or the other, and it
changes with each step of the camera. This module finds such faces and moves the smaller one a little, so a script needs
no small numbers for it. The faces of one wall or floor (single faces, not pieces) never move.
"""

import numpy as np
from mathutils import Vector

from .mesh import Face, flat_normal

GAP = 0.0056  # metres: a little more than `leastGap` in scripts/lib/flicker.ts, which says why
PARALLEL = 0.994
MOST = 0.04  # a longer way would change the look of a piece: the test names what stays
AREA = 0.0002
FLAT = 0.0003
ROUNDS = 20


class _Plane:
    """One face with what the search needs."""

    def __init__(self, face):
        self.face = face
        self.points = face.points
        self.normal = flat_normal(self.points)
        self.area = _area(self.points)


def _area(points):
    total = Vector((0, 0, 0))
    for p, q in zip(points[1:], points[2:]):
        total += (p - points[0]).cross(q - points[0])
    return total.length / 2


def _split(part):
    """Cuts each face that is not flat into triangles. Else the file could hold other triangles than this search sees."""
    result = []
    for face in part.faces:
        way = flat_normal(face.points)
        if len(face.points) == 3 or all(abs((p - face.points[0]).dot(way)) < FLAT for p in face.points):
            result.append(face)
            continue
        for i in range(1, len(face.points) - 1):
            pick = [[values[0].copy(), values[i].copy(), values[i + 1].copy()] for values in (face.points, face.normals)]
            result.append(Face(*pick, [face.colors[k] for k in (0, i, i + 1)], face.inside, face.solid, face.loose, face.made))
    part.faces = result


def _shared(a, b):
    """The part of the face a that has b over or under it."""
    shared = [p.copy() for p in a.points]
    for start, end in zip(b.points, b.points[1:] + b.points[:1]):
        inward = b.normal.cross(end - start)
        if inward.length < 1e-9:
            continue
        shared = _keep(shared, lambda p, i=inward, s=start: (p - s).dot(i))
    for side in (1, -1):
        shared = _keep(shared, lambda p, s=side: GAP - 1e-4 + s * (p - b.points[0]).dot(b.normal))
    return shared if len(shared) > 2 and _area(shared) > AREA else []


def _keep(points, value):
    result = []
    for before, point in zip(points[-1:] + points[:-1], points):
        a, b = value(before), value(point)
        if (a >= 0) != (b >= 0):
            result.append(before.lerp(point, a / (a - b)))
        if b >= 0:
            result.append(point)
    return result


def _pairs(planes, moved):
    """Faces that look the same way and whose boxes touch. `moved` limits the search to the pieces that changed."""
    low = np.array([[min(p[i] for p in one.points) for i in range(3)] for one in planes]) - GAP
    high = np.array([[max(p[i] for p in one.points) for i in range(3)] for one in planes])
    ways = np.array([tuple(one.normal) for one in planes])
    solid = np.array([one.face.solid for one in planes])
    loose = np.array([one.face.loose for one in planes])
    for i, one in enumerate(planes):
        if moved is not None and one.face.solid not in moved:
            continue
        near = (low <= high[i]).all(axis=1) & (high >= low[i]).all(axis=1) & (solid != solid[i])
        near &= (ways @ ways[i] > PARALLEL) & (loose | loose[i])
        for j in np.flatnonzero(near):
            # When both changed, each pair comes once.
            if j > i or (moved is not None and planes[j].face.solid not in moved):
                yield one, planes[j]


def settle(*parts):
    """The parts stand together in the game, so their faces must not meet either. Returns the number of moves."""
    moved, total = None, 0
    for round_ in range(ROUNDS):
        solids = {}
        for part in parts:
            _split(part)
            for face in part.faces:
                solids.setdefault(face.solid, []).append(face)
        faces = [face for part in parts for face in part.faces]
        planes = [one for one in map(_Plane, faces) if one.area > AREA]
        ways = {}
        for one, two in _pairs(planes, moved):
            small, large = (one, two) if (not one.face.loose, one.area) < (not two.face.loose, two.area) else (two, one)
            shared = _shared(small, large)
            if not shared:
                continue
            lifts = [(p - large.points[0]).dot(large.normal) for p in shared]
            forward, back = GAP - min(lifts), GAP + max(lifts)
            way = forward if forward <= back + 0.002 or round_ > 5 else -back
            if abs(way) <= MOST:
                known = ways.get(id(small.face))
                if known is None or abs(way) > abs(known[1]):
                    ways[id(small.face)] = (small, way)
        if not ways:
            break
        moved = set()
        for small, way in ways.values():
            corners = {tuple(round(v, 5) for v in p) for p in small.points}
            step = small.normal * way
            touched = [p for face in solids[small.face.solid] for p in face.points if tuple(round(v, 5) for v in p) in corners]
            for point in touched:
                point += step
            moved.add(small.face.solid)
        total += len(ways)
    return total
