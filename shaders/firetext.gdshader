shader_type canvas_item;
// Fire inside letters. The letters are drawn as usual and only their colour comes from here, so the flames run on through the whole word.
uniform float clock = 0.0;
uniform vec4 box = vec4(0.0, 0.0, 1920.0, 1080.0);     // left, top, width and height of the writing
uniform float pale = 0.0;      // 1: cooler and nearly white at the top, as on the numbers
varying vec2 at;
void vertex() { at = (MODEL_MATRIX * vec4(VERTEX, 0.0, 1.0)).xy; }
float hash(vec2 p) { uvec2 q = uvec2(ivec2(floor(p)) + 32768) * uvec2(1597334673u, 3812015801u); return float(((q.x ^ q.y) * 1597334673u) >> 8u) / 16777215.0; }
float n2(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(hash(i), hash(i + vec2(1, 0)), f.x), mix(hash(i + vec2(0, 1)), hash(i + vec2(1, 1)), f.x), f.y); }
float fire(vec2 p) { float a = 0.0, k = 0.55; for (int i = 0; i < 4; i++) { a += k * n2(p); p = p * 2.07 + vec2(3.1, 1.7); k *= 0.5; } return a; }
void fragment() {
	vec2 q = (at - box.xy) / box.w; float up = 1.0 - q.y;        // measured in heights of the letters
	vec2 p = q * vec2(2.6, 1.9) + vec2(0.0, clock * 1.9); p += 0.9 * vec2(fire(p * 1.3 + 9.0), fire(p * 1.3 - 4.0));
	float heat = fire(p) * 1.5 - 0.26 + (0.42 - up) * 0.55 + 0.20 * (1.0 - pale);
	vec3 red = vec3(0.93, 0.13, 0.02), orange = vec3(1.0, 0.40, 0.03), gold = vec3(1.0, 0.70, 0.08), yellow = vec3(1.0, 0.95, 0.20);
	vec3 c = mix(red, orange, smoothstep(0.38, 0.44, heat)); c = mix(c, gold, smoothstep(0.58, 0.62, heat)); c = mix(c, yellow, smoothstep(0.78, 0.83, heat));
	float cloud = smoothstep(0.50, 0.66, up + 0.28 * (fire(p * 0.8) - 0.5)); vec3 silver = mix(vec3(0.74, 0.74, 0.80), vec3(1.0), smoothstep(0.4, 0.62, fire(p * 1.4)));
	COLOR.rgb = mix(c, silver, cloud * pale);
}
