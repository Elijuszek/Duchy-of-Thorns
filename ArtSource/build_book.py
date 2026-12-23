"""Models the book of the player and renders it: an old book that lies open, its bookmarks, and what is drawn on its pages.

    blender --background --factory-startup --python ArtSource/build_book.py [-- Name ...]

Everything is written to Sprites/UI/Book. Sizes are in pixels of a 1280 x 720 screen, from the upper left, and the places
of the pages are the same in BookScreen.tscn. The paper, its stains and the ink are painted here; the light on them, the
curve of the pages, the cover and the wax are rendered.
"""
import math
import os
import random
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy
import numpy as np

import build_icons as art
import build_interface as ui
from build_icons import at, ball, material, plate, puff, tube
from build_interface import P, px

ROOT = os.environ.get("BOOK_TARGET") or os.path.join(art.HERE, "..", "Sprites", "UI", "Book")
FONT = os.path.join(art.HERE, "..", "Assets", "Fonts", "MedievalSharp-Regular.ttf")
DETAIL = 2
COVER = (76, 6, 1206, 646)
TOP, LOW, FOLD = 17, 635, 641  # The pages, and the line where they meet.
LEFT, RIGHT = 89, 1193
INK = np.array((0.20, 0.105, 0.045))


# --------------------------------------------------------------------------------------------------------------- paper

def noise(w, h, size, seed, steps=5, rough=0.55):
    """Clouds from 0 to 1. size: of the largest, in pixels of the picture."""
    rng = np.random.default_rng(seed)
    out, weight, total = np.zeros((h, w), np.float32), 1.0, 0.0
    for _ in range(steps):
        gw, gh = max(int(w / size) + 3, 4), max(int(h / size) + 3, 4)
        grid = rng.random((gh, gw)).astype(np.float32)
        x, y = np.arange(w) / size, np.arange(h) / size
        x0, y0 = x.astype(int), y.astype(int)
        fx, fy = x - x0, y - y0
        fx, fy = (fx * fx * (3 - 2 * fx))[None, :], (fy * fy * (3 - 2 * fy))[:, None]
        a = grid[y0][:, x0] * (1 - fx) + grid[y0][:, x0 + 1] * fx
        b = grid[y0 + 1][:, x0] * (1 - fx) + grid[y0 + 1][:, x0 + 1] * fx
        out += weight * (a * (1 - fy) + b * fy)
        total, weight, size = total + weight, weight * rough, max(size / 2, 1.0)
    return np.clip((out / total - 0.5) * 1.7 + 0.5, 0, 1)


class Sheet:
    """Something to paint on, in pixels of the screen."""

    def __init__(self, w, h, seed=1):
        self.w, self.h = w * DETAIL, h * DETAIL
        self.ink = np.zeros((self.h, self.w), np.float32)
        self.seed = seed

    def line(self, points, thick=1.0, strength=1.0):
        """thick: a number, or a function of the part of the way."""
        size = thick if callable(thick) else (lambda t: thick)
        n = len(points) - 1
        for k, (a, b) in enumerate(zip(points, points[1:])):
            r = size(k / n) * DETAIL / 2
            ax, ay, bx, by = (v * DETAIL for v in (*a[:2], *b[:2]))
            x0, x1 = int(max(min(ax, bx) - r - 2, 0)), int(min(max(ax, bx) + r + 3, self.w))
            y0, y1 = int(max(min(ay, by) - r - 2, 0)), int(min(max(ay, by) + r + 3, self.h))
            if x0 >= x1 or y0 >= y1:
                continue
            y, x = np.mgrid[y0:y1, x0:x1]
            dx, dy = bx - ax, by - ay
            t = np.clip(((x - ax) * dx + (y - ay) * dy) / max(dx * dx + dy * dy, 1e-6), 0, 1)
            far = np.hypot(x - ax - t * dx, y - ay - t * dy)
            self.ink[y0:y1, x0:x1] = np.maximum(self.ink[y0:y1, x0:x1], np.clip(r + 0.5 - far, 0, 1) * strength)

    def dot(self, x, y, r, strength=1.0):
        self.line([(x - 0.01, y), (x + 0.01, y)], r * 2, strength)

    def circle(self, x, y, r, thick=1.0, strength=1.0, start=0, end=360):
        self.line([(x + math.cos(math.radians(a)) * r, y + math.sin(math.radians(a)) * r) for a in np.linspace(start, end, 73)], thick, strength)

    def worn(self):
        """Old ink: paler where the pen ran dry, and drawn into the paper a little."""
        patchy = noise(self.w, self.h, 34, self.seed + 40, 5, 0.7)
        soft = art.blurred(self.ink[..., None], 0.9)[..., 0]
        return np.clip(self.ink * 0.72 + soft * 0.35, 0, 1) * (0.42 + 0.58 * np.clip(patchy * 1.6, 0, 1))


def parchment(w, h, seed):
    """Paper of a few hundred years, as sRGB."""
    clouds, spots, fine = noise(w, h, 300 * DETAIL, seed), noise(w, h, 60 * DETAIL, seed + 1, 6, 0.62), noise(w, h, 3 * DETAIL, seed + 2, 2)
    fibres = noise(w, h * 9, 26 * DETAIL, seed + 3, 4)[::9]
    tone = 0.98 + 0.12 * (clouds - 0.5) + 0.15 * (spots - 0.5) + 0.07 * (fine - 0.5) + 0.05 * (fibres - 0.5)
    light, dark = np.array((0.830, 0.775, 0.640)), np.array((0.590, 0.490, 0.335))
    t = np.clip((tone - 0.72) / 0.40, 0, 1)[..., None]
    out = dark + (light - dark) * t
    # Brown spots from damp.
    rng = np.random.default_rng(seed + 9)
    y, x = np.mgrid[0:h, 0:w]
    for _ in range(70):
        cx, cy, r = rng.uniform(0, w), rng.uniform(0, h), rng.uniform(0.7, 2.8) * DETAIL * rng.choice((1, 1, 1.7))
        a, b, c, d = int(max(cy - 3 * r, 0)), int(cy + 3 * r + 1), int(max(cx - 3 * r, 0)), int(cx + 3 * r + 1)
        near = np.exp(-((x[a:b, c:d] - cx) ** 2 + (y[a:b, c:d] - cy) ** 2) / r ** 2) * rng.uniform(0.12, 0.42)
        out[a:b, c:d] += (np.array((0.42, 0.24, 0.10)) - out[a:b, c:d]) * near[..., None]
    return out


def edge_line(seed, length, amount):
    """How far the edge of a page is worn away, for each pixel along it."""
    small, large = noise(length, 1, 9, seed, 4, 0.7)[0], noise(length, 1, 120, seed + 1, 3)[0]
    nicks = np.clip(noise(length, 1, 26, seed + 2, 2)[0] - 0.80, 0, 1) * 22
    return amount * (small * 1.5 + large * 1.4 + nicks)


# ---------------------------------------------------------------------------------------------------------------- book

def lift(far):
    """How high a page is, in pixels, so far from the fold."""
    return 3 + 15 * (1 - math.exp(-max(far, 0) / 34)) - 5.5 * min(far / 526, 1.2) ** 2


def painted(name, picture, rough=0.85, bump=0.0):
    """A material with this picture over the whole book."""
    h, w = picture.shape[:2]
    image = bpy.data.images.new(name, w, h, alpha=False)
    data = np.ones((h, w, 4), np.float32)
    data[..., :3] = picture
    image.pixels.foreach_set(data[::-1].ravel())
    image.pack()
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nodes, links = m.node_tree.nodes, m.node_tree.links
    where, move, texture = nodes.new("ShaderNodeNewGeometry"), nodes.new("ShaderNodeMapping"), nodes.new("ShaderNodeTexImage")
    move.inputs["Location"].default_value = (0.5, 0.5, 0)
    move.inputs["Scale"].default_value = (ui.UNIT / ui.W, ui.UNIT / ui.H, 1)
    texture.image, texture.extension = image, "EXTEND"
    links.new(where.outputs["Position"], move.inputs["Vector"])
    links.new(move.outputs["Vector"], texture.inputs["Vector"])
    shader = nodes["Principled BSDF"]
    links.new(texture.outputs["Color"], shader.inputs["Base Color"])
    shader.inputs["Roughness"].default_value = rough
    shader.inputs["Specular IOR Level"].default_value = 0.12
    if bump:
        rise, wave = nodes.new("ShaderNodeBump"), nodes.new("ShaderNodeTexNoise")
        wave.inputs["Scale"].default_value, wave.inputs["Detail"].default_value = 0.9, 7
        rise.inputs["Strength"].default_value, rise.inputs["Distance"].default_value = bump, 0.25
        links.new(where.outputs["Position"], wave.inputs["Vector"])
        links.new(wave.outputs["Fac"], rise.inputs["Height"])
        links.new(rise.outputs["Normal"], shader.inputs["Normal"])
    return m


def page(side, grow, down, mat, seed, wear):
    """One sheet. side: -1 left, 1 right. The ones below stick out a little (grow) and lie lower (down)."""
    outer = (FOLD - LEFT if side < 0 else RIGHT - FOLD) + grow
    high = LOW - TOP + grow * 1.2
    across, along = 150, 170
    end = np.interp(np.linspace(0, 1, along + 1), np.linspace(0, 1, 600), edge_line(seed, 600, wear))
    top, low = (np.interp(np.linspace(0, 1, across + 1), np.linspace(0, 1, 600), edge_line(seed + k, 600, wear)) for k in (20, 40))

    def where(u, v):
        i, j = round(u * across), round(v * along)
        near = u ** 1.6
        x = u * (outer - end[j] * near)
        y = TOP - grow * 0.6 + top[i] * (0.25 + near) + v * (high - (top[i] + low[i]) * (0.25 + near))
        # The corners are rounded off by all the thumbs.
        for cy, s in ((TOP, 1), (LOW, -1)):
            d = max(0, 1 - math.hypot(outer - x, (y - cy) * s) / 16)
            x -= d * 5
            y += s * d * 5
        return P(FOLD + side * x, y, px(lift(x) - down))
    return art.grid(where if side > 0 else (lambda u, v: where(1 - u, v)), across, along, mat, angle=80)


def letter(text, x, y, size, mat, turn=0.0, z=0.0):
    curve = bpy.data.curves.new("Text", "FONT")
    curve.body, curve.size, curve.align_x, curve.align_y = text, px(size), "CENTER", "CENTER"
    curve.font = bpy.data.fonts.load(FONT, check_existing=True)
    curve.materials.append(mat)
    obj = bpy.data.objects.new("Text", curve)
    obj.location, obj.rotation_euler = P(x, y, z), (0, 0, math.radians(turn))
    obj.visible_shadow = False
    bpy.context.scene.collection.objects.link(obj)


def printed(name, colour, most, least=0.3):
    """Ink from a stamp: some of it never reached the paper."""
    if name in bpy.data.materials:
        return bpy.data.materials[name]
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nodes, links = m.node_tree.nodes, m.node_tree.links
    shader = nodes["Principled BSDF"]
    shader.inputs["Base Color"].default_value = (*colour, 1)
    shader.inputs["Roughness"].default_value = 0.9
    where, spots, part = nodes.new("ShaderNodeNewGeometry"), nodes.new("ShaderNodeTexNoise"), nodes.new("ShaderNodeMapRange")
    spots.inputs["Scale"].default_value, spots.inputs["Detail"].default_value = 3.2, 8
    part.inputs["From Min"].default_value, part.inputs["From Max"].default_value = 0.40, 0.58
    part.inputs["To Min"].default_value, part.inputs["To Max"].default_value = most * least, most
    links.new(where.outputs["Position"], spots.inputs["Vector"])
    links.new(spots.outputs["Fac"], part.inputs["Value"])
    links.new(part.outputs["Result"], shader.inputs["Alpha"])
    return m


def stamp(x, y, r, turn):
    """The mark of the Duchy: a rose in a ring of letters."""
    mat = printed("Stamp", (0.33, 0.016, 0.010), 0.72)
    z = px(lift(abs(x - FOLD) - r) + 0.9)
    before = set(bpy.context.scene.objects)
    for a, b in ((1.0, 0.94), (0.90, 0.88), (0.64, 0.61)):
        rings = [[P(x + math.cos(t) * r * q, y + math.sin(t) * r * q)[:2] for t in np.linspace(0, math.tau, 73)[:-1]] for q in (a, b)]
        plate(rings[0][::-1], 0.004, mat, 0.001, [rings[1]], z)
    text = "DUCHY OF THORNS * "
    for k, c in enumerate(text):
        a = math.radians(turn + 90 - k * 360 / len(text))
        letter(c, x + math.cos(a) * r * 0.76, y - math.sin(a) * r * 0.76, r * 0.32, mat, math.degrees(a) - 90, z)
    for size, first, lift_ in ((0.46, 0, 0.002), (0.25, 36, 0.004)):
        for k in range(5):
            with at(*P(x, y, z + lift_), turn + first + 72 * k, px(r * size)):
                loop = [(math.sin(t) * 0.40, 0.62 + math.cos(t) * 0.36) for t in np.linspace(0, math.tau, 25)[:-1]]
                art.mesh([(u, v, 0) for u, v in loop], [tuple(range(len(loop)))[::-1]], mat, False)
    for obj in set(bpy.context.scene.objects) - before:
        obj.visible_shadow = False


def wax_seal(x, y, r, z):
    """Red wax that ran out under the stamp, on two ends of a ribbon."""
    silk = material("Silk", (0.30, 0.010, 0.014), 0.42, coat=0.3)
    for turn, long in ((-20, 1.85), (15, 1.7)):
        with at(*P(x, y, z - 0.05), 180 + turn):
            w, h = px(r * 0.36), px(r * long)
            loop = [(-w, 0), (-w, h), (0, h - w * 0.8), (w, h), (w, 0)]
            art.mesh([(u, v, 0.05 * math.sin(v * 3)) for u, v in loop], [(0, 1, 2, 3, 4)[::-1]], silk, False)
    wax = material("Wax", (0.40, 0.006, 0.010), 0.30, coat=0.5, dark=0.75, creases=True)
    rng = random.Random(5)
    bumps = [(rng.uniform(0, math.tau), rng.uniform(0.05, 0.16), rng.uniform(2.5, 5)) for _ in range(9)]
    edge = lambda t: r * (1.0 + sum(size * math.exp(-(((t - a + math.pi) % math.tau - math.pi) * narrow) ** 2) for a, size, narrow in bumps))
    with at(*P(x, y, z)):
        puff([(math.cos(t) * px(edge(t)), math.sin(t) * px(edge(t))) for t in np.linspace(0, math.tau, 97)[:-1]], px(7), wax, (0, 0), 0, 0.32, both=False)
        tube([(math.cos(t) * px(r * 0.76), math.sin(t) * px(r * 0.76), px(6.6)) for t in np.linspace(0, math.tau, 73)], px(1.5), wax, 8)
        with at(0, 0, px(5.4), 12, px(r * 0.60)):
            ui.rose(())
    for obj in bpy.context.scene.objects:
        if obj.type == "MESH" and obj.data.materials and obj.data.materials[0] and obj.data.materials[0].name.startswith("Rose"):
            obj.data.materials[0] = wax


def brass_corner(sx, sy):
    """What keeps the corners of the cover whole."""
    x0, y0, x1, y1 = COVER
    x = lambda d: x1 - d if sx else x0 + d
    y = lambda d: y1 - d if sy else y0 + d
    loop = [P(x(a), y(b))[:2] for a, b in ((-2, 8), (-1, 2), (2, -1), (8, -2), (64, -2), (58, 10), (40, 20), (20, 40), (10, 58), (-2, 64))]
    if (sx + sy) % 2 == 0:
        loop = loop[::-1]
    plate(loop, 0.12, ui.old_gold(), 0.03, z=0.14)
    for a, b in ((5, 52), (52, 5), (6, 6)):
        ball(*P(x(a), y(b), 0.15), px(2.4), ui.bright_gold())


def page_ink():
    """Everything that a pen drew on the pages. The text of the game comes over it."""
    sheet = Sheet(ui.W, ui.H, 3)
    for x0, x1 in ((LEFT + 15, FOLD - 16), (FOLD + 16, RIGHT - 15)):
        y0, y1, c = TOP + 14, LOW - 14, 13
        for inset, thick in ((0, 1.7), (4.5, 0.8)):
            a, b, u, v = x0 + inset, x1 - inset, y0 + inset, y1 - inset
            q = c - inset * 0.3
            loop = [(a + q, u), (b - q, u), (b - q, u + q), (b, u + q), (b, v - q), (b - q, v - q), (b - q, v), (a + q, v), (a + q, v - q), (a, v - q), (a, u + q), (a + q, u + q), (a + q, u)]
            sheet.line(loop, thick, 0.85)
        for sx in (0, 1):
            for sy in (0, 1):
                sheet.dot(x1 - 5 if sx else x0 + 5, y1 - 5 if sy else y0 + 5, 2.6)
        # Room for the number of the page.
        middle = (x0 + x1) / 2
        sheet.ink[int((y1 - 10) * DETAIL):int((y1 + 5) * DETAIL), int((middle - 17) * DETAIL):int((middle + 17) * DETAIL)] = 0
    # Drops of a pen that was too full.
    rng = random.Random(8)
    for cx, cy, many in ((563, 608, 9), (694, 66, 7)):
        sheet.dot(cx, cy, 3.0)
        for _ in range(many):
            far = rng.uniform(3, 20)
            a = rng.uniform(0, math.tau)
            sheet.dot(cx + math.cos(a) * far, cy + math.sin(a) * far * 0.6, rng.uniform(0.35, 1.3))
    return sheet.worn()


def book():
    x0, y0, x1, y1 = COVER
    skin = material("Cover", (0.075, 0.0125, 0.0065), 0.8, vary=0.45, scale=1.4)
    loop = []
    for cx, cy, a in ((x1 - 9, y0 + 9, -90), (x1 - 9, y1 - 9, 0), (x0 + 9, y1 - 9, 90), (x0 + 9, y0 + 9, 180)):
        loop += [P(cx + math.cos(math.radians(a + k * 11.25)) * 9, cy + math.sin(math.radians(a + k * 11.25)) * 9)[:2] for k in range(9)]
    plate(loop[::-1], 0.22, skin, 0.07, z=0.04)
    for sx in (0, 1):
        for sy in (0, 1):
            brass_corner(sx, sy)
    w, h = ui.W * DETAIL, ui.H * DETAIL
    paper = parchment(w, h, 11)
    # Darker to the edges, where it was touched, and burnt a little here and there.
    y, x = np.mgrid[0:h, 0:w] / DETAIL
    rim = np.minimum(np.minimum(x - LEFT, RIGHT - x), np.minimum(y - TOP, LOW - y))
    rough = noise(w, h, 40 * DETAIL, 77, 5, 0.65)
    aged = np.clip(1 - (rim + 26 * (rough - 0.5)) / 46, 0, 1)[..., None] ** 1.5
    paper += (np.array((0.46, 0.335, 0.190)) - paper) * aged * 0.70
    burnt = np.clip(1 - (rim + 7 * (rough - 0.45)) / 5.5, 0, 1)[..., None]
    paper += (np.array((0.20, 0.105, 0.045)) - paper) * burnt * 0.75
    # Into the fold it gets dark, and right next to it the page stands up and catches the light.
    fold = np.abs(x - FOLD)
    paper *= (1 - 0.80 * np.exp(-fold / 9) - 0.26 * np.exp(-fold / 42) + 0.09 * np.exp(-((fold - 74) / 34) ** 2))[..., None]
    # The ring of a mug that somebody put down.
    far = np.hypot(x - 552, y - 524)
    ring = np.exp(-((far - 41 - 1.5 * (rough - 0.5)) / 1.7) ** 2) * 0.30 + np.where(far < 41, 0.05, 0)
    ring *= np.clip(rough * 2.4 - 0.35, 0, 1)
    paper += (np.array((0.36, 0.20, 0.08)) - paper) * ring[..., None]
    paper += (INK - paper) * page_ink()[..., None] * 0.86
    edges = painted("Edges", parchment(w, h, 31) * np.array((0.80, 0.74, 0.66)))
    for side in (-1, 1):
        for k in range(6, 0, -1):
            page(side, k * 1.25, 1.0 + k * 1.5, edges, 200 + k * 7 + side * 60, 1.3)
        page(side, 0, 0, painted(f"Paper {side}", np.clip(paper, 0, 1), bump=0.32), 90 + side, 1.0)
    faint = printed("Number", (0.060, 0.024, 0.010), 0.95, 0.6)
    for text, x in (("xii", (LEFT + FOLD - 1) / 2), ("xiii", (FOLD + RIGHT + 1) / 2)):
        letter(text, x, LOW - 15.5, 15, faint, 0, px(lift(275) + 1.5))
    stamp(1049, 508, 52, 14)
    wax_seal(176, 616, 18, px(lift(FOLD - 176)) + 0.03)


def bookmark(chosen):
    """A strip of leather with a tip, tooled along its edge. Its right end is under the book."""
    def draw():
        w, h = ui.W, ui.H
        loop = [P(x, y)[:2] for x, y in ((w + 12, 4), (15, 4), (4, h / 2), (15, h - 4), (w + 12, h - 4))]
        colour = (0.215, 0.018, 0.012) if chosen else (0.150, 0.064, 0.026)
        plate(loop[::-1], 0.12, material("Strip", colour, 0.6, coat=0.1, vary=0.40, scale=2.2), 0.035, z=0.02)
        inner = [P(x, y, 0.03) for x, y in ((w + 12, 9.5), (17.5, 9.5), (10, h / 2), (17.5, h - 9.5), (w + 12, h - 9.5))]
        tube(inner, px(0.75), ui.bright_gold() if chosen else ui.old_gold(), 6)
        thread = material("Thread", (0.50, 0.34, 0.15) if chosen else (0.30, 0.19, 0.085), 0.8)
        for y in (6.6, h - 6.6):
            for k in range(int((w - 18) / 6.5)):
                tube([P(19 + k * 6.5, y, 0.035), P(22.6 + k * 6.5, y, 0.035)], px(0.55), thread, 6)
    return draw


# ------------------------------------------------------------------------------------------------- drawn on the pages

def compass(sheet):
    """For the map that is still empty."""
    w, h = sheet.w / DETAIL, sheet.h / DETAIL
    x, y, r = w / 2, h / 2, min(w, h) / 2 - 16
    for q, thick in ((1.0, 1.8), (0.955, 0.8), (0.70, 1.1), (0.24, 1.2)):
        sheet.circle(x, y, r * q, thick)
    for k in range(72):
        a = k * math.tau / 72
        sheet.line([(x + math.cos(a) * r * q, y + math.sin(a) * r * q) for q in (0.955, 0.90 if k % 6 else 0.84)], 0.8 if k % 6 else 1.5)
    for first, long, wide in ((45, 0.66, 0.13), (0, 0.93, 0.17)):
        for k in range(4):
            a = math.radians(first + 90 * k)
            tip = (x + math.sin(a) * r * long, y - math.cos(a) * r * long)
            for s in (-1, 1):
                b = a + s * math.pi / 4
                corner = (x + math.sin(b) * r * wide, y - math.cos(b) * r * wide)
                sheet.line([(x, y), tip, corner, (x, y)], 1.3)
                if s > 0:
                    # Hatched, as a pen makes a shadow.
                    for t in np.linspace(0.04, 0.96, int(r * long / 3.2)):
                        p = (x + (tip[0] - x) * t, y + (tip[1] - y) * t)
                        near = min(t / 0.18, (1 - t) / 0.82)
                        q = (p[0] + (corner[0] - (x + (tip[0] - x) * 0.13)) * near, p[1] + (corner[1] - (y + (tip[1] - y) * 0.13)) * near)
                        sheet.line([p, q], 0.8, 0.8)


def lines(sheet):
    """For quests that still have to be written down."""
    w, h = sheet.w / DETAIL, sheet.h / DETAIL
    for k in range(int(h // 46)):
        y = 34 + k * 46
        sheet.line([(34 + (w - 40) * t, y + 0.5 * math.sin(t * 19 + k)) for t in np.linspace(0, 1, 60)], 0.9, 0.55)
        for a in range(5):
            t = a * math.tau / 5
            sheet.dot(14 + math.sin(t) * 4.6, y - 7 - math.cos(t) * 4.6, 2.5, 0.75)
        sheet.dot(14, y - 7, 1.5, 1.0)


def title_line(sheet):
    """Under the name of a page."""
    w, h = sheet.w / DETAIL, sheet.h / DETAIL
    y = h / 2
    for s in (-1, 1):
        X = lambda d: w / 2 + s * d
        sheet.line([(X(16 + (w / 2 - 22) * t), y + 2.6 * math.sin(t * 7) * (1 - t)) for t in np.linspace(0, 1, 60)], lambda t: 2.4 * (1 - t) + 0.5)
        for d, up in ((34, -1), (52, 1), (72, -1), (94, 1)):
            sheet.line([(X(d), y), (X(d + 5), y + up * 5), (X(d + 12), y + up * 6)], lambda t: 3.4 * math.sin(math.pi * (0.15 + 0.7 * t)))
    for k in range(5):
        a = k * math.tau / 5
        sheet.dot(w / 2 + math.sin(a) * 4.8, y - math.cos(a) * 4.8, 2.7)
    sheet.dot(w / 2, y, 1.5)


def slot_page():
    """An empty place in the bag: a square that was drawn, and a little worn."""
    ui.plate(ui.rounded(4, 5), 0.03, material("Worn", (0.33, 0.205, 0.090), 0.9, vary=0.22, scale=3), 0.004)
    ui.line(ui.rounded, 3.6, 5, 1.0, material("Pen", (0.050, 0.022, 0.009), 0.9), 0.0)
    ui.line(ui.rounded, 7.6, 3, 0.4, material("Pen", (0.050, 0.022, 0.009), 0.9), 0.01)


# --------------------------------------------------------------------------------------------------------------- output

def save(name, data):
    h, w = data.shape[:2]
    image = bpy.data.images.new("Out", w, h, alpha=True)
    image.pixels.foreach_set(np.clip(data[::-1], 0, 1).astype(np.float32).ravel())
    os.makedirs(ROOT, exist_ok=True)
    image.filepath_raw, image.file_format = os.path.join(ROOT, name + ".png"), "PNG"
    image.save()
    print("BOOK", name, w, h)


def on_table(data):
    """The shadow that a thick book throws."""
    alpha = data[..., 3:]
    far = 9 * DETAIL
    moved = np.roll(np.roll(alpha, 5 * DETAIL, 0), 3 * DETAIL, 1)
    dark = np.zeros_like(data)
    dark[..., :3] = (0.02, 0.008, 0.004)
    dark[..., 3:] = np.clip(art.blurred(moved, far / 2) * 0.8, 0, 0.8)
    return art.over(data, dark)


INKED = {"Compass": (330, 330, compass), "Lines": (462, 420, lines), "TitleLine": (300, 24, title_line)}


def main():
    wanted = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    use = lambda name: not wanted or name in wanted
    if use("Book"):
        ui.W, ui.H = 1212, 652
        art.start(ui.W * DETAIL, ui.H * DETAIL, ui.W / ui.UNIT)
        ui.warm_light()
        book()
        save("Book", on_table(art.finished(1.2, 0)))
    for name, draw in (("Bookmark", bookmark(False)), ("BookmarkChosen", bookmark(True)), ("Slot", slot_page)):
        if use(name):
            ui.W, ui.H = (76, 76) if name == "Slot" else (150, 56)
            art.start(ui.W * 4, ui.H * 4, ui.W / ui.UNIT)
            ui.warm_light()
            draw()
            os.makedirs(ROOT, exist_ok=True)
            art.write(os.path.join(ROOT, name + ".svg"), art.finished(0.6 if name == "Slot" else 2.2, 0), (ui.W, ui.H))
            print("BOOK", name)
    for name, (w, h, draw) in INKED.items():
        if use(name):
            sheet = Sheet(w, h, len(name))
            draw(sheet)
            data = np.zeros((sheet.h, sheet.w, 4), np.float32)
            data[..., :3], data[..., 3] = INK, sheet.worn() * 0.9
            save(name, data)


if __name__ == "__main__":
    main()
