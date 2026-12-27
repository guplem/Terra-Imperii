// The ground of the land. `terrain_ditch.gdshader` is the same with holes for the canals. Only the pieces with a canal use it,
// because a hole costs time on each pixel.

#include "common.gdshaderinc"
#include "dug.gdshaderinc"
#include "fords.gdshaderinc"
#include "clay.gdshaderinc"
#include "wet.gdshaderinc"
#include "gifts.gdshaderinc"
#ifdef HAS_DITCHES
#include "res://Water/ditch.gdshaderinc"
#endif

varying vec3 place;
varying float cloud;

// The ground of a wood: moss where it is wet, and old leaves where it is dry.
const vec3 MOSS = vec3(0.31, 0.39, 0.17);
const vec3 LITTER = vec3(0.42, 0.36, 0.21);
const vec3 SAND = vec3(0.92, 0.80, 0.56);
const vec3 WET = vec3(0.68, 0.56, 0.37);
const vec3 BED = vec3(0.53, 0.47, 0.32);

// The middle of the piece and the distance where it gets half the corners. With 0, it never does.
instance uniform vec4 change_at = vec4(0.0);

void vertex() {
	// The camera of the player, also while the light draws the shadow.
	if (change_at.w > 0.0) {
		float change = smoothstep(change_at.w * 0.72, change_at.w * 0.98, distance(change_at.xyz, MAIN_CAM_INV_VIEW_MATRIX[3].xyz));
		VERTEX.y = mix(VERTEX.y, CUSTOM0.w, change);
		NORMAL = normalize(mix(NORMAL, CUSTOM0.xyz, change));
	}
	place = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	cloud = cloud_light(place.xz);
}

void fragment() {
#ifdef HAS_DITCHES
	if (ditch_side(place.xz) < DITCH_CUT) {
		discard;
	}
#endif
	vec4 wide = texture(noise_map, place.zx / 830.0 + 0.4);
	vec4 middle = texture(noise_map, place.xz / 47.0);
	vec4 small = texture(noise_map, place.xz / 11.0);

	// Far away, a small pattern repeats in rows. So only the large shapes stay.
	float far = length(VERTEX);
	float close = 1.0 - smoothstep(350.0, 1100.0, far);
	middle = mix(vec4(0.5), middle, close);
	small = mix(vec4(0.5), small, close);
	float brush = (middle.r - 0.5) * 1.1 + (small.g - 0.5) * 0.45;

	// The borders between two grounds bend, as if a hand painted them.
	vec2 bent = place.xz + (middle.gb - 0.5) * 11.0 + (small.rb - 0.5) * 4.0;
	vec4 ground = texture(ground_map, map_place(bent));
	vec4 kind = texture(kind_map, map_place(bent));
	vec4 shape = texture(shape_map, map_place(place.xz));
	vec2 past = abs(map_place(place.xz) - 0.5);
	float known = 1.0 - smoothstep(0.46, 0.495, max(past.x, past.y));
	ground = mix(vec4(1.0 - smoothstep(1.2, 2.4, place.y), 0.0, 1.0, wide.b), ground, known);
	kind = mix(vec4(0.15, 0.3, 0.5, 0.1), kind, known);
	vec4 wood_here = texture(wood_map, map_place(bent));
	float forest = mix(smoothstep(0.38, 0.68, wide.g + brush * 0.1) * 0.45, wood_at(wood_here), known);
	float verge = verge_at(wood_here) * known;
	float dry_depth = mix(-4.0, shape.r, known);

	vec3 normal = normalize(NORMAL);
	vec3 up = normalize((INV_VIEW_MATRIX * vec4(normal, 0.0)).xyz);
	float steep = 1.0 - up.y;

	// The grass, with its high stands. They have a clear border, but the brush makes it rough.
	float green = ground.a + brush * 0.24;
	float high = smoothstep(0.12, 0.88, kind.g + brush * 0.6);
	vec3 color = grass_color(green, high, middle.b);
	// Dry grass grows in tufts, so it has more dark dabs than a lush meadow.
	float tufts = smoothstep(0.36, 0.74, small.g * 0.35 + small.r * 0.25 + middle.a * 0.4);
	color *= 1.0 - tufts * mix(0.12, 0.06, smoothstep(0.2, 0.7, green)) * close;
	// An open meadow is not one tone: soft parts of it have more sun and more yellow.
	color *= mix(vec3(0.95, 0.96, 0.96), vec3(1.07, 1.05, 0.98), smoothstep(0.32, 0.68, middle.g * 0.6 + wide.b * 0.4));
	color = thirsty(color, place.xz, middle.g, known);
	vec3 soil = in_low_sun(earth_color, 0.5) * (0.93 + small.r * 0.14);
	vec3 thin = mix(dry_color, meadow_color, 0.5) * 0.96;

	// Dry earth looks through the thin grass.
	float bare = smoothstep(0.36, 0.72, kind.r + brush * 0.8);
	color = mix(color, soil, bare * 0.55);
	color = mix(color, mix(LITTER, MOSS, smoothstep(0.28, 0.52, green)), smoothstep(0.12, 0.70, forest + brush * 0.3) * 0.85);

	// Stones on a hill, and the earth of a steep side.
	float cliff = smoothstep(0.075, 0.15, steep + brush * 0.05) * (1.0 - 0.6 * smoothstep(700.0, 1800.0, far));
	color = mix(color, soil, cliff * (0.18 + 0.4 * middle.g));
	float scree = smoothstep(0.38, 0.70, kind.a * 0.62 + small.b * 0.34 + brush * 0.45);
	color = mix(color, rock_color * (0.80 + small.r * 0.28), scree * 0.36);

	// Feet and tools wear the grass beside a building or a road: first it is thin, and then there is only earth.
	float trodden = smoothstep(0.28, 0.62, verge + brush * 0.45);
	color = mix(color, thin, smoothstep(0.08, 0.40, verge + brush * 0.25) * 0.35);
	color = mix(color, soil, trodden * 0.85);

	// The same where many people walk, with a clear path. The sides bend a little.
	float worn = worn_at(place.xz + (middle.gb - 0.5) * 2.0 + (small.rb - 0.5) * 1.6);
	float path = smoothstep(0.23, 0.55, worn + brush * 0.16);
	color = mix(color, thin, smoothstep(0.04, 0.30, worn + brush * 0.06) * 0.5);
	color = mix(color, soil, path * 0.9);

	float stone = smoothstep(0.35, 0.6, ground.g + brush * 0.3);
	float layer = sin((place.y + middle.r * 6.0 + wide.b * 9.0 + small.g * 0.9) * 2.4);
	vec3 rock = mix(rock_color, rock_color * vec3(0.82, 0.78, 0.72), smoothstep(0.0, 0.8, layer) * (0.05 + middle.g * 0.32) * (1.0 - smoothstep(120.0, 380.0, far)) + smoothstep(0.015, 0.11, steep) * 0.25);
	rock *= 0.94 + small.r * 0.18;
	rock = mix(rock, meadow_color * 0.95, smoothstep(0.60, 0.70, middle.b + small.r * 0.2 - steep * 1.6) * 0.5);
	rock = dug_rock(rock, color, place.xz, middle.b, small.r, place.y);
	color = mix(color, rock, stone);
	color = with_clay(color, place.xz, bent, brush, middle.b, small.r, far);

	// The eye finds a valley and a ridge from far.
	color *= mix(1.0, 0.68 + kind.b * 0.58 - kind.b * kind.b * 0.10, 0.6 + 0.4 * smoothstep(60.0, 400.0, far));

	float beach = smoothstep(0.4, 0.6, ground.r + brush * 0.25);
	color = mix(color, SAND * (0.95 + small.r * 0.1), beach * (1.0 - cliff * 0.6));

	// The bank is earth and then wet sand. Under the water, the color goes to the color of the bed.
	float bank = 1.0 - smoothstep(1.2, 5.5, ground.b * 16.0 + brush * 4.0);
	color = mix(color, mix(earth_color, SAND, max(beach, 0.35)), bank * 0.75);
	color = mix(color, mix(BED, WET, beach), smoothstep(-0.16, 0.05, dry_depth + brush * 0.08));
	color = mix(color, vec3(0.20, 0.38, 0.34), smoothstep(0.2, 5.0, dry_depth) * 0.9);
	color = ford_bed(color, place.xz, smoothstep(-0.22, 0.06, dry_depth + brush * 0.10), dry_depth, far);

	float white = snow(up.y, place.y, small.r * 0.25 + middle.b * 0.4 + wide.r * 0.35) * (1.0 - smoothstep(0.35, 0.8, forest) * 0.6);
	white *= 1.0 - path * 0.55;
	// The wet bank melts the snow. The way to the water is soft and bent, but the depth has steps as large as a cell.
	white *= smoothstep(0.6, 3.4, ground.b * 16.0 + brush * 3.0) * (1.0 - smoothstep(-0.25, 0.0, dry_depth));
	color = mix(color, SNOW, white * (1.0 - beach * 0.7));

	color = with_water_help(color, place.xz, (1.0 - stone) * (1.0 - beach) * (1.0 - smoothstep(-0.4, -0.1, dry_depth)) * known);
	color *= 0.955 + 0.09 * smoothstep(0.36, 0.64, small.g * 0.5 + middle.r * 0.5);
	color = with_gifts(color, place.xz, (1.0 - smoothstep(-0.4, -0.1, dry_depth)) * known);

	// Near the camera, each face shows a little, as in cut paper.
	vec3 face = normalize(cross(dFdy(VERTEX), dFdx(VERTEX)));
	face *= dot(face, NORMAL) < 0.0 ? -1.0 : 1.0;
	NORMAL = normalize(mix(normal, face, 0.30 * (1.0 - smoothstep(60.0, 190.0, far))));
	// The bed goes down in one step beside a ford. A low sun would draw a bright line there, across the whole river.
	NORMAL = normalize(mix(NORMAL, normalize((VIEW_MATRIX * vec4(0.0, 1.0, 0.0, 0.0)).xyz), smoothstep(-0.1, 0.25, dry_depth) * 0.9));

	vec3 paint = painted(color);
	ALBEDO = seen(paint);
	ROUGHNESS = 1.0;
	AO = mix(1.0, 0.62, smoothstep(0.2, 0.9, forest));
	AO_LIGHT_AFFECT = 0.25;
	EMISSION = paint * lamp_light(place.xz);
	FOG = haze(place, CAMERA_POSITION_WORLD, mist_at(place, shape * known, 0.0));
}

void light() {
	// The picture of the lamps already gives the light of the lamps.
	if (LIGHT_IS_DIRECTIONAL) {
		// The ground has more contrast than a tree, so that the hills are easy to read from above.
		// A low sun touches flat ground only a little. A person sees it as bright gold, so it gets more light.
		float low = 1.0 - smoothstep(0.12, 0.50, sun_way.y);
		float sun = mix(soft_light(NORMAL, LIGHT), dot(NORMAL, LIGHT) * 1.55 - 0.20 * (1.0 - low), 0.75) * (1.0 + low * 0.8);
		DIFFUSE_LIGHT += max(sun, 0.0) * ATTENUATION * cloud * LIGHT_COLOR / PI;
	}
}
