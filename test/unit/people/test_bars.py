"""A bent thing is one bar, not a chain of straight pieces. No picture and no Blender is necessary."""

import math
import sys
import unittest
from collections import Counter
from pathlib import Path

import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parents[3] / "art" / "people"))

from bodies.thing import Thing  # noqa: E402

WOOD = (0.5, 0.4, 0.3)
HOOP = [(math.cos(a), 0.2 * math.sin(2 * a), math.sin(a)) for a in (math.tau * i / 14 for i in range(14))]
BENT = [(0, 0, 0), (0, 0, 1), (0, 1, 1)]


def bar(points, size, **more):
    thing = Thing("Tool")
    thing.bar(points, size, WOOD, **more)
    return thing.skin


def edges(skin):
    """How often the faces use each edge, by the places of its ends and its direction."""
    at = [tuple(np.round(p, 6)) for p in skin.points]
    return Counter((at[a], at[b]) for corners, *_ in skin.faces for a, b in zip(corners, corners[1:] + corners[:1]))


class Bars(unittest.TestCase):
    def assert_solid(self, skin):
        used = edges(skin)
        for (a, b), count in used.items():
            self.assertEqual((count, used[b, a]), (1, 1), "an edge is open, or a face is hidden inside")

    def test_a_closed_bar_is_solid_and_costs_less_than_a_chain(self):
        skin, chain = bar(HOOP, 0.05, sides=6, closed=True), Thing("Tool")
        for a, b in zip(HOOP, HOOP[1:] + HOOP[:1]):
            chain.rod(a, b, 0.05, WOOD, 6)
        self.assert_solid(skin)
        self.assertEqual(skin.triangles, 14 * 6 * 2)
        self.assertLess(skin.triangles, chain.skin.triangles)

    def test_an_open_path_is_one_solid_bar(self):
        path = Thing("Tool")
        path.path(HOOP[:6], 0.05, WOOD, 6)
        self.assert_solid(path.skin)
        self.assertEqual(path.skin.triangles, 5 * 6 * 2 + 2 * 4)

    def test_the_faces_look_out_and_the_light_is_smooth_along_the_curve(self):
        skin = bar(HOOP, 0.05, closed=True)
        self.assertEqual(len(skin.points), 14 * 6, "two pieces do not share their points")
        for p, n in zip(skin.points, skin.normals):
            middle = min(HOOP, key=lambda q: np.linalg.norm(p - q))
            self.assertGreater(np.dot(p - middle, n), 0.04)

    def test_a_sharp_corner_stays_sharp_and_keeps_its_thickness(self):
        skin = bar(BENT, 0.1, sides=8)
        corner = [(p, n) for p, n in zip(skin.points, skin.normals) if abs(p[1] + p[2] - 1) < 1e-6 and p[2] > 0.5]
        self.assertEqual(len(corner), 16, "the two pieces need their own light at the corner")
        for p, _ in corner:
            self.assertAlmostEqual(math.hypot(p[0], p[1]), 0.1, 6)
            self.assertAlmostEqual(math.hypot(p[0], p[2] - 1), 0.1, 6)

    def test_a_flat_bar_has_sharp_sides_and_follows_a_changing_size(self):
        skin = bar([(0, 0, 0), (0, 0, 1)], [(0.2, 0.1), (0.4, 0.1)], up=(0, 1, 0))
        self.assert_solid(skin)
        wide = {round(z): max(abs(p[0]) for p in skin.points if p[2] == z) for z in (0, 1)}
        self.assertAlmostEqual(wide[0], 0.1)
        self.assertAlmostEqual(wide[1], 0.2)
        self.assertTrue(all(max(abs(n)) > 0.98 for n in skin.normals))


if __name__ == "__main__":
    unittest.main()
