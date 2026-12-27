"""Lamps that hang at a wall, and the search for a free place for them.

The game puts a flame only at a marker, and only a lamp that is drawn here or a stand of the furniture gives a marker.
So no light can hang in the air.
"""

import math

from mathutils import Vector

from . import palette as c
from .bake import tree_of

# The form of the lamp at a door. A torch of wood in a ring of iron, or a bowl of oil on a hook or a small shelf.
FORMS = {"": "torch", "celts": "torch", "maya": "torch", "aksum": "torch"}
UNDER_ROOF = 0.42  # metres between the foot of a flame and the thing over it
FREE = 0.16  # the half width of the flat wall that a lamp needs


def torch(part, z=0.0):
    """A torch that leans out of its iron. The wall is at y = 0, and -y looks away from it. Returns the place of the flame."""
    part.box(0, -0.012, z - 0.36, 0.09, 0.03, 0.3, c.IRON, bevel=0.0)
    part.beam((0, -0.02, z - 0.13), (0, -0.14, z - 0.13), 0.035, 0.03, c.IRON, ends=False)
    part.box(0, -0.172, z - 0.15, 0.1, 0.1, 0.035, c.IRON, bevel=0.0, bottom=True)
    part.beam((0, -0.085, z - 0.46), (0, -0.19, z - 0.06), 0.045, 0.045, c.DARK_WOOD, ends=False)
    part.lathe(0, -0.195, z - 0.1, [(0.034, 0), (0.058, 0.07), (0.045, 0.1)], c.SOOT, sides=5)
    return (0, -0.195, z)


def bowl(part, z=0.0, color=c.CLAY):
    """A bowl of oil on a shelf of wood."""
    part.beam((0, 0.0, z - 0.105), (0, -0.29, z - 0.105), 0.13, 0.04, c.DARK_WOOD, ends=False)
    part.lathe(0, -0.18, z - 0.085, [(0.05, 0), (0.1, 0.07), (0.06, 0.055)], color, sides=6)
    return (0, -0.18, z - 0.03)


def stand(part, z=0.0):
    """A bowl of fire on three legs. It stands beside a door that has no flat wall."""
    for k in range(3):
        a = math.tau * k / 3 + math.pi / 2
        part.beam((math.cos(a) * 0.24, math.sin(a) * 0.24, 0), (math.cos(a) * 0.09, math.sin(a) * 0.09, z - 0.07), 0.035, 0.035, c.IRON, ends=False)
    part.lathe(0, 0, z - 0.13, [(0.07, 0), (0.17, 0.06), (0.18, 0.12)], lambda ring, _side: c.BRONZE if ring < 2 else c.SOOT, sides=6, smooth=False)
    return (0, 0, z)


def _wall(tree, start, way, most):
    """The place of a flat wall in this direction, and its normal. None when it is not flat or not free there."""
    side = Vector((-way.y, way.x, 0))
    spots = [tree.ray_cast(start + side * u + Vector((0, 0, v)), way, most) for u, v in ((0, 0), (-FREE, 0), (FREE, 0), (0, -0.4), (-FREE, -0.4), (FREE, -0.4), (0, 0.15))]
    if any(spot[0] is None for spot in spots):
        return None
    place, normal = spots[0][0], spots[0][1]
    flat = Vector((normal.x, normal.y, 0))
    if flat.length < 0.94 or flat.dot(way) > 0:
        return None
    flat.normalize()
    if flat.dot(-way) < 0.7 or any(abs((spot[0] - place).dot(flat)) > 0.045 for spot in spots):
        return None
    flame = place + flat * 0.2
    over = tree.ray_cast(flame, Vector((0, 0, 1)), UNDER_ROOF)
    return None if over[0] is not None else (place, flat)


def _hang(part, place, normal, draw):
    """Draws a lamp at a wall."""
    with part.placed(place.x, place.y, 0, turn=math.degrees(math.atan2(normal.x, -normal.y))):
        part.light(*draw(part, place.z), way=(0, -1, 0))


def at_door(model):
    """One lamp beside the door of each house that has light in the evening."""
    if not (model.body.windows or "Bed1" in model.markers) or model.porch.lamps:
        return
    x, y, _z, _turn = model.markers["Door"]
    tree = tree_of([model.body, model.roof])
    folk = model.name.split("/")[0] if "/" in model.name else ""
    draw = torch if FORMS.get(folk) == "torch" else bowl
    for height in (2.05, 1.9, 1.75, 1.6):
        for shift in (0.85, -0.85, 1.0, -1.0, 1.2, -1.2, 1.45, -1.45, 1.75, -1.75, 2.1, -2.1):
            found = _wall(tree, Vector((x + shift, y - 0.4, height)), Vector((0, 1, 0)), 4.0)
            if found:
                _hang(model.porch, *found, draw)
                return
    for back, shift in ((back, shift) for back in (0.45, 0.2, -0.05) for shift in (1.05, -1.05, 1.4, -1.4, 1.75, -1.75)):
        foot = Vector((x + shift, y + back, 1.3))
        floor = tree.ray_cast(foot, Vector((0, 0, -1)), 1.5)[0]
        low = floor.z if floor else 0.0
        around = [Vector((math.cos(a), math.sin(a), 0)) for a in (math.tau * k / 8 for k in range(8))]
        if low < 0.4 and not any(tree.ray_cast(Vector((foot.x, foot.y, low + height)), way, 0.27)[0] for way in around for height in (0.3, 0.8, 1.2)):
            with model.porch.placed(foot.x, foot.y, low):
                model.porch.light(*stand(model.porch, 0.95))
            return
    raise ValueError(f"{model.name} has no place for a lamp at its door. Draw one into `model.porch`.")


def in_room(model):
    """A small lamp for the evening, in each home and each workshop with windows that has no other lamp."""
    if not (model.body.windows or "Bed1" in model.markers) or model.lamps():
        return
    tree = tree_of([model.body, model.interior])
    fires = [fire for part in model.drawn() for fire, _in_room in part.fires]
    # The lamp hangs where the family sits, or beside the work.
    kinds = ("Seat", "Bed", "Mat", "Work", "Store")
    spots = sorted((kinds.index(name.rstrip("0123456789")), name) for name in model.markers if name.rstrip("0123456789") in kinds)
    starts = [Vector((*model.markers[name][:2], 0)) for _kind, name in spots]
    floor = model.markers["Bed1"][2] - 0.5 if "Bed1" in model.markers else min(model.markers[name][2] for _kind, name in spots)
    for height in (1.65, 1.45, 1.25):
        for start in starts:
            for k in range(16):
                a = math.tau * k / 16
                found = _wall(tree, start + Vector((0, 0, max(floor, 0) + height)), Vector((math.cos(a), math.sin(a), 0)), 4.0)
                # The wall behind a fire is hot, and it has light already.
                if found and all((found[0] - fire).to_2d().length > 0.7 for fire in fires):
                    _hang(model.interior, *found, bowl)
                    return
    raise ValueError(f"{model.name} has no wall for a lamp in its room. Draw one with `furniture.lamp`.")
