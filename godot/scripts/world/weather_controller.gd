class_name WeatherController
extends Node3D

var world_env: WorldEnvironment
var cam_attrs: CameraAttributesPractical
var sun_light: DirectionalLight3D
var fill_light: DirectionalLight3D
var particle_node: CPUParticles3D
var current_weather: Dictionary = {}
var gust_phase: float = 0.0

func _ready() -> void:
	world_env = WorldEnvironment.new()
	var env := Environment.new()
	var sky := Sky.new()
	var sky_mat := ProceduralSkyMaterial.new()
	sky_mat.sky_top_color = Color("#6394c4")
	sky_mat.sky_horizon_color = Color("#ecd2b0")
	sky_mat.ground_horizon_color = Color("#dfd0bc")
	sky_mat.ground_bottom_color = Color("#c2b29d")
	sky.sky_material = sky_mat
	env.background_mode = Environment.BG_SKY
	env.sky = sky

	var is_web := OS.has_feature("web")
	env.ambient_light_source = Environment.AMBIENT_SOURCE_SKY if not is_web else Environment.AMBIENT_SOURCE_COLOR
	env.ambient_light_sky_contribution = 0.22 if not is_web else 0.0
	env.reflected_light_source = Environment.REFLECTION_SOURCE_SKY if not is_web else Environment.REFLECTION_SOURCE_DISABLED
	env.ambient_light_color = Color("#e8dccb")
	env.ambient_light_energy = 0.30 if not is_web else 0.38
	env.tonemap_mode = Environment.TONE_MAPPER_ACES if not is_web else Environment.TONE_MAPPER_LINEAR
	env.tonemap_exposure = 1.05 if not is_web else 0.88
	env.tonemap_white = 1.18

	# 《젤다의 전설: 꿈꾸는 섬》 시그니처: 발밑·바위 틈새를 착 붙여 주는 SSAO 접촉 그림자!
	if not is_web:
		env.ssao_enabled = true
		env.ssao_radius = 0.85
		env.ssao_intensity = 1.65
		env.ssao_power = 1.35

	env.fog_enabled = true
	env.fog_light_color = Color("#e6d8c3")
	env.fog_light_energy = 0.55
	env.fog_density = 0.0034
	env.glow_enabled = not is_web
	env.glow_intensity = 0.22
	env.glow_bloom = 0.04
	world_env.environment = env

	# 《젤다의 전설: 꿈꾸는 섬》 시그니처: 실제 3D 깊이 버퍼 기반 매크로 렌즈 틸트시프트 보케 피사계심도(DoF)!
	if not is_web:
		cam_attrs = CameraAttributesPractical.new()
		cam_attrs.dof_blur_far_enabled = true
		cam_attrs.dof_blur_far_distance = 14.5
		cam_attrs.dof_blur_far_transition = 8.0
		cam_attrs.dof_blur_near_enabled = true
		cam_attrs.dof_blur_near_distance = 4.0
		cam_attrs.dof_blur_near_transition = 2.0
		cam_attrs.dof_blur_amount = 0.075
		world_env.camera_attributes = cam_attrs

	add_child(world_env)

	sun_light = DirectionalLight3D.new()
	sun_light.light_color = Color("#ffd9a0")
	sun_light.light_energy = 0.96 if not is_web else 0.72
	sun_light.shadow_enabled = true
	sun_light.shadow_opacity = 0.84
	sun_light.shadow_blur = 1.6
	sun_light.rotation_degrees = Vector3(-48.0, -36.0, 0.0)
	add_child(sun_light)

	fill_light = DirectionalLight3D.new()
	fill_light.light_color = Color("#9dc0e6")
	fill_light.light_energy = 0.16 if not is_web else 0.20
	fill_light.shadow_enabled = false
	fill_light.rotation_degrees = Vector3(-22.0, 138.0, 0.0)
	add_child(fill_light)

	particle_node = CPUParticles3D.new()
	particle_node.amount = 140
	particle_node.lifetime = 3.2
	particle_node.emission_shape = CPUParticles3D.EMISSION_SHAPE_BOX
	particle_node.emission_box_extents = Vector3(14.0, 8.0, 12.0)
	var drop_mesh := SphereMesh.new()
	drop_mesh.radius = 0.055
	drop_mesh.height = 0.11
	particle_node.mesh = drop_mesh
	particle_node.emitting = false
	add_child(particle_node)

func set_duel_dof(is_duel: bool) -> void:
	if cam_attrs == null:
		return
	if is_duel:
		cam_attrs.dof_blur_far_distance = 6.2
		cam_attrs.dof_blur_far_transition = 3.0
		cam_attrs.dof_blur_near_distance = 2.6
		cam_attrs.dof_blur_near_transition = 1.3
		cam_attrs.dof_blur_amount = 0.095
	else:
		cam_attrs.dof_blur_far_distance = 16.5
		cam_attrs.dof_blur_far_transition = 10.0
		cam_attrs.dof_blur_near_distance = 3.6
		cam_attrs.dof_blur_near_transition = 1.8
		cam_attrs.dof_blur_amount = 0.082

func apply_weather(w: Dictionary, mountain: Dictionary = {}) -> void:
	current_weather = w
	if world_env == null or world_env.environment == null:
		return
	var env := world_env.environment
	var sky_mat := env.sky.sky_material as ProceduralSkyMaterial
	var palette: Dictionary = mountain.get("theme_palette", {})
	var country_tint := str(palette.get("sky_tint", ""))
	var is_web := OS.has_feature("web")
	if sky_mat != null:
		sky_mat.sky_top_color = Color(str(w.get("sky_top", "#6394c4"))).darkened(0.10)
		var horiz := Color(country_tint if (not country_tint.is_empty() and str(w.get("id", "clear")) == "clear") else str(w.get("sky_bottom", "#ecd2b0")))
		sky_mat.sky_horizon_color = horiz.darkened(0.08)
	env.fog_light_color = Color(str(w.get("fog_color", "#ead8c0"))).darkened(0.08)
	env.fog_density = clampf(float(w.get("fog_density", 0.010)) * 0.36, 0.0028, 0.010)

	var w_id := str(w.get("id", "clear"))
	match w_id:
		"clear":
			sun_light.light_energy = 1.12 if not is_web else 0.66
			sun_light.light_color = Color("#ffe0b2")
			particle_node.emitting = false
		"rain":
			sun_light.light_energy = 0.56 if not is_web else 0.44
			sun_light.light_color = Color("#a8bfd4")
			particle_node.direction = Vector3(-0.2, -1.0, 0.0)
			particle_node.initial_velocity_min = 12.0
			particle_node.initial_velocity_max = 16.0
			particle_node.color = Color(0.55, 0.72, 0.90, 0.85)
			particle_node.emitting = true
		"wind":
			sun_light.light_energy = 0.78 if not is_web else 0.60
			sun_light.light_color = Color("#f4c992")
			particle_node.direction = Vector3(1.0, -0.25, 0.15)
			particle_node.initial_velocity_min = 7.0
			particle_node.initial_velocity_max = 11.0
			particle_node.color = Color("#d96226")
			particle_node.emitting = true
		"fog":
			sun_light.light_energy = 0.52 if not is_web else 0.40
			sun_light.light_color = Color("#c2ced9")
			particle_node.emitting = false
		"snow":
			sun_light.light_energy = 0.68 if not is_web else 0.52
			sun_light.light_color = Color("#d8e6f5")
			particle_node.direction = Vector3(-0.35, -1.0, 0.1)
			particle_node.initial_velocity_min = 2.5
			particle_node.initial_velocity_max = 4.2
			particle_node.color = Color("#ffffff")
			particle_node.emitting = true

func get_lateral_wind_force(delta: float) -> float:
	gust_phase += delta * 1.6
	var base := float(current_weather.get("wind_push", 0.0))
	if base <= 0.01:
		return 0.0
	var wave := sin(gust_phase) * 0.65 + sin(gust_phase * 2.7) * 0.35
	return base * wave
