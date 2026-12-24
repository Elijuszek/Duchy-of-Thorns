"""Builds the characters, their armour and weapons, and exports them as GLB files.

    blender --background --factory-startup --python ArtSource/build_characters.py

Every part is a separate mesh on one shared skeleton. The game merges the parts a character wears into
one mesh (CharacterMeshes.cs), so parts of a slot replace each other instead of being worn on top.

Shapes are made from rings of vertices, and colours are vertex colours, so every model has one shared
material. Vertex alpha says what a colour is for:
    1     a fixed colour
    0.9   metal, a fixed colour that shines
    0.75  a fixed colour, on a part of a bow that moves with the string
    0.5   hair, multiplied by the hair colour
    0.25  skin, multiplied by the skin colour
    0     cloth, which takes the team colour
Characters face -Y in Blender, which is +Z in Godot.
"""
import math
import os
import sys

import bpy
from mathutils import Euler, Matrix, Quaternion, Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from rose import petals

HERE = os.path.dirname(os.path.abspath(__file__))
MODELS = os.path.join(os.path.dirname(HERE), "Models")
FPS = 30

SKIN = (1, 1, 1, 0.25)
SKIN_DARK = (0.80, 0.74, 0.74, 0.25)
HAIR = (1, 1, 1, 0.5)
HAIR_DARK = (0.72, 0.72, 0.72, 0.5)
EYE = (0.07, 0.05, 0.06, 1)
CLOTH = (0.78, 0.78, 0.78, 0)
CLOTH_DARK = (0.50, 0.50, 0.50, 0)
LINEN = (0.74, 0.67, 0.53, 1)
LINEN_DARK = (0.55, 0.48, 0.37, 1)
TROUSERS = (0.33, 0.27, 0.22, 1)
LEATHER = (0.36, 0.20, 0.11, 1)
LEATHER_LIGHT = (0.50, 0.31, 0.17, 1)
LEATHER_DARK = (0.22, 0.12, 0.08, 1)
MAIL = (0.44, 0.47, 0.53, 1)
MAIL_DARK = (0.29, 0.32, 0.38, 1)
STEEL = (0.60, 0.65, 0.72, 0.9)
STEEL_LIGHT = (0.78, 0.82, 0.87, 0.9)
STEEL_DARK = (0.36, 0.40, 0.48, 0.9)
IRON = (0.42, 0.43, 0.46, 0.9)
GOLD = (0.88, 0.62, 0.20, 0.9)
GOLD_LIGHT = (1.0, 0.76, 0.16, 1)
WOOD = (0.44, 0.28, 0.16, 1)
WOOD_DARK = (0.29, 0.18, 0.11, 1)
FEATHER = (0.86, 0.84, 0.78, 1)
FIRE = (1.0, 0.52, 0.14, 1)
FIRE_LIGHT = (1.0, 0.84, 0.36, 1)
FROST = (0.45, 0.80, 0.95, 1)

# Where the string of a bow is, behind the hand.
STRING = 0.15


class Builder:
    """Collects vertices, faces, colours and bone weights for one mesh."""

    def __init__(self, name):
        self.name, self.verts, self.faces, self.colors, self.weights = name, [], [], [], []
        # Vertices that move with the string of a bow, whatever the colour of their face.
        self.string = []
        # Colours to use in place of others, for another quality of the same piece.
        self.palette = {}
        # More sides for what is round, in a picture from close by.
        self.roundness = 1

    def vert(self, position, weights):
        self.verts.append(Vector(position))
        self.weights.append(weights)
        return len(self.verts) - 1

    def face(self, indices, color):
        self.faces.append(tuple(indices))
        self.colors.append(self.palette.get(color, color))

    def tube(self, rings, sides=10, caps=(True, True), frame=None, square=1.0):
        """rings: (centre, radius x, radius y, colour up to the next ring, bone weights).
        The weights can also be a function of the place of each vertex."""
        sides *= self.roundness if sides > 5 else 1
        across, along = frame or (Vector((1, 0, 0)), Vector((0, 1, 0)))
        rows = []
        for centre, rx, ry, _, weights in rings:
            row = []
            for i in range(sides):
                a = math.tau * (i + 0.5) / sides
                c, s = math.cos(a), math.sin(a)
                c = math.copysign(abs(c) ** square, c)
                s = math.copysign(abs(s) ** square, s)
                place = Vector(centre) + across * (c * rx) + along * (s * ry)
                row.append(self.vert(place, weights(place) if callable(weights) else weights))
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
        rows *= self.roundness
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
                pulled = mesh.loops[loop].vertex_index in self.string
                layer.data[loop].color = (*color[:3], 0.75) if pulled else color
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
        if side == "L":
            # The string of a bow, with the arrow on it. Scaled away while no arrow is held.
            string = bone("String", grip.head + Vector((0, STRING, 0)), grip.head + Vector((0, STRING - 0.1, 0)), "Grip.L")
            string.align_roll((0, 0, 1))
        bone(f"Thigh.{side}", mirror(HIP, side), mirror(KNEE, side), "Hips")
        bone(f"Shin.{side}", mirror(KNEE, side), mirror(ANKLE, side), f"Thigh.{side}")
        bone(f"Foot.{side}", mirror(ANKLE, side), mirror(ANKLE, side) + Vector((0, -0.16, -0.06)), f"Shin.{side}")
    bpy.ops.object.mode_set(mode="OBJECT")
    return rig


def bones(side):
    """The weights of the arm and leg of one side."""
    return {
        "upper": {f"UpperArm.{side}": 1}, "fore": {f"Forearm.{side}": 1}, "hand": {f"Hand.{side}": 1},
        "elbow": {f"UpperArm.{side}": 0.5, f"Forearm.{side}": 0.5},
        "thigh": {f"Thigh.{side}": 1}, "shin": {f"Shin.{side}": 1}, "foot": {f"Foot.{side}": 1},
        "knee": {f"Thigh.{side}": 0.5, f"Shin.{side}": 0.5},
        "skirt": {"Hips": 0.55, f"Thigh.{side}": 0.45}}


CHEST, HIPS, HEAD, WAIST = {"Chest": 1}, {"Hips": 1}, {"Head": 1}, {"Chest": 0.5, "Hips": 0.5}


def step(low, high, value):
    """0 below low, 1 above high, and smooth between them. low may be the higher one."""
    t = min(max((value - low) / (high - low), 0), 1)
    return t * t * (3 - 2 * t)


def skirt(place):
    """What hangs from the belt goes with the leg under it, more the lower it is. So no leg comes through."""
    swing, right = step(0.97, 0.80, place.z), step(0.05, -0.05, place.x)
    weights = {"Hips": 1 - swing, "Thigh.R": swing * right, "Thigh.L": swing * (1 - right)}
    return {bone: weight for bone, weight in weights.items() if weight > 0.01}


def mantle(place):
    """What lies over the shoulders lifts with the arms."""
    lift = 0.65 * step(0.13, 0.27, abs(place.x))
    return {"Chest": 1 - lift, f"UpperArm.{'R' if place.x < 0 else 'L'}": lift} if lift > 0.01 else CHEST


# ---- The body ---------------------------------------------------------------

def face(b):
    """Neck and head, a little larger than life so the face reads at 60 pixels."""
    b.tube([((0, 0.01, 1.42), 0.068, 0.068, SKIN_DARK, CHEST), ((0, 0.005, 1.54), 0.065, 0.065, SKIN_DARK, HEAD)], sides=8)
    b.tube([((0, -0.045, 1.50), 0.050, 0.050, SKIN, HEAD),
            ((0, -0.025, 1.54), 0.100, 0.105, SKIN, HEAD),
            ((0, 0.000, 1.64), 0.128, 0.140, SKIN, HEAD),
            ((0, 0.005, 1.74), 0.130, 0.145, SKIN, HEAD),
            ((0, 0.010, 1.82), 0.095, 0.105, SKIN, HEAD),
            ((0, 0.010, 1.85), 0.045, 0.050, SKIN, HEAD)], sides=12)
    b.box((0, -0.150, 1.635), (0.034, 0.05, 0.055), SKIN, HEAD)
    b.box((0, -0.128, 1.572), (0.060, 0.022, 0.014), SKIN_DARK, HEAD)
    for x in (-0.05, 0.05):
        b.box((x, -0.132, 1.672), (0.036, 0.022, 0.040), EYE, HEAD)
        b.box((x, -0.136, 1.708), (0.060, 0.022, 0.018), HAIR_DARK, HEAD)
    for x in (-0.132, 0.132):
        b.box((x, 0.0, 1.665), (0.025, 0.045, 0.065), SKIN, HEAD)


def hair_crown(b, low):
    """A cap of hair over the crown, reaching down to a height at the back."""
    b.tube([((0, 0.070, low), 0.120, 0.080, HAIR_DARK, HEAD),
            ((0, 0.055, max(low + 0.05, 1.63)), 0.148, 0.112, HAIR, HEAD),
            ((0, 0.045, 1.72), 0.154, 0.128, HAIR, HEAD),
            ((0, 0.010, 1.745), 0.156, 0.166, HAIR, HEAD),
            ((0, 0.005, 1.82), 0.128, 0.142, HAIR, HEAD),
            ((0, 0.010, 1.88), 0.060, 0.070, HAIR, HEAD)], sides=12)


def hair_short(b):
    hair_crown(b, 1.60)


def hair_cropped(b):
    b.tube([((0, 0.055, 1.66), 0.136, 0.098, HAIR_DARK, HEAD),
            ((0, 0.012, 1.755), 0.138, 0.146, HAIR, HEAD),
            ((0, 0.010, 1.82), 0.106, 0.116, HAIR, HEAD),
            ((0, 0.010, 1.86), 0.050, 0.055, HAIR, HEAD)], sides=12)


def hair_long(b):
    hair_crown(b, 1.52)
    b.tube([((0, 0.120, 1.30), 0.095, 0.035, HAIR_DARK, {"Head": 0.4, "Chest": 0.6}),
            ((0, 0.115, 1.42), 0.135, 0.050, HAIR, {"Head": 0.7, "Chest": 0.3}),
            ((0, 0.085, 1.60), 0.145, 0.085, HAIR, HEAD)], sides=10)
    for x in (-0.135, 0.135):
        b.tube([((x * 0.95, 0.0, 1.44), 0.026, 0.050, HAIR_DARK, HEAD), ((x, 0.0, 1.72), 0.032, 0.070, HAIR, HEAD)], sides=6)


def hair_tied(b):
    hair_crown(b, 1.64)
    b.ball((0, 0.195, 1.735), (0.050, 0.050, 0.050), HAIR, HEAD, sides=8, rows=5)
    b.tube([((0, 0.215, 1.46), 0.018, 0.018, HAIR_DARK, HEAD),
            ((0, 0.225, 1.62), 0.042, 0.036, HAIR, HEAD),
            ((0, 0.215, 1.72), 0.032, 0.030, HAIR, HEAD)], sides=8)


def beard_short(b):
    b.tube([((0, -0.080, 1.475), 0.035, 0.030, HAIR_DARK, HEAD),
            ((0, -0.065, 1.525), 0.088, 0.080, HAIR, HEAD),
            ((0, -0.040, 1.585), 0.120, 0.106, HAIR, HEAD)], sides=10)


def beard_full(b):
    b.tube([((0, -0.135, 1.33), 0.022, 0.018, HAIR_DARK, HEAD),
            ((0, -0.120, 1.42), 0.072, 0.045, HAIR, HEAD),
            ((0, -0.070, 1.52), 0.105, 0.088, HAIR, HEAD),
            ((0, -0.040, 1.60), 0.128, 0.112, HAIR, HEAD)], sides=10)
    moustache(b)


def moustache(b):
    for x in (-1, 1):
        b.box((0.032 * x, -0.152, 1.592), (0.066, 0.026, 0.024), HAIR, HEAD, Euler((0, 0.35 * x, 0)).to_matrix())


# ---- Clothes and armour -----------------------------------------------------

def sleeves(b, color, size=1.0, shoulder=True):
    """Upper arms, which belong to what is worn on the chest."""
    for side in "RL":
        w = bones(side)
        if shoulder:
            b.ball(mirror(SHOULDER + Vector((0.02, 0, 0)), side), (0.092 * size, 0.092 * size, 0.085 * size), color, w["upper"], sides=8)
        b.tube([(mirror(SHOULDER, side), 0.080 * size, 0.080 * size, color, w["upper"]),
                (mirror(SHOULDER.lerp(ELBOW, 0.75), side), 0.074 * size, 0.074 * size, color, w["upper"]),
                (mirror(ELBOW, side), 0.071 * size, 0.071 * size, color, w["elbow"]),
                (mirror(ELBOW.lerp(WRIST, 0.16), side), 0.069, 0.069, color, w["fore"])], sides=8)


def forearms(b, cuff, sleeve, palm, cuff_size=1.0):
    for side in "RL":
        w = bones(side)
        # Thin where the sleeve is around it.
        b.tube([(mirror(ELBOW, side), 0.050, 0.050, sleeve, w["elbow"]),
                (mirror(ELBOW.lerp(WRIST, 0.16), side), 0.056, 0.056, sleeve, w["fore"]),
                (mirror(ELBOW.lerp(WRIST, 0.30), side), 0.066 * cuff_size, 0.066 * cuff_size, cuff, w["fore"]),
                (mirror(WRIST, side), 0.057 * cuff_size, 0.057 * cuff_size, cuff, w["fore"])], sides=8)
        b.ball(mirror(PALM + Vector((0, 0, 0.01)), side), (0.058, 0.066, 0.076), palm, w["hand"], sides=8, rows=5)


def trousers(b, color, knee, size=1.0):
    """Thin at the top, where a skirt is always over them."""
    b.tube([((0, 0.01, 0.80), 0.150, 0.100, color, skirt), ((0, 0.01, 0.98), 0.150, 0.105, color, HIPS)], sides=10)
    for side in "RL":
        w = bones(side)
        b.tube([(mirror(HIP + Vector((0.015, 0, 0.01)), side), 0.070, 0.080, color, w["thigh"]),
                (mirror(HIP.lerp(KNEE, 0.30), side), 0.090 * size, 0.098 * size, color, w["thigh"]),
                (mirror(HIP.lerp(KNEE, 0.6), side), 0.091 * size, 0.097 * size, color, w["thigh"]),
                (mirror(KNEE, side), 0.078 * size, 0.082 * size, knee, w["knee"]),
                (mirror(KNEE.lerp(ANKLE, 0.35), side), 0.076, 0.080, color, w["shin"]),
                (mirror(KNEE.lerp(ANKLE, 0.75), side), 0.062, 0.066, color, w["shin"])], sides=8)


def boots(b, top, leather, sole, rim, size=1.0):
    """top: how far up the shin they reach, from 0 at the knee to 1 at the ankle."""
    for side in "RL":
        w = bones(side)
        b.tube([(mirror(KNEE.lerp(ANKLE, top), side), 0.092 * size, 0.094 * size, rim, w["shin"]),
                (mirror(KNEE.lerp(ANKLE, top + 0.10), side), 0.084 * size, 0.088 * size, leather, w["shin"]),
                (mirror(ANKLE, side), 0.068 * size, 0.074 * size, leather, w["shin"])], sides=8)
        x = mirror(ANKLE, side).x
        b.tube([((x, -0.045, 0.0), 0.074 * size, 0.160, sole, w["foot"]),
                ((x, -0.045, 0.03), 0.076 * size, 0.160, leather, w["foot"]),
                ((x, -0.010, 0.11), 0.066 * size, 0.095, leather, w["foot"])], sides=10)


# Half the width and depth of a skirt at some heights.
SKIRT = [(0.60, 0.262, 0.215), (0.72, 0.250, 0.198), (0.84, 0.228, 0.172), (0.91, 0.198, 0.147), (0.95, 0.174, 0.128), (0.98, 0.158, 0.114)]


def skirt_size(z, size=1.0):
    for (low, *a), (high, *c) in zip(SKIRT, SKIRT[1:]):
        if z <= high:
            t = (z - low) / (high - low)
            return tuple((u + (v - u) * t) * size for u, v in zip(a, c))
    return tuple(v * size for v in SKIRT[-1][1:])


def skirt_rings(heights, colors, size=1.0):
    return [((0, 0.01 * step(0.98, 0.90, z), z), *skirt_size(z, size), color, skirt) for z, color in zip(heights, colors)]


def torso(b, main, collar, belt, cloth, edge, size=1.0, low=0.72, buckle=GOLD):
    """low: how far down the skirt reaches. None for no skirt."""
    if low:
        between = [z for z in (0.78, 0.84, 0.91, 0.95) if z > low + 0.05]
        b.tube(skirt_rings([low, low + 0.04, *between, 0.98], [edge] + [cloth] * 6, size), sides=16)
    b.tube([((0, 0, 0.950), 0.186 * size, 0.140 * size, belt, HIPS), ((0, 0, 1.025), 0.184 * size, 0.138 * size, belt, HIPS)], sides=16)
    b.tube([((0, 0, 1.00), 0.170 * size, 0.126 * size, main, HIPS),
            ((0, 0, 1.035), 0.170 * size, 0.126 * size, main, WAIST),
            ((0, 0, 1.22), 0.215 * size, 0.145 * size, main, CHEST),
            ((0, 0.005, 1.36), 0.235 * size, 0.140 * size, main, CHEST),
            ((0, 0.01, 1.44), 0.150, 0.110, collar, CHEST),
            ((0, 0.01, 1.48), 0.085, 0.085, collar, CHEST)], sides=12)
    b.box((0, -0.144 * size, 0.99), (0.07, 0.03, 0.07), buckle, HIPS)


def pouch(b):
    b.box((0.145, -0.125, 0.945), (0.085, 0.07, 0.10), LEATHER_DARK, HIPS)


def tabard(b, size, low):
    """A strip of team cloth over armour, front and back, bent around what is under it."""
    body = [(0.96, 0.186, 0.140), (1.03, 0.184, 0.138), (1.06, 0.180, 0.130), (1.22, 0.215, 0.145), (1.34, 0.232, 0.141), (1.39, 0.200, 0.128)]
    rows = [(z, *skirt_size(z), skirt, 0.013) for z in (low, 0.70, 0.78, 0.84, 0.91)]
    rows += [(z, rx, ry, WAIST if z == 1.06 else CHEST if z > 1.06 else HIPS, 0.006 if z > 1.3 else 0.011) for z, rx, ry in body]
    for side in (-1, 1):
        made = []
        for z, rx, ry, weights, gap in rows:
            half, line = 0.088, []
            for x in (-half, -0.045, 0, 0.045, half):
                place = Vector((x, side * (ry * size * math.sqrt(1 - (x / (rx * size)) ** 2) + gap) + 0.01 * step(0.98, 0.90, z), z))
                line.append(b.vert(place, weights(place) if callable(weights) else weights))
            made.append(line)
        for i, (lower, upper) in enumerate(zip(made, made[1:])):
            for k in range(4):
                quad = (lower[k], lower[k + 1], upper[k + 1], upper[k])
                b.face(quad if side < 0 else reversed(quad), CLOTH_DARK if i == 0 else CLOTH)


def surcoat(b):
    """A sleeveless coat of the team colour, worn over any armour, so it is wider than all of them. The belt keeps it close."""
    b.tube(skirt_rings([0.62, 0.66, 0.72, 0.78, 0.84, 0.91, 0.95, 0.98], [CLOTH_DARK] + [CLOTH] * 7, 1.16), sides=16, caps=(False, False))
    b.tube([((0, 0, 0.955), 0.208, 0.160, LEATHER_DARK, HIPS), ((0, 0, 1.020), 0.206, 0.158, LEATHER_DARK, HIPS)], sides=16)
    b.tube([((0, 0, 1.00), 0.196, 0.152, CLOTH, HIPS),
            ((0, 0, 1.055), 0.200, 0.154, CLOTH, WAIST),
            ((0, -0.006, 1.22), 0.250, 0.186, CLOTH, CHEST),
            ((0, 0.002, 1.35), 0.258, 0.170, CLOTH, CHEST),
            ((0, 0.01, 1.425), 0.190, 0.142, CLOTH_DARK, CHEST),
            ((0, 0.01, 1.450), 0.160, 0.126, CLOTH_DARK, CHEST)], sides=14, caps=(False, False))
    b.box((0, -0.162, 0.988), (0.07, 0.03, 0.07), GOLD, HIPS)


def plain_chest(b):
    torso(b, CLOTH, CLOTH_DARK, LEATHER, CLOTH, CLOTH_DARK)
    sleeves(b, CLOTH)
    pouch(b)


def plain_gloves(b):
    forearms(b, SKIN, SKIN, SKIN, 0.92)


def plain_legs(b):
    trousers(b, TROUSERS, TROUSERS)


def plain_boots(b):
    boots(b, 0.55, LEATHER_LIGHT, LEATHER_DARK, LEATHER)


def leather_head(b):
    """A stitched leather cap with a rim and ear flaps."""
    b.tube([((0, 0.065, 1.55), 0.135, 0.095, LEATHER_DARK, HEAD),
            ((0, 0.050, 1.64), 0.156, 0.118, LEATHER, HEAD),
            ((0, 0.008, 1.740), 0.166, 0.176, LEATHER_LIGHT, HEAD),
            ((0, 0.008, 1.765), 0.158, 0.168, LEATHER, HEAD),
            ((0, 0.008, 1.84), 0.120, 0.132, LEATHER, HEAD),
            ((0, 0.010, 1.90), 0.045, 0.050, LEATHER_DARK, HEAD)], sides=12)
    for x in (-0.142, 0.142):
        b.box((x, -0.005, 1.645), (0.030, 0.095, 0.15), LEATHER, HEAD)


def leather_shoulders(b):
    for side in "RL":
        w, s = bones(side)["upper"], mirror(SHOULDER, side)
        b.ball((s.x * 1.04, s.y, s.z + 0.012), (0.118, 0.118, 0.100), LEATHER_LIGHT, w, sides=9, rows=4, start=0.45)
        b.tube([((s.x * 1.10, s.y, s.z - 0.09), 0.100, 0.104, LEATHER_DARK, w),
                ((s.x * 1.08, s.y, s.z - 0.065), 0.110, 0.112, LEATHER, w),
                ((s.x * 1.05, s.y, s.z + 0.005), 0.114, 0.114, LEATHER, w)], sides=9)


def leather_chest(b):
    """A laced jerkin over a shirt of the team colour."""
    torso(b, LEATHER, LEATHER_DARK, LEATHER_DARK, CLOTH, CLOTH_DARK, 1.06)
    b.tube(skirt_rings([0.81, 0.84, 0.91, 0.95, 0.98], [LEATHER_DARK, LEATHER, LEATHER, LEATHER, LEATHER], 1.06 * 1.05), sides=16, caps=(False, False))
    sleeves(b, CLOTH)
    for z in (1.12, 1.20, 1.28):
        b.box((0, -0.158, z), (0.075, 0.022, 0.018), LINEN, CHEST)
    pouch(b)


def leather_gloves(b):
    forearms(b, LEATHER, CLOTH, LEATHER_LIGHT, 1.10)


def leather_legs(b):
    trousers(b, TROUSERS, LEATHER, 1.03)


def leather_boots(b):
    boots(b, 0.20, LEATHER, LEATHER_DARK, LEATHER_LIGHT)


def mail_head(b):
    """A mail coif under an iron cap with a nose guard."""
    b.tube([((0, 0.020, 1.40), 0.150, 0.135, MAIL_DARK, CHEST),
            ((0, 0.035, 1.47), 0.118, 0.112, MAIL, HEAD),
            ((0, 0.040, 1.56), 0.142, 0.118, MAIL, HEAD),
            ((0, 0.045, 1.74), 0.156, 0.130, MAIL, HEAD)], sides=12)
    b.tube([((0, 0.006, 1.725), 0.166, 0.176, STEEL_DARK, HEAD),
            ((0, 0.006, 1.760), 0.162, 0.172, STEEL, HEAD),
            ((0, 0.006, 1.85), 0.118, 0.130, STEEL, HEAD),
            ((0, 0.008, 1.94), 0.022, 0.024, STEEL_LIGHT, HEAD)], sides=12)
    b.box((0, -0.176, 1.680), (0.028, 0.022, 0.12), STEEL_DARK, HEAD)


def mail_shoulders(b):
    """A mail mantle with small iron caps."""
    b.tube([((0, 0.01, 1.30), 0.292, 0.202, MAIL_DARK, mantle),
            ((0, 0.01, 1.33), 0.288, 0.198, MAIL, mantle),
            ((0, 0.01, 1.43), 0.222, 0.166, MAIL, mantle),
            ((0, 0.01, 1.48), 0.105, 0.100, MAIL_DARK, CHEST)], sides=14, caps=(False, True))
    for side in "RL":
        s = mirror(SHOULDER, side)
        b.ball((s.x * 1.06, s.y, s.z + 0.01), (0.120, 0.118, 0.100), IRON, bones(side)["upper"], sides=9, rows=4, start=0.45)


def mail_chest(b):
    """A long mail shirt with a tabard."""
    torso(b, MAIL, MAIL_DARK, LEATHER, MAIL, MAIL_DARK, 1.08, low=0.66)
    sleeves(b, MAIL, 1.06)
    tabard(b, 1.08, 0.62)


def mail_gloves(b):
    forearms(b, LEATHER, MAIL, MAIL_DARK, 1.12)


def mail_legs(b):
    trousers(b, MAIL, MAIL_DARK, 1.02)


def mail_boots(b):
    boots(b, 0.25, LEATHER_DARK, LEATHER_DARK, LEATHER)
    for side in "RL":
        w, x = bones(side), mirror(ANKLE, side).x
        b.box((mirror(KNEE.lerp(ANKLE, 0.55), side) + Vector((0, -0.080, 0))), (0.075, 0.028, 0.20), IRON, w["shin"])
        b.ball((x, -0.150, 0.03), (0.076, 0.070, 0.055), IRON, w["foot"], sides=8, rows=4, start=0.4)


def plate_head(b):
    """A closed helmet with a slit, breaths and a plume of the team colour."""
    b.tube([((0, 0.000, 1.45), 0.120, 0.120, GOLD, HEAD),
            ((0, 0.000, 1.48), 0.128, 0.132, STEEL_DARK, HEAD),
            ((0, 0.000, 1.56), 0.158, 0.168, STEEL, HEAD),
            ((0, 0.000, 1.74), 0.168, 0.178, STEEL, HEAD),
            ((0, 0.005, 1.85), 0.128, 0.138, STEEL_LIGHT, HEAD),
            ((0, 0.010, 1.92), 0.040, 0.050, STEEL_LIGHT, HEAD)], sides=12)
    b.box((0, -0.172, 1.682), (0.200, 0.030, 0.026), EYE, HEAD)
    b.box((0, -0.182, 1.62), (0.024, 0.030, 0.20), GOLD, HEAD)
    for x in (-0.062, 0.062):
        for z in (1.56, 1.60):
            b.box((x, -0.166, z), (0.045, 0.026, 0.012), STEEL_DARK, HEAD)
    b.tube([((0, 0.020, 1.89), 0.020, 0.030, CLOTH_DARK, HEAD),
            ((0, 0.040, 1.98), 0.034, 0.066, CLOTH, HEAD),
            ((0, 0.115, 2.00), 0.036, 0.060, CLOTH, HEAD),
            ((0, 0.200, 1.90), 0.026, 0.040, CLOTH, HEAD),
            ((0, 0.235, 1.76), 0.008, 0.012, CLOTH_DARK, HEAD)], sides=8)


def plate_shoulders(b):
    for side in "RL":
        w, s = bones(side)["upper"], mirror(SHOULDER, side)
        b.ball((s.x * 1.05, s.y, s.z + 0.010), (0.140, 0.138, 0.125), STEEL, w, sides=10, rows=4, start=0.42)
        b.tube([((s.x * 1.13, s.y, s.z - 0.13), 0.104, 0.108, GOLD, w),
                ((s.x * 1.12, s.y, s.z - 0.105), 0.112, 0.114, STEEL_DARK, w),
                ((s.x * 1.10, s.y, s.z - 0.06), 0.126, 0.126, STEEL, w),
                ((s.x * 1.07, s.y, s.z + 0.00), 0.132, 0.132, STEEL, w)], sides=10)


def plate_chest(b):
    """A breastplate with a ridge, over mail sleeves and a skirt of plates and cloth."""
    torso(b, MAIL_DARK, MAIL_DARK, LEATHER, CLOTH, CLOTH_DARK, 1.0, low=0.64)
    b.tube(skirt_rings([0.78, 0.84, 0.91, 0.95, 0.98], [STEEL_DARK, STEEL, STEEL_DARK, STEEL_DARK, STEEL_DARK], 1.07), sides=16, caps=(False, False))
    b.tube([((0, 0, 0.95), 0.197, 0.150, LEATHER, HIPS),
            ((0, 0, 1.055), 0.188, 0.144, STEEL, WAIST),
            ((0, -0.01, 1.22), 0.238, 0.176, STEEL, CHEST),
            ((0, 0.000, 1.35), 0.250, 0.160, STEEL, CHEST),
            ((0, 0.01, 1.44), 0.165, 0.125, GOLD, CHEST),
            ((0, 0.01, 1.47), 0.125, 0.115, GOLD, CHEST)], sides=12)
    sleeves(b, MAIL_DARK)
    b.box((0, -0.178, 1.24), (0.030, 0.03, 0.26), GOLD, CHEST)
    b.box((0, -0.150, 1.03), (0.08, 0.03, 0.08), GOLD, HIPS)


def plate_gloves(b):
    forearms(b, STEEL, MAIL_DARK, STEEL_DARK, 1.18)
    for side in "RL":
        w = bones(side)
        b.ball(mirror(ELBOW, side), (0.084, 0.088, 0.078), STEEL, w["elbow"], sides=8, rows=5)
        b.tube([(mirror(ELBOW.lerp(WRIST, 0.88), side), 0.072, 0.076, STEEL, w["fore"]),
                (mirror(ELBOW.lerp(WRIST, 1.02), side), 0.086, 0.090, GOLD, w["fore"])], sides=8)


def plate_legs(b):
    trousers(b, MAIL_DARK, MAIL_DARK)
    for side in "RL":
        w = bones(side)
        b.tube([(mirror(HIP.lerp(KNEE, 0.34), side), 0.104, 0.112, STEEL, w["thigh"]),
                (mirror(HIP.lerp(KNEE, 0.80), side), 0.099, 0.106, STEEL_DARK, w["thigh"])], sides=8)
        b.ball(mirror(KNEE + Vector((0, -0.020, 0)), side), (0.094, 0.098, 0.082), STEEL_LIGHT, w["knee"], sides=8, rows=5)


def plate_boots(b):
    boots(b, 0.16, STEEL, STEEL_DARK, GOLD, 1.10)


def robe_head(b):
    """A deep hood. The face stays in its shadow."""
    b.tube([((0, 0.020, 1.38), 0.190, 0.155, CLOTH_DARK, CHEST),
            ((0, 0.040, 1.47), 0.142, 0.128, CLOTH, HEAD),
            ((0, 0.055, 1.60), 0.168, 0.128, CLOTH, HEAD),
            ((0, 0.040, 1.74), 0.174, 0.158, CLOTH, HEAD),
            ((0, 0.010, 1.765), 0.170, 0.194, CLOTH_DARK, HEAD),
            ((0, 0.010, 1.86), 0.120, 0.150, CLOTH, HEAD),
            ((0, 0.060, 1.95), 0.030, 0.045, CLOTH, HEAD)], sides=12)
    for x in (-1, 1):
        b.tube([((0.105 * x, -0.095, 1.46), 0.030, 0.045, CLOTH_DARK, HEAD),
                ((0.150 * x, -0.075, 1.62), 0.028, 0.070, CLOTH, HEAD),
                ((0.135 * x, -0.090, 1.78), 0.040, 0.080, CLOTH, HEAD)], sides=6)


def robe_chest(b):
    """A robe to the ankles with wide sleeves."""
    torso(b, CLOTH, CLOTH_DARK, GOLD, CLOTH, CLOTH, 1.03, low=None, buckle=LEATHER_DARK)
    def hem(place):
        """Like a skirt, and below the knee the back goes up with the heel."""
        weights = skirt(place)
        share = step(0.55, 0.30, place.z) * (0.45 + 0.30 * step(-0.10, 0.08, place.y))
        for side in "RL":
            thigh = weights.pop(f"Thigh.{side}", 0)
            weights[f"Thigh.{side}"], weights[f"Shin.{side}"] = thigh * (1 - share), thigh * share
        return {bone: weight for bone, weight in weights.items() if weight > 0.01}

    rings = [(0.12, 0.310, 0.300), (0.17, 0.304, 0.292), (0.30, 0.288, 0.268), (0.45, 0.272, 0.242), (0.60, 0.258, 0.216),
             (0.72, 0.246, 0.196), (0.84, 0.230, 0.174), (0.91, 0.203, 0.151), (0.95, 0.180, 0.132), (0.98, 0.162, 0.118)]
    b.tube([((0, 0.01 * step(0.98, 0.90, z), z), rx, ry, GOLD if z < 0.15 else CLOTH, hem) for z, rx, ry in rings], sides=18)
    sleeves(b, CLOTH, 1.05)
    for side in "RL":
        w = bones(side)
        b.tube([(mirror(ELBOW, side), 0.078, 0.078, CLOTH, w["elbow"]),
                (mirror(ELBOW.lerp(WRIST, 0.80), side), 0.108, 0.112, CLOTH_DARK, w["fore"]),
                (mirror(ELBOW.lerp(WRIST, 0.90), side), 0.112, 0.116, CLOTH_DARK, w["fore"])], sides=8)


def robe_hat(b):
    """A pointed hat with a wide brim and a bent tip."""
    b.tube([((0, 0.010, 1.755), 0.330, 0.335, CLOTH_DARK, HEAD),
            ((0, 0.010, 1.785), 0.322, 0.327, CLOTH, HEAD),
            ((0, 0.010, 1.800), 0.182, 0.192, GOLD, HEAD),
            ((0, 0.010, 1.845), 0.172, 0.182, CLOTH, HEAD),
            ((0, 0.030, 1.98), 0.118, 0.122, CLOTH, HEAD),
            ((0, 0.085, 2.12), 0.062, 0.064, CLOTH, HEAD),
            ((0.03, 0.165, 2.19), 0.014, 0.016, CLOTH_DARK, HEAD)], sides=14)
    b.tube([((0, 0.055, 1.55), 0.142, 0.100, CLOTH_DARK, HEAD), ((0, 0.040, 1.76), 0.164, 0.150, CLOTH_DARK, HEAD)], sides=12)
    b.box((0, -0.182, 1.825), (0.06, 0.03, 0.06), GOLD, HEAD)


def robe_shoulders(b):
    """A short cape around the shoulders."""
    b.tube([((0, 0.01, 1.24), 0.318, 0.218, GOLD, mantle),
            ((0, 0.01, 1.265), 0.314, 0.214, CLOTH_DARK, mantle),
            ((0, 0.01, 1.35), 0.284, 0.196, CLOTH_DARK, mantle),
            ((0, 0.01, 1.43), 0.224, 0.168, CLOTH_DARK, mantle),
            ((0, 0.01, 1.485), 0.108, 0.104, GOLD, CHEST)], sides=14, caps=(False, True))
    b.box((0, -0.158, 1.42), (0.055, 0.035, 0.055), GOLD, CHEST)


def robe_gloves(b):
    forearms(b, CLOTH_DARK, CLOTH, LEATHER_LIGHT, 1.0)


def robe_legs(b):
    trousers(b, CLOTH_DARK, CLOTH_DARK)


def robe_boots(b):
    boots(b, 0.30, CLOTH_DARK, LEATHER_DARK, GOLD)


def studded_chest(b):
    leather_chest(b)
    for z, half in ((1.16, 0.115), (1.24, 0.125), (1.32, 0.130)):
        for x in (-half, -half * 0.62, half * 0.62, half):
            b.ball((x, -0.142 if abs(x) > 0.1 else -0.156, z), (0.014, 0.014, 0.014), STEEL_LIGHT, CHEST, sides=5, rows=3)


def recoloured(build, palette):
    def inside(b):
        b.palette = palette
        build(b)
    return inside


def leathers(main, light, deep):
    # The hood of the same set is the one of the robe, in leather.
    return {LEATHER: main, LEATHER_LIGHT: light, LEATHER_DARK: deep}


def armour_set(name, builds, palette):
    return {name + slot: recoloured(build, palette) for slot, build in zip(("Head", "Shoulders", "Chest", "Gloves", "Legs", "Boots"), builds)}


HEAVY_MAIL = (mail_head, mail_shoulders, mail_chest, mail_gloves, mail_legs, mail_boots)
HEAVY_PLATE = (plate_head, plate_shoulders, plate_chest, plate_gloves, plate_legs, plate_boots)
LIGHT = (leather_head, leather_shoulders, studded_chest, leather_gloves, leather_legs, leather_boots)
ROBE = (robe_head, robe_shoulders, robe_chest, robe_gloves, robe_legs, robe_boots)
HAT = (robe_hat, *ROBE[1:])


def hooded(palette):
    """The head of a leather set as a hood. Its cloth is leather, while the rest keeps the team colour."""
    return recoloured(robe_head, {CLOTH: palette[LEATHER], CLOTH_DARK: palette[LEATHER_DARK]})


SCOUT = leathers((0.24, 0.31, 0.17, 1), (0.42, 0.47, 0.27, 1), (0.14, 0.18, 0.10, 1))
HUNTER = leathers((0.34, 0.14, 0.10, 1), (0.78, 0.54, 0.22, 1), (0.20, 0.08, 0.07, 1))
SHADOW = leathers((0.15, 0.14, 0.21, 1), (0.66, 0.70, 0.80, 1), (0.08, 0.07, 0.12, 1))
RUST = {MAIL: (0.45, 0.33, 0.25, 1), MAIL_DARK: (0.31, 0.21, 0.15, 1), STEEL: (0.50, 0.38, 0.29, 1), STEEL_DARK: (0.34, 0.24, 0.18, 1),
        STEEL_LIGHT: (0.60, 0.48, 0.38, 1), IRON: (0.44, 0.32, 0.24, 1), GOLD: (0.36, 0.26, 0.19, 1)}
DULL = {MAIL: (0.35, 0.36, 0.40, 1), MAIL_DARK: (0.23, 0.24, 0.28, 1), STEEL: (0.44, 0.46, 0.50, 0.9), STEEL_LIGHT: (0.58, 0.60, 0.64, 0.9),
        STEEL_DARK: (0.28, 0.30, 0.34, 0.9), IRON: (0.36, 0.37, 0.41, 0.9), GOLD: (0.44, 0.46, 0.50, 0.9)}
SOLDIER = {GOLD: (0.50, 0.31, 0.17, 1), STEEL: (0.52, 0.55, 0.60, 0.9), STEEL_LIGHT: (0.66, 0.69, 0.74, 0.9)}
# The five qualities of each line of armour. Leather, Mail and Plate are among them with their own colours.
SETS = {
    **armour_set("Rusty", HEAVY_MAIL, RUST), **armour_set("Iron", HEAVY_MAIL, DULL), **armour_set("Steel", HEAVY_PLATE, SOLDIER),
    **armour_set("Studded", LIGHT, leathers((0.29, 0.18, 0.13, 1), (0.46, 0.33, 0.23, 1), (0.17, 0.10, 0.08, 1))),
    **armour_set("Scout", LIGHT, SCOUT), **armour_set("Hunter", LIGHT, HUNTER), **armour_set("Shadow", LIGHT, SHADOW),
    "ScoutHead": hooded(SCOUT), "HunterHead": hooded(HUNTER), "ShadowHead": hooded(SHADOW),
    **armour_set("Novice", ROBE, {GOLD: LINEN_DARK, CLOTH_DARK: LINEN_DARK}),
    **armour_set("Adept", ROBE, {GOLD: LEATHER_LIGHT}),
    **armour_set("Mystic", HAT, {GOLD: STEEL_LIGHT}),
    **armour_set("Sorcerer", HAT, {CLOTH_DARK: (0.20, 0.10, 0.30, 1)}),
    **armour_set("Archmage", HAT, {CLOTH_DARK: (0.80, 0.77, 0.70, 1)}),
}

PARTS = {
    "Face": face,
    "HairShort": hair_short, "HairCropped": hair_cropped, "HairLong": hair_long, "HairTied": hair_tied,
    "BeardShort": beard_short, "BeardFull": beard_full, "BeardMoustache": moustache,
    "PlainChest": plain_chest, "PlainGloves": plain_gloves, "PlainLegs": plain_legs, "PlainBoots": plain_boots,
    "LeatherHead": leather_head, "LeatherShoulders": leather_shoulders, "LeatherChest": leather_chest,
    "LeatherGloves": leather_gloves, "LeatherLegs": leather_legs, "LeatherBoots": leather_boots,
    "MailHead": mail_head, "MailShoulders": mail_shoulders, "MailChest": mail_chest,
    "MailGloves": mail_gloves, "MailLegs": mail_legs, "MailBoots": mail_boots,
    "PlateHead": plate_head, "PlateShoulders": plate_shoulders, "PlateChest": plate_chest,
    "PlateGloves": plate_gloves, "PlateLegs": plate_legs, "PlateBoots": plate_boots,
    "RobeHead": robe_head, "RobeChest": robe_chest,
    # Over the armour of the footmen, and the robe of the enemy's best, with gold that shows on their black at night too.
    "Surcoat": surcoat, "EliteHead": recoloured(robe_head, {CLOTH_DARK: GOLD_LIGHT}),
    "EliteShoulders": recoloured(robe_shoulders, {CLOTH_DARK: CLOTH, GOLD: GOLD_LIGHT}), "EliteChest": recoloured(robe_chest, {GOLD: GOLD_LIGHT}),
    **SETS,
}


# ---- Weapons ----------------------------------------------------------------
# Built in the space of the grip bone, with the origin in the hand: Z is the direction of the blade,
# the shaft or a flying arrow, and Y is the way its edge points. All are thicker than real ones, so they stay visible.

NONE = {}


def pole(b, low, high, color, radius=0.022):
    b.tube([((0, 0, low), radius, radius, color, NONE), ((0, 0, high), radius, radius, color, NONE)], sides=6)


def wrapped(b, low, high, light, dark, radius, turns):
    """A grip with a strap around it."""
    rings = []
    for k in range(turns):
        z, step_ = low + (high - low) * k / turns, (high - low) / turns
        rings += [((0, 0, z), radius * 0.90, radius * 0.90, dark, NONE), ((0, 0, z + step_ * 0.22), radius * 1.06, radius * 1.06, light, NONE), ((0, 0, z + step_ * 0.80), radius * 1.06, radius * 1.06, dark, NONE)]
    b.tube([*rings, ((0, 0, high), radius * 0.90, radius * 0.90, dark, NONE)], sides=8)


def bent(b, points, size, color, sides=6):
    """A bar through points (x, y, z). size: a number, or one for each point."""
    way = (Vector(points[-1]) - Vector(points[0])).normalized()
    side = way.cross(Vector((1, 0, 0))).normalized()
    sizes = size if isinstance(size, (list, tuple)) else [size] * len(points)
    b.tube([(point, r, r, color, NONE) for point, r in zip(points, sizes)], sides, frame=(Vector((1, 0, 0)), side))


def thorn(b, base, tip, size, color):
    base, tip = Vector(base), Vector(tip)
    way = (tip - base).normalized()
    side = way.cross(Vector((1, 0, 0))).normalized()
    b.tube([(base, size, size, color, NONE), (tip, size * 0.08, size * 0.08, color, NONE)], sides=5, frame=(Vector((1, 0, 0)), side))


def gem(b, centre, size, color, metal=None):
    """A stone on both sides of a weapon, in a setting."""
    if metal:
        b.ball(centre, (size * 0.95, size * 1.35, size * 1.35), metal, NONE, sides=8, rows=4)
    b.ball(centre, (size * 1.35, size, size), color, NONE, sides=6, rows=4)


def small_rose(b, centre, size, petal, deep, sides=(-1, 1)):
    """A rose on both sides of a weapon, or on the front of a shield. Its petals are dark at the stem."""
    x, y, z = centre
    across, along = 4, 2
    for side in sides:
        for _, where in petals():
            points = [where(i / across, j / along) for j in range(along + 1) for i in range(across + 1)]
            row = [b.vert((x + side * size * (0.2 + up), y + u * size * 1.25, z + v * size * 1.25), NONE) for u, v, up in points]
            for j in range(along):
                for i in range(across):
                    k = j * (across + 1) + i
                    corners = (row[k], row[k + 1], row[k + across + 2], row[k + across + 1])
                    b.face(corners if side > 0 else corners[::-1], petal if j else deep)
        b.ball((x + side * size * 0.3, y, z), (size * 0.35, size * 0.5, size * 0.5), deep, NONE, sides=6, rows=4)


def blade(b, sections, flat, edge, groove, groove_to):
    """sections: (z, half the width, half the thickness), to the tip. A groove runs along the middle, up to a height."""
    rows = []
    for z, w, t in sections:
        deep, narrow = (0.45, 0.24) if z <= groove_to else (1.12, 0.10)
        half = [(0, 1.0), (t, 0.62), (t * deep, narrow), (t * deep, -narrow), (t, -0.62), (0, -1.0)]
        points = [(x, y * w) for x, y in half] + [(-x, y * w) for x, y in half[4:0:-1]]
        rows.append([b.vert((x, y, z), NONE) for x, y in points])
    colors = (edge, flat, groove, flat, edge)
    colors += colors
    for lower, upper, section in zip(rows, rows[1:], sections):
        for i, color in enumerate(colors):
            j = (i + 1) % 10
            b.face((lower[i], lower[j], upper[j], upper[i]), flat if color is groove and section[0] >= groove_to else color)
    b.face(reversed(rows[0]), flat)
    b.face(rows[-1], edge)


def sword(b, length, width, colors, guard, bow_=0.0, stone=None, thorns=False, turns=5):
    """colors: flat, edge, groove, guard, ends of the guard, light and dark side of the strap. bow_: how far the guard bends to the blade."""
    flat, edge, groove, hilt, ends, strap, strap_dark = colors
    tip = length - width * 2.6
    blade(b, [(0.09, width * 0.92, 0.017), (0.16, width, 0.018), (tip * 0.72, width * 0.90, 0.017), (tip, width * 0.80, 0.015), (length - width * 0.8, width * 0.42, 0.010), (length, 0.004, 0.003)],
          flat, edge, groove, tip * 0.72)
    half = guard / 2
    points = [(0, y * half, 0.085 + bow_ * abs(y) ** 1.6) for y in (-1, -0.66, -0.25, 0, 0.25, 0.66, 1)]
    bent(b, points, [0.018, 0.021, 0.027, 0.032, 0.027, 0.021, 0.018], hilt)
    for y in (-half, half):
        b.ball((0, y, 0.085 + bow_), (0.028, 0.030, 0.030), ends, NONE, sides=8, rows=5)
    wrapped(b, -0.105, 0.065, strap, strap_dark, 0.022, turns)
    b.tube([((0, 0, -0.112), 0.026, 0.026, hilt, NONE), ((0, 0, -0.100), 0.026, 0.026, hilt, NONE)], sides=8)
    b.ball((0, 0, -0.138), (0.032, 0.042, 0.042), ends, NONE, sides=10, rows=6)
    if stone:
        gem(b, (0, 0, -0.138), 0.024, stone)
        gem(b, (0, 0, 0.090), 0.022, stone, ends)
    if thorns:
        for k, z in enumerate((0.24, 0.36, 0.48, 0.60)):
            for way in (-1, 1):
                y = way * width * (0.98 - 0.05 * k)
                thorn(b, (0, y * 0.9, z - 0.012), (0, y + way * 0.034, z + 0.030), 0.013, edge)


def spear(b, colors, long=0.28, width=0.058, wings=0.0, pennant=False, barbs=False, rose=None):
    """colors: flat, edge, groove, collar, wood, strap."""
    flat, edge, groove, collar, shaft, strap = colors
    pole(b, -0.62, 0.98, shaft)
    b.tube([((0, 0, -0.68), 0.006, 0.006, collar, NONE), ((0, 0, -0.60), 0.026, 0.026, collar, NONE), ((0, 0, -0.55), 0.026, 0.026, collar, NONE)], sides=6)
    wrapped(b, -0.10, 0.12, strap, LEATHER_DARK, 0.025, 5)
    wrapped(b, 0.78, 0.90, strap, LEATHER_DARK, 0.026, 3)
    b.tube([((0, 0, 0.90), 0.030, 0.030, collar, NONE), ((0, 0, 0.925), 0.033, 0.033, collar, NONE), ((0, 0, 0.94), 0.026, 0.026, flat, NONE), ((0, 0, 1.02), 0.020, 0.022, flat, NONE)], sides=8)
    low = 1.00
    blade(b, [(low, 0.018, 0.014), (low + long * 0.20, width * 0.86, 0.018), (low + long * 0.34, width, 0.018), (low + long * 0.62, width * 0.70, 0.015), (low + long * 0.88, width * 0.26, 0.009), (low + long, 0.004, 0.003)],
          flat, edge, groove, low - 1)
    for way in (-1, 1):
        if wings:
            bent(b, [(0, way * 0.015, 0.955), (0, way * wings * 0.55, 0.962), (0, way * wings, 1.005), (0, way * wings * 0.98, 1.045)], [0.017, 0.017, 0.013, 0.003], collar)
        if barbs:
            for z in (low + long * 0.36, low + long * 0.60):
                thorn(b, (0, way * width * 0.70, z), (0, way * (width + 0.030), z - 0.045), 0.013, edge)
    if rose:
        small_rose(b, (0, 0, 0.955), 0.042, *rose)
    if pennant:
        for x in (0.004, -0.004):
            points = [b.vert((x, y, z), NONE) for y, z in ((-0.024, 0.90), (-0.024, 0.72), (-0.17, 0.70), (-0.12, 0.775), (-0.20, 0.84))]
            b.face(points if x > 0 else reversed(points), CLOTH)


def axe_head(b, points, inner, colors, length, way, thick=0.024):
    """points: the cutting edge as (Y, Z) below the end of the handle, from the top; inner: where the grinding starts."""
    flat, edge, groove = colors
    socket = [(0.018, length - 0.045), (0.018, length - 0.165)]
    for x in (1, -1):
        top, bottom = [b.vert((x * thick, y * way, z), NONE) for y, z in socket]
        cut = [b.vert((x * 0.002, y * way, length + z), NONE) for y, z in points]
        ground = [b.vert((x * thick * 0.55, y * way, length + z), NONE) for y, z in inner]
        turned = x * way > 0
        b.face([top, bottom, *reversed(ground)] if turned else [*ground, bottom, top], flat)
        for i in range(len(points) - 1):
            quad = (ground[i], ground[i + 1], cut[i + 1], cut[i])
            b.face(quad if turned else reversed(quad), edge)
    # The narrow sides between the two faces.
    for (y0, z0), (y1, z1), (y2, z2) in ((socket[0], (inner[0][0], length + inner[0][1]), (points[0][0], length + points[0][1])), (socket[1], (inner[-1][0], length + inner[-1][1]), (points[-1][0], length + points[-1][1]))):
        a = [b.vert((x, y0 * way, z0), NONE) for x in (thick, -thick)]
        c = [b.vert((x, y1 * way, z1), NONE) for x in (thick * 0.55, -thick * 0.55)]
        d = [b.vert((x, y2 * way, z2), NONE) for x in (0.002, -0.002)]
        b.face((a[0], c[0], c[1], a[1]), groove)
        b.face((c[0], d[0], d[1], c[1]), edge)


CRESCENT = [(0.165, 0.075), (0.215, 0.030), (0.240, -0.035), (0.243, -0.105), (0.222, -0.175), (0.180, -0.235)]
CRESCENT_IN = [(0.140, 0.035), (0.178, 0.005), (0.198, -0.045), (0.200, -0.100), (0.184, -0.155), (0.152, -0.198)]


def axe(b, colors, length, edge_line, inner, double=False, spike=0.0, stone=None, barbs=False, rose=None):
    """colors: flat, edge, groove, socket, wood, strap."""
    flat, edge, groove, socket, shaft, strap = colors
    b.tube([((0, 0, -0.16), 0.021, 0.026, shaft, NONE), ((0, 0, 0.10), 0.020, 0.024, shaft, NONE), ((0, 0, length - 0.10), 0.021, 0.026, shaft, NONE), ((0, 0, length + 0.01), 0.020, 0.024, shaft, NONE)], sides=8)
    wrapped(b, -0.10, 0.12, strap, LEATHER_DARK, 0.026, 6)
    b.ball((0, 0, -0.17), (0.028, 0.032, 0.026), socket, NONE, sides=8, rows=4)
    b.tube([((0, 0, length - 0.19), 0.030, 0.036, socket, NONE), ((0, 0, length - 0.17), 0.034, 0.042, socket, NONE), ((0, 0, length - 0.04), 0.034, 0.042, socket, NONE), ((0, 0, length - 0.02), 0.030, 0.036, socket, NONE)], sides=8)
    for way in ((1, -1) if double else (1,)):
        axe_head(b, edge_line, inner, (flat, edge, groove), length, way)
        if barbs:
            for y, z, up in ((0.09, -0.005, 1), (0.10, -0.185, -1)):
                thorn(b, (0, way * y, length + z), (0, way * (y + 0.012), length + z + up * 0.060), 0.015, edge)
    if not double:
        b.box((0, -0.060, length - 0.105), (0.044, 0.060, 0.062), flat, NONE)
        b.box((0, -0.094, length - 0.105), (0.054, 0.018, 0.074), edge, NONE)
    if spike:
        b.tube([((0, 0, length - 0.02), 0.020, 0.024, flat, NONE), ((0, 0, length + spike * 0.35), 0.018, 0.022, edge, NONE), ((0, 0, length + spike), 0.002, 0.003, edge, NONE)], sides=4)
    if stone:
        gem(b, (0, 0, length - 0.105), 0.030, stone, socket)
    if rose:
        small_rose(b, (0, 0, length - 0.105), 0.050, *rose)


def moving(color):
    return (*color[:3], 0.75)


def bow(b, height, wood, light, metal, strap, curl=0.0, thorns=False, bands=0):
    """The limbs go up and down along Y. The string and the arrow move with the String bone. curl: how far the ends bend forward."""
    curve = [(0.00, 0.0), (0.14, 0.014), (0.30, 0.022), (0.46, 0.002), (0.62, -0.035), (0.76, -0.078), (0.88, -0.115), (0.95, -0.132 + curl * 0.3), (1.02, -STRING + 0.015 + curl)]
    frame = (Vector((1, 0, 0)), Vector((0, 0, 1)))
    for way in (1, -1):
        rings = [((0, way * share * height, z), 0.027 - 0.015 * share, 0.031 - 0.017 * share, light if i % 2 and i > 1 else wood, NONE) for i, (share, z) in enumerate(curve)]
        b.tube(rings, sides=6, frame=frame)
        # The ends are of horn or metal, with the notch for the string.
        b.ball((0, way * height * 0.98, -STRING + 0.022), (0.020, 0.030, 0.020), metal, NONE, sides=6, rows=4)
        for k in range(bands):
            share = (0.26, 0.52, 0.72)[k]
            z = (0.019, -0.012, -0.066)[k]
            b.tube([((0, way * (share * height - 0.012), z), 0.030 - 0.013 * share, 0.036 - 0.015 * share, metal, NONE), ((0, way * (share * height + 0.012), z), 0.030 - 0.013 * share, 0.036 - 0.015 * share, metal, NONE)], sides=6, frame=frame)
        if thorns:
            for share, z in ((0.24, 0.02), (0.38, 0.012), (0.54, -0.016), (0.70, -0.060)):
                thorn(b, (0, way * share * height, z + 0.012), (0, way * (share * height + 0.030), z + 0.062), 0.013, metal)
        tip = (0, way * height * 0.98, -STRING + 0.02)
        for x in (-0.014, 0.014):
            middle = b.vert((x, 0, -STRING), NONE)
            a, c = b.vert((x, tip[1], tip[2]), NONE), b.vert((-x, tip[1], tip[2]), NONE)
            b.face((middle, a, c), LINEN)
            b.string += [middle]
    grip = []
    for k in range(7):
        grip.append(((0, -0.075 + k * 0.025, 0.004), 0.031 if k % 2 else 0.028, 0.036 if k % 2 else 0.032, strap if k % 2 else LEATHER_DARK, NONE))
    b.tube(grip, sides=8, frame=frame)
    for y in (-0.082, 0.082):
        b.tube([((0, y - 0.008, 0.006), 0.034, 0.039, metal, NONE), ((0, y + 0.008, 0.006), 0.034, 0.039, metal, NONE)], sides=8, frame=frame)
    b.tube([((0, 0, -STRING), 0.010, 0.010, moving(WOOD), NONE), ((0, 0, 0.56), 0.010, 0.010, moving(WOOD), NONE)], sides=4)
    b.tube([((0, 0, 0.55), 0.026, 0.026, moving(STEEL), NONE), ((0, 0, 0.64), 0.002, 0.002, moving(STEEL), NONE)], sides=4)
    b.box((0, 0, -STRING + 0.06), (0.008, 0.065, 0.10), moving(FEATHER), NONE)
    b.box((0, 0, -STRING + 0.06), (0.065, 0.008, 0.10), moving(FEATHER), NONE)


def staff(b, metal, strap, wood=WOOD_DARK, light=WOOD):
    """The shaft of a staff, a little crooked. What is on top is made by the others."""
    b.tube([((0.004, 0.006, -0.80), 0.020, 0.020, wood, NONE), ((0, -0.006, -0.45), 0.024, 0.024, light, NONE), ((0.004, 0.004, -0.41), 0.029, 0.029, wood, NONE), ((0, 0.004, -0.36), 0.024, 0.024, wood, NONE),
            ((0, 0, 0.0), 0.024, 0.024, wood, NONE), ((0, 0.006, 0.34), 0.026, 0.026, light, NONE), ((0, 0, 0.38), 0.031, 0.031, wood, NONE), ((0, 0, 0.43), 0.026, 0.026, wood, NONE), ((0, 0, 0.62), 0.028, 0.028, wood, NONE)], sides=7)
    wrapped(b, -0.12, 0.14, strap, LEATHER_DARK, 0.028, 6)
    b.tube([((0, 0, -0.84), 0.014, 0.014, metal, NONE), ((0, 0, -0.78), 0.027, 0.027, metal, NONE), ((0, 0, -0.72), 0.027, 0.027, metal, NONE)], sides=7)


def socket(b, metal, trim):
    b.tube([((0, 0, 0.55), 0.032, 0.032, metal, NONE), ((0, 0, 0.58), 0.040, 0.040, trim, NONE), ((0, 0, 0.60), 0.034, 0.034, metal, NONE), ((0, 0, 0.66), 0.050, 0.050, trim, NONE), ((0, 0, 0.68), 0.050, 0.050, trim, NONE)], sides=8)


def claws(b, metal, count=4, reach=0.108, top=0.90):
    for k in range(count):
        c, s = math.cos(math.tau * (k + 0.5) / count), math.sin(math.tau * (k + 0.5) / count)
        b.tube([((c * 0.040, s * 0.040, 0.64), 0.014, 0.014, metal, NONE), ((c * reach * 0.88, s * reach * 0.88, 0.70), 0.013, 0.013, metal, NONE),
                ((c * reach, s * reach, 0.78), 0.012, 0.012, metal, NONE), ((c * reach * 0.62, s * reach * 0.62, top), 0.003, 0.003, metal, NONE)], sides=5)


def crystal(b, base, tip, size, color, light):
    base, tip = Vector(base), Vector(tip)
    way = (tip - base).normalized()
    side = way.cross(Vector((0.3, 1, 0))).normalized()
    b.tube([(base, size * 0.55, size * 0.55, color, NONE), (base.lerp(tip, 0.55), size, size, light, NONE), (tip, size * 0.05, size * 0.05, light, NONE)], sides=5, frame=(side, way.cross(side)))


def wooden_staff(b):
    """A crook grown out of the wood, with a leaf left on it."""
    staff(b, IRON, LEATHER)
    points = [(0.00, 0.60), (0.055, 0.68), (0.095, 0.76), (0.085, 0.85), (0.02, 0.90), (-0.055, 0.875), (-0.075, 0.80), (-0.035, 0.75)]
    b.tube([((0, y, z), 0.030 - 0.0026 * i, 0.030 - 0.0026 * i, WOOD if i % 2 else WOOD_DARK, NONE) for i, (y, z) in enumerate(points)], sides=7)
    for y, z, up in ((0.10, 0.80, 0.05), (0.03, 0.66, 0.02)):
        b.ball((0, y + 0.025, z + up), (0.008, 0.022, 0.034), GREEN, NONE, sides=6, rows=4)


def emerald_staff(b):
    staff(b, IRON, LEATHER)
    socket(b, IRON, STEEL)
    claws(b, STEEL)
    b.tube([((0, 0, 0.67), 0.030, 0.030, GREEN, NONE), ((0, 0, 0.73), 0.074, 0.074, GREEN_LIGHT, NONE), ((0, 0, 0.80), 0.074, 0.074, GREEN, NONE), ((0, 0, 0.88), 0.010, 0.010, GREEN_LIGHT, NONE)], sides=5)


def frost_staff(b):
    staff(b, STEEL, LINEN_DARK, (0.36, 0.38, 0.46, 1), (0.52, 0.55, 0.64, 1))
    socket(b, STEEL, STEEL_LIGHT)
    crystal(b, (0, 0, 0.66), (0, 0, 1.02), 0.050, FROST, FROST_LIGHT)
    for k in range(5):
        c, s = math.cos(math.tau * k / 5), math.sin(math.tau * k / 5)
        crystal(b, (c * 0.02, s * 0.02, 0.66), (c * 0.13, s * 0.13, 0.84 + 0.03 * (k % 2)), 0.030, FROST, FROST_LIGHT)


def fire_staff(b):
    """A small iron basket in gold with a fire in it."""
    staff(b, GOLD, LEATHER, (0.24, 0.10, 0.08, 1), (0.36, 0.16, 0.10, 1))
    socket(b, GOLD, GOLD)
    b.tube([((0, 0, 0.67), 0.045, 0.045, GOLD, NONE), ((0, 0, 0.72), 0.088, 0.088, IRON, NONE), ((0, 0, 0.745), 0.094, 0.094, GOLD, NONE), ((0, 0, 0.765), 0.094, 0.094, GOLD, NONE)], sides=9)
    for k in range(4):
        c, s = math.cos(math.tau * k / 4), math.sin(math.tau * k / 4)
        thorn(b, (c * 0.090, s * 0.090, 0.75), (c * 0.105, s * 0.105, 0.86), 0.013, GOLD)
        b.tube([((c * 0.040, s * 0.040, 0.75), 0.036, 0.036, FIRE, NONE), ((c * 0.052, s * 0.052, 0.82), 0.026, 0.026, FIRE, NONE), ((c * 0.034, s * 0.034, 0.91), 0.002, 0.002, FIRE_LIGHT, NONE)], sides=6)
    b.tube([((0, 0, 0.75), 0.055, 0.055, FIRE, NONE), ((0.008, 0, 0.84), 0.046, 0.046, FIRE_LIGHT, NONE), ((-0.006, 0.010, 0.94), 0.022, 0.022, FIRE_LIGHT, NONE), ((0.006, 0, 1.03), 0.002, 0.002, FIRE_LIGHT, NONE)], sides=7)


def thorn_staff(b):
    """Two stems around each other that hold a stone, with a rose."""
    staff(b, GOLD, LEATHER_DARK, STEM, STEM_LIGHT)
    for turn in (0, math.pi):
        points = []
        for k in range(26):
            t = k / 25
            a, size = turn + t * math.tau * 1.5, 0.034 + (0.080 * math.sin(math.pi * (t - 0.45) / 0.55) if t > 0.45 else 0)
            points.append(Vector((math.cos(a) * size, math.sin(a) * size, 0.24 + 0.72 * t)))
        b.tube([(p, 0.015 * (1 - 0.4 * k / 25), 0.015 * (1 - 0.4 * k / 25), STEM_LIGHT if k % 2 else STEM, NONE) for k, p in enumerate(points)], sides=5)
        for k in range(3, 24, 4):
            out = Vector((points[k].x, points[k].y, 0)).normalized()
            thorn(b, points[k], points[k] + out * 0.040 + Vector((0, 0, 0.018)), 0.010, STEM_LIGHT)
    crystal(b, (0, 0, 0.66), (0, 0, 0.93), 0.058, VIOLET, VIOLET_LIGHT)
    small_rose(b, (0, 0, 0.60), 0.050, ROSE, ROSE_DEEP)


def shield(b, outline, thickness, rim, field, studs=None):
    """The front is on the -X side, away from the arm. outline: points around the edge as (Y, Z). field: a colour for each part of the front."""
    front = lambda share: -0.050 - thickness * (1 - share ** 2) - 0.020 * (1 - share)
    count = len(outline)
    rows = [[b.vert((front(share) - (0.014 if share == 0.90 else 0), y * share, z * share), NONE) for y, z in outline] for share in (0.45, 0.86, 0.90, 1.0)]
    middle = b.vert((front(0), 0, 0), NONE)
    behind, back = b.vert((-0.045, 0, 0), NONE), [b.vert((-0.030, y, z), NONE) for y, z in outline]
    for i in range(count):
        j = (i + 1) % count
        color = field(i)
        b.face((middle, rows[0][i], rows[0][j]), color)
        b.face((rows[0][i], rows[1][i], rows[1][j], rows[0][j]), color)
        for inner, outer in ((rows[1], rows[2]), (rows[2], rows[3]), (rows[3], back)):
            b.face((inner[i], outer[i], outer[j], inner[j]), rim)
        b.face((behind, back[j], back[i]), WOOD_DARK)
        if studs and i % 2 == 0:
            y, z = outline[i]
            b.ball((front(0.94) - 0.012, y * 0.94, z * 0.94), (0.010, 0.012, 0.012), studs, NONE, sides=6, rows=4)
    return front


def boss(b, metal, trim, size=0.075):
    b.ball((-0.108, 0, 0), (0.020, size * 1.25, size * 1.25), trim, NONE, sides=12, rows=4)
    b.ball((-0.112, 0, 0), (0.048, size, size), metal, NONE, sides=12, rows=6)


def strip(b, points, width, front, color, across, reach=(0.30, 0.30, 0.30)):
    """A band over the front of a shield. across: the way of its width, as (Y, Z). reach: how far the shield goes up, down and to the sides."""
    rows = []
    for y, z in points:
        share = min(math.hypot(y / reach[0 if y < 0 else 1], z / reach[2]), 0.9)
        rows.append([b.vert((front(share) - lift, y + across[0] * side * width, z + across[1] * side * width), NONE) for side, lift in ((-1, 0.002), (-0.8, 0.017), (0.8, 0.017), (1, 0.002))])
    for lower, upper in zip(rows, rows[1:]):
        for k in range(3):
            b.face((lower[k], lower[k + 1], upper[k + 1], upper[k]), color)


CIRCLE = [(math.cos(a) * 0.30, math.sin(a) * 0.30) for a in (math.tau * i / 20 for i in range(20))]
# Y points down when the arm hangs, so the long point is at +Y.
KITE_HALF = [(-0.31, 0.06), (-0.30, 0.15), (-0.26, 0.215), (-0.16, 0.245), (-0.02, 0.242), (0.12, 0.208), (0.26, 0.145), (0.38, 0.070), (0.47, 0.0)]
KITE_REACH = (0.31, 0.47, 0.245)
KITE = KITE_HALF + [(y, -z) for y, z in reversed(KITE_HALF[:-1])]


def round_shield(b):
    """Painted planks with a rim of hide."""
    front = shield(b, CIRCLE, 0.030, LEATHER_LIGHT, lambda i: CLOTH if (i // 5) % 2 else CLOTH_DARK, IRON)
    boss(b, IRON, LEATHER_DARK)


def banded_shield(b):
    front = shield(b, CIRCLE, 0.034, IRON, lambda i: CLOTH, STEEL_LIGHT)
    for way in ((1, 0), (0, 1)):
        strip(b, [(way[0] * t, way[1] * t) for t in (-0.26, -0.16, -0.08, 0, 0.08, 0.16, 0.26)], 0.026, front, STEEL, (way[1], way[0]))
        for t in (-0.20, -0.135, 0.135, 0.20):
            b.ball((front(abs(t) / 0.30) - 0.014, way[0] * t, way[1] * t), (0.010, 0.012, 0.012), STEEL_LIGHT, NONE, sides=6, rows=4)
    boss(b, STEEL_LIGHT, IRON)


def kite_shield(b):
    """A cross of gold on the colour of the team."""
    front = shield(b, KITE, 0.036, STEEL, lambda i: CLOTH)
    strip(b, [(y, 0) for y in (-0.27, -0.18, -0.08, 0, 0.10, 0.22, 0.36, 0.43)], 0.024, front, GOLD, (0, 1), KITE_REACH)
    strip(b, [(-0.08, z) for z in (-0.21, -0.12, 0, 0.12, 0.21)], 0.024, front, GOLD, (1, 0), KITE_REACH)
    b.ball((front(0.25) - 0.014, -0.08, 0), (0.030, 0.045, 0.045), GOLD, NONE, sides=8, rows=5)


def knight_shield(b):
    """Quarters of two colours in a rim of gold."""
    front = shield(b, KITE, 0.040, GOLD, lambda i: CLOTH if (KITE[i][0] < -0.05) == (KITE[i][1] > 0) else (0.80, 0.77, 0.70, 1), STEEL_LIGHT)
    strip(b, [(y, 0) for y in (-0.27, -0.18, -0.08, 0, 0.10, 0.22, 0.36, 0.43)], 0.014, front, GOLD, (0, 1), KITE_REACH)
    strip(b, [(-0.05, z) for z in (-0.21, -0.12, 0, 0.12, 0.21)], 0.014, front, GOLD, (1, 0), KITE_REACH)
    b.ball((-0.112, -0.05, 0), (0.030, 0.082, 0.082), GOLD, NONE, sides=12, rows=5)
    b.ball((-0.128, -0.05, 0), (0.034, 0.048, 0.048), ROSE, NONE, sides=6, rows=5)


def thorn_shield(b):
    """A rose among thorns on a dark field."""
    front = shield(b, KITE, 0.040, NIGHT_EDGE, lambda i: NIGHT)
    for y, z in KITE[1::2]:
        out = Vector((0, y - 0.03, z)).normalized()
        base = Vector((-0.055, y, z))
        b.tube([(base, 0.020, 0.020, NIGHT_EDGE, NONE), (base + out * 0.065 + Vector((-0.012, 0, 0)), 0.002, 0.002, NIGHT_EDGE, NONE)], sides=5, frame=(Vector((1, 0, 0)), out.cross(Vector((1, 0, 0)))))
    centre = Vector((front(0.1) - 0.006, -0.03, 0))
    for k in range(5):
        a = math.tau * (k + 0.5) / 5
        b.ball(centre + Vector((0.004, -math.cos(a) * 0.125, math.sin(a) * 0.125)), (0.012, 0.030, 0.030), GREEN, NONE, sides=6, rows=4)
    small_rose(b, centre, 0.098, ROSE, ROSE_DEEP, (-1,))


# The best of each kind has the colours of the Duchy: black steel with thorns and roses.
NIGHT = (0.20, 0.19, 0.25, 0.9)
NIGHT_EDGE = (0.52, 0.50, 0.58, 0.9)
ROSE, ROSE_DEEP = (0.78, 0.12, 0.16, 1), (0.50, 0.05, 0.10, 1)
STEM, STEM_LIGHT = (0.16, 0.24, 0.12, 1), (0.26, 0.36, 0.17, 1)
IVORY = (0.86, 0.80, 0.66, 1)
VIOLET, VIOLET_LIGHT = (0.55, 0.24, 0.85, 1), (0.82, 0.60, 1.0, 1)
GREEN, GREEN_LIGHT = (0.20, 0.62, 0.30, 1), (0.55, 0.88, 0.50, 1)
FROST_LIGHT = (0.80, 0.95, 1.0, 1)

# Five qualities of each kind, from the simplest to the best. build_icons.py makes the pictures of the items from these too.
WEAPONS = {
    "ShortSword": lambda b: sword(b, 0.66, 0.046, (IRON, STEEL, STEEL_DARK, WOOD, WOOD_DARK, LEATHER_LIGHT, LEATHER_DARK), 0.19, turns=4),
    "ArmingSword": lambda b: sword(b, 0.78, 0.046, (STEEL, STEEL_LIGHT, STEEL_DARK, IRON, IRON, LEATHER, LEATHER_DARK), 0.25),
    "LongSword": lambda b: sword(b, 0.90, 0.048, (STEEL, STEEL_LIGHT, STEEL_DARK, GOLD, GOLD, LEATHER, LEATHER_DARK), 0.29, 0.045, ROSE),
    "KnightSword": lambda b: sword(b, 0.94, 0.060, (STEEL_LIGHT, (0.92, 0.94, 0.97, 0.9), GOLD, GOLD, STEEL_LIGHT, (0.18, 0.24, 0.48, 1), (0.10, 0.13, 0.28, 1)), 0.33, -0.030, (0.22, 0.45, 0.95, 1)),
    "ThornSword": lambda b: (sword(b, 0.97, 0.056, (NIGHT, NIGHT_EDGE, ROSE, STEM_LIGHT, NIGHT_EDGE, ROSE_DEEP, LEATHER_DARK), 0.32, 0.060, None, True), small_rose(b, (0, 0, 0.090), 0.052, ROSE, ROSE_DEEP)),
    "HandAxe": lambda b: axe(b, (IRON, STEEL, STEEL_DARK, STEEL_DARK, WOOD, LEATHER), 0.54, [(0.150, 0.010), (0.178, -0.040), (0.186, -0.100), (0.176, -0.160), (0.150, -0.205)], [(0.125, -0.015), (0.146, -0.052), (0.152, -0.100), (0.144, -0.145), (0.125, -0.178)]),
    "BeardedAxe": lambda b: axe(b, (STEEL, STEEL_LIGHT, STEEL_DARK, IRON, WOOD_DARK, LEATHER_LIGHT), 0.66, [(0.165, 0.045), (0.205, -0.020), (0.216, -0.100), (0.205, -0.190), (0.165, -0.290)], [(0.135, 0.010), (0.166, -0.035), (0.174, -0.100), (0.164, -0.175), (0.132, -0.245)]),
    "BattleAxe": lambda b: axe(b, (STEEL, STEEL_LIGHT, STEEL_DARK, IRON, WOOD_DARK, LEATHER), 0.78, CRESCENT, CRESCENT_IN, True, 0.10),
    "KnightAxe": lambda b: axe(b, (STEEL_LIGHT, GOLD, STEEL, GOLD, (0.14, 0.17, 0.34, 1), LEATHER_LIGHT), 0.80, CRESCENT, CRESCENT_IN, True, 0.14, (0.22, 0.45, 0.95, 1)),
    "ThornAxe": lambda b: axe(b, (NIGHT, NIGHT_EDGE, NIGHT, STEM_LIGHT, STEM, ROSE_DEEP), 0.84, CRESCENT, CRESCENT_IN, True, 0.15, None, True, (ROSE, ROSE_DEEP)),
    "LevySpear": lambda b: spear(b, (IRON, STEEL, STEEL_DARK, IRON, WOOD, LEATHER_LIGHT), 0.24, 0.046),
    "SoldierSpear": lambda b: spear(b, (STEEL, STEEL_LIGHT, STEEL_DARK, IRON, WOOD_DARK, LEATHER), 0.32, 0.052),
    "WingedSpear": lambda b: spear(b, (STEEL, STEEL_LIGHT, STEEL_DARK, GOLD, WOOD, LEATHER), 0.32, 0.060, 0.125),
    "KnightSpear": lambda b: spear(b, (STEEL_LIGHT, GOLD, STEEL, GOLD, (0.14, 0.17, 0.34, 1), LEATHER_LIGHT), 0.36, 0.064, 0.095, True),
    "ThornSpear": lambda b: spear(b, (NIGHT, NIGHT_EDGE, NIGHT, STEM_LIGHT, STEM, ROSE_DEEP), 0.38, 0.062, 0.0, False, True, (ROSE, ROSE_DEEP)),
    "TrainingBow": lambda b: bow(b, 0.56, WOOD, WOOD, LEATHER_LIGHT, LEATHER),
    "HuntingBow": lambda b: bow(b, 0.61, WOOD_DARK, LEATHER_LIGHT, IVORY, LEATHER_LIGHT, 0.030),
    "WarBow": lambda b: bow(b, 0.68, (0.36, 0.13, 0.09, 1), (0.50, 0.20, 0.12, 1), GOLD, LEATHER, 0.060, bands=2),
    "LongBow": lambda b: bow(b, 0.76, IVORY, (0.70, 0.60, 0.44, 1), STEEL_LIGHT, (0.18, 0.24, 0.48, 1), 0.040, bands=3),
    "ThornBow": lambda b: (bow(b, 0.74, STEM, STEM_LIGHT, NIGHT_EDGE, ROSE_DEEP, 0.070, True), small_rose(b, (0, 0.13, 0.015), 0.042, ROSE, ROSE_DEEP), small_rose(b, (0, -0.13, 0.015), 0.042, ROSE, ROSE_DEEP)),
    "WoodenStaff": wooden_staff,
    "EmeraldStaff": emerald_staff,
    "FrostStaff": frost_staff,
    "FireStaff": fire_staff,
    "ThornStaff": thorn_staff,
    "RoundShield": round_shield,
    "BandedShield": banded_shield,
    "KiteShield": kite_shield,
    "KnightShield": knight_shield,
    "ThornShield": thorn_shield,
}


# ---- Animation -------------------------------------------------------------

# The size of the arrow and string bone while no arrow is held. Not 0, which has no direction.
HIDDEN = 0.001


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
    string = rig.pose.bones["String"]
    string.location, string.scale = (0, 0, 0), (HIDDEN, HIDDEN, HIDDEN)
    string.keyframe_insert("location", frame=frame)
    string.keyframe_insert("scale", frame=frame)


# Sword held low and out to the side, so it shows from every direction. Left arm relaxed.
READY = {"upper": (6, 4, 0), "fore": (-34, 0, 0), "hand": (12, 0, -48)}
ARMS = {"UpperArm.R": READY["upper"], "Forearm.R": READY["fore"], "Hand.R": READY["hand"],
        "UpperArm.L": (5, -3, 0), "Forearm.L": (-26, 0, 0)}


def with_arms(**changes):
    result = dict(ARMS)
    result.update({name.replace("_", "."): value for name, value in changes.items()})
    return result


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


# The clips below are described by where the hands and the weapon are, and the arms follow.

class Pose:
    """fk: turns like in pose(). right, left: (hand position, direction of the grip, which way its Z axis points).
    pull: how far the string is behind the bow hand; the right hand then holds it. arrow: 1 when one is on the string.
    aside: how far the chest is moved, above the hips. elbow: the way the right elbow points.
    feet: side -> (place of the ankle, how far the heel is up in degrees); the legs then follow."""

    def __init__(self, fk=None, lift=0.0, right=None, left=None, pull=None, arrow=0, aside=(0, 0, 0), elbow=(-0.55, 0.35, -0.75), feet=None):
        self.fk = dict(ARMS)
        self.fk.update({name.replace("_", "."): value for name, value in (fk or {}).items()})
        self.lift, self.right, self.left, self.pull, self.arrow = lift, right, left, pull, arrow
        self.aside, self.elbow, self.feet = Vector(aside), Vector(elbow), feet or {}


def turn_of(value):
    return Euler([math.radians(v) for v in value[:3]], value[3] if len(value) > 3 else "XYZ").to_quaternion()


def blend(a, b, t):
    def hand(p, q):
        return p and q and tuple(Vector(u).lerp(Vector(v), t) for u, v in zip(p, q))
    result = Pose(lift=a.lift + (b.lift - a.lift) * t, right=hand(a.right, b.right), left=hand(a.left, b.left),
                  pull=a.pull if b.pull is None else b.pull if a.pull is None else a.pull + (b.pull - a.pull) * t, arrow=a.arrow,
                  aside=a.aside.lerp(b.aside, t), elbow=a.elbow.lerp(b.elbow, t))
    # The string is only held between two poses that both hold it.
    if a.pull is None or b.pull is None:
        result.pull = None
    result.fk = {name: turn_of(a.fk.get(name, (0, 0, 0))).slerp(turn_of(b.fk.get(name, (0, 0, 0))), t) for name in {**a.fk, **b.fk}}
    return result


def reach(rig, side, target, elbow_way):
    """Bends the arm so that the hand holds something at a place, in a direction. elbow_way: where the elbow points."""
    palm, aim, up = Vector(target[0]), Vector(target[1]).normalized(), Vector(target[2])
    bones_of = [rig.pose.bones[f"{name}.{side}"] for name in ("UpperArm", "Forearm", "Hand")]
    upper, fore, hand = bones_of
    up = (up - aim * up.dot(aim)).normalized()
    grip = Matrix((aim.cross(up), aim, up)).transposed()
    rest = hand.bone.matrix_local.to_3x3().inverted() @ rig.data.bones[f"Grip.{side}"].matrix_local.to_3x3()
    hand_turn = grip @ rest.inverted()
    wrist = palm - hand_turn @ Vector((0, hand.bone.length, 0))

    shoulder, a, b = upper.head.copy(), upper.bone.length, fore.bone.length
    way = wrist - shoulder
    far = min(max(way.length, abs(a - b) + 0.01), a + b - 0.002)
    way.normalize()
    out = Vector(elbow_way)
    out = (out - way * out.dot(way)).normalized()
    along = (a * a - b * b + far * far) / (2 * far)
    elbow = shoulder + way * along + out * math.sqrt(max(a * a - along * along, 0))
    end = shoulder + way * far
    for bone, start, stop in ((upper, shoulder, elbow), (fore, elbow, end)):
        now = bone.matrix.to_quaternion()
        swing = (now @ Vector((0, 1, 0))).rotation_difference(stop - start)
        bone.matrix = Matrix.LocRotScale(start, swing @ now, None)
        bpy.context.view_layer.update()
    hand.matrix = Matrix.LocRotScale(end, hand_turn, None)
    bpy.context.view_layer.update()


def stand(rig, side, ankle, heel_up):
    """Bends the leg so that the ankle is at a place, with the knee to the front."""
    thigh, shin, foot = (rig.pose.bones[f"{name}.{side}"] for name in ("Thigh", "Shin", "Foot"))
    hip, a, b = thigh.head.copy(), thigh.bone.length, shin.bone.length
    way = ankle - hip
    far = way.length
    assert abs(a - b) + 0.01 < far < a + b, f"{side} foot at {tuple(ankle)} is {far:.3f} m from the hip, and the leg is {a + b:.3f} m long"
    way.normalize()
    out = Vector((0, -1, 0))
    out = (out - way * out.dot(way)).normalized()
    along = (a * a - b * b + far * far) / (2 * far)
    knee = hip + way * along + out * math.sqrt(a * a - along * along)
    for bone, start, stop in ((thigh, hip, knee), (shin, knee, ankle)):
        now = bone.matrix.to_quaternion()
        bone.matrix = Matrix.LocRotScale(start, (now @ Vector((0, 1, 0))).rotation_difference(stop - start) @ now, None)
        bpy.context.view_layer.update()
    turn = Euler((math.radians(heel_up), 0, 0)).to_quaternion()
    foot.matrix = Matrix.LocRotScale(ankle, turn @ foot.bone.matrix_local.to_quaternion(), None)
    bpy.context.view_layer.update()


def across(way):
    """Up, as far as that is square to a direction."""
    way = Vector(way).normalized()
    return Vector((0, 0, 1)) - way * way.z


def hips_turn(p):
    value = p.fk.get("Hips", (0, 0, 0))
    return value if isinstance(value, Quaternion) else turn_of(value)


def apply(rig, p, frame=None):
    before = {bone.name: bone.rotation_quaternion.copy() for bone in rig.pose.bones}
    for bone in rig.pose.bones:
        value = p.fk.get(bone.name, (0, 0, 0))
        turn = (value if isinstance(value, Quaternion) else turn_of(value)).to_matrix()
        rest = bone.bone.matrix_local.to_3x3()
        bone.rotation_mode = "QUATERNION"
        bone.location = (0, 0, 0)
        bone.scale = (1, 1, 1)
        bone.rotation_quaternion = (rest.inverted() @ turn @ rest).to_quaternion()
    hips, string = rig.pose.bones["Hips"], rig.pose.bones["String"]
    hips.location = hips.bone.matrix_local.to_3x3().inverted() @ Vector((0, 0, p.lift))
    chest = rig.pose.bones["Chest"]
    chest.location = chest.bone.matrix_local.to_3x3().inverted() @ (hips_turn(p).inverted() @ p.aside)
    string.scale = (1, 1, 1) if p.arrow else (HIDDEN, HIDDEN, HIDDEN)
    bpy.context.view_layer.update()
    for side, foot in p.feet.items():
        stand(rig, side, *foot)
    if p.left:
        reach(rig, "L", p.left, (0.55, 0.35, -0.75))
    right = p.right
    if p.pull is not None:
        string.location = (0, STRING - p.pull, 0)
        bow_hand = rig.pose.bones["Grip.L"]
        aim = bow_hand.matrix.to_3x3() @ Vector((0, 1, 0))
        # The fingers are around the string with the thumb up, and the wrist is straight: the hand follows the forearm.
        place, back = bow_hand.head - aim * p.pull, p.elbow
        for _ in range(6):
            reach(rig, "R", (place, across(back), back), p.elbow)
            fore = rig.pose.bones["Forearm.R"]
            back = fore.head - fore.tail
    elif right:
        reach(rig, "R", right, p.elbow)
    if frame is None:
        return
    for bone in rig.pose.bones:
        # The upper arms may be set as a matrix, which moves them by a rounding error.
        if bone.name not in ("Hips", "Chest", "String"):
            bone.location = (0, 0, 0)
        bone.rotation_quaternion.make_compatible(before[bone.name])
        bone.keyframe_insert("rotation_quaternion", frame=frame)
    hips.keyframe_insert("location", frame=frame)
    chest.keyframe_insert("location", frame=frame)
    string.keyframe_insert("location", frame=frame)
    string.keyframe_insert("scale", frame=frame)


def hands(rig, p):
    """Where the hands are in a pose, to start another clip from it."""
    apply(rig, p)
    result = []
    for side in "RL":
        grip = rig.pose.bones[f"Grip.{side}"]
        turn = grip.matrix.to_3x3()
        result.append((grip.head.copy(), turn @ Vector((0, 1, 0)), turn @ Vector((0, 0, 1))))
    return result


def play(rig, keys, every_frame=False):
    """keys: (frame, pose). every_frame keeps the hands on their path between the keys."""
    if not every_frame:
        for frame, p in keys:
            apply(rig, p, frame)
        return keys[0][0], keys[-1][0]
    for (start, a), (end, b) in zip(keys, keys[1:]):
        for frame in range(start, end):
            t = (frame - start) / (end - start)
            apply(rig, blend(a, b, t * t * (3 - 2 * t)), frame)
    apply(rig, keys[-1][1], keys[-1][0])
    return keys[0][0], keys[-1][0]


STANCE = {"Thigh_L": (-8, -5, 0), "Shin_L": (10, 0, 0), "Thigh_R": (6, 5, 0), "Shin_R": (8, 0, 0), "Foot_L": (-2, 0, 0), "Foot_R": (-12, 0, 0)}
LUNGE = {"Thigh_L": (-26, -4, 0), "Shin_L": (24, 0, 0), "Thigh_R": (20, 6, 0), "Shin_R": (12, 0, 0), "Foot_R": (-24, 0, 0)}
RELAXED_R = {"UpperArm_R": (5, 3, 0), "Forearm_R": (-26, 0, 0), "Hand_R": (0, 0, 0)}

# How a spear or staff, and a bow, are carried. Added to the hands by the sway of each step.
POLE = (Vector((-0.42, -0.16, 1.02)), Vector((-0.04, -0.12, 1)), Vector((0, 1, 0)))
BOW = (Vector((0.42, -0.15, 0.86)), Vector((0.10, -1, -0.30)), Vector((0, -0.3, 1)))


# Where a one-handed weapon points on the move.
BLADE_AHEAD = Vector((0.06, -1, 0.42))


def carried(hold, x=0.0, y=0.0, z=0.0):
    return (hold[0] + Vector((x, y, z)), hold[1], hold[2])


def idle(hold=None):
    """Standing. hold is None for a one-handed weapon, else POLE or BOW."""
    def animate(rig):
        keys = []
        for frame, breath in ((1, 0), (24, 1), (48, 0)):
            fk = dict(STANCE, Chest=(2 + 2 * breath, 0, 0), Head=(-2 * breath, 0, 0), UpperArm_L=(5 - 3 * breath, -3 - 2 * breath, 0))
            if hold is BOW:
                fk.update(RELAXED_R)
            keys.append((frame, Pose(fk, -0.012 - 0.012 * breath, right=carried(POLE, z=0.008 * breath) if hold is POLE else None,
                                     left=carried(BOW, z=0.008 * breath) if hold is BOW else None)))
        return play(rig, keys)
    return animate


class Gait:
    """Two steps, made from the path of the feet. On the ground a foot goes straight back at one speed, so it doesn't slide
    when the character moves at that speed. CharacterSprite.cs has the same speeds and seconds."""

    def __init__(self, speed, seconds, ground, land, lift, hips, bob, lean, twist, arm, elbow, heel, toe):
        """speed: in pixels per second. ground: the part of the time that each foot is on the ground. land: how far in front
        of the body it lands. lift: how much higher than standing the ankle comes. hips: how much lower than standing they are,
        and bob: how far they go up and down, highest above a straight leg, or with a negative number in the air.
        lean, twist: of the chest. arm, elbow: how far the arms swing, and how far they are bent. heel, toe: how far the heel is
        up when a foot leaves the ground, and the toes when it lands. All angles in degrees."""
        self.speed, self.frames, self.ground, self.land, self.lift = speed / PIXELS, round(seconds * FPS), ground, land, lift
        self.hips, self.bob, self.lean, self.twist, self.arm, self.elbow, self.heel, self.toe = hips, bob, lean, twist, arm, elbow, heel, toe

    def on_ground(self, t):
        """The ankle (forward, up) and the turn of a foot, t of the way through its time on the ground."""
        flat = self.land - self.speed * self.frames / FPS * self.ground * t
        up = self.heel * step(0.45, 1.25, t) / step(0.45, 1.25, 1) - self.toe * (1 - step(-0.25, 0.25, t)) * 2
        # It rolls over the heel first and over the toes at the end, and that point goes back with the ground.
        over = SOLE_TOE if up > 0 else SOLE_HEEL
        s, c = math.sin(math.radians(up)), math.cos(math.radians(up))
        return flat + over - over * c + STANDING * s, over * s + STANDING * c, up

    def foot(self, t):
        """The same at a moment of the two steps, from when this foot lands."""
        if t <= self.ground:
            return self.on_ground(t / self.ground)
        # Through the air. It still goes back a little when it leaves, and already when it lands.
        (y0, z0, up0), (y1, z1, up1) = self.on_ground(1), self.on_ground(0)
        air = 1 - self.ground
        s = (t - self.ground) / air
        back = -self.speed * self.frames / FPS * air
        y = (2 * s ** 3 - 3 * s ** 2 + 1) * y0 + (s ** 3 - 2 * s ** 2 + s) * back * 0.45 + (3 * s ** 2 - 2 * s ** 3) * y1 + (s ** 3 - s ** 2) * back * 0.8
        z = z0 + (z1 - z0) * step(0, 1, s)
        top = STANDING + self.lift
        z += (top - z) * math.sin(math.pi * s ** 0.8)
        # The toes come up at once, so they don't drag over the ground.
        return y, z, up0 + (up1 - up0) * (1 - (1 - s) ** 2.2)

    def hips_height(self, t):
        return self.hips + self.bob * math.cos(2 * math.tau * (t - self.ground / 2))


# From the ankle, along the foot.
SOLE_HEEL, SOLE_TOE, STANDING = -0.09, 0.19, ANKLE.z
# Pixels of the game's map per metre.
PIXELS = 46
FEET_APART = 0.115

WALK = Gait(90, 0.8, 0.55, land=0.28, lift=0.15, hips=-0.028, bob=0.010, lean=5, twist=12, arm=30, elbow=-36, heel=52, toe=16)
# Between walking and running: a slow run with low feet, for those who are only a bit faster.
JOG = Gait(105, 0.9, 0.36, land=0.20, lift=0.25, hips=-0.045, bob=-0.022, lean=9, twist=14, arm=34, elbow=-62, heel=48, toe=8)
RUN = Gait(150, 20 / FPS, 0.30, land=0.17, lift=0.40, hips=-0.050, bob=-0.026, lean=15, twist=20, arm=44, elbow=-78, heel=50, toe=4)
# Walking while attacking: low and even, so the weapon stays steady. The game turns these legs to where somebody walks,
# plays them backwards when that is behind them, and takes everything above the hips from the attack.
STEP = Gait(75, 0.8, 0.60, land=0.26, lift=0.12, hips=-0.042, bob=0.004, lean=3, twist=0, arm=34, elbow=-38, heel=36, toe=8)


def move(gait, hold=None):
    """Two steps, the left foot first. hold is None for a one-handed weapon, else POLE or BOW."""
    def animate(rig):
        keys = []
        for frame in range(gait.frames + 1):
            t = frame / gait.frames
            swing = math.cos(math.tau * t)  # 1 when the left leg is in front
            lift = gait.hips_height(t)
            feet = {}
            for side, x, moment in (("L", FEET_APART, t % 1), ("R", -FEET_APART, (t + 0.5) % 1)):
                forward, up, heel_up = gait.foot(moment)
                feet[side] = Vector((x, -forward, up)), heel_up
            fk = {"Hips": (gait.lean * 0.45, 0, -6 * swing), "Chest": (gait.lean * 0.55, 0, gait.twist * swing), "Head": (-gait.lean * 0.8, 0, -8 * swing),
                  "UpperArm_R": (-gait.arm * 0.65 * swing, 4, 0), "Forearm_R": (-36 - 8 * swing - (-gait.elbow - 38) * 0.4, 0, 0),
                  "UpperArm_L": (gait.arm * swing, -4, 0), "Forearm_L": (gait.elbow + 12 * swing, 0, 0)}
            if hold is BOW:
                fk.update(UpperArm_R=(-gait.arm * swing, 4, 0), Forearm_R=(gait.elbow - 12 * swing, 0, 0), Hand_R=(0, 0, 0))
            ahead = -0.012 * gait.lean
            right = carried(POLE, y=ahead - 0.05 * swing, z=lift) if hold is POLE else None
            if hold is None:
                # The hand swings with the step, but the blade points where they go instead of out to the side.
                (place, *_), _ = hands(rig, Pose(fk, lift))
                right = (place, BLADE_AHEAD, Vector((0, 0.3, 1)))
            # From frame 0: the clip would otherwise stand still for a moment at its start.
            keys.append((frame, Pose(fk, lift, right=right, left=carried(BOW, y=ahead + 0.06 * swing, z=lift) if hold is BOW else None, feet=feet)))
        return play(rig, keys)
    return animate


def animate_hit(rig):
    start = Pose(STANCE, -0.012)
    back = Pose({"Hips": (-6, 0, 8), "Chest": (-16, 0, 14), "Head": (14, 0, -6), "UpperArm_R": (20, 24, 0), "Forearm_R": (-50, 0, 0),
                 "UpperArm_L": (12, -34, 0), "Forearm_L": (-58, 0, 0), "Thigh_L": (-16, -5, 0), "Shin_L": (30, 0, 0),
                 "Thigh_R": (18, 5, 0), "Shin_R": (26, 0, 0), "Foot_R": (-24, 0, 0)}, -0.06)
    return play(rig, [(1, start), (4, back), (6, back), (12, start)])


def animate_stunned(rig):
    keys = []
    for i in range(9):
        s, c = math.sin(math.tau * i / 8), math.cos(math.tau * i / 8)
        keys.append((1 + i * 6, Pose(dict(
            STANCE, Hips=(3 * c, 3 * s, 0), Chest=(14 + 5 * c, 7 * s, 0), Head=(18 + 8 * c, 14 * s, 0),
            UpperArm_R=(-14 - 4 * c, 8 + 3 * s, 0), Forearm_R=(-10, 0, 0), Hand_R=(66, 0, -20),
            UpperArm_L=(-14 - 4 * c, -8 + 3 * s, 0), Forearm_L=(-10, 0, 0),
            Thigh_L=(-14, -7, 0), Shin_L=(26, 0, 0), Thigh_R=(-2, 7, 0), Shin_R=(24, 0, 0), Foot_L=(-10, 0, 0), Foot_R=(-20, 0, 0)), -0.05)))
    return play(rig, keys)


def animate_death(rig):
    def fall(tip, lift, thigh, shin, arm, chest=0, head=0):
        return Pose({"Hips": (tip, 0, 6), "Chest": (chest, 0, 8), "Head": (head, 0, 14), "UpperArm_R": (-20, arm, 0), "Forearm_R": (-24, 0, 0),
                     "UpperArm_L": (-14, -arm * 0.8, 0), "Forearm_L": (-30, 0, 0), "Hand_R": (30, 0, -40),
                     "Thigh_L": (thigh, -8, 0), "Shin_L": (shin, 0, 0), "Thigh_R": (thigh * 0.5, 10, 0), "Shin_R": (shin * 0.6, 0, 0)}, lift)
    return play(rig, [
        (1, Pose(STANCE, -0.012)),
        (6, fall(-8, -0.06, -14, 30, 24, chest=-16, head=16)),
        (13, fall(-38, -0.36, -44, 72, 50, chest=-6, head=10)),
        (20, fall(-84, -0.76, -26, 44, 72)),
        (23, fall(-80, -0.72, -34, 48, 66, head=-8)),
        (27, fall(-88, -0.775, -10, 22, 74)),
        (30, fall(-88, -0.775, -10, 22, 74))])


def spear_keys(rig, high):
    _, rest_left = hands(rig, Pose(STANCE, -0.012))
    ready_pose = Pose(STANCE, -0.012, right=POLE, left=rest_left)

    def hold(place, aim, twist, lean, lift, legs=LUNGE):
        aim = Vector(aim).normalized()
        place = Vector(place)
        # Over the shoulder, the other hand is held out for balance.
        left = (Vector((0.30, -0.36, 1.18)), Vector((0, -1, 0.3)), Vector((0, 0, 1))) if high else (place + aim * 0.44, aim, Vector((0, 0, 1)))
        return Pose(dict(legs, Hips=(lean / 3, 0, twist * 0.35), Chest=(lean * 2 / 3, 0, twist * 0.65), Head=(-lean / 2, 0, -twist)), lift,
                    right=(place, aim, Vector((0, 0, 1))), left=left)
    if high:
        return [(1, ready_pose), (7, hold((-0.36, 0.10, 1.62), (0.10, -1, -0.10), -34, -4, -0.01)),
                (10, hold((-0.36, 0.20, 1.64), (0.10, -1, -0.12), -42, -6, -0.01)),
                (13, hold((-0.14, -0.46, 1.46), (0.04, -1, -0.26), 24, 18, -0.07)),
                (16, hold((-0.14, -0.44, 1.44), (0.04, -1, -0.28), 24, 18, -0.07)), (25, ready_pose)]
    return [(1, ready_pose), (6, hold((-0.30, 0.10, 1.08), (0.16, -1, 0.02), -40, 4, -0.03)),
            (10, hold((-0.30, 0.24, 1.08), (0.18, -1, 0.02), -54, 2, -0.05)),
            (13, hold((-0.10, -0.42, 1.16), (0.04, -1, 0.02), 18, 16, -0.08)),
            (16, hold((-0.10, -0.40, 1.16), (0.04, -1, 0.02), 18, 16, -0.08)), (25, ready_pose)]


def punch(side):
    """A straight punch, with the other fist at the chin."""
    def animate(rig):
        right, left = hands(rig, Pose(STANCE, -0.012))
        start = Pose(STANCE, -0.012, right=right, left=left)
        s, up = (-1 if side == "R" else 1), Vector((0, 0, 1))
        guard = (Vector((-0.15 * s, -0.27, 1.40)), Vector((0, -0.8, 0.5)), up)

        def strike(place, twist, lean):
            fist = (Vector(place), Vector((0, -1, 0)), up)
            return Pose(dict(LUNGE, Hips=(lean / 3, 0, twist * s * 0.4), Chest=(lean * 2 / 3, 0, twist * s * 0.6), Head=(-lean / 2, 0, -twist * s)), -0.04,
                        right=fist if side == "R" else guard, left=guard if side == "R" else fist)
        return play(rig, [(1, start), (4, strike((0.24 * s, -0.08, 1.26), 30, 4)), (7, strike((0.02 * s, -0.68, 1.42), -34, 12)),
                          (9, strike((0.02 * s, -0.66, 1.42), -34, 12)), (15, start)], every_frame=True)
    return animate


BOW_TWIST = {"Hips": (0, 0, -26), "Chest": (-7, 0, -40), "Head": (7, 0, 62)}
BOW_LEGS = {"Thigh_L": (-24, -12, 14), "Shin_L": (20, 0, 0), "Foot_L": (2, 0, 0), "Thigh_R": (14, 14, -8), "Shin_R": (10, 0, 0), "Foot_R": (-20, 0, 0)}
# Straight ahead of the middle of the body and at CharacterSprite.ChestHeight, so the arrow lies on the line of the aim.
BOW_AIM = (Vector((0, -0.63, 1.362)), Vector((0, -1, 0)), Vector((0.12, 0, 1)))

# The body stands beside the arrow, or the hand on the string would be inside the chest. The elbow is behind the arrow.
BOW_ASIDE = (0.13, 0.02, 0)
DRAWN_ELBOW = (-0.75, 0.55, 0.30)


def bow_idle(rig):
    right, _ = hands(rig, Pose(dict(STANCE, **RELAXED_R), -0.012))
    return Pose(dict(STANCE, **RELAXED_R), -0.012, right=right, left=BOW)


def animate_draw(rig):
    """Takes an arrow, puts it on the string and pulls. The last pose is held while aiming."""
    fk, up = dict(BOW_TWIST, **BOW_LEGS), Vector((0, 0, 1))
    low = (Vector((0.10, -0.52, 1.16)), Vector((0.05, -1, -0.20)), up)
    quiver = (Vector((-0.24, 0.10, 1.56)), Vector((0, 0.4, 1)), Vector((0, 1, 0)))
    return play(rig, [
        (1, bow_idle(rig)),
        (6, Pose(fk, -0.02, left=low, right=quiver, aside=BOW_ASIDE)),
        (10, Pose(fk, -0.03, left=BOW_AIM, pull=0.17, arrow=1, aside=BOW_ASIDE)),
        (12, Pose(fk, -0.03, left=BOW_AIM, pull=0.20, arrow=1, aside=BOW_ASIDE)),
        (21, Pose(fk, -0.03, left=BOW_AIM, pull=0.55, arrow=1, aside=BOW_ASIDE, elbow=DRAWN_ELBOW))], every_frame=True)


def animate_loose(rig):
    fk, back, later = dict(BOW_TWIST, **BOW_LEGS), Vector((-0.54, 0.80, 0.28)), Vector((-0.10, 0.96, 0.25))
    open_hand = (Vector((-0.03, -0.02, 1.38)), across(back), back)
    after = (Vector((-0.13, 0.12, 1.40)), across(later), later)
    return play(rig, [(1, Pose(fk, -0.03, left=BOW_AIM, right=open_hand, aside=BOW_ASIDE, elbow=DRAWN_ELBOW)), (4, Pose(fk, -0.03, left=BOW_AIM, right=after, aside=BOW_ASIDE, elbow=DRAWN_ELBOW)),
                      (6, Pose(fk, -0.03, left=BOW_AIM, right=after, aside=BOW_ASIDE, elbow=DRAWN_ELBOW)), (13, bow_idle(rig))], every_frame=True)


def cast_pose(rig, right=None, left=None, twist=0, lean=0, legs=STANCE, lift=-0.012):
    _, rest_left = hands(rig, Pose(STANCE, -0.012))
    return Pose(dict(legs, Hips=(lean / 3, 0, twist * 0.4), Chest=(lean * 2 / 3, 0, twist * 0.6), Head=(-lean / 2, 0, -twist * 0.8)), lift,
                right=right or POLE, left=left or rest_left)


def staff_up(rig):
    return cast_pose(rig, (Vector((-0.30, -0.26, 1.34)), Vector((0.04, -0.22, 1)), Vector((0, 1, 0.2))),
                     (Vector((0.24, -0.44, 1.34)), Vector((0, -0.7, 0.8)), Vector((0, 0.8, 0.7))), -18, -6, LUNGE, -0.03)


def animate_charge(rig):
    """Raises the staff. The last pose is held while aiming."""
    return play(rig, [(1, cast_pose(rig)), (12, staff_up(rig)), (18, staff_up(rig))], every_frame=True)


def animate_cast(rig):
    push = cast_pose(rig, (Vector((-0.16, -0.54, 1.22)), Vector((0.02, -0.75, 0.75)), Vector((0, 0.75, 0.75))),
                     (Vector((0.36, 0.02, 1.10)), Vector((0.3, -0.8, 0.2)), Vector((0, 0, 1))), 26, 16, LUNGE, -0.07)
    return play(rig, [(1, staff_up(rig)), (4, push), (7, push), (14, cast_pose(rig))], every_frame=True)


def animate_block(rig):
    """Raises the shield. The last pose is held."""
    _, rest_left = hands(rig, Pose(STANCE, -0.012))
    crouch = {"Thigh_L": (-34, -6, 0), "Shin_L": (44, 0, 0), "Foot_L": (-10, 0, 0), "Thigh_R": (8, 8, 0), "Shin_R": (36, 0, 0), "Foot_R": (-34, 0, 0),
              "Hips": (6, 0, -8), "Chest": (10, 0, -12), "Head": (-10, 0, 16), "UpperArm_R": (26, 14, 0), "Forearm_R": (-62, 0, 0)}
    raised = (Vector((0.10, -0.40, 1.24)), Vector((-1, -0.10, 0.05)), Vector((0, 0, 1)))
    return play(rig, [(1, Pose(STANCE, -0.012, left=rest_left)), (7, Pose(crouch, -0.09, left=raised)), (12, Pose(crouch, -0.09, left=raised))], every_frame=True)


def animate_spin(rig):
    """A full turn with the weapon held out."""
    def turned(angle, out=1.0, lift=-0.07):
        fk = dict(LUNGE, Hips=(4, 0, angle), Chest=(8, 0, 10), UpperArm_L=(-20, -64, 0), Forearm_L=(-30, 0, 0))
        fk.update(UpperArm_R=(-80, 0, -58 * out), Forearm_R=(-12, 0, 0), Hand_R=FLAT)
        return Pose(fk, lift)
    keys = [(1, Pose(STANCE, -0.012)), (5, turned(-40))] + [(5 + 3 * i, turned(-40 + 66.6667 * i)) for i in range(1, 7)] + [(29, Pose(dict(STANCE, Hips=(0, 0, 360)), -0.012))]
    # Eased only at the ends, so the turn itself keeps its speed.
    for (start, a), (end, b) in zip(keys, keys[1:]):
        for frame in range(start, end):
            apply(rig, blend(a, b, (frame - start) / (end - start)), frame)
    apply(rig, keys[-1][1], keys[-1][0])
    return 1, 29


ANIMATIONS = {
    "Idle": idle(), "IdlePole": idle(POLE), "IdleBow": idle(BOW),
    "Walk": move(WALK), "WalkPole": move(WALK, POLE), "WalkBow": move(WALK, BOW),
    "Jog": move(JOG), "JogPole": move(JOG, POLE), "JogBow": move(JOG, BOW),
    "Run": move(RUN), "RunPole": move(RUN, POLE), "RunBow": move(RUN, BOW),
    "Step": move(STEP),
    "Hit": animate_hit, "Stunned": animate_stunned, "Death": animate_death,
    "SwordSwing": animate_swing, "SwordChop": animate_chop, "SwordBackhand": animate_backhand,
    "SpearThrust": lambda rig: play(rig, spear_keys(rig, False), every_frame=True),
    "SpearHigh": lambda rig: play(rig, spear_keys(rig, True), every_frame=True),
    "PunchRight": punch("R"), "PunchLeft": punch("L"),
    "BowDraw": animate_draw, "BowLoose": animate_loose,
    "StaffCharge": animate_charge, "StaffCast": animate_cast,
    "Block": animate_block, "Spin": animate_spin,
}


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
    parts = []
    for name, build in PARTS.items():
        builder = Builder(name)
        build(builder)
        parts.append(builder.finish(material, rig))
    for name, animate in ANIMATIONS.items():
        add_action(rig, name, animate)
    for track in rig.animation_data.nla_tracks:
        track.mute = False
    # The skeleton has one mesh, so that the importer makes a skin for it. The game swaps that mesh.
    export([rig, parts[0]], os.path.join(MODELS, "Characters", "Skeleton.glb"), export_animations=True,
           export_animation_mode="NLA_TRACKS", export_force_sampling=True, export_optimize_animation_size=True)
    export([rig] + parts, os.path.join(MODELS, "Characters", "Parts.glb"), export_animations=False)
    weapons = []
    for name, build in WEAPONS.items():
        builder = Builder(name)
        build(builder)
        weapons.append(builder.finish(material, smooth_angle=30))
    export(weapons, os.path.join(MODELS, "Weapons", "Weapons.glb"), export_animations=False)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, "Characters.blend"), compress=True)


if __name__ == "__main__":
    main()
