"""Builds the phase 2 models and exports them as GLB files.

    blender --background --factory-startup --python ArtSource/build_look_test.py

Shapes are made from rings of vertices, and colours are vertex colours, so every model is one
surface with one shared material. Vertex alpha 0 marks cloth that takes the team colour.
Characters face -Y in Blender, which is +Z in Godot.
"""
import math
import os

import bpy
from mathutils import Euler, Matrix, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
MODELS = os.path.join(os.path.dirname(HERE), "Models")
FPS = 30

SKIN = (0.80, 0.56, 0.42, 1)
HAIR = (0.30, 0.17, 0.09, 1)
EYE = (0.07, 0.05, 0.06, 1)
CLOTH = (0.78, 0.78, 0.78, 0)
CLOTH_DARK = (0.50, 0.50, 0.50, 0)
TROUSERS = (0.33, 0.27, 0.22, 1)
LEATHER = (0.36, 0.20, 0.11, 1)
LEATHER_DARK = (0.22, 0.12, 0.08, 1)
STEEL = (0.60, 0.65, 0.72, 1)
STEEL_DARK = (0.36, 0.40, 0.48, 1)
GOLD = (0.88, 0.62, 0.20, 1)
CANVAS = (0.80, 0.70, 0.52, 1)
CANVAS_DARK = (0.62, 0.50, 0.36, 1)
INSIDE = (0.16, 0.11, 0.10, 1)
WOOD = (0.38, 0.24, 0.15, 1)


class Builder:
    """Collects vertices, faces, colours and bone weights for one mesh."""

    def __init__(self, name):
        self.name, self.verts, self.faces, self.colors, self.weights = name, [], [], [], []

    def vert(self, position, weights):
        self.verts.append(Vector(position))
        self.weights.append(weights)
        return len(self.verts) - 1

    def face(self, indices, color):
        self.faces.append(tuple(indices))
        self.colors.append(color)

    def tube(self, rings, sides=10, caps=(True, True), frame=None, square=1.0):
        """rings: (centre, radius x, radius y, colour up to the next ring, bone weights)."""
        across, along = frame or (Vector((1, 0, 0)), Vector((0, 1, 0)))
        rows = []
        for centre, rx, ry, _, weights in rings:
            row = []
            for i in range(sides):
                a = math.tau * (i + 0.5) / sides
                c, s = math.cos(a), math.sin(a)
                c = math.copysign(abs(c) ** square, c)
                s = math.copysign(abs(s) ** square, s)
                row.append(self.vert(Vector(centre) + across * (c * rx) + along * (s * ry), weights))
            rows.append(row)
        for lower, upper, ring in zip(rows, rows[1:], rings):
            for i in range(sides):
                j = (i + 1) % sides
                self.face((lower[i], lower[j], upper[j], upper[i]), ring[3])
        if caps[0]:
            self.face(reversed(rows[0]), rings[0][3])
        if caps[1]:
            self.face(rows[-1], rings[-1][3])

    def ball(self, centre, radii, color, weights, sides=10, rows=6, start=0.0, end=1.0):
        rings = []
        for i in range(rows + 1):
            a = math.pi * (start + (end - start) * i / rows)
            size = max(math.sin(a), 0.03)
            rings.append(((centre[0], centre[1], centre[2] - math.cos(a) * radii[2]),
                          radii[0] * size, radii[1] * size, color, weights))
        self.tube(rings, sides)

    def box(self, centre, size, color, weights, rotation=None):
        turn = rotation or Matrix.Identity(3)
        corners = [self.vert(Vector(centre) + turn @ Vector((x * size[0] / 2, y * size[1] / 2, z * size[2] / 2)), weights)
                   for z in (-1, 1) for y in (-1, 1) for x in (-1, 1)]
        for f in ((0, 2, 3, 1), (4, 5, 7, 6), (0, 1, 5, 4), (2, 6, 7, 3), (0, 4, 6, 2), (1, 3, 7, 5)):
            self.face([corners[i] for i in f], color)

    def finish(self, material, armature=None, smooth_angle=50):
        mesh = bpy.data.meshes.new(self.name)
        mesh.from_pydata(self.verts, [], self.faces)
        layer = mesh.color_attributes.new("Color", "FLOAT_COLOR", "CORNER")
        for polygon, color in zip(mesh.polygons, self.colors):
            for loop in polygon.loop_indices:
                layer.data[loop].color = color
        mesh.materials.append(material)
        obj = bpy.data.objects.new(self.name, mesh)
        bpy.context.collection.objects.link(obj)
        bpy.context.view_layer.objects.active = obj
        bpy.ops.object.select_all(action="DESELECT")
        obj.select_set(True)
        bpy.ops.object.mode_set(mode="EDIT")
        bpy.ops.mesh.select_all(action="SELECT")
        bpy.ops.mesh.normals_make_consistent(inside=False)
        bpy.ops.object.mode_set(mode="OBJECT")
        bpy.ops.object.shade_smooth_by_angle(angle=math.radians(smooth_angle))
        if armature:
            for index, weights in enumerate(self.weights):
                for bone, weight in weights.items():
                    group = obj.vertex_groups.get(bone) or obj.vertex_groups.new(name=bone)
                    group.add([index], weight, "REPLACE")
            obj.parent = armature
            obj.modifiers.new("Armature", "ARMATURE").object = armature
        return obj


# Joint positions of the right side (-X). The left side is mirrored.
HIP, KNEE, ANKLE = Vector((-0.115, 0, 0.90)), Vector((-0.13, -0.01, 0.50)), Vector((-0.14, 0.02, 0.10))
SHOULDER, ELBOW, WRIST = Vector((-0.27, 0.01, 1.40)), Vector((-0.34, 0.02, 1.12)), Vector((-0.38, -0.01, 0.86))
PALM = Vector((-0.39, -0.02, 0.78))


def mirror(v, side):
    return Vector((v.x * (1 if side == "R" else -1), v.y, v.z))


def build_armature():
    data = bpy.data.armatures.new("Human")
    rig = bpy.data.objects.new("Human", data)
    bpy.context.collection.objects.link(rig)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode="EDIT")

    def bone(name, head, tail, parent=None):
        b = data.edit_bones.new(name)
        b.head, b.tail = head, tail
        b.parent = data.edit_bones.get(parent) if parent else None
        return b

    bone("Hips", (0, 0, 0.92), (0, 0, 1.05))
    bone("Chest", (0, 0, 1.05), (0, 0, 1.45), "Hips")
    bone("Head", (0, 0, 1.47), (0, 0, 1.85), "Chest")
    for side in "RL":
        bone(f"UpperArm.{side}", mirror(SHOULDER, side), mirror(ELBOW, side), "Chest")
        bone(f"Forearm.{side}", mirror(ELBOW, side), mirror(WRIST, side), f"UpperArm.{side}")
        bone(f"Hand.{side}", mirror(WRIST, side), mirror(PALM, side), f"Forearm.{side}")
        # Weapons hang on this bone. Its Y axis is the direction of the blade.
        grip = bone(f"Grip.{side}", mirror(PALM, side), mirror(PALM, side) + Vector((0, -0.15, 0)), f"Hand.{side}")
        grip.align_roll((0, 0, 1))
        bone(f"Thigh.{side}", mirror(HIP, side), mirror(KNEE, side), "Hips")
        bone(f"Shin.{side}", mirror(KNEE, side), mirror(ANKLE, side), f"Thigh.{side}")
        bone(f"Foot.{side}", mirror(ANKLE, side), mirror(ANKLE, side) + Vector((0, -0.16, -0.06)), f"Shin.{side}")
    bpy.ops.object.mode_set(mode="OBJECT")
    return rig


def build_body(material, rig):
    b = Builder("Body")
    chest, hips, head = {"Chest": 1}, {"Hips": 1}, {"Head": 1}
    waist = {"Chest": 0.5, "Hips": 0.5}

    # Tunic with a short skirt, belt and collar.
    b.tube([((0, 0.01, 0.72), 0.235, 0.185, CLOTH_DARK, hips),
            ((0, 0.01, 0.76), 0.225, 0.175, CLOTH, hips),
            ((0, 0, 0.98), 0.175, 0.13, LEATHER, hips),
            ((0, 0, 1.04), 0.172, 0.128, CLOTH, waist),
            ((0, 0, 1.22), 0.215, 0.145, CLOTH, chest),
            ((0, 0.005, 1.36), 0.235, 0.140, CLOTH, chest),
            ((0, 0.01, 1.44), 0.150, 0.110, CLOTH_DARK, chest),
            ((0, 0.01, 1.48), 0.085, 0.085, CLOTH_DARK, chest)], sides=12)
    b.box((0, -0.135, 1.01), (0.07, 0.03, 0.07), GOLD, hips)
    b.box((0.15, -0.09, 0.95), (0.09, 0.08, 0.11), LEATHER_DARK, hips)

    # Head, a little larger than life so the face reads at 60 pixels.
    b.tube([((0, 0.01, 1.44), 0.065, 0.065, SKIN, chest), ((0, 0.005, 1.54), 0.065, 0.065, SKIN, head)], sides=8)
    b.tube([((0, -0.045, 1.50), 0.050, 0.050, SKIN, head),
            ((0, -0.025, 1.54), 0.100, 0.105, SKIN, head),
            ((0, 0.000, 1.64), 0.128, 0.140, SKIN, head),
            ((0, 0.005, 1.74), 0.130, 0.145, SKIN, head),
            ((0, 0.010, 1.82), 0.095, 0.105, SKIN, head)], sides=12)
    b.box((0, -0.150, 1.635), (0.034, 0.05, 0.055), SKIN, head)
    for x in (-0.05, 0.05):
        b.box((x, -0.132, 1.672), (0.036, 0.022, 0.040), EYE, head)
        b.box((x, -0.136, 1.708), (0.060, 0.022, 0.018), HAIR, head)
    # Hair: a cap over the crown, long at the back, and a short beard.
    b.tube([((0, 0.080, 1.50), 0.105, 0.070, HAIR, head),
            ((0, 0.060, 1.60), 0.146, 0.105, HAIR, head),
            ((0, 0.045, 1.72), 0.154, 0.128, HAIR, head),
            ((0, 0.010, 1.745), 0.156, 0.166, HAIR, head),
            ((0, 0.005, 1.82), 0.128, 0.142, HAIR, head),
            ((0, 0.010, 1.88), 0.060, 0.070, HAIR, head)], sides=12)
    b.tube([((0, -0.080, 1.475), 0.035, 0.030, HAIR, head),
            ((0, -0.065, 1.525), 0.088, 0.080, HAIR, head),
            ((0, -0.040, 1.585), 0.120, 0.106, HAIR, head)], sides=10)

    for side in "RL":
        def m(v):
            return mirror(Vector(v), side)
        upper, fore, hand = {f"UpperArm.{side}": 1}, {f"Forearm.{side}": 1}, {f"Hand.{side}": 1}
        elbow = {f"UpperArm.{side}": 0.5, f"Forearm.{side}": 0.5}
        thigh, shin, foot = {f"Thigh.{side}": 1}, {f"Shin.{side}": 1}, {f"Foot.{side}": 1}
        knee = {f"Thigh.{side}": 0.5, f"Shin.{side}": 0.5}

        b.ball(m(SHOULDER + Vector((0.02, 0, 0.0))), (0.092, 0.092, 0.085), CLOTH, upper, sides=8)
        b.tube([(m(SHOULDER), 0.080, 0.080, CLOTH, upper),
                (m(SHOULDER.lerp(ELBOW, 0.75)), 0.074, 0.074, CLOTH, upper),
                (m(ELBOW), 0.068, 0.068, CLOTH, elbow),
                (m(ELBOW.lerp(WRIST, 0.30)), 0.066, 0.066, LEATHER, fore),
                (m(WRIST), 0.056, 0.056, LEATHER, fore)], sides=8)
        b.ball(m(PALM + Vector((0, 0, 0.01))), (0.058, 0.066, 0.076), SKIN, hand, sides=8, rows=5)

        b.tube([(m(HIP + Vector((0, 0, 0.02))), 0.108, 0.115, TROUSERS, thigh),
                (m(HIP.lerp(KNEE, 0.6)), 0.092, 0.098, TROUSERS, thigh),
                (m(KNEE), 0.078, 0.082, TROUSERS, knee),
                (m(KNEE.lerp(ANKLE, 0.2)), 0.092, 0.094, LEATHER_DARK, shin),
                (m(KNEE.lerp(ANKLE, 0.3)), 0.084, 0.088, LEATHER, shin),
                (m(ANKLE), 0.068, 0.074, LEATHER, shin)], sides=8)
        b.tube([(m((ANKLE.x, -0.045, 0.0)), 0.074, 0.160, LEATHER_DARK, foot),
                (m((ANKLE.x, -0.045, 0.03)), 0.076, 0.160, LEATHER, foot),
                (m((ANKLE.x, -0.010, 0.11)), 0.066, 0.095, LEATHER, foot)], sides=10)
    return b.finish(material, rig)


def build_chest_armour(material, rig):
    """A steel breastplate with shoulder plates and a short mail skirt."""
    b = Builder("ChestPlate")
    chest, hips = {"Chest": 1}, {"Hips": 1}
    waist = {"Chest": 0.5, "Hips": 0.5}
    b.tube([((0, 0.01, 0.80), 0.232, 0.182, STEEL_DARK, hips),
            ((0, 0.01, 0.94), 0.200, 0.155, STEEL_DARK, hips),
            ((0, 0, 1.00), 0.190, 0.145, LEATHER, hips),
            ((0, 0, 1.055), 0.188, 0.144, STEEL, waist),
            ((0, -0.01, 1.22), 0.238, 0.176, STEEL, chest),
            ((0, 0.000, 1.35), 0.250, 0.160, STEEL, chest),
            ((0, 0.01, 1.44), 0.165, 0.125, GOLD, chest),
            ((0, 0.01, 1.47), 0.125, 0.115, GOLD, chest)], sides=12)
    b.box((0, -0.178, 1.24), (0.030, 0.03, 0.26), GOLD, chest)
    b.box((0, -0.150, 1.03), (0.08, 0.03, 0.08), GOLD, hips)
    for side in "RL":
        upper = {f"UpperArm.{side}": 1}
        s = mirror(SHOULDER, side)
        b.ball((s.x * 1.05, s.y, s.z + 0.005), (0.128, 0.128, 0.115), STEEL, upper, sides=10, rows=4, start=0.42)
        b.tube([((s.x * 1.10, s.y, s.z - 0.10), 0.112, 0.112, GOLD, upper),
                ((s.x * 1.08, s.y, s.z - 0.07), 0.122, 0.122, STEEL, upper),
                ((s.x * 1.06, s.y, s.z - 0.01), 0.122, 0.122, STEEL, upper)], sides=10)
    return b.finish(material, rig)


def build_sword(material):
    """The blade points up; the origin is where the hand holds it."""
    b = Builder("Sword")
    none = {}
    # The blade is wide along Y and drawn thicker than a real one, so it stays visible.
    b.tube([((0, 0, 0.10), 0.018, 0.052, STEEL, none),
            ((0, 0, 0.66), 0.016, 0.044, STEEL, none),
            ((0, 0, 0.82), 0.004, 0.006, STEEL, none)], sides=4)
    b.box((0, 0, 0.085), (0.05, 0.27, 0.045), GOLD, none)
    b.tube([((0, 0, -0.10), 0.022, 0.024, LEATHER_DARK, none), ((0, 0, 0.07), 0.022, 0.024, LEATHER_DARK, none)], sides=6)
    b.ball((0, 0, -0.13), (0.038, 0.038, 0.038), GOLD, none, sides=6, rows=4)
    return b.finish(material, smooth_angle=30)


def build_tent(material):
    """A round pavilion with striped walls and an open front."""
    b = Builder("Tent")
    none, sides = {}, 16
    wall, eave, top = 1.75, 1.95, 3.75
    r_floor, r_wall, r_eave = 2.05, 1.95, 2.25

    def around(i, radius, z):
        a = math.tau * i / sides - math.pi / 2
        return b.vert((math.cos(a) * radius, math.sin(a) * radius, z), none)

    for i in range(sides):
        color = CANVAS if (i // 1) % 2 else CANVAS_DARK
        if i not in (0, sides - 1):
            b.face((around(i, r_floor, 0), around(i + 1, r_floor, 0), around(i + 1, r_wall, wall), around(i, r_wall, wall)), color)
        # The roof sags a little between the ridge and the edge.
        rings = [(r_eave, eave - 0.16), (1.45, 2.42), (0.75, 3.00), (0.10, top)]
        for (r0, z0), (r1, z1) in zip(rings, rings[1:]):
            b.face((around(i, r0, z0), around(i + 1, r0, z0), around(i + 1, r1, z1), around(i, r1, z1)), color)
        # Hanging scallops along the edge.
        a, c = around(i, r_eave, eave - 0.16), around(i + 1, r_eave, eave - 0.16)
        middle = around(i + 0.5, r_eave + 0.02, eave - 0.46)
        b.face((a, middle, c), LEATHER if i % 2 else CANVAS_DARK)
    # Dark interior behind the opening, and the two door flaps tied to the sides.
    b.box((0, -0.55, 0.88), (1.55, 0.05, 1.76), INSIDE, none)
    for x in (-1, 1):
        b.tube([((x * 0.80, -1.86, 0.0), 0.16, 0.09, CANVAS, none),
                ((x * 0.83, -1.86, 0.85), 0.09, 0.07, LEATHER, none),
                ((x * 0.83, -1.86, 0.95), 0.09, 0.07, CANVAS, none),
                ((x * 0.70, -1.84, 1.75), 0.20, 0.09, CANVAS, none)], sides=8)
    b.tube([((0, 0, top - 0.1), 0.05, 0.05, WOOD, none), ((0, 0, top + 0.55), 0.04, 0.04, WOOD, none)], sides=6)
    b.ball((0, 0, top + 0.05), (0.12, 0.12, 0.12), GOLD, none, sides=8, rows=5)
    red = (0.62, 0.14, 0.13, 1)
    for y in (-0.03, 0.03):
        p = [b.vert(v, none) for v in ((0.03, y, top + 0.52), (0.03, y, top + 0.20), (0.75, y, top + 0.32))]
        b.face(p if y < 0 else reversed(p), red)
    # Guy ropes' pegs and poles beside the door.
    for x in (-1, 1):
        b.tube([((x * 1.0, -2.05, 0), 0.045, 0.045, WOOD, none), ((x * 1.0, -2.05, 1.9), 0.045, 0.045, WOOD, none)], sides=6)
    return b.finish(material, smooth_angle=25)


# ---- Animation -------------------------------------------------------------

def pose(rig, frame, turns, lift=0.0):
    """turns: bone -> degrees around the character's X, Y and Z axes, in that order.

    -X swings a limb forward, +X bends a knee. +Z turns to the character's left.
    """
    for bone in rig.pose.bones:
        value = turns.get(bone.name, (0, 0, 0))
        order = value[3] if len(value) > 3 else "XYZ"
        turn = Euler([math.radians(v) for v in value[:3]], order).to_matrix()
        rest = bone.bone.matrix_local.to_3x3()
        bone.rotation_mode = "QUATERNION"
        previous = bone.rotation_quaternion.copy()
        bone.rotation_quaternion = (rest.inverted() @ turn @ rest).to_quaternion()
        bone.rotation_quaternion.make_compatible(previous)
        bone.keyframe_insert("rotation_quaternion", frame=frame)
    hips = rig.pose.bones["Hips"]
    hips.location = hips.bone.matrix_local.to_3x3().inverted() @ Vector((0, 0, lift))
    hips.keyframe_insert("location", frame=frame)


# Sword held low and out to the side, so it shows from every direction. Left arm relaxed.
READY = {"upper": (6, 4, 0), "fore": (-34, 0, 0), "hand": (12, 0, -48)}
ARMS = {"UpperArm.R": READY["upper"], "Forearm.R": READY["fore"], "Hand.R": READY["hand"],
        "UpperArm.L": (5, -3, 0), "Forearm.L": (-26, 0, 0)}


def with_arms(**changes):
    result = dict(ARMS)
    result.update({name.replace("_", "."): value for name, value in changes.items()})
    return result


def animate_idle(rig):
    stance = {"Thigh_L": (-8, -5, 0), "Shin_L": (10, 0, 0), "Thigh_R": (6, 5, 0), "Shin_R": (8, 0, 0), "Foot_L": (-2, 0, 0), "Foot_R": (-12, 0, 0)}
    for frame, breath in ((1, 0), (24, 1), (48, 0)):
        pose(rig, frame, with_arms(Chest=(2 + 2 * breath, 0, 0), Head=(-2 * breath, 0, 0),
                                   UpperArm_R=(6 - 3 * breath, 4 + 2 * breath, 0),
                                   UpperArm_L=(5 - 3 * breath, -3 - 2 * breath, 0), **stance), lift=-0.012 - 0.012 * breath)
    return 1, 48


def animate_walk(rig):
    # One step in four key poses: contact, down, passing, up. The other step mirrors it.
    step = [  # front thigh, shin, foot, back thigh, shin, foot, lift
        (-32, 6, -8, 26, 18, 10, -0.045),
        (-24, 22, 2, 14, 52, 14, -0.060),
        (-4, 8, -2, -14, 62, 6, -0.010),
        (14, 6, -4, -34, 34, -6, 0.000)]
    length = 24
    for i in range(9):
        ft, fs, ff, bt, bs, bf, lift = step[i % 4]
        front, back = ("L", "R") if (i // 4) % 2 == 0 else ("R", "L")
        swing = math.cos(math.pi * i / 4)  # 1 when the left leg is in front
        pose(rig, 1 + i * length // 8, with_arms(
            **{f"Thigh_{front}": (ft, 0, 0), f"Shin_{front}": (fs, 0, 0), f"Foot_{front}": (ff, 0, 0),
               f"Thigh_{back}": (bt, 0, 0), f"Shin_{back}": (bs, 0, 0), f"Foot_{back}": (bf, 0, 0)},
            Hips=(4, 0, -6 * swing), Chest=(5, 0, 14 * swing), Head=(-6, 0, -8 * swing),
            UpperArm_R=(-22 * swing, 4, 0), Forearm_R=(-36 - 8 * swing, 0, 0),
            UpperArm_L=(34 * swing, -4, 0), Forearm_L=(-38 + 12 * swing, 0, 0)), lift=lift)
    return 1, 1 + length


def animate_attack(rig, keys):
    """keys: frame, body twist, lean, right upper arm, forearm, hand, lift. The first and last are the ready pose."""
    legs = {"Thigh_L": (-26, -4, 0), "Shin_L": (24, 0, 0), "Thigh_R": (20, 6, 0), "Shin_R": (12, 0, 0), "Foot_R": (-24, 0, 0)}
    last = keys[-1][0]
    for frame, twist, lean, upper, fore, hand, lift in keys:
        moving = {} if frame in (1, last) else legs
        pose(rig, frame, with_arms(Hips=(lean / 3, 0, twist * 0.3), Chest=(lean * 2 / 3, 0, twist * 0.7), Head=(-lean / 2, 0, -twist * 0.7),
                                   UpperArm_R=upper, Forearm_R=fore, Hand_R=hand,
                                   UpperArm_L=(14, -28, 0), Forearm_L=(-60, 0, 0), **moving), lift=lift)
    return 1, last


FLAT = (72, 90, 0, "YXZ")  # Blade in line with the arm, its edge leading a sideways cut.


def ready(frame):
    return (frame, 0, 12, READY["upper"], READY["fore"], READY["hand"], 0)


def animate_swing(rig):
    """A sideways cut from the right."""
    return animate_attack(rig, [
        ready(1),
        (6, -48, 12, (-72, 0, -78), (-62, 0, 0), (20, 90, 0, "YXZ"), -0.03),
        (8, -40, 12, (-80, 0, -66), (-40, 0, 0), FLAT, -0.04),
        (10, 5, 12, (-82, 0, -14), (-8, 0, 0), FLAT, -0.06),
        (12, 42, 12, (-78, 0, 36), (-10, 0, 0), FLAT, -0.06),
        (15, 54, 12, (-66, 0, 52), (-30, 0, 0), FLAT, -0.05),
        ready(22)])


def animate_chop(rig):
    """A heavy cut from above the head."""
    return animate_attack(rig, [
        ready(1),
        (7, -22, -10, (-150, 0, -8), (-58, 0, 0), (24, 0, 0), 0.0),
        (9, -18, -6, (-146, 0, -6), (-44, 0, 0), (40, 0, 0), -0.01),
        (11, 4, 16, (-104, 0, 4), (-14, 0, 0), (68, 0, 0), -0.05),
        (13, 16, 32, (-58, 0, 12), (-8, 0, 0), (66, 0, 0), -0.09),
        (17, 16, 30, (-46, 0, 14), (-16, 0, 0), (56, 0, 0), -0.08),
        ready(25)])


def animate_backhand(rig):
    """A quick cut from the left, back across the body."""
    return animate_attack(rig, [
        ready(1),
        (5, 46, 12, (-64, 0, 58), (-72, 0, 0), (40, 90, 0, "YXZ"), -0.03),
        (7, 40, 12, (-74, 0, 48), (-46, 0, 0), FLAT, -0.04),
        (9, 4, 12, (-80, 0, 4), (-10, 0, 0), FLAT, -0.05),
        (11, -34, 10, (-76, 0, -44), (-6, 0, 0), FLAT, -0.05),
        (14, -44, 8, (-62, 0, -60), (-20, 0, 0), FLAT, -0.04),
        ready(20)])


def add_action(rig, name, animate):
    rig.animation_data_create()
    rig.animation_data.action = bpy.data.actions.new(name)
    start, end = animate(rig)
    action = rig.animation_data.action
    action.use_fake_user = True
    action.use_frame_range = True
    action.frame_start, action.frame_end = start, end
    track = rig.animation_data.nla_tracks.new()
    track.name = name
    track.strips.new(name, start, action)
    track.mute = True
    rig.animation_data.action = None


def export(objects, path, **options):
    bpy.ops.object.select_all(action="DESELECT")
    for obj in objects:
        obj.select_set(True)
    bpy.ops.export_scene.gltf(filepath=path, export_format="GLB", use_selection=True, export_yup=True,
                              export_vertex_color="ACTIVE", export_all_vertex_colors=False, **options)
    print("EXPORTED", os.path.basename(path), os.path.getsize(path) // 1024, "KB",
          sum(len(o.data.loop_triangles) or len(o.data.polygons) for o in objects if o.type == "MESH"), "faces")


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.render.fps = FPS
    material = bpy.data.materials.new("Toon")
    rig = build_armature()
    parts = [build_body(material, rig), build_chest_armour(material, rig)]
    for name, animate in (("Idle", animate_idle), ("Walk", animate_walk), ("SwordSwing", animate_swing),
                          ("SwordChop", animate_chop), ("SwordBackhand", animate_backhand)):
        add_action(rig, name, animate)
    sword, tent = build_sword(material), build_tent(material)
    for track in rig.animation_data.nla_tracks:
        track.mute = False
    export([rig] + parts, os.path.join(MODELS, "Characters", "Human.glb"), export_animations=True,
           export_animation_mode="NLA_TRACKS", export_force_sampling=True, export_optimize_animation_size=True)
    export([sword], os.path.join(MODELS, "Weapons", "Sword.glb"), export_animations=False)
    export([tent], os.path.join(HERE, "Tent.glb"), export_animations=False)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, "LookTest.blend"), compress=True)


main()
