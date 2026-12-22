"""Makes the background of the skill tree: the sky, the rune rings and the stars.

Run from the project folder:
    blender --background --factory-startup --python ArtSource/build_skill_tree.py -- [sky|ring|core|stars]

Without a name it makes all of them, in Sprites/UI/SkillTree.
"""
import math
import os
import random
import sys

import bpy
import numpy as np

OUT = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "Sprites", "UI", "SkillTree")


def new_scene(size, width, transparent, samples):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.samples = samples
    scene.cycles.use_denoising = transparent
    scene.render.resolution_x = scene.render.resolution_y = size
    scene.render.film_transparent = transparent
    scene.render.dither_intensity = 1.0
    scene.view_settings.view_transform = "Standard"
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGBA" if transparent else "RGB"
    camera = bpy.data.objects.new("Camera", bpy.data.cameras.new("Camera"))
    camera.data.type = "ORTHO"
    camera.data.ortho_scale = width
    camera.location = (0, 0, 10)
    scene.collection.objects.link(camera)
    scene.camera = camera
    return scene


def render(scene, name):
    scene.render.filepath = os.path.join(OUT, name + ".png")
    bpy.ops.render.render(write_still=True)


# --- The sky: mist in the colour of each class, where its branch is -------------------------------------------

def sky():
    scene = new_scene(2048, 2, False, 4)
    bpy.ops.mesh.primitive_plane_add(size=2)
    material = bpy.data.materials.new("Sky")
    material.use_nodes = True
    tree = material.node_tree
    tree.nodes.clear()
    link = tree.links.new

    def node(kind, **values):
        made = tree.nodes.new(kind)
        for key, value in values.items():
            setattr(made, key, value)
        return made

    def math_node(operation, a, b, clamp=False):
        made = node("ShaderNodeMath", operation=operation, use_clamp=clamp)
        for index, value in enumerate((a, b)):
            if isinstance(value, (int, float)):
                made.inputs[index].default_value = value
            else:
                link(value, made.inputs[index])
        return made.outputs[0]

    place = node("ShaderNodeTexCoord").outputs["Object"]

    def noise(scale, seed, detail=9, rough=0.58, warp=1.2):
        made = node("ShaderNodeTexNoise", noise_dimensions="4D")
        made.inputs["Scale"].default_value = scale
        made.inputs["W"].default_value = seed
        made.inputs["Detail"].default_value = detail
        made.inputs["Roughness"].default_value = rough
        made.inputs["Distortion"].default_value = warp
        link(place, made.inputs["Vector"])
        return made.outputs[0]

    def near(x, y, radius):
        distance = node("ShaderNodeVectorMath", operation="DISTANCE")
        link(place, distance.inputs[0])
        distance.inputs[1].default_value = (x, y, 0)
        ramp = node("ShaderNodeMapRange", interpolation_type="SMOOTHERSTEP")
        ramp.inputs["From Max"].default_value = radius
        ramp.inputs["To Min"].default_value = 1
        ramp.inputs["To Max"].default_value = 0
        link(distance.outputs["Value"], ramp.inputs["Value"])
        return ramp.outputs[0]

    def wisps(scale, seed, low, high, power):
        ramp = node("ShaderNodeMapRange")
        ramp.inputs["From Min"].default_value = low
        ramp.inputs["From Max"].default_value = high
        link(noise(scale, seed), ramp.inputs["Value"])
        return math_node("POWER", ramp.outputs[0], power)

    total = None

    def add(color, strength):
        nonlocal total
        light = node("ShaderNodeEmission")
        light.inputs["Color"].default_value = (*color, 1)
        if isinstance(strength, (int, float)):
            light.inputs["Strength"].default_value = strength
        else:
            link(strength, light.inputs["Strength"])
        if total is None:
            total = light.outputs[0]
        else:
            both = node("ShaderNodeAddShader")
            link(total, both.inputs[0])
            link(light.outputs[0], both.inputs[1])
            total = both.outputs[0]

    # The same colour as SkillTreeBack in the theme, which goes on outside this picture.
    add((0.0030, 0.0027, 0.0070), 1)
    inside = near(0, 0, 0.98)
    add((0.030, 0.022, 0.085), math_node("MULTIPLY", inside, wisps(1.6, 3, 0.30, 0.75, 1.4)))
    # Warrior lower left, mage at the top, ranger lower right. The branches begin at about 0.42.
    for angle, color, seed in ((210, (0.55, 0.045, 0.03), 11), (90, (0.035, 0.13, 0.65), 23), (330, (0.04, 0.34, 0.085), 37)):
        x, y = math.cos(math.radians(angle)) * 0.34, math.sin(math.radians(angle)) * 0.34
        mask = near(x, y, 0.52)
        add(color, math_node("MULTIPLY", mask, wisps(2.6, seed, 0.38, 0.80, 1.7)))
        add([min(c * 1.5 + 0.03, 1) for c in color], math_node("MULTIPLY", math_node("POWER", mask, 2), wisps(6.5, seed + 1, 0.50, 0.85, 2.2)))
    # Between two classes their colours mix.
    for angle, color, seed in ((150, (0.26, 0.05, 0.42), 51), (30, (0.03, 0.28, 0.32), 63), (270, (0.36, 0.17, 0.03), 77)):
        x, y = math.cos(math.radians(angle)) * 0.28, math.sin(math.radians(angle)) * 0.28
        add(color, math_node("MULTIPLY", near(x, y, 0.32), wisps(3.4, seed, 0.40, 0.82, 1.9)))
    add((0.70, 0.42, 0.10), math_node("MULTIPLY", near(0, 0, 0.17), wisps(5, 91, 0.25, 0.85, 1.3)))

    output = node("ShaderNodeOutputMaterial")
    link(total, output.inputs["Surface"])
    bpy.context.object.data.materials.append(material)
    render(scene, "Sky")


# --- Golden rings with runes ----------------------------------------------------------------------------------

def gold(name, color, glow, roughness=0.35):
    material = bpy.data.materials.new(name)
    material.use_nodes = True
    shader = material.node_tree.nodes["Principled BSDF"]
    shader.inputs["Base Color"].default_value = (*color, 1)
    shader.inputs["Metallic"].default_value = 1
    shader.inputs["Roughness"].default_value = roughness
    shader.inputs["Emission Color"].default_value = (*color, 1)
    shader.inputs["Emission Strength"].default_value = glow
    return material


def light_from_the_middle(scene, height, power):
    """The same from every side, so that a quarter of a ring can be turned to make the others."""
    light = bpy.data.objects.new("Light", bpy.data.lights.new("Light", "POINT"))
    light.location = (0, 0, height)
    light.data.energy = power
    light.data.shadow_soft_size = 0.2
    light.data.color = (1, 0.86, 0.62)
    scene.collection.objects.link(light)
    world = bpy.data.worlds.new("World")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs["Color"].default_value = (0.30, 0.26, 0.36, 1)
    scene.world = world


def lines(scene, name, paths, width, material, closed=False):
    curve = bpy.data.curves.new(name, "CURVE")
    curve.dimensions = "3D"
    curve.bevel_depth = width / 2
    curve.bevel_resolution = 3
    curve.use_fill_caps = True
    for path in paths:
        spline = curve.splines.new("POLY")
        spline.points.add(len(path) - 1)
        for point, (x, y) in zip(spline.points, path):
            point.co = (x, y, 0, 1)
        spline.use_cyclic_u = closed
    thing = bpy.data.objects.new(name, curve)
    thing.data.materials.append(material)
    scene.collection.objects.link(thing)


def ring(scene, radius, width, material):
    steps = 512
    lines(scene, "Ring", [[polar(radius, 360 * i / steps) for i in range(steps)]], width, material, closed=True)


def polar(radius, degrees):
    return radius * math.cos(math.radians(degrees)), radius * math.sin(math.radians(degrees))


# Own signs of straight strokes, in a box from (-0.5, -1) to (0.5, 1). Not real runes: some of those are used by hate groups.
RUNES = [
    [[(-0.45, -1), (-0.45, 1)], [(0.45, -1), (0.45, 1)], [(-0.45, 0), (0.45, 0)], [(0, 0), (0, 1)]],
    [[(0, -1), (0.45, -0.3), (0, 0.4), (-0.45, -0.3), (0, -1)], [(0, 0.4), (0, 1)]],
    [[(-0.45, 1), (0, 0.3), (0.45, 1)], [(-0.45, -1), (0, -0.3), (0.45, -1)]],
    [[(-0.4, -1), (-0.4, 1), (0.4, 0.5), (-0.4, 0)], [(0.4, 0.5), (0.4, -1)]],
    [[(-0.45, 1), (0.45, 1), (0, 0.2), (0, -1)]],
    [[(0, -1), (0, 1)], [(-0.45, 0.6), (0.45, 0.6)], [(-0.45, -0.6), (0.45, -0.6)]],
    [[(-0.45, -1), (0, 1), (0.45, -1)], [(-0.22, 0), (0.22, 0)]],
    [[(0.4, 1), (-0.4, 0.4), (-0.4, -0.4), (0.4, -1)], [(-0.4, 0), (0.3, 0)]],
    [[(-0.45, -1), (-0.45, 1), (0, 0.4), (0.45, 1), (0.45, -1)]],
    [[(0, 1), (0.45, 0.5), (0, 0), (-0.45, 0.5), (0, 1)], [(-0.45, -0.7), (0.45, -0.7)]],
    [[(-0.45, 1), (-0.45, -1), (0.45, -1), (0.45, 0)]],
    [[(-0.45, -1), (0.45, 1)], [(-0.45, 1), (-0.45, 0.2)], [(0.45, -1), (0.45, -0.2)]],
]


def runes(scene, radius, height, count, first, material, width):
    for index in range(count):
        angle = first + 360 * index / count
        turn = math.radians(angle - 90)
        x, y = polar(radius, angle)
        paths = [[(x + (px * math.cos(turn) - py * math.sin(turn)) * height / 2, y + (px * math.sin(turn) + py * math.cos(turn)) * height / 2)
                  for px, py in path] for path in RUNES[index % len(RUNES)]]
        lines(scene, "Rune", paths, width, material)


def diamonds(scene, radius, size, count, first, material):
    for index in range(count):
        x, y = polar(radius, first + 360 * index / count)
        bpy.ops.mesh.primitive_cone_add(vertices=4, radius1=size, radius2=0, depth=size * 0.7, location=(x, y, 0.004), rotation=(0, 0, math.radians(first + 360 * index / count)))
        bpy.context.object.data.materials.append(material)


def quarter_ring():
    """The upper right quarter. The radius is 1, which is 1620 in the tree."""
    scene = new_scene(1536, 1, True, 48)
    scene.camera.location = (0.5, 0.5, 10)
    light_from_the_middle(scene, 1.1, 26)
    bright, thin, sign = gold("Gold", (0.80, 0.50, 0.16), 0.10), gold("Thin", (0.62, 0.40, 0.16), 0.12), gold("Sign", (1.0, 0.72, 0.30), 0.85)
    ring(scene, 0.985, 0.010, bright)
    ring(scene, 0.970, 0.003, thin)
    ring(scene, 0.905, 0.003, thin)
    ring(scene, 0.892, 0.007, bright)
    runes(scene, 0.9375, 0.040, 48, 3.75, sign, 0.0036)
    lines(scene, "Ticks", [[polar(0.892, a), polar(0.880 if a % 7.5 else 0.868, a)] for a in np.arange(0, 360, 1.5)], 0.0018, thin)
    diamonds(scene, 0.892, 0.020, 12, 0, bright)
    diamonds(scene, 0.985, 0.013, 24, 7.5, bright)
    # Four triangles between twelve points.
    lines(scene, "Star", [[polar(0.868, 30 * i), polar(0.868, 30 * i + 120)] for i in range(12)], 0.0016, thin)
    render(scene, "RuneRing")


def core():
    """The ring around the common skills. The radius is 1, which is 360 in the tree."""
    scene = new_scene(1024, 2, True, 48)
    light_from_the_middle(scene, 1.1, 26)
    bright, thin, sign = gold("Gold", (0.80, 0.50, 0.16), 0.10), gold("Thin", (0.62, 0.40, 0.16), 0.12), gold("Sign", (1.0, 0.72, 0.30), 0.85)
    ring(scene, 0.965, 0.022, bright)
    ring(scene, 0.930, 0.006, thin)
    ring(scene, 0.795, 0.006, thin)
    ring(scene, 0.770, 0.012, bright)
    runes(scene, 0.8625, 0.085, 24, 7.5, sign, 0.010)
    diamonds(scene, 0.965, 0.038, 6, 30, bright)
    lines(scene, "Star", [[polar(0.77, 60 * i), polar(0.77, 60 * i + 120)] for i in range(6)], 0.006, thin)
    render(scene, "RuneCore")


# --- Stars, as a tile -----------------------------------------------------------------------------------------

def stars():
    size = 512
    rng = random.Random(7)
    picture = np.zeros((size, size, 4), dtype=np.float32)
    picture[..., :3] = 0.5
    axis = np.arange(size)

    def star(x, y, radius, strength, color, rays):
        # Distances go round the edges, so the tile repeats without a seam.
        dx = (axis - x + size / 2) % size - size / 2
        dy = (axis - y + size / 2) % size - size / 2
        gx, gy = np.meshgrid(dx, dy)
        light = np.exp(-(gx ** 2 + gy ** 2) / (2 * radius ** 2))
        if rays:
            light = np.maximum(light, 0.7 * np.exp(-np.abs(gx) / (radius * 3.2) - np.abs(gy) / 0.7))
            light = np.maximum(light, 0.7 * np.exp(-np.abs(gy) / (radius * 3.2) - np.abs(gx) / 0.7))
        light = light * strength
        over = light > picture[..., 3]
        picture[over, :3] = color
        picture[..., 3] = np.maximum(picture[..., 3], light)

    def look():
        # The shader makes them twinkle: red is the moment of each star, green goes from cold to warm.
        return rng.random(), rng.choice((0, 0.15, 0.4, 1)), 0

    for _ in range(150):
        star(rng.uniform(0, size), rng.uniform(0, size), rng.uniform(0.55, 0.95), rng.uniform(0.12, 0.65), look(), False)
    for _ in range(7):
        star(rng.uniform(0, size), rng.uniform(0, size), rng.uniform(1.3, 1.9), rng.uniform(0.7, 0.95), look(), True)
    image = bpy.data.images.new("Stars", size, size, alpha=True)
    image.pixels.foreach_set(picture.ravel())
    image.filepath_raw = os.path.join(OUT, "Stars.png")
    image.file_format = "PNG"
    image.save()


PARTS = {"sky": sky, "ring": quarter_ring, "core": core, "stars": stars}
chosen = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
for part in chosen or PARTS:
    PARTS[part]()
