"""Paints the backgrounds of the loading screen, with the characters of the game.

Run from the project folder, after build_characters.py:
    blender --background --factory-startup --python ArtSource/build_loading_art.py -- [names of scenes] [--preview]

Without a name it makes all of them, in Sprites/UI/Loading. A preview is small and goes to the folder in PREVIEW_DIR.
Each painting also gets a picture of its depth, which the game uses to put stars in the sky and mist between things;
with --depth it only makes that one. "clouds" makes the tile of that mist.
Each scene is lit and rendered in 3D, and then a filter turns it into brush strokes. The middle has the subject,
because narrow screens cut off the sides, and the bottom has the bar.
"""
import math
import os
import random
import sys

import bpy
import numpy as np
from mathutils import Euler, Matrix, Vector, noise

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(HERE)
OUT = os.path.join(ROOT, "Sprites", "UI", "Loading")
ARGS = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
PREVIEW, ONLY_DEPTH = "--preview" in ARGS, "--depth" in ARGS

BLUE, RED, CREAM, GREEN, PURPLE = (0.16, 0.27, 0.55), (0.55, 0.07, 0.06), (0.62, 0.52, 0.36), (0.12, 0.30, 0.14), (0.26, 0.12, 0.42)
SKINS = [(0.93, 0.70, 0.55), (0.80, 0.56, 0.41), (0.60, 0.40, 0.28), (0.42, 0.27, 0.19)]
HAIRS = [(0.12, 0.08, 0.06), (0.30, 0.17, 0.09), (0.48, 0.30, 0.13), (0.50, 0.20, 0.08), (0.45, 0.43, 0.40)]
# The colours of metal in build_characters.py.
METALS = [(0.44, 0.47, 0.53), (0.29, 0.32, 0.38), (0.60, 0.65, 0.72), (0.78, 0.82, 0.87), (0.36, 0.40, 0.48), (0.42, 0.43, 0.46), (0.88, 0.62, 0.20)]
FIRES = [(1.0, 0.52, 0.14), (1.0, 0.84, 0.36)]


def srgb(color):
    return tuple(c ** 2.2 for c in color[:3])


# --- Materials ------------------------------------------------------------------------------------------------

def material(name, color=(1, 1, 1), rough=0.8, metal=0.0, glow=None, strength=0.0, bump=0.0, scale=4.0, vary=0.0, second=None, two_sided_light=0.0):
    """A colour with stains of a second one, and bumps."""
    made = bpy.data.materials.new(name)
    made.use_nodes = True
    nodes, link = made.node_tree.nodes, made.node_tree.links.new
    shader = nodes["Principled BSDF"]
    shader.inputs["Base Color"].default_value = (*color, 1)
    shader.inputs["Roughness"].default_value = rough
    shader.inputs["Metallic"].default_value = metal
    if two_sided_light:
        shader.inputs["Subsurface Weight"].default_value = two_sided_light
        shader.inputs["Subsurface Radius"].default_value = (0.3, 0.3, 0.1)
    if glow:
        shader.inputs["Emission Color"].default_value = (*glow, 1)
        shader.inputs["Emission Strength"].default_value = strength * 0.28
    if bump or vary:
        place = nodes.new("ShaderNodeNewGeometry")
        texture = nodes.new("ShaderNodeTexNoise")
        texture.inputs["Scale"].default_value = scale
        texture.inputs["Detail"].default_value = 8
        link(place.outputs["Position"], texture.inputs["Vector"])
        if vary:
            mix = nodes.new("ShaderNodeMix")
            mix.data_type = "RGBA"
            mix.inputs["A"].default_value = (*color, 1)
            mix.inputs["B"].default_value = (*(second or tuple(c * 0.35 for c in color)), 1)
            ramp = nodes.new("ShaderNodeMapRange")
            ramp.inputs["From Min"].default_value, ramp.inputs["From Max"].default_value = 0.38, 0.66
            ramp.inputs["To Max"].default_value = vary
            link(texture.outputs[0], ramp.inputs["Value"])
            link(ramp.outputs[0], mix.inputs["Factor"])
            link(mix.outputs["Result"], shader.inputs["Base Color"])
        if bump:
            bumps = nodes.new("ShaderNodeBump")
            bumps.inputs["Strength"].default_value = bump
            bumps.inputs["Distance"].default_value = 0.1
            link(texture.outputs[0], bumps.inputs["Height"])
            link(bumps.outputs[0], shader.inputs["Normal"])
    return made


def picture_material(name, image, glow=0.0, tint=(1, 1, 1)):
    made = bpy.data.materials.new(name)
    made.use_nodes = True
    nodes, link = made.node_tree.nodes, made.node_tree.links.new
    texture = nodes.new("ShaderNodeTexImage")
    texture.image = image
    shader = nodes["Principled BSDF"]
    shader.inputs["Roughness"].default_value = 0.9
    if glow:
        shader.inputs["Base Color"].default_value = (0, 0, 0, 1)
        color = nodes.new("ShaderNodeMix")
        color.data_type, color.blend_type = "RGBA", "MULTIPLY"
        color.inputs["Factor"].default_value = 1
        color.inputs["B"].default_value = (*tint, 1)
        link(texture.outputs["Color"], color.inputs["A"])
        link(color.outputs["Result"], shader.inputs["Emission Color"])
        shader.inputs["Emission Strength"].default_value = glow
        link(texture.outputs["Alpha"], shader.inputs["Alpha"])
    else:
        link(texture.outputs["Color"], shader.inputs["Base Color"])
    return made


def character_material():
    made = bpy.data.materials.new("Character")
    made.use_nodes = True
    nodes, link = made.node_tree.nodes, made.node_tree.links.new
    shader = nodes["Principled BSDF"]
    paint, kind, thing = nodes.new("ShaderNodeVertexColor"), nodes.new("ShaderNodeVertexColor"), nodes.new("ShaderNodeObjectInfo")
    paint.layer_name, kind.layer_name = "Paint", "Kind"
    parts = nodes.new("ShaderNodeSeparateColor")
    link(kind.outputs["Color"], parts.inputs[0])
    tinted = nodes.new("ShaderNodeMix")
    tinted.data_type, tinted.blend_type = "RGBA", "MULTIPLY"
    link(parts.outputs[0], tinted.inputs["Factor"])  # red: cloth
    link(paint.outputs["Color"], tinted.inputs["A"])
    link(thing.outputs["Color"], tinted.inputs["B"])
    link(tinted.outputs["Result"], shader.inputs["Base Color"])
    link(parts.outputs[1], shader.inputs["Metallic"])  # green: metal
    rough = nodes.new("ShaderNodeMapRange")
    rough.inputs["To Min"].default_value, rough.inputs["To Max"].default_value = 0.85, 0.36
    link(parts.outputs[1], rough.inputs["Value"])
    link(rough.outputs[0], shader.inputs["Roughness"])
    link(paint.outputs["Color"], shader.inputs["Emission Color"])
    fire = nodes.new("ShaderNodeMath")
    fire.operation = "MULTIPLY"
    fire.inputs[1].default_value = 5
    link(parts.outputs[2], fire.inputs[0])  # blue: glows
    link(fire.outputs[0], shader.inputs["Emission Strength"])
    return made


# --- Meshes ---------------------------------------------------------------------------------------------------

def add(obj):
    bpy.context.scene.collection.objects.link(obj)
    return obj


def mesh_object(name, verts, faces, mat, smooth=True, uvs=None):
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata([tuple(v) for v in verts], [], faces)
    if smooth:
        mesh.shade_smooth()
    if uvs is not None:
        layer = mesh.uv_layers.new()
        for loop in mesh.loops:
            layer.data[loop.index].uv = uvs[loop.vertex_index]
    mesh.materials.append(mat)
    return add(bpy.data.objects.new(name, mesh))


def copy(obj, location, turn=0.0, scale=1.0, color=None):
    other = bpy.data.objects.new(obj.name, obj.data)
    other.location, other.rotation_euler = location, (0, 0, math.radians(turn))
    other.scale = (scale,) * 3 if isinstance(scale, (int, float)) else scale
    if color:
        other.color = (*color, 1)
    return add(other)


def tube(points, radii, sides=8):
    """A bent tube, as vertices and faces."""
    verts, faces = [], []
    points = [Vector(p) for p in points]
    side = Vector((0.31, 0.87, 0.38)).normalized()
    for i, point in enumerate(points):
        way = (points[min(i + 1, len(points) - 1)] - points[max(i - 1, 0)]).normalized()
        side = (side - way * side.dot(way)).normalized()
        other = way.cross(side)
        for s in range(sides):
            a = math.tau * s / sides
            verts.append(point + (side * math.cos(a) + other * math.sin(a)) * radii[i])
    for i in range(len(points) - 1):
        for s in range(sides):
            t = (s + 1) % sides
            faces.append((i * sides + s, i * sides + t, (i + 1) * sides + t, (i + 1) * sides + s))
    faces.append(tuple(range(sides))[::-1])
    faces.append(tuple(range(len(verts) - sides, len(verts))))
    return verts, faces


def joined(parts):
    verts, faces = [], []
    for v, f in parts:
        first = len(verts)
        verts += v
        faces += [tuple(i + first for i in face) for face in f]
    return verts, faces


# --- Characters -----------------------------------------------------------------------------------------------

ARMOUR = {
    "plate": ["PlateHead", "PlateShoulders", "PlateChest", "PlateGloves", "PlateLegs", "PlateBoots"],
    "knight": ["HairShort", "BeardShort", "PlateShoulders", "PlateChest", "PlateGloves", "PlateLegs", "PlateBoots"],
    "mail": ["MailHead", "MailShoulders", "MailChest", "MailGloves", "MailLegs", "MailBoots"],
    "leather": ["LeatherHead", "LeatherShoulders", "LeatherChest", "LeatherGloves", "LeatherLegs", "LeatherBoots"],
    "scout": ["HairLong", "LeatherShoulders", "LeatherChest", "LeatherGloves", "LeatherLegs", "LeatherBoots"],
    "plain": ["HairCropped", "BeardFull", "PlainChest", "PlainGloves", "PlainLegs", "PlainBoots"],
    "mage": ["RobeHead", "RobeChest", "PlainGloves", "PlainBoots"],
}


class Cast:
    """Dresses, poses and copies the characters."""

    def __init__(self):
        with bpy.data.libraries.load(os.path.join(HERE, "Characters.blend")) as (source, wanted):
            wanted.objects, wanted.actions = source.objects, source.actions
        self.parts = {o.name: o for o in wanted.objects if o}
        self.rig = self.parts["Human"]
        add(self.rig)
        self.rig.hide_render = True
        for track in self.rig.animation_data.nla_tracks:
            track.mute = True
        self.material, self.made = character_material(), {}

    def figure(self, armour, action, frame, right=None, left=None, look=0):
        key = (armour, action, frame, right, left, look)
        if key not in self.made:
            self.made[key] = self.build(*key)
        return self.made[key]

    def build(self, armour, action, frame, right, left, look):
        verts, faces, colors, groups = [], [], [], []
        grip_turn = Matrix(((1, 0, 0, 0), (0, 0, 1, 0), (0, -1, 0, 0), (0, 0, 0, 1)))
        for name, grip in [("Face", None), *((p, None) for p in ARMOUR[armour]), (right, "Grip.R"), (left, "Grip.L")]:
            if not name:
                continue
            obj, first = self.parts[name], len(verts)
            mesh = obj.data
            place = self.rig.data.bones[grip].matrix_local @ grip_turn if grip else Matrix.Identity(4)
            string, layer = set(), mesh.color_attributes[0].data
            for polygon in mesh.polygons:
                faces.append(tuple(first + v for v in polygon.vertices))
                for loop in polygon.loop_indices:
                    color = tuple(layer[loop].color)
                    colors.append(color)
                    if abs(color[3] - 0.75) < 0.05:
                        string.add(mesh.loops[loop].vertex_index)
            for vertex in mesh.vertices:
                verts.append(place @ vertex.co)
                if grip:
                    groups.append({"String" if vertex.index in string else grip: 1.0})
                else:
                    groups.append({obj.vertex_groups[g.group].name: g.weight for g in vertex.groups})
        mesh = bpy.data.meshes.new("Worn")
        mesh.from_pydata(verts, [], faces)
        paint = mesh.color_attributes.new("Paint", "FLOAT_COLOR", "CORNER")
        kind = mesh.color_attributes.new("Kind", "FLOAT_COLOR", "CORNER")
        rng = random.Random(hash((armour, look)) if not isinstance(look, int) else look)
        skin, hair = rng.choice(SKINS), rng.choice(HAIRS)
        for i, color in enumerate(colors):
            rgb, alpha = color[:3], color[3]
            if abs(alpha - 0.25) < 0.05:
                rgb = tuple(a * b for a, b in zip(rgb, skin))
            elif abs(alpha - 0.5) < 0.05:
                rgb = tuple(a * b for a, b in zip(rgb, hair))
            same = lambda group: any(max(abs(a - b) for a, b in zip(color, other)) < 0.02 for other in group)
            cloth = 1.0 if alpha < 0.05 else 0.0
            rgb = tuple(min(c * 1.35, 1) for c in rgb) if cloth else rgb
            paint.data[i].color = (*srgb(rgb), 1)
            kind.data[i].color = (cloth, 1.0 if same(METALS) else 0.0, 1.0 if same(FIRES) else 0.0, 1)
        mesh.materials.append(self.material)
        obj = add(bpy.data.objects.new("Worn", mesh))
        for index, weights in enumerate(groups):
            for bone, weight in weights.items():
                (obj.vertex_groups.get(bone) or obj.vertex_groups.new(name=bone)).add([index], weight, "REPLACE")
        obj.modifiers.new("Armature", "ARMATURE").object = self.rig
        bevel = obj.modifiers.new("Bevel", "BEVEL")
        bevel.width, bevel.segments, bevel.limit_method, bevel.angle_limit = 0.012, 2, "ANGLE", math.radians(35)
        self.rig.animation_data.action = bpy.data.actions[action]
        if bpy.data.actions[action].slots:
            self.rig.animation_data.action_slot = bpy.data.actions[action].slots[0]
        bpy.context.scene.frame_set(frame)
        view = bpy.context.evaluated_depsgraph_get()
        posed = bpy.data.meshes.new_from_object(obj.evaluated_get(view), preserve_all_data_layers=True, depsgraph=view)
        bpy.data.objects.remove(obj)
        posed.shade_smooth()
        posed.set_sharp_from_angle(angle=math.radians(42))
        return bpy.data.objects.new("Figure", posed)

    def put(self, x, y, turn, color, armour, action, frame, right=None, left=None, look=0, scale=1.0, z=None):
        """turn: 0 looks at the camera (-Y), 180 away from it, 90 to the right of the picture."""
        return copy(self.figure(armour, action, frame, right, left, look), (x, y, ground(x, y) if z is None else z), turn, scale, srgb(color))


# --- The land -------------------------------------------------------------------------------------------------

LAND = [lambda x, y: 0.0]


def ground(x, y):
    return LAND[0](x, y)


def bumps(x, y, size, height, seed=0.0):
    return noise.fractal(Vector((x / size, y / size, seed)), 1.0, 2.0, 5) * height


def terrain(height, mat, near=(-40, 40, -14, 60), far=420):
    LAND[0] = height
    for (x0, x1, y0, y1), steps, low in (((*near,), 240, 0), ((-far, far, near[2], far * 1.6), 260, -0.25)):
        xs, ys = np.linspace(x0, x1, steps), np.linspace(y0, y1, steps)
        verts = []
        for y in ys:
            for x in xs:
                inside = low and near[0] + 4 < x < near[1] - 4 and y < near[3] - 4
                verts.append((x, y, height(x, y) + (low * 6 if inside else 0)))
        faces = [(j * steps + i, j * steps + i + 1, (j + 1) * steps + i + 1, (j + 1) * steps + i) for j in range(steps - 1) for i in range(steps - 1)]
        mesh_object("Land", verts, faces, mat)


def grass(count, area, mats, height=0.30, seed=1, keep=lambda x, y: True):
    rng = random.Random(seed)
    for index, mat in enumerate(mats):
        verts, faces = [], []
        while len(faces) < count // len(mats):
            # Denser near the camera.
            x, y = rng.uniform(area[0], area[1]), area[2] + (area[3] - area[2]) * rng.random() ** 2.0
            if noise.noise(Vector((x * 0.5, y * 0.5, 3))) < -0.25 or not keep(x, y):
                continue
            z = ground(x, y) - 0.02
            for _ in range(5):
                a, tall, wide = rng.uniform(0, math.tau), height * rng.uniform(0.4, 1.2), rng.uniform(0.008, 0.02)
                bx, by = x + rng.uniform(-0.12, 0.12), y + rng.uniform(-0.12, 0.12)
                dx, dy, lean = math.cos(a) * wide, math.sin(a) * wide, rng.uniform(-0.4, 0.6) * tall
                first = len(verts)
                verts += [(bx - dx, by - dy, z), (bx + dx, by + dy, z), (bx + dx * 0.6 + lean * 0.4, by + dy * 0.6, z + tall * 0.6),
                          (bx - dx * 0.6 + lean * 0.4, by - dy * 0.6, z + tall * 0.6), (bx + lean, by, z + tall)]
                faces += [(first, first + 1, first + 2, first + 3), (first + 3, first + 2, first + 4)]
        mesh_object("Grass", verts, faces, mat, smooth=False)


def flowers(count, area, mat, stem, seed=4, size=0.05):
    rng, heads, stems = random.Random(seed), [], []
    for _ in range(count):
        x, y = rng.uniform(area[0], area[1]), rng.uniform(area[2], area[3])
        z, tall = ground(x, y), rng.uniform(0.22, 0.42)
        for i in range(5):
            a = math.tau * i / 5
            c = Vector((x + math.cos(a) * size, y + math.sin(a) * size, z + tall + 0.02))
            heads.append(([Vector((x, y, z + tall)), c + Vector((-math.sin(a), math.cos(a), 0)) * size * 0.8, c + Vector((math.cos(a), math.sin(a), 0.6)) * size * 0.7,
                           c - Vector((-math.sin(a), math.cos(a), 0)) * size * 0.8], [(0, 1, 2, 3)]))
        stems.append(tube([(x, y, z), (x, y, z + tall)], [0.007, 0.005], 4))
    mesh_object("Flowers", *joined(heads), mat)
    mesh_object("Stems", *joined(stems), stem)


def rocks(mat, spots, seed=2):
    rng = random.Random(seed)
    for x, y, size in spots:
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=4, radius=size)
        rock, start = bpy.context.object, rng.uniform(0, 50)
        for vertex in rock.data.vertices:
            v = vertex.co
            v *= 1 + 0.45 * noise.fractal(v / size * 0.9 + Vector((start, 0, 0)), 1, 2, 5) + 0.10 * noise.cell(v / size * 2.2 + Vector((start, 0, 0)))
            v.z *= 0.7
        rock.data.materials.append(mat)
        rock.location = (x, y, ground(x, y) + size * 0.1)
        rock.rotation_euler[2] = rng.uniform(0, 6)


# --- Trees ----------------------------------------------------------------------------------------------------

def leafy_tree(seed, bark, leaf, height=9.0, leaves=26000, crown=1.0):
    rng, limbs, tips = random.Random(seed), [], []

    def grow(start, way, length, radius, depth):
        points, radii = [start], [radius]
        for i in range(5):
            way = (way + Vector((rng.uniform(-1, 1), rng.uniform(-1, 1), rng.uniform(-0.2, 0.5))) * 0.22).normalized()
            points.append(points[-1] + way * length / 5)
            radii.append(radius * (1 - 0.11 * (i + 1)))
            if depth <= 1:
                tips.append(points[-1])
        limbs.append(tube(points, radii, 8 if depth > 2 else 5))
        if depth > 0:
            for _ in range(rng.choice((2, 3, 3))):
                a, out = rng.uniform(0, math.tau), rng.uniform(0.5, 1.0)
                grow(points[-1 - rng.choice((0, 0, 1))], (way + Vector((math.cos(a), math.sin(a), 0.1)) * out).normalized(), length * rng.uniform(0.62, 0.8), radii[-1] * 0.8, depth - 1)

    grow(Vector((0, 0, -0.3)), Vector((0, 0, 1)), height * 0.36, height * 0.034, 4)
    trunk = mesh_object("Tree", *joined(limbs), bark)
    verts, faces = [], []
    for _ in range(leaves):
        centre = rng.choice(tips) + Vector([rng.gauss(0, height * 0.045 * crown) for _ in range(3)])
        turn = Euler([rng.uniform(0, 6) for _ in range(3)]).to_matrix()
        s, first = height * rng.uniform(0.008, 0.017), len(verts)
        verts += [centre + turn @ Vector(v) * s for v in ((-1, 0, 0), (0, -0.55, 0), (1, 0, 0.2), (0, 0.55, 0))]
        faces.append((first, first + 1, first + 2, first + 3))
    crown_mesh = mesh_object("Leaves", verts, faces, leaf, smooth=False)
    return park(trunk, crown_mesh)


def pine_tree(seed, bark, leaf, height=11.0):
    rng, verts, faces = random.Random(seed), [], []
    y = 0.14
    while y < 0.99:
        reach = height * 0.21 * (1 - y) ** 0.8 + 0.1
        for _ in range(max(5, int(16 * (1 - y)) + 4)):
            a, long = rng.uniform(0, math.tau), reach * rng.uniform(0.7, 1.1)
            way, side = Vector((math.cos(a), math.sin(a), 0)), Vector((-math.sin(a), math.cos(a), 0))
            for i in range(9):
                t = (i + 1) / 9
                middle = Vector((0, 0, y * height)) + way * long * t + Vector((0, 0, -0.34 * long * t ** 1.4 + 0.1 * long))
                for s in (-1, 1):
                    n, first = long * 0.20 * (1.15 - t), len(verts)
                    end = middle + side * s * n + way * n * 0.8 - Vector((0, 0, n * 0.5))
                    verts += [middle - way * long * 0.07, middle + way * long * 0.07, end]
                    faces.append((first, first + 1, first + 2))
        y += 0.030
    trunk = mesh_object("Pine", *tube([(0, 0, -0.3), (0.05, 0, height * 0.5), (0, 0, height)], [height * 0.018, height * 0.011, 0.02]), bark)
    return park(trunk, mesh_object("Needles", verts, faces, leaf, smooth=False))


def park(*objects):
    """Takes the first ones out of the picture, to copy them later."""
    for obj in objects:
        bpy.context.scene.collection.objects.unlink(obj)
    return objects


def plant(tree, x, y, scale=1.0, turn=0.0, z=None):
    for part in tree:
        copy(part, (x, y, (ground(x, y) if z is None else z)), turn, scale)


# --- Buildings ------------------------------------------------------------------------------------------------

def stone_material(name="Stone", color=(0.30, 0.27, 0.25), size=1.0):
    made = material(name, color, 0.9)
    nodes, link = made.node_tree.nodes, made.node_tree.links.new
    shader = nodes["Principled BSDF"]
    place, turned = nodes.new("ShaderNodeTexCoord"), nodes.new("ShaderNodeVectorMath")
    split, join = nodes.new("ShaderNodeSeparateXYZ"), nodes.new("ShaderNodeCombineXYZ")
    link(place.outputs["Object"], split.inputs[0])
    add_node = nodes.new("ShaderNodeMath")
    link(split.outputs[0], add_node.inputs[0])
    link(split.outputs[1], add_node.inputs[1])
    link(add_node.outputs[0], join.inputs[0])
    link(split.outputs[2], join.inputs[1])
    nodes.remove(turned)
    bricks = nodes.new("ShaderNodeTexBrick")
    bricks.inputs["Color1"].default_value = (*color, 1)
    bricks.inputs["Color2"].default_value = (*tuple(c * 0.62 for c in color), 1)
    bricks.inputs["Mortar"].default_value = (*tuple(c * 0.3 for c in color), 1)
    bricks.inputs["Scale"].default_value = 0.8 / size
    link(join.outputs[0], bricks.inputs["Vector"])
    stains = nodes.new("ShaderNodeTexNoise")
    stains.inputs["Scale"].default_value, stains.inputs["Detail"].default_value = 0.35 / size, 9
    link(place.outputs["Object"], stains.inputs["Vector"])
    mix = nodes.new("ShaderNodeMix")
    mix.data_type, mix.blend_type = "RGBA", "OVERLAY"
    mix.inputs["Factor"].default_value = 0.85
    link(bricks.outputs["Color"], mix.inputs["A"])
    link(stains.outputs[0], mix.inputs["B"])
    link(mix.outputs["Result"], shader.inputs["Base Color"])
    return made


def tower(x, y, z, radius, height, stone, roof=None, window=None, sides=16, look_at=-90):
    parts = [tube([(0, 0, -6), (0, 0, height * 0.12), (0, 0, height * 0.94), (0, 0, height), (0, 0, height + radius * 0.35)],
                  [radius * 1.18, radius, radius * 0.96, radius * 1.18, radius * 1.18], sides)]
    count = max(8, int(radius * 6))
    for i in range(count):
        a = math.tau * i / count
        box = [Vector((sx * radius * 0.17, sy * radius * 0.24, sz)) for sz in (0, radius * 0.38) for sy in (-1, 1) for sx in (-1, 1)]
        turn = Matrix.Rotation(a - math.pi / 2, 3, "Z")
        middle = Vector((math.cos(a) * radius * 1.06, math.sin(a) * radius * 1.06, height + radius * 0.33))
        parts.append(([turn @ v + middle for v in box], [(0, 2, 3, 1), (4, 5, 7, 6), (0, 1, 5, 4), (2, 6, 7, 3), (0, 4, 6, 2), (1, 3, 7, 5)]))
    made = mesh_object("Tower", *joined(parts), stone, smooth=False)
    made.location = (x, y, z)
    if roof:
        top = mesh_object("Roof", *tube([(0, 0, height + radius * 0.4), (0, 0, height + radius * 1.6), (0, 0, height + radius * 3.3)], [radius * 1.25, radius * 0.62, 0.03], sides), roof, smooth=False)
        top.location = (x, y, z)
    if window:
        for share, side in ((0.78, 0), (0.55, 24), (0.62, -30)):
            a = math.radians(look_at + side)
            w, h, far = radius * 0.13, radius * 0.36, radius * 1.02
            way, right = Vector((math.cos(a), math.sin(a), 0)), Vector((-math.sin(a), math.cos(a), 0))
            c = Vector((x, y, z + height * share)) + way * far
            mesh_object("Window", [c - right * w, c + right * w, c + right * w + Vector((0, 0, h)), c + Vector((0, 0, h * 1.4)), c - right * w + Vector((0, 0, h))], [(0, 1, 2, 3, 4)], window)


def wall(a, b, z, height, thick, stone):
    a, b = Vector((*a, z)), Vector((*b, z))
    way = (b - a).normalized()
    out, up = Vector((-way.y, way.x, 0)) * thick / 2, Vector((0, 0, 1))
    box = lambda s, e, low, high: ([s - out + up * low, e - out + up * low, e + out + up * low, s + out + up * low, s - out + up * high, e - out + up * high, e + out + up * high, s + out + up * high],
                                   [(0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7), (4, 5, 6, 7)])
    parts, long, step = [box(a, b, -6, height)], (b - a).length, thick * 1.1
    for i in range(int(long / step)):
        if i % 2 == 0:
            parts.append(box(a + way * i * step, a + way * (i + 1) * step, height, height + thick * 0.7))
    mesh_object("Wall", *joined(parts), stone, smooth=False)


def castle(x, y, z, size, stone, roof, window):
    """A keep behind a wall with towers. It looks at -Y."""
    s = size
    front = [(-3.4, 0.6), (-1.5, -0.4), (1.5, -0.4), (3.4, 0.6)]
    for i, (px, py) in enumerate(front):
        tower(x + px * s, y + py * s, z, 0.42 * s, (2.2 if i in (1, 2) else 2.6) * s, stone, roof if i in (0, 3) else None, window)
    for a, b in zip(front, front[1:]):
        wall((x + a[0] * s, y + a[1] * s), (x + b[0] * s, y + b[1] * s), z, 1.5 * s, 0.35 * s, stone)
    tower(x - 0.7 * s, y + 2.0 * s, z, 0.95 * s, 4.2 * s, stone, None, window)
    tower(x + 0.9 * s, y + 2.4 * s, z, 0.55 * s, 5.6 * s, stone, roof, window)
    tower(x - 2.0 * s, y + 2.6 * s, z, 0.42 * s, 4.0 * s, stone, roof, window)
    tower(x + 2.3 * s, y + 2.2 * s, z, 0.48 * s, 3.5 * s, stone, roof, window)
    gate = material("Gate", (0.02, 0.012, 0.008))
    g = Vector((x, y - 0.6 * s, z - 0.2 * s))
    mesh_object("Gate", [g + Vector((px * s, 0, pz * s)) for px, pz in ((-0.4, -1), (0.4, -1), (0.4, 0.75), (0.2, 1.0), (0, 1.08), (-0.2, 1.0), (-0.4, 0.75))], [tuple(range(7))], gate)


def tents(spots, cloths, seed=3):
    """A round tent with stripes, open in front: a drawing of its own, after the tent in the game."""
    pole_mat = material("TentPole", (0.10, 0.055, 0.03))
    rng = random.Random(seed)
    for x, y, size, turn in spots:
        light, dark = rng.choice(cloths)
        z, sides = ground(x, y) - 0.05, 24
        for shade, mat in enumerate((light, dark)):
            verts, faces = [], []
            for i in range(shade, sides, 2):
                a, b = (math.tau * (i + k) / sides for k in (0, 1))
                ring = [(0.05, 1.95), (0.55, 1.42), (1.12, 1.05), (1.02, 0.98), (1.06, 0.0)]
                door = min(abs(math.degrees((a + b) / 2) - 270), 360) < 14
                first = len(verts)
                for r, h in ring:
                    verts += [(math.cos(a) * r, math.sin(a) * r, h), (math.cos(b) * r, math.sin(b) * r, h)]
                faces += [(first + 2 * k, first + 2 * k + 1, first + 2 * k + 3, first + 2 * k + 2) for k in range(3 if door else 4)]
            obj = mesh_object("Tent", verts, faces, mat, smooth=False)
            obj.location, obj.scale, obj.rotation_euler = (x, y, z), (size,) * 3, (0, 0, math.radians(turn))
        rod = mesh_object("Rod", *tube([(0, 0, 0), (0, 0, 2.35)], [0.025, 0.02], 6), pole_mat)
        rod.location, rod.scale = (x, y, z), (size,) * 3
        yield Vector((x, y, z + 2.3 * size))


# --- Banners, fire, thorns and roses --------------------------------------------------------------------------

def rose_shape(x, y):
    """How much of a rose is at a point, from 0 to 1, and how light its petals are."""
    r, a = np.hypot(x, y), np.arctan2(y, x)
    outer = r < 0.80 + 0.13 * np.abs(np.cos(a * 2.5))
    inner = r < 0.44 + 0.09 * np.abs(np.cos(a * 2.5 + 0.8))
    line = np.abs(np.cos(a * 2.5)) < 0.10
    light = np.where(inner, 1.0, np.where(line | (r < 0.50), 0.35, 0.75))
    return outer, light, r < 0.17


def banner_picture(name, field, other):
    wide, tall = 256, 448
    ys, xs = np.mgrid[0:tall, 0:wide]
    x, y = (xs - wide / 2) / (wide / 2), (ys - tall * 0.56) / (wide / 2)
    out = np.ones((tall, wide, 4), dtype=np.float32)
    out[..., :3] = np.where(((x > 0) ^ (y > 0))[..., None], field, other)
    edge = (np.abs(x) > 0.86) | (ys > tall - 18) | (ys < 18)
    out[edge, :3] = (0.62, 0.38, 0.09)
    leaf_angle = np.arctan2(y, x)
    leaves = (np.hypot(x, y) < 0.80) & (np.abs(np.cos(leaf_angle * 2.5 + 1.57)) > 0.90)
    out[leaves, :3] = (0.07, 0.24, 0.06)
    rose, light, heart = rose_shape(x / 0.62, y / 0.62)
    out[rose, :3] = (light[..., None] * np.array((0.72, 0.045, 0.04)))[rose]
    out[heart_of(x, y), :3] = (0.85, 0.55, 0.12)
    image = bpy.data.images.new(name, wide, tall)
    out[..., :3] = np.clip(out[..., :3], 0, 1) ** (1 / 2.2)
    image.pixels.foreach_set(out.ravel())
    image.pack()
    return image


def heart_of(x, y):
    return np.hypot(x, y) < 0.10


class Banners:
    def __init__(self):
        self.cloths = {name: picture_material("Banner" + name, banner_picture("Banner" + name, a, b)) for name, a, b in
                       (("Red", srgb(RED), srgb(CREAM)), ("Blue", srgb(BLUE), srgb(CREAM)), ("Green", srgb(GREEN), srgb(CREAM)))}
        self.wood, self.gold = material("Shaft", (0.09, 0.045, 0.022), 0.7), material("Point", (0.85, 0.52, 0.14), 0.3, 1)

    def put(self, x, y, color, height=4.6, size=1.0, lean=(0, 0), turn=0.0, seed=0, z=None, wind=1.0):
        """Hangs from a cross bar, and the wind lifts it."""
        rng = random.Random(seed)
        parts = [mesh_object("Pole", *tube([(0, 0, 0), (0, 0, height)], [0.032, 0.026], 6), self.wood),
                 mesh_object("Bar", *tube([(-0.62 * size, 0, height - 0.22), (0.62 * size, 0, height - 0.22)], [0.022, 0.022], 6), self.wood),
                 mesh_object("Tip", *tube([(0, 0, height), (0, 0, height + 0.10), (0, 0, height + 0.34)], [0.03, 0.07, 0.004], 6), self.gold)]
        n, m, verts, uvs = 14, 26, [], []
        for j in range(m + 1):
            for i in range(n + 1):
                u, v = i / n, j / m
                wave = math.sin(v * 5.5 + u * 2.2 + seed * 1.7) * 0.16 * v + math.sin(v * 11 - u * 5 + seed) * 0.05 * v
                verts.append(((u - 0.5) * 1.1 * size + 0.18 * wind * v * v * size, -0.05 - (wave + 0.28 * wind * v * v) * size, height - 0.24 - v * 1.95 * size + 0.10 * wind * v * v * size))
                uvs.append((u, 1 - v))
        # The lower edge has two points.
        for i in range(n + 1):
            k, u = m * (n + 1) + i, i / n
            x0, y0, z0 = verts[k]
            verts[k] = (x0, y0, z0 - 0.34 * size * abs(u - 0.5) * 2 + 0.05)
        faces = [(j * (n + 1) + i, j * (n + 1) + i + 1, (j + 1) * (n + 1) + i + 1, (j + 1) * (n + 1) + i) for j in range(m) for i in range(n)]
        parts.append(mesh_object("Cloth", verts, faces, self.cloths[color], uvs=uvs))
        for part in parts:
            part.location = (x, y, ground(x, y) if z is None else z)
            part.rotation_euler = (math.radians(lean[0]), math.radians(lean[1]), math.radians(turn + rng.uniform(-6, 6)))


def flame_material(strength=30, low=(1.0, 0.50, 0.10), high=(1.0, 0.12, 0.01)):
    made = bpy.data.materials.new("Flame")
    made.use_nodes = True
    nodes, link = made.node_tree.nodes, made.node_tree.links.new
    nodes.clear()
    place, split, ramp = nodes.new("ShaderNodeTexCoord"), nodes.new("ShaderNodeSeparateXYZ"), nodes.new("ShaderNodeValToRGB")
    ramp.color_ramp.elements[0].color, ramp.color_ramp.elements[1].color = (*low, 1), (*high, 1)
    link(place.outputs["Generated"], split.inputs[0])
    link(split.outputs[2], ramp.inputs[0])
    light, clear, mix, edge, out = (nodes.new(n) for n in ("ShaderNodeEmission", "ShaderNodeBsdfTransparent", "ShaderNodeMixShader", "ShaderNodeLayerWeight", "ShaderNodeOutputMaterial"))
    light.inputs["Strength"].default_value = strength
    edge.inputs["Blend"].default_value = 0.35
    link(ramp.outputs[0], light.inputs[0])
    link(edge.outputs["Facing"], mix.inputs[0])
    link(light.outputs[0], mix.inputs[1])
    link(clear.outputs[0], mix.inputs[2])
    link(mix.outputs[0], out.inputs[0])
    return made


def flame(x, y, z, size, mat, seed=0, tongues=7):
    rng, parts = random.Random(seed), []
    for i in range(tongues):
        a, far = rng.uniform(0, math.tau), rng.uniform(0, 0.26) * size
        tall, points, radii = size * rng.uniform(0.6, 1.5) * (1 - far / size), [], []
        for k in range(9):
            t = k / 8
            bend = math.sin(t * 5 + rng.uniform(0, 0.5) + i) * 0.10 * size * t
            points.append((math.cos(a) * far * (1 - t * 0.6) + bend, math.sin(a) * far * (1 - t * 0.6), t * tall))
            radii.append(size * 0.17 * (math.sin(math.pi * min(1, t * 0.8 + 0.2)) ** 1.2) * (1 - t) ** 0.5 + 0.002)
        parts.append(tube(points, radii, 8))
    made = mesh_object("Flame", *joined(parts), mat)
    made.location = (x, y, z)
    made.visible_shadow = False
    return made


def campfire(x, y, size, mat, power=900):
    z, log = ground(x, y), material("Log", (0.05, 0.025, 0.014), 0.95)
    mesh_object("Logs", *joined([tube([(x + math.cos(a) * 0.55 * size, y + math.sin(a) * 0.55 * size, z + 0.04), (x - math.cos(a) * 0.08, y - math.sin(a) * 0.08, z + 0.42 * size)], [0.07 * size, 0.055 * size]) for a in np.linspace(0, 5.4, 7)]), log)
    flame(x, y, z + 0.08, size, mat, int(x * 10))
    lamp((x, y, z + 0.8 * size), (1.0, 0.42, 0.12), power, 0.35)


def curved(points, steps=14):
    points = [Vector(p) for p in points]
    p, out = [points[0], *points, points[-1]], []
    for i in range(1, len(p) - 2):
        for s in range(steps):
            t = s / steps
            out.append(0.5 * (2 * p[i] + (p[i + 1] - p[i - 1]) * t + (2 * p[i - 1] - 5 * p[i] + 4 * p[i + 1] - p[i + 2]) * t * t + (3 * p[i] - p[i - 1] - 3 * p[i + 1] + p[i + 2]) * t ** 3))
    return out + [points[-1]]


def vine(points, radius, stem, thorn, seed=0, every=0.42, taper=0.45, leaf=None, leaves=0):
    line, rng = curved(points), random.Random(seed)
    line = [p + Vector([noise.noise(p * 1.1 + Vector((k * 9, seed, 0))) * radius * 1.4 for k in range(3)]) for p in line]
    radii = [radius * (1 - (1 - taper) * i / (len(line) - 1)) for i in range(len(line))]
    mesh_object("Vine", *tube(line, radii, 10), stem)
    spikes, blades, gone = [], [], 0
    for i in range(1, len(line) - 1):
        gone += (line[i] - line[i - 1]).length
        way = (line[i + 1] - line[i]).normalized()
        if gone > every * radius * 5:
            gone = 0
            for _ in range(2):
                out = way.cross(Vector([rng.gauss(0, 1) for _ in range(3)])).normalized()
                r = radii[i]
                spikes.append(tube([line[i] + out * r * 0.6, line[i] + out * r * 1.7 + way * r * 0.2, line[i] + out * r * 3.0 + way * r * 0.9], [r * 0.52, r * 0.26, 0.002], 6))
    if spikes:
        mesh_object("Thorns", *joined(spikes), thorn)
    for _ in range(leaves):
        i = rng.randrange(1, len(line) - 1)
        out = (line[i + 1] - line[i]).normalized().cross(Vector([rng.gauss(0, 1) for _ in range(3)])).normalized()
        blades.append(leaf_blade(line[i] + out * radii[i], out, rng, radius * rng.uniform(2.4, 4.0)))
    if blades:
        mesh_object("VineLeaves", *joined(blades), leaf)
    return line


def leaf_blade(start, way, rng, size):
    side = way.cross(Vector([rng.gauss(0, 1) for _ in range(3)])).normalized()
    up = way.cross(side)
    verts, faces = [], []
    for t, w in ((0, 0.03), (0.3, 0.36), (0.6, 0.38), (0.85, 0.2), (1.0, 0.01)):
        c = start + way * t * size - up * 0.25 * t * t * size
        verts += [c - side * w * size + up * w * 0.25 * size, c, c + side * w * size + up * w * 0.25 * size]
    for i in range(4):
        faces += [(i * 3, i * 3 + 1, i * 3 + 4, i * 3 + 3), (i * 3 + 1, i * 3 + 2, i * 3 + 5, i * 3 + 4)]
    return verts, faces


def rose_mesh(petal, green):
    """A rose that looks along +Z, with a radius of about 1."""
    parts, rng = [], random.Random(5)
    for ring, (count, far, tall, open_) in enumerate([(3, 0.10, 0.62, 0.05), (4, 0.20, 0.68, 0.18), (5, 0.32, 0.66, 0.42), (6, 0.44, 0.56, 0.80), (7, 0.52, 0.40, 1.15)]):
        for i in range(count):
            a = math.tau * i / count + ring * 0.7 + rng.uniform(-0.1, 0.1)
            verts, faces, n, m = [], [], 8, 7
            for j in range(m + 1):
                for k in range(n + 1):
                    u, v = k / n * 2 - 1, j / m
                    width = (0.95 if ring < 2 else 0.80) * math.sin(math.pi * (0.18 + 0.62 * v)) ** 0.7
                    around = a + u * width
                    lean = open_ * v
                    r = far * (0.35 + 0.65 * v) + math.sin(lean) * tall * v * 0.9 + 0.10 * max(0, v - 0.75) * 4 * (0.4 + open_)
                    z = math.cos(lean) * tall * v - 0.10 * u * u * v - 0.14 * ring * 0.5 - 0.12 * max(0, v - 0.8) * 5 * open_
                    verts.append(Vector((math.cos(around) * r, math.sin(around) * r, z)))
            faces = [(j * (n + 1) + k, j * (n + 1) + k + 1, (j + 1) * (n + 1) + k + 1, (j + 1) * (n + 1) + k) for j in range(m) for k in range(n)]
            parts.append((verts, faces))
    flower = mesh_object("Rose", *joined(parts), petal)
    thick = flower.modifiers.new("Thick", "SOLIDIFY")
    thick.thickness = 0.025
    sepals = [leaf_blade(Vector((0, 0, -0.25)), Vector((math.cos(a), math.sin(a), 0.05)).normalized(), rng, 1.25) for a in np.linspace(0, 5.03, 5)]
    under = mesh_object("Sepals", *joined(sepals), green)
    bpy.context.view_layer.update()
    view = bpy.context.evaluated_depsgraph_get()
    solid = bpy.data.objects.new("Rose", bpy.data.meshes.new_from_object(flower.evaluated_get(view)))
    solid.data.shade_smooth()
    bpy.data.objects.remove(flower)
    park(under)
    return solid, under


def put_rose(rose, place, way, size, spin=0.0):
    turn = Vector(way).to_track_quat("Z", "Y").to_matrix().to_4x4() @ Matrix.Rotation(spin, 4, "Z")
    for part in rose:
        other = add(bpy.data.objects.new("Rose", part.data))
        other.matrix_world = Matrix.Translation(place) @ turn @ Matrix.Scale(size, 4)


# --- Light, sky and camera ------------------------------------------------------------------------------------

def lamp(place, color, power, size=0.3):
    made = add(bpy.data.objects.new("Lamp", bpy.data.lights.new("Lamp", "POINT")))
    made.location, made.data.color, made.data.energy, made.data.shadow_soft_size = place, color, power, size
    return made


def sun(direction, color, strength, angle=1.5):
    """direction: the way the light goes."""
    made = add(bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN")))
    made.rotation_euler = Vector(direction).to_track_quat("-Z", "Y").to_euler()
    made.data.color, made.data.energy, made.data.angle = color, strength, math.radians(angle)


def sky(low, middle, high, cloud, cloud_amount=0.5, glow=None, glow_way=(0, 1, 0.1), glow_size=30, glow_power=2.0, stars=0.0, strength=1.0, light=1.0, seed=0.0, stretch=2.6):
    """Colours from the horizon to the top, clouds, a glow around the sun or the moon, and stars. light: how much of it lights the scene."""
    world = bpy.data.worlds.new("Sky")
    bpy.context.scene.world = world
    world.use_nodes = True
    nodes, link = world.node_tree.nodes, world.node_tree.links.new
    nodes.clear()

    def math_node(kind, a, b=0.0, clamp=False):
        made = nodes.new("ShaderNodeMath")
        made.operation, made.use_clamp = kind, clamp
        for i, value in enumerate((a, b)):
            if isinstance(value, (int, float)):
                made.inputs[i].default_value = value
            else:
                link(value, made.inputs[i])
        return made.outputs[0]

    def mixed(a, b, factor, blend="MIX"):
        made = nodes.new("ShaderNodeMix")
        made.data_type, made.blend_type, made.clamp_factor = "RGBA", blend, True
        for name, value in (("A", a), ("B", b)):
            if isinstance(value, tuple):
                made.inputs[name].default_value = (*value, 1)
            else:
                link(value, made.inputs[name])
        if isinstance(factor, (int, float)):
            made.inputs["Factor"].default_value = factor
        else:
            link(factor, made.inputs["Factor"])
        return made.outputs["Result"]

    way = nodes.new("ShaderNodeTexCoord").outputs["Generated"]
    split = nodes.new("ShaderNodeSeparateXYZ")
    link(way, split.inputs[0])
    up = math_node("MAXIMUM", split.outputs[2], 0.0)
    base = mixed(mixed(low, middle, math_node("MULTIPLY", up, 5.5, True)), high, math_node("MULTIPLY", math_node("SUBTRACT", up, 0.10), 2.2, True))

    def dot_power(target, power):
        dot = nodes.new("ShaderNodeVectorMath")
        dot.operation = "DOT_PRODUCT"
        link(way, dot.inputs[0])
        dot.inputs[1].default_value = Vector(target).normalized()
        return math_node("POWER", math_node("MAXIMUM", dot.outputs["Value"], 0.0), power)

    # Clouds lie flat: seen from below they get thinner towards the horizon.
    flat = nodes.new("ShaderNodeCombineXYZ")
    depth = math_node("ADD", up, 0.16)
    link(math_node("DIVIDE", split.outputs[0], depth), flat.inputs[0])
    link(math_node("MULTIPLY", math_node("DIVIDE", split.outputs[1], depth), 1.0), flat.inputs[1])
    flat.inputs[2].default_value = seed

    def cloud_noise(scale, detail, shift):
        made = nodes.new("ShaderNodeTexNoise")
        made.inputs["Scale"].default_value, made.inputs["Detail"].default_value = scale, detail
        made.inputs["Roughness"].default_value, made.inputs["Distortion"].default_value = 0.56, 0.5
        moved = nodes.new("ShaderNodeVectorMath")
        link(flat.outputs[0], moved.inputs[0])
        moved.inputs[1].default_value = shift
        link(moved.outputs[0], made.inputs["Vector"])
        return made.outputs[0]

    one = cloud_noise(2.2 / stretch, 11, (0, 0, 0))
    lit = cloud_noise(2.2 / stretch, 11, (Vector((*glow_way[:2], 0)) * 0.16)[:])
    cover = nodes.new("ShaderNodeMapRange")
    cover.inputs["From Min"].default_value, cover.inputs["From Max"].default_value = 0.66 - cloud_amount * 0.34, 0.80 - cloud_amount * 0.24
    link(one, cover.inputs["Value"])
    # The side of a cloud that is turned to the sun is lighter.
    edge = math_node("ADD", math_node("MULTIPLY", math_node("SUBTRACT", one, lit), 5.0), 0.35, True)
    dark = tuple(c * 0.36 for c in cloud)
    color = mixed(base, mixed(dark, cloud, edge), math_node("MULTIPLY", cover.outputs[0], 0.92))
    if stars:
        points = nodes.new("ShaderNodeTexVoronoi")
        points.inputs["Scale"].default_value = 210
        link(way, points.inputs["Vector"])
        shine = math_node("MULTIPLY", math_node("POWER", math_node("SUBTRACT", 1.0, math_node("MULTIPLY", points.outputs["Distance"], 3.2), True), 9.0), stars)
        shine = math_node("MULTIPLY", shine, math_node("SUBTRACT", 1.0, cover.outputs[0], True))
        color = mixed(color, mixed((0, 0, 0), (0.8, 0.88, 1.0), shine), 1.0, "ADD")
    if glow:
        halo = math_node("ADD", math_node("MULTIPLY", dot_power(glow_way, glow_size), glow_power), math_node("MULTIPLY", dot_power(glow_way, 5), glow_power * (0.22 if glow_size < 500 else 0.006)))
        scaled = nodes.new("ShaderNodeVectorMath")
        scaled.operation = "SCALE"
        scaled.inputs[0].default_value = glow
        link(halo, scaled.inputs["Scale"])
        color = mixed(color, scaled.outputs[0], 1.0, "ADD")
    seen, lights = nodes.new("ShaderNodeBackground"), nodes.new("ShaderNodeBackground")
    seen.inputs["Strength"].default_value, lights.inputs["Strength"].default_value = strength, strength * light
    link(color, seen.inputs[0])
    link(color, lights.inputs[0])
    ray, both, out = nodes.new("ShaderNodeLightPath"), nodes.new("ShaderNodeMixShader"), nodes.new("ShaderNodeOutputWorld")
    link(ray.outputs["Is Camera Ray"], both.inputs[0])
    link(lights.outputs[0], both.inputs[1])
    link(seen.outputs[0], both.inputs[2])
    link(both.outputs[0], out.inputs[0])


def haze(density, color, box=((-160, 160), (-12, 260), (-8, 40)), fall=6.0, glow=0.35):
    """Mist that gets thinner higher up. The light makes beams in it."""
    size = [b - a for a, b in box]
    bpy.ops.mesh.primitive_cube_add(size=1, location=[(a + b) / 2 for a, b in box])
    cube = bpy.context.object
    cube.scale = size
    made = bpy.data.materials.new("Haze")
    made.use_nodes = True
    nodes, link = made.node_tree.nodes, made.node_tree.links.new
    nodes.clear()
    place, split = nodes.new("ShaderNodeNewGeometry"), nodes.new("ShaderNodeSeparateXYZ")
    link(place.outputs["Position"], split.inputs[0])
    lower, power, much = (nodes.new("ShaderNodeMath") for _ in range(3))
    lower.operation, power.operation, much.operation = "DIVIDE", "EXPONENT", "MULTIPLY"
    lower.inputs[1].default_value = -fall
    much.inputs[1].default_value = density
    link(split.outputs[2], lower.inputs[0])
    link(lower.outputs[0], power.inputs[0])
    link(power.outputs[0], much.inputs[0])
    scatter, out = nodes.new("ShaderNodeVolumeScatter"), nodes.new("ShaderNodeOutputMaterial")
    scatter.inputs["Color"].default_value = (*color, 1)
    scatter.inputs["Anisotropy"].default_value = glow
    link(much.outputs[0], scatter.inputs["Density"])
    link(scatter.outputs[0], out.inputs["Volume"])
    cube.data.materials.append(made)


def camera(place, target, lens=35, focus=None, blur=2.8):
    made = add(bpy.data.objects.new("Camera", bpy.data.cameras.new("Camera")))
    made.location = place
    made.rotation_euler = (Vector(target) - Vector(place)).to_track_quat("-Z", "Y").to_euler()
    made.data.lens, made.data.clip_end = lens, 3000
    if focus:
        made.data.dof.use_dof, made.data.dof.focus_distance, made.data.dof.aperture_fstop = True, focus, blur
    bpy.context.scene.camera = made


# --- Rendering and the brush strokes ----------------------------------------------------------------------------

def start():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    LAND[0] = lambda x, y: 0.0
    scene = bpy.context.scene
    preferences = bpy.context.preferences.addons["cycles"].preferences
    for kind in ("OPTIX", "CUDA", "HIP", "METAL", "ONEAPI"):
        try:
            preferences.compute_device_type = kind
        except TypeError:
            continue
        preferences.get_devices()
        if any(d.type == kind for d in preferences.devices):
            for device in preferences.devices:
                device.use = device.type == kind
            scene.cycles.device = "GPU"
            break
    scene.render.engine = "CYCLES"
    scene.cycles.samples = 48 if PREVIEW else 224
    scene.cycles.use_denoising = True
    scene.cycles.max_bounces, scene.cycles.volume_bounces, scene.cycles.transparent_max_bounces = 6, 0, 12
    scene.cycles.sample_clamp_indirect = 6
    scene.render.resolution_x, scene.render.resolution_y = (1280, 720) if PREVIEW else (2560, 1440)
    scene.view_settings.view_transform = "AgX"
    scene.view_settings.look = "AgX - High Contrast"
    return scene


def paint(scene, name, stroke=9, exposure=0.0, warmth=(1.0, 1.0, 1.0)):
    """Renders, turns the picture into brush strokes, and adds canvas and a darker edge."""
    if not ONLY_DEPTH:
        paint_picture(scene, name, stroke, exposure, warmth)
    depth(scene, name)


def folder():
    path = os.environ.get("PREVIEW_DIR", OUT) if PREVIEW else OUT
    os.makedirs(path, exist_ok=True)
    return path


def depth(scene, name):
    """How far everything is: black is near, white is the sky. Half is 20 metres away."""
    for obj in list(scene.objects):
        # Light and mist have no depth of their own.
        if obj.name.split(".")[0] in ("Cube", "Flame", "Trails", "Arrows", "Circle", "Halo"):
            bpy.data.objects.remove(obj)
    scene.cycles.samples, scene.cycles.use_denoising = 1, False
    scene.render.resolution_x, scene.render.resolution_y = 2560, 1440
    bpy.context.view_layer.use_pass_z = True
    tree = bpy.data.node_groups.new("Depth", "CompositorNodeTree")
    tree.interface.new_socket("Image", in_out="OUTPUT", socket_type="NodeSocketColor")
    scene.compositing_node_group = tree
    source, out = tree.nodes.new("CompositorNodeRLayers"), tree.nodes.new("NodeGroupOutput")
    tree.links.new(source.outputs["Depth"], out.inputs[0])
    raw = os.path.join(bpy.app.tempdir, name + "Depth.exr")
    scene.render.filepath, scene.render.image_settings.file_format = raw, "OPEN_EXR"
    scene.render.image_settings.color_depth = "32"
    bpy.ops.render.render(write_still=True)
    image = bpy.data.images.load(raw)
    wide, tall = image.size
    pixels = np.empty(wide * tall * image.channels, dtype=np.float32)
    image.pixels.foreach_get(pixels)
    far = np.nan_to_num(pixels.reshape(tall, wide, -1)[..., 0], nan=1e9, posinf=1e9)
    far = 1 - 1 / (1 + far / 20)
    # Half the size, which also makes the edges smooth.
    far = far.reshape(tall // 2, 2, wide // 2, 2).mean(axis=(1, 3))
    save_grey(far, os.path.join(folder(), name + "Depth.png"))


def save_grey(values, path):
    tall, wide = values.shape
    out = np.ones((tall, wide, 4), dtype=np.float32)
    out[..., :3] = np.clip(values, 0, 1)[..., None]
    done = bpy.data.images.new("Grey", wide, tall)
    done.pixels.foreach_set(out.ravel())
    done.filepath_raw, done.file_format = path, "PNG"
    done.save()
    print("PAINTED", path)


def clouds(size=512):
    """Soft clouds, as a tile: noise without a seam."""
    rng = np.random.default_rng(6)
    waves = np.hypot(*np.meshgrid(np.fft.fftfreq(size) * size, np.fft.fftfreq(size) * size))
    waves[0, 0] = 1
    layers = np.fft.ifft2(np.fft.fft2(rng.normal(size=(size, size))) / np.maximum(waves, 2.0) ** 1.75).real
    layers = np.argsort(np.argsort(layers.ravel())).reshape(size, size) / size ** 2
    os.makedirs(OUT, exist_ok=True)
    save_grey(layers, os.path.join(OUT, "Clouds.png"))


def paint_picture(scene, name, stroke, exposure, warmth):
    scene.view_settings.exposure = exposure
    tree = bpy.data.node_groups.new("Paint", "CompositorNodeTree")
    tree.interface.new_socket("Image", in_out="OUTPUT", socket_type="NodeSocketColor")
    scene.compositing_node_group = tree
    nodes, link = tree.nodes, tree.links.new
    source, out = nodes.new("CompositorNodeRLayers"), nodes.new("NodeGroupOutput")
    glare = nodes.new("CompositorNodeGlare")
    glare.inputs["Type"].default_value = "Bloom"
    glare.inputs["Strength"].default_value, glare.inputs["Threshold"].default_value, glare.inputs["Size"].default_value = 0.45, 1.2, 0.6
    brush = nodes.new("CompositorNodeKuwahara")
    brush.inputs["Size"].default_value = stroke * (0.5 if PREVIEW else 1)
    brush.inputs["Uniformity"].default_value, brush.inputs["Eccentricity"].default_value = 3, 1.6
    mix = nodes.new("ShaderNodeMix")
    mix.data_type = "RGBA"
    mix.inputs["Factor"].default_value = 0.92
    link(source.outputs["Image"], glare.inputs["Image"])
    link(glare.outputs["Image"], brush.inputs["Image"])
    link(glare.outputs["Image"], mix.inputs["A"])
    link(brush.outputs["Image"], mix.inputs["B"])
    link(mix.outputs["Result"], out.inputs[0])

    raw = os.path.join(bpy.app.tempdir, name + ".png")
    scene.render.filepath, scene.render.image_settings.file_format = raw, "PNG"
    bpy.ops.render.render(write_still=True)

    image = bpy.data.images.load(raw)
    wide, tall = image.size
    pixels = np.empty(wide * tall * 4, dtype=np.float32)
    image.pixels.foreach_get(pixels)
    pixels = pixels.reshape(tall, wide, 4)
    rgb = pixels[..., :3]
    ys, xs = np.mgrid[0:tall, 0:wide]
    # Light on thick paint: the slope of the brightness, seen from the upper left.
    bright = rgb.mean(axis=2)
    slope = np.zeros_like(bright)
    slope[1:-1, 1:-1] = (bright[1:-1, 2:] - bright[1:-1, :-2]) - (bright[2:, 1:-1] - bright[:-2, 1:-1])
    # The threads of the canvas.
    thread = np.sin(xs * math.pi / 1.7) * np.sin(ys * math.pi / 1.7) + np.random.default_rng(1).normal(0, 0.6, bright.shape)
    rgb *= (1 - 0.55 * np.clip(slope, -0.3, 0.3) + 0.012 * thread)[..., None]
    away = np.hypot((xs / wide - 0.5) * 1.05, (ys / tall - 0.5) * 1.15)
    rgb *= (1 - 0.55 * np.clip((away - 0.32) / 0.45, 0, 1) ** 1.6)[..., None]
    rgb *= np.array(warmth, dtype=np.float32)
    grey = rgb.mean(axis=2, keepdims=True)
    rgb[:] = np.clip(grey + (rgb - grey) * 1.28, 0, 1)
    pixels[..., 3] = 1
    done = bpy.data.images.new(name, wide, tall)
    done.pixels.foreach_set(np.clip(pixels, 0, 1).ravel())
    done.filepath_raw = os.path.join(folder(), name + ".jpg")
    done.file_format = "JPEG"
    done.save(quality=93)
    without_profile(done.filepath_raw)
    print("PAINTED", done.filepath_raw)


def without_profile(path):
    """Takes the colour profile out of a JPEG, because Godot can't read a file that has one."""
    with open(path, "rb") as file:
        data = file.read()
    kept, at = data[:2], 2
    while data[at + 1] != 0xDA:
        end = at + 2 + int.from_bytes(data[at + 2:at + 4], "big")
        if data[at + 1] != 0xE2:
            kept += data[at:end]
        at = end
    with open(path, "wb") as file:
        file.write(kept + data[at:])


def soil(name="Soil", color=(0.075, 0.055, 0.030), second=(0.035, 0.050, 0.015), scale=0.6):
    return material(name, color, 0.95, bump=0.7, scale=scale, vary=1.0, second=second)


def blades(*colors):
    return [material(f"Blade{i}", c, 0.7, two_sided_light=0.25) for i, c in enumerate(colors)]


# --- The scenes -----------------------------------------------------------------------------------------------

def siege():
    """An army looks up at a castle on its hill, at sunrise."""
    scene = start()

    def height(x, y):
        hill = 21 * math.exp(-(((x - 6) / 42) ** 2 + ((y - 125) / 38) ** 2)) + 34 * max(0, min(1, (y - 230) / 200)) * (0.7 + 0.6 * noise.noise(Vector((x / 90, 7, 0))))
        return hill + bumps(x, y, 14, 0.5) + bumps(x, y, 60, 2.2, 5) * min(1, max(0, y - 6) / 30)

    terrain(height, soil(color=(0.10, 0.075, 0.035), second=(0.06, 0.075, 0.02)))
    grass(90000, (-14, 14, -5.5, 26), blades((0.14, 0.15, 0.035), (0.20, 0.16, 0.05), (0.08, 0.11, 0.03)), 0.26)
    stone, roof = stone_material(color=(0.34, 0.28, 0.24), size=2.4), material("Roof", (0.16, 0.035, 0.03), 0.8, vary=0.6, scale=0.6)
    window = material("Lit", glow=(1, 0.55, 0.16), strength=7)
    castle(6, 122, ground(6, 118) - 1.0, 6.2, stone, roof, window)
    cast, banners, rng = Cast(), Banners(), random.Random(12)
    # The captain, on a rise in front.
    cast.put(-0.35, 0.2, 172, RED, "knight", "Idle", 1, "LongSword", "KiteShield", 1)
    cast.put(-2.5, 0.9, 190, RED, "mail", "IdlePole", 10, "WingedSpear", "RoundShield", 2)
    cast.put(1.75, 1.0, 165, RED, "plate", "IdlePole", 1, "WingedSpear", "KiteShield", 3)
    cast.put(3.5, 0.3, 160, RED, "scout", "IdleBow", 8, None, "WarBow", 4)
    cast.put(-4.4, 0.1, 200, RED, "leather", "Idle", 14, "BattleAxe", None, 5)
    banners.put(-1.55, 1.3, "Red", 4.5, 1.0, turn=-14, seed=1)
    banners.put(4.7, 2.2, "Red", 4.7, 1.0, turn=16, seed=2)
    banners.put(-5.6, 2.6, "Blue", 4.8, 1.0, turn=-20, seed=3)
    # Rows of soldiers below them.
    for row in range(17):
        y = 9 + row * 1.9 + row * row * 0.09
        for i in range(24 + row * 3):
            x = (i - (23 + row * 3) / 2) * 1.12 + rng.uniform(-0.25, 0.25)
            if abs(x + 1) < 1.5 and row % 5 == 4:
                continue
            kind = rng.choice(("mail", "leather", "plate", "mail"))
            cast.put(x, y + rng.uniform(-0.3, 0.3), 180 + rng.uniform(-10, 10), RED if (row // 4) % 2 == 0 else BLUE, kind, "IdlePole", rng.choice((1, 10, 20)), rng.choice(("LevySpear", "WingedSpear")), rng.choice(("RoundShield", "KiteShield", None)), rng.randrange(3))
        if row % 3 == 1:
            for i in range(5):
                banners.put((i - 2) * (6 + row * 0.5) + rng.uniform(-1.5, 1.5), y + 0.8, "Red" if (row // 4) % 2 == 0 else "Blue", 5.0, 1.0, turn=rng.uniform(-20, 20), seed=row * 7 + i)
    bark, green = material("Bark", (0.05, 0.03, 0.02)), material("Needles", (0.03, 0.055, 0.025), 0.8)
    pine = pine_tree(1, bark, green)
    for _ in range(330):
        x, y = rng.uniform(-110, 120), rng.uniform(52, 190)
        if (abs(x - 6) > 27 or y < 104) and not (abs(x - 6) < 9 or y < 78 and abs(x) < 30):
            plant(pine, x, y, rng.uniform(0.6, 1.15), rng.uniform(0, 360))
    way = Vector((-0.42, 1.0, 0.13)).normalized()
    sky((1.0, 0.42, 0.12), (0.62, 0.28, 0.24), (0.07, 0.15, 0.42), (1.0, 0.50, 0.28), 0.72, (1.0, 0.50, 0.16), way, 240, 5.0, strength=0.42, light=1.7, seed=4)
    sun(-way + Vector((0, 0, -0.10)), (1.0, 0.60, 0.30), 5.5)
    lamp((3.5, -7, 6), (0.55, 0.65, 1.0), 420, 3)
    haze(0.0036, (1.0, 0.80, 0.62), fall=11, glow=0.55)
    camera((0.2, -5.6, ground(0, -5.6) + 2.15), (0.7, 20, 4.3), 30)
    paint(scene, "Siege", 15, 0.35)


def archers():
    """Archers shoot burning arrows into the dusk."""
    scene = start()
    height = lambda x, y: bumps(x, y, 16, 0.45) + bumps(x, y, 70, 3.5, 8) * min(1, max(0, y - 8) / 40) - 2.4 * min(1, max(0, y - 5) / 24) + 40 * max(0, min(1, (y - 190) / 170)) * (0.5 + noise.noise(Vector((x / 60, 2, 0))))
    terrain(height, soil(color=(0.06, 0.045, 0.035), second=(0.03, 0.04, 0.02)))
    grass(110000, (-13, 13, -5.5, 22), blades((0.09, 0.10, 0.035), (0.15, 0.11, 0.05), (0.05, 0.07, 0.03)), 0.34)
    cast, banners, rng, fire = Cast(), Banners(), random.Random(5), flame_material(7)

    def burning_tip(obj, size):
        """The arrow head of a drawn bow is its furthest vertex forward and up."""
        points = [obj.matrix_basis @ v.co for v in obj.data.vertices]
        way = Matrix.Rotation(obj.rotation_euler[2], 3, "Z") @ Vector((0, -1, 0))
        tip = max(points, key=lambda p: p.dot(way))
        flame(tip.x, tip.y, tip.z - 0.03, size, fire, rng.randrange(99), 4)
        lamp(tip + Vector((0, 0, 0.12)), (1, 0.42, 0.12), 26, 0.08)

    front = [(-3.7, 0.9, "leather", 5), (-2.05, 0.2, "scout", 4), (-0.2, -0.45, "leather", 9), (1.75, 0.25, "scout", 7), (3.6, 0.95, "mail", 2)]
    for x, y, armour, look in front:
        who = cast.put(x, y, 118, GREEN if look % 2 else RED, armour, "BowDraw", 21, None, "WarBow", look)
        # They aim high: the whole body leans back a little.
        who.rotation_euler = (Matrix.Rotation(math.radians(-13), 3, "Y") @ Matrix.Rotation(math.radians(118), 3, "Z")).to_euler()
        bpy.context.view_layer.update()
        burning_tip(who, 0.20)
    for row in range(5):
        for i in range(15):
            x, y = (i - 7) * 1.7 + rng.uniform(-0.2, 0.2) + row * 0.5, 4.2 + row * 2.3
            who = cast.put(x, y, 118, GREEN if (row + i) % 3 else RED, rng.choice(("leather", "scout", "mail")), rng.choice(("BowDraw", "BowDraw", "BowLoose")), rng.choice((21, 21, 12)) if row else 21, None, "WarBow", rng.randrange(6))
            who.rotation_euler = (Matrix.Rotation(math.radians(-13), 3, "Y") @ Matrix.Rotation(math.radians(118), 3, "Z")).to_euler()
    banners.put(-5.4, 2.6, "Green", 4.8, 1.05, turn=-12, seed=5)
    banners.put(5.3, 3.4, "Green", 5.0, 1.05, turn=14, seed=8)
    # Arrows that fly away over the field, each with a tail of fire.
    trail = material("Trail", glow=(1.0, 0.36, 0.07), strength=16)
    shafts, tails = [], []
    for i in range(46):
        start_at = Vector((rng.uniform(-15, 7), rng.uniform(9, 30), 0))
        t, speed = rng.uniform(0.10, 0.42), rng.uniform(0.92, 1.08)
        path = lambda k: Vector((start_at.x + 46 * k * speed, start_at.y + 14 * k, 2 + 66 * k * speed * (1 - k)))
        a, b = path(t), path(t + 0.012)
        way = (b - a).normalized()
        shafts.append(tube([a, a + way * 1.0], [0.018, 0.018], 4))
        tails.append(tube([a + way * 1.15, a + way * 0.8, path(t - 0.022), path(t - 0.05)], [0.02, 0.085, 0.04, 0.003], 6))
    mesh_object("Arrows", *joined(shafts), material("Shafts", (0.05, 0.03, 0.02)))
    mesh_object("Trails", *joined(tails), trail)
    # The other army is a dark line with fires.
    for i in range(210):
        x, y = rng.uniform(-60, 80), rng.uniform(62, 84)
        cast.put(x, y, rng.uniform(-20, 20), BLUE, "mail", "IdlePole", 1, "LevySpear", "RoundShield", 1)
    for x, y, s in ((24, 60, 3.0), (43, 74, 3.8), (8, 78, 2.4), (-26, 70, 3.0), (-44, 82, 3.4)):
        flame(x, y, ground(x, y), s, fire, int(x), 12)
        lamp((x, y, ground(x, y) + 2.5), (1, 0.4, 0.1), 9000, 1.5)
    way = Vector((0.55, 1.0, 0.05)).normalized()
    sky((1.0, 0.30, 0.12), (0.42, 0.15, 0.26), (0.045, 0.06, 0.18), (0.80, 0.26, 0.20), 0.70, (1.0, 0.36, 0.12), way, 60, 1.6, stars=0.5, strength=0.75, light=1.0, seed=9)
    sun(-way + Vector((0, 0, -0.12)), (1.0, 0.42, 0.22), 2.6)
    lamp((-5, -7, 5), (0.42, 0.52, 1.0), 380, 3)
    haze(0.0030, (0.95, 0.66, 0.62), fall=9, glow=0.5)
    camera((-0.1, -6.3, ground(0, -6.3) + 1.25), (0.5, 12, 3.9), 30)
    paint(scene, "Archers", 15, 0.55)


def camp():
    """A night camp under the stars."""
    scene = start()
    height = lambda x, y: bumps(x, y, 12, 0.28) + 0.03 * max(0, y - 8) + 46 * max(0, min(1, (y - 110) / 170)) * (0.62 + 0.8 * noise.noise(Vector((x / 55, 4, 0))))
    terrain(height, soil(color=(0.10, 0.07, 0.04), second=(0.035, 0.055, 0.02)))
    grass(80000, (-13, 13, -5.5, 24), blades((0.07, 0.11, 0.035), (0.11, 0.12, 0.05), (0.04, 0.08, 0.03)), 0.24, keep=lambda x, y: x * x + (y - 2.6) ** 2 > 6)
    cream, tan = material("Canvas", (0.62, 0.48, 0.28), 0.9, two_sided_light=0.2), material("CanvasDark", (0.36, 0.24, 0.12), 0.9, two_sided_light=0.2)
    wine = material("CanvasRed", (0.34, 0.035, 0.03), 0.9, two_sided_light=0.2)
    spots = [(-5.0, 7.2, 2.0, 24), (0.4, 11.5, 2.7, 0), (5.6, 7.6, 2.0, -26), (-10.5, 13, 2.0, 30), (10.8, 13.5, 2.1, -30), (-5.8, 20, 2.2, 8), (6.8, 21, 2.2, -8), (-15, 24, 2.2, 0), (16, 25, 2.2, 0), (0, 29, 2.3, 0), (-9, 33, 2.3, 0), (10, 35, 2.3, 0)]
    tops = list(tents(spots, [(cream, wine), (cream, tan), (cream, wine)]))
    for (x, y, size, _), _top in zip(spots, tops):
        lamp((x, y, ground(x, y) + size * 0.7), (1.0, 0.50, 0.18), 150 * size, 0.3)
    cast, banners, rng, fire = Cast(), Banners(), random.Random(8), flame_material(6)
    campfire(0, 2.6, 1.15, fire, 1100)
    for x, y in ((-8.2, 15.5), (8.5, 16.5), (1.5, 21), (-3.0, 34)):
        campfire(x, y, 0.8, fire, 500)
    people = [(-2.3, 2.3, 78, "knight", "Idle", 1, "LongSword", None, RED, 1), (-1.45, 4.5, 28, "scout", "IdleBow", 8, None, "WarBow", GREEN, 4), (1.35, 4.7, -24, "mage", "IdlePole", 1, "FireStaff", None, PURPLE, 6),
              (2.45, 2.5, -80, "plain", "Idle", 12, None, None, BLUE, 9), (3.6, 3.7, -62, "mail", "IdlePole", 10, "LevySpear", None, RED, 3), (-3.7, 3.9, 60, "leather", "IdlePole", 1, "WingedSpear", None, RED, 5)]
    for x, y, turn, armour, action, frame, right, left, color, look in people:
        cast.put(x, y, turn, color, armour, action, frame, right, left, look)
    for _ in range(26):
        x, y = rng.uniform(-13, 13), rng.uniform(9, 32)
        if all((x - sx) ** 2 + (y - sy) ** 2 > (1.5 * s) ** 2 for sx, sy, s, _ in spots):
            cast.put(x, y, rng.uniform(0, 360), rng.choice((RED, BLUE, GREEN)), rng.choice(("mail", "leather", "plain")), rng.choice(("Idle", "Walk", "IdlePole")), rng.choice((1, 6, 12)), "LevySpear", None, rng.randrange(6))
    banners.put(-3.4, 6.4, "Red", 4.6, 1.0, turn=-10, seed=2, wind=0.5)
    banners.put(3.5, 6.7, "Blue", 4.6, 1.0, turn=12, seed=6, wind=0.5)
    log = material("Seat", (0.09, 0.05, 0.028), 0.9, bump=0.6, scale=6)
    mesh_object("Seats", *joined([tube([(-1.5, 0.35, ground(-1.5, 0.35) + 0.2), (0.0, 0.0, ground(0, 0) + 0.2)], [0.21, 0.19]), tube([(1.1, 0.4, ground(1.1, 0.4) + 0.18), (2.2, 1.0, ground(2.2, 1) + 0.18)], [0.19, 0.17])]), log)
    bark, green = material("Bark", (0.045, 0.03, 0.022)), material("Needles", (0.022, 0.050, 0.036), 0.8)
    pines = [pine_tree(s, bark, green, 13) for s in (1, 2)]
    for _ in range(170):
        x, y = rng.uniform(-75, 75), rng.uniform(20, 105)
        if abs(x) > 14 + y * 0.10 or y > 46:
            plant(rng.choice(pines), x, y, rng.uniform(0.75, 1.3), rng.uniform(0, 360))
    for x, y in ((-10.5, 7), (10.8, 6.5), (-12.5, 10), (13, 10)):
        plant(pines[0], x, y, 1.0, x * 40)
    way = Vector((-0.30, 1.0, 0.44)).normalized()
    sky((0.10, 0.20, 0.50), (0.030, 0.070, 0.26), (0.008, 0.018, 0.10), (0.14, 0.22, 0.52), 0.40, (0.55, 0.68, 1.0), way, 2600, 30.0, stars=9, strength=0.13, light=3.5, seed=3)
    sun(-way, (0.50, 0.65, 1.0), 0.55)
    haze(0.0030, (0.80, 0.86, 1.0), fall=5, glow=0.3)
    camera((0, -6.0, ground(0, -6) + 1.75), (0, 10, 3.0), 28)
    paint(scene, "Camp", 15, 0.75)


def runes():
    """A mage wakes a magic circle between old stones in a forest."""
    scene = start()
    height = lambda x, y: bumps(x, y, 9, 0.30) * min(1, math.hypot(x, y - 3) / 6) + 0.05 * max(0, y - 10)
    terrain(height, soil(color=(0.04, 0.045, 0.045), second=(0.018, 0.042, 0.026)))
    grass(90000, (-12, 12, -5.5, 20), blades((0.03, 0.10, 0.06), (0.05, 0.12, 0.08), (0.02, 0.06, 0.05)), 0.26, keep=lambda x, y: math.hypot(x, y - 3) > 3.4)
    image = bpy.data.images.load(os.path.join(ROOT, "Sprites", "UI", "SkillTree", "RuneCore.png"))
    for size, z, turn, glow in ((3.5, 0.10, 0, 4.5), (1.5, 0.14, 0.4, 5)):
        circle = mesh_object("Circle", [(-size, -size, 0), (size, -size, 0), (size, size, 0), (-size, size, 0)], [(0, 1, 2, 3)], picture_material("Circle", image, glow, (1.0, 0.66, 0.28)), uvs=[(0, 0), (1, 0), (1, 1), (0, 1)])
        circle.location, circle.rotation_euler = (0, 3, z), (0, 0, turn)
    # A ring that stands up in the air behind the mage.
    halo = mesh_object("Halo", [(-2.05, 0, -2.05), (2.05, 0, -2.05), (2.05, 0, 2.05), (-2.05, 0, 2.05)], [(0, 1, 2, 3)], picture_material("Halo", image, 3.2, (0.62, 0.36, 1.0)), uvs=[(0, 0), (1, 0), (1, 1), (0, 1)])
    halo.location = (0, 4.3, 2.35)
    cast, rng = Cast(), random.Random(4)
    who = cast.put(0, 3, 14, PURPLE, "mage", "StaffCast", 8, "FireStaff", None, 6, 1.12, 0.12)
    stone = material("Old", (0.13, 0.135, 0.15), 0.9, bump=0.8, scale=2.4, vary=0.9, second=(0.03, 0.07, 0.035))
    sign = material("Sign", glow=(0.55, 0.30, 1.0), strength=16)
    for i in range(9):
        a = math.radians(-8 + 196 * i / 8)
        x, y, tall = math.cos(a) * 5.3, 3 + math.sin(a) * 5.3, rng.uniform(2.5, 3.7)
        wide, thick, face = rng.uniform(0.42, 0.62), 0.32, a + math.pi
        out, side = Vector((math.cos(face), math.sin(face), 0)), Vector((-math.sin(face), math.cos(face), 0))
        lean = Vector((rng.uniform(-0.25, 0.25), rng.uniform(-0.1, 0.25), 0))
        verts, faces, n, m = [], [], 14, 16
        for j in range(m + 1):
            t = j / m
            for k in range(n):
                b = math.tau * k / n
                c, s = (math.copysign(abs(v) ** 0.45, v) for v in (math.cos(b), math.sin(b)))
                p = Vector((x, y, ground(x, y) - 0.3 + tall * t)) + side * c * wide * (1 - 0.28 * t ** 3) + out * s * thick * (1 - 0.3 * t ** 3) + lean * t
                verts.append(p + Vector([noise.fractal(p * 1.5 + Vector((q * 5, 0, 0)), 1, 2, 4) * 0.11 for q in range(3)]))
        faces = [(j * n + k, j * n + (k + 1) % n, (j + 1) * n + (k + 1) % n, (j + 1) * n + k) for j in range(m) for k in range(n)] + [tuple(range(m * n, m * n + n))]
        mesh_object("Standing", verts, faces, stone)
        for step, shape in enumerate(rng.sample(SIGNS, 3)):
            middle = Vector((x, y, ground(x, y) + tall * (0.66 - 0.19 * step))) + out * (thick + 0.07) + lean * (0.66 - 0.19 * step)
            for line in shape:
                mesh_object("Rune", *tube([middle - side * px * 0.17 + Vector((0, 0, pz * 0.19)) for px, pz in line], [0.017] * len(line), 5), sign)
        if 0 < i < 8:
            lamp(Vector((x, y, ground(x, y) + tall * 0.5)) + out * 0.8, (0.50, 0.28, 1.0), 26, 0.2)
    bark = material("Bark", (0.055, 0.045, 0.05), 0.95, bump=0.8, scale=5, vary=0.8)
    leaf = material("Leaf", (0.030, 0.10, 0.075), 0.7, two_sided_light=0.2)
    trees = [leafy_tree(s, bark, leaf, 12, 22000) for s in (3, 8, 14)]
    for x, y, s in ((-7.5, 6.5, 1.0), (7.8, 7.0, 1.05), (-10, 11, 1.2), (10.5, 12, 1.2), (-5.5, 14.5, 1.15), (6.0, 15, 1.1), (-9.5, 1.0, 0.95), (9.8, 1.4, 0.95), (0.8, 19, 1.3)):
        plant(trees[int(abs(x * 3)) % 3], x, y, s, x * 50)
    for _ in range(150):
        plant(rng.choice(trees), rng.uniform(-48, 48), rng.uniform(18, 70), rng.uniform(1.0, 1.5), rng.uniform(0, 360))
    stem, thorn = material("Stem", (0.03, 0.085, 0.03), 0.6), material("Thorn", (0.16, 0.10, 0.05), 0.5)
    rose, green = rose_mesh(material("Petal", (0.50, 0.012, 0.022), 0.5, two_sided_light=0.15), material("Sepal", (0.035, 0.14, 0.035), 0.6)), material("VineLeaf", (0.035, 0.13, 0.04), 0.6)
    for side in (-1, 1):
        vine([(side * 7.5, -1.6, -0.2), (side * 5.0, -1.9, 0.9), (side * 3.4, -2.1, 0.35), (side * 2.0, -2.3, -0.15)], 0.085, stem, thorn, 3 + side, leaf=green, leaves=26)
        for x, y, z, size in ((4.9, -2.05, 0.98, 0.30), (3.5, -2.25, 0.50, 0.25), (6.2, -1.9, 0.62, 0.24)):
            put_rose(rose, (side * x, y, z), (-side * 0.25, -1, 0.55), size, x)
    lamp((0, 3, 0.7), (1.0, 0.58, 0.20), 420, 1.2)
    lamp((0, 5.0, 2.6), (0.55, 0.30, 1.0), 360, 0.8)
    lamp((-3, -5, 4), (0.45, 0.55, 1.0), 170, 2)
    way = Vector((0.10, 1.0, 0.42)).normalized()
    sky((0.12, 0.24, 0.42), (0.05, 0.10, 0.27), (0.015, 0.025, 0.09), (0.20, 0.28, 0.48), 0.35, (0.50, 0.68, 1.0), way, 700, 6, stars=1.4, strength=0.5, light=1.2, seed=6)
    sun(-way, (0.50, 0.68, 1.0), 2.2)
    haze(0.0085, (0.78, 0.84, 1.0), ((-60, 60), (-9, 80), (-4, 22)), fall=6, glow=0.45)
    camera((0, -3.4, 1.45), (0, 6, 2.25), 30)
    paint(scene, "Runes", 15, 0.70)


# The same signs as in build_skill_tree.py: our own, not real runes. Some of those are used by hate groups.
SIGNS = [
    [[(-0.45, -1), (-0.45, 1)], [(0.45, -1), (0.45, 1)], [(-0.45, 0), (0.45, 0)], [(0, 0), (0, 1)]],
    [[(0, -1), (0.45, -0.3), (0, 0.4), (-0.45, -0.3), (0, -1)], [(0, 0.4), (0, 1)]],
    [[(-0.45, 1), (0, 0.3), (0.45, 1)], [(-0.45, -1), (0, -0.3), (0.45, -1)]],
    [[(0, -1), (0, 1)], [(-0.45, 0.6), (0.45, 0.6)], [(-0.45, -0.6), (0.45, -0.6)]],
    [[(-0.45, -1), (0, 1), (0.45, -1)], [(-0.22, 0), (0.22, 0)]],
    [[(0.4, 1), (-0.4, 0.4), (-0.4, -0.4), (0.4, -1)], [(-0.4, 0), (0.3, 0)]],
    [[(0, 1), (0.45, 0.5), (0, 0), (-0.45, 0.5), (0, 1)], [(-0.45, -0.7), (0.45, -0.7)]],
]


def clash():
    """Two armies run into each other, in dust and evening light."""
    scene = start()
    height = lambda x, y: bumps(x, y, 9, 0.35) + bumps(x, y, 60, 3, 2) * min(1, max(0, y - 6) / 40) + 30 * max(0, min(1, (y - 120) / 150)) * (0.6 + 0.8 * noise.noise(Vector((x / 50, 9, 0))))
    terrain(height, soil(color=(0.15, 0.10, 0.055), second=(0.07, 0.055, 0.025)))
    grass(60000, (-13, 13, -5.5, 20), blades((0.18, 0.15, 0.05), (0.24, 0.18, 0.07), (0.10, 0.11, 0.035)), 0.20)
    cast, banners, rng = Cast(), Banners(), random.Random(21)
    # Red comes from the left and looks right (90), blue from the right (-90).
    cast.put(-0.85, 0.2, 82, RED, "knight", "SwordChop", 7, "LongSword", "KiteShield", 1)
    cast.put(0.75, 0.35, -86, BLUE, "plate", "Block", 6, "LongSword", "KiteShield", 2)
    fights = [(-2.9, 1.3, 95, RED, "mail", "SpearThrust", 9, "WingedSpear", "RoundShield"), (-1.35, 2.5, 80, RED, "plate", "SwordSwing", 8, "LongSword", "KiteShield"),
              (0.35, 2.7, -92, BLUE, "mail", "SwordBackhand", 7, "HandAxe", "RoundShield"), (2.6, 1.0, -80, BLUE, "leather", "SwordChop", 5, "BattleAxe", None),
              (-4.5, 0.4, 84, RED, "leather", "RunPole", 6, "LevySpear", "RoundShield"), (4.3, 0.5, -95, BLUE, "mail", "RunPole", 12, "LevySpear", "KiteShield"),
              (3.7, 2.6, -88, BLUE, "plate", "Run", 5, "LongSword", "KiteShield"), (-3.9, 3.1, 92, RED, "scout", "Run", 12, "ShortSword", None),
              (1.9, 3.3, -100, BLUE, "plain", "Hit", 4, "ShortSword", "RoundShield"), (-5.9, 2.0, 88, RED, "mail", "Run", 8, "LongSword", "RoundShield"), (5.8, 2.1, -88, BLUE, "leather", "Run", 15, "HandAxe", "RoundShield")]
    for i, (x, y, turn, color, armour, action, frame, right, left) in enumerate(fights):
        cast.put(x, y, turn, color, armour, action, frame, right, left, i % 6)
    for row in range(15):
        y = 4.6 + row * 1.5 + row * row * 0.05
        for i in range(24 + row * 2):
            x = (i - (23 + row * 2) / 2) * 1.05 + rng.uniform(-0.35, 0.35)
            red, close = x < rng.uniform(-1.5, 1.5), abs(x) < 3.5
            action, frame = rng.choice((("SwordChop", 6), ("SwordSwing", 8), ("SpearHigh", 9), ("SwordBackhand", 7), ("Block", 6)) if close else (("RunPole", 6), ("RunPole", 14), ("Run", 5), ("Run", 12), ("IdlePole", 1)))
            spear = "Pole" in action or "Spear" in action
            cast.put(x, y + rng.uniform(-0.5, 0.5), (90 if red else -90) + rng.uniform(-22, 22), RED if red else BLUE, rng.choice(("mail", "plate", "leather")), action, frame, "LevySpear" if spear else rng.choice(("LongSword", "HandAxe")), rng.choice(("RoundShield", "KiteShield")), rng.randrange(3))
        if row % 2 == 1:
            for side in (-1, 1):
                for k in range(3):
                    banners.put(side * (4.0 + k * 4.4 + rng.uniform(-1, 1)), y + 0.6, "Red" if side < 0 else "Blue", 4.9, 1.0, lean=(0, side * -7), turn=side * -14, seed=row * 5 + k + side, wind=1.4)
    arrows = []
    for _ in range(90):
        a = Vector((rng.uniform(-22, 22), rng.uniform(8, 40), rng.uniform(6, 17)))
        way = Vector((rng.choice((-1, 1)), 0.05, rng.uniform(-0.5, 0.1))).normalized()
        arrows.append(tube([a, a + way * 1.1], [0.022, 0.016], 4))
    mesh_object("Arrows", *joined(arrows), material("Shafts", (0.05, 0.03, 0.02)))
    stone, roof = stone_material(color=(0.30, 0.26, 0.23), size=2.4), material("Roof", (0.14, 0.04, 0.03), 0.8)
    castle(-34, 118, ground(-34, 118), 4.6, stone, roof, material("Lit", glow=(1, 0.55, 0.16), strength=5))
    way = Vector((0.10, 1.0, 0.17)).normalized()
    sky((1.0, 0.50, 0.17), (0.52, 0.33, 0.27), (0.10, 0.17, 0.32), (1.0, 0.62, 0.36), 0.85, (1.0, 0.56, 0.20), way, 160, 3.0, strength=0.40, light=1.7, seed=13)
    sun(-way + Vector((0, 0, -0.18)), (1.0, 0.70, 0.40), 5.5, 2.5)
    lamp((-4, -7, 5), (0.75, 0.78, 1.0), 520, 3)
    lamp((-0.05, -0.1, 1.75), (1.0, 0.75, 0.40), 22, 0.05)
    haze(0.0075, (1.0, 0.84, 0.66), fall=4.2, glow=0.5)
    camera((0, -5.4, ground(0, -5.4) + 1.35), (0, 10, 2.55), 30)
    paint(scene, "Clash", 15, 0.25)


def thorns():
    """A lone knight before a gate of giant thorns, with the castle of the duchy behind it."""
    scene = start()
    height = lambda x, y: bumps(x, y, 9, 0.30) * min(1, abs(x) / 2.5 + 0.15) + 13 * math.exp(-((x / 30) ** 2 + ((y - 92) / 26) ** 2)) + 38 * max(0, min(1, (y - 150) / 150)) * (0.6 + 0.8 * noise.noise(Vector((x / 55, 1, 0)))) - 0.8 * math.exp(-((y - 26) / 12) ** 2)
    terrain(height, soil(color=(0.12, 0.085, 0.05), second=(0.04, 0.065, 0.02)))
    grass(110000, (-13, 13, -5.5, 26), blades((0.07, 0.14, 0.035), (0.13, 0.17, 0.045), (0.04, 0.09, 0.03)), 0.28, keep=lambda x, y: abs(x - 0.4 * math.sin(y * 0.3)) > 1.0 + 0.3 * noise.noise(Vector((x, y, 0))))
    stem, thorn = material("Stem", (0.055, 0.085, 0.035), 0.75, bump=0.7, scale=3.5, vary=0.8, second=(0.055, 0.032, 0.020)), material("Thorn", (0.24, 0.14, 0.075), 0.45)
    leaf = material("VineLeaf", (0.045, 0.16, 0.04), 0.6, two_sided_light=0.25)
    petal, sepal = material("Petal", (0.58, 0.014, 0.022), 0.45, two_sided_light=0.2), material("Sepal", (0.04, 0.16, 0.04), 0.6)
    rose, rng, lines = rose_mesh(petal, sepal), random.Random(3), []
    for i in range(11):
        # Each one comes out of the ground at a side and bends over the path.
        side, deep = -1 if i % 2 else 1, 5.0 + (i % 4) * 0.55
        wide, tall = 3.5 + rng.uniform(-0.3, 1.5), 5.0 + rng.uniform(-0.3, 1.9)
        lines.append(vine([(side * (wide + 1.6), deep + rng.uniform(-0.5, 0.5), -0.6), (side * (wide + rng.uniform(-0.1, 0.7)), deep, tall * 0.42), (side * wide * 0.66, deep + rng.uniform(-0.4, 0.4), tall * 0.86),
                           (side * 0.1, deep + rng.uniform(-0.4, 0.4), tall + rng.uniform(-0.2, 0.3)), (-side * wide * 0.62, deep + 0.3, tall * 0.84), (-side * (wide - 0.2), deep, tall * (0.35 + rng.uniform(0, 0.25)))], rng.uniform(0.15, 0.29), stem, thorn, i, 0.40, 0.35, leaf, 46))
    for i in range(16):
        side = -1 if i % 2 else 1
        x, y = side * rng.uniform(4.2, 9.5), rng.uniform(1.0, 7.0)
        lines.append(vine([(x, y, -0.4), (x + side * rng.uniform(-0.8, 1.5), y - 0.3, rng.uniform(1.2, 2.8)), (x + side * rng.uniform(0.5, 2.5), y - 0.6, rng.uniform(1.4, 3.6)), (x + side * rng.uniform(1.8, 3.8), y - 0.4, rng.uniform(-0.2, 1.4))], rng.uniform(0.09, 0.17), stem, thorn, 40 + i, 0.40, 0.4, leaf, 34))
    for index, line in enumerate(lines):
        for _ in range(5 if index < 11 else 3):
            p = line[rng.randrange(len(line) // 6, len(line) - 4)]
            if p.z > 0.6:
                put_rose(rose, p + Vector((rng.uniform(-0.1, 0.1), -0.30, 0.05)), (rng.uniform(-0.5, 0.5), -1, rng.uniform(0, 0.7)), rng.uniform(0.22, 0.42), rng.uniform(0, 6))
    cast, banners = Cast(), Banners()
    cast.put(0.05, 0.6, 178, RED, "knight", "Idle", 1, "LongSword", "KiteShield", 1, 1.04)
    stone, roof = stone_material(color=(0.42, 0.36, 0.33), size=2.0), material("Roof", (0.17, 0.04, 0.05), 0.8)
    castle(0.8, 88, ground(0, 86) - 0.8, 4.3, stone, roof, material("Lit", glow=(1, 0.6, 0.2), strength=6))
    rocks(material("Rock", (0.16, 0.145, 0.13), 0.9, bump=0.8, scale=2, vary=0.8, second=(0.05, 0.08, 0.03)), [(-3.2, 2.2, 0.55), (3.5, 1.7, 0.45), (-2.6, 4.6, 0.7), (2.9, 4.4, 0.6), (5.4, 0.4, 0.7), (-5.6, 0.2, 0.6)])
    flowers(150, (-7, 7, -3.6, 4), material("Poppy", (0.60, 0.03, 0.02), 0.6, two_sided_light=0.2), leaf, size=0.045)
    bark, green = material("Bark", (0.05, 0.035, 0.025)), material("Needles", (0.035, 0.075, 0.035), 0.8)
    pine = pine_tree(1, bark, green, 12)
    for _ in range(420):
        x, y = rng.uniform(-80, 80), rng.uniform(30, 125)
        if abs(x) > 5 + (y > 72) * 15:
            plant(pine, x, y, rng.uniform(0.6, 1.2), rng.uniform(0, 360))
    lamp((0, 6.6, 3.0), (1.0, 0.74, 0.40), 520, 1.5)
    way = Vector((0.06, 1.0, 0.24)).normalized()
    sky((1.0, 0.48, 0.16), (0.72, 0.34, 0.30), (0.10, 0.20, 0.55), (1.0, 0.55, 0.32), 0.70, (1.0, 0.52, 0.16), way, 90, 3.4, strength=0.58, light=1.5, seed=17)
    sun(-way + Vector((0, 0, -0.16)), (1.0, 0.76, 0.46), 5.0, 2.0)
    lamp((-3.5, -6.5, 5), (0.60, 0.72, 1.0), 460, 3)
    haze(0.0036, (1.0, 0.72, 0.42), fall=8, glow=0.6)
    camera((0, -5.2, ground(0, -5.2) + 1.55), (0, 8, 2.75), 28)
    paint(scene, "Thorns", 15, 0.60)


SCENES = {"clouds": clouds, "siege": siege, "archers": archers, "camp": camp, "runes": runes, "clash": clash, "thorns": thorns}
for chosen in [a for a in ARGS if not a.startswith("--")] or SCENES:
    SCENES[chosen]()
