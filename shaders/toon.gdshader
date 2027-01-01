shader_type spatial;
// Every surface in the game. The light is the same for everybody, but each fighter is drawn in a style of their own (see Style in Mats.cs).
render_mode specular_disabled;
#include "res://shaders/bend.gdshaderinc"
uniform vec4 colour : source_color = vec4(1.0);
uniform vec4 colour2 : source_color = vec4(1.0);
uniform float check = 0.0;   // squares per metre, 0 for plain, below 0 for stripes
uniform float flash = 0.0; uniform vec3 flash_tint = vec3(1.0);
uniform float grain = 0.05;  // how mottled and bumpy the surface is
uniform float fine = 7.0;    // size of the grain, in bumps per metre
uniform float gloss = 0.22;
global uniform float painted_light;     // turned down on stages whose light is made for the rebuilt look
uniform float rim = 1.0;     // how much edge light it catches; scenery gets next to none, or flat ground would shine
uniform int style = 0;       // 0 plain, 1 comic, 2 anime, 3 old console, 4 metal and enamel, 5 lifelike, 6 knitted, 7 pen and ink, 8 fur, 9 watercolour, 10 oils, 11 clay, 12 sticker, 13 airbrushed poster, 14 plastic model kit, 15 cheap newsprint, 16 painted wargame miniature, 17 squared paper, 18 brush and ink
uniform float pattern = 1.0; // how strongly the style's own texture shows
uniform float metal = 0.0;
varying vec3 p; varying vec3 mn; varying float lift;
void vertex() {
	// Measured in metres, so the pattern is the same size on stretched parts
	vec3 size = vec3(length(MODEL_MATRIX[0].xyz), length(MODEL_MATRIX[1].xyz), length(MODEL_MATRIX[2].xyz)); p = at_rest(VERTEX, size, UV, UV2); bend_limb(VERTEX, NORMAL); mn = NORMAL / size;
	if (style == 3) { mn = normalize(mn); mn = normalize(round(mn * 1.9) / 1.9 + mn * 0.05); }
}
float hash(vec3 q) { q = fract(q * 0.3183099 + 0.1); q *= 17.0; return fract(q.x * q.y * q.z * (q.x + q.y + q.z)); }
float noise(vec3 x) {
	vec3 i = floor(x), f = fract(x); f = f * f * (3.0 - 2.0 * f);
	return mix(mix(mix(hash(i), hash(i + vec3(1, 0, 0)), f.x), mix(hash(i + vec3(0, 1, 0)), hash(i + vec3(1, 1, 0)), f.x), f.y),
		mix(mix(hash(i + vec3(0, 0, 1)), hash(i + vec3(1, 0, 1)), f.x), mix(hash(i + vec3(0, 1, 1)), hash(i + vec3(1, 1, 1)), f.x), f.y), f.z);
}
float half_bayer(vec2 a) { a = floor(a); return fract(a.x / 2.0 + a.y * a.y * 0.75); }
float bayer(vec2 a) { return half_bayer(0.5 * a) * 0.25 + half_bayer(a); }
void fragment() {
	vec3 c = colour.rgb * COLOR.rgb;     // models from Blender and sculpted shapes carry their own painted colours
	if (check > 0.0) {
		float a = step(0.5, fract(p.y * check)), b = step(0.5, fract((p.x + p.z) * check));
		c = mix(c, colour2.rgb, (a + b) * 0.5);
	}
	if (check < 0.0) c = mix(c, colour2.rgb, step(0.72, fract((p.z + p.x * 0.4) * -check)) * step(0.35, fract((p.z + p.x * 0.4) * -check * 0.25)));    // stripes
	float bump = 0.0, amount = 0.0; ROUGHNESS = 1.0; lift = 0.0;
	if (style == 6) {
		// Rows of V-shaped stitches round the body, and wool that isn't quite even
		float u = atan(p.z, p.x) * 3.1831 * 1.6, h = abs(fract(u) - 0.5), v = fract(p.y * 30.0 + h * 1.1), yarn = sin(3.14159 * v); yarn *= smoothstep(0.0, 0.14, 0.5 - h) * smoothstep(0.0, 0.10, h);
		float fuzz = noise(p * 90.0); bump = mix(fuzz * 0.4, yarn + fuzz * 0.3, pattern); amount = 0.006; c *= mix(0.94 + 0.12 * fuzz, 0.62 + 0.46 * yarn + 0.10 * fuzz, pattern);
	} else if (style == 10) {
		// Brush strokes that follow the form
		float a = noise(p * vec3(7.0, 34.0, 7.0) + noise(p * 6.0) * 3.0), b = noise(p * vec3(26.0, 6.0, 26.0) + 4.0); bump = a * 0.6 + b * 0.4; amount = 0.0065; float warm = noise(p * 5.0 + 11.0) - 0.5;
		c *= 0.86 + 0.28 * bump; c += c * vec3(0.16, 0.02, -0.14) * warm;
	} else if (style == 11) {
		// Thumbed clay: soft dents, large and small
		float dent = noise(p * 8.0), small = noise(p * 21.0); bump = dent * 0.8 + small * 0.2; amount = 0.022; c *= 0.93 + 0.14 * dent; ROUGHNESS = 0.5; SPECULAR = 0.4;
	} else if (style == 9) {
		// Pigment that has pooled and dried
		float a = noise(p * 6.0) * 0.6 + noise(p * 17.0) * 0.4, e = 1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0); c = mix(c, mix(c * c * 1.05, vec3(1.0, 0.97, 0.90), 0.25), smoothstep(0.35, 0.75, a) * 0.5); c *= 1.0 - 0.45 * smoothstep(0.55, 0.85, e); c *= 0.95 + 0.10 * noise(vec3(FRAGCOORD.xy * 0.45, 0.0));
	} else if (style == 8) { float strand = noise(p * vec3(120.0, 26.0, 120.0)); bump = strand; amount = 0.004; c *= 0.55 + 0.45 * strand; }
	else if (style == 4) {
		float scratch = smoothstep(0.80, 0.90, noise(p * vec3(6.0, 70.0, 22.0))) * metal, dirt = smoothstep(0.52, 0.80, noise(p * 5.0) * 0.6 + noise(p * 19.0) * 0.4) * metal; c = mix(c, vec3(0.62, 0.64, 0.66), scratch * 0.45); c = mix(c, vec3(0.13, 0.08, 0.05), dirt * 0.55 * pattern);
		METALLIC = 0.45 * metal * (1.0 - dirt); EMISSION = c * 0.0; ROUGHNESS = mix(mix(0.62, 0.10, pattern), 0.36, metal) + 0.4 * dirt; SPECULAR = mix(0.25, 0.6, max(pattern, metal)); bump = noise(p * 14.0); amount = 0.003 * metal;
	} else if (style == 5) { float a = noise(p * 11.0), weave = sin(p.x * 420.0 + p.z * 420.0) * sin(p.y * 420.0); bump = a; amount = 0.012 * pattern; c *= 0.95 + 0.07 * a + 0.03 * weave * pattern; ROUGHNESS = mix(0.8, 0.42, pattern); SPECULAR = 0.35; }
	else if (style == 12) { float speck = noise(vec3(FRAGCOORD.xy * 0.35, 0.0)); float g = dot(c, vec3(0.3, 0.59, 0.11)); c = max(mix(vec3(g), c, 1.06), vec3(0.0)) * (0.97 + 0.05 * speck); }
	else if (style == 13) { NORMAL = normalize(mix(NORMAL, normalize((VIEW_MATRIX * MODEL_MATRIX * vec4(mn, 0.0)).xyz), 0.6)); c = mix(vec3(dot(c, vec3(0.3, 0.59, 0.11))), c, 1.12) + vec3(0.012, 0.008, 0.0); }
	else if (style == 14) { float worn = smoothstep(0.62, 0.82, noise(p * 26.0) * 0.5 + noise(p * 7.0) * 0.5); c = mix(c, c * 1.5 + 0.05, worn * 0.22 * pattern); ROUGHNESS = 0.34; SPECULAR = 0.55; bump = noise(p * 9.0); amount = 0.002; }
	else if (style == 15) { float g = dot(c, vec3(0.3, 0.59, 0.11)); c = max(mix(vec3(g), c, 1.16), vec3(0.0)) * (0.965 + 0.05 * noise(vec3(FRAGCOORD.xy * 0.5, 0.0))); }
	else if (style == 16) { float brush = noise(p * vec3(16.0, 60.0, 16.0)), high = smoothstep(0.55, 0.90, brush * 0.6 + noise(p * 6.0) * 0.5); c = mix(c, c * 1.30 + 0.012, high * 0.30 * pattern); c *= mix(1.0, 0.72, smoothstep(0.55, 0.80, noise(p * 9.0 + 3.0)) * 0.5 * pattern); bump = brush; amount = 0.004; }
	else if (style == 18) { float wash = noise(p * 5.0) * 0.6 + noise(p * 17.0) * 0.4; c = mix(c, c * mix(0.72, 1.16, wash), 0.75 * pattern); c = mix(c, vec3(0.97, 0.94, 0.88), 0.06); }
	else if (style == 19) { float g = dot(c, vec3(0.3, 0.59, 0.11)); c = mix(vec3(g), c, 1.10); c += vec3(0.000, 0.012, 0.012); }
	else if (style == 17) { c = mix(c, vec3(1.0, 0.99, 0.95), 0.05); }
	else if (style == 3) { NORMAL = normalize((VIEW_MATRIX * MODEL_MATRIX * vec4(mn, 0.0)).xyz); c = floor(sqrt(max(c, vec3(0.0))) * 9.0 + bayer(floor(FRAGCOORD.xy / 2.0)) * 0.9) / 9.0; c *= c; }
	else if (grain > 0.0) {
		bump = noise(p * fine) * 0.55 + noise(p * fine * 2.7 + 5.0) * 0.30 + noise(p * fine * 0.31 + 9.0) * 0.15;
		c *= 1.0 + (bump - 0.5) * grain * 1.2; amount = grain * 0.5 / fine;
	}
	if (amount > 0.0) {
		vec3 dx = dFdx(VERTEX), dy = dFdy(VERTEX), r1 = cross(dy, NORMAL), r2 = cross(NORMAL, dx); float det = dot(dx, r1);
		NORMAL = normalize(abs(det) * NORMAL - (r1 * dFdx(bump) + r2 * dFdy(bump)) * sign(det) * amount);
	}
	float edge = pow(1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0), 3.0);
	ALBEDO = mix(c, flash_tint, flash);
	EMISSION = c * edge * 0.10 * rim + flash_tint * flash * 0.6;
	if (painted_light < 0.9 && rim > 0.5) {     // on the rebuilt stages, a warm and a cool light from behind, so nobody sinks into the dark
		float e = smoothstep(0.50, 0.72, 1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0));
		EMISSION += (0.30 + c) * e * (vec3(1.0, 0.48, 0.16) * smoothstep(0.15, 0.55, dot(NORMAL, vec3(-0.61, 0.69, -0.39))) * 1.3 + vec3(0.27, 0.50, 1.0) * smoothstep(0.10, 0.50, dot(NORMAL, vec3(0.83, 0.42, -0.36)))) * 0.9;
	}
	if (style == 4) EMISSION += c * 0.12 * metal;
	if (style == 2) EMISSION += c * vec3(0.10, 0.12, 0.20);
	if (style == 1) EMISSION += c * 0.07;
	if (style == 7) EMISSION += c * 0.10;
}
void light() {
	float d = dot(NORMAL, LIGHT), s, shine = gloss * 0.55, tight = mix(10.0, 70.0, gloss), glint = 0.65;
	if (style == 1 || style == 2 || style == 3 || style == 10) d += (1.0 - pattern) * 0.26;     // faces keep fewer hard shadows
	if (style == 1) {
		// Flat ink with a band of printed dots between light and shade
		s = smoothstep(0.30, 0.33, d); vec2 q = mat2(vec2(0.707, 0.707), vec2(-0.707, 0.707)) * FRAGCOORD.xy / (VIEWPORT_SIZE.y / 200.0); float r = length(fract(q) - 0.5); s = max(s, smoothstep(0.04, 0.0, r - 0.66 * clamp((d + 0.06) / 0.36, 0.0, 1.0)) * step(-0.06, d)); shine = 0.0; glint = 0.0;
	} else if (style == 2) { s = smoothstep(0.17, 0.20, d) * 0.88 + smoothstep(0.80, 0.82, d) * 0.12; shine = 0.0; glint = 0.0; }
	else if (style == 3) { float k = clamp(d * 0.9 + 0.12, 0.0, 1.0); s = floor(k * 4.0 + bayer(floor(FRAGCOORD.xy / 2.0))) / 4.0; shine = 0.0; glint = 0.4; }
	else if (style == 7) {
		// Shading made of pen strokes, crossed where it is darkest
		float k = clamp(d * 0.8 + 0.25, 0.0, 1.0); vec2 q = FRAGCOORD.xy / (VIEWPORT_SIZE.y / 900.0); float wob = sin(q.x * 0.05 + q.y * 0.03) * 1.2;
		float a = abs(fract((q.x + q.y + wob) / 7.0) - 0.5) * 2.0, b = abs(fract((q.x - q.y + wob) / 7.0) - 0.5) * 2.0; s = 1.0;
		s -= 0.45 * smoothstep(0.10, 0.0, a - (0.44 - k)); s -= 0.35 * smoothstep(0.10, 0.0, b - (0.22 - k)); s *= mix(0.70, 1.0, smoothstep(0.30, 0.42, k)); shine = 0.0; glint = 0.25;
	} else if (style == 9) { float n = noise(p * 9.0) - 0.5; s = 0.30 + 0.70 * smoothstep(-0.05, 0.42, d + n * 0.45); shine = 0.0; glint = 0.35; }
	else if (style == 6 || style == 8) { s = smoothstep(-0.35, 1.0, d); shine = 0.02; glint = style == 6 ? 0.22 : 0.9; }
	else if (style == 4) { s = max(d, 0.0); shine = 1.3; tight = 160.0; glint = 0.9; }
	else if (style == 5) { s = smoothstep(-0.10, 1.0, d); shine = 0.40 * pattern + 0.04; tight = 34.0; }
	else if (style == 12) { s = 0.46 + 0.42 * smoothstep(0.20, 0.24, d + (1.0 - pattern) * 0.2); shine = 0.0; glint = 0.0; s += 0.12 * smoothstep(0.90, 0.92, d); }     // flat print, one soft step of shade and a gloss patch
	else if (style == 13) { float speck = fract(sin(dot(floor(FRAGCOORD.xy / max(1.0, VIEWPORT_SIZE.y / 900.0)), vec2(12.9898, 78.233))) * 43758.5453); s = 0.22 + 0.78 * smoothstep(-0.10, 0.12, d - 0.22 + (speck - 0.5) * 0.62 * mix(0.5, 1.0, pattern) + (1.0 - pattern) * 0.18); shine = 0.0; glint = 0.16; }     // colour sprayed through a stencil: a soft speckled edge between light and shade
	else if (style == 14) { s = smoothstep(-0.12, 0.90, d); shine = 0.38 * pattern + 0.04; tight = 40.0; glint = 0.7; }
	else if (style == 15) { float k = clamp(d * 0.85 + 0.22, 0.0, 1.0), q = fract((FRAGCOORD.y + FRAGCOORD.x * 0.18) / (VIEWPORT_SIZE.y / 190.0)); s = mix(0.52, 1.0, smoothstep(-0.10, 0.10, k * 1.5 - 0.10 - abs(q - 0.5) * 1.5 + (1.0 - pattern) * 0.22)); shine = 0.0; glint = 0.0; }     // shade printed as a screen of lines
	else if (style == 16) { s = 0.12 + 0.88 * smoothstep(-0.05, 0.75, d); shine = 0.05; tight = 14.0; glint = 0.55; }     // bright edges, as if dry-brushed
	else if (style == 18) { float dry = noise(vec3(FRAGCOORD.x + FRAGCOORD.y * 0.35, FRAGCOORD.y * 0.10, 0.0) * 0.16 * 1080.0 / VIEWPORT_SIZE.y); float k = d + (dry - 0.5) * 0.55 * mix(0.35, 1.0, pattern); s = mix(0.34, 0.68, smoothstep(-0.34, -0.24, k)); s = mix(s, 1.0, smoothstep(0.04, 0.13, k)); shine = 0.0; glint = 0.25; }     // two washes with a dry-brushed edge
	else if (style == 19) { float grit = fract(sin(dot(floor(FRAGCOORD.xy / max(1.0, VIEWPORT_SIZE.y / 720.0)), vec2(12.9898, 78.233))) * 43758.5453); s = mix(0.20, 0.62, smoothstep(-0.02, 0.05, d + (1.0 - pattern) * 0.16 + (grit - 0.5) * 0.10)); s = mix(s, 1.0, smoothstep(0.30, 0.34, d + (1.0 - pattern) * 0.10)); shine = 0.0; glint = 0.80; }     // night streets: two hard steps of shade, a gritty edge and a cold bright rim
	else if (style == 17) { vec2 q = abs(fract(FRAGCOORD.xy / (VIEWPORT_SIZE.y / 130.0)) - 0.5); float line = smoothstep(0.36, 0.44, max(q.x, q.y)); float k = smoothstep(0.02, 0.10, d + (1.0 - pattern) * 0.20); s = mix(mix(0.66, mix(0.60, 0.36, pattern), line), 0.98, k); shine = 0.0; glint = 0.12; }     // shade filled in with a grid
	else if (style == 11) { s = smoothstep(-0.18, 0.95, d); shine = 0.30; tight = 22.0; }
	else s = mix(smoothstep(-0.12, 0.95, d), smoothstep(0.08, 0.24, d) * 0.85, 0.38);
	DIFFUSE_LIGHT += s * painted_light * ATTENUATION * LIGHT_COLOR / PI;
	float h = max(dot(NORMAL, normalize(LIGHT + VIEW)), 0.0), edge = pow(1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0), 2.5) * smoothstep(0.0, 0.5, d);
	if (style == 2) edge = smoothstep(0.22, 0.27, edge) * 1.1;
	if (style == 2) glint = 0.45;
	SPECULAR_LIGHT += (pow(h, tight) * shine * step(0.0, d) + edge * glint * rim) * painted_light * ATTENUATION * LIGHT_COLOR / PI;
}
