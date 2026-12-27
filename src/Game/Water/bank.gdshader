shader_type spatial;
render_mode specular_disabled;

#include "res://Land/common.gdshaderinc"
#include "res://Land/wet.gdshaderinc"
#include "canal_clock.gdshaderinc"

// The picture of a button shows a clear summer day at each hour.
uniform bool is_photo = false;

varying vec3 place;
varying float cloud;
varying float dug;
varying float wet;

const vec3 EARTH = vec3(0.62, 0.50, 0.33);
const vec3 DARK = vec3(0.46, 0.36, 0.23);
// These three are from `Land/terrain.gdshaderinc`.
const vec3 SAND = vec3(0.92, 0.80, 0.56);
const vec3 BED = vec3(0.53, 0.47, 0.32);
const vec3 DEEP = vec3(0.20, 0.38, 0.34);
const vec3 MUD = vec3(0.33, 0.29, 0.18);

void vertex() {
	// The custom values: when people were ready here, the way up to the ground, when the water came, and 1 with water.
	dug = is_photo ? 1.0 : dug_at(CUSTOM0.x);
	wet = is_photo ? 1.0 : filled_at(CUSTOM0.z) * CUSTOM0.w;
	VERTEX.y += (CUSTOM0.y + 0.03 * (1.0 - smoothstep(1.0, 1.35, UV.x))) * (1.0 - dug);
	NORMAL = normalize(mix(vec3(0.0, 1.0, 0.0), NORMAL, dug));
	place = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	cloud = cloud_light(place.xz);
}

// The color of the ground beside the canal, as `Land/terrain.gdshaderinc` paints it.
vec3 meadow_at(float far) {
	vec4 middle = texture(noise_map, place.xz / 47.0);
	vec4 wide = texture(noise_map, place.xz / 11.0);
	float brush = (middle.r - 0.5) * 1.1 + (wide.g - 0.5) * 0.45;
	vec2 bent = place.xz + (middle.gb - 0.5) * 11.0 + (wide.rb - 0.5) * 4.0;
	vec4 ground = texture(ground_map, map_place(bent));
	vec4 kind = texture(kind_map, map_place(bent));
	vec3 color = grass_color(ground.a + brush * 0.24, smoothstep(0.12, 0.88, kind.g + brush * 0.6), middle.b);
	float tufts = smoothstep(0.36, 0.74, wide.g * 0.35 + wide.r * 0.25 + middle.a * 0.4);
	color *= 1.0 - tufts * mix(0.12, 0.06, smoothstep(0.2, 0.7, ground.a + brush * 0.24));
	color *= mix(vec3(0.95, 0.96, 0.96), vec3(1.07, 1.05, 0.98), smoothstep(0.32, 0.68, middle.g * 0.6 + texture(noise_map, place.zx / 830.0 + 0.4).b * 0.4));
	color = thirsty(color, place.xz, middle.g, 1.0);
	color *= mix(1.0, 0.68 + kind.b * 0.58 - kind.b * kind.b * 0.10, 0.6 + 0.4 * smoothstep(60.0, 400.0, far));
	// Feet wear the bank as they wear the ground beside it.
	vec3 thin = mix(dry_color, meadow_color, 0.5) * 0.96;
	vec3 soil = in_low_sun(earth_color, 0.5) * (0.93 + wide.r * 0.14);
	float verge = verge_at(texture(wood_map, map_place(bent)));
	color = mix(color, thin, smoothstep(0.08, 0.40, verge + brush * 0.25) * 0.35);
	color = mix(color, soil, smoothstep(0.28, 0.62, verge + brush * 0.45) * 0.85);
	float worn = worn_at(place.xz + (middle.gb - 0.5) * 2.0 + (wide.rb - 0.5) * 1.6);
	color = mix(color, thin, smoothstep(0.04, 0.30, worn + brush * 0.06) * 0.5);
	color = mix(color, soil, smoothstep(0.23, 0.55, worn + brush * 0.16) * 0.9);
	// The bank of the river is earth and sand.
	float beach = smoothstep(0.4, 0.6, ground.r + brush * 0.25);
	color = mix(color, SAND, beach);
	color = mix(color, mix(earth_color, SAND, max(beach, 0.35)), (1.0 - smoothstep(1.2, 5.5, ground.b * 16.0 + brush * 4.0)) * 0.75);
	return color * (0.955 + 0.09 * smoothstep(0.36, 0.64, wide.g * 0.5 + middle.r * 0.5));
}

void fragment() {
	vec4 small = texture(noise_map, place.xz / 7.0);
	vec4 tiny = texture(noise_map, place.xz / 2.1);
	// The first UV is the distance to the middle of the ditch, and the second one the height over the water.
	if (UV.x + (small.r - 0.5) * 0.4 > 1.40) {
		discard;
	}
	vec3 color = mix(EARTH, DARK, smoothstep(0.3, 0.8, tiny.g * 0.6 + small.b * 0.4) * 0.6);
	color = mix(color, MUD, (1.0 - smoothstep(-0.02, 0.14, UV.y + (small.g - 0.5) * 0.12)) * mix(0.25, 1.0, wet) * dug);
	// Grass comes down from the ground to the water, in some places more and in others less. New earth is bare.
	vec3 grass = is_photo ? mix(meadow_color, lush_color, 0.3) * 1.2 : meadow_at(length(VERTEX));
	vec3 fresh = mix(grass, in_low_sun(season_grass(lush_color, small.b), 1.0), 0.25 * wet * (1.0 - smoothstep(0.95, 1.20, UV.x)));
	float low = mix(0.98, is_photo ? 1.0 : 0.76, wet) + (tiny.r - 0.5) * 0.34 + (small.r - 0.5) * 0.30;
	color = mix(color, fresh, smoothstep(low, low + 0.16, UV.x) * mix(smoothstep(1.2, 1.35, UV.x), 1.0, dug));
	color *= mix(0.92 + small.r * 0.16, 1.0, smoothstep(0.95, 1.2, UV.x));
	// Where the bank goes into the river, it has the color of the bed there.
	float in_river = is_photo ? 0.0 : texture(shape_map, map_place(place.xz)).r;
	color = mix(color, mix(BED, DEEP, smoothstep(0.2, 5.0, in_river) * 0.9), smoothstep(-0.12, 0.10, in_river + (tiny.r - 0.5) * 0.1));
	// The edge takes the light of the flat ground beside it, so that nobody sees a border.
	NORMAL = normalize(mix(NORMAL, (VIEW_MATRIX * vec4(0.0, 1.0, 0.0, 0.0)).xyz, smoothstep(0.92, 1.12, UV.x) * 0.9));
	vec3 way = (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz;
	// The top of the bank is soft ground, so the snow lies there as beside it.
	float up = mix(way.y, 1.0, smoothstep(0.85, 1.05, UV.x));
	color = mix(color, SNOW, snow(up, place.y, small.b * 0.7 + small.r * 0.3) * smoothstep(0.02, 0.16, UV.y) * (is_photo ? 0.0 : 0.9));
	vec3 paint = painted(color);
	ALBEDO = is_photo ? paint : seen(paint);
	EMISSION = is_photo ? vec3(0.0) : paint * lamp_light(place.xz);
	FOG = is_photo ? vec4(0.0) : air_at(place, CAMERA_POSITION_WORLD);
	ROUGHNESS = 1.0;
}

void light() {
	// The same light as on the ground beside it: see `Land/terrain.gdshaderinc`.
	float low = is_photo ? 0.0 : 1.0 - smoothstep(0.12, 0.50, sun_way.y);
	float sun = mix(soft_light(NORMAL, LIGHT), dot(NORMAL, LIGHT) * 1.55 - 0.20 * (1.0 - low), 0.75) * (1.0 + low * 0.8);
	DIFFUSE_LIGHT += max(sun, 0.0) * ATTENUATION * cloud * LIGHT_COLOR / PI;
}
