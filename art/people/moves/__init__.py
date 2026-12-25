"""All the animations, in the order of the file."""


def all_clips():
    from . import combat, daily, farm, water, work

    return [*daily.clips(), *work.clips(), *farm.clips(), *combat.clips(), *water.clips()]
