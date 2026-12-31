shader_type spatial;
render_mode unshaded, cull_front, shadows_disabled;
#include "res://shaders/bend.gdshaderinc"
uniform vec4 line : source_color = vec4(0.10, 0.07, 0.10, 1.0);
uniform float width = 0.022;
uniform float wobble = 0.0;    // uneven, like a pen
void vertex() {
	bend_limb(VERTEX, NORMAL);
	// Grow in world units, so stretched parts keep an even line.
	vec3 s = vec3(length(MODEL_MATRIX[0].xyz), length(MODEL_MATRIX[1].xyz), length(MODEL_MATRIX[2].xyz));
	float w = width * (1.0 + wobble * sin(VERTEX.y * s.y * 23.0 + VERTEX.x * s.x * 17.0) * sin(VERTEX.z * s.z * 19.0 + 1.0));
	VERTEX += normalize(NORMAL / s) / s * w;
}
void fragment() { ALBEDO = line.rgb; }
