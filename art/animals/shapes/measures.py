"""The measures of an animal with four legs, and the places of its bones.

All of them have one skeleton: deer and horses, and also dogs and cats. The back bends in three places and the tail has
four bones, for the animals that need it. The toe bone moves a hoof or a paw. The numbers below are those of a doe that is 1 high at the withers (the highest point of
the shoulders). x is to the left side, -y is the front and z is up. `Measures` changes them into another animal.
"""

from dataclasses import dataclass, field

import numpy as np

# name: (parent, place). The names of the legs begin with F (front) or H (hind).
_CENTER = {
    "Hips": (None, (0, 0.350, 0.860)),
    "Loin": ("Hips", (0, 0.163, 0.868)),
    "Spine": ("Loin", (0, 0.017, 0.865)),
    "Chest": ("Spine", (0, -0.146, 0.845)),
    "Neck": ("Chest", (0, -0.399, 0.820)),
    "NeckTop": ("Neck", (0, -0.554, 1.060)),
    "Head": ("NeckTop", (0, -0.664, 1.285)),
    "Jaw": ("Head", (0, -0.699, 1.205)),
    "Tail": ("Hips", (0, 0.538, 0.905)),
    "Tail2": ("Tail", (0, 0.568, 0.868)),
    "Tail3": ("Tail2", (0, 0.586, 0.832)),
    "Tail4": ("Tail3", (0, 0.598, 0.798)),
}
_SIDE = {
    "Ear": ("Head", (0.036, -0.678, 1.308)),
    "FShoulder": ("Chest", (0.060, -0.339, 0.920)),
    "FUpper": ("FShoulder", (0.100, -0.429, 0.690)),
    "FLower": ("FUpper", (0.092, -0.226, 0.570)),
    "FCannon": ("FLower", (0.080, -0.249, 0.325)),
    "FToe": ("FCannon", (0.076, -0.247, 0.090)),
    "HUpper": ("Hips", (0.075, 0.339, 0.790)),
    "HLower": ("HUpper", (0.108, 0.201, 0.565)),
    "HCannon": ("HLower", (0.080, 0.444, 0.375)),
    "HToe": ("HCannon", (0.078, 0.416, 0.090)),
}
ELBOW = 0.570
_HEAD = np.array(_CENTER["Head"][1])
_NECK = np.array(_CENTER["Neck"][1])


@dataclass
class Measures:
    """`height` is in metres. The other numbers compare with the tables, for an animal of the same height."""

    height: float = 1.08
    length: float = 1.0  # of the trunk
    legs: float = 1.0  # the height of the elbow
    depth: float = 1.0  # of the chest
    width: float = 1.0
    haunch: float = 1.0
    neck: float = 1.0  # its length
    neck_thick: float = 1.0
    throat: float = 0.0  # more hair under the neck
    head: float = 1.0
    bone: float = 1.0  # the thickness of the legs
    ear: float = 1.0
    muzzle: float = 1.0
    tail: float = 1.0  # its length
    hops: bool = False  # a rabbit moves both back legs together, and its back feet lie flat on the ground
    pet: bool = False  # a dog or a cat: it sits, and it has the movements of `moves/pet.py`
    cut: tuple = (0.500, 0.440)  # where the front and the back legs leave the shell of the trunk
    knee: tuple = (0.645, 0.415)  # the skin of the knee bends between these heights
    breast: float = 0.495  # the lowest point of the breast, which lies on the ground when the animal rests
    chin: bool = False  # a thick neck begins at the chin, so there the skin must follow the head, and the breast must not follow the neck
    apart: float = 0.060  # at this distance from the middle, the skin belongs only to the front leg of its side
    grain: float = 1.0  # smaller squares of the skin when it is more than 1
    works: bool = False  # an ox or a donkey never runs: its model has no gallop and no leap
    pace: tuple = (1.45, 0.63, 1.0, 1.0)  # of the walk: seconds of one turn, share of it that a foot stands, height and length of the steps
    far: tuple = (220, 90)  # triangles of the trunk in the two levels of far
    moved: dict = field(default_factory=dict)  # bones that need another place
    forms: dict = field(default_factory=dict)  # tables that replace those of `beast.py`, such as "HEAD"

    def place(self, p):
        """From the numbers of the doe to metres."""
        x, y, z = p
        elbow = ELBOW * self.legs
        z = z * self.legs if z < ELBOW else elbow + (z - ELBOW) * (1 - elbow) / (1 - ELBOW)
        return np.array((x * self.width, y * self.length, z)) * self.height

    def bones(self):
        """name: (parent, place in metres). A bone comes after its parent."""
        result = {}
        neck, poll_spot = (np.array(self.moved.get(name, spot), float) for name, spot in (("Neck", _NECK), ("Head", _HEAD)))

        def add(name, parent, spot):
            spot = np.array(spot, float)
            if name in ("NeckTop", "Head", "Jaw") or name.startswith("Ear"):
                base = self.place(neck)
                poll = base + (poll_spot - neck) * self.neck * self.height
                if name == "NeckTop":
                    at = base + (spot - neck) * self.neck * self.height
                else:
                    at = poll + (spot - poll_spot) * self.head * self.height
            elif name.startswith("Tail"):
                start = np.array(self.moved.get("Tail", _CENTER["Tail"][1]), float)
                at = self.place(start) + (spot - start) * self.tail * self.height
            else:
                at = self.place(spot)
            result[name] = (parent, at)

        for name, (parent, spot) in _CENTER.items():
            add(name, parent, self.moved.get(name, spot))
        for side, sign in (("L", 1), ("R", -1)):
            for name, (parent, spot) in _SIDE.items():
                above = parent if parent in _CENTER else parent + side
                add(name + side, above, np.array(self.moved.get(name, spot)) * (sign, 1, 1))
        return result


NAMES = list(Measures().bones())
