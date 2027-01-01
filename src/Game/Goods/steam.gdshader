shader_type spatial;
render_mode unshaded, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;

// A small puff of steam over a pot. It rises slowly and goes away. INSTANCE_CUSTOM holds its part of the way and a number of the home.
#include "res://World/air.gdshaderinc"

global uniform float night;

varying float power;
varying float turn;

void vertex() {
	float age = fract(TIME * 0.22 + INSTANCE_CUSTOM.r + INSTANCE_CUSTOM.g);
	float any = INSTANCE_CUSTOM.r * 40.0 + INSTANCE_CUSTOM.g * 90.0;
	turn = any + age * 1.2;
	vec3 at = MODEL_MATRIX[3].xyz;
	at.x += sin(any) * 0.1 + sin(any + age * 3.0) * 0.08 * age;
	at.z += cos(any * 1.7) * 0.1 + cos(any * 1.3 + age * 3.0) * 0.08 * age;
	at.y += age * 0.85;
	float far = distance(at, CAMERA_POSITION_WORLD);
	float size = mix(0.16, 0.5, sqrt(age));
	power = smoothstep(0.0, 0.15, age) * pow(1.0 - age, 1.3) * 0.5 * (1.0 - smoothstep(25.0, 40.0, far)) * smoothstep(0.0, 0.3, sight_at(MODEL_MATRIX[3].xz).x);
	vec4 view = VIEW_MATRIX * vec4(at, 1.0);
	view.xy += VERTEX.xy * size;
	POSITION = PROJECTION_MATRIX * view;
}

void fragment() {
	vec2 at = (UV - 0.5) * 2.0;
	float c = cos(turn);
	float s = sin(turn);
	at = vec2(at.x * c - at.y * s, at.x * s + at.y * c);
	float body = max(1.0 - length(at), 0.0) + max(0.55 - length(at - vec2(0.3, 0.12)), 0.0);
	ALBEDO = mix(vec3(0.95, 0.94, 0.92), vec3(0.92, 0.84, 0.76), night);
	ALPHA = smoothstep(0.0, 0.9, body) * power * step(length(at), 1.0);
}
