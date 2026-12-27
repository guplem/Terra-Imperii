"""Builds the maps of the real Earth. `bun run maps [name]` starts it.

Each recipe in `recipes/` becomes one file in `src/Sim/Terrain/Maps`, and `regions.py` makes the small maps. AGENTS.md explains the recipe and the file.
"""

import json
import struct
import sys
from pathlib import Path

import numpy as np

import earth
import regions
import shape
from plants import BIOMES

HERE = Path(__file__).parent
TARGET = HERE.parents[1] / "src" / "Sim" / "Terrain" / "Maps"
FORMAT = 3

# People cross a river on foot only at a ford, so a recipe can ask for more.
FORDS = 2

# The rows of `src/Sim/Deposits/MaterialKinds.cs`, in the same order.
MATERIALS = ["stone"]


def whole(value: float) -> int:
    """The nearest whole number."""
    return int(np.floor(value + 0.5))


def millimetres(frame: shape.Frame, at: list[float]) -> list[int]:
    """The place in the game of a place on the Earth."""
    return [whole(float(value) * 1000) for value in frame.game(*at)]


def make(recipe: dict, area: earth.Window, height: np.ndarray, biomes: np.ndarray) -> bytes:
    """The bytes of the file. All numbers are whole and little-endian, and the lengths are millimetres."""
    frame = shape.Frame(recipe)
    columns, rows = area.place(*frame.earth(*shape.grid(frame)))
    game = shape.stretched(height, shape.shore(height, area, recipe), recipe["stretch"])
    land = shape.raise_hills(shape.at_points(game, columns, rows), frame, recipe["hills"])
    rivers = [(river.get("fords", FORDS), shape.river(height, area, frame, river["course"])) for river in recipe["rivers"]]
    kinds = sorted(set(biomes.flat))
    nearest = biomes[np.clip(np.floor(rows + 0.5).astype(int), 0, area.rows - 1),
                     np.clip(np.floor(columns + 0.5).astype(int), 0, area.columns - 1)]
    famous = recipe["famous"]
    return b"".join([
        struct.pack("<4s4iQ2i", b"TMAP", FORMAT, recipe["cells"], recipe["cells"], shape.STEP, recipe["seed"],
                    *millimetres(frame, recipe["city"]["at"])),
        struct.pack("<i", len(famous)),
        *(struct.pack("<3i", MATERIALS.index(zone["material"]), *millimetres(frame, zone["at"])) for zone in famous),
        struct.pack("<i", len(kinds)),
        *(struct.pack("<2i", *BIOMES[int(kind)]) for kind in kinds),
        # Centimetres are fine enough, and they fit in two bytes.
        np.floor(land * 100 + 0.5).astype("<i2").tobytes(),
        np.searchsorted(kinds, nearest).astype(np.uint8).tobytes(),
        struct.pack("<i", len(rivers)),
        *(struct.pack("<2i", fords, len(line)) + b"".join(struct.pack("<2i", whole(x * 1000), whole(z * 1000)) for x, z in line)
          for fords, line in rivers),
    ])


def read(name: str) -> dict:
    return json.loads((HERE / "recipes" / f"{name}.json").read_text(encoding="utf-8"))


def build(name: str) -> bytes:
    recipe = read(name)
    # A river can begin a little outside, and the low way needs room around it.
    area = earth.window(recipe["west"], recipe["east"], recipe["south"], recipe["north"], 24)
    return make(recipe, area, earth.heights(area), earth.biomes(area))


def main(wanted: list[str]) -> None:
    names = sorted(file.stem for file in (HERE / "recipes").glob("*.json"))
    if unknown := set(wanted) - set(names):
        raise SystemExit(f"Unknown: {', '.join(sorted(unknown))}. There are: {', '.join(names)}.")
    for name in wanted or names:
        data = build(name)
        TARGET.mkdir(parents=True, exist_ok=True)
        (TARGET / f"{name}.map").write_bytes(data)
        print(f"{name}: {len(data) / 1024:.0f} KB")
    regions.build()


if __name__ == "__main__":
    main(sys.argv[1:])
