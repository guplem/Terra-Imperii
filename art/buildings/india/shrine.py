"""The shrine (kuti): one room under a dome of thatch, a porch with two arches, and a holy tree behind a railing."""

import math

from shared import frame, goods, palette as p, plants, vault, walls
from shared.hut import bricks, clay_heap, ground, hole, timber
from shared.shapes import disc, lotus, ogee, strip
from kit import stages

X, Y, R, H, F = 0.0, 1.7, 2.72, 2.55, 0.5  # the middle of the room, its corners, its walls and its floor
RISE = 2.5
SIDES = 8
CORNERS = [(math.cos(math.radians(k * 45 + 22.5)) * R, math.sin(math.radians(k * 45 + 22.5)) * R) for k in range(SIDES)]
CORNERS = CORNERS[5:] + CORNERS[:5]  # the first side is the front
APOTHEM = R * math.cos(math.pi / SIDES)
SIDE = 2 * R * math.sin(math.pi / SIDES)
PORCH = 1.15  # how far the porch stands before the room
FX, FY0, FY1 = 4.2, -3.9, 4.9  # the railing of the yard
TREE = (-2.95, -2.45)


def build(m):
    b = m.body
    ground(b, [(-FX - 0.5, FY0 - 0.4), (0, FY0 - 1.1), (FX + 0.5, FY0 - 0.4), (FX + 0.7, 0), (FX + 0.5, FY1 + 0.4), (0, FY1 + 0.7), (-FX - 0.5, FY1 + 0.4), (-FX - 0.7, 0)], 0.02)
    _platform(b)
    _room(b)
    _porch(b)
    _yard(b)
    _tree(b)
    with m.roof.placed(X, Y, F):
        vault.dome(m.roof, 0, 0, H, R, RISE)
        with m.roof.placed(0, -APOTHEM - PORCH / 2 + 0.35, 0, turn=-90):
            long = PORCH + 0.95
            vault.barrel(m.roof, -long / 2 + 0.12, -0.95, long / 2 + 0.12, 0.95, 2.4, 0.95, eave=0.24, side=0.2, prow=0.22, drop=0.16, layers=5, cell=0.6, wall=None, finials=0, ends=(False, True), crest=0.09, thick=0.14, tips=2, roll=1.0)
    _altar(m.interior)
    m.marker("Door", 0, FY0 - 1.2, 0)
    m.work((0.0, 2.05, F, 180), (0.95, -2.7, 0.03, 180), (-0.85, 1.2, F, 180), (0.85, 1.2, F, 180))
    m.marker("Store", 1.55, 1.2, F)
    _site(m)


def _platform(b, bare=False):
    """Two steps of brick under the room, and stairs with a round moonstone at their foot."""
    for k, (grow, top) in enumerate(((0.75, 0.27), (0.42, F))):
        ring = [(X + x * (R + grow) / R, Y + y * (R + grow) / R) for x, y in CORNERS]
        b.loft([[(x, y, z) for x, y in ring] for z in (0, top - 0.07)], p.BRICK[k], smooth=False)
        edge = [(X + x * (R + grow + 0.05) / R, Y + y * (R + grow + 0.05) / R) for x, y in CORNERS]
        b.loft([[(x, y, z) for x, y in edge] for z in (top - 0.08, top)], p.SANDSTONE[k], smooth=False, bottom=True)
    front = Y - APOTHEM
    b.box(X, front - PORCH / 2 - 0.05, 0, 2.7, PORCH + 0.6, F - 0.006, p.SANDSTONE[0], bevel=0.02)
    for k in range(2):
        b.box(X, front - PORCH - 0.5 - k * 0.3, 0, 1.8, 0.32, F - 0.165 * (k + 1), p.SANDSTONE, bevel=0.025)
    if not bare:
        line = [(X + math.cos(math.pi + math.pi * k / 10) * 0.95, front - PORCH - 0.94 + math.sin(math.pi + math.pi * k / 10) * 0.7) for k in range(11)]
        b.loft([[(x, y, z) for x, y in line] for z in (0, 0.06)], p.SANDSTONE[2], smooth=False)


def _room(b):
    with b.placed(X, Y, F):
        window = walls.arch(SIDE / 2, 0.72, 1.05, 0.95, color=p.RED[0])
        holes = [[walls.Opening(SIDE / 2, 1.15, 2.2, 0, "gap", True)], [window], [window], [], [], [], [window], [window]]
        walls.house(b, CORNERS, H, holes, walls.lime(0.3), walls.LIME_ROOM, step=1.2)
        for k, (a, c) in enumerate(zip(CORNERS, CORNERS[1:] + CORNERS[:1])):
            with b.along(a, c):
                b.box(0, 0.03, 0, 0.2, 0.2, H, p.RED, bevel=0.0)
                b.beam((-0.02, 0.06, H - 0.02), (SIDE + 0.02, 0.06, H - 0.02), 0.2, 0.18, p.RED)
                if 2 < k < 6:
                    lotus(b, SIDE / 2, -0.02, 1.45, 0.46, color=p.LOTUS, ground=p.BLUE)
        with b.along(CORNERS[0], CORNERS[1]):
            # The inner arch of the door.
            line = [(SIDE / 2 + x, z) for x, z in ogee(0.575, 0.6, foot=1.6)]
            strip(b, line, 0.12, -0.1, 0.06, p.RED[0])
        with b.indoors():
            for k in range(SIDES):
                (x0, y0), (x1, y1) = CORNERS[k], CORNERS[(k + 1) % SIDES]
                q = (R - 0.25) / R
                b.face([(0, 0, 0.008), (x0 * q, y0 * q, 0.008), (x1 * q, y1 * q, 0.008)], p.TERRACE[k % 3])


def _porch(b):
    """Two gold and red pillars carry the outer arch."""
    front = Y - APOTHEM - PORCH
    for s in (-1, 1):
        frame.pillar(b, s * 0.92, front + 0.12, F, 2.36, 0.12)
        b.beam((s * 0.92, front - 0.14, F + 2.4), (s * 0.92, Y - APOTHEM + 0.1, F + 2.4), 0.16, 0.14, p.TIMBER)
    b.beam((-1.1, front + 0.12, F + 2.42), (1.1, front + 0.12, F + 2.42), 0.17, 0.15, p.RED)
    goods.garland(b, (-0.8, front + 0.02, F + 2.33), (0.8, front + 0.02, F + 2.33), 0.2, 11)
    for s in (-1, 1):
        goods.lamp(b, s * 1.18, front - 0.12, F, 0.55)


def _yard(b):
    gate = 0.95
    for line in ([(-gate, FY0), (-FX, FY0), (-FX, FY1), (-0.0, FY1)], [(0.0, FY1), (FX, FY1), (FX, FY0), (gate, FY0)]):
        frame.railing(b, line[::-1], 0, 0.95, step=0.95, medals=True)
    for s in (-1, 1):
        frame.pillar(b, s * gate, FY0, 0, 1.75, 0.13, foot=False)
        vault.kalasha(b, s * gate, FY0, 1.76, 0.36)
    # Pots with water and flowers for the visitors.
    goods.pot(b, 1.95, -2.75, 0.02, 0.5, fill=p.WATER, ring=True)
    goods.basket(b, 2.75, -2.55, 0.02, 0.55, fill=p.GARLAND[0], things=p.GARLAND, count=8)
    goods.basket(b, 3.35, -2.95, 0.02, 0.48, fill=p.GARLAND[2], things=p.GARLAND, count=7)


def _tree(b):
    """A fig tree on a round seat of brick. Cloth and flowers hang on it."""
    x, y = TREE
    b.lathe(x, y, 0, [(0.92, 0), (0.88, 0.34), (0.95, 0.35), (0.95, 0.43)], lambda r, _: p.BRICK[r % 2] if r < 2 else p.SANDSTONE[0], sides=12, smooth=False)
    disc(b, x, y, 0.437, 0.72, p.MUD_FOOT, 12)
    plants.banyan(b, x, y, 0.4, 0.62, color=p.HOLY_LEAF, roots=False, heads=6)
    b.lathe(x, y, 1.0, [(0.215, 0), (0.235, 0.05), (0.23, 0.2), (0.205, 0.24)], p.RED[1], sides=8, smooth=False)


def _altar(i):
    y = 3.2
    i.box(0, y, F, 1.6, 0.8, 0.62, p.BRICK, bevel=0.0)
    i.box(0, y, F + 0.62, 1.75, 0.95, 0.1, p.SANDSTONE, bevel=0.02, bottom=True)
    goods.garland(i, (-0.8, y - 0.5, F + 0.66), (0.8, y - 0.5, F + 0.66), 0.2, 11)
    # The seat of the holy one stays empty, under a parasol.
    i.box(0, y + 0.1, F + 0.72, 0.62, 0.42, 0.14, p.RED[0], bevel=0.04)
    i.rod((0, y + 0.33, F + 0.72), (0, y + 0.33, F + 1.75), 0.03, p.GOLD, sides=6)
    i.lathe(0, y + 0.33, F + 1.7, [(0.42, 0), (0.4, 0.06), (0.22, 0.2), (0.03, 0.3)], lambda r, _: p.GOLD if r == 0 else p.LIME, sides=10, smooth=False, bottom=True)
    for s in (-1, 1):
        goods.lamp(i, s * 0.6, y - 0.12, F + 0.72, 0.26)
        goods.bowl(i, s * 0.34, y - 0.28, F + 0.72, 0.2, p.COPPER, p.GARLAND[0])
        goods.pot(i, s * 1.3, y - 0.35, F, 0.46, lid=True)
        goods.mat(i, s * 0.85, 1.2, F + 0.01, 0.75, 0.75)
    goods.rug(i, 0, 1.95, F + 0.008, 0.95, 0.7)


def _site(m):
    one, two, three = m.stages
    stages.marked(one, X - R, Y - R - PORCH, X + R, Y + R, pile=False)
    for x, y in CORNERS:
        hole(one, X + x, Y + y, 0.03)
    timber(one, -0.9, Y, 2.4, 4)
    clay_heap(one, 1.0, Y - 0.3)
    for part, share in ((two, 0.45), (three, 1.0)):
        ground(part, [(-FX, FY0), (FX, FY0), (FX, FY1), (-FX, FY1)], 0.03, soft=0)
        _platform(part, True)
        with part.placed(X, Y, F):
            for k, (a, c) in enumerate(zip(CORNERS, CORNERS[1:] + CORNERS[:1])):
                if k:
                    bricks(part, a, c, H, share)
                with part.along(a, c):
                    part.box(0, 0.05, 0, 0.17, 0.17, H, p.TIMBER, bevel=0.0)
                    if part is three:
                        part.beam((-0.02, 0.08, H + 0.03), (SIDE + 0.02, 0.08, H + 0.03), 0.17, 0.14, p.TIMBER)
    # Eight bent beams meet over the room, and rings of bamboo lie on them.
    section = vault.Section(R, RISE, 0.55, 0.32)
    with three.placed(X, Y, F + H):
        for k in range(4):
            with three.placed(turn=k * 45 + 22.5):
                strip(three, section.ring(7, -0.13), 0.12, -0.05, 0.05, p.PALE_TIMBER)
        for n in range(1, 6):
            (u, z), _ = section.at(n / 6.5)
            ring = [(math.cos(math.radians(k * 45 + 22.5)) * u, math.sin(math.radians(k * 45 + 22.5)) * u, z + 0.02) for k in range(SIDES)]
            three.bar(ring, 0.04, p.BAMBOO, sides=5, closed=True)
    frame.railing(three, [(-FX, FY1), (-FX, FY0), (-0.95, FY0)], 0, 0.95, step=1.4)
    clay_heap(two, 3.2, -1.8)
