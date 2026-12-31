shader_type spatial;
// The shield: a dark, glossy bubble. A bright edge, moving light on its skin and a small constant tremor show that it's up.
render_mode unshaded, cull_back, depth_draw_never, shadows_disabled, blend_mix;
uniform vec4 colour : source_color = vec4(0.8, 0.1, 0.1, 1.0);
uniform float hit = 0.0;      // 1 at the moment something lands on it, fading to 0
uniform float up = 1.0;       // 0 to 1 while it opens
varying vec3 on;
void vertex() {
	on = VERTEX; float t = TIME;
	float w = sin(on.y * 7.0 + t * 31.0) + sin(on.x * 9.0 - t * 37.0) + 0.7 * sin(on.z * 8.0 + on.y * 5.0 + t * 43.0);
	VERTEX *= 1.0 + w * (0.0055 + 0.018 * hit);
}
void fragment() {
	float face = clamp(dot(normalize(NORMAL), normalize(VIEW)), 0.0, 1.0), edge = 1.0 - face;
	vec3 deep = colour.rgb * 0.20, bright = mix(colour.rgb, vec3(1.0), 0.45);
	// Slow bands sliding over the skin, like oil on water
	float film = 0.5 + 0.5 * sin(on.y * 6.0 + 2.2 * sin(on.x * 3.0 + TIME * 1.3) + 1.6 * sin(on.z * 4.0 - TIME * 0.9) + TIME * 1.7);
	vec3 c = mix(deep, colour.rgb * 0.62, smoothstep(0.25, 0.85, edge)) + colour.rgb * 0.14 * film;
	float a = 0.64 + 0.18 * smoothstep(0.1, 0.8, edge) + 0.05 * film;
	// The bright edge, with a darker line just outside it so it reads on snow as well as at night
	float rim = smoothstep(0.62, 0.78, edge) * (1.0 - smoothstep(0.86, 0.95, edge)), outer = smoothstep(0.88, 0.97, edge);
	c = mix(c, bright, rim * 0.85); a = mix(a, 0.92, rim); c = mix(c, colour.rgb * 0.22, outer); a = mix(a, 0.95, outer);
	// Two window-like shines, one large at the top left and a small one opposite
	vec2 n = normalize(NORMAL).xy; vec2 p = mat2(vec2(0.82, 0.57), vec2(-0.57, 0.82)) * (n - vec2(-0.42, 0.52));
	float shine = 1.0 - smoothstep(0.75, 1.0, length(p / vec2(0.27, 0.12))); vec2 q = n - vec2(0.50, -0.50); shine += 0.55 * (1.0 - smoothstep(0.6, 1.0, length(q / vec2(0.08, 0.08))));
	c = mix(c, vec3(1.0), clamp(shine, 0.0, 1.0) * 0.85); a = max(a, clamp(shine, 0.0, 1.0) * 0.9);
	c = mix(c, vec3(1.0), hit * (0.18 + 0.3 * film)); a = min(1.0, a + 0.15 * hit);
	ALBEDO = c; ALPHA = a * up;
}
