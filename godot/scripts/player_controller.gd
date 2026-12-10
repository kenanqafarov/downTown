extends CharacterBody3D

const SurfaceDetector = preload("res://scripts/surface_detector.gd")

@export var walk_speed := 3.8
@export var sprint_speed := 6.5
@export var gravity := 18.0

var _cam_yaw := 0.0
var _cam_pitch := 14.0
var _is_crouching := false
var _step_timer := 0.0
var _slip_vel := Vector3.ZERO
var _control_enabled := true

var _cam: Camera3D
var _visual: Node3D
var _anim: AnimationPlayer
var _audio: AudioStreamPlayer3D
var _clips := {}

func _ready() -> void:
	add_to_group("player")
	_build_visual()
	_build_camera()
	_build_audio()
	Input.mouse_mode = Input.MOUSE_MODE_CAPTURED

func _build_visual() -> void:
	var col := CollisionShape3D.new()
	var cap := CapsuleShape3D.new()
	cap.radius = 0.28
	cap.height = 1.74
	col.shape = cap
	col.position = Vector3(0.0, 0.87, 0.0)
	add_child(col)

	var model_scene: PackedScene = load("res://assets/models/cool_man.fbx")
	if model_scene != null:
		_visual = model_scene.instantiate() as Node3D
		add_child(_visual)
		for c in _visual.find_children("*", "AnimationPlayer", true, false):
			_anim = c as AnimationPlayer
			break

func _build_camera() -> void:
	_cam = Camera3D.new()
	_cam.name = "MainCamera"
	_cam.far = 68.0
	_cam.current = true
	add_child(_cam)

func _build_audio() -> void:
	_audio = AudioStreamPlayer3D.new()
	add_child(_audio)
	_clips[SurfaceDetector.SurfaceType.SNOW_FRESH]  = SurfaceDetector.build_footstep_wav(0.90, 320.0, 0.16)
	_clips[SurfaceDetector.SurfaceType.SNOW_PACKED] = SurfaceDetector.build_footstep_wav(0.35, 160.0, 0.12)
	_clips[SurfaceDetector.SurfaceType.ICE]         = SurfaceDetector.build_footstep_wav(0.65, 920.0, 0.14)
	_clips[SurfaceDetector.SurfaceType.DIRT_MUD]    = SurfaceDetector.build_footstep_wav(0.55, 130.0, 0.18)
	_clips[SurfaceDetector.SurfaceType.GRAVEL]      = SurfaceDetector.build_footstep_wav(0.85, 540.0, 0.15)

func set_driving_mode(driving: bool) -> void:
	_control_enabled = not driving
	visible = not driving
	for c in get_children():
		if c is CollisionShape3D:
			c.disabled = driving
	if _cam != null:
		_cam.current = not driving

func _unhandled_input(event: InputEvent) -> void:
	if not _control_enabled:
		return
	if event is InputEventMouseMotion and Input.mouse_mode == Input.MOUSE_MODE_CAPTURED:
		_cam_yaw -= event.relative.x * 0.18
		_cam_pitch = clampf(_cam_pitch - event.relative.y * 0.14, -20.0, 55.0)
	elif event.is_action_pressed("ui_cancel"):
		Input.mouse_mode = Input.MOUSE_MODE_VISIBLE if Input.mouse_mode == Input.MOUSE_MODE_CAPTURED else Input.MOUSE_MODE_CAPTURED
	elif event is InputEventMouseButton and event.pressed and Input.mouse_mode != Input.MOUSE_MODE_CAPTURED:
		Input.mouse_mode = Input.MOUSE_MODE_CAPTURED

func _physics_process(delta: float) -> void:
	if not _control_enabled:
		return

	if Input.is_action_just_pressed("crouch"):
		_is_crouching = not _is_crouching
		if _visual != null:
			_visual.scale.y = 0.72 if _is_crouching else 1.0

	var input_dir := Input.get_vector("move_left", "move_right", "move_forward", "move_back")
	var basis_yaw := Basis(Vector3.UP, deg_to_rad(_cam_yaw))
	var move_dir := (basis_yaw * Vector3(input_dir.x, 0.0, input_dir.y)).normalized()

	var surf := SurfaceDetector.detect_surface(global_position.x, global_position.z)
	var base_spd := sprint_speed if Input.is_action_pressed("sprint") else walk_speed
	if _is_crouching:
		base_spd *= 0.6
	var final_spd := base_spd * float(surf["speed"])

	if move_dir.length_squared() > 0.01:
		velocity.x = lerpf(velocity.x, move_dir.x * final_spd, delta * 10.0)
		velocity.z = lerpf(velocity.z, move_dir.z * final_spd, delta * 10.0)
		if _visual != null:
			var target_yaw := atan2(move_dir.x, move_dir.z)
			_visual.rotation.y = lerp_angle(_visual.rotation.y, target_yaw, delta * 10.0)
	else:
		velocity.x = lerpf(velocity.x, 0.0, delta * 11.0)
		velocity.z = lerpf(velocity.z, 0.0, delta * 11.0)

	if float(surf["slip"]) > 0.0 and move_dir.length_squared() > 0.01:
		if randf() < float(surf["slip"]) * delta:
			_slip_vel = Vector3(randf_range(-1.2, 1.2), 0.0, randf_range(-1.2, 1.2))
	else:
		_slip_vel = _slip_vel.move_toward(Vector3.ZERO, 4.5 * delta)

	velocity.x += _slip_vel.x
	velocity.z += _slip_vel.z

	if not is_on_floor():
		velocity.y -= gravity * delta
	else:
		velocity.y = -0.1

	move_and_slide()

	# Footsteps
	var horiz_spd := Vector2(velocity.x, velocity.z).length()
	if is_on_floor() and horiz_spd > 0.4:
		_step_timer -= delta
		if _step_timer <= 0.0:
			_step_timer = 0.34 if Input.is_action_pressed("sprint") else 0.52
			var stype: int = surf["type"]
			if _clips.has(stype) and _audio != null:
				_audio.stream = _clips[stype]
				_audio.pitch_scale = randf_range(0.92, 1.10)
				_audio.play()

	# Update 3rd-person orbit camera
	if _cam != null:
		var pivot := global_position + Vector3(0.0, 1.45, 0.0)
		var rot := Basis.from_euler(Vector3(deg_to_rad(-_cam_pitch), deg_to_rad(_cam_yaw), 0.0))
		_cam.global_position = pivot + rot * Vector3(0.0, 0.0, 3.8)
		_cam.look_at(pivot)
