"""The home of a herder: a dome of straw with four bands and a sun on its top, as on a bronze bowl of Karanog."""

import math

from kit import furniture

from shared import animals, goods, ground, palette as e, plants, straw

R, H, F = 2.3, 2.08, 0.05


def build(m):
    b = m.body
    ground.yard(b, [(-3.4, -2.2), (-2.6, -3.9), (0.2, -4.5), (2.8, -4.0), (4.2, -2.4), (4.4, 0.4), (3.0, 1.5), (-2.4, 1.6)], 0.022)
    straw.withies(b, 0, 0, R, H, gate=1.15)
    with b.indoors():
        ground.round_yard(b, 0, 0, R - 0.05, F, color=e.FLOOR, soft=0, count=16)
    _door(b)
    straw.dome(m.roof, 0, 0, H + 0.06, R, 2.75, eave=0.42, layers=5, points=26, bulge=0.62, bands=4, tip="sun")
    _yard(b)
    _room(m.interior)
    m.marker("Door", 0, -R - 1.0, 0)
    m.work((0.0, -0.95, F, 180), (2.45, -2.6, 0.02, 90))
    m.beds((-1.3, 0.35, F + 0.38), (1.3, 0.35, F + 0.38))
    m.marker("Store", 0.0, 1.05, F)
    _site(m.stages)


def _door(b):
    y = -R - 0.02
    b.rod((-0.8, y, H + 0.02), (0.8, y, H + 0.02), 0.075, e.ACACIA, sides=6)
    # A mat is the door. By day it leans on the wall.
    with b.placed(-1.22, -R + 0.02, 0.02, turn=-24, tilt=-7):
        for i in range(5):
            b.box((i - 2) * 0.17, 0, 0, 0.165, 0.05, 1.62, [e.MAT[0], e.HEMATITE, e.MAT[1]][i % 3] if i % 2 == 0 else e.MAT[2], bevel=0.0)
        for z in (0.3, 1.25):
            b.box(0, -0.02, z, 0.9, 0.07, 0.06, e.ROPE, bevel=0.0, bottom=True)


def _yard(b):
    plants.acacia(b, 3.75, -0.55, 0, 3.7, 1.9, seed=4, sides=8)
    # The calf waits at the tree while the family milks its mother.
    animals.cow(b, 3.35, -2.55, 0.02, turn=-62, size=0.72, coat=e.COATS[1], horns=False, rope=True)
    b.beam((2.94, -2.77, 0.9), (3.66, -0.72, 1.05), 0.03, 0.03, e.ROPE)
    goods.pot(b, 1.85, -3.35, 0.02, 0.42, fill=e.WHITE)
    goods.jar(b, -2.35, -2.35, 0.02, 0.78)
    goods.quern(b, -1.75, -3.3, 0.02, turn=35)
    goods.basket(b, -2.45, -3.05, 0.02, 0.42, fill=e.SORGHUM)
    for x, y in ((-2.75, 0.6), (-2.1, 1.75), (2.2, 1.7), (-3.05, -1.2)):
        plants.grass(b, x, y, 0, 0.5)


def _room(i):
    furniture.hearth(i, 0, 0.05, F, 0.36, stones=7)
    goods.bed(i, -1.3, 0.35, F, blanket=e.BLUE, w=0.85, length=1.75)
    goods.bed(i, 1.3, 0.35, F, blanket=e.HEMATITE, w=0.85, length=1.75)
    goods.jar(i, -0.42, 1.8, F, 0.62, painted=True)
    goods.pot(i, 0.42, 1.8, F, 0.42)
    goods.mat(i, 0, -1.05, F, 0.9, 0.55, border=e.BLUE)
    # Milk hangs from a post, safe from the dogs.
    i.rod((0, 1.93, F), (0, 1.93, H - 0.1), 0.045, e.ACACIA, sides=5)
    i.beam((0, 1.95, 1.62), (0, 1.55, 1.7), 0.04, 0.04, e.ACACIA)
    i.beam((0, 1.58, 1.42), (0, 1.58, 1.7), 0.02, 0.02, e.ROPE, ends=False)
    goods.pot(i, 0, 1.58, 1.18, 0.28)
    goods.stool(i, -0.95, -1.25, F, size=0.34)
    i.lathe(1.1, -1.35, F, [(0.1, 0), (0.17, 0.12), (0.06, 0.32), (0.05, 0.4)], e.OCHRE, sides=7)  # a bottle from a gourd


def _site(parts):
    one, two, three = parts
    ground.round_yard(one, 0, 0, R + 1.0, 0.03)
    for i in range(12):
        a = math.tau * i / 12 + 0.26
        x, y = math.cos(a) * R, math.sin(a) * R
        one.lathe(x, y, 0.02, [(0.22, 0), (0.18, 0.09), (0.11, 0.09), (0.1, 0.02)], e.EARTH[2], sides=7, smooth=False)
        if i % 3 == 0:
            one.rod((x, y, 0), (x * 1.02, y * 1.02, 1.5), 0.045, e.STICKS, sides=5)
    for k in range(6):
        one.rod((-0.9 + k * 0.1, -0.9, 0.06 + (k % 2) * 0.07), (-0.8 + k * 0.1, 1.1, 0.06 + (k % 2) * 0.07), 0.04, e.STICKS, sides=5)
    goods.heap(one, 0.8, 0.3, 0.03, 1.4, e.THATCH)
    for part in (two, three):
        ground.round_yard(part, 0, 0, R + 0.9, 0.03)
    straw.withies(two, 0, 0, R, H * 0.55, gate=1.15, rows=2, sticks=20)
    for i in range(1, 11):  # the door stays free
        a = math.radians(-90) + math.tau * (i + 0.5) / 12
        two.rod((math.cos(a) * R, math.sin(a) * R, 0), (math.cos(a) * R, math.sin(a) * R, H + 0.3), 0.045, e.STICKS, sides=5)
    goods.heap(two, 0.5, 0.4, 0.03, 1.5, e.THATCH)
    straw.withies(three, 0, 0, R, H, gate=1.15)
    straw.ribs(three, 0, 0, H, R, 2.75, count=14, rings=3, bulge=0.62)
