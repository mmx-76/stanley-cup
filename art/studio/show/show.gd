extends Node3D
# Films a finished fighter from a list of shots, in a window nobody sees. Arguments after --: file.glb plan.json out_folder
var view: SubViewport; var cam: Camera3D; var who: Node3D; var player: AnimationPlayer; var skel: Skeleton3D; var faces: Array = []; var trails: Array = []; var ribbon: ImmediateMesh
func _ready():
	get_window().position = Vector2i(-12000, 200); get_window().mode = Window.MODE_WINDOWED; get_window().position = Vector2i(-12000, 200)
	var a = OS.get_cmdline_user_args(); var plan = JSON.parse_string(FileAccess.get_file_as_string(a[1])); var size = Vector2i(plan.size[0], plan.size[1])
	view = SubViewport.new(); view.size = size; view.own_world_3d = true; view.msaa_3d = Viewport.MSAA_4X; view.render_target_update_mode = SubViewport.UPDATE_ALWAYS; add_child(view); var w = Node3D.new(); view.add_child(w); set_scene(w)
	if plan.get("light", false): relight(w)
	var d = GLTFDocument.new(); var s = GLTFState.new(); var e = d.append_from_file(a[0], s); if e != OK: print("ERROR load ", e); get_tree().quit(1); return
	who = d.generate_scene(s); w.add_child(who); who.rotation.y = PI / 2; player = who.find_children("*", "AnimationPlayer", true, false)[0]; skel = who.find_children("*", "Skeleton3D", true, false)[0]; player.callback_mode_process = AnimationMixer.ANIMATION_CALLBACK_MODE_PROCESS_MANUAL; var tris = 0
	for c in ["idle", "run", "walk", "dance", "fall"]:
		if player.has_animation(c): player.get_animation(c).loop_mode = Animation.LOOP_LINEAR
	for c in player.get_animation_list(): print("  ", c, " ", snapped(player.get_animation(c).length, 0.01), " s")
	for m in who.find_children("*", "MeshInstance3D", true, false):
		m.extra_cull_margin = 2; if m.mesh.get_blend_shape_count() > 0: faces.append(m)
		for i in m.mesh.get_surface_count(): tris += m.mesh.surface_get_array_index_len(i) / 3; paint(m, i)
	print("triangles ", tris, " clips ", player.get_animation_list()); cam = Camera3D.new(); w.add_child(cam); cam.fov = 30; var n = 0
	ribbon = ImmediateMesh.new(); var r = MeshInstance3D.new(); r.mesh = ribbon; r.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF; var rm = ShaderMaterial.new(); rm.shader = Shader.new(); rm.shader.code = "shader_type spatial; render_mode unshaded, cull_disabled, blend_add, shadows_disabled; void fragment(){ float u = clamp(UV.x, 0.001, 1.0); float e = smoothstep(0.0,0.35,UV.y)*smoothstep(1.0,0.97,UV.y); float streak = 0.80+0.12*sin(UV.y*31.0)+0.08*sin(UV.y*83.0+u*4.0); ALBEDO = mix(vec3(0.25,0.5,1.0),vec3(1.0),pow(u,2.0))*1.6; ALPHA = pow(u,1.6)*e*streak*0.55; }"; r.material_override = rm; w.add_child(r)
	for i in 4: await get_tree().process_frame
	DirAccess.make_dir_recursive_absolute(a[2])
	for shot in plan.shots:
		if shot.has("clip"): player.play(shot.clip, 0.0 if shot.get("cut", false) or shot.has("at") else shot.get("blend", 0.12), shot.get("speed", 1.0)); player.seek(shot.get("from", 0.0), true)
		for h in ["held_l", "held_r"]:
			var hh = who.find_child(h, true, false); if hh: hh.visible = not shot.get("bare", false)
		var frames = int(shot.get("frames", 1)); if shot.get("cut", false): trails.clear()
		if shot.has("at"): player.seek(shot.at, true)
		if shot.get("rest", false): player.stop(); skel.reset_bone_poses(); hide_hands(shot)
		for f in frames:
			if not shot.has("at"): player.advance(1.0 / plan.fps)
			var t = float(f) / max(1, frames - 1); t = t * t * (3 - 2 * t); var look = v3(shot.look).lerp(v3(shot.get("look2", shot.look)), t); var hip = skel.global_transform * skel.get_bone_global_pose(skel.find_bone("pelvis")).origin; if shot.get("waist", false): look.y = hip.y + 0.08
			if shot.get("head", false): look.y = (skel.global_transform * skel.get_bone_global_pose(skel.find_bone("head")).origin).y + shot.get("up", 0.095)
			if shot.get("follow", true): look += Vector3(hip.x, 0, hip.z)
			var yaw = deg_to_rad(lerp(float(shot.yaw), float(shot.get("yaw2", shot.yaw)), t)); var far = lerp(float(shot.far), float(shot.get("far2", shot.far)), t); var pitch = deg_to_rad(shot.get("pitch", 4)); cam.position = look + Vector3(sin(yaw) * cos(pitch), sin(pitch), cos(yaw) * cos(pitch)) * far; cam.look_at(look)
			for m in faces:
				for k in m.mesh.get_blend_shape_count():
					if plan.get("own_face", false): continue
					var nm = String(m.mesh.get_blend_shape_name(k)); var want = float(shot.get("face", {}).get(nm, 0.0)); if nm == "blink" and int(n) % 170 in [60, 61, 62, 63, 64, 65]: want = 1.0
					m.set_blend_shape_value(k, lerp(m.get_blend_shape_value(k), want, 1.0 if frames == 1 or shot.get("cut", false) and f == 0 else 0.35))
			trail(shot.get("trail", false)); await get_tree().process_frame; await RenderingServer.frame_post_draw
			if frames == 1: for q in 3: await RenderingServer.frame_post_draw
			view.get_texture().get_image().save_jpg(a[2] + "/%05d.jpg" % n, 0.96); n += 1
	print("frames ", n); get_tree().quit()
func hide_hands(_s):
	for h in ["held_l", "held_r"]:
		var hh = who.find_child(h, true, false); if hh: hh.visible = false
func v3(a): return Vector3(a[0], a[1], a[2])
func trail(on):
	# The path of the blade over the last few frames
	var b = skel.find_bone("hand_r"); var held = who.find_child("held_r", true, false); ribbon.clear_surfaces(); if held == null: return
	if not held.has_meta("ends"):
		var sk = held.skin; var pts = held.mesh.surface_get_arrays(0)[Mesh.ARRAY_VERTEX]; var rest = skel.get_bone_global_rest(b).affine_inverse()
		for q in sk.get_bind_count():
			if sk.get_bind_name(q) == "hand_r" or sk.get_bind_bone(q) == b: rest = sk.get_bind_pose(q)
		var far = Vector3.ZERO; var hand = Vector3.ZERO; for p in pts: if (rest * p).length() > far.length(): far = rest * p
		held.set_meta("ends", [far * 0.42, far])
	var g = skel.global_transform * skel.get_bone_global_pose(b); var e = held.get_meta("ends"); trails.append([g * e[0], g * e[1], on]); if trails.size() > 11: trails.pop_front()
	if trails.size() < 4: return
	ribbon.surface_begin(Mesh.PRIMITIVE_TRIANGLE_STRIP); var c = trails.size(); var any = false
	for i in range(0, (c - 1) * 4 + 1):
		var k = i / 4; var t = (i % 4) / 4.0; var q = []
		for j in 2: var p0 = trails[max(k - 1, 0)][j]; var p1 = trails[k][j]; var p2 = trails[min(k + 1, c - 1)][j]; var p3 = trails[min(k + 2, c - 1)][j]; q.append(p1.cubic_interpolate(p2, p0, p3, t))
		var u = float(i) / ((c - 1) * 4) * (1.0 if trails[k][2] else 0.0); for j in 2: ribbon.surface_set_uv(Vector2(u, j)); ribbon.surface_add_vertex(q[j])
	ribbon.surface_end()
func paint(m, i):
	var n = String(m.name); var old = m.mesh.surface_get_material(i); if old == null: return
	if n.begins_with("cap") or n.begins_with("gold") or n.begins_with("prop"): old.vertex_color_use_as_albedo = true; old.cull_mode = 2; old.roughness = 0.85 if n.begins_with("cap") else 0.3 if n.begins_with("gold") else 0.12; old.metallic = 0.7 if n.begins_with("gold") else 0.0; return
	if String(old.resource_name) in ["white", "iris", "pupil", "glint", "lash", "brow"]: old.metallic_specular = 0.0; old.roughness = 1.0; old.cull_mode = 2; m.cast_shadow = 0; if String(old.resource_name) in ["white", "glint"]: old.emission_enabled = true; old.emission = Color(1, 1, 1); old.emission_energy_multiplier = 0.25 if String(old.resource_name) == "white" else 0.9
	if String(old.resource_name) in ["white", "iris", "pupil", "glint", "lash", "brow"]: return
	if n in ["headskin", "ear"] or n.begins_with("ear"): old.roughness = 0.9; old.metallic_specular = 0.18; old.subsurf_scatter_enabled = true; old.subsurf_scatter_strength = 0.06; old.subsurf_scatter_skin_mode = true; old.rim_enabled = false; return
	if old is BaseMaterial3D: old.albedo_texture = sharp(old.albedo_texture); old.normal_texture = sharp(old.normal_texture)
	if n.begins_with("hair") and not String(old.resource_name).contains("locks"): var h = ShaderMaterial.new(); h.shader = load("res://hair.gdshader"); h.set_shader_parameter("locks", old.albedo_texture); m.set_surface_override_material(i, h); m.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF; return
	if old is BaseMaterial3D:
		old.texture_filter = BaseMaterial3D.TEXTURE_FILTER_LINEAR_WITH_MIPMAPS_ANISOTROPIC
		if n.begins_with("hair"): old.vertex_color_use_as_albedo = true; old.roughness = 0.6; old.metallic_specular = 0.28; old.rim_enabled = true; old.rim = 0.15; old.rim_tint = 0.8; old.normal_scale = 0.5
		elif n.begins_with("skin"): old.subsurf_scatter_enabled = true; old.subsurf_scatter_strength = 0.10; old.subsurf_scatter_skin_mode = true; old.rim_enabled = false; old.normal_scale = 0.8; old.roughness = 0.9; old.metallic_specular = 0.18
		elif n.begins_with("eyes"): old.roughness = 0.08; old.metallic_specular = 0.6; old.clearcoat_enabled = true; old.clearcoat = 1.0; old.clearcoat_roughness = 0.03
		elif n.begins_with("eyeb") or n.begins_with("eyel"): old.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA_DEPTH_PRE_PASS; m.cast_shadow = 0
		elif n.begins_with("held"): old.vertex_color_use_as_albedo = true; old.metallic = 0.75; old.roughness = 0.28
		elif n.begins_with("gilet"): old.vertex_color_use_as_albedo = true; old.roughness = 0.72; old.metallic_specular = 0.3; old.rim_enabled = true; old.rim = 0.2; old.rim_tint = 0.6; old.cull_mode = 2
		elif n.begins_with("boot"): old.vertex_color_use_as_albedo = true; old.roughness = 0.75; old.cull_mode = 2 if n.begins_with("boots") else 0
		elif n.begins_with("clothes") or n.begins_with("cuff"): old.normal_scale = 1.1; old.rim_enabled = true; old.rim = 0.18; old.rim_tint = 0.8
func set_scene(w):
	var e = Environment.new(); e.background_mode = Environment.BG_SKY; var sk = Sky.new(); var p = ProceduralSkyMaterial.new(); p.sky_top_color = Color(0.05, 0.08, 0.15); p.sky_horizon_color = Color(0.24, 0.23, 0.28); p.ground_horizon_color = Color(0.20, 0.18, 0.20); p.ground_bottom_color = Color(0.07, 0.06, 0.06); p.sun_angle_max = 1; sk.sky_material = p; e.sky = sk; e.ambient_light_source = Environment.AMBIENT_SOURCE_SKY; e.ambient_light_energy = 1.1; e.tonemap_mode = Environment.TONE_MAPPER_AGX; e.tonemap_exposure = 1.1; e.ssao_enabled = true; e.ssao_radius = 0.5; e.ssao_intensity = 2.0; e.ssil_enabled = true; e.glow_enabled = true; e.glow_intensity = 0.15; e.glow_bloom = 0.0; e.glow_hdr_threshold = 1.3; e.adjustment_enabled = true; e.adjustment_contrast = 1.08; e.adjustment_saturation = 1.04; e.fog_enabled = true; e.fog_light_color = Color(0.15, 0.15, 0.19); e.fog_density = 0.035; var we = WorldEnvironment.new(); we.environment = e; w.add_child(we)
	var k = DirectionalLight3D.new(); k.rotation_degrees = Vector3(-38, 38, 0); k.light_color = Color(1, 0.95, 0.88); k.light_energy = 1.35; k.shadow_enabled = true; k.directional_shadow_max_distance = 14; k.shadow_blur = 1.2; k.shadow_bias = 0.03; k.shadow_normal_bias = 2.2; k.light_angular_distance = 0.0; w.add_child(k)
	for q in [[Vector3(-2.6, 2.6, -2.4), Color(0.55, 0.70, 1.0), 2.4], [Vector3(2.8, 2.2, -2.2), Color(1.0, 0.86, 0.74), 1.1], [Vector3(2.2, 1.9, 2.6), Color(1.0, 0.95, 0.90), 1.5]]: var o = SpotLight3D.new(); w.add_child(o); o.position = q[0]; o.look_at(Vector3(0, 1.1, 0)); o.light_color = q[1]; o.light_energy = q[2]; o.spot_range = 9; o.shadow_enabled = true; o.shadow_blur = 2.0; o.shadow_bias = 0.05; o.spot_angle = 40; o.shadow_enabled = true; o.shadow_normal_bias = 1.5
	var g = MeshInstance3D.new(); var pm = PlaneMesh.new(); pm.size = Vector2(80, 80); g.mesh = pm; var gm = StandardMaterial3D.new(); var ns = NoiseTexture2D.new(); ns.width = 1024; ns.height = 1024; ns.seamless = true; var fn = FastNoiseLite.new(); fn.frequency = 0.012; fn.fractal_octaves = 6; ns.noise = fn; gm.albedo_texture = ns; gm.albedo_color = Color(0.36, 0.30, 0.27); gm.roughness = 0.85; gm.uv1_scale = Vector3(14, 14, 14); var nn = NoiseTexture2D.new(); nn.width = 1024; nn.height = 1024; nn.seamless = true; nn.as_normal_map = true; nn.bump_strength = 6; nn.noise = fn; gm.normal_enabled = true; gm.normal_texture = nn; g.mesh.material = gm; w.add_child(g)

var done = {}
func sharp(t):
	if t == null: return null
	if done.has(t): return done[t]
	var im = t.get_image(); if im.is_compressed(): im.decompress()
	im.generate_mipmaps(); done[t] = ImageTexture.create_from_image(im); return done[t]

func relight(w):
	# a bright daytime stage: strong warm key, cool fill from the sky, a clear rim from behind, a light background
	for c in w.get_children(): if c is WorldEnvironment or c is Light3D: w.remove_child(c); c.queue_free()
	for c in w.get_children(): if c is MeshInstance3D: var mt = StandardMaterial3D.new(); mt.albedo_color = Color(0.50, 0.56, 0.62); mt.roughness = 1.0; mt.metallic_specular = 0.1; c.material_override = mt
	var e = Environment.new(); e.background_mode = Environment.BG_SKY; var sk = Sky.new(); var p = ProceduralSkyMaterial.new(); p.sky_top_color = Color(0.22, 0.45, 0.80); p.sky_horizon_color = Color(0.72, 0.84, 0.94); p.ground_horizon_color = Color(0.66, 0.74, 0.80); p.ground_bottom_color = Color(0.40, 0.42, 0.46); p.sun_angle_max = 1; sk.sky_material = p; e.sky = sk; e.ambient_light_source = Environment.AMBIENT_SOURCE_SKY; e.ambient_light_energy = 0.75; e.tonemap_mode = Environment.TONE_MAPPER_AGX; e.tonemap_exposure = 1.15; e.ssao_enabled = true; e.ssao_radius = 0.6; e.ssao_intensity = 2.5; e.ssil_enabled = true; e.adjustment_enabled = true; e.adjustment_contrast = 1.08; e.adjustment_saturation = 1.18; var we = WorldEnvironment.new(); we.environment = e; w.add_child(we)
	var k = DirectionalLight3D.new(); k.rotation_degrees = Vector3(-42, 62, 0); k.light_color = Color(1, 0.94, 0.84); k.light_energy = 1.7; k.shadow_enabled = true; k.directional_shadow_max_distance = 14; k.shadow_blur = 1.5; k.shadow_bias = 0.03; k.shadow_normal_bias = 2.2; w.add_child(k)
	for q in [[Vector3(-2.4, 2.8, -2.6), Color(0.80, 0.90, 1.0), 9.0], [Vector3(2.4, 2.6, -2.6), Color(1.0, 0.95, 0.88), 6.0]]: var o = SpotLight3D.new(); w.add_child(o); o.position = q[0]; o.look_at(Vector3(0, 1.2, 0)); o.light_color = q[1]; o.light_energy = q[2]; o.spot_range = 9; o.shadow_enabled = true; o.shadow_blur = 2.0; o.shadow_bias = 0.05; o.spot_angle = 40
