"""One shed of the round war harbor. Two columns stand at the water, a galley sleeps on its slip, and the gear lies above."""

from kit.mesh import EARTH

from shared import boats, goods, ground, palette as p, roofs, signs, walls
from shared.line import merlons, parapet

X, Y0, Y1, H = 3.95, -4.4, 9.7, 4.6
F = 0.3
WATER = -10.4  # the front of the two stone arms
SLIP = 1.9  # half the width of the slip
T = 0.4
CORNERS = walls.rectangle(-X, Y0, X, Y1)
UPPER = walls.rectangle(-X, 3.4, X, Y1)
TOP = H + roofs.UP


def build(m):
    b = m.body
    side = [walls.gap(u, 1.9, 2.3, 1.45) for u in (2.3, 5.4, 8.5, 11.6)]
    walls.enclosure(b, CORNERS, H, [[walls.gap(X, 6.7, H - 0.5, 0.0)], side, [walls.window(2.4, 0.8, 1.0, 2.2), walls.window(5.5, 0.8, 1.0, 2.2)], side], inside=[(1.2, p.SANDSTONE[1]), (9, p.LIME)], thick=T, step=1.7, foot=1.7, posts=())
    for i in (1, 3):
        for u in (0.35, 3.85, 6.95, 10.05, 13.7):
            walls.post(b, CORNERS[i], CORNERS[(i + 1) % 4], u, H - 0.3)
    for u in (0.35, 3.95, 7.55):
        walls.post(b, CORNERS[2], CORNERS[3], u, H - 0.3)
    _slip(b)
    _front(b)
    with b.indoors():
        # The hull rests on the two rails, so the ship leans as much as the slip climbs.
        boats.galley(b, 0, 1.7, 0.47, tilt=2.57)
    _roof(m.roof)
    _gear(m.interior)
    m.marker("Door", 3.0, WATER - 0.9, 0)
    m.work((2.3, 0.3, F, -90), (-2.3, 3.4, F, 90), (2.3, 5.6, F, -90))
    m.marker("Store", 2.6, 8.3, F)
    _site(m.stages)


def _slip(b, planks=True):
    """The floor of stone, two arms into the harbor, and the ramp of cedar between them."""
    middle = (SLIP + X) / 2 + 0.12
    for side in (-1, 1):
        for k in range(3):
            deep = (Y0 + 0.35 - WATER) / 3
            b.box(side * middle, WATER + deep * (k + 0.5), 0, X + 0.24 - SLIP, deep - 0.015, F, p.SANDSTONE, bevel=0.04)
        with b.indoors():
            for k in range(6):
                deep = (Y1 - T - Y0 - 0.35) / 6
                b.box(side * (SLIP + X - T) / 2, Y0 + 0.35 + deep * (k + 0.5), 0, X - T - SLIP, deep - 0.012, F, p.SANDSTONE, bevel=0.0)
    low, high = 0.04, 0.94
    count = 24
    for k in range(count if planks else 0):
        y = WATER + 1.4 + (Y1 - T - WATER - 1.6) * k / (count - 1)
        t = (y - WATER) / (Y1 - WATER)
        with b.indoors():
            b.box(0, y, 0, 2 * SLIP - 0.12, 0.34, low + (high - low) * t - 0.12, p.CEDAR if k % 2 else p.DARK_CEDAR, bevel=0.0)
    if planks:
        for x in (-0.5, 0.5):
            with b.indoors():
                b.beam((x, WATER + 1.3, 0.0), (x, Y1 - T - 0.1, 0.82), 0.22, 0.14, p.PALE_WOOD)
    with b.floor_of(EARTH):
        b.face([(-SLIP, Y0 + 0.35, 0.012), (SLIP, Y0 + 0.35, 0.012), (SLIP, Y1 - T, 0.012), (-SLIP, Y1 - T, 0.012)], p.EARTH[1])


def _water(b):
    """A piece of the harbor: it lies between the arms, and its last wave runs out on the ground."""
    rows = [WATER - 0.35, WATER + 0.6, WATER + 2.4, WATER + 4.2, Y0 + 0.36]
    for a, c in zip(rows, rows[1:]):
        for x in (-SLIP, 0):
            b.face([(x, a, 0.1 if a > WATER else 0.015), (x + SLIP, a, 0.1 if a > WATER else 0.015), (x + SLIP, c, 0.1), (x, c, 0.1)], b.pick(p.WATER, 0.03))


def _front(b):
    _water(b)
    for x in (-3.25, 3.25):
        signs.column(b, x, Y0 - 0.42, F, H - F, 0.27, sides=12)
    # Stones for the ropes, and what waits on the quay.
    for x, y in ((-2.5, -9.7), (2.5, -9.7), (-3.6, -7.2)):
        b.lathe(x, y, F, [(0.17, 0), (0.12, 0.1), (0.12, 0.34), (0.19, 0.4), (0.16, 0.5)], p.SANDSTONE[1], sides=8, smooth=False)
    goods.rope(b, -3.55, -8.9, F, 0.32)
    goods.anchor(b, -3.05, -6.2, F, turn=8)
    goods.jar(b, 3.98, -5.6, F, 0.95, tilt=0)
    goods.basket(b, 3.75, -6.4, F, 0.5, fill=p.FISH)


def _roof(r):
    low, high = CORNERS[0], CORNERS[2]
    # The beam over the columns carries the front of the store.
    r.box(0, Y0 - 0.42, H, 2 * X + 0.1, 0.95, 0.42, p.LIME, bevel=0.0, bottom=True)
    r.box(0, Y0 - 0.46, H + 0.42, 2 * X + 0.3, 1.1, 0.12, p.SANDSTONE[0], bevel=0.0, bottom=True)
    signs.crescent(r, 0, Y0 - 0.9, H + 0.19, 0.2, thick=0.04)
    for k in (-3, -2, -1, 1, 2, 3):
        signs.disc(r, k * 1.05, Y0 - 0.9, H + 0.2, 0.1, p.BLUE, 0.03, sides=8)
    r.face([(low[0] + 0.02, low[1], H + 0.03), (low[0] + 0.02, high[1] - 0.02, H + 0.03), (high[0] - 0.02, high[1] - 0.02, H + 0.03), (high[0] - 0.02, low[1], H + 0.03)], p.CEDAR[0])
    front = walls.rectangle(-X, Y0 - 0.85, X, 3.6)
    roofs.floor(r, -X + 0.1, Y0 - 0.8, X - 0.1, 3.6, TOP + 0.02, p.ROOF)
    parapet(r, front, H + 0.02, TOP + 0.5)
    merlons(r, front, TOP + 0.5, step=1.05, size=0.56, thick=0.22, sides=(0,))
    hole = dict(w=0.6, h=0.7, z=1.0)
    walls.upper(r, UPPER, H, 2.5, [[walls.window(3.95, 1.5, 1.9, 0.28, bars=0, shutter=p.BLUE)], [walls.window(1.7, **hole), walls.window(4.5, **hole)], [walls.window(2.2, **hole), walls.window(5.7, **hole)], [walls.window(1.7, **hole), walls.window(4.5, **hole)]])
    roofs.terrace(r, UPPER, H + 2.5, 0.35, beams=0)
    goods.rack(r, 1.2, 8.7, H + 2.5 + roofs.UP, count=5, size=0.9)
    goods.basket(r, -2.6, 5.0, H + 2.5 + roofs.UP, 0.6, fill=p.FISH)
    goods.rug(r, -1.2, 6.6, H + 2.5 + roofs.UP, 2.2, 1.5, turn=4, color=p.LINEN[1], trim=p.PURPLE, inner=p.LINEN[0])
    z = TOP + 0.02
    # Sails dry in the wind, and the oars lie on two beams.
    boats.sail_line(r, -3.3, 0.6, 1.0, z, [p.PURPLE, p.LINEN[0], p.PURPLE], drop=1.55)
    for y in (-3.6, -0.4):
        r.box(2.35, y, z, 1.7, 0.16, 0.22, p.CEDAR, bevel=0.0)
    for k in range(8):
        goods.oar(r, (1.72 + (k % 5) * 0.31 + (k // 5) * 0.15, -4.2, z + 0.26 + (k // 5) * 0.08), (1.72 + (k % 5) * 0.31 + (k // 5) * 0.15, 0.7, z + 0.26 + (k // 5) * 0.08))
    goods.rope(r, -2.6, -2.6, z, 0.4, rows=4)
    goods.rope(r, -1.6, -3.3, z, 0.32)
    goods.rolls(r, -0.4, -2.9, z, [p.LINEN[0], p.PURPLE, p.LINEN[1]], length=1.5, r=0.14)


def _gear(i):
    for k in range(4):
        goods.rope(i, -3.2, -2.9 + k * 0.05, F + k * 0.24, 0.27)
    goods.shelf(i, -3.32, 6.6, F, w=2.2, h=1.5, rows=3, turn=90, goods=lambda q, x, y, z, n: goods.pot(q, x, y, z, 0.27) if n % 3 else goods.cloth(q, x, y, z, 0.28, 0.24, 2, [p.LINEN[0], p.PURPLE]))
    goods.table(i, 3.1, 2.4, F, 0.6, 1.5, 0.8)
    for k in range(3):
        i.beam((3.0, 1.95 + k * 0.35, F + 0.84), (3.25, 2.1 + k * 0.35, F + 0.84), 0.06, 0.07, [p.CEDAR, p.BRONZE, p.SOOT][k])
    # New planks carry the letters of the builders, who put a ship together by signs.
    for k in range(4):
        i.box(3.35 - k * 0.09, -1.7, F, 0.06, 2.3, 0.26, p.PALE_WOOD, bevel=0.0)
        i.box(3.35 - k * 0.09, -2.4 + k * 0.4, F + 0.262, 0.05, 0.14, 0.01, p.RED, bevel=0.0)
    goods.pot(i, -3.2, 0.9, F, 0.5, color=p.PITCH, fill=p.SOOT)
    goods.pot(i, -3.2, 1.5, F, 0.42, color=p.CLAY, fill=p.PITCH)
    # The oars lean on the wall between two openings.
    for k in range(5):
        goods.oar(i, (-3.05, 2.27 + k * 0.24, F + 0.005), (-3.49, 2.27 + k * 0.24, F + 2.75))
    # Props of wood hold the ship upright.
    for side in (-1, 1):
        for y, x in ((-1.6, 1.14), (1.6, 1.27), (4.6, 1.14)):
            i.beam((side * 1.98, y, F), (side * x, y, 1.45), 0.12, 0.12, p.DARK_CEDAR)


def _site(parts):
    one, two, three = parts
    ground.marked(one, -X, Y0, X, Y1)
    for part, share in ((two, 0.5), (three, 1.0)):
        _slip(part, planks=part is three)
        _water(part)
        ground.post_walls(part, CORNERS, H, share, [(0, 0.35, 2 * X - 0.35)], thick=T, bay=2.3)
        for x in (-3.25, 3.25):
            part.lathe(x, Y0 - 0.42, F, [(0.36, 0), (0.36, 0.2), (0.28, 0.26), (0.24, 1.3 if part is two else H - F)], p.LIME, sides=10)
    ground.heaps(two, 0.2, 2.0)
    for k in range(9):
        three.box(0, Y0 + 0.4 + k * 1.63, H - 0.02, 2 * X + 0.3, 0.2, 0.24, p.CEDAR, bevel=0.0, bottom=True)
