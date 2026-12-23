extends SceneTree
# Draws the flames of the open fire, of the one below the cooking pot and of a torch, and puts together the post of the torch: Sprites/World/Fire/Fire.png.
#   Godot --headless --path . --script ArtSource/build_fire.gd
# The texture pack has three pictures of each flame. These are drawn after those, in the same colours, but there are more of
# them and the last one goes over into the first. Everything that moves goes round a whole number of times in one loop.

const PACK := "res://Sprites/World/Main/"
const TARGET := "res://Sprites/World/Fire/Fire.png"
const FRAMES := 16
const FIRE := Vector2i(32, 46)
const TORCH := Vector2i(16, 24)
const POST := Vector2i(16, 56)
# Around the pot, and low ones in front of it.
const BEHIND := Vector2i(44, 46)
const BEFORE := Vector2i(32, 23)

# From the inside to the edge.
const COLORS: Array[Color] = [Color8(255, 236, 128), Color8(255, 214, 66), Color8(255, 178, 40), Color8(255, 140, 26), Color8(236, 98, 18)]

# Each tongue: where it starts, how high and how wide it is, how often it grows and sways in one loop, and where in that it begins.
var tongues := [
	[0.0, 31.0, 4.4, 1, 2, 0.00], [-4.5, 26.0, 3.7, 2, 1, 0.35], [4.8, 25.0, 3.7, 1, 2, 0.60], [-8.0, 20.0, 3.0, 1, 2, 0.80],
	[8.2, 21.0, 3.0, 2, 1, 0.15], [1.8, 18.0, 4.2, 2, 2, 0.50], [-2.5, 16.0, 4.2, 1, 1, 0.70], [10.6, 12.0, 2.0, 2, 2, 0.90], [-10.6, 11.0, 2.0, 1, 2, 0.25]]
# Each spark: where it starts, when, how far it goes to the side, and for how much of the loop it is seen.
var sparks := [[-3.0, 0.05, -3.0, 0.55], [4.0, 0.30, 3.5, 0.50], [0.0, 0.55, 2.0, 0.60], [-7.0, 0.75, 1.5, 0.45], [8.0, 0.90, -2.0, 0.45]]

func _init() -> void:
	var sheet := Image.create_empty(FIRE.x * FRAMES, FIRE.y + POST.y + 2 * BEHIND.y, false, Image.FORMAT_RGBA8)
	for frame in FRAMES:
		flame(sheet, Rect2i(Vector2i(frame * FIRE.x, 0), FIRE), Vector2.ONE, float(frame) / FRAMES)
		flame(sheet, Rect2i(Vector2i(frame * TORCH.x, FIRE.y), TORCH), Vector2(0.36, 0.5), float(frame) / FRAMES)
		flame(sheet, Rect2i(behind_at(frame), BEHIND), Vector2(1.08, 0.92), float(frame) / FRAMES)
		flame(sheet, Rect2i(before_at(frame), BEFORE), Vector2(0.78, 0.46), float(frame) / FRAMES, false)
	post(sheet, Vector2i(FRAMES * TORCH.x, FIRE.y))
	sheet.save_png(TARGET)
	print("FIRE ", sheet.get_size())

# Eight in a row, with the low ones next to them.
func behind_at(frame: int) -> Vector2i: return Vector2i(frame % 8 * BEHIND.x, FIRE.y + POST.y + frame / 8 * BEHIND.y)
func before_at(frame: int) -> Vector2i: return Vector2i(8 * BEHIND.x + frame % 4 * BEFORE.x, FIRE.y + POST.y + frame / 4 * BEFORE.y)

func flame(sheet: Image, place: Rect2i, size: Vector2, time: float, has_sparks := true) -> void:
	for y in place.size.y: for x in place.size.x:
		var at := Vector2(x + 0.5 - place.size.x / 2.0, place.size.y - y - 0.5) / size
		var heat := heat_at(at, time)
		if heat > 0:
			sheet.set_pixel(place.position.x + x, place.position.y + y, COLORS[clampi(int((1 - heat) * COLORS.size()), 0, COLORS.size() - 1)])
	for spark: Array in (sparks if has_sparks else []):
		var age: float = fposmod(time - spark[1], 1.0) / spark[3]
		if age >= 1: continue
		var at := Vector2(spark[0] + spark[2] * age, 20 + 25 * age) * size
		var pixel := place.position + Vector2i(roundi(place.size.x / 2.0 + at.x), place.size.y - 1 - roundi(at.y))
		for k in (2 if age < 0.6 and size == Vector2.ONE else 1):
			if place.has_point(pixel + Vector2i(0, k)): sheet.set_pixelv(pixel + Vector2i(0, k), COLORS[3])

# How hot it is at a point above the wood: 0 outside of the flames, 1 in their heart.
func heat_at(at: Vector2, time: float) -> float:
	var hottest := 0.0
	for tongue: Array in tongues:
		var height: float = tongue[1] * (0.80 + 0.20 * sin(TAU * (tongue[3] * time + tongue[5])))
		# The lower edge is round, as the wood is.
		var up: float = (at.y - 0.035 * tongue[0] * tongue[0]) / height
		if up < 0 or up > 1: continue
		var middle: float = tongue[0] * (1 - 0.30 * up) + 3.4 * up * sin(TAU * (0.9 * up - tongue[4] * time + tongue[5]))
		var half: float = tongue[2] * pow(1 - up, 0.75) * (0.75 + 0.9 * up * (1 - up)) + 0.35
		var inside := 1 - absf(at.x - middle) / half
		if inside > 0: hottest = maxf(maxf(hottest, 0.01), 0.03 + 0.42 * inside + 0.60 * (1 - Vector2(at.x * 1.25, at.y).length() / 15.0))
	return clampf(hottest, 0.0, 1.0)

# The head of the torch that hangs on walls in the pack, on a thin post.
func post(sheet: Image, to: Vector2i) -> void:
	var camp := Image.load_from_file(PACK + "Fantasy_Outside_C.png"); camp.convert(Image.FORMAT_RGBA8)
	var fires := Image.load_from_file(PACK + "Objects/!Decoration.png"); fires.convert(Image.FORMAT_RGBA8)
	# The post of the clothes line, without its middle.
	for part: Array in [[423, 3, 5], [430, 3, 8]]:
		sheet.blend_rect(camp, Rect2i(part[0], 682, part[1], POST.y - 13), to + Vector2i(part[2], 13))
	sheet.blend_rect(fires, Rect2i(498, 40, 14, 14), to + Vector2i(1, 0))

func _process(_delta: float) -> bool: return true
