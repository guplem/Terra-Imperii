shader_type spatial;
render_mode unshaded, blend_mix, cull_disabled, shadows_disabled, depth_draw_never, fog_disabled;

// A soft dot. The dark edge keeps it clear on snow.
const vec3 EDGE = vec3(0.10, 0.06, 0.03);

void fragment() {
	float far = length(UV - 0.5) * 2.0;
	float soft = fwidth(far) * 1.2;
	ALBEDO = mix(COLOR.rgb, EDGE, smoothstep(0.55, 0.85, far));
	ALPHA = (1.0 - smoothstep(0.72 - soft, 1.0, far)) * COLOR.a;
}
