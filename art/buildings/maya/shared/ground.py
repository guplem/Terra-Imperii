"""Yards of earth, white platforms, stairs, and the steps of a Maya building site."""

from kit import furniture
from kit.mesh import STONE

from . import outline, palette as p


def yard(part, points, z=0.02, color=None, soft=2, stones=False):
    """Beaten earth or plaster. The shared tool throws stones on it, and one could go through a mat: so only a site keeps them."""
    start = len(part.faces)
    furniture.ground(part, points, z, color=color or p.EARTH, soft=soft)
    if not stones:
        part.faces[start:] = [face for face in part.faces[start:] if not face.loose]


def floor(part, x0, y0, x1, y1, z, color=None, size=1.2, inside=None):
    """Plaster in a rectangle. The grid gives the soft shadow its points. inside is a line that cuts it, such as the edge of a tier."""
    nx, ny = max(1, round((x1 - x0) / size)), max(1, round((y1 - y0) / size))
    at = {}
    for i in range(nx + 1):
        for j in range(ny + 1):
            dx = part.rng.uniform(-0.14, 0.14) if 0 < i < nx else 0
            dy = part.rng.uniform(-0.14, 0.14) if 0 < j < ny else 0
            at[i, j] = (x0 + (x1 - x0) * i / nx + dx, y0 + (y1 - y0) * j / ny + dy, z)
    for i in range(nx):
        for j in range(ny):
            piece = [at[i, j], at[i + 1, j], at[i + 1, j + 1], at[i, j + 1]]
            if inside:
                piece = outline.clip(piece, inside)
            if len(piece) > 2:
                with part.floor_of(STONE):
                    part.face(piece, part.pick(color or p.FLOOR, 0.018))


def tier(part, points, z0, z1, body=p.LIME, edge=p.RED, foot=None, lean=0.07, lip=0.05, band=0.16, smooth=False):
    """One step of a platform: a wall that leans in, and a band that stands out over it. It has no top."""
    tall = z1 - z0
    levels = [(0.0, z0)]
    tones = []
    if foot:
        levels.append((lean * foot[0], z0 + foot[0]))
        tones.append(foot[1])
    levels += [(lean * (tall - band), z1 - band), (lean * (tall - band) - lip, z1 - band + 0.015), (lean * (tall - band) - lip, z1 - 0.03), (lean * (tall - band) - lip + 0.035, z1)]
    tones += [body, edge, edge, edge]
    rings = [[(x, y, z) for x, y in outline.offset(points, inward, closed=True)] if abs(inward) > 1e-6 else [(x, y, z) for x, y in points] for inward, z in levels]
    part.loft(rings, lambda r, _s: part.pick(tones[min(r, len(tones) - 1)], 0.022), smooth=smooth, top=False, crease=set(range(1, len(levels))))
    return [(x, y) for x, y, _ in rings[-1]]


def platform(part, points, z, top=p.FLOOR, rings=4, base=0.0, **style):
    """A low white platform with a red edge. A smooth white floor lies on it. base is the height where it begins."""
    line = tier(part, points, base, z, **style)
    furniture.ground(part, line, z, color=top, soft=0, rings=rings, made=STONE)


def stair(part, x, y, z0, z1, width, count, run=0.32, riser=p.LIME, tread=p.FLOOR, side=p.LIME, step=1.4):
    """A wide stair that goes down to -y from the edge y. Its two sides are smooth walls."""
    rise, half = (z1 - z0) / count, width / 2
    pieces = max(1, round(width / step))
    for i in range(count):
        z, front = z1 - rise * i, y - run * (i + 1)
        for k in range(pieces):
            a, b = x - half + width * k / pieces, x - half + width * (k + 1) / pieces
            with part.solid():
                part.face([(a, front, z - rise), (b, front, z - rise), (b, front, z), (a, front, z)], part.pick(riser, 0.02))
                part.face([(a, front, z), (b, front, z), (b, front + run, z), (a, front + run, z)], part.pick(tread, 0.02))
        for way in (-1, 1):
            u = x + way * half
            points = [(u, front, z0), (u, front + run, z0), (u, front + run, z), (u, front, z)]
            part.face(points if way > 0 else points[::-1], part.pick(side, 0.01))


# --- the building site ----------------------------------------------------------------------------------


def pegs(part, points, every=1):
    """Pegs with a rope mark the line of the building."""
    points = points[::every]
    for a, b in zip(points, points[1:] + points[:1]):
        part.rod((*a, 0), (*a, 0.6), 0.04, p.PALE_WOOD, sides=5)
        part.beam((*a, 0.5), (*b, 0.5), 0.028, 0.028, p.COTTON[0], ends=False)


def stones(part, x, y, z=0.0, across=3, rows=2, high=2, size=0.42, color=None):
    """Blocks of limestone that wait."""
    for k in range(high):
        for i in range(across - (k > 0)):
            for j in range(rows):
                part.box(x + (i - (across - 1) / 2 + 0.5 * (k > 0)) * size * 1.06, y + (j - (rows - 1) / 2) * size * 1.06, z + k * size * 0.72, size, size, size * 0.71, color or p.LIMESTONE, bevel=0.03, jitter=0.012)


def rubble(part, points, z, color=None):
    """The rough core of a platform, before the plaster: a ring of stones around loose fill."""
    line = [*points, points[0]]
    around = outline.length(line)
    count = round(around / 0.55)
    for k in range(count):
        (x, y), turn = outline.at(line, around * (k + 0.5) / count)
        with part.placed(x, y, 0, turn=turn):
            part.box(0, 0.2, 0, around / count - 0.03, 0.4, z * part.rng.uniform(0.92, 1.0), color or p.LIMESTONE, bevel=0.03)
    furniture.ground(part, outline.offset(points, 0.3, closed=True), z - 0.012, color=p.DARK_STONE, soft=0, rings=3)


def plaster_pit(part, x, y, size=0.75):
    """Wet lime in a ring of earth."""
    part.lathe(x, y, 0.0, [(size, 0), (size * 0.9, 0.15), (size * 0.76, 0.16), (size * 0.68, 0.05)], p.DARK_EARTH, sides=11, smooth=False, top=False, wobble=0.05)
    part.lathe(x, y, 0.03, [(size * 0.74, 0.07), (size * 0.2, 0.09)], p.BURNED, sides=11)
