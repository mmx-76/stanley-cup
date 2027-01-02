shader_type spatial;
// Falling snow. Every flake is one small card that the graphics card moves by itself, so a thousand cost as much as one.
render_mode unshaded, blend_mix, depth_draw_never, cull_disabled, shadows_disabled;
uniform vec4 colour : source_color = vec4(0.92, 0.95, 1.0, 1.0);
uniform vec2 area = vec2(50.0, 24.0);
varying vec2 q; varying float shown;
void vertex() {
	vec3 at = MODEL_MATRIX[3].xyz; float size = length(MODEL_MATRIX[0].xyz), seed = fract(at.x * 7.13 + at.z * 3.71), t = TIME;
	at.x = mod(at.x - t * (0.6 + 0.6 * seed) + 0.5 * sin(t * (0.5 + seed) + seed * 40.0), area.x) - area.x * 0.5; at.y = mod(at.y - t * (0.8 + 1.0 * seed), area.y) - 9.0;
	q = VERTEX.xy; mat3 cam = mat3(INV_VIEW_MATRIX); VERTEX = at + (cam[0] * VERTEX.x + cam[1] * VERTEX.y) * size; MODELVIEW_MATRIX = VIEW_MATRIX; shown = 0.45 + 0.5 * seed;
}
void fragment() { ALBEDO = colour.rgb; ALPHA = smoothstep(1.0, 0.25, length(q)) * shown; }
