shader_type spatial;
// One layer of a coat of fur: thick soft locks, wide at the skin and narrowing to a point, lying over each other down the body. Several layers stand on top of each other.
render_mode specular_disabled, cull_back;
global uniform float painted_light;
#include "res://shaders/bend.gdshaderinc"
uniform vec4 colour : source_color = vec4(1.0);
uniform float flash = 0.0; uniform vec3 flash_tint = vec3(1.0); uniform float layer = 0.5; uniform float long = 0.05;
uniform float locks = 26.0;      // locks per metre, side by side
varying vec3 p; varying vec3 rest;
void vertex() {
	vec3 size = vec3(length(MODEL_MATRIX[0].xyz), length(MODEL_MATRIX[1].xyz), length(MODEL_MATRIX[2].xyz)); p = at_rest(VERTEX, size, UV, UV2); rest = NORMAL / size; bend_limb(VERTEX, NORMAL);
	vec3 n = normalize(NORMAL / size); vec3 down = (vec4(0.0, -1.0, 0.0, 0.0) * MODEL_MATRIX).xyz; VERTEX += (n * (1.0 - 0.30 * layer) + normalize(down) * layer * layer * 0.95) * long * layer / size;
}
vec3 hash3(vec3 q) { q = vec3(dot(q, vec3(127.1, 311.7, 74.7)), dot(q, vec3(269.5, 183.3, 246.1)), dot(q, vec3(113.5, 271.9, 124.6))); return fract(sin(q) * 43758.5453); }
void fragment() {
	// The nearest lock: cells longer than they are wide, each leaning its own way
	vec3 wave = vec3(sin(p.y * 21.0 + p.z * 17.0), sin(p.x * 23.0 + p.z * 19.0), sin(p.y * 18.0 - p.x * 22.0)), q = (p + wave * 0.014) * vec3(locks, locks * 0.20, locks), b = floor(q - 0.5); float near = 9.0; vec3 mine = vec3(0.0), off = vec3(0.0);
	for (int i = 0; i < 8; i++) { vec3 c = b + vec3(float(i & 1), float((i >> 1) & 1), float(i >> 2)), h = hash3(c); vec3 d = q - c - 0.05 - 0.90 * h;  float l = dot(d, d); if (l < near) { near = l; mine = h; off = d; } }
	float across = sqrt(near), tall = 0.72 + 0.28 * mine.x, at = layer / tall;
	// Fine hairs only fray the edge of a lock, they never cover it in wire
	vec3 flat_way = vec3(rest.z, 0.0, -rest.x); float side = dot(off, flat_way / max(length(flat_way), 0.001)), hair = (sin(side * 31.0 + mine.y * 40.0 + off.y * 2.0) + sin(side * 53.0 + mine.x * 30.0 - off.y * 3.0)) * 0.25 + 0.5; if (at > 1.0 || across > 1.02 * pow(1.0 - at, 0.55) + 0.07 * (hair - 0.5)) discard;
	// Coloured by how high the lock stands here, not by the layer, so the layers never show as steps
	float high = 1.0 - pow(min(across / 1.02, 1.0), 1.82); float ridge = 1.0 - smoothstep(0.0, 0.85, across); float fine = 1.0 - smoothstep(0.15, 0.6, fwidth(side) * 7.0);
	vec3 c = colour.rgb * COLOR.rgb * (0.66 + 1.05 * high) * (0.84 + 0.42 * ridge) * (0.82 + 0.36 * mine.z) * mix(1.0, 0.74 + 0.52 * hair, fine);
	// Every lock is rounded, so the light turns over it
	NORMAL = normalize(NORMAL + normalize((VIEW_MATRIX * MODEL_MATRIX * vec4(off.x, off.y * 0.3, off.z, 0.0)).xyz + 1e-4) * across * 0.45);
	ALBEDO = mix(c, flash_tint, flash); EMISSION = flash_tint * flash * 0.6; ROUGHNESS = 1.0;
}
void light() {
	// Matte: the light wraps round softly, with a breath of sheen on the tips at the very edge
	float d = dot(NORMAL, LIGHT), e = pow(1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0), 3.0) * smoothstep(0.0, 0.6, d); float soft = smoothstep(-0.45, 1.0, d);
	DIFFUSE_LIGHT += soft * painted_light * ATTENUATION * LIGHT_COLOR / PI; SPECULAR_LIGHT += e * 0.16 * layer * painted_light * ATTENUATION * LIGHT_COLOR / PI;
}
