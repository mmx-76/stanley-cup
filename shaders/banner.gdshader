shader_type spatial;
// A long torn banner in the wind, with a cup on it. Our own emblem.
render_mode cull_disabled, diffuse_burley;
uniform vec4 colour : source_color = vec4(0.6, 0.18, 0.2, 1.0);
uniform vec4 gold : source_color = vec4(0.83, 0.62, 0.26, 1.0);
uniform float phase = 0.0;
uniform float flash = 0.0;
float hash(vec2 q) { return fract(sin(dot(q, vec2(127.1, 311.7))) * 43758.5453); }
float noise(vec2 x) { vec2 i = floor(x), f = fract(x); f = f * f * (3.0 - 2.0 * f); return mix(mix(hash(i), hash(i + vec2(1, 0)), f.x), mix(hash(i + vec2(0, 1)), hash(i + vec2(1, 1)), f.x), f.y); }
void vertex() {
	// It hangs from the top and moves more the lower it is
	float d = UV.y, t = TIME * 1.5 + phase; VERTEX.z += d * (0.30 * sin(t + d * 5.0) + 0.10 * sin(t * 1.9 + d * 11.0 + UV.x * 4.0)) + 0.05 * sin(UV.x * 14.0) * (0.3 + d); VERTEX.x += d * d * 0.28 * sin(t * 0.7);
	NORMAL = normalize(vec3(-0.7 * cos(UV.x * 14.0) * (0.3 + d), 0.5 * cos(t + d * 5.0) * d, 1.0));
}
float ring(vec2 p, float r, float w) { return step(abs(length(p) - r), w); }
void fragment() {
	vec2 u = UV; float torn = 0.86 + 0.16 * noise(vec2(u.x * 7.0 + phase, 1.0)) + 0.05 * noise(vec2(u.x * 31.0, phase)) - 0.10 * abs(u.x - 0.5); if (u.y > torn || noise(u * vec2(9.0, 24.0) + phase * 7.0) * u.y > 0.74) discard;
	vec2 p = (u - vec2(0.5, 0.36)) * vec2(1.0, 3.0); float cup = step(abs(p.x), 0.24 - 0.10 * smoothstep(-0.05, 0.16, p.y)) * step(-0.24, p.y) * step(p.y, 0.10); cup = max(cup, step(abs(p.x), 0.035) * step(0.10, p.y) * step(p.y, 0.27)); cup = max(cup, step(abs(p.x), 0.16) * step(0.27, p.y) * step(p.y, 0.33)); cup = max(cup, ring(vec2(abs(p.x) - 0.25, p.y + 0.12), 0.09, 0.022));
	float edge = max(step(abs(abs(u.x - 0.5) - 0.43), 0.018), step(abs(u.y - 0.05), 0.008)); float rays = step(0.62, sin(atan(p.y, p.x) * 12.0) * 0.5 + 0.5) * step(abs(length(p) - 0.45), 0.035); float mark = max(max(cup, edge), rays) * smoothstep(0.10, 0.25, noise(u * vec2(20.0, 60.0)) + 0.1);
	float weave = 0.90 + 0.10 * noise(u * vec2(90.0, 260.0)), stain = 0.72 + 0.4 * noise(u * vec2(3.0, 8.0) + phase); ALBEDO = mix(colour.rgb, gold.rgb, mark) * weave * stain; ROUGHNESS = mix(0.9, 0.55, mark); SPECULAR = 0.25; BACKLIGHT = colour.rgb * 0.35;
}
