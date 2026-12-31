shader_type spatial;
// Dark harbour water. The lamps and the sky reflect in it by themselves.
render_mode specular_schlick_ggx;
uniform vec4 colour : source_color = vec4(0.02, 0.04, 0.09, 1.0);
varying vec3 w;
float hash(vec2 q) { return fract(sin(dot(q, vec2(127.1, 311.7))) * 43758.5453); }
float noise(vec2 x) { vec2 i = floor(x), f = fract(x); f = f * f * (3.0 - 2.0 * f); return mix(mix(hash(i), hash(i + vec2(1, 0)), f.x), mix(hash(i + vec2(0, 1)), hash(i + vec2(1, 1)), f.x), f.y); }
float wave(vec2 x) { return noise(x * vec2(0.35, 1.1) + vec2(TIME * 0.25, TIME * 0.4)) + 0.5 * noise(x * vec2(0.9, 2.6) - vec2(TIME * 0.35, TIME * 0.2)); }
void vertex() { w = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }
void fragment() {
	float e = 0.12, h = wave(w.xz); vec3 n = normalize(vec3((h - wave(w.xz + vec2(e, 0))) / e * 0.10, 1.0, (h - wave(w.xz + vec2(0, e))) / e * 0.16));
	NORMAL = normalize((VIEW_MATRIX * vec4(n, 0.0)).xyz); ALBEDO = colour.rgb; ROUGHNESS = 0.16; SPECULAR = 0.8;
}
