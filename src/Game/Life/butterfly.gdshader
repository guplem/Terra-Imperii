shader_type spatial;
render_mode specular_disabled, cull_disabled;

// A butterfly goes from flower to flower around its home.
#include "res://Land/common.gdshaderinc"

uniform float strength;

varying vec3 place;
varying vec3 tint;

void vertex() {
	vec4 any = INSTANCE_CUSTOM;
	vec3 home = MODEL_MATRIX[3].xyz;
	float time = TIME * 0.5 + any.r * 100.0;
	vec3 at = vec3(sin(time) + 0.5 * sin(time * 2.3), 0.0, cos(time * 0.83) + 0.5 * cos(time * 1.9)) * 1.9;
	vec3 next = vec3(cos(time) + 1.15 * cos(time * 2.3), 0.0, -0.83 * sin(time * 0.83) - 0.95 * sin(time * 1.9));
	at.y = 1.0 + 0.4 * sin(time * 3.1) + 0.12 * sin(TIME * 9.0 + any.g * 30.0);
	float beat = sin(TIME * (15.0 + any.g * 5.0) + any.r * 50.0) * 0.75 + 0.45;
	float reach = abs(VERTEX.x);
	vec3 wing = vec3(sign(VERTEX.x) * reach * cos(beat), reach * sin(beat), VERTEX.z) * (0.60 + any.b * 0.2) * step(any.a, strength);
	vec2 ahead = normalize(next.xz + vec2(0.001));
	wing.xz = vec2(wing.x * -ahead.y - wing.z * ahead.x, wing.x * ahead.x - wing.z * ahead.y);
	VERTEX = at + wing;
	place = home + VERTEX;
	vec3 color = any.b < 0.35 ? vec3(1.0, 0.95, 0.80) : any.b < 0.6 ? vec3(1.0, 0.76, 0.25) : any.b < 0.8 ? vec3(0.55, 0.70, 0.98) : vec3(0.98, 0.52, 0.25);
	tint = COLOR.rgb * color;
	NORMAL = vec3(0.0, 1.0, 0.0);
}

void fragment() {
	if (is_out_of_sight(FRAGCOORD.xy, place.xz)) {
		discard;
	}
	vec3 paint = painted(tint);
	ALBEDO = seen(paint);
	EMISSION = paint * 0.08;
	ROUGHNESS = 1.0;
	FOG = air_at(place, CAMERA_POSITION_WORLD);
}
