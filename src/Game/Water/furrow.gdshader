shader_type spatial;
render_mode specular_disabled, depth_draw_never, cull_disabled;

// A thin furrow with water between the rows of a field.
#include "res://Land/common.gdshaderinc"
#include "canal_clock.gdshaderinc"

uniform sampler2D ripple_map : repeat_enable, filter_linear_mipmap;
uniform vec3 river_edge = vec3(0.53, 0.63, 0.49);
uniform vec3 river_deep = vec3(0.14, 0.42, 0.39);

varying vec3 place;
varying float cloud;

const vec3 MUD = vec3(0.30, 0.23, 0.15);

void vertex() {
	place = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	cloud = cloud_light(place.xz);
}

void fragment() {
	// The first UV is the way across, from -1 to 1, and the way from the canal. The second one is the way that is left, and
	// the moment when the water comes to the canal.
	vec4 small = texture(noise_map, place.xz / 2.1);
	float left = UV2.x - max(0.0, (UV2.y + UV.y * 0.45 - canal_now) * 4.0);
	float side = abs(UV.x) + (small.r - 0.5) * 0.5;
	float thin = smoothstep(0.0, 2.6, left);
	float water = (1.0 - smoothstep(0.24, 0.44, side + (1.0 - thin) * 0.44)) * smoothstep(0.1, 0.5, left);
	float wet = (1.0 - smoothstep(0.55, 0.95, side)) * smoothstep(0.0, 0.9, left);
	vec2 waves = texture(ripple_map, vec2(UV.x * 0.1, UV.y / 3.0 - TIME * 0.10)).rg - 0.5;
	vec3 color = mix(river_edge, river_deep, 0.55) * (1.0 + waves.x * 0.5);
	color = mix(color, vec3(dot(color, vec3(0.3, 0.5, 0.2))), winter() * 0.3);
	vec3 paint = painted(mix(MUD, color, water));
	vec3 way = normalize(place - CAMERA_POSITION_WORLD);
	vec3 up = normalize(vec3(waves.x * 0.3, 1.0, waves.y * 0.3));
	vec3 mirror = reflect(way, up);
	mirror.y = abs(mirror.y) + 0.08;
	float share = (0.05 + 0.55 * pow(1.0 - clamp(dot(-way, up), 0.0, 1.0), 4.0)) * water;
	NORMAL = normalize((VIEW_MATRIX * vec4(up, 0.0)).xyz);
	ALBEDO = seen(paint) * (1.0 - share);
	EMISSION = sky_color(normalize(mirror)) * share + paint * lamp_light(place.xz);
	// It begins softly on the water of the canal.
	float begin = smoothstep(0.05, 0.85, UV.y + (small.g - 0.5) * 0.3);
	// From far, a line that is thinner than a pixel would flicker.
	ALPHA = max(water * 0.9, wet * 0.7) * begin * (1.0 - smoothstep(90.0, 180.0, length(VERTEX)));
	ROUGHNESS = 1.0;
	FOG = air_at(place, CAMERA_POSITION_WORLD);
}

void light() {
	DIFFUSE_LIGHT += soft_light(NORMAL, LIGHT) * ATTENUATION * cloud * LIGHT_COLOR / PI;
}
