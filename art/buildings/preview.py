"""Renders the GLB files as pictures in captures/: `bun run blender -b -P art/buildings/preview.py -- hut open`.

Words after `--`: names of buildings, and the views `outside`, `open`, `back`, `near`, `inside`, `stages`, `street` or `road`.
"""

import math
import sys
from pathlib import Path

import bpy
from mathutils import Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))
sys.dont_write_bytecode = True
ROOT = Path(__file__).resolve().parents[2]
MODELS = ROOT / "src" / "Game" / "Buildings" / "Models"
from kit.model import painted_material  # noqa: E402

VIEWS = ("outside", "open", "back", "near", "inside", "stages", "street", "road")
# The street: name, x, y, turn. All fronts look to the road.
STREET = [
    ("domus", -14, 13.5, 0),
    ("temple", 0.5, 12.5, 0),
    ("bakery", 12.5, 7, 0),
    ("brick-house", 23, 7, 0),
    ("hut", 25.5, -3.6, 170),
    ("market-stalls", -6.5, -7.5, 180),
    ("well", 4.6, -6.0, 20),
    ("mill", 14, -8.5, 180),
    ("warehouse", 27, -17, 180),
    ("estate-farm", -20, -10, 90),
    ("kiln", -31, 24, 180),
    ("wood-camp", -7, -20, 170),
    ("stable", -31, -7, 25),
    ("quarry", 7, -21, 180),
    # The second street, behind the first one.
    ("theater", -21.5, 34.6, 0),
    ("baths", -4.8, 33.4, 0),
    ("school", 8, 30.6, 0),
    ("training-ground", 22.5, 33.6, 0),
]
TREES = [
    (-23.5, 12, "tree", 1.3), (-25, 17, "tree", 1.6), (-31, 13, "tree", 1.4), (-5, 21, "cypress", 1.2), (-3.9, 16.5, "cypress", 1.0),
    (5.8, 16, "cypress", 1.1), (7, 20, "tree", 1.5), (13, 15.5, "tree", 1.3), (18, 13, "tree", 1.5), (18.2, 5.4, "cypress", 0.8),
    (28.5, 12, "tree", 1.5), (30, 5, "tree", 1.2), (1.2, -10.5, "tree", 1.1), (7.9, -7.5, "cypress", 0.8), (20.7, -7, "cypress", 1.0), (-11.8, -13, "tree", 1.1),
    (-12.4, 41, "tree", 1.5), (-4.5, 41.5, "tree", 1.4), (3, 38.5, "tree", 1.7), (22, 17, "tree", 1.6), (33, -4, "tree", 1.4), (-31, 3.5, "tree", 1.3), (13, 38, "tree", 1.6), (27, 42.5, "tree", 1.5),
    (-12.2, 29, "cypress", 1.0), (-32.5, 31, "tree", 1.6), (2.5, 29, "cypress", 1.0), (32.5, 29, "tree", 1.4), (-29, -16, "tree", 1.5), (16, 5, "bush", 0.8), (-21.8, 5.6, "bush", 1.0), (9.2, 4, "bush", 0.8),
]


SECOND_ROAD = [(-44, 24.9), (-20, 24.6), (0, 24.5), (20, 24.6), (44, 24.2)]
ROAD = [(-44, 0.4), (-30, 1.4), (-14, 1.2), (0, 0.6), (14, 1.2), (28, 0.2), (44, 0.8)]
WAY = [(1.3, 0.2), (1.0, -5), (3.6, -11), (0.8, -16), (-2, -22), (-1, -34)]


def spline(points, step=0.25):
    """A soft line through the points, as a list of places with the same distance between them."""
    ends = [Vector((2 * a[0] - b[0], 2 * a[1] - b[1])) for a, b in ((points[0], points[1]), (points[-1], points[-2]))]
    p = [ends[0], *(Vector(v) for v in points), ends[1]]
    line = []
    for a, b, d, e in zip(p, p[1:], p[2:], p[3:]):
        for k in range(40):
            t = k / 40
            line.append(0.5 * (2 * b + (d - a) * t + (2 * a - 5 * b + 4 * d - e) * t**2 + (3 * b - a - 3 * d + e) * t**3))
    line.append(p[-2])
    total, result, left = 0.0, [line[0]], step
    for a, b in zip(line, line[1:]):
        size = (b - a).length
        while size > 0 and left <= size:
            a = a.lerp(b, left / size)
            result.append(a)
            size, left = (b - a).length, step
        left -= size
        total += size
    return result


def lay(name, points, land=lambda x, y: 0.0, far=False, step=0.25):
    """Bends the pieces of a road along a path. AGENTS.md describes this rule for the game."""
    pieces = {o.name.split(".")[0]: o.data for o in load(name, hide=())}
    line = spline(points, step)
    length = (len(line) - 1) * step
    count = max(1, round(length / 4))
    stretch = length / (count * 4)

    def put(mesh, start, sign=1):
        made = mesh.copy()
        for vertex in made.vertices:
            # In the file the road goes to +Z of Godot, which is -y in Blender.
            x, along = vertex.co.x, start + sign * -vertex.co.y * stretch
            n = min(max(int(along / step), 0), len(line) - 2)
            way = (line[n + 1] - line[n]).normalized()
            # Between two places the direction turns slowly, so the stones do not break.
            after = (line[min(n + 2, len(line) - 1)] - line[min(n + 1, len(line) - 2)]).normalized()
            t = along / step - n
            way = (way * (1 - min(1, max(0, t))) + after * min(1, max(0, t))).normalized() if along >= 0 else way
            place = line[n] + (line[n + 1] - line[n]) * t + Vector((-way.y, way.x)) * x * sign
            vertex.co = (place.x, place.y, land(place.x, place.y) + vertex.co.z)
        made.normals_split_custom_set([tuple(f.normal) for f in made.polygons for _ in f.vertices])
        bpy.context.scene.collection.objects.link(bpy.data.objects.new("Road", made))

    for n in range(count):
        put(pieces["Far"] if far else pieces[f"Near{(n * 7 // 3) % 3 + 1}"], n * 4 * stretch)
    put(pieces["End"], length)
    put(pieces["End"], 0, sign=-1)
    for o in [o for o in bpy.data.objects if o.name.split(".")[0] in pieces]:
        bpy.data.objects.remove(o)



def material(name, color):
    made = bpy.data.materials.new(name)
    shader = made.node_tree.nodes["Principled BSDF"]
    shader.inputs["Base Color"].default_value = (*(v**2.2 for v in color), 1)
    shader.inputs["Roughness"].default_value = 1.0
    return made


def scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    s = bpy.context.scene
    s.render.engine = "BLENDER_EEVEE"
    s.eevee.taa_render_samples = 48
    s.eevee.use_raytracing = True
    s.eevee.fast_gi_distance = 0
    s.view_settings.view_transform = "Standard"
    s.view_settings.exposure = 0.0
    world = bpy.data.worlds.new("Sky")
    s.world = world
    back = world.node_tree.nodes["Background"]
    back.inputs[0].default_value = (0.66, 0.72, 0.84, 1)
    back.inputs[1].default_value = 0.8
    sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN"))
    sun.data.energy, sun.data.angle, sun.data.color = 3.1, math.radians(3), (1.0, 0.87, 0.70)
    sun.rotation_euler = (math.radians(50), 0, math.radians(-42))
    s.collection.objects.link(sun)
    plane = bpy.data.meshes.new("Ground")
    n = 300
    plane.from_pydata([(-n, -n, 0), (n, -n, 0), (n, n, 0), (-n, n, 0)], [], [(0, 1, 2, 3)])
    plane.materials.append(material("Ground", (0.55, 0.64, 0.32)))
    s.collection.objects.link(bpy.data.objects.new("Ground", plane))
    return s


def load(name, x=0.0, y=0.0, turn=0.0, hide=("Stage",)):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=str(MODELS / f"{name}.glb"))
    new = [o for o in bpy.data.objects if o not in before]
    material = painted_material()
    for o in new:
        if o.type == "MESH":
            o.data.materials[0] = material
    root = bpy.data.objects.new(name, None)
    bpy.context.scene.collection.objects.link(root)
    for o in new:
        if o.parent is None:
            o.parent = root
        if o.name.startswith(tuple(hide)):
            bpy.data.objects.remove(o)
    root.location, root.rotation_euler = (x, y, 0), (0, 0, math.radians(turn))
    bpy.context.view_layer.update()
    return [o for o in new if _alive(o) and o.type == "MESH"]


def _alive(o):
    try:
        return bool(o.name)
    except ReferenceError:
        return False


def person(x, y, z=0.0, tunic=(0.75, 0.25, 0.18)):
    """A figure of 1.7 m for the scale."""
    for shape, size, place, color in (
        ("cone", (0.24, 0.18, 0.95), (0, 0, 0.93), tunic),
        ("ball", (0.115, 0.12, 0.14), (0, 0, 1.56), (0.80, 0.56, 0.40)),
        ("cone", (0.13, 0.1, 0.5), (0, 0, 0.25), (0.78, 0.54, 0.38)),
    ):
        if shape == "cone":
            bpy.ops.mesh.primitive_cone_add(vertices=12, radius1=1, radius2=0.62, depth=1, location=(x, y, z + place[2]))
        else:
            bpy.ops.mesh.primitive_uv_sphere_add(segments=12, ring_count=8, radius=1, location=(x, y, z + place[2]))
        o = bpy.context.object
        o.scale = size
        o.data.materials.append(material("Person", color))


def camera(target, distance, side=-35.0, up=30.0, lens=50.0, shift=0.0):
    s = bpy.context.scene
    eye = bpy.data.objects.new("Camera", bpy.data.cameras.new("Camera"))
    eye.data.lens, eye.data.clip_end = lens, 1000
    a, b = math.radians(side), math.radians(up)
    offset = Vector((math.sin(a) * math.cos(b), -math.cos(a) * math.cos(b), math.sin(b))) * distance
    eye.location = Vector(target) + offset
    eye.rotation_euler = (-offset).to_track_quat("-Z", "Y").to_euler()
    s.collection.objects.link(eye)
    s.camera = eye


def render(file, width=1100, height=825):
    s = bpy.context.scene
    s.render.resolution_x, s.render.resolution_y = width, height
    s.render.filepath = str(ROOT / "captures" / file)
    bpy.ops.render.render(write_still=True)


def bounds(objects):
    points = [o.matrix_world @ Vector(corner) for o in objects for corner in o.bound_box]
    low = Vector(min(p[i] for p in points) for i in range(3))
    high = Vector(max(p[i] for p in points) for i in range(3))
    return low, high


def one(name, view):
    scene()
    hide = {"open": ("Stage", "Roof"), "inside": ("Stage", "Roof"), "stages": ("Body", "Roof", "Interior", "Flame", "Yard")}.get(view, ("Stage",))
    objects = load(name, hide=hide)
    low, high = bounds(objects)
    size = (high - low).length
    if view == "stages":
        for o in objects:
            o.location.x += (int(o.name[5]) - 2) * (high.x - low.x + 2)
        size = (high.x - low.x) * 3 + 6
        middle = (low + high) / 2
        person((high.x + low.x) / 2, low.y - 1.6)
        camera((middle.x, middle.y, 1.0), size * 1.5, -8, 30)
        return render(f"{name}-{view}.png", 1500, 620)
    person(high.x * 0.55, low.y - 0.5)
    middle = (low + high) / 2
    if view == "near":
        camera((middle.x, low.y + 1.5, 1.7), 10.5, 24, 7, lens=32)
        return render(f"{name}-{view}.png", 1400, 900)
    if view == "inside":
        camera((middle.x, middle.y, 0.6), size * 0.95, 22, 58, lens=42)
        return render(f"{name}-{view}.png", 1400, 1000)
    side, up = {"back": (145, 30), "open": (-28, 52)}.get(view, (-35, 27))
    camera((middle.x, middle.y, middle.z * 0.8), size * (1.62 if view != "open" else 1.5), side, up)
    return render(f"{name}-{view}.png")


def street():
    import scenery

    s = scene()
    s.collection.objects["Ground"].location.z = -0.05
    for name, x, y, turn in STREET:
        if (MODELS / f"{name}.glb").exists():
            load(name, x, y, turn)
    scenery.dress(TREES)
    lay("road-paved", ROAD)
    lay("road-paved", SECOND_ROAD)
    lay("road-dirt", WAY, lambda x, y: -0.015)
    for i, (x, y) in enumerate([(-2, 3), (-1, 2.4), (6, 4), (-9, 2), (12, 3), (19, 2.2), (-20, 3), (23, 4), (3.5, -2), (-15, -2.5), (-10, 4.6), (8.5, 1), (-20, 25), (-6, 24), (6, 25.5), (22, 25)]):
        person(x, y, tunic=[(0.75, 0.25, 0.18), (0.9, 0.85, 0.7), (0.25, 0.45, 0.5), (0.85, 0.62, 0.3)][i % 4])
    # A low evening sun gives long shadows.
    sun = s.objects["Sun"]
    sun.rotation_euler = (math.radians(58), 0, math.radians(-58))
    sun.data.color, sun.data.energy = (1.0, 0.80, 0.56), 3.7
    camera((0, 7, 0), 100, side=-12, up=40, lens=42)
    render("street.png", 1600, 1000)


def roads():
    """Both roads on uneven land, near and far."""
    import scenery

    def land(x, y):
        return 1.1 * math.sin(x * 0.16 + 0.5) * math.cos(y * 0.13) + 0.5 * math.sin(y * 0.3)

    s = scene()
    s.collection.objects["Ground"].location.z = -3
    scenery.dress([(-9, 9, "tree", 1.2), (12, 11, "tree", 1.4), (3, 9, "cypress", 1.0), (-2, -11, "bush", 1.0)], land, size=34, step=1.0)
    lay("road-paved", [(-24, -5), (-12, -2), (-3, 2.5), (6, 1), (12, 5), (15, 14), (22, 22)], land)
    lay("road-dirt", [(-3.5, 2.2), (-7, 8), (-4, 14), (-10, 22)], land)
    lay("road-dirt", [(2, 2.1), (4, -4), (10, -6), (20, -5)], land)
    for x, y in ((-6, 1.2), (4, 1.6), (6, -5.4)):
        person(x, y, land(x, y) + 0.1)
    camera((1, 2.5, 0), 34, side=-12, up=30, lens=42)
    render("road.png", 1600, 1000)
    camera((-1, 1.6, 0.6), 11, side=-40, up=24, lens=35)
    render("road-near.png", 1400, 900)


words = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
views = [w for w in words if w in VIEWS] or ["outside", "open"]
for item in [w for w in words if w not in VIEWS]:
    for view in views:
        if view not in ("street", "road"):
            one(item, view)
if "street" in views:
    street()
if "road" in views:
    roads()
