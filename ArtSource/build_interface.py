"""Models the frames of the interface and renders them: buttons, panels, bars, joysticks and the skills of the tree.

    blender --background --factory-startup --python ArtSource/build_interface.py [-- Name ...]

They are night-blue enamel in engraved gold, with the thorns and roses of the Duchy, like the skill tree and the loading
bar. Everything is written to Sprites/UI. The sizes, and the borders that MainTheme.tres doesn't stretch, are the same in
both places: what lies outside those borders must look the same everywhere along the edge.

Sizes are in pixels of a 1280 x 720 screen, from the upper left.
"""
import math
import os
import random
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy
import numpy as np
from mathutils import Vector

import build_icons as art
from build_icons import at, ball, gem, gold, leaf, light, material, plate, puff, ruby, sapphire, smooth, steel, tube

ROOT = os.path.join(art.HERE, "..", "Sprites", "UI")
UNIT = 40.0  # Pixels in one unit of the world.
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
def dull(): return material("Dull", (0.20, 0.19, 0.24), 0.5, 1.0, dark=0.8)


# -------------------------------------------------------------------------------------------------------------- shapes

def scalloped(inset, radius, w=None, h=None, x=0.0, y=0.0):
    """A rectangle whose corners are cut out round, in the way of old picture frames."""
    w, h = w or W, h or H
    left, top, right, low = x + inset, y + inset, x + w - inset, y + h - inset
    out = []
    for cx, cy, a in ((left, top, 90), (right, top, 180), (right, low, 270), (left, low, 0)):
        for k in range(13):
            b = math.radians(a - k * 90 / 12)
            out.append(P(cx + math.cos(b) * radius, cy + math.sin(b) * radius)[:2])
    return out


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


# -------------------------------------------------------------------------------------------------------------- pieces

def button(metal, top, low, name, lit=None):
    def draw():
        puff(scalloped(4, 8), px(3.0), enamel(name, top, low), (0, 0), 0, 0.25, both=False)
        frame(scalloped, 2.5, 8, 4.0, metal(), 0.02)
        line(scalloped, 9.5, 8, 0.55, light(lit, 2.0) if lit else metal(), px(3.2))
        for x in (3.6, W - 3.6):
            for y in (3.6, H - 3.6):
                ball(*P(x, y, 0.06), px(2.5), metal())
        for x in (6.2, W - 6.2):
            with at(*P(x, H / 2, 0.12)):
                puff([(0, px(8.5)), (px(4.6), 0), (0, -px(8.5)), (-px(4.6), 0)], px(3.4), metal(), (0, 0), ridge=True)
            with at(*P(x, H / 2, 0.19)):
                puff([(0, px(5)), (px(2.7), 0), (0, -px(5)), (-px(2.7), 0)], px(3.0), dull() if metal is dull else (sapphire() if not lit else light(lit, 1.6)), (0, 0), ridge=True)
    return draw


def button_focus():
    line(scalloped, 2.2, 8, 1.3, light("gold", 2.6))


def main_panel():
    plate(scalloped(5, 16), 0.1, enamel("Panel", (0.022, 0.020, 0.082), (0.009, 0.007, 0.034), 0.035, True), 0.01)
    frame(scalloped, 3, 15, 5.5, old_gold(), 0.0, 6)
    line(scalloped, 13, 15, 0.8, old_gold(), 0.06)
    stars(44, 4, lambda x, y: 20 < min(x, W - x) < 68 and 20 < min(y, H - y) < 68 and math.hypot(min(x, W - x), min(y, H - y)) > 40, 0.09, 0.75)
    for sx in (0, 1):
        for sy in (0, 1):
            X = lambda x: W - x if sx else x
            Y = lambda y: H - y if sy else y
            seed = sx * 2 + sy
            thorn_vine([(X(16), Y(17)), (X(30), Y(8.5)), (X(43), Y(13)), (X(56), Y(6)), (X(69), Y(8))], 2.1, seed, 3)
            thorn_vine([(X(17), Y(16)), (X(8.5), Y(30)), (X(13), Y(43)), (X(6), Y(56)), (X(8), Y(69))], 2.1, seed + 5, 3)
            rose_at(X(17), Y(17), 13.5)


def hud_panel():
    plate(rounded(2, 9), 0.1, enamel("Hud", (0.026, 0.026, 0.095), (0.009, 0.008, 0.036), 0.10, True), 0.01)
    frame(rounded, 1.5, 9, 2.8, old_gold(), 0.0, 3.4)
    line(rounded, 6.3, 6, 0.35, old_gold(), 0.03)


def info_panel():
    plate(scalloped(3, 7), 0.1, enamel("Info", (0.024, 0.022, 0.086), (0.010, 0.008, 0.038), 0.03, True), 0.01)
    frame(scalloped, 2, 7, 2.8, old_gold(), 0.0, 3.6)
    line(scalloped, 7, 7, 0.35, old_gold(), 0.03)
    for x in (3.4, W - 3.4):
        for y in (3.4, H - 3.4):
            ball(*P(x, y, 0.05), px(2.0), old_gold())


def level_panel():
    """The bar at the top of the skill tree. Only its lower edge is seen."""
    plate([P(x, y)[:2] for x, y in ((-20, -20), (W + 20, -20), (W + 20, H - 5), (-20, H - 5))], 0.1, enamel("Level", (0.010, 0.009, 0.040), (0.026, 0.024, 0.092), 0.06, True), 0.01)
    tube([P(-10, H - 5, 0.02), P(W + 10, H - 5, 0.02)], px(2.2), old_gold())
    tube([P(-10, H - 10, 0.02), P(W + 10, H - 10, 0.02)], px(0.6), old_gold())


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
    plate(rounded(3, 8), 0.05, enamel("Well", (0.006, 0.005, 0.020), (0.022, 0.020, 0.066), 0.06, True), 0.01)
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
    plate(rounded(1.5, 4), 0.05, enamel("Well", (0.006, 0.005, 0.020), (0.022, 0.020, 0.066), 0.06, True), 0.01)
    frame(rounded, 0.9, 4, 1.9, old_gold(), 0.0, 2.4)


def slider_track():
    plate(rounded(2.5, 4), 0.05, enamel("Well", (0.006, 0.005, 0.020), (0.022, 0.020, 0.066), 0.0, True), 0.01)
    frame(rounded, 1.6, 4.2, 1.9, old_gold(), 0.0, 2.4)


def slider_fill():
    frame(rounded, 1.6, 4.2, 1.9, bright_gold(), 0.0, 2.4)
    with at(0, 0, 0.02):
        puff(rounded(3.6, 4), px(1.6), light("blue", 1.2), (0, 0), 0, 0.4, both=False)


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
                    puff([(0, px(1.8)), (px(3), 0), (0, -px(2.2)), (-px(3), 0)], px(2.6), light(lit, 1.6) if lit else sapphire(), (0, 0), ridge=True)
    return draw


def hud_selected():
    ring(43.5, 1.5, light("gold", 2.8))
    for k in range(4):
        a = math.radians(90 * k)
        with at(px(43.5) * math.cos(a), px(43.5) * math.sin(a), 0.05, math.degrees(a) - 90):
            puff([(0, px(4)), (px(6.5), 0), (0, -px(4)), (-px(6.5), 0)], px(2), light("gold", 2.6), (0, 0), ridge=True)


def joystick_base(metal, lit, clear):
    def draw():
        plate([(px(90) * math.cos(a), px(90) * math.sin(a)) for a in (k * math.tau / 96 for k in range(96))], 0.05, enamel(f"Base{clear}", (0.020, 0.022, 0.085), (0.010, 0.010, 0.045), clear, True), 0.01)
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
                    puff([(0, px(2.6)), (px(4.6), 0), (0, -px(3.2)), (-px(4.6), 0)], px(3), light(lit, 1.8) if lit else sapphire(), (0, 0), ridge=True)
            with at(px(53) * math.cos(a), px(53) * math.sin(a), 0.05, math.degrees(a) - 90):
                puff([(0, px(6)), (px(6), -px(3.4)), (0, -px(0.6)), (-px(6), -px(3.4))], px(2), light(lit, 2.0) if lit else metal(), (0, 0), ridge=True)
    return draw


def joystick_tip(metal, lit):
    def draw():
        disc(42, enamel("Tip" + (lit or ""), (0.040, 0.045, 0.17), (0.010, 0.010, 0.045)), 9, 0, 0.5)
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


def n(*colour): return colour


PIECES = {
    # name: (width, height, detail, outline, glow, draw)
    "Buttons/ButtonNormal": (160, 64, 4, 1.4, 0, button(old_gold, n(0.036, 0.042, 0.17), n(0.009, 0.009, 0.042), "Blue")),
    "Buttons/ButtonHover": (160, 64, 4, 1.4, 0.5, button(bright_gold, n(0.075, 0.095, 0.36), n(0.018, 0.020, 0.10), "BlueLit", "gold")),
    "Buttons/ButtonPressed": (160, 64, 4, 1.4, 0.5, button(old_gold, n(0.010, 0.010, 0.040), n(0.036, 0.044, 0.19), "BlueIn", "cyan")),
    "Buttons/ButtonDisabled": (160, 64, 4, 1.4, 0, button(dull, n(0.026, 0.026, 0.044), n(0.010, 0.010, 0.018), "Grey")),
    "Buttons/ButtonFocus": (160, 64, 4, 0.6, 0.5, button_focus),
    "Panels/MainPanel": (264, 264, 3, 1.6, 0, main_panel),
    "Panels/HudPanel": (64, 48, 4, 1.2, 0, hud_panel),
    "Panels/InfoPanel": (64, 48, 4, 1.2, 0, info_panel),
    "Panels/LevelPanel": (64, 48, 4, 1.2, 0, level_panel),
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
    "Controls/HudButton": (80, 80, 4, 1.6, 0, hud_button(n(0.032, 0.036, 0.14), n(0.007, 0.007, 0.032), "Hud button", old_gold)),
    "Controls/HudButtonPressed": (80, 80, 4, 1.6, 0.6, hud_button(n(0.060, 0.085, 0.32), n(0.018, 0.024, 0.11), "Hud button lit", bright_gold, "cyan")),
    "Controls/HudButtonSelected": (96, 96, 4, 1.2, 1.0, hud_selected),
    "Controls/JoystickBase": (192, 192, 3, 1.4, 0, joystick_base(old_gold, None, 0.45)),
    "Controls/JoystickBasePressed": (192, 192, 3, 1.4, 0.7, joystick_base(bright_gold, "cyan", 0.30)),
    "Controls/JoystickTip": (96, 96, 4, 1.6, 0, joystick_tip(old_gold, None)),
    "Controls/JoystickTipPressed": (96, 96, 4, 1.6, 0.6, joystick_tip(bright_gold, "cyan")),
    "SkillTree/Node": (92, 92, 4, 1.4, 0, skill_node),
    "SkillTree/NodeHidden": (92, 92, 4, 0.8, 1.0, skill_hidden),
    "SkillTree/NodeHalo": (120, 120, 4, 0.8, 1.0, skill_halo),
}


def main():
    global W, H
    wanted = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    for name, (W, H, detail, outline, glow, draw) in PIECES.items():
        if wanted and name.split("/")[1] not in wanted:
            continue
        art.start(W * detail, H * detail, W / UNIT)
        draw()
        art.write(os.path.join(ROOT, name + ".svg"), art.finished(outline * detail * 0.5, glow), (W, H))
        print("PIECE", name)


if __name__ == "__main__":
    main()
