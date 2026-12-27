"""The folds of cloth go into the body, are not equal, and a stripe is a part of its cloth. No Blender is necessary."""

import sys
import unittest
from pathlib import Path

import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parents[3] / "art" / "people"))

from bodies.folds import Folds, Stripe, even, ring, tones  # noqa: E402
from kit.mesh import CLOTH, TRIM  # noqa: E402

FOLDS = [Folds(0.13, gather=0.05, seed=seed, count=count) for seed in (1, 4.5, 7.9, 12) for count in (4, 9, 11)]
SHARES = np.linspace(0, 1, 6)


class Cloth(unittest.TestCase):
    def test_the_points_go_around_once_and_never_back(self):
        for folds in FOLDS:
            for striped in (False, True):
                rows = [folds.line(share, striped) for share in SHARES]
                self.assertEqual(len({len(row) for row in rows}), 1)  # each row needs the same number of points
                for row in rows:
                    around = [u for u, _ in row]
                    self.assertTrue(all(b - a > 0.004 for a, b in zip(around, around[1:])))
                    self.assertLessEqual(around[-1] - around[0], 1.0)

    def test_a_fold_goes_into_the_body_and_never_out(self):
        for folds in FOLDS:
            deep = [inward for share in SHARES for _, inward in folds.line(share)]
            self.assertGreaterEqual(min(deep), 0)
            self.assertLessEqual(max(deep), folds.deep + folds.gather)

    def test_no_two_folds_are_equal_and_they_grow_to_the_hem(self):
        for folds in FOLDS:
            hem = [inward for _, inward in folds.line(1.0)[::3]]
            self.assertGreater(max(hem) - min(hem), 0.01)
            self.assertGreater(max(hem), max(inward for _, inward in folds.line(0.3)))

    def test_the_bottom_of_a_fold_is_the_darkest_place(self):
        line = FOLDS[0].line(1.0)
        self.assertEqual(int(np.argmin(tones(line))), int(np.argmax([inward for _, inward in line])))

    def test_a_stripe_has_straight_edges_and_no_fold(self):
        for line in (even(10, True), FOLDS[1].line(1.0, True)):
            points = ring(line, 0.2, 0.15, 0.01, 0.6, stripe=0.03)
            self.assertAlmostEqual(points[0][0], 0.03, places=6)
            self.assertAlmostEqual(points[-1][0], -0.03, places=6)
            self.assertAlmostEqual(points[0][1], points[-1][1], places=6)

    def test_only_the_last_face_of_a_row_is_the_stripe(self):
        slot = Stripe(0.03, 0.5, 0.9).over(CLOTH, [0.4, 0.5, 0.7, 0.9, 1.0], 12)
        self.assertEqual([slot(row, 11) for row in range(4)], [CLOTH, TRIM, TRIM, CLOTH])
        self.assertEqual({slot(row, side) for row in range(4) for side in range(11)}, {CLOTH})


if __name__ == "__main__":
    unittest.main()
