"""Writes a scene for every picture of a building, wall and gate, from what build_buildings.py measured.

    python ArtSource/write_building_scenes.py

Run it after build_buildings.py. The scenes go to Scenes/World/Buildings/City. They inherit CityBuilding.tscn, CityRoom.tscn,
Watchtower.tscn, WallPiece.tscn or Gate.tscn, so change those by hand and leave the ones in City to this script.
"""
import json
import os
import struct

HERE = os.path.dirname(os.path.abspath(__file__))
GAME = os.path.join(HERE, "..")
PICTURES = "Sprites/World/Buildings"
TARGET = "Scenes/World/Buildings/City"
# How deep a wall is, and from how far a way through it begins: enough for somebody to stand there.
DEEP = {"Across": 30, "Along": {1: 30, 2: 46, 3: 46}}
WAY = 22
WALL_HEIGHTS = {1: 77, 2: 88, 3: 102}
# How wide the pictures in Glow.tscn and Glint.tscn are.
GLOW = 64
# What has walls of stone at the height of an arrow. It breaks on these, and sticks in the others. The door of a gate is always of wood.
STONE = {"Alchemist3", "Alchemist4", "Archery3", "Archery4", "Barracks3", "Barracks4", "Blacksmith3", "Blacksmith4", "House2", "House3", "MainBuilding3", "MainBuilding4",
         "OtherHouse3", "Stables3", "Watchtower2", "Watchtower3", "WizardTower2", "WizardTower3", "WizardTower4", "GateAcross2", "GateAcross3", "GateAlong2", "GateAlong3",
         "WallAcross2", "WallAcross3", "WallAlong2", "WallAlong3", "WallCorner2", "WallCorner3"}


def size_of(picture):
    with open(os.path.join(GAME, PICTURES, picture + ".png"), "rb") as f:
        return struct.unpack(">II", f.read(24)[16:])


def vector(x, y):
    return f"Vector2({x:g}, {y:g})"


class Scene:
    """Collects resources and nodes, and writes them as a file."""

    def __init__(self, name, base):
        self.name, self.files, self.parts, self.nodes, self.root = name, [], [], [], []
        self.base = self.file("PackedScene", f"res://{base}")

    def file(self, kind, path):
        entry = (kind, path)
        if entry not in self.files:
            self.files.append(entry)
        return f'ExtResource("{self.files.index(entry) + 1}")'

    def picture(self, name):
        return self.file("Texture2D", f"res://{PICTURES}/{name}.png")

    def part(self, kind, *lines):
        self.parts.append((kind, lines))
        return f'SubResource("Part_{len(self.parts)}")'

    def node(self, name, *lines, parent=".", kind=None):
        """A kind is the name of a class, or a scene. Without one it is a node that the base has."""
        self.nodes.append((name, kind, parent, lines))

    def sprite(self, name, picture, at, *lines, parent=".", kind=None):
        """The pictures are measured from the origin of the building, to their upper left corner."""
        self.node(name, *lines, f"texture = {self.picture(picture)}", *(["centered = false"] if kind else []), f"offset = {vector(*at)}", parent=parent, kind=kind)

    def write(self):
        text = "[gd_scene format=3]\n\n"
        for n, (kind, path) in enumerate(self.files):
            text += f'[ext_resource type="{kind}" path="{path}" id="{n + 1}"]\n'
        for n, (kind, lines) in enumerate(self.parts):
            text += f'\n[sub_resource type="{kind}" id="Part_{n + 1}"]\n' + "".join(line + "\n" for line in lines)
        groups = ' groups=["Stone"]' if self.name in STONE else ""
        text += f'\n[node name="{self.name}"{groups} instance={self.base}]\n' + "".join(line + "\n" for line in self.root)
        for name, kind, parent, lines in self.nodes:
            scene = kind is not None and kind.startswith("ExtResource")
            text += f'\n[node name="{name}"' + (f' type="{kind}"' if kind and not scene else "") + f' parent="{parent}"' + (f" instance={kind}" if scene else "") + "]\n"
            text += "".join(line + "\n" for line in lines)
        with open(os.path.join(GAME, TARGET, self.name + ".tscn"), "w", encoding="utf-8", newline="\n") as f:
            f.write(text)


def walls(scene, polygons, name="Wall"):
    for n, polygon in enumerate(polygons):
        points = ", ".join(f"{x:g}, {y:g}" for x, y in polygon)
        scene.node(f"{name}{n + 1}", f"polygon = PackedVector2Array({points})", kind="CollisionPolygon2D")


def flags(scene, data, parent="Outside", shift=0):
    """They hang on the right of their pole, which ends in a ball."""
    for n, flag in enumerate(data["flags"]):
        x, y = flag["at"]
        picture = "Flag" if flag["big"] else "Pennant"
        scene.sprite(f"Flag{n + 1}", picture, (round(x) + 1, round(y) + shift + 1), f'material = {scene.file("Material", "res://Material/Shaders/FlagWave.tres")}', parent=parent, kind="Sprite2D")


def smoke(scene, data):
    for n, (x, y) in enumerate(data["smoke"]):
        scene.node(f"Smoke{n + 1}", f"position = {vector(round(x), round(y))}", parent="Outside", kind=scene.file("PackedScene", "res://Scenes/World/Decorations/ChimneySmoke.tscn"))


def glows(scene, data):
    """What the best level of a building has: light at its windows, lamps and crystals, sparks, a fire at night."""
    kinds = [glow["kind"] for glow in data.get("glows", [])]
    for n, glow in enumerate(data.get("glows", [])):
        kind = glow["kind"]
        lines = [f"position = {vector(*map(round, glow['at']))}"]
        if glow["wide"]:
            lines += [f"modulate = Color({', '.join(f'{c:g}' for c in glow['colour'])}, 1)", f"scale = {vector(*[round(glow['wide'] / GLOW, 2)] * 2)}"]
        if glow["day"]:
            lines.append(f"instance_shader_parameters/day = {glow['day']:g}")
        scene.node(f"{kind}{kinds[:n].count(kind) + 1}", *lines, parent="Outside", kind=scene.file("PackedScene", f"res://Scenes/World/Decorations/{kind}.tscn"))


def rectangle(scene, width, height, local=False):
    return scene.part("RectangleShape2D", *(["resource_local_to_scene = true"] if local else []), f"size = {vector(width, height)}")


def building(data):
    name = data["name"]
    room = "Inside" in data
    scene = Scene(name, "Scenes/World/Buildings/CityRoom.tscn" if room else "Scenes/World/Buildings/CityBuilding.tscn")
    scene.sprite("Shadow", name + "Shadow", data["Shadow"])
    scene.sprite("Outside", name, data["Outside"])
    front = max(y for polygon in data["walls"] for _, y in polygon)
    x, y = data.get("doorstep", (0, 0))
    scene.node("Doorstep", f"position = {vector(round(x), round(y if room else front + 18))}")
    if room:
        scene.sprite("Door", name + "Door", data["Door"], parent="Outside")
        scene.sprite("Inside", name + "Inside", data["Inside"])
        scene.node("TraderSpot", f"position = {vector(*map(round, data['trader']))}")
        (x0, y0), (x1, y1) = data["doorway"]
        scene.node("Doorway", f"position = {vector((x0 + x1) / 2, (y0 + y1) / 2)}", f"shape = {rectangle(scene, x1 - x0, y1 - y0)}")
        scene.node("Room", "polygon = PackedVector2Array(" + ", ".join(f"{x:g}, {y:g}" for x, y in data["room"]) + ")", parent="InsideArea")
    walls(scene, data["walls"])
    flags(scene, data)
    smoke(scene, data)
    glows(scene, data)
    return scene


def watchtower(data):
    name = data["name"]
    scene = Scene(name, "Scenes/World/City/Watchtower.tscn")
    (left, back), (right, front) = data["tower"]
    deep = front - back
    (px0, py0), (px1, py1) = data["platform"]
    (hx0, hy0), (hx1, hy1) = data["hatch"]
    # Feet stay this far from the edge of the platform.
    margin = 8
    platform = (px0 + margin, py0 + margin + 4, px1 - margin, max(py1, hy1) - 2)
    middle = (hx0 + hx1) / 2
    # One archer for each level: at both sides, and in the middle in front of them.
    row = (py0 + py1) / 2 + 6
    posts = [(px0 + 24, row), (px1 - 24, row), ((px0 + px1) / 2, row + 14)]
    scene.root = [
        f"platform = Rect2({platform[0]:g}, {platform[1]:g}, {platform[2] - platform[0]:g}, {platform[3] - platform[1]:g})",
        f"hatch = Rect2({hx0:g}, {hy0:g}, {hx1 - hx0:g}, {hy1 - hy0:g})",
        f"arrival = {vector(middle, (hy0 + hy1) / 2)}",
        "posts = PackedVector2Array(" + ", ".join(f"{x:g}, {y:g}" for x, y in posts) + ")",
    ]
    scene.sprite("Shadow", name + "Shadow", data["Shadow"])
    scene.sprite("Outside", name, data["Outside"])
    scene.sprite("Front", name + "Front", data["Front"])
    # The door, or the ladder, is a niche in the front that is just wide enough for the player.
    wide, niche = 17, 20
    walls(scene, [[(left, 0), (-wide, 0), (-wide, -niche), (wide, -niche), (wide, 0), (right, 0), (right, -deep), (left, -deep)]])
    scene.node("CollisionShape2D", f"position = {vector(0, -niche + 5)}", f"shape = {rectangle(scene, wide * 2, 8)}", parent="Door")
    flags(scene, data)
    glows(scene, data)
    return scene


def corner(data):
    scene = Scene(data["name"], "Scenes/World/Buildings/CityBuilding.tscn")
    scene.root = ["collision_layer = 72"]
    scene.sprite("Shadow", data["name"] + "Shadow", data["Shadow"])
    scene.sprite("Outside", data["name"], data["Outside"])
    walls(scene, data["walls"])
    flags(scene, data)
    return scene


def wall(level, along):
    """A straight piece. Its script shows as much of the pictures as it is long, so here they have no length."""
    name = f"Wall{'Along' if along else 'Across'}{level}"
    scene = Scene(name, "Scenes/World/City/WallPiece.tscn")
    if along:
        scene.root = ["isAlong = true"]
    for node, state in (("Whole", "Whole"), ("Damaged", "Damaged"), ("Broken", "Rubble"), ("Shadow", "WholeShadow")):
        if not along and node == "Shadow":
            continue
        with open(os.path.join(HERE, "Buildings", f"{name}{state.replace('Shadow', '')}.json"), encoding="utf-8") as f:
            x, y = json.load(f)["Shadow" if node == "Shadow" else "Outside"]
        width, height = size_of(name + state)
        scene.sprite(node, name + state, (x, y + height / 2) if along else (0, y), f"region_rect = Rect2(0, 0, {width}, {height})")
    deep = DEEP["Along"][level] if along else DEEP["Across"]
    high = WALL_HEIGHTS[level]
    reach = deep / 2 + WAY
    if along:
        # The west side of a fence of wood is thinner than the platform behind it.
        middle = 6 if level == 1 else 0
        scene.node("Shape", f"position = {vector(middle, 0)}", f"shape = {rectangle(scene, deep, 100, True)}")
        scene.node("Way", f"position = {vector(middle, 0)}", f"start_position = {vector(-reach, 0)}", f"end_position = {vector(reach, 0)}")
        scene.node("HealthBar", "offset_left = -32.0", f"offset_top = {-high - 20:g}", "offset_right = 32.0", f"offset_bottom = {-high - 4:g}")
        with open(os.path.join(HERE, "Buildings", f"WallEnd{level}.json"), encoding="utf-8") as f:
            scene.sprite("End", f"WallEnd{level}", json.load(f)["Outside"], "z_index = 2", kind="Sprite2D")
    else:
        scene.node("Shape", f"position = {vector(0, -deep / 2)}", f"shape = {rectangle(scene, 100, deep, True)}")
        scene.node("Way", f"position = {vector(0, -deep / 2)}", f"start_position = {vector(0, reach)}", f"end_position = {vector(0, -reach)}")
        scene.node("HealthBar", "offset_left = -32.0", f"offset_top = {-high - 60:g}", "offset_right = 32.0", f"offset_bottom = {-high - 44:g}")
    return scene


def gate(data):
    name, along = data["name"], "Along" in data["name"]
    scene = Scene(name, "Scenes/World/City/Gate.tscn")
    scene.sprite("Shadow", name + "Shadow", data["Shadow"])
    if along:
        # Everything stands on its own line, so people in the road are behind the front tower and before the other one.
        fronts = sorted(max(y for _, y in polygon) for polygon in data["walls"])
        backs = sorted(min(y for _, y in polygon) for polygon in data["walls"])
        line = round(fronts[0])
        road = backs[1] - fronts[0]
        middle = (backs[1] + fronts[0]) / 2
        scene.sprite("Back", name + "Back", (data["Back"][0], data["Back"][1] - line), f"position = {vector(0, line)}", "z_index = 2", kind="Sprite2D")
        shape, at, reach = (26, road), (0, middle), vector(13 + WAY + 6, 0)
        closed = (data["Closed"][0], data["Closed"][1] - round(middle))
        scene.sprite("Whole", name + "Closed", closed, f"position = {vector(0, round(middle))}")
        opened = ("Whole:self_modulate", "Color(1, 1, 1, 1)", "Color(1, 1, 1, 0)")
        bar = middle - 150
        behind = [flag for flag in data["flags"] if flag["at"][1] == min(f["at"][1] for f in data["flags"])]
    else:
        inside = [x for polygon in data["walls"] for x, _ in polygon]
        road = min(x for x in inside if x > 0) * 2
        shape, at, reach = (road, 14), (0, -14), vector(0, 7 + WAY + 24)
        # A little further away than the arch, which hides it when it is up.
        closed = (data["Closed"][0], data["Closed"][1] + 1)
        scene.sprite("Whole", name + "Closed", closed, "position = Vector2(0, -1)")
        opened = ("Whole:offset", vector(*closed), vector(closed[0], closed[1] - 60))
        bar = data["Outside"][1] - 14
        behind = []
    scene.sprite("Broken", name + "Broken", data["Broken"])
    scene.sprite("Outside", name, data["Outside"])
    scene.node("Barrier", f"position = {vector(*at)}")
    scene.node("CollisionShape2D", f"shape = {rectangle(scene, *shape)}", parent="Barrier")
    scene.node("Way", f"position = {vector(*at)}", f"start_position = {reach.replace('(', '(-').replace('--', '').replace('(-0, ', '(0, -') if along else reach}", f"end_position = {reach if along else reach.replace(', ', ', -')}")
    scene.node("HealthBar", "offset_left = -32.0", f"offset_top = {bar - 8:g}", "offset_right = 32.0", f"offset_bottom = {bar + 8:g}")
    animations = []
    for title, seconds, times, values in (("RESET", 0.001, "0", (opened[1],)), ("Open", 0.6, "0, 0.6", opened[1:])):
        animations.append(scene.part("Animation", f'resource_name = "{title}"', f"length = {seconds}", 'tracks/0/type = "value"', "tracks/0/imported = false",
            "tracks/0/enabled = true", f'tracks/0/path = NodePath("{opened[0]}")', "tracks/0/interp = 1", "tracks/0/loop_wrap = true", "tracks/0/keys = {",
            f'"times": PackedFloat32Array({times}),', f'"transitions": PackedFloat32Array({", ".join("1" for _ in values)}),', '"update": 0,', f'"values": [{", ".join(values)}]', "}"))
    library = scene.part("AnimationLibrary", "_data = {", f'&"Open": {animations[1]},', f'&"RESET": {animations[0]}', "}")
    scene.node("AnimationPlayer", f"libraries/ = {library}")
    walls(scene, data["walls"])
    if along:
        line = round(sorted(max(y for _, y in polygon) for polygon in data["walls"])[0])
        flags(scene, {"flags": behind}, "Back", -line)
        flags(scene, {"flags": [flag for flag in data["flags"] if flag not in behind]})
    else:
        flags(scene, data)
    return scene


def main():
    os.makedirs(os.path.join(GAME, TARGET), exist_ok=True)
    count = 0
    for file in sorted(os.listdir(os.path.join(HERE, "Buildings"))):
        with open(os.path.join(HERE, "Buildings", file), encoding="utf-8") as f:
            data = json.load(f)
        name = data["name"]
        if name.startswith(("WallAcross", "WallAlong", "WallEnd")):
            continue
        write = gate if name.startswith("Gate") else corner if name.startswith("WallCorner") else watchtower if name.startswith("Watchtower") else building
        write(data).write()
        count += 1
    for level in WALL_HEIGHTS:
        for along in (False, True):
            wall(level, along).write()
            count += 1
    print(count, "scenes")


if __name__ == "__main__":
    main()
