shader_type spatial;
render_mode cull_disabled, depth_draw_opaque, diffuse_burley, specular_disabled;
uniform sampler2D locks : source_color, filter_linear_mipmap_anisotropic, repeat_disable;
varying vec3 grow;
void fragment() {
	vec4 t = texture(locks, UV); ALBEDO = COLOR.rgb * vec3(pow(dot(t.rgb, vec3(0.333)), 1.08)) * 1.55; ROUGHNESS = 0.6;
	ALPHA = clamp((t.a - 0.30) / max(fwidth(t.a), 0.0001) + 0.5, 0.0, 1.0); ALPHA_SCISSOR_THRESHOLD = 0.45; ALPHA_ANTIALIASING_EDGE = 0.25; ALPHA_TEXTURE_COORDINATE = UV * vec2(textureSize(locks, 0));
	if (!FRONT_FACING) NORMAL = -NORMAL; BACKLIGHT = ALBEDO * 0.35; 
	grow = normalize(BINORMAL);
}
void light() {
	// Two soft highlights that run across the strands, as on real hair
	vec3 s = normalize(grow); vec3 h = normalize(LIGHT + VIEW); float nl = clamp(dot(NORMAL, LIGHT) * 0.7 + 0.3, 0.0, 1.0);
	DIFFUSE_LIGHT += LIGHT_COLOR * ATTENUATION * nl / PI;
	float a = dot(normalize(s + NORMAL * 0.10), h); float b = dot(normalize(s - NORMAL * 0.12), h); float sa = pow(max(0.0, sqrt(1.0 - a * a)), 90.0); float sb = pow(max(0.0, sqrt(1.0 - b * b)), 22.0);
	SPECULAR_LIGHT += LIGHT_COLOR * ATTENUATION * nl * ALBEDO * (sa * 0.22 + sb * 0.20);
}
