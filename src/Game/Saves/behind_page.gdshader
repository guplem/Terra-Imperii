shader_type canvas_item;

// The city behind a page: soft and a little dark, so the eye rests on the page.
uniform sampler2D world : hint_screen_texture, repeat_disable, filter_linear;
uniform vec4 shade : source_color = vec4(0.1, 0.06, 0.03, 0.42);

const int POINTS = 48;
const float REACH = 0.016;

void fragment() {
	// The points lie on a spiral, so no line of the picture shows two times.
	vec2 size = vec2(SCREEN_PIXEL_SIZE.x / SCREEN_PIXEL_SIZE.y, 1.0) * REACH;
	vec3 soft = vec3(0.0);
	for (int i = 0; i < POINTS; i++) {
		float turn = float(i) * 2.39996;
		soft += texture(world, SCREEN_UV + size * sqrt((float(i) + 0.5) / float(POINTS)) * vec2(cos(turn), sin(turn))).rgb;
	}
	COLOR = vec4(mix(soft / float(POINTS), shade.rgb, shade.a), COLOR.a);
}
