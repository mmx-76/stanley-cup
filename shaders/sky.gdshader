shader_type sky;
// A painted sky: three bands of colour, a glow where the sun sits, layered cloud and stars. It stands still, so the light it gives is worked out once.
uniform vec3 top : source_color; uniform vec3 middle : source_color; uniform vec3 horizon : source_color; uniform vec3 below : source_color;
uniform vec3 glow : source_color; uniform vec3 glow_dir = vec3(0.3, 0.1, -1.0); uniform float glow_size = 0.35; uniform float disc = 0.0;
uniform vec3 cloud_lit : source_color; uniform vec3 cloud_dark : source_color; uniform float cover = 0.45; uniform float stars = 0.0;
float hash(vec2 q) { return fract(sin(dot(q, vec2(127.1, 311.7))) * 43758.5453); }
float noise(vec2 x) { vec2 i = floor(x), f = fract(x); f = f * f * (3.0 - 2.0 * f); return mix(mix(hash(i), hash(i + vec2(1, 0)), f.x), mix(hash(i + vec2(0, 1)), hash(i + vec2(1, 1)), f.x), f.y); }
float fbm(vec2 x) { float a = 0.5, s = 0.0; for (int i = 0; i < 5; i++) { s += a * noise(x); x = mat2(vec2(1.6, 1.2), vec2(-1.2, 1.6)) * x; a *= 0.5; } return s; }
void sky() {
	vec3 d = EYEDIR; float y = d.y; vec3 g = normalize(glow_dir);
	vec3 c = y < 0.0 ? mix(horizon, below, smoothstep(0.0, 0.35, -y)) : mix(mix(horizon, middle, smoothstep(0.0, 0.20, y)), top, smoothstep(0.16, 0.62, y));
	float near = max(dot(d, g), 0.0);
	c += glow * (pow(near, 2.0 / glow_size) * 0.55 + pow(near, 14.0 / glow_size) * 0.8);
	if (disc > 0.0) c += glow * smoothstep(1.0 - disc * 0.004, 1.0 - disc * 0.0034, near) * 3.0;
	if (stars > 0.0 && y > 0.0) { vec2 q = d.xy / max(0.2, abs(d.z)) * 150.0; vec2 i = floor(q); float r = hash(i); c += vec3(0.85, 0.92, 1.0) * stars * step(0.975, r) * smoothstep(0.26, 0.0, length(fract(q) - 0.5)) * (0.3 + 0.9 * hash(i + 7.0)); }
	if (y > -0.02) {
		vec2 q = vec2(d.x, d.z) / (y + 0.16); float n = fbm(q * vec2(0.9, 1.9) + 3.0), m = fbm(q * vec2(1.1, 2.2) + 3.0 + g.xz * 0.22);
		float a = smoothstep(1.0 - cover, 1.0 - cover + 0.26, n) * smoothstep(-0.02, 0.09, y);
		float lit = clamp((n - m) * 3.2 + 0.45 + near * 0.35, 0.0, 1.0);
		c = mix(c, mix(cloud_dark, cloud_lit, lit) + glow * pow(near, 5.0) * 0.35, a * 0.92);
	}
	COLOR = c;
}
