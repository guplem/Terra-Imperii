"""The movements of the animals with four legs."""

from . import calm, gait, hop, pet, rest

MOVES = (calm.stand, calm.listen, calm.lower, calm.eat, calm.raise_, gait.walk, gait.gallop, gait.leap, rest.lie_down, rest.rest, rest.stand_up)


# The rabbits have the same names.
HOPS = (hop.stand, hop.listen, hop.lower, hop.eat, hop.raise_, hop.walk, hop.gallop, hop.leap, hop.lie_down, hop.rest, hop.stand_up)


# An animal that works only goes at a walk.
RUNS = (gait.gallop, gait.leap)


# People hunt these.
FALLS = {"Stag": rest.fall, "Doe": rest.fall, "Fawn": rest.fall, "Rabbit": hop.fall, "Kit": hop.fall, "Boar": rest.fall, "Sow": rest.fall, "Piglet": rest.fall}


def all_clips(skeleton, name=None):
    return _clips(skeleton) + ([FALLS[name](skeleton)] if name in FALLS else [])


def _clips(skeleton):
    if skeleton.m.works:
        return [move(skeleton) for move in MOVES if move not in RUNS]
    return [move(skeleton) for move in (HOPS if skeleton.m.hops else pet.moves_of(skeleton) if skeleton.m.pet else MOVES)]
