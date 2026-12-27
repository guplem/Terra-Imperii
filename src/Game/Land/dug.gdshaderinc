// The ground of a zone with a material. Red is how much people dug out of it, and green is how rich it was.
// See `Land/DugView.cs`.
uniform sampler2D dug_map : repeat_disable, filter_linear;
uniform float dug_length = 1.0;

const vec3 CUT = vec3(0.86, 0.80, 0.69);
const vec3 PIT = vec3(0.50, 0.43, 0.35);

// Poor rock has more grass on it. Where people dug, the fresh rock is pale and lies in steps, with a dark foot at each.
vec3 dug_rock(vec3 rock, vec3 grass, vec2 place, float large, float small, float height) {
	vec2 dug = texture(dug_map, (place + 1.0) / dug_length).rg;
	rock = mix(rock, grass, smoothstep(0.42, 0.62, large + small * 0.2 - dug.g * 0.55) * 0.75);
	float open = smoothstep(0.30, 0.75, dug.r * 1.1 + (0.5 - large) * 0.7) * smoothstep(0.0, 0.15, dug.r);
	float rise = height * 0.8 + large * 2.2 + small * 0.12;
	float along = fract(rise);
	// Far away, the steps are thinner than a pixel, so only their mean stays.
	float clear = 1.0 - smoothstep(0.10, 0.35, fwidth(rise));
	float foot = mix(0.22, 1.0 - smoothstep(0.0, 0.45, along) * (1.0 - smoothstep(0.97, 1.0, along)), clear);
	float top = mix(0.97, 0.90 + 0.13 * along, clear);
	return mix(rock, mix(CUT * top * (0.88 + small * 0.24), PIT, foot * 0.5), open * 0.9);
}
