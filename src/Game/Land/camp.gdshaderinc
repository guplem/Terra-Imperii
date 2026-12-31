// The trees that the woodcutters of the camp in the hand can reach shine, the near ones more. `GiftView.cs` gives these
// values: a square around its door, with its corner and one part of its length, and how strong the trees shine.
global uniform sampler2D camp_map : repeat_disable, filter_linear;
global uniform vec4 camp_place;

float camp_light(vec2 root) {
	if (camp_place.w <= 0.0) {
		return 0.0;
	}
	vec2 at = (root - camp_place.xy) * camp_place.z;
	return any(lessThan(at, vec2(0.0))) || any(greaterThan(at, vec2(1.0))) ? 0.0 : textureLod(camp_map, at, 0.0).r * camp_place.w;
}

// The same for the things that the gatherers of a camp would take. Only a material that draws a source reads it, so no
// other plant of the place shines.
global uniform sampler2D source_map : repeat_disable, filter_nearest;
global uniform vec4 source_place;

float source_light(vec2 root) {
	if (source_place.w <= 0.0) {
		return 0.0;
	}
	vec2 at = (root - source_place.xy) * source_place.z;
	return any(lessThan(at, vec2(0.0))) || any(greaterThan(at, vec2(1.0))) ? 0.0 : textureLod(source_map, at, 0.0).r * source_place.w;
}
