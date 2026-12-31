shader_type spatial;
render_mode unshaded, cull_front, shadows_disabled;
uniform vec4 line : source_color = vec4(0.10, 0.07, 0.10, 1.0);
uniform float width = 0.022;
void vertex() {
	// Grow in world units, so stretched parts keep an even line.
	vec3 s = vec3(length(MODEL_MATRIX[0].xyz), length(MODEL_MATRIX[1].xyz), length(MODEL_MATRIX[2].xyz));
	VERTEX += normalize(NORMAL / s) / s * width;
}
void fragment() { ALBEDO = line.rgb; }
