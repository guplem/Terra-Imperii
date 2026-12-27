"""The broad collar and the necklace lie over all cloth, and long hair lies over them. No Blender is necessary."""

import sys
import types
import unittest
from pathlib import Path

import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parents[3] / "art" / "people"))
# Only the bake of the light needs it, and this test bakes nothing.
sys.modules.setdefault("mathutils", types.SimpleNamespace(Vector=tuple))
sys.modules.setdefault("mathutils.bvhtree", types.SimpleNamespace(BVHTree=None))

from bodies.people import FACES, LIMBS, SHAPES  # noqa: E402
from bodies.peoples import PEOPLES  # noqa: E402
from kit.mesh import Skin  # noqa: E402
from kit.pose import Pose  # noqa: E402
from kit.skeleton import INDEX, REST  # noqa: E402
from kit.turns import turned  # noqa: E402
from moves import daily  # noqa: E402

DEEP = 0.03  # metres: how far over a jewel this test looks for cloth
JEWELS = ("Collar", "Necklace")
CLIPS = {clip.name: clip for clip in daily.clips()}


def triangles(skin, start, end, pose):
    """The triangles of some faces in a pose."""
    places = {bone: pose.place(bone) for bone in INDEX}
    at = {}
    for i in {i for corners, *_ in skin.faces[start:end] for i in corners}:
        p = skin.points[i]
        at[i] = sum(w * (places[bone] + turned(pose[bone], p - REST[INDEX[bone]])) for bone, w in skin.weights[i].items())
    return np.array([[at[c[0]], at[c[k]], at[c[k + 1]]] for c, *_ in skin.faces[start:end] for k in range(1, len(c) - 1)])


def hidden(jewel, cloth):
    """How far cloth lies over the jewel, in metres. It looks from points of the jewel along its normals. Also for a jewel over hair."""
    shares = np.array([(a / 6, b / 6, (6 - a - b) / 6) for a in range(1, 5) for b in range(1, 6 - a)])
    normal = np.cross(jewel[:, 1] - jewel[:, 0], jewel[:, 2] - jewel[:, 0])
    long = np.linalg.norm(normal, axis=1)
    jewel, normal = jewel[long > 1e-9], normal[long > 1e-9] / long[long > 1e-9, None]
    worst = 0.0
    a, u, v = cloth[:, 0], cloth[:, 1] - cloth[:, 0], cloth[:, 2] - cloth[:, 0]
    for corners, n in zip(jewel, normal):
        middle = corners.mean(0)
        near = np.linalg.norm(cloth - middle, axis=2).min(1) < 0.15
        first, one, two = a[near], u[near], v[near]
        h = np.cross(n, two)
        size = (one * h).sum(1)
        size = np.where(np.abs(size) > 1e-12, size, np.inf)
        s = (shares @ corners)[:, None] - first
        q = np.cross(s, one)
        x, y, far = (s * h).sum(2) / size, q @ n / size, (q * two).sum(2) / size
        hit = np.isfinite(size) & (x >= 0) & (y >= 0) & (x + y <= 1) & (far > 0) & (far < DEEP)
        worst = max(worst, far[hit].max(initial=0.0))
    return worst


def dressed():
    """Each body with a jewel, as (name, skin, the faces of the cloth, the faces of the jewel)."""
    for people, folk in PEOPLES.items():
        for name, options in folk.OPTIONS.items():
            for jewel in set(options) & set(JEWELS):
                for tunic in {None, "Tunic"} & {None, *options}:
                    for level in (0, 1):
                        skin = Skin(level)
                        folk.clothes(skin, name, SHAPES[name], LIMBS[name])
                        if tunic:
                            folk.option(skin, tunic, None, SHAPES[name])
                        cloth = len(skin.faces)
                        folk.option(skin, jewel, None, SHAPES[name])
                        yield f"{people} {name} {tunic} {level}", name, skin, cloth


def poses(name):
    yield "rest", Pose()
    walk = {"Man": "WalkManHeavy", "Woman": "WalkWomanProud"}.get(name, "WalkOld")
    stand = {"Man": "Man", "Woman": "Woman"}.get(name, "Old")
    for clip in (CLIPS["IdleFold" + stand], CLIPS["Talk" + stand], CLIPS[walk]):
        for part in (0, 0.25, 0.5, 0.75):
            yield clip.name, clip.poses[round(part * (len(clip.poses) - 1))]


class Collar(unittest.TestCase):
    def test_no_cloth_comes_through_a_jewel(self):
        for body, name, skin, cloth in dressed():
            for clip, pose in poses(name):
                with self.subTest(f"{body} {clip}"):
                    self.assertEqual(hidden(triangles(skin, cloth, None, pose), triangles(skin, 0, cloth, pose)), 0)

    def test_no_jewel_comes_through_long_hair(self):
        for name in ("Woman", "OldWoman"):
            for level in (0, 1):
                skin = Skin(level)
                PEOPLES["egypt"].option(skin, "Collar", None, SHAPES[name])
                beads = len(skin.faces)
                PEOPLES["egypt"].option(skin, "LongWig", FACES[name], SHAPES[name])
                hair = beads + skin.by_level(18, 12)  # the first faces are the lower edge, which looks down
                for clip, pose in poses(name):
                    with self.subTest(f"{name} {level} {clip}"):
                        self.assertEqual(hidden(triangles(skin, hair, None, pose), triangles(skin, 0, beads, pose)), 0)


if __name__ == "__main__":
    unittest.main()
