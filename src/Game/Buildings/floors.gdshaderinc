// The texture of a floor. The alpha of its color says what it is made of: `art/buildings/kit/mesh.py` and `Masonry.cs`
// have the same numbers. Include it after `painted.gdshaderinc`.

// 1 is a thing with no texture, 0.75 is beaten earth in a room, 0.5 is stone, and 0.25 is earth under the open sky.
const float NO_FLOOR = 0.9;

vec3 floored(vec3 paint, float made, vec2 across, vec2 down) {
	if (made > NO_FLOOR) {
		return paint;
	}
	if (made > 0.4 && made < 0.6) {
		vec4 veins = textureGrad(noise_map, place.xz / 2.1, across / 2.1, down / 2.1);
		vec4 grains = textureGrad(noise_map, place.xz / 0.6, across / 0.6, down / 0.6);
		return paint * (0.86 + 0.16 * veins.g + 0.12 * grains.r);
	}
	if (made < 0.1) {
		return paint;
	}
	vec3 earth = trodden(paint, place.xz, across, down);
	if (made > 0.6) {
		// In a room, people sweep the floor.
		return mix(paint, earth, 0.7);
	}
	// The same snow as on the ground beside it: see `Farms/soil.gdshader`.
	vec4 small = textureGrad(noise_map, place.xz / 7.0, across / 7.0, down / 7.0);
	return mix(earth, painted(SNOW), snow(0.97, place.y, small.b * 0.5 + (1.0 - small.g) * 0.3 + 0.08) * 0.8);
}
