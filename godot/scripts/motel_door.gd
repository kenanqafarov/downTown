extends Node3D

@export var interact_range := 3.2
@export var open_angle_deg := 92.0
@export var swing_speed := 240.0

var _is_open := false
var _current_angle := 0.0
var _player: Node3D
@onready var _door_body: StaticBody3D = $DoorLeafBody

func _ready() -> void:
	_player = get_tree().get_first_node_in_group("player") as Node3D

func _process(delta: float) -> void:
	if _player == null:
		_player = get_tree().get_first_node_in_group("player") as Node3D

	if _player != null and _player.global_position.distance_to(global_position) <= interact_range:
		if Input.is_action_just_pressed("interact"):
			toggle_door()

	var target := open_angle_deg if _is_open else 0.0
	if not is_equal_approx(_current_angle, target):
		_current_angle = move_toward(_current_angle, target, swing_speed * delta)
		rotation_degrees.y = _current_angle

func toggle_door() -> void:
	_is_open = not _is_open
	if _door_body != null:
		for c in _door_body.get_children():
			if c is CollisionShape3D:
				c.disabled = _is_open
