shader_type spatial;
// One layer of a coat of fur. Several of these stand on top of each other, each with fewer hairs left than the last.
render_mode specular_disabled, cull_back;
global uniform float painted_light;
#include "res://shaders/bend.gdshaderinc"
uniform vec4 colour : source_color = vec4(1.0);
uniform float flash = 0.0; uniform vec3 flash_tint = vec3(1.0); uniform float layer = 0.5; uniform float long = 0.05; uniform float thick = 210.0;
varying vec3 p;
void vertex() {
	vec3 size = vec3(length(MODEL_MATRIX[0].xyz), length(MODEL_MATRIX[1].xyz), length(MODEL_MATRIX[2].xyz)); p = at_rest(VERTEX, size, UV, UV2); bend_limb(VERTEX, NORMAL);
	vec3 n = normalize(NORMAL / size); vec3 down = (vec4(0.0, -1.0, 0.0, 0.0) * MODEL_MATRIX).xyz; VERTEX += (n + normalize(down) * layer * layer * 0.75) * long * layer / size;
}
float hash(vec3 q) { q = fract(q * 0.3183099 + 0.1); q *= 17.0; return fract(q.x * q.y * q.z * (q.x + q.y + q.z)); }
void fragment() {
	// Fine hairs that lie down the body, gathered loosely into locks
	vec3 q = p * vec3(thick, thick * 0.16, thick) + vec3(sin(p.y * 38.0), 0.0, cos(p.y * 31.0)) * 0.9, i = floor(q); float h = hash(i), r = length(fract(q.xz) - 0.5); if (h < layer * 0.86 || r > 0.80 * (1.10 - layer * 0.75)) discard;
	vec3 c = colour.rgb * COLOR.rgb * (0.72 + 0.50 * layer) * (0.94 + 0.12 * hash(i + 3.0)); ALBEDO = mix(c, flash_tint, flash); EMISSION = flash_tint * flash * 0.6; ROUGHNESS = 1.0;
}
void light() { float d = dot(NORMAL, LIGHT), e = pow(1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0), 2.0) * smoothstep(-0.1, 0.5, d); DIFFUSE_LIGHT += smoothstep(-0.35, 1.0, d) * painted_light * ATTENUATION * LIGHT_COLOR / PI; SPECULAR_LIGHT += e * 0.45 * layer * painted_light * ATTENUATION * LIGHT_COLOR / PI; }
