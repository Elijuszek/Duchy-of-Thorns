"""Models the tents of the camp and renders them from the angle of the game, with their shadows and flags.

    blender --background --factory-startup --python ArtSource/build_tents.py [-- Name ...]

It writes Name.png and NameShadow.png in ArtSource/Tents, a picture of each flag, and places.json with where the
flags hang. Run build_scenery.gd afterwards. The scenes are kept in Tents.blend.

The middle of the entrance is the origin, and the front faces -Y. In the pictures the origin is at ORIGIN.
"""
import json
import math
import os
import random
import sys

import bpy
import numpy as np
from mathutils import Vector, noise

HERE = os.path.join(os.path.dirname(os.path.abspath(__file__)), "Tents")
SIZE = 352
ORIGIN = (176, 288)
PIXELS_PER_METRE = 46
PITCH = 40
DETAIL = 4  # Rendered this many times larger.
OUTLINE = (23, 18, 28)

CREAM = (0.60, 0.43, 0.23)
CREAM_DARK = (0.40, 0.27, 0.14)
LINEN = (0.62, 0.50, 0.33)
BLUE = (0.018, 0.045, 0.19)
BLUE_LIGHT = (0.028, 0.080, 0.30)
GOLD = (0.68, 0.34, 0.045)
WOOD = (0.17, 0.085, 0.04)
WOOD_LIGHT = (0.32, 0.18, 0.085)
ROPE = (0.50, 0.38, 0.20)
HIDE = (0.34, 0.20, 0.11)
RED = (0.50, 0.03, 0.05)
STEEL = (0.45, 0.48, 0.55)
DARK = (0.012, 0.010, 0.016)

flags = {}


def material(name, metal=0.0, rough=0.9, glow=0.0, dirt=0.35):
    if name in bpy.data.materials:
        return bpy.data.materials[name]
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    n, l = m.node_tree.nodes, m.node_tree.links
    shader = n["Principled BSDF"]
    colour = n.new("ShaderNodeVertexColor")
    colour.layer_name = "Colour"
    place = n.new("ShaderNodeTexCoord")
    spots = n.new("ShaderNodeTexNoise")
    spots.inputs["Scale"].default_value = 3.2
    spots.inputs["Detail"].default_value = 6
    weather = n.new("ShaderNodeMapRange")
    weather.inputs["From Min"].default_value, weather.inputs["From Max"].default_value = 0.32, 0.68
    weather.inputs["To Min"].default_value, weather.inputs["To Max"].default_value = 1 - dirt, 1.12
    mix = n.new("ShaderNodeVectorMath")
    mix.operation = "SCALE"
    l.new(place.outputs["Object"], spots.inputs["Vector"])
    l.new(spots.outputs["Fac"], weather.inputs["Value"])
    l.new(colour.outputs["Color"], mix.inputs[0])
    l.new(weather.outputs["Result"], mix.inputs["Scale"])
    l.new(mix.outputs[0], shader.inputs["Base Color"])
    shader.inputs["Metallic"].default_value = metal
    shader.inputs["Roughness"].default_value = rough
    if glow:
        l.new(colour.outputs["Color"], shader.inputs["Emission Color"])
        shader.inputs["Emission Strength"].default_value = glow
    return m


def cloth():
    return material("Cloth")


def gold():
    return material("Gold", metal=0.75, rough=0.35, dirt=0.15)


def plain():
    return material("Plain", rough=0.8, dirt=0.45)


def mesh(name, points, faces, colours, mat, smooth=True):
    data = bpy.data.meshes.new(name)
    data.from_pydata([tuple(p) for p in points], [], faces)
    layer = data.color_attributes.new("Colour", "FLOAT_COLOR", "CORNER")
    for face, colour in zip(data.polygons, colours):
        face.use_smooth = smooth
        for corner in face.loop_indices:
            layer.data[corner].color = (*colour, 1)
    data.materials.append(mat)
    obj = bpy.data.objects.new(name, data)
    bpy.context.scene.collection.objects.link(obj)
    return obj


def sheet(name, place, colour, across, along, mat=None):
    """A surface. place(u, v) and colour(u, v) get numbers from 0 to 1."""
    points = [place(i / across, j / along) for j in range(along + 1) for i in range(across + 1)]
    faces, colours = [], []
    for j in range(along):
        for i in range(across):
            a = j * (across + 1) + i
            faces.append((a, a + 1, a + across + 2, a + across + 1))
            colours.append(colour((i + 0.5) / across, (j + 0.5) / along))
    return mesh(name, points, faces, colours, mat or cloth())


def rod(a, b, radius, colour, mat=None, end=None, sides=10):
    a, b = Vector(a), Vector(b)
    end = radius if end is None else end
    turn = (b - a).to_track_quat("Z", "Y")
    points, faces = [], []
    for centre, r in ((a, radius), (b, end)):
        points += [centre + turn @ Vector((math.cos(k * math.tau / sides) * r, math.sin(k * math.tau / sides) * r, 0)) for k in range(sides)]
    faces = [(k, (k + 1) % sides, sides + (k + 1) % sides, sides + k) for k in range(sides)] + [tuple(range(sides))[::-1], tuple(range(sides, 2 * sides))]
    return mesh("Rod", points, faces, [colour] * len(faces), mat or plain())


def rope(a, b, sag=0.0, radius=0.016, colour=ROPE):
    a, b = Vector(a), Vector(b)
    points = [a.lerp(b, k / 6) - Vector((0, 0, sag * math.sin(math.pi * k / 6))) for k in range(7)]
    for p, q in zip(points, points[1:]):
        rod(p, q, radius, colour, sides=6)


def peg(x, y):
    way = Vector((x, y - 2, 0)).normalized()
    rod((x, y, 0), Vector((x, y, 0.20)) + way * 0.08, 0.035, WOOD_LIGHT, end=0.045)


def ball(place, radius, colour, mat=None, stretch=1.0):
    return sheet("Ball", lambda u, v: Vector(place) + Vector((math.cos(u * math.tau) * math.sin(v * math.pi) * radius,
                 math.sin(u * math.tau) * math.sin(v * math.pi) * radius, math.cos(v * math.pi) * radius * stretch)), lambda u, v: colour, 20, 12, mat)


def box(low, high, colour, mat=None, turn=0.0, bevel=0.0):
    low, high = Vector(low), Vector(high)
    c = (low + high) / 2
    points = []
    for x in (low.x, high.x):
        for y in (low.y, high.y):
            for z in (low.z, high.z):
                p = Vector((x, y, z)) - c
                points.append(c + Vector((p.x * math.cos(turn) - p.y * math.sin(turn), p.x * math.sin(turn) + p.y * math.cos(turn), p.z)))
    faces = [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)]
    obj = mesh("Box", points, faces, [colour] * 6, mat or plain(), smooth=False)
    if bevel:
        m = obj.modifiers.new("Bevel", "BEVEL")
        m.width, m.segments = bevel, 2
    return obj


def barrel(x, y, height=0.75, radius=0.27):
    def side(v):
        return radius * (0.84 + 0.16 * math.sin(math.pi * v))
    sheet("Barrel", lambda u, v: Vector((x + math.cos(u * math.tau) * side(v), y + math.sin(u * math.tau) * side(v), v * height)),
          lambda u, v: STEEL if 0.14 < v < 0.24 or 0.76 < v < 0.86 else tuple(c * (0.8 if int(u * 14) % 2 else 1.05) for c in WOOD_LIGHT), 28, 20, plain())
    rod((x, y, height * 0.95), (x, y, height * 0.97), radius * 0.82, WOOD_LIGHT, sides=20)


def lantern(place):
    x, y, z = place
    rod((x, y, z), (x, y, z - 0.10), 0.012, STEEL)
    rod((x, y, z - 0.10), (x, y, z - 0.16), 0.03, (0.05, 0.05, 0.06), end=0.09)
    rod((x, y, z - 0.16), (x, y, z - 0.34), 0.07, (1.0, 0.33, 0.05), material("Glow", glow=1.3, dirt=0))
    rod((x, y, z - 0.34), (x, y, z - 0.38), 0.09, (0.05, 0.05, 0.06))
    light(Vector((x, y - 0.18, z - 0.25)), 3)


def light(place, power, colour=(1.0, 0.55, 0.22), size=0.12):
    data = bpy.data.lights.new("Lamp", "POINT")
    data.energy, data.color, data.shadow_soft_size = power, colour, size
    obj = bpy.data.objects.new("Lamp", data)
    obj.location = place
    bpy.context.scene.collection.objects.link(obj)


def shield(x, y, z, size=0.34):
    """The arms of the Duchy: a rose over a sword, on blue."""
    def outline(v):
        return (1.0 if v < 0.45 else math.sqrt(max(1 - ((v - 0.45) / 0.55) ** 2, 0))) * size * 0.8

    def layer(scale, depth, colour, mat):
        sheet("Shield", lambda u, v: Vector((x + (u * 2 - 1) * outline(v) * scale, y - depth - 0.05 * (1 - (u * 2 - 1) ** 2), z + (0.5 - v) * 2 * size * scale)),
              lambda u, v: colour, 14, 22, mat)
    layer(1.0, 0.0, GOLD, gold())
    layer(0.80, 0.03, BLUE_LIGHT, cloth())
    front = y - 0.13
    rod((x, front, z + size * 0.55), (x, front, z - size * 0.62), 0.028, (0.8, 0.83, 0.9), end=0.012)
    rod((x - size * 0.3, front, z - size * 0.02 + 0.10), (x + size * 0.3, front, z - size * 0.02 + 0.10), 0.022, GOLD)
    for k in range(5):
        a = k * math.tau / 5 + 0.3
        ball((x + math.cos(a) * 0.055, front - 0.03, z + math.sin(a) * 0.055 - 0.04), 0.055, (0.75, 0.04, 0.08), plain())


def crumple(p, size=0.03, scale=1.7):
    return p + Vector((0, 0, noise.noise(p * scale) * size))


def flag(name, tip, length, height, tail, colour, trim=GOLD, shield_on=False):
    """The top of a pole where a flag hangs. The flag itself is drawn apart, so that the game can wave it."""
    flags.setdefault(name, []).append({"at": tip, "length": length, "height": height, "tail": tail, "colour": colour, "trim": trim, "arms": shield_on})


# ----------------------------------------------------------------------------------------------------------------------

def pavilion():
    """The main tent: round, in the colours of the Duchy, with a second roof on top."""
    cx, cy, wall, eave = 0.0, 2.05, 2.0, 2.32
    sides = 16
    door = math.radians(23)

    def around(u, r, z):
        a = -math.pi / 2 + (u - 0.5) * math.tau
        return Vector((cx + math.cos(a) * r, cy + math.sin(a) * r, z))

    def panel(u):
        return int(u * sides + 0.5) % 2 == 0

    # Walls, with folds, from one side of the door round to the other.
    opening = door / math.tau
    def wall_u(u):
        return 0.5 + opening + u * (1 - 2 * opening)
    def wall_colour(u, v):
        if v < 0.05:
            return tuple(c * 0.45 for c in CREAM_DARK)
        if 0.84 < v < 0.89:
            return GOLD
        if v > 0.89:
            return BLUE
        return LINEN if panel(wall_u(u)) else BLUE_LIGHT
    sheet("Wall", lambda u, v: around(wall_u(u), wall + 0.05 * math.cos(wall_u(u) * math.tau * sides * 2) * (1.15 - v) + 0.10 * (1 - v) ** 3, v * 1.95), wall_colour, 256, 20)

    # Inside: dark, with a warm light and a carpet that comes out of the door.
    sheet("Inside", lambda u, v: around(u, wall - 0.12, v * 1.9), lambda u, v: (0.045, 0.022, 0.014), 64, 4)
    sheet("Floor", lambda u, v: around(u, v * 1.98, 0.01), lambda u, v: (0.05, 0.028, 0.018), 48, 2)
    sheet("Carpet", lambda u, v: Vector(((u * 2 - 1) * 0.46, -0.42 + v * 2.3, 0.025 + 0.01 * math.sin(v * 21))),
          lambda u, v: GOLD if abs(u - 0.5) > 0.38 and abs(u - 0.5) < 0.45 or v < 0.03 else (0.42, 0.025, 0.05), 20, 40)
    light((0, 1.6, 1.3), 38)
    box((-0.42, 2.0, 0), (0.42, 2.5, 0.62), WOOD_LIGHT)
    ball((0.18, 2.05, 0.68), 0.07, (1.0, 0.4, 0.08), material("Glow", glow=1.3, dirt=0))

    # Curtains, tied to the sides.
    for s in (-1, 1):
        x0 = math.sin(door) * wall
        def curtain(u, v, s=s):
            tie = 1 - 0.62 * math.exp(-((v - 0.42) / 0.20) ** 2)
            width = 0.44 * tie * (1.05 - 0.15 * v)
            return Vector((s * (x0 + 0.05 - u * width), 0.16 - 0.10 * tie * (1 - u) + 0.045 * math.sin(u * 22), v * 1.9))
        sheet("Curtain", curtain, lambda u, v: GOLD if 0.38 < v < 0.46 else BLUE if u > 0.88 else LINEN, 40, 40)

    # The roof: high in the middle, sagging between its ribs, with a scalloped edge.
    def roof(low_r, low_z, top_r, top_z, sag, power):
        def place(u, v):
            r = low_r + (top_r - low_r) * v
            z = low_z + (top_z - low_z) * v ** power
            fold = abs(math.sin(u * math.pi * sides))
            return crumple(around(u, r * (1 - sag * 0.4 * fold * (1 - v)), z - sag * fold * (1 - v * 0.8)), 0.02)
        return place

    def roof_colour(u, v):
        edge = abs((u * sides) % 1 - 0.5)
        if edge > 0.465:
            return GOLD
        return BLUE_LIGHT if int(u * sides) % 2 else CREAM

    def valance(low_r, z, drop):
        def place(u, v):
            wave = abs(math.sin(u * math.pi * sides * 2))
            fold = abs(math.sin(u * math.pi * sides))
            return around(u, low_r * (1 - 0.04 * fold) + 0.03, z - 0.10 * fold - v * drop * (0.5 + 0.5 * wave))
        def colour(u, v):
            return GOLD if v > 0.80 or v < 0.10 else (CREAM if int(u * sides) % 2 else BLUE)
        sheet("Valance", place, colour, 320, 10)

    lower = roof(eave, 1.98, 0.62, 3.25, 0.10, 1.25)
    sheet("Roof", lower, roof_colour, 256, 40)
    valance(eave, 2.0, 0.30)
    sheet("Roof", roof(0.98, 3.22, 0.05, 4.35, 0.06, 1.35), roof_colour, 256, 30)
    valance(0.98, 3.24, 0.20)
    for k in range(sides):
        a = around((k + 0.5) / sides if False else k / sides, eave + 0.05, 1.98)
        ball(a, 0.05, GOLD, gold())
    ball((cx, cy, 4.40), 0.11, GOLD, gold())
    ball((cx, cy, 4.55), 0.06, GOLD, gold())

    # Ropes to pegs, and what stands at the door.
    for degrees in (-152, -128, -52, -28, 0, 180, 24, 156):
        a = math.radians(degrees)
        way = Vector((math.cos(a), math.sin(a), 0))
        start, end = Vector((cx, cy, 1.95)) + way * (eave + 0.02), Vector((cx, cy, 0.14)) + way * (eave + 0.62)
        rope(start, end, 0.04)
        peg(end.x, end.y)
    for s in (-1, 1):
        x = s * 0.92
        rod((x, -0.16, 0), (x, -0.16, 2.12), 0.055, WOOD_LIGHT)
        ball((x, -0.16, 2.17), 0.085, GOLD, gold())
        lantern((s * 1.04, -0.30, 1.74))
        rod((x, -0.16, 1.76), (s * 1.06, -0.31, 1.76), 0.022, WOOD)
    shield(0, -0.40, 2.12)
    rod((cx, cy, 4.3), (cx, cy, 5.45), 0.032, WOOD_LIGHT)
    ball((cx, cy, 5.48), 0.06, GOLD, gold())
    flag("Tent", (cx, cy, 5.40), 1.18, 0.62, 0.30, BLUE_LIGHT, shield_on=True)


def ridge_tent():
    """A soldier's tent: a ridge on two poles, open at the front, with a bed of straw."""
    half, length, top = 1.15, 2.0, 1.95
    ridge = lambda v: top - 0.09 * math.sin(math.pi * v)
    for s in (-1, 1):
        def side(u, v, s=s):
            drop = u ** 1.12
            sag = 0.06 * math.sin(math.pi * u) * (0.6 + 0.4 * math.cos(v * math.tau * 3))
            return crumple(Vector((s * (half * u - sag), v * length, ridge(v) * (1 - drop) + 0.03)), 0.03)
        def colour(u, v):
            if u > 0.93:
                return CREAM_DARK
            if v < 0.055 or 0.80 < u < 0.86:
                return BLUE_LIGHT
            return tuple(c * (0.90 if int(v * 5) % 2 else 1.0) for c in CREAM)
        sheet("Side", side, colour, 40, 60)
    sheet("Back", lambda u, v: Vector(((u * 2 - 1) * half * (1 - v) * 0.98, length - 0.03, v * top * 0.95)), lambda u, v: CREAM_DARK, 8, 8)
    sheet("Floor", lambda u, v: Vector(((u * 2 - 1) * half * 0.93, 0.02 + v * length * 0.95, 0.012)), lambda u, v: (0.045, 0.026, 0.016), 2, 2)
    # Flaps, folded back over the front edge.
    for s in (-1, 1):
        def flap(u, v, s=s):
            height = v * top * 0.90
            edge = half * (1 - v * 0.90)
            return Vector((s * (edge - 0.02 - u * 0.36 * (1 - v) * (1 + 0.4 * math.sin(v * 5))), -0.05 - 0.16 * math.sin(u * math.pi * 0.7) * (1 - v), height + 0.02))
        sheet("Flap", flap, lambda u, v: BLUE_LIGHT if u > 0.86 else LINEN, 16, 30)
    # Bed, blanket and pack.
    sheet("Straw", lambda u, v: Vector((-0.42 + (u * 2 - 1) * 0.34, 0.25 + v * 1.5, 0.05 + 0.10 * math.sin(math.pi * u) + 0.03 * noise.noise(Vector((u * 9, v * 20, 0))))), lambda u, v: (0.62, 0.42, 0.14), 14, 30)
    sheet("Blanket", lambda u, v: Vector((-0.42 + (u * 2 - 1) * 0.36, 0.55 + v * 0.95, 0.09 + 0.12 * math.sin(math.pi * u))), lambda u, v: RED if int(v * 7) % 3 else (0.7, 0.6, 0.42), 14, 21)
    ball((0.45, 0.55, 0.17), 0.20, HIDE, plain(), 0.85)
    light((0.05, 0.75, 1.05), 9)
    for y in (-0.03, length + 0.02):
        rod((0, y, 0), (0, y, top + 0.24), 0.045, WOOD_LIGHT)
    ball((0, -0.03, top + 0.27), 0.06, GOLD, gold())
    rod((0, -0.12, top + 0.02), (0, length + 0.1, top - 0.0), 0.035, WOOD)
    for s in (-1, 1):
        rope((0, -0.03, top + 0.1), (s * 0.95, -0.62, 0.12), 0.02)
        peg(s * 0.95, -0.62)
        for y in (0.35, 1.0, 1.65):
            rope((s * half * 0.98, y, 0.08), (s * (half + 0.30), y, 0.06), 0)
            peg(s * (half + 0.30), y)
    # A shield and a spear lean on it.
    rod((1.18, 0.10, 0), (0.72, 0.22, 1.72), 0.025, WOOD_LIGHT)
    rod((0.72, 0.22, 1.72), (0.655, 0.237, 1.96), 0.05, STEEL, material("Steel", metal=0.6, rough=0.4), end=0.004)


def bell_tent():
    """A tall round tent of hides and old canvas, with a smoking hole and patches."""
    cy, r, top = 1.28, 1.28, 2.75
    sides = 12
    door = 0.05

    def around(u, radius, z):
        a = -math.pi / 2 + (u - 0.5) * math.tau
        return Vector((math.cos(a) * radius, cy + math.sin(a) * radius, z))

    patches = [(0.30, 0.34, 0.035, 0.08, HIDE), (0.66, 0.52, 0.05, 0.07, BLUE_LIGHT), (0.60, 0.20, 0.03, 0.06, CREAM_DARK), (0.40, 0.62, 0.045, 0.06, HIDE)]

    def place(u, v):
        w = 0.5 + door + u * (1 - 2 * door)
        # The edges of the door are pulled apart at the bottom.
        fold = abs(math.sin(w * math.pi * sides))
        radius = (r * (1 - v) ** 0.92 + 0.13 * v) * (1 - 0.05 * fold * (1 - v))
        return crumple(around(w, radius, 0.02 + v * top), 0.035, 2.2)

    def colour(u, v):
        w = (0.5 + door + u * (1 - 2 * door)) % 1
        for pu, pv, du, dv, c in patches:
            if abs(w - pu) < du and abs(v - pv) < dv:
                return ROPE if abs(w - pu) > du * 0.82 or abs(v - pv) > dv * 0.84 else c
        if v < 0.09:
            return HIDE
        if 0.09 < v < 0.115 or 0.78 < v < 0.80:
            return RED
        if v > 0.80:
            return HIDE
        base = CREAM if int(w * sides) % 2 else (0.66, 0.50, 0.31)
        return tuple(c * (0.8 if abs((w * sides) % 1 - 0.5) > 0.46 else 1) for c in base)
    sheet("Bell", place, colour, 180, 60)
    sheet("Floor", lambda u, v: Vector(((u * 2 - 1) * 0.8, cy + (v * 2 - 1) * 1.05, 0.012)), lambda u, v: (0.045, 0.026, 0.016), 2, 2)
    sheet("Inside", lambda u, v: around(u, (r - 0.10) * (1 - v) + 0.02, v * top * 0.93), lambda u, v: (0.04, 0.021, 0.013), 40, 6)
    light((0, 0.9, 0.45), 9)
    for s in (-1, 1):
        def flap(u, v, s=s):
            edge = math.sin(door * math.tau) * r * (1 - v * 0.94) + 0.03
            out = 0.34 * u * (1 - v) ** 0.8
            return Vector((s * (edge + out * 0.95), 0.10 + v * 1.06 - out * 0.42 + 0.03 * math.sin(u * 9), 0.04 + v * top * 0.72))
        sheet("Flap", flap, lambda u, v: RED if u > 0.88 else HIDE, 12, 30)
    # Poles that stick out of the top.
    for k in range(6):
        a = k * math.tau / 6 + 0.4
        rod((math.cos(a) * 0.10, cy + math.sin(a) * 0.10, top - 0.25), (-math.cos(a) * -0.24, cy + math.sin(a) * 0.24, top + 0.42), 0.028, WOOD_LIGHT, end=0.018)
    for z in (top - 0.12, top - 0.04):
        rod((0, cy, z), (0, cy, z + 0.05), 0.17, ROPE, sides=16)
    for degrees in (-155, -125, -55, -25, 5, 175):
        a = math.radians(degrees)
        way = Vector((math.cos(a), math.sin(a), 0))
        end = Vector((0, cy, 0.05)) + way * (r + 0.26)
        rope(Vector((0, cy, 0.10)) + way * (r - 0.05), end, 0)
        peg(end.x, end.y)
    # Firewood and a pot at the door.
    for k, (x, z) in enumerate(((0.86, 0.07), (1.0, 0.07), (0.93, 0.19))):
        rod((x, -0.10 - 0.02 * k, z), (x + 0.03, 0.32, z), 0.068, WOOD_LIGHT if k % 2 else WOOD, sides=9)
    ball((-0.80, -0.05, 0.16), 0.17, (0.30, 0.13, 0.07), plain(), 0.95)
    rod((-0.80, -0.05, 0.27), (-0.80, -0.05, 0.34), 0.08, (0.36, 0.16, 0.08), end=0.11)


def supply_tent():
    """The tent of a trader or quartermaster: square, with a striped awning over crates and barrels."""
    half, front, back, wall, top = 1.18, 0.72, 2.45, 1.55, 2.45
    middle = (front + back) / 2

    def striped(k):
        return BLUE_LIGHT if k % 2 else LINEN
    # Walls on three sides, and a dark inside.
    for s in (-1, 1):
        sheet("Wall", lambda u, v, s=s: Vector((s * (half + 0.03 * math.cos(u * 26) * (1 - v)), front + u * (back - front), v * wall)), lambda u, v: CREAM_DARK if v < 0.06 else CREAM, 30, 10)
    sheet("Wall", lambda u, v: Vector(((u * 2 - 1) * half, back, v * wall)), lambda u, v: CREAM_DARK, 4, 4)
    sheet("Floor", lambda u, v: Vector(((u * 2 - 1) * half, front + v * (back - front), 0.012)), lambda u, v: (0.045, 0.026, 0.016), 2, 2)
    # Front wall with a wide opening, its curtain rolled up.
    for s in (-1, 1):
        sheet("Front", lambda u, v, s=s: Vector((s * (half - u * 0.42), front + 0.03 * math.sin(u * 14), v * wall)), lambda u, v: BLUE_LIGHT if u > 0.88 else CREAM_DARK if v < 0.06 else CREAM, 14, 10)
    rod((-half * 0.66, front - 0.03, wall - 0.12), (half * 0.66, front - 0.03, wall - 0.12), 0.085, LINEN, cloth())
    for x in (-0.4, 0.4):
        rod((x - 0.03, front - 0.03, wall - 0.12), (x + 0.03, front - 0.03, wall - 0.12), 0.10, RED, cloth())
    # A roof with four sides.
    stripes = 9
    apex = Vector((0, middle, top))
    corners = [Vector((-half - 0.14, front - 0.12, wall)), Vector((half + 0.14, front - 0.12, wall)), Vector((half + 0.14, back + 0.12, wall)), Vector((-half - 0.14, back + 0.12, wall))]
    for k in range(4):
        a, b = corners[k], corners[(k + 1) % 4]
        def slope(u, v, a=a, b=b):
            edge = a.lerp(b, u)
            p = edge.lerp(apex, v)
            return crumple(p - Vector((0, 0, 0.20 * math.sin(math.pi * v) * 0.8 + 0.07 * math.sin(math.pi * u) * (1 - v))), 0.02)
        sheet("Roof", slope, lambda u, v: GOLD if abs(u - 0.5) > 0.485 else (BLUE_LIGHT if v < 0.10 else CREAM if v < 0.90 else BLUE), 60, 30)
        def edge(u, v, a=a, b=b):
            out = (b - a).cross(Vector((0, 0, 1))).normalized() * 0.03
            return a.lerp(b, u) + out - Vector((0, 0, 0.07 * math.sin(math.pi * u) + v * (0.10 + 0.10 * abs(math.sin(u * math.pi * stripes)))))
        sheet("Edge", edge, lambda u, v: GOLD if v > 0.75 else BLUE, 120, 6)
    ball(apex + Vector((0, 0, 0.05)), 0.08, GOLD, gold())
    rod(apex, apex + Vector((0, 0, 0.72)), 0.026, WOOD_LIGHT)
    ball(apex + Vector((0, 0, 0.74)), 0.05, GOLD, gold())
    flag("SupplyTent", tuple(apex + Vector((0, 0, 0.70))), 0.72, 0.38, 0.0, (0.26, 0.015, 0.03))
    # The awning.
    def awning(u, v):
        return Vector(((u * 2 - 1) * (half + 0.02), front - 0.08 - v * 0.98, wall - 0.06 - v * 0.24 - 0.10 * math.sin(math.pi * v) - 0.02 * abs(math.sin(u * math.pi * stripes))))
    sheet("Awning", awning, lambda u, v: striped(int(u * stripes)), 90, 20)
    sheet("AwningEdge", lambda u, v: awning(u, 1) - Vector((0, 0.01, v * (0.08 + 0.12 * abs(math.sin(u * math.pi * stripes))))), lambda u, v: GOLD if v > 0.78 else striped(int(u * stripes)), 144, 6)
    for s in (-1, 1):
        x = s * (half - 0.04)
        rod((x, front - 1.03, 0), (x, front - 1.03, wall - 0.22), 0.042, WOOD_LIGHT)
        ball((x, front - 1.03, wall - 0.20), 0.06, GOLD, gold())
        end = Vector((s * (half + 0.42), front - 1.42, 0.12))
        rope((x, front - 1.03, wall - 0.26), end, 0.03)
        peg(end.x, end.y)
    # Goods.
    box((-0.98, -0.02, 0), (-0.44, 0.48, 0.50), WOOD_LIGHT, turn=0.12, bevel=0.03)
    box((-0.98, 0.20, 0.50), (-0.58, 0.56, 0.86), tuple(c * 1.25 for c in WOOD_LIGHT), turn=-0.2, bevel=0.03)
    barrel(0.80, 0.22)
    ball((0.34, 0.20, 0.17), 0.19, (0.52, 0.38, 0.20), plain(), 0.95)
    ball((0.30, 0.15, 0.36), 0.08, (0.52, 0.38, 0.20), plain(), 1.1)
    lantern((-0.02, front - 0.75, wall - 0.30))
    light((0, front + 0.5, 1.0), 14)


TENTS = {"Tent": pavilion, "RidgeTent": ridge_tent, "BellTent": bell_tent, "SupplyTent": supply_tent}


# ----------------------------------------------------------------------------------------------------------------------

def on_screen(p):
    """Pixels from the origin in the picture."""
    a = math.radians(PITCH)
    return p[0] * PIXELS_PER_METRE, -(p[1] * math.sin(a) + p[2] * math.cos(a)) * PIXELS_PER_METRE


def set_up():
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    try:
        preferences = bpy.context.preferences.addons["cycles"].preferences
        preferences.compute_device_type = "OPTIX"
        preferences.get_devices()
        for device in preferences.devices:
            device.use = True
        scene.cycles.device = "GPU"
    except Exception as problem:
        print("Rendering without the graphics card:", problem)
    scene.cycles.samples = 32
    scene.cycles.use_denoising = True
    scene.render.film_transparent = True
    scene.view_settings.view_transform = "Standard"
    scene.view_settings.look = "Medium High Contrast"
    scene.render.resolution_x = scene.render.resolution_y = SIZE * DETAIL
    scene.world = bpy.data.worlds.new("World")
    scene.world.use_nodes = True
    sky = scene.world.node_tree.nodes["Background"]
    sky.inputs["Color"].default_value = (0.62, 0.70, 1.0, 1)
    sky.inputs["Strength"].default_value = 0.42
    sun = bpy.data.lights.new("Sun", "SUN")
    sun.energy, sun.color, sun.angle = 3.1, (1.0, 0.93, 0.80), 0.12
    obj = bpy.data.objects.new("Sun", sun)
    obj.rotation_euler = Vector((0.62, 0.85, -1.15)).to_track_quat("-Z", "Y").to_euler()
    scene.collection.objects.link(obj)
    camera = bpy.data.objects.new("Camera", bpy.data.cameras.new("Camera"))
    camera.data.type = "ORTHO"
    camera.data.ortho_scale = SIZE / PIXELS_PER_METRE
    camera.rotation_euler = (math.radians(90 - PITCH), 0, 0)
    turn = camera.rotation_euler.to_matrix()
    camera.location = turn @ Vector(((SIZE / 2 - ORIGIN[0]) / PIXELS_PER_METRE, (ORIGIN[1] - SIZE / 2) / PIXELS_PER_METRE, 30))
    scene.collection.objects.link(camera)
    scene.camera = camera


def render(path):
    """Gives the picture in game pixels, as rows from the top with values from 0 to 1."""
    bpy.context.scene.render.filepath = path
    bpy.ops.render.render(write_still=True)
    image = bpy.data.images.load(path)
    w, h = image.size
    data = np.empty(w * h * 4, dtype=np.float32)
    image.pixels.foreach_get(data)
    bpy.data.images.remove(image)
    data = data.reshape(h, w, 4)[::-1]
    data[..., :3] *= data[..., 3:]
    data = data.reshape(h // DETAIL, DETAIL, w // DETAIL, DETAIL, 4).mean(axis=(1, 3))
    data[..., :3] /= np.maximum(data[..., 3:], 1e-4)
    return data


def save(path, data):
    h, w = data.shape[:2]
    image = bpy.data.images.new("Out", w, h, alpha=True)
    image.pixels.foreach_set(np.clip(data[::-1], 0, 1).astype(np.float32).ravel())
    image.filepath_raw = path
    image.file_format = "PNG"
    image.save()
    bpy.data.images.remove(image)


def finish(data):
    """Hard edges and a dark outline, like the characters and the texture pack."""
    data = np.pad(data, ((1, 1), (1, 1), (0, 0)))
    solid = data[..., 3] > 0.5
    colour = data[..., :3]
    # A little sharper: the shrinking blurs what is one pixel wide.
    around = sum(np.roll(np.roll(colour, y, 0), x, 1) for x in (-1, 0, 1) for y in (-1, 0, 1)) / 9
    sharp = np.clip(colour + (colour - around) * 0.55, 0, 1)
    near = np.zeros_like(solid)
    for x, y in ((1, 0), (-1, 0), (0, 1), (0, -1)):
        near |= np.roll(np.roll(solid, y, 0), x, 1)
    out = np.zeros_like(data)
    out[solid, :3], out[solid, 3] = sharp[solid], 1
    edge = near & ~solid
    out[edge, :3], out[edge, 3] = np.array(OUTLINE) / 255, 1
    return out[1:-1, 1:-1]


def draw_flag(f):
    """Flat, with room above and below for the waves. The pole is at the left edge."""
    w, h = round(f["length"] * PIXELS_PER_METRE), round(f["height"] * PIXELS_PER_METRE * math.cos(math.radians(PITCH)) * 1.15)
    room = 5
    k = 6
    data = np.zeros(((h + room * 2) * k, (w + 3) * k, 4), dtype=np.float32)
    linear = lambda c: np.array([1.055 * v ** (1 / 2.4) - 0.055 if v > 0.0031 else v * 12.92 for v in c])
    colour, trim = linear([c * 1.5 for c in f["colour"]]), linear(GOLD)
    for y in range(data.shape[0]):
        for x in range(data.shape[1]):
            u, v = x / (w * k), (y / k - room) / h
            if not 0 <= v <= 1 or u > 1:
                continue
            side = abs(v - 0.5) * 2
            # A swallowtail, or a pointed pennant.
            end = 1 - f["tail"] * (1 - side) if f["tail"] else 1 - side
            if u > end:
                continue
            edge = min(v * h, (1 - v) * h, (end - u) * w * (1 if f["tail"] else 0.5))
            c = trim if edge < 2.0 else colour
            if f["arms"]:
                dx, dy = (u - 0.36) * w, (v - 0.5) * h
                a = math.atan2(dy, dx)
                if math.hypot(dx, dy) < 5.4 + 1.1 * math.cos(5 * a):
                    c = np.array((0.86, 0.80, 0.68)) if math.hypot(dx, dy) > 1.9 else trim
            data[y, x, :3], data[y, x, 3] = c, 1
    data[..., :3] *= data[..., 3:]
    small = data.reshape(h + room * 2, k, w + 3, k, 4).mean(axis=(1, 3))
    small[..., :3] /= np.maximum(small[..., 3:], 1e-4)
    return finish(small), room


def main():
    wanted = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    os.makedirs(HERE, exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    places_path = os.path.join(HERE, "places.json")
    places = json.load(open(places_path)) if wanted and os.path.exists(places_path) else {"origin": ORIGIN, "flags": {}}
    big = os.path.join(bpy.app.tempdir, "render.png")
    first = True
    for name, build in TENTS.items():
        if wanted and name not in wanted:
            continue
        if not first:
            bpy.ops.wm.read_factory_settings(use_empty=True)
        first = False
        bpy.context.scene.name = name
        random.seed(1)
        set_up()
        build()
        picture = finish(render(big))
        save(os.path.join(HERE, name + ".png"), picture)
        ground = sheet("Ground", lambda u, v: Vector(((u * 2 - 1) * 6, -4 + v * 12, 0)), lambda u, v: (0.3, 0.3, 0.3), 1, 1)
        ground.is_shadow_catcher = True
        for obj in bpy.context.scene.objects:
            if obj.type == "MESH" and obj is not ground:
                obj.visible_camera = False
            elif obj.type == "LIGHT" and obj.data.type == "POINT":
                obj.hide_render = True
        shadow = render(big)
        alpha = np.clip(shadow[..., 3] * 0.75, 0, 0.5)
        shade = np.zeros_like(shadow)
        shade[..., 3] = np.where(alpha > 0.10, alpha, 0)
        save(os.path.join(HERE, name + "Shadow.png"), shade)
        for obj in bpy.context.scene.objects:
            obj.visible_camera = True
        for k, f in enumerate(flags.get(name, [])):
            drawn, room = draw_flag(f)
            save(os.path.join(HERE, name + "Flag.png"), drawn)
            x, y = on_screen(f["at"])
            places["flags"][name] = [round(x), round(y) - room]
        bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, name + ".blend"), compress=True, copy=True)
        print("TENT", name)
    if wanted and os.path.exists(places_path):
        places["flags"] = {**json.load(open(places_path))["flags"], **places["flags"]}  # Others may be rendered at the same time.
    json.dump(places, open(places_path, "w"), indent=1)


if __name__ == "__main__":
    main()
