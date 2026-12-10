extends Node3D

@export var interact_range := 3.4
@export var chars_per_sec := 38.0

var _lines := [
	{"player": false, "name": "Qebulcu", "text": "Xos gelmisen... Bu qarda bura qeder nece gelib cixa bildin?"},
	{"player": true,  "name": "Sen",     "text": "Yol buz baglayib. Masini kenarda saxlayib iceri girdim. Burada kimse var?"},
	{"player": false, "name": "Qebulcu", "text": "Son qonaqlar iki gun evvel getdi. Qeydiyyat defterinde hele de adlar qalib..."},
	{"player": true,  "name": "Sen",     "text": "Mesenin icinden sesler gelirdi. Kulek deyil, nese basqa bir sey var."},
	{"player": false, "name": "Qebulcu", "text": "Qapini bagli saxla. Gece dusende fenerini sondurme, yoxsa seni taparlar."}
]

var _player: Node3D
var _skel: Skeleton3D
var _player_skel: Skeleton3D
var _idx_head := -1
var _idx_arm_r := -1
var _idx_forearm_r := -1
var _idx_arm_l := -1
var _idx_forearm_l := -1

var _in_dialogue := false
var _line_idx := 0
var _visible_chars := 0.0
var _time := 0.0

var _ui_layer: CanvasLayer
var _panel: Panel
var _portrait_rect: TextureRect
var _name_label: Label
var _text_label: Label
var _hint_label: Label
var _npc_tex: ImageTexture
var _player_tex: ImageTexture
var _portrait_vp: SubViewport
var _portrait_cam: Camera3D

func _ready() -> void:
	var aman_scene: PackedScene = load("res://assets/models/aman.fbx")
	if aman_scene != null:
		var inst := aman_scene.instantiate()
		add_child(inst)
		for child in inst.find_children("*", "Skeleton3D", true, false):
			_skel = child as Skeleton3D
			break
		if _skel != null:
			_idx_head = _skel.find_bone("head.x")
			_idx_arm_r = _skel.find_bone("arm.r")
			_idx_forearm_r = _skel.find_bone("forearm.r")
			_idx_arm_l = _skel.find_bone("arm.l")
			_idx_forearm_l = _skel.find_bone("forearm.l")

	_build_ui()
	_setup_portrait_viewport()

func _build_ui() -> void:
	_ui_layer = CanvasLayer.new()
	add_child(_ui_layer)

	_panel = Panel.new()
	_panel.visible = false
	_panel.position = Vector2(24, 548)
	_panel.size = Vector2(820, 148)
	var style := StyleBoxFlat.new()
	style.bg_color = Color(0.05, 0.06, 0.08, 0.90)
	style.border_color = Color(0.75, 0.58, 0.30, 0.95)
	style.border_width_top = 2
	_panel.add_theme_stylebox_override("panel", style)
	_ui_layer.add_child(_panel)

	_portrait_rect = TextureRect.new()
	_portrait_rect.position = Vector2(10, 10)
	_portrait_rect.size = Vector2(128, 128)
	_portrait_rect.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
	_portrait_rect.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_CENTERED
	_panel.add_child(_portrait_rect)

	_name_label = Label.new()
	_name_label.position = Vector2(154, 12)
	_name_label.size = Vector2(640, 28)
	_name_label.add_theme_font_size_override("font_size", 18)
	_panel.add_child(_name_label)

	_text_label = Label.new()
	_text_label.position = Vector2(154, 44)
	_text_label.size = Vector2(640, 74)
	_text_label.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	_text_label.add_theme_font_size_override("font_size", 16)
	_panel.add_child(_text_label)

	_hint_label = Label.new()
	_hint_label.position = Vector2(580, 120)
	_hint_label.size = Vector2(220, 22)
	_hint_label.horizontal_alignment = HORIZONTAL_ALIGNMENT_RIGHT
	_hint_label.add_theme_font_size_override("font_size", 13)
	_hint_label.add_theme_color_override("font_color", Color(0.70, 0.75, 0.82))
	_panel.add_child(_hint_label)

func _setup_portrait_viewport() -> void:
	_portrait_vp = SubViewport.new()
	_portrait_vp.size = Vector2i(256, 256)
	_portrait_vp.render_target_update_mode = SubViewport.UPDATE_DISABLED
	add_child(_portrait_vp)

	_portrait_cam = Camera3D.new()
	_portrait_cam.fov = 26.0
	_portrait_vp.add_child(_portrait_cam)

	var light := OmniLight3D.new()
	light.light_color = Color(1.0, 0.90, 0.78)
	light.light_energy = 2.2
	light.omni_range = 3.5
	_portrait_cam.add_child(light)

func _process(delta: float) -> void:
	_time += delta
	if _player == null:
		_player = get_tree().get_first_node_in_group("player") as Node3D

	var in_range := _player != null and _player.global_position.distance_to(global_position) <= interact_range
	if _in_dialogue and not in_range:
		_close_dialogue()

	if Input.is_action_just_pressed("interact") or (_in_dialogue and Input.is_action_just_pressed("brake")):
		if not _in_dialogue and in_range:
			_start_dialogue()
		elif _in_dialogue:
			_advance_dialogue()

	if _in_dialogue and _line_idx < _lines.size():
		var full: String = _lines[_line_idx]["text"]
		if _visible_chars < full.length():
			_visible_chars = minf(full.length(), _visible_chars + chars_per_sec * delta)
		_text_label.text = full.substr(0, int(_visible_chars))

	_animate_bones()

func _animate_bones() -> void:
	if _skel == null:
		return
	var speaking: bool = _in_dialogue and _line_idx < _lines.size() and not bool(_lines[_line_idx]["player"])
	if _in_dialogue:
		if _idx_head >= 0:
			var nod := sin(_time * 4.5) * 0.06 if speaking else sin(_time * 1.4) * 0.02
			_skel.set_bone_pose_rotation(_idx_head, Quaternion.from_euler(Vector3(-0.10 + nod, 0.0, 0.0)))
		if _idx_arm_r >= 0:
			_skel.set_bone_pose_rotation(_idx_arm_r, Quaternion.from_euler(Vector3(-0.38, 0.0, -0.20)))
		if _idx_forearm_r >= 0:
			var g := sin(_time * 5.5) * 0.22 if speaking else 0.0
			_skel.set_bone_pose_rotation(_idx_forearm_r, Quaternion.from_euler(Vector3(-0.65 + g, 0.0, 0.0)))
	else:
		if _idx_head >= 0:
			_skel.set_bone_pose_rotation(_idx_head, Quaternion.from_euler(Vector3(0.24 + sin(_time * 2.2) * 0.03, sin(_time * 1.1) * 0.06, 0.0)))
		if _idx_arm_r >= 0:
			_skel.set_bone_pose_rotation(_idx_arm_r, Quaternion.from_euler(Vector3(-0.58, 0.14, -0.24)))
		if _idx_forearm_r >= 0:
			_skel.set_bone_pose_rotation(_idx_forearm_r, Quaternion.from_euler(Vector3(-0.82 + sin(_time * 6.5) * 0.12, cos(_time * 13.0) * 0.08, 0.0)))
		if _idx_arm_l >= 0:
			_skel.set_bone_pose_rotation(_idx_arm_l, Quaternion.from_euler(Vector3(-0.48, -0.10, 0.20)))
		if _idx_forearm_l >= 0:
			_skel.set_bone_pose_rotation(_idx_forearm_l, Quaternion.from_euler(Vector3(-0.76, 0.0, 0.0)))

func _start_dialogue() -> void:
	_in_dialogue = true
	_line_idx = 0
	_visible_chars = 0.0
	_panel.visible = true
	await _capture_static_portraits()
	_refresh_line_ui()

func _advance_dialogue() -> void:
	var full: String = _lines[_line_idx]["text"]
	if _visible_chars < full.length() - 0.5:
		_visible_chars = full.length()
		_text_label.text = full
		return
	_line_idx += 1
	if _line_idx >= _lines.size():
		_close_dialogue()
	else:
		_visible_chars = 0.0
		_refresh_line_ui()

func _close_dialogue() -> void:
	_in_dialogue = false
	_panel.visible = false

func _refresh_line_ui() -> void:
	if _line_idx >= _lines.size():
		return
	var cur: Dictionary = _lines[_line_idx]
	_name_label.text = cur["name"]
	_name_label.add_theme_color_override("font_color", Color(0.55, 0.82, 1.0) if cur["player"] else Color(1.0, 0.78, 0.38))
	_portrait_rect.texture = _player_tex if cur["player"] else _npc_tex
	_hint_label.text = "[E / Space] Davam et" if _line_idx < _lines.size() - 1 else "[E / Space] Bagla"

func _capture_static_portraits() -> void:
	if _npc_tex == null:
		var npc_head_pos := global_position + Vector3(0.0, 1.62, 0.0)
		_portrait_cam.global_position = npc_head_pos + Vector3(0.04, 0.02, 0.65)
		_portrait_cam.look_at(npc_head_pos)
		_portrait_vp.render_target_update_mode = SubViewport.UPDATE_ONCE
		await get_tree().process_frame
		_npc_tex = ImageTexture.create_from_image(_portrait_vp.get_texture().get_image())
	if _player_tex == null and _player != null:
		var p_head_pos := _player.global_position + Vector3(0.0, 1.56, 0.0)
		var fwd := -_player.global_transform.basis.z
		_portrait_cam.global_position = p_head_pos + fwd * 0.65 + Vector3(0.0, 0.02, 0.0)
		_portrait_cam.look_at(p_head_pos)
		_portrait_vp.render_target_update_mode = SubViewport.UPDATE_ONCE
		await get_tree().process_frame
		_player_tex = ImageTexture.create_from_image(_portrait_vp.get_texture().get_image())
	_portrait_vp.render_target_update_mode = SubViewport.UPDATE_DISABLED
