// What the land gives to the building in the hand: blue ground for a well, and green and yellow ground for a wood camp.
// `GiftView.cs` gives these values. A shade of a third is the border of the fair ground, and two thirds the one of the good
// ground.
global uniform sampler2D gift_map : repeat_disable, filter_linear;
// The scale of the picture to the place, and how strong it shows. With 0, nothing is on the ground.
global uniform vec4 gift_place;
global uniform vec4 gift_good : source_color;
global uniform vec4 gift_fair : source_color;

float gift_at(vec2 place) {
	return texture(gift_map, (place + gift_place.z) * gift_place.xy).r;
}

// How far a place is inside of a border, in metres.
float gift_inside(float shade, float border, float slope) {
	return (shade - border) / max(slope, 0.002);
}

// The same moving lines and the same clear border as on the zones of stone, so the player knows them.
vec3 with_gifts(vec3 color, vec2 place, float open) {
	if (gift_place.w <= 0.0) {
		return color;
	}
	float shade = gift_at(place);
	vec2 rise = vec2(gift_at(place + vec2(2.0, 0.0)) - gift_at(place - vec2(2.0, 0.0)), gift_at(place + vec2(0.0, 2.0)) - gift_at(place - vec2(0.0, 2.0)));
	float slope = length(rise) / 4.0;
	float fair = gift_inside(shade, 0.333, slope);
	float good = gift_inside(shade, 0.667, slope);
	// From far, a border of one metre is thinner than a pixel.
	float wide = max(0.7, fwidth(place.x) + fwidth(place.y));
	float in_fair = smoothstep(-0.3, 0.3, fair);
	float in_good = smoothstep(-0.3, 0.3, good);
	float rim = max(in_fair * (1.0 - smoothstep(wide * 0.6, wide * 1.4, fair)) * 0.6, in_good * (1.0 - smoothstep(wide * 0.8, wide * 1.8, good)));
	float lines = smoothstep(0.42, 0.5, abs(fract((place.x + place.y) / 1.4 - TIME * 0.12) - 0.5));
	lines = mix(lines, 0.16, smoothstep(0.35, 0.9, wide / 1.4));
	float weight = in_fair * mix(0.30, 0.42, in_good) + in_fair * lines * mix(0.18, 0.14, in_good) + rim * 0.25;
	// Ground that gives nothing loses its color, or plain green grass would look like the best place.
	vec3 dull = vec3(dot(color, vec3(0.35, 0.5, 0.15))) * vec3(0.92, 0.90, 0.86);
	color = mix(color, dull, 0.55 * gift_place.w * open);
	return mix(color, mix(gift_fair.rgb, gift_good.rgb, in_good), min(weight, 0.9) * gift_place.w * open);
}
