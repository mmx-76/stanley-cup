shader_type spatial;
// The wall behind the winner: slow rays of light, with printed dots fading up from the floor.
render_mode unshaded, shadows_disabled, fog_disabled, cull_disabled;
uniform vec4 dark : source_color = vec4(0.1, 0.05, 0.2, 1.0);
uniform vec4 light : source_color = vec4(0.5, 0.2, 0.6, 1.0);
uniform float clock = 0.0;
void fragment() {
	vec2 p = (UV - vec2(0.5, 0.60)) * vec2(2.0, 1.0);
	float r = length(p), a = atan(p.y, p.x);
	float ray = abs(fract(a * 18.0 / TAU + clock * 0.03) - 0.5) * 2.0;
	float soft = clamp(fwidth(a) * 6.0, 0.02, 0.5);
	float band = smoothstep(0.5 - soft, 0.5 + soft, ray);
	vec3 c = mix(dark.rgb, light.rgb, band * 0.55 + 0.45 * exp(-r * 5.0));
	vec2 cell = fract(UV * vec2(150.0, 75.0)) - 0.5;
	float dots = smoothstep(0.02, -0.02, length(cell) - 0.46 * smoothstep(0.30, 0.75, UV.y));
	c = mix(c, dark.rgb * 0.45, dots * 0.7);
	ALBEDO = c * mix(1.0, 0.45, smoothstep(0.25, 0.75, r));
}
