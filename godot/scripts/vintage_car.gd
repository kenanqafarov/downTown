extends VehicleBody3D

const SurfaceDetector = preload("res://scripts/surface_detector.gd")

@export var max_engine_force := 2400.0
@export var max_brake_force := 90.0
@export var max_steer_rad := 0.52
@export var enter_range := 4.8

var _wheels: Array[VehicleWheel3D] = []
var _left_door: Node3D
var _right_door: Node3D
var _headlights: Array[SpotLight3D] = []
var _taillights: Array[OmniLight3D] = []
var _front_glows: Array[MeshInstance3D] = []
var _rear_glows: Array[MeshInstance3D] = []

var _car_cam: Camera3D
var _cam_yaw := 0.0
var _cam_pitch := 16.0
var _cam_dist := 5.6

var _is_occupied := false
var _is_transitioning := false
var _lights_on := false
var _door_angle := 0.0
var _target_door_angle := 0.0
var _door_close_delay := 0.0
var _player: CharacterBody3D

func _ready() -> void:
	mass = 1500.0
	center_of_mass_mode = RigidBody3D.CENTER_OF_MASS_MODE_CUSTOM
	center_of_mass = Vector3(0.0, -0.35, 0.1)

	_build_gullwing_visual()
	_build_wheels()
	_build_lights()
	_build_camera()
	_set_front_lights(false)
	_set_rear_lights(false)

func _mat(col: Color, rough := 0.4, metal := 0.3, emit_col := Color.BLACK, emit_e := 0.0) -> StandardMaterial3D:
	var m := StandardMaterial3D.new()
	m.albedo_color = col
	m.roughness = rough
	m.metallic = metal
	if emit_e > 0.0:
		m.emission_enabled = true
		m.emission = emit_col
		m.emission_energy_multiplier = emit_e
	return m

func _add_part(parent: Node3D, pname: String, pos: Vector3, sz: Vector3, mat: Material) -> MeshInstance3D:
	var mi := MeshInstance3D.new()
	mi.name = pname
	mi.position = pos
	var bm := BoxMesh.new()
	bm.size = sz
	mi.mesh = bm
	mi.material_override = mat
	parent.add_child(mi)
	return mi

func _build_gullwing_visual() -> void:
	var col := CollisionShape3D.new()
	var bs := BoxShape3D.new()
	bs.size = Vector3(1.66, 0.64, 4.05)
	col.shape = bs
	col.position = Vector3(0.0, 0.68, 0.0)
	add_child(col)

	var body_mat := _mat(Color(0.08, 0.09, 0.11), 0.32, 0.55)
	var chrome_mat := _mat(Color(0.75, 0.78, 0.82), 0.18, 0.90)
	var rad_mat := _mat(Color(0.035, 0.04, 0.045), 0.78, 0.55)
	var glass_mat := _mat(Color(0.18, 0.24, 0.30), 0.10, 0.10)

	_add_part(self, "BodyLower", Vector3(0.0, 0.52, 0.0), Vector3(1.68, 0.52, 4.10), body_mat)
	_add_part(self, "Hood", Vector3(0.0, 0.74, 1.25), Vector3(1.52, 0.24, 1.50), body_mat)
	_add_part(self, "CabinRoof", Vector3(0.0, 1.18, -0.25), Vector3(1.26, 0.14, 1.45), body_mat)
	_add_part(self, "Windshield", Vector3(0.0, 0.98, 0.45), Vector3(1.28, 0.42, 0.14), glass_mat)
	_add_part(self, "RearGlass", Vector3(0.0, 0.96, -1.05), Vector3(1.26, 0.38, 0.16), glass_mat)
	_add_part(self, "FrontBumper", Vector3(0.0, 0.34, 2.08), Vector3(1.72, 0.14, 0.16), chrome_mat)
	_add_part(self, "RearBumper", Vector3(0.0, 0.36, -2.06), Vector3(1.68, 0.14, 0.16), chrome_mat)

	# Solid dark radiator backing + Mercedes star bar
	_add_part(self, "RadiatorBacking", Vector3(0.0, 0.48, 1.96), Vector3(1.04, 0.34, 0.16), rad_mat)
	_add_part(self, "GrilleBar", Vector3(0.0, 0.48, 2.06), Vector3(1.08, 0.05, 0.04), chrome_mat)

	# Gullwing doors pivoted at roof hinges
	_left_door = Node3D.new()
	_left_door.name = "GullwingDoor_L"
	_left_door.position = Vector3(-0.62, 1.16, -0.15)
	add_child(_left_door)
	_add_part(_left_door, "DoorPanel_L", Vector3(-0.18, -0.36, 0.0), Vector3(0.08, 0.68, 1.05), body_mat)

	_right_door = Node3D.new()
	_right_door.name = "GullwingDoor_R"
	_right_door.position = Vector3(0.62, 1.16, -0.15)
	add_child(_right_door)
	_add_part(_right_door, "DoorPanel_R", Vector3(0.18, -0.36, 0.0), Vector3(0.08, 0.68, 1.05), body_mat)

func _build_wheels() -> void:
	var tire_mat := _mat(Color(0.06, 0.06, 0.07), 0.85, 0.05)
	var offsets := [
		{"pos": Vector3(-0.74, 0.34,  1.35), "steer": true,  "drive": false, "name": "Wheel_FL"},
		{"pos": Vector3( 0.74, 0.34,  1.35), "steer": true,  "drive": false, "name": "Wheel_FR"},
		{"pos": Vector3(-0.74, 0.34, -1.15), "steer": false, "drive": true,  "name": "Wheel_RL"},
		{"pos": Vector3( 0.74, 0.34, -1.15), "steer": false, "drive": true,  "name": "Wheel_RR"},
	]
	for w in offsets:
		var vw := VehicleWheel3D.new()
		vw.name = w["name"]
		vw.position = w["pos"]
		vw.use_as_steering = w["steer"]
		vw.use_as_traction = w["drive"]
		vw.wheel_radius = 0.34
		vw.suspension_travel = 0.22
		vw.suspension_stiffness = 38.0
		vw.damping_compression = 3.2
		vw.damping_relaxation = 3.8
		vw.wheel_friction_slip = 1.0

		var mi := MeshInstance3D.new()
		var cyl := CylinderMesh.new()
		cyl.top_radius = 0.34
		cyl.bottom_radius = 0.34
		cyl.height = 0.22
		mi.mesh = cyl
		mi.rotation_degrees.z = 90.0
		mi.material_override = tire_mat
		vw.add_child(mi)
		add_child(vw)
		_wheels.append(vw)

func _build_lights() -> void:
	var head_glow_mat := _mat(Color(1.0, 0.94, 0.80), 0.2, 0.0, Color(1.0, 0.94, 0.80), 4.0)
	var tail_glow_mat := _mat(Color(1.0, 0.12, 0.12), 0.2, 0.0, Color(1.0, 0.10, 0.10), 3.5)

	for sx in [-0.58, 0.58]:
		var sl := SpotLight3D.new()
		sl.position = Vector3(sx, 0.62, 2.08)
		sl.rotation_degrees = Vector3(-4.0, 180.0, 0.0)
		sl.light_color = Color(1.0, 0.94, 0.80)
		sl.light_energy = 14.0
		sl.spot_range = 48.0
		sl.spot_angle = 32.0
		add_child(sl)
		_headlights.append(sl)

		var fg := MeshInstance3D.new()
		fg.position = Vector3(sx, 0.62, 2.04)
		var sm := SphereMesh.new()
		sm.radius = 0.10
		sm.height = 0.14
		fg.mesh = sm
		fg.material_override = head_glow_mat
		add_child(fg)
		_front_glows.append(fg)

		var tl := OmniLight3D.new()
		tl.position = Vector3(sx, 0.50, -2.06)
		tl.light_color = Color(1.0, 0.10, 0.10)
		tl.light_energy = 2.6
		tl.omni_range = 6.0
		add_child(tl)
		_taillights.append(tl)

		var rg := MeshInstance3D.new()
		rg.position = Vector3(sx, 0.50, -2.02)
		var rsm := SphereMesh.new()
		rsm.radius = 0.08
		rsm.height = 0.10
		rg.mesh = rsm
		rg.material_override = tail_glow_mat
		add_child(rg)
		_rear_glows.append(rg)

func _build_camera() -> void:
	_car_cam = Camera3D.new()
	_car_cam.name = "CarOrbitCamera"
	_car_cam.far = 68.0
	_car_cam.current = false
	add_child(_car_cam)

func _set_front_lights(on: bool) -> void:
	_lights_on = on
	for l in _headlights:
		l.visible = on
	for g in _front_glows:
		g.visible = on

func _set_rear_lights(on: bool) -> void:
	for l in _taillights:
		l.visible = on
	for g in _rear_glows:
		g.visible = on

func _unhandled_input(event: InputEvent) -> void:
	if not _is_occupied:
		return
	if event is InputEventMouseMotion and Input.mouse_mode == Input.MOUSE_MODE_CAPTURED:
		_cam_yaw -= event.relative.x * 0.18
		_cam_pitch = clampf(_cam_pitch - event.relative.y * 0.14, -6.0, 55.0)
	elif event is InputEventMouseButton:
		if event.button_index == MOUSE_BUTTON_WHEEL_UP:
			_cam_dist = clampf(_cam_dist - 0.5, 2.8, 10.5)
		elif event.button_index == MOUSE_BUTTON_WHEEL_DOWN:
			_cam_dist = clampf(_cam_dist + 0.5, 2.8, 10.5)

func _process(delta: float) -> void:
	if _player == null:
		_player = get_tree().get_first_node_in_group("player") as CharacterBody3D

	if not _is_transitioning:
		var near := _player != null and _player.global_position.distance_to(global_position) <= enter_range
		if not _is_occupied and near and Input.is_action_just_pressed("vehicle_enter_lights"):
			_enter_car_sequence()
		elif _is_occupied:
			if Input.is_action_just_pressed("vehicle_exit") or Input.is_action_just_pressed("interact"):
				_exit_car_sequence()
			elif Input.is_action_just_pressed("vehicle_enter_lights"):
				_set_front_lights(not _lights_on)
			elif Input.is_action_just_pressed("cam_reset"):
				_cam_yaw = rotation_degrees.y + 180.0
				_cam_pitch = 16.0
				_cam_dist = 5.6

	_update_gullwing_doors(delta)

	if _is_occupied and _car_cam != null:
		var pivot := global_position + Vector3(0.0, 0.95, 0.0)
		var rot := Basis.from_euler(Vector3(deg_to_rad(-_cam_pitch), deg_to_rad(_cam_yaw), 0.0))
		var target_pos := pivot + rot * Vector3(0.0, 0.0, _cam_dist)
		_car_cam.global_position = _car_cam.global_position.lerp(target_pos, delta * 10.0)
		_car_cam.look_at(pivot)

func _update_gullwing_doors(delta: float) -> void:
	if _door_close_delay > 0.0:
		_door_close_delay -= delta
		if _door_close_delay <= 0.0:
			_target_door_angle = 0.0

	if not is_equal_approx(_door_angle, _target_door_angle):
		_door_angle = move_toward(_door_angle, _target_door_angle, 165.0 * delta)
		if _left_door != null:
			_left_door.rotation_degrees.z = -_door_angle
		if _right_door != null:
			_right_door.rotation_degrees.z = _door_angle

func _enter_car_sequence() -> void:
	if _player == null:
		return
	_is_transitioning = true
	_target_door_angle = 68.0
	await get_tree().create_timer(0.42).timeout
	_player.call("set_driving_mode", true)
	_cam_yaw = rotation_degrees.y + 180.0
	_cam_pitch = 16.0
	_car_cam.current = true
	_is_occupied = true
	_set_front_lights(true)
	_set_rear_lights(true)
	_target_door_angle = 0.0
	_is_transitioning = false

func _exit_car_sequence() -> void:
	_is_transitioning = true
	_is_occupied = false
	_set_front_lights(false)
	_set_rear_lights(false)
	_target_door_angle = 68.0
	await get_tree().create_timer(0.30).timeout
	if _player != null:
		_player.global_position = global_position + global_transform.basis.x * -1.8 + Vector3(0.0, 0.2, 0.0)
		_player.call("set_driving_mode", false)
	_car_cam.current = false
	_door_close_delay = 0.45
	_is_transitioning = false

func _physics_process(delta: float) -> void:
	var surf := SurfaceDetector.detect_surface(global_position.x, global_position.z)
	var grip: float = float(surf["grip"])
	for vw in _wheels:
		vw.wheel_friction_slip = grip

	if not _is_occupied:
		engine_force = 0.0
		brake = 25.0
		steering = 0.0
		return

	var throttle := Input.get_axis("move_back", "move_forward")
	var steer_in := Input.get_axis("move_right", "move_left")
	steering = move_toward(steering, steer_in * max_steer_rad, 2.8 * delta)
	engine_force = move_toward(engine_force, throttle * max_engine_force, 3200.0 * delta)
	brake = max_brake_force if Input.is_action_pressed("brake") else 0.0
