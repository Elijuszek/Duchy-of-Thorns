"""Models the buildings of the city, one picture for each level, and renders them from the angle of the game.

    blender --background --factory-startup --python ArtSource/build_buildings.py [-- Name ...]

A name is a building with its level, such as Blacksmith2, or the start of one, such as Black. Without names all are made.
Several runs can work at the same time when they make different ones. For each building it writes:

- Sprites/World/Buildings/Name.png and NameShadow.png, and for one with a room also NameInside.png and NameDoor.png,
- ArtSource/Buildings/Name.json, with where the walls, door and trader are.

Without names, or with the name Icons, it also makes the icons in Sprites/UI/Icons/Buildings from those pictures.
With --blend it only saves the models as Name.blend in ArtSource/Buildings, to look at them in Blender. Git ignores those.
Run write_building_scenes.py afterwards, which makes the scenes from those. The middle of the front is the origin of
a building. The parts to build with are in building_kit.py, and the look comes from build_tents.py.
"""
import json
import math
import os
import random
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy
import numpy as np
from mathutils import Vector

import build_tents as tents
from building_kit import *

HERE = os.path.dirname(os.path.abspath(__file__))
FACTS = os.path.join(HERE, "Buildings")
TARGET = os.path.join(HERE, "..", "Sprites", "World", "Buildings")
ICONS = os.path.join(HERE, "..", "Sprites", "UI", "Icons", "Buildings")
ICON_SIZE = 128
STYLES = {1: "tent", 2: "timber", 3: "stone", 4: "stone"}


# ------------------------------------------------------------------------------------------------------- canvas for tents

def canvas_front(x0, x1, y, tall, door, first, second, stripe=0.42, trim=GOLD):
    """The front of a tent with a door that has flaps."""
    a, b = x0 + door.centre - door.half, x0 + door.centre + door.half

    def cloth_part(s, e):
        n = max(round((e - s) / stripe), 1)
        sheet("Front", lambda u, v: Vector((s + (e - s) * u, y - 0.05 * math.sin(u * n * math.tau) * (1.1 - v) - 0.05 * (1 - v) ** 3, v * tall)),
              lambda u, v: tuple(c * 0.5 for c in CREAM_DARK) if v < 0.05 else trim if 0.88 < v < 0.93 else first if int(u * n) % 2 == 0 else second, n * 14, 16)
    cloth_part(x0, a)
    cloth_part(b, x1)
    sheet("Lintel", lambda u, v: Vector((a + (b - a) * u, y - 0.02, door.high + (tall - door.high) * v)), lambda u, v: first, 10, 3)
    for s, x in ((-1, a), (1, b)):
        rod((x, y - 0.06, 0), (x, y - 0.06, tall + 0.05), 0.05, WOOD_LIGHT)

        def flap(u, v, s=s, x=x):
            tie = 1 - 0.55 * math.exp(-((v - 0.45) / 0.22) ** 2)
            return Vector((x - s * u * 0.30 * tie, y - 0.12 - 0.05 * math.sin(u * 14) * tie, v * door.high))
        with part("open"):
            sheet("Flap", flap, lambda u, v: trim if 0.41 < v < 0.49 or u > 0.88 else second, 16, 24)
    with part("closed"):
        sheet("Shut", lambda u, v: Vector((a + (b - a) * u, y - 0.09 - 0.045 * math.sin(u * 30) * (1.1 - v), v * door.high)),
              lambda u, v: trim if abs(u - 0.5) < 0.035 else second if v > 0.05 else CREAM_DARK, 60, 14)


def canvas_roof(x0, x1, y0, y1, z0, z1, first, second, over=0.25, trim=GOLD, stripes=8, flat_top=0.0):
    """Four sides of cloth that sag between the edges, with a scalloped border."""
    top = [Vector(((x0 + x1) / 2 + sx * flat_top, (y0 + y1) / 2 + sy * flat_top, z1)) for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    low = [Vector((x0 - over, y0 - over, z0)), Vector((x1 + over, y0 - over, z0)), Vector((x1 + over, y1 + over, z0)), Vector((x0 - over, y1 + over, z0))]
    for k in range(4):
        a, b, c, d = low[k], low[(k + 1) % 4], top[(k + 1) % 4], top[k]

        def side(u, v, a=a, b=b, c=c, d=d):
            p = a.lerp(b, u).lerp(d.lerp(c, u), v)
            return crumple(p - Vector((0, 0, 0.16 * math.sin(math.pi * v) + 0.08 * math.sin(math.pi * u) * (1 - v))), 0.02)
        sheet("Roof", side, lambda u, v: trim if v < 0.03 or abs(u - 0.5) > 0.488 else first if int(u * stripes) % 2 == 0 else second, stripes * 10, 30)

        def edge(u, v, a=a, b=b):
            return a.lerp(b, u) - Vector((0, 0.01, 0.08 * math.sin(math.pi * u) + v * (0.12 + 0.13 * abs(math.sin(u * math.pi * stripes)))))
        sheet("Edge", edge, lambda u, v: trim if v > 0.78 else second if int(u * stripes) % 2 == 0 else first, stripes * 16, 6)


def round_tent(cx, cy, radius, tall, top, first, second, door_wide, high, sides=14, trim=GOLD, power=1.0, stars=False):
    """A round tent with a door at the front."""
    half = math.asin(door_wide / 2 / radius)

    def around(a, r, z):
        return Vector((cx + math.cos(a) * r, cy + math.sin(a) * r, z))

    def angle(u):
        return -math.pi / 2 + half + (math.tau - 2 * half) * u

    def stripe(a):
        return first if int((a + math.pi * 2.5) / math.tau * sides + 0.5) % 2 else second
    if tall:
        sheet("Wall", lambda u, v: around(angle(u), radius + 0.05 * math.cos(angle(u) * sides * 2) * (1.1 - v), v * tall),
              lambda u, v: CREAM_DARK if v < 0.05 else trim if 0.86 < v < 0.92 else stripe(angle(u)), 220, 14)
    scatter = [(random.random(), random.uniform(0.06, 0.8), random.uniform(0.6, 1.2)) for _ in range(90)] if stars else []

    def roof_colour(u, v):
        for su, sv, size in scatter:
            if abs((u - su) * (1 - v)) < 0.0045 * size and abs(v - sv) < 0.011 * size:
                return (0.95, 0.70, 0.22)
        return trim if v < 0.035 or 0.93 < v < 0.96 else stripe(u * math.tau - math.pi / 2)
    over = 0.24 if tall else 0.0

    def roof(u, v):
        a = u * math.tau - math.pi / 2
        fold = abs(math.sin(u * math.pi * sides))
        r = (radius + over) * (1 - v) ** power + 0.08 * v
        return crumple(around(a, r * (1 - 0.035 * fold * (1 - v)), tall - 0.05 + (top - tall) * v - 0.07 * fold * (1 - v)), 0.02)
    opening = half / math.tau

    def gap(v):
        return opening * max(0.0, 1 - v * top / high)

    if tall:
        sheet("Roof", roof, roof_colour, 260, 44)
        sheet("Edge", lambda u, v: around(u * math.tau - math.pi / 2, radius + over + 0.02, tall - 0.05 - v * (0.13 + 0.12 * abs(math.sin(u * math.pi * sides * 2)))), lambda u, v: trim if v > 0.76 else second, 300, 5)
    else:
        sheet("Roof", lambda u, v: roof(gap(v) + u * (1 - 2 * gap(v)), v), lambda u, v: roof_colour(gap(v) + u * (1 - 2 * gap(v)), v), 260, 90)
    front = cy - radius
    a, b = cx - door_wide / 2, cx + door_wide / 2
    for s, x in ((-1, a), (1, b)):
        rod((x, front + 0.02, 0), (x, front + (0 if tall else 0.35), high + 0.15), 0.05, WOOD_LIGHT)
        with part("open"):
            sheet("Flap", lambda u, v, s=s, x=x: Vector((x + s * (0.02 + u * 0.36 * (1 - 0.5 * v)), front - 0.04 - 0.10 * math.sin(u * 2.6) + (0 if tall else 0.33) * v, v * high)), lambda u, v: trim if u > 0.86 else second, 14, 20)
    with part("closed"):
        sheet("Shut", lambda u, v: Vector((a + (b - a) * u, front - 0.05 - 0.04 * math.sin(u * 26) * (1.1 - v) + (0 if tall else 0.33) * v, v * high)), lambda u, v: trim if abs(u - 0.5) < 0.04 else second, 50, 14)


def tent_ropes(x0, x1, y0, y1, tall, out=0.55):
    for x, y in ((x0, y0), (x1, y0), (x0, (y0 + y1) / 2), (x1, (y0 + y1) / 2), (x0, y1), (x1, y1)):
        s = -1 if x == x0 else 1
        front = -out * 0.6 if y == y0 else 0
        rope((x + s * 0.22, y + front * 0.3, tall - 0.05), (x + s * out, y + front, 0.10), 0.03)
        peg_at(x + s * out, y + front)


def peg_at(x, y):
    rod((x, y, 0), (x, y, 0.20), 0.035, WOOD_LIGHT, end=0.045)


# ------------------------------------------------------------------------------------------------------------- traders

def glimpse(x0, x1, y0, y1):
    """What is seen through the door of a tent. The real inside would stick out through the cloth."""
    facts["glimpse"] = True
    with part("glimpse"):
        sheet("Floor", lambda u, v: Vector((x0 + (x1 - x0) * u, y0 + (y1 - y0) * v, 0.015)), lambda u, v: tuple(c * (1.1 - 0.8 * v) for c in (0.13, 0.09, 0.045)), 12, 12)
        sheet("Dark", lambda u, v: Vector((x0 + (x1 - x0) * u, y1, v * 1.5)), lambda u, v: (0.035, 0.022, 0.015), 2, 2)


def smithy_inside(x0, x1, y0, y1, door, level):
    """The forge stands where its chimney comes out of the roof; see FORGES."""
    right = FORGES[level] > (x0 + x1) / 2

    def across(x):
        """Counted from the side of the forge."""
        return x1 - x if right else x0 + x
    with part("inside"):
        inside_room(x0, x1, y0, y1, door, STYLES[level], colour=RUST if level == 1 else None)
        back = y1 - 0.24
        forge(FORGES[level], back, 1.35 if level < 3 else 1.55)
        rod((across(2.15), back - 0.02, 1.95), (across(x1 - x0 - 0.35), back - 0.02, 1.95), 0.035, WOOD)
        n = 3 + level
        for k in range(n):
            x = across(2.3 + (x1 - x0 - 2.85) * k / (n - 1))
            (sword if k % 2 == 0 else axe)(x, back - 0.08, 1.92 if k % 2 == 0 else 1.55)
        for k in range(min(level, 3)):
            round_shield(across(2.45 + k * 0.70), back - 0.05, 0.78, 0.28, (RUST, BLUE_LIGHT, GOLD)[k])
        anvil(across(1.0 if right else 1.55), y0 + 2.0)
        barrel(across(x1 - x0 - 0.55), back - 0.55, 0.65, 0.25)
        for k in range(4):
            spear(across(x1 - x0 - 0.62 + k * 0.05), back - 0.55, 0.45, 1.1, -0.08 + k * 0.05)
        ends = sorted((across(x1 - x0 - 0.85), across(x1 - x0 - 0.25)))
        solid(*ends, back - 0.85, back)
        if level >= 3:
            rug(across(3.1), y0 + 1.35, 1.7, 1.5, RUST)
        light(((x0 + x1) / 2 + (-0.6 if right else 0.6), (y0 + y1) / 2, 2.1), 40)


# Where the middle of the forge is, inside and in the chimney above it.
FORGES = {1: -1.23, 2: 1.2, 3: 1.3, 4: 1.3}


def blacksmith(level):
    x0, x1, y1 = -2.35, 2.35, 4.4
    if level == 1:
        x1 = 1.75
        door = Hole(2.0, 1.15, 0, 1.75)
        canvas_front(x0, x1, 0, 1.95, door, RUST, CREAM)
        shell(x0, x1, 0, 4.0, 1.9, CREAM_DARK, 0.05)
        canvas_roof(x0, x1, 0, 4.0, 1.95, 3.35, CREAM, RUST, stripes=7, flat_top=0.02)
        tent_ropes(x0, x1, 0, 4.0, 1.95)
        smithy_inside(x0, x1, 0, 4.0, door, 1)
        glimpse(-0.9, 0.9, 0, 1.9)
        room(x0, x1, 0, 4.0, door, (0.65, 2.0), 0.14)
        # The smoke of the forge leaves through an iron pipe.
        x, y = FORGES[1], 3.3
        rod((x, y, 1.9), (x, y, 3.75), 0.13, IRON, metal())
        for z in (2.75, 3.3):
            rod((x, y, z), (x, y, z + 0.07), 0.155, STEEL, metal())
        rod((x, y, 3.88), (x, y, 4.06), 0.25, IRON, metal(), end=0.02)
        for s in (-1, 1):
            rod((x + s * 0.11, y, 3.7), (x + s * 0.11, y, 3.9), 0.02, IRON)
        facts["smoke"].append((x, y, 4.05))
        crate(-1.75, -0.42, 0, 0.42, 0.2)
        solid(-2.0, -1.5, -0.65, -0.2)
        sign(0.55, -0.05, 1.42, "hammer")
        return
    if level == 2:
        door = Hole(1.35, 1.0, 0, 1.95)
        hearth = Hole(3.35, 1.15, 0.55, 1.65)
        wall("timber", flat(x0, 0), x1 - x0, 2.35, door, [hearth], lit=(1.0, 0.24, 0.03), bays=4)
        shell(x0, x1, 0, y1, 2.35)
        gable(x0, x1, 0, y1, 2.35, 4.35, "shingle")
        chimney(FORGES[2], 3.65, 2.6, 5.05, 0.74)
        dormer(-1.1, 0.55, 2.75)
        sign(-0.12, 0, 1.55, "hammer")
        for k in range(6):
            rod((-2.25 + 0.17 * (k % 3), -0.28, 0.09 + 0.16 * (k // 3)), (-2.25 + 0.17 * (k % 3), 0.0, 0.09 + 0.16 * (k // 3)), 0.082, WOOD_LIGHT if k % 2 else WOOD, sides=9)
        light((1.0, -0.6, 1.0), 14, (1.0, 0.36, 0.10))
    elif level == 3:
        door = Hole(1.25, 1.05, 0, 2.05, True)
        wall("stone", flat(x0, 0), 2.5, 2.7, door, [], stone=STONE_LIGHT)
        shell(x0, x1, 0, y1, 2.7)
        gable(x0, x1, 0.25, y1, 2.7, 4.75, "slate")
        # The forge has a wing of its own.
        mouth = Hole(1.2, 1.35, 0.5, 1.95, True)
        wall("stone", flat(0.05, -0.25), 2.4, 2.7, None, [mouth], lit=(1.0, 0.22, 0.02))
        gable_wall(0.05, 2.45, -0.25, 2.7, 4.2, "timber")
        gable(0.05, 2.45, -0.25, 2.6, 2.7, 4.25, "slate", "y", over=0.2)
        chimney(FORGES[3], 3.65, 3.0, 5.6, 0.76)
        sign(-0.05, -0.02, 1.75, "hammer")
        round_shield(1.25, -0.36, 3.15, 0.3, RUST)
        stairs(x0 + door.centre, 0, 1.1)
        light((1.25, -0.9, 1.1), 16, (1.0, 0.36, 0.10))
        solid(0.05, 2.45, -0.25, 0.05)
    else:
        door = Hole(1.35, 1.15, 0, 2.1, True)
        mouth = Hole(3.35, 1.45, 0.45, 1.95, True)
        wall("stone", flat(x0, 0), x1 - x0, 2.6, door, [mouth], lit=(1.0, 0.22, 0.02))
        shell(x0, x1, 0, y1, 4.4)
        up = flat(x0 - 0.12, -0.18, 2.6)
        timbered(up, x1 - x0 + 0.24, 1.75, [Hole(k, 0.55, 0.5, 1.3) for k in (0.75, 1.75, 3.2, 4.2)], PLASTER_LIGHT, bays=5)
        for k in (0.75, 1.75, 3.2, 4.2):
            window(up, Hole(k, 0.55, 0.5, 1.3), flowers=k in (0.75, 4.2))
        gable(x0, x1, -0.12, y1, 4.35, 6.2, "rust", over=0.3)
        gable_wall(-0.95, 0.95, -0.2, 4.35, 5.55, "timber", PLASTER_LIGHT)
        gable(-0.95, 0.95, -0.2, 2.0, 4.35, 5.6, "rust", "y", over=0.2)
        round_shield(0, -0.32, 4.72, 0.28, GOLD)
        chimney(FORGES[4], 3.65, 4.6, 7.1, 0.84)
        shine((x0 + mouth.centre, -0.1, 1.15), wide=3.4, colour=(1.0, 0.36, 0.06), day=0.45)
        shine((FORGES[4], 3.65, 7.25), "Embers")
        torch(-2.05, -0.1, 1.55)
        sign(-0.02, -0.02, 1.62, "hammer")
        stairs(x0 + door.centre, 0, 1.2)
        light((1.0, -0.9, 1.1), 18, (1.0, 0.36, 0.10))
        flag((0, 0.9, 5.5))
    smithy_inside(x0, x1, 0, y1, door, level)
    room(x0, x1, 0, y1, door, (0.35, 2.3))
    if level == 2:
        anvil(0.45, -0.55)
        barrel(2.0, -0.35, 0.65, 0.24)
        solid(1.75, 2.25, -0.6, -0.1)


def bowmaster_inside(x0, x1, y0, y1, door, level):
    with part("inside"):
        inside_room(x0, x1, y0, y1, door, STYLES[level], colour=GREEN if level == 1 else None)
        back = y1 - 0.24
        n = 3 + level
        for k in range(n):
            bow(x0 + 0.65 + (x1 - x0 - 2.3) * k / (n - 1), back - 0.05, 1.45, 1.15 if k % 2 else 1.35, (WOOD, WOOD_LIGHT, HIDE)[k % 3])
        table(x0 + 0.35, x0 + 1.75, back - 0.75, back - 0.05)
        for k in range(5):
            rod((x0 + 0.5 + k * 0.05, back - 0.65 + k * 0.10, 0.80), (x0 + 1.35 + k * 0.05, back - 0.60 + k * 0.09, 0.80), 0.014, WOOD_LIGHT, sides=5)
        arrow_barrel(x1 - 0.55, back - 0.45)
        arrow_barrel(x1 - 1.15, back - 0.40)
        solid(x1 - 1.45, x1 - 0.25, back - 0.7, back)
        if level >= 2:
            rug((x0 + x1) / 2, y0 + 1.5, 2.0, 1.4, GREEN)
        round_shield(x1 - 0.8, back - 0.02, 1.65, 0.30, GREEN_LIGHT)
        light(((x0 + x1) / 2, (y0 + y1) / 2, 2.1), 48)


def shooting_range(x0, x1, y1, level):
    if level == 1:
        for a, b in (((x0, 0), (x0, y1)), ((x0, y1), (x1, y1)), ((x1, y1), (x1, 0))):
            for t in (0, 0.5, 1):
                rod((a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t, 0), (a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t, 0.8), 0.05, WOOD_LIGHT)
            rope((*a, 0.7), (*b, 0.7), 0.12, 0.022)
    else:
        fence([(x0, 0.2), (x0, y1), (x1, y1), (x1, 0.2)], 0.85, WOOD_LIGHT if level == 2 else WOOD)
    middle = (x0 + x1) / 2
    for k in range(2 if level < 3 else 3):
        target(x0 + (x1 - x0) * (k + 0.5) / (2 if level < 3 else 3), y1 - 0.9, 0.46 if level < 3 else 0.42)
    if level >= 3:
        # A roof for the archers.
        for x in (x0 + 0.15, middle, x1 - 0.15):
            rod((x, 0.35, 0), (x, 0.35, 2.2), 0.075, WOOD)
            rod((x, 1.75, 0), (x, 1.75, 2.75), 0.075, WOOD)
        slope((x0 - 0.1, 0.0, 2.08), (x1 + 0.1, 0.0, 2.08), (x1 + 0.1, 2.0, 2.95), (x0 - 0.1, 2.0, 2.95), "green")
        solid(x0, x0 + 0.3, 0.2, 0.5)
        solid(x1 - 0.3, x1, 0.2, 0.5)
    else:
        arrow_barrel(x0 + 0.45, 1.0)
        hay(x1 - 0.65, y1 - 0.25, 0.8) if level == 2 else None
    solid(x0 - 0.08, x0 + 0.08, 0.2, y1)
    solid(x1 - 0.08, x1 + 0.08, 0.2, y1)
    solid(x0, x1, y1 - 1.25, y1 + 0.1)


def archery(level):
    x0, x1, y1 = -4.05, 0.20, 4.3
    if level == 1:
        x0, x1, y1 = -3.9, -0.1, 3.9
        door = Hole(1.9, 1.15, 0, 1.75)
        canvas_front(x0, x1, 0, 1.9, door, GREEN_LIGHT, CREAM)
        shell(x0, x1, 0, y1, 1.85, CREAM_DARK, 0.05)
        middle = (x0 + x1) / 2
        for s in (-1, 1):
            def side(u, v, s=s):
                x = middle + s * ((x1 - x0) / 2 + 0.28) * (1 - v)
                return crumple(Vector((x, -0.35 + u * (y1 + 0.6), 1.75 + 1.75 * v - 0.12 * math.sin(math.pi * v) - 0.03 * math.sin(u * 20))), 0.02)
            sheet("Roof", side, lambda u, v: GOLD if v < 0.04 or u < 0.02 else GREEN_LIGHT if int(u * 7) % 2 == 0 else CREAM, 80, 30)
        sheet("Gable", lambda u, v: Vector((middle + (u * 2 - 1) * (x1 - x0) / 2 * (1 - v), -0.02, 1.88 + 1.55 * v)), lambda u, v: GREEN if abs(u - 0.5) > 0.42 else CREAM, 30, 10)
        round_shield(middle, -0.06, 2.35, 0.27, GREEN_LIGHT)
        rod((middle, -0.40, 3.52), (middle, y1 + 0.3, 3.52), 0.045, WOOD_LIGHT)
        tent_ropes(x0, x1, 0, y1, 1.8, 0.45)
        flag((middle, -0.3, 3.5))
        sign(x1 - 0.65, -0.05, 1.42, "bow")
    elif level == 2:
        door = Hole(1.3, 1.0, 0, 1.95)
        wall("timber", flat(x0, 0), x1 - x0, 2.35, door, [Hole(3.2, 0.75, 0.75, 1.6)], bays=4, shutters=GREEN_LIGHT, flowers=True)
        shell(x0, x1, 0, y1, 2.35)
        gable(x0, x1, 0, y1, 2.35, 4.5, "thatch", over=0.32)
        dormer(-1.35, 0.6, 2.8, kind="thatch")
        sign(-1.95, 0, 1.6, "bow")
        arrow_barrel(-3.75, -0.35)
        solid(-4.0, -3.5, -0.6, -0.1)
    elif level == 3:
        door = Hole(2.12, 1.1, 0, 2.05, True)
        wall("stone", flat(x0, 0), x1 - x0, 2.45, door, [Hole(0.8, 0.6, 0.85, 1.65), Hole(3.45, 0.6, 0.85, 1.65)])
        shell(x0, x1, 0, y1, 3.9)
        up = flat(x0 - 0.1, -0.15, 2.45)
        openings = [Hole(k, 0.6, 0.45, 1.2) for k in (1.0, 2.22, 3.45)]
        timbered(up, x1 - x0 + 0.2, 1.5, openings, PLASTER_LIGHT, bays=4)
        for hole in openings:
            window(up, hole)
        gable_wall(x0 - 0.1, x1 + 0.1, -0.15, 3.95, 5.75, "timber", PLASTER_LIGHT)
        gable(x0, x1, -0.12, y1, 3.95, 5.8, "green", "y", over=0.30)
        sign(-1.13, 0, 1.62, "bow")
        stairs(x0 + door.centre, 0, 1.2)
        chimney(-3.2, 2.5, 4.4, 5.9, 0.55)
    else:
        door = Hole(2.75, 1.2, 0, 2.1, True)
        square_tower(x0, x0 + 1.55, -0.25, 1.6, 5.3, STONE, [Hole(0.78, 0.42, 1.2, 2.0, True), Hole(0.78, 0.42, 3.2, 4.0, True)])
        wall("stone", flat(x0, 0), x1 - x0, 2.6, door, [Hole(3.75, 0.5, 0.9, 1.7, True)])
        shell(x0, x1, 0, y1, 4.2)
        up = flat(x0 + 1.55, -0.12, 2.6)
        openings = [Hole(k, 0.62, 0.45, 1.25) for k in (0.65, 1.4, 2.15)]
        timbered(up, x1 - x0 - 1.45, 1.65, openings, PLASTER_LIGHT, bays=3)
        for hole in openings:
            window(up, hole)
        gable(x0 + 1.0, x1, -0.1, y1, 4.25, 6.1, "green", over=0.28)
        dormer(-1.1, 0.75, 4.75, kind="green")
        banner(x0 + 0.78, -0.33, 5.05, 0.6, 0.95, GREEN_LIGHT)
        flag((x0 + 0.78, 0.7, 5.6), True)
        flag((x1 - 0.15, y1 / 2, 6.1), True)
        sign(-2.05, 0, 1.55, "bow")
        stairs(x0 + door.centre, 0, 1.3)
        torch(-0.6 + 0.02, -0.1, 1.95)
        solid(x0, x0 + 1.55, -0.3, 0.1)
    bowmaster_inside(x0, x1, 0, y1, door, level)
    if level == 1:
        glimpse(-2.9, -1.1, 0, 1.9)
    room(x0, x1, 0, y1, door, ((x0 + x1) / 2 + 0.55, 2.3), 0.14 if level == 1 else 0.24)
    shooting_range(0.75, 4.0, 5.9, level)


def alchemist_inside(level, x0=-2.35, x1=2.35, y1=4.4, door=None):
    with part("inside"):
        if level == 1:
            inside_round_tent(0, 2.1, 2.1, 1.1, 1.75, 14, CREAM, PURPLE_LIGHT, PURPLE)
            back, left, right = 3.75, -1.0, 0.75
        else:
            inside_room(x0, x1, 0, y1, door, STYLES[level])
            back, left, right = y1 - 0.24, x0 + 0.3, x1 - 0.35
        shelf(left, left + (1.0 if level == 1 else 1.55), back, fill="bottles")
        if level > 1:
            shelf(right - 1.05, right, back, fill="bottles" if level > 2 else "sacks")
        cauldron(1.15 if level == 1 else 0.35, 2.75 if level == 1 else back - 0.75)
        if level > 1:
            table(x0 + 0.35, x0 + 1.15, 1.2, 2.4)
            for k, c in enumerate((LIME, (1.0, 0.10, 0.08), CYAN)):
                bottle(x0 + 0.55 + k * 0.2, 1.45 + k * 0.32, 0.76, c, 0.09)
        rug(0.2, 1.35, 1.7, 1.5, PURPLE, round_shape=True)
        if level > 1:
            # Herbs that hang to dry.
            for k in range(6):
                x = left + 1.75 + k * 0.13
                rod((x, back - 0.05, 2.15), (x, back - 0.05, 1.95), 0.012, ROPE)
                ball((x, back - 0.07, 1.88), 0.07, random.choice([LEAF, GREEN_LIGHT, PURPLE_LIGHT]), plain(), 1.6)
        light((0.3, 1.9, 2.1), 40)


def alchemist(level):
    if level == 1:
        round_tent(0, 2.1, 2.1, 1.7, 3.35, PURPLE_LIGHT, CREAM, 1.1, 1.65)
        alchemist_inside(1)
        glimpse(-0.9, 0.9, 0.1, 1.9)
        round_room(0, 2.1, 2.1, 1.1, (-0.35, 2.35), 0.14)
        facts["smoke"].append((0, 2.1, 3.4))
        for k, c in enumerate((LIME, CYAN, (1.0, 0.12, 0.10))):
            bottle(1.32 + k * 0.22, -0.02 + k * 0.12, 0.42, c, 0.09)
        box((1.15, -0.10, 0), (1.95, 0.45, 0.42), WOOD_LIGHT, bevel=0.02)
        solid(1.15, 1.95, -0.1, 0.45)
        ball((-1.35, 0.15, 0.22), 0.22, (0.30, 0.13, 0.07), plain(), 1.1)
        ball((-1.72, 0.32, 0.17), 0.17, (0.34, 0.17, 0.08), plain(), 1.1)
        lantern((-0.72, -0.12, 1.55))
        return
    x0, x1, y1 = -2.35, 2.35, 4.4
    if level == 2:
        door = Hole(3.05, 1.0, 0, 1.95, True)
        wall("timber", flat(x0, 0), x1 - x0, 2.3, door, [Hole(1.25, 0.95, 0.75, 1.65, True)], lit=LIME, bays=3, wood=(0.12, 0.055, 0.04), door_colour=PURPLE_LIGHT)
        shell(x0, x1, 0, y1, 2.3)
        gable_wall(x0, x1, 0, 2.3, 4.9, "timber", wood=(0.12, 0.055, 0.04))
        window(flat(x0, 0), Hole(2.35, 0.6, 2.75, 3.4, True), LIME)
        gable(x0, x1, 0, y1, 2.3, 4.95, "purple", "y", over=0.32)
        chimney(1.55, 2.4, 3.1, 5.3, 0.5)
        sign(1.62, 0, 1.55, "flask")
        for k in range(7):
            ball((-2.15 + k * 0.2, -0.28 + 0.05 * (k % 2), 0.16), 0.13, random.choice([LEAF, GREEN_LIGHT, PURPLE_LIGHT, LEAF]))
        box((-2.3, -0.42, 0), (-0.8, -0.12, 0.10), WOOD, bevel=0.02)
        solid(-2.3, -0.8, -0.42, -0.1)
    else:
        door = Hole(1.35, 1.05, 0, 2.05, True)
        wall("stone", flat(x0, 0), 3.0, 2.45, door, [Hole(2.4, 0.62, 0.85, 1.7, True)], lit=LIME, door_colour=PURPLE_LIGHT)
        shell(x0, x1, 0, y1, 2.45)
        up = flat(x0 - 0.08, -0.15, 2.45)
        openings = [Hole(0.75, 0.62, 0.5, 1.25), Hole(2.3, 0.62, 0.5, 1.25)]
        timbered(up, 3.1, 1.6, openings, PLASTER_LIGHT, (0.12, 0.055, 0.04), bays=3)
        for hole in openings:
            window(up, hole, LIME if hole.centre < 1 else AMBER)
        gable_wall(x0 - 0.08, x0 + 3.02, -0.15, 4.05, 5.75, "timber", PLASTER_LIGHT, (0.12, 0.055, 0.04))
        gable(x0, x0 + 2.95, -0.12, y1, 4.05, 5.8, "purple", "y", over=0.28)
        # A greenhouse for the herbs.
        g0, g1 = 0.75, x1
        glass = flat(g0, 0.1)
        stones(glass, g1 - g0, 0.5, colour=STONE_LIGHT, size=(0.3, 0.2))
        for k in range(4):
            a = (g1 - g0) * k / 4
            box((g0 + a + 0.03, 0.06, 0.5), (g0 + a + (g1 - g0) / 4 - 0.03, 0.10, 1.85), (0.16, 0.50, 0.20), glow(0.55))
        for k in range(5):
            x = g0 + (g1 - g0) * k / 4
            rod((x, 0.04, 0.5), (x, 0.04, 1.9), 0.035, (0.30, 0.36, 0.32))
            rod((x, 0.04, 1.9), (x, 2.3, 2.75), 0.035, (0.30, 0.36, 0.32))
        for v in (0.5, 1.2, 1.9):
            rod((g0, 0.04, v), (g1, 0.04, v), 0.03, (0.30, 0.36, 0.32))
        for k in range(4):
            a, b = g0 + (g1 - g0) * k / 4 + 0.03, g0 + (g1 - g0) * (k + 1) / 4 - 0.03
            sheet("Glass", lambda u, v, a=a, b=b: Vector((a + (b - a) * u, 0.06 + 2.2 * v, 1.9 + 0.82 * v)), lambda u, v: tuple(c * (0.7 + 0.5 * v) for c in (0.14, 0.42, 0.24)), 4, 8, glow(0.5))
        for y, z in ((0.8, 2.2), (1.55, 2.47), (2.3, 2.75)):
            rod((g0, y, z), (g1, y, z), 0.03, (0.30, 0.36, 0.32))
        for _ in range(16):
            ball((random.uniform(g0 + 0.15, g1 - 0.15), 0.0, random.uniform(0.55, 0.85)), 0.09, random.choice([LEAF, GREEN_LIGHT, (0.7, 0.2, 0.4)]))
        chimney(-1.75, 2.2, 4.2, 6.1, 0.52, (0.20, 0.23, 0.22), level == 3)
        if level == 4:
            shine((-1.75, 2.2, 6.25), "GreenSteam")
            shine((-1.75, 2.2, 6.45), wide=2.0, colour=LIME, day=0.3)
        sign(0.52, 0.02, 1.95, "flask")
        slope((g0 - 0.1, 2.2, 2.7), (g1 + 0.2, 2.2, 2.7), (g1 + 0.2, y1 + 0.2, 4.0), (g0 - 0.1, y1 + 0.2, 4.0), "purple")
        stairs(x0 + door.centre, 0, 1.15)
        if level == 4:
            # An observatory, to pick herbs under the right stars.
            round_tower(1.45, 3.1, 1.05, 5.0, STONE, [Hole(math.pi * 0.525, 0.5, 3.3, 4.2, True)], lit=LIME, z0=2.0)
            sheet("Dome", lambda u, v: Vector((1.45 + math.cos(u * math.tau) * 1.15 * math.cos(v * math.pi / 2), 3.1 + math.sin(u * math.tau) * 1.15 * math.cos(v * math.pi / 2), 5.0 + 1.1 * math.sin(v * math.pi / 2))),
                  lambda u, v: GOLD if v < 0.08 or int(u * 24) % 4 == 0 and (u * 24) % 1 < 0.35 else (0.085, 0.27, 0.21), 96, 24, metal())
            box((1.25, 1.9, 5.15), (1.65, 2.2, 6.0), (0.02, 0.02, 0.05))
            rod((1.45, 2.5, 5.45), (1.35, 1.45, 5.95), 0.11, GOLD, gold(), end=0.14)
            flag((-0.88, 0.2, 5.75))
            torch(-2.05, -0.1, 1.7)
    alchemist_inside(level, x0, x1, y1, door)
    room(x0, x1, 0, y1, door, (0.55, 1.95))


def wizard_inside(level, radius):
    with part("inside"):
        if level == 1:
            inside_round_tent(0, radius, radius, 1.05, 2.0, 12, BLUE_LIGHT, BLUE, GOLD)
        else:
            inside_round(0, radius, radius, 1.05, 2.6, STONE_LIGHT, STONE)
        back = radius * 2 - 0.45
        shelf(-1.0, 0.0, back - 0.05, fill="books")
        rug(0, radius - 0.15, 2.0, 2.0, BLUE_LIGHT, round_shape=True)
        rod((1.05, back - 0.55, 0), (1.05, back - 0.55, 0.75), 0.16, STONE_LIGHT, end=0.12)
        crystal(1.05, back - 0.55, 1.05, 0.26, VIOLET if level % 2 else CYAN)
        light((1.05, back - 0.9, 1.3), 16, VIOLET)
        solid(0.8, 1.3, back - 0.8, back - 0.3)
        for k in range(1 + level):
            x = 0.12 + k * 0.17
            rod((x, back + 0.02, 0.1), (x, back + 0.02, 1.65), 0.022, (WOOD, HIDE, WOOD_LIGHT)[k % 3])
            crystal(x, back + 0.02, 1.75, 0.09, (CYAN, (1.0, 0.3, 0.08), VIOLET, LIME, (1.0, 0.1, 0.3))[k % 5])
        light((-0.2, radius, 2.0), 32)


def wizard_tower(level):
    r = 2.0
    tower_door = Hole(math.pi * r / 2, 1.05, 0, 1.95, True)
    if level == 1:
        round_tent(0, r, r, 0, 4.6, BLUE_LIGHT, BLUE, 1.05, 1.6, sides=12, power=0.86, stars=True)
        glimpse(-0.8, 0.8, 0.1, 1.5)
        ball((0, r, 4.72), 0.12, GOLD, gold())
        crystal(0, r, 5.05, 0.2, CYAN, 1.5)
        for s in (-1, 1):
            rod((s * 1.25, -0.15, 0), (s * 1.25, -0.15, 1.35), 0.05, WOOD)
            crystal(s * 1.25, -0.15, 1.6, 0.16, VIOLET, 1.5)
            light((s * 1.25, -0.35, 1.6), 5, VIOLET)
    elif level == 2:
        round_tower(0, r, r, 3.0, STONE, [Hole(math.pi * r / 2 + 1.35, 0.55, 1.05, 1.95, True), Hole(math.pi * r / 2 - 1.35, 0.55, 1.05, 1.95, True)], tower_door, lit=VIOLET)
        cone(0, r, r + 0.38, 2.9, 5.9, "blue", bell=0.14)
        dormer(0, 0.35, 3.45, 0.8, 0.7, "blue", VIOLET)
        stairs(0, 0, 1.2)
        lantern((0.86, -0.12, 1.75))
    else:
        tall = 4.5 if level == 3 else 5.4
        round_tower(0, r, r, 2.7, STONE, [Hole(math.pi * r / 2 + 1.35, 0.5, 1.0, 1.9, True), Hole(math.pi * r / 2 - 1.35, 0.5, 1.0, 1.9, True)], tower_door, lit=VIOLET)
        cone(0, r, r + 0.25, 2.65, 5.2, "blue", knob=False)
        n = 1.45
        middle = math.pi * n / 2
        windows = [Hole(middle, 0.55, 1.35, 2.3, True)] if level == 3 else [Hole(middle - 0.75, 0.45, 1.5, 2.4, True), Hole(middle + 0.75, 0.45, 1.5, 2.4, True)]
        round_tower(0, r, n, tall, STONE_LIGHT, windows, None, lit=VIOLET, z0=2.4)
        # The top room stands out over the shaft.
        rod((0, r, tall - 0.25), (0, r, tall + 0.05), n, WOOD, end=n + 0.28, sides=32)
        top = n + 0.25
        front = math.pi * top / 2
        openings = [Hole(front + d, 0.42, 0.32, 1.05, True) for d in (-1.25, -0.42, 0.42, 1.25)]
        timbered(bend(0, r, top, tall), math.pi * top, 1.3, openings, PLASTER_LIGHT, bays=7, middle=False, braces=False)
        for hole in openings:
            window(bend(0, r, top, tall), hole, CYAN)
        cone(0, r, top + 0.35, tall + 1.22, tall + 3.9, "blue", bell=0.18, knob=level == 3)
        stairs(0, 0, 1.3)
        for s in (-1, 1):
            rod((s * 1.2, -0.3, 0), (s * 1.2, -0.3, 0.95), 0.13, STONE_LIGHT, end=0.09, sides=8)
            crystal(s * 1.2, -0.3, 1.25, 0.2, VIOLET if s < 0 else CYAN, 1.5, level == 4)
        light((0, -0.5, 1.5), 9, VIOLET)
        solid(-1.4, -1.0, -0.45, -0.1)
        solid(1.0, 1.4, -0.45, -0.1)
        if level == 4:
            # A turret on the side, and a crystal that floats over the roof.
            with moved(1.72, -0.75, -0.75):
                round_tower(0, r, 0.62, 5.3, STONE, [Hole(math.pi * 0.31, 0.32, 1.2, 1.9, True)], lit=CYAN, z0=3.0)
                rod((0, r, 2.4), (0, r, 3.05), 0.15, STONE_DARK, end=0.62)
                cone(0, r, 0.85, 5.25, 7.2, "blue", bell=0.15)
            crystal(0, r, tall + 4.55, 0.36, CYAN, 1.7, True)
            shine((0, r, tall + 4.65), "Sparks")
            shine((0, -0.6, 0), "CrystalLight")
            for k in range(2):
                a = 0.6 + k * 0.5
                sheet("Ring", lambda u, v, a=a, k=k: Vector((math.cos(u * math.tau) * (0.62 + v * 0.06), r + math.sin(u * math.tau) * (0.62 + v * 0.06) * math.cos(a), tall + 4.6 + math.sin(u * math.tau) * 0.62 * math.sin(a) * (1 if k else -1))), lambda u, v: GOLD, 60, 1, glow(0.8))
    wizard_inside(level, r)
    round_room(0, r, r, 1.05, (0.15, r + 0.35), 0.14 if level == 1 else 0.24)


# -------------------------------------------------------------------------------------------------- troops and income

def barracks(level):
    if level == 1:
        for x, y, size in ((-2.1, 2.0, 1.25), (0.5, 2.5, 1.25)):
            with moved(x, y, size=size):
                tents.ridge_tent()
            solid(x - 1.45, x + 1.45, y, y + 2.5)
        fence([(-3.45, 5.4), (3.45, 5.4), (3.45, 0.4)], 0.8)
        dummy(2.5, 2.2)
        dummy(2.75, 3.7)
        for k in range(4):
            spear(2.15 + 0.16 * k, 0.75, 0, 1.55, 0.05)
        box((2.05, 0.68, 0.55), (2.85, 0.76, 0.65), WOOD)
        crate(-3.0, 1.0, 0, 0.5, 0.2)
        solid(2.2, 3.05, 1.95, 3.9)
        solid(2.05, 2.85, 0.6, 0.9)
        solid(-3.5, 3.5, 5.3, 5.5)
        solid(-3.3, -2.75, 0.7, 1.3)
        flag((-0.8, 3.2, 2.2))
        facts["doorstep"] = (0.4, 1.2)
        return
    if level == 2:
        x0, x1, y0, y1 = -3.4, 2.2, 1.5, 5.6
        door = Hole(2.8, 1.2, 0, 2.0)
        wall("timber", flat(x0, y0), x1 - x0, 2.35, door, [Hole(0.9, 0.65, 0.85, 1.65), Hole(4.7, 0.65, 0.85, 1.65)], bays=5, double=True)
        shell(x0, x1, y0, y1, 2.35)
        gable(x0, x1, y0, y1, 2.35, 4.4, "shingle")
        for x in (1.75, 3.85):
            round_shield(x0 + x, y0 - 0.12, 1.55, 0.27)
        dormer(-2.0, y0 + 0.6, 2.8)
        dormer(0.8, y0 + 0.6, 2.8)
        chimney(1.6, y0 + 2.6, 3.7, 5.0, 0.52)
        flag((-0.6, (y0 + y1) / 2, 4.4))
        fence([(2.3, 5.2), (3.45, 5.2), (3.45, 0.3)], 0.85)
        dummy(2.85, 3.7)
        dummy(2.75, 1.7)
        solid(2.4, 3.5, 1.4, 5.3)
    elif level == 3:
        x0, x1, y0, y1 = -3.4, 1.9, 1.2, 5.4
        door = Hole(2.65, 1.3, 0, 2.1, True)
        wall("stone", flat(x0, y0), x1 - x0, 2.8, door, [Hole(0.85, 0.5, 1.0, 1.85, True), Hole(4.4, 0.5, 1.0, 1.85, True)], double=True)
        shell(x0, x1, y0, y1, 2.8)
        gable(x0, x1, y0, y1, 2.8, 4.9, "slate")
        dormer(-2.2, y0 + 0.55, 3.25, kind="slate")
        dormer(0.7, y0 + 0.55, 3.25, kind="slate")
        square_tower(1.75, 3.45, 0.9, 2.9, 5.0, STONE, [Hole(0.85, 0.42, 1.5, 2.35, True), Hole(0.85, 0.42, 3.3, 4.1, True)])
        banner(x0 + 1.48, y0 - 0.02, 2.05, 0.42, 1.1)
        banner(x0 + 3.82, y0 - 0.02, 2.05, 0.42, 1.1)
        flag((2.6, 1.9, 5.3), True)
        stairs(x0 + door.centre, y0, 1.4)
        dummy(2.7, 0.35)
        solid(1.75, 3.45, 0.9, 2.9)
        solid(2.4, 3.0, 0.2, 0.6)
    else:
        x0, x1, y0, y1 = -2.2, 2.2, 1.2, 5.6
        door = Hole(2.2, 1.5, 0, 2.3, True)
        wall("stone", flat(x0, y0), x1 - x0, 3.6, door, [Hole(0.55, 0.42, 2.35, 3.1, True), Hole(3.85, 0.42, 2.35, 3.1, True)], double=True)
        shell(x0, x1, y0, y1, 3.6)
        gable(x0, x1, y0 + 0.5, y1, 3.6, 5.5, "blue", over=0.0)
        battlements(x0, x1, y0 - 0.05, y0 + 0.55, 3.6, sides="f")
        shield(0, y0 - 0.12, 3.05, 0.36)
        for s in (-1, 1):
            a, b = (x0 - 1.25, x0 + 0.35) if s < 0 else (x1 - 0.35, x1 + 1.25)
            square_tower(a, b, 0.8, 2.7, 5.3, STONE, [Hole(0.8, 0.42, 1.4, 2.3, True), Hole(0.8, 0.42, 3.4, 4.3, True)])
            solid(a, b, 0.8, 2.7)
            flag(((a + b) / 2, 1.8, 5.6), True)
            banner(s * 1.40, y0 - 0.02, 2.2, 0.42, 1.25)
        stairs(0, y0, 1.6)
    solid(x0, x1, y0, y1)
    facts["doorstep"] = (x0 + door.centre, y0 - 0.7)


def stall_door(at, hole, colour, horse_colour=None, look=1):
    """The lower half of a stable door, with somebody behind it."""
    pile = Pile()
    n = max(round(hole.half * 2 / 0.18), 2)
    for k in range(n):
        a = hole.centre - hole.half + hole.half * 2 * k / n
        pile.block(at, a, 0.02, a + hole.half * 2 / n - 0.01, 1.05, 0.02, vary(colour, 0.15), chamfer=0.012)
    for v in (0.15, 0.92):
        pile.beam(at, hole.centre - hole.half, v, hole.centre + hole.half, v, 0.10, 0.05, WOOD)
    pile.beam(at, hole.centre - hole.half, 0.15, hole.centre + hole.half, 0.92, 0.08, 0.045, WOOD)
    pile.make()
    if horse_colour:
        p = at(hole.centre, 0, 0)
        horse(p.x, p.y - 0.02, 1.0, horse_colour, look)


def stables(level):
    x0, x1, y0, y1 = -3.4, 3.4, 1.2, 5.0
    coats = [(0.20, 0.085, 0.035), (0.42, 0.36, 0.30), (0.07, 0.045, 0.035), (0.30, 0.15, 0.06)]
    stalls = [Hole(u, 1.2, 0, 1.95 if level < 3 else 2.1, level == 3) for u in ((1.0, 2.6, 4.2) if level < 3 else (0.9, 2.35, 4.45, 5.9))]
    dark = (0.05, 0.03, 0.02)
    facts["lit"] = level == 3
    if level == 1:
        planks(flat(x0, y0), x1 - x0, 2.3, [*stalls, Hole(5.85, 0.7, 0.9, 1.6)], (0.24, 0.13, 0.06))
        window(flat(x0, y0), Hole(5.85, 0.7, 0.9, 1.6))
        gable(x0, x1, y0, y1, 2.3, 4.2, "thatch", over=0.34)
    elif level == 2:
        stones(flat(x0, y0), x1 - x0, 1.05, [*stalls], STONE)
        timbered(flat(x0, y0, 1.05), x1 - x0, 1.4, [Hole(h.centre, h.half * 2, -1, 0.9) for h in stalls] + [Hole(5.85, 0.7, 0.2, 0.9)], bays=5, middle=False, braces=False)
        window(flat(x0, y0, 1.05), Hole(5.85, 0.7, 0.2, 0.9))
        gable(x0, x1, y0, y1, 2.45, 4.6, "tile")
        gable_wall(-1.7, 0.1, y0 - 0.02, 2.45, 3.9, "plank", (0.24, 0.13, 0.06))
        gable(-1.7, 0.1, y0 - 0.02, y0 + 2.2, 2.45, 3.95, "tile", "y", over=0.18)
        hay(-0.8, y0 - 0.15, 0.7, 2.55)
    else:
        stones(flat(x0, y0), x1 - x0, 2.75, stalls, STONE_LIGHT)
        gable(x0, x1, y0, y1, 2.75, 4.9, "blue")
        gable_wall(-0.95, 0.95, y0 - 0.1, 2.75, 4.2, "stone", STONE_LIGHT)
        stones(flat(-0.95, y0 - 0.1), 1.9, 2.75, [Hole(0.95, 0.7, 1.35, 2.3, True)], STONE_LIGHT)
        window(flat(-0.95, y0 - 0.1), Hole(0.95, 0.7, 1.35, 2.3, True), stone=STONE)
        gable(-0.95, 0.95, y0 - 0.1, y0 + 2.4, 2.75, 4.25, "blue", "y", over=0.2)
        # A little tower on the ridge.
        middle = (y0 + y1) / 2
        square_tower(-0.5, 0.5, middle - 0.5, middle + 0.5, 5.7, STONE_LIGHT, [Hole(0.5, 0.36, 5.05, 5.5, True)], teeth=False)
        pyramid(-0.5, 0.5, middle - 0.5, middle + 0.5, 5.65, 6.9, "copper")
        flag((-3.1, middle, 4.85))
        vane(0, middle, 6.95)
    for k, hole in enumerate(stalls):
        frame(flat(x0, y0), hole, WOOD if level < 3 else STONE, 0.12, 0.10)
        box((x0 + hole.centre - hole.half, y0 + 0.5, 0), (x0 + hole.centre + hole.half, y0 + 0.55, 2.2), dark)
        stall_door(flat(x0, y0), hole, (0.30, 0.16, 0.07) if level < 3 else BLUE_LIGHT, coats[k] if k != 1 or level == 3 else None, 1 if k % 2 else -1)
    shell(x0, x1, y0, y1, 2.4)
    sign(0.98 if level < 3 else 0.0, y0 - (0 if level < 3 else 0.1), 1.65 if level < 3 else 3.1, "horse")
    hay(2.55, 0.65, 0.95)
    hay(2.75, 0.62, 0.7, 0.42)
    solid(x0, x1, y0, y1)
    solid(2.05, 3.1, 0.35, 0.95)
    box((-3.2, 0.45, 0.12), (-1.9, 0.85, 0.50), WOOD, bevel=0.02)
    box((-3.12, 0.52, 0.40), (-1.98, 0.78, 0.47), (0.05, 0.16, 0.24), glow(0.25))
    solid(-3.2, -1.9, 0.45, 0.85)
    facts["doorstep"] = (0.4, y0 - 0.7)


GOODS = {
    "apples": [(0.55, 0.03, 0.03), (0.62, 0.10, 0.03), (0.35, 0.45, 0.05)],
    "cabbage": [(0.10, 0.32, 0.06), (0.16, 0.42, 0.09)],
    "bread": [(0.50, 0.27, 0.09), (0.60, 0.36, 0.14)],
    "pumpkins": [(0.75, 0.24, 0.03), (0.65, 0.18, 0.02)],
    "cloth": [RED, BLUE_LIGHT, PURPLE_LIGHT, GOLD],
}


def stall(x, y, wide, first, second, goods):
    """A counter with an awning over it."""
    half = wide / 2
    for s in (-1, 1):
        rod((x + s * half, y, 0), (x + s * half, y, 1.95), 0.05, WOOD_LIGHT)
        rod((x + s * half, y + 1.3, 0), (x + s * half, y + 1.3, 2.4), 0.05, WOOD_LIGHT)
    planks(flat(x - half, y + 0.05), wide, 0.72, colour=WOOD_LIGHT)
    box((x - half, y + 0.0, 0.70), (x + half, y + 0.72, 0.78), WOOD_LIGHT)
    n = max(round(wide / 0.55), 2)
    kinds = [goods, "bread" if goods != "bread" else "apples"]
    for k in range(n):
        cx = x - half + wide * (k + 0.5) / n
        colours = GOODS[kinds[k % 2]]
        w = wide / n * 0.42
        box((cx - w, y + 0.06, 0.78), (cx + w, y + 0.62, 0.86), WOOD)
        for _ in range(12):
            size = 0.095 if kinds[k % 2] in ("cabbage", "pumpkins") else 0.07
            ball((cx + random.uniform(-w, w) * 0.8, y + random.uniform(0.12, 0.56), 0.88 + random.uniform(0, 0.08)), size, vary(random.choice(colours), 0.2))
    stripes = max(round(wide / 0.32), 5)

    def awning(u, v):
        return Vector((x + (u - 0.5) * (wide + 0.24), y - 0.42 + 1.78 * v, 1.78 + 0.72 * v - 0.06 * math.sin(math.pi * v)))
    sheet("Awning", awning, lambda u, v: first if int(u * stripes) % 2 == 0 else second, stripes * 6, 12)
    sheet("Edge", lambda u, v: awning(u, 0) - Vector((0, 0.01, v * (0.10 + 0.10 * abs(math.sin(u * math.pi * stripes))))), lambda u, v: GOLD if v > 0.8 else second if int(u * stripes) % 2 == 0 else first, stripes * 12, 5)
    solid(x - half - 0.05, x + half + 0.05, y, y + 1.35)


def market(level):
    if level == 1:
        stall(-1.65, 4.3, 2.3, (0.45, 0.05, 0.04), LINEN, "apples")
        stall(1.55, 4.1, 2.3, BLUE_LIGHT, LINEN, "bread")
        stall(-1.75, 1.2, 2.0, GREEN_LIGHT, LINEN, "cabbage")
        crate(0.95, 1.5, 0, 0.5, 0.15)
        crate(1.55, 1.7, 0, 0.55, -0.2)
        crate(1.2, 1.65, 0.52, 0.42, 0.4)
        for k in range(5):
            ball((2.15 + 0.2 * (k % 3), 1.35 + 0.22 * (k // 3), 0.15), 0.16, vary(GOODS["pumpkins"][k % 2]))
        barrel(2.6, 2.2)
        solid(0.65, 2.85, 1.15, 2.4)
        return
    if level == 2:
        # An open hall on posts.
        x0, x1, y0, y1 = -2.7, 2.7, 3.6, 7.0
        for x in (x0 + 0.1, -0.9, 0.9, x1 - 0.1):
            for y in (y0, y1):
                rod((x, y, 0), (x, y, 2.4), 0.10, WOOD, sides=8)
                rod((x, y, 0), (x, y, 0.22), 0.16, STONE_LIGHT, sides=8)
        for a, b in ((x0 + 0.1, -0.9), (-0.9, 0.9), (0.9, x1 - 0.1)):
            for s, e in ((a, a + 0.5), (b, b - 0.5)):
                rod((s, y0, 1.75), (e, y0, 2.3), 0.055, WOOD, sides=6)
        rod((x0, y0, 2.36), (x1, y0, 2.36), 0.10, WOOD, sides=6)
        gable(x0, x1, y0, y1, 2.42, 4.5, "tile", over=0.32)
        gable_wall(-0.95, 0.95, y0 - 0.02, 2.42, 3.8, "timber")
        gable(-0.95, 0.95, y0 - 0.02, y0 + 2.2, 2.42, 3.85, "tile", "y", over=0.2)
        for k in range(4):
            crate(-2.1 + k * 0.62, 5.2 + 0.2 * (k % 2), 0, 0.52, 0.1 * k)
        barrel(1.4, 5.2)
        barrel(2.0, 5.4)
        for k in range(3):
            sack(0.3 + k * 0.4, 4.8)
        solid(x0, x1, 3.45, y1)
        stall(-1.85, 1.0, 2.1, (0.45, 0.05, 0.04), LINEN, "apples")
        stall(1.85, 1.0, 2.1, GREEN_LIGHT, LINEN, "cabbage")
        return
    x0, x1, y0, y1 = -2.9, 2.9, 3.4, 7.2
    arches = [Hole(u, 1.15, 0, 2.1, True) for u in (0.85, 2.9 - 0.02, 4.95)]
    at = flat(x0, y0)
    stones(at, x1 - x0, 2.6, arches, STONE_LIGHT)
    for hole in arches:
        frame(at, hole, STONE, 0.14, 0.12)
        box((x0 + hole.centre - 0.6, y0 + 0.9, 0), (x0 + hole.centre + 0.6, y0 + 0.95, 2.2), (0.06, 0.04, 0.03))
        crate(x0 + hole.centre - 0.25, y0 + 0.5, 0, 0.45, 0.2)
        sack(x0 + hole.centre + 0.30, y0 + 0.45)
        light((x0 + hole.centre, y0 + 0.35, 1.7), 8)
    shell(x0, x1, y0, y1, 4.2)
    up = flat(x0, y0 - 0.12, 2.6)
    openings = [Hole(u, 0.6, 0.45, 1.25) for u in (0.6, 1.6, 4.2, 5.2)]
    timbered(up, x1 - x0, 1.6, openings, PLASTER_LIGHT, bays=6)
    for hole in openings:
        window(up, hole, flowers=True)
    gable(x0, x1, y0 - 0.1, y1, 4.2, 6.1, "blue", over=0.3)
    with moved(0, y0 - 0.22, 2.6):
        stones(flat(-0.75, 0), 1.5, 3.6, colour=STONE_LIGHT)
        box((-0.73, 0.1, 0), (0.73, 1.5, 3.6), STONE_DARK)
        pyramid(-0.75, 0.75, 0, 1.5, 3.55, 5.2, "blue")
        # The clock.
        rod((0, -0.08, 2.65), (0, -0.14, 2.65), 0.46, GOLD, gold(), sides=28)
        rod((0, -0.14, 2.65), (0, -0.17, 2.65), 0.38, (0.80, 0.74, 0.60), sides=28)
        rod((0, -0.19, 2.65), (0, -0.19, 2.93), 0.022, DARK)
        rod((0, -0.19, 2.65), (0.18, -0.19, 2.58), 0.022, DARK)
    solid(x0, x1, y0, y1)
    stall(-1.9, 0.9, 2.1, BLUE_LIGHT, LINEN, "cloth")
    stall(1.9, 0.9, 2.1, (0.45, 0.05, 0.04), LINEN, "pumpkins")
    # Lanterns on a rope between the stalls.
    def rope(x):
        return Vector((x, 1.0, 2.35 + 0.35 * (x / 0.85) ** 2))
    for s in (-1, 1):
        rod((s * 0.85, 1.0, 1.7), (s * 0.85, 1.0, 2.75), 0.05, WOOD_LIGHT)
    for k in range(10):
        rod(rope(-0.85 + k * 0.17), rope(-0.68 + k * 0.17), 0.018, ROPE)
    for x in (-0.5, 0, 0.5):
        with moved(*rope(x), size=1.5):
            lantern((0, 0, 0))
        shine(rope(x) - Vector((0, 0.1, 0.37)), wide=1.5, colour=LAMPLIGHT, day=0.25)


def house(level, other=False):
    if level == 1:
        x0, x1, y1 = (-2.0, 2.0, 3.7) if not other else (-1.75, 1.75, 4.1)
        if not other:
            door = Hole(1.1, 0.9, 0, 1.85)
            wall("timber", flat(x0, 0), x1 - x0, 2.05, door, [Hole(2.85, 0.75, 0.75, 1.5)], bays=4, flowers=True)
            gable(x0, x1, 0, y1, 2.05, 4.0, "thatch", over=0.32)
            chimney(1.35, 2.35, 3.2, 4.7, 0.5)
            barrel(1.75, -0.32, 0.65, 0.23)
        else:
            door = Hole(1.75, 0.95, 0, 1.85)
            wall("timber", flat(x0, 0), x1 - x0, 2.05, door, [Hole(0.6, 0.55, 0.8, 1.5), Hole(2.9, 0.55, 0.8, 1.5)], bays=4, colour=PLASTER_LIGHT, shutters=(0.10, 0.22, 0.30))
            gable_wall(x0, x1, 0, 2.05, 3.95, "timber", PLASTER_LIGHT)
            window(flat(x0, 0), Hole(1.75, 0.5, 2.5, 3.05))
            gable(x0, x1, 0, y1, 2.05, 4.0, "thatch", "y", over=0.34)
            chimney(-1.0, 2.6, 2.8, 4.4, 0.48)
            for k in range(5):
                rod((1.35 + 0.16 * (k % 3), -0.30, 0.09 + 0.15 * (k // 3)), (1.35 + 0.16 * (k % 3), 0, 0.09 + 0.15 * (k // 3)), 0.078, WOOD_LIGHT if k % 2 else WOOD, sides=9)
        shell(x0, x1, 0, y1, 2.05)
        solid(x0, x1, 0, y1)
        return
    if level == 2:
        x0, x1, y1 = -2.1, 2.1, 4.0
        door = Hole(1.15 if not other else 3.05, 0.95, 0, 1.95)
        ground_windows = [Hole(2.95 if not other else 1.15, 0.85, 0.75, 1.6)]
        wall("stone" if not other else "timber", flat(x0, 0), x1 - x0, 2.25, door, ground_windows, bays=4, flowers=True)
        shell(x0, x1, 0, y1, 4.0)
        up = flat(x0 - 0.12, -0.2, 2.25)
        openings = [Hole(k, 0.6, 0.5, 1.25) for k in (0.95, 2.22, 3.5)]
        timbered(up, x1 - x0 + 0.24, 1.75, openings, PLASTER if not other else (0.52, 0.30, 0.18), bays=4)
        for hole in openings:
            window(up, hole, shutters=None if not other else (0.10, 0.20, 0.10))
        if not other:
            gable(x0, x1, -0.15, y1, 4.0, 5.9, "tile")
            dormer(0, 0.5, 4.45, kind="tile")
            chimney(1.4, 2.4, 5.0, 6.4, 0.5)
        else:
            gable_wall(x0 - 0.12, x1 + 0.12, -0.2, 4.0, 5.9, "timber", (0.52, 0.30, 0.18))
            window(flat(x0, -0.2), Hole(2.1, 0.55, 4.45, 5.05))
            gable(x0 - 0.1, x1 + 0.1, -0.18, y1, 4.0, 5.95, "shingle", "y", over=0.28)
            chimney(-1.2, 2.6, 4.6, 6.0, 0.5)
        lantern((x0 + door.centre + 0.72, -0.12, 1.75))
        barrel(-1.9 if other else 1.85, -0.35, 0.65, 0.23)
        solid(x0, x1, 0, y1)
        return
    x0, x1, y1 = -2.25, 2.25, 4.2
    facts["lit"] = True
    door = Hole(2.25 if not other else 1.2, 1.05, 0, 2.1, True)
    windows = [Hole(0.8, 0.6, 0.85, 1.7, True), Hole(3.7, 0.6, 0.85, 1.7, True)] if not other else [Hole(2.65, 0.6, 0.85, 1.7, True), Hole(3.7, 0.6, 0.85, 1.7, True)]
    tint = STONE_LIGHT if not other else (0.40, 0.29, 0.22)
    wall("stone", flat(x0, 0), x1 - x0, 2.4, door, windows, tint, stone=STONE if not other else STONE_LIGHT, flowers=True)
    shell(x0, x1, 0, y1, 4.4)
    up = flat(x0 - 0.08, -0.15, 2.4)
    openings = [Hole(k, 0.62, 0.5, 1.4) for k in (0.85, 2.33, 3.8)]
    timbered(up, x1 - x0 + 0.16, 1.95, openings, PLASTER_LIGHT, bays=5)
    for hole in openings:
        window(up, hole, flowers=not other)
    if not other:
        gable(x0, x1, -0.12, y1, 4.35, 6.3, "slate")
        for x in (-1.2, 1.2):
            dormer(x, 0.5, 4.8, kind="slate")
        chimney(-1.75, 2.7, 5.4, 6.9, 0.52)
        chimney(1.75, 2.7, 5.4, 6.9, 0.52)
    else:
        gable_wall(-2.33, 0.1, -0.15, 4.35, 5.85, "timber", PLASTER_LIGHT)
        gable(x0, x1, -0.1, y1, 4.35, 6.35, "blue")
        gable(-2.25, 0.05, -0.22, 2.6, 4.45, 5.95, "blue", "y", over=0.22)
        window(flat(-2.33, -0.15), Hole(1.22, 0.5, 4.6, 5.15))
        dormer(1.25, 0.7, 4.85, kind="blue")
        chimney(1.7, 2.8, 5.5, 6.9, 0.52)
    vane(0 if not other else 0.25, y1 / 2, 6.45)
    stairs(x0 + door.centre, 0, 1.15)
    solid(x0, x1, 0, y1)


# ------------------------------------------------------------------------------------------------------- the main building

def throne(x, y, size=1.0):
    """It looks at the door. The steps in front of it are a part of it."""
    with moved(x, y, 0.0, size):
        box((-1.05, -1.15, 0), (1.05, 0.0, 0.10), STONE_LIGHT, bevel=0.02)
        box((-0.80, -0.90, 0.10), (0.80, 0.0, 0.20), STONE_LIGHT, bevel=0.02)
        sheet("Runner", lambda u, v: Vector(((u - 0.5) * 0.7, -1.17 + v * 0.7, 0.115 + (0.10 if v > 0.37 else 0))), lambda u, v: GOLD if min(u, 1 - u) < 0.12 else RED, 20, 20)
        box((-0.42, -0.62, 0.20), (0.42, 0.0, 0.62), WOOD, bevel=0.02)
        box((-0.34, -0.60, 0.62), (0.34, -0.08, 0.70), RED, cloth(), bevel=0.03)
        box((-0.42, -0.10, 0.20), (0.42, 0.02, 1.75), WOOD, bevel=0.02)
        box((-0.30, -0.13, 0.78), (0.30, -0.09, 1.55), RED, cloth())
        for s in (-1, 1):
            box((s * 0.42 - 0.07, -0.62, 0.62), (s * 0.42 + 0.07, -0.02, 0.88), WOOD_LIGHT, bevel=0.02)
            ball((s * 0.42, -0.60, 0.92), 0.075, GOLD, gold())
            ball((s * 0.42, -0.04, 1.84), 0.085, GOLD, gold())
        shield(0, -0.12, 1.86, 0.2)
    solid(x - 0.5 * size, x + 0.5 * size, y - 0.65 * size, y)


def map_table(x, y, wide=1.5, deep=0.85):
    table(x - wide / 2, x + wide / 2, y - deep / 2, y + deep / 2)
    sheet("Map", lambda u, v: Vector((x + (u - 0.5) * wide * 0.72, y + (v - 0.5) * deep * 0.72, 0.785 + 0.012 * math.sin(u * 9))),
          lambda u, v: (0.05, 0.14, 0.26) if abs(v - 0.45 - 0.16 * math.sin(u * 5)) < 0.05 else (0.10, 0.17, 0.05) if (u - 0.75) ** 2 + (v - 0.75) ** 2 < 0.03 else (0.58, 0.43, 0.22), 40, 30)
    for u, v, c in ((-0.2, 0.1, RED), (0.05, -0.12, BLUE_LIGHT), (0.22, 0.14, RED)):
        rod((x + u * wide, y + v * deep, 0.78), (x + u * wide, y + v * deep, 0.90), 0.03, c, end=0.012)
    rod((x + wide * 0.42, y + deep * 0.3, 0.75), (x + wide * 0.42, y + deep * 0.3, 0.93), 0.035, LINEN)
    ball((x + wide * 0.42, y + deep * 0.3, 0.97), 0.03, (1.0, 0.62, 0.18), glow(2.0), 1.6)


def chest(x, y):
    box((x - 0.36, y - 0.42, 0), (x + 0.36, y, 0.34), WOOD, bevel=0.02)
    box((x - 0.38, y - 0.44, 0.34), (x + 0.38, y + 0.01, 0.50), WOOD_LIGHT, bevel=0.05)
    for s in (-0.24, 0.24):
        box((x + s - 0.035, y - 0.455, 0), (x + s + 0.035, y + 0.015, 0.515), GOLD, gold())
    box((x - 0.05, y - 0.47, 0.27), (x + 0.05, y - 0.44, 0.40), GOLD, gold())
    solid(x - 0.4, x + 0.4, y - 0.45, y)


def fire_bowl(x, y):
    """A bowl of iron with glowing coals on three legs."""
    for a in (0.5, 2.6, 4.7):
        rod((x + math.cos(a) * 0.24, y + math.sin(a) * 0.24, 0), (x + math.cos(a) * 0.10, y + math.sin(a) * 0.10, 0.62), 0.025, IRON)
    rod((x, y, 0.55), (x, y, 0.80), 0.13, IRON, metal(), end=0.30, sides=16)
    for _ in range(16):
        ball((x + random.uniform(-0.2, 0.2), y + random.uniform(-0.2, 0.2), 0.82), random.uniform(0.05, 0.085), random.choice([EMBER, EMBER, (1.0, 0.45, 0.07)]), glow(1.7))
    light((x, y - 0.1, 1.25), 16, (1.0, 0.45, 0.14))
    solid(x - 0.25, x + 0.25, y - 0.2, y + 0.2)


def fireplace(x, y, wide=1.5):
    """Open, against the back wall at y, right under its chimney."""
    deep = 0.55
    hole = Hole(wide / 2, wide * 0.62, 0.0, 0.95, True)
    box((x - wide / 2 + 0.02, y - deep + 0.2, 0), (x + wide / 2 - 0.02, y, 1.35), STONE_DARK)
    stones(flat(x - wide / 2, y - deep), wide, 1.4, [hole], STONE_LIGHT, size=(0.32, 0.20))
    box((x - wide / 2 - 0.08, y - deep - 0.10, 1.40), (x + wide / 2 + 0.08, y, 1.52), WOOD, bevel=0.02)
    box((x - wide * 0.45, y - 0.42, 1.52), (x + wide * 0.45, y, 2.3), STONE)
    for k in range(3):
        rod((x - 0.30 + 0.08 * k, y - deep + 0.08, 0.10 + 0.07 * k), (x + 0.30 - 0.08 * k, y - deep + 0.14, 0.12 + 0.07 * k), 0.06, WOOD)
    for _ in range(18):
        ball((x + random.uniform(-0.3, 0.3), y - deep + 0.10, random.uniform(0.12, 0.42)), random.uniform(0.05, 0.10), random.choice([EMBER, (1.0, 0.42, 0.06), (1.0, 0.62, 0.12)]), glow(1.8), 1.5)
    light((x, y - deep - 0.3, 0.7), 26, (1.0, 0.42, 0.12))
    solid(x - wide / 2, x + wide / 2, y - deep, y)


def inside_round_tent(cx, cy, radius, door_wide, tall, sides=16, first=LINEN, second=BLUE_LIGHT, rim=BLUE):
    """Trodden ground, the cloth of the back wall in stripes, and a roll of cloth where the front was."""
    half = math.asin(door_wide / 2 / radius)

    def around(a, r, z):
        return Vector((cx + math.cos(a) * r, cy + math.sin(a) * r, z))

    def stripe(a):
        return first if int(a / math.tau * sides + 0.5) % 2 == 0 else second
    sheet("Ground", lambda u, v: around(u * math.tau, radius * v, 0.015), lambda u, v: vary((0.15, 0.115, 0.05), 0.10), 60, 16)
    sheet("Back", lambda u, v: around(-0.12 + u * (math.pi + 0.24), radius - 0.10 + 0.03 * math.cos(u * math.pi * sides), v * tall),
          lambda u, v: GOLD if 0.90 < v < 0.95 else tuple(c * (0.50 + 0.25 * v) for c in stripe(-0.12 + u * (math.pi + 0.24))), 160, 16)
    n = 40
    for k in range(n):
        a0, a1 = (-math.pi / 2 + half + (math.tau - 2 * half) * (k + d) / n for d in (0, 1.05))
        z = 0.10 if math.sin((a0 + a1) / 2) < -0.05 else tall
        rod(around(a0, radius - 0.06, z), around(a1, radius - 0.06, z), 0.075, stripe((a0 + a1) / 2) if z < 1 else rim, cloth())
    for a in (0.0, math.pi):
        rod(around(a, radius - 0.08, 0), around(a, radius - 0.08, tall), 0.05, WOOD_LIGHT)


def duke_inside(level, x0, x1, y0, y1, door):
    """The hall of whoever rules here. There is room in it for a family and their guests."""
    with part("inside"):
        if level == 1:
            inside_round_tent(0, 2.05, 2.0, 1.2, 1.9)
            back = 3.72
            rug(0, 1.55, 1.5, 2.0, RED)
            map_table(0, 2.75, 1.35, 0.75)
            # A camp bed and what a commander owns.
            box((-1.55, 1.75, 0.10), (-0.95, 3.05, 0.34), WOOD_LIGHT, bevel=0.02)
            box((-1.52, 1.78, 0.34), (-0.98, 2.65, 0.44), BLUE_LIGHT, cloth(), bevel=0.04)
            box((-1.48, 2.70, 0.34), (-1.02, 3.0, 0.47), LINEN, cloth(), bevel=0.05)
            solid(-1.6, -0.92, 1.7, 3.1)
            chest(1.2, 3.05)
            rod((0.78, back - 0.1, 0), (0.78, back - 0.1, 1.85), 0.03, WOOD_LIGHT)
            banner(0, back + 0.05, 1.8, 0.6, 1.05)
            spear(-0.62, back - 0.05, 0.0, 1.7, 0.05)
            light((0, 1.8, 1.9), 40)
            return
        tall = 2.3 if level == 2 else 2.9
        inside_room(x0, x1, y0, y1, door, STYLES[level], tall)
        back = y1 - 0.24
        middle = (x0 + x1) / 2
        rug(middle, y0 + 1.45, 1.15, 2.7, RED)
        throne(middle, back - 0.05, 1.0 if level == 2 else 1.12)
        for s in (-1, 1):
            banner(middle + s * 1.12, back - 0.02, tall - 0.15, 0.5, 1.45)
        if level == 2:
            fireplace(2.6, back)
            chest(-2.75, back - 0.05)
            round_shield(-2.0, back - 0.02, 1.6, 0.28, BLUE_LIGHT)
            round_shield(-2.75, back - 0.02, 1.6, 0.28, RED)
        else:
            for s in (-1, 1):
                fire_bowl(middle + s * 1.75, back - 0.7)
                shelf(middle + s * 2.2 - 0.45, middle + s * 2.2 + 0.45, back, fill="books") if level == 3 else round_shield(middle + s * 1.85, back - 0.02, 1.95, 0.28, GOLD)
        # The table of the council on one side, benches for everybody else on the other.
        map_table(x0 + 1.55, y0 + 2.35, 1.5, 0.9)
        for y in (1.85, 2.55):
            box((x1 - 2.2, y0 + y, 0.30), (x1 - 0.95, y0 + y + 0.26, 0.38), WOOD_LIGHT, bevel=0.02)
            for x in (x1 - 2.1, x1 - 1.05):
                box((x - 0.05, y0 + y + 0.03, 0), (x + 0.05, y0 + y + 0.23, 0.30), WOOD)
            solid(x1 - 2.2, x1 - 0.95, y0 + y, y0 + y + 0.26)
        light((middle, y0 + 2.0, 2.4), 60)


def main_building(level):
    if level == 1:
        tents.pavilion()
        facts["flags"].append({"at": (0, 2.05, 5.40), "big": True})
        # Its curtains hang open in peace.
        for obj in bpy.context.scene.objects:
            if obj.name.startswith("Curtain"):
                obj["part"] = "open"
        with part("closed"):
            sheet("Shut", lambda u, v: Vector(((u - 0.5) * 1.7, 0.10 - 0.05 * math.sin(u * 34) * (1.1 - v), v * 1.9)),
                  lambda u, v: GOLD if abs(u - 0.5) < 0.03 or 0.42 < v < 0.47 else LINEN if v > 0.05 else CREAM_DARK, 70, 24)
        duke_inside(1, -2, 2, 0, 4, None)
        facts["glimpse"] = True
        round_room(0, 2.05, 2.0, 1.2, (0, 2.05), 0.14)
        return
    if level == 2:
        # A long hall with a tall entrance.
        x0, x1, y0, y1 = -3.5, 3.5, 0.45, 5.0
        openings = [Hole(k, 0.62, 0.8, 1.6) for k in (0.62, 1.5, 5.5, 6.38)]
        stones(flat(x0, y0), x1 - x0, 0.5, [Hole(3.5, 2.2, -1, 1)], STONE)
        timbered(flat(x0, y0, 0.45), x1 - x0, 2.0, [Hole(h.centre, 0.62, 0.35, 1.15) for h in openings], bays=7)
        for h in openings:
            window(flat(x0, y0, 0.45), Hole(h.centre, 0.62, 0.35, 1.15))
        shell(x0, x1, y0, y1, 2.45)
        gable(x0, x1, y0, y1, 2.45, 4.9, "shingle", over=0.36)
        a, b = -1.55, 1.55
        door = Hole(1.55, 1.35, 0, 2.15, True)
        wall("timber", flat(a, 0), b - a, 2.7, door, [], bays=3, double=True, wood=(0.13, 0.06, 0.03))
        gable_wall(a, b, 0, 2.7, 5.0, "timber", wood=(0.13, 0.06, 0.03))
        gable(a, b, 0, 3.0, 2.7, 5.1, "shingle", "y", over=0.36)
        # Crossed beams over the entrance.
        for s in (-1, 1):
            edge_board((s * 0.35, -0.42, 5.75), (-s * 0.18, -0.42, 4.95), (0.13, 0.06, 0.03), 0.09)
        shield(0, -0.10, 3.35, 0.36)
        for s in (-1, 1):
            banner(s * 1.17, -0.05, 2.6, 0.42, 1.25)
            chimney(s * 2.6, 4.4, 3.0, 5.5, 0.56, smoke=s > 0)
            dormer(s * 2.55, y0 + 0.55, 2.95)
        rug(0, -0.55, 0.95, 0.9, RED)
        stairs(0, 0.0, 1.7, 1)
        flag((0, 1.4, 5.0), True)
        hall = Hole(3.5, 1.35, 0, 2.15)
        duke_inside(2, x0, x1, y0, y1, hall)
        with part("inside"):
            planks(ground(-0.68, 0.0), 1.36, 0.5, colour=WOOD_LIGHT, upright=False, board=0.24, out=0.02)
        room(x0, x1, y0, y1, hall, (0.95, 3.0))
        # The door itself is at the front of the entrance.
        facts["door"] = (-0.675, 0.675, 0, 0.24)
        for s in (-1, 1):
            solid(*sorted((s * 0.70, s * b)), 0, y0 + 0.1)
        return
    if level == 3:
        # A keep of stone with corners that stand out.
        x0, x1, y0, y1 = -3.3, 3.3, 0.45, 5.0
        narrow = [Hole(k, 0.44, 3.0, 3.9, True) for k in (1.75, 3.3, 4.85)]
        door = Hole(3.3, 1.6, 0, 2.35, True)
        wall("stone", flat(x0, y0), x1 - x0, 4.6, door, narrow, double=True)
        shell(x0, x1, y0, y1, 4.6)
        stones(ground(x0, y0, 4.55), x1 - x0, y1 - y0, colour=STONE_DARK, size=(0.6, 0.6), depth=0.03)
        battlements(x0, x1, y0 - 0.05, y1, 4.6, sides="fb")
        for a in (x0 - 0.45, x1 - 0.95):
            square_tower(a, a + 1.4, 0.1, 1.6, 5.5, STONE, [Hole(0.7, 0.36, 1.5, 2.3, True), Hole(0.7, 0.36, 3.6, 4.4, True)])
            square_tower(a, a + 1.4, y1 - 1.3, y1 + 0.1, 5.5, STONE)
            flag((a + 0.7, 0.85, 5.9))
            solid(a, a + 1.4, 0.1, 1.6)
        # The house of the duke on top.
        with moved(0, 2.2, 4.55):
            timbered(flat(-1.5, 0), 3.0, 1.2, [Hole(k, 0.5, 0.35, 0.95) for k in (0.6, 1.5, 2.4)], PLASTER_LIGHT, bays=3, middle=False, braces=False)
            for k in (0.6, 1.5, 2.4):
                window(flat(-1.5, 0), Hole(k, 0.5, 0.35, 0.95))
            gable(-1.5, 1.5, 0, 2.2, 1.2, 2.6, "blue", over=0.22)
        facts["flags"].append({"at": (0, 3.3, 8.25), "big": True})
        rod((0, 3.3, 7.0), (0, 3.3, 8.3), 0.03, WOOD_LIGHT)
        ball((0, 3.3, 8.32), 0.055, GOLD, gold())
        for s in (-1, 1):
            banner(s * 1.6, y0 - 0.03, 2.75, 0.55, 1.6)
        stairs(0, y0, 1.9, 3)
        rug(0, y0 - 0.95, 1.0, 0.7, RED)
        duke_inside(3, x0, x1, y0, y1, door)
        with part("inside"):
            for a in (x0, x1 - 0.95):
                box((a - 0.015, y0 - 0.015, 0), (a + 0.965, 1.6, 0.34), vary(STONE, 0.08))
        room(x0, x1, y0, y1, door, (1.0, 3.0))
        return
    # A castle: round towers around a great keep.
    x0, x1, y0, y1 = -3.4, 3.4, 0.7, 5.4
    facts["lit"] = True
    for s in (-1, 1):
        round_tower(s * 3.25, y1 - 0.5, 0.95, 5.6, STONE_LIGHT)
        cone(s * 3.25, y1 - 0.5, 1.2, 5.5, 7.8, "blue", bell=0.14)
        gold_top(s * 3.25, y1 - 0.5, 7.8)
    # The keep.
    k0, k1 = -1.75, 1.75
    with moved(0, 2.3, 0):
        stones(flat(k0, 0, 3.4), k1 - k0, 3.3, [Hole(u, 0.42, 0.9, 1.8, True) for u in (0.6, 1.75, 2.9)] + [Hole(u, 0.42, 2.2, 2.95, True) for u in (1.15, 2.35)], STONE_LIGHT)
        for u in (0.6, 1.75, 2.9):
            window(flat(k0, 0, 3.4), Hole(u, 0.42, 0.9, 1.8, True), stone=STONE)
        for u in (1.15, 2.35):
            window(flat(k0, 0, 3.4), Hole(u, 0.42, 2.2, 2.95, True), stone=STONE)
        box((k0 + 0.02, 0.1, 3.4), (k1 - 0.02, 2.8, 6.7), STONE_DARK)
        battlements(k0 - 0.08, k1 + 0.08, -0.08, 2.9, 6.7, STONE_LIGHT, tall=0.32)
        pyramid(k0 + 0.35, k1 - 0.35, 0.4, 2.45, 6.75, 8.7, "blue", over=0.1)
        for s in (-1, 1):
            with moved(s * 1.75, 0.05):
                rod((0, 0, 4.9), (0, 0, 5.6), 0.12, STONE_DARK, end=0.46)
                round_tower(0, 0, 0.46, 7.3, STONE_LIGHT, [Hole(math.pi * 0.23, 0.22, 0.8, 1.35, True)], z0=5.6, core=0.84)
                cone(0, 0, 0.64, 7.25, 8.7, "blue", bell=0.12)
                gold_top(0, 0, 8.7, 0.24, 0.4)
    # The front, with its gate between two towers.
    stones(flat(x0, y0), x1 - x0, 3.6, [Hole(3.4, 1.7, -1, 2.4)], STONE_LIGHT)
    shell(x0, x1, y0, y1, 3.6)
    stones(ground(x0, y0, 3.55), x1 - x0, 1.7, colour=STONE, size=(0.6, 0.6), depth=0.03)
    # The roof of the hall, between the keep and the towers.
    box((x0, y0 + 1.6, 3.35), (x1, y1, 3.5), STONE_DARK)
    battlements(x0, x1, y0 - 0.06, y1, 3.6, STONE_LIGHT, sides="f")
    door = Hole(1.15, 1.5, 0, 2.3, True)
    wall("stone", flat(-1.15, 0.1), 2.3, 4.4, door, [Hole(0.55, 0.32, 3.1, 3.75, True), Hole(1.75, 0.32, 3.1, 3.75, True)], STONE_LIGHT, stone=STONE, double=True)
    box((-1.13, 0.3, 2.4), (1.13, 1.5, 4.4), STONE_DARK)
    stones(ground(-1.15, 0.1, 4.38), 2.3, 1.4, colour=STONE, size=(0.5, 0.5), depth=0.03)
    battlements(-1.22, 1.22, 0.04, 1.5, 4.4, STONE_LIGHT)
    shield(0, 0.0, 2.95, 0.30)
    for s in (-1, 1):
        round_tower(s * 3.25, 1.0, 1.0, 4.9, STONE_LIGHT, [Hole(math.pi * 0.5, 0.36, 1.5, 2.4, True), Hole(math.pi * 0.5, 0.36, 3.4, 4.2, True)], stone=STONE, core=0.9)
        cone(s * 3.25, 1.0, 1.26, 4.8, 7.2, "blue", bell=0.14)
        gold_top(s * 3.25, 1.0, 7.2)
        banner(s * 1.85, y0 - 0.04, 3.4, 0.5, 1.5)
        solid_round(s * 3.25, 1.0, 1.0)
        facts["flags"].append({"at": (s * 3.25, 1.0, 8.1), "big": False})
        rod((s * 3.25, 1.0, 7.2), (s * 3.25, 1.0, 8.15), 0.028, WOOD_LIGHT)
    facts["flags"].append({"at": (0, 3.72, 9.9), "big": True})
    rod((0, 3.72, 8.7), (0, 3.72, 9.95), 0.032, WOOD_LIGHT)
    gold_top(0, 3.72, 8.75, 0.45, 0.55)
    stairs(0, 0.1, 1.8, 2)
    rug(0, -0.75, 1.1, 0.9, RED)
    hall = Hole(3.4, 1.5, 0, 2.3)
    duke_inside(4, x0, x1, y0, y1, hall)
    with part("inside"):
        stones(ground(-0.75, 0.1), 1.5, 0.65, colour=STONE_LIGHT, size=(0.5, 0.33), depth=0.02, spread=0.12)
        for s in (-1, 1):
            rod((s * 3.25, 1.0, 0), (s * 3.25, 1.0, 0.36), 1.0, STONE, sides=28)
            rod((s * 3.25, y1 - 0.5, 0), (s * 3.25, y1 - 0.5, 0.36), 0.95, STONE, sides=28)
    room(x0, x1, y0, y1, hall, (1.0, 3.3))
    facts["door"] = (-0.75, 0.75, 0.1, 0.34)
    for s in (-1, 1):
        solid(*sorted((s * 0.78, s * 1.15)), 0.1, y0 + 0.1)
        solid_round(s * 3.25, y1 - 0.5, 0.95)


# ------------------------------------------------------------------------------------------------- walls and watchtowers

TOWERS = {1: 3.0, 2: 3.7, 3: 4.6}  # How high the platform is.


def watchtower(level):
    """The archers and the player stand on top, so its front edge is a part of its own that hides their feet."""
    half, deep, high = 1.6, 3.2, TOWERS[level]
    if level == 1:
        for x in (-1.35, 1.35):
            for y in (0.12, deep - 0.12):
                rod((x * 1.08, y, 0), (x, y, high + 0.1), 0.115, WOOD, sides=8)
        for z0, z1 in ((0.2, high / 2), (high / 2, high - 0.15)):
            for s in (-1, 1):
                rod((-s * 1.38, 0.05, z0), (s * 1.38, 0.05, z1), 0.055, WOOD_LIGHT, sides=6)
            rod((-1.42, 0.08, z1), (1.42, 0.08, z1), 0.07, WOOD, sides=6)
            rod((-1.42, deep - 0.1, z1), (1.42, deep - 0.1, z1), 0.07, WOOD, sides=6)
        planks(ground(-half, 0, high), half * 2, deep, colour=WOOD_LIGHT, upright=False, board=0.24, out=0.04)
        box((-half, 0.0, high - 0.16), (half, 0.14, high), WOOD)
        # A ladder.
        for s in (-1, 1):
            rod((s * 0.30, -0.42, 0), (s * 0.27, -0.02, high + 0.55), 0.045, WOOD_LIGHT, sides=6)
        for k in range(round(high / 0.3)):
            z = 0.25 + k * 0.3
            rod((-0.30, -0.42 + 0.36 * z / high, z), (0.30, -0.42 + 0.36 * z / high, z), 0.032, WOOD_LIGHT, sides=6)
        planks(flat(-half, deep, high), half * 2, 0.75, colour=WOOD_LIGHT, ragged=0.10)
        for s in (-1, 1):
            planks(lambda u, v, out, s=s: Vector((s * half + out, u, high + v)), deep, 0.75, colour=WOOD_LIGHT, ragged=0.10)
        with part("front"):
            planks(flat(-half, 0, high), half * 2, 0.72, [Hole(half, 0.62, 0, 0.9)], WOOD_LIGHT, ragged=0.10)
            rod((-half, -0.05, high + 0.62), (-0.33, -0.05, high + 0.62), 0.05, WOOD, sides=6)
            rod((0.33, -0.05, high + 0.62), (half, -0.05, high + 0.62), 0.05, WOOD, sides=6)
        flag((-half + 0.1, deep - 0.1, high + 0.6))
        solid(-half, half, 0, 0.3)
    else:
        colour = STONE if level == 2 else STONE_LIGHT
        out = 0.0 if level == 2 else 0.14
        door = Hole(half, 0.95, 0, 1.9, True)
        slits = [Hole(half, 0.26, 2.45, 3.1, True)] if level == 2 else [Hole(half, 0.30, 2.75, 3.55, True)]
        body = half - out
        wall("stone", flat(-half + out, 0), body * 2, high, Hole(door.centre - out, door.half * 2, 0, door.high, True), [Hole(h.centre - out, h.half * 2, h.low, h.high, True) for h in slits], colour, stone=STONE_LIGHT if level == 2 else STONE)
        shell(-half + out, half - out, 0, deep, high)
        if level == 3:
            box((-half, -0.14, high - 0.35), (half, deep, high - 0.02), vary(STONE), bevel=0.02)
            for k in range(7):
                box((-half + 0.10 + k * 0.48, -0.13, high - 0.62), (-half + 0.30 + k * 0.48, 0.05, high - 0.35), STONE)
            for s in (-1, 1):
                banner(s * 0.88, -0.02, high - 0.70, 0.46, 1.5)
        stones(ground(-half, 0, high - 0.02), half * 2, deep, colour=tuple(c * 0.85 for c in colour), size=(0.5, 0.5), depth=0.03)
        # The hatch that leads down.
        planks(ground(-0.42, 2.0, high + 0.05), 0.84, 0.72, colour=WOOD_LIGHT, board=0.14, out=0.04)
        for x in (-0.44, 0.36):
            box((x, 1.96, high), (x + 0.08, 2.76, high + 0.10), WOOD)
        for y in (1.96, 2.68):
            box((-0.44, y, high), (0.44, y + 0.08, high + 0.10), WOOD)
        front = -0.14 if level == 3 else -0.05
        battlements(-half, half, front, deep, high, colour, tall=0.40, sides="blr")
        with part("front"):
            battlements(-half, half, front, deep, high, colour, tall=0.40, sides="f")
        flag((-half + 0.15, deep - 0.15, high + 0.5), level == 3)
        torch(0.78, -0.1, 1.75) if level == 2 else None
        if level == 3:
            # A bowl on a post in the corner, for a fire at night.
            x, y = half - 0.15, deep - 0.15
            rod((x, y, high + 0.4), (x, y, high + 1.0), 0.04, IRON)
            rod((x, y, high + 0.95), (x, y, high + 1.2), 0.10, IRON, metal(), end=0.27, sides=16)
            for k in range(9):
                ball((x + math.cos(k * 2.4) * 0.05 * k ** 0.5, y + math.sin(k * 2.4) * 0.05 * k ** 0.5, high + 1.2), 0.06, WOOD)
            shine((x, y, high + 1.22), "FireBowl")
        stairs(0, 0, 1.1, 1)
    facts["platform"] = (-half + 0.30, half - 0.30, 0.42, deep - 0.40, high)
    facts["tower"] = (-half, half, 0, deep, high)
    facts["hatch"] = (-0.30, 0.30, 0.0, 0.40, high) if level == 1 else (-0.36, 0.36, 2.05, 2.65, high)


WALL_HEIGHTS = {1: 2.2, 2: 2.5, 3: 2.9}
# Pieces of a wall are cut out of the middle of a longer one, so they have no ends. The teeth on top repeat every STEP
# pixels, and a piece has a whole number of those, so that pieces fit together.
STEP = {"Across": 34, "Along": 22}
PIECE = {"Across": 7 * 34, "Along": 11 * 22}
LONG = {"Across": 13 * 34 / 46, "Along": 13 * 22 / 29.568}


def stakes(at, length, tall, missing=0.0, count=None):
    """Trunks with a point, next to each other."""
    n = count or round(length / 0.26)
    for k in range(n):
        u = length * (k + 0.5) / n
        h = tall * random.uniform(0.93, 1.05)
        colour = vary((0.22, 0.12, 0.055), 0.25)
        if random.random() < missing:
            h *= random.uniform(0.3, 0.75)
        a, b, c = at(u, 0, 0), at(u, h - 0.26, 0), at(u + random.uniform(-0.02, 0.02), h, 0)
        rod(a, b, 0.142, colour, sides=9)
        rod(b, c, 0.142, tuple(k * 1.7 for k in colour), end=0.02, sides=9)


def city_wall(level, along, state):
    """A long piece of wall. along: it runs away from the camera."""
    tall, long = WALL_HEIGHTS[level], LONG["Along" if along else "Across"]
    half = long / 2
    missing = {"Whole": 0.0, "Damaged": 0.22 if level == 1 else 0.14, "Rubble": 1.0}[state]
    colour = {2: STONE, 3: STONE_LIGHT}.get(level)
    if state == "Rubble":
        for _ in range(150 if level > 1 else 60):
            u, w = random.uniform(-half, half), random.gauss(0, 0.36)
            x, y = (w, u) if along else (u, 0.5 + w)
            if level == 1:
                a = random.uniform(0, math.pi)
                rod((x, y, 0.08), (x + math.cos(a) * 0.7, y + math.sin(a) * 0.5, random.uniform(0.05, 0.28)), 0.10, vary((0.22, 0.12, 0.055), 0.3), sides=8)
            else:
                size = random.uniform(0.10, 0.24)
                box((x - size, y - size * 0.8, 0), (x + size, y + size * 0.8, size * random.uniform(0.9, 1.7)), vary(colour, 0.25), turn=random.uniform(0, 3), bevel=0.03)
        return
    if level == 1:
        if along:
            stakes(lambda u, v, out: Vector((-0.02 + out, half - u, v)), long, tall, missing, 39)
            for z in (0.7, 1.5):
                rod((0.17, -half, z), (0.17, half, z), 0.055, WOOD, sides=6)
            planks(ground(0.12, -half, 1.15), 0.62, long, colour=WOOD_LIGHT, board=0.31, out=0.04)
            for k in range(9):
                rod((0.66, -half + k * 1.15, 0), (0.66, -half + k * 1.15, 1.18), 0.06, WOOD, sides=6)
        else:
            stakes(flat(-half, 0.15), long, tall, missing, 39)
            for z in (0.75, 1.55):
                rod((-half, -0.02, z), (half, -0.02, z), 0.055, WOOD, sides=6)
                for k in range(13):
                    ball((-half + (k + 0.5) * long / 13, -0.03, z), 0.07, ROPE)
        return
    wide = 1.0
    if along:
        box((-wide / 2, -half, 0), (wide / 2, half, tall - 0.05), STONE_DARK)
        stones(ground(-wide / 2, -half, tall - 0.05), wide, long, colour=tuple(c * 0.9 for c in colour), size=(0.5, 0.42), depth=0.03, missing=missing)
        battlements(-wide / 2, wide / 2, -half, half, tall, colour, tall=0.40, thick=0.22, missing=missing * 2.2, sides="lr")
    else:
        stones(flat(-half, 0), long, tall, colour=colour, missing=missing)
        box((-half, 0.08, 0), (half, wide, tall - 0.05), STONE_DARK)
        stones(ground(-half, 0, tall - 0.05), long, wide, colour=tuple(c * 0.9 for c in colour), size=(0.5, 0.42), depth=0.03)
        battlements(-half, half, 0, wide, tall, colour, tall=0.40, thick=0.22, missing=missing * 2.2, sides="fb")
        if level == 3:
            for k in (-3, 0, 3):
                banner(k * 34 / 46, -0.05, tall - 0.25, 0.5, 1.15)


GATE = 3.1  # How wide the road through a gate is.


def lattice(at, wide, tall, colour, broken=False):
    pile = Pile()
    n = round(wide / 0.34)
    for k in range(n + 1):
        u = wide * k / n
        top = tall * (random.uniform(0.15, 0.6) if broken and 0 < k < n else 1)
        pile.beam(at, u, 0.0, u, top, 0.10, 0.05, colour)
    for k in range(1, round(tall / 0.42) + 1):
        v = 0.42 * k - 0.12
        if broken and v > 0.4:
            for s, e in ((0, random.uniform(0.2, 0.5)), (wide - random.uniform(0.2, 0.5), wide)):
                pile.beam(at, s, v, e, v, 0.09, 0.08, colour)
        elif v < tall:
            pile.beam(at, 0, v, wide, v, 0.09, 0.08, colour)
    pile.make(metal() if colour == IRON else None)


def gate(level, along):
    """Two towers with the road between them. What closes it is a part of its own, whole or broken."""
    tall = WALL_HEIGHTS[level] + (0.75 if level > 1 else 0.7)
    size = 1.7
    colour = {1: WOOD_LIGHT, 2: STONE, 3: STONE_LIGHT}[level]
    bars = (0.20, 0.10, 0.045) if level == 1 else IRON
    high = 2.15 if level < 3 else 2.3

    def tower(x0, y0, wide, deep):
        if level == 1:
            for x in (x0 + 0.13, x0 + wide - 0.13):
                for y in (y0 + 0.12, y0 + deep - 0.12):
                    rod((x, y, 0), (x, y, tall + 0.55), 0.13, WOOD, sides=8)
            planks(flat(x0, y0 + 0.1), wide, tall, colour=(0.24, 0.13, 0.06))
            planks(ground(x0, y0, tall), wide, deep, colour=WOOD_LIGHT, upright=False, out=0.04)
            planks(flat(x0, y0 + 0.02, tall), wide, 0.55, colour=WOOD_LIGHT, ragged=0.08)
            planks(flat(x0, y0 + deep - 0.05, tall), wide, 0.55, colour=WOOD_LIGHT, ragged=0.08)
        else:
            square_tower(x0, x0 + wide, y0, y0 + deep, tall, colour, [Hole(wide / 2, 0.26, 1.3, 2.0, True)])
    if not along:
        for s in (-1, 1):
            a = GATE / 2 if s > 0 else -GATE / 2 - size
            tower(a, -0.2, size, 1.5)
            solid(a, a + size, -0.2, 1.3)
            flag((a + size / 2, 0.7, tall + 0.35))
            if level > 1:
                torch(s * (GATE / 2 + 0.28), -0.32, 1.7)
        if level == 1:
            box((-GATE / 2, 0.15, high), (GATE / 2, 0.45, high + 0.28), WOOD, bevel=0.03)
            planks(ground(-GATE / 2, 0.1, high + 0.28), GATE, 0.8, colour=WOOD_LIGHT, upright=False, out=0.04)
            planks(flat(-GATE / 2, 0.1, high + 0.3), GATE, 0.5, colour=WOOD_LIGHT, ragged=0.08)
        else:
            stones(flat(-GATE / 2, 0.05), GATE, WALL_HEIGHTS[level] + 0.15, [Hole(GATE / 2, GATE - 0.05, -1, high, False)], colour)
            box((-GATE / 2, 0.15, high + 0.02), (GATE / 2, 1.0, WALL_HEIGHTS[level] + 0.1), STONE_DARK)
            stones(ground(-GATE / 2, 0.05, WALL_HEIGHTS[level] + 0.1), GATE, 1.0, colour=tuple(c * 0.9 for c in colour), size=(0.5, 0.42), depth=0.03)
            battlements(-GATE / 2, GATE / 2, 0.0, 1.05, WALL_HEIGHTS[level] + 0.15, colour, tall=0.36, thick=0.22, sides="fb")
            shield(0, -0.10, WALL_HEIGHTS[level] + 0.12, 0.30)
        with part("closed"):
            lattice(flat(-GATE / 2, 0.45), GATE, high, bars)
        with part("broken"):
            lattice(flat(-GATE / 2, 0.45), GATE, high, bars, True)
            debris(-1.2, 1.2, 0.0, 0.9, bars)
        return
    # The road runs through it from left to right. One tower is behind the road, the other in front of it, and
    # nothing is over it, or nobody could see whether it is closed.
    road = GATE_ALONG
    with part("back"):
        tower(-size / 2, road + size, size, size)
        flag((0, road + size + 0.8, tall + 0.35))
    tower(-size / 2, 0, size, size)
    flag((0, 0.8, tall + 0.35))
    solid(-size / 2, size / 2, 0, size)
    solid(-size / 2, size / 2, road + size, road + size * 2)
    with part("closed"):
        n = round(road / 0.31)
        for k in range(n):
            y, top, brown = size + road * (k + 0.5) / n, high * random.uniform(0.96, 1.03), vary((0.24, 0.13, 0.06), 0.2)
            rod((0, y, 0), (0, y, top - 0.22), 0.155, brown, sides=8)
            rod((0, y, top - 0.22), (0, y, top), 0.155, tuple(c * 1.5 for c in brown) if level == 1 else tuple(c * 2 for c in IRON), None if level == 1 else metal(), end=0.03, sides=8)
        for x in (-0.19, 0.19):
            rod((x, size, high - 0.45), (x, size + road, high - 0.45), 0.07, WOOD if level == 1 else IRON, None if level == 1 else metal(), sides=6)
    with part("broken"):
        debris(-0.8, 0.8, size + 0.3, size + road - 0.3, (0.24, 0.13, 0.06))


GATE_ALONG = 4.0


def wall_end(level):
    """The front of a wall that runs away from the camera, for where the piece in front of it is gone."""
    with moved(0, LONG["Along"] / 2):
        city_wall(level, True, "Whole")
    if level > 1:
        stones(flat(-0.5, 0), 1.0, WALL_HEIGHTS[level], colour={2: STONE, 3: STONE_LIGHT}[level])


def debris(x0, x1, y0, y1, colour):
    for _ in range(16):
        x, y, a = random.uniform(x0, x1), random.uniform(y0, y1), random.uniform(0, math.pi)
        rod((x, y, 0.06), (x + math.cos(a) * 0.55, y + math.sin(a) * 0.45, random.uniform(0.05, 0.2)), 0.055, vary(colour, 0.3), sides=6)


def corner(level):
    """Where two walls meet and no watchtower stands."""
    tall = WALL_HEIGHTS[level] + 0.45
    if level == 1:
        stakes(flat(-0.8, 0.15), 1.6, tall)
        stakes(flat(-0.8, 1.45), 1.6, tall)
        stakes(lambda u, v, out: Vector((-0.8, 1.45 - u, v)), 1.3, tall)
        stakes(lambda u, v, out: Vector((0.8, 1.45 - u, v)), 1.3, tall)
        planks(ground(-0.8, 0.2, 1.7), 1.6, 1.2, colour=WOOD_LIGHT, upright=False)
    else:
        square_tower(-0.85, 0.85, 0, 1.6, tall, {2: STONE, 3: STONE_LIGHT}[level], [Hole(0.85, 0.26, 1.4, 2.1, True)])
        flag((0, 0.8, tall + 0.3))
    solid(-0.85, 0.85, 0, 1.6)


# ----------------------------------------------------------------------------------------------------------- rendering

def levels(name, build, count, first=1, **more):
    return {f"{name}{k}": (lambda k=k: build(k), more) for k in range(first, count + 1)}


BUILDINGS = {
    **levels("MainBuilding", main_building, 4, canvas=(640, 230, 560)),
    **levels("Blacksmith", blacksmith, 4),
    **levels("Archery", archery, 4, canvas=(520, 225, 430)),
    **levels("Alchemist", alchemist, 4),
    **levels("WizardTower", wizard_tower, 4, canvas=(560, 150, 500)),
    **levels("Barracks", barracks, 4, canvas=(512, 190, 440)),
    **levels("Stables", stables, 3, canvas=(512, 190, 440)),
    **levels("Market", market, 3, canvas=(560, 190, 500)),
    **levels("House", house, 3, canvas=(480, 160, 410)),
    **levels("OtherHouse", lambda k: house(k, True), 3, canvas=(480, 160, 410)),
    **levels("Watchtower", watchtower, 3, canvas=(432, 130, 380)),
    **{f"Wall{way}{k}{state}": (lambda k=k, way=way, state=state: city_wall(k, way == "Along", state), {"canvas": (480, 240, 290), "piece": way})
       for k in (1, 2, 3) for way in ("Across", "Along") for state in ("Whole", "Damaged", "Rubble")},
    **{f"Gate{way}{k}": (lambda k=k, way=way: gate(k, way == "Along"), {"canvas": (480, 190, 430), "gate": True}) for k in (1, 2, 3) for way in ("Across", "Along")},
    **levels("WallCorner", corner, 3, canvas=(288, 100, 240)),
    **levels("WallEnd", wall_end, 3, canvas=(256, 128, 220), end=True),
}


def quicken():
    """Every pixel of the game is the middle of 16 rendered ones, so a few samples without cleaning up are enough."""
    cycles = bpy.context.scene.cycles
    cycles.samples, cycles.use_denoising = 10, False
    if cycles.device == "GPU":
        for device in bpy.context.preferences.addons["cycles"].preferences.devices:
            device.use = device.type != "CPU"


def show_only(*names):
    for obj in bpy.context.scene.objects:
        if obj.type in ("CAMERA",) or obj.name.startswith("Sun"):
            continue
        obj.hide_render = obj.get("part", "outside") not in names


def picture(*names):
    show_only(*names)
    return tents.finish(tents.render(os.path.join(bpy.app.tempdir, "render.png")))


def save_scene(name):
    """Every part gets a collection of its own. What isn't seen together with the rest is hidden."""
    scene = bpy.context.scene
    for obj in list(scene.collection.objects):
        title = obj.get("part", "outside").capitalize()
        group = bpy.data.collections.get(title) or bpy.data.collections.new(title)
        if not scene.collection.children.get(title):
            scene.collection.children.link(group)
        group.objects.link(obj)
        scene.collection.objects.unlink(obj)
        group.hide_viewport = group.hide_render = title in ("Closed", "Broken")
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(FACTS, name + ".blend"), compress=True, copy=True)
    print("SCENE", name, flush=True)


def cropped(data, box=None):
    """What isn't empty, and where its corner is from the origin."""
    if box is None:
        rows, columns = np.where(data[..., 3].max(axis=1) > 0)[0], np.where(data[..., 3].max(axis=0) > 0)[0]
        if len(rows) == 0:
            return None
        box = columns[0], rows[0], columns[-1] + 1, rows[-1] + 1
    x0, y0, x1, y1 = (int(v) for v in box)
    return data[y0:y1, x0:x1], [x0 - tents.ORIGIN[0], y0 - tents.ORIGIN[1]]


def shadow(*names):
    show_only(*names)
    ground_sheet = sheet("Ground", lambda u, v: Vector(((u * 2 - 1) * 14, -8 + v * 26, 0)), lambda u, v: (0.3, 0.3, 0.3), 1, 1)
    ground_sheet.is_shadow_catcher = True
    for obj in bpy.context.scene.objects:
        if obj.type == "MESH" and obj is not ground_sheet:
            obj.visible_camera = False
        elif obj.type == "LIGHT" and obj.data.type == "POINT":
            obj.hide_render = True
    bpy.context.scene.cycles.samples = 40
    data = tents.render(os.path.join(bpy.app.tempdir, "render.png"))
    alpha = np.clip(data[..., 3] * 0.75, 0, 0.5)
    shade = np.zeros_like(data)
    shade[..., 3] = np.where(alpha > 0.10, alpha, 0)
    bpy.data.objects.remove(ground_sheet)
    for obj in bpy.context.scene.objects:
        obj.visible_camera = True
    return shade


def pixels(p):
    x, y = tents.on_screen(p if len(p) == 3 else (*p, 0))
    return [round(x, 1), round(y, 1)]


def make(name):
    build, more = BUILDINGS[name]
    bpy.ops.wm.read_factory_settings(use_empty=True)
    size, left, down = more.get("canvas", (480, 170, 400))
    tents.SIZE, tents.ORIGIN = size, (left, down)
    tents.flags.clear()
    random.seed(name)
    start()
    tents.set_up()
    quicken()
    with part("outside"):
        build()
    if "--blend" in sys.argv:
        save_scene(name)
        return
    where = {"name": name}

    def save(suffix, data, box=None):
        found = cropped(data, box)
        if found:
            tents.save(os.path.join(TARGET, name + suffix + ".png"), found[0])
            where[suffix or "Outside"] = found[1]
    ox, oy = tents.ORIGIN
    if "piece" in more:
        # Cut out of the middle, so that pieces fit together.
        data = picture("outside")
        way = more["piece"]
        half = PIECE[way] // 2

        def cut(data, middle):
            """middle: the row in the middle of a piece that runs away from the camera."""
            if way == "Across":
                rows = np.where(data[:, ox - half:ox + half, 3].max(axis=1) > 0)[0]
                return ox - half, rows[0], ox + half, rows[-1] + 1
            columns = np.where(data[middle - half:middle + half, :, 3].max(axis=0) > 0)[0]
            return columns[0], middle - half, columns[-1] + 1, middle + half
        level = int(name[len("Wall" + way)])
        save("", data, cut(data, oy if "Rubble" in name else oy - round(WALL_HEIGHTS[level] * 35.24)))
        if way == "Along" and "Whole" in name:
            shade = shadow("outside")
            save("Shadow", shade, cut(shade, oy))
    elif more.get("end"):
        data = picture("outside")
        columns = np.where(data[:, :, 3].max(axis=0) > 0)[0]
        level = int(name[-1])
        save("", data, (columns[0], oy - round(WALL_HEIGHTS[level] * 35.2), columns[-1] + 1, oy + 1))
    elif more.get("gate"):
        bare = picture("outside")
        save("", bare)
        for state in ("closed", "broken"):
            whole = picture("outside", state)
            changed = np.abs(whole - bare).max(axis=2) > 0.06
            rows, columns = np.where(changed.any(axis=1))[0], np.where(changed.any(axis=0))[0]
            whole[~changed] = 0
            save(state.capitalize(), whole, (columns[0], rows[0], columns[-1] + 1, rows[-1] + 1))
        save("Back", picture("back"))
        save("Shadow", shadow("outside", "back"))
    elif "room" in facts:
        within = "glimpse" if "glimpse" in facts else "inside"
        opened = picture("outside", within, "open")
        save("", opened)
        a, b, y, _ = facts["door"]
        high = max((obj.bound_box[k][2] for obj in bpy.context.scene.objects if obj.get("part") == "closed" for k in range(8)), default=2)
        left, top = tents.on_screen((a - 0.08, y - 0.12, high + 0.05))
        right, low = tents.on_screen((b + 0.08, y - 0.12, 0))
        save("Door", picture("outside", within, "closed"), (ox + left, oy + top, ox + right + 1, oy + low + 2))
        inside = picture("inside")
        save("Inside", inside)
        shade = shadow("outside", "open")
        shade[(inside[..., 3] > 0) & (opened[..., 3] > 0)] = 0
        save("Shadow", shade)
    else:
        save("", picture("outside", "closed"))
        save("Front", picture("front"))
        save("Shadow", shadow("outside", "closed", "front"))
    where["walls"] = [[pixels(p) for p in polygon] for polygon in facts["walls"]]
    where["smoke"] = [pixels(p) for p in facts["smoke"]]
    where["flags"] = [{"at": pixels(f["at"]), "big": f["big"]} for f in facts["flags"]]
    bpy.context.view_layer.update()
    where["glows"] = [{"at": pixels(glow["place"].matrix_world.translation), "wide": round(glow["wide"] * glow["place"].matrix_world.to_scale().x * tents.PIXELS_PER_METRE),
                       "colour": glow["colour"], "kind": glow["kind"], "day": glow["day"]} for glow in facts["glows"] if glow["place"].get("part") == "outside"]
    for key in ("trader", "doorstep"):
        if key in facts:
            where[key] = pixels(facts[key])
    if "room" in facts:
        where["room"] = [pixels(p) for p in facts["room"]]
        a, b, y0, y1 = facts["door"]
        where["doorway"] = [pixels((a, y1)), pixels((b, y0))]
        where["doorstep"] = pixels(((a + b) / 2, y0 - 0.85))
    if "platform" in facts:
        for key in ("platform", "tower", "hatch"):
            x0, x1, y0, y1, z = facts[key]
            where[key] = [pixels((x0, y1, z)), pixels((x1, y0, z))]
    json.dump(where, open(os.path.join(FACTS, name + ".json"), "w"), indent=1)
    print("BUILDING", name, flush=True)


def draw_flags():
    """One picture for every big flag and one for every small one."""
    for name, length, height, tail, arms in (("Flag", 1.18, 0.62, 0.30, True), ("Pennant", 0.78, 0.40, 0.0, False)):
        drawn, room_above = tents.draw_flag({"length": length, "height": height, "tail": tail, "colour": BLUE_LIGHT, "trim": GOLD, "arms": arms})
        tents.save(os.path.join(TARGET, name + ".png"), drawn)


def load(path):
    image = bpy.data.images.load(path)
    w, h = image.size
    data = np.empty(w * h * 4, dtype=np.float32)
    image.pixels.foreach_get(data)
    bpy.data.images.remove(image)
    return data.reshape(h, w, 4)[::-1]


def shrunk(data, width, height):
    """Every new pixel is the average of the ones it covers."""
    def shares(old, new):
        ends, pixels_of_old = np.arange(new + 1)[:, None] * old / new, np.arange(old)
        return np.clip(np.minimum(ends[1:], pixels_of_old + 1) - np.maximum(ends[:-1], pixels_of_old), 0, 1) * new / old
    flat = data.copy()
    flat[..., :3] *= flat[..., 3:]
    flat = np.einsum("ya,xb,abc->yxc", shares(data.shape[0], height), shares(data.shape[1], width), flat, optimize=True)
    flat[..., :3] /= np.maximum(flat[..., 3:], 1e-4)
    return flat


def draw_icons():
    """The picture of one level of every building, made small."""
    os.makedirs(ICONS, exist_ok=True)
    kinds = {name[:-1]: name for name in ("MainBuilding2", "Barracks2", "Archery2", "Blacksmith2", "Alchemist2", "WizardTower3", "Stables2", "Market2", "House2", "Watchtower2")}
    for kind, picture_name in {**kinds, "Walls": "GateAcross2"}.items():
        data = load(os.path.join(TARGET, picture_name + ".png"))
        if kind == "Walls":
            # A gate with its door closed. The door is a picture of its own, behind the gate.
            where = json.load(open(os.path.join(FACTS, picture_name + ".json")))
            door = load(os.path.join(TARGET, picture_name + "Closed.png"))
            x, y = (int(where["Closed"][k] - where["Outside"][k]) for k in (0, 1))
            behind = data[y:y + door.shape[0], x:x + door.shape[1]]
            behind[behind[..., 3] < 0.5] = door[behind[..., 3] < 0.5]
        rows, columns = np.where(data[..., 3].any(axis=1))[0], np.where(data[..., 3].any(axis=0))[0]
        data = data[rows[0]:rows[-1] + 1, columns[0]:columns[-1] + 1]
        size = (ICON_SIZE - 4) / max(data.shape[:2])
        w, h = round(data.shape[1] * size), round(data.shape[0] * size)
        icon = np.zeros((ICON_SIZE, ICON_SIZE, 4), dtype=np.float32)
        left, top = (ICON_SIZE - w) // 2, (ICON_SIZE - h) // 2
        icon[top:top + h, left:left + w] = shrunk(data, w, h)
        tents.save(os.path.join(ICONS, kind + ".png"), icon)


def main():
    wanted = [arg for arg in sys.argv[sys.argv.index("--") + 1:] if not arg.startswith("--")] if "--" in sys.argv else []
    os.makedirs(TARGET, exist_ok=True)
    os.makedirs(FACTS, exist_ok=True)
    everything = not wanted and "--blend" not in sys.argv
    if everything or "Flags" in wanted:
        draw_flags()
    for name in BUILDINGS:
        if not wanted or any(name.startswith(start_of_name) for start_of_name in wanted):
            make(name)
    if everything or "Icons" in wanted:
        draw_icons()


if __name__ == "__main__":
    main()
