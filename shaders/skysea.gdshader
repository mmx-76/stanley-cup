shader_type spatial;
// The sea from high above: fine waves, darker where it is deep, and a path of sunlight.
render_mode diffuse_burley, specular_schlick_ggx;
varying vec3 w;
float hash(vec2 q) { return fract(sin(dot(q, vec2(127.1, 311.7))) * 43758.5453); }
float noise(vec2 x) { vec2 i = floor(x), f = fract(x); f = f * f * (3.0 - 2.0 * f); return mix(mix(hash(i), hash(i + vec2(1, 0)), f.x), mix(hash(i + vec2(0, 1)), hash(i + vec2(1, 1)), f.x), f.y); }
void vertex() { w = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }
void fragment() {
	float deep = noise(w.xz * 0.012) * 0.6 + noise(w.xz * 0.05) * 0.4, far = smoothstep(150.0, 600.0, -w.z), chop = noise(w.xz * vec2(0.25, 0.9) + vec2(TIME * 0.5, TIME * 0.3)) * 0.6 + noise(w.xz * vec2(0.7, 2.3) - vec2(TIME * 0.4, 0.0)) * 0.4;
	ALBEDO = mix(mix(vec3(0.035, 0.20, 0.33), vec3(0.07, 0.36, 0.44), smoothstep(0.35, 0.7, deep)), vec3(0.20, 0.42, 0.56), far) * (0.82 + 0.36 * chop) + vec3(0.5) * smoothstep(0.80, 0.90, chop) * (1.0 - far); ROUGHNESS = 0.35; SPECULAR = 0.4;
}
