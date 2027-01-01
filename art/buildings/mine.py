"""The iron mine: a hole in a red slope, held open by props of wood, and a shed for the picks."""

from kit import furniture, palette as c, props, stages

import quarry

RUST = [c.rgb(code) for code in ("8A4A36", "9C5740", "74392A", "A8654A")]
CUTTERS = ((-0.2, 0.55, 0.02, 180), (2.0, 0.55, 0.02, 180))


def build(m):
    b = m.body
    _ground(b)
    _slope(b)
    _mouth(b)
    _things(b)
    quarry._shed(m, mason=False)
    m.marker("Door", 0.2, -4.6, 0)
    m.work(*CUTTERS)
    m.marker("Store", 1.7, -3.2, 0.02)
    m.marker("StockStonePick_1x1x2", -2.4, -3.3, 0.02)
    m.marker("SiteStone_2x1x2", -3.2, -5.3, 0)
    m.marker("SiteWood_4x1x4_posts", 1.6, -5.4, 0)
    # The goods of iron.
    m.marker("StockOre_2x1x2_each3", -2.31, -3.88, 0.02)
    m.marker("StockMetalPick_1x1x2", -2.92, -2.81, 0.02)
    _site(m.stages)


def _ground(b):
    furniture.ground(b, [(-5.6, -3.6), (-1.0, -4.7), (4.2, -4.4), (5.9, -1.5), (5.8, 3.0), (3, 5.0), (-3, 5.0), (-5.9, 2.6), (-6.0, -1.0)], 0.02, color=RUST[2], own=True)


def _slope(b):
    """Red rocks around a dark way into the hill."""
    with b.seeded(11):
        for x, y, z, s in ((-2.4, 2.6, 0, 2.4), (3.4, 2.6, 0, 2.6), (-4.3, 3.4, 0, 2.2), (4.8, 3.6, 0, 1.8), (-1.6, 3.8, 1.2, 2.4), (2.6, 3.9, 1.3, 2.5),
                           (0.6, 4.0, 2.1, 2.9), (-3.4, 3.9, 1.0, 1.9), (4.0, 4.0, 1.0, 1.9), (0.5, 4.5, 0, 2.6)):
            b.lump(x, y, z, (s, s * 0.85, s * 0.75), RUST, sides=7, rough=0.2)
    for x, y, z, s in ((-2.8, 4.4, 2.5, 0.7), (2.4, 4.3, 3.0, 0.8), (-5.4, 3.0, 0, 0.7), (5.4, 2.4, 0, 0.6)):
        props.bush(b, x, y, z, s)


def _mouth(b, beams=True):
    # The dark of the way in.
    b.face([(-0.35, 1.9, 0.03), (1.55, 1.9, 0.03), (1.45, 1.9, 1.85), (-0.25, 1.9, 1.85)], c.SOOT)
    for y in (1.2, 1.8):
        for x in (-0.45, 1.65):
            b.beam((x, y, 0), (x + (0.1 if x < 0 else -0.1), y, 1.9), 0.2, 0.2, c.WOOD, bevel=0.03, up=(1, 0, 0))
        if beams:
            b.beam((-0.65, y, 2.0), (1.85, y, 2.0), 0.22, 0.22, c.DARK_WOOD, bevel=0.03)
    if beams:
        for k in range(6):
            b.box(-0.35 + k * 0.38, 1.6, 2.11, 0.33, 1.0, 0.07, c.PALE_WOOD, bevel=0.0)


def _things(b):
    r = b.rng
    for _ in range(18):
        s = r.uniform(0.15, 0.4)
        x, y = r.uniform(2.9, 4.8), r.uniform(-1.2, 1.0)
        b.lump(x, y, 0, (s, s, s * 0.7), RUST, sides=5)
    props.basket(b, -1.0, 0.9, 0.02, 0.6, fill=RUST[0])
    for x in (-2.2, -1.9):
        b.rod((x, -0.1, 0.1), (x + 0.1, 1.7, 0.12), 0.09, c.WOOD, sides=6, end_color=c.PALE_WOOD)


def _site(parts):
    one, two, three = parts
    x0, x1, y0, y1 = quarry.SHED
    for part in parts:
        _ground(part)
        _slope(part)
    stages.marked(one, -0.6, 0.6, 1.8, 2.0, pile=False, earth=False)
    quarry._posts(two)
    _mouth(two, beams=False)
    quarry._posts(three)
    quarry._beams(three)
    _mouth(three)
