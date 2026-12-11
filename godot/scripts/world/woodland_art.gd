extends RefCounted

static func _part(surface: SurfaceTool, size: Vector3, position: Vector3, color: Color, rotation: Vector3 = Vector3.ZERO, moss: bool = false) -> void:
	var sphere := SphereMesh.new()
	sphere.radius = 0.5
	sphere.height = 1.0
	sphere.radial_segments = 16
	sphere.rings = 8
	var arrays := sphere.get_mesh_arrays()
	var vertices: PackedVector3Array = arrays[Mesh.ARRAY_VERTEX]
	var normals: PackedVector3Array = arrays[Mesh.ARRAY_NORMAL]
	var indices: PackedInt32Array = arrays[Mesh.ARRAY_INDEX]
	var basis := Basis.from_euler(rotation) * Basis.from_scale(size)
	var normal_basis := basis.inverse().transposed()
	for index in indices:
		surface.set_normal((normal_basis * normals[index]).normalized())
		var paint := color
		if moss and vertices[index].y > 0.28 + 0.045 * sin(vertices[index].x * 28.0) + 0.035 * cos(vertices[index].z * 19.0):
			paint = Color("#6f8e38")
		surface.set_color(paint.srgb_to_linear())
		surface.add_vertex(basis * vertices[index] + position)

static func prop(slug: String) -> Dictionary:
	var surface := SurfaceTool.new()
	surface.begin(Mesh.PRIMITIVE_TRIANGLES)
	var rng := RandomNumberGenerator.new()
	rng.seed = 2206
	if slug in ["env_moss_boulder", "env_cliff_crag"]:
		var cliff := slug == "env_cliff_crag"
		for i in range(7 if cliff else 3):
			var y := 0.16 + float(i / 2) * 0.24 if cliff else 0.29 + float(i) * 0.06
			var x := (-0.23 if i % 2 == 0 else 0.22) if cliff else float(i - 1) * 0.22
			var center := Vector3(x, y, rng.randf_range(-0.12, 0.08))
			var size := Vector3(0.74, 0.48, 0.69) if cliff else Vector3(0.86, 0.69, 0.84)
			var rotation := Vector3(0.08, rng.randf_range(-0.5, 0.5), rng.randf_range(-0.16, 0.16))
			_part(surface, size, center, Color("#817b6b").lightened(i * 0.013), rotation, not cliff or i >= 4)
	else:
		_part(surface, Vector3(0.14, 0.65, 0.14), Vector3(0, 0.325, 0), Color("#805034"))
		var pine := slug == "env_pine_tree"
		var palette := [Color("#9e3425"), Color("#bd4c25"), Color("#d27829"), Color("#db9634")]
		for tier in range(4):
			var radius := 0.37 - tier * 0.065
			var y := 0.37 + tier * 0.155
			var paint: Color = Color("#397044").lightened(tier * 0.055) if pine else palette[tier]
			_part(surface, Vector3(radius * 1.25, 0.17, radius * 1.25), Vector3(0, y + 0.03, 0), paint)
			for leaf in range(21):
				var angle := leaf * TAU / 21.0 + tier * 0.47
				var radial := radius * rng.randf_range(0.60, 0.98)
				var center := Vector3(cos(angle) * radial, y + rng.randf_range(-0.035, 0.04), sin(angle) * radial)
				var size := Vector3(0.15 if pine else 0.19, 0.12, 0.40 if pine else 0.43) * (1.0 - tier * 0.10)
				_part(surface, size, center, paint.lightened(rng.randf_range(-0.05, 0.06)), Vector3(0.55, -angle + PI * 0.5, rng.randf_range(-0.15, 0.15)))
		_part(surface, Vector3(0.13, 0.12, 0.13), Vector3(0, 0.96, 0), Color("#70914a") if pine else palette[3])
	surface.index()
	var mesh := surface.commit()
	var material := StandardMaterial3D.new()
	material.vertex_color_use_as_albedo = true
	material.roughness = 0.71
	material.metallic_specular = 0.32
	return {"mesh": mesh, "mat": material, "unit_xf": Transform3D.IDENTITY, "aspect_xz": Vector2.ONE}

static func rounded_box(size: Vector3, radius: float) -> ArrayMesh:
	var box := BoxMesh.new()
	box.subdivide_width = 5
	box.subdivide_height = 5
	box.subdivide_depth = 5
	var arrays := box.get_mesh_arrays()
	var vertices: PackedVector3Array = arrays[Mesh.ARRAY_VERTEX]
	var normals: PackedVector3Array = arrays[Mesh.ARRAY_NORMAL]
	var inner := size * 0.5 - Vector3.ONE * radius
	for i in range(vertices.size()):
		var point := vertices[i] * size
		var core := point.clamp(-inner, inner)
		normals[i] = (point - core).normalized()
		vertices[i] = core + normals[i] * radius
	arrays[Mesh.ARRAY_VERTEX] = vertices
	arrays[Mesh.ARRAY_NORMAL] = normals
	var mesh := ArrayMesh.new()
	mesh.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, arrays)
	return mesh

static func _block(root: Node3D, size: Vector3, pos: Vector3, color: String, radius: float = 0.05) -> MeshInstance3D:
	var item := MeshInstance3D.new()
	item.mesh = rounded_box(size, minf(radius, minf(size.x, minf(size.y, size.z)) * 0.45))
	var mat := StandardMaterial3D.new()
	mat.albedo_color = Color(color)
	mat.roughness = 0.76
	item.material_override = mat
	item.position = pos
	root.add_child(item)
	return item

static func cabin() -> Node3D:
	var root := Node3D.new()
	_block(root, Vector3(2.6, 0.22, 2.05), Vector3(0, 0.08, 0), "#8b8573", 0.1)
	_block(root, Vector3(2.3, 1.42, 1.8), Vector3(0, 0.82, 0), "#815435")
	for row in range(7):
		for side in [-1.0, 1.0]:
			_block(root, Vector3(0.18, 0.19, 1.98), Vector3(side * 1.12, 0.25 + row * 0.19, 0), "#a87447", 0.085)
		_block(root, Vector3(2.37, 0.19, 0.18), Vector3(0, 0.25 + row * 0.19, 0.89), "#99653c", 0.08)
	for side in [-1.0, 1.0]:
		for row in range(5):
			for column in range(8):
				var x: float = side * (0.16 + row * 0.27)
				var tile := _block(root, Vector3(0.40, 0.095, 0.31), Vector3(x, 2.10 - absf(x) * 0.55, -1.06 + column * 0.30), "#9a492c" if (row + column) % 3 else "#b96537", 0.04)
				tile.rotation.z = -side * 0.49
		var window := _block(root, Vector3(0.49, 0.53, 0.085), Vector3(side * 0.70, 0.94, 1.0), "#ffd27c")
		var glass := window.material_override as StandardMaterial3D
		glass.emission_enabled = true
		glass.emission = Color("#ffbe60")
		glass.emission_energy_multiplier = 0.65
		_block(root, Vector3(0.055, 0.55, 0.10), window.position, "#64442d")
		_block(root, Vector3(0.51, 0.05, 0.10), window.position, "#64442d")
		_block(root, Vector3(0.63, 0.11, 0.23), window.position + Vector3(0, -0.31, 0.01), "#76512e")
	_block(root, Vector3(0.50, 0.99, 0.13), Vector3(0, 0.70, 1.01), "#493b2e")
	_block(root, Vector3(0.83, 0.16, 0.40), Vector3(0, 0.20, 1.15), "#aba18b")
	_block(root, Vector3(0.70, 0.13, 0.31), Vector3(0, 0.09, 1.43), "#a69a82")
	for row in range(4):
		_block(root, Vector3(0.35, 0.20, 0.38), Vector3(0.70, 1.85 + row * 0.18, -0.48), "#8b7861")
	return root
