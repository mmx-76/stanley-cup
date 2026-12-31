shader_type spatial;
render_mode unshaded, cull_disabled, shadows_disabled, blend_mix, depth_draw_never;
// One strip of paint in a light attack. u runs along it, v across it from the cutting edge (0) to the back (1).
// COLOR: r a seed, g how the paint behaves (in eighths), b which of the three colours, a how much is left.
uniform vec4 core : source_color = vec4(1.0);
uniform vec4 body1 : source_color = vec4(0.62, 0.78, 0.95, 1.0);
uniform vec4 body2 : source_color = vec4(0.62, 0.78, 0.95, 1.0);
uniform vec4 body3 : source_color = vec4(0.62, 0.78, 0.95, 1.0);
uniform vec4 ink : source_color = vec4(0.05, 0.08, 0.17, 1.0);
uniform vec4 spark : source_color = vec4(1.0, 0.62, 0.20, 1.0);
uniform float power = 2.2;
float hash(vec2 q) { return fract(sin(dot(q, vec2(127.1, 311.7))) * 43758.5453); }
float noise(vec2 x) { vec2 i = floor(x), f = fract(x); f = f * f * (3.0 - 2.0 * f); return mix(mix(hash(i), hash(i + vec2(1, 0)), f.x), mix(hash(i + vec2(0, 1)), hash(i + vec2(1, 1)), f.x), f.y); }
void fragment() {
	float u = UV.x, v = UV.y, left = COLOR.a, gone = 1.0 - left, seed = COLOR.r * 40.0, mid = abs(v - 0.5) * 2.0; int way = int(COLOR.g * 8.0 + 0.5);
	vec3 body = COLOR.b < 0.5 ? mix(body1.rgb, body2.rgb, COLOR.b * 2.0) : mix(body2.rgb, body3.rgb, COLOR.b * 2.0 - 1.0);
	if (abs(COLOR.b - 1.0) < 0.01 && way != 1) body = body2.rgb;
	vec3 c; float a;
	if (way == 1) {          // liquid: a smooth thick skin with a shine along the top
		float skin = 1.0 - mid - gone * 0.9 * noise(vec2(u * 9.0 + seed, v * 3.0)) - 0.10 * noise(vec2(u * 14.0 + seed, 1.0)) - smoothstep(0.25, 0.0, u) * 0.6 * noise(vec2(v * 7.0, seed));
		a = smoothstep(0.02, 0.07, skin); float swirl = noise(vec2(u * 5.0 + seed, v * 6.0 + u * 3.0)); c = body * (0.72 + 0.50 * swirl); c = mix(ink.rgb, c, smoothstep(0.07, 0.16, skin));
		c = mix(c, core.rgb * power, smoothstep(0.045, 0.02, abs(v - 0.26 - 0.05 * sin(u * 9.0 + seed))) * smoothstep(0.42, 0.50, noise(vec2(u * 7.0 + seed, 2.0))) * step(0.16, skin));
	} else if (way == 2) {   // fire: licks running back along the jet
		float lick = noise(vec2(u * 6.0 - TIME * 9.0 + seed, v * 5.0)) * 0.6 + noise(vec2(u * 14.0 - TIME * 15.0, v * 11.0 + seed)) * 0.4; float heat = 1.25 - mid * 1.05 - gone * 1.1 - lick * 0.75 + u * 0.15 - smoothstep(0.2, 0.0, u) * 0.5;
		vec3 hot = COLOR.b > 0.75 ? body3.rgb * 1.6 : core.rgb * power, low = COLOR.b > 0.75 ? body3.rgb : body2.rgb; a = smoothstep(0.0, 0.10, heat); c = mix(low * 0.8, COLOR.b > 0.75 ? body3.rgb * 1.4 : body1.rgb * 1.7, smoothstep(0.08, 0.32, heat)); c = mix(c, hot, smoothstep(0.42, 0.80, heat)); c = mix(ink.rgb, c, smoothstep(0.0, 0.12, heat));
	} else if (way == 3) {   // strands: fine hairs with a band of shine
		float hair = noise(vec2(u * 2.0 + seed, v * 9.0)) * 0.5 + noise(vec2(u * 5.0, v * 22.0 + seed)) * 0.5; float full = 1.0 - mid * 0.95 - gone * hair * 1.6; a = smoothstep(0.02, 0.12, full); c = body * (0.65 + 0.9 * hair); c = mix(ink.rgb, c, smoothstep(0.06, 0.30, full));
		c += core.rgb * power * 0.55 * smoothstep(0.32, 0.05, abs(v - 0.34)) * smoothstep(0.35, 0.75, noise(vec2(u * 8.0 + seed, 3.0))) * hair;
	} else if (way == 4) {   // code: blocks that switch on and off
		vec2 g = vec2(floor(u * 26.0), floor(v * 9.0)); float on = hash(g + floor(TIME * 14.0) * 0.37 + seed); float full = 1.0 - mid * 0.9 - gone * 1.1 - (1.0 - u) * 0.35; a = step(0.30, full * 0.75 + on * 0.55 - 0.18) * (0.55 + 0.4 * on); vec2 q = fract(vec2(u * 26.0, v * 9.0)); a *= step(0.10, q.x) * step(0.14, q.y);
		c = mix(body2.rgb, body1.rgb * 1.3, on); c = mix(c, core.rgb * power, step(0.90, on));
	} else if (way == 5) {   // cloth: heavy folds, a gold hem and a bright lining
		float fold = 0.5 + 0.5 * sin(v * 26.0 + sin(u * 5.0 + seed) * 3.0 - u * 6.0), full = 1.0 - mid - gone * 1.1 * noise(vec2(u * 6.0 + seed, v * 6.0)) + 0.06 * sin(u * 40.0) * step(0.5, v); a = smoothstep(0.02, 0.07, full); c = mix(body2.rgb, body1.rgb * 1.35, fold); c = mix(c, body3.rgb * 0.9, smoothstep(0.72, 0.76, v)); c = mix(c, core.rgb * power, smoothstep(0.13, 0.10, v)); c = mix(ink.rgb, c, smoothstep(0.05, 0.10, full));
	} else if (way == 6) {   // powder: a cloud of grains, thick at the edge
		float puff = noise(vec2(u * 7.0 + seed, v * 4.0)) * 0.6 + noise(vec2(u * 18.0, v * 11.0 + seed)) * 0.4, grain = hash(floor(vec2(u * 150.0, v * 46.0)) + seed); float full = 1.15 - v * 0.95 - gone * 1.2 + puff * 0.5 - smoothstep(0.4, 0.0, u) * 0.5 - smoothstep(0.08, 0.0, v) * 0.6; a = smoothstep(0.42, 0.62, full * 0.75 + grain * 0.35 - 0.05); c = mix(body1.rgb * 0.80, core.rgb * power, smoothstep(0.45, 1.05, full + puff * 0.35 - 0.2));
	} else {                 // bristles: long thin streaks that break up towards the tail and as the stroke fades
		float hair = noise(vec2(u * 3.0 + seed, v * 24.0)) * 0.6 + noise(vec2(u * 7.0 - seed, v * 60.0)) * 0.4;
		float full = 1.0 - smoothstep(0.0, 0.85, v) * 0.42 - smoothstep(0.55, 0.0, u) * 0.40 - smoothstep(0.93, 1.0, u) * 0.3 - gone * 1.05; float dry = full + hair * 0.55 - 0.42;
		a = smoothstep(0.0, 0.07, dry) * (0.94 - 0.35 * v); c = mix(body * (0.55 + 0.75 * hair), ink.rgb, smoothstep(0.30, 0.0, dry) * 0.85); c = mix(c, core.rgb * power, smoothstep(0.16, 0.02, v) * left); c += spark.rgb * power * smoothstep(0.80, 0.90, noise(vec2(u * 26.0 + seed, v * 9.0))) * (1.0 - v) * left;
	}
	if (a < 0.01) discard;
	ALBEDO = c; ALPHA = a;
}
