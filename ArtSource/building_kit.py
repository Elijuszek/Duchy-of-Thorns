"""Walls, roofs and furniture that the buildings of the city are put together from. See build_buildings.py.

Everything is in metres; the front of a building faces -Y. A wall is described by a function at(u, v, out): u metres
along it, v metres up and out metres in front of it. So the same stones and beams fit straight walls, round towers
and floors.
"""
import math
import random
from contextlib import contextmanager

import bpy
from mathutils import Matrix, Vector

import build_tents as tents
from build_tents import (BLUE, BLUE_LIGHT, CREAM, CREAM_DARK, DARK, GOLD, HIDE, LINEN, RED, ROPE, STEEL, WOOD, WOOD_LIGHT,
                         ball, barrel, box, cloth, crumple, gold, lantern, light, material, mesh, plain, rod, rope, sheet, shield)

STONE = (0.27, 0.26, 0.255)
STONE_DARK = (0.15, 0.147, 0.155)
STONE_LIGHT = (0.44, 0.41, 0.36)
PLASTER = (0.56, 0.43, 0.26)
PLASTER_LIGHT = (0.66, 0.56, 0.40)
IRON = (0.075, 0.08, 0.10)
STRAW = (0.60, 0.41, 0.14)
GREEN = (0.035, 0.13, 0.045)
GREEN_LIGHT = (0.07, 0.22, 0.07)
PURPLE = (0.10, 0.03, 0.19)
PURPLE_LIGHT = (0.20, 0.07, 0.34)
RUST = (0.33, 0.085, 0.030)
LEAF = (0.06, 0.20, 0.04)
AMBER = (1.0, 0.50, 0.14)
EMBER = (1.0, 0.19, 0.02)
VIOLET = (0.42, 0.16, 1.0)
CYAN = (0.12, 0.62, 1.0)
LIME = (0.30, 1.0, 0.16)
LAMPLIGHT = (1.0, 0.62, 0.22)
SUNLIGHT = (1.0, 0.88, 0.55)

# How wide a tile is, how far apart the rows are, how thick it is, how ragged the edge is, and the colour.
ROOFS = {
    "thatch": (0.10, 0.40, 0.11, 0.12, (0.36, 0.225, 0.085)),
    "shingle": (0.21, 0.29, 0.05, 0.035, (0.19, 0.095, 0.042)),
    "slate": (0.25, 0.27, 0.04, 0.015, (0.105, 0.13, 0.18)),
    "tile": (0.20, 0.27, 0.055, 0.015, (0.36, 0.095, 0.04)),
    "blue": (0.23, 0.27, 0.045, 0.015, (0.026, 0.072, 0.27)),
    "green": (0.22, 0.28, 0.05, 0.02, (0.045, 0.14, 0.055)),
    "purple": (0.21, 0.26, 0.045, 0.02, (0.11, 0.035, 0.20)),
    "copper": (0.26, 0.28, 0.04, 0.01, (0.085, 0.27, 0.21)),
    "rust": (0.21, 0.28, 0.05, 0.02, (0.23, 0.065, 0.030)),
}

# What the game has to know about the building that is made now.
facts = {}


def start():
    facts.clear()
    facts.update(walls=[], smoke=[], flags=[], glows=[], lit=False)


def shine(p, kind="Glow", wide=0, colour=(1, 1, 1), day=0.0):
    """
    A place where the game shows something that a picture can't. The best level of a building has some: a Glow at its crystals,
    lamps and windows, a Glint on gold, or another scene of Scenes/World/Decorations. wide is in metres, and day is the share of
    a glow that is left by day.
    """
    # An object, so that it moves along with what is made around it.
    place = bpy.data.objects.new("Glow", None)
    place.location, place.empty_display_size = p, wide / 2
    bpy.context.scene.collection.objects.link(place)
    facts["glows"].append({"place": place, "wide": wide, "colour": colour, "kind": kind, "day": day})


@contextmanager
def part(name):
    """What is made inside belongs to a part that is shown or left out: outside, inside, open, closed, front, back."""
    before = {obj.name for obj in bpy.data.objects}
    yield
    for obj in bpy.data.objects:
        if obj.name not in before and "part" not in obj:
            obj["part"] = name


@contextmanager
def moved(x=0.0, y=0.0, z=0.0, size=1.0, turn=0.0):
    """What is made inside is made bigger, turned (degrees) and moved."""
    before = {obj.name for obj in bpy.data.objects}
    yield
    change = Matrix.Translation((x, y, z)) @ Matrix.Rotation(math.radians(turn), 4, "Z") @ Matrix.Scale(size, 4)
    bpy.context.view_layer.update()
    for obj in bpy.data.objects:
        if obj.name not in before:
            obj.matrix_world = change @ obj.matrix_world


def vary(colour, amount=0.14):
    k = 1 + random.uniform(-amount, amount)
    return tuple(c * k for c in colour)


def glow(power=1.3):
    return material(f"Glow {power}", glow=power, dirt=0)


def plaster_material():
    return material("Plaster", rough=0.95, dirt=0.30)


def metal():
    return material("Metal", metal=0.65, rough=0.42, dirt=0.35)


# ------------------------------------------------------------------------------------------------------------- walls

def flat(x0, y, z0=0.0):
    """A wall that faces the camera, from x0 to the right."""
    return lambda u, v, out: Vector((x0 + u, y - out, z0 + v))


def ground(x0, y0, z=0.0):
    """A floor, or the top of a tower."""
    return lambda u, v, out: Vector((x0 + u, y0 + v, z + out))


def bend(cx, cy, radius, z0=0.0):
    """The front half of a round tower, from the left to the right: math.pi * radius long."""
    def at(u, v, out):
        a = -math.pi + u / radius
        return Vector((cx + math.cos(a) * (radius + out), cy + math.sin(a) * (radius + out), z0 + v))
    return at


class Pile:
    """Many small blocks in one mesh: stones, planks, beams and tiles."""
    FACES = ((0, 1, 2, 3), (7, 6, 5, 4), (0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0))

    def __init__(self):
        self.points, self.faces, self.colours = [], [], []

    def add(self, corners, colour):
        n = len(self.points)
        self.points += corners
        self.faces += [tuple(n + k for k in face) for face in self.FACES]
        self.colours += [colour] * 6

    def block(self, at, u0, v0, u1, v1, out, colour, inner=-0.06, chamfer=0.022):
        c = min(chamfer, (u1 - u0) / 4, (v1 - v0) / 4)
        self.add([at(u0 + c, v0 + c, out), at(u1 - c, v0 + c, out), at(u1 - c, v1 - c, out), at(u0 + c, v1 - c, out),
                  at(u0, v0, inner), at(u1, v0, inner), at(u1, v1, inner), at(u0, v1, inner)], colour)

    def beam(self, at, u0, v0, u1, v1, wide=0.16, out=0.07, colour=WOOD, inner=-0.05):
        along = Vector((u1 - u0, v1 - v0)).normalized() * wide / 2
        side = Vector((-along.y, along.x))
        a, b = Vector((u0, v0)), Vector((u1, v1))
        flat_corners = [a - side, b - side, b + side, a + side]
        self.add([at(p.x, p.y, out) for p in flat_corners] + [at(p.x, p.y, inner) for p in flat_corners], vary(colour, 0.12))

    def make(self, mat=None):
        return mesh("Pile", self.points, self.faces, self.colours, mat or plain(), smooth=False) if self.points else None


class Hole:
    """An opening in a wall, for a door or window."""
    def __init__(self, centre, wide, low, high, arched=False):
        self.centre, self.half, self.low, self.high, self.arched = centre, wide / 2, low, high, arched

    def across(self, v0, v1):
        """From where to where it cuts a row of the wall, or None."""
        middle = (v0 + v1) / 2
        if not self.low < middle < self.high:
            return None
        half = self.half
        spring = self.high - self.half
        if self.arched and middle > spring:
            half = math.sqrt(max(self.half ** 2 - (middle - spring) ** 2, 0))
        return self.centre - half, self.centre + half

    def upward(self, u0, u1):
        """The same for something that stands upright."""
        return (self.low, self.high) if abs((u0 + u1) / 2 - self.centre) < self.half + 0.02 else None


def spans(length, cuts):
    """What is left of a row after the cuts."""
    left = [(0.0, length)]
    for cut in cuts:
        if cut:
            left = [piece for s, e in left for piece in ((s, min(e, cut[0])), (max(s, cut[1]), e)) if piece[1] - piece[0] > 0.03]
    return left


def stones(at, width, height, holes=(), colour=STONE, size=(0.46, 0.25), depth=0.07, spread=0.20, missing=0.0, ragged=0.0):
    pile, mortar = Pile(), Pile()
    v = 0.0
    while v < height - 0.03:
        tall = min(size[1] * random.uniform(0.86, 1.14), height - v)
        if height - v - tall < 0.10:
            tall = height - v
        for s, e in spans(width, [hole.across(v, v + tall) for hole in holes]):
            pieces = max(math.ceil((e - s) / 0.35), 1)
            for k in range(pieces):
                mortar.block(at, s + (e - s) * k / pieces, v, s + (e - s) * (k + 1) / pieces, v + tall, 0.0, tuple(c * 0.42 for c in colour), inner=-0.14, chamfer=0)
            u = s - random.uniform(0, size[0] * 0.7) * (s == 0)
            while u < e - 0.02:
                end = u + size[0] * random.uniform(0.65, 1.35)
                if e - end < 0.14:
                    end = e
                a = max(u, s)
                if end - a > 0.03 and random.random() >= missing and v < height - ragged * random.random():
                    pile.block(at, a + 0.008, v + 0.008, end - 0.008, v + tall - 0.008, depth * random.uniform(0.6, 1.25), vary(colour, spread))
                u = end
        v += tall
    mortar.make()
    pile.make()


def planks(at, width, height, holes=(), colour=WOOD_LIGHT, board=0.21, upright=True, ragged=0.0, out=0.03, missing=0.0):
    pile = Pile()
    length = width if upright else height
    across = height if upright else width
    n = max(round(length / board), 1)
    for k in range(n):
        a, b = length * k / n, length * (k + 1) / n
        cuts = [hole.upward(a, b) if upright else hole.across(a, b) for hole in holes]
        for s, e in spans(across, cuts):
            if random.random() < missing:
                e = s + (e - s) * random.uniform(0.2, 0.7)
            top = e - (random.uniform(0, ragged) if e >= across - 0.01 else 0)
            shade, front = vary(colour, 0.20), out * random.uniform(0.7, 1.3)
            if upright:
                pile.block(at, a + 0.006, s, b - 0.006, top, front, shade, chamfer=0.012)
            else:
                pile.block(at, s, a + 0.006, top, b - 0.006, front, shade, chamfer=0.012)
    pile.make()


def timbered(at, width, height, holes=(), colour=PLASTER, wood=WOOD, bays=3, middle=True, braces=True):
    fill = Pile()
    rows = math.ceil(height / 0.22)
    for r in range(rows):
        v0, v1 = height * r / rows, height * (r + 1) / rows
        for s, e in spans(width, [hole.across(v0, v1) for hole in holes]):
            fill.block(at, s, v0, e, v1, 0.0, colour, inner=-0.15, chamfer=0)
    fill.make(plaster_material())
    beams = Pile()

    def rail(v, wide=0.16):
        for s, e in spans(width, [hole.across(v - 0.05, v + 0.05) for hole in holes]):
            beams.beam(at, s, v, e, v, wide, 0.075, wood)

    def post(u, wide=0.15):
        for s, e in spans(height, [hole.upward(u, u) for hole in holes]):
            beams.beam(at, u, s, u, e, wide, 0.085, wood)
    rail(0.08, 0.18)
    rail(height - 0.08, 0.18)
    if middle:
        rail(height * 0.52, 0.13)
    for k in range(bays + 1):
        post(min(max(width * k / bays, 0.08), width - 0.08))
    if braces:
        step = width / bays
        for u0, u1 in ((0.10, step - 0.06), (width - 0.10, width - step + 0.06)):
            centre = (u0 + u1) / 2
            if not any(abs(centre - hole.centre) < hole.half + step / 2 - 0.05 for hole in holes):
                beams.beam(at, u0, 0.16, u1, height * 0.50, 0.11, 0.065, wood)
    beams.make()


def frame(at, hole, colour=WOOD, wide=0.12, out=0.10):
    """Around a door or window: beams, or an arch of stones."""
    pile = Pile()
    low, high = max(hole.low, 0), hole.high
    if hole.arched:
        spring, r = high - hole.half, hole.half
        for s in (-1, 1):
            v = low
            while v < spring - 0.05:
                tall = min(0.26, spring - v)
                a, b = hole.centre + s * r, hole.centre + s * (r + wide * 1.5)
                pile.block(at, min(a, b), v + 0.01, max(a, b), v + tall - 0.01, out * 1.2, vary(colour, 0.12))
                v += tall
        n = 9
        for k in range(n):
            a0, a1 = math.pi * (k + 0.06) / n, math.pi * (k + 0.94) / n
            corners = [(a0, r), (a0, r + wide * 1.7), (a1, r + wide * 1.7), (a1, r)]
            spots = [(hole.centre + math.cos(a) * q, spring + math.sin(a) * q) for a, q in corners]
            pile.add([at(u, v, out * 1.3) for u, v in spots] + [at(u, v, -0.10) for u, v in spots], vary(colour, 0.12))
    else:
        for s in (-1, 1):
            u = hole.centre + s * (hole.half + wide / 2 - 0.02)
            pile.beam(at, u, low, u, high + wide * 0.8, wide, out, colour)
        pile.beam(at, hole.centre - hole.half - wide * 1.2, high + wide / 2 - 0.02, hole.centre + hole.half + wide * 1.2, high + wide / 2 - 0.02, wide * 1.15, out * 1.2, colour)
    pile.make()


def window(at, hole, lit=AMBER, wood=WOOD, shutters=None, stone=None, flowers=False):
    if facts["lit"]:
        shine(at(hole.centre, (hole.low + hole.high) / 2, 0.05), wide=(hole.high - hole.low) * 1.5 + 0.35, colour=LAMPLIGHT)
    glass, bars = Pile(), Pile()
    rows = 6
    for r in range(rows):
        v0, v1 = hole.low + (hole.high - hole.low) * r / rows, hole.low + (hole.high - hole.low) * (r + 1) / rows
        cut = hole.across(v0, v1)
        if cut:
            glass.block(at, cut[0], v0, cut[1], v1, -0.05, tuple(c * (0.75 + 0.35 * r / rows) for c in lit), inner=-0.08, chamfer=0)
    glass.make(glow(1.15))
    bars.beam(at, hole.centre, hole.low, hole.centre, hole.high, 0.045, 0.0, wood)
    if hole.high - hole.low > 0.55:
        middle = (hole.low + hole.high) / 2
        bars.beam(at, hole.centre - hole.half, middle, hole.centre + hole.half, middle, 0.045, 0.0, wood)
    bars.beam(at, hole.centre - hole.half - 0.12, hole.low - 0.04, hole.centre + hole.half + 0.12, hole.low - 0.04, 0.09, 0.16, stone or wood)
    if shutters:
        for s in (-1, 1):
            a = hole.centre + s * (hole.half + 0.05)
            b = a + s * hole.half * 0.85
            bars.block(at, min(a, b), hole.low, max(a, b), hole.high, 0.12, shutters)
            for v in (hole.low + 0.12, hole.high - 0.12):
                bars.beam(at, min(a, b), v, max(a, b), v, 0.05, 0.145, tuple(c * 0.6 for c in shutters))
    bars.make()
    frame(at, hole, stone or wood, 0.08, 0.09)
    if flowers:
        flower_box(at, hole)


def flower_box(at, hole):
    pile = Pile()
    pile.block(at, hole.centre - hole.half - 0.08, hole.low - 0.24, hole.centre + hole.half + 0.08, hole.low - 0.06, 0.26, WOOD_LIGHT)
    pile.make()
    n = round(hole.half * 2 / 0.10)
    for k in range(n + 1):
        p = at(hole.centre - hole.half + hole.half * 2 * k / n, hole.low - 0.02 + random.uniform(0, 0.05), 0.18 + random.uniform(-0.04, 0.05))
        ball(p, 0.065, random.choice([(0.70, 0.04, 0.08), (0.80, 0.55, 0.08), (0.75, 0.30, 0.45), LEAF, LEAF]))


def shut_door(at, hole, colour=WOOD_LIGHT, bands=IRON, double=False):
    """The door while it is closed, in a part of its own."""
    with part("closed"):
        boards = Pile()
        n = max(round(hole.half * 2 / 0.17), 2)
        for k in range(n):
            a, b = hole.centre - hole.half + hole.half * 2 * k / n, hole.centre - hole.half + hole.half * 2 * (k + 1) / n
            top = hole.high
            if hole.arched:
                top = hole.high - hole.half + math.sqrt(max(hole.half ** 2 - ((a + b) / 2 - hole.centre) ** 2, 0.0))
            boards.block(at, a + 0.004, 0.01, b - 0.004, top, -0.02 + random.uniform(-0.008, 0.008), vary(colour, 0.15), chamfer=0.012)
        for v in (0.32, hole.high * 0.62):
            boards.beam(at, hole.centre - hole.half, v, hole.centre + hole.half, v, 0.09, 0.015, bands)
        if double:
            boards.beam(at, hole.centre, 0.02, hole.centre, hole.high - 0.03, 0.05, 0.02, tuple(c * 0.5 for c in colour))
        boards.make()
        for s in ((-1, 1) if double else (1,)):
            ball(at(hole.centre + s * (0.12 if double else hole.half - 0.14), hole.high * 0.44, 0.05), 0.05, GOLD, gold())


def wall(kind, at, width, height, door=None, windows=(), colour=None, wood=WOOD, lit=AMBER, shutters=None, bays=3, middle=True,
         braces=True, flowers=False, stone=STONE_LIGHT, missing=0.0, door_colour=WOOD_LIGHT, double=False):
    """A whole wall with its openings. A door or window is a Hole."""
    holes = [*windows, *([door] if door else [])]
    if kind == "stone":
        stones(at, width, height, holes, colour or STONE, missing=missing)
    elif kind == "timber":
        timbered(at, width, height, holes, colour or PLASTER, wood, bays, middle, braces)
    else:
        planks(at, width, height, holes, colour or WOOD_LIGHT)
    for hole in windows:
        window(at, hole, lit, wood, shutters, stone if kind == "stone" else None, flowers)
    if door:
        frame(at, door, stone if kind == "stone" else wood, 0.15, 0.12)
        shut_door(at, door, door_colour, double=double)


def shell(x0, x1, y0, y1, height, colour=STONE_DARK, thick=0.22):
    """The sides and the back. Nobody sees them, but they throw the shadow and keep the light out."""
    box((x0, y0 + 0.02, 0), (x0 + thick, y1, height), colour)
    box((x1 - thick, y0 + 0.02, 0), (x1, y1, height), colour)
    box((x0, y1 - thick, 0), (x1, y1, height), colour)


# ------------------------------------------------------------------------------------------------------------- roofs

def slope(a, b, c, d, kind="shingle", colour=None):
    """A side of a roof. a and b are the ends of the lower edge, d and c those of the upper edge above them."""
    wide, row, thick, ragged, normal_colour = ROOFS[kind]
    colour = colour or normal_colour
    a, b, c, d = Vector(a), Vector(b), Vector(c), Vector(d)
    up = (b - a).cross(((d + c) - (a + b)) / 2).normalized()
    if up.z < 0:
        up = -up
    length = ((d - a).length + (c - b).length) / 2
    rows = max(round(length / row), 1)
    pile = Pile()
    pile.add([p + up * 0.01 for p in (a, b, c, d)] + [p - up * 0.08 for p in (a, b, c, d)], tuple(k * 0.5 for k in colour))
    for r in range(rows):
        v0, v1 = r / rows, min((r + 1.35) / rows, 1)
        left, right = a.lerp(d, v0), b.lerp(c, v0)
        width = (right - left).length
        if width < 0.05:
            continue
        shade = 1 - 0.10 * (r % 2) * (kind == "thatch")
        u = -random.uniform(0, wide)
        while u < width:
            w = wide * random.uniform(0.8, 1.25)
            s, e = max(u, 0) / width, min(u + w, width) / width
            u += w
            if e - s < 0.004:
                continue
            low = v0 - random.uniform(0, ragged) / length
            tile = vary(tuple(k * shade for k in colour), 0.20)
            lift = thick * random.uniform(0.85, 1.15)
            spots = [a.lerp(d, low).lerp(b.lerp(c, low), s), a.lerp(d, low).lerp(b.lerp(c, low), e), a.lerp(d, v1).lerp(b.lerp(c, v1), e), a.lerp(d, v1).lerp(b.lerp(c, v1), s)]
            pile.add([spots[0] + up * lift, spots[1] + up * lift, spots[2] + up * 0.015, spots[3] + up * 0.015, *[p - up * 0.02 for p in spots]], tile)
    pile.make(material("Straw", rough=1.0, dirt=0.40) if kind == "thatch" else None)


def edge_board(a, b, colour=WOOD, thick=0.10):
    """A board or beam between two points."""
    rod(a, b, thick, colour, sides=4)


def gable(x0, x1, y0, y1, eave, ridge, kind="shingle", along="x", over=0.28, wood=WOOD, colour=None, ridge_colour=None):
    """A roof with two sides. Its ridge runs along x, or along y with the pointed side at the front."""
    if along == "x":
        eave, ridge = eave + 0.12, ridge + 0.12  # So that the beams of the wall stay under it.
        middle = (y0 + y1) / 2
        drop = over * (ridge - eave) / (middle - y0)
        low, left, right = eave - drop, x0 - over, x1 + over
        slope((left, y0 - over, low), (right, y0 - over, low), (right, middle, ridge), (left, middle, ridge), kind, colour)
        slope((right, y1 + over, low), (left, y1 + over, low), (left, middle, ridge), (right, middle, ridge), kind, colour)
        for x in (left, right):
            edge_board((x, y0 - over, low + 0.02), (x, middle, ridge + 0.03), wood, 0.075)
        rod((left - 0.04, middle, ridge + 0.03), (right + 0.04, middle, ridge + 0.03), 0.095, ridge_colour or tuple(c * 0.75 for c in ROOFS[kind][4]), sides=8)
        return
    middle = (x0 + x1) / 2
    drop = over * (ridge - eave) / (middle - x0)
    low, front, back = eave - drop, y0 - over, y1 + over
    behind = front + 0.09  # The board hides the ends of the tiles.
    slope((x0 - over, behind, low), (x0 - over, back, low), (middle, back, ridge), (middle, behind, ridge), kind, colour)
    slope((x1 + over, back, low), (x1 + over, behind, low), (middle, behind, ridge), (middle, back, ridge), kind, colour)
    for x in (x0 - over, x1 + over):
        edge_board((x, front + 0.02, low + 0.05), (middle, front + 0.02, ridge + 0.08), wood, 0.125)
    rod((middle, front - 0.05, ridge + 0.05), (middle, back, ridge + 0.05), 0.09, ridge_colour or tuple(c * 0.75 for c in ROOFS[kind][4]), sides=8)


def gable_wall(x0, x1, y, eave, ridge, kind="timber", colour=None, wood=WOOD):
    """The pointed piece of wall under a roof whose ridge runs along y."""
    middle, half = (x0 + x1) / 2, (x1 - x0) / 2
    pile, beams = Pile(), Pile()
    at = flat(middle, y)
    rows = max(round((ridge - eave) / 0.22), 1)
    for r in range(rows):
        v0, v1 = eave + (ridge - eave) * r / rows, eave + (ridge - eave) * (r + 1) / rows
        w0, w1 = half * (1 - r / rows), half * (1 - (r + 1) / rows)
        if kind == "plank":
            n = max(round(w0 * 2 / 0.21), 1)
            for k in range(n):
                a = -w0 + 2 * w0 * k / n
                pile.block(at, a, v0, a + 2 * w0 / n - 0.012, v1, 0.02, vary(colour or WOOD_LIGHT, 0.18), chamfer=0.01)
        elif kind == "stone":
            n = max(round(w0 * 2 / 0.45), 1)
            for k in range(n):
                a = -w0 + 2 * w0 * k / n
                pile.block(at, a, v0, a + 2 * w0 / n - 0.015, v1 - 0.01, 0.05 * random.uniform(0.6, 1.3), vary(colour or STONE, 0.2))
        else:
            pile.block(at, -(w0 + w1) / 2, v0, (w0 + w1) / 2, v1, 0.0, colour or PLASTER, chamfer=0)
    pile.make(plaster_material() if kind == "timber" else None)
    if kind == "timber":
        beams.beam(at, -half, eave + 0.05, half, eave + 0.05, 0.16, 0.08, wood)
        beams.beam(at, 0, eave, 0, ridge - 0.05, 0.13, 0.075, wood)
        for s in (-1, 1):
            beams.beam(at, s * half * 0.55, eave, s * half * 0.10, eave + (ridge - eave) * 0.55, 0.10, 0.065, wood)
        beams.make()


def pyramid(x0, x1, y0, y1, z0, z1, kind="slate", over=0.2, colour=None, knob=True):
    """A roof with four sides that come to a point."""
    top = Vector(((x0 + x1) / 2, (y0 + y1) / 2, z1))
    corners = [Vector((x0 - over, y0 - over, z0)), Vector((x1 + over, y0 - over, z0)), Vector((x1 + over, y1 + over, z0)), Vector((x0 - over, y1 + over, z0))]
    for k in range(4):
        slope(corners[k], corners[(k + 1) % 4], top, top, kind, colour)
    for corner in corners[:2]:
        edge_board(corner, top, tuple(c * 0.7 for c in ROOFS[kind][4]), 0.06)
    if knob:
        ball(top + Vector((0, 0, 0.06)), 0.11, GOLD, gold())


def cone(cx, cy, radius, z0, z1, kind="blue", colour=None, bell=0.0, knob=True):
    """A pointed round roof. With bell it curves outward at the bottom."""
    wide, row, thick, ragged, normal_colour = ROOFS[kind]
    colour = colour or normal_colour
    length = math.hypot(radius, z1 - z0)
    rows = round(length / row)
    pile = Pile()

    def spot(a, v, lift):
        r = radius * (1 - v) * (1 - bell * math.sin(math.pi * v)) + lift * 0.8
        return Vector((cx + math.cos(a) * r, cy + math.sin(a) * r, z0 + (z1 - z0) * v + lift * 0.5))
    for r in range(rows):
        v0, v1 = r / rows, min((r + 1.35) / rows, 1)
        n = max(round(math.tau * radius * (1 - v0) / wide), 5)
        turn = random.random()
        for k in range(n):
            a0, a1 = math.tau * (k + turn) / n, math.tau * (k + 1 + turn) / n
            low = v0 - random.uniform(0, ragged) / length
            pile.add([spot(a0, low, thick), spot(a1, low, thick), spot(a1, v1, 0.01), spot(a0, v1, 0.01),
                      spot(a0, low, -0.03), spot(a1, low, -0.03), spot(a1, v1, -0.03), spot(a0, v1, -0.03)], vary(colour, 0.20))
    pile.make()
    if knob:
        ball((cx, cy, z1 + 0.04), 0.10, GOLD, gold())


def dormer(x, y, z, wide=0.9, tall=0.75, kind="shingle", lit=AMBER, wood=WOOD, colour=PLASTER, flowers=False):
    """A small window with its own roof, standing out of the front of a roof."""
    at = flat(x - wide / 2, y, z)
    hole = Hole(wide / 2, wide * 0.5, 0.14, tall - 0.06)
    timbered(at, wide, tall, [hole], colour, wood, bays=1, middle=False, braces=False)
    window(at, hole, lit, wood, flowers=flowers)
    gable_wall(x - wide / 2, x + wide / 2, y, z + tall, z + tall + wide * 0.5, "timber", colour, wood)
    gable(x - wide / 2, x + wide / 2, y, y + 1.3, z + tall, z + tall + wide * 0.55, kind, "y", over=0.14, wood=wood)


def chimney(x, y, z0, z1, wide=0.56, colour=STONE, smoke=True):
    box((x - wide / 2, y - wide / 2, z0), (x + wide / 2, y + wide / 2, z1), tuple(c * 0.5 for c in colour))
    stones(flat(x - wide / 2, y - wide / 2, z0), wide, z1 - z0, colour=colour, size=(0.26, 0.17), depth=0.05)
    box((x - wide / 2 - 0.07, y - wide / 2 - 0.07, z1), (x + wide / 2 + 0.07, y + wide / 2 + 0.07, z1 + 0.10), vary(colour))
    box((x - wide * 0.3, y - wide * 0.3, z1 + 0.10), (x + wide * 0.3, y + wide * 0.3, z1 + 0.105), DARK)
    if smoke:
        facts["smoke"].append((x, y, z1 + 0.15))


def battlements(x0, x1, y0, y1, z, colour=STONE, tall=0.42, thick=0.28, missing=0.0, sides="fblr", tooth=0.42):
    """The teeth on top of a wall or tower: front, back, left and right."""
    pile = Pile()

    def row(at, length):
        n = max(round(length / (tooth * 1.75)), 1)
        step = length / n
        pile.block(at, 0, 0, length, 0.16, 0.0, vary(colour, 0.08), inner=-thick, chamfer=0.01)
        for k in range(n):
            if random.random() >= missing:
                u = step * (k + 0.5)
                pile.block(at, u - tooth / 2, 0.16, u + tooth / 2, 0.16 + tall * random.uniform(0.94, 1.04), 0.015, vary(colour, 0.14), inner=-thick, chamfer=0.02)
    if "b" in sides:
        row(flat(x0, y1 - thick, z), x1 - x0)
    if "l" in sides:
        row(lambda u, v, out: Vector((x0 - out, y0 + u, z + v)), y1 - y0)
    if "r" in sides:
        row(lambda u, v, out: Vector((x1 + out, y0 + u, z + v)), y1 - y0)
    if "f" in sides:
        row(flat(x0, y0, z), x1 - x0)
    pile.make()


def ring_teeth(cx, cy, radius, z, colour=STONE, tall=0.40, thick=0.24):
    """The teeth on top of a round tower."""
    pile = Pile()

    def at(a, r, h):
        return Vector((cx + math.cos(a) * r, cy + math.sin(a) * r, h))
    n = max(round(math.tau * radius / 0.72), 6)
    for k in range(n * 2):
        a0, a1 = math.tau * k / (n * 2), math.tau * (k + 1) / (n * 2)
        top = z + 0.16 + (tall if k % 2 else 0)
        pile.add([at(a0, radius, z), at(a1, radius, z), at(a1, radius, top), at(a0, radius, top),
                  at(a0, radius - thick, z), at(a1, radius - thick, z), at(a1, radius - thick, top), at(a0, radius - thick, top)], vary(colour, 0.14))
    pile.make()


def square_tower(x0, x1, y0, y1, height, colour=STONE, windows=(), door=None, teeth=True, lit=AMBER, missing=0.0, floor=True, stone=STONE_LIGHT):
    box((x0 + 0.02, y0 + 0.12, 0), (x1 - 0.02, y1, height), tuple(c * 0.5 for c in colour)) if not door else shell(x0, x1, y0, y1, height)
    wall("stone", flat(x0, y0), x1 - x0, height, door, windows, colour, lit=lit, stone=stone, missing=missing)
    if floor:
        stones(ground(x0, y0, height - 0.02), x1 - x0, y1 - y0, colour=tuple(c * 0.85 for c in colour), size=(0.5, 0.5), depth=0.03)
    if teeth:
        battlements(x0 - 0.06, x1 + 0.06, y0 - 0.06, y1 + 0.06, height, vary(colour, 0.05), missing=missing)


def round_tower(cx, cy, radius, height, colour=STONE, windows=(), door=None, lit=AMBER, z0=0.0, stone=STONE_LIGHT, core=0.97):
    """Windows and doors count from the left: the front is at math.pi / 2 * radius. The glass is only seen with a thinner core."""
    if door:
        for k in range(28):
            a0, a1 = math.tau * k / 28, math.tau * (k + 1) / 28
            if math.sin((a0 + a1) / 2) > -0.25:
                rod_wall(cx, cy, radius - 0.1, a0, a1, z0, height, tuple(c * 0.5 for c in colour))
    else:
        rod((cx, cy, z0), (cx, cy, height), radius * core, tuple(c * 0.5 for c in colour), sides=40)
    wall("stone", bend(cx, cy, radius, z0), math.pi * radius, height - z0, door, windows, colour, lit=lit, stone=stone)


def rod_wall(cx, cy, radius, a0, a1, z0, z1, colour, thick=0.10):
    pile = Pile()
    spots = [(cx + math.cos(a) * r, cy + math.sin(a) * r) for a, r in ((a0, radius), (a1, radius), (a1, radius - thick), (a0, radius - thick))]
    pile.add([Vector((x, y, z0)) for x, y in spots] + [Vector((x, y, z1)) for x, y in spots], colour)
    pile.make()


# ---------------------------------------------------------------------------------------------------- what stands around

def flag(at, big=False):
    """A pole with a flag, which the game draws so that it can wave."""
    x, y, z = at
    tall = 1.25 if big else 0.85
    rod((x, y, z - 0.1), (x, y, z + tall), 0.03, WOOD_LIGHT)
    ball((x, y, z + tall + 0.03), 0.055, GOLD, gold())
    facts["flags"].append({"at": (x, y, z + tall - 0.04), "big": big})


def vane(x, y, z):
    """A weather vane of gold: a cock on an arrow."""
    rod((x, y, z - 0.1), (x, y, z + 0.62), 0.035, GOLD, gold())
    ball((x, y, z + 0.12), 0.09, GOLD, gold())
    rod((x - 0.42, y, z + 0.42), (x + 0.36, y, z + 0.42), 0.032, GOLD, gold())
    rod((x + 0.36, y, z + 0.42), (x + 0.56, y, z + 0.42), 0.10, GOLD, gold(), end=0.005)
    for s in (-1, 1):
        rod((x - 0.34, y, z + 0.42), (x - 0.50, y, z + 0.42 + s * 0.12), 0.03, GOLD, gold())
    # From the feet over the tail, the back and the comb to the beak and the breast.
    outline = [(-0.05, 0.0), (-0.12, 0.10), (-0.34, 0.12), (-0.42, 0.30), (-0.36, 0.44), (-0.24, 0.42), (-0.16, 0.28), (0.02, 0.26), (0.10, 0.40),
               (0.09, 0.54), (0.16, 0.50), (0.20, 0.55), (0.25, 0.47), (0.36, 0.38), (0.25, 0.35), (0.24, 0.18), (0.14, 0.06), (0.05, 0.0)]
    n = len(outline)
    points = [Vector((x + u, y + side, z + 0.60 + v)) for side in (-0.03, 0.03) for u, v in outline]
    faces = [tuple(range(n)), tuple(reversed(range(n, n * 2)))] + [(k, (k + 1) % n, (k + 1) % n + n, k + n) for k in range(n)]
    mesh("Cock", points, faces, [GOLD] * len(faces), gold(), smooth=False)
    shine((x + 0.12, y - 0.05, z + 0.98), "Glint", 0.9, SUNLIGHT)


def gold_top(x, y, z, wide=0.33, tall=0.55):
    """A cap of gold on the point of a roof, whose top is at height z. It has to be wider than the roof is there."""
    rod((x, y, z - tall), (x, y, z + 0.06), wide, GOLD, gold(), end=0.03, sides=16)
    ball((x, y, z + 0.08), 0.12, GOLD, gold())
    shine((x - 0.04, y - 0.12, z - 0.05), "Glint", 0.9, SUNLIGHT)


def banner(x, y, z, wide=0.55, tall=1.3, colour=BLUE_LIGHT, trim=GOLD):
    """Cloth that hangs on a wall from height z down."""
    y -= 0.09
    def place(u, v):
        end = tall * (0.84 + 0.16 * abs(u * 2 - 1))
        return Vector((x + (u - 0.5) * wide, y - 0.05 - 0.03 * math.sin(v * 5 + u * 3), z - v * end))
    sheet("Banner", place, lambda u, v: trim if u < 0.10 or u > 0.90 or v > 0.93 or v < 0.04 else colour, 20, 30)
    rod((x - wide * 0.6, y - 0.06, z + 0.01), (x + wide * 0.6, y - 0.06, z + 0.01), 0.03, WOOD_LIGHT)
    for k in range(5):
        a = k * math.tau / 5 + 0.3
        ball((x + math.cos(a) * 0.07, y - 0.11, z - tall * 0.42 + math.sin(a) * 0.07), 0.055, (0.80, 0.72, 0.58), plain())
    ball((x, y - 0.13, z - tall * 0.42), 0.04, GOLD, plain())


def torch(x, y, z):
    rod((x, y, z - 0.35), (x, y - 0.10, z), 0.035, WOOD, end=0.05)
    ball((x, y - 0.10, z + 0.10), 0.085, EMBER, glow(1.6), 1.5)
    ball((x, y - 0.12, z + 0.07), 0.05, (1.0, 0.65, 0.18), glow(2.0), 1.4)
    light(Vector((x, y - 0.35, z + 0.1)), 6)


def sign(x, y, z, picture):
    """Hangs from an arm on the wall, facing the street."""
    rod((x, y + 0.05, z + 0.42), (x, y - 0.42, z + 0.42), 0.03, IRON)
    front = y - 0.40
    box((x - 0.34, front, z - 0.30), (x + 0.34, front + 0.06, z + 0.30), WOOD_LIGHT, bevel=0.02)
    for s in (-1, 1):
        rod((x + s * 0.24, front + 0.03, z + 0.28), (x + s * 0.24, front + 0.03, z + 0.43), 0.014, IRON)
    rod((x - 0.30, front + 0.03, z + 0.43), (x + 0.30, front + 0.03, z + 0.43), 0.022, IRON)
    front -= 0.04
    if picture == "hammer":
        rod((x, front, z - 0.22), (x, front, z + 0.10), 0.035, WOOD)
        box((x - 0.17, front - 0.05, z + 0.03), (x + 0.17, front + 0.05, z + 0.19), STEEL, metal())
    elif picture == "bow":
        for k in range(10):
            a0, a1 = -1.15 + k * 0.23, -1.15 + (k + 1) * 0.23
            rod((x - 0.10 + math.cos(a0) * 0.20, front, z + math.sin(a0) * 0.24), (x - 0.10 + math.cos(a1) * 0.20, front, z + math.sin(a1) * 0.24), 0.026, WOOD)
        rod((x - 0.02, front, z - 0.22), (x - 0.02, front, z + 0.22), 0.01, LINEN)
        rod((x - 0.20, front, z), (x + 0.22, front, z), 0.016, CREAM)
    elif picture == "flask":
        ball((x, front, z - 0.08), 0.13, LIME, glow(0.7))
        rod((x, front, z + 0.02), (x, front, z + 0.18), 0.045, (0.5, 0.65, 0.6))
    elif picture == "star":
        for k in range(5):
            a = k * math.tau / 5 + math.pi / 2
            rod((x, front, z), (x + math.cos(a) * 0.20, front, z + math.sin(a) * 0.20), 0.06, GOLD, gold(), end=0.008)
    elif picture == "horse":
        for k in range(9):
            a0, a1 = -0.35 + k * 0.427, -0.35 + (k + 1) * 0.427
            rod((x + math.cos(a0) * 0.14, front, z + 0.02 + math.sin(a0) * 0.17), (x + math.cos(a1) * 0.14, front, z + 0.02 + math.sin(a1) * 0.17), 0.035, STEEL, metal())


def crate(x, y, z=0.0, size=0.55, turn=0.0, colour=WOOD_LIGHT):
    h = size / 2
    box((x - h, y - h, z), (x + h, y + h, z + size), vary(colour), turn=turn, bevel=0.02)
    c, s = math.cos(turn), math.sin(turn)
    for px, py in ((-h, -h), (h, -h)):
        q = Vector((x + px * c - py * s, y + px * s + py * c, 0))
        rod(q + Vector((0, -0.01, z)), q + Vector((0, -0.01, z + size)), 0.04, WOOD, sides=4)


def sack(x, y, z=0.0, size=0.24, colour=(0.50, 0.36, 0.19)):
    ball((x, y, z + size * 0.85), size, vary(colour), plain(), 0.95)
    ball((x, y - 0.02, z + size * 1.85), size * 0.38, vary(colour), plain(), 1.1)


def hay(x, y, wide=0.9, z=0.0):
    pile = Pile()
    pile.block(ground(x - wide / 2, y - 0.25, z), 0, 0, wide, 0.5, 0.42, STRAW, inner=0, chamfer=0.05)
    pile.make(material("Straw", rough=1.0, dirt=0.40))
    for _ in range(26):
        p = Vector((x + random.uniform(-wide / 2, wide / 2), y - 0.26, z + random.uniform(0.02, 0.42)))
        rod(p, p + Vector((random.uniform(-0.14, 0.14), -0.03, random.uniform(-0.08, 0.08))), 0.012, vary(STRAW, 0.35), sides=4)
    for s in (-0.25, 0.25):
        rod((x + s * wide, y - 0.27, z), (x + s * wide, y - 0.27, z + 0.42), 0.014, ROPE, sides=4)


def fence(points, tall=0.85, colour=WOOD_LIGHT, step=1.2):
    """Posts with two rails."""
    for a, b in zip(points, points[1:]):
        a, b = Vector((*a, 0)), Vector((*b, 0))
        n = max(round((b - a).length / step), 1)
        for k in range(n + 1):
            p = a.lerp(b, k / n)
            rod(p, p + Vector((0, 0, tall + 0.08)), 0.06, vary(colour), sides=8)
        for z in (tall * 0.45, tall * 0.88):
            rod(a + Vector((0, -0.05, z)), b + Vector((0, -0.05, z)), 0.04, vary(colour), sides=6)


def target(x, y, size=0.46):
    """Round and made of straw, for archers."""
    centre = Vector((x, y, 0.95))
    for s in (-1, 1):
        rod((x + s * 0.32, y - 0.10, 0), (x + s * 0.10, y + 0.05, 1.45), 0.04, WOOD_LIGHT)
    rod((x, y + 0.55, 0), (x, y + 0.05, 1.35), 0.04, WOOD_LIGHT)
    for k, colour in enumerate(((0.62, 0.50, 0.30), RED, (0.62, 0.50, 0.30), RED)):
        r = size * (1 - k * 0.24)
        rod(centre + Vector((0, -0.02 - k * 0.022, 0)), centre + Vector((0, -0.12 - k * 0.022, 0.02)), r, colour, sides=24)
    for dx, dz in ((0.08, 0.10), (-0.14, -0.05)):
        rod(centre + Vector((dx, -0.20, dz)), centre + Vector((dx + 0.03, -0.62, dz + 0.10)), 0.013, WOOD_LIGHT, sides=5)
        ball(centre + Vector((dx + 0.03, -0.62, dz + 0.10)), 0.03, (0.8, 0.75, 0.65))


def dummy(x, y):
    """A straw man for sword practice."""
    rod((x, y, 0), (x, y, 1.55), 0.05, WOOD)
    rod((x - 0.48, y - 0.02, 1.18), (x + 0.48, y - 0.02, 1.18), 0.045, WOOD_LIGHT)
    ball((x, y - 0.03, 1.0), 0.24, STRAW, plain(), 1.4)
    ball((x, y - 0.03, 1.58), 0.16, (0.52, 0.38, 0.20), plain())
    rope((x - 0.22, y - 0.20, 0.92), (x + 0.22, y - 0.20, 0.92), 0.03, 0.03, HIDE)


def sword(x, y, z, tall=0.95, down=True):
    s = -1 if down else 1
    steel = material("Steel", metal=0.6, rough=0.4)
    rod((x, y, z), (x, y, z + s * tall * 0.74), 0.035, STEEL, steel, end=0.012, sides=4)
    rod((x - 0.12, y, z), (x + 0.12, y, z), 0.022, GOLD, gold())
    rod((x, y, z), (x, y, z - s * tall * 0.22), 0.026, HIDE)


def axe(x, y, z, tall=0.95):
    rod((x, y, z - tall / 2), (x, y, z + tall / 2), 0.024, WOOD_LIGHT)
    pile = Pile()
    at = flat(x, y)
    pile.add([at(0.02, z + tall * 0.28, 0.03), at(0.24, z + tall * 0.16, 0.02), at(0.24, z + tall * 0.52, 0.02), at(0.02, z + tall * 0.42, 0.03),
              at(0.02, z + tall * 0.28, -0.03), at(0.24, z + tall * 0.16, -0.02), at(0.24, z + tall * 0.52, -0.02), at(0.02, z + tall * 0.42, -0.03)], STEEL)
    pile.make(metal())


def spear(x, y, z, tall=1.7, lean=0.0):
    rod((x, y, z), (x + lean, y, z + tall), 0.022, WOOD_LIGHT)
    rod((x + lean, y, z + tall), (x + lean * 1.12, y, z + tall + 0.26), 0.05, STEEL, material("Steel", metal=0.6, rough=0.4), end=0.004)


def bow(x, y, z, tall=1.2, colour=WOOD_LIGHT):
    n = 12
    spots = [Vector((x + 0.26 * math.cos(-1.2 + 2.4 * k / n) - 0.10, y, z + tall / 2 * math.sin(-1.2 + 2.4 * k / n) / math.sin(1.2))) for k in range(n + 1)]
    for a, b in zip(spots, spots[1:]):
        rod(a, b, 0.026, colour, sides=6)
    rod(spots[0], spots[-1], 0.009, LINEN, sides=4)


def arrow_barrel(x, y):
    barrel(x, y, 0.62, 0.24)
    for k in range(9):
        a = k * 2.4
        r = 0.05 + 0.10 * (k % 3) / 2
        p = Vector((x + math.cos(a) * r, y + math.sin(a) * r, 0.55))
        q = p + Vector((math.cos(a) * 0.10, math.sin(a) * 0.04, 0.55))
        rod(p, q, 0.014, WOOD_LIGHT, sides=5)
        rod(q - Vector((0, 0, 0.13)), q, 0.035, random.choice([RED, (0.75, 0.70, 0.6), GREEN_LIGHT]), sides=4)


def round_shield(x, y, z, size=0.36, colour=BLUE_LIGHT):
    for k, (r, c, m) in enumerate(((1.0, IRON, metal()), (0.88, colour, plain()), (0.30, GOLD, gold()))):
        rod((x, y - k * 0.03, z), (x, y - 0.05 - k * 0.03, z), size * r, c, m, sides=24)


def table(x0, x1, y0, y1, tall=0.75, colour=WOOD_LIGHT):
    planks(ground(x0, y0, tall - 0.06), x1 - x0, y1 - y0, colour=colour, upright=False, board=0.2, out=0.06)
    for x in (x0 + 0.08, x1 - 0.08):
        for y in (y0 + 0.06, y1 - 0.06):
            rod((x, y, 0), (x, y, tall - 0.05), 0.045, WOOD, sides=6)
    solid(x0, x1, y0, y1)


def bottle(x, y, z, colour, size=0.075, tall=1.0):
    ball((x, y, z + size), size, colour, glow(0.45), tall)
    rod((x, y, z + size * 1.8 * tall), (x, y, z + size * 2.9 * tall), size * 0.38, tuple(c * 0.7 + 0.1 for c in colour), sides=8)
    ball((x, y, z + size * 3.0 * tall), size * 0.42, WOOD_LIGHT)


def shelf(x0, x1, y, rows=(0.75, 1.25, 1.75), fill="bottles", colour=WOOD):
    """Against the back wall, whose face is at y."""
    deep = 0.30
    box((x0 - 0.05, y - deep, 0), (x0, y, rows[-1] + 0.5), colour)
    box((x1, y - deep, 0), (x1 + 0.05, y, rows[-1] + 0.5), colour)
    box((x0, y - 0.04, 0), (x1, y, rows[-1] + 0.5), tuple(c * 0.55 for c in colour))
    for z in (0.12, *rows, rows[-1] + 0.5):
        box((x0 - 0.05, y - deep, z - 0.05), (x1 + 0.05, y, z), WOOD_LIGHT)
    colours = [LIME, (1.0, 0.10, 0.08), CYAN, VIOLET, (1.0, 0.62, 0.10), (0.9, 0.2, 0.6)]
    for z in rows:
        u = x0 + 0.09
        while u < x1 - 0.05:
            if fill == "bottles":
                size = random.uniform(0.055, 0.085)
                bottle(u, y - 0.16, z, random.choice(colours), size, random.uniform(0.9, 1.35))
                u += size * 2 + 0.05
            elif fill == "books":
                wide, tall = random.uniform(0.045, 0.085), random.uniform(0.26, 0.38)
                box((u, y - 0.25, z), (u + wide, y - 0.06, z + tall), vary(random.choice([RED, BLUE_LIGHT, GREEN, PURPLE_LIGHT, HIDE, (0.45, 0.33, 0.12)]), 0.25))
                u += wide + (0.008 if random.random() < 0.88 else 0.12)
            else:
                sack(u + 0.05, y - 0.16, z, 0.10)
                u += 0.26
    solid(x0 - 0.05, x1 + 0.05, y - deep, y)


def cauldron(x, y, colour=LIME, size=0.34):
    for k in range(3):
        a = k * math.tau / 3 + 0.5
        rod((x + math.cos(a) * size * 0.8, y + math.sin(a) * size * 0.8, 0), (x + math.cos(a) * size * 0.6, y + math.sin(a) * size * 0.6, 0.3), 0.035, IRON)
    sheet("Pot", lambda u, v: Vector((x + math.cos(u * math.tau) * size * math.sin(0.35 + v * 1.75), y + math.sin(u * math.tau) * size * math.sin(0.35 + v * 1.75), 0.20 + (1 - math.cos(0.35 + v * 1.75)) * size * 0.75)), lambda u, v: IRON, 24, 12, metal())
    top = 0.20 + (1 - math.cos(2.1)) * size * 0.75
    rod((x, y, top - 0.05), (x, y, top - 0.02), size * 0.84, colour, glow(1.0), sides=24)
    for dx, dy, r in ((0.10, 0.02, 0.05), (-0.12, 0.05, 0.065), (0.0, -0.12, 0.045)):
        ball((x + dx, y + dy, top), r, tuple(min(c * 1.3, 1) for c in colour), glow(1.2))
    for k in range(5):
        a = k * 1.3
        ball((x + math.cos(a) * 0.16, y + math.sin(a) * 0.14 - 0.05, 0.08), 0.06, EMBER, glow(1.5), 1.3)
    light(Vector((x, y - 0.1, top + 0.4)), 10, colour)
    solid(x - size, x + size, y - size * 0.7, y + size * 0.7)


def forge(x, y, wide=1.5, colour=STONE):
    """A hearth of stone with a hood, standing against the back wall at y."""
    deep = 0.95
    box((x - wide / 2, y - deep, 0), (x + wide / 2, y, 0.78), tuple(c * 0.5 for c in colour))
    hole = Hole(wide / 2, wide * 0.42, 0.05, 0.50, True)
    stones(flat(x - wide / 2, y - deep), wide, 0.80, [hole], colour, size=(0.32, 0.19))
    box((x - wide * 0.21, y - deep + 0.05, 0.05), (x + wide * 0.21, y - deep + 0.06, 0.5), (0.25, 0.03, 0.005), glow(0.8))
    box((x - wide / 2 - 0.05, y - deep - 0.05, 0.78), (x + wide / 2 + 0.05, y, 0.88), STONE_DARK)
    for _ in range(26):
        ball((x + random.uniform(-0.45, 0.45) * wide * 0.8, y - 0.48 + random.uniform(-0.25, 0.22), 0.92), random.uniform(0.05, 0.09), random.choice([EMBER, EMBER, (1.0, 0.42, 0.06), (0.05, 0.035, 0.03)]), glow(1.5))
    # The hood narrows to the chimney.
    a, b = wide / 2, wide * 0.24
    corners = [Vector((x - a, y - deep * 0.72, 1.62)), Vector((x + a, y - deep * 0.72, 1.62)), Vector((x + b, y - 0.45, 2.45)), Vector((x - b, y - 0.45, 2.45))]
    pile = Pile()
    pile.add(corners + [p + Vector((0, 0.4, 0)) for p in corners], vary(colour))
    pile.make()
    light(Vector((x, y - deep - 0.25, 1.15)), 42, (1.0, 0.36, 0.10))
    solid(x - wide / 2, x + wide / 2, y - deep, y)


def anvil(x, y):
    rod((x, y, 0), (x, y, 0.42), 0.22, WOOD_LIGHT, sides=12)
    pile = Pile()
    at = flat(x, y)
    pile.block(at, -0.13, 0.42, 0.13, 0.54, 0.10, IRON, inner=-0.10)
    pile.block(at, -0.24, 0.54, 0.22, 0.70, 0.11, STEEL, inner=-0.11)
    pile.make(metal())
    rod((x + 0.20, y, 0.64), (x + 0.44, y, 0.66), 0.07, STEEL, metal(), end=0.012)
    solid(x - 0.25, x + 0.3, y - 0.15, y + 0.15)


def crystal(x, y, z, size=0.3, colour=VIOLET, power=1.3, shines=False):
    if shines:
        shine((x, y, z + size * 0.3), wide=size * 6, colour=colour, day=0.6)
    points = [Vector((x, y, z + size * 1.5)), Vector((x, y, z - size * 0.9))]
    n = 6
    points += [Vector((x + math.cos(k * math.tau / n) * size * 0.5, y + math.sin(k * math.tau / n) * size * 0.5, z + size * 0.35)) for k in range(n)]
    points += [Vector((x + math.cos(k * math.tau / n) * size * 0.42, y + math.sin(k * math.tau / n) * size * 0.42, z - size * 0.25)) for k in range(n)]
    faces, colours = [], []
    for k in range(n):
        j = (k + 1) % n
        for face, bright in (((0, 2 + k, 2 + j), 1.0), ((2 + k, 8 + k, 8 + j, 2 + j), 0.75), ((1, 8 + j, 8 + k), 0.5)):
            faces.append(face)
            colours.append(tuple(c * bright * (1.0 if k % 2 else 0.72) for c in colour))
    mesh("Crystal", points, faces, colours, glow(power), smooth=False)


def rug(x, y, wide, deep, colour=RED, trim=GOLD, round_shape=False):
    if round_shape:
        sheet("Rug", lambda u, v: Vector((x + math.cos(u * math.tau) * wide / 2 * v, y + math.sin(u * math.tau) * deep / 2 * v, 0.045)),
              lambda u, v: trim if 0.80 < v < 0.90 or v < 0.12 else tuple(c * (1.3 if v < 0.5 and int(u * 10) % 2 else 1) for c in colour), 60, 20)
        return
    sheet("Rug", lambda u, v: Vector((x + (u - 0.5) * wide, y + (v - 0.5) * deep, 0.045)),
          lambda u, v: trim if 0.06 < min(u, 1 - u) < 0.11 or 0.05 < min(v, 1 - v) < 0.09 else tuple(c * (0.75 if (int(u * 6) + int(v * 6)) % 2 else 1.1) for c in colour), 48, 48)


def stairs(x, y, wide, steps=2, colour=STONE_LIGHT, deep=0.26, tall=0.09):
    """In front of a door; low enough to walk over."""
    for k in range(steps):
        out = (steps - k) * deep
        box((x - wide / 2 - (steps - k) * 0.08, y - out, 0), (x + wide / 2 + (steps - k) * 0.08, y + 0.05, (k + 1) * tall), vary(colour, 0.08), bevel=0.015)


def horse(x, y, z, colour=(0.20, 0.085, 0.035), look=1):
    """The head and neck of a horse that looks over its door."""
    dark = tuple(c * 0.25 for c in colour)
    for k in range(7):
        t = k / 6
        ball((x - look * 0.10 + look * 0.10 * t, y + 0.10 - 0.30 * t, z + 0.10 + 0.55 * t), 0.20 - 0.05 * t, colour, plain(), 1.2)
        ball((x - look * 0.20 + look * 0.06 * t, y + 0.16 - 0.28 * t, z + 0.20 + 0.58 * t), 0.09, dark, plain(), 1.2)
    for k in range(6):
        t = k / 5
        ball((x + look * (0.02 + 0.10 * t), y - 0.26 - 0.10 * t, z + 0.72 - 0.42 * t), 0.135 - 0.045 * t, colour if t < 0.85 else dark, plain(), 1.15)
    rod((x + look * 0.02, y - 0.37, z + 0.72), (x + look * 0.10, y - 0.43, z + 0.40), 0.035, (0.75, 0.70, 0.62), end=0.02)
    for s in (-1, 1):
        rod((x + s * 0.085, y - 0.20, z + 0.80), (x + s * 0.11, y - 0.20, z + 0.98), 0.05, colour, end=0.008)
        ball((x + s * 0.115, y - 0.34, z + 0.66), 0.03, DARK)


# -------------------------------------------------------------------------------------------------------- for the game

def solid(x0, x1, y0, y1):
    """Nobody walks through this part of the ground."""
    facts["walls"].append([(x0, y0), (x1, y0), (x1, y1), (x0, y1)])


def solid_round(cx, cy, rx, ry=None, sides=12):
    ry = ry or rx
    facts["walls"].append([(cx + math.cos(k * math.tau / sides) * rx, cy + math.sin(k * math.tau / sides) * ry) for k in range(sides)])


def room(x0, x1, y0, y1, door, trader, thick=0.24):
    """The walls around a room that people can go into through a door, which is a Hole that counts from x0."""
    a, b = x0 + door.centre - door.half, x0 + door.centre + door.half
    facts["walls"].append([(a, y0), (x0, y0), (x0, y1), (x1, y1), (x1, y0), (b, y0), (b, y0 + thick), (x1 - thick, y0 + thick), (x1 - thick, y1 - thick),
                           (x0 + thick, y1 - thick), (x0 + thick, y0 + thick), (a, y0 + thick)])
    facts["room"] = [(x0 + thick, y0 + thick * 0.5), (x1 - thick, y0 + thick * 0.5), (x1 - thick, y1 - thick), (x0 + thick, y1 - thick)]
    facts["door"] = (a, b, y0, y0 + thick)
    facts["trader"] = trader


def round_room(cx, cy, radius, door_wide, trader, thick=0.24):
    """The same for a round one. The door is at the front."""
    half = math.asin(door_wide / 2 / radius)
    n = 20
    angles = [-math.pi / 2 + half + (math.tau - 2 * half) * k / n for k in range(n + 1)]
    outer = [(cx + math.cos(a) * radius, cy + math.sin(a) * radius) for a in angles]
    inner = [(cx + math.cos(a) * (radius - thick), cy + math.sin(a) * (radius - thick)) for a in reversed(angles)]
    facts["walls"].append(outer + inner)
    facts["room"] = [(cx + math.cos(k * math.tau / 16) * (radius - thick), cy + math.sin(k * math.tau / 16) * (radius - thick)) for k in range(16)]
    facts["door"] = (cx - door_wide / 2, cx + door_wide / 2, cy - radius, cy - radius + thick + 0.05)
    facts["trader"] = trader


def inside_room(x0, x1, y0, y1, door, style="timber", tall=2.3, colour=None):
    """The floor, the back wall and the cut-off other walls, as seen when the roof is gone."""
    a, b = x0 + door.centre - door.half, x0 + door.centre + door.half
    if style == "tent":
        sheet("Floor", lambda u, v: Vector((x0 + (x1 - x0) * u, y0 + (y1 - y0) * v, 0.02)), lambda u, v: vary((0.15, 0.115, 0.05), 0.10), 30, 30)
        sheet("Back", lambda u, v: Vector((x0 + (x1 - x0) * u, y1 - 0.06 + 0.03 * math.sin(u * 40), v * tall)), lambda u, v: tuple(c * (0.55 + 0.25 * v) for c in (colour if colour and int(u * 9) % 2 else LINEN)), 90, 12)
        for x in (x0, x1):
            sheet("Side", lambda u, v, x=x: Vector((x, y0 + (y1 - y0) * u, 0.02 + v * 0.30)), lambda u, v: CREAM_DARK, 20, 2)
            rod((x, y0, 0.30), (x, y1, 0.30), 0.045, colour or CREAM_DARK, cloth())
            rod((x, y1 - 0.05, 0), (x, y1 - 0.05, tall), 0.05, WOOD_LIGHT)
        for s, e in ((x0, a), (b, x1)):
            rod((s, y0, 0.05), (e, y0, 0.05), 0.06, colour or CREAM_DARK, cloth())
        return
    if style == "timber":
        planks(ground(x0, y0, 0.0), x1 - x0, y1 - y0, colour=WOOD_LIGHT, upright=False, board=0.24, out=0.02)
        timbered(flat(x0, y1 - 0.2), x1 - x0, tall, colour=colour or PLASTER, bays=4, braces=False)
        side = WOOD
    else:
        stones(ground(x0, y0, 0.0), x1 - x0, y1 - y0, colour=STONE_LIGHT if colour is None else colour, size=(0.62, 0.62), depth=0.02, spread=0.12)
        stones(flat(x0, y1 - 0.2), x1 - x0, tall, colour=STONE)
        side = STONE
    low = 0.32
    for lo, hi in (((x0, y0, 0), (x0 + 0.22, y1, low)), ((x1 - 0.22, y0, 0), (x1, y1, low)), ((x0, y0, 0), (a, y0 + 0.22, low)), ((b, y0, 0), (x1, y0 + 0.22, low))):
        box(lo, hi, vary(side, 0.08))
    box((x0, y1 - 0.2, tall), (x1, y1, tall + 0.08), side)


def inside_round(cx, cy, radius, door_wide, tall=2.4, floor=STONE_LIGHT, colour=STONE):
    pile = Pile()
    for r in range(4):
        q0, q1 = radius * r / 4, radius * (r + 1) / 4
        n = max(round(math.tau * q1 / 0.6), 5)
        for k in range(n):
            a0, a1 = math.tau * k / n + r, math.tau * (k + 0.97) / n + r
            spots = [(cx + math.cos(a) * q, cy + math.sin(a) * q) for a, q in ((a0, q0 + 0.01), (a1, q0 + 0.01), (a1, q1), (a0, q1))]
            pile.add([Vector((x, y, 0.02)) for x, y in spots] + [Vector((x, y, -0.02)) for x, y in spots], vary(floor, 0.12))
    pile.make()

    def back(u, v, out):
        a = math.pi - u / radius
        return Vector((cx + math.cos(a) * (radius - 0.2 - out), cy + math.sin(a) * (radius - 0.2 - out), v))
    stones(back, math.pi * radius, tall, colour=colour)
    half = math.asin(door_wide / 2 / radius)
    n = 26
    for k in range(n):
        a0, a1 = -math.pi / 2 + half + (math.tau - 2 * half) * k / n, -math.pi / 2 + half + (math.tau - 2 * half) * (k + 1) / n
        if math.sin((a0 + a1) / 2) < 0.12:
            rod_wall(cx, cy, radius, a0, a1, 0, 0.32, vary(colour, 0.12), 0.22)
        else:
            rod_wall(cx, cy, radius, a0, a1, tall, tall + 0.06, vary(colour, 0.12), 0.22)
