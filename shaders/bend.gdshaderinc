// Arms and legs are one skin that hangs from the shoulder or hip. This turns the part below the hinge, spread over a short stretch, so elbows and knees bend smoothly.
instance uniform vec4 bend : instance_index(0) = vec4(0.0, 0.0, 0.0, 1.0);
instance uniform vec2 hinge : instance_index(1) = vec2(-100000.0, 0.1);
vec3 swing(vec4 q, vec3 v) { return v + 2.0 * cross(q.xyz, cross(q.xyz, v) + q.w * v); }
void bend_limb(inout vec3 v, inout vec3 n) {
	if (hinge.x < -9999.0) return;
	float w = 1.0 - smoothstep(hinge.x - hinge.y, hinge.x + hinge.y, v.y), s = length(bend.xyz); if (s < 0.0001 || w <= 0.0) return;
	float half_angle = atan(s, bend.w) * w; vec4 q = vec4(bend.xyz / s * sin(half_angle), cos(half_angle)); vec3 at = vec3(0.0, hinge.x, 0.0);
	// Turning on the inside of the joint keeps the outside of the elbow full
	v = at + swing(q, v - at); n = swing(q, n);
}
// Where the pattern sits: metres on the surface at rest. Tails and other pipes say where they are with their UVs, as they move about.
vec3 at_rest(vec3 v, vec3 size, vec2 a, vec2 b) { return b.x > 0.5 ? vec3(cos(a.x * 6.28318) * b.y, a.y, sin(a.x * 6.28318) * b.y) : v * size; }
