extends Node3D

func _ready() -> void:
	_build_motel_structure()
	_build_interior_room()
	_build_door()
	_build_clerk()

func _box(parent: Node3D, bname: String, pos: Vector3, sz: Vector3, mat: Material, with_col := true) -> MeshInstance3D:
	var mi := MeshInstance3D.new()
	mi.name = bname
	mi.position = pos
	var bm := BoxMesh.new()
	bm.size = sz
	mi.mesh = bm
	mi.material_override = mat
	parent.add_child(mi)
	if with_col:
		var sb := StaticBody3D.new()
		var cs := CollisionShape3D.new()
		var bs := BoxShape3D.new()
		bs.size = sz
		cs.shape = bs
		sb.add_child(cs)
		mi.add_child(sb)
	return mi

func _mat(col: Color, rough := 0.78, metal := 0.0, alpha := 1.0, emissive := Color.BLACK, emit_e := 0.0) -> StandardMaterial3D:
	var m := StandardMaterial3D.new()
	m.albedo_color = Color(col.r, col.g, col.b, alpha)
	m.roughness = rough
	m.metallic = metal
	if alpha < 0.99:
		m.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
	if emit_e > 0.0:
		m.emission_enabled = true
		m.emission = emissive
		m.emission_energy_multiplier = emit_e
	return m

func _build_motel_structure() -> void:
	var wall_mat := _mat(Color(0.36, 0.21, 0.14), 0.85)
	var roof_mat := _mat(Color(0.16, 0.17, 0.20), 0.75)
	var porch_mat := _mat(Color(0.35, 0.36, 0.38), 0.88)
	var glass_mat := _mat(Color(0.75, 0.86, 0.94), 0.10, 0.0, 0.18)

	# Interior floor (covers terrain so ZERO snow inside)
	var floor_mat := _mat(Color(0.24, 0.15, 0.09), 0.72)
	_box(self, "Motel_InteriorFloor", Vector3(0.5, 0.04, -7.52), Vector3(15.8, 0.12, 7.35), floor_mat, true)

	# Back, Left, Right walls & Roof (blocks snow)
	_box(self, "Wall_Back",  Vector3(0.5, 2.0, -11.3), Vector3(16.2, 4.0, 0.24), wall_mat)
	_box(self, "Wall_Left",  Vector3(-7.5, 2.0, -7.5), Vector3(0.24, 4.0, 7.8), wall_mat)
	_box(self, "Wall_Right", Vector3(8.5, 2.0, -7.5),  Vector3(0.24, 4.0, 7.8), wall_mat)
	_box(self, "Roof_Main",  Vector3(0.5, 4.05, -7.0), Vector3(17.2, 0.24, 9.6), roof_mat)

	# Front wall with doorway at x=-6.59 (width 1.15m) and big transparent window at x=1.05 (width 4.8m)
	_box(self, "Wall_Front_L", Vector3(-7.32, 2.0, -3.78), Vector3(0.45, 4.0, 0.20), wall_mat)
	_box(self, "Wall_Front_DoorLintel", Vector3(-6.59, 3.32, -3.78), Vector3(1.18, 1.35, 0.20), wall_mat)
	_box(self, "Wall_Front_Mid", Vector3(-3.68, 2.0, -3.78), Vector3(4.65, 4.0, 0.20), wall_mat)
	_box(self, "Wall_Front_WinBot", Vector3(1.05, 0.65, -3.78), Vector3(4.85, 1.30, 0.20), wall_mat)
	_box(self, "Wall_Front_WinTop", Vector3(1.05, 3.30, -3.78), Vector3(4.85, 1.40, 0.20), wall_mat)
	_box(self, "Wall_Front_R", Vector3(5.98, 2.0, -3.78), Vector3(5.05, 4.0, 0.20), wall_mat)
	_box(self, "FrontWindow_Glass", Vector3(1.05, 1.98, -3.78), Vector3(4.80, 1.32, 0.04), glass_mat, false)

	# Porch deck & warm porch lights
	_box(self, "Porch_Deck", Vector3(0.5, 0.20, -2.65), Vector3(15.6, 0.40, 2.2), porch_mat)
	for lx in [-6.6, -0.1, 4.8]:
		var pl := OmniLight3D.new()
		pl.position = Vector3(lx, 2.85, -2.65)
		pl.light_color = Color(1.0, 0.72, 0.38)
		pl.light_energy = 2.8
		pl.omni_range = 12.0
		add_child(pl)

	# Red Neon Sign landmark through the fog
	var neon_mat := _mat(Color(1.0, 0.15, 0.20), 0.2, 0.0, 1.0, Color(1.0, 0.12, 0.18), 4.5)
	_box(self, "Motel_NeonSign", Vector3(-4.45, 4.55, -2.2), Vector3(3.8, 0.75, 0.18), neon_mat, false)
	var nl := OmniLight3D.new()
	nl.position = Vector3(-4.45, 4.55, -1.8)
	nl.light_color = Color(1.0, 0.16, 0.22)
	nl.light_energy = 4.2
	nl.omni_range = 18.0
	add_child(nl)

func _build_interior_room() -> void:
	var wood_mat := _mat(Color(0.28, 0.18, 0.11), 0.72)
	var rug_mat  := _mat(Color(0.38, 0.12, 0.10), 0.92)
	var sofa_mat := _mat(Color(0.22, 0.14, 0.10), 0.65)
	var brass_mat := _mat(Color(0.75, 0.58, 0.25), 0.28, 0.8)
	var paper_mat := _mat(Color(0.88, 0.84, 0.72), 0.85)

	# Inner partition with open archway
	_box(self, "InnerWall_West_Front", Vector3(-4.70, 1.65, -4.60), Vector3(0.14, 3.2, 1.55), wood_mat)
	_box(self, "InnerWall_West_Back",  Vector3(-4.70, 1.65, -9.25), Vector3(0.14, 3.2, 4.05), wood_mat)
	_box(self, "InnerWall_West_Lintel", Vector3(-4.70, 2.85, -6.30), Vector3(0.14, 0.80, 1.85), wood_mat)

	# Entrance hall
	_box(self, "Rug_Entrance", Vector3(-6.1, 0.105, -6.3), Vector3(2.1, 0.02, 3.2), rug_mat, false)
	_box(self, "SideTable_Entry", Vector3(-7.0, 0.45, -7.6), Vector3(0.65, 0.75, 1.1), wood_mat)

	# Main window room
	_box(self, "Rug_Lobby", Vector3(0.6, 0.105, -6.0), Vector3(4.6, 0.02, 3.4), rug_mat, false)
	_box(self, "WindowTable_Top", Vector3(0.8, 0.78, -5.6), Vector3(1.5, 0.08, 0.95), wood_mat)
	_box(self, "WindowTable_Lantern", Vector3(0.8, 0.94, -5.6), Vector3(0.18, 0.24, 0.18), brass_mat, false)
	_box(self, "Chair_A", Vector3(-0.35, 0.46, -5.6), Vector3(0.48, 0.48, 0.48), sofa_mat)
	_box(self, "Chair_B", Vector3(1.95, 0.46, -5.6), Vector3(0.48, 0.48, 0.48), sofa_mat)

	# Reception counter + ledger
	_box(self, "ReceptionCounter", Vector3(-2.4, 0.58, -8.8), Vector3(2.8, 1.05, 0.78), wood_mat)
	_box(self, "ReceptionLedger", Vector3(-2.4, 1.12, -8.88), Vector3(0.42, 0.03, 0.30), paper_mat, false)
	_box(self, "BackBookshelf", Vector3(-2.4, 1.15, -10.8), Vector3(2.6, 2.15, 0.48), wood_mat)
	_box(self, "LoungeSofa", Vector3(3.2, 0.42, -8.8), Vector3(2.1, 0.65, 0.90), sofa_mat)

	for lp in [Vector3(0.8, 2.35, -5.6), Vector3(-2.4, 2.35, -8.5), Vector3(-6.2, 2.45, -6.2)]:
		var il := OmniLight3D.new()
		il.position = lp
		il.light_color = Color(1.0, 0.76, 0.42)
		il.light_energy = 3.0
		il.omni_range = 10.5
		add_child(il)

func _build_door() -> void:
	var door_pivot := Node3D.new()
	door_pivot.name = "MotelDoor_Pivot"
	door_pivot.position = Vector3(-7.10, 0.25, -3.78)
	door_pivot.set_script(load("res://scripts/motel_door.gd"))

	var body := StaticBody3D.new()
	body.name = "DoorLeafBody"
	door_pivot.add_child(body)

	var wood_mat := _mat(Color(0.30, 0.19, 0.11), 0.70)
	var mi := MeshInstance3D.new()
	mi.position = Vector3(0.52, 1.12, 0.0)
	var bm := BoxMesh.new()
	bm.size = Vector3(1.04, 2.28, 0.08)
	mi.mesh = bm
	mi.material_override = wood_mat
	body.add_child(mi)

	var cs := CollisionShape3D.new()
	cs.position = Vector3(0.52, 1.12, 0.0)
	var bs := BoxShape3D.new()
	bs.size = Vector3(1.04, 2.28, 0.08)
	cs.shape = bs
	body.add_child(cs)

	add_child(door_pivot)

func _build_clerk() -> void:
	var clerk := Node3D.new()
	clerk.name = "MotelClerk_AMan"
	clerk.position = Vector3(-2.4, 0.10, -9.52)
	clerk.set_script(load("res://scripts/motel_clerk_npc.gd"))
	add_child(clerk)
