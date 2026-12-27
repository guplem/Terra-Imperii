"""Bakes the soft shadow between the parts of a body into each point, so that no texture is necessary."""

import math

from mathutils import Vector
from mathutils.bvhtree import BVHTree

REACH = 0.22  # metres: a surface nearer than this makes a shadow
RAYS = 24
SHADOW = (0.46, 0.33, 0.36)  # warm, as on the buildings
WARM = (0.86, 1.05, 1.02)  # how much the bottom of a fold takes from each color


def _dome():
    result = []
    for i in range(RAYS):
        t = (i + 0.5) / RAYS
        r, a = math.sqrt(t), i * 2.399963
        result.append(Vector((r * math.cos(a), r * math.sin(a), math.sqrt(1 - t))))
    return result


DOME = _dome()


def _tree(skin, options):
    faces = [face[0] for face in skin.faces if face[3] in options]
    return BVHTree.FromPolygons([tuple(p) for p in skin.points], faces)


def bake(skin):
    """Sets `skin.light`: a color for each point that multiplies the color of its faces."""
    options = {face[3] for face in skin.faces}
    trees = {option: _tree(skin, {0, option}) for option in options}
    owner = {}
    for corners, _, _, option in skin.faces:
        for i in corners:
            owner[i] = option
    known = {}
    # From far, a dark shade makes a person look like dust.
    soft = 0.6 if skin.level >= 2 else 0.0
    skin.light = []
    for i, (p, n) in enumerate(zip(skin.points, skin.normals)):
        option = owner.get(i, 0)
        key = (option, *(round(v, 4) for v in p), *(round(v, 1) for v in n))
        if key not in known:
            known[key] = _open(trees[option], Vector(p), Vector(n))
        light = known[key] + (1 - known[key]) * soft
        skin.light.append(tuple((s + (1 - s) * light) * (1 - (1 - skin.tones[i]) * warm) for s, warm in zip(SHADOW, WARM)))


def _open(tree, point, normal):
    turn = Vector((0, 0, 1)).rotation_difference(normal).to_matrix()
    start = point + normal * 0.006
    dark = 0.0
    for ray in DOME:
        way = turn @ ray
        gone, at = 0.0, start
        for _ in range(3):
            place, face, _, distance = tree.ray_cast(at, way, REACH - gone)
            if place is None:
                break
            gone += distance
            if face.dot(way) < 0:
                dark += 1 - gone / REACH
                break
            at, gone = place + way * 0.001, gone + 0.001
            if gone >= REACH:
                break
    return min(1.0, max(0.0, (1 - dark / RAYS - 0.08) / 0.84)) ** 0.9
