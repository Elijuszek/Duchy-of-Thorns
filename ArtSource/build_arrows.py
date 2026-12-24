"""Models the arrows that fly, stick and break, and renders them, with the light of the icons.

    blender --background --factory-startup --python ArtSource/build_arrows.py

It writes Sprites/Projectiles/Arrows.png, 128 x 64 pixels. An arrow is 64 x 16 and points to the right: a normal one, a
fire arrow and a stun arrow under each other, and beside each the same without its head, for when it sticks in something.
The last row has three splinters of 32 x 16. In the game they are drawn at a bit more than half that size.
"""
import math
import os
import sys

sys.dont_write_bytecode = True
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy
import numpy as np

import build_icons as art
from build_icons import at, light, material, mesh, steel, tube

TARGET = os.path.join(art.HERE, "..", "Sprites", "Projectiles", "Arrows.png")
WIDE, TALL = 128, 64
DETAIL = 4  # Rendered this many times larger.
VIEW = 2.2  # How much of the world 64 pixels show.
BACK, TIP = -1.0, 1.0


def shaft_wood(): return material("Shaft", (0.52, 0.27, 0.09), 0.5, vary=0.3)
def feather(name, colour): return material(name, colour, 0.7, dark=0.8)
def white(): return feather("White feather", (0.80, 0.76, 0.66))
def red(): return feather("Red feather", (0.62, 0.030, 0.025))
def blue(): return feather("Blue feather", (0.05, 0.16, 0.62))


def shaft(vane, start=BACK, end=TIP - 0.30):
    tube([(start, 0, 0), (end, 0, 0)], 0.052, shaft_wood())
    # Two feathers, that lean back.
    for side in (-1, 1):
        mesh([(BACK + 0.02, 0, 0.03), (BACK - 0.06, side * 0.17, 0.05), (BACK + 0.26, side * 0.17, 0.05), (BACK + 0.46, 0, 0.03)], [(0, 1, 2, 3)], vane, False)
    tube([(BACK + 0.46, 0, 0), (BACK + 0.52, 0, 0)], 0.062, art.red())
    tube([(BACK - 0.05, 0, 0), (BACK + 0.02, 0, 0)], 0.062, art.red())


def head(metal):
    mesh([(TIP + 0.02, 0, 0), (TIP - 0.38, 0.17, 0), (TIP - 0.28, 0, 0.02), (TIP - 0.38, -0.17, 0), (TIP - 0.20, 0, 0.09)],
         [(0, 1, 4), (1, 2, 4), (2, 3, 4), (3, 0, 4)], metal, False)


def normal():
    shaft(white())
    head(steel())


def fire():
    shaft(red())
    head(steel())
    # A rag with burning oil, behind the head.
    tube([(TIP - 0.56, 0, 0), (TIP - 0.46, 0, 0), (TIP - 0.34, 0, 0)], lambda t: 0.09 + 0.03 * math.sin(math.pi * t), light("fire", 1.6))


def stun():
    shaft(blue())
    head(light("gold", 1.1))


def splinter(*points):
    """A piece of a shaft with a jagged end."""
    def draw():
        tube([(x, y, 0) for x, y in points], 0.055, shaft_wood())
        x, y = points[-1]
        for k in (-1, 1):
            tube([(x - 0.04, y + 0.02 * k, 0.02), (x + 0.10 + 0.05 * k, y + 0.05 * k, 0.02)], lambda t: 0.035 * (1 - 0.8 * t), shaft_wood())
    return draw


def broken_head():
    with at(-0.72, 0):
        head(steel())
        tube([(TIP - 0.50, 0, 0), (TIP - 0.30, 0, 0)], 0.052, shaft_wood())


def broken_feathers():
    with at(0.70, 0):
        shaft(white(), end=BACK + 0.62)


def small(data):
    """Average colours by how much of a pixel they fill."""
    h, w = data.shape[0] // DETAIL, data.shape[1] // DETAIL
    data = np.concatenate((data[..., :3] * data[..., 3:], data[..., 3:]), axis=2).reshape(h, DETAIL, w, DETAIL, 4).mean(axis=(1, 3))
    data[..., :3] /= np.maximum(data[..., 3:], 1e-5)
    return data


def main():
    sheet = np.zeros((TALL, WIDE, 4), dtype=np.float32)

    def place(draw, x, y, wide):
        art.start(wide * DETAIL, 16 * DETAIL, VIEW * wide / 64)
        draw()
        sheet[y:y + 16, x:x + wide] = small(art.finished(DETAIL * 0.8, 0.5))
    for row, (draw, vane) in enumerate(((normal, white), (fire, red), (stun, blue))):
        place(draw, 0, row * 16, 64)
        place(lambda: shaft(vane()), 64, row * 16, 64)
    for column, draw in enumerate((broken_head, splinter((-0.26, -0.03), (0.16, 0.03)), broken_feathers)):
        place(draw, column * 32, 48, 32)
    image = bpy.data.images.new("Arrows", WIDE, TALL, alpha=True)
    image.pixels.foreach_set(np.clip(sheet[::-1], 0, 1).astype(np.float32).ravel())
    image.filepath_raw, image.file_format = TARGET, "PNG"
    image.save()
    print("WROTE", TARGET)


if __name__ == "__main__":
    main()
