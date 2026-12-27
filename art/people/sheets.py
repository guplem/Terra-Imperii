"""The contact sheets of `preview.py move`: one row for each animation."""

from bodies.tools import LOADS, TOOLS, make_thing
from kit.clip import FPS
from kit.measure import slide
from kit.pose import Pose
from kit.turns import turned
from moves import all_clips, combat
from preview import LOOKS, choose, draw, draw_person, floor, make, render, scene
from soldiers import draw_fighter

HELD = {
    "Chop": "Axe", "DigStone": "Pick", "Shovel": "Spade", "Hammer": "Hammer", "Hoe": "Hoe", "Harvest": "Sickle", "DrawWater": "Rope", "Eat": "Bread",
    "WalkTool": "Axe", "CarryArms": "Block", "CarryShoulder": "Log", "HoldArms": "Basket", "HoldShoulder": "Amphora", "Sow": "Basket", "Gather": "BerryBasket", "Throw": "StoneSpear",
    "Take": "Block", "Put": "Block",
}  # fmt: skip


_things = {}


def draw_thing(name, pose, at, turn, size):
    skin = _things.setdefault(name, None) or make_thing(name)
    _things[name] = skin
    if name in TOOLS:
        place, way = pose.tool_frame()
    else:
        place, way = pose.load
    points = [place + turned(way, p) for p in skin.points]
    normals = [turned(way, n) for n in skin.normals]
    faces = [(corners, [tuple(a * b for a, b in zip(color, skin.light[i])) for i in corners]) for corners, _, color, _ in skin.faces]
    draw(points, normals, faces, at, turn, size)


def show_moves(words, option):
    """`preview.py move Chop Hoe --side=40 --frames=10 --who=Man --hold=Hoe`."""
    choose(option.get("looks", "rome"))  # this module has its own copy of `preview`
    count, who, side = int(option.get("frames", 10)), option.get("who", "Man"), float(option.get("side", 40))
    clips = {clip.name: clip for clip in all_clips()}
    names = [name for name, clip in clips.items() if {name, clip.facts.get("kind")} & set(words)] or list(clips)
    fights = {clip.name for clip in combat.clips()} & set(names)
    wide, high = float(option.get("wide", 1.25)), float(option.get("high", 2.0))
    scene(count * wide, len(names) * high, int(option.get("width", 1700)))
    size = LOOKS[who][5]
    skin = make(who, int(option.get("level", 0)))
    for r, name in enumerate(names):
        clip = clips[name]
        z = (len(names) - 1 - r) * high + 0.12
        print(f"SLIDE {name}: {slide(clip):.1f} cm, {(len(clip.poses) - 1) / FPS:.2f} s, a hand misses by {max(p.miss for p in clip.poses) * 100:.1f} cm")
        for i in range(count):
            last = len(clip.poses) - 1
            pose = clip.poses[round(last * i / (count if clip.loop else count - 1))]
            at = ((i + 0.5) * wide, 0, z)
            floor(at[0], z, wide * 0.96)
            if name in fights:
                draw_fighter(who, at, side, pose, clip, i / (count if clip.loop else count - 1), option, skin)
                continue
            draw_person(who, at, side, pose, skin=skin)
            held = option.get("hold", HELD.get(clip.facts.get("kind", name)))
            if held and (held in TOOLS or (held in LOADS and pose.load)):
                draw_thing(held, pose, at, side, size)
    render(option.get("file", "move.png"))


__all__ = ["Pose", "show_moves"]
