"""The first home: thick walls of mud and straw that hands made, and one large soft roof of straw that hangs low."""

import math

from kit import furniture, palette as c, props, stages

from shared import mud, palette as p, sticks, straw, yard

W, D, H = 2.72, 2.24, 2.24
GATE = 1.1
ROUND = 0.45  # the beds need the corners
COUNT = 24


def wall(part):
    line = mud.Wall(part, W, D, H, count=COUNT, power=ROUND, gate=GATE).line
    holes = [(0, 0, 0.0, 1.98, "gate"), *((side, side, 1.12, 1.58, "window") for side in (mud.side_at(line, W, 0.2), mud.side_at(line, -W, 0.2)))]
    return mud.Wall(part, W, D, H, count=COUNT, power=ROUND, gate=GATE, holes=holes)


def roof(part):
    return straw.Roof(part, W, D, H + 0.1, 1.85, eave=0.56, ridge=0.34, brow=0.3)


def build(m):
    b = m.body
    with b.seeded(4):
        walls = wall(b)
        walls.draw()
    walls.straw(45)
    for x, y, share, z in ((-1.7, -D, 0.5, 0.95), (1.2, D, 0.5, 0.7), (-W, 1.3, 0.5, 0.45)):
        walls.bare(mud.side_at(walls.line, x, y), share, z)
    _windows(b, walls)
    _door(b)
    _signs(b, walls)
    thatch = roof(m.roof)
    thatch.draw()
    thatch.ropes((22, 66, 118, 160, 205))
    _yard(b)
    with b.indoors():
        furniture.ground(b, [(q.x * 0.95, q.y * 0.94) for q in walls.line], 0.045, soft=0, rings=2)
    _room(m.interior)
    _torch(m.porch)
    m.marker("Door", 0, -D - 0.9, 0)
    m.work((0.0, -0.95, 0.05, 180), (-2.1, -D - 1.75, 0, 180))
    m.beds((-1.55, 0.45, 0.19), (1.55, 0.45, 0.19))
    m.marker("Store", 0.0, 1.05, 0.05)
    m.marker("Corner1", -3.692, -4.384, 0)  # the wood stands in the free strip at the left
    m.marker("Corner2", 3.24, 2.548, 0)
    m.marker("Mat1", 0, -0.85, 0.05, 90)
    m.marker("Seat1", -0.9, -1.35, 0.05, 148.5)
    m.marker("Seat2", 1.05, -1.3, 0.05, 217.2)
    # Who has no stool stands between the door and the fire.
    m.marker("Stand1", -0.3, -1.0, 0.05, 163)
    m.marker("Stand2", 0.4, -0.95, 0.05, 202)
    m.marker("Stand3", 0.1, -1.65, 0.05, 183)
    m.marker("StockWood_2x1x4_posts_each3", -3.3, -0.918, 0, 90)
    m.marker("StockBread_1x1x2_each12", -1.55, -1.28, 0.05)
    m.marker("StockGrain_1x1x1_each7", -0.8, 1.38, 0.05)
    m.marker("StockBerries_1x1x1_each7", 0.56, 0.84, 0.05)
    m.marker("StockGreens_1x1x1_each7", -0.55, 0.68, 0.05)
    m.marker("StockPot_1x1x1", -0.11, 0.93, 0.05)
    m.marker("StockMeat_1x1x1_each7", -2.0, -0.9, 0.05)
    m.marker("SiteWood_3x1x3", 1.7, -5.25, 0)
    m.marker("SiteStraw_2x1x3", -1.5, -4.95, 0)
    _site(m.stages)


def _windows(b, walls):
    """Three sticks in each small hole keep the goats out."""
    for first, _last, low, high, kind in walls.holes:
        if kind == "window":
            for share in (0.25, 0.5, 0.75):
                foot, _turn = walls.spot(first, share, low, -0.12)
                sticks.branch(b, foot - _up(0.03), (foot.x, foot.y, high + 0.03), 0.022, bend=0.03, sides=4, parts=1)


def _up(z):
    return mud.Vector((0, 0, z))


def _door(b):
    """Two crooked trunks carry a third one. A hide hangs at the side."""
    y = -D - 0.03
    for s in (-1, 1):
        sticks.branch(b, (s * 0.62, y, -0.03), (s * 0.6, y + 0.02, 2.02), 0.085, bend=0.02, thin=0.9, sides=7)
    sticks.branch(b, (-0.86, y - 0.02, 2.04), (0.88, y - 0.01, 2.07), 0.08, bend=0.012, thin=0.9, sides=7)
    for s in (-1, 1):
        sticks.tie(b, (s * 0.6, y, 2.0), (0.4 * s, 0, 1), 0.105)
    # By day it is tied back beside the door, so the way is free.
    columns = [(-0.5 - k * 0.075, -0.045 if k % 2 else 0.035) for k in range(6)]
    rows = [(1.96, 1.0), (1.4, 0.95), (0.8, 0.8), (0.24, 0.98)]
    grid = [[(-0.74 + (x + 0.5) * wide, y - 0.13 + out - 0.1 * (z < 0.5), z + (0.05 if k % 3 == 1 else 0) * (z < 1)) for k, (x, out) in enumerate(columns)] for z, wide in rows]
    b.sheet(grid, lambda r, k: p.HIDE[(k + r // 2) % 3])
    # A flat stone for the feet.
    b.lump(0, -D - 0.24, -0.05, (1.15, 0.62, 0.13), p.FIELD_STONE, sides=8, rough=0.1)


def _signs(b, walls):
    """White earth and a finger: a line of waves at both sides of the door, and the sun."""
    for low, high in ((1, 4), (len(walls.line) - 4, len(walls.line) - 1)):
        line = []
        for i in range(low, high):
            for k in range(3):
                line.append(walls.spot(i, k / 3, 1.5 + (0.05 if (i * 3 + k) % 2 else -0.05), 0.006)[0])
        b.bar(line, (0.022, 0.034), p.LIME, up=(0, 0, 1))


def _torch(part):
    """A stick with straw and fat at its end. It leans in the ground beside the door."""
    sticks.branch(part, (1.12, -D - 0.42, -0.05), (1.12, -D - 0.2, 1.5), 0.04, c.WOOD, bend=0.03, sides=5)
    part.lathe(1.12, -D - 0.2, 1.45, [(0.045, 0), (0.075, 0.08), (0.06, 0.2)], c.SOOT, sides=6)
    part.light(1.12, -D - 0.2, 1.64)


def _yard(b):
    yard.field_stones(b, [(-1.3, -D + 0.5), (-2.9, -2.9), (-2.8, -4.2), (-0.8, -4.45), (1.2, -4.3), (2.75, -3.3), (2.3, -2.3), (1.3, -D + 0.5)], keep=[(-2.1, -3.0, 0.4), (0, -2.4, 0.7), (1.2, -2.7, 0.3)])
    # A pot, and a basket upside down.
    props.pot(b, 2.2, -2.5, 0, 0.46, color=p.HIDE[1])
    yard.basket(b, 1.75, -2.85, 0.02, 0.46, fill=c.FRUIT[2])
    # The block with a stone axe. The marker of the second work stands in front of it.
    yard.block(b, -2.1, -3.0)
    yard.axe(b, -2.05, -3.0, 0.43)
    # The left side stays free: the game puts the wood for the fire there. Fish and herbs dry on a rack.
    for y in (-1.1, 0.7):
        sticks.fork(b, 3.1, y, 1.38, 0.04, turn=0, bend=0.02)
    sticks.branch(b, (3.1, -1.35, 1.42), (3.1, 0.95, 1.42), 0.034, bend=0.012, sides=5)
    for i in range(6):
        y = -0.9 + i * 0.28
        if i % 3 == 1:
            b.lathe(3.1, y, 0.95, [(0.05, 0), (0.02, 0.06), (0.065, 0.2), (0.05, 0.34), (0.015, 0.42)], p.FIELD_STONE[2], sides=5)
        else:
            b.lathe(3.1, y, 0.93 + b.rng.uniform(0, 0.08), [(0.02, 0), (0.09, 0.12), (0.06, 0.36), (0.02, 0.47)], [c.LEAF[i % 4], c.STRAW[0]], sides=5)


def _room(i):
    furniture.hearth(i, 0, 0.05, 0.05, 0.42, stones=8)
    # Three sticks and a rope for the pot. The game hangs it there while the family cooks and eats.
    for k in range(3):
        a = math.tau * k / 3 + 0.5
        i.rod((math.cos(a) * 0.52, 0.05 + math.sin(a) * 0.52, 0.02), (math.cos(a) * -0.04, 0.05 - math.sin(a) * 0.04, 1.28), 0.028, c.WOOD, sides=5)
    i.rod((0, 0.05, 0.8), (0, 0.05, 1.2), 0.012, p.ROPE, sides=4)
    furniture.straw_bed(i, -1.55, 0.35, 0.04, blanket=p.HIDE[0])
    furniture.straw_bed(i, 1.55, 0.35, 0.04, blanket=p.HIDE[2])
    # Round stones carry the board. The heads of the sleepers lie at both sides, so only the grain stands beside it.
    for x in (-0.12, 0.84):
        i.lump(x, 1.5, 0.03, (0.3, 0.26, 0.24), p.FIELD_STONE, sides=6, small=True)
    i.box(0.36, 1.5, 0.24, 1.2, 0.3, 0.05, c.BARK, bevel=0.0, bottom=True)
    for x, size in ((-0.05, 0.24), (0.27, 0.3), (0.62, 0.22)):
        props.jar(i, x, 1.5, 0.29, size)
    props.basket(i, 1.75, -1.05, 0.04, 0.42)
    # The place at the left of the board and the corner beside the door stay free: the game puts the grain and the bread there.
    for x, y in ((1.05, -1.3), (-0.9, -1.35)):
        i.rod((x, y, 0.03), (x, y, 0.42), 0.17, c.BARK, sides=8, end_color=c.PALE_WOOD)
    for k in range(4):
        i.lathe(1.35 + k * 0.17, -1.5 + k * 0.14, 1.35, [(0.02, 0), (0.08, 0.1), (0.05, 0.32), (0.02, 0.42)], [c.LEAF[k], c.STRAW[0]], sides=5)
    i.rod((1.2, -1.62, 1.76), (2.0, -0.98, 1.76), 0.025, c.WOOD, sides=5)


def _site(parts):
    """First the marks and the pit with the mud, then woven sticks with the first mud, then the poles of the roof."""
    one, two, three = parts
    line = [(q.x, q.y) for q in mud.outline(W, D, 14, ROUND)]
    stages.marked(one, -W, -D, W, D, pile=False, earth=False)
    for x, y in line[1:]:
        one.lathe(x, y, 0.02, [(0.24, 0), (0.18, 0.09), (0.1, 0.09), (0.08, 0.02)], c.EARTH[0], sides=7, smooth=False)
    # Water, earth and straw: feet mix the mud here.
    one.lathe(0.5, 0.2, 0.02, [(1.0, 0), (0.92, 0.13), (0.78, 0.13), (0.7, 0.04), (0.3, 0.05)], p.WET, sides=12, wobble=0.08)
    one.lump(-1.4, 0.6, 0, (1.0, 0.8, 0.4), p.MUD, sides=8, rough=0.12)
    straw.bundle(one, -1.3, -0.9, 0.02, 0.7)
    straw.bundle(one, -0.85, -1.05, 0.02, 0.75, turn=40)
    for part, share in ((two, 0.5), (three, 1.0)):
        furniture.ground(part, line, 0.03, soft=1)
        with part.seeded(4):
            wall(part).draw(share)
        for x, y in line[1:]:
            part.rod((x * 0.95, y * 0.94, 0), (x * 0.95, y * 0.94, H + 0.05), 0.05, c.BARK, sides=6, end_color=c.PALE_WOOD)
        _door_posts(part)
    two.lump(-0.6, 0.5, 0, (1.0, 0.8, 0.35), p.WET, sides=8, rough=0.12)
    straw.bundle(two, 0.9, 0.7, 0.02, 0.7)
    roof(three).poles(three)


def _door_posts(part):
    for s in (-1, 1):
        part.rod((s * 0.62, -D - 0.03, -0.03), (s * 0.6, -D - 0.01, 2.02), 0.085, c.BARK, sides=7, end_color=c.PALE_WOOD)
