"""The measures of each animal. No Blender is necessary to read them, so the tests of the movements use them too."""

from shapes.measures import Measures

STAG = Measures(height=1.20, legs=1.05, neck=0.96, neck_thick=1.22, throat=0.045, depth=1.05, width=1.06, haunch=1.03, head=1.0, bone=0.99, ear=0.86, muzzle=1.04)
DOE = Measures(legs=1.08, bone=0.92)
# A young animal has long legs and a short neck.
FAWN = Measures(height=0.68, length=0.84, legs=1.18, neck=0.76, neck_thick=0.96, head=1.12, bone=1.20, ear=1.28, width=0.98, haunch=0.88, depth=0.92)

EWE = Measures(height=0.70, length=0.92, legs=0.86, neck=0.74, head=1.08, bone=1.25, haunch=1.0, ear=0.95, muzzle=1.05, tail=2.4, cut=(0.47, 0.42), knee=(0.60, 0.40), breast=0.455, chin=True, grain=1.05)
RAM = Measures(height=0.78, length=0.95, legs=0.84, neck=0.76, head=1.08, bone=1.35, width=1.04, haunch=1.0, ear=0.90, muzzle=1.12, tail=2.4, cut=(0.47, 0.42), knee=(0.60, 0.40), breast=0.455, chin=True, grain=0.89)
LAMB = Measures(height=0.44, length=0.80, legs=1.04, neck=0.72, head=1.28, bone=1.50, width=0.80, haunch=0.9, depth=0.82, ear=1.25, muzzle=0.95, tail=2.4, cut=(0.47, 0.42), knee=(0.60, 0.40), breast=0.455, chin=True, grain=0.95)

# A rabbit that stands on straight legs. It nearly never does: it sits with a round back and hops.
_RABBIT = {
    "Hips": (0, 0.330, 0.760), "Loin": (0, 0.150, 0.790), "Spine": (0, -0.010, 0.790), "Chest": (0, -0.160, 0.760),
    "Neck": (0, -0.380, 0.760), "NeckTop": (0, -0.500, 0.900), "Head": (0, -0.585, 1.030), "Jaw": (0, -0.620, 0.955),
    "Tail": (0, 0.535, 0.780), "Tail2": (0, 0.560, 0.800), "Tail3": (0, 0.585, 0.815), "Tail4": (0, 0.610, 0.830),
    "Ear": (0.036, -0.580, 1.070), "FShoulder": (0.055, -0.300, 0.800), "FUpper": (0.090, -0.390, 0.600), "FLower": (0.085, -0.245, 0.455),
    "FCannon": (0.072, -0.270, 0.180), "FToe": (0.070, -0.280, 0.055), "HUpper": (0.095, 0.350, 0.790), "HLower": (0.130, 0.150, 0.530),
    "HCannon": (0.100, 0.490, 0.300), "HToe": (0.100, 0.240, 0.060),
}  # fmt: skip
RABBIT = Measures(height=0.30, length=0.84, head=1.32, hops=True, cut=(0.36, 0.36), knee=(0.62, 0.40), grain=0.8, apart=0.022, moved=_RABBIT)
KIT = Measures(height=0.20, head=1.55, length=0.82, ear=0.82, hops=True, cut=(0.36, 0.36), knee=(0.62, 0.40), grain=0.8, apart=0.022, moved=_RABBIT)

# The dogs and the cat stand on their toes, with short bones over them and a long tail.
_HOUND = {
    "Hips": (0, 0.340, 0.870), "Loin": (0, 0.160, 0.885), "Spine": (0, 0.000, 0.880), "Chest": (0, -0.150, 0.855),
    "Neck": (0, -0.385, 0.830), "NeckTop": (0, -0.500, 0.985), "Head": (0, -0.590, 1.130), "Jaw": (0, -0.640, 1.050),
    "Tail": (0, 0.500, 0.870), "Tail2": (0, 0.600, 0.780), "Tail3": (0, 0.670, 0.670), "Tail4": (0, 0.725, 0.555),
    "Ear": (0.058, -0.585, 1.135), "FShoulder": (0.060, -0.320, 0.900), "FUpper": (0.100, -0.420, 0.680), "FLower": (0.092, -0.235, 0.520),
    "FCannon": (0.085, -0.262, 0.215), "FToe": (0.085, -0.285, 0.060), "HUpper": (0.080, 0.340, 0.790), "HLower": (0.108, 0.205, 0.505),
    "HCannon": (0.088, 0.475, 0.270), "HToe": (0.088, 0.430, 0.060),
}  # fmt: skip
_PET = {"pet": True, "apart": 0.030, "cut": (0.44, 0.44), "knee": (0.62, 0.40), "breast": 0.46, "chin": True}
WATCHDOG = Measures(height=0.66, length=0.97, legs=0.94, head=1.22, bone=1.25, width=1.20, depth=1.05, neck=0.92, neck_thick=1.25, **_PET, moved=_HOUND | {"Ear": (0.062, -0.590, 1.160)})
# The tail lies in a ring over the back.
SLENDERDOG = Measures(height=0.66, length=0.94, legs=1.08, head=1.12, bone=0.86, width=0.84, neck=1.10, neck_thick=0.86, haunch=0.95, **_PET, moved=_HOUND | {"Tail": (0, 0.495, 0.890), "Tail2": (0, 0.605, 0.955), "Tail3": (0, 0.625, 1.070), "Tail4": (0, 0.530, 1.135)})
HOUSEDOG = Measures(height=0.31, length=0.98, legs=0.80, head=1.42, bone=1.30, width=1.22, neck=0.86, neck_thick=1.22, **_PET, moved=_HOUND | {"Ear": (0.062, -0.590, 1.155), "Tail": (0, 0.490, 0.900), "Tail2": (0, 0.585, 0.990), "Tail3": (0, 0.590, 1.110), "Tail4": (0, 0.500, 1.170)})
# The head of a cat is low and near the shoulders.
CAT = Measures(height=0.30, length=1.12, legs=0.94, head=1.34, bone=1.16, width=1.08, neck=0.78, neck_thick=1.10, **_PET, moved=_HOUND | {"NeckTop": (0, -0.530, 0.930), "Head": (0, -0.640, 1.035), "Jaw": (0, -0.690, 0.955), "Ear": (0.068, -0.650, 1.048), "Tail2": (0, 0.630, 0.850), "Tail3": (0, 0.765, 0.800), "Tail4": (0, 0.905, 0.760)})

# The animals that work. Their head, their tail and their ears have places of their own.
def _worker(neck, top, poll, ear, tail):
    y, z = poll
    return {
        "Neck": (0, *neck), "NeckTop": (0, *top), "Head": (0, y, z), "Jaw": (0, y - 0.035, z - 0.080), "Ear": (ear, y - 0.010, z + 0.015),
    } | {f"Tail{number or ''}": (0, *spot) for number, spot in zip((0, 2, 3, 4), tail)}  # fmt: skip


# An ox carries its head low, about at the height of the withers. It walks slowly, and most of its feet stand.
OX = Measures(height=1.30, length=1.05, legs=0.86, neck=1.0, head=1.28, width=1.44, works=True, pace=(1.9, 0.70, 0.7, 0.88), far=(138, 56), grain=0.655, cut=(0.47, 0.43), breast=0.455, chin=True, moved=_worker(
    (-0.400, 0.800), (-0.545, 0.890), (-0.685, 0.975), 0.082, ((0.545, 0.900), (0.605, 0.790), (0.625, 0.640), (0.630, 0.480))))
DONKEY = Measures(height=1.08, length=0.98, legs=0.94, neck=0.95, head=1.34, width=1.20, works=True, pace=(1.6, 0.67, 0.8, 0.90), far=(148, 60), grain=0.754, cut=(0.48, 0.43), breast=0.50, chin=True, moved=_worker(
    (-0.400, 0.810), (-0.540, 1.000), (-0.640, 1.165), 0.040, ((0.545, 0.890), (0.600, 0.800), (0.622, 0.690), (0.630, 0.575))))

# A wild pig has its highest point over the shoulders and a long head that it carries low. Its legs are short.
_PIG = _worker((-0.385, 0.730), (-0.470, 0.800), (-0.560, 0.890), 0.070, ((0.540, 0.790), (0.575, 0.690), (0.590, 0.580), (0.592, 0.470)))
_ROOTS = {"cut": (0.44, 0.41), "knee": (0.60, 0.40), "breast": 0.40, "chin": True, "apart": 0.040}
BOAR = Measures(height=0.86, length=1.00, legs=0.80, head=1.18, bone=1.34, ear=0.74, **_ROOTS, moved=_PIG)
SOW = Measures(height=0.72, length=1.05, legs=0.78, head=1.12, bone=1.28, ear=0.80, grain=1.05, **_ROOTS, moved=_PIG)
PIGLET = Measures(height=0.34, length=0.94, legs=0.90, head=1.18, bone=1.36, ear=0.90, grain=0.85, **_ROOTS, moved=_PIG | {"Head": (0, -0.545, 0.900)})
