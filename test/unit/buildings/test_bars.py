"""A bent part of a building is one bar, not a chain of straight pieces. No Blender is necessary."""

import math
import random
import sys
import unittest
from collections import Counter
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path[:0] = [str(HERE), str(HERE.parents[2] / "art" / "buildings")]

import small_mathutils  # noqa: E402

small_mathutils.install()

from kit.bar import rings_along  # noqa: E402
from kit.mesh import Part  # noqa: E402
from mathutils import Vector  # noqa: E402

WOOD = (0.5, 0.4, 0.3)
HOOP = [Vector((math.cos(a), 0.4 * math.sin(2 * a), math.sin(a))) for a in (math.tau * i / 16 for i in range(16))]


def bar(points, size, color=WOOD, **more):
    part = Part(random.Random(1))
    part.bar(points, size, color, **more)
    return part


class Bars(unittest.TestCase):
    def assert_solid(self, part):
        used = Counter()
        for face in part.faces:
            at = [tuple(round(v, 6) for v in p) for p in face.points]
            used.update(zip(at, at[1:] + at[:1]))
        for (a, b), count in used.items():
            self.assertEqual((count, used[b, a]), (1, 1), "an edge is open, or a face is hidden inside")

    def test_a_closed_bar_is_solid_and_costs_less_than_a_chain(self):
        for size, sides in ((0.05, 6), ((0.1, 0.06), 4)):
            with self.subTest(size):
                part, chain = bar(HOOP, size, sides=sides, closed=True), Part(random.Random(1))
                for a, b in zip(HOOP, HOOP[1:] + HOOP[:1]):
                    chain.rod(a, b, 0.05, WOOD, sides)
                self.assert_solid(part)
                self.assertEqual(part.triangles, 16 * sides * 2)
                self.assertLess(part.triangles, chain.triangles)
                self.assertEqual(len({face.solid for face in part.faces}), 1, "it is not one piece")

    def test_an_open_bar_has_two_ends_or_none(self):
        self.assert_solid(bar(HOOP[:5], 0.05))
        self.assertEqual(bar(HOOP[:5], 0.05).triangles - bar(HOOP[:5], 0.05, ends=False).triangles, 2 * 4)

    def test_the_light_is_smooth_along_the_curve_and_a_flat_bar_keeps_its_sharp_sides(self):
        for size, lights in ((0.05, 1), ((0.1, 0.06), 2)):
            with self.subTest(size):
                seen = {}
                for face in bar(HOOP, size, closed=True).faces:
                    for p, n in zip(face.points, face.normals):
                        seen.setdefault(tuple(round(v, 6) for v in p), set()).add(tuple(round(v, 4) + 0.0 for v in n))
                self.assertEqual({len(normals) for normals in seen.values()}, {lights})

    def test_a_bar_does_not_twist(self):
        for closed in (True, False):
            with self.subTest(closed=closed):
                rings, _ = rings_along(HOOP, 0.05, sides=6, closed=closed)
                ends = list(zip(HOOP, HOOP[1:] + HOOP[:1], rings, rings[1:] + rings[:1]))
                for p, q, ring, after in ends if closed else ends[:-1]:
                    way = (q - p).normalized()
                    a, b = (Vector(r[0]) - m for r, m in ((ring, p), (after, q)))
                    a, b = ((v - way * v.dot(way)).normalized() for v in (a, b))
                    self.assertGreater(a.dot(b), math.cos(math.radians(8)))

    def test_the_top_of_a_flat_bar_stays_up(self):
        rings, _ = rings_along(HOOP, (0.1, 0.06), closed=True, up=(0, 1, 0))
        for ring, middle in zip(rings, HOOP):
            self.assertGreater(sum(p[1] for p in ring[2:]) / 2 - middle[1], 0.02)

    def test_a_bar_along_its_own_top_is_an_error(self):
        with self.assertRaises(ValueError):
            rings_along([(0, 0, 0), (0, 0, 1)], (0.1, 0.1), up=(0, 0, 1))

    def test_a_path_that_folds_back_is_an_error(self):
        with self.assertRaises(ValueError):
            rings_along([(0, 0, 0), (1, 0, 0), (0.2, 0.1, 0)], 0.1)

    def test_each_end_has_the_color_of_its_own_ring(self):
        tones = [(0.1, 0, 0), (0.2, 0, 0), (0.3, 0, 0)]
        faces = bar([(0, 0, 0), (0, 0, 1), (0, 0, 2)], 0.1, color=lambda ring, _: tones[ring]).faces
        ends = {face.points[0][2]: face.colors[0] for face in faces if len(face.points) == 6}
        self.assertEqual(ends, {0: tones[0], 2: tones[2]})


if __name__ == "__main__":
    unittest.main()
