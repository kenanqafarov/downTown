extends Node3D

const TERRAIN_SIZE := 400.0
const GRID_RES := 160

static func get_main_road_z(wx: float) -> float:
	return 5.5 + sin(wx * 0.022) * 14.0

static func get_side_track_x(wz: float) -> float:
	return -12.0 + sin(wz * 0.032) * 16.0

static func get_creek_x(wz: float) -> float:
	return 68.0 + sin(wz * 0.03) * 14.0

static func sample_terrain_height(wx: float, wz: float) -> float:
	# Gentle rolling hills outside road corridors
	var hill := sin(wx * 0.028 + 1.1) * cos(wz * 0.024 + 0.5) * 2.2
	hill += sin(wx * 0.065) * sin(wz * 0.055) * 0.65

	# Flatten around motel & main road
	var main_z := get_main_road_z(wx)
	var d_main := absf(wz - main_z)
	var half_road := 3.25
	var shoulder := 4.0

	# Passing bays at x = -110, 40, 125
	for bay_x in [-110.0, 40.0, 125.0]:
		if absf(wx - bay_x) <= 6.0:
			half_road = 4.5
			shoulder = 5.2

	var h := hill
	# Flatten motel pad
	if wx >= -28.0 and wx <= 16.0 and wz >= -16.0 and wz <= 16.0:
		h = 0.0

	# Main road carving: shallow bed + raised center crown + 0.5m drainage ditches
	if d_main <= half_road:
		var crown := (1.0 - pow(d_main / half_road, 2.0)) * 0.08
		h = crown
	elif d_main <= shoulder:
		var t := (d_main - half_road) / (shoulder - half_road)
		h = lerpf(0.0, -0.45, t)
	elif d_main <= shoulder + 1.8:
		var t := (d_main - shoulder) / 1.8
		h = lerpf(-0.45, hill, t)

	# Side track (z < 2)
	if wz < 2.0:
		var side_x := get_side_track_x(wz)
		var d_side := absf(wx - side_x)
		if d_side <= 1.9:
			h = minf(h, 0.03)
		elif d_side <= 3.2:
			var t := (d_side - 1.9) / 1.3
			h = lerpf(0.03, h, t)

	# Frozen creek depression
	var creek_x := get_creek_x(wz)
	var d_creek := absf(wx - creek_x)
	if d_creek < 4.5:
		var c_depth := (1.0 - pow(d_creek / 4.5, 2.0)) * 1.15
		h -= c_depth

	return h

func _ready() -> void:
	_build_terrain()
	_build_bridges()
	_build_ice_puddles()
	_build_forest()

func _build_terrain() -> void:
	var st := SurfaceTool.new()
	st.begin(Mesh.PRIMITIVE_TRIANGLES)

	var half := TERRAIN_SIZE * 0.5
	var step := TERRAIN_SIZE / float(GRID_RES)

	var heights: Array[float] = []
	heights.resize((GRID_RES + 1) * (GRID_RES + 1))

	for gz in range(GRID_RES + 1):
		var wz := -half + float(gz) * step
		for gx in range(GRID_RES + 1):
			var wx := -half + float(gx) * step
			heights[gz * (GRID_RES + 1) + gx] = sample_terrain_height(wx, wz)

	for gz in range(GRID_RES):
		for gx in range(GRID_RES):
			var i00 := gz * (GRID_RES + 1) + gx
			var i10 := i00 + 1
			var i01 := i00 + (GRID_RES + 1)
			var i11 := i01 + 1

			var x0 := -half + float(gx) * step
			var x1 := x0 + step
			var z0 := -half + float(gz) * step
			var z1 := z0 + step

			var p00 := Vector3(x0, heights[i00], z0)
			var p10 := Vector3(x1, heights[i10], z0)
			var p01 := Vector3(x0, heights[i01], z1)
			var p11 := Vector3(x1, heights[i11], z1)

			st.set_uv(Vector2(float(gx) / GRID_RES, float(gz) / GRID_RES))
			st.add_vertex(p00)
			st.set_uv(Vector2(float(gx + 1) / GRID_RES, float(gz) / GRID_RES))
			st.add_vertex(p10)
			st.set_uv(Vector2(float(gx) / GRID_RES, float(gz + 1) / GRID_RES))
			st.add_vertex(p01)

			st.set_uv(Vector2(float(gx + 1) / GRID_RES, float(gz) / GRID_RES))
			st.add_vertex(p10)
			st.set_uv(Vector2(float(gx + 1) / GRID_RES, float(gz + 1) / GRID_RES))
			st.add_vertex(p11)
			st.set_uv(Vector2(float(gx) / GRID_RES, float(gz + 1) / GRID_RES))
			st.add_vertex(p01)

	st.generate_normals()
	var mesh := st.commit()

	var mi := MeshInstance3D.new()
	mi.name = "WorldTerrainMesh"
	mi.mesh = mesh

	var mat := ShaderMaterial.new()
	mat.shader = load("res://shaders/terrain_snow_road.gdshader")
	mat.set_shader_parameter("tex_snow_fresh_alb", load("res://assets/textures/snow_fresh_albedo.png"))
	mat.set_shader_parameter("tex_snow_fresh_nrm", load("res://assets/textures/snow_fresh_normal.png"))
	mat.set_shader_parameter("tex_snow_comp_alb", load("res://assets/textures/snow_compacted_dirty_albedo.png"))
	mat.set_shader_parameter("tex_snow_comp_nrm", load("res://assets/textures/snow_compacted_dirty_normal.png"))
	mat.set_shader_parameter("tex_dirt_alb", load("res://assets/textures/packed_dirt_gravel_albedo.png"))
	mat.set_shader_parameter("tex_dirt_nrm", load("res://assets/textures/packed_dirt_gravel_normal.png"))
	mat.set_shader_parameter("tex_mud_alb", load("res://assets/textures/mud_frozen_albedo.png"))
	mat.set_shader_parameter("tex_rut_alb", load("res://assets/textures/road_rut_blend_albedo.png"))
	mat.set_shader_parameter("tex_rut_nrm", load("res://assets/textures/road_rut_blend_normal.png"))
	mi.material_override = mat
	add_child(mi)

	var body := StaticBody3D.new()
	body.name = "WorldTerrainBody"
	var col := CollisionShape3D.new()
	col.shape = mesh.create_trimesh_shape()
	body.add_child(col)
	add_child(body)

func _build_bridges() -> void:
	var wood_mat := StandardMaterial3D.new()
	wood_mat.albedo_color = Color(0.26, 0.18, 0.12)
	wood_mat.roughness = 0.85

	var main_cx := 68.0
	var main_cz := get_main_road_z(main_cx)
	_make_bridge("Bridge_Main", Vector3(main_cx, 0.05, main_cz), Vector3(11.0, 0.25, 7.2), wood_mat)
	_make_bridge("Bridge_South", Vector3(get_creek_x(-45.0), 0.02, -45.0), Vector3(10.0, 0.25, 5.6), wood_mat)

func _make_bridge(bname: String, pos: Vector3, sz: Vector3, mat: Material) -> void:
	var body := StaticBody3D.new()
	body.name = bname
	body.position = pos
	var mi := MeshInstance3D.new()
	var box := BoxMesh.new()
	box.size = sz
	mi.mesh = box
	mi.material_override = mat
	body.add_child(mi)
	var col := CollisionShape3D.new()
	var shape := BoxShape3D.new()
	shape.size = sz
	col.shape = shape
	body.add_child(col)
	add_child(body)

func _build_ice_puddles() -> void:
	var ice_mat := StandardMaterial3D.new()
	ice_mat.albedo_texture = load("res://assets/textures/ice_puddle_albedo.png")
	ice_mat.normal_enabled = true
	ice_mat.normal_texture = load("res://assets/textures/ice_puddle_normal.png")
	ice_mat.albedo_color = Color(0.82, 0.90, 0.96, 0.84)
	ice_mat.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
	ice_mat.roughness = 0.12
	ice_mat.metallic = 0.05

	var coords := [
		Vector2(-95.0, get_main_road_z(-95.0) + 1.1),
		Vector2(-62.0, get_main_road_z(-62.0) - 1.2),
		Vector2(-38.0, get_main_road_z(-38.0) + 0.9),
		Vector2(-18.0, 4.5),
		Vector2(-9.0, 9.2),
		Vector2(2.0, 6.0),
		Vector2(8.0, 11.0),
		Vector2(24.0, get_main_road_z(24.0) - 1.0),
		Vector2(48.0, get_main_road_z(48.0) + 1.3),
		Vector2(82.0, get_main_road_z(82.0) - 1.1),
		Vector2(115.0, get_main_road_z(115.0) + 0.8),
		Vector2(get_side_track_x(-35.0), -35.0)
	]

	for i in range(coords.size()):
		var p: Vector2 = coords[i]
		var q := MeshInstance3D.new()
		q.name = "IcePuddle_%02d" % (i + 1)
		var qm := QuadMesh.new()
		qm.size = Vector2(1.7 + float(i % 3) * 0.55, 1.2 + float((i + 1) % 3) * 0.45)
		qm.orientation = PlaneMesh.FACE_Y
		q.mesh = qm
		q.material_override = ice_mat
		var wy := sample_terrain_height(p.x, p.y) + 0.03
		q.position = Vector3(p.x, wy, p.y)
		q.rotation_degrees.y = float(i * 37 % 360)
		add_child(q)

func _build_forest() -> void:
	var tree_scene: PackedScene = load("res://assets/models/tree.fbx")
	if tree_scene == null:
		return
	var inst := tree_scene.instantiate()
	var tree_mesh: Mesh = null
	for c in inst.find_children("*", "MeshInstance3D", true, false):
		if c is MeshInstance3D and c.mesh != null:
			tree_mesh = c.mesh
			break
	inst.queue_free()
	if tree_mesh == null:
		return

	var rng := RandomNumberGenerator.new()
	rng.seed = 42077
	var transforms: Array[Transform3D] = []

	for _i in range(1100):
		var wx := rng.randf_range(-165.0, 165.0)
		var wz := rng.randf_range(-165.0, 165.0)
		# Keep 3.5-4m clear of main road, side track, motel & parking
		if absf(wz - get_main_road_z(wx)) < 7.8:
			continue
		if wz < 2.0 and absf(wx - get_side_track_x(wz)) < 5.8:
			continue
		if wx >= -29.0 and wx <= 17.0 and wz >= -17.0 and wz <= 17.0:
			continue
		if absf(wx - get_creek_x(wz)) < 5.0:
			continue

		var wy := sample_terrain_height(wx, wz)
		var sc := rng.randf_range(0.85, 1.45)
		var basis := Basis(Vector3.UP, rng.randf_range(0.0, TAU)).scaled(Vector3.ONE * sc)
		transforms.append(Transform3D(basis, Vector3(wx, wy, wz)))
		if transforms.size() >= 720:
			break

	var mm := MultiMesh.new()
	mm.transform_format = MultiMesh.TRANSFORM_3D
	mm.mesh = tree_mesh
	mm.instance_count = transforms.size()
	for idx in range(transforms.size()):
		mm.set_instance_transform(idx, transforms[idx])

	var mmi := MultiMeshInstance3D.new()
	mmi.name = "ForestTrees_MultiMesh"
	mmi.multimesh = mm
	add_child(mmi)
