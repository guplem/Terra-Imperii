shader_type canvas_item;

// The cloth of the curtain. It hangs in wide soft folds, and light falls on it from above. The folds move a little while
// the curtain moves.

uniform vec4 cloth : source_color = vec4(0.71, 0.32, 0.18, 1.0);
uniform vec2 size = vec2(1600.0, 900.0);

// How far the curtain has gone, in units of the screen.
uniform float way = 0.0;

float grain(vec2 at) {
	return fract(sin(dot(at, vec2(12.9898, 78.233))) * 43758.5453);
}

void fragment() {
	vec2 at = UV * size;
	float low = UV.y;
	float lean = 14.0 * sin(low * 2.4 + 0.6);
	float across = at.x + lean + way * 0.06;
	float fold = sin(across / 58.0) * 0.6 + sin(across / 23.0 + 1.3) * 0.25 + sin(across / 131.0 + 0.4) * 0.5;

	// Below, the cloth hangs free, so the folds are deeper there.
	float light = 1.0 + fold * mix(0.035, 0.085, low);
	light *= mix(1.04, 0.80, smoothstep(0.0, 1.0, low));

	// The middle is calm and light, because the words stand there.
	vec2 middle = (at - size * 0.5) / size.y;
	light *= mix(1.06, 0.80, smoothstep(0.15, 1.15, length(middle * vec2(0.8, 1.0))));

	// The threads. They also hide the steps between two colors.
	light += (grain(floor(at * 0.5)) - 0.5) * 0.022;
	COLOR = vec4(cloth.rgb * light, 1.0);
}
