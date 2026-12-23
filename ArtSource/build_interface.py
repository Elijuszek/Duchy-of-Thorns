"""Models the frames of the interface and renders them: buttons, panels, bars, joysticks and the skills of the tree.

    blender --background --factory-startup --python ArtSource/build_interface.py [-- Name ...]

They are dark tooled leather and oxblood enamel in carved gold, with the thorns and roses of the Duchy. Only the skills
themselves are night-blue, because their tree hangs in the sky. Everything is written to Sprites/UI. The sizes, and the
borders that MainTheme.tres doesn't stretch, are the same in both places. What lies between those borders is stretched, or
repeated for the main panel: its patterns repeat every PATTERN pixels, so they join wherever they are cut.

Sizes are in pixels of a 1280 x 720 screen, from the upper left.
"""
import math
import os
import random
import sys
from contextlib import contextmanager

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy
import numpy as np
from mathutils import Matrix, Vector

import build_icons as art
from build_icons import at, ball, gem, gold, leaf, light, material, plate, puff, ruby, sapphire, smooth, steel, tube

# Somewhere else to try something first.
ROOT = os.environ.get("INTERFACE_TARGET") or os.path.join(art.HERE, "..", "Sprites", "UI")
UNIT = 40.0  # Pixels in one unit of the world.
PATTERN = 120  # Pixels after which the embossed pattern repeats.
W = H = 0


def height_ramp(nodes, links):
    """A colour ramp from the lower edge of the piece to the upper one."""
    where, split, part, ramp = nodes.new("ShaderNodeNewGeometry"), nodes.new("ShaderNodeSeparateXYZ"), nodes.new("ShaderNodeMapRange"), nodes.new("ShaderNodeValToRGB")
    part.inputs["From Min"].default_value, part.inputs["From Max"].default_value = -H / 2 / UNIT, H / 2 / UNIT
    links.new(where.outputs["Position"], split.inputs[0])
    links.new(split.outputs["Y"], part.inputs["Value"])
    links.new(part.outputs["Result"], ramp.inputs["Fac"])
    return ramp


def P(x, y, z=0.0):
    return ((x - W / 2) / UNIT, (H / 2 - y) / UNIT, z)


def px(n): return n / UNIT


# ---------------------------------------------------------------------------------------------------------- materials

def enamel(name="Night", top=(0.030, 0.034, 0.125), low=(0.008, 0.007, 0.034), clear=0.0, flat=False):
    """Night-blue, lighter at the top. With clear the game shows through."""
    if name in bpy.data.materials:
        return bpy.data.materials[name]
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nodes, links = m.node_tree.nodes, m.node_tree.links
    ramp = height_ramp(nodes, links)
    ramp.color_ramp.elements[0].color, ramp.color_ramp.elements[1].color = (*low, 1), (*top, 1)
    if flat:
        shader = nodes.new("ShaderNodeEmission")
        links.new(ramp.outputs["Color"], shader.inputs["Color"])
        out = nodes["Material Output"]
        mix, gone = nodes.new("ShaderNodeMixShader"), nodes.new("ShaderNodeBsdfTransparent")
        mix.inputs["Fac"].default_value = clear
        links.new(shader.outputs[0], mix.inputs[1])
        links.new(gone.outputs[0], mix.inputs[2])
        links.new(mix.outputs[0], out.inputs["Surface"])
    else:
        shader = nodes["Principled BSDF"]
        shader.inputs["Base Color"].default_value = (*(c * 0.30 for c in low), 1)
        links.new(ramp.outputs["Color"], shader.inputs["Emission Color"])
        shader.inputs["Emission Strength"].default_value = 1.0
        shader.inputs["Roughness"].default_value = 0.5
        shader.inputs["Specular IOR Level"].default_value = 0.25
        shader.inputs["Alpha"].default_value = 1 - clear
    return m


def old_gold(): return material("OldGold", (0.74, 0.38, 0.09), 0.34, 1.0, dark=0.85)
def bright_gold(): return material("BrightGold", (1.0, 0.66, 0.22), 0.22, 1.0, dark=0.8)
def dark_wood(): return material("DarkWood", (0.022, 0.009, 0.005), 0.6)
def dull(): return material("Dull", (0.20, 0.19, 0.24), 0.5, 1.0, dark=0.8)


def leather(): return material("Tooled", (0.052, 0.0175, 0.0065), 0.85)
def tooling(): return material("Tooling", (0.080, 0.029, 0.0105), 0.62)
def silver(): return material("Silver", (0.30, 0.31, 0.33), 0.42, 1.0, dark=0.9)
def dark_silver(): return material("DarkSilver", (0.13, 0.135, 0.15), 0.5, 1.0, dark=0.9)


# -------------------------------------------------------------------------------------------------------------- shapes

def rounded(inset, radius):
    out = []
    for cx, cy, a in ((W - inset - radius, inset + radius, -90), (W - inset - radius, H - inset - radius, 0), (inset + radius, H - inset - radius, 90), (inset + radius, inset + radius, 180)):
        for k in range(13):
            b = math.radians(a + k * 90 / 12)
            out.append(P(cx + math.cos(b) * radius, cy + math.sin(b) * radius)[:2])
    return out


def frame(shape, inset, radius, width, metal, z=0.0, thick=5.0):
    outer, inner = shape(inset, radius), shape(inset + width, radius)
    plate(outer, px(thick), metal, px(min(width, thick) * 0.42), [inner[::-1]], z + px(thick / 2))


def line(shape, inset, radius, thin, metal, z=0.0):
    points = [(x, y, z) for x, y in shape(inset, radius)]
    tube(points + points[:1], px(thin), metal, 8)


def ring(r, thick, metal, z=0.0, x=None, y=None):
    cx, cy, _ = P(W / 2 if x is None else x, H / 2 if y is None else y)
    tube([(cx + px(r) * math.cos(a), cy + px(r) * math.sin(a), z) for a in (k * math.tau / 96 for k in range(97))], px(thick), metal, 12)


def disc(r, metal, height=3.0, z=0.0, power=0.5):
    puff([(px(r) * math.cos(a), px(r) * math.sin(a)) for a in (k * math.tau / 72 for k in range(72))], px(height), metal, (0, 0), z, power, both=False)


def ticks(r0, r1, count, thick, metal, z=0.0, every=0, long=0.0):
    for k in range(count):
        a = k * math.tau / count + math.pi / 2
        out = r1 + (long if every and k % every == 0 else 0)
        tube([(px(r0) * math.cos(a), px(r0) * math.sin(a), z), (px(out) * math.cos(a), px(out) * math.sin(a), z)], px(thick), metal, 6)


def stars(count, seed, inside, z, size=0.5):
    rng = random.Random(seed)
    for _ in range(count * 6):
        x, y = rng.uniform(0, W), rng.uniform(0, H)
        if inside(x, y) and count > 0:
            count -= 1
            r = size * rng.choice((0.7, 0.8, 1.0, 1.6))
            ball(*P(x, y, z), px(r), light(rng.choice(("white", "white", "gold", "violet")), 1.6))


def small_leaf(x, y, turn, size, z=0.2):
    with at(*P(x, y, z), turn, px(size)):
        puff([(0, 1), (0.42, 0.2), (0.32, -0.6), (0, -1), (-0.32, -0.6), (-0.42, 0.2)], 0.3, leaf(), (0, 0), ridge=True)


def stem(): return material("Stem", (0.10, 0.17, 0.045), 0.5, vary=0.3, coat=0.3)


def thorn_vine(points, thick, seed=0, leaves=3, z=0.18, size=6.5):
    """points in pixels. It gets thinner to its end."""
    rng = random.Random(seed)
    path = smooth([P(x, y, z) for x, y in points], 14)
    tube(path, lambda t: px(thick) * (1 - 0.7 * t), stem(), 10)
    n = len(path)
    for k in range(5, n - 3, 7):
        way = (path[k + 1] - path[k]).normalized()
        side = Vector((-way.y, way.x, 0.35)) * (1 if (k // 7) % 2 else -1)
        t = 1 - 0.5 * k / n
        tube([path[k], path[k] + side * px(2.6) * t, path[k] + side * px(5.4) * t + way * px(1.6)], lambda u, t=t: px(1.5) * (1 - u) * t, stem(), 7)
    for k in range(leaves):
        i = int(n * (0.30 + 0.66 * k / max(leaves, 1)))
        p = path[i]
        way = (path[i] - path[i - 1]).normalized()
        turn = math.degrees(math.atan2(way.y, way.x)) - 90 + (48 if k % 2 else -48)
        a = math.radians(turn + 90)
        with at(p.x + math.cos(a) * px(size * 0.9), p.y + math.sin(a) * px(size * 0.9), p.z + 0.05, turn, px(size) * rng.uniform(0.85, 1.1)):
            puff([(0, 1), (0.42, 0.2), (0.32, -0.6), (0, -1), (-0.32, -0.6), (-0.42, 0.2)], 0.3, leaf(), (0, 0), ridge=True)


def rose_at(x, y, r, z=0.25):
    with at(*P(x, y, z), size=px(r) / 0.95):
        art.rose()


def emboss(points, thick, metal=None, z=0.03, closed=False):
    """A raised line, in pixels from the upper left."""
    path = [P(x, y, z) for x, y in points]
    tube(path + path[:1] if closed else path, px(thick), metal or tooling(), 6)


def pressed(shape, x, y, turn, size, height=0.30):
    """A shape that swells a little out of the leather."""
    with at(*P(x, y, 0.008), turn, px(size)):
        puff(shape, height, tooling(), (0, 0), both=False)


PETAL = [(math.sin(a) * 0.62, 0.55 + math.cos(a) * 0.50) for a in (k * math.tau / 20 for k in range(20))]
LEAF = [(0, 1.0), (0.30, 0.45), (0.34, 0.0), (0.18, -0.55), (0, -0.8), (-0.18, -0.55), (-0.34, 0.0), (-0.30, 0.45)]


def embossed_rose(x, y, r):
    """Five petals over five petals, as pressed into leather."""
    for k in range(5):
        a = 36 + 72 * k
        pressed(LEAF, x - math.sin(math.radians(a)) * r * 1.12, y - math.cos(math.radians(a)) * r * 1.12, a, r * 0.52)
    for size, turn, lift in ((1.0, 0, 0.0), (0.56, 36, 0.035)):
        for k in range(5):
            with at(*P(x, y, 0.012 + lift), turn + 72 * k, px(r * size)):
                puff(PETAL, 0.24, tooling(), (0, 0.55), both=False)
    ball(*P(x, y, 0.06), px(r * 0.17), tooling())


def damask():
    """Thorny vines in the way of old wallpaper, with a rose in every opening. It goes on under the frame."""
    n = PATTERN
    inside = lambda x, y: 13 < x < W - 13 and 13 < y < H - 13
    for column in range(-1, W * 2 // n + 2):
        sign = 1 if column % 2 == 0 else -1
        at_ = lambda y: W / 2 + n / 4 + column * n / 2 + sign * 0.185 * n * math.cos(math.tau * (y - H / 2) / n)
        path = [(at_(y), y) for y in range(0, H + 1, 4) if inside(at_(y), y)]
        if len(path) > 3:
            emboss(path, 1.5, z=0.012)
        for k in range(-20, 21):
            y = H / 2 + (k + 0.5) * n / 10
            x, side = at_(y), 1 if k % 2 else -1
            if inside(x + side * 9, y):
                if k % 5 == 2:
                    pressed(LEAF, x + side * 7, y - 5, -side * 52, 7)
                else:
                    tube([P(x, y, 0.02), P(x + side * 6.5, y - 2.5, 0.03)], lambda t: px(1.5) * (1 - 0.9 * t), tooling(), 6)
    for row in range(-3, 4):
        for column in range(-3, 4):
            x, y = W / 2 + column * n / 2, H / 2 + row * n / 2
            if (row + column) % 2 == 0 and inside(x, y):
                embossed_rose(x, y, 15)
                for s in (-1, 1):
                    if inside(x, y + s * 42):
                        for turn, far in ((0, 34), (38, 30), (-38, 30)):
                            a = math.radians(turn)
                            pressed(LEAF, x + math.sin(a) * far * 0.42, y + s * far, (0 if s < 0 else 180) - turn * -s, 7 if turn == 0 else 5)


# -------------------------------------------------------------------------------------------------------------- pieces

def button(metal, top, low, name, lit=None, plain=False):
    """plain: without the stones and leaves, for a low button."""
    def draw():
        puff(rounded(4, 9), px(3.0), enamel(name, top, low), (0, 0), 0, 0.25, both=False)
        line(rounded, 4.4, 9, 2.3, metal(), 0.06)
        line(rounded, 9.0, 6, 0.6, light(lit, 2.0) if lit else metal(), px(3.2))
        for s in () if plain else (-1, 1):
            X = lambda d: d if s > 0 else W - d
            with at(*P(X(6.2), H / 2, 0.12)):
                puff([(0, px(8.5)), (px(4.6), 0), (0, -px(8.5)), (-px(4.6), 0)], px(3.4), metal(), (0, 0), ridge=True)
            with at(*P(X(6.2), H / 2, 0.19)):
                puff([(0, px(5)), (px(2.7), 0), (0, -px(5)), (-px(2.7), 0)], px(3.0), dull() if metal is dull else (ruby() if not lit else light(lit, 1.6)), (0, 0), ridge=True)
            # Engraved leaves that grow from the stone.
            for way in (-1, 1):
                stem_ = smooth([P(X(x), H / 2 + way * y, 0.10) for x, y in ((12, 1), (17, 6), (24, 9.5), (31, 7.5), (32, 3.6), (28.5, 3.2))], 8)
                tube(stem_, lambda t: px(1.0) * (1 - 0.4 * t), metal(), 7)
                for x, y, turn in ((18.5, 11.5, 30), (26, 13.5, 62)):
                    with at(*P(X(x), H / 2 + way * y, 0.10), (turn if way > 0 else 180 - turn) * -s, px(4.0)):
                        puff([(0, 1), (0.40, 0.1), (0, -1), (-0.40, 0.1)], 0.35, metal(), (0, 0), ridge=True)
            ball(*P(X(38.5), H / 2, 0.10), px(1.5), metal())
    return draw


def button_focus():
    line(rounded, 2.2, 10, 1.3, light("gold", 2.6))


def sheathed_sword():
    """Lies with its point to the left, for a button that is its sheath. The guard is at x = 154."""
    def blade_part(low, z):
        return [(-px(low), 0, 0), (-px(low * 0.8), px(126), 0), (0, px(148), 0), (px(low * 0.8), px(126), 0), (px(low), 0, 0),
                (0, 0, px(z)), (0, px(126), px(z * 0.9)), (0, px(148), 0)]
    with at(*P(154, H / 2), turn=90):
        art.mesh(blade_part(10.5, 5), [(0, 5, 6, 1), (1, 6, 7, 2), (4, 3, 6, 5), (3, 2, 7, 6)], steel(), False)
        tube([(0, 0, px(4.6)), (0, px(96), px(4.4))], px(1.7), art.iron(), 8)
        # The guard bends towards the blade.
        tube(smooth([(-px(23), px(6), px(2)), (-px(13), 0, px(4)), (0, -px(2), px(6)), (px(13), 0, px(4)), (px(23), px(6), px(2))]),
             lambda t: px(3.0 + 2.0 * math.sin(t * math.pi)), bright_gold())
        for side in (-1, 1):
            ball(side * px(23), px(6.5), px(2), px(4.2), bright_gold())
        gem(0, -px(2), px(10), px(4.6), ruby())
        tube([(0, -px(5), px(3)), (0, -px(62), px(3))], lambda t: px(5.6 + 1.3 * math.sin(t * math.pi)), art.leather(), 20)
        for k in range(8):
            with at(0, -px(11 + k * 6.4), px(3), 14):
                tube([(-px(6.6), 0, px(2)), (0, 0, px(6.9)), (px(6.6), 0, px(2))], px(0.9), old_gold(), 6)
        for y in (6.5, 62):
            tube([(0, -px(y - 1.6), px(3)), (0, -px(y + 1.6), px(3))], px(7.2), bright_gold(), 20)
        ball(0, -px(70), px(3), px(9), bright_gold())
        gem(0, -px(70), px(11), px(5), ruby())


BAND = 24  # How wide the frame of the main panel is.
STEP = PATTERN / 5  # Its carving repeats after this.


def petal(turn, start, long, wide, low, high, curl, mat, rim):
    """A petal that stands in a ring around the heart of a rose: it rises from the middle and bends outwards at its lip."""
    def where(u, v):
        side = (u - 0.5) * 2
        out = start + long * v * (1 - 0.16 * side * side)
        way = side * wide * math.sin(math.pi * (0.20 + 0.42 * v)) / max(out, 0.12)
        up = low + (high - low) * math.sin(min(v * 1.25, 1) * math.pi / 2) - curl * max(v - 0.72, 0) ** 2 * 9
        # One side lies over the next petal, the other under the one before.
        return out * math.cos(turn + way), out * math.sin(turn + way), up + 0.05 * side + 0.03 * side * side
    art.grid(where, 22, 14, mat, angle=60)
    tube([Vector(where(k / 22, 1.0)) for k in range(23)], lambda t: 0.024 * math.sin(math.pi * (0.06 + 0.88 * t)), rim, 6)


def rose(leaves=(100, 205, 330)):
    """A rose in bloom, seen from above: rings of petals that lie over each other, around a heart that is still closed."""
    shade = lambda k, c: material(f"Rose {k}", c, 0.62, coat=0.12, dark=0.94, creases=True)
    rings = ((5, 0.50, 0.50, 0.50, 0.00, 0.30, 0.55, (0.33, 0.002, 0.010)), (5, 0.32, 0.46, 0.42, 0.14, 0.50, 0.42, (0.40, 0.003, 0.012)),
             (4, 0.17, 0.38, 0.34, 0.30, 0.68, 0.26, (0.34, 0.002, 0.010)), (3, 0.06, 0.24, 0.24, 0.46, 0.82, 0.10, (0.24, 0.001, 0.007)))
    for degrees in leaves:
        a = math.radians(degrees)
        with at(math.cos(a) * 1.02, math.sin(a) * 1.02, -0.02, degrees - 90, 0.44):
            puff([(0, 1.1), (0.30, 0.55), (0.44, 0.05), (0.30, -0.6), (0, -1), (-0.30, -0.6), (-0.44, 0.05), (-0.30, 0.55)], 0.22, leaf(), (0, 0), ridge=True)
    ball(0, 0, 0.0, 0.52, shade("deep", (0.10, 0.001, 0.004)), 0.5)
    for ring, (count, start, long, wide, low, high, curl, colour) in enumerate(rings):
        rim = material(f"Rose rim {ring}", tuple(min(c * 1.9 + 0.02, 1) for c in colour), 0.5, coat=0.2)
        for k in range(count):
            petal(k * math.tau / count + ring * 0.68 + 0.3, start, long, wide, low, high, curl, shade(ring, colour), rim)
    # The heart: a petal rolled up.
    tube([(math.cos(t * 9.5) * 0.115 * (1 - t), math.sin(t * 9.5) * 0.115 * (1 - t), 0.84 + 0.05 * t) for t in (k / 40 for k in range(41))], 0.028, material("Rose rim 1", (0.9, 0.05, 0.06), 0.5), 6)


def acanthus(x, y, turn, long, wide, z=0.10, metal=None):
    """A carved leaf with lobes and a rib, from its stem at x, y. turn: 0 is up, and it goes against the clock."""
    lobes = [(0.0, 0.10), (0.16, 0.30), (0.10, 0.34), (0.34, 0.50), (0.24, 0.52), (0.40, 0.72), (0.26, 0.72), (0.24, 0.86), (0.0, 1.0)]
    outline = [(-u * wide, v) for u, v in lobes[:-1]] + [(u * wide, v) for u, v in lobes[::-1]]
    with at(*P(x, y, z), turn, px(long)):
        puff(outline[::-1], 0.20, metal or old_gold(), (0, 0.5), power=0.8)
        tube([(0, 0.0, 0.10), (0, 0.45, 0.24), (0, 0.95, 0.06)], lambda t: 0.055 * (1 - 0.7 * t), metal or old_gold(), 6)


def carved_band():
    """Gold rails without an end, with a branch of laurel in the dark groove between them."""
    plate(rounded(6, 14), 0.02, dark_wood(), 0.004, [rounded(BAND - 3, 5)[::-1]], 0.05)
    for inset, radius, thin, z in ((6.0, 15, 3.4, 0.05), (10.4, 11.5, 0.8, 0.09), (BAND - 6.2, 7, 0.8, 0.09), (BAND - 2.6, 5, 2.1, 0.07)):
        line(rounded, inset, radius, thin, old_gold(), z)
    middle = BAND / 2 + 2.1
    for side in range(4):
        long, deep = (W, H) if side % 2 == 0 else (H, W)

        def place(along, down, z=0.08):
            x, y = (along, down) if side == 0 else (W - down, along) if side == 1 else (W - along, H - down) if side == 2 else (down, H - along)
            return P(x, y, z)
        wave = lambda u: math.sin(math.tau * (u - long / 2) / STEP)
        path = [place(u, middle + 1.5 * wave(u)) for u in range(26, long - 25)]
        tube(path, px(0.62), bright_gold(), 6)
        for k in range(-20, 21):
            u = long / 2 + (k + 0.5) * STEP / 2
            if 30 < u < long - 30:
                up = 1 if k % 2 else -1
                with at(*place(u, middle + up * 1.1, 0.09), -90 * side - 90 + up * 32):
                    puff([(px(2.0) * a, px(5.2) * b) for a, b in ((0, 1), (0.7, 0.35), (0.85, -0.2), (0.5, -0.8), (0, -1), (-0.5, -0.8), (-0.85, -0.2), (-0.7, 0.35))], px(2.2), old_gold(), (0, 0), ridge=True)


def main_panel():
    plate(rounded(6, 14), 0.1, leather(), 0.01)
    damask()
    carved_band()
    for sx in (0, 1):
        for sy in (0, 1):
            with corner(sx, sy):
                # Leaves of gold hold the rose, and cover where the branches of two sides meet.
                for turn, long, wide in ((-90, 50, 0.52), (180, 50, 0.52), (-135, 37, 0.86), (-106, 40, 0.5), (-164, 40, 0.5)):
                    a = math.radians(turn + 90)
                    acanthus(18 + math.cos(a) * 6, 18 - math.sin(a) * 6, turn, long - 6, wide, 0.11 if turn in (-90, 180) else 0.09)
                with at(*P(19.5, 19.5, 0.17), sx * 40 + sy * 75, px(17.5)):
                    rose(())


@contextmanager
def corner(sx, sy):
    """What is made inside for the upper left corner is mirrored to another one."""
    before = {obj.name for obj in bpy.context.scene.objects}
    yield
    if not (sx or sy):
        return
    mirror = Matrix.Diagonal((-1 if sx else 1, -1 if sy else 1, 1, 1))
    for obj in bpy.context.scene.objects:
        if obj.name not in before:
            obj.matrix_world = mirror @ obj.matrix_world


def joined(data, detail):
    """Makes what is repeated between the corners of the main panel the same everywhere, so the pieces join."""
    step, band = round(STEP * detail), BAND * detail
    for turn in range(4):
        side = np.rot90(data, turn)
        long = side.shape[1]
        first = (long // 2) % step
        whole = side[:band, first:first + (long - first) // step * step].reshape(band, -1, step, 4)
        count = whole.shape[1]
        carving = whole[:, count // 2 - 2:count // 2 + 2].mean(axis=1)
        columns = np.arange(long)
        # The leaves of the corners go over into it.
        near = np.minimum(columns, long - 1 - columns) / detail
        part = np.clip((near - 62) / 8, 0, 1)[None, :, None]
        side[:band] = side[:band] * (1 - part) + carving[:, (columns - first) % step] * part
    return data


def bookmark(chosen):
    """A plate that sticks out from between the pages on the left. Its right end is under the frame of the book."""
    def draw():
        shape = [P(x, y)[:2] for x, y in ((W + 12, 4), (18, 4), (10, 9), (4, H / 2), (10, H - 9), (18, H - 4), (W + 12, H - 4))]
        inner = [P(x, y)[:2] for x, y in ((W + 12, 10.5), (21, 10.5), (16, 13.5), (11.5, H / 2), (16, H - 13.5), (21, H - 10.5), (W + 12, H - 10.5))]
        top, low = ((0.62, 0.35, 0.095), (0.30, 0.145, 0.030)) if chosen else ((0.235, 0.118, 0.036), (0.098, 0.046, 0.014))
        plate(shape[::-1], 0.1, enamel("Mark", top, low, 0, True), 0.01)
        metal = bright_gold() if chosen else old_gold()
        tube([(x, y, 0.04) for x, y in shape], px(2.5), metal)
        tube([(x, y, 0.02) for x, y in inner], px(0.7), metal)
    return draw


def hud_panel():
    plate(rounded(3, 9), 0.1, leather(), 0.01)
    line(rounded, 3.4, 9, 1.9, old_gold(), 0.05)
    line(rounded, 7.2, 6.5, 0.45, old_gold(), 0.03)


def info_panel():
    """Its middle is stretched, so all that is carved is in the corners."""
    plate(rounded(4, 11), 0.1, leather(), 0.01)
    line(rounded, 4.6, 11, 2.6, old_gold(), 0.05)
    line(rounded, 9.4, 8, 0.6, old_gold(), 0.03)
    for sx in (0, 1):
        for sy in (0, 1):
            with corner(sx, sy):
                for turn, long, wide in ((-90, 25, 0.44), (180, 25, 0.44), (-135, 19, 0.72)):
                    acanthus(9, 9, turn, long, wide, 0.08)
                ball(*P(9, 9, 0.12), px(4.2), old_gold())


def divider():
    y = H / 2
    tube([P(12, y), P(W - 12, y)], px(1.0), old_gold())
    for s in (0, 1):
        X = lambda x: W - x if s else x
        thorn_vine([(X(54), y), (X(42), y - 3.4), (X(30), y + 3.2), (X(18), y - 1.5), (X(7), y + 0.5)], 1.6, s, 4, 0.06, 5.0)
        with at(*P(X(56), y, 0.1)):
            puff([(0, px(5.4)), (px(4.4), 0), (0, -px(5.4)), (-px(4.4), 0)], px(3), old_gold(), (0, 0), ridge=True)
        with at(*P(X(56), y, 0.17)):
            puff([(0, px(3)), (px(2.5), 0), (0, -px(3)), (-px(2.5), 0)], px(2.4), ruby(), (0, 0), ridge=True)


def bar_frame():
    plate(rounded(3, 8), 0.05, enamel("Well", (0.010, 0.0045, 0.003), (0.045, 0.021, 0.012), 0.06, True), 0.01)
    frame(rounded, 1.5, 9, 3.6, old_gold(), 0.0, 4.4)
    for x in (4, W - 4):
        with at(*P(x, H / 2, 0.11)):
            puff([(0, px(6)), (px(3.2), 0), (0, -px(6)), (-px(3.2), 0)], px(2.6), old_gold(), (0, 0), ridge=True)


def liquid(name, deep, bright):
    """Light at its middle, like something that glows in a glass tube."""
    def draw():
        m = bpy.data.materials.new(name)
        m.use_nodes = True
        nodes, links = m.node_tree.nodes, m.node_tree.links
        ramp, shine = height_ramp(nodes, links), nodes.new("ShaderNodeEmission")
        links.new(ramp.outputs["Color"], shine.inputs["Color"])
        links.new(shine.outputs[0], nodes["Material Output"].inputs["Surface"])
        middle = tuple((a + b) / 2 for a, b in zip(deep, bright))
        stops = ((0.0, tuple(c * 0.45 for c in deep)), (0.30, deep), (0.56, middle), (0.66, bright), (0.72, tuple(min(c * 1.3 + 0.14, 1) for c in bright)), (0.78, middle), (0.88, deep))
        ramp.color_ramp.elements[0].position, ramp.color_ramp.elements[1].position = 0, stops[-1][0]
        for at_, _ in stops[1:-1]:
            ramp.color_ramp.elements.new(at_)
        for element, (_, colour) in zip(ramp.color_ramp.elements, stops):
            element.color = (*colour, 1)
        plate(rounded(6, 5) if H == 40 else rounded(3.2, 3.5), 0.1, m, 0.01)
    return draw


def capture_frame():
    plate(rounded(1.5, 4), 0.05, enamel("Well", (0.010, 0.0045, 0.003), (0.045, 0.021, 0.012), 0.06, True), 0.01)
    frame(rounded, 0.9, 4, 1.9, old_gold(), 0.0, 2.4)


def slider_track():
    plate(rounded(2.5, 4), 0.05, enamel("Well", (0.010, 0.0045, 0.003), (0.045, 0.021, 0.012), 0.0, True), 0.01)
    frame(rounded, 1.6, 4.2, 1.9, old_gold(), 0.0, 2.4)


def slider_fill():
    plate(rounded(2.5, 4), 0.05, enamel("SliderRed", (0.30, 0.020, 0.012), (0.62, 0.060, 0.030), 0.0, True), 0.01)
    frame(rounded, 1.6, 4.2, 1.9, bright_gold(), 0.0, 2.4)


def slider_grabber(stone):
    def draw():
        for s, metal, z in ((1.0, old_gold(), 0.0), (0.76, bright_gold(), 0.10)):
            with at(0, 0, z):
                puff([(0, px(18.5) * s), (px(12.5) * s, px(7) * s), (px(12.5) * s, -px(7) * s), (0, -px(18.5) * s), (-px(12.5) * s, -px(7) * s), (-px(12.5) * s, px(7) * s)], px(4), metal, (0, 0), power=0.3)
        with at(0, 0, 0.24):
            puff([(0, px(11)), (px(6.5), px(4)), (px(6.5), -px(4)), (0, -px(11)), (-px(6.5), -px(4)), (-px(6.5), px(4))], px(5), stone(), (0, 0), ridge=True)
    return draw


def hud_button(top, low, name, metal, lit=None):
    def draw():
        disc(35, enamel(name, top, low), 4, 0, 0.5)
        ring(36, 3.0, metal(), 0.06)
        ring(30.6, 0.7, light(lit, 2.2) if lit else metal(), 0.10)
        ticks(31.6, 33.4, 48, 0.42, metal(), 0.11)
        for k in range(4):
            a = math.radians(45 + 90 * k)
            with at(px(36) * math.cos(a), px(36) * math.sin(a), 0.16, math.degrees(a) - 90):
                puff([(0, px(3.4)), (px(6), 0), (0, -px(4.2)), (-px(6), 0)], px(3), metal(), (0, 0), ridge=True)
                with at(0, 0, 0.05):
                    puff([(0, px(1.8)), (px(3), 0), (0, -px(2.2)), (-px(3), 0)], px(2.6), light(lit, 1.6) if lit else ruby(), (0, 0), ridge=True)
    return draw


def hud_selected():
    ring(43.5, 1.5, light("gold", 2.8))
    for k in range(4):
        a = math.radians(90 * k)
        with at(px(43.5) * math.cos(a), px(43.5) * math.sin(a), 0.05, math.degrees(a) - 90):
            puff([(0, px(4)), (px(6.5), 0), (0, -px(4)), (-px(6.5), 0)], px(2), light("gold", 2.6), (0, 0), ridge=True)


def joystick_base(metal, lit, clear):
    def draw():
        plate([(px(90) * math.cos(a), px(90) * math.sin(a)) for a in (k * math.tau / 96 for k in range(96))], 0.05, enamel(f"Base{clear}", (0.070, 0.032, 0.017), (0.026, 0.011, 0.007), clear, True), 0.01)
        ring(91, 2.4, metal(), 0.05)
        ring(76, 0.8, metal(), 0.05)
        ticks(77, 80, 72, 0.5, metal(), 0.05, 6, 6)
        with at(0, 0, 0.05):
            art.thorn_ring(px(66), 9, px(1.3), 30, 0.0, mat=None)
        for k in range(4):
            a = math.radians(90 * k)
            with at(px(91) * math.cos(a), px(91) * math.sin(a), 0.12, math.degrees(a) - 90):
                puff([(0, px(4.6)), (px(9), 0), (0, -px(6)), (-px(9), 0)], px(3), metal(), (0, 0), ridge=True)
                with at(0, 0, 0.06):
                    puff([(0, px(2.6)), (px(4.6), 0), (0, -px(3.2)), (-px(4.6), 0)], px(3), light(lit, 1.8) if lit else ruby(), (0, 0), ridge=True)
            with at(px(53) * math.cos(a), px(53) * math.sin(a), 0.05, math.degrees(a) - 90):
                puff([(0, px(6)), (px(6), -px(3.4)), (0, -px(0.6)), (-px(6), -px(3.4))], px(2), light(lit, 2.0) if lit else metal(), (0, 0), ridge=True)
    return draw


def joystick_tip(metal, lit):
    def draw():
        disc(42, enamel("Tip" + (lit or ""), (0.135, 0.034, 0.020), (0.030, 0.008, 0.006)), 9, 0, 0.5)
        ring(42, 3.4, metal(), 0.06)
        ring(34, 0.8, light(lit, 2.4) if lit else metal(), 0.16)
        ticks(35, 38, 36, 0.5, metal(), 0.14)
        with at(0, 0, 0.30, 0, px(19)):
            art.rose()
    return draw


def skill_node():
    """A star with eight points behind a golden socket. NodeRing lies in the groove."""
    puff([(px(q) * math.cos(a), px(q) * math.sin(a)) for q, a in (((45.5, 32, 41, 32)[k % 4], k * math.tau / 32 + math.pi / 2) for k in range(32))], px(5), bright_gold(), (0, 0), ridge=True)
    disc(36, enamel("Groove", (0.004, 0.004, 0.014), (0.012, 0.011, 0.036)), 1.6, 0.05, 0.3)
    ring(36.4, 1.6, bright_gold(), 0.10)
    disc(28.5, enamel("Dome", (0.034, 0.036, 0.15), (0.007, 0.006, 0.030)), 4, 0.07, 0.5)
    ring(28.5, 1.5, bright_gold(), 0.12)


def skill_hidden():
    """A star that isn't reached yet."""
    art.spark(0, 0, px(15), "white", 0.1, 1.2)
    with at(0, 0, 0, 45):
        art.spark(0, 0, px(7), "blue", 0.08, 1.6)


def skill_halo():
    ring(50, 1.0, light("gold", 2.6))
    for k in range(4):
        a = math.radians(90 * k + 45)
        with at(px(50) * math.cos(a), px(50) * math.sin(a), 0.05, math.degrees(a) + 90):
            puff([(0, px(6)), (px(4), -px(3)), (0, -px(1)), (-px(4), -px(3))], px(2), light("gold", 2.8), (0, 0), ridge=True)


# ------------------------------------------------------------------------------------------------------ slots for items

QUALITIES = {
    # name: (metal, stone, colour of the ground)
    "Common": ((0.20, 0.19, 0.18), None, (0.040, 0.034, 0.030)),
    "Fine": ((0.16, 0.36, 0.10), "green", (0.022, 0.050, 0.018)),
    "Superior": ((0.10, 0.27, 0.62), "cyan", (0.014, 0.034, 0.078)),
    "Master": ((0.38, 0.13, 0.62), "violet", (0.044, 0.016, 0.075)),
    "Legendary": ((1.0, 0.50, 0.10), "fire", (0.110, 0.044, 0.010)),
}


def slot(quality=None):
    def draw():
        metal, stone, ground = QUALITIES[quality] if quality else ((0.055, 0.040, 0.030), None, (0.014, 0.0075, 0.005))
        edge = material("Edge", metal, 0.36, 1.0, dark=0.8)
        plate(rounded(3, 7), 0.05, enamel("Ground", ground, tuple(c * 0.35 for c in ground), 0, True), 0.01)
        frame(rounded, 1.5, 8, 4.4 if quality else 3.2, edge, 0.0, 6)
        line(rounded, 7.6, 5, 0.5, edge, 0.03)
        for sx in (0, 1):
            for sy in (0, 1):
                x, y = (W - 6 if sx else 6), (H - 6 if sy else 6)
                if stone:
                    with at(*P(x, y, 0.08), 45 if sx == sy else -45):
                        puff([(0, px(6.6)), (px(4.4), 0), (0, -px(6.6)), (-px(4.4), 0)], px(3), edge, (0, 0), ridge=True)
                        with at(0, 0, 0.05):
                            puff([(0, px(3.6)), (px(2.3), 0), (0, -px(3.6)), (-px(2.3), 0)], px(2.6), light(stone, 1.3), (0, 0), ridge=True)
                elif quality:
                    ball(*P(x, y, 0.07), px(2.3), edge)
    return draw


def slot_focus():
    line(rounded, 2.2, 8, 1.5, light("gold", 2.6))


def emblem(draw, size=0.62, x=0.0, y=0.0):
    """A plate of tarnished silver with the shape of what belongs there beaten out of it."""
    def inside():
        plate(rounded(3, 7), 0.05, material("Plate", (0.085, 0.083, 0.082), 0.55, 1.0, dark=0.8), 0.01)
        frame(rounded, 1.5, 8, 4.4, silver(), 0.0, 6)
        line(rounded, 8.4, 5, 0.6, dark_silver(), 0.02)
        for a in (0, 1):
            for b in (0, 1):
                ball(*P(W - 6 if a else 6, H - 6 if b else 6, 0.07), px(2.2), silver())
        before = set(bpy.context.scene.objects)
        with at(px(x), px(y), 0, 0, size):
            draw()
        # One metal for all of it, and nearly flat.
        flat = Matrix.Translation((0, 0, 0.05)) @ Matrix.Diagonal((1, 1, 0.30, 1))
        for obj in set(bpy.context.scene.objects) - before:
            obj.matrix_world = flat @ obj.matrix_world
            if obj.data.materials[0].name != "Dark":
                obj.data.materials.clear()
                obj.data.materials.append(silver())
    return inside


def return_arrow(metal, z):
    """An arrow that turns back."""
    path = smooth([(px(-9), px(-9), z), (px(3), px(-9.5), z), (px(11), px(-4), z), (px(9.5), px(5), z), (px(1), px(7), z), (px(-6), px(7), z)], 8)
    tube(path, lambda t: px(1.5 + 1.2 * t), metal, 10)
    with at(px(-9), px(7), z, 90):
        plate([(0, px(8.5)), (px(-8), px(-4.5)), (0, px(-2)), (px(8), px(-4.5))], px(3), metal, px(0.8), z=px(1.5))


def back_button(metal, top, low, name, lit=None):
    """A wax seal in a golden setting with eight points."""
    def draw():
        puff([(px(q) * math.cos(a), px(q) * math.sin(a)) for q, a in (((27, 22.5)[k % 2], k * math.tau / 16 + math.pi / 2) for k in range(16))], px(4), metal(), (0, 0), ridge=True, both=False)
        disc(20.5, enamel(name, top, low), 4, 0.05, 0.5)
        ring(20.5, 1.7, metal(), 0.10)
        ticks(17, 18.6, 32, 0.4, metal(), 0.13)
        return_arrow(light(lit, 1.6) if lit else bright_gold(), 0.19)
    return draw


def tab(chosen):
    """The lower edge is open to what is under it."""
    def draw():
        shape = [P(x, y)[:2] for x, y in ((3, H + 10), (3, 14), (8, 13), (13, 8), (14, 3), (W - 14, 3), (W - 13, 8), (W - 8, 13), (W - 3, 14), (W - 3, H + 10))]
        top, low = ((0.200, 0.028, 0.020), (0.060, 0.010, 0.008)) if chosen else ((0.052, 0.023, 0.013), (0.022, 0.010, 0.006))
        metal = bright_gold() if chosen else material("Bronze tab", (0.30, 0.15, 0.05), 0.4, 1.0, dark=0.8)
        plate(shape[::-1], 0.1, enamel("Tab", top, low, 0, True), 0.01)
        tube([(x, y, 0.03) for x, y in shape], px(2.0), metal)
        if chosen:
            tube([P(8, H - 3, 0.03), P(W - 8, H - 3, 0.03)], px(1.2), light("gold", 1.6))
    return draw


def check(chosen):
    def draw():
        plate(rounded(3, 5), 0.05, enamel("Well", (0.010, 0.0045, 0.003), (0.045, 0.021, 0.012), 0.0, True), 0.01)
        frame(rounded, 1.6, 6, 3.4, old_gold(), 0.0, 4.6)
        if chosen:
            rose_at(W / 2, H / 2, 12.5, 0.12)
    return draw


def n(*colour): return colour


def helmet():
    """A helmet for a tournament, with a slit and breaths."""
    puff(art.outline([(0, 0.96), (0.50, 0.80), (0.70, 0.34), (0.68, -0.20), (0.62, -0.55), (0.80, -0.92), (0, -1.02), (-0.80, -0.92), (-0.62, -0.55), (-0.68, -0.20), (-0.70, 0.34), (-0.50, 0.80)]), 0.5, silver(), (0, 0), power=0.5)
    for s in (-1, 1):
        art.box(s * 0.31, 0.22, 0.50, 0.46, 0.13, 0.3, art.dark(), 0.03)
        for k in range(3):
            art.box(s * 0.26, -0.16 - 0.15 * k, 0.50, 0.26, 0.055, 0.3, art.dark(), 0.02)
    tube(smooth([(0, 0.94, 0.12), (0, 0.45, 0.52), (0, -0.30, 0.58), (0, -0.96, 0.24)]), 0.06, silver())
    tube(smooth([(-0.68, 0.40, 0.14), (-0.34, 0.42, 0.46), (0, 0.43, 0.55), (0.34, 0.42, 0.46), (0.68, 0.40, 0.14)]), 0.05, silver())
    tube(smooth([(-0.60, -0.62, 0.12), (0, -0.70, 0.46), (0.60, -0.62, 0.12)]), 0.055, silver())


def cape():
    art.pauldrons(silver(), silver(), silver())



PIECES = {
    # name: (width, height, detail, outline, glow, draw)
    "Buttons/ButtonNormal": (160, 64, 4, 1.4, 0, button(old_gold, n(0.150, 0.020, 0.016), n(0.036, 0.006, 0.006), "Oxblood")),
    "Buttons/ButtonHover": (160, 64, 4, 1.4, 0.5, button(bright_gold, n(0.300, 0.036, 0.024), n(0.075, 0.010, 0.008), "OxbloodLit", "gold")),
    "Buttons/ButtonPressed": (160, 64, 4, 1.4, 0.5, button(old_gold, n(0.030, 0.006, 0.005), n(0.140, 0.022, 0.014), "OxbloodIn", "fire")),
    "Buttons/ButtonDisabled": (160, 64, 4, 1.4, 0, button(dull, n(0.034, 0.029, 0.027), n(0.013, 0.011, 0.010), "Grey")),
    "Buttons/ButtonFocus": (160, 64, 4, 0.6, 0.5, button_focus),
    "Buttons/Sword": (240, 60, 4, 1.4, 0, sheathed_sword),
    "Panels/MainPanel": (264, 264, 3, 1.6, 0, main_panel),
    "Buttons/SmallNormal": (96, 44, 4, 1.2, 0, button(old_gold, n(0.080, 0.030, 0.014), n(0.030, 0.012, 0.006), "Umber", plain=True)),
    "Buttons/SmallHover": (96, 44, 4, 1.2, 0.5, button(bright_gold, n(0.180, 0.060, 0.024), n(0.060, 0.022, 0.010), "UmberLit", "gold", True)),
    "Buttons/SmallPressed": (96, 44, 4, 1.2, 0.5, button(old_gold, n(0.026, 0.010, 0.005), n(0.085, 0.032, 0.014), "UmberIn", "fire", True)),
    "Buttons/Bookmark": (160, 58, 4, 1.4, 0, bookmark(False)),
    "Buttons/BookmarkChosen": (160, 58, 4, 1.4, 0, bookmark(True)),
    "Panels/HudPanel": (64, 48, 4, 1.2, 0, hud_panel),
    "Panels/InfoPanel": (96, 96, 4, 1.2, 0, info_panel),
    "Panels/Divider": (160, 16, 4, 1.0, 0, divider),
    "Bars/BarFrame": (64, 40, 4, 1.2, 0, bar_frame),
    "Bars/BarFill": (64, 40, 4, 0.5, 0, liquid("Health", n(0.30, 0.004, 0.012), n(0.86, 0.040, 0.040))),
    "Bars/BarFillMana": (64, 40, 4, 0.5, 0, liquid("ManaFill", n(0.008, 0.050, 0.36), n(0.04, 0.26, 0.92))),
    "Bars/BarFillExperience": (64, 40, 4, 0.5, 0, liquid("Experience", n(0.012, 0.16, 0.030), n(0.10, 0.54, 0.09))),
    "Bars/BarGold": (64, 40, 4, 0.5, 0, liquid("GoldFill", n(0.42, 0.17, 0.010), n(0.98, 0.53, 0.06))),
    "Bars/CaptureFrame": (64, 16, 5, 1.0, 0, capture_frame),
    "Bars/CaptureFill": (64, 16, 5, 0.4, 0, liquid("Capture", n(0.38, 0.38, 0.38), n(0.90, 0.90, 0.90))),
    "Bars/SliderTrack": (32, 16, 5, 1.0, 0, slider_track),
    "Bars/SliderFill": (32, 16, 5, 1.0, 0, slider_fill),
    "Bars/SliderGrabber": (28, 40, 5, 1.6, 0, slider_grabber(ruby)),
    "Bars/SliderGrabberHighlight": (28, 40, 5, 1.6, 0.4, slider_grabber(lambda: light("red", 2.0))),
    "Controls/HudButton": (80, 80, 4, 1.6, 0, hud_button(n(0.095, 0.042, 0.022), n(0.020, 0.008, 0.005), "Hud button", old_gold)),
    "Controls/HudButtonPressed": (80, 80, 4, 1.6, 0.6, hud_button(n(0.270, 0.050, 0.026), n(0.070, 0.012, 0.008), "Hud button lit", bright_gold, "gold")),
    "Controls/HudButtonSelected": (96, 96, 4, 1.2, 1.0, hud_selected),
    "Controls/JoystickBase": (192, 192, 3, 1.4, 0, joystick_base(old_gold, None, 0.45)),
    "Controls/JoystickBasePressed": (192, 192, 3, 1.4, 0.7, joystick_base(bright_gold, "gold", 0.30)),
    "Controls/JoystickTip": (96, 96, 4, 1.6, 0, joystick_tip(old_gold, None)),
    "Controls/JoystickTipPressed": (96, 96, 4, 1.6, 0.6, joystick_tip(bright_gold, "gold")),
    "Buttons/Back": (60, 60, 5, 1.6, 0, back_button(old_gold, n(0.170, 0.022, 0.016), n(0.040, 0.006, 0.006), "Seal")),
    "Buttons/BackHover": (60, 60, 5, 1.6, 0.6, back_button(bright_gold, n(0.340, 0.042, 0.026), n(0.090, 0.012, 0.009), "SealLit", "gold")),
    "Buttons/BackPressed": (60, 60, 5, 1.6, 0.4, back_button(old_gold, n(0.050, 0.008, 0.006), n(0.150, 0.022, 0.014), "SealIn", "fire")),
    "Buttons/Tab": (120, 52, 4, 1.2, 0, tab(False)),
    "Buttons/TabChosen": (120, 52, 4, 1.2, 0.5, tab(True)),
    "Buttons/CheckOff": (36, 36, 5, 1.2, 0, check(False)),
    "Buttons/CheckOn": (36, 36, 5, 1.2, 0, check(True)),
    "Slots/Empty": (76, 76, 4, 1.0, 0, slot()),
    **{f"Slots/{name}": (76, 76, 4, 1.2, 0.35, slot(name)) for name in QUALITIES},
    "Slots/Focus": (76, 76, 4, 0.6, 0.5, slot_focus),
    "Slots/Head": (76, 76, 4, 1.2, 0, emblem(helmet, 0.60)),
    "Slots/Shoulders": (76, 76, 4, 1.2, 0, emblem(cape, 0.60, 0, 1)),
    "Slots/Chest": (76, 76, 4, 1.2, 0, emblem(art.cuirass, 0.62)),
    "Slots/Gloves": (76, 76, 4, 1.2, 0, emblem(lambda: art.glove(silver(), silver(), silver()), 0.58, 0, 2)),
    "Slots/Legs": (76, 76, 4, 1.2, 0, emblem(lambda: art.greaves(silver(), silver(), silver()), 0.62)),
    "Slots/Boots": (76, 76, 4, 1.2, 0, emblem(art.boot, 0.60)),
    "Slots/Ring": (76, 76, 4, 1.2, 0, emblem(lambda: art.ring(silver()), 0.60)),
    "Slots/Primary": (76, 76, 4, 1.2, 0, emblem(lambda: art.long_sword(size=1.0), 0.66)),
    "Slots/Secondary": (76, 76, 4, 1.2, 0, emblem(art.shield, 0.58)),
    "Slots/Arrows": (76, 76, 4, 1.2, 0, emblem(art.quiver, 0.60, 0, 2)),
    "SkillTree/Node": (92, 92, 4, 1.4, 0, skill_node),
    "SkillTree/NodeHidden": (92, 92, 4, 0.8, 1.0, skill_hidden),
    "SkillTree/NodeHalo": (120, 120, 4, 0.8, 1.0, skill_halo),
}


def warm_light():
    """Candles instead of the sky: no blue on the leather and the silver."""
    for lamp in [o for o in bpy.context.scene.objects if o.type == "LIGHT"]:
        if lamp.data.color[2] > lamp.data.color[0]:
            lamp.data.color, lamp.data.energy = (1.0, 0.72, 0.48), 0.7
    for element in next(n for n in bpy.context.scene.world.node_tree.nodes if n.type == "VALTORGB").color_ramp.elements:
        grey = sum(element.color[:3]) / 3
        element.color = (grey * 1.12, grey * 0.98, grey * 0.80, 1)


def grain(data, detail):
    """The skin of the leather, over everything that isn't metal. It repeats like the pattern."""
    size = PATTERN * detail
    noise = np.fft.fft2(np.random.default_rng(3).normal(size=(size, size)))
    f = np.hypot(np.fft.fftfreq(size)[:, None], np.fft.fftfreq(size)[None, :]) * detail
    soft = np.real(np.fft.ifft2(noise * np.exp(-(f / 0.22) ** 2) / (0.03 + f)))
    soft = np.clip(soft / soft.std(), -2.5, 2.5)
    h, w = data.shape[:2]
    rows, columns = (np.arange(h) % size)[:, None], (np.arange(w) % size)[None, :]
    dark = np.clip(1 - data[..., :3].max(axis=2, keepdims=True) * 2.4, 0, 1)
    data[..., :3] *= 1 + 0.13 * soft[rows, columns][..., None] * dark
    return data


def main():
    global W, H
    wanted = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    for name, (W, H, detail, outline, glow, draw) in PIECES.items():
        if wanted and name.split("/")[1] not in wanted:
            continue
        art.start(W * detail, H * detail, W / UNIT)
        warm_light()
        draw()
        result = art.finished(outline * detail * 0.5, glow)
        if name == "Panels/MainPanel":
            result = grain(joined(result, detail), detail)
        os.makedirs(os.path.dirname(os.path.join(ROOT, name)), exist_ok=True)
        art.write(os.path.join(ROOT, name + ".svg"), result, (W, H))
        print("PIECE", name)


if __name__ == "__main__":
    main()
