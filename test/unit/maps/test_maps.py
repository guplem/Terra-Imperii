"""The maps with small sources made here, so that no test needs the large files or the network."""

import json
import os
import struct
import subprocess
import sys
import unittest
import zlib
from pathlib import Path
from tempfile import TemporaryDirectory

import numpy as np

MAPS = Path(__file__).resolve().parents[3] / "art" / "maps"
sys.path.insert(0, str(MAPS))

import build  # noqa: E402
import earth  # noqa: E402
import regions  # noqa: E402
import shape  # noqa: E402
import sources  # noqa: E402

RECIPE = {
    "west": 10.0, "east": 11.0, "south": 40.0, "north": 41.0, "cells": 64, "seed": 7,
    "city": {"at": [10.5, 40.5]}, "famous": [{"material": "stone", "at": [10.8, 40.8]}],
    "lens": {"at": [10.5, 40.5], "radius": 40, "magnify": 5},
    "stretch": [[0, 1], [100, 10], [1000, 50]],
    "rivers": [{"course": [[10.99, 40.6], [10.4, 40.5], [10.05, 40.45]]}, {"fords": 5, "course": [[10.99, 40.2], [10.05, 40.15]]}],
    "hills": [{"at": [10.55, 40.55], "radius": 16, "height": 6}],
}


def small_earth():
    """The sea in the west, and ground that rises to the east."""
    area = earth.window(10.0, 11.0, 40.0, 41.0, 4)
    height = np.fromfunction(lambda row, column: (column - 60) * 2 + (row * 7 % 5), (area.rows, area.columns))
    biomes = np.where(height > 200, 4, 12).astype(np.uint8)
    return area, height, biomes


def make() -> bytes:
    return build.make(RECIPE, *small_earth())


def tiff(values: np.ndarray, side: int) -> bytes:
    """A file in the way of ETOPO: squares, deflate and the predictor for fractions."""
    squares = []
    for row in range(0, values.shape[0], side):
        for column in range(0, values.shape[1], side):
            part = values[row:row + side, column:column + side].astype("<f4")
            planes = part.view(np.uint8).reshape(side, side, 4).transpose(0, 2, 1)[:, ::-1].reshape(side, -1)
            squares.append(zlib.compress(np.diff(planes, axis=1, prepend=np.uint8(0)).astype(np.uint8).tobytes()))
    body = b"".join(squares)
    offsets = [8 + sum(map(len, squares[:i])) for i in range(len(squares))]
    lists = 8 + len(body)
    short = [(256, values.shape[1]), (257, values.shape[0]), (258, 32), (259, 8), (317, 3), (322, side), (323, side)]
    count = len(squares)
    tags = [struct.pack("<HHII", tag, 3, 1, value) for tag, value in short]
    tags += [struct.pack("<HHII", 324, 4, count, lists), struct.pack("<HHII", 325, 4, count, lists + 4 * count),
             struct.pack("<HHII", 339, 3, 1, 3)]
    return (b"II*\0" + struct.pack("<I", lists + 8 * count) + body + struct.pack(f"<{count}I", *offsets)
            + struct.pack(f"<{count}I", *map(len, squares)) + struct.pack("<H", len(tags)) + b"".join(tags))


class Files(unittest.TestCase):
    def test_a_picture_of_etopo_gives_its_numbers(self):
        values = np.arange(32 * 48, dtype="<f4").reshape(32, 48) * 1.25 - 700
        with TemporaryDirectory() as folder:
            file = Path(folder) / "small.tif"
            file.write_bytes(tiff(values, 16))
            np.testing.assert_array_equal(earth.read_tiff(file), values)

    def test_a_hole_in_a_region_stays_empty(self):
        area = earth.Window(0, 0, 20, 20)
        def ring(low, high):
            corners = [(low, low), (high, low), (high, high), (low, high), (low, low)]
            return np.array([(area.lon(column), area.lat(row)) for column, row in corners])
        inside = earth.fill([ring(1.5, 15.5), ring(4.5, 8.5)], area)
        self.assertEqual(inside.sum(), 14 * 14 - 4 * 4)
        self.assertFalse(inside[6, 6])
        self.assertTrue(inside[10, 10])

    def test_a_changed_or_unknown_source_stops_the_script(self):
        sources.check("a", "1", {"a": "1"})
        for known in ({"a": "2"}, {}):
            with self.assertRaises(SystemExit):
                sources.check("a", "1", known)

    def test_the_name_of_a_tile_is_its_north_west_corner(self):
        self.assertEqual(sources.tile_name(45, 0), "ETOPO_2022_v1_15s_N45E000_surface.tif")
        self.assertEqual(sources.tile_name(-15, -75), "ETOPO_2022_v1_15s_S15W075_surface.tif")


class Shapes(unittest.TestCase):
    def test_the_lens_goes_there_and_back_and_changes_nothing_outside(self):
        lens = shape.Lens(100, 100, 50, 8)
        x, z = np.array([100.0, 101, 120, 149, 180]), np.array([100.0, 99, 110, 100, 60])
        back = lens.to_game(*lens.to_earth(x, z))
        np.testing.assert_allclose(back, (x, z), atol=1e-6)
        self.assertEqual(lens.to_earth(x, z)[0][-1], 180)
        self.assertLess(lens.to_earth(np.array([102.0]), np.array([100.0]))[0][0] - 100, 0.3)

    def test_a_drained_marsh_below_the_sea_is_land(self):
        height = np.full((9, 9), 5.0)
        height[:, 0] = -50
        height[:, 1] = -1
        height[4, 5] = -3
        sea = shape.open_sea(height)
        self.assertEqual(sea.sum(), 18)
        self.assertGreater(shape.stretched(height, sea, [[0, 1], [10, 2]])[4, 5], 0)

    def test_a_recipe_can_correct_the_shore_of_today(self):
        area = earth.Window(0, 0, 20, 20)
        def ring(west, north, east, south):
            corners = [(west, north), (east, north), (east, south), (west, south)]
            return [[area.lon(column), area.lat(row)] for column, row in corners]
        height = np.full((20, 20), 5.0)
        height[:, :10] = -30
        height[15:, 15:] = -30
        sea = shape.shore(height, area, {"dry": [{"ring": ring(4.5, 2.5, 12.5, 6.5)}], "wet": [{"ring": ring(11.5, 9.5, 14.5, 12.5)}]})
        self.assertFalse(sea[4, 6])
        self.assertTrue(sea[4, 3])
        self.assertTrue(sea[11, 13])
        self.assertFalse(sea[11, 16])
        np.testing.assert_array_equal(shape.shore(height, area, {}), shape.open_sea(height))

    def test_the_river_takes_the_valley_and_has_a_place_at_each_metre(self):
        height = np.full((9, 9), 500.0)
        height[2:7, 1] = height[6, 1:8] = height[2:7, 7] = 0
        way = shape.low_way(height, (1, 2), (7, 2))
        self.assertIn((4, 6), way)
        line = shape.each_metre([(0.0, 0.0), (3.5, 0.0), (3.5, 4.0)])
        self.assertEqual(len(line), 8)


class Build(unittest.TestCase):
    def test_another_process_makes_the_same_bytes(self):
        code = "import hashlib, test_maps; print(hashlib.sha256(test_maps.make()).hexdigest())"
        runs = [subprocess.run([sys.executable, "-B", "-c", code], cwd=Path(__file__).parent, capture_output=True, text=True,
                               check=True, env={**os.environ, "PYTHONHASHSEED": seed}).stdout for seed in ("1", "2")]
        self.assertEqual(len(runs[0].strip()), 64)
        self.assertEqual(runs[0], runs[1])

    def test_the_file_has_all_its_parts(self):
        data = make()
        mark, form, columns, rows, step, seed, *places = struct.unpack_from("<4s4iQ6i", data)
        self.assertEqual((mark, form, columns, rows, step, seed), (b"TMAP", 3, 64, 64, 4, 7))
        self.assertEqual(places[:2], [64_000, 64_000])
        # One famous place, and its material is the first one.
        self.assertEqual(places[2:4], [1, 0])
        self.assertGreater(places[4], 64_000)
        self.assertLess(places[5], 64_000)
        kinds = struct.unpack_from("<i", data, 52)[0]
        points = (64 // 4 + 3) ** 2
        start = 56 + 8 * kinds
        land = np.frombuffer(data, "<i2", points, start).reshape(19, 19)
        self.assertLess(land[9, 1], 0)
        self.assertGreater(land[9, 17], 1000)
        at = start + 3 * points
        rivers = struct.unpack_from("<i", data, at)[0]
        self.assertEqual(rivers, 2)
        at += 4
        for wanted, north, south in ((2, 40, 80), (5, 90, 115)):
            fords, count = struct.unpack_from("<2i", data, at)
            self.assertEqual(fords, wanted)
            line = np.frombuffer(data, "<i4", 2 * count, at + 8).reshape(-1, 2)
            self.assertTrue((line[:, 1] > north * 1000).all() and (line[:, 1] < south * 1000).all(), line)
            at += 8 + 8 * count
        self.assertEqual(len(data), at)

    def test_each_recipe_has_its_city_and_its_famous_places_on_the_map(self):
        for file in (MAPS / "recipes").glob("*.json"):
            recipe = build.read(file.stem)
            self.assertTrue(recipe["famous"] and recipe["rivers"], file.name)
            for lon, lat in [recipe["city"]["at"], *(zone["at"] for zone in recipe["famous"])]:
                self.assertTrue(recipe["west"] < lon < recipe["east"] and recipe["south"] < lat < recipe["north"], file.name)

    def test_each_recipe_lies_in_its_region(self):
        for file in (MAPS / "recipes").glob("*.json"):
            recipe = build.read(file.stem)
            region = regions.read(recipe["region"])
            self.assertTrue(region["west"] < recipe["west"] and recipe["east"] < region["east"]
                            and region["south"] < recipe["south"] and recipe["north"] < region["north"], file.name)


def shapefile(shapes: list) -> bytes:
    """A file of forms, each one a list of rings of places."""
    body = b""
    for number, rings in enumerate(shapes, 1):
        points = [place for ring in rings for place in ring]
        starts = [sum(map(len, rings[:i])) for i in range(len(rings))]
        box = [min(x for x, _ in points), min(y for _, y in points), max(x for x, _ in points), max(y for _, y in points)]
        record = struct.pack(f"<i4d2i{len(rings)}i", 5, *box, len(rings), len(points), *starts)
        record += b"".join(struct.pack("<2d", *place) for place in points)
        body += struct.pack(">2i", number, len(record) // 2) + record
    return bytes(100) + body


def square(west: float, south: float, east: float, north: float) -> list:
    return [(west, south), (west, north), (east, north), (east, south), (west, south)]


class Regions(unittest.TestCase):
    AREA = {"west": 0, "east": 10, "south": 40, "north": 45}

    def test_a_coast_ends_a_little_outside_of_the_region(self):
        (kind, places), = regions.coasts(shapefile([[square(-50, 41, 5, 80)], [square(20, 41, 25, 44)]]), self.AREA)
        self.assertEqual(kind, "land")
        across, down = places[::2], places[1::2]
        self.assertEqual((min(across), max(across), min(down), max(down)), (-100, 500, 4100, 4600))

    def test_a_strait_becomes_wide_enough_for_the_pen(self):
        shapes = shapefile([[[(-9, far), *((x / 2, near) for x in range(-18, 39)), (19, far), (-9, far)]] for near, far in ((42.05, 80), (41.95, 0))])
        strait = {"at": [[2, 42], [8, 42]], "open": 1, "reach": 2}
        for ring in regions.coasts(shapes, {**self.AREA, "straits": [strait]}):
            near = [y for x, y in zip(ring[1][::2], ring[1][1::2]) if 300 <= x <= 700 and 4000 < y < 4400]
            self.assertGreater(len(near), 3)
            self.assertGreaterEqual(min(abs(y - 4200) for y in near), 50)
        # A coast far away stays where it is.
        self.assertEqual(regions.opened((20, 40), [strait]), (20, 40))

    def test_the_sea_inside_a_land_comes_after_it_and_a_rock_is_left_out(self):
        rings = regions.coasts(shapefile([[square(7.02, 41.01, 7.06, 41.05)], [square(1, 41, 9, 44), square(3, 42, 5, 43)[::-1]]]), self.AREA)
        self.assertEqual([kind for kind, _ in rings], ["land", "sea"])

    def test_the_file_has_the_true_place_of_each_map(self):
        text = regions.write("mediterranean", {"west": 0, "east": 10, "south": 40, "north": 45}, {"here": RECIPE}, [("land", [100, 4100, 200, 4100, 200, 4200])])
        data = json.loads(text)
        self.assertEqual((data["name"], data["west"], data["north"]), ("mediterranean", 0, 45))
        self.assertEqual(data["places"]["here"], [10.0, 11.0, 40.0, 41.0])
        self.assertEqual(data["coasts"], [{"kind": "land", "at": [100, 4100, 200, 4100, 200, 4200]}])

    def test_the_file_in_the_game_has_the_sides_and_the_places_of_the_recipes(self):
        for file in (MAPS / "regions").glob("*.json"):
            built = json.loads((regions.TARGET / f"{file.stem}.region").read_text(encoding="utf-8"))
            self.assertEqual({key: built[key] for key in regions.SIDES}, {key: regions.read(file.stem)[key] for key in regions.SIDES})
            self.assertEqual(built["places"], regions.places(file.stem))


if __name__ == "__main__":
    unittest.main()
