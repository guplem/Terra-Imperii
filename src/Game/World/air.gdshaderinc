// The sky, the haze and the lamps, for every shader of the world. DayLight and LampLight set these values.
// They use linear light, not painted (sRGB) colors.

global uniform vec3 sky_top;
global uniform vec3 sky_middle;
global uniform vec3 sky_low;
// The color near the sun at the horizon. The alpha is its strength.
global uniform vec4 sky_glow;
global uniform vec3 sun_way;
// The first distance of the haze, the last one, its strength, and the strength of the mist over low ground.
global uniform vec4 haze_reach;
global uniform float lamps_on;
global uniform float cloud_drift;
// The land from above, for all things that stand on it. LandTextures describes the four values.
global uniform sampler2D shape_map : repeat_disable, filter_linear;
global uniform sampler2D mist_noise : repeat_enable, filter_linear_mipmap;
global uniform float map_origin;
global uniform float map_length;
// The light of the lamps on the ground, from above. The alpha says when a place lights up in the evening.
global uniform sampler2D lamp_map : repeat_disable, filter_linear;
// The corner of the area of the picture, and its length.
global uniform vec4 lamp_area;
// The open rooms with a real light. Each one turns a place of the world into a place in the room, where the walls stand
// at 1 and -1 (`Lamps/RoomLights.cs`).
global uniform mat4 room_1;
global uniform mat4 room_2;
global uniform mat4 room_3;
global uniform mat4 room_4;
global uniform mat4 room_5;
global uniform mat4 room_6;

// What the city sees, from above (`Land/SightView.cs`): seen before and after the last look, and known before and after it.
global uniform sampler2D sight_map : repeat_disable, filter_linear;
// The part of the way between both looks. Below zero, everybody sees all.
global uniform float sight_change;
// The metres of a point of the picture, and its points on each side.
global uniform vec3 sight_grid;

// How well somebody sees a place now, and how well the city knows it, from 0 to 1.
vec2 sight_at(vec2 place) {
	if (sight_change < 0.0) {
		return vec2(1.0);
	}
	vec4 sight = textureLod(sight_map, (place / sight_grid.x + 0.5) / sight_grid.yz, 0.0);
	return mix(sight.rb, sight.ga, sight_change);
}

vec2 map_place(vec2 place) {
	return (place - map_origin) / map_length;
}

// The sky with no clouds. The haze and the water use the same colors, so the horizon has no edge.
vec3 sky_color(vec3 way) {
	float rise = max(way.y, 0.0);
	vec3 color = mix(sky_low, sky_middle, smoothstep(0.0, 0.20, rise));
	color = mix(color, sky_top, smoothstep(0.10, 0.75, rise));
	float side = dot(normalize(way.xz + vec2(0.0001)), normalize(sun_way.xz)) * 0.5 + 0.5;
	float band = 1.0 - smoothstep(0.0, 0.34, rise);
	return mix(color, sky_glow.rgb, clamp(pow(side, 3.5) * sky_glow.a * band * band, 0.0, 1.0));
}

// Lays the fog of war below the air. Land that nobody looks at is pale. Land that nobody knows is empty paper with a soft
// mist, and the ink of the map ends before it. It is no weather: it has no height, and it lies on each thing in the same way.
vec4 veiled(vec4 air, vec2 place, vec2 sight) {
	float unknown = 1.0 - smoothstep(0.12, 0.80, sight.y);
	float pale = 1.0 - smoothstep(0.02, 0.85, sight.x);
	if (pale <= 0.0) {
		return air;
	}
	// The color of the paper has no light of the land, so no hill shows in it.
	float day = dot(sky_low, vec3(0.3, 0.5, 0.2));
	// Paper is warm by day. At night the eye sees less color, and the sky is blue.
	float sun = smoothstep(0.1, 0.55, day);
	vec3 light = mix(vec3(day), sky_low, mix(0.45, 0.12, sun));
	vec2 drift = cloud_drift * vec2(0.0016, 0.0009);
	float fibers = textureLod(mist_noise, place / 23.0, 0.0).g;
	float clouds = textureLod(mist_noise, place / 390.0 + drift, 0.0).r * 0.6 + textureLod(mist_noise, place / 170.0 - drift, 0.0).b * 0.4;
	vec3 paper = vec3(0.80, 0.60, 0.35) * (0.93 + 0.11 * fibers);
	paper = mix(paper, vec3(0.96, 0.82, 0.60), smoothstep(0.30, 0.72, clouds) * 0.6);
	// Near the known land, the paper is a little darker, as at the edge of a wash of ink.
	paper *= mix(vec3(1.0), vec3(0.84, 0.74, 0.58), smoothstep(0.0, 0.32, sight.y));
	paper = mix(vec3(dot(paper, vec3(0.3, 0.5, 0.2))) * vec3(0.90, 0.95, 1.0), paper, 0.6 + 0.4 * sun);
	vec3 memory = vec3(0.60, 0.55, 0.45);
	vec3 color = mix(memory, paper, unknown) * light;
	float amount = mix(pale * 0.52, 1.0, unknown);
	float all = 1.0 - (1.0 - amount) * (1.0 - air.a);
	return vec4(mix(color, air.rgb, air.a / max(all, 0.0001)), all);
}

// The color of the air in front of a place, and how much it covers. `mist` is for the low ground.
vec4 bare_haze(vec3 place, vec3 eye, float mist) {
	vec3 to = place - eye;
	float far = length(to);
	float amount = pow(smoothstep(haze_reach.x, haze_reach.y, far), 0.75) * haze_reach.z;
	float low = mist * haze_reach.w * smoothstep(8.0, 90.0, far);
	vec3 way = vec3(to.x, max(to.y, 0.0) + far * 0.03, to.z) / far;
	vec3 color = sky_color(way);
	return vec4(mix(color, sky_low * 0.9 + 0.06, low * (1.0 - amount)), 1.0 - (1.0 - amount) * (1.0 - low));
}

// The same with the fog of war.
vec4 haze(vec3 place, vec3 eye, float mist) {
	vec4 air = bare_haze(place, eye, mist);
	if (sight_change < 0.0) {
		return air;
	}
	// The border bends, as if a hand painted it.
	vec4 noise = textureLod(mist_noise, place.xz / 53.0, 0.0);
	return veiled(air, place.xz, min(sight_at(place.xz), sight_at(place.xz + (noise.rg - 0.5) * 14.0)));
}

// The same for a plant or a rock. `sight` is the one of its root, so that the border never cuts a crown into two parts.
vec4 haze_of(vec3 place, vec3 eye, float mist, vec2 sight) {
	return veiled(bare_haze(place, eye, mist), place.xz, sight);
}

// The mist lies over the river and flows a little over the land. `shape` is the pixel of shape_map, and `over` the
// height over the ground.
float mist_at(vec3 place, vec4 shape, float over) {
	float drift = textureLod(mist_noise, place.xz / 260.0 + cloud_drift * vec2(0.003, 0.0012), 0.0).g;
	float low = shape.b * (0.55 + 0.9 * drift) + 0.10 * drift;
	return clamp(low, 0.0, 0.92) * exp(-max(over, 0.0) * 0.28);
}

// The haze and the mist in front of any thing. Use this one, so that nothing stands clear in the mist.
vec4 air_at(vec3 place, vec3 eye) {
	vec4 shape = textureLod(shape_map, map_place(place.xz), 0.0);
	return haze(place, eye, mist_at(place, shape, place.y - shape.g - max(shape.r, 0.0)));
}

// For a person and a thing in the hands. The game draws no hidden person, so a person is never pale. A messenger of ours can
// walk over the empty paper.
vec4 person_air_at(vec3 place, vec3 eye) {
	vec4 shape = textureLod(shape_map, map_place(place.xz), 0.0);
	return bare_haze(place, eye, mist_at(place, shape, place.y - shape.g - max(shape.r, 0.0)));
}

// True for a pixel of a thing that only somebody who looks can see, such as an animal. It goes away in a fine pattern.
bool is_out_of_sight(vec2 pixel, vec2 place) {
	return sight_change >= 0.0 && fract(52.9829189 * fract(dot(floor(pixel), vec2(0.06711056, 0.00583715)))) >= smoothstep(0.02, 0.35, sight_at(place).x);
}

// The size of a plant or a rock: nothing stands on the empty paper. It grows when the land comes on the map.
float drawn(vec2 root) {
	return sight_change < 0.0 ? 1.0 : smoothstep(0.62, 0.92, sight_at(root).y);
}

vec3 lamp_light(vec2 place) {
	vec4 lamp = texture(lamp_map, (place - lamp_area.xy) / lamp_area.z);
	// It grows slower than the flame itself, so the light of two lamps has no edge between them.
	float on = smoothstep(lamp.a * 0.5, lamp.a * 0.5 + 0.5, lamps_on);
	float flame = 1.0 + 0.05 * sin(TIME * 9.0 + place.x * 0.3) * sin(TIME * 5.3 + place.y * 0.3);
	// The picture keeps the square root, so that weak light has enough steps.
	return lamp.rgb * lamp.rgb * 4.5 * on * flame;
}

bool is_in(vec2 place, mat4 room) {
	return all(lessThan(abs((room * vec4(place.x, 0.0, place.y, 1.0)).xz), vec2(1.0)));
}

// A room light has no shadow. So it reaches only a thing inside one of the open buildings, and never the street.
float room_light(vec2 place) {
	return is_in(place, room_1) || is_in(place, room_2) || is_in(place, room_3) || is_in(place, room_4) || is_in(place, room_5) || is_in(place, room_6) ? 1.0 : 0.0;
}
