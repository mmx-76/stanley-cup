shader_type canvas_item;
// The wall behind a fighter on the versus screen: their colour, scraped and stained, darker towards the floor, with slanting light running through it.
uniform vec4 colour : source_color = vec4(0.8, 0.2, 0.2, 1.0);
uniform float clock = 0.0;
uniform float seed = 0.0;
varying vec2 at;
void vertex() { at = VERTEX; }
float hash(vec2 p) { uvec2 q = uvec2(ivec2(floor(p)) + 32768) * uvec2(1597334673u, 3812015801u); return float(((q.x ^ q.y) * 1597334673u) >> 8u) / 16777215.0; }
float n2(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(hash(i), hash(i + vec2(1, 0)), f.x), mix(hash(i + vec2(0, 1)), hash(i + vec2(1, 1)), f.x), f.y); }
float fbm(vec2 p) { float a = 0.0, k = 0.5; for (int i = 0; i < 5; i++) { a += k * n2(p); p = p * 2.03 + 1.7; k *= 0.5; } return a; }
void fragment() {
	vec2 p = at / 1080.0 + seed; float y = at.y / 1080.0;
	vec3 c = colour.rgb; float stain = fbm(p * 3.0), scratch = smoothstep(0.56, 0.72, fbm(vec2(p.x * 3.0 + p.y * 1.2, p.y * 30.0 - p.x * 9.0))), flake = smoothstep(0.50, 0.53, fbm(p * 9.0 + 5.0));
	vec3 deep = c * c * 0.35, w = mix(deep, c * 0.85, smoothstep(0.25, 0.75, stain)); w = mix(w, mix(c, vec3(1.0), 0.18), flake * 0.20); w *= 1.0 - 0.35 * scratch;
	float ray = fract((p.x + p.y * 0.55) * 2.2 - clock * 0.28); w += c * 0.35 * smoothstep(0.0, 0.05, ray) * smoothstep(0.34, 0.10, ray);
	w *= mix(1.15, 0.22, smoothstep(0.25, 1.0, y)); COLOR = vec4(w, 1.0);
}
