"""Writes meshes, a skeleton and its animations into a model file for the game. The people and the animals use it."""

import bpy
import numpy as np


def material():
    made = bpy.data.materials.get("Painted") or bpy.data.materials.new("Painted")
    if not any(node.type == "VERTEX_COLOR" for node in made.node_tree.nodes):
        color = made.node_tree.nodes.new("ShaderNodeVertexColor")
        color.layer_name = "Color"
        made.node_tree.links.new(color.outputs["Color"], made.node_tree.nodes["Principled BSDF"].inputs["Base Color"])
    return made


def mesh_of(name, skin):
    """The color holds the paint and the baked shade. The first UV holds the slot of the color and the option.
    An animal has no options, and there `skin.thick` gives the metres of wool that a point can lose."""
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata([tuple(p) for p in skin.points], [], [face[0] for face in skin.faces])
    colors = mesh.color_attributes.new("Color", "FLOAT_COLOR", "CORNER")
    marks = mesh.uv_layers.new(name="Marks")
    at, normals = 0, []
    thick = getattr(skin, "thick", {})
    for corners, slot, color, option in skin.faces:
        for i in corners:
            colors.data[at].color = (*(min(1.0, a * b) for a, b in zip(color, skin.light[i])), 1.0)
            # Blender and glTF turn the second number around, so this gives the number of the option in the file.
            marks.data[at].uv = (slot, 1 - option - thick.get(i, 0))
            normals.append(tuple(skin.normals[i]))
            at += 1
    mesh.normals_split_custom_set(normals)
    mesh.materials.append(material())
    thing = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(thing)
    return thing


def armature(names, parents, rest):
    rig = bpy.data.objects.new("Skeleton", bpy.data.armatures.new("Skeleton"))
    bpy.context.scene.collection.objects.link(rig)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode="EDIT")
    for i, name in enumerate(names):
        bone = rig.data.edit_bones.new(name)
        # All the bones point to the back, so each one has the turn of the world in the rest pose.
        bone.head, bone.tail = tuple(rest[i]), tuple(rest[i] + (0, 0.05, 0))
        if parents[i] >= 0:
            bone.parent = rig.data.edit_bones[names[parents[i]]]
    bpy.ops.object.mode_set(mode="OBJECT")
    for bone in rig.pose.bones:
        bone.rotation_mode = "QUATERNION"
    return rig


def add_skin(rig, name, skin):
    thing = mesh_of(name, skin)
    groups = {bone: thing.vertex_groups.new(name=bone) for bone in rig.data.bones.keys()}
    for i, weights in enumerate(skin.weights):
        for bone, weight in weights.items():
            groups[bone].add([i], weight, "REPLACE")
    thing.parent = rig
    thing.modifiers.new("Skeleton", "ARMATURE").object = rig
    print(f"SKIN {name}: {skin.triangles} triangles")


def write_curves(action, rig, bone, what, values):
    """One key for each frame. All keys of a curve go in together, because one call for each key takes minutes."""
    for part in range(values.shape[1]):
        curve = action.fcurve_ensure_for_datablock(rig, bone.path_from_id(what), index=part)
        curve.keyframe_points.add(len(values))
        curve.keyframe_points.foreach_set("co", np.column_stack((np.arange(len(values)), values[:, part])).ravel())
        curve.update()


def add_clip(rig, names, name, frames, seconds, moves):
    """`names` has the bones in the order of the frames, because Blender lists them in its own order. `frames` holds the
    turns of all bones from their parents, and the places of all bones from their parents, for each frame. Only the
    bones of `moves` get a place.
    """
    action = bpy.data.actions.new(name)
    rig.animation_data_create()
    rig.animation_data.action = action
    turns, places = (np.array(part) for part in zip(*frames))
    for i, bone_name in enumerate(names):
        for f in range(1, len(turns)):
            if np.dot(turns[f, i], turns[f - 1, i]) < 0:
                turns[f, i] *= -1
        bone = rig.pose.bones[bone_name]
        own = rig.data.bones[bone_name]
        rest = own.head_local - own.parent.head_local if own.parent else own.head_local
        write_curves(action, rig, bone, "rotation_quaternion", turns[:, i])
        if bone_name in moves:
            write_curves(action, rig, bone, "location", places[:, i] - np.array(rest))
    track = rig.animation_data.nla_tracks.new()
    track.name = name
    track.strips.new(name, 0, action)
    rig.animation_data.action = None
    print(f"CLIP {name}: {seconds:.2f} s")


def export(file, animations):
    file.parent.mkdir(parents=True, exist_ok=True)
    bpy.ops.export_scene.gltf(
        filepath=str(file),
        export_format="GLB",
        export_yup=True,
        export_vertex_color="ACTIVE",
        export_all_vertex_colors=False,
        export_materials="EXPORT",
        export_extras=True,
        export_animations=animations,
        export_animation_mode="NLA_TRACKS",
        export_force_sampling=True,
        export_optimize_animation_size=False,
        export_def_bones=False,
    )
