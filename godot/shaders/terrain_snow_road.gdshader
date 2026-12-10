shader_type spatial;
render_mode blend_mix, depth_draw_opaque, cull_back, diffuse_burley, specular_schlick_ggx;

uniform sampler2D tex_snow_fresh_alb : source_color, filter_linear_mipmap, repeat_enable;
uniform sampler2D tex_snow_fresh_nrm : hint_normal, filter_linear_mipmap, repeat_enable;
uniform sampler2D tex_snow_comp_alb  : source_color, filter_linear_mipmap, repeat_enable;
uniform sampler2D tex_snow_comp_nrm  : hint_normal, filter_linear_mipmap, repeat_enable;
uniform sampler2D tex_dirt_alb       : source_color, filter_linear_mipmap, repeat_enable;
uniform sampler2D tex_dirt_nrm       : hint_normal, filter_linear_mipmap, repeat_enable;
uniform sampler2D tex_mud_alb        : source_color, filter_linear_mipmap, repeat_enable;
uniform sampler2D tex_rut_alb        : source_color, filter_linear_mipmap, repeat_enable;
uniform sampler2D tex_rut_nrm        : hint_normal, filter_linear_mipmap, repeat_enable;

varying vec3 v_world_pos;

float hash21(vec2 p) {
    p = fract(p * vec2(123.34, 456.21));
    p += dot(p, p + 45.32);
    return fract(p.x * p.y);
}

float noise2(vec2 p) {
    vec2 i = floor(p);
    vec2 f = fract(p);
    f = f * f * (3.0 - 2.0 * f);
    float a = hash21(i);
    float b = hash21(i + vec2(1.0, 0.0));
    float c = hash21(i + vec2(0.0, 1.0));
    float d = hash21(i + vec2(1.0, 1.0));
    return mix(mix(a, b, f.x), mix(c, d, f.x), f.y);
}

void vertex() {
    v_world_pos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
    float wx = v_world_pos.x;
    float wz = v_world_pos.z;

    float macro = noise2(vec2(wx, wz) * 0.045 + vec2(13.7, 29.1));
    float detail = noise2(vec2(wx, wz) * 0.22 + vec2(7.3, 19.4));

    float w0 = 0.85 + 0.15 * macro; // snow_fresh
    float w1 = 0.15 * (1.0 - macro); // snow_compacted_dirty
    float w2 = 0.0;                  // packed_dirt_gravel
    float w3 = 0.0;                  // mud_frozen
    float w4 = 0.0;                  // road_rut_blend

    float main_z = 5.5 + sin(wx * 0.022) * 14.0;
    float d_main = abs(wz - main_z);
    if (d_main <= 4.2) {
        float rut1 = exp(-pow((d_main - 1.1) / 0.42, 2.0));
        float rut2 = exp(-pow((d_main - 2.1) / 0.45, 2.0));
        float rut_f = clamp(max(rut1, rut2 * 0.75), 0.0, 1.0);
        if (d_main <= 3.25) {
            w0 = 0.22 * (1.0 - rut_f) + 0.10 * macro;
            w1 = 0.48 * (1.0 - 0.35 * rut_f);
            w2 = 0.22 * rut_f + 0.08 * detail;
            w3 = 0.14 * rut_f * (1.0 - macro);
            w4 = 0.55 * rut_f;
        } else {
            float t = smoothstep(3.25, 4.2, d_main);
            w0 = mix(0.45, 0.88, t);
            w1 = mix(0.40, 0.10, t);
            w2 = mix(0.15, 0.02, t);
            w3 = 0.0;
            w4 = 0.0;
        }
    }

    if (wz < 2.0) {
        float side_x = -12.0 + sin(wz * 0.032) * 16.0;
        float d_side = abs(wx - side_x);
        if (d_side <= 2.3) {
            float rut_s = exp(-pow((d_side - 0.85) / 0.35, 2.0));
            w0 = min(w0, 0.30 * (1.0 - rut_s) + 0.10 * macro);
            w1 = max(w1, 0.45);
            w2 = max(w2, 0.25 * rut_s);
            w4 = max(w4, 0.45 * rut_s);
        }
    }

    if (wx >= -24.5 && wx <= 11.5 && wz >= -1.5 && wz <= 14.5) {
        float edge = min(min(wx + 24.5, 11.5 - wx), min(wz + 1.5, 14.5 - wz));
        float p_blend = clamp(edge / 1.5, 0.0, 1.0);
        w0 = mix(w0, 0.18 * macro, p_blend);
        w1 = mix(w1, 0.36, p_blend);
        w2 = mix(w2, 0.46 + 0.12 * detail, p_blend);
        w3 = mix(w3, 0.12 * (1.0 - macro), p_blend);
        w4 = mix(w4, 0.18, p_blend);
    }

    float sum_w = max(w0 + w1 + w2 + w3 + w4, 0.0001);
    w0 /= sum_w; w1 /= sum_w; w2 /= sum_w; w3 /= sum_w; w4 /= sum_w;

    vec2 uv_snow = v_world_pos.xz * 0.125;
    vec2 uv_road = v_world_pos.xz * 0.18;

    vec3 a0 = texture(tex_snow_fresh_alb, uv_snow).rgb;
    vec3 a1 = texture(tex_snow_comp_alb, uv_road).rgb;
    vec3 a2 = texture(tex_dirt_alb, uv_road).rgb;
    vec3 a3 = texture(tex_mud_alb, uv_road).rgb;
    vec3 a4 = texture(tex_rut_alb, uv_road).rgb;

    vec3 n0 = texture(tex_snow_fresh_nrm, uv_snow).rgb;
    vec3 n1 = texture(tex_snow_comp_nrm, uv_road).rgb;
    vec3 n2 = texture(tex_dirt_nrm, uv_road).rgb;
    vec3 n4 = texture(tex_rut_nrm, uv_road).rgb;

    vec3 col = a0 * w0 + a1 * w1 + a2 * w2 + a3 * w3 + a4 * w4;
    col *= mix(0.88, 1.06, macro);

    ALBEDO = col;
    NORMAL_MAP = normalize(n0 * w0 + n1 * w1 + n2 * (w2 + w3) + n4 * w4);
    NORMAL_MAP_DEPTH = 0.85;
    ROUGHNESS = clamp(0.92 * w0 + 0.82 * w1 + 0.84 * w2 + 0.68 * w3 + 0.76 * w4, 0.55, 0.96);
    METALLIC = 0.0;
}
