shader_type spatial;
render_mode unshaded, cull_disabled, shadows_disabled, blend_mix, depth_draw_never, fog_disabled;
// The flash where a hit lands: a white four-pointed star with a hot rim, smaller ones thrown off round it, and a burst of flame behind.
instance uniform vec4 state = vec4(0.0, 0.0, 1.0, 0.0);      // age 0 to 1, a seed, how hard the hit was 0 to 1, which way it sends them (radians)
instance uniform vec4 glow : source_color = vec4(1.0, 0.08, 0.16, 1.0);
float hash(vec2 q) { uvec2 k = uvec2(ivec2(q)) * uvec2(1597334673u, 3812015801u); return float((k.x ^ k.y) * 1597334673u) / 4294967295.0; }
float noise(vec2 x) { x += 64.0; vec2 i = floor(x), f = fract(x); f = f * f * (3.0 - 2.0 * f); return mix(mix(hash(i), hash(i + vec2(1, 0)), f.x), mix(hash(i + vec2(0, 1)), hash(i + vec2(1, 1)), f.x), f.y); }
vec2 turn(vec2 p, float a) { float c = cos(a), s = sin(a); return vec2(c * p.x + s * p.y, c * p.y - s * p.x); }
// Below 1 inside a star whose sides curve in, more further out
float star(vec2 p, vec2 r) { p = abs(p) / max(r, vec2(0.001)); return sqrt(p.x) + sqrt(p.y); }
void fragment() {
	vec2 p = (UV * 2.0 - 1.0) * vec2(1.0, -1.0); float t = state.x, seed = state.y * 40.0, hard = state.z;
	float pop = smoothstep(0.0, 0.14, t) * (1.0 + 0.18 * smoothstep(0.30, 0.10, t)), shut = 1.0 - smoothstep(0.42, 1.0, t);
	vec3 c = vec3(0.0); float a = 0.0;
	// Flame, thrown back against the blow: round petals with a pale heart
	vec2 q = turn(p, state.w); float ang = atan(q.y, q.x), far = length(q); float back = 0.5 - 0.5 * cos(ang);
	float petal = 0.5 + 0.5 * cos(ang * 7.0 + seed) + 0.45 * (noise(vec2(ang * 3.0 + seed, t * 5.0)) - 0.5);
	float reach = (0.30 + 0.42 * back) * (0.72 + 0.34 * petal) * smoothstep(0.0, 0.22, t) * mix(0.55, 1.0, hard); float hole = smoothstep(0.35, 0.95, t) * 0.78;
	float fire = smoothstep(0.0, 0.03, reach - far) * smoothstep(hole * reach - 0.03, hole * reach + 0.03, far) * smoothstep(0.12, 0.35, hard);
	vec3 flame = mix(vec3(1.0, 0.34, 0.06), vec3(1.0, 0.80, 0.18), smoothstep(0.95, 0.45, far / max(reach, 0.01))); c = mix(c, flame, fire); a = max(a, fire * 0.92 * (1.0 - smoothstep(0.7, 1.0, t)));
	// The stars, biggest first
	for (int i = 0; i < 5; i++) {
		if (i > 0 && hard < 0.10 * float(i)) break;
		float n = float(i), h1 = hash(vec2(n + 3.0, floor(state.y * 997.0))), h2 = hash(vec2(n + 11.0, floor(state.y * 613.0))); float way = seed + n * 2.4, later = i == 0 ? 0.0 : 0.06 + 0.10 * h1;
		float mine = i == 0 ? pop * shut : smoothstep(later, later + 0.12, t) * (1.0 - smoothstep(0.45 + 0.3 * h2, 0.72 + 0.28 * h2, t));
		vec2 at = i == 0 ? vec2(0.0) : vec2(cos(way), sin(way)) * (0.34 + 0.24 * h2) * (0.75 + 0.35 * t); vec2 size = i == 0 ? vec2(0.62, 0.86) : vec2(0.20, 0.30) * (0.65 + 0.6 * h1);
		float s = star(turn(p - at, i == 0 ? 0.16 * (state.y - 0.5) : 0.25 * (h1 - 0.5)), size * mine); float soft = i == 0 ? 0.05 : 0.09;
		float halo = smoothstep(1.55, 0.95, s) * step(0.02, mine), body = smoothstep(1.0 + soft, 1.0 - soft, s);
		c = mix(c, glow.rgb * 1.25, halo * halo * 0.85 * (1.0 - body)); c = mix(c, vec3(2.6), body); a = max(a, max(halo * halo * 0.80, body) * smoothstep(0.0, 0.05, mine));
	}
	if (a < 0.01) discard;
	ALBEDO = c; ALPHA = a;
}
