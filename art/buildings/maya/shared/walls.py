"""Walls along a line with round corners: clay on poles, open poles, and thick white plaster on stone."""

import math
from dataclasses import dataclass

from . import outline, palette as p


@dataclass
class Hole:
    """A hole in a wall. s is the distance of its middle from the middle of the front, along the line to the right."""

    s: float
    w: float
    low: float = 0.0  # over the foot of the wall
    high: float = 2.0


def _gaps(holes, around):
    """The holes as (from, to, low, high). A hole over the start of the line becomes two."""
    result = []
    for o in holes:
        a, b = o.s - o.w / 2, o.s + o.w / 2
        if a < 0:
            result += [(0.0, b, o.low, o.high), (around + a, around, o.low, o.high)]
        else:
            result.append((a, b, o.low, o.high))
    return sorted(result)


def _spans(gaps, around):
    spans, now = [], 0.0
    for a, b, _, _ in gaps:
        if a > now + 0.02:
            spans.append((now, a))
        now = b
    if around > now + 0.02:
        spans.append((now, around))
    return spans


def _levels(z0, z1, bands, step):
    marks = sorted({z0, z1, *(b[0] for b in bands if z0 + 0.01 < b[0] < z1 - 0.01)})
    result = [marks[0]]
    for a, b in zip(marks, marks[1:]):
        count = max(1, round((b - a) / step))
        result += [a + (b - a) * k / count for k in range(1, count + 1)]
    return result


def _strip(part, line, inner, z, color, up=True):
    """The flat top or bottom of a wall. At a sharp inner corner, two points are one."""
    for a, b, c, d in zip(line, line[1:], inner[1:], inner):
        points = [a, b, c, d] if math.dist(c, d) > 1e-4 else [a, b, c]
        part.face([(*q, z) for q in (points if up else points[::-1])], part.pick(color, 0.025))


def _run(part, line, z0, z1, thick, bands, inside, smooth, top, under):
    """One solid piece of wall. bands is a list of (up to this height, color)."""
    inner = outline.offset(line, thick)
    levels = _levels(z0, z1, bands, 0.9)

    def shade(r, _s):
        middle = (levels[r] + levels[min(r + 1, len(levels) - 1)]) / 2
        return part.pick(next((b[1] for b in bands if middle < b[0]), bands[-1][1]), 0.022)

    part.loft([[(x, y, z) for x, y in line] for z in levels], shade, smooth=smooth, top=False, closed=False)
    with part.indoors():
        half = [z1, (z0 + z1) / 2, z0] if z1 - z0 > 1.2 else [z1, z0]
        part.loft([[(x, y, z) for x, y in inner] for z in half], inside, smooth=smooth, top=False, closed=False)
        if top:
            _strip(part, line, inner, z1, top)
    if under:
        _strip(part, line, inner, z0, bands[-1][1], up=False)


def _end(part, line, z0, z1, thick, color, first):
    """The end of a wall at a hole."""
    inner = outline.offset(line, thick)
    a, b = (line[0], inner[0]) if first else (line[-1], inner[-1])
    points = [(*b, z0), (*a, z0), (*a, z1), (*b, z1)]
    part.face(points if first else points[::-1], part.pick(color, 0.02))


def wall(part, points, z0, z1, holes=(), thick=0.24, bands=None, inside=p.DAUB, smooth=False, cut=p.CUT, top=True):
    """A closed wall around a room. points come from `outline.rounded`."""
    line = [*points, points[0]]
    around = outline.length(line)
    bands = bands or [(99, p.DAUB)]
    gaps = _gaps(holes, around)
    for a, b in _spans(gaps, around):
        piece = outline.cut(line, a, b)
        _run(part, piece, z0, z1, thick, bands, inside, smooth, cut if top else None, False)
        if gaps:
            reveal = bands[-1][1]
            _end(part, piece, z0, z1, thick, reveal, True)
            _end(part, piece, z0, z1, thick, reveal, False)
    for a, b, low, high in gaps:
        piece = outline.cut(line, a, b)
        if low > 0.01:
            _run(part, piece, z0, z0 + low, thick, bands, inside, smooth, bands[-1][1], False)
        if z0 + high < z1 - 0.01:
            _run(part, piece, z0 + high, z1, thick, bands, inside, smooth, cut if top else None, True)


def light(part, points, z0, hole, thick=0.24):
    """Tells the game that the light of the room shows through this hole at night."""
    line = [*points, points[0]]
    (x, y), turn = outline.at(line, hole.s)
    with part.placed(x, y, z0 + (hole.low + hole.high) / 2, turn=turn):
        middle = part.frame.translation + part.frame.to_3x3().col[1] * thick * 0.6
        part.windows.append((middle, -part.frame.to_3x3().col[1], hole.w, hole.high - hole.low))


def poles(part, points, z0, z1, holes=(), every=0.2, size=0.055, ties=(0.3, 0.8), color=None, sides=5):
    """Upright poles side by side, with thin gaps between them and long ties of vine."""
    line = [*points, points[0]]
    around = outline.length(line)
    for a, b in _spans(_gaps(holes, around), around):
        count = max(1, round((b - a) / every))
        for k in range(count + 1):
            if not holes and k == count:
                break
            (x, y), _ = outline.at(line, min(b, a + (b - a) * k / count))
            r = size * part.rng.uniform(0.88, 1.1)
            if sides == 4:
                # Four sides with no ends: a wall of a small house has very many of them.
                part.beam((x, y, z0), (x + part.rng.uniform(-0.012, 0.012), y, z1 + 0.03), r * 1.9, r * 1.9, color or p.PALE_WOOD, ends=False, up=(0, 1, 0))
            else:
                part.rod((x, y, z0 - 0.03), (x + part.rng.uniform(-0.012, 0.012), y, z1 + 0.03), r, color or p.PALE_WOOD, sides=sides)
        tie = outline.offset(outline.cut(line, a, b) if holes else points, -size * 0.9, closed=not holes)
        for t in ties:
            part.bar([(*q, z0 + (z1 - z0) * t) for q in tie], (0.05, 0.07), p.ROPE, closed=not holes, up=(0, 0, 1))


def posts(part, places, z0, z1, r=0.09, fork=False, color=None):
    """Round trunks. A forked one carries a beam."""
    for x, y in places:
        part.rod((x, y, z0), (x, y, z1), r * 1.06, color or p.WOOD, sides=7, radius_b=r * 0.94, end_color=p.CUT_WOOD)
        if fork:
            for side in (-1, 1):
                part.rod((x, y, z1 - 0.3), (x + side * 0.2, y, z1 + 0.02), r * 0.6, color or p.WOOD, sides=5)


def door_frame(part, w, high, thick, color=None, z=0.0, out=0.05):
    """Two posts and a beam of hard wood, in the frame of a wall: x is the middle of the door, and -y looks out."""
    for side in (-1, 1):
        part.box(side * (w / 2 + 0.03), thick / 2, z, 0.14, thick + out * 2, high - 0.01, color or p.WOOD, bevel=0.0)
    part.box(0, thick / 2, z + high - 0.02, w + 0.5, thick + out * 2.6, 0.17, color or p.WOOD, bevel=0.025, bottom=True)


def pole(part, x0, x1, y, z):
    """A pole for a cloth, just before a wall that looks to -y (or behind one). Two pegs in the wall hold it."""
    part.rod((x0, y, z), (x1, y, z), 0.032, p.WOOD, sides=6)
    for x in (x0 + 0.05, x1 - 0.05):
        part.box(x, y, z - 0.075, 0.06, 0.26, 0.05, p.WOOD, bevel=0.0, bottom=True)


def curtain(part, x, y, z, w, h, color=p.RED, trim=p.CREAM, open=0.42):
    """A cloth in a door, on a round pole. One half is drawn to the left side, so people walk through on the right."""
    pole(part, x - w / 2 - 0.02, x + w / 2 + 0.02, y, z + h)
    wide, folds = w * open, 5
    grid = []
    for row in range(4):
        t = row / 3
        k = 1 - 0.25 * math.sin(math.pi * min(1.0, t * 1.3))
        grid.append([(x - w / 2 + wide * k * i / folds, y + (0.045 if i % 2 else -0.03), z + 0.12 + (h - 0.12) * t) for i in range(folds + 1)])
    part.sheet(grid, lambda r, _i: part.pick(trim if r == 0 else color, 0.02), thick=0.02)
