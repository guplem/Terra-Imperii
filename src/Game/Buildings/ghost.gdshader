shader_type spatial;
render_mode specular_disabled, shadows_disabled, depth_draw_always;

#include "res://Land/common.gdshaderinc"

// The building that the pointer holds: see-through, with the color of the answer.
instance uniform vec4 answer : source_color = vec4(0.6, 0.9, 0.5, 1.0);

void fragment() {
	float edge = pow(1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0), 2.0);
	float lines = 0.92 + 0.08 * sin(FRAGCOORD.y * 0.9);
	ALBEDO = mix(painted(COLOR.rgb), answer.rgb, 0.4) * lines;
	EMISSION = answer.rgb * (0.10 + edge * 0.35);
	ALPHA = 0.8 + edge * 0.15;
}
