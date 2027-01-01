shader_type spatial;
// Real surfaces: skin, cloth, leather, steel, wood, stone. One texture from art/textures.py wraps round any shape and says how it dents, how light it is and how rough.
render_mode diffuse_burley, specular_schlick_ggx;
#include "res://shaders/bend.gdshaderinc"
uniform sampler2D surface : filter_linear_mipmap_anisotropic, repeat_enable;     // red and green: slope, blue: light, alpha: roughness
uniform vec4 colour : source_color = vec4(1.0);
uniform vec4 deep : source_color = vec4(0.3, 0.3, 0.3, 1.0);    // what the colour goes to in the dark parts of the texture
uniform vec4 lines : source_color = vec4(0.0);                   // a woven check in this colour, if it has any strength
uniform float check = 9.0;        // checks per metre
uniform vec2 flannel = vec2(0.0); // broad black checks over the colour: how many go round the body, and how many per metre up it
uniform float size = 1.0;         // tiles per metre
uniform float dents = 0.5;
uniform float contrast = 1.0;
uniform float shine = 0.0;        // above 0 smoother, below 0 rougher
uniform float metal = 0.0;
uniform float spark = 0.45;     // how much it mirrors a light: hair and wool hardly do
uniform float under = 0.0;        // light that passes under the surface, for skin
uniform float through = 0.0;      // light from behind, for leaves and canvas
uniform float grime = 0.0;        // large uneven stains
uniform float mud = 0.0;          // dirt that climbs from the ground this many metres
uniform vec4 mud_colour : source_color = vec4(0.16, 0.11, 0.07, 1.0);
uniform bool in_place = false;    // measured in the world, so pieces of scenery side by side don't all look the same
uniform bool by_uv = false;       // measured along the surface, for tiles on a slope and folded cloth
uniform float flash = 0.0; uniform vec3 flash_tint = vec3(1.0);
uniform float rim = 0.0; uniform float glow = 0.0;     // gives off its own light, for screens
uniform vec4 edge : source_color = vec4(0.0);    // a hard light from behind that lifts a fighter off the background
uniform vec4 edge_cool : source_color = vec4(0.55, 0.74, 1.0, 0.0);    // a weaker cool one from the other side
uniform float hue = 0.0;          // turns the colour, for a second player with the same fighter
varying vec3 p; varying vec3 rest; varying float up;
void vertex() {
	vec3 s = vec3(length(MODEL_MATRIX[0].xyz), length(MODEL_MATRIX[1].xyz), length(MODEL_MATRIX[2].xyz));
	p = in_place ? (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz : by_uv ? vec3(UV, 0.0) : at_rest(VERTEX, s, UV, UV2);
	rest = in_place ? (MODEL_MATRIX * vec4(NORMAL / s / s, 0.0)).xyz : by_uv ? vec3(0.0, 0.0, 1.0) : NORMAL / s;
	bend_limb(VERTEX, NORMAL); up = (MODEL_MATRIX * vec4(VERTEX, 1.0)).y;
}
void fragment() {
	vec3 w = pow(abs(normalize(rest)), vec3(6.0)); w /= w.x + w.y + w.z; vec3 q = p * size; vec4 t = vec4(0.0); vec3 slope = vec3(0.0);
	if (w.x > 0.02) { vec4 a = texture(surface, vec2(q.z, -q.y)); vec2 g = a.rg * 2.0 - 1.0; t += a * w.x; slope += vec3(0.0, -g.y, g.x) * w.x; }
	if (w.y > 0.02) { vec4 a = texture(surface, vec2(q.x, q.z)); vec2 g = a.rg * 2.0 - 1.0; t += a * w.y; slope += vec3(g.x, 0.0, g.y) * w.y; }
	if (w.z > 0.02) { vec4 a = texture(surface, vec2(q.x, -q.y)); vec2 g = a.rg * 2.0 - 1.0; t += a * w.z; slope += vec3(g.x, -g.y, 0.0) * w.z; }
	// The dents follow the surface even where an elbow bends it
	vec3 dx = dFdx(VERTEX), dy = dFdy(VERTEX), r1 = cross(dy, NORMAL), r2 = cross(NORMAL, dx); float det = dot(dx, r1);
	NORMAL = normalize(abs(det) * NORMAL - (r1 * dot(slope, dFdx(p)) + r2 * dot(slope, dFdy(p))) * sign(det) * dents * (FRONT_FACING ? 1.0 : -1.0));
	vec3 c = mix(deep.rgb, colour.rgb, clamp(0.72 + (t.b - 0.48) * 2.0 * contrast, 0.0, 1.25));
	if (lines.a > 0.0) {
		vec2 k = (w.x > w.z ? p.zy : p.xy) * check; vec2 e = fwidth(k) + 0.02, a = smoothstep(vec2(0.10) + e, vec2(0.10) - e, abs(fract(k) - 0.5)), b = smoothstep(vec2(0.05) + e, vec2(0.05) - e, abs(fract(k + 0.5) - 0.5));
		c = mix(c, lines.rgb * (0.6 + 0.8 * t.b), lines.a * clamp((a.x + a.y) * 0.55 + (b.x + b.y) * 0.35, 0.0, 1.0));
	}
	if (flannel.x > 0.0) {
		vec2 k = vec2(atan(p.z, p.x) / 6.28318 * flannel.x, p.y * flannel.y), e = min(fwidth(k), vec2(0.2)) + 0.015, a = smoothstep(vec2(0.25) + e, vec2(0.25) - e, abs(fract(k) - 0.5)); float both = a.x * a.y, one = a.x + a.y - 2.0 * both;
		float twill = 0.5 + 0.5 * sin((k.x + k.y) * 75.0) * smoothstep(0.03, 0.01, max(fwidth(k.x) > 0.5 ? 0.0 : fwidth(k.x), fwidth(k.y)));
		c *= 1.0 - one * mix(0.62, 0.80, twill) - both * 0.94;
	}
	if (grime > 0.0) { float g = texture(surface, (p.xy + p.zx * 0.7) * size * 0.13 + 0.37).b; c *= 1.0 - grime * smoothstep(0.35, 0.75, g); }
	vec3 own = COLOR.rgb;
	if (hue != 0.0) { vec3 k = vec3(0.57735); float cs = cos(hue), sn = sin(hue); own = max(own * cs + cross(k, own) * sn + k * dot(k, own) * (1.0 - cs), vec3(0.0)); }
	c *= own; float rough = clamp(t.a - shine, 0.04, 1.0);
	if (mud > 0.0) { float m = smoothstep(mud, 0.0, up + (t.b - 0.5) * mud * 1.4); c = mix(c, mud_colour.rgb * (0.6 + 0.8 * t.b), m * 0.75); rough = mix(rough, 0.95, m); }
	ALBEDO = mix(c, flash_tint, flash); ROUGHNESS = rough; METALLIC = metal; SPECULAR = spark; AO = mix(1.0, clamp(t.b * 2.2, 0.35, 1.0), clamp(contrast, 0.0, 1.0)); AO_LIGHT_AFFECT = 0.25;
	SSS_STRENGTH = under; BACKLIGHT = c * through;
	EMISSION = flash_tint * flash * 0.6 + own * glow + c * pow(1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0), 4.0) * rim;
	if (edge.a > 0.0) { vec3 back = normalize(vec3(-0.55, 0.62, -0.35)); float e = 1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0); EMISSION += edge.rgb * edge.a * smoothstep(0.52, 0.72, e) * smoothstep(0.15, 0.55, dot(NORMAL, back)) * (0.35 + c); EMISSION += edge_cool.rgb * edge_cool.a * smoothstep(0.50, 0.70, e) * smoothstep(0.10, 0.50, dot(NORMAL, normalize(vec3(0.80, 0.40, -0.35)))) * (0.35 + c); }
}
