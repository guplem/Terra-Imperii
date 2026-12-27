"""One building: its parts, its markers and its GLB file."""

import math
import random
import zlib

import bpy
from mathutils import Matrix, Vector

from . import bake, lamps, palette
from .mesh import OPEN, PLAIN, Part
from .settle import settle


FOOT = 0.25  # metres: a thing that begins lower stands on the ground
ROOT = 1.6  # metres: so deep go the poles of the builders, because a house stands on land that can fall this much


def _around(points):
    """The convex outline of the points, which turns left."""
    sides = []
    for line in (points, points[::-1]):
        side = []
        for p in line:
            while len(side) > 1 and (side[-1][0] - side[-2][0]) * (p[1] - side[-2][1]) <= (side[-1][1] - side[-2][1]) * (p[0] - side[-2][0]):
                side.pop()
            side.append(p)
        sides += side[:-1]
    return sides


class Model:
    """`body`, `roof` and `interior` are objects that the game shows and hides on their own."""

    def __init__(self, name):
        self.name = name
        self.rng = random.Random(zlib.crc32(name.encode()))
        self.body = Part(self.rng)
        self.roof = Part(self.rng)
        self.interior = Part(self.rng, inside=True)
        self.flame = Part(self.rng, inside=True)  # each flame of a fire, because each fire can go out
        self.body.flame = self.interior.flame = self.flame
        self.porch = Part(self.rng)  # the lamp at the door. `finish` puts it with the small things that nobody sees from far away
        self.stages = [Part(self.rng, site=True) for _ in range(3)]
        self.markers = {}
        self.pieces = {}  # a road has these in place of the parts of a building
        self.loop = 0.0

    def piece(self, name):
        self.pieces[name] = Part(self.rng)
        return self.pieces[name]

    def marker(self, name, x, y, z=0.12, turn=0.0):
        """A place for a person or for goods. With turn 0 the person looks to the front (-y)."""
        self.markers[name] = (x, y, z, turn)

    def work(self, *places):
        for i, place in enumerate(places, 1):
            self.marker(f"Work{i}", *place)

    def beds(self, *places):
        for i, place in enumerate(places, 1):
            self.marker(f"Bed{i}", *place)

    def drawn(self):
        return [self.body, self.interior]

    def lamps(self):
        return [lamp for part in self.drawn() for lamp in part.lamps]

    def lights(self):
        """The names, the places and the directions of the flames that the game lights.

        A `YardFire` burns outside or under the open sky, so it lights the ground around it. A `Fire` lights its room.
        """
        over, up, fires = bake.tree_of([self.body, self.roof]), Vector((0, 0, 1)), []
        for fire, in_room in (fire for part in self.drawn() for fire in part.fires):
            if all((fire - other).length > 0.9 for other, _ in fires):  # two flames of one fire
                fires.append((fire, in_room and over.ray_cast(fire + up * 0.7, up)[0] is not None))
        kinds = {
            "Fire": [(fire, up) for fire, in_room in fires if in_room],
            "YardFire": [(fire, up) for fire, in_room in fires if not in_room],
            "Lamp": self.porch.lamps,
            "RoomLamp": self.lamps(),
        }
        return {f"{name}{i}": light for name, lights in kinds.items() for i, light in enumerate(lights, 1)}

    def mirror(self):
        """Changes left and right of everything that is drawn so far."""
        for part in [self.body, self.roof, self.interior, self.flame, self.porch, *self.stages]:
            for face in part.faces:
                face.points = [Vector((-p.x, p.y, p.z)) for p in reversed(face.points)]
                face.normals = [Vector((-n.x, n.y, n.z)) for n in reversed(face.normals)]
                face.colors = face.colors[::-1]
            part.windows = [(Vector((-p.x, p.y, p.z)), Vector((-n.x, n.y, n.z)), w, h) for p, n, w, h in part.windows]
            part.fires = [(Vector((-p.x, p.y, p.z)), in_room) for p, in_room in part.fires]
            part.yards = [[Vector((-p.x, p.y, p.z)) for p in yard] for yard in part.yards]
            part.lamps = [(Vector((-p.x, p.y, p.z)), Vector((-n.x, n.y, n.z))) for p, n in part.lamps]
        self.markers = {name: (-x, y, z, -turn) for name, (x, y, z, turn) in self.markers.items()}

    def finish(self):
        for name, piece in self.pieces.items():
            loop = 0.0 if name == "End" else self.loop
            settle(piece)
            tree = bake.tree_of([piece], loop)
            bake.paint(piece, tree, tree, ground=-0.4, loop=loop)
        if not self.pieces:
            lamps.at_door(self)
            lamps.in_room(self)
            self.interior.faces += self.porch.faces
        settle(self.body, self.roof, self.interior, self.flame)
        everything = bake.tree_of([self.body, self.roof, self.interior])
        open_top = bake.tree_of([self.body, self.interior])
        bake.paint(self.body, everything, open_top, dusty=True)
        bake.paint(self.roof, everything, everything)
        bake.paint(self.interior, open_top, open_top)
        bake.paint(self.flame, open_top, open_top)
        if not self.pieces:
            self._plant()
        for stage in self.stages:
            settle(stage)
            alone = bake.tree_of([stage])
            bake.paint(stage, alone, alone)

    def _plant(self):
        """The poles of the builders stand beside the floor of the site, where the land can be lower. So their feet go deep."""
        line = [face.points for face in self.yard().faces][0]
        sides = list(zip(line, line[1:] + line[:1]))

        def out(p):
            return max(((p.x - a.x) * (b.y - a.y) - (p.y - a.y) * (b.x - a.x)) / math.dist((a.x, a.y), (b.x, b.y)) for a, b in sides)

        for stage in self.stages:
            solids = {}
            for face in stage.faces:
                solids.setdefault(face.solid, []).append(face)
            for faces in list(solids.values()):
                points = [p for face in faces for p in face.points]
                low, high = [p for p in points if p.z < 0.08], [p for p in points if p.z >= 0.08]
                if not low or max(out(p) for p in low) <= 0.04:
                    continue
                if max(p.z for p in points) < 0.2 and max((p - points[0]).length for p in points) < 0.5:
                    stage.faces = [face for face in stage.faces if face.solid != faces[0].solid]  # a small stone
                    continue
                # A pole goes on in its own line, also when it leans. A wide thing goes straight down.
                way = sum(high, Vector()) / len(high) - sum(low, Vector()) / len(low) if high else Vector((0, 0, 1))
                is_pole = way.z > max(0.3, way.length * 0.6) and max((p - low[0]).length for p in low) < 0.4
                down = way * (ROOT / way.z) if is_pole else Vector((0, 0, ROOT))
                for face in faces:
                    face.points = [p - down if p.z < 0.08 and (is_pole or out(p) > 0.04) else p for p in face.points]

    def yard(self):
        """The outline of the ground that belongs to the building: its yards, and each thing that stands on the ground."""
        feet = [p for part in (self.body, self.interior) for face in part.faces for p in face.points if p.z < FOOT]
        points = sorted({(round(p.x, 3), round(p.y, 3)) for p in feet + [p for yard in self.body.yards for p in yard]})
        outline, tone = Part(self.rng), self.body.tone
        with outline.floor_of(OPEN if tone else PLAIN):
            outline.face([(x, y, 0) for x, y in _around(points)], tone or palette.EARTH[1])
        return outline

    def parts(self):
        named = {"Body": self.body, "Roof": self.roof, "Interior": self.interior, "Flame": self.flame}
        named |= {f"Stage{i}": stage for i, stage in enumerate(self.stages, 1)}
        return self.pieces or {name: part for name, part in named.items() if part.faces}


def painted_material():
    material = bpy.data.materials.new("Painted")
    material.use_backface_culling = True
    nodes = material.node_tree.nodes
    shader = nodes["Principled BSDF"]
    shader.inputs["Roughness"].default_value = 0.9
    shader.inputs["Specular IOR Level"].default_value = 0.25
    color = nodes.new("ShaderNodeVertexColor")
    color.layer_name = "Color"
    # The file holds the painted sRGB numbers, because all materials of the game read them that way
    # (VertexColorIsSrgb). Blender expects linear light, so it needs this step.
    linear = nodes.new("ShaderNodeGamma")
    linear.inputs["Gamma"].default_value = 2.2
    material.node_tree.links.new(color.outputs["Color"], linear.inputs["Color"])
    material.node_tree.links.new(linear.outputs["Color"], shader.inputs["Base Color"])
    return material


def add_object(name, part, material):
    points, index, faces, normals, colors = [], {}, [], [], []
    for face in part.faces:
        corners = []
        for point, normal, color in zip(face.points, face.normals, face.colors):
            key = (*(round(v, 4) for v in point), *(round(v, 2) for v in normal))
            if key not in index:
                index[key] = len(points)
                points.append(point)
            corners.append(index[key])
        if len(set(corners)) != len(corners):
            corners = [len(points) + i for i in range(len(face.points))]
            points += face.points
        faces.append(corners)
        normals += face.normals
        colors += [(*color, face.made) for color in face.colors]
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(points, [], faces)
    layer = mesh.color_attributes.new("Color", "FLOAT_COLOR", "CORNER")
    for slot, color in zip(layer.data, colors):
        slot.color = color
    mesh.normals_split_custom_set([tuple(n) for n in normals])
    mesh.materials.append(material)
    thing = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(thing)


def export(model, file, sources=""):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene["sources"] = sources
    material = painted_material()
    for name, part in model.parts().items():
        add_object(name, part, material)
    if not model.pieces:
        add_object("Yard", model.yard(), material)
    for i, (place, out, wide, high) in enumerate(model.body.windows, 1):
        # The game puts light into a window at night. The scale of the marker is the size of the hole.
        empty = bpy.data.objects.new(f"Window{i}", None)
        turn = Matrix.Rotation(math.atan2(out.x, -out.y), 4, "Z")
        empty.matrix_world = Matrix.Translation(place) @ turn @ Matrix.Diagonal((wide, 1, high, 1))
        bpy.context.scene.collection.objects.link(empty)
    for name, (place, way) in model.lights().items():
        empty = bpy.data.objects.new(name, None)
        # The front of a marker (-y, and +Z in Godot) looks away from the wall.
        empty.matrix_world = Matrix.Translation(place) @ Vector((0, -1, 0)).rotation_difference(way).to_matrix().to_4x4()
        bpy.context.scene.collection.objects.link(empty)
    for name, (x, y, z, turn) in model.markers.items():
        empty = bpy.data.objects.new(name, None)
        empty.matrix_world = Matrix.Translation(Vector((x, y, z))) @ Matrix.Rotation(turn * 3.14159265 / 180, 4, "Z")
        bpy.context.scene.collection.objects.link(empty)
    bpy.ops.export_scene.gltf(
        filepath=str(file),
        export_format="GLB",
        export_yup=True,
        export_vertex_color="ACTIVE",
        export_all_vertex_colors=False,
        export_texcoords=False,
        export_extras=True,
        export_animations=False,
    )
