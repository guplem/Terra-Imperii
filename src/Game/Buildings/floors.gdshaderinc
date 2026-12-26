// The texture of a floor. The alpha of its color says what it is made of: `art/buildings/kit/mesh.py` and `Masonry.cs`
// have the same numbers. Include it after `painted.gdshaderinc`.

// 1 is a thing with no texture, 0.75 is beaten earth in a room, 0.5 is stone, and 0.25 is earth under the open sky.
const float NO_FLOOR = 0.9;

// The earth is the same as in `Farms/soil.gdshader`, so a base and the land beside it look like one ground.
vec3 floored(vec3 paint, float made, vec2 across, vec2 down) {
	if (made > NO_FLOOR) {
		return paint;
	}
	vec4 small = textureGrad(noise_map, place.xz / 7.0, across / 7.0, down / 7.0);
	vec4 tiny = textureGrad(noise_map, place.xz / 2.1, across / 2.1, down / 2.1);
	if (made > 0.4 && made < 0.6) {
		vec4 grains = textureGrad(noise_map, place.xz / 0.9, across / 0.9, down / 0.9);
		return paint * (0.86 + 0.16 * tiny.g + 0.12 * grains.r);
	}
	float row = small.g + 0.1;
	float light = smoothstep(0.15, 0.95, row + (tiny.b - 0.5) * 0.5);
	bool is_outside = made < 0.4;
	paint *= mix(is_outside ? vec3(0.49, 0.46, 0.46) : vec3(0.70, 0.67, 0.66), is_outside ? vec3(1.0) : vec3(1.1), light) * (0.86 + small.b * 0.28);
	if (is_outside) {
		paint = mix(paint, painted(SNOW), snow(0.97, place.y, small.b * 0.5 + tiny.r * 0.2 + (1.0 - row) * 0.3) * 0.8);
	}
	return paint;
}
