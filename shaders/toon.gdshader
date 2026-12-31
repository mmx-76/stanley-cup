shader_type spatial;
render_mode diffuse_toon, specular_disabled;
uniform vec4 colour : source_color = vec4(1.0);
uniform vec4 colour2 : source_color = vec4(1.0);
uniform float check = 0.0;   // squares per metre, 0 for plain, below 0 for stripes
uniform float flash = 0.0;
varying vec3 p;
void vertex() {
	// Measured in metres, so the pattern is the same size on stretched parts
	p = VERTEX * vec3(length(MODEL_MATRIX[0].xyz), length(MODEL_MATRIX[1].xyz), length(MODEL_MATRIX[2].xyz));
}
void fragment() {
	vec3 c = colour.rgb * COLOR.rgb;     // models from Blender carry their own painted colours
	if (check > 0.0) {
		float a = step(0.5, fract(p.y * check)), b = step(0.5, fract((p.x + p.z) * check));
		c = mix(c, colour2.rgb, (a + b) * 0.5);
	}
	if (check < 0.0) c = mix(c, colour2.rgb, step(0.72, fract((p.z + p.x * 0.4) * -check)) * step(0.35, fract((p.z + p.x * 0.4) * -check * 0.25)));    // stripes
	float rim = pow(1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0), 3.0);
	ALBEDO = mix(c, vec3(1.0), flash);
	EMISSION = c * rim * 0.25 + vec3(flash * 0.6);
	ROUGHNESS = 1.0;
}
void light() {
	float d = clamp(dot(NORMAL, LIGHT), 0.0, 1.0);
	float s = smoothstep(0.18, 0.26, d) * 0.65 + smoothstep(0.62, 0.72, d) * 0.35;
	DIFFUSE_LIGHT += s * ATTENUATION * LIGHT_COLOR / PI;
}
