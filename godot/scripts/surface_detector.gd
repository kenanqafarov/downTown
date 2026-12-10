extends Node

enum SurfaceType { SNOW_FRESH, SNOW_PACKED, ICE, DIRT_MUD, GRAVEL }

const PUDDLES := [
	Vector2(-95.0, 5.5 + sin(-95.0 * 0.022) * 14.0 + 1.1),
	Vector2(-62.0, 5.5 + sin(-62.0 * 0.022) * 14.0 - 1.2),
	Vector2(-38.0, 5.5 + sin(-38.0 * 0.022) * 14.0 + 0.9),
	Vector2(-18.0, 4.5),
	Vector2(-9.0, 9.2),
	Vector2(2.0, 6.0),
	Vector2(8.0, 11.0),
	Vector2(24.0, 5.5 + sin(24.0 * 0.022) * 14.0 - 1.0),
	Vector2(48.0, 5.5 + sin(48.0 * 0.022) * 14.0 + 1.3),
	Vector2(82.0, 5.5 + sin(82.0 * 0.022) * 14.0 - 1.1),
	Vector2(115.0, 5.5 + sin(115.0 * 0.022) * 14.0 + 0.8),
]

static func detect_surface(wx: float, wz: float) -> Dictionary:
	for p in PUDDLES:
		if absf(wx - p.x) < 1.25 and absf(wz - p.y) < 0.95:
			return {"type": SurfaceType.ICE, "speed": 0.92, "slip": 0.40, "grip": 0.28, "deep": false}

	if wx >= -24.5 and wx <= 11.5 and wz >= -1.5 and wz <= 14.5:
		return {"type": SurfaceType.GRAVEL, "speed": 1.0, "slip": 0.0, "grip": 1.65, "deep": false}

	var main_z := 5.5 + sin(wx * 0.022) * 14.0
	var d_main := absf(wz - main_z)
	if d_main <= 3.25:
		var rut := exp(-pow((d_main - 1.1) / 0.42, 2.0))
		if rut > 0.45:
			return {"type": SurfaceType.DIRT_MUD, "speed": 0.88, "slip": 0.04, "grip": 1.25, "deep": false}
		return {"type": SurfaceType.SNOW_PACKED, "speed": 1.0, "slip": 0.03, "grip": 0.95, "deep": false}

	if wz < 2.0:
		var side_x := -12.0 + sin(wz * 0.032) * 16.0
		if absf(wx - side_x) <= 2.1:
			return {"type": SurfaceType.SNOW_PACKED, "speed": 0.95, "slip": 0.02, "grip": 0.90, "deep": false}

	var deep := d_main > 4.2
	return {"type": SurfaceType.SNOW_FRESH, "speed": 0.70 if deep else 0.85, "slip": 0.0, "grip": 0.75, "deep": deep}

static func build_footstep_wav(noise_amt: float, tone_hz: float, duration: float = 0.14) -> AudioStreamWAV:
	var sr := 22050
	var count := int(sr * duration)
	var data := PackedByteArray()
	data.resize(count * 2)
	var prev := 0.0
	var rng := RandomNumberGenerator.new()
	rng.seed = int(tone_hz * 100.0)
	for i in range(count):
		var t := float(i) / float(sr)
		var env := sin(PI * (float(i) / float(count)))
		env *= env
		var n := rng.randf_range(-1.0, 1.0) * noise_amt
		var tone := sin(TAU * tone_hz * t) * (1.0 - noise_amt * 0.5)
		prev = lerpf(prev, (n + tone) * env, 0.65)
		var sample := int(clampf(prev, -1.0, 1.0) * 32767.0)
		data[i * 2] = sample & 0xFF
		data[i * 2 + 1] = (sample >> 8) & 0xFF
	var wav := AudioStreamWAV.new()
	wav.format = AudioStreamWAV.FORMAT_16_BITS
	wav.mix_rate = sr
	wav.data = data
	return wav
