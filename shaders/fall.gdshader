shader_type spatial;
// Water falling off a floating island and turning to mist on the way down.
render_mode cull_disabled, unshaded, depth_draw_never;
float hash(vec2 q) { return fract(sin(dot(q, vec2(127.1, 311.7))) * 43758.5453); }
float noise(vec2 x) { vec2 i = floor(x), f = fract(x); f = f * f * (3.0 - 2.0 * f); return mix(mix(hash(i), hash(i + vec2(1, 0)), f.x), mix(hash(i + vec2(0, 1)), hash(i + vec2(1, 1)), f.x), f.y); }
void fragment() {
	float d = UV.y, x = (UV.x - 0.5) * 2.0, wide = 0.45 + 0.5 * d, body = smoothstep(wide, wide * 0.4, abs(x)), run = noise(vec2(UV.x * 16.0, d * 7.0 - TIME * 0.9)) * 0.6 + noise(vec2(UV.x * 34.0, d * 16.0 - TIME * 1.7)) * 0.4;
	ALBEDO = mix(vec3(0.72, 0.86, 0.94), vec3(0.97), run); ALPHA = body * (0.35 + 0.65 * run) * (1.0 - smoothstep(0.35, 1.0, d)) * 0.9;
}
