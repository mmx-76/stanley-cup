shader_type spatial;
// One billow of smoke, dust, steam or flame. It curls and frays as it fades, so a cloud of them never looks like a row of discs.
render_mode unshaded, blend_mix, depth_draw_never, cull_disabled, shadows_disabled;
instance uniform vec4 tint : source_color = vec4(1.0);
instance uniform vec4 state = vec4(0.0);    // age from 0 to 1, a random number, how hot it is
varying vec2 q;
void vertex() {
	float s = length(MODEL_MATRIX[0].xyz), a = state.y * 6.28 + state.x * (state.y - 0.5) * 1.6; q = VERTEX.xy; vec2 v = mat2(vec2(cos(a), sin(a)), vec2(-sin(a), cos(a))) * VERTEX.xy * s;
	MODELVIEW_MATRIX = VIEW_MATRIX * mat4(vec4(1, 0, 0, 0), vec4(0, 1, 0, 0), vec4(0, 0, 1, 0), MODEL_MATRIX[3]); mat3 cam = mat3(INV_VIEW_MATRIX); VERTEX = cam[0] * v.x + cam[1] * v.y; MODELVIEW_NORMAL_MATRIX = mat3(MODELVIEW_MATRIX);
}
float hash(vec2 p) { p = fract(p * vec2(123.34, 456.21)); p += dot(p, p + 45.32); return fract(p.x * p.y); }
float noise(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(hash(i), hash(i + vec2(1, 0)), f.x), mix(hash(i + vec2(0, 1)), hash(i + vec2(1, 1)), f.x), f.y); }
void fragment() {
	vec2 at = q * 1.7 + state.y * 37.0; float n = noise(at) * 0.55 + noise(at * 2.3 + 3.0) * 0.30 + noise(at * 5.1 + 9.0) * 0.15, r = length(q);
	float body = 1.0 - r - (n - 0.42) * 1.3 * -1.0 - state.x * 0.55 - 0.26; float a = smoothstep(0.0, 0.28, body) * smoothstep(1.0, 0.8, r);
	vec3 c = tint.rgb * mix(0.72 + 0.45 * n + 0.12 * q.y, 1.0, state.z); c = mix(c, mix(c, vec3(1.0, 0.93, 0.6), 0.8) * 1.6, state.z * smoothstep(0.25, 0.8, body)); ALBEDO = c; ALPHA = a * tint.a;
}
