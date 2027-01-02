shader_type spatial;
// The flame of a rocket: white at the nozzle, orange further out, and torn at the end. The mesh runs from y 0 to y -1.
render_mode unshaded, blend_add, depth_draw_never, cull_disabled, shadows_disabled;
uniform vec3 hot : source_color = vec3(1.0, 0.93, 0.70);
uniform vec3 warm : source_color = vec3(1.0, 0.42, 0.07);
varying vec3 p;
float hash(vec2 q) { q = fract(q * vec2(123.34, 456.21)); q += dot(q, q + 45.32); return fract(q.x * q.y); }
float noise(vec2 q) { vec2 i = floor(q), f = fract(q); f = f * f * (3.0 - 2.0 * f); return mix(mix(hash(i), hash(i + vec2(1, 0)), f.x), mix(hash(i + vec2(0, 1)), hash(i + vec2(1, 1)), f.x), f.y); }
void vertex() { p = VERTEX; float v = -VERTEX.y; VERTEX.xz *= 1.0 + 0.16 * sin(v * 9.0 - TIME * 46.0) * v; }
void fragment() {
	float v = clamp(-p.y, 0.0, 1.0), side = pow(abs(dot(normalize(NORMAL), normalize(VIEW))), 1.3);
	float n = noise(vec2(atan(p.z, p.x) * 2.0, v * 5.0 - TIME * 15.0)) * 0.6 + noise(vec2(p.x * 9.0 + 4.0, v * 11.0 - TIME * 24.0)) * 0.4;
	float a = side * smoothstep(1.0, 0.25, v + (n - 0.5) * 0.9 * v) * smoothstep(0.0, 0.03, v);
	ALBEDO = mix(warm, hot * 1.5, smoothstep(0.55, 0.0, v) * side); ALPHA = clamp(a * 1.25, 0.0, 1.0);
}
