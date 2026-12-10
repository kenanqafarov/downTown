extends Node3D

var _snow_particles: GPUParticles3D
var _mist_particles: GPUParticles3D

func _ready() -> void:
	_setup_environment()
	_setup_moonlight()
	_setup_snow()
	_setup_mist()

func _setup_environment() -> void:
	var we := WorldEnvironment.new()
	we.name = "WorldEnvironment"
	var env := Environment.new()
	var fog_col := Color(0.11, 0.14, 0.19)
	env.background_mode = Environment.BG_COLOR
	env.background_color = fog_col
	env.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
	env.ambient_light_color = Color(0.20, 0.24, 0.34)
	env.ambient_light_energy = 0.52
	env.fog_enabled = true
	env.fog_mode = Environment.FOG_MODE_EXPONENTIAL
	env.fog_light_color = fog_col
	env.fog_density = 0.088
	we.environment = env
	add_child(we)

func _setup_moonlight() -> void:
	var dl := DirectionalLight3D.new()
	dl.name = "MoonLight"
	dl.rotation_degrees = Vector3(-42.0, 28.0, 0.0)
	dl.light_color = Color(0.65, 0.76, 0.96)
	dl.light_energy = 0.35
	dl.shadow_enabled = true
	add_child(dl)

func _make_billboard_mat(tex_path: String, col: Color) -> StandardMaterial3D:
	var m := StandardMaterial3D.new()
	m.albedo_texture = load(tex_path)
	m.albedo_color = col
	m.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
	m.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	m.billboard_mode = BaseMaterial3D.BILLBOARD_PARTICLES
	m.no_depth_test = false
	return m

func _setup_snow() -> void:
	_snow_particles = GPUParticles3D.new()
	_snow_particles.name = "SnowfallParticles"
	_snow_particles.amount = 900
	_snow_particles.lifetime = 5.0
	_snow_particles.preprocess = 3.0
	_snow_particles.visibility_aabb = AABB(Vector3(-40, -20, -40), Vector3(80, 40, 80))

	var pm := ParticleProcessMaterial.new()
	pm.emission_shape = ParticleProcessMaterial.EMISSION_SHAPE_BOX
	pm.emission_box_extents = Vector3(24.0, 1.0, 24.0)
	pm.direction = Vector3(0.25, -1.0, 0.10)
	pm.spread = 18.0
	pm.initial_velocity_min = 2.2
	pm.initial_velocity_max = 3.6
	pm.gravity = Vector3(0.3, -1.2, 0.1)
	pm.scale_min = 0.04
	pm.scale_max = 0.09
	_snow_particles.process_material = pm

	var qm := QuadMesh.new()
	qm.size = Vector2(1.0, 1.0)
	qm.material = _make_billboard_mat("res://assets/textures/tex_snowflake_soft.png", Color(0.92, 0.96, 1.0, 0.78))
	_snow_particles.draw_pass_1 = qm
	add_child(_snow_particles)

func _setup_mist() -> void:
	_mist_particles = GPUParticles3D.new()
	_mist_particles.name = "GroundMistParticles"
	_mist_particles.amount = 160
	_mist_particles.lifetime = 12.0
	_mist_particles.preprocess = 6.0
	_mist_particles.visibility_aabb = AABB(Vector3(-60, -10, -60), Vector3(120, 20, 120))

	var pm := ParticleProcessMaterial.new()
	pm.emission_shape = ParticleProcessMaterial.EMISSION_SHAPE_BOX
	pm.emission_box_extents = Vector3(32.0, 1.6, 32.0)
	pm.direction = Vector3(1.0, 0.0, 0.2)
	pm.spread = 25.0
	pm.initial_velocity_min = 0.4
	pm.initial_velocity_max = 1.0
	pm.gravity = Vector3.ZERO
	pm.scale_min = 7.0
	pm.scale_max = 14.0
	_mist_particles.process_material = pm

	var qm := QuadMesh.new()
	qm.size = Vector2(1.0, 1.0)
	qm.material = _make_billboard_mat("res://assets/textures/tex_ground_mist.png", Color(0.68, 0.75, 0.84, 0.10))
	_mist_particles.draw_pass_1 = qm
	add_child(_mist_particles)

func _process(_delta: float) -> void:
	var cam := get_viewport().get_camera_3d()
	if cam == null:
		return
	if _snow_particles != null:
		_snow_particles.global_position = Vector3(cam.global_position.x, cam.global_position.y + 11.0, cam.global_position.z)
	if _mist_particles != null:
		_mist_particles.global_position = Vector3(cam.global_position.x, 1.6, cam.global_position.z)
