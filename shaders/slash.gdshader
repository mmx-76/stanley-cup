shader_type spatial;
render_mode unshaded, cull_disabled, shadows_disabled, blend_mix, depth_draw_never;
// One brush stroke of a light attack. u runs along the stroke, v across it from the cutting edge (0) to the back (1). COLOR.a is how far gone it is, COLOR.rgb is unused.
uniform vec4 core : source_color = vec4(1.0);
uniform vec4 body : source_color = vec4(0.62, 0.78, 0.95, 1.0);
uniform vec4 ink : source_color = vec4(0.05, 0.08, 0.17, 1.0);
uniform vec4 spark : source_color = vec4(1.0, 0.62, 0.20, 1.0);
uniform float power = 2.2;
float hash(vec2 q) { return fract(sin(dot(q, vec2(127.1, 311.7))) * 43758.5453); }
float noise(vec2 x) { vec2 i = floor(x), f = fract(x); f = f * f * (3.0 - 2.0 * f); return mix(mix(hash(i), hash(i + vec2(1, 0)), f.x), mix(hash(i + vec2(0, 1)), hash(i + vec2(1, 1)), f.x), f.y); }
void fragment() {
	float u = UV.x, v = UV.y, gone = 1.0 - COLOR.a, seed = COLOR.r * 40.0;
	// Bristles: long thin streaks that break up towards the tail and as the stroke fades
	float hair = noise(vec2(u * 3.0 + seed, v * 24.0)) * 0.6 + noise(vec2(u * 7.0 - seed, v * 60.0)) * 0.4;
	float full = 1.0 - smoothstep(0.0, 0.85, v) * 0.42 - smoothstep(0.55, 0.0, u) * 0.40 - smoothstep(0.93, 1.0, u) * 0.3 - gone * 1.05;
	float a = smoothstep(0.0, 0.07, full + hair * 0.55 - 0.42);
	float near = smoothstep(0.30, 0.0, full + hair * 0.55 - 0.42);           // a dark rim where the paint stops
	float edge = smoothstep(0.16, 0.02, v) * (1.0 - gone);
	vec3 c = mix(body.rgb * (0.55 + 0.75 * hair), ink.rgb, near * 0.85); c = mix(c, core.rgb * power, edge); c += spark.rgb * power * smoothstep(0.80, 0.90, noise(vec2(u * 26.0 + seed, v * 9.0))) * (1.0 - v) * (1.0 - gone);
	ALBEDO = c; ALPHA = a * (0.94 - 0.35 * v);
}
