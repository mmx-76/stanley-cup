shader_type spatial;
// The blast when somebody leaves the picture, on flat sheets. kind 0: the beam, 1: the burst where they left, 2: a four-pointed sparkle.
render_mode unshaded, blend_mix, cull_disabled, shadows_disabled, depth_draw_never, fog_disabled;
instance uniform vec4 tint : source_color = vec4(1.0);
instance uniform vec4 state = vec4(0.0);      // age from 0 to 1, a random number, the kind, how long the sheet is against its width

float hash(vec2 p) { uvec2 q = uvec2(ivec2(floor(p)) + 32768) * uvec2(1597334673u, 3812015801u); return float(((q.x ^ q.y) * 1597334673u) >> 8u) / 16777215.0; }
float grain(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(hash(i), hash(i + vec2(1, 0)), f.x), mix(hash(i + vec2(0, 1)), hash(i + vec2(1, 1)), f.x), f.y); }
vec3 turned(vec3 c, float a) { const vec3 k = vec3(0.57735); return c * cos(a) + cross(k, c) * sin(a) + k * dot(k, c) * (1.0 - cos(a)); }

void fragment() {
	float t = state.x, seed = state.y * 40.0; vec2 q = UV * 2.0 - 1.0; vec3 c = tint.rgb, light = mix(c, vec3(1.0), 0.35);
	if (state.z < 0.5) {
		float along = 1.0 - UV.y, x = q.x;
		float reach = smoothstep(0.0, 0.10, t) * 1.25, open = smoothstep(0.0, 0.07, t) * (1.0 - pow(smoothstep(0.30, 1.0, t), 1.5));
		float w = open * (0.80 + 0.16 * along);
		// Streaks: narrow across, very long the other way, racing inwards, each ending at its own length
		float run = along * 1.3 - t * 7.0;
		float fine = grain(vec2(x * 26.0 + seed, run)), broad = grain(vec2(x * 9.0 - seed, run * 0.6 + 7.0)), ragged = grain(vec2(x * 15.0 + seed * 2.0, 3.0));
		float edge = abs(x) / max(0.001, w * (0.72 + 0.34 * ragged));
		float body = smoothstep(1.0, 0.55, edge) * (0.38 + 0.75 * broad * fine + 0.25 * fine);
		float tip = 1.0 - smoothstep(reach - 0.30 - 0.25 * ragged, reach + 0.02, along);
		float core = smoothstep(1.0, 0.0, abs(x + 0.10 * (broad - 0.5)) / max(0.001, w * (0.50 - 0.20 * along))) * (1.0 - 0.45 * smoothstep(0.45, 1.0, along));
		float rim = smoothstep(0.55, 0.9, edge) * smoothstep(1.08, 0.92, edge);
		vec3 col = mix(c, turned(c, 0.9), smoothstep(0.55, 0.8, broad)); col = mix(col, light, fine * 0.28); col *= col * 0.45 + 0.60; col = mix(col, c * 0.9, rim * 0.7);
		ALBEDO = mix(col * 1.25, vec3(1.9), smoothstep(0.15, 0.75, core));
		ALPHA = clamp(max(body, core) * tip, 0.0, 1.0) * (1.0 - smoothstep(0.55, 1.0, t)) * smoothstep(0.0, 0.03, along) * (1.0 - smoothstep(0.62 + 0.25 * ragged, 0.80 + 0.20 * ragged, along));
	} else if (state.z < 1.5) {
		float r = length(q), a = atan(q.y, q.x), open = 1.0 - pow(1.0 - min(1.0, t * 2.2), 3.0);
		float rays = grain(vec2(a * 9.0 + seed, 2.0)) * grain(vec2(a * 23.0 - seed, 5.0));
		float heart = smoothstep(0.42 * open, 0.0, r), spikes = smoothstep(open * (0.35 + 1.1 * rays), 0.0, r) * 0.9, ring = smoothstep(0.07, 0.0, abs(r - open * 0.92)) * 0.55;
		ALBEDO = mix(c * 1.25, vec3(1.9), clamp(heart * 1.6 + spikes * 0.5, 0.0, 1.0)); ALPHA = clamp(heart + spikes + ring * (1.0 - t), 0.0, 1.0) * (1.0 - smoothstep(0.35, 0.95, t)) * smoothstep(1.0, 0.9, r);
	} else {
		float d = sqrt(abs(q.x)) + sqrt(abs(q.y)), glow = pow(max(0.0, 1.0 - length(q) * 1.5), 3.0);
		ALBEDO = mix(light * 1.4, vec3(2.0), smoothstep(0.95, 0.5, d)); ALPHA = clamp(smoothstep(1.0, 0.72, d) + glow * 0.5, 0.0, 1.0) * tint.a;
	}
}
