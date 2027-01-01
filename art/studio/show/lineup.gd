extends "res://show.gd"
# The whole cast side by side, all at once. Arguments after --: lineup.json out_folder
func _ready():
	get_window().position = Vector2i(-12000, 200); get_window().mode = Window.MODE_WINDOWED; get_window().position = Vector2i(-12000, 200)
	var a = OS.get_cmdline_user_args(); var plan = JSON.parse_string(FileAccess.get_file_as_string(a[0])); DirAccess.make_dir_recursive_absolute(a[1])
	view = SubViewport.new(); view.size = Vector2i(plan.size[0], plan.size[1]); view.own_world_3d = true; view.msaa_3d = Viewport.MSAA_4X; view.render_target_update_mode = SubViewport.UPDATE_ALWAYS; add_child(view); var w = Node3D.new(); view.add_child(w); set_scene(w); var fill = DirectionalLight3D.new(); fill.rotation_degrees = Vector3(-12, -20, 0); fill.light_energy = 0.45; w.add_child(fill); var players = []; var all = []
	for c in plan.cast:
		var d = GLTFDocument.new(); var s = GLTFState.new(); var e = d.append_from_file(c.file, s); if e != OK: print("ERROR load ", c.file); get_tree().quit(1); return
		var n = d.generate_scene(s); w.add_child(n); n.position = v3(c.at); n.rotation.y = deg_to_rad(c.get("turn", 0)); var p = n.find_children("*", "AnimationPlayer", true, false)[0]; p.callback_mode_process = AnimationMixer.ANIMATION_CALLBACK_MODE_PROCESS_MANUAL; p.get_animation(c.clip).loop_mode = Animation.LOOP_LINEAR; p.play(c.clip); p.seek(c.get("from", 0.0), true); players.append(p); all.append(n)
		for m in n.find_children("*", "MeshInstance3D", true, false):
			m.extra_cull_margin = 2
			for i in m.mesh.get_surface_count(): paint(m, i)
			for k in m.mesh.get_blend_shape_count(): m.set_blend_shape_value(k, float(c.get("face", {}).get(String(m.mesh.get_blend_shape_name(k)), 0.0)))
	cam = Camera3D.new(); w.add_child(cam); cam.fov = plan.get("fov", 24); var f = int(plan.frames)
	for i in 4: await get_tree().process_frame
	for i in f:
		var t = float(i) / max(1, f - 1); var yaw = deg_to_rad(lerp(float(plan.yaw), float(plan.get("yaw2", plan.yaw)), t)); var look = v3(plan.look); cam.position = look + Vector3(sin(yaw), 0.05, cos(yaw)) * plan.far; cam.look_at(look)
		for p in players: p.advance(1.0 / 60.0)
		await get_tree().process_frame; await RenderingServer.frame_post_draw
		if f < 3: for q in 3: await RenderingServer.frame_post_draw
		view.get_texture().get_image().save_jpg(a[1] + "/%05d.jpg" % i, 0.96)
	get_tree().quit()
