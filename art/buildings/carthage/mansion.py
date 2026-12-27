"""The mansion at the sea wall: rooms around a court with a porch on three sides, a long basin and a high back wing."""

from kit import props

from shared import goods, ground, palette as p, plants, roofs, signs, walls
from shared.line import basin, merlons, parapet

X, Y0, Y1, H = 7.2, -8.6, 8.8, 2.95
F = 0.14
IN = 4.0  # from the middle to the rooms at the sides
FRONT, BACK = -4.9, 4.3  # the walls of the rooms in front of the court and behind it
CX, CY0, CY1 = 2.7, -4.35, 2.7  # the hole over the court
CORNERS = walls.rectangle(-X, Y0, X, Y1)
WING = walls.rectangle(-X, BACK - 0.1, X, Y1)
COLUMNS = [(x, y) for x in (-CX, CX) for y in (-2.1, 0.3, CY1)] + [(-0.95, CY1), (0.95, CY1)]
TOP = H + roofs.UP


def build(m):
    b = m.body
    front = [walls.window(1.8), walls.window(4.0), walls.door(X, 1.6, 2.4, F, leaves=2, sign=None), walls.window(10.4), walls.window(12.6)]
    side = [walls.window(u) for u in (2.0, 6.0, 9.6, 15.4)]
    walls.enclosure(b, CORNERS, H, [front, side, [walls.window(u) for u in (2.0, 5.6, 8.8, 12.4)], side], step=2.4, foot=1.9, skip=[(0, 5.6, 8.8)])
    for i, us in ((0, (5.0, 9.4)), (1, (3.9, 7.8, 13.0)), (2, (3.8, 7.2, 10.6)), (3, (4.4, 9.6, 13.4))):
        for u in us:
            walls.post(b, CORNERS[i], CORNERS[(i + 1) % 4], u, H - 0.3)
    with b.indoors():
        ground.red_floor(b, -X + 0.3, Y0 + 0.3, X - 0.3, Y1 - 0.3, F, size=2.1, chips=0.7)
        signs.floor_sign(b, 0, Y0 + 0.75, F, 1.1)
        _inner_walls(b)
        _court(b)
    _street(b)
    _roof(m.roof)
    _rooms(m.interior)
    m.marker("Door", 0, Y0 - 1.5, 0)
    m.work((-5.0, -2.75, F, -90), (0, -2.35, F, 180), (0.0, 5.35, F, 0), (5.5, -6.2, F, 0), (3.35, 1.0, F, -90))
    m.beds((5.95, -2.75, F + 0.43, -90), (5.95, 1.9, F + 0.43, -90), (-5.95, 7.35, F + 0.43, 90))
    m.marker("Store", 5.4, 6.4, F)
    _site(m.stages)


def _inner_walls(b):
    door = dict(w=1.05, h=2.1, z=F)
    top = H - 0.012
    run = dict(step=2.6)
    walls.partition(b, (-X + 0.3, FRONT), (X - 0.3, FRONT), top, [walls.gap(X - 0.3, 1.9, 2.4, F)], **run)
    walls.partition(b, (-X + 0.3, BACK), (X - 0.3, BACK), top, [walls.gap(X - 0.3, 3.0, 2.45, F)], **run)
    for side in (-1, 1):
        walls.partition(b, (side * 1.6, Y0 + 0.3), (side * 1.6, FRONT), top, [walls.gap(2.4, **door)], **run)
        walls.partition(b, (side * IN, FRONT), (side * IN, BACK), top, [walls.gap(1.55, **door), walls.gap(6.9, **door)], **run)
        walls.partition(b, (side * 3.0, BACK), (side * 3.0, Y1 - 0.3), top, [walls.gap(1.4, **door)], **run)
        a, c = sorted((side * IN, side * (X - 0.3)))
        walls.partition(b, (a, -0.1), (c, -0.1), top, **run)


def _court(b):
    for x, y in COLUMNS:
        signs.column(b, x, y, F, H - F - 0.26, 0.17, sides=8, turn=90 if y < CY1 else 0)
    wide, z = 0.34, H - 0.28
    for side in (-1, 1):
        b.box(side * CX, (FRONT + CY1) / 2, z, wide, CY1 - FRONT + wide, 0.27, p.SANDSTONE[0], bevel=0.0, bottom=True)
    b.box(0, CY1, z + 0.007, 2 * CX - wide, wide, 0.262, p.SANDSTONE[0], bevel=0.0, bottom=True)
    # Rain and the light of the sky fall into the basin.
    basin(b, 0, -0.55, F, 3.0, 1.35, 0.42, turn=90, color=p.LIME, level=0.13, inside=p.BLUE)
    basin(b, 1.75, -3.6, F, 1.15, 0.7, 0.6, level=0.2)
    ground.tree(b, -1.55, 1.55, F, 1.15)
    b.lathe(-1.55, 1.55, F, [(0.5, 0), (0.48, 0.16), (0.4, 0.18), (0.36, 0.1)], p.SANDSTONE, sides=9, smooth=False, top=False)
    b.lathe(-1.55, 1.55, F, [(0.4, 0.1), (0.1, 0.12)], p.EARTH[1], sides=9)


def _street(b):
    ground.yard(b, [(-X, Y0 + 0.4), (-X, Y0 - 1.0), (-3, Y0 - 1.9), (3, Y0 - 1.9), (X, Y0 - 1.0), (X, Y0 + 0.4)], soft=1)
    b.box(0, Y0 - 0.6, 0, 3.4, 1.25, F - 0.02, p.SANDSTONE, bevel=0.04)
    b.box(0, Y0 - 1.38, 0, 2.6, 0.4, 0.06, p.SANDSTONE, bevel=0.0)
    for x in (-1.38, 1.38):
        signs.column(b, x, Y0 - 0.72, F - 0.02, 2.55, 0.18, sides=9)
    for x in (-4.3, 4.3):
        b.box(x, Y0 - 0.28, 0, 2.2, 0.45, 0.42, p.LIME, bevel=0.05)
    for x in (-2.35, 2.35):
        ground.planter(b, x, Y0 - 0.55, 0, 0.6, fruit=p.FRUIT)
    plants.palm(b, -6.0, Y0 - 0.95, 0, 4.4, (-0.1, -0.5), seed=3, size=0.72)


def _roof(r):
    # The porch over the gate.
    r.box(0, Y0 - 0.5, 2.67, 3.5, 1.02, 0.28, p.LIME, bevel=0.0, bottom=True)
    r.box(0, Y0 - 0.5, 2.95, 3.7, 1.14, 0.1, p.SANDSTONE[0], bevel=0.0, bottom=True)
    signs.crescent(r, 0, Y0 - 1.01, 2.8, 0.13, thick=0.03)
    # One flat roof lies around the hole of the court.
    outer = walls.rectangle(-X, Y0, X, BACK + 0.12)
    hole = walls.rectangle(-CX - 0.17, CY0 - 0.55, CX + 0.17, CY1 - 0.17)
    parts = [(-X + 0.15, Y0 + 0.15, X - 0.15, hole[0][1]), (-X + 0.15, hole[0][1], hole[0][0], hole[2][1]), (hole[1][0], hole[0][1], X - 0.15, hole[2][1]), (-X + 0.15, hole[2][1], X - 0.15, BACK)]
    for x0, y0, x1, y1 in parts:
        roofs.floor(r, x0, y0, x1, y1, TOP, p.ROOF, 2.2)
        r.face([(x0, y0, H + 0.02), (x0, y1, H + 0.02), (x1, y1, H + 0.02), (x1, y0, H + 0.02)], p.CEDAR[0])
    # The ceiling of the rooms behind the court.
    r.face([(-X + 0.02, BACK, H + 0.02), (-X + 0.02, Y1 - 0.02, H + 0.02), (X - 0.02, Y1 - 0.02, H + 0.02), (X - 0.02, BACK, H + 0.02)], p.CEDAR[0])
    parapet(r, outer, H, TOP + 0.5, out=0.03)
    parapet(r, hole[::-1], H + 0.01, TOP + 0.32, out=0.04, thick=0.2, cap=p.SANDSTONE[0])
    shut = dict(w=0.7, h=1.0, z=1.0, shutter=p.BLUE, bars=0)
    plain = dict(w=0.5, h=0.65, z=1.3)
    walls.upper(r, WING, H, 2.85, [[walls.window(1.9, 0.9, 1.95, 0.28, bars=0, shutter=p.BLUE), *(walls.window(u, **shut) for u in (4.6, 7.2, 9.8)), walls.window(12.5, 0.9, 1.95, 0.28, bars=0, shutter=p.BLUE)], [walls.window(2.3, **plain)], [walls.window(u, **plain) for u in (2.4, 5.6, 8.8, 12.0)], [walls.window(2.3, **plain)]])
    high = H + 2.85
    roofs.terrace(r, WING, high, 0.42, size=2.4, beams=0)
    merlons(r, WING, high + roofs.UP + 0.42, step=1.12, size=0.6, thick=0.22, sides=(0,))
    z = high + roofs.UP
    roofs.canopy(r, -5.9, 5.3, -2.6, 8.0, z, 1.75, 0.2, color=p.PURPLES[1], trim=p.LINEN[0])
    goods.rug(r, -4.2, 6.6, z, 2.4, 1.6, color=p.BLUE, inner=p.PURPLE)
    goods.table(r, -4.2, 6.7, z + 0.03, 1.1, 0.6, 0.45)
    for x, turn in ((-5.2, 80), (-3.2, -80)):
        goods.stool(r, x, 6.6, z + 0.035, turn=turn, seat=p.PURPLE)
    ground.planter(r, 6.3, 5.3, z, 0.55, fruit=p.FRUIT)
    ground.planter(r, 1.2, 5.3, z, 0.55)
    goods.jar(r, 5.8, 8.45, z, 0.95, tilt=-8)
    goods.jar(r, 5.4, 8.45, z, 0.9, tilt=-8)
    roofs.canopy(r, 3.7, -7.7, 6.4, -5.3, TOP, 1.8, 0.2)
    goods.rug(r, 5.0, -6.5, TOP, 1.8, 1.3)
    ground.planter(r, -6.4, -7.8, TOP, 0.5, fruit=p.FRUIT)
    ground.planter(r, 3.65, -2.9, TOP, 0.5)
    # Cloth dries on the left, and a vine makes shade on the right.
    for y in (-3.6, 1.6):
        roofs.pole(r, -5.2, y, TOP, 1.75, 0.045)
    r.rod((-5.2, -3.8, TOP + 1.7), (-5.2, 1.8, TOP + 1.7), 0.03, p.PALE_WOOD, sides=5)
    with r.placed(-5.2, 0, 0, turn=90):
        for k, tone in enumerate((p.PURPLE, p.LINEN[0], p.BLUE, p.PURPLES[1])):
            roofs.curtain(r, -3.4 + k * 1.22, -2.35 + k * 1.22, 0, TOP + 1.7, 1.2, tone, folds=3)
    for x in (4.0, 6.3):
        for y in (-2.8, -0.4, 2.0):
            roofs.pole(r, x, y, TOP, 1.95, 0.05)
        r.rod((x, -3.1, TOP + 1.98), (x, 2.3, TOP + 1.98), 0.045, p.CEDAR, sides=5)
    for k in range(6):
        r.rod((3.7, -2.8 + k * 0.96, TOP + 2.05), (6.6, -2.8 + k * 0.96, TOP + 2.05), 0.035, p.PALE_WOOD, sides=4)
    # The vine climbs a pole from its jar, and then it follows the bars.
    r.rod((3.72, -2.85, TOP + 0.3), (3.95, -2.8, TOP + 2.0), 0.035, p.DARK_CEDAR, sides=4)
    props.vine(r, [(4.0, -2.8), (4.0, -0.88), (6.3, -0.88), (6.3, 1.04), (4.0, 1.04)], TOP + 2.0, leaves=8, spread=0.1)
    goods.rug(r, 5.1, -0.3, TOP, 1.5, 2.6, color=p.BLUE, inner=p.PURPLE)
    for k in range(10):
        r.lump(-5.9 + (k % 5) * 0.3, -6.2 + (k // 5) * 0.32, TOP, (0.24, 0.2, 0.09), p.FIG, sides=5, small=True)


def _rooms(i):
    # Left: the kitchen, and the red bath.
    goods.tannur(i, -6.1, -2.75, F, 0.95, turn=90, burns=True)
    goods.table(i, -5.6, -4.3, F, 1.3, 0.65)
    for k in range(3):
        goods.loaf(i, -5.9 + k * 0.32, -4.3, F + 0.72, 0.28)
    goods.rack(i, -5.7, -0.62, F, count=3, size=0.9)
    goods.bath(i, -6.0, 2.4, F, turn=90, length=1.4)
    goods.stool(i, -4.9, 3.5, F, turn=20)
    goods.shelf(i, -4.7, 0.2, F, w=1.0, h=1.3, turn=180, goods=lambda q, x, y, z, n: goods.cloth(q, x, y, z, 0.27, 0.22, 2, [p.LINEN[n % 3], p.BLUE]))
    # Right: two rooms to sleep.
    for y, tone in ((-2.75, p.PURPLE), (1.9, p.BLUE)):
        goods.bed(i, 5.95, y, F, turn=-90, blanket=tone, w=1.05)
        goods.rug(i, 4.65, y + 0.1, F, 0.8, 1.5, color=tone, inner=p.LINEN[1])
    goods.bed(i, -5.95, 7.35, F, turn=90, blanket=p.PURPLES[1], w=1.05)
    goods.chest(i, -5.8, 4.8, F, 0.9, turn=180)
    goods.rug(i, -4.3, 6.6, F, 1.2, 1.7)
    goods.chest(i, 6.2, 3.7, F, 0.9)
    # The hall for guests looks to the water: three couches around a table.
    for x, y, turn in ((0.0, 7.75, 0), (-1.95, 6.55, 90), (1.95, 6.55, -90)):
        with i.placed(x, y, F, turn=turn):
            i.box(0, 0, 0.12, 1.8, 0.78, 0.26, p.CEDAR, bevel=0.0, bottom=True)
            for k in (-0.75, 0.75):
                i.box(k, 0, 0, 0.1, 0.6, 0.12, p.IVORY, bevel=0.0)
            i.box(0, 0, 0.38, 1.74, 0.74, 0.13, p.PURPLE, bevel=0.024)
            i.box(-0.65, 0, 0.5, 0.34, 0.64, 0.15, p.LINEN, bevel=0.024)
    goods.table(i, 0, 6.55, F, 1.0, 0.7, 0.46)
    goods.bowl(i, -0.2, 6.55, F + 0.46, 0.32, fill=p.FRUIT[0])
    goods.pot(i, 0.25, 6.6, F + 0.46, 0.3, color=p.GLASS[0])
    for x in (-2.6, 2.6):
        goods.burner(i, x, 4.85, F, 1.15)
    # The store, and the two rooms at the street: the office of the trader, and the guard.
    goods.rack(i, 5.3, 7.9, F, count=5, size=0.95)
    goods.basket(i, 3.6, 7.7, F, 0.6, fill=[p.GRAIN])
    goods.jar(i, 6.55, 4.75, F, 0.9, tilt=6)
    goods.table(i, 5.4, -7.0, F, 1.4, 0.7)
    goods.ingots(i, 5.8, -7.0, F + 0.72, rows=2)
    goods.egg(i, 5.0, -7.0, F + 0.72, 0.24)
    goods.shelf(i, 3.6, -5.2, F, w=1.5, h=1.4, goods=lambda q, x, y, z, n: goods.pot(q, x, y, z, 0.27, color=p.GLASS[n % 4], sides=5))
    goods.rolls(i, -5.9, -5.7, F, [p.PURPLE, p.LINEN[0], p.PURPLES[1], p.BLUE], length=0.9)
    goods.table(i, -4.0, -6.9, F, 1.0, 0.6)
    goods.stool(i, -4.0, -6.1, F)
    goods.chest(i, -6.2, -7.8, F, 0.9, turn=180)


def _site(parts):
    one, two, three = parts
    ground.marked(one, -X, Y0, X, Y1)
    gate = [(0, X - 0.9, X + 0.9)]
    for part, share in ((two, 0.5), (three, 1.0)):
        ground.yard(part, [(-X - 0.4, Y0 - 0.4), (X + 0.4, Y0 - 0.4), (X + 0.4, Y1 + 0.4), (-X - 0.4, Y1 + 0.4)], 0.03)
        ground.post_walls(part, CORNERS, H, share, gate, bay=2.2)
        court = walls.rectangle(-IN, FRONT, IN, BACK)
        ground.post_walls(part, court, H, share, [(0, IN - 0.95, IN + 0.95), (2, IN - 1.5, IN + 1.5), (1, 1.0, 2.1), (3, 1.8, 2.9)], thick=0.24, bay=2.4)
        for x, y in COLUMNS:
            part.lathe(x, y, 0.03, [(0.24, 0), (0.24, 0.15), (0.17, 0.18), (0.14, 1.2 if part is two else H - 0.3)], p.LIME, sides=8)
        basin(part, 0, -0.55, 0.03, 3.0, 1.35, 0.42, turn=90, color=p.LIME, fill=p.EARTH, level=0.3)
    ground.heaps(two, 0.4, 5.6)
    ground.scaffold(two, CORNERS[1], CORNERS[2], 1.5)
    ground.beams(three, -X, BACK, X, Y1, H)
    ground.beams(three, -X, Y0, X, FRONT, H)
