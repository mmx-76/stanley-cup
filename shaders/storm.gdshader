shader_type spatial;
render_mode unshaded, blend_mix, cull_disabled, shadows_disabled, depth_draw_never;
// The dark, coloured gloom that falls behind the fighters in a knockout moment, lighter in the middle
uniform vec4 colour : source_color = vec4(0.25, 0.55, 1.0, 1.0);
uniform float strength = 0.0;
void fragment() {
	float d = length((UV - 0.5) * vec2(90.0, 60.0));
	float glow = exp(-d * d / 14.0);
	ALBEDO = colour.rgb * (0.035 + 0.4 * glow);
	ALPHA = strength * mix(0.93, 0.82, glow);
}
