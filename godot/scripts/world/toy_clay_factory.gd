class_name ToyClayFactory
extends RefCounted
const WoodlandArt = preload("res://scripts/world/woodland_art.gd")

static var _mat_cache: Dictionary = {}
static var _env_prop_cache: Dictionary = {}

# ==============================================================================
# Obsidian 2.2 실물 조형·PBR 텍스처 3D 배경 프롭(.glb) 로더 & 하드웨어 MultiMesh 인스턴서
# ==============================================================================
static func _collect_rel_xform(target: Node3D, stop_root: Node3D) -> Transform3D:
	var xf := Transform3D.IDENTITY
	var cur: Node = target
	while cur != null and cur != stop_root:
		if cur is Node3D:
			xf = (cur as Node3D).transform * xf
		cur = cur.get_parent()
	return xf

static func _load_env_prop_data(slug: String) -> Dictionary:
	if _env_prop_cache.has(slug):
		return _env_prop_cache[slug]
	if slug in ["env_pine_tree", "env_moss_boulder", "env_cliff_crag", "env_maple_tree", "env_sakura_tree"]:
		_env_prop_cache[slug] = WoodlandArt.prop(slug)
		return _env_prop_cache[slug]
	var res_path := "res://assets/env_compact/%s.glb" % slug
	var inst: Node3D = null
	if ResourceLoader.exists(res_path):
		var res_obj = ResourceLoader.load(res_path)
		if res_obj is PackedScene:
			var sc_inst = (res_obj as PackedScene).instantiate()
			if sc_inst is Node3D:
				inst = sc_inst
	if inst == null:
		var abs_path := ProjectSettings.globalize_path(res_path)
		if FileAccess.file_exists(abs_path):
			var doc := GLTFDocument.new()
			var state := GLTFState.new()
			if doc.append_from_file(abs_path, state) == OK:
				var gen := doc.generate_scene(state)
				if gen is Node3D:
					inst = gen
	if inst == null:
		return {}

	var found_mi: MeshInstance3D = null
	if inst is MeshInstance3D and (inst as MeshInstance3D).mesh != null:
		found_mi = inst as MeshInstance3D
	else:
		for ch in inst.find_children("*", "MeshInstance3D", true, false):
			var cand := ch as MeshInstance3D
			if cand != null and cand.mesh != null:
				found_mi = cand
				break
	if found_mi == null:
		inst.free()
		return {}

	var mesh_res: Mesh = found_mi.mesh
	var rel_xf: Transform3D = _collect_rel_xform(found_mi, inst)
	var inst_aabb: AABB = rel_xf * mesh_res.get_aabb()
	var h: float = maxf(0.01, inst_aabb.size.y)
	var s: float = 1.0 / h
	var cx: float = inst_aabb.position.x + inst_aabb.size.x * 0.5
	var cz: float = inst_aabb.position.z + inst_aabb.size.z * 0.5
	var min_y: float = inst_aabb.position.y
	var norm_xf := Transform3D(Basis().scaled(Vector3(s, s, s)), Vector3(-cx * s, -min_y * s - 0.035, -cz * s))
	var unit_xf: Transform3D = norm_xf * rel_xf

	var mat: StandardMaterial3D = null
	if mesh_res.get_surface_count() > 0:
		var raw_m: Material = found_mi.get_active_material(0)
		if raw_m is StandardMaterial3D:
			mat = (raw_m as StandardMaterial3D).duplicate() as StandardMaterial3D
	if mat == null:
		mat = StandardMaterial3D.new()
	# Obsidian 2.2 실감형 미니어처 디오라마 재질: 1024px 고해상도 암석·원목·수목 텍스처 선명 필터링!
	mat.normal_enabled = false
	mat.texture_filter = BaseMaterial3D.TEXTURE_FILTER_LINEAR_WITH_MIPMAPS_ANISOTROPIC
	mat.albedo_color = Color(1.0, 1.0, 1.0)
	if slug == "env_cliff_crag":
		mat.albedo_texture = null
		mat.albedo_color = Color("#968574")
	mat.roughness = 0.78
	mat.metallic = 0.0
	mat.metallic_specular = 0.24
	mat.cull_mode = BaseMaterial3D.CULL_BACK

	var entry := {
		"mesh": mesh_res,
		"mat": mat,
		"unit_xf": unit_xf,
		"aspect_xz": Vector2(inst_aabb.size.x / h, inst_aabb.size.z / h)
	}
	inst.free()
	_env_prop_cache[slug] = entry
	return entry

static func spawn_env_prop(
	slug: String,
	height_m: float,
	pos: Vector3 = Vector3.ZERO,
	rot_y_deg: float = 0.0,
	tint: Color = Color(1, 1, 1),
	non_uniform: Vector3 = Vector3.ONE
) -> Node3D:
	var holder := Node3D.new()
	holder.name = "Prop_" + slug
	holder.position = pos
	holder.rotation_degrees.y = rot_y_deg
	var d: Dictionary = _load_env_prop_data(slug)
	if d.is_empty():
		return holder
	var mi := MeshInstance3D.new()
	mi.mesh = d["mesh"]
	var sc := Vector3(height_m * non_uniform.x, height_m * non_uniform.y, height_m * non_uniform.z)
	mi.transform = Transform3D(Basis().scaled(sc), Vector3.ZERO) * (d["unit_xf"] as Transform3D)
	var base_mat := d["mat"] as StandardMaterial3D
	if tint != Color(1, 1, 1):
		var tinted := base_mat.duplicate() as StandardMaterial3D
		tinted.albedo_color = base_mat.albedo_color * tint
		mi.material_override = tinted
	else:
		mi.material_override = base_mat
	holder.add_child(mi)
	return holder

static func _build_env_prop_multimesh(
	parent: Node3D,
	mm_name: String,
	slug: String,
	placements: Array,
	tint: Color = Color(1, 1, 1)
) -> void:
	if placements.is_empty():
		return
	var d: Dictionary = _load_env_prop_data(slug)
	if d.is_empty():
		return
	var unit_xf: Transform3D = d["unit_xf"]
	var mm := MultiMesh.new()
	mm.transform_format = MultiMesh.TRANSFORM_3D
	mm.use_colors = false
	mm.mesh = d["mesh"]
	mm.instance_count = placements.size()
	for idx in range(placements.size()):
		var item: Dictionary = placements[idx]
		var pos: Vector3 = item["pos"]
		var sc_v: Vector3 = item["scale"]
		var ry: float = float(item.get("rot_y", 0.0))
		var rx: float = float(item.get("rot_x", 0.0))
		var rz: float = float(item.get("rot_z", 0.0))
		var b := Basis.from_euler(Vector3(rx, ry, rz)).scaled(sc_v)
		mm.set_instance_transform(idx, Transform3D(b, pos) * unit_xf)
	var mmi := MultiMeshInstance3D.new()
	mmi.name = mm_name
	mmi.multimesh = mm
	var base_mat := d["mat"] as StandardMaterial3D
	if tint != Color(1, 1, 1):
		var tinted := base_mat.duplicate() as StandardMaterial3D
		tinted.albedo_color = base_mat.albedo_color * tint
		mmi.material_override = tinted
	else:
		mmi.material_override = base_mat
	parent.add_child(mmi)

static func _get_terrain_pbr_material() -> StandardMaterial3D:
	if _mat_cache.has("terrain_pbr_v090"):
		return _mat_cache["terrain_pbr_v090"]
	var fn := FastNoiseLite.new()
	fn.seed = 4021
	fn.noise_type = FastNoiseLite.TYPE_CELLULAR
	fn.frequency = 0.12
	fn.fractal_octaves = 4
	var grad := Gradient.new()
	grad.colors = PackedColorArray([Color(0.93, 0.89, 0.83), Color(1.0, 0.97, 0.93)])
	var alb_tex := NoiseTexture2D.new()
	alb_tex.width = 512
	alb_tex.height = 512
	alb_tex.seamless = true
	alb_tex.noise = fn
	alb_tex.color_ramp = grad

	var mat := StandardMaterial3D.new()
	mat.vertex_color_use_as_albedo = true
	mat.albedo_texture = alb_tex
	mat.normal_enabled = false
	mat.cull_mode = BaseMaterial3D.CULL_DISABLED
	mat.roughness = 0.88
	mat.metallic = 0.0
	mat.metallic_specular = 0.14
	_mat_cache["terrain_pbr_v090"] = mat
	return mat

static func _get_stone_step_material() -> StandardMaterial3D:
	if _mat_cache.has("stone_step_v080"):
		return _mat_cache["stone_step_v080"]
	var fn := FastNoiseLite.new()
	fn.seed = 8812
	fn.frequency = 0.09
	fn.fractal_octaves = 3
	var grad := Gradient.new()
	grad.colors = PackedColorArray([Color(0.82, 0.80, 0.77), Color(0.98, 0.96, 0.93)])
	var alb := NoiseTexture2D.new()
	alb.width = 256
	alb.height = 256
	alb.seamless = true
	alb.noise = fn
	alb.color_ramp = grad

	var mat := StandardMaterial3D.new()
	mat.vertex_color_use_as_albedo = true
	mat.albedo_texture = alb
	mat.normal_enabled = false
	mat.roughness = 0.80
	mat.metallic_specular = 0.20
	_mat_cache["stone_step_v080"] = mat
	return mat

static func _get_river_foam_material(water_hex: String) -> StandardMaterial3D:
	var key := "river_foam_" + water_hex
	if _mat_cache.has(key):
		return _mat_cache[key]
	var fn := FastNoiseLite.new()
	fn.seed = 6109
	fn.noise_type = FastNoiseLite.TYPE_CELLULAR
	fn.frequency = 0.075
	fn.fractal_octaves = 3
	var base_c := Color(water_hex).darkened(0.16)
	var foam_c := base_c.lerp(Color(0.92, 0.97, 0.98), 0.68)
	var grad := Gradient.new()
	grad.offsets = PackedFloat32Array([0.0, 0.62, 1.0])
	grad.colors = PackedColorArray([base_c.darkened(0.20), base_c, foam_c])
	var alb := NoiseTexture2D.new()
	alb.width = 256
	alb.height = 256
	alb.seamless = true
	alb.noise = fn
	alb.color_ramp = grad

	var mat := StandardMaterial3D.new()
	mat.albedo_texture = alb
	mat.albedo_color = Color(1, 1, 1, 0.92)
	mat.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
	mat.normal_enabled = false
	mat.roughness = 0.24
	mat.metallic_specular = 0.45
	mat.cull_mode = BaseMaterial3D.CULL_DISABLED
	_mat_cache[key] = mat
	return mat

static func clay_mat(hex: String, rough: float = 0.85) -> StandardMaterial3D:
	var key := "clay_" + hex + "_" + str(rough)
	if _mat_cache.has(key):
		return _mat_cache[key]
	var m := StandardMaterial3D.new()
	# 눈부심 없는 차분하고 포근한 반광(Satin) 미니어처 도색 질감!
	m.albedo_color = Color(hex).darkened(0.14)
	m.roughness = clampf(rough * 0.68, 0.48, 0.72)
	m.metallic = 0.0
	m.metallic_specular = 0.24
	_mat_cache[key] = m
	return m

static func vinyl_mat(hex: String) -> StandardMaterial3D:
	var key := "vinyl_" + hex
	if _mat_cache.has(key):
		return _mat_cache[key]
	var m := StandardMaterial3D.new()
	m.albedo_color = Color(hex).darkened(0.12)
	m.roughness = 0.42
	m.metallic = 0.02
	m.metallic_specular = 0.36
	_mat_cache[key] = m
	return m

static func water_mat(hex: String) -> StandardMaterial3D:
	var key := "water_" + hex
	if _mat_cache.has(key):
		return _mat_cache[key]
	var m := StandardMaterial3D.new()
	var c := Color(hex).darkened(0.24)
	c.a = 0.88
	m.albedo_color = c
	m.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
	m.roughness = 0.24
	m.metallic = 0.04
	m.metallic_specular = 0.45
	_mat_cache[key] = m
	return m

static func glow_mat(hex: String, energy: float = 0.55) -> StandardMaterial3D:
	var key := "glow_" + hex + "_" + str(energy)
	if _mat_cache.has(key):
		return _mat_cache[key]
	var m := StandardMaterial3D.new()
	m.albedo_color = Color(hex).darkened(0.08)
	m.emission_enabled = true
	m.emission = Color(hex).darkened(0.10)
	m.emission_energy_multiplier = clampf(energy * 0.16, 0.06, 0.38)
	m.roughness = 0.45
	_mat_cache[key] = m
	return m

static func _tri_wave(x: float) -> float:
	return 2.0 * absf(2.0 * (x - floor(x + 0.5))) - 1.0

static func trail_pos(
	u: float,
	route: String,
	slope_deg: float,
	length_units: float,
	country_id: String = "kr_gureumbawi",
	zone_idx: int = 0
) -> Vector3:
	var z: float = -u * length_units
	var base_rise: float = u * length_units * tan(deg_to_rad(clampf(slope_deg * 0.44, 2.5, 22.0)))
	var y_bump: float = 0.0
	var center_x: float = 0.0

	match country_id:
		"jp_fuji":
			# 직선 신사 참배길 -> 도리이 커브 -> 화산 사면 지그재그 스위치백
			if u < 0.24:
				center_x = sin(u * PI * 2.0) * 1.1
			elif u < 0.56:
				center_x = sin((u - 0.24) * PI * 3.2) * 4.8
			else:
				center_x = _tri_wave((u - 0.56) * (4.5 + float(zone_idx % 3))) * 5.6
			y_bump = sin(u * PI * 4.0) * 0.35
		"ch_matterhorn":
			# 탁 트인 알프스 초원 대형 루프 -> 고가 아치 돌다리 횡단
			center_x = sin(u * PI * (1.8 + float(zone_idx % 2) * 0.7)) * 6.8 + cos(u * PI * 3.4) * 1.6
			if u > 0.42 and u < 0.64:
				y_bump = sin(((u - 0.42) / 0.22) * PI) * 1.35
		"us_yosemite":
			# 거대 세쿼이아 터널 통과 후 붉은 협곡 절벽 테라스 지그재그
			if u < 0.30:
				center_x = -2.2 + sin(u * PI * 2.5) * 1.4
			else:
				center_x = 3.2 + _tri_wave((u - 0.30) * (3.6 + float(zone_idx % 3))) * 4.9
			y_bump = (1.0 - cos(u * PI * 2.0)) * 0.45
		"ca_banff":
			# 에메랄드 빙하호수 수상 보드워크 지그재그 -> 설릉 오르막
			if u > 0.14 and u < 0.66:
				center_x = _tri_wave((u - 0.14) * 3.8) * 4.4
				y_bump = -0.15
			else:
				center_x = sin(u * PI * 2.6) * 3.8
				y_bump = 0.3 * sin(u * PI * 3.0)
		_:
			# 대한민국 설악·구름바위산: 계곡 징검다리 & 돌계단 아홉굽이
			var bends: float = 2.6 + float(zone_idx % 4) * 0.85
			if zone_idx == 3 or zone_idx == 6:
				center_x = _tri_wave(u * 4.5) * 4.8
			else:
				center_x = sin(u * PI * bends) * 3.6 + sin(u * PI * 1.3) * 1.5
			y_bump = sin(u * PI * 5.0) * 0.22

	if country_id == "kr_gureumbawi" and zone_idx <= 1:
		center_x += 1.65 * sin(z * 0.45) * exp(-u * 6.0)
	var branch_offset: float = 0.0
	if u > 0.16 and u < 0.78:
		var bt: float = sin(((u - 0.16) / 0.62) * PI)
		var spread: float = 3.15 if (zone_idx != 4 and zone_idx != 7) else 2.05
		branch_offset = (-spread if route == "left" else spread) * bt

	return Vector3(center_x * 0.66 + branch_offset, base_rise + y_bump, z)

static func _footbridge() -> Node3D:
	var span := Node3D.new()
	var timber := clay_mat("#986541", 0.85)
	var rope := clay_mat("#c49a67", 0.92)
	var previous := Vector3.ZERO
	for i in range(13):
		var t := i / 12.0
		var deck := Vector3((t - 0.5) * 3.35, -0.18 * sin(t * PI), 0)
		_add_box(span, Vector3(0.26, 0.09, 0.69), deck, timber)
		for side in [-1.0, 1.0]:
			var edge := Vector3(0, 0.46, side * 0.34)
			if i % 3 == 0:
				_add_cyl(span, 0.036, 0.047, 0.57, deck + edge - Vector3.UP * 0.23, timber)
			if i > 0:
				var segment := deck - previous
				var rail := _add_cyl(span, 0.024, 0.024, segment.length() + 0.012, (previous + deck) * 0.5 + edge, rope)
				rail.quaternion = Quaternion(Vector3.UP, segment.normalized())
		previous = deck
	return span

static func _trail_flowers(root: Node3D, anchor: Vector3) -> void:
	var leaf := clay_mat("#487239", 0.85)
	var ivory := clay_mat("#fff2c5", 0.79)
	var pollen := clay_mat("#eaab46", 0.72)
	for offset in [Vector3.ZERO, Vector3(0.18, 0, -0.22), Vector3(-0.14, 0, -0.13)]:
		var center: Vector3 = anchor + offset
		_add_sphere(root, 0.078, 0.05, center, leaf)
		for petal in range(5):
			var angle := petal * TAU / 5.0
			_add_sphere(root, 0.042, 0.035, center + Vector3(cos(angle)*0.044, 0.075, sin(angle)*0.044), ivory)
		_add_sphere(root, 0.027, 0.038, center + Vector3.UP * 0.087, pollen)

static func _trail_cabin() -> Node3D:
	return WoodlandArt.cabin()

static func load_or_build_character(slug: String, _role_color: String = "#4f74b3", equipped: Dictionary = {}) -> Node3D:
	var holder := Node3D.new()
	holder.name = "Char_" + slug

	# 발밑 접지 그림자 (피규어가 바닥에 착 붙어 보이도록)
	var shadow := MeshInstance3D.new()
	var sm := CylinderMesh.new()
	sm.top_radius = 0.36
	sm.bottom_radius = 0.38
	sm.height = 0.02
	shadow.mesh = sm
	shadow.position = Vector3(0, 0.015, 0)
	var sh_mat := StandardMaterial3D.new()
	sh_mat.albedo_color = Color(0.08, 0.06, 0.05, 0.42)
	sh_mat.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
	sh_mat.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	shadow.material_override = sh_mat
	holder.add_child(shadow)

	var path := "res://assets/meshy_characters/%s_walk.glb" % slug
	var packed := load(path) as PackedScene
	if packed == null:
		push_error("Missing Meshy character: " + path)
		return holder
	var model := packed.instantiate() as Node3D
	model.name = "MeshyModel"
	holder.add_child(model)
	holder.set_meta("is_meshy_glb", true)
	_play_first_anim_if_any(model)

	if not equipped.is_empty():
		attach_equipment_visuals(holder, equipped)
	return holder

static func _play_first_anim_if_any(node: Node) -> void:
	for child in node.find_children("*", "AnimationPlayer", true, false):
		var ap := child as AnimationPlayer
		var list := ap.get_animation_list()
		if list.size() > 0:
			var anim_obj := ap.get_animation(list[0])
			if anim_obj != null:
				anim_obj.loop_mode = Animation.LOOP_LINEAR
			ap.play(list[0])
			return

static func _add_box(parent: Node3D, sz: Vector3, pos: Vector3, mat: Material, rot_deg: Vector3 = Vector3.ZERO) -> MeshInstance3D:
	var mi := MeshInstance3D.new()
	var bm := BoxMesh.new()
	bm.size = sz
	mi.mesh = bm
	mi.position = pos
	mi.rotation_degrees = rot_deg
	mi.material_override = mat
	parent.add_child(mi)
	return mi

static func _add_cyl(parent: Node3D, r_top: float, r_bot: float, h: float, pos: Vector3, mat: Material, rot_deg: Vector3 = Vector3.ZERO) -> MeshInstance3D:
	var mi := MeshInstance3D.new()
	var cm := CylinderMesh.new()
	cm.top_radius = r_top
	cm.bottom_radius = r_bot
	cm.height = h
	mi.mesh = cm
	mi.position = pos
	mi.rotation_degrees = rot_deg
	mi.material_override = mat
	parent.add_child(mi)
	return mi

static func _add_sphere(parent: Node3D, r: float, h: float, pos: Vector3, mat: Material) -> MeshInstance3D:
	var mi := MeshInstance3D.new()
	var sm := SphereMesh.new()
	sm.radius = r
	sm.height = h
	mi.mesh = sm
	mi.position = pos
	mi.material_override = mat
	parent.add_child(mi)
	return mi

static func _add_torus(parent: Node3D, r_in: float, r_out: float, pos: Vector3, mat: Material, rot_deg: Vector3 = Vector3.ZERO) -> MeshInstance3D:
	var mi := MeshInstance3D.new()
	var tm := TorusMesh.new()
	tm.inner_radius = r_in
	tm.outer_radius = r_out
	mi.mesh = tm
	mi.position = pos
	mi.rotation_degrees = rot_deg
	mi.material_override = mat
	parent.add_child(mi)
	return mi

static func attach_equipment_visuals(holder: Node3D, equipped: Dictionary) -> void:
	var old := holder.get_node_or_null("EquipProps")
	if old != null:
		old.queue_free()
	var props := Node3D.new()
	props.name = "EquipProps"
	holder.add_child(props)

	# 1. HEAD (기존 코믹 장비 + 5개국 국가 희귀 보물 머리 장식)
	var head_id := str(equipped.get("head", "head_none"))
	match head_id:
		"head_flower_helmet":
			_add_sphere(props, 0.34, 0.34, Vector3(0, 1.56, 0), vinyl_mat("#ffd23f"))
			for i in range(6):
				var ang := float(i) / 6.0 * TAU
				_add_sphere(props, 0.075, 0.12, Vector3(cos(ang) * 0.31, 1.54, sin(ang) * 0.31), vinyl_mat("#ff6fae"))
		"head_pot_lid":
			_add_cyl(props, 0.36, 0.38, 0.08, Vector3(0, 1.62, 0), vinyl_mat("#e2b857"))
			_add_cyl(props, 0.06, 0.06, 0.08, Vector3(0, 1.69, 0), vinyl_mat("#222222"))
		"head_goblin_horn":
			_add_cyl(props, 0.01, 0.09, 0.32, Vector3(0, 1.72, 0.08), vinyl_mat("#e04838"))
		"head_dragon_crown":
			_add_cyl(props, 0.28, 0.24, 0.20, Vector3(0, 1.66, 0), glow_mat("#ffd700", 1.9))
			_add_cyl(props, 0.02, 0.06, 0.24, Vector3(-0.16, 1.80, 0.08), glow_mat("#ff9f1c", 1.8))
			_add_cyl(props, 0.02, 0.06, 0.24, Vector3(0.16, 1.80, 0.08), glow_mat("#ff9f1c", 1.8))
		"head_neon_headset":
			_add_torus(props, 0.28, 0.34, Vector3(0, 1.50, 0), glow_mat("#00e5ff", 1.6), Vector3(0, 0, 90))
		"treasure_kr_gold_crown":
			# 🇰🇷 천년 신라 황금 금관 (2등신 오리지널 캐릭터 머리 높이에 정확히 안착!)
			_add_torus(props, 0.16, 0.20, Vector3(0, 1.24, 0), glow_mat("#ffd700", 1.8))
			for sx in [-0.12, 0.0, 0.12]:
				_add_box(props, Vector3(0.035, 0.17, 0.025), Vector3(sx, 1.34, 0.11 if sx == 0.0 else 0.06), glow_mat("#ffd700", 1.9))
				_add_box(props, Vector3(0.095, 0.03, 0.025), Vector3(sx, 1.37, 0.11 if sx == 0.0 else 0.06), glow_mat("#ffd700", 1.9))
				_add_sphere(props, 0.026, 0.048, Vector3(sx + 0.035, 1.31, 0.12), glow_mat("#2ec4b6", 1.5))
		"treasure_jp_kitsune_mask":
			_add_sphere(props, 0.14, 0.22, Vector3(0.11, 1.24, 0.14), vinyl_mat("#fffcf7"))
			_add_cyl(props, 0.01, 0.05, 0.12, Vector3(0.05, 1.35, 0.14), vinyl_mat("#e63946"))
			_add_cyl(props, 0.01, 0.05, 0.12, Vector3(0.17, 1.35, 0.14), vinyl_mat("#e63946"))
			_add_sphere(props, 0.05, 0.10, Vector3(-0.28, 1.20, 0.08), glow_mat("#4cc9f0", 2.0))
			_add_sphere(props, 0.05, 0.10, Vector3(0.30, 1.26, -0.04), glow_mat("#4cc9f0", 2.0))
		"treasure_ch_edelweiss_crown":
			_add_torus(props, 0.16, 0.20, Vector3(0, 1.24, 0), glow_mat("#90e0ef", 1.7))
			for i in range(6):
				var ang2 := float(i) / 6.0 * TAU
				_add_cyl(props, 0.01, 0.038, 0.15, Vector3(cos(ang2) * 0.17, 1.33, sin(ang2) * 0.17), glow_mat("#caf0f8", 1.9))
			_add_sphere(props, 0.055, 0.085, Vector3(0, 1.30, 0.18), glow_mat("#ffffff", 1.6))
		"treasure_us_goldpan_hat":
			_add_cyl(props, 0.30, 0.32, 0.04, Vector3(0, 1.24, 0), clay_mat("#9c6644", 0.75))
			_add_cyl(props, 0.16, 0.19, 0.15, Vector3(0, 1.32, 0), clay_mat("#7f4f24", 0.75))
			_add_sphere(props, 0.055, 0.085, Vector3(0, 1.29, 0.18), glow_mat("#ffd700", 2.0))

	# 2. BACKPACK (오리지널 메쉬에 기본 배낭이 이미 정교하게 조형되어 있으므로, 특수 보물 장착 시에만 추가!)
	var pack_id := str(equipped.get("backpack", "pack_office"))
	match pack_id:
		"pack_watermelon":
			_add_sphere(props, 0.22, 0.38, Vector3(0, 0.52, -0.22), vinyl_mat("#2f8f46"))
		"pack_gimbap":
			_add_cyl(props, 0.13, 0.13, 0.44, Vector3(0, 0.52, -0.22), vinyl_mat("#232629"))
		"pack_rocket_jetpack":
			for sx2 in [-0.12, 0.12]:
				_add_cyl(props, 0.07, 0.085, 0.38, Vector3(sx2, 0.52, -0.22), vinyl_mat("#e8ecf2"))
				_add_sphere(props, 0.06, 0.16, Vector3(sx2, 0.30, -0.22), glow_mat("#ff5d3a", 2.4))
		"treasure_kr_haetae_pack":
			_add_sphere(props, 0.17, 0.30, Vector3(0, 0.50, -0.24), glow_mat("#e9c46a", 1.2))
			_add_sphere(props, 0.12, 0.20, Vector3(0, 0.68, -0.25), glow_mat("#ffd166", 1.4))
			_add_cyl(props, 0.01, 0.032, 0.09, Vector3(0, 0.80, -0.24), glow_mat("#ffffff", 1.8))
		"treasure_jp_maneki_pack":
			_add_sphere(props, 0.18, 0.32, Vector3(0, 0.50, -0.24), glow_mat("#ffd166", 1.3))
			_add_cyl(props, 0.01, 0.045, 0.10, Vector3(-0.09, 0.70, -0.24), vinyl_mat("#e63946"))
			_add_cyl(props, 0.01, 0.045, 0.10, Vector3(0.09, 0.70, -0.24), vinyl_mat("#e63946"))
			_add_sphere(props, 0.045, 0.09, Vector3(0, 0.48, -0.38), glow_mat("#e63946", 1.6))
		"treasure_ch_cuckoo_pack":
			_add_box(props, Vector3(0.28, 0.30, 0.18), Vector3(0, 0.52, -0.24), clay_mat("#8d5b3c", 0.78))
			_add_box(props, Vector3(0.32, 0.10, 0.22), Vector3(0, 0.70, -0.24), clay_mat("#c1121f", 0.78))
			_add_torus(props, 0.065, 0.095, Vector3(0, 0.52, -0.34), glow_mat("#ffd700", 1.8), Vector3(90, 0, 0))
			_add_sphere(props, 0.048, 0.085, Vector3(0, 0.62, -0.36), glow_mat("#00b4d8", 1.7))
		"treasure_us_blueox_pack":
			_add_sphere(props, 0.19, 0.32, Vector3(0, 0.52, -0.24), vinyl_mat("#2563eb"))
			_add_cyl(props, 0.015, 0.04, 0.14, Vector3(-0.13, 0.70, -0.25), vinyl_mat("#f8fafc"), Vector3(0, 0, 35))
			_add_cyl(props, 0.015, 0.04, 0.14, Vector3(0.13, 0.70, -0.25), vinyl_mat("#f8fafc"), Vector3(0, 0, -35))
		"treasure_ca_maple_pack":
			_add_sphere(props, 0.17, 0.28, Vector3(0, 0.48, -0.24), glow_mat("#f77f00", 1.7))
			_add_sphere(props, 0.11, 0.18, Vector3(0, 0.68, -0.24), glow_mat("#fcbf49", 1.9))
		_:
			pass

	# 3. HAND (기존 스틱 + 국가별 전설 보물 스틱)
	var hand_id := str(equipped.get("hand", "hand_none"))
	match hand_id:
		"hand_green_onion":
			_add_cyl(props, 0.045, 0.055, 1.25, Vector3(0.38, 0.88, 0.16), vinyl_mat("#4eb84e"))
			_add_cyl(props, 0.05, 0.055, 0.38, Vector3(0.38, 0.35, 0.16), vinyl_mat("#f5f7f2"))
		"hand_gold_axe":
			_add_cyl(props, 0.035, 0.04, 1.10, Vector3(0.38, 0.82, 0.16), clay_mat("#7a4b2c"))
			_add_box(props, Vector3(0.28, 0.22, 0.06), Vector3(0.42, 1.28, 0.18), glow_mat("#ffd23f", 1.6))
		"treasure_kr_ginseng_staff":
			# 🇰🇷 천년 황금산삼 지팡이
			_add_cyl(props, 0.04, 0.06, 1.18, Vector3(0.38, 0.86, 0.16), glow_mat("#ffd166", 1.7))
			_add_sphere(props, 0.11, 0.16, Vector3(0.38, 1.48, 0.16), glow_mat("#52b788", 1.8))
			_add_sphere(props, 0.06, 0.10, Vector3(0.38, 1.60, 0.16), glow_mat("#e63946", 2.2))
		"treasure_jp_bamboo_lantern":
			# 🇯🇵 카구야 공주의 달빛 대나무통
			_add_cyl(props, 0.065, 0.07, 1.20, Vector3(0.38, 0.88, 0.16), vinyl_mat("#40916c"))
			_add_sphere(props, 0.09, 0.18, Vector3(0.38, 1.48, 0.16), glow_mat("#ffee88", 2.6))
		"treasure_ch_alphorn_staff":
			# 🇨🇭 알프호른 황금 나팔스틱
			_add_cyl(props, 0.035, 0.05, 1.15, Vector3(0.38, 0.86, 0.16), glow_mat("#f3a712", 1.5))
			_add_cyl(props, 0.14, 0.05, 0.28, Vector3(0.44, 0.34, 0.30), glow_mat("#ffd700", 1.8), Vector3(55, 0, 0))
		"treasure_us_eagle_staff":
			# 🇺🇸 요세미티 황금 독수리 토템스틱
			_add_cyl(props, 0.04, 0.045, 1.18, Vector3(0.38, 0.86, 0.16), clay_mat("#7f4f24"))
			_add_box(props, Vector3(0.48, 0.08, 0.10), Vector3(0.38, 1.48, 0.16), glow_mat("#ffb703", 2.0))
			_add_sphere(props, 0.09, 0.16, Vector3(0.38, 1.56, 0.18), glow_mat("#ffffff", 1.6))
		"treasure_ca_canoe_paddle":
			# 🇨🇦 하늘 나는 전설의 황금 카누 노
			_add_cyl(props, 0.03, 0.03, 0.85, Vector3(0.38, 0.72, 0.16), glow_mat("#ffd166", 1.5))
			_add_box(props, Vector3(0.16, 0.46, 0.04), Vector3(0.38, 1.32, 0.16), glow_mat("#48cae4", 2.0))

	# 4. ACCESSORY / AURA (기존 오라 + 5개국 신화 후광 보물)
	var acc_id := str(equipped.get("acc", "acc_none"))
	match acc_id:
		"acc_spirit_beard":
			_add_sphere(props, 0.18, 0.42, Vector3(0, 1.02, 0.24), clay_mat("#f7f9fc", 0.9))
		"acc_golden_halo_aura":
			_add_torus(props, 0.36, 0.41, Vector3(0, 0.96, -0.16), glow_mat("#ffd700", 2.0), Vector3(90, 0, 0))
		"acc_pet_squirrel":
			_add_sphere(props, 0.10, 0.20, Vector3(-0.30, 1.12, 0.06), glow_mat("#f5b700", 1.2))
		"treasure_kr_sunmoon_aura":
			# 🇰🇷 일월오봉도 해·달 왕실 후광 (어깨선과 1:1 조화를 이루는 아담한 왕실 광배!)
			_add_torus(props, 0.38, 0.43, Vector3(0, 0.98, -0.18), glow_mat("#ffd700", 1.9), Vector3(90, 0, 0))
			_add_sphere(props, 0.085, 0.17, Vector3(-0.32, 1.26, -0.17), glow_mat("#ff4d4d", 2.1))
			_add_sphere(props, 0.08, 0.16, Vector3(0.32, 1.26, -0.17), glow_mat("#f8f9fa", 1.9))
		"treasure_jp_sakura_aura":
			# 🇯🇵 후지 초승달 벚꽃 폭풍 오라
			_add_torus(props, 0.37, 0.42, Vector3(0, 0.98, -0.18), glow_mat("#ff85a1", 1.9), Vector3(90, 0, 20))
			for pi in range(6):
				var pa := float(pi) / 6.0 * TAU
				_add_sphere(props, 0.045, 0.075, Vector3(cos(pa) * 0.40, 0.98 + sin(pa) * 0.40, -0.16), glow_mat("#ffc2d1", 2.0))
		"treasure_ch_cowbell":
			# 🇨🇭 알프스 대장 황금 카우벨
			_add_cyl(props, 0.07, 0.11, 0.14, Vector3(0, 0.94, 0.20), glow_mat("#ffd700", 1.8))
		"treasure_us_starlight_aura":
			# 🇺🇸 에메랄드 성화 & 골든스타 오라
			_add_torus(props, 0.38, 0.42, Vector3(0, 0.98, -0.18), glow_mat("#06d6a0", 1.9), Vector3(90, 0, 0))
			for si in range(5):
				var sa := float(si) / 5.0 * TAU
				_add_sphere(props, 0.055, 0.095, Vector3(cos(sa) * 0.40, 0.98 + sin(sa) * 0.40, -0.16), glow_mat("#ffd166", 2.1))
		"treasure_ca_aurora_aura":
			# 🇨🇦 밴프 극광(오로라) 커튼 3중 후광
			_add_torus(props, 0.34, 0.38, Vector3(0, 1.48, 0), glow_mat("#06d6a0", 2.0))
			_add_torus(props, 0.41, 0.45, Vector3(0, 1.56, 0), glow_mat("#48cae4", 1.9), Vector3(12, 0, 8))
			_add_torus(props, 0.27, 0.31, Vector3(0, 1.64, 0), glow_mat("#9b5de5", 1.9), Vector3(-10, 0, -8))

	# 5. SHOES (잠수 오리발 + 캐나다 곰발바닥 황금 설피)
	var shoes_id := str(equipped.get("shoes", "shoes_sneakers"))
	if shoes_id == "shoes_flippers":
		for sx3 in [-0.14, 0.14]:
			_add_box(props, Vector3(0.18, 0.05, 0.48), Vector3(sx3, 0.04, 0.18), vinyl_mat("#ffcc29"))
	elif shoes_id == "treasure_ca_snowshoes":
		for sx4 in [-0.16, 0.16]:
			_add_cyl(props, 0.18, 0.18, 0.04, Vector3(sx4, 0.03, 0.06), glow_mat("#fcbf49", 1.5))


static func build_zone_diorama(zone: Dictionary, hidden_list: Array, mountain: Dictionary = {}) -> Node3D:
	var root := Node3D.new()
	var z_idx: int = int(zone.get("index", 0))
	var country_id: String = str(mountain.get("id", "kr_gureumbawi"))
	root.name = "ZoneDiorama_%s_z%d" % [country_id, z_idx]

	var slope: float = float(zone.get("slope_deg", 10.0))
	var length_units: float = float(zone.get("length_m", 650.0)) / 8.0
	var palette: Dictionary = mountain.get("theme_palette", zone.get("theme_palette", {}))
	if palette.is_empty():
		palette = zone.get("theme_palette", {})

	var ground_hex: String = str(palette.get("ground", "#b89062"))
	var terrace_hex: String = str(mountain.get("terrace_color", "#5b783c"))
	var cliff_hex: String = str(mountain.get("cliff_color", "#7b756d"))
	var water_hex: String = str(mountain.get("water_color", "#2ca6b8"))
	var is_snow_zone: bool = (z_idx >= 6) or (country_id == "ch_matterhorn" and z_idx >= 4) or (country_id == "ca_banff" and z_idx >= 4)
	if is_snow_zone:
		terrace_hex = "#dce6f0"

	# 1. Obsidian 2.2 스타일: 노멀맵·돌결 PBR 산악 능선 & 협곡 지형 (평면 잔디밭 완전 제거!)
	var terrain_mi := _build_sculpted_clay_terrain(slope, length_units, country_id, z_idx, ground_hex, terrace_hex, cliff_hex)
	root.add_child(terrain_mi)

	# 2. 연속 포말 계곡 급류 리본 메쉬 & 절벽 아래 3D 뭉게 운해(Sea of Clouds)
	_build_water_and_clouds(root, slope, length_units, country_id, z_idx, water_hex)

	# 3. 2열 지그재그 화강암 돌계단 / 캐나다 원목 수상데크 (단 1개 MultiMeshInstance3D!)
	_build_trail_flagstones_multimesh(root, slope, length_units, country_id, z_idx)

	# 4. 실물 조형·PBR 텍스처 3D 프롭(.glb) 4종 하드웨어 인스턴싱 (화강암 암벽·이끼 바위·침엽수·단풍/벚나무!)
	_build_obsidian22_forest_and_cliffs(root, slope, length_units, country_id, z_idx, is_snow_zone)

	# 5. 야생화 & 강변 조약돌 디테일 MultiMesh
	_build_zelda_miniature_multimeshes(root, slope, length_units, country_id, z_idx, is_snow_zone)

	_build_trail_grass(root, slope, length_units, country_id, z_idx)
	# 6. 길가 석등 / 목책 포인트 (간격 여유 배치)
	var step_count: int = int(length_units * 1.05)
	for step_i in range(0, step_count, 10):
		var u: float = float(step_i) / float(maxi(1, step_count))
		var p: Vector3 = trail_pos(u, "left", slope, length_units, country_id, z_idx)
		var side_prop := _make_country_wayside_marker(country_id, step_i)
		side_prop.scale = Vector3(0.46, 0.46, 0.46)
		side_prop.position = p + Vector3(0.74 if (step_i % 20 == 0) else -0.74, 0.0, 0.0)
		root.add_child(side_prop)

	# 7. 갈림길 원목 이정표 (0.48×)
	var fork_sign := _make_wooden_fork_signpost()
	fork_sign.scale = Vector3(0.48, 0.48, 0.48)
	fork_sign.position = trail_pos(0.145, "left", slope, length_units, country_id, z_idx) + Vector3(0.72, 0.0, 0.0)
	root.add_child(fork_sign)

	# 8. 국가별 시그니처 실물 3D 랜드마크(정자·출렁다리·도리이·세쿼이아·카누) & 운해 너머 원경 영봉
	_populate_country_signature_landmarks(root, country_id, z_idx, slope, length_units)

	# 9. 상단 합류 광장 통나무 산장 (.glb 실물 조형, 캐릭터 문 높이 1:1!)
	var lodge := _make_country_lodge(country_id)
	lodge.scale = Vector3(0.54, 0.54, 0.54)
	lodge.position = trail_pos(0.84, "left", slope, length_units, country_id, z_idx) + Vector3(-2.15, 0.0, -0.6)
	lodge.rotation_degrees.y = 22.0
	root.add_child(lodge)

	# 10. 히든미션 황금 보물 제단 & 정상석 포토존
	if hidden_list.size() > 0:
		var secret_shrine := _make_treasure_shrine()
		secret_shrine.name = "HiddenMissionTrigger"
		secret_shrine.scale = Vector3(0.50, 0.50, 0.50)
		secret_shrine.position = trail_pos(0.38, "left", slope, length_units, country_id, z_idx) + Vector3(-1.75, 0.05, -0.8)
		root.add_child(secret_shrine)

	if z_idx == 7:
		var stele := _make_summit_monument(country_id)
		stele.scale = Vector3(0.55, 0.55, 0.55)
		stele.position = trail_pos(0.95, "left", slope, length_units, country_id, z_idx) + Vector3(0, 0.0, -1.0)
		root.add_child(stele)

	return root

static func _build_trail_flagstones_multimesh(
	root: Node3D,
	slope_deg: float,
	length_units: float,
	country_id: String,
	zone_idx: int
) -> void:
	var rng := RandomNumberGenerator.new()
	rng.seed = 5501 + zone_idx * 41 + country_id.hash() % 613
	var xforms: Array = []
	var cols: Array = []

	var total_rows: int = int(length_units * 2.15)
	var stone_palette := [Color("#9c958b"), Color("#898279"), Color("#aba398"), Color("#7e7870")]
	if country_id == "jp_fuji":
		stone_palette = [Color("#625f69"), Color("#74707a"), Color("#54515a"), Color("#827e88")]
	elif country_id == "us_yosemite":
		stone_palette = [Color("#a86544"), Color("#945537"), Color("#b87552"), Color("#874d32")]
	elif country_id == "ch_matterhorn":
		stone_palette = [Color("#9ba6b0"), Color("#8a959f"), Color("#adb7c0"), Color("#7d8791")]

	for ri in range(total_rows):
		var u: float = float(ri) / float(maxi(1, total_rows))
		var routes := ["left", "right"] if (u > 0.16 and u < 0.78) else ["left"]
		for r_str in routes:
			var p: Vector3 = trail_pos(u, str(r_str), slope_deg, length_units, country_id, zone_idx)
			var p_next: Vector3 = trail_pos(minf(1.0, u + 0.012), str(r_str), slope_deg, length_units, country_id, zone_idx)
			var dir_xz := Vector2(p_next.x - p.x, p_next.z - p.z)
			var yaw: float = atan2(dir_xz.x, dir_xz.y) if dir_xz.length() > 0.001 else 0.0

			if country_id == "ca_banff" and u > 0.14 and u < 0.66:
				# 캐나다 호수 위 지그재그 원목 수상 데크 널빤지
				var b_plank := Basis(Vector3.UP, yaw + rng.randf_range(-0.03, 0.03)).scaled(Vector3(1.12, 0.08, 0.36))
				xforms.append(Transform3D(b_plank, p + Vector3(0, -0.02, 0)))
				cols.append(Color("#8c5a36") if ri % 2 == 0 else Color("#7a4d2d"))
			else:
				# 06번 & Obsidian 2.2 시안 동일: 황토 흙길에 폭신하게 박힌 3열 자연 둥근 화강암 조약돌 계단!
				for col_i in range(2):
					var lat: float = (float(col_i) - 0.5) * 0.57 + rng.randf_range(-0.04, 0.04)
					var fwd_z: float = rng.randf_range(-0.06, 0.06)
					var right_vec := Vector3(cos(yaw), 0.0, -sin(yaw))
					var fwd_vec := Vector3(sin(yaw), 0.0, cos(yaw))
					var sp: Vector3 = p + right_vec * lat + fwd_vec * fwd_z + Vector3(0, 0.005, 0)
					var sw: float = rng.randf_range(0.53, 0.59)
					var sd: float = rng.randf_range(0.36, 0.43)
					var b_st := Basis(Vector3.UP, yaw + rng.randf_range(-0.09, 0.09)) * Basis.from_scale(Vector3(sw, 0.12, sd))
					xforms.append(Transform3D(b_st, sp))
					cols.append(stone_palette[(ri + col_i + 4) % stone_palette.size()])

	var mm := MultiMesh.new()
	mm.transform_format = MultiMesh.TRANSFORM_3D
	mm.use_colors = true
	var slab := BoxMesh.new()
	slab.subdivide_width = 5
	slab.subdivide_depth = 5
	slab.subdivide_height = 5
	var arrays := slab.get_mesh_arrays()
	var points: PackedVector3Array = arrays[Mesh.ARRAY_VERTEX]
	var normals: PackedVector3Array = arrays[Mesh.ARRAY_NORMAL]
	for i in range(points.size()):
		var core := points[i].clamp(Vector3.ONE * -0.34, Vector3.ONE * 0.34)
		normals[i] = (points[i] - core).normalized()
		points[i] = core + normals[i] * 0.16
	arrays[Mesh.ARRAY_VERTEX] = points
	arrays[Mesh.ARRAY_NORMAL] = normals
	var stone := ArrayMesh.new()
	stone.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, arrays)
	mm.mesh = stone
	mm.instance_count = xforms.size()
	for i in range(xforms.size()):
		mm.set_instance_transform(i, xforms[i])
		mm.set_instance_color(i, cols[i])
	var mmi := MultiMeshInstance3D.new()
	mmi.name = "TrailFlagstonesMM"
	mmi.multimesh = mm
	mmi.material_override = _get_stone_step_material()
	root.add_child(mmi)

static func _build_obsidian22_forest_and_cliffs(
	root: Node3D,
	slope_deg: float,
	length_units: float,
	country_id: String,
	zone_idx: int,
	is_snow_zone: bool
) -> void:
	var rng := RandomNumberGenerator.new()
	rng.seed = 7220 + zone_idx * 97 + country_id.hash() % 883

	var crag_list: Array = []
	var boulder_list: Array = []
	var pine_list: Array = []
	var decid_list: Array = []

	# 1) 우측 층리 화강암 절벽 병풍 + 좌측 협곡 벼랑 암벽 (카메라 시선 통로를 100% 확보하며 아기자기하게 배치!)
	var cliff_steps: int = 23
	for ci in range(cliff_steps):
		var u: float = 0.02 + float(ci) / float(cliff_steps) * 0.95
		var p_l: Vector3 = trail_pos(u, "left", slope_deg, length_units, country_id, zone_idx)
		var p_r: Vector3 = trail_pos(u, "right", slope_deg, length_units, country_id, zone_idx)
		var right_base_x: float = maxf(p_l.x, p_r.x)
		if country_id == "ca_banff" and u > 0.14 and u < 0.66:
			right_base_x = maxf(right_base_x, 4.8)

		# 우측 겹겹이 쌓인 화강암 암벽 (시야를 가리지 않도록 길 우측 3.6m~5.4m 외곽에 아담하게 배치!)
		var rx: float = right_base_x + rng.randf_range(3.65, 5.35)
		var ry: float = _sample_terrain_height(rx, u, slope_deg, length_units, country_id, zone_idx) - 0.35
		var ch: float = rng.randf_range(1.45, 2.55)
		crag_list.append({
			"pos": Vector3(rx, ry, p_r.z + rng.randf_range(-0.8, 0.8)),
			"scale": Vector3(ch * rng.randf_range(0.90, 1.15), ch, ch * rng.randf_range(0.90, 1.15)),
			"rot_y": rng.randf_range(0.0, TAU)
		})
		if ci % 2 == 0:
			var ledge_p := Vector3(rx - rng.randf_range(0.25, 0.75), ry + ch * 0.84, p_r.z + rng.randf_range(-0.4, 0.4))
			var th: float = rng.randf_range(1.25, 1.78)
			if ci % 4 == 0:
				pine_list.append({"pos": ledge_p, "scale": Vector3.ONE * th, "rot_y": rng.randf_range(0.0, TAU)})
			else:
				decid_list.append({"pos": ledge_p, "scale": Vector3.ONE * (th * 0.92), "rot_y": rng.randf_range(0.0, TAU)})

		# 좌측 계곡 바깥쪽 운해 절벽 테두리 바위
		if not (country_id == "ca_banff" and u > 0.14 and u < 0.66):
			var lx: float = p_l.x - rng.randf_range(3.85, 5.20)
			var ly: float = p_l.y - rng.randf_range(0.95, 1.55)
			var lch: float = rng.randf_range(1.30, 2.15)
			crag_list.append({
				"pos": Vector3(lx, ly, p_l.z + rng.randf_range(-0.9, 0.9)),
				"scale": Vector3(lch * 1.10, lch, lch * 1.10),
				"rot_y": rng.randf_range(0.0, TAU)
			})
			if ci % 3 == 0:
				var th2: float = rng.randf_range(1.25, 1.75)
				pine_list.append({
					"pos": Vector3(lx + 0.25, ly + lch * 0.85, p_l.z),
					"scale": Vector3.ONE * th2,
					"rot_y": rng.randf_range(0.0, TAU)
				})

	# 2) 원경 운해 위로 솟아오른 웅장한 산봉우리 군락 (시선 정면 스카이라인 완성!)
	var end_p: Vector3 = trail_pos(1.0, "left", slope_deg, length_units, country_id, zone_idx)
	for pk in range(9):
		var px: float = -22.0 + float(pk) * 5.6 + rng.randf_range(-1.2, 1.2)
		var pz: float = end_p.z - rng.randf_range(14.0, 30.0)
		var ph: float = rng.randf_range(8.5, 15.0)
		crag_list.append({
			"pos": Vector3(px, end_p.y - 3.5, pz),
			"scale": Vector3(ph * 1.25, ph, ph * 1.15),
			"rot_y": float(pk) * 0.9
		})

	# 3) 등산로 양옆 & 계곡 물가를 06번·2.2 시안처럼 풍성하게 채우는 이끼 바위(175개) + 침엽수/단풍/벚나무 숲(245그루)!
	for bi in range(175):
		var u_b: float = rng.randf_range(0.01, 0.98)
		var p_lb: Vector3 = trail_pos(u_b, "left", slope_deg, length_units, country_id, zone_idx)
		var p_rb: Vector3 = trail_pos(u_b, "right", slope_deg, length_units, country_id, zone_idx)
		var pick_left: bool = (bi % 3 != 0)
		var anchor_b: Vector3 = p_lb if pick_left else p_rb
		var bx: float
		if bi % 4 == 0 and not (country_id == "ca_banff" and u_b > 0.14 and u_b < 0.66):
			bx = p_lb.x - (1.05 if (bi % 8 == 0) else 3.05) + rng.randf_range(-0.18, 0.18)
		else:
			var s_dir: float = -1.0 if rng.randf() < 0.45 else 1.0
			bx = anchor_b.x + s_dir * rng.randf_range(0.76, 2.65)
		if absf(bx - p_lb.x) < 0.70 or (u_b > 0.16 and u_b < 0.78 and absf(bx - p_rb.x) < 0.70):
			continue
		if country_id == "ca_banff" and u_b > 0.14 and u_b < 0.66 and bx > -5.5 and bx < 4.5 and absf(bx - p_lb.x) > 1.2:
			continue
		if country_id == "kr_gureumbawi" and zone_idx <= 1 and u_b < 0.24 and absf(bx - p_lb.x) < 1.25:
			continue
		var by: float = _sample_terrain_height(bx, u_b, slope_deg, length_units, country_id, zone_idx)
		var bh: float = rng.randf_range(0.42, 0.90)
		boulder_list.append({
			"pos": Vector3(bx, by - 0.04, anchor_b.z + rng.randf_range(-0.55, 0.55)),
			"scale": Vector3(bh * rng.randf_range(0.95, 1.22), bh, bh * rng.randf_range(0.95, 1.22)),
			"rot_y": rng.randf_range(0.0, TAU)
		})

	for ti in range(180):
		var u_t: float = rng.randf_range(0.01, 0.98)
		var p_lt: Vector3 = trail_pos(u_t, "left", slope_deg, length_units, country_id, zone_idx)
		var p_rt: Vector3 = trail_pos(u_t, "right", slope_deg, length_units, country_id, zone_idx)
		var is_left_side: bool = (rng.randf() < 0.44)
		var tx: float
		if is_left_side:
			tx = p_lt.x - (rng.randf_range(2.95, 4.45) if rng.randf() < 0.68 else rng.randf_range(1.12, 1.48))
		else:
			var r_anchor_x: float = maxf(p_lt.x, p_rt.x) if (u_t > 0.16 and u_t < 0.78) else p_lt.x
			tx = r_anchor_x + rng.randf_range(1.08, 3.85)
		if absf(tx - p_lt.x) < 1.05 or (u_t > 0.16 and u_t < 0.78 and absf(tx - p_rt.x) < 1.05):
			continue
		if (u_t > 0.09 and u_t < 0.22 and tx < p_lt.x - 0.5 and tx > p_lt.x - 3.4):
			continue
		if (u_t > 0.80 and u_t < 0.88 and tx < p_lt.x - 0.5 and tx > p_lt.x - 3.6):
			continue
		if country_id == "kr_gureumbawi" and zone_idx <= 1 and u_t < 0.24 and absf(tx - p_lt.x) < 2.15:
			continue
		var ty: float = _sample_terrain_height(tx, u_t, slope_deg, length_units, country_id, zone_idx)
		if ty < p_lt.y - 0.35:
			continue
		var tree_h: float = rng.randf_range(1.45, 2.35)
		var rec := {
			"pos": Vector3(tx, ty - 0.04, p_lt.z + rng.randf_range(-0.65, 0.65)),
			"scale": Vector3(tree_h, tree_h * rng.randf_range(0.95, 1.08), tree_h),
			"rot_y": rng.randf_range(0.0, TAU)
		}
		var pine_ratio: float = 0.42
		if country_id in ["ch_matterhorn", "ca_banff"]:
			pine_ratio = 0.68
		elif country_id == "us_yosemite":
			pine_ratio = 0.60
		elif country_id == "jp_fuji":
			pine_ratio = 0.34
		if rng.randf() < pine_ratio:
			pine_list.append(rec)
		else:
			decid_list.append(rec)

	var cliff_tint := Color(1.0, 0.98, 0.95)
	if country_id == "us_yosemite":
		cliff_tint = Color(1.18, 0.84, 0.68)
	elif country_id in ["ch_matterhorn", "ca_banff"] or is_snow_zone:
		cliff_tint = Color(0.94, 0.98, 1.05)

	var pine_tint := Color(0.96, 1.0, 1.04) if is_snow_zone else Color(1.0, 1.0, 1.0)
	var decid_slug := "env_sakura_tree" if country_id == "jp_fuji" else "env_maple_tree"
	var decid_tint := Color(1.0, 1.0, 1.0)
	if country_id == "ch_matterhorn":
		decid_tint = Color(1.06, 1.08, 0.78) # 알프스 황금 낙엽송 톤
	elif country_id == "ca_banff":
		decid_tint = Color(1.08, 0.98, 0.72) # 로키 골든 라치 단풍 톤

	_build_env_prop_multimesh(root, "CragCliffsMM", "env_cliff_crag", crag_list, cliff_tint)
	_build_env_prop_multimesh(root, "MossBouldersMM", "env_moss_boulder", boulder_list, cliff_tint)
	_build_env_prop_multimesh(root, "PineForestMM", "env_pine_tree", pine_list, pine_tint)
	_build_env_prop_multimesh(root, "DeciduousForestMM", decid_slug, decid_list, decid_tint)

static func _build_zelda_miniature_multimeshes(
	root: Node3D,
	slope_deg: float,
	length_units: float,
	country_id: String,
	zone_idx: int,
	is_snow_zone: bool
) -> void:
	var rng := RandomNumberGenerator.new()
	rng.seed = 9001 + zone_idx * 73 + country_id.hash() % 991

	var flower_mm := MultiMesh.new()
	flower_mm.transform_format = MultiMesh.TRANSFORM_3D
	flower_mm.use_colors = true
	var fm := SphereMesh.new()
	fm.radius = 0.055
	fm.height = 0.065
	fm.radial_segments = 8
	fm.rings = 4
	flower_mm.mesh = fm
	

	var f_mat := StandardMaterial3D.new()
	f_mat.vertex_color_use_as_albedo = true
	f_mat.roughness = 0.62
	f_mat.metallic_specular = 0.22

	var flower_cols := [Color("#d94832"), Color("#eb7e2e"), Color("#f2a93b"), Color("#5d8f38"), Color("#c9382e")]
	if country_id == "jp_fuji":
		flower_cols = [Color("#f5a6be"), Color("#ffd6e4"), Color("#e37b98"), Color("#6d9c44")]
	elif is_snow_zone:
		flower_cols = [Color("#cfdce8"), Color("#9cb6cc"), Color("#e2eaf2")]

	flower_mm.instance_count = 95
	for fi in range(flower_mm.instance_count):
		var u: float = rng.randf_range(0.01, 0.98)
		var r_side: String = "left" if rng.randf() < 0.55 else "right"
		var p: Vector3 = trail_pos(u, r_side, slope_deg, length_units, country_id, zone_idx)
		var wx: float = p.x + (-1.0 if rng.randf() < 0.5 else 1.0) * rng.randf_range(0.45, 2.9)
		var wy: float = _sample_terrain_height(wx, u, slope_deg, length_units, country_id, zone_idx)
		var wz: float = p.z + rng.randf_range(-0.5, 0.5)
		var sc: float = rng.randf_range(0.65, 1.25)
		flower_mm.set_instance_transform(fi, Transform3D(Basis().scaled(Vector3(sc * 1.15, sc * 0.38, sc)), Vector3(wx, wy + 0.015, wz)))
		flower_mm.set_instance_color(fi, flower_cols[fi % flower_cols.size()])

	var flower_mmi := MultiMeshInstance3D.new()
	flower_mmi.name = "DioramaWildflowersMM"
	flower_mmi.multimesh = flower_mm
	flower_mmi.material_override = f_mat
	root.add_child(flower_mmi)

static func _sample_terrain_height(
	x: float,
	u: float,
	slope_deg: float,
	length_units: float,
	country_id: String,
	zone_idx: int
) -> float:
	var p_l: Vector3 = trail_pos(u, "left", slope_deg, length_units, country_id, zone_idx)
	var p_r: Vector3 = trail_pos(u, "right", slope_deg, length_units, country_id, zone_idx)
	var d_l: float = absf(x - p_l.x)
	var d_r: float = absf(x - p_r.x) if (u > 0.16 and u < 0.78) else 999.0
	var d_path: float = minf(d_l, d_r)
	var base_y: float = p_l.y

	# 1) 등산로 노반
	if d_path < 0.78:
		if country_id == "ca_banff" and u > 0.14 and u < 0.66:
			return base_y - 0.58
		return base_y - 0.03

	# 2) 좌측 계곡 급류 협곡 파임 (Obsidian 2.2 장면 02 & 06 시안!)
	var water_center_x: float = p_l.x - 2.15
	if country_id == "ca_banff" and u > 0.14 and u < 0.66:
		if x > -6.5 and x < 5.5:
			return base_y - 0.64
	elif absf(x - water_center_x) < 1.05 and u > 0.02 and u < 0.86:
		return base_y - 0.56

	# 3) 좌측 외곽은 깊은 운해 절벽 아래로 뚝 떨어져 평평한 잔디 바닥이 절대 안 보이게 함!
	var left_cliff_edge: float = (p_l.x - 4.45) if not (country_id == "ca_banff" and u > 0.14 and u < 0.66) else -6.8
	if x < left_cliff_edge:
		var drop_t: float = clampf((left_cliff_edge - x) / 3.2, 0.0, 2.5)
		return base_y - 0.65 - pow(drop_t, 1.45) * 4.8

	# 4) 우측은 자연스러운 층리 화강암 산비탈로 솟아오름
	var right_start: float = (p_r.x if (u > 0.16 and u < 0.78) else p_l.x) + 1.45
	var crag_noise: float = sin(x * 0.55 + u * 14.0) * 0.34 + cos(x * 0.33 - u * 9.5) * 0.28
	if x > right_start:
		var climb_t: float = (x - right_start)
		if (zone_idx == 4 or zone_idx == 7) and climb_t > 5.2:
			return base_y - 5.5
		return base_y + clampf(climb_t * 0.62, 0.0, 4.6) + crag_noise

	return base_y + clampf((d_path - 0.78) * 0.16, 0.0, 0.42) + crag_noise * 0.35

static func _build_sculpted_clay_terrain(
	slope_deg: float,
	length_units: float,
	country_id: String,
	zone_idx: int,
	ground_hex: String,
	terrace_hex: String,
	cliff_hex: String
) -> MeshInstance3D:
	var st := SurfaceTool.new()
	st.begin(Mesh.PRIMITIVE_TRIANGLES)

	var nx: int = 52
	var nz: int = 76
	var min_x: float = -12.5
	var max_x: float = 12.5
	var c_trail := Color(ground_hex).lerp(Color("#9e6e44"), 0.65).darkened(0.08)
	var c_moss := Color(terrace_hex).lerp(Color("#47692d"), 0.60).darkened(0.12)
	if country_id == "kr_gureumbawi" and zone_idx <= 1:
		c_moss = Color("#548134").srgb_to_linear()
		c_trail = Color("#b59362").srgb_to_linear()
	var c_rock := Color(cliff_hex).lerp(Color("#766f67"), 0.55).darkened(0.10)
	var c_riverbed := Color("#545e5c")

	var grid_pos: Array = []
	var grid_col: Array = []
	var grid_uv: Array = []
	for iz in range(nz + 1):
		var u: float = lerpf(-0.05, 1.08, float(iz) / float(nz))
		var z: float = -u * length_units
		var u_clamped: float = clampf(u, 0.0, 1.0)
		var p_l: Vector3 = trail_pos(u_clamped, "left", slope_deg, length_units, country_id, zone_idx)
		var p_r: Vector3 = trail_pos(u_clamped, "right", slope_deg, length_units, country_id, zone_idx)
		var row_p: Array = []
		var row_c: Array = []
		var row_uv: Array = []
		for ix in range(nx + 1):
			var x: float = lerpf(min_x, max_x, float(ix) / float(nx))
			var y: float = _sample_terrain_height(x, u_clamped, slope_deg, length_units, country_id, zone_idx)
			row_p.append(Vector3(x, y, z))
			row_uv.append(Vector2(x * 0.24, z * 0.24))
			var d_path: float = minf(absf(x - p_l.x), absf(x - p_r.x) if (u_clamped > 0.16 and u_clamped < 0.78) else 999.0)
			var rel_h: float = y - p_l.y
			var col: Color = c_moss
			if d_path < 0.88:
				col = c_trail
			elif rel_h < -0.35 and rel_h > -1.2:
				col = c_riverbed
			elif rel_h <= -1.2 or rel_h > 0.95:
				col = c_rock
			else:
				col = c_trail.lerp(c_moss, clampf((d_path - 0.88) / 0.9, 0.0, 1.0))
			row_c.append(col)
		grid_pos.append(row_p)
		grid_col.append(row_c)
		grid_uv.append(row_uv)

	for iz in range(nz):
		for ix in range(nx):
			var p00: Vector3 = grid_pos[iz][ix]
			var p10: Vector3 = grid_pos[iz][ix + 1]
			var p01: Vector3 = grid_pos[iz + 1][ix]
			var p11: Vector3 = grid_pos[iz + 1][ix + 1]
			var c00: Color = grid_col[iz][ix]
			var c10: Color = grid_col[iz][ix + 1]
			var c01: Color = grid_col[iz + 1][ix]
			var c11: Color = grid_col[iz + 1][ix + 1]
			var uv00: Vector2 = grid_uv[iz][ix]
			var uv10: Vector2 = grid_uv[iz][ix + 1]
			var uv01: Vector2 = grid_uv[iz + 1][ix]
			var uv11: Vector2 = grid_uv[iz + 1][ix + 1]

			st.set_color(c00); st.set_uv(uv00); st.add_vertex(p00)
			st.set_color(c11); st.set_uv(uv11); st.add_vertex(p11)
			st.set_color(c10); st.set_uv(uv10); st.add_vertex(p10)

			st.set_color(c00); st.set_uv(uv00); st.add_vertex(p00)
			st.set_color(c01); st.set_uv(uv01); st.add_vertex(p01)
			st.set_color(c11); st.set_uv(uv11); st.add_vertex(p11)

	st.index()
	st.generate_normals()
	var mesh_inst := MeshInstance3D.new()
	mesh_inst.name = "SculptedClayTerrain"
	mesh_inst.mesh = st.commit()
	mesh_inst.material_override = _get_terrain_pbr_material()
	return mesh_inst

static func _build_water_and_clouds(
	root: Node3D,
	slope_deg: float,
	length_units: float,
	country_id: String,
	zone_idx: int,
	water_hex: String
) -> void:
	# 1) 끊김 없는 연속 곡면 포말 계곡 급류 / 모레인 빙하호수 메쉬!
	var st := SurfaceTool.new()
	st.begin(Mesh.PRIMITIVE_TRIANGLES)
	var w_segs: int = 44
	for wi in range(w_segs):
		var u0: float = lerpf(0.02, 0.85, float(wi) / float(w_segs))
		var u1: float = lerpf(0.02, 0.85, float(wi + 1) / float(w_segs))
		var pl0: Vector3 = trail_pos(u0, "left", slope_deg, length_units, country_id, zone_idx)
		var pl1: Vector3 = trail_pos(u1, "left", slope_deg, length_units, country_id, zone_idx)

		var hw0: float = 5.8 if (country_id == "ca_banff" and u0 > 0.13 and u0 < 0.67) else 0.98
		var hw1: float = 5.8 if (country_id == "ca_banff" and u1 > 0.13 and u1 < 0.67) else 0.98
		var cx0: float = -0.5 if (country_id == "ca_banff" and u0 > 0.13 and u0 < 0.67) else (pl0.x - 2.15)
		var cx1: float = -0.5 if (country_id == "ca_banff" and u1 > 0.13 and u1 < 0.67) else (pl1.x - 2.15)

		var v00 := Vector3(cx0 - hw0, pl0.y - 0.22, pl0.z)
		var v10 := Vector3(cx0 + hw0, pl0.y - 0.22, pl0.z)
		var v01 := Vector3(cx1 - hw1, pl1.y - 0.22, pl1.z)
		var v11 := Vector3(cx1 + hw1, pl1.y - 0.22, pl1.z)

		st.set_uv(Vector2(0.0, float(wi) * 0.45)); st.add_vertex(v00)
		st.set_uv(Vector2(1.0, float(wi + 1) * 0.45)); st.add_vertex(v11)
		st.set_uv(Vector2(1.0, float(wi) * 0.45)); st.add_vertex(v10)

		st.set_uv(Vector2(0.0, float(wi) * 0.45)); st.add_vertex(v00)
		st.set_uv(Vector2(0.0, float(wi + 1) * 0.45)); st.add_vertex(v01)
		st.set_uv(Vector2(1.0, float(wi + 1) * 0.45)); st.add_vertex(v11)

	st.generate_normals()
	var river_mi := MeshInstance3D.new()
	river_mi.name = "RiverRibbonMesh"
	river_mi.mesh = st.commit()
	river_mi.material_override = _get_river_foam_material(water_hex)
	root.add_child(river_mi)

	# 2) Obsidian 2.2 시그니처: 절벽 아래 & 원경 산봉우리 발밑을 가득 메우는 폭신한 3D 운해(Sea of Clouds)!
	var rng := RandomNumberGenerator.new()
	rng.seed = 3309 + zone_idx * 53
	var cloud_mm := MultiMesh.new()
	cloud_mm.transform_format = MultiMesh.TRANSFORM_3D
	cloud_mm.use_colors = true
	var cm := SphereMesh.new()
	cm.radius = 1.0
	cm.height = 1.15
	cm.radial_segments = 14
	cm.rings = 8
	cloud_mm.mesh = cm
	cloud_mm.instance_count = 165

	var c_mat := StandardMaterial3D.new()
	c_mat.vertex_color_use_as_albedo = true
	c_mat.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	c_mat.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
	c_mat.albedo_color = Color(0.95, 0.91, 0.85, 0.78)
	if not OS.has_feature("web"):
		c_mat.proximity_fade_enabled = true
		c_mat.proximity_fade_distance = 1.15

	for ci in range(cloud_mm.instance_count):
		var cu: float = rng.randf_range(-0.04, 1.32)
		var u_cl: float = clampf(cu, 0.0, 1.0)
		var cp: Vector3 = trail_pos(u_cl, "left", slope_deg, length_units, country_id, zone_idx)
		var cz: float = -cu * length_units
		var cx: float
		var cy: float
		var rad_xz: float
		if ci < 105:
			# 좌측 협곡 절벽 아래로 펼쳐진 뭉게 운해 바다
			cx = cp.x - rng.randf_range(5.4, 22.0)
			cy = cp.y - rng.randf_range(2.2, 4.8)
			rad_xz = rng.randf_range(2.2, 4.8)
		else:
			# 정면 원경 영봉 발치 운해 층
			cx = rng.randf_range(-26.0, 22.0)
			cz = -length_units - rng.randf_range(4.0, 26.0)
			cy = trail_pos(1.0, "left", slope_deg, length_units, country_id, zone_idx).y - rng.randf_range(1.5, 4.2)
			rad_xz = rng.randf_range(3.2, 6.4)
		var b_c := Basis().scaled(Vector3(rad_xz, rad_xz * rng.randf_range(0.42, 0.62), rad_xz * rng.randf_range(0.85, 1.15)))
		cloud_mm.set_instance_transform(ci, Transform3D(b_c, Vector3(cx, cy, cz)))
		var shade: float = rng.randf_range(0.86, 0.97)
		cloud_mm.set_instance_color(ci, Color(shade, shade * 0.97, shade * 0.93))

	var cloud_mmi := MultiMeshInstance3D.new()
	cloud_mmi.name = "CloudSeaMM"
	cloud_mmi.multimesh = cloud_mm
	cloud_mmi.material_override = c_mat
	root.add_child(cloud_mmi)

static func _make_country_wayside_marker(country_id: String, idx: int) -> Node3D:
	match country_id:
		"jp_fuji":
			var g := _make_stone_lantern()
			_add_cyl(g, 0.24, 0.28, 0.08, Vector3(0, 0.82, 0), clay_mat("#59565e"))
			return g
		"ch_matterhorn":
			var g2 := Node3D.new()
			_add_cyl(g2, 0.08, 0.09, 0.75, Vector3(0, 0.37, 0), clay_mat("#e8e2d5"))
			_add_box(g2, Vector3(0.08, 0.10, 0.95), Vector3(0, 0.55, 0), clay_mat("#d9cfc0"))
			return g2
		"us_yosemite":
			var g3 := Node3D.new()
			_add_cyl(g3, 0.11, 0.13, 0.72, Vector3(0, 0.36, 0), clay_mat("#7a4928"))
			_add_sphere(g3, 0.11, 0.11, Vector3(0, 0.74, 0), glow_mat("#ffb703", 0.8))
			return g3
		"ca_banff":
			var g4 := Node3D.new()
			_add_cyl(g4, 0.09, 0.11, 0.85, Vector3(0, 0.42, 0), clay_mat("#5c3d28"))
			_add_sphere(g4, 0.12, 0.20, Vector3(0, 0.88, 0), glow_mat("#80ffdb", 1.2))
			return g4
		_:
			if idx % 20 == 0:
				return _make_korean_wish_cairn()
			return _make_stone_lantern()

static func _make_korean_wish_cairn() -> Node3D:
	var g := Node3D.new()
	for i in range(4):
		var r: float = 0.26 - float(i) * 0.05
		_add_sphere(g, r, r * 1.1, Vector3(0, 0.11 + float(i) * 0.17, 0), clay_mat("#8e887f", 0.82))
	return g

static func _make_wooden_fork_signpost() -> Node3D:
	var g := Node3D.new()
	_add_cyl(g, 0.10, 0.12, 1.65, Vector3(0, 0.82, 0), clay_mat("#6e4427", 0.84))
	_add_box(g, Vector3(0.95, 0.24, 0.10), Vector3(-0.22, 1.38, 0.08), clay_mat("#c89662", 0.78), Vector3(0, 12, 4))
	_add_box(g, Vector3(0.95, 0.24, 0.10), Vector3(0.22, 1.06, 0.08), clay_mat("#b88452", 0.78), Vector3(0, -12, -4))
	return g

static func _populate_country_signature_landmarks(
	root: Node3D,
	country_id: String,
	zone_idx: int,
	slope_deg: float,
	length_units: float
) -> void:
	match country_id:
		"jp_fuji":
			for ti in range(8):
				var tu: float = 0.06 + float(ti) * 0.055
				var tp: Vector3 = trail_pos(tu, "left", slope_deg, length_units, country_id, zone_idx)
				var torii := _make_japanese_torii()
				torii.scale = Vector3(0.52, 0.52, 0.52)
				torii.position = tp
				root.add_child(torii)
			var jp_pav := _make_rest_pavilion()
			jp_pav.scale = Vector3(0.52, 0.52, 0.52)
			jp_pav.position = trail_pos(0.18, "left", slope_deg, length_units, country_id, zone_idx) + Vector3(-2.15, 0.02, 0.0)
			root.add_child(jp_pav)
			var fuji := Node3D.new()
			var end_p: Vector3 = trail_pos(1.0, "left", slope_deg, length_units, country_id, zone_idx)
			fuji.position = Vector3(-2.0, end_p.y - 2.0, end_p.z - 22.0)
			_add_cyl(fuji, 2.6, 15.5, 13.5, Vector3(0, 6.8, 0), clay_mat("#525c70", 0.88))
			_add_cyl(fuji, 2.7, 7.2, 5.2, Vector3(0, 11.2, 0), clay_mat("#dce3eb", 0.78))
			root.add_child(fuji)

		"ch_matterhorn":
			var mid_chalet := _make_country_lodge(country_id)
			mid_chalet.scale = Vector3(0.52, 0.52, 0.52)
			mid_chalet.position = trail_pos(0.20, "right", slope_deg, length_units, country_id, zone_idx) + Vector3(2.05, 0.08, 0.0)
			mid_chalet.rotation_degrees.y = -28.0
			root.add_child(mid_chalet)
			var ch_bridge := _make_suspension_bridge()
			ch_bridge.scale = Vector3(0.58, 0.58, 0.58)
			ch_bridge.position = trail_pos(0.16, "left", slope_deg, length_units, country_id, zone_idx) + Vector3(-2.10, 0.02, 0.0)
			root.add_child(ch_bridge)

		"us_yosemite":
			var seq_arch := _make_sequoia_tunnel()
			seq_arch.scale = Vector3(0.56, 0.56, 0.56)
			seq_arch.position = trail_pos(0.16, "left", slope_deg, length_units, country_id, zone_idx)
			root.add_child(seq_arch)
			var us_bridge := _make_suspension_bridge()
			us_bridge.scale = Vector3(0.58, 0.58, 0.58)
			us_bridge.position = trail_pos(0.24, "left", slope_deg, length_units, country_id, zone_idx) + Vector3(-2.10, 0.04, 0.0)
			root.add_child(us_bridge)

		"ca_banff":
			var dock := _make_canadian_canoe_dock()
			dock.scale = Vector3(0.58, 0.58, 0.58)
			dock.position = trail_pos(0.18, "left", slope_deg, length_units, country_id, zone_idx) + Vector3(-1.95, -0.08, 0.0)
			root.add_child(dock)
			var lake_lodge := _make_country_lodge(country_id)
			lake_lodge.scale = Vector3(0.52, 0.52, 0.52)
			lake_lodge.position = trail_pos(0.32, "right", slope_deg, length_units, country_id, zone_idx) + Vector3(2.15, 0.12, 0.0)
			lake_lodge.rotation_degrees.y = -32.0
			root.add_child(lake_lodge)

		_:
			# 🇰🇷 대한민국 (06-seamless-scrolling & Obsidian 2.2 구도 1:1 일치!):
			# ① 시냇물 이끼 징검다리 + ② 좌측 계곡 육각 정자 + ③ 중경 운해 협곡 출렁다리 + ④ 원경 절벽 꼭대기 산장!
			var p_step_base: Vector3 = trail_pos(0.095, "left", slope_deg, length_units, country_id, zone_idx)
			for si in range(6):
				var sx_off: float = -0.95 - float(si % 3) * 0.62
				var sz_off: float = -float(si / 3) * 0.52
				var st_boulder := spawn_env_prop("env_moss_boulder", 0.34, p_step_base + Vector3(sx_off, -0.24, sz_off), float(si) * 45.0, Color(1, 1, 1), Vector3(1.35, 0.55, 1.25))
				root.add_child(st_boulder)

			var pavilion := _trail_cabin()
			pavilion.scale = Vector3.ONE * 1.07
			pavilion.position = trail_pos(0.135, "left", slope_deg, length_units, country_id, zone_idx) + Vector3(1.95, 0.05, -0.45)
			pavilion.rotation_degrees.y = 22.0
			root.add_child(pavilion)
			for l_off in [Vector3(-1.35, 0.04, 1.15), Vector3(-3.15, 0.04, 0.95)]:
				var p_lant := _make_stone_lantern()
				p_lant.scale = Vector3(0.46, 0.46, 0.46)
				p_lant.position = trail_pos(0.135, "left", slope_deg, length_units, country_id, zone_idx) + l_off
				root.add_child(p_lant)

			# 중경 운해 절벽 사이를 가로지르는 높은 협곡 출렁다리 (06번 시안 상단 중앙!)
			var p_br: Vector3 = trail_pos(0.125, "left", slope_deg, length_units, country_id, zone_idx)
			root.add_child(spawn_env_prop("env_moss_boulder", 1.25, p_br + Vector3(-3.5, -1.2, 0.0), 15.0))
			var bridge := _footbridge()
			for distance in [0.025, 0.065, 0.11, 0.17, 0.2]:
				var verge := trail_pos(distance, "left", slope_deg, length_units, country_id, zone_idx)
				verge.x += 1.35
				verge.y = _sample_terrain_height(verge.x, distance, slope_deg, length_units, country_id, zone_idx) + 0.025
				_trail_flowers(root, verge)
			bridge.position = p_br + Vector3(-2.1, 0.08, 0.0)
			bridge.rotation_degrees.y = 10.0
			root.add_child(bridge)

			# 원경 좌상단 운해 절벽 봉우리 위 불 켜진 아담한 산장 (06번 시안 좌상단!)
			var p_lg: Vector3 = trail_pos(0.54, "left", slope_deg, length_units, country_id, zone_idx)
			root.add_child(spawn_env_prop("env_cliff_crag", 4.8, p_lg + Vector3(-5.2, -2.1, 0.0), -18.0, Color(1, 1, 1), Vector3(1.25, 1.1, 1.2)))
			var vista_lodge := _make_country_lodge(country_id)
			vista_lodge.scale = Vector3(0.48, 0.48, 0.48)
			vista_lodge.position = p_lg + Vector3(-5.1, 2.25, 0.1)
			vista_lodge.rotation_degrees.y = 26.0
			root.add_child(vista_lodge)

static func _make_japanese_torii() -> Node3D:
	var g := Node3D.new()
	var red := clay_mat("#c9322b", 0.68)
	var dark := clay_mat("#2b2d38", 0.82)
	for sx in [-1.45, 1.45]:
		_add_cyl(g, 0.13, 0.15, 2.65, Vector3(sx, 1.32, 0), red)
		_add_cyl(g, 0.20, 0.22, 0.20, Vector3(sx, 0.10, 0), dark)
	_add_box(g, Vector3(3.85, 0.20, 0.30), Vector3(0, 2.70, 0), red)
	_add_box(g, Vector3(4.05, 0.13, 0.36), Vector3(0, 2.84, 0), dark)
	_add_box(g, Vector3(3.25, 0.14, 0.20), Vector3(0, 2.22, 0), red)
	return g

static func _make_sequoia_tunnel() -> Node3D:
	# 요세미티 레드락 캐니언 암문 & 거목 군락 (실물 조형 env_cliff_crag + env_pine_tree 조합, 무텍스처 박스 제거!)
	var g := Node3D.new()
	var red_tint := Color(1.18, 0.80, 0.64)
	g.add_child(spawn_env_prop("env_cliff_crag", 3.6, Vector3(-1.95, -0.1, 0), 15.0, red_tint, Vector3(0.75, 1.15, 0.85)))
	g.add_child(spawn_env_prop("env_cliff_crag", 3.6, Vector3(1.95, -0.1, 0), -20.0, red_tint, Vector3(0.75, 1.15, 0.85)))
	var span := spawn_env_prop("env_cliff_crag", 1.45, Vector3(0, 3.15, 0), 90.0, red_tint, Vector3(1.1, 0.65, 2.8))
	g.add_child(span)
	g.add_child(spawn_env_prop("env_pine_tree", 2.4, Vector3(-1.85, 3.4, 0), 0.0))
	return g

static func _make_canadian_canoe_dock() -> Node3D:
	var g := Node3D.new()
	_add_box(g, Vector3(2.4, 0.16, 1.4), Vector3(0, 0.15, 0), clay_mat("#7d5034"))
	_add_sphere(g, 0.30, 1.55, Vector3(-1.45, 0.06, 0.5), vinyl_mat("#c9322b"))
	return g

static func _make_country_lodge(_country_id: String) -> Node3D:
	return _make_mountain_lodge()

static func _make_treasure_shrine() -> Node3D:
	var g := Node3D.new()
	var rock_base := spawn_env_prop("env_moss_boulder", 1.15, Vector3(0, 0, 0))
	g.add_child(rock_base)
	_add_box(g, Vector3(0.68, 0.48, 0.50), Vector3(0, 0.82, 0), glow_mat("#ffd166", 1.5))
	_add_torus(g, 0.42, 0.48, Vector3(0, 1.15, 0), glow_mat("#ffe66d", 1.9))
	return g

static func _make_summit_monument(_country_id: String) -> Node3D:
	var g := Node3D.new()
	var crag := spawn_env_prop("env_cliff_crag", 1.85, Vector3(0, -0.35, 0))
	g.add_child(crag)
	_add_box(g, Vector3(0.82, 2.05, 0.48), Vector3(0, 1.45, 0), clay_mat("#8f8b84", 0.78))
	_add_sphere(g, 0.22, 0.38, Vector3(0, 2.65, 0), glow_mat("#ffd700", 1.8))
	return g

static func _make_country_foliage_or_rock(
	rng: RandomNumberGenerator,
	country_id: String,
	_zone_idx: int,
	_leaf_hex: String,
	is_snow_zone: bool
) -> Node3D:
	var roll: float = rng.randf()
	if roll < 0.22:
		return spawn_env_prop("env_moss_boulder", 1.35, Vector3.ZERO, rng.randf_range(0, 360))
	if roll < 0.56 or is_snow_zone:
		return spawn_env_prop("env_pine_tree", 3.2, Vector3.ZERO, rng.randf_range(0, 360))
	if country_id == "jp_fuji":
		return spawn_env_prop("env_sakura_tree", 3.0, Vector3.ZERO, rng.randf_range(0, 360))
	return spawn_env_prop("env_maple_tree", 3.0, Vector3.ZERO, rng.randf_range(0, 360))

static func _make_stone_lantern() -> Node3D:
	var g := Node3D.new()
	_add_cyl(g, 0.13, 0.17, 0.50, Vector3(0, 0.25, 0), clay_mat("#aca59a", 0.85))
	_add_box(g, Vector3(0.28, 0.22, 0.28), Vector3(0, 0.61, 0), glow_mat("#ffd27a", 1.6))
	_add_cyl(g, 0.05, 0.26, 0.18, Vector3(0, 0.82, 0), clay_mat("#7d7870", 0.84))
	return g

static func _make_mountain_lodge() -> Node3D:
	# 실물 조형·PBR 텍스처 통나무 산장 (env_log_cabin.glb, 0.54× 적용 시 높이 2.35m = 문 높이 캐릭터 1:1!)
	var g := spawn_env_prop("env_log_cabin", 4.35, Vector3.ZERO, 0.0)
	var warm_win := OmniLight3D.new()
	warm_win.light_color = Color("#ffb84d")
	warm_win.light_energy = 0.55
	warm_win.omni_range = 3.2
	warm_win.position = Vector3(0, 1.35, 1.45)
	g.add_child(warm_win)
	return g

static func _make_rest_pavilion() -> Node3D:
	# 실물 조형·PBR 텍스처 전통 육각 정자 (env_pavilion.glb)
	return spawn_env_prop("env_pavilion", 4.45, Vector3.ZERO, 0.0)

static func _make_suspension_bridge() -> Node3D:
	# 실물 조형·PBR 텍스처 통나무·밧줄 협곡 출렁다리 (env_rope_bridge.glb)
	return spawn_env_prop("env_rope_bridge", 2.95, Vector3.ZERO, 0.0, Color(1, 1, 1), Vector3(1.25, 1.0, 1.05))

# ==============================================================================
# Obsidian 2.2 「장면 01 (절벽 게걸음 & 컬러 홀드 클라이밍)」 & 「장면 02 (외줄 스윙 & 출렁다리)」
# 100% 동일 구도 전용 3D 디오라마 무대 생성기!
# ==============================================================================
static func build_obsidian22_sudden_arena(mg_type: String, hero_node: Node3D) -> Node3D:
	var root := Node3D.new()
	root.name = "Obsidian22SuddenStage_" + mg_type

	if mg_type in ["cliff_traverse", "rock_climbing"]:
		# ── Obsidian 2.2 장면 01 (flow_scene_01_cliff_climbing.jpg) 1:1 재현! ──
		# 황금빛 역광 운해 + 좌측 공중 돌출 바위 벼랑(게걸음 통과) + 우측 깎아지른 수직 층리 화강암 벽 & 컬러 홀드 클라이밍!
		var rng := RandomNumberGenerator.new()
		rng.seed = 2201
		var c_mm := MultiMesh.new()
		c_mm.transform_format = MultiMesh.TRANSFORM_3D
		c_mm.use_colors = true
		var sm := SphereMesh.new()
		sm.radius = 1.0
		sm.height = 1.05
		c_mm.mesh = sm
		c_mm.instance_count = 95
		var c_mat := StandardMaterial3D.new()
		c_mat.vertex_color_use_as_albedo = true
		c_mat.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
		c_mat.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
		c_mat.albedo_color = Color(0.97, 0.93, 0.86, 0.82)
		if not OS.has_feature("web"):
			c_mat.proximity_fade_enabled = true
			c_mat.proximity_fade_distance = 0.95
		for i in range(95):
			var cx := rng.randf_range(-10.5, 8.5)
			var cy := rng.randf_range(-3.2, -1.05)
			var cz := rng.randf_range(-11.0, 2.6)
			var r := rng.randf_range(1.5, 3.8)
			c_mm.set_instance_transform(i, Transform3D(Basis().scaled(Vector3(r * 1.2, r * 0.42, r)), Vector3(cx, cy, cz)))
			var sh := rng.randf_range(0.88, 1.0)
			c_mm.set_instance_color(i, Color(sh, sh * 0.96, sh * 0.90))
		var cmmi := MultiMeshInstance3D.new()
		cmmi.multimesh = c_mm
		cmmi.material_override = c_mat
		root.add_child(cmmi)

		# ① 좌측 아찔하게 돌출된 캔틸레버 화강암 절벽 선반 + 절벽 소나무 + 게걸음 동료 피규어!
		root.add_child(spawn_env_prop("env_cliff_crag", 1.95, Vector3(-2.15, -1.85, -0.55), 18.0, Color(1, 1, 1), Vector3(1.05, 1.0, 0.62)))
		var overhang := spawn_env_prop("env_cliff_crag", 0.68, Vector3(-1.32, -0.44, -0.32), 6.0, Color(1.04, 1.0, 0.96), Vector3(1.65, 0.72, 0.62))
		root.add_child(overhang)
		root.add_child(spawn_env_prop("env_pine_tree", 1.48, Vector3(-2.42, 0.16, -0.35), 12.0))
		root.add_child(spawn_env_prop("env_pine_tree", 1.18, Vector3(-1.98, 0.14, -0.75), -25.0))
		root.add_child(spawn_env_prop("env_pine_tree", 0.92, Vector3(-1.68, -1.45, -0.15), 35.0))
		root.add_child(spawn_env_prop("env_moss_boulder", 0.36, Vector3(-1.68, 0.18, -0.18), 18.0))
		root.add_child(spawn_env_prop("env_cliff_crag", 4.2, Vector3(-5.8, -2.6, -9.2), 35.0, Color(0.92, 0.90, 0.88), Vector3(1.3, 1.0, 0.7)))

		# ② 우측 깎아지른 수직 층리 화강암 암벽 (카메라/캐릭터를 절대 가리지 않도록 z=-1.25 뒤쪽에 촘촘히 타일링!)
		for ry_off in [-1.35, 0.42]:
			root.add_child(spawn_env_prop("env_cliff_crag", 2.05, Vector3(0.95, ry_off, -1.28), -6.0, Color(1.0, 0.98, 0.94), Vector3(0.95, 1.02, 0.48)))
			root.add_child(spawn_env_prop("env_cliff_crag", 2.10, Vector3(2.25, ry_off, -1.18), 14.0, Color(0.96, 0.94, 0.90), Vector3(0.95, 1.02, 0.48)))
		root.add_child(spawn_env_prop("env_cliff_crag", 2.45, Vector3(-0.25, -0.85, -2.65), 12.0, Color(0.88, 0.86, 0.84), Vector3(1.05, 1.1, 0.50)))
		root.add_child(spawn_env_prop("env_pine_tree", 1.32, Vector3(2.35, -0.25, -0.35), -18.0))
		root.add_child(spawn_env_prop("env_moss_boulder", 0.42, Vector3(1.85, 0.65, -0.55), 25.0))

		var prop_holder := build_minigame_stage_prop("climbing_wall" if mg_type == "rock_climbing" else "cliff_wall")
		prop_holder.scale = Vector3(0.68, 0.68, 0.68)
		prop_holder.position = Vector3(0.98, -0.18, -0.15)
		root.add_child(prop_holder)
		root.set_meta("prop_holder", prop_holder)

		# flow_scene_01과 동일하게 좌측 벼랑 끝에 선 동료(알렉스) + 우측 수직 암벽에 매달려 오르는 주인공!
		var buddy := load_or_build_character("hero_white_male", "#c9382e")
		buddy.scale = Vector3.ONE * 0.63
		buddy.position = Vector3(-1.02, 0.22, -0.18)
		buddy.rotation_degrees.y = 64.0
		root.add_child(buddy)

		if hero_node != null:
			hero_node.scale = Vector3.ONE * 0.65
			if mg_type == "cliff_traverse":
				hero_node.position = Vector3(-1.48, 0.22, -0.12)
				hero_node.rotation_degrees.y = 78.0
			else:
				hero_node.position = Vector3(0.62, 0.05, -0.05)
				hero_node.rotation_degrees = Vector3(-6.0, 112.0, 0.0)
			root.add_child(hero_node)
	else:
		# ── Obsidian 2.2 장면 02 (flow_scene_02_rope_bridge.jpg) 1:1 재현! ──
		# 좌·우 화강암 단풍 협곡 사이가 탁 트여 중앙 에메랄드 포말 급류 + 좌측 외줄 스윙 + 우측 대각선 출렁다리가 선명히 노출!
		var river := _add_box(root, Vector3(16.0, 0.14, 18.0), Vector3(-0.1, -1.45, -3.2), _get_river_foam_material("#2296aa"))
		river.name = "CanyonRapids"
		var foam_layer := _add_box(root, Vector3(3.4, 0.06, 16.0), Vector3(-0.15, -1.36, -2.8), _get_river_foam_material("#6fd4e2"))
		foam_layer.rotation_degrees.y = 8.0

		# 좌측 이끼·단풍 벼랑 단구 (z=-0.65에 깔끔히 정렬해 급류 시야 100% 확보!)
		root.add_child(spawn_env_prop("env_cliff_crag", 1.95, Vector3(-2.35, -1.85, -0.55), 16.0, Color(1, 1, 1), Vector3(0.95, 1.0, 0.62)))
		root.add_child(spawn_env_prop("env_moss_boulder", 0.62, Vector3(-1.68, -0.05, -0.15), 22.0))
		root.add_child(spawn_env_prop("env_maple_tree", 1.68, Vector3(-2.18, 0.12, -0.45), 28.0))
		root.add_child(spawn_env_prop("env_pine_tree", 1.38, Vector3(-1.82, 0.05, -1.25), -15.0))
		root.add_child(spawn_env_prop("env_pine_tree", 2.35, Vector3(-2.65, 0.18, 0.15), 10.0))

		# 우측 수직 화강암 협곡 절벽 (2단 타일링으로 텍스처 선명도 유지 & 출렁다리 가림 0%!)
		for ry2 in [-1.65, 0.15]:
			root.add_child(spawn_env_prop("env_cliff_crag", 2.05, Vector3(2.45, ry2, -1.35), -20.0, Color(1.02, 0.99, 0.95), Vector3(0.92, 1.0, 0.55)))
			root.add_child(spawn_env_prop("env_cliff_crag", 2.15, Vector3(1.95, ry2 + 0.15, -2.75), -10.0, Color(0.94, 0.92, 0.89), Vector3(0.95, 1.0, 0.55)))
		root.add_child(spawn_env_prop("env_maple_tree", 1.55, Vector3(1.95, 0.65, -1.65), -20.0))
		root.add_child(spawn_env_prop("env_pine_tree", 1.65, Vector3(2.45, 0.75, -1.15), 32.0))

		# 좌측 상단 소나무 가지 외줄 스윙 동료(알렉스) 연출!
		_add_cyl(root, 0.06, 0.09, 1.95, Vector3(-1.65, 2.05, -0.05), clay_mat("#5a3924", 0.82), Vector3(0, 0, -78))
		_add_cyl(root, 0.024, 0.024, 1.65, Vector3(-0.88, 1.25, -0.05), clay_mat("#c9a46b", 0.78), Vector3(0, 0, -14))
		var swinger := load_or_build_character("hero_white_male", "#c9382e")
		swinger.scale = Vector3.ONE * 0.60
		swinger.position = Vector3(-0.78, 0.42, -0.05)
		swinger.rotation_degrees = Vector3(8.0, 58.0, -14.0)
		root.add_child(swinger)

		var prop_holder2 := build_minigame_stage_prop("swinging_rope" if mg_type == "rope_swing" else "wobbly_bridge")
		prop_holder2.scale = Vector3(0.68, 0.68, 0.68)
		prop_holder2.position = Vector3(0.68, -0.12, -0.55)
		prop_holder2.rotation_degrees.y = -20.0
		root.add_child(prop_holder2)
		root.set_meta("prop_holder", prop_holder2)

		if hero_node != null:
			hero_node.scale = Vector3.ONE * 0.61
			hero_node.position = Vector3(0.55, 0.56, -0.50)
			hero_node.rotation_degrees.y = -110.0
			root.add_child(hero_node)

	return root

# ==============================================================================
# 03번 시안('주인공 vs NPC 마주보기 대결 무대') & 돌발 소품 3레인 인터랙티브 오브젝트!
# ==============================================================================
static func build_minigame_stage_prop(prop_kind: String) -> Node3D:
	var g := Node3D.new()
	g.name = "StageProp_" + prop_kind
	var lane_xs := [-0.60, 0.0, 0.60]

	match prop_kind:
		"cliff_wall", "climbing_wall":
			# Obsidian 2.2 장면 01: 암벽 위 선명한 빨강(Z)·파랑(X)·초록(C) 클라이밍 홀드 배열 & 낙석!
			var hold_cols := ["#e63946", "#2563eb", "#2b9348"]
			for row_i in range(4):
				for li in range(3):
					var hx: float = lane_xs[li] * 0.85 + float((row_i + li) % 2 - 0.5) * 0.12
					var hy: float = 0.55 + float(row_i) * 0.58
					var hold := _add_sphere(g, 0.11, 0.14, Vector3(hx, hy, -0.32), vinyl_mat(hold_cols[(li + row_i) % 3]))
					if row_i == 1:
						hold.name = "LaneGlow_" + str(li)
			for li2 in range(3):
				var rock := _add_sphere(g, 0.15, 0.22, Vector3(lane_xs[li2] * 0.85, 1.95, -0.18), clay_mat("#6c655c"))
				rock.name = "LaneItem_" + str(li2)
		"swinging_rope":
			# 소나무 가지에서 내려온 밧줄 스윙
			_add_cyl(g, 0.08, 0.11, 2.2, Vector3(-0.85, 2.55, 0), clay_mat("#5c3d28", 0.84), Vector3(0, 0, 78))
			var pivot := Node3D.new()
			pivot.name = "RopePivot"
			pivot.position = Vector3(0, 2.55, 0)
			g.add_child(pivot)
			_add_cyl(pivot, 0.035, 0.035, 2.15, Vector3(0, -1.07, 0), clay_mat("#c9a66b", 0.8))
			_add_torus(g, 0.28, 0.35, Vector3(0.65, 0.08, 0), glow_mat("#38b000", 1.5))
		"wobbly_bridge", "sway_bridge":
			var br := _make_suspension_bridge()
			br.name = "WobblyBridgeBody"
			br.scale = Vector3(0.92, 0.92, 0.92)
			br.position = Vector3(0, -0.22, 0)
			g.add_child(br)
		"pancake_griddle":
			# 03-inplace-minigame-zoom.jpg 1:1 재현: 세로 원목 루버 카운터 + 3화구 불빛 + 공중 해물파전!
			_add_box(g, Vector3(2.06, 0.70, 0.90), Vector3(0, 0.35, 0), clay_mat("#7a4c2a", 0.80))
			for sl in range(9):
				var sl_x: float = -0.92 + float(sl) * 0.23
				_add_box(g, Vector3(0.19, 0.68, 0.04), Vector3(sl_x, 0.35, 0.46), clay_mat("#9e6940" if sl % 2 == 0 else "#8b5934", 0.78))
			_add_box(g, Vector3(2.22, 0.11, 1.04), Vector3(0, 0.74, 0), clay_mat("#b88252", 0.74))
			_add_box(g, Vector3(1.88, 0.08, 0.76), Vector3(0, 0.81, 0), vinyl_mat("#26282e"))
			for li in range(3):
				var lx2: float = lane_xs[li]
				var burner := _add_cyl(g, 0.24, 0.25, 0.03, Vector3(lx2, 0.86, 0), glow_mat("#ff922b", 2.0))
				burner.name = "LaneGlow_" + str(li)
				var jeon_grp := Node3D.new()
				jeon_grp.name = "LaneItem_" + str(li)
				jeon_grp.position = Vector3(lx2, 0.95, 0)
				_add_cyl(jeon_grp, 0.23, 0.23, 0.042, Vector3.ZERO, vinyl_mat("#e8b448"))
				for gi in range(5):
					var ga: float = float(gi) * 1.25
					_add_box(jeon_grp, Vector3(0.18, 0.018, 0.028), Vector3(cos(ga) * 0.06, 0.026, sin(ga) * 0.06), vinyl_mat("#3a8f3e"), Vector3(0, float(gi) * 37.0, 0))
				_add_sphere(jeon_grp, 0.032, 0.03, Vector3(0.05, 0.03, -0.04), vinyl_mat("#d9534f"))
				g.add_child(jeon_grp)
		"axe_pond":
			_add_cyl(g, 1.05, 1.15, 0.32, Vector3(0, 0.16, 0), clay_mat("#8f8a80", 0.84))
			_add_cyl(g, 0.92, 0.92, 0.08, Vector3(0, 0.31, 0), _get_river_foam_material("#3ad0e6"))
			var axe_cols := ["#cd7f32", "#e5e7eb", "#ffd700"]
			for li in range(3):
				var lx3: float = lane_xs[li] * 0.85
				var gl := _add_torus(g, 0.16, 0.21, Vector3(lx3, 0.36, 0), glow_mat(axe_cols[li], 1.7))
				gl.name = "LaneGlow_" + str(li)
				var ax := Node3D.new()
				ax.name = "LaneItem_" + str(li)
				ax.position = Vector3(lx3, 0.62, 0)
				_add_cyl(ax, 0.03, 0.03, 0.45, Vector3.ZERO, clay_mat("#6b4428"))
				_add_box(ax, Vector3(0.22, 0.16, 0.05), Vector3(0.08, 0.14, 0), glow_mat(axe_cols[li], 1.8))
				g.add_child(ax)
		"leaking_jar":
			_add_box(g, Vector3(2.0, 0.48, 0.88), Vector3(0, 0.24, 0), clay_mat("#8d7b68"))
			_add_sphere(g, 0.44, 0.82, Vector3(0, 0.82, -0.10), vinyl_mat("#5c3620"))
			for li in range(3):
				var lx4: float = lane_xs[li]
				var jet := _add_sphere(g, 0.14, 0.24, Vector3(lx4, 0.62, 0.24), glow_mat("#4cc9f0", 1.8))
				jet.name = "LaneGlow_" + str(li)
				var toad := _add_sphere(g, 0.15, 0.22, Vector3(lx4, 0.56, 0.32), vinyl_mat("#57b846"))
				toad.name = "LaneItem_" + str(li)
		_:
			_add_box(g, Vector3(2.02, 0.68, 0.88), Vector3(0, 0.34, 0), clay_mat("#8f5d38", 0.82))
			var drum_cols := ["#ef476f", "#ffd166", "#06d6a0"]
			for li in range(3):
				var lx5: float = lane_xs[li]
				var pad := _add_cyl(g, 0.22, 0.24, 0.18, Vector3(lx5, 0.77, 0), glow_mat(drum_cols[li], 1.4))
				pad.name = "LaneGlow_" + str(li)
				var acorn := _add_sphere(g, 0.15, 0.24, Vector3(lx5, 1.05, 0), vinyl_mat("#9c5a2b"))
				acorn.name = "LaneItem_" + str(li)
	return g

static func _build_trail_grass(root: Node3D, slope: float, length_units: float, country: String, zone: int) -> void:
	var rng := RandomNumberGenerator.new()
	rng.seed = 1984 + zone
	var leaf := SphereMesh.new()
	leaf.radius = 0.5
	leaf.height = 1.0
	leaf.radial_segments = 6
	leaf.rings = 3
	var surface := SurfaceTool.new()
	surface.begin(Mesh.PRIMITIVE_TRIANGLES)
	for i in range(5):
		var angle := i * TAU / 5.0
		var basis := Basis.from_euler(Vector3(0.25, angle, 0.2)) * Basis.from_scale(Vector3(0.032, 0.18, 0.055))
		surface.append_from(leaf, 0, Transform3D(basis, Vector3(cos(angle)*0.035, 0.07, sin(angle)*0.035)))
	var grass := MultiMesh.new()
	grass.transform_format = MultiMesh.TRANSFORM_3D
	grass.use_colors = true
	grass.mesh = surface.commit()
	var placements: Array[Transform3D] = []
	for i in range(2100):
		var u := rng.randf_range(0.0, 0.96)
		var path := trail_pos(u, "left", slope, length_units, country, zone)
		var x := path.x + rng.randf_range(0.78, 3.2) * (-1.0 if i % 3 == 0 else 1.0)
		var other := trail_pos(u, "right", slope, length_units, country, zone)
		if u > 0.16 and u < 0.78 and absf(x - other.x) < 0.80:
			continue
		var y := _sample_terrain_height(x, u, slope, length_units, country, zone)
		if y < path.y - 0.25:
			continue
		placements.append(Transform3D(Basis(Vector3.UP, rng.randf()*TAU).scaled(Vector3.ONE * rng.randf_range(0.6, 1.1)), Vector3(x, y + 0.015, path.z)))
	grass.instance_count = placements.size()
	for i in range(placements.size()):
		grass.set_instance_transform(i, placements[i])
		grass.set_instance_color(i, Color("#668b38").lerp(Color("#a9b852"), rng.randf()).srgb_to_linear())
	var material := StandardMaterial3D.new()
	material.vertex_color_use_as_albedo = true
	material.roughness = 0.88
	var instance := MultiMeshInstance3D.new()
	instance.multimesh = grass
	instance.material_override = material
	instance.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	root.add_child(instance)
