"""The movements in deep water, measured on their poses. No picture and no Blender is necessary."""

import sys
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[3] / "art" / "people"))

from kit import measure  # noqa: E402
from moves import water  # noqa: E402

# The hoe has the longest handle: see `hoe` in art/people/bodies/tools.py.
HOE = (-0.50, 0.66)


class Water(unittest.TestCase):
    def test_no_tool_on_the_back_goes_through_the_swimmer(self):
        for clip in water.clips():
            room = min(measure.room_to_body(pose, measure.weapon_line(pose, *HOE)) for pose in clip.poses)
            with self.subTest(clip.name):
                self.assertGreater(room, 0)


if __name__ == "__main__":
    unittest.main()
