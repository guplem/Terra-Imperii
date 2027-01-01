// The low places of the river. The ground shows its stones there, and the water over them is thin and clear. Include it
// after `common.gdshaderinc`.

// The first color is 1 in a ford, and the second one is 1 where clay or ore lies, and the third one where ore lies. See `LandTextures.FordBed`.
uniform sampler2D ford_map : repeat_disable, filter_linear;

// The stones are wet, so they are darker than those on a road.
const vec3 GRAVEL = vec3(0.62, 0.55, 0.39);
const vec3 COBBLE = vec3(0.76, 0.72, 0.59);
const vec3 COBBLE_DARK = vec3(0.43, 0.43, 0.36);
const vec3 CLEAR_WATER = vec3(0.33, 0.58, 0.52);

// The edge bends, so that no straight line goes over the river.
float ford_at(vec2 place) {
	float ford = texture(ford_map, map_place(place)).r;
	if (ford <= 0.0) {
		return 0.0;
	}
	vec4 bend = texture(noise_map, place / 13.0);
	return smoothstep(0.20, 0.72, ford + (bend.r + bend.g - 1.0) * 0.9 * (1.0 - ford * 0.6) * smoothstep(0.0, 0.25, ford));
}

vec2 any_two(vec2 cell) {
	return fract(sin(vec2(dot(cell, vec2(127.1, 311.7)), dot(cell, vec2(269.5, 183.3)))) * 43758.5453);
}

// Round stones in gravel. X is the share of the stone at this place, and Y is any number for each stone.
vec2 cobbles(vec2 at) {
	vec2 cell = floor(at);
	vec2 best = vec2(9.0, 0.0);
	for (int i = 0; i < 9; i++) {
		vec2 other = cell + vec2(float(i % 3) - 1.0, float(i / 3) - 1.0);
		vec2 any = any_two(other);
		float size = 0.26 + 0.24 * any.y;
		float away = length((at - other - 0.25 - any * 0.5) * vec2(1.0, 0.8 + any.x * 0.4)) / size;
		best = away < best.x ? vec2(away, any.x) : best;
	}
	return vec2(1.0 - smoothstep(0.80, 1.0, best.x), best.y);
}

// The light of the sun goes through the small waves, and draws thin moving lines on the bed.
float light_lines(vec2 place) {
	float one = texture(noise_map, place / 5.2 + TIME * vec2(0.021, 0.013)).b;
	float other = texture(noise_map, place / 6.1 - TIME * vec2(0.016, 0.024) + 0.37).b;
	return pow(1.0 - min(abs(one - other) * 4.0, 1.0), 4.0);
}

// `wet` is 1 under the water and 0 on dry ground. Stones that are smaller than some pixels become their mean color. The
// bed itself takes the color of the water over it, so that only the bed shows the shadow of a person.
vec3 ford_bed(vec3 color, vec2 place, float wet, float depth, float far) {
	float ford = ford_at(place) * wet * (1.0 - smoothstep(0.5, 1.3, depth));
	if (ford <= 0.0) {
		return color;
	}
	vec3 bed = mix(GRAVEL, COBBLE, 0.3);
	float near = 1.0 - smoothstep(45.0, 130.0, far);
	float water = smoothstep(0.02, 0.42, depth);
	if (near > 0.0) {
		vec2 large = cobbles(place / 0.78);
		vec2 small = cobbles(place / 0.36 + 7.3);
		vec3 stones = mix(GRAVEL, mix(COBBLE_DARK, COBBLE, small.y), small.x * 0.5);
		stones = mix(stones, mix(COBBLE_DARK, COBBLE, 0.15 + large.y * 0.75), large.x * 0.85);
		stones *= 1.0 + 0.17 * light_lines(place) * water;
		bed = mix(bed, stones, near);
	}
	bed = mix(bed, CLEAR_WATER, 0.12 + 0.36 * water);
	return mix(color, bed, ford * 0.95);
}

// Small white waves run over the stones in lines along the river, with clear water between them.
float ford_foam(float foam, float ford, vec2 waves) {
	float broken = smoothstep(0.15, 0.24, length(waves) * 0.75) * 0.30;
	return mix(foam, broken, ford);
}

// A person must see the bed and the legs. The thin water takes little light itself, so it also shows no second shadow
// on top of the one on the bed.
float ford_clear(float alpha, float ford, float foam, float share, float depth) {
	float clear = max(max(0.14 + depth * 0.42, foam), min(share * 1.6, 0.75)) * smoothstep(0.0, 0.05, depth);
	return mix(alpha, min(alpha, clear), ford * (1.0 - smoothstep(0.5, 1.2, depth)));
}
