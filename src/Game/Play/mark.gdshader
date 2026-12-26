shader_type spatial;
render_mode unshaded, blend_mix, cull_disabled, shadows_disabled, depth_draw_never, fog_disabled;

// A soft ring, or a band when `is_band` is on. UV goes from -1 to 1. The color of the copy gives the color.
uniform bool is_band = false;
instance uniform vec4 tint : source_color = vec4(1.0);
instance uniform float strength = 1.0;
// The color of both edges of a band. With no alpha, the band has no edge.
instance uniform vec4 rim : source_color = vec4(0.0);

// The dark edge keeps a pale mark clear on snow.
const vec3 EDGE = vec3(0.10, 0.06, 0.03);

void fragment() {
	float shape;
	float edge = 0.0;
	if (is_band) {
		float across = abs(UV.x);
		shape = mix(smoothstep(1.0, 0.45, across), smoothstep(1.0, 0.85, across), rim.a) * 0.95;
	} else {
		float far = length(UV);
		float soft = fwidth(far) * 1.2;
		float ring = smoothstep(0.70 - soft, 0.74, far) * (1.0 - smoothstep(0.97, 0.99 + soft, far));
		edge = (1.0 - smoothstep(0.74, 0.78, far)) * smoothstep(0.66, 0.72, far) + smoothstep(0.88 - soft, 0.92, far);
		shape = max(ring, (1.0 - smoothstep(0.2, 0.95, far)) * 0.16);
	}
	ALBEDO = is_band ? mix(tint.rgb, rim.rgb, smoothstep(0.45, 0.6, abs(UV.x)) * rim.a) : mix(COLOR.rgb * tint.rgb, EDGE, edge);
	ALPHA = clamp(shape * COLOR.a * tint.a * strength, 0.0, 1.0);
}
