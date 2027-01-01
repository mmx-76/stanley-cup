shader_type canvas_item;
// The word GO! blown apart: fireballs, tongues of flame, thin streaks and sparks flying out from the middle of it.
uniform float age = 1.0;       // 0 to 1
uniform vec2 centre = vec2(0.5, 0.33);
uniform float aspect = 1.7778;
float hash(float p) { return fract(sin(p * 127.1) * 43758.5453); }
float hash2(vec2 p) { uvec2 q = uvec2(ivec2(floor(p)) + 32768) * uvec2(1597334673u, 3812015801u); return float(((q.x ^ q.y) * 1597334673u) >> 8u) / 16777215.0; }
float n2(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(hash2(i), hash2(i + vec2(1, 0)), f.x), mix(hash2(i + vec2(0, 1)), hash2(i + vec2(1, 1)), f.x), f.y); }
float fbm(vec2 p) { return n2(p) * 0.55 + n2(p * 2.1 + 3.0) * 0.28 + n2(p * 4.3 - 5.0) * 0.17; }
void over(inout vec4 c, vec3 rgb, float a) { c = vec4(mix(c.rgb * c.a, rgb, a) / max(0.0001, c.a + a - c.a * a), c.a + a - c.a * a); }
void fragment() {
	vec2 q = (UV - centre) * vec2(aspect, 1.0); float r = length(q), t = age, fly = 1.0 - pow(1.0 - t, 2.0); vec4 c = vec4(1.0, 0.8, 0.2, 0.0);
	float gone = smoothstep(0.35, 0.95, t);
	over(c, vec3(1.0, 0.86, 0.35), exp(-r * 4.5) * 0.55 * (1.0 - smoothstep(0.0, 0.55, t)));
	for (int i = 0; i < 24; i++) {
		float k = float(i), a = (k + hash(k + 1.0) * 0.9) / 24.0 * TAU; vec2 d = vec2(cos(a), sin(a)), side = vec2(-d.y, d.x);
		float far = 0.34 + 0.95 * hash(k * 3.1 + 2.0); bool tongue = i % 3 == 0;
		vec2 p = q - d * far * fly - vec2((hash(k + 7.0) - 0.5) * 0.35, 0.0) * (1.0 - fly * 0.4) - vec2(0.0, 0.10 * t * t);
		vec2 l = vec2(dot(p, d), dot(p, side)); if (tongue) l.x *= 0.36;      // long flames point outwards
		float size = (tongue ? 0.060 : 0.034 + 0.040 * hash(k + 4.0)) * (1.1 + 0.55 * fly) ; float e = length(l) / size; if (e > 1.6) continue;
		float rough = fbm(l / size * 1.5 + vec2(k * 3.0 - t * 2.0, t * 3.0)), body = 1.25 - e - (0.5 - rough) * 1.5 - gone * 1.5;
		vec3 hot = hash(k + 11.0) > 0.45 ? vec3(1.0, 0.93, 0.18) : vec3(1.0, 0.55, 0.10), cool = hash(k + 11.0) > 0.45 ? vec3(1.0, 0.62, 0.08) : vec3(0.93, 0.13, 0.05);
		vec3 f = mix(cool, hot, smoothstep(0.30, 0.55, body)); f = mix(f, vec3(1.0, 0.99, 0.80), smoothstep(0.85, 1.15, body)); over(c, f, smoothstep(0.12, 0.30, body) * 0.94);
	}
	for (int i = 0; i < 30; i++) {
		float k = float(i) + 40.0, a = (k + hash(k)) / 30.0 * TAU; vec2 d = vec2(cos(a), sin(a)); float s = hash(k * 1.7), head = (0.25 + 1.3 * s) * fly + 0.05, tail = head * (0.45 + 0.35 * t) ;
		float along = dot(q, d), off = abs(dot(q, vec2(-d.y, d.x))); if (along < tail || along > head) continue;
		float u = (along - tail) / (head - tail); over(c, vec3(1.0, 0.99, 0.94), smoothstep(0.0028, 0.0010, off / (0.4 + sin(u * PI))) * sin(u * PI) * (1.0 - gone));
	}
	COLOR = c;
}
