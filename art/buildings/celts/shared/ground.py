"""Yards, banks of earth, and the three steps of a Celtic building site: holes for posts, woven walls, the poles of the roof."""

import math

from kit import furniture, props, stages

from . import goods, palette as p, walls


def yard(part, points, z=0.02, color=None, soft=2, over=False):
    """Beaten earth. Its edge goes down into the land. With over it lies on another floor, so its edge stays up."""
    if over:
        points, soft = furniture._soft(points, soft), 0
    furniture.ground(part, points, z, color=color or p.EARTH, soft=soft, rings=5 if soft == 1 else 4, floor=True if over else None)


def floor(part, corners, z, inset=0.12, color=None):
    """The clay floor of a house, up to its walls."""
    x, y = sum(q[0] for q in corners) / len(corners), sum(q[1] for q in corners) / len(corners)
    points = [(a - math.copysign(inset, a - x), b - math.copysign(inset, b - y)) for a, b in corners]
    # Points along each side give the soft shadow a place to live.
    line = [(a[0] + (b[0] - a[0]) * k / 3, a[1] + (b[1] - a[1]) * k / 3) for a, b in zip(points, points[1:] + points[:1]) for k in range(3)]
    furniture.ground(part, line, z, color=color or p.EARTH, soft=0, rings=4)


def bank(part, points, height=0.35, wide=0.9):
    """Heaped earth with grass along a line. It has a round back and flat ends."""
    rings = []
    for i, (x, y) in enumerate(points):
        before, after = points[max(i - 1, 0)], points[min(i + 1, len(points) - 1)]
        way = math.atan2(after[1] - before[1], after[0] - before[0])
        nx, ny = math.sin(way), -math.cos(way)  # to the right of the line
        tall = height * (1.0 if 0 < i < len(points) - 1 else 0.55) * part.rng.uniform(0.9, 1.08)
        shape = [(0.5, 0.0), (0.42, 0.45), (0.18, 0.95), (-0.18, 0.95), (-0.42, 0.45), (-0.5, 0.0)]
        rings.append([(x - nx * k * wide, y - ny * k * wide, tall * h - (0.02 if h == 0 else 0)) for k, h in shape])
    part.loft(rings, p.GRASS, closed=False, top=False, vary=0.05)
    shade = part.pick(p.GRASS)
    part.face(rings[0][::-1], shade)
    part.face(rings[-1], shade)


# --- the building site ---------------------------------------------------------------------------------


def marked(part, x0, y0, x1, y1, posts=()):
    """Stakes with ropes, holes with dark earth beside them, and oak trunks that wait."""
    yard(part, [(x0 - 0.6, y0 - 0.6), ((x0 + x1) / 2, y0 - 0.9), (x1 + 0.6, y0 - 0.6), (x1 + 0.8, (y0 + y1) / 2), (x1 + 0.6, y1 + 0.6), ((x0 + x1) / 2, y1 + 0.8), (x0 - 0.6, y1 + 0.6), (x0 - 0.8, (y0 + y1) / 2)], 0.03)
    stages.marked(part, x0, y0, x1, y1, pile=False, earth=False)
    for x, y in posts:
        part.lathe(x, y, 0.03, [(0.32, 0), (0.26, 0.11), (0.17, 0.11), (0.14, 0.015)], p.DARK_EARTH, sides=8, smooth=False, wobble=0.05)


def timber(part, x, y, length=2.6, count=5, turn=80.0):
    """Trunks with their bark, and squared beams beside them."""
    props.log_pile(part, x, y, 0.03, length=length, across=count, rows=2, radius=0.12, turn=turn, stakes=False)


def clay_pit(part, x, y, size=0.7):
    """Wet clay with straw for the walls."""
    part.lathe(x, y, 0.02, [(size, 0), (size * 0.9, 0.13), (size * 0.74, 0.14), (size * 0.66, 0.05)], p.DARK_EARTH, sides=11, smooth=False, top=False, wobble=0.05)
    part.lathe(x, y, 0.03, [(size * 0.72, 0.02), (size * 0.2, 0.07)], p.DAUB_DARK, sides=11)
    goods.straw_heap(part, x + size * 1.5, y + 0.1, 0.02, size * 1.2)
    props.tool(part, x + size * 0.4, y + 0.1, 0.05, "shovel", turn=30, tilt=16, length=1.25)


def house_site(m, corners, height, roof, turn=0.0, door=(0, 1.0, 1.4), inner=(), pit=(0.0, 0.0), trunks=(0.6, 0.8), row=0.21, upto=0.5):
    """All three steps of a house with four sides. `roof` is the Roof of the ready house, in the frame of turn.

    door is (side, middle, width). inner lists the free posts of the house.
    """
    one, two, three = m.stages
    x0, y0, x1, y1 = min(a for a, _ in corners), min(b for _, b in corners), max(a for a, _ in corners), max(b for _, b in corners)
    spots = []
    for a, b in zip(corners, corners[1:] + corners[:1]):
        count = max(1, round(math.dist(a, b) / 1.9))
        spots += [(a[0] + (b[0] - a[0]) * i / count, a[1] + (b[1] - a[1]) * i / count) for i in range(count)]
    side, middle, wide = door
    a, b = corners[side], corners[(side + 1) % 4]
    long = math.dist(a, b)
    gate = [(a[0] + (b[0] - a[0]) * u / long, a[1] + (b[1] - a[1]) * u / long) for u in (middle - wide / 2, middle + wide / 2)]
    spots = [s for s in spots if math.dist(s, ((gate[0][0] + gate[1][0]) / 2, (gate[0][1] + gate[1][1]) / 2)) > wide / 2 + 0.3] + gate
    marked(one, x0, y0, x1, y1, [*spots, *inner])
    timber(one, *trunks, length=min(3.0, (y1 - y0) * 0.6))
    for part, share in ((two, 0.5), (three, 1.0)):
        yard(part, [(x0 - 0.5, y0 - 0.5), (x1 + 0.5, y0 - 0.5), (x1 + 0.5, y1 + 0.5), (x0 - 0.5, y1 + 0.5)], 0.03)
        for x, y in spots:
            part.rod((x, y, 0), (x, y, height + 0.02), 0.095, p.OAK, sides=6, end_color=p.PALE_OAK[0])
        for x, y in inner:
            part.rod((x, y, 0), (x, y, height + 0.02), 0.12, p.OAK, sides=6, end_color=p.PALE_OAK[0])
        for n, (a, b) in enumerate(zip(corners, corners[1:] + corners[:1])):
            size = math.dist(a, b)
            spans = [(0.0, middle - wide / 2), (middle + wide / 2, size)] if n == side else [(0.0, size)]
            for low, high in spans:
                ends = [(a[0] + (b[0] - a[0]) * u / size, a[1] + (b[1] - a[1]) * u / size) for u in (low, high)]
                walls.woven(part, *ends, height * share - 0.05, bay=0.8, row=row, over=0.1)
    clay_pit(two, *pit)
    # Beams on the posts, then the poles, and the first straw at the eave.
    for a, b in zip(corners, corners[1:] + corners[:1]):
        three.beam((*a, height + 0.03), (*b, height + 0.03), 0.17, 0.15, p.PALE_OAK)
    with three.placed(turn=turn):
        roof.rafters(three, step=1.15, color=p.PALE_OAK, battens=4)
        roof.straw(three, cell=0.95, upto=upto)
