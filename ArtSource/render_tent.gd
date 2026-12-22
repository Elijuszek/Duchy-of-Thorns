extends SceneTree
# Renders the tent with the characters' shader, angle and scale. Run from the project folder, not headless:
#   Godot --path . --script ArtSource/render_tent.gd -- ArtSource/Tent.glb ArtSource/Tent.png 1.0
# The arguments are the model, the picture to write and the size. Run build_scenery.gd afterwards.
func _init(): run()
func run():
	await process_frame
	var vp := SubViewport.new(); vp.size = Vector2i(320, 320); vp.own_world_3d = true; vp.transparent_bg = true
	vp.render_target_update_mode = SubViewport.UPDATE_ALWAYS
	root.add_child(vp)
	var cam := Camera3D.new(); cam.projection = Camera3D.PROJECTION_ORTHOGONAL; cam.size = 320 / 46.0
	vp.add_child(cam); cam.rotation_degrees = Vector3(-40, 0, 0); cam.position = cam.basis.z * 50 + cam.basis.y * (80 / 46.0)
	var doc := GLTFDocument.new(); var st := GLTFState.new(); doc.append_from_file(OS.get_cmdline_user_args()[0], st)
	var tent = doc.generate_scene(st); vp.add_child(tent); tent.scale = Vector3.ONE * float(OS.get_cmdline_user_args()[2])
	for m in tent.find_children("*", "MeshInstance3D"): m.material_override = load("res://Material/Shaders/Toon.tres")
	for i in 4: await RenderingServer.frame_post_draw
	var a := vp.get_texture().get_image(); a.convert(Image.FORMAT_RGBA8)
	var b := a.duplicate(); var line := Color(0.09, 0.07, 0.11)
	for y in range(1, 319): for x in range(1, 319):
		if a.get_pixel(x, y).a < 0.5 and (a.get_pixel(x-1,y).a > 0.5 or a.get_pixel(x+1,y).a > 0.5 or a.get_pixel(x,y-1).a > 0.5 or a.get_pixel(x,y+1).a > 0.5):
			b.set_pixel(x, y, line)
	print("TENT used ", b.get_used_rect()); b.save_png(OS.get_cmdline_user_args()[1]); quit()
