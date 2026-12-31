shader_type canvas_item;
uniform float strength = 0.42;
void fragment() { vec2 q = (UV - vec2(0.5, 0.48)) * vec2(1.0, 0.92); COLOR = vec4(0.02, 0.01, 0.05, smoothstep(0.38, 0.86, length(q)) * strength); }
