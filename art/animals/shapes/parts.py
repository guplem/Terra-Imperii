"""The small parts of an animal with four legs: eyes, mouth, ears and feet."""

import numpy as np

from kit.mesh import EYE, FIXED, SKIN, ellipse, rgb

from .surface import Tube, unit

HEAD_WAY = unit(np.array((0.0, -0.86, -0.51)))  # from the poll to the nose, in the rest pose
INK, HOOF = rgb("2B1F1B"), rgb("3A2C26")


def on_head(beast, along, angle, out=0.0):
    """A point on the skin of the head and its normal. `along` goes from 0 (poll) to 1 (nose), 0 degrees is the chin."""
    row = float(np.interp(along, [r[0] for r in beast.form("HEAD")], range(len(beast.form("HEAD")))))
    middle, way = beast.head.ring(row, 1, np.radians(angle))
    steps = np.linspace(0.5, 1.6, 45)
    field = beast.body.distance(middle + way * steps[:, None])
    point = middle + way[0] * steps[int(np.argmax(field > 0))]
    normal = beast.body.normal(point[None])[0]
    return point + normal * out, normal


def eyes(beast, along=0.345, angle=113, size=0.080, lid=rgb("4E3527"), iris=None):
    """Large, dark and like an almond, with an upper lid and one small light. `iris` is the color around the pupil of a cat."""
    if beast.level > 1:
        return
    head = lambda *_: {"Head": 1.0}  # noqa: E731
    size *= beast.head_long
    for sign in (1, -1):
        point, normal = on_head(beast, along, angle * sign)
        # The eye looks a little to the front, so its front corner lies deeper.
        ahead = unit(HEAD_WAY - normal * np.dot(HEAD_WAY, normal))
        over = np.cross(ahead, normal)
        over *= np.sign(over[2])

        def spot(a, wide, high, out, dx=0.0, dz=0.0):
            c, s = np.cos(a), np.sin(a)
            high *= (1 - 0.45 * abs(c) ** 3) * (0.80 if s < 0 else 1.0)
            return point + normal * out + ahead * (dx + c * wide) + over * (dz + s * high - 0.10 * size * c)

        def leaf(wide, high, out, sides, dx=0.0, dz=0.0):
            ring = [spot(2 * np.pi * i / sides, wide, high, out, dx, dz) for i in range(sides)]
            return ring if np.dot(np.cross(ring[1] - ring[0], ring[2] - ring[1]), normal) > 0 else ring[::-1]

        sides = beast.skin.by_level(12, 6)
        rim = [leaf(size * a, size * b, size * o, sides) for a, b, o in ((1.45, 1.05, -0.40), (1.14, 0.86, 0.04))]
        beast.skin.loft(rim, head, FIXED, lid, end=True)
        ball = [leaf(size * a, size * a * 0.76, size * o, sides) for a, o in ((1.0, 0.00), (0.86, 0.17) if iris is None else (0.60, 0.19), (0.50, 0.27) if iris is None else (0.36, 0.26))]
        beast.skin.loft(ball, head, EYE, INK if iris is None else lambda row, _: iris if row == 0 else INK, end=True)
        if beast.level > 0:
            continue
        beast.skin.patch(leaf(size * 0.21, size * 0.21, size * 0.33, 5, size * 0.24, size * 0.30), head, EYE, (1.0, 0.99, 0.96))
        # The lid is a small roof over the eye.
        turns = np.radians(np.linspace(8, 172, 8))
        roof = [[spot(a, size * w, size * h, size * o) for a in turns] for w, h, o in ((1.62, 1.42, -0.42), (1.30, 1.12, 0.26), (1.04, 0.74, 0.20))]
        first = len(beast.skin.points)
        out = np.cross(roof[0][1] - roof[0][0], roof[1][0] - roof[0][0])
        beast.skin.loft(roof, head, SKIN, closed=False, flip=np.dot(out, normal) < 0)
        for i, c in enumerate(beast.paint(np.array(beast.skin.points[first:]), beast.body.normal(beast.skin.points[first:]), beast)):
            beast.colors[first + i] = c * 0.86


def mouth(beast, color=rgb("3A2823"), back=0.74, angle=58, front=0.975):
    """A dark line between the lips, and the two holes of the nose."""
    if beast.level > 0:
        return
    head = lambda *_: {"Head": 1.0}  # noqa: E731
    long = beast.head_long
    for sign in (1, -1):
        line = [on_head(beast, a, (angle + b) * sign, 0.0012) for a, b in zip(np.linspace(back, front, 6), (10, 5, 2, 0, 0, 0))]
        half = [0.002 * long, *[0.0055 * long] * 5]
        rows = [[p + np.array((0, 0, w * k)) for (p, _), w in zip(line, half)] for k in (-1, 1)]
        out = np.cross(rows[0][1] - rows[0][0], rows[1][0] - rows[0][0])
        beast.skin.loft(rows, head, FIXED, color, closed=False, flip=np.dot(out, line[0][1]) < 0)
        point, normal = on_head(beast, front, 118 * sign, 0.0015)
        aside = unit(np.cross(normal, (0, 0, 1.0)))
        up = np.cross(aside, normal)
        hole = [point + long * (aside * np.cos(a) * 0.026 + up * np.sin(a) * 0.017) for a in np.arange(6) * np.pi / 3]
        if np.dot(np.cross(hole[1] - hole[0], hole[2] - hole[1]), normal) < 0:
            hole.reverse()
        beast.skin.patch(hole, head, FIXED, rgb("120C0B"))


def head_place(points, beast):
    """Where some points are on the head: `along` it from the poll (0) to the nose (1), `high` over its axis, and `near`,
    which is 1 on the head and 0 away from it.
    """
    from_poll = points - beast.rest["Head"]
    along = from_poll @ HEAD_WAY / beast.head_long
    high = from_poll @ unit(np.array((0, -0.51, 0.86))) / beast.head_long
    away = np.linalg.norm(from_poll - HEAD_WAY * np.clip(along, 0, 1)[:, None] * beast.head_long, axis=1) / beast.head_long
    return along, high, np.clip((0.75 - away) / 0.30, 0, 1)


def halter(beast, along=0.66, wide=0.085, color=rgb("4A2F22")):
    """A leather band around the nose, and a strap on each cheek up to the ears. From far the coat paints it."""
    if beast.level > 1:
        return
    head = lambda *_: {"Head": 1.0}  # noqa: E731
    out = 0.006 * beast.tall
    sides = beast.skin.by_level(14, 8)
    rings = [[on_head(beast, a, 360 * i / sides, out)[0] for i in range(sides)] for a in (along - wide / 2, along + wide / 2)]
    ahead = np.mean(rings[1], axis=0) - np.mean(rings[0], axis=0)
    middle = np.mean(rings[0], axis=0)
    flip = np.dot(np.cross(rings[0][1] - rings[0][0], ahead), rings[0][0] - middle) < 0
    beast.skin.loft(rings, head, FIXED, color, flip=flip)
    for sign in (1, -1):
        rows = [[on_head(beast, a, (angle + edge) * sign, out)[0] for a, angle in zip(np.linspace(along, 0.04, 6), (100, 108, 116, 124, 132, 140))] for edge in (-7, 7)]
        normal = on_head(beast, along, 100 * sign)[1]
        turned = np.dot(np.cross(rows[0][1] - rows[0][0], rows[1][0] - rows[0][0]), normal) < 0
        beast.skin.loft(rows, head, FIXED, color, closed=False, flip=turned)


def ear(beast, long=0.195, wide=0.056, out=(0.84, 0.16, 0.60), inside=rgb("D9BFA2"), outside=rgb("8F6440"), tip=None, face=(0.62, -0.90, -0.10), outline=(0.46, 0.60, 1.0, 0.95, 0.52, 0.04)):
    """A leaf with a hollow. Its bone turns it. `tip` is another color at the end. `face` is the way that the hollow
    looks, on the left side, and `outline` are the half widths from the root to the end.
    """
    long, wide = long * beast.tall * beast.m.ear, wide * beast.tall * beast.m.ear
    rows = beast.skin.by_level((0, 0.10, 0.22, 0.38, 0.54, 0.70, 0.86, 1.0), (0, 0.30, 0.70, 1.0), (0, 0.45, 1.0), (0, 0.45, 1.0))
    half = beast.skin.by_level(5, 3, 2, 2)  # points on each side of the leaf
    for side, sign in (("L", 1), ("R", -1)):
        base = beast.rest["Ear" + side]
        way = unit(np.array(out) * (sign, 1, 1))
        ahead = unit(np.array(face) * (sign, 1, 1))
        ahead = unit(ahead - way * np.dot(ahead, way))
        across = np.cross(way, ahead)
        rings = []
        for t in rows:
            w = wide * np.interp(t, (0, 0.12, 0.38, 0.6, 0.85, 1), outline)
            deep = 0.75 * w * (1 - 0.35 * t)
            middle = base + way * t * long + np.array((0, 0, 0.06 * long * np.sin(np.pi * t))) - ahead * long * 0.05 * t * t
            # First the back of the leaf, and then its hollow on the way home.
            spots = [(-1 + 2 * i / half, 1.0) for i in range(half + 1)] + [(1 - 2 * i / half, 0.45) for i in range(1, half)]
            rings.append([middle + across * v * w - ahead * deep * (1 - v * v) * share for v, share in spots])
        weigh = lambda *_, bone="Ear" + side: {bone: 1.0}  # noqa: E731
        beast.skin.loft(rings, weigh, SKIN, lambda r, i: inside if i >= half else tip if tip and rows[r] >= 0.7 else outside, flip=beast._turned(rings))


def long_tail(beast, sizes, shade, end=0.6):
    """A tail along its four bones. `sizes` are the half widths at the bones and at the tip, as shares of the height, and
    `shade(share)` gives the color from the root (0) to the tip (1). `end` is the length after the last bone, in bones.
    """
    h, names = beast.tall, ("Tail", "Tail2", "Tail3", "Tail4")
    line = [beast.rest[name] for name in names]
    # The open end is inside the body.
    line = [line[0] + np.array((0, -0.055, -0.045)) * h, *line, line[3] + (line[3] - line[2]) * end]
    tube = Tube([(at, w * h, w * h, w * h) for at, w in zip(line, (sizes[0], *sizes))], up=(1, 0, 0))
    last = len(line) - 1
    steps = np.linspace(0, last, beast.skin.by_level(19, 9, 6, 4))
    sides = beast.skin.by_level(7, 6, 4, 3)
    rings = [[tube.ring(s, sides)[0] + w for w in tube.ring(s, sides)[1]] for s in steps]

    def weigh(_, row):
        # Each bone takes over around its place, and the root of the tail stays with the hips.
        s = steps[row] - 1
        if s < 0.3:
            share = float(np.clip((s + 0.45) / 0.75, 0, 1))
            return {"Hips": 1 - share, names[0]: share}
        after = min(int(s + 0.5), 3)
        share = float(np.clip((s - after) / 0.9 + 0.5, 0, 1)) if after > 0 else 1.0
        return {names[after - 1]: 1 - share, names[after]: share} if share < 1 else {names[after]: 1.0}

    beast.skin.loft(rings, weigh, SKIN, lambda row, _: shade(steps[row] / last), flip=beast._turned(rings), end=True)


def paw(beast, leg):
    """A soft round foot. It has the color of the coat."""
    tube = beast.legs[leg]
    top = tube.axis[-1]
    wide, ahead, behind = tube.sizes[-1]
    bone = {leg[0] + "Toe" + leg[1]: 1.0}
    sides = beast.skin.by_level(8, 6, 4, 3)
    first = len(beast.skin.points)
    rings = [ellipse(sides, wide * w, (ahead + behind) / 2 * long, top[0], top[1] + move * beast.tall, z, start=np.pi) for w, long, move, z in ((0.98, 0.98, 0.0, top[2] + 0.004 * beast.tall), (1.16, 1.30, -0.012, top[2] * 0.5), (0.95, 1.10, -0.012, 0.0))]
    beast.skin.loft(rings, lambda *_: bone, SKIN, end=True, flip=beast._turned(rings))
    points = np.array(beast.skin.points[first:])
    for i, color in enumerate(beast.paint(points, beast.body.normal(points), beast)):
        beast.colors[first + i] = color


def hoof(beast, leg):
    """Two toes. From far away they are one."""
    tube = beast.legs[leg]
    top = tube.axis[-1]
    wide, ahead, behind = tube.sizes[-1] * 1.12
    bone = {leg[0] + "Toe" + leg[1]: 1.0}
    two = beast.level < 2
    sides = beast.skin.by_level(6, 5, 4, 3)
    for sign in (1, -1) if two else (0,):
        w = wide * (0.56 if two else 1.0)
        x = top[0] + sign * wide * 0.52
        high = ellipse(sides, w * 0.82, (ahead + behind) * 0.46, x, top[1] - 0.004 * beast.tall, top[2] + 0.006 * beast.tall, start=np.pi)
        low = ellipse(sides, w, (ahead + behind) * 0.62, x, top[1] - 0.014 * beast.tall, 0.0, start=np.pi)
        beast.skin.loft([low, high], lambda *_: bone, FIXED, HOOF, end=True)
