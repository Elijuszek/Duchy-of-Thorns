extends SceneTree
# Packs the trees, plants and camp objects into Sprites/World/Scenery/Scenery.png, and writes a scene for each in
# Scenes/World/Scenery. The shadows painted in the texture pack become separate sprites, named Shadow.
#   Godot --headless --path . --script ArtSource/build_scenery.gd
# Add an object: give it a line in PIECES. It overwrites the scenes it makes, so change those here.

const PACK := "res://Sprites/World/Main/"
const TREES := "GreenEdition/Objects/!$Big_Trees_green.png"
const NATURE := "GreenEdition/Fantasy_Outside_D_green.png"
const CAMP := "Fantasy_Outside_C.png"
const WALLS := "GreenEdition/Fantasy_Outside_B_green.png"
const LIQUIDS := "A1 - Liquids And Misc.png"
const FIRES := "Objects/!Decoration.png"
const TENTS := "res://ArtSource/Tents/"  # Made by build_tents.py
const TARGET := "res://Sprites/World/Scenery/Scenery.png"
const SCENES := "res://Scenes/World/Scenery/"
const STONE := ["BigRock", "Well"]  # An arrow breaks on these, and sticks in the others.
const WIDTH := 1024
const GAP := 2

# name: [sheet, kind, parts of the sheet, size of what blocks the way]
# TREE hides who stands behind it, PLANT rustles, FLAT lies on the ground, SOLID only blocks. LOW lets arrows pass. A size of zero blocks nothing.
enum { TREE, PLANT, FLAT, SOLID, LOW }
var pieces := {
	"Pine": [TREES, TREE, [Rect2i(384, 0, 192, 288)], Vector2(34, 16)],
	"Oak": [TREES, TREE, [Rect2i(384, 288, 192, 288)], Vector2(34, 16)],
	"GreatOak": [NATURE, TREE, [Rect2i(144, 97, 230, 143), Rect2i(194, 240, 140, 130)], Vector2(34, 16)],
	"SmallTree": [NATURE, PLANT, [Rect2i(335, 254, 49, 82)], Vector2(16, 10)],
	"Bush": [NATURE, PLANT, [Rect2i(434, 336, 46, 40)], Vector2.ZERO],
	"BigBush": [NATURE, PLANT, [Rect2i(480, 334, 48, 50)], Vector2.ZERO],
	"WideBush": [NATURE, PLANT, [Rect2i(528, 350, 46, 34)], Vector2.ZERO],
	"Fern": [NATURE, PLANT, [Rect2i(628, 488, 40, 40)], Vector2.ZERO],
	"TallFern": [NATURE, PLANT, [Rect2i(626, 552, 46, 50)], Vector2.ZERO],
	"BlueSpikes": [NATURE, PLANT, [Rect2i(586, 344, 30, 40)], Vector2.ZERO],
	"RedFlowers": [NATURE, FLAT, [Rect2i(388, 336, 44, 34)], Vector2.ZERO],
	"BlueFlowers": [NATURE, FLAT, [Rect2i(442, 384, 84, 36)], Vector2.ZERO],
	"YellowFlowers": [NATURE, FLAT, [Rect2i(680, 530, 72, 44)], Vector2.ZERO],
	"WhiteFlowers": [NATURE, FLAT, [Rect2i(576, 500, 50, 30)], Vector2.ZERO],
	"Mushrooms": [NATURE, FLAT, [Rect2i(674, 576, 92, 46)], Vector2.ZERO],
	"Pebbles": [NATURE, FLAT, [Rect2i(632, 204, 26, 32)], Vector2.ZERO],
	"BigRock": [NATURE, SOLID, [Rect2i(434, 168, 94, 72)], Vector2(80, 30)],
	"FlatRock": [NATURE, LOW, [Rect2i(530, 190, 96, 50)], Vector2(78, 24)],
	"SmallRock": [NATURE, LOW, [Rect2i(528, 150, 50, 40)], Vector2(36, 16)],
	"TallRock": [NATURE, LOW, [Rect2i(432, 260, 48, 56)], Vector2(34, 18)],
	"Stump": [NATURE, LOW, [Rect2i(0, 248, 48, 40)], Vector2(34, 18)],
	"FallenLog": [NATURE, LOW, [Rect2i(672, 244, 92, 42)], Vector2(74, 18)],
	"Crates": [CAMP, SOLID, [Rect2i(240, 192, 144, 96)], Vector2(130, 32)],
	"Barrels": [CAMP, SOLID, [Rect2i(96, 540, 144, 84)], Vector2(120, 28)],
	"Barrel": [CAMP, SOLID, [Rect2i(194, 400, 44, 60)], Vector2(32, 16)],
	"WaterBarrel": [CAMP, SOLID, [Rect2i(146, 400, 46, 60)], Vector2(32, 16)],
	"WeaponRack": [CAMP, SOLID, [Rect2i(0, 288, 96, 80)], Vector2(90, 14)],
	"Cart": [CAMP, SOLID, [Rect2i(480, 384, 118, 96)], Vector2(84, 26)],
	"Target": [CAMP, SOLID, [Rect2i(48, 480, 48, 72)], Vector2(38, 12)],
	"Hay": [CAMP, SOLID, [Rect2i(632, 482, 136, 92)], Vector2(90, 34)],
	"Well": [CAMP, SOLID, [Rect2i(386, 286, 92, 196)], Vector2(80, 34)],
	"Woodpile": [CAMP, SOLID, [Rect2i(384, 220, 144, 68)], Vector2(130, 20)],
	"ChoppingBlock": [CAMP, LOW, [Rect2i(576, 214, 48, 74)], Vector2(36, 16)],
	"Sacks": [CAMP, LOW, [Rect2i(238, 510, 100, 40)], Vector2(84, 14)],
	"Bench": [CAMP, LOW, [Rect2i(480, 28, 96, 48)], Vector2(84, 14)],
	"Log": [CAMP, LOW, [Rect2i(438, 150, 90, 42)], Vector2(78, 16)],
	"Anvil": [CAMP, LOW, [Rect2i(148, 112, 44, 56)], Vector2(34, 12)],
	"Grindstone": [CAMP, LOW, [Rect2i(48, 208, 48, 62)], Vector2(36, 16)],
	"Signpost": [CAMP, SOLID, [Rect2i(96, 676, 50, 68)], Vector2(10, 8)],
	"NoticeBoard": [CAMP, SOLID, [Rect2i(0, 672, 48, 66)], Vector2(44, 10)],
	"ClothesLine": [CAMP, SOLID, [Rect2i(420, 624, 312, 94), Rect2i(420, 718, 14, 20), Rect2i(718, 718, 14, 20)], Vector2(306, 8)],
	"FireRing": [FIRES, FLAT, [Rect2i(145, 146, 46, 48)], Vector2.ZERO],
	"Peg": [WALLS, SOLID, [Rect2i(384, 456, 12, 24)], Vector2.ZERO],
	"Tent": [TENTS + "Tent.png", TREE, [], Vector2.ZERO],
	"RidgeTent": [TENTS + "RidgeTent.png", TREE, [], Vector2(106, 58)],
	"BellTent": [TENTS + "BellTent.png", TREE, [], Vector2(110, 60)],
	"SupplyTent": [TENTS + "SupplyTent.png", TREE, [], Vector2(110, 60)],
}

var used: Array[Image] = []   # what goes into the texture
var places: Array[Rect2i] = []
var tents: Dictionary

func _init() -> void:
	var sheets := {}
	var made := {}
	tents = JSON.parse_string(FileAccess.get_file_as_string(TENTS + "places.json"))
	for piece: String in pieces:
		if pieces[piece][0].begins_with(TENTS):
			made[piece] = tent(piece)
			continue
		var sheet: String = pieces[piece][0]
		if not sheets.has(sheet):
			sheets[sheet] = Image.load_from_file(PACK + sheet)
			sheets[sheet].convert(Image.FORMAT_RGBA8)
		made[piece] = split(sheets[sheet], pieces[piece][2])
	made["BridgeDeck"] = [bridge_deck(), null]
	made["BridgeRail"] = split(bridge_rail(), [Rect2i(0, 0, 384, 60)])
	# Its foot is where that of the FireRing below it is.
	made["CookingPot"] = [trimmed(cooking_pot(sheets[FIRES]), Vector2i(25, 64)), null]
	var atlas := pack()
	atlas.save_png(TARGET)
	print("ATLAS ", atlas.get_size())
	if ResourceLoader.exists(TARGET):
		var texture: Texture2D = load(TARGET)
		for piece: String in made:
			write_scene(piece, made[piece], texture)

# The picture, the shadow and the flag of a tent. The first two have their origin at the same place.
func tent(piece: String) -> Array:
	var origin := Vector2i(tents["origin"][0], tents["origin"][1])
	var images := []
	for part: String in ["", "Shadow"]:
		images.append(trimmed(Image.load_from_file(TENTS + piece + part + ".png"), origin))
	if tents["flags"].has(piece):
		# Not trimmed: it needs the empty room around it to wave in.
		used.append(Image.load_from_file(TENTS + piece + "Flag.png"))
		images.append([used.size() - 1, Vector2i.ZERO])
	return images

# The pot on its frame, without the stones and the fire that are in the same pictures of the pack. A pixel that is behind a
# flame in one picture may be free in another. What always is behind the flames is the bottom: it is made from the row above it.
func cooking_pot(sheet: Image) -> Image:
	var pot := Image.create_empty(48, 72, false, Image.FORMAT_RGBA8)
	for y in 56: for x in 48:
		var on_frame := (y >= 7 and y <= 11) or (y < 21 and x < 7) or (y < 32 and x >= 2 and x < 6) or (y >= 32 and y < 43 and x >= 1 and x < 5) or (y >= 43 and x < 4)
		var on_chain := y > 11 and y < 28 and ((x > 10 and x < 17) or (x > 29 and x < 37))
		var on_pot := y > 15 and y < 34 and x > 13 and x < 34
		if not (on_frame or on_chain or on_pot): continue
		for k in 3:
			var color := sheet.get_pixel(288 + 48 * k + x, 220 + y)
			var is_flame := color.r > 0.72 and color.r - color.b > 0.3
			var is_shine := y > 11 and not on_frame and color.r - color.b > 0.16
			if color.a > 0.95 and not is_flame and not is_shine: pot.set_pixel(x, y, color); break
	for x in range(14, 34):
		var low := 34 + roundi(6 * sqrt(1 - pow((x - 23.5) / 10.0, 2)))
		var above := pot.get_pixel(x, 33)
		for y in range(34, low):
			var warm := clampf((y - 33) / 7.0, 0, 1)
			var color := above.lerp(Color(0.62, 0.30, 0.10), 0.45 * warm)
			pot.set_pixel(x, y, color.darkened(0.45) if y == low - 1 else color)
	return pot

# Takes the shadow out of a picture. In the pack it is pure black that lets the ground shine through; outlines are solid.
func split(sheet: Image, parts: Array) -> Array:
	var bounds: Rect2i = parts[0]
	for part: Rect2i in parts: bounds = bounds.merge(part)
	var picture := Image.create_empty(bounds.size.x, bounds.size.y, false, Image.FORMAT_RGBA8)
	var shadow: Image = picture.duplicate()
	for part: Rect2i in parts:
		for y in range(part.position.y, part.end.y): for x in range(part.position.x, part.end.x):
			var color := sheet.get_pixel(x, y)
			var is_shadow := color.a < 0.95 and color.r + color.g + color.b < 0.02
			(shadow if is_shadow else picture).set_pixel(x - bounds.position.x, y - bounds.position.y, color)
	var foot := foot_of(picture)
	return [trimmed(picture, foot), trimmed(shadow, foot)]

# Where it stands: the middle of its lowest pixels.
func foot_of(picture: Image) -> Vector2i:
	var rect := picture.get_used_rect()
	var low := rect.end.y; var high := maxi(rect.position.y, low - 14)
	var left := picture.get_width(); var right := 0
	for y in range(high, low): for x in range(rect.position.x, rect.end.x):
		if picture.get_pixel(x, y).a > 0.5: left = mini(left, x); right = maxi(right, x + 1)
	return Vector2i((left + right) / 2, low - 4)

# Remembers the image for the texture. Gives its number there and where it goes, seen from the foot.
func trimmed(image: Image, foot: Vector2i) -> Variant:
	var rect := image.get_used_rect()
	if rect.size.x < 3 or rect.size.y < 3: return null
	used.append(image.get_region(rect))
	return [used.size() - 1, rect.position - foot]

# Planks across, eight tiles long. They repeat every tile.
func bridge_deck() -> Array:
	var sheet := Image.load_from_file(PACK + LIQUIDS); sheet.convert(Image.FORMAT_RGBA8)
	var deck := Image.create_empty(384, 144, false, Image.FORMAT_RGBA8)
	for i in 8: deck.blit_rect(sheet, Rect2i(96, 240, 48, 144), Vector2i(i * 48, 0))
	used.append(deck)
	return [used.size() - 1, Vector2i(-192, -72)]

func bridge_rail() -> Image:
	var sheet := Image.load_from_file(PACK + WALLS); sheet.convert(Image.FORMAT_RGBA8)
	var rail := Image.create_empty(384, 60, false, Image.FORMAT_RGBA8)
	for i in 4: rail.blit_rect(sheet, Rect2i(384, 480, 96, 50), Vector2i(i * 96, 0))
	return rail

func pack() -> Image:
	var order := range(used.size())
	order.sort_custom(func(a: int, b: int) -> bool: return used[a].get_height() > used[b].get_height())
	places.resize(used.size())
	# Each piece goes into the first shelf with room for it.
	var shelves: Array[Vector3i] = []   # x, y, height
	var bottom := 0
	for i: int in order:
		var size := used[i].get_size()
		var found := false
		for s in shelves.size():
			if shelves[s].x + size.x <= WIDTH and size.y <= shelves[s].z:
				places[i] = Rect2i(Vector2i(shelves[s].x, shelves[s].y), size); shelves[s].x += size.x + GAP
				found = true; break
		if not found:
			places[i] = Rect2i(Vector2i(0, bottom), size)
			shelves.append(Vector3i(size.x + GAP, bottom, size.y)); bottom += size.y + GAP
	var atlas := Image.create_empty(WIDTH, bottom, false, Image.FORMAT_RGBA8)
	for i in used.size(): atlas.blit_rect(used[i], Rect2i(Vector2i.ZERO, used[i].get_size()), places[i].position)
	return atlas

func write_scene(piece: String, images: Array, texture: Texture2D) -> void:
	if images[0] == null: push_error("Nothing found for " + piece); return
	var kind: int = pieces[piece][1] if pieces.has(piece) else (FLAT if piece == "BridgeDeck" else SOLID)
	var root := sprite_of(images[0], texture)
	root.name = piece
	if kind == TREE or kind == PLANT:
		root.set_script(load("res://Scenes/World/Scenery/SceneryObject.cs"))
		root.set("Rustles", kind == PLANT)
	if not piece.ends_with("Tent") and (kind == TREE or kind == PLANT):
		root.material = load("res://Material/Shaders/%s.tres" % ("TreeSway" if kind == TREE else "PlantSway"))
	# Characters are at 2. What lies flat is always below them.
	root.z_index = 0 if kind == FLAT else 2
	if images[1] != null:
		var shadow := sprite_of(images[1], texture)
		shadow.name = "Shadow"; shadow.z_as_relative = false; shadow.z_index = 0 if kind == FLAT else 1
		shadow.show_behind_parent = true
		root.add_child(shadow); shadow.owner = root
	if images.size() > 2:
		var flag := sprite_of(images[2], texture)
		flag.name = "Flag"; flag.material = load("res://Material/Shaders/FlagWave.tres")
		flag.position = Vector2(tents["flags"][piece][0], tents["flags"][piece][1])
		root.add_child(flag); flag.owner = root
	var blocked: Vector2 = pieces[piece][3] if pieces.has(piece) else Vector2.ZERO
	if blocked != Vector2.ZERO:
		var body := StaticBody2D.new(); body.name = "Body"; body.collision_layer = 128 if kind == LOW else 8; body.collision_mask = 0
		body.add_to_group("Obstacles", true)
		if piece in STONE: body.add_to_group("Stone", true)
		var shape := CollisionShape2D.new(); shape.name = "Shape"; shape.shape = RectangleShape2D.new()
		shape.shape.size = blocked; shape.position.y = -blocked.y / 2 + 2
		root.add_child(body); body.add_child(shape); body.owner = root; shape.owner = root
	var scene := PackedScene.new(); scene.pack(root)
	ResourceSaver.save(scene, SCENES + piece + ".tscn")
	root.free()

func sprite_of(image: Array, texture: Texture2D) -> Sprite2D:
	var sprite := Sprite2D.new()
	sprite.texture = texture; sprite.region_enabled = true; sprite.region_rect = places[image[0]]
	sprite.centered = false; sprite.offset = image[1]
	return sprite

func _finalize() -> void: pass
func _process(_delta: float) -> bool: return true
