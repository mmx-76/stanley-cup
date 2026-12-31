shader_type spatial;
// A shaft of light on a flat sheet: bright at the lamp, gone by the far end, soft at the sides.
render_mode unshaded, blend_add, cull_disabled, shadows_disabled, depth_draw_never, fog_disabled;
uniform vec4 colour : source_color = vec4(1.0);
uniform float spread = 0.25;   // how wide it is at the lamp, against the far end
void fragment() {
	float across = abs(UV.x - 0.5) * 2.0 / mix(spread, 1.0, UV.y);
	ALBEDO = colour.rgb; ALPHA = colour.a * pow(clamp(1.0 - across, 0.0, 1.0), 1.4) * pow(clamp(1.0 - UV.y, 0.0, 1.0), 1.3) * smoothstep(0.0, 0.04, UV.y);
}
