shader_type spatial;
render_mode unshaded, cull_disabled, shadows_disabled, blend_mix, depth_draw_never, fog_disabled;
// The trail behind a blade or a fist. u runs from its tail (0) to the limb (1), v from the cutting edge (0) to the hand (1).
// COLOR: r a seed, g the fighter's own texture (in eighths), b strength, a how much is left.
uniform vec4 core : source_color = vec4(1.0);
uniform vec4 body : source_color = vec4(0.62, 0.78, 0.95, 1.0);
uniform vec4 body2 : source_color = vec4(0.62, 0.78, 0.95, 1.0);
uniform vec4 burn : source_color = vec4(0.0);      // a charged attack burns: the colour, and how much of it
uniform float power = 1.5;
float hash(vec2 q) { uvec2 k = uvec2(ivec2(q)) * uvec2(1597334673u, 3812015801u); return float((k.x ^ k.y) * 1597334673u) / 4294967295.0; }
float noise(vec2 x) { x += 64.0; vec2 i = floor(x), f = fract(x); f = f * f * (3.0 - 2.0 * f); return mix(mix(hash(i), hash(i + vec2(1, 0)), f.x), mix(hash(i + vec2(0, 1)), hash(i + vec2(1, 1)), f.x), f.y); }
void fragment() {
	float u = UV.x, v = UV.y, left = COLOR.a, seed = COLOR.r * 31.0; int way = int(COLOR.g * 8.0 + 0.5);
	float along = smoothstep(0.0, 0.55, u) * smoothstep(1.0, 0.965, u), wear = (1.0 - left) * 0.8;
	float lines = noise(vec2(u * 2.2 + seed, v * 15.0)) * 0.65 + noise(vec2(u * 5.0 - seed, v * 34.0)) * 0.35;      // streaks that run with the swing
	float edge = smoothstep(0.0, 0.025, v) * smoothstep(0.15, 0.045, v);
	float sheet = pow(1.0 - v, 1.05) * mix(0.35, 1.0, smoothstep(0.30, 0.68, lines)) * smoothstep(0.0, 0.03, v);
	vec3 tint = mix(body2.rgb, body.rgb, smoothstep(0.25, 0.75, lines));
	if (way == 1) { float drip = noise(vec2(u * 7.0 + seed, v * 2.5)); sheet = (1.0 - smoothstep(0.45, 0.62, v + 0.5 * (drip - 0.5) + wear * 0.6)) * 0.85 * smoothstep(0.0, 0.03, v); }                          // liquid: one smooth skin
	else if (way == 2) { float lick = noise(vec2(u * 7.0 - TIME * 10.0, v * 5.0 + seed)); sheet = smoothstep(0.25, 0.75, 1.15 - v - lick * 0.75); tint = mix(body2.rgb, body.rgb * 1.3, smoothstep(0.35, 0.9, 1.1 - v - lick * 0.4)); }      // fire
	else if (way == 4) { vec2 g = vec2(u * 22.0, v * 7.0); float on = hash(floor(g) + floor(TIME * 14.0) + seed); vec2 q = fract(g); sheet *= step(0.35, on) * step(0.12, q.x) * step(0.16, q.y) * 1.4; }                   // code
	else if (way == 5) { float fold = 0.5 + 0.5 * sin(v * 17.0 + sin(u * 5.0 + seed) * 2.0); sheet = pow(1.0 - v, 0.6) * 0.8 * smoothstep(0.0, 0.03, v); tint = mix(body2.rgb, body.rgb * 1.3, fold); }              // cloth
	else if (way == 6) { float grain = hash(floor(vec2(u * 120.0, v * 30.0)) + 64.0); sheet = smoothstep(0.35, 0.75, (1.0 - v) * 0.8 + 0.35 * lines + 0.25 * (grain - 0.5) - wear * 0.5); }                             // powder
	float a = clamp(edge * 0.95 + sheet * 0.82, 0.0, 1.0) * along * COLOR.b; a *= smoothstep(wear - 0.15, wear + 0.15, lines * 0.7 + 0.3 * u + left * 0.25);
	vec3 c = mix(tint, burn.rgb, burn.a); c = mix(c * 1.15, mix(core.rgb, burn.rgb * 1.5 + 0.3, burn.a * 0.6) * power, edge);
	if (a < 0.01) discard;
	ALBEDO = c; ALPHA = a * smoothstep(0.0, 0.25, left);
}
