"""The granary: a tall barn on high feet of stone, with an open front. The wind goes below it and through it, so the food stays dry."""

import contextlib

from kit import furniture, palette as c, props, walls

from craft import frame
from craft.frame import Room
from shared import palette as p, yard

FLOOR, FOOT = 1.38, 1.26
# Between the posts, the front is open, and so are a part of each side and the middle of the back. A player sees the sacks from far.
OPEN = [walls.gap(u, 1.72, 2.5, 0.12) for u in (1.08, 3.0, 4.92)]
BARN = Room(-3.0, -1.8, 3.0, 4.35, 3.0, [
    OPEN,
    [walls.gap(1.25, 1.72, 2.5, 0.12), walls.slit(3.4, z=2.0, h=0.5), walls.slit(4.9, z=2.0, h=0.5)],
    [walls.slit(1.08, z=2.0, h=0.5), walls.gap(3.0, 1.72, 2.5, 0.12), walls.slit(4.92, z=2.0, h=0.5)],
    [walls.slit(1.25, z=2.0, h=0.5), walls.slit(2.75, z=2.0, h=0.5), walls.gap(4.9, 1.72, 2.5, 0.12)],
], bays=1.6, foot=FOOT)
X0, Y0, X1, Y1 = BARN.x0, BARN.y0, BARN.x1, BARN.y1
PORCH = Y0 - 1.05
CREAM = [c.rgb(code) for code in ("D9C39A", "DFCBA4", "D3BB90", "E1CFAB")]  # white earth in the mud keeps the beetles out


@contextlib.contextmanager
def _pale():
    before = p.MUD
    p.MUD = CREAM
    try:
        yield
    finally:
        p.MUD = before


def build(m):
    b = m.body
    _feet(b)
    with _pale():
        BARN.mud(b)
    BARN.timber(b)
    # A short eave: the player looks below it and sees how full the front is.
    roof = BARN.roof(m.roof, 2.45, eave=0.24, ridge=0.55, layers=6)
    roof.draw()
    _porch(b)
    _things(b)
    with b.indoors():
        furniture.boards(b, X0 + 0.25, Y0 + 0.02, X1 - 0.25, Y1 - 0.25, FLOOR, 0.42, c.PALE_WOOD)
    _inside(m.interior)
    m.marker("Door", 0, -5.9, 0)
    m.work((0, PORCH + 0.5, FLOOR), (0, 1.1, FLOOR, 180))
    m.marker("Store", 0, 2.3, FLOOR)
    m.marker("Corner1", -4, -5, 0)
    m.marker("Corner2", 4, 5, 0)
    # The last sacks stand behind the way and on the porch, so a player sees from far that no more goes in.
    m.marker("StockGrain_4x5x3_each4", -1.63, -0.27, FLOOR)
    m.marker("StockGrain_3x2x2_each4_then2", -0.45, 3.32, FLOOR)
    m.marker("StockGrain_3x1x1_each3_then3", -1.8, -2.33, FLOOR)
    m.marker("StockGrain_3x1x1_each3_then4", 1.8, -2.33, FLOOR)
    m.marker("StockBread_3x3x3_each8", 1.65, -0.42, FLOOR)
    m.marker("StockFlour_2x2x1_each4", -2.1, 2.0, FLOOR)
    m.marker("StockPot_2x2x2_each5", 2.2, 1.15, FLOOR)
    m.marker("StockBerries_1x1x3", 2.3, 2.0, FLOOR)
    m.marker("StockGreens_1x1x3", 2.3, 2.75, FLOOR)
    m.marker("StockMeat_1x1x3", 2.3, 3.5, FLOOR)
    m.marker("SiteWood_5x1x3", 2.75, -5.95, 0)
    m.marker("SiteStone_2x1x2", 0.75, -5.9, 0)
    m.marker("SiteStraw_2x1x2", -1.4, -5.9, 0)
    frame.site(m, [BARN], [roof], _open)


def _open(part, stage):
    _feet(part, beams=stage > 1)
    if stage > 1:
        part.box(0, (Y0 + Y1) / 2, FOOT - 0.02, X1 - X0 - 0.5, Y1 - Y0 - 0.5, 0.08, c.PALE_WOOD, bevel=0.0, bottom=True)
        _porch(part)


def _feet(b, beams=True):
    """High stones with a wide flat one on top. A mouse climbs up, but it does not get around the edge."""
    r = b.rng
    for i in range(4):
        for k in range(4):
            x, y = X0 + 0.2 + (X1 - X0 - 0.4) * i / 3, Y0 + 0.2 + (Y1 - Y0 - 0.4) * k / 3
            size = r.uniform(0.4, 0.48)
            b.lathe(x, y, -0.05, [(size * 0.72, 0), (size * 0.6, 0.35), (size * 0.5, 0.8)], p.FIELD_STONE[k % 4], sides=8, wobble=0.07)
            b.lathe(x, y, 0.72, [(size * 0.5, 0), (size * 1.02, 0.07), (size * 0.96, 0.18), (size * 0.55, 0.25)], p.FIELD_STONE[(i + k) % 4], sides=10, wobble=0.06)
    if beams:
        for k in range(4):
            y = Y0 + 0.2 + (Y1 - Y0 - 0.4) * k / 3
            b.beam((X0 - 0.14, y, FOOT - 0.16), (X1 + 0.14, y, FOOT - 0.16), 0.26, 0.24, c.DARK_WOOD, bevel=0.02)


def _porch(b):
    """Boards before the front, on two posts, with a stair. The load comes up on a shoulder."""
    count = 9
    for i in range(count):
        b.box(X0 + 0.1 + (X1 - X0 - 0.2) * (i + 0.5) / count, (PORCH + Y0 - 0.1) / 2, FLOOR - 0.09, (X1 - X0 - 0.2) / count - 0.015, Y0 - 0.1 - PORCH, 0.08, c.PALE_WOOD, bevel=0.0, bottom=True)
    b.beam((X0 + 0.05, PORCH + 0.13, FLOOR - 0.2), (X1 - 0.05, PORCH + 0.13, FLOOR - 0.2), 0.2, 0.18, c.DARK_WOOD, bevel=0.02)
    for x in (-2.8, -1.05, 1.05, 2.8):
        b.box(x, PORCH + 0.13, 0, 0.19, 0.19, FLOOR - 0.3, c.WOOD, bevel=0.02)
    furniture.steps(b, 0, PORCH, FLOOR, 1.35, 7, rise=0.195, run=0.27, color=c.WOOD)
    # A rail at each side of the stair keeps the load and its carrier up there.
    for side in (-1, 1):
        for x in (0.85, 2.8):
            b.box(side * x, PORCH + 0.1, FLOOR, 0.1, 0.1, 0.86, c.WOOD, bevel=0.015)
        b.beam((side * 0.72, PORCH + 0.1, FLOOR + 0.88), (side * 2.92, PORCH + 0.1, FLOOR + 0.88), 0.09, 0.11, c.DARK_WOOD, bevel=0.015)


def _things(b):
    # Empty baskets wait for the next load. Nothing here looks like food, because only the true stock says how full it is.
    yard.basket(b, 1.45, PORCH - 0.55, 0.02, 0.6)
    yard.basket(b, 2.1, PORCH - 0.4, 0.02, 0.48)
    yard.field_stones(b, [(-3.6, -4.5), (-1.4, -4.9), (1.4, -4.9), (3.6, -4.5), (3.7, 4.6), (-3.7, 4.6)], 6, keep=[(0, -4.2, 1.2), (-1.9, -3.4, 0.9), (1.8, -3.4, 0.9)])


def _inside(i):
    props.dolium(i, 1.35, 3.65, FLOOR, 0.6)
    yard.basket(i, 0.95, 1.3, FLOOR, 0.44)
