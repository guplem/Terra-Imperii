shader_type spatial;
render_mode depth_draw_never, cull_back;

#include "res://Land/common.gdshaderinc"
#include "canal_clock.gdshaderinc"

uniform sampler2D ripple_map : repeat_enable, filter_linear_mipmap;

// The picture of a button shows a clear summer day at each hour.
uniform bool is_photo = false;

varying vec3 place;
varying float filled;
varying float depth;
varying float side;
varying float own;

// The colors of the river of the place, so that nobody sees a border at the mouth.
uniform vec3 river_edge = vec3(0.53, 0.63, 0.49);
uniform vec3 river_deep = vec3(0.14, 0.42, 0.39);

void vertex() {
	// The custom values: when the water came here, its depth, the distance to the middle, and 0 where the canal ends in
	// the river. The water rises from the bed.
	filled = is_photo ? 1.0 : filled_at(CUSTOM0.x);
	depth = CUSTOM0.y;
	side = CUSTOM0.z;
	own = is_photo ? 1.0 : CUSTOM0.w;
	VERTEX.y -= 0.34 * (1.0 - filled);
	place = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

vec2 moving(vec2 at, vec2 flow) {
	float time = TIME * 0.45;
	vec2 parts = vec2(fract(time), fract(time + 0.5));
	vec2 first = texture(ripple_map, at / 5.0 - flow * parts.x * 0.22).rg;
	vec2 second = texture(ripple_map, at / 5.0 - flow * parts.y * 0.22 + 0.37).rg;
	return mix(first, second, abs(parts.x * 2.0 - 1.0)) - 0.5;
}

// How much of the water of the canal is left over the river: it goes away in deep water, at the sides and at the end.
float river_share(float deep) {
	float beside = smoothstep(0.35, 0.95, side) * smoothstep(-0.05, 0.12, deep);
	return (1.0 - smoothstep(0.12, 0.55, deep)) * (1.0 - beside) * smoothstep(0.0, 1.0, own);
}

// Calm lines that go down the canal with the water.
float flow_lines(vec2 at, vec2 flow) {
	float time = TIME * 0.22;
	vec2 parts = vec2(fract(time), fract(time + 0.5));
	vec2 sum = vec2(0.0);
	for (int i = -1; i <= 1; i++) {
		vec2 along = at + flow * float(i) * 1.4;
		sum.x += texture(noise_map, (along - flow * parts.x * 2.4) / 6.5).b;
		sum.y += texture(noise_map, (along - flow * parts.y * 2.4) / 6.5 + 0.43).b;
	}
	return mix(sum.x, sum.y, abs(parts.x * 2.0 - 1.0)) / 3.0;
}

void fragment() {
	// In the river, the water of the river takes its place slowly. Its thin water at the bank has holes.
	float river = is_photo ? 0.0 : 1.0 - river_share(texture(shape_map, map_place(place.xz)).r);
	vec2 waves = moving(place.xz, UV) * 0.4;
	vec3 color = mix(river_edge, river_deep, 0.72) * (0.94 + 0.12 * texture(noise_map, place.xz / 9.0).g);
	// The water is pale and clear at the bank, and the lines of the flow show its way.
	color = mix(river_edge * 0.95, color, smoothstep(0.02, 0.26, depth));
	color *= 1.0 + clamp((flow_lines(place.xz, UV) - 0.5) * 1.0, -0.09, 0.13) * (1.0 - smoothstep(60.0, 160.0, length(VERTEX)));
	color = mix(color, vec3(dot(color, vec3(0.3, 0.5, 0.2))), winter() * 0.3);
	color = is_photo ? vec3(0.33, 0.62, 0.64) + waves.x * 0.12 : color;
	vec3 body = painted(color);
	vec3 up = vec3(waves.x, 1.0, waves.y);
	NORMAL = normalize((VIEW_MATRIX * vec4(normalize(up), 0.0)).xyz);
	vec3 way = normalize(place - CAMERA_POSITION_WORLD);
	vec3 surface = normalize(up * vec3(0.55, 1.0, 0.55));
	vec3 mirror = reflect(way, surface);
	mirror.y = abs(mirror.y) + 0.08;
	float share = is_photo ? 0.1 : 0.03 + 0.60 * pow(1.0 - clamp(dot(-way, surface), 0.0, 1.0), 4.0);
	ALBEDO = (is_photo ? body : seen(body)) * (1.0 - share);
	EMISSION = is_photo ? vec3(0.0) : sky_color(normalize(mirror)) * share + body * lamp_light(place.xz);
	ALPHA = 0.86 * smoothstep(-0.01, 0.12, depth) * (1.0 - river) * filled;
	ROUGHNESS = 0.16;
	SPECULAR = 0.38;
	FOG = is_photo ? vec4(0.0) : air_at(place, CAMERA_POSITION_WORLD);
}
