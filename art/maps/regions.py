"""Builds the coasts of a whole region of the Earth, for the small map that shows where a land is.

Each file in `regions/` becomes one file in `src/Play/Maps/Regions`, with the places of all recipes that name it.
"""

import json
import math
import struct
import zipfile
from pathlib import Path

import sources

HERE = Path(__file__).parent
TARGET = HERE.parents[1] / "src" / "Play" / "Maps" / "Regions"
SIDES = ("west", "east", "south", "north")

# The coasts go on for one degree outside of the region, so the pen never draws the edge of the data.
MARGIN = 1

# In hundredths of a degree: a point needs so much way from the last one, and an island needs so much width.
STEP = 6
ISLAND = 14


def read(name: str) -> dict:
    return json.loads((HERE / "regions" / f"{name}.json").read_text(encoding="utf-8"))


def recipes(name: str) -> dict[str, dict]:
    """The recipes of the places in a region."""
    found = {file.stem: json.loads(file.read_text(encoding="utf-8")) for file in sorted((HERE / "recipes").glob("*.json"))}
    for place, recipe in found.items():
        if not (HERE / "regions" / f"{recipe.get('region')}.json").exists():
            raise SystemExit(f"The recipe {place} needs a `region`, such as \"mediterranean\". See art/maps/AGENTS.md.")
    return {place: recipe for place, recipe in found.items() if recipe["region"] == name}


def places(name: str) -> dict[str, list[float]]:
    return sides_of(recipes(name))


def sides_of(chosen: dict[str, dict]) -> dict[str, list[float]]:
    return {place: [recipe[side] for side in SIDES] for place, recipe in chosen.items()}


def cut(ring: list, axis: int, edge: float, sign: int) -> list:
    """The part of a ring on one side of a line (Sutherland and Hodgman)."""
    result = []
    for before, here in zip(ring[-1:] + ring[:-1], ring):
        was_in, is_in = sign * (before[axis] - edge) >= 0, sign * (here[axis] - edge) >= 0
        if was_in != is_in:
            share = (edge - before[axis]) / (here[axis] - before[axis])
            crossing = [before[0] + (here[0] - before[0]) * share, before[1] + (here[1] - before[1]) * share]
            crossing[axis] = edge
            result.append(tuple(crossing))
        if is_in:
            result.append(here)
    return result


def opened(place: tuple, straits: list[dict]) -> tuple:
    """The place after each strait near it became wider. A true strait is thinner than the pen."""
    for strait in straits:
        (x, y), (to_x, to_y) = strait["at"]
        way_x, way_y = to_x - x, to_y - y
        share = min(1, max(0, ((place[0] - x) * way_x + (place[1] - y) * way_y) / (way_x ** 2 + way_y ** 2)))
        off_x, off_y = place[0] - (x + way_x * share), place[1] - (y + way_y * share)
        away = math.sqrt(off_x ** 2 + off_y ** 2)
        if 0 < away < strait["reach"]:
            half = strait["open"] / 2
            more = (half + away * (strait["reach"] - half) / strait["reach"]) / away
            place = (place[0] + off_x * (more - 1), place[1] + off_y * (more - 1))
    return place


def thin(ring: list) -> list[int]:
    """Whole hundredths of a degree, with no points that the pen cannot show."""
    result: list[tuple[int, int]] = []
    for place in ring:
        x, y = (int(value * 100 + (0.5 if value >= 0 else -0.5)) for value in place)
        if not result or (x - result[-1][0]) ** 2 + (y - result[-1][1]) ** 2 >= STEP ** 2:
            result.append((x, y))
    return [value for place in result for value in place]


def area(ring: list) -> float:
    """Twice the area. In a file of forms, land is above zero, and a sea inside it is below."""
    return sum(here[1] * after[0] - here[0] * after[1] for here, after in zip(ring, ring[1:] + ring[:1]))


def coasts(shapes: bytes, region: dict) -> list[tuple[str, list[int]]]:
    """The land and the closed seas of the region, the largest first. So each one is drawn over what is around it."""
    west, east, south, north = (region[side] for side in SIDES)
    edges = ((0, west - MARGIN, 1), (0, east + MARGIN, -1), (1, south - MARGIN, 1), (1, north + MARGIN, -1))
    found = []
    at = 100
    while at < len(shapes):
        size = 2 * struct.unpack_from(">i", shapes, at + 4)[0]
        record = shapes[at + 8:at + 8 + size]
        at += 8 + size
        parts, count = struct.unpack_from("<2i", record, 36)
        starts = [*struct.unpack_from(f"<{parts}i", record, 44), count]
        numbers = struct.unpack_from(f"<{2 * count}d", record, 44 + 4 * parts)
        for first, last in zip(starts, starts[1:]):
            # A ring has its first point again at the end.
            ring = [opened((numbers[2 * i], numbers[2 * i + 1]), region.get("straits", [])) for i in range(first, last - 1)]
            for edge in edges:
                ring = cut(ring, *edge) if ring else ring
            line = thin(ring)
            if len(line) >= 6 and max(max(line[::2]) - min(line[::2]), max(line[1::2]) - min(line[1::2])) >= ISLAND:
                turn = area(ring)
                found.append((abs(turn), "land" if turn > 0 else "sea", line))
    return [(kind, line) for _, kind, line in sorted(found, key=lambda each: (-each[0], each[2]))]


def write(name: str, region: dict, chosen: dict[str, dict], rings: list[tuple[str, list[int]]]) -> str:
    """The text of the file. A place has its west, east, south and north. The coasts are pairs of a longitude and a latitude."""
    head = {"name": name, **{side: region[side] for side in SIDES}, "places": sides_of(chosen)}
    lines = ",\n".join(json.dumps({"kind": kind, "at": line}, separators=(",", ":")) for kind, line in rings)
    return f"{json.dumps(head)[:-1]}, \"coasts\": [\n{lines}\n]}}\n"


def build() -> None:
    with zipfile.ZipFile(sources.fetch(sources.COASTS)) as pack:
        shapes = pack.read("ne_50m_land.shp")
    TARGET.mkdir(parents=True, exist_ok=True)
    for file in sorted((HERE / "regions").glob("*.json")):
        region = read(file.stem)
        text = write(file.stem, region, recipes(file.stem), coasts(shapes, region))
        (TARGET / f"{file.stem}.region").write_text(text, encoding="utf-8", newline="\n")
        print(f"{file.stem}: {len(text) / 1024:.0f} KB")
