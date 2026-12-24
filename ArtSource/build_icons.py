"""Models the icons of the game from a set of props and renders them.

    blender --background --factory-startup --python ArtSource/build_icons.py [-- Name ...]

Every icon is a function in ICONS. Those of weapons, shields and armour show the model from build_characters.py that the
character wears, so run this again for an item whose model changed; they go to the folder Items. Without names all of them are made. They are written to
Sprites/UI/Icons as SVG files with the picture inside: Godot redraws those at the real screen resolution, and the
scenes that use them keep the size that the file gives.

x goes right, y up and z towards the viewer. An icon fills -1 to 1.
"""
import base64
import math
import os
import random
import sys
from contextlib import contextmanager

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy
import numpy as np
from mathutils import Matrix, Vector, noise

import build_characters as models
from rose import petals

HERE = os.path.dirname(os.path.abspath(__file__))
TARGET = os.path.join(HERE, "..", "Sprites", "UI", "Icons")
RESOLUTION = 192
SAMPLES = 40
VIEW = 2.34  # How much of the world an icon shows.
SIZES = {"AttackArrow": 56, "Coin": 34, "Heart": 36, "Mana": 36, "Quill": 48, "Scroll": 64, "ScrollClosed": 64, "WaxSeal": 28}

place = Matrix.Identity(4)


@contextmanager
def at(x=0.0, y=0.0, z=0.0, turn=0.0, size=1.0, tip=0.0, yaw=0.0):
    """What is made inside is moved, turned in the picture (degrees), and tipped back or to the side."""
    global place
    before = place
    place = (before @ Matrix.Translation((x, y, z)) @ Matrix.Rotation(math.radians(turn), 4, "Z")
             @ Matrix.Rotation(math.radians(tip), 4, "X") @ Matrix.Rotation(math.radians(yaw), 4, "Y") @ Matrix.Scale(size, 4))
    yield
    place = before


# ---------------------------------------------------------------------------------------------------------- materials

def material(name, colour, rough=0.4, metal=0.0, glow=0.0, coat=0.0, vary=0.0, clear=0.0, scale=5.0, dark=0.45, creases=False):
    if name in bpy.data.materials:
        return bpy.data.materials[name]
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nodes, links = m.node_tree.nodes, m.node_tree.links
    shader = nodes["Principled BSDF"]
    inputs = shader.inputs
    inputs["Base Color"].default_value = (*colour, 1)
    inputs["Roughness"].default_value = rough
    inputs["Metallic"].default_value = metal
    inputs["Coat Weight"].default_value = coat
    inputs["Coat Roughness"].default_value = 0.08
    inputs["Alpha"].default_value = 1 - clear
    if glow:
        # Brighter in the middle and deeper at the edges, which keeps the shape visible.
        facing = nodes.new("ShaderNodeLayerWeight")
        facing.inputs["Blend"].default_value = 0.42
        ramp = nodes.new("ShaderNodeValToRGB")
        ramp.color_ramp.elements[0].color = (*colour, 1)
        ramp.color_ramp.elements[1].color = (*(c ** 1.5 * 0.30 for c in colour), 1)
        ramp.color_ramp.elements[1].position = 0.85
        links.new(facing.outputs["Facing"], ramp.inputs["Fac"])
        links.new(ramp.outputs["Color"], inputs["Emission Color"])
        inputs["Emission Strength"].default_value = glow
    if vary:
        where = nodes.new("ShaderNodeTexCoord")
        spots = nodes.new("ShaderNodeTexNoise")
        spots.inputs["Scale"].default_value, spots.inputs["Detail"].default_value = scale, 5
        ramp = nodes.new("ShaderNodeMapRange")
        ramp.inputs["From Min"].default_value, ramp.inputs["From Max"].default_value = 0.35, 0.65
        ramp.inputs["To Min"].default_value, ramp.inputs["To Max"].default_value = 1 - vary, 1.1
        times = nodes.new("ShaderNodeVectorMath")
        times.operation = "SCALE"
        times.inputs[0].default_value = colour
        links.new(where.outputs["Object"], spots.inputs["Vector"])
        links.new(spots.outputs["Fac"], ramp.inputs["Value"])
        links.new(ramp.outputs["Result"], times.inputs["Scale"])
        links.new(times.outputs[0], inputs["Base Color"])
    if metal or creases:
        # Dirt in the corners, which makes engraving readable at a small size.
        dirt = nodes.new("ShaderNodeAmbientOcclusion")
        dirt.inputs["Distance"].default_value = 0.16
        dirt.samples = 8
        curve = nodes.new("ShaderNodeMapRange")
        curve.inputs["From Min"].default_value, curve.inputs["From Max"].default_value = 0.25, 0.9
        curve.inputs["To Min"].default_value, curve.inputs["To Max"].default_value = 1 - dark, 1
        times = nodes.new("ShaderNodeVectorMath")
        times.operation = "SCALE"
        times.inputs[0].default_value = colour
        links.new(dirt.outputs["AO"], curve.inputs["Value"])
        links.new(curve.outputs["Result"], times.inputs["Scale"])
        links.new(times.outputs[0], inputs["Base Color"])
    return m


def gold(): return material("Gold", (1.0, 0.58, 0.14), 0.26, 1.0, dark=0.8)
def bronze(): return material("Bronze", (0.52, 0.24, 0.07), 0.36, 1.0, dark=0.8)
def steel(): return material("Steel", (0.72, 0.77, 0.88), 0.24, 1.0, dark=0.7)
def iron(): return material("Iron", (0.22, 0.24, 0.30), 0.38, 1.0, dark=0.7)
def wood(): return material("Wood", (0.30, 0.13, 0.05), 0.55, vary=0.45, coat=0.25)
def leather(): return material("Leather", (0.20, 0.075, 0.03), 0.55, vary=0.35, coat=0.15)
def green_leather(): return material("GreenLeather", (0.05, 0.17, 0.05), 0.5, vary=0.35, coat=0.2)
def blue(): return material("Blue", (0.015, 0.07, 0.42), 0.35, coat=0.8, vary=0.25)
def red(): return material("Red", (0.42, 0.008, 0.02), 0.35, coat=0.8, vary=0.25)
def ruby(): return material("Ruby", (0.60, 0.003, 0.012), 0.14, coat=0.8, glow=0.22)
def sapphire(): return material("Sapphire", (0.008, 0.10, 0.80), 0.14, coat=0.8, glow=0.30)
def emerald(): return material("Emerald", (0.008, 0.38, 0.05), 0.14, coat=0.8, glow=0.28)
def amethyst(): return material("Amethyst", (0.20, 0.012, 0.62), 0.14, coat=0.8, glow=0.30)
def amber(): return material("Amber", (0.95, 0.24, 0.008), 0.14, coat=0.8, glow=0.30)
def ivory(): return material("Ivory", (0.80, 0.68, 0.46), 0.5, vary=0.18)
def parchment(): return material("Parchment", (0.78, 0.60, 0.33), 0.75, vary=0.22, scale=3)
def leaf(): return material("Leaf", (0.06, 0.26, 0.035), 0.45, vary=0.35, coat=0.3)
def dark(): return material("Dark", (0.012, 0.012, 0.022), 0.4)
def glass(): return material("Glass", (0.65, 0.82, 0.95), 0.05, coat=1.0, clear=0.88)


LIGHTS = {"white": (0.72, 0.86, 1.0), "gold": (1.0, 0.50, 0.07), "fire": (1.0, 0.17, 0.008), "red": (0.85, 0.012, 0.012), "green": (0.10, 0.85, 0.08),
          "blue": (0.015, 0.16, 1.0), "cyan": (0.05, 0.56, 1.0), "violet": (0.34, 0.03, 1.0)}


def light(name, power=2.4): return material(f"Light {name} {power}", LIGHTS[name], 0.5, glow=0.55 + power * 0.32)


# -------------------------------------------------------------------------------------------------------------- shapes

def mesh(points, faces, mat, smooth=True, angle=40):
    data = bpy.data.meshes.new("Part")
    data.from_pydata([place @ Vector(p) for p in points], [], faces)
    data.materials.append(mat)
    for face in data.polygons:
        face.use_smooth = smooth
    data.validate()
    data.update()
    if smooth:
        data.set_sharp_from_angle(angle=math.radians(angle))
    obj = bpy.data.objects.new("Part", data)
    bpy.context.scene.collection.objects.link(obj)
    return obj


def grid(where, across, along, mat, closed=False, angle=40):
    """where(u, v) with numbers from 0 to 1. closed joins the last column to the first."""
    columns = across if closed else across + 1
    points = [where(i / across, j / along) for j in range(along + 1) for i in range(columns)]
    faces = [(j * columns + i, j * columns + (i + 1) % columns, (j + 1) * columns + (i + 1) % columns, (j + 1) * columns + i)
             for j in range(along) for i in range(across)]
    return mesh(points, faces, mat, angle=angle)


def lathe(profile, mat, sides=40):
    """profile: (radius, y) from the bottom to the top."""
    return grid(lambda u, v: (math.cos(-u * math.tau) * profile[round(v * (len(profile) - 1))][0], profile[round(v * (len(profile) - 1))][1],
                              math.sin(-u * math.tau) * profile[round(v * (len(profile) - 1))][0]), sides, len(profile) - 1, mat, True)


def ball(x, y, z, r, mat, tall=1.0):
    with at(x, y, z):
        return lathe([(math.sin(k * math.pi / 14) * r, -math.cos(k * math.pi / 14) * r * tall) for k in range(15)], mat, 24)


def tube(points, radius, mat, sides=12, end=None):
    """radius: a number, or a function of the part of the way."""
    points = [Vector(p) for p in points]
    size = radius if callable(radius) else (lambda t: radius)
    side = None
    verts, faces = [], []
    n = len(points)
    for k, p in enumerate(points):
        way = (points[min(k + 1, n - 1)] - points[max(k - 1, 0)]).normalized()
        side = (way.cross(Vector((0.03, 0.05, 1))) if side is None else side - way * side.dot(way)).normalized()
        up = way.cross(side)
        r = max(size(k / (n - 1)), 1e-4)
        verts += [p + (side * math.cos(a) + up * math.sin(a)) * r for a in (i * math.tau / sides for i in range(sides))]
    for k in range(n - 1):
        faces += [(k * sides + i, k * sides + (i + 1) % sides, (k + 1) * sides + (i + 1) % sides, (k + 1) * sides + i) for i in range(sides)]
    faces += [tuple(range(sides))[::-1], tuple(range((n - 1) * sides, n * sides))]
    return mesh(verts, faces, mat)


def smooth(points, steps=10):
    """A curve through points."""
    p = [Vector(q) for q in points]
    p = [p[0] * 2 - p[1]] + p + [p[-1] * 2 - p[-2]]
    out = []
    for a, b, c, d in zip(p, p[1:], p[2:], p[3:]):
        for k in range(steps):
            t = k / steps
            out.append(0.5 * ((2 * b) + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    return out + [p[-2]]


def circle(r, start=0, end=360, steps=48, z=0.0, squash=1.0):
    return [(math.cos(math.radians(a)) * r, math.sin(math.radians(a)) * r * squash, z) for a in (start + (end - start) * k / steps for k in range(steps + 1))]


def plate(outline, depth, mat, bevel=0.03, holes=(), z=0.0):
    """A flat shape with rounded edges, its front at z."""
    curve = bpy.data.curves.new("Plate", "CURVE")
    curve.dimensions = "2D"
    curve.fill_mode = "BOTH"
    curve.extrude = max(depth / 2 - bevel, 0.001)
    curve.bevel_depth, curve.bevel_resolution, curve.offset = bevel, 3, -bevel
    for loop in (outline, *holes):
        spline = curve.splines.new("POLY")
        spline.points.add(len(loop) - 1)
        for point, p in zip(spline.points, loop):
            point.co = (p[0], p[1], 0, 1)
        spline.use_cyclic_u = True
    curve.materials.append(mat)
    obj = bpy.data.objects.new("Plate", curve)
    obj.matrix_world = place @ Matrix.Translation((0, 0, z - depth / 2))
    bpy.context.scene.collection.objects.link(obj)
    return obj


def puff(outline, height, mat, middle=None, z=0.0, power=0.5, rings=12, ridge=False, both=True):
    """An outline blown up like a cushion, or with ridge like a cut stone. Every point must be visible from the middle."""
    loop = [Vector((p[0], p[1])) for p in outline]
    c = Vector(middle) if middle else sum(loop, Vector((0, 0))) / len(loop)
    n = len(loop)
    for sign in ((1, -1) if both else (1,)):
        def where(u, v, sign=sign):
            p = c + (loop[round(u * n) % n] - c) * (1 - v)
            t = 1 - v
            return (p.x, p.y, z + sign * height * ((1 - t) if ridge else (1 - t ** 2.2) ** power))
        grid(where, n, 1 if ridge else rings, mat, True, angle=12 if ridge else 60)


def box(x, y, z, w, h, d, mat, bevel=0.04):
    points = [(x + i * w / 2, y + j * h / 2, z + k * d / 2) for i in (-1, 1) for j in (-1, 1) for k in (-1, 1)]
    obj = mesh(points, [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)], mat, False)
    m = obj.modifiers.new("Bevel", "BEVEL")
    m.width, m.segments = bevel, 3
    return obj


# --------------------------------------------------------------------------------------------------------------- lights

def spark(x, y, size, colour="white", z=0.5, power=3.5, points=4):
    outline = []
    for k in range(points * 2):
        a = math.pi / 2 + k * math.pi / points
        r = size if k % 2 == 0 else size * 0.16
        outline.append((x + math.cos(a) * r, y + math.sin(a) * r))
    puff(outline, size * 0.12, light(colour, power), (x, y), z, ridge=True)


def sparks(spots, colour="white"):
    for x, y, size in spots:
        spark(x, y, size, colour)


def arc(r, start, end, width, colour, power=2.6, z=0.0, x=0.0, y=0.0, squash=1.0):
    """A trail that gets thinner to its start."""
    steps = 40
    a = lambda t: math.radians(start + (end - start) * t)
    grid(lambda u, v: (x + math.cos(a(v)) * (r + (u - 0.5) * width * v ** 0.8), y + math.sin(a(v)) * (r + (u - 0.5) * width * v ** 0.8) * squash,
                       z + 0.05 * math.sin(u * math.pi)), 4, steps, light(colour, power))


def burst(r, colour, points=12, seed=1, inner=0.42, z=-0.45, power=1.5, core=None):
    rng = random.Random(seed)
    def star(size, keep, height, mat):
        outline = []
        for k in range(points * 2):
            a = k * math.pi / points + 0.13
            outline.append((math.cos(a) * size * (rng.uniform(0.8, 1.0) if k % 2 == 0 else keep), math.sin(a) * size * (rng.uniform(0.8, 1.0) if k % 2 == 0 else keep)))
        puff(outline, height, mat, (0, 0), z, ridge=True, both=False)
    star(r, inner, 0.16, light(colour, power))
    star(r * 0.66, inner, 0.28, light(core or "gold", power * 1.4))


FLAME = [(0.0, -0.80), (0.34, -0.72), (0.56, -0.46), (0.60, -0.14), (0.48, 0.16), (0.40, 0.40), (0.30, 0.22), (0.20, 0.46), (0.10, 0.76), (0.0, 1.0),
         (-0.06, 0.70), (-0.20, 0.46), (-0.36, 0.24), (-0.44, 0.44), (-0.54, 0.12), (-0.60, -0.16), (-0.54, -0.48), (-0.32, -0.72)]


def flame(x=0.0, y=0.0, size=1.0, colours=("red", "fire", "gold"), z=0.0, lean=0.0, power=1.5):
    loop = smooth([(px, py, 0) for px, py in FLAME + FLAME[:1]], 5)[:-1]
    for k, colour in enumerate(colours):
        s = size * (1 - 0.27 * k)
        with at(x, y - 0.80 * (size - s) * 0.86, z + k * 0.14 * size, lean):
            puff([(p.x * s * (-1 if k == 1 else 1), p.y * s) for p in loop], 0.26 * s, light(colour, power + 0.5 * k), (0, -0.30 * s), both=False)


def bolt(points, colour="gold", width=0.05, power=4.0, z=0.35):
    tube([(p[0], p[1], z) for p in points], lambda t: width * (1 - 0.7 * t), light(colour, power), 6)


# --------------------------------------------------------------------------------------------------------------- props

def gem(x, y, z, r, mat, sides=8):
    puff([(x + math.cos(k * math.tau / sides + 0.39) * r, y + math.sin(k * math.tau / sides + 0.39) * r) for k in range(sides)], r * 0.7, mat, (x, y), z, ridge=True)


def sword(blade=None, glow=None, long=1.42):
    """Points up; the guard is at y = 0."""
    metal = blade or steel()
    w = 0.20
    loop = [(-w, 0.0), (-w * 0.92, long * 0.80), (0, long), (w * 0.92, long * 0.80), (w, 0.0)]
    ridge = [(0, 0, 0.085), (0, long * 0.80, 0.075), (0, long, 0.0)]
    points = [(x, y, 0) for x, y in loop] + ridge
    mesh(points, [(0, 5, 6, 1), (1, 6, 7, 2), (4, 3, 6, 5), (3, 2, 7, 6)], metal, False)
    tube([(0, 0.05, 0.085), (0, long * 0.60, 0.082)], 0.034, light(glow, 3.0) if glow else iron(), 8)
    tube(smooth([(-0.46, 0.12, 0.02), (-0.30, -0.02, 0.06), (0, -0.05, 0.08), (0.30, -0.02, 0.06), (0.46, 0.12, 0.02)]), lambda t: 0.050 + 0.035 * math.sin(t * math.pi), gold())
    for s in (-1, 1):
        ball(s * 0.47, 0.14, 0.02, 0.075, gold())
    tube([(0, -0.08, 0.04), (0, -0.46, 0.04)], lambda t: 0.068 + 0.012 * math.sin(t * math.pi), leather())
    for k in range(5):
        with at(0, -0.13 - k * 0.075, 0.04, 14):
            tube([(-0.076, 0, 0.03), (0, 0, 0.082), (0.076, 0, 0.03)], 0.013, gold(), 6)
    ball(0, -0.55, 0.04, 0.105, gold())
    gem(0, -0.55, 0.13, 0.062, ruby())
    gem(0, -0.045, 0.155, 0.065, ruby())


def arrow(tint="red", glow=None, long=1.75, head=None):
    """Points up, its middle at the origin."""
    h = long / 2
    tube([(0, -h, 0), (0, h - 0.2, 0)], 0.050, wood())
    tip = head or steel()
    mesh([(0, h + 0.10, 0), (-0.20, h - 0.34, 0), (0, h - 0.22, 0.02), (0.20, h - 0.30, 0), (0, h - 0.12, 0.085)],
         [(0, 1, 4), (1, 2, 4), (2, 3, 4), (3, 0, 4)], tip, False)
    tube([(0, h - 0.34, 0), (0, h - 0.18, 0)], 0.05, gold())
    vane = {"red": red, "blue": blue, "green": green_leather, "violet": amethyst}[tint]()
    for s in (-1, 1):
        for k in range(3):
            y = -h + 0.02 + k * 0.13
            mesh([(0, y, 0.02), (s * 0.18, y - 0.10, 0.05), (s * 0.18, y + 0.03, 0.05), (0, y + 0.13, 0.02)], [(0, 1, 2, 3)], vane, False)
    tube([(0, -h + 0.40, 0), (0, -h + 0.46, 0)], 0.048, gold())


def bow(glow=None, drawn=0.0, limb=None):
    """The belly points to the right, the string on the left."""
    half = smooth([(0.40, 0, 0), (0.36, 0.28, 0), (0.16, 0.62, 0), (-0.10, 0.86, 0), (-0.13, 1.0, 0), (-0.02, 1.08, 0)], 8)
    for s in (1, -1):
        tube([(p.x, p.y * s, p.z) for p in half], lambda t: 0.105 * (1 - 0.58 * t), limb or wood())
        for t in (12, 25):
            p = half[t]
            q = half[t + 2]
            tube([(p.x, p.y * s, 0), (q.x, q.y * s, 0)], 0.085, gold())
        ball(half[-1].x, half[-1].y * s, 0, 0.05, gold())
    tube([(0.405, -0.17, 0), (0.41, 0, 0), (0.405, 0.17, 0)], 0.10, leather())
    for y in (-0.19, 0.19):
        tube([(0.39, y - 0.025, 0), (0.39, y + 0.025, 0)], 0.115, gold())
    string = light(glow, 3.0) if glow else ivory()
    tube([(-0.125, 0.97, 0), (-0.125 - drawn, 0, 0.02), (-0.125, -0.97, 0)], 0.034 if glow else 0.026, string, 8)


def staff(colour="violet", stone=None):
    """Points up, the stone at y = 1."""
    tube(smooth([(0.02, -1.1, 0), (-0.03, -0.5, 0), (0.03, 0.1, 0), (0, 0.62, 0)]), lambda t: 0.055 + 0.03 * t, wood())
    for s in (-1, 1):
        tube(smooth([(0, 0.55, 0), (s * 0.24, 0.72, 0.03), (s * 0.30, 0.98, 0.03), (s * 0.13, 1.24, 0)]), lambda t: 0.075 * (1 - 0.75 * t), gold())
    for y in (0.50, -0.25, -0.98):
        tube([(0, y - 0.04, 0), (0, y + 0.04, 0)], 0.10, gold())
    with at(0, 0.97, 0.05):
        puff([(0, 0.30), (0.16, 0.10), (0.16, -0.10), (0, -0.28), (-0.16, -0.10), (-0.16, 0.10)], 0.17, light(colour, 1.5), (0, 0), ridge=True)


SHIELD = [(0, 0.92), (0.30, 0.84), (0.74, 0.80), (0.76, 0.30), (0.66, -0.20), (0.40, -0.62), (0, -0.98)]


def shield_outline(s=1.0):
    right = smooth([(x, y, 0) for x, y in SHIELD[2:]], 6)
    top = smooth([(x, y, 0) for x, y in SHIELD[:3]], 5)[:-1]
    side = top + right
    return [(p.x * s, p.y * s) for p in side] + [(-p.x * s, p.y * s) for p in side[-2:0:-1]]


def shield(field=None, mark="rose", rim=None):
    outline = shield_outline()
    puff(outline, 0.16, rim or gold(), (0, 0), power=0.35)
    puff(shield_outline(0.84), 0.12, field or blue(), (0, 0), 0.10, both=False)
    for a in ((-0.66, 0.70), (0.66, 0.70), (0, -0.86)):
        ball(a[0], a[1], 0.10, 0.055, rim or gold())
    if mark == "rose":
        with at(0, 0.05, 0.22, size=0.44):
            rose()
    elif mark == "cross":
        for w, h in ((0.14, 1.36), (1.20, 0.14)):
            box(0, 0.08, 0.20, w, h, 0.09, gold(), 0.03)
        gem(0, 0.08, 0.27, 0.16, ruby())
    elif mark:
        mark()


ROSE = ((0.33, 0.002, 0.010), (0.40, 0.003, 0.012), (0.34, 0.002, 0.010), (0.24, 0.001, 0.007))  # Its petals, from the outside.


def rose(leaves=(100, 205, 330), mat=None):
    """A rose in bloom, seen from above: rings of petals that lie over each other, around a heart that is still closed.
    leaves: where they are, in degrees. mat: makes all of it of one thing, such as wax."""
    shade = lambda k, colour: mat or material(f"Rose {k}", colour, 0.62, coat=0.12, dark=0.94, creases=True)
    lip = lambda k: mat or material(f"Rose rim {k}", tuple(min(c * 1.9 + 0.02, 1) for c in ROSE[k]), 0.5, coat=0.2)
    for degrees in leaves:
        a = math.radians(degrees)
        with at(math.cos(a) * 1.02, math.sin(a) * 1.02, -0.02, degrees - 90, 0.44):
            puff([(0, 1.1), (0.30, 0.55), (0.44, 0.05), (0.30, -0.6), (0, -1), (-0.30, -0.6), (-0.44, 0.05), (-0.30, 0.55)], 0.22, leaf(), (0, 0), ridge=True)
    ball(0, 0, 0.0, 0.52, shade("deep", (0.10, 0.001, 0.004)), 0.5)
    for ring, where in petals():
        grid(where, 22, 14, shade(ring, ROSE[ring]), angle=60)
        tube([Vector(where(k / 22, 1.0)) for k in range(23)], lambda t: 0.024 * math.sin(math.pi * (0.06 + 0.88 * t)), lip(ring), 6)
    # The heart: a petal rolled up.
    tube([(math.cos(t * 9.5) * 0.115 * (1 - t), math.sin(t * 9.5) * 0.115 * (1 - t), 0.84 + 0.05 * t) for t in (k / 40 for k in range(41))], 0.028, lip(1), 6)


def acanthus(x, y, z, turn, long, wide, metal):
    """A carved leaf with lobes and a rib, from its stem. turn: 0 is up, and it goes against the clock."""
    lobes = [(0.0, 0.10), (0.16, 0.30), (0.10, 0.34), (0.34, 0.50), (0.24, 0.52), (0.40, 0.72), (0.26, 0.72), (0.24, 0.86), (0.0, 1.0)]
    outline = [(-u * wide, v) for u, v in lobes[:-1]] + [(u * wide, v) for u, v in lobes[::-1]]
    with at(x, y, z, turn, long):
        puff(outline[::-1], 0.20, metal, (0, 0.5), power=0.8)
        tube([(0, 0.0, 0.10), (0, 0.45, 0.24), (0, 0.95, 0.06)], lambda t: 0.055 * (1 - 0.7 * t), metal, 6)


def heart_outline(s=1.0):
    out = []
    for k in range(64):
        t = k * math.tau / 64
        out.append((s * 0.060 * 16 * math.sin(t) ** 3, s * (0.060 * (13 * math.cos(t) - 5 * math.cos(2 * t) - 2 * math.cos(3 * t) - math.cos(4 * t)) + 0.10)))
    return out


def heart(mat=None, size=1.0):
    puff(heart_outline(size), 0.42 * size, mat or ruby(), (0, 0.12 * size), power=0.6)


def drop(mat=None, size=1.0):
    outline = []
    for k in range(48):
        t = k * math.tau / 48
        outline.append((0.62 * size * math.sin(t) * math.sin(t / 2) ** 1.25 * 1.12, size * (0.92 * math.cos(t) - 0.02)))
    puff(outline, 0.42 * size, mat or sapphire(), (0, -0.28 * size), power=0.6)


def cuirass(mat=None, trim=None, back=None):
    mat, trim = mat or steel(), trim or gold()
    right = [(0.0, 0.62), (0.22, 0.70), (0.40, 0.88), (0.66, 0.78), (0.86, 0.50), (0.70, 0.24), (0.58, 0.10), (0.60, -0.28), (0.52, -0.56)]
    side = [(p.x, p.y) for p in smooth([(x, y, 0) for x, y in right], 4)]
    outline = side + [(0.0, -0.66)] + [(-x, y) for x, y in side[::-1][:-1]]
    puff(outline, 0.34, mat, (0, 0.05), power=0.55)
    tube(smooth([(-0.40, 0.86, 0.10), (-0.20, 0.66, 0.24), (0, 0.57, 0.28), (0.20, 0.66, 0.24), (0.40, 0.86, 0.10)]), 0.045, trim)
    tube(smooth([(0, 0.55, 0.30), (0, 0.1, 0.36), (0, -0.55, 0.20)]), 0.026, trim)
    for s in (-1, 1):
        tube(smooth([(s * 0.05, 0.02, 0.36), (s * 0.30, -0.04, 0.34), (s * 0.54, 0.12, 0.16)]), 0.022, trim)
        for k in range(3):
            with at(s * (0.60 + 0.09 * k), 0.70 - 0.13 * k, 0.12 - 0.05 * k, s * -38):
                puff([(math.cos(a) * 0.27, math.sin(a) * 0.16) for a in (i * math.tau / 20 for i in range(20))], 0.14, mat, (0, 0), power=0.6)
    for y in (-0.36, -0.52):
        tube(smooth([(-0.56, y + 0.08, 0.06), (0, y - 0.06, 0.32 + y * 0.1), (0.56, y + 0.08, 0.06)]), 0.035, trim)


def boot(mat=None, trim=None):
    mat, trim = mat or leather(), trim or gold()
    outline = smooth([(-0.34, 0.80, 0), (0.18, 0.80, 0), (0.20, 0.20, 0), (0.24, -0.10, 0), (0.58, -0.26, 0), (0.78, -0.46, 0), (0.76, -0.62, 0), (-0.36, -0.62, 0), (-0.42, -0.30, 0), (-0.34, 0.20, 0)], 5)
    puff([(p.x, p.y) for p in outline], 0.30, mat, (-0.08, -0.22), power=0.5)
    box(0.17, -0.68, 0, 1.18, 0.12, 0.46, dark(), 0.05)
    box(-0.08, 0.76, 0.02, 0.66, 0.19, 0.50, trim, 0.05)
    for y in (0.40, 0.10, -0.16):
        tube([(-0.34 + (0.03 if y < 0 else 0), y - 0.05, 0.12), (-0.06, y - 0.02, 0.33), (0.21, y + 0.02, 0.12)], 0.035, trim)
    gem(-0.06, 0.12, 0.36, 0.09, emerald() if trim == gold() else ruby())


def wing(size=1.0, mat=None):
    """Grows to the upper left from the origin."""
    mat = mat or ivory()
    for k in range(6):
        a = 100 + k * 17
        long = (0.95 - 0.10 * k) * size
        with at(0, 0, 0.06 * (5 - k), a - 90):
            puff([(0, 0), (0.10 * size, long * 0.4), (0.09 * size, long * 0.8), (0, long), (-0.08 * size, long * 0.7), (-0.06 * size, long * 0.3)], 0.06, mat, (0, long * 0.5), power=0.7)


def potion(liquid=None, full=1.0):
    outside = [(0.0, -0.86), (0.36, -0.84), (0.60, -0.62), (0.68, -0.32), (0.60, -0.04), (0.38, 0.18), (0.20, 0.32), (0.18, 0.52), (0.24, 0.58)]
    profile = [(p.x, p.y) for p in smooth([(r, y, 0) for r, y in outside], 5)]
    if full > 0:
        top = -0.80 + 0.80 * full
        inside = [(max(r - 0.05, 0), y + 0.02) for r, y in profile if y < top]
        lathe(inside + [(0.0, inside[-1][1])], liquid or material("Elixir", (0.62, 0.0, 0.006), 0.3, glow=0.50, coat=0.0))
        rng = random.Random(3)
        for k in range(5):
            ball(rng.uniform(-0.3, 0.3), rng.uniform(-0.62, top - 0.10), 0.52, rng.uniform(0.03, 0.06), light("white", 1.0))
    lathe(profile, glass())
    tube(smooth([(-0.52, -0.42, 0.36), (-0.50, -0.14, 0.34), (-0.34, 0.08, 0.30)]), lambda t: 0.045 * math.sin(math.pi * (0.1 + 0.8 * t)), light("white", 1.3))
    for y, r in ((0.30, 0.225), (0.56, 0.25)):
        with at(0, y, 0):
            lathe([(r - 0.05, -0.05), (r, -0.03), (r, 0.03), (r - 0.05, 0.05)], gold())
    with at(0, 0.60, 0):
        lathe([(0.0, 0), (0.17, 0), (0.20, 0.24), (0.15, 0.30), (0.0, 0.31)], wood())
    for s in (-1, 1):
        tube(smooth([(0, 0.26, 0.23), (s * 0.34, 0.10, 0.36), (s * 0.60, -0.26, 0.34), (s * 0.40, -0.70, 0.34)]), 0.022, gold())


def coin(x, y, z, r=0.42, tip=-62, turn=0.0):
    with at(x, y, z, turn, tip=tip + 90):
        lathe([(0, -0.055), (r, -0.055), (r + 0.02, -0.02), (r + 0.02, 0.02), (r, 0.055), (r * 0.84, 0.055), (r * 0.80, 0.03), (0, 0.03)], gold(), 36)
    with at(x, y, z, turn, tip=tip):
        gem(0, 0, 0.05, r * 0.42, gold(), 4)


def coins(x, y, count, r=0.42, z=0.0):
    for k in range(count):
        coin(x + 0.02 * math.sin(k * 2.3), y + k * 0.125, z + k * 0.01, r, tip=-62, turn=2 * math.sin(k * 1.7))


def eye(iris="blue", slit=False):
    """A golden eye with a stone that glows."""
    lid = lambda s, h: [(p.x, p.y) for p in smooth([(-s, 0, 0), (-s * 0.5, h * 0.80, 0), (0, h, 0), (s * 0.5, h * 0.80, 0), (s, 0, 0)], 8)]
    ring = lid(1.02, 0.60) + [(x, -y) for x, y in lid(1.02, 0.60)[::-1][1:-1]]
    white = lid(0.84, 0.44) + [(x, -y) for x, y in lid(0.84, 0.44)[::-1][1:-1]]
    puff(ring, 0.14, gold(), (0, 0), power=0.4)
    puff(white, 0.16, ivory(), (0, 0), 0.08, both=False)
    ball(0, 0, 0.12, 0.38, gold())
    ball(0, 0, 0.21, 0.32, {"blue": sapphire, "green": emerald, "amber": amber}[iris]())
    with at(0, 0, 0.36):
        puff([(math.cos(a) * (0.05 if slit else 0.14), math.sin(a) * (0.25 if slit else 0.14)) for a in (i * math.tau / 20 for i in range(20))], 0.18, dark(), (0, 0), both=False)
    ball(-0.12, 0.13, 0.50, 0.055, light("white", 2.0))


def hourglass(sand="blue"):
    for y in (-0.82, 0.82):
        with at(0, y, 0):
            lathe([(0, -0.09), (0.54, -0.09), (0.60, 0), (0.54, 0.09), (0, 0.09)], gold())
    half = [(0.06, 0.0), (0.12, 0.12), (0.34, 0.32), (0.42, 0.54), (0.38, 0.72)]
    curve = [(p.x, p.y) for p in smooth([(r, y, 0) for r, y in half], 5)]
    lathe([(r, -y) for r, y in curve[::-1]] + curve[1:], glass())
    lathe([(0.0, -0.70), (0.36, -0.70), (0.38, -0.56), (0.22, -0.36), (0.0, -0.22)], light(sand, 1.6))
    lathe([(0.0, 0.05), (0.10, 0.13), (0.30, 0.32), (0.34, 0.44), (0.0, 0.42)], light(sand, 1.6))
    tube([(0, 0.1, 0), (0, -0.4, 0)], 0.02, light(sand, 2.5), 6)
    for x in (-0.50, 0.50):
        tube([(x, -0.78, 0.06), (x, -0.30, 0.10), (x, 0, 0.06), (x, 0.30, 0.10), (x, 0.78, 0.06)], lambda t: 0.045 + 0.02 * math.cos(t * math.tau * 3), gold())


def orb(colour="violet", r=0.6, claws=False):
    ball(0, 0, 0, r, material(f"Orb {colour}", LIGHTS[colour], 0.1, coat=0.8, glow=0.55))
    with at(0, 0, r * 0.55):
        arc(r * 0.62, 40, 260, r * 0.18, "white", 1.4)
        arc(r * 0.36, 220, 470, r * 0.14, "white", 1.6, z=0.12)
    ball(-r * 0.38, r * 0.42, r * 0.78, r * 0.12, light("white", 2.5))


def thorn_ring(r=0.8, turns=5, thick=0.055, thorns=14, z=0.0, squash=1.0, leaves=0, mat=None):
    stem = mat or material("Stem", (0.10, 0.17, 0.045), 0.5, vary=0.3, coat=0.3)
    n = 120
    path = lambda k, shift: (math.cos(k * math.tau / n) * (r + 0.05 * math.cos(turns * k * math.tau / n + shift)),
                             math.sin(k * math.tau / n) * (r + 0.05 * math.cos(turns * k * math.tau / n + shift)) * squash, z + 0.05 * math.sin(turns * k * math.tau / n + shift))
    for shift in (0, math.pi):
        tube([path(k, shift) for k in range(n + 1)], thick, stem)
    for k in range(thorns):
        a = k * n / thorns
        p, way = Vector(path(a, 0)), Vector((math.cos(a * math.tau / n + 0.5), math.sin(a * math.tau / n + 0.5), 0.3)) * (1 if k % 2 else -1)
        tube([p, p + way * 0.09, p + way * 0.19], lambda t: 0.042 * (1 - t), stem, 8)
    for k in range(leaves):
        a = (k + 0.5) * math.tau / leaves
        with at(math.cos(a) * (r + 0.10), math.sin(a) * (r + 0.10) * squash, z + 0.10, math.degrees(a) - 40, 0.20):
            puff([(0, 1), (0.42, 0.2), (0.32, -0.6), (0, -1), (-0.32, -0.6), (-0.42, 0.2)], 0.22, leaf(), (0, 0), ridge=True)


def crown():
    n = 80
    def side(u, v):
        a = u * math.tau
        peak = 0.36 + 0.40 * abs(math.cos(a * 2.5 + math.pi / 2)) ** 2.4
        r = 0.74 + 0.10 * v
        return (math.sin(a) * r, -0.42 + v * peak * 1.15, math.cos(a) * r * 0.62)
    with at(tip=12):
        grid(side, n, 8, gold(), True, 60)
        for y, thick in ((-0.42, 0.075), (-0.22, 0.03)):
            tube([(math.sin(k * math.tau / 60) * 0.76, y, math.cos(k * math.tau / 60) * 0.47) for k in range(61)], thick, gold())
        for k in range(5):
            a = (k + 0.0) * math.tau / 5 + math.pi / 5
            peak = (math.sin(a) * 0.84, 0.50, math.cos(a) * 0.52)
            ball(*peak, 0.085, ruby())
        for x, z, m in ((0, 0.48, ruby()), (-0.42, 0.40, sapphire()), (0.42, 0.40, sapphire())):
            gem(x, -0.10, z, 0.12, m)


def horn():
    path = smooth([(-0.86, 0.32, 0), (-0.62, -0.10, 0), (-0.18, -0.36, 0), (0.28, -0.18, 0), (0.56, 0.30, 0)], 12)
    size = lambda t: 0.07 + 0.29 * t ** 1.7
    tube(path, size, ivory(), 28)
    for t in (0.02, 0.30, 0.62, 0.97):
        k = int(t * (len(path) - 2))
        tube([path[k], path[k + 1]], size(t) + 0.045, gold(), 28)
    way = (path[-1] - path[-2]).normalized()
    ball(path[-1].x, path[-1].y, 0.05, 0.30, dark())
    tube(smooth([(-0.52, -0.22, 0.12), (-0.20, -0.80, 0.1), (0.30, -0.52, 0.2)]), 0.035, red())


def gauntlet(plates=None, trim=None):
    """A steel fist, seen from the front."""
    plates, trim = plates or material("Plates", (0.50, 0.56, 0.70), 0.36, 1.0, dark=0.85), trim or gold()
    puff([(p.x, p.y) for p in smooth([(-0.40, -0.40, 0), (-0.62, -1.0, 0), (0, -1.08, 0), (0.62, -1.0, 0), (0.40, -0.40, 0), (0, -0.36, 0), (-0.40, -0.40, 0)], 6)[:-1]], 0.34, plates, (0, -0.7), power=0.5)
    tube(smooth([(-0.62, -0.98, 0.04), (0, -1.06, 0.34), (0.62, -0.98, 0.04)]), 0.06, trim)
    tube(smooth([(-0.42, -0.46, 0.06), (0, -0.50, 0.38), (0.42, -0.46, 0.06)]), 0.055, trim)
    puff([(p.x, p.y) for p in smooth([(-0.72, 0.30, 0), (-0.62, -0.32, 0), (0, -0.46, 0), (0.62, -0.32, 0), (0.72, 0.30, 0), (0, 0.42, 0), (-0.72, 0.30, 0)], 6)[:-1]], 0.36, plates, (0, 0), power=0.4)
    for k in range(4):
        x = -0.54 + k * 0.36
        for y, h, z in ((0.44, 0.34, 0.16), (0.14, 0.40, 0.30)):
            puff([(p.x, p.y) for p in smooth([(x - 0.165, y - h / 2, 0), (x - 0.17, y + h / 2, 0), (x, y + h / 2 + 0.07, 0), (x + 0.17, y + h / 2, 0), (x + 0.165, y - h / 2, 0), (x, y - h / 2 - 0.04, 0), (x - 0.165, y - h / 2, 0)], 4)[:-1]],
                 0.20, plates, (x, y), z, power=0.5)
        ball(x, 0.60, 0.36, 0.085, trim)
    with at(0.04, -0.17, 0.52, 14):
        puff([(math.cos(q) * 0.52, math.sin(q) * 0.17) for q in (k * math.tau / 28 for k in range(28))], 0.17, plates, (0, 0), power=0.6)
        tube(smooth([(0.10, 0.16, 0.05), (0.13, 0, 0.18), (0.10, -0.16, 0.05)]), 0.03, trim)


def hammer():
    tube([(0, -1.0, 0), (0, 0.55, 0)], 0.075, wood())
    for y in (-0.94, -0.40, 0.18):
        tube([(0, y - 0.05, 0), (0, y + 0.05, 0)], 0.105, gold())
    box(0, 0.62, 0, 0.98, 0.46, 0.46, steel(), 0.10)
    for x in (-0.42, 0.42):
        box(x, 0.62, 0, 0.12, 0.54, 0.54, gold(), 0.04)
    gem(0, 0.62, 0.24, 0.16, ruby())


def target():
    for r, mat, z in ((0.86, wood(), 0.0), (0.76, ivory(), 0.05), (0.56, red(), 0.08), (0.36, ivory(), 0.11), (0.17, gold(), 0.15)):
        with at(0, 0, z, tip=90):
            lathe([(0, -0.08), (r, -0.08), (r + 0.02, 0), (r - 0.02, 0.05), (0, 0.06)], mat, 48)


def book():
    for s in (-1, 1):
        puff([(0, -0.62), (s * 0.98, -0.50), (s * 0.98, 0.62), (0, 0.50)], 0.10, red(), z=-0.10, power=0.3)
        grid(lambda u, v, s=s: (s * u * 0.90, -0.52 + v * 1.02 + 0.10 * u, 0.02 + 0.26 * math.sin(math.pi * (0.10 + u * 0.88)) ** 0.8), 16, 2, parchment())
        for k in range(4):
            tube([(s * 0.20, -0.30 + k * 0.17, 0.27), (s * 0.48, -0.27 + k * 0.17, 0.31), (s * 0.72, -0.24 + k * 0.17, 0.24)], 0.016, bronze(), 6)
        for y in (-0.48, 0.60):
            ball(s * 0.95, y, 0, 0.07, gold())
    tube([(0, -0.60, 0.04), (0, 0.50, 0.04)], 0.05, gold())


def star(x, y, z, r, mat=None, points=5, inner=0.46, turn=0.0):
    outline = []
    for k in range(points * 2):
        a = math.pi / 2 + k * math.pi / points + turn
        q = r if k % 2 == 0 else r * inner
        outline.append((x + math.cos(a) * q, y + math.sin(a) * q))
    puff(outline, r * 0.36, mat or gold(), (x, y), z, ridge=True)


def quiver():
    for k, (x, lean) in enumerate(((-0.17, 8), (0.02, 0), (0.20, -9))):
        with at(x * 0.6, 0.30, -0.06 + 0.05 * k, lean):
            tube([(0, -0.2, 0), (0, 0.42, 0)], 0.03, wood())
            for s in (-1, 1):
                for j in range(3):
                    y = 0.36 + j * 0.13
                    mesh([(0, y, 0.02), (s * 0.15, y + 0.06, 0.04), (s * 0.15, y + 0.17, 0.04), (0, y + 0.13, 0.02)], [(0, 1, 2, 3)], red(), False)
    lathe([(0.0, -1.0), (0.20, -1.0), (0.26, -0.86), (0.36, 0.34), (0.30, 0.34), (0.0, 0.2)], leather())
    for y, r in ((-0.86, 0.29), (-0.20, 0.345), (0.32, 0.39)):
        with at(0, y, 0):
            lathe([(r - 0.05, -0.06), (r, -0.04), (r, 0.04), (r - 0.05, 0.06)], gold())
    gem(0, -0.20, 0.36, 0.11, emerald())


def chalice(liquid="blue"):
    lathe([(0.0, -0.86), (0.44, -0.86), (0.46, -0.78), (0.16, -0.62), (0.10, -0.34), (0.17, -0.26), (0.10, -0.18), (0.40, 0.02), (0.62, 0.30), (0.66, 0.52), (0.60, 0.52), (0.0, 0.40)], gold(), 48)
    with at(0, 0.50, 0, tip=20):
        lathe([(0, 0), (0.62, 0.0), (0.0, 0.05)], light(liquid, 1.8))
    for k in range(-2, 3):
        a = k * 0.55
        gem(math.sin(a) * 0.60, 0.22, math.cos(a) * 0.60, 0.10, sapphire())


def infinity(colour, size=0.6, y=0.0, power=2.6, z=0.45):
    tube([(size * math.cos(t) / (1 + math.sin(t) ** 2), y + size * 1.1 * math.sin(t) * math.cos(t) / (1 + math.sin(t) ** 2), z) for t in (k * math.tau / 60 for k in range(61))],
         0.05, light(colour, power))


# --------------------------------------------------------------------------------------------------------------- icons
# DIAGONAL is how a weapon lies in most of them.

def diagonal(turn=-45, x=0.0, y=0.0, size=1.0, z=0.0): return at(x, y, z, turn, size, yaw=-14)


def long_sword(turn=-45, size=1.0, x=0.0, y=0.0, **looks):
    with diagonal(turn, x, y, size):
        with at(0, -0.42):
            sword(**looks)


def long_arrow(turn=-45, size=1.0, x=0.0, y=0.0, z=0.0, **looks):
    with diagonal(turn, x, y, size, z):
        arrow(**looks)


def bow_and_arrow(glow=None, drawn=0.0, tint="red"):
    with diagonal(45, 0.10, 0.10, 0.94):
        bow(glow, drawn)
    with diagonal(-45, -0.02 - drawn * 0.5, -0.02 - drawn * 0.5, 0.94, 0.12):
        arrow(tint)


def spear():
    with diagonal(-45, 0, 0, 1.0):
        tube([(0, -1.25, 0), (0, 0.62, 0)], 0.055, wood())
        mesh([(0, 1.32, 0), (-0.21, 0.82, 0), (0, 0.55, 0), (0.21, 0.82, 0), (0, 0.80, 0.11)], [(0, 1, 4), (1, 2, 4), (2, 3, 4), (3, 0, 4)], steel(), False)
        tube([(0, 0.44, 0), (0, 0.60, 0)], 0.09, gold())
        for s in (-1, 1):
            with at(0, 0.40, 0.05, s * 24):
                puff([(0.07, 0), (0.09, -0.36), (0, -0.50), (-0.09, -0.36), (-0.07, 0)], 0.04, red(), (0, -0.2))
        tube([(0, -1.18, 0), (0, -1.05, 0)], 0.075, gold())


def magic():
    flame(0, -0.05, 1.0)


def pause():
    for x in (-0.36, 0.36):
        box(x, 0, 0, 0.42, 1.34, 0.30, gold(), 0.10)
        box(x, 0, 0.12, 0.20, 1.06, 0.14, ivory(), 0.05)


def cancel():
    for turn in (45, -45):
        with at(0, 0, 0, turn):
            box(0, 0, 0, 0.40, 1.84, 0.30, gold(), 0.12)
            box(0, 0, 0.14, 0.22, 1.60, 0.14, ruby(), 0.06)


def skill_tree():
    metal = gold()
    tube(smooth([(0, -0.62, 0), (0.02, -0.25, 0), (0, 0.55, 0)]), 0.075, metal)
    for s in (-1, 1):
        tube(smooth([(0, -0.30, 0), (s * 0.30, -0.10, 0), (s * 0.62, 0.32, 0)]), 0.062, metal)
        with at(s * 0.32, -0.32, 0, s * -60, 0.24):
            puff([(0, 1), (0.40, 0.2), (0.3, -0.6), (0, -1), (-0.3, -0.6), (-0.40, 0.2)], 0.22, leaf(), (0, 0), ridge=True)
    for x, y, m, r in ((-0.66, 0.42, ruby(), 0.22), (0, 0.68, sapphire(), 0.24), (0.66, 0.42, emerald(), 0.22), (0, -0.70, amber(), 0.22)):
        tube([(x + math.cos(a) * (r + 0.04), y + math.sin(a) * (r + 0.04), 0.03) for a in (k * math.tau / 32 for k in range(33))], 0.05, metal)
        gem(x, y, 0.04, r, m)


def attack_arrow():
    outline = [(0.94, 0), (0.12, 0.72), (0.26, 0.26), (-0.86, 0.34), (-0.62, 0), (-0.86, -0.34), (0.26, -0.26), (0.12, -0.72)]
    puff(outline, 0.24, gold(), (0.2, 0), power=0.3)
    small = [(0.72, 0), (0.28, 0.42), (0.36, 0.14), (-0.60, 0.18), (-0.46, 0), (-0.60, -0.18), (0.36, -0.14), (0.28, -0.42)]
    puff(small, 0.20, light("red", 1.1), (0.25, 0), 0.16, both=False, ridge=True)


def scroll():
    grid(lambda u, v: ((u - 0.5) * 1.18, -0.68 + v * 1.36, 0.05 * math.sin(v * 7)), 4, 30, parchment())
    for y in (-0.70, 0.70):
        tube([(-0.72, y, 0.08), (0.72, y, 0.08)], 0.15, parchment(), 20)
        for x in (-0.78, 0.78):
            tube([(x - 0.05, y, 0.08), (x + 0.05, y, 0.08)], 0.17, gold(), 20)
            ball(x * 1.10, y, 0.08, 0.07, gold())


def world_map():
    """Folded in three, with a river and the way to a red cross."""
    def lift(x): return abs(((x + 0.96) / 0.64) % 2 - 1)
    def on(x, y, z=0.0): return (x, y + 0.13 * lift(x) - 0.06, 0.22 * lift(x) + z)
    ink = material("MapInk", (0.10, 0.035, 0.012), 0.6)
    grid(lambda u, v: on(-0.96 + 1.92 * u, -0.72 + 1.44 * v), 48, 12, parchment(), angle=20)
    for y in (-0.72, 0.72):
        tube([on(-0.96 + 0.04 * k, y) for k in range(49)], 0.045, ink)
    for x in (-0.96, 0.96):
        tube([on(x, -0.72), on(x, 0.72)], 0.045, ink)
    for x in (-0.32, 0.32):
        tube([on(x, -0.70, 0.01), on(x, 0.70, 0.01)], 0.018, ink)
    tube([on(p.x, p.y, 0.02) for p in smooth([(-0.92, 0.10, 0), (-0.60, 0.22, 0), (-0.36, -0.08, 0), (0.0, -0.16, 0), (0.18, -0.44, 0), (0.12, -0.68, 0)])], 0.075, blue())
    way = smooth([(-0.68, -0.44, 0), (-0.40, -0.42, 0), (-0.12, 0.16, 0), (0.20, 0.30, 0), (0.50, 0.12, 0)], 12)
    for k in range(0, len(way) - 4, 7):
        tube([on(p.x, p.y, 0.09) for p in way[k:k + 4]], 0.050, red())
    for s in (-1, 1):
        tube([on(0.64 - 0.17, -0.08 - s * 0.17, 0.12), on(0.64 + 0.17, -0.08 + s * 0.17, 0.12)], 0.070, red())
    for x, y in ((-0.72, 0.50), (-0.52, 0.46)):
        puff([(px, py + 0.13 * lift(x) - 0.06) for px, py in ((x - 0.15, y - 0.12), (x, y + 0.14), (x + 0.15, y - 0.12))], 0.14, ink, (x, y - 0.02 + 0.13 * lift(x) - 0.06), 0.20, both=False, ridge=True)
    x, y, z = on(0.66, 0.46, 0.10)
    star(x, y, z, 0.24, gold(), 4, 0.34)


def quests():
    """A task on parchment with a seal, and the feather it was written with."""
    ink = material("MapInk", (0.10, 0.035, 0.012), 0.6)
    with at(-0.16, 0, 0, 6):
        grid(lambda u, v: ((u - 0.5) * 1.16, -0.72 + v * 1.44, 0.05 * math.sin(v * 7)), 4, 30, parchment())
        for y in (-0.76, 0.76):
            tube([(-0.62, y, 0.08), (0.62, y, 0.08)], 0.15, parchment(), 20)
            for x in (-0.68, 0.68):
                tube([(x - 0.05, y, 0.08), (x + 0.05, y, 0.08)], 0.17, gold(), 20)
        for y, w in ((0.42, 0.40), (0.18, 0.40), (-0.06, 0.26)):
            tube([(-0.40, y, 0.09), (-0.40 + 2 * w, y, 0.09)], 0.042, ink)
        with at(-0.20, -0.38, 0.12, size=0.27):
            wax_seal()
    with at(0.44, -0.04, 0.30, 4, 0.86):
        quill()


def scroll_closed():
    tube([(-0.76, 0, 0), (0.76, 0, 0)], 0.31, parchment(), 24)
    for x in (-0.80, 0.80):
        tube([(x - 0.06, 0, 0), (x + 0.06, 0, 0)], 0.34, gold(), 24)
        ball(x * 1.12, 0, 0, 0.09, gold())


def wax_seal():
    puff([(math.cos(a) * (0.90 + 0.07 * math.sin(a * 7) + 0.04 * math.sin(a * 11 + 1)), math.sin(a) * (0.90 + 0.07 * math.sin(a * 7) + 0.04 * math.sin(a * 11 + 1))) for a in (k * math.tau / 72 for k in range(72))],
         0.24, red(), (0, 0), power=0.35)
    tube(circle(0.60, z=0.24), 0.05, red())
    with at(0, 0, 0.18, size=0.50):
        rose((), red())


def quill():
    with at(0.10, 0.10, 0, -42):
        loop = [(0.02, -0.55), (0.24, -0.30), (0.32, 0.20), (0.24, 0.72), (0.0, 1.16), (-0.20, 0.70), (-0.26, 0.20), (-0.18, -0.34)]
        puff([(p.x, p.y) for p in smooth([(x, y, 0) for x, y in loop + loop[:1]], 6)[:-1]], 0.09, ivory(), (0, 0.2), power=0.6)
        for k in range(6):
            for s in (-1, 1):
                tube([(0, -0.30 + k * 0.20, 0.09), (s * 0.19, -0.12 + k * 0.20, 0.06)], 0.010, material("Barb", (0.36, 0.42, 0.55), 0.6), 5)
        tube(smooth([(0, -1.28, 0.02), (0, -0.5, 0.05), (0.02, 1.0, 0.08)]), lambda t: 0.042 * (1.05 - t), gold())
        tube([(0, -1.36, 0.02), (0, -1.10, 0.02)], lambda t: 0.012 + 0.035 * t, dark())


def with_burst(colour, core="gold", r=1.04, seed=1, power=1.2):
    burst(r, colour, seed=seed, power=power, core=core)


def armour_training():
    cuirass()
    gem(0, 0.22, 0.38, 0.13, sapphire())


def battle_cry():
    with at(-0.16, -0.14, 0, 0, 0.92):
        horn()
    for k, r in enumerate((0.36, 0.54, 0.72)):
        arc(r, 8, 92 if k else 98, 0.10, "gold", 2.6, x=0.26, y=0.02, z=0.3)
        arc(r, 92, 8, 0.10, "gold", 2.6, x=0.26, y=0.02, z=0.3)


def battle_mage():
    with diagonal(45, 0, 0, 0.86, -0.15):
        staff("violet")
    long_sword(-45, 0.88)


def bloodthirst():
    long_sword(-45, 0.96, -0.02, 0.06, glow="red")
    with at(0.55, -0.48, 0.30, 0, 0.44):
        drop(ruby())
    with at(0.10, -0.80, 0.2, 0, 0.22):
        drop(ruby())


def cast_speed():
    with diagonal(-38, -0.10, -0.12, 0.92):
        staff("cyan")
    for r in (0.92, 0.70):
        arc(r, 200, 80, 0.13, "cyan", 2.2, z=-0.1, x=0.12, y=0.0)
    sparks([(0.80, 0.02, 0.16), (-0.62, -0.72, 0.12)], "cyan")


def clear_mind():
    with at(0, -0.12):
        eye("blue")
    for k in range(5):
        a = math.radians(30 + k * 30)
        with at(math.cos(a) * 0.86, -0.12 + math.sin(a) * 0.86, 0, math.degrees(a) - 90):
            puff([(0, 0.17 + 0.05 * (k % 2 == 0)), (0.055, 0), (0, -0.16), (-0.055, 0)], 0.06, light("cyan", 2.5), (0, 0), ridge=True)
    with at(0, -0.80, 0.1, 0, 0.2):
        drop()


def critical_hits():
    with_burst("fire")
    long_sword(-45, 0.98)


def crown_of_thorns():
    with at(0, 0.10):
        crown()
    with at(0, -0.42, 0.10, tip=12):
        thorn_ring(0.88, thick=0.05, squash=0.30, z=0.1)
    with at(0, -0.50, 0.60, 0, 0.30):
        rose()


def enchanted_armour():
    cuirass(blue())
    with at(0, 0.20, 0.44):
        spark(0, 0, 0.30, "cyan", 0)
    sparks([(0.78, 0.86, 0.22), (-0.80, -0.44, 0.20), (0.72, -0.52, 0.13)], "cyan")


def enchanted_arrows():
    long_arrow(-45, 1.04, tint="violet", head=light("violet", 1.4))
    with at(0, 0, 0.1, -45):
        tube([(0.24 * math.sin(k * 0.32), -0.70 + k * 0.022, 0.24 * math.cos(k * 0.32)) for k in range(66)], lambda t: 0.036 * math.sin(math.pi * t) + 0.004, light("violet", 2.6), 8)
    sparks([(-0.52, 0.52, 0.24), (0.62, -0.40, 0.18), (0.10, 0.86, 0.12)], "violet")


def endless_quiver():
    with at(0.0, 0.0, 0, -14, 0.94):
        quiver()
    infinity("gold", 0.62, -0.62)


def experience_gain():
    with at(0, -0.22, 0, tip=-14):
        book()
    star(0, 0.44, 0.35, 0.42, light("gold", 1.5))
    sparks([(-0.60, 0.72, 0.15), (0.62, 0.66, 0.18)], "gold")


def fire_arrow():
    long_arrow(-45, 1.0, -0.06, -0.06, head=light("gold", 2.0))
    flame(0.42, 0.40, 0.62, lean=-45, z=-0.05)


def fireball():
    for k, (turn, size, x, y) in enumerate(((-52, 0.62, 0.50, 0.32), (-38, 0.70, 0.36, 0.44), (-45, 0.92, 0.36, 0.34))):
        flame(x, y, size, ("red", "fire"), -0.3 + 0.1 * k, turn)
    with at(-0.24, -0.24, 0.1):
        ball(0, 0, 0, 0.62, light("fire", 1.2))
        puff([(math.cos(a) * 0.46 * (1 + 0.13 * math.sin(5 * a)), math.sin(a) * 0.46 * (1 + 0.13 * math.sin(5 * a))) for a in (k * math.tau / 60 for k in range(60))], 0.25, light("gold", 1.7), (0, 0), 0.50, both=False)
        ball(-0.05, -0.05, 0.62, 0.20, light("white", 2.0))


def fists():
    burst(1.05, "fire", 14, 4, 0.50, power=1.1)
    with at(0, 0.02, 0.1, 0, 0.84):
        gauntlet()


def focus():
    hourglass("blue")


def free_casting():
    with at(0, 0.24):
        orb("violet", 0.60)
    infinity("gold", 0.66, -0.66)
    sparks([(0.74, 0.70, 0.18), (-0.74, 0.66, 0.13)])


def gold_found():
    coins(-0.52, -0.62, 4, 0.36)
    coins(0.54, -0.66, 3, 0.36, 0.1)
    coins(0.02, -0.56, 7, 0.38, 0.2)
    coin(0.0, -0.72, 0.66, 0.34, -25)
    with at(0.42, -0.10, 0.5):
        gem(0, 0, 0, 0.22, emerald())
    with at(-0.44, 0.06, 0.4):
        gem(0, 0, 0, 0.19, ruby())
    sparks([(0.30, 0.66, 0.20), (-0.72, 0.36, 0.13)], "gold")


def heal():
    for r, w in ((0.92, 0.07), (0.78, 0.03)):
        tube(circle(r), w, gold())
    for k in range(4):
        with at(0, 0, 0.05, k * 90):
            puff([(0, 0.04), (0.17, 0.24), (0.24, 0.56), (0, 0.70), (-0.24, 0.56), (-0.17, 0.24)], 0.22, material("Heal", LIGHTS["green"], 0.15, glow=0.40, coat=0.8), (0, 0.44), ridge=True)
        a = math.radians(45 + 90 * k)
        gem(math.cos(a) * 0.92, math.sin(a) * 0.92, 0.06, 0.10, emerald())
    spark(0, 0, 0.34, "white", 0.3, 2.5)


def health_regeneration():
    with at(0, 0.0, 0.08, 0, 0.62):
        heart()
    thorn_ring(0.80, leaves=8, thick=0.05)
    sparks([(0.34, 0.40, 0.15), (-0.30, -0.36, 0.11)], "green")


def build():
    with diagonal(40, 0.10, -0.02, 1.16):
        hammer()


def heavy_blows():
    burst(1.0, "gold", 11, 7, 0.45, power=1.0, core="white")
    with diagonal(38, 0.02, -0.06, 0.92, 0.1):
        hammer()


def hunters_instinct():
    eye("amber", True)
    for k in range(3):
        x = -0.40 + k * 0.42
        path = smooth([(x + 0.30, 0.96, 0.62), (x + 0.10, 0.2, 0.70), (x - 0.24, -0.92, 0.62)], 8)
        tube(path, lambda t: 0.075 * math.sin(math.pi * min(t * 0.9 + 0.06, 1)), light("green", 1.7), 8)


def light_feet():
    with at(0.14, -0.06, 0, 0, 0.92):
        boot(green_leather())
    with at(-0.22, 0.08, 0.36, 8, 0.86):
        wing()


def long_shot():
    long_arrow(-34, 0.92, 0.10, 0.18)
    for k in range(6):
        t = k / 6
        ball(-0.94 + t * 0.62, -0.80 + 0.34 * t + 0.20 * math.sin(t * 3), 0, 0.03 + 0.035 * t, light("green", 2.6))
    sparks([(-0.42, 0.66, 0.14), (0.60, -0.46, 0.18)], "green")


def long_stuns():
    with at(0, 0, 0, 0, 0.80):
        hourglass("gold")
    for k in range(6):
        a = k * math.tau / 6 + 0.3
        front = math.sin(a) < 0
        star(math.cos(a) * 0.92, math.sin(a) * 0.34, 0.75 if front else -0.7, 0.19 if front else 0.14, light("gold", 1.6))
    tube(circle(0.92, 180, 360, 40, 0.70, 0.36), 0.022, light("gold", 2.2), 8)


def rune_star(colour):
    def draw():
        with at(0, 0.06, 0.24):
            tube(circle(0.42), 0.032, light(colour, 2.4), 8)
            spark(0, 0, 0.40, colour, 0.02, 2.6)
    return draw


def magic_shield():
    shield(material("Ward", (0.02, 0.16, 0.75), 0.12, coat=1.0, glow=0.35), rune_star("cyan"), steel())


def mana_pool():
    with at(0, -0.14):
        chalice("blue")
    with at(-0.02, 0.64, 0.1, 0, 0.34):
        drop()
    sparks([(0.42, 0.72, 0.15), (-0.44, 0.62, 0.12)], "cyan")


def mana_regeneration():
    with at(0, 0.02, 0.1, 0, 0.66):
        drop()
    for s in (0, 180):
        arc(0.86, 150 + s, 10 + s, 0.17, "blue", 2.2)
    sparks([(0.62, 0.64, 0.13), (-0.60, -0.60, 0.13)], "cyan")


def multi_shot():
    for turn, x, y, z in ((-72, 0.10, -0.12, 0.0), (-45, 0.02, 0.02, 0.16), (-18, -0.12, 0.10, 0.0)):
        long_arrow(turn, 0.96, x, y, z)


def potions():
    with at(0, 0.0, 0, 8, 0.94):
        potion()
    for x, y, turn in ((0.52, -0.62, -50), (0.76, -0.40, -84), (0.40, -0.82, -110)):
        with at(x, y, 0.62, turn, 0.26):
            puff([(0, 1), (0.42, 0.2), (0.32, -0.6), (0, -1), (-0.32, -0.6), (-0.42, 0.2)], 0.22, leaf(), (0, 0), ridge=True)
    sparks([(-0.70, 0.62, 0.20), (0.58, 0.62, 0.15)], "green")


def quick_draw():
    bow_and_arrow(tint="green")
    arc(1.0, 262, 330, 0.12, "green", 2.2, x=-0.02, y=0.04)
    arc(1.0, 120, 188, 0.12, "green", 2.2, x=-0.02, y=0.04)


def quick_eye():
    eye("green")
    for s in (0, 180):
        arc(0.84, 160 + s, 38 + s, 0.12, "green", 2.2, squash=0.95)


def running_speed():
    with at(0.20, 0.0, 0, -8, 0.96):
        boot()
    for y, x0 in ((0.42, -0.98), (0.10, -0.86), (-0.22, -1.02), (-0.52, -0.80)):
        tube([(x0, y, 0.1), (-0.40, y + 0.03, 0.1), (-0.22, y + 0.04, 0.1)], lambda t: 0.05 * math.sin(math.pi * (0.12 + 0.6 * t)), light("gold", 2.4), 8)


def scout_armour():
    cuirass(leather(), bronze())
    with at(0.42, -0.30, 0.46, -24, 0.78):
        with at(0, 0.1):
            puff([(p.x * 0.8, p.y * 0.8) for p in smooth([(0.0, -0.55, 0), (0.22, -0.2, 0), (0.24, 0.3, 0), (0, 0.9, 0), (-0.20, 0.3, 0), (-0.18, -0.2, 0), (0, -0.55, 0)], 5)[:-1]], 0.08, material("GreenFeather", (0.08, 0.42, 0.10), 0.5, glow=0.1), (0, 0.1))
        tube([(0, -0.70, 0.05), (0, 0.68, 0.10)], lambda t: 0.032 * (1.1 - t), gold())
    gem(0, 0.22, 0.38, 0.12, emerald())


def shield_bash():
    burst(1.08, "gold", 13, 9, 0.52, power=1.1, core="white")
    with at(0.0, 0, 0.1, -10, 0.84, yaw=-22):
        shield(red(), "cross", steel())


def shield_strength():
    with at(0, 0, 0, 0, 0.94):
        shield(blue(), "cross")
    for x, y in ((-0.44, 0.50), (0.44, 0.50), (-0.34, -0.30), (0.34, -0.30)):
        ball(x * 0.94, y * 0.94, 0.22, 0.065, gold())


def spell_power():
    flame(0, 0.06, 1.0, ("violet", "blue", "cyan"), power=1.3)
    sparks([(0.70, 0.52, 0.16), (-0.70, 0.40, 0.12)], "cyan")


def spell_size():
    orb("blue", 0.50)
    for r, w in ((0.70, 0.030), (0.90, 0.022)):
        tube(circle(r), w, light("cyan", 2.2), 8)
    for k in range(4):
        a = 45 + 90 * k
        with at(math.cos(math.radians(a)) * 0.90, math.sin(math.radians(a)) * 0.90, 0.1, a - 90):
            puff([(0, 0.17), (0.15, -0.10), (0, -0.03), (-0.15, -0.10)], 0.10, gold(), (0, 0.02), ridge=True)


def spellblade():
    flame(0.30, 0.34, 0.88, ("violet", "blue"), -0.3, -45, 1.2)
    long_sword(-45, 0.98, glow="cyan")


def spinning_attack():
    long_sword(-45, 0.86)
    for s in (0, 180):
        arc(0.90, 170 + s, 25 + s, 0.20, "gold", 2.0, z=0.1)


def steady_guard():
    with at(0.36, -0.22, 0, 0, 0.66):
        boot()
    with at(-0.24, 0.14, 0.35, 0, 0.76):
        shield()


def steady_hand():
    with at(-0.10, -0.10, 0, 0, 0.98):
        target()
    with diagonal(135, 0.36, 0.36, 0.72, 0.55):
        arrow()


def strength():
    flame(0, 0.10, 1.06, ("red", "fire"), -0.45, 0, 0.9)
    with at(0, -0.38, 0.1, 0, 0.92):
        sword(glow="red")


def strong_draw():
    bow_and_arrow("fire", 0.30)
    sparks([(0.80, 0.80, 0.20)], "gold")


def stun_spell():
    orb("gold", 0.44)
    rng = random.Random(5)
    for k in range(7):
        a = k * math.tau / 7 + 0.2
        points = [(math.cos(a + rng.uniform(-0.18, 0.18)) * r, math.sin(a + rng.uniform(-0.18, 0.18)) * r) for r in (0.42, 0.58, 0.72, 0.98)]
        bolt(points)
    for x, y, r in ((0.72, 0.70, 0.18), (-0.76, 0.60, 0.15), (0.66, -0.74, 0.15), (-0.66, -0.70, 0.18)):
        star(x, y, 0.4, r, light("gold", 1.5))


def stunning_arrow():
    long_arrow(-45, 1.02, tint="blue", head=light("gold", 1.8))
    for points in (((0.52, 0.44), (0.20, 0.52), (0.26, 0.74), (-0.08, 0.92)), ((0.50, 0.44), (0.58, 0.12), (0.76, 0.16), (0.92, -0.18)), ((0.1, 0.1), (-0.14, 0.24), (-0.20, 0.10), (-0.50, 0.34))):
        bolt(points)
    star(-0.62, 0.62, 0.3, 0.19, light("gold", 1.5))
    star(0.52, -0.52, 0.3, 0.16, light("gold", 1.5))


def swift_arrows():
    long_arrow(-90, 1.0, 0.06, 0.0)
    long_arrow(-90, 0.70, 0.22, 0.52, -0.2)
    long_arrow(-90, 0.70, 0.16, -0.52, -0.2)
    for y, x0, x1 in ((0.24, -1.0, 0.0), (-0.24, -0.92, 0.1), (0.52, -0.98, -0.42), (-0.52, -1.0, -0.48)):
        tube([(x0, y, 0.1), ((x0 + x1) / 2, y, 0.1), (x1, y, 0.1)], lambda t: 0.034 * (0.2 + 0.8 * t) if t < 0.95 else 0.01, light("green", 2.2), 8)


def swing_speed():
    long_sword(-32, 0.92, 0.10, -0.08)
    for r, w in ((1.02, 0.17), (0.78, 0.12)):
        arc(r, 188, 82, w, "gold", 2.0, z=-0.15, x=0.08, y=-0.12)


def toughness():
    with at(0, 0.02, 0, 0, 0.96):
        heart()
        for y, half, bulge in ((0.34, 0.90, 0.44), (-0.12, 0.62, 0.47)):
            tube(smooth([(-half, y + 0.02, 0.06), (-half * 0.5, y - 0.02, bulge * 0.86), (0, y - 0.05, bulge), (half * 0.5, y - 0.02, bulge * 0.86), (half, y + 0.02, 0.06)]), 0.062, steel())
        tube(smooth([(0, 0.60, 0.20), (0, 0.2, 0.47), (0, -0.4, 0.40), (0, -0.88, 0.05)]), 0.062, steel())
        for y in (0.29, -0.17):
            gem(0, y, 0.52, 0.13, gold())


def warding():
    shield(amethyst(), rune_star("violet"))


def weak_spots():
    burst(1.02, "red", 12, 3, 0.45, power=1.0, core="fire")
    long_arrow(-45, 1.02, tint="green")


def weapon_master():
    with diagonal(135, 0.06, 0.06, 0.88, -0.12):
        bow()
    long_sword(-45, 0.94)
    with at(0, -0.02, 0.36, 0, 0.26):
        rose()


def wind_magic():
    def curl(points, width, colour):
        tube(smooth(points, 10), lambda t: width * (0.18 + 0.82 * math.sin(math.pi * min(t * 0.72 + 0.05, 1))), light(colour, 1.7), 10)
    curl([(-0.98, 0.22, 0), (-0.2, 0.26, 0.1), (0.46, 0.30, 0.1), (0.72, 0.60, 0.1), (0.46, 0.86, 0.1), (0.22, 0.66, 0.1), (0.40, 0.52, 0.1)], 0.085, "cyan")
    curl([(-0.92, -0.06, 0.1), (0, -0.04, 0.2), (0.70, -0.06, 0.2), (0.96, -0.32, 0.2), (0.70, -0.58, 0.2), (0.46, -0.40, 0.2), (0.62, -0.26, 0.2)], 0.10, "white")
    curl([(-0.80, -0.36, 0), (-0.2, -0.36, 0.1), (0.14, -0.44, 0.1), (0.20, -0.76, 0.1), (-0.06, -0.90, 0.1), (-0.22, -0.72, 0.1), (-0.06, -0.62, 0.1)], 0.075, "cyan")
    for x, y, turn in ((-0.42, 0.62, 30), (0.0, 0.50, -10)):
        with at(x, y, 0.2, turn, 0.17):
            puff([(0, 1), (0.42, 0.2), (0.32, -0.6), (0, -1), (-0.32, -0.6), (-0.42, 0.2)], 0.22, leaf(), (0, 0), ridge=True)


# ---- Shapes of items, for the slots of the inventory and for skills.

def outline(points, steps=5):
    """A closed smooth outline."""
    return [(p.x, p.y) for p in smooth([(x, y, 0) for x, y in points] + [(*points[0], 0)], steps)[:-1]]


def pauldrons(mat, trim, stone):
    for k in range(3):
        y = -0.52 + k * 0.30
        w = 0.62 + k * 0.10
        puff(outline([(-w, y - 0.16), (-w * 0.8, y + 0.26), (0, y + 0.44), (w * 0.8, y + 0.26), (w, y - 0.16), (0, y - 0.02)]), 0.26, mat, (0, y + 0.18), 0.10 * k, power=0.5)
        tube(smooth([(-w, y - 0.15, 0.10 * k + 0.04), (0, y - 0.02, 0.10 * k + 0.26), (w, y - 0.15, 0.10 * k + 0.04)]), 0.045, trim)
    ball(0, 0.38, 0.36, 0.18, trim)
    gem(0, 0.38, 0.50, 0.12, stone)


def greaves(mat, trim, knee=None):
    for s in (-1, 1):
        puff(outline([(s * 0.06, 0.80), (s * 0.72, 0.80), (s * 0.70, 0.10), (s * 0.60, -0.90), (s * 0.20, -0.90), (s * 0.14, 0.05)]), 0.28, mat, (s * 0.40, 0), power=0.5)
        if knee:
            ball(s * 0.42, -0.06, 0.22, 0.21, knee)
        tube(smooth([(s * 0.20, -0.84, 0.10), (s * 0.40, -0.87, 0.28), (s * 0.60, -0.84, 0.10)]), 0.045, trim)
    box(0, 0.82, 0.10, 1.50, 0.20, 0.42, leather(), 0.06)
    box(0, 0.82, 0.32, 0.28, 0.27, 0.10, trim, 0.04)


def glove(mat, cuff, trim):
    puff(outline([(-0.42, -0.30), (-0.46, 0.20), (0.42, 0.20), (0.40, -0.30), (0, -0.40)]), 0.28, mat, (0, -0.05), power=0.5)
    for k, long in enumerate((0.62, 0.74, 0.70, 0.54)):
        tube([(-0.34 + k * 0.225, 0.08, 0.10), (-0.35 + k * 0.235, 0.12 + long, 0.08)], 0.115, mat, 14)
        ball(-0.35 + k * 0.235, 0.12 + long, 0.08, 0.115, mat)
    tube(smooth([(0.30, -0.18, 0.12), (0.58, 0.05, 0.14), (0.72, 0.34, 0.12)]), 0.125, mat, 14)
    ball(0.72, 0.34, 0.12, 0.125, mat)
    puff(outline([(-0.36, -0.30), (-0.60, -0.96), (0, -1.04), (0.60, -0.96), (0.36, -0.30), (0, -0.26)]), 0.30, cuff, (0, -0.65), 0.04, power=0.5)
    tube(smooth([(-0.59, -0.94, 0.08), (0, -1.02, 0.34), (0.59, -0.94, 0.08)]), 0.05, trim)
    tube(smooth([(-0.38, -0.34, 0.10), (0, -0.36, 0.36), (0.38, -0.34, 0.10)]), 0.045, trim)


def band(metal):
    with at(0, -0.22, 0, 0, 1.0, tip=-16):
        tube([(math.cos(a) * 0.60, math.sin(a) * 0.60, 0) for a in (k * math.tau / 48 for k in range(49))], 0.115, metal, 16)


def bear_ring():
    """A paw with claws."""
    band(bronze())
    puff(circle_outline(0, 0.42, 0.34, 0.27), 0.22, bronze(), (0, 0.42), 0.14)
    ball(0, 0.38, 0.24, 0.20, amber())
    for x, y in ((-0.36, 0.66), (-0.13, 0.80), (0.13, 0.80), (0.36, 0.66)):
        ball(x, y, 0.18, 0.125, amber())
        tube([(x, y + 0.08, 0.20), (x * 1.12, y + 0.26, 0.16)], lambda t: 0.055 * (1 - 0.9 * t), ivory(), 8)


def blood_ring():
    """A drop between two fangs."""
    band(iron())
    for s in (-1, 1):
        tube(smooth([(s * 0.26, 0.24, 0.10), (s * 0.46, 0.50, 0.14), (s * 0.30, 0.94, 0.16)]), lambda t: 0.11 * (1 - 0.88 * t), iron(), 12)
    with at(0, 0.56, 0.22):
        drop(ruby(), 0.42)


def hawk_ring():
    """Wings around a green eye."""
    band(steel())
    for s in (-1, 1):
        with at(s * 0.20, 0.44, 0.06, s * -14):
            for k in range(4):
                with at(0, 0, 0.03 * k, s * (-82 + k * 20)):
                    puff(outline([(0, 0), (0.11, 0.30), (0, 0.80 - 0.10 * k), (-0.11, 0.30)]), 0.07, steel(), (0, 0.3))
    ball(0, 0.46, 0.14, 0.24, gold())
    gem(0, 0.46, 0.30, 0.17, emerald())


def misers_ring():
    """A coin on a thick ring."""
    band(gold())
    with at(0, 0.52, 0.10, tip=78):
        lathe([(0, -0.07), (0.44, -0.07), (0.47, -0.03), (0.47, 0.05), (0.44, 0.08), (0.37, 0.08), (0.34, 0.04), (0, 0.04)], gold(), 40)
    with at(0, 0.52, 0.12, tip=-12):
        star(0, 0, 0.06, 0.26, gold(), 5)


def life_ring():
    band(gold())
    ball(0, 0.32, 0.06, 0.20, gold())
    with at(0, 0.60, 0.20):
        heart(ruby(), 0.44)


def springs_ring():
    """Water that wells up out of silver leaves."""
    band(steel())
    for turn in (-62, -30, 30, 62):
        with at(0, 0.24, 0.05, turn):
            puff(outline([(0, 0), (0.15, 0.24), (0, 0.62), (-0.15, 0.24)]), 0.09, steel(), (0, 0.24))
    ball(0, 0.54, 0.20, 0.29, sapphire())
    for x, y in ((-0.40, 0.88), (0.42, 0.92), (0.02, 1.02)):
        ball(x, y, 0.16, 0.075, sapphire())


def thorns_ring():
    with at(0, -0.24, 0, 0, 1.0, tip=-16):
        thorn_ring(0.60, 5, 0.06, 11)
    with at(0, 0.46, 0.22, 0, 0.43):
        rose()


def star_ring():
    band(steel())
    ball(0, 0.34, 0.06, 0.17, steel())
    star(0, 0.58, 0.18, 0.46, amethyst(), 5)
    spark(0.16, 0.78, 0.24, "white", 0.5, 2.0)


def circle_outline(x, y, w, h): return [(x + math.cos(a) * w, y + math.sin(a) * h) for a in (k * math.tau / 40 for k in range(40))]


def arrows(count):
    """A bundle of arrows, tied together. count: how many of them can be seen."""
    for k in range(count):
        share = k - (count - 1) / 2
        with at(share * 0.10, 0, 0.05 * (k % 2), -45 - share * 7, 1.0):
            arrow(long=1.9)
    with at(0, 0, 0, -45):
        for y in (-0.07, 0.0, 0.07):
            tube([(math.cos(a) * (0.13 + 0.05 * count), y, math.sin(a) * 0.16) for a in (k * math.tau / 24 for k in range(25))], 0.04, leather(), 8)


def ring(stone):
    band(gold())
    for s in (-1, 1):
        ball(s * 0.30, 0.36, 0.12, 0.12, gold())
    puff(outline([(0, 0.98), (0.34, 0.82), (0.40, 0.52), (0.20, 0.26), (-0.20, 0.26), (-0.40, 0.52), (-0.34, 0.82)], 3), 0.18, gold(), (0, 0.6), 0.08)
    gem(0, 0.60, 0.20, 0.32, stone)


def backpack():
    puff(outline([(-0.66, -0.80), (-0.78, -0.10), (-0.62, 0.62), (0, 0.80), (0.62, 0.62), (0.78, -0.10), (0.66, -0.80), (0, -0.92)]), 0.44, leather(), (0, -0.1), power=0.4)
    puff(outline([(-0.64, 0.62), (-0.70, 0.08), (0, -0.16), (0.70, 0.08), (0.64, 0.62), (0, 0.84)]), 0.24, material("Flap", (0.32, 0.13, 0.05), 0.5, vary=0.35, coat=0.2), (0, 0.35), 0.30, both=False)
    tube(smooth([(-0.70, 0.08, 0.36), (0, -0.16, 0.50), (0.70, 0.08, 0.36)]), 0.045, gold())
    box(0, -0.18, 0.52, 0.26, 0.32, 0.12, gold(), 0.04)
    tube(smooth([(-0.26, 0.76, 0), (-0.18, 1.02, 0), (0.18, 1.02, 0), (0.26, 0.76, 0)]), 0.06, leather())
    gem(0, -0.18, 0.60, 0.09, ruby())


def scaled(draw, size=1.0, x=0.0, y=0.0, turn=0.0):
    def inside():
        with at(x, y, 0, turn, size):
            draw()
    return inside


ICONS = {
    "Sword": lambda: long_sword(size=1.14), "Bow": scaled(bow_and_arrow, 1.10), "Spear": spear, "Fist": scaled(gauntlet, 0.98, 0, 0.12), "Magic": magic,
    "Shield": scaled(shield, 1.0), "Star": lambda: star(0, -0.05, 0, 1.04), "Coin": lambda: (coins(-0.36, -0.42, 5, 0.50), coins(0.46, -0.60, 2, 0.46, 0.4), coin(0.36, -0.10, 0.75, 0.42, -20)),
    "Heart": scaled(heart, 1.02), "Mana": scaled(drop, 1.04), "Pause": pause, "Cancel": cancel, "SkillTree": skill_tree, "AttackArrow": attack_arrow,
    "PotionFull": lambda: potion(full=1.0), "PotionHalfFull": lambda: potion(full=0.62), "PotionBarelyFull": lambda: potion(full=0.34), "PotionEmpty": lambda: potion(full=0),
    "Build": build, "Scroll": scroll, "ScrollClosed": scroll_closed, "WaxSeal": wax_seal, "Quill": quill, "Map": world_map, "Quests": quests,
    "RingRuby": lambda: ring(ruby()),
    "Backpack": scaled(backpack, 0.96, 0, -0.04),
    "ManaPotion": lambda: potion(material("ManaElixir", (0.0, 0.09, 0.75), 0.3, glow=0.50), 1.0),
    "ArmourTraining": armour_training, "BattleCry": battle_cry, "BattleMage": battle_mage, "Bloodthirst": bloodthirst, "CastSpeed": cast_speed, "ClearMind": clear_mind,
    "CriticalHits": critical_hits, "CrownOfThorns": crown_of_thorns, "EnchantedArmour": enchanted_armour, "EnchantedArrows": enchanted_arrows, "EndlessQuiver": endless_quiver,
    "ExperienceGain": experience_gain, "FireArrow": fire_arrow, "Fireball": fireball, "Fists": fists, "Focus": focus, "FreeCasting": free_casting, "GoldFound": gold_found,
    "Heal": heal, "HealthRegeneration": health_regeneration, "HeavyBlows": heavy_blows, "HuntersInstinct": hunters_instinct, "LightFeet": light_feet, "LongShot": long_shot,
    "LongStuns": long_stuns, "MagicShield": magic_shield, "ManaPool": mana_pool, "ManaRegeneration": mana_regeneration, "MultiShot": multi_shot, "Potions": potions,
    "QuickDraw": quick_draw, "QuickEye": quick_eye, "RunningSpeed": running_speed, "ScoutArmour": scout_armour, "ShieldBash": shield_bash, "ShieldStrength": shield_strength,
    "SpellPower": spell_power, "SpellSize": spell_size, "Spellblade": spellblade, "SpinningAttack": spinning_attack, "SteadyGuard": steady_guard, "SteadyHand": steady_hand,
    "Strength": strength, "StrongDraw": strong_draw, "StunSpell": stun_spell, "StunningArrow": stunning_arrow, "SwiftArrows": swift_arrows, "SwingSpeed": swing_speed,
    "Toughness": toughness, "Warding": warding, "WeakSpots": weak_spots, "WeaponMaster": weapon_master, "WindMagic": wind_magic,
}


# ------------------------------------------------------------------------------------------------- items from their models

GLOWING = {models.FIRE: ("fire", 1.0), models.FIRE_LIGHT: ("gold", 1.4), models.FROST: ("cyan", 0.4), models.FROST_LIGHT: ("white", 0.5), models.VIOLET: ("violet", 1.0), models.VIOLET_LIGHT: ("violet", 1.8)}
STONES = {models.GREEN_LIGHT: emerald, (0.22, 0.45, 0.95, 1): sapphire}
TEAM = (0.13, 0.24, 0.58)


def linear(c): return c ** 2.2


def surface(colour):
    """The material for a colour of a model. What its alpha means is explained in build_characters.py."""
    if colour in GLOWING:
        return light(*GLOWING[colour])
    if colour in STONES:
        return STONES[colour]()
    r_, g, b, kind = colour
    name = "Model " + " ".join(f"{c:.2f}" for c in colour)
    if abs(kind - 0.9) < 0.04:
        return material(name, tuple(min(linear(c) * 1.45 + 0.02, 1) for c in (r_, g, b)), 0.27, 1.0, dark=0.75)
    if kind == 0:
        return material(name, tuple(linear(c * t * 1.5) for c, t in zip((r_, g, b), TEAM)), 0.7, vary=0.22, scale=7, dark=0.6)
    return material(name, tuple(linear(c) for c in (r_, g, b)), 0.55, vary=0.30, coat=0.15, scale=6)


def model(build, view, keep=None, change=None, bevel=0.0025, fill=0.97):
    """Shows a model of the game, turned by a matrix and made to fit. keep: which faces, by their middle and colour."""
    made = models.Builder("Item")
    made.roundness = 3
    build(made)
    points = [view @ (change(v) if change else v) for v in made.verts]
    faces = []
    for face, colour in zip(made.faces, made.colors):
        middle = sum((made.verts[i] for i in face), Vector()) / len(face)
        # No skin, no hair, and no arrow on a bow.
        if colour[3] not in (0.25, 0.5, 0.75) and (keep is None or keep(middle, colour)):
            faces.append((face, colour))
    used = {i for face, _ in faces for i in face}
    low = [min(points[i][k] for i in used) for k in range(3)]
    high = [max(points[i][k] for i in used) for k in range(3)]
    size = 2 * fill / max(high[0] - low[0], high[1] - low[1])
    centre = Vector([(a + b) / 2 for a, b in zip(low, high)])
    data = bpy.data.meshes.new("Item")
    data.from_pydata([(p - centre) * size for p in points], [], [face for face, _ in faces])
    order = list(dict.fromkeys(colour for _, colour in faces))
    for colour in order:
        data.materials.append(surface(colour))
    for polygon, (_, colour) in zip(data.polygons, faces):
        polygon.material_index = order.index(colour)
        polygon.use_smooth = True
    obj = bpy.data.objects.new("Item", data)
    bpy.context.scene.collection.objects.link(obj)
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.mesh.delete_loose()
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.mesh.normals_make_consistent(inside=False)
    bpy.ops.object.mode_set(mode="OBJECT")
    if bevel:
        # Worn edges catch the light.
        edges = obj.modifiers.new("Bevel", "BEVEL")
        edges.width, edges.segments, edges.limit_method, edges.angle_limit = bevel * size, 2, "ANGLE", math.radians(35)
    data.set_sharp_from_angle(angle=math.radians(38))


def axes(right, up, towards, turn=0.0, yaw=0.0, pitch=0.0):
    """A view of a model by the ways that go right, up and towards the viewer in the picture."""
    return (Matrix.Rotation(math.radians(turn), 4, "Z") @ Matrix.Rotation(math.radians(pitch), 4, "X") @ Matrix.Rotation(math.radians(yaw), 4, "Y")
            @ Matrix((right, up, towards)).to_4x4())


def shorter(low, share):
    """A long shaft would leave no room for what is on it."""
    return lambda v: Vector((v.x, v.y, low + (v.z - low) * share if v.z < low else v.z))


BLADE = lambda turn=-45, yaw=24: axes((0, 1, 0), (0, 0, 1), (1, 0, 0), turn, yaw)
BODY = lambda yaw=24, pitch=12: axes((1, 0, 0), (0, 0, 1), (0, -1, 0), 0, yaw, pitch)


def weapon(name, view, **more):
    return lambda: model(models.WEAPONS[name], view, **more)


def armour(name, view, **more):
    return lambda: model(models.PARTS[name], view, bevel=0.004, **more)


def item_icons():
    icons = {}
    m = models
    # Gloves and shoulders are too small on a character to show much, so these are drawn, in the colours of their set:
    # the piece, its cuff or stone, and its trim.
    looks = {
        "Rusty": (m.RUST[m.STEEL], m.LEATHER_DARK, m.RUST[m.STEEL_DARK]), "Iron": (m.IRON, m.LEATHER, m.DULL[m.STEEL_DARK]), "Mail": (m.STEEL, m.LEATHER, m.IRON),
        "Steel": (m.STEEL_LIGHT, m.STEEL, m.SOLDIER[m.GOLD]), "Plate": (m.STEEL_LIGHT, (0.22, 0.45, 0.95, 1), m.GOLD),
        "Leather": (m.LEATHER_LIGHT, m.LEATHER_DARK, m.LEATHER), "Studded": ((0.29, 0.18, 0.13, 1), (0.46, 0.33, 0.23, 1), m.STEEL),
        "Scout": (m.SCOUT[m.LEATHER], m.LEATHER, m.SCOUT[m.LEATHER_LIGHT]), "Hunter": (m.HUNTER[m.LEATHER], m.LEATHER_DARK, m.GOLD), "Shadow": (m.SHADOW[m.LEATHER], m.SHADOW[m.LEATHER_DARK], m.STEEL_LIGHT),
        "Novice": (m.LINEN_DARK, m.LINEN_DARK, m.LEATHER), "Adept": (m.CLOTH_DARK, m.LEATHER, m.LEATHER_LIGHT), "Mystic": (m.CLOTH, m.CLOTH_DARK, m.STEEL_LIGHT),
        "Sorcerer": ((0.20, 0.10, 0.30, 1), m.CLOTH, m.GOLD), "Archmage": ((0.80, 0.77, 0.70, 1), m.CLOTH, m.GOLD),
    }
    for name in ("ShortSword", "ArmingSword", "LongSword", "KnightSword", "ThornSword"):
        icons[name] = weapon(name, BLADE())
    for name in ("HandAxe", "BeardedAxe", "BattleAxe", "KnightAxe", "ThornAxe"):
        icons[name] = weapon(name, BLADE(-38, 18), change=shorter(0.22, 0.55))
    for name in ("LevySpear", "SoldierSpear", "WingedSpear", "KnightSpear", "ThornSpear"):
        icons[name] = weapon(name, BLADE(-45, 18), change=shorter(0.68, 0.16))
    for name in ("WoodenStaff", "EmeraldStaff", "FrostStaff", "FireStaff", "ThornStaff"):
        icons[name] = weapon(name, BLADE(-38, 12), change=shorter(0.44, 0.24))
    for name in ("TrainingBow", "HuntingBow", "WarBow", "LongBow", "ThornBow"):
        icons[name] = weapon(name, axes((0, 0, 1), (0, 1, 0), (-1, 0, 0), 38, 14), change=lambda v: Vector((v.x * 1.5, v.y, v.z * 1.5)))
    for name in ("RoundShield", "BandedShield", "KiteShield", "KnightShield", "ThornShield"):
        icons[name] = weapon(name, axes((0, 0, -1), (0, -1, 0), (-1, 0, 0), 0, 20, 8))
    icons |= {"BearRing": bear_ring, "BloodRing": blood_ring, "HawkRing": hawk_ring, "MisersRing": misers_ring, "RingOfLife": life_ring,
              "RingOfSprings": springs_ring, "RingOfThorns": thorns_ring, "StarRing": star_ring, "Arrows10": lambda: arrows(3), "Arrows50": lambda: scaled(quiver, 1.0, 0, 0.08)()}
    for line, sets in (("Heavy", ("Rusty", "Iron", "Mail", "Steel", "Plate")), ("Light", ("Leather", "Studded", "Scout", "Hunter", "Shadow")), ("Robe", ("Novice", "Adept", "Mystic", "Sorcerer", "Archmage"))):
        for name in sets:
            icons[name + "Head"] = armour(name + "Head", BODY(28, 8))
            icons[name + "Shoulders"] = lambda look=looks[name]: pauldrons(surface(look[0]), surface(look[2]), surface(look[1]))
            icons[name + "Chest"] = armour(name + "Chest", BODY(22, 8))
            if name in ("Steel", "Plate"):
                icons[name + "Gloves"] = lambda look=looks[name]: scaled(lambda: gauntlet(surface(look[0]), surface(look[2])), 0.94, 0, 0.12)()
            else:
                icons[name + "Gloves"] = lambda look=looks[name]: glove(surface(look[0]), surface(look[1]), surface(look[2]))
            icons[name + "Legs"] = armour(name + "Legs", BODY(22, 8))
            icons[name + "Boots"] = armour(name + "Boots", BODY(34, 16))
    return icons


# ------------------------------------------------------------------------------------------------------------ rendering

def sky(world):
    """What the metal reflects: a warm light above, a cool one below, and dark between them."""
    world.use_nodes = True
    nodes, links = world.node_tree.nodes, world.node_tree.links
    where = nodes.new("ShaderNodeTexCoord")
    turned = nodes.new("ShaderNodeMapping")
    turned.inputs["Rotation"].default_value = (0, math.radians(-28), 0)
    split = nodes.new("ShaderNodeSeparateXYZ")
    ramp = nodes.new("ShaderNodeValToRGB")
    half = nodes.new("ShaderNodeMapRange")
    half.inputs["From Min"].default_value = -1
    links.new(where.outputs["Generated"], turned.inputs["Vector"])
    links.new(turned.outputs["Vector"], split.inputs[0])
    links.new(split.outputs["Y"], half.inputs["Value"])
    links.new(half.outputs["Result"], ramp.inputs["Fac"])
    stops = [(0.0, (0.06, 0.12, 0.36)), (0.22, (0.20, 0.34, 0.80)), (0.36, (0.03, 0.04, 0.10)), (0.50, (0.10, 0.09, 0.12)), (0.60, (0.55, 0.46, 0.38)), (0.74, (1.7, 1.45, 1.10)), (0.86, (0.75, 0.70, 0.68)), (1.0, (0.35, 0.38, 0.5))]
    ramp.color_ramp.elements[0].position, ramp.color_ramp.elements[1].position = stops[0][0], stops[-1][0]
    for position, _ in stops[1:-1]:
        ramp.color_ramp.elements.new(position)
    for element, (_, colour) in zip(ramp.color_ramp.elements, stops):
        element.color = (*colour, 1)
    links.new(ramp.outputs["Color"], nodes["Background"].inputs["Color"])


def lamp(way, power, colour, angle=0.2):
    data = bpy.data.lights.new("Lamp", "SUN")
    data.energy, data.color, data.angle = power, colour, angle
    obj = bpy.data.objects.new("Lamp", data)
    obj.rotation_euler = Vector(way).to_track_quat("-Z", "Y").to_euler()
    bpy.context.scene.collection.objects.link(obj)


def start(width, height, view):
    """An empty scene, lit from the upper left, seen from straight in front. view: how wide the picture is in the world."""
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    try:
        preferences = bpy.context.preferences.addons["cycles"].preferences
        preferences.compute_device_type = "OPTIX"
        preferences.get_devices()
        for device in preferences.devices:
            device.use = device.type == "OPTIX"
        scene.cycles.device = "GPU"
    except Exception as problem:
        print("Rendering without the graphics card:", problem)
    scene.cycles.samples = SAMPLES
    scene.cycles.use_denoising = True
    scene.cycles.max_bounces = 6
    scene.render.use_persistent_data = True
    scene.render.film_transparent = True
    scene.view_settings.view_transform = "Standard"
    scene.render.resolution_x, scene.render.resolution_y = width, height
    scene.world = bpy.data.worlds.new("World")
    sky(scene.world)
    lamp((0.55, -0.75, -0.9), 2.6, (1.0, 0.93, 0.82))
    lamp((-0.8, 0.7, -0.25), 1.6, (0.35, 0.55, 1.0))
    data = bpy.data.cameras.new("Camera")
    data.type = "ORTHO"
    data.ortho_scale = view if width >= height else view * height / width
    camera = bpy.data.objects.new("Camera", data)
    camera.location = (0, 0, 20)
    scene.collection.objects.link(camera)
    scene.camera = camera
    return scene


def picture():
    """The rendered picture as rows from the top, with straight alpha."""
    path = os.path.join(bpy.app.tempdir, "icon.png")
    bpy.context.scene.render.filepath = path
    bpy.ops.render.render(write_still=True)
    image = bpy.data.images.load(path)
    w, h = image.size
    data = np.empty(w * h * 4, dtype=np.float32)
    image.pixels.foreach_get(data)
    bpy.data.images.remove(image)
    return data.reshape(h, w, 4)[::-1].copy()


def light_only():
    """The same picture with only what glows by itself."""
    scene = bpy.context.scene
    lamps = [obj for obj in scene.objects if obj.type == "LIGHT"]
    for obj in lamps:
        obj.hide_render = True
    sky_light = scene.world.node_tree.nodes["Background"].inputs["Strength"]
    sky_light.default_value, scene.cycles.samples = 0, 8
    data = picture()
    sky_light.default_value, scene.cycles.samples = 1, SAMPLES
    for obj in lamps:
        obj.hide_render = False
    return data[..., :3] * data[..., 3:]


def blurred(data, radius):
    reach = int(radius * 3)
    weights = np.exp(-0.5 * (np.arange(-reach, reach + 1) / radius) ** 2)
    weights /= weights.sum()
    for axis in (0, 1):
        data = sum(w * np.roll(np.pad(data, [(reach, reach) if a == axis else (0, 0) for a in range(data.ndim)]), k, axis).take(range(reach, reach + data.shape[axis]), axis)
                   for k, w in zip(range(-reach, reach + 1), weights))
    return data


def over(top, below):
    """Both with straight alpha."""
    a, b = top[..., 3:], below[..., 3:]
    alpha = a + b * (1 - a)
    return np.concatenate(((top[..., :3] * a + below[..., :3] * b * (1 - a)) / np.maximum(alpha, 1e-5), alpha), axis=2)


def finished(outline=2.4, glow=1.0):
    """Adds a dark edge, so it is readable on everything, and the light around what glows."""
    data, shine = picture(), light_only()
    # A little more contrast and colour, for a small picture on a busy background.
    grey = data[..., :3] @ np.array((0.30, 0.59, 0.11), dtype=np.float32)
    data[..., :3] = np.clip(grey[..., None] + (data[..., :3] - grey[..., None]) * 1.12, 0, 1) ** 1.10 * 1.04
    edge = np.zeros_like(data)
    edge[..., :3] = (0.035, 0.022, 0.018)
    edge[..., 3] = np.clip(blurred(data[..., 3], outline) * 2.6, 0, 1) * 0.88
    result = over(data, edge)
    if glow:
        halo = blurred(shine, 4) * 0.8 + blurred(shine, 11) * 0.9
        strength = halo.max(axis=2, keepdims=True)
        around = np.concatenate((halo / np.maximum(strength, 1e-5), np.clip(strength * 1.15 * glow, 0, 0.85)), axis=2)
        behind = over(around, edge)
        result = over(data, behind)
        result[..., :3] = np.clip(result[..., :3] + halo * 0.16 * glow * result[..., 3:], 0, 1)
    return result


def write(path, data, size, box=None):
    """An SVG of a size in pixels, with the picture inside."""
    h, w = data.shape[:2]
    image = bpy.data.images.new("Out", w, h, alpha=True)
    image.pixels.foreach_set(np.clip(data[::-1], 0, 1).astype(np.float32).ravel())
    temporary = os.path.join(bpy.app.tempdir, "out.png")
    image.filepath_raw, image.file_format = temporary, "PNG"
    image.save()
    bpy.data.images.remove(image)
    with open(temporary, "rb") as file:
        inside = base64.b64encode(file.read()).decode()
    width, height = size
    with open(path, "w", newline="\n") as file:
        file.write(f'<svg xmlns="http://www.w3.org/2000/svg" xmlns:xlink="http://www.w3.org/1999/xlink" width="{width}" height="{height}" viewBox="0 0 {width} {height}">'
                   f'<image width="{width}" height="{height}" xlink:href="data:image/png;base64,{inside}"/></svg>\n')


def main():
    wanted = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    items = item_icons()
    os.makedirs(os.path.join(TARGET, "Items"), exist_ok=True)
    for name, draw in (ICONS | items).items():
        if wanted and name not in wanted:
            continue
        start(RESOLUTION, RESOLUTION, VIEW)
        draw()
        size = SIZES.get(name, 50)
        write(os.path.join(TARGET, "Items" if name in items else "", name + ".svg"), finished(), (size, size))
        print("ICON", name)


if __name__ == "__main__":
    main()
