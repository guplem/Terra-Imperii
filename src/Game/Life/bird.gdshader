shader_type spatial;
render_mode specular_disabled, cull_disabled;

// A bird. Its numbers: the time of the wings, their strength, how much they are closed, and the legs and the head.
#include "creature.gdshaderinc"

// The place of the shoulder and of the wrist from the middle of the body, and of the hip, in metres.
uniform float shoulder;
uniform float wrist;
uniform vec3 hip;

// Metres that a shadow moves to the sun: see `animal.gdshaderinc`.
uniform float to_sun = 0.0;

// How far the body turns up when the bird stands, in radians.
const float STANDS = 0.42;

// Turns a point or a direction around the axis from side to side. Above zero, the front goes up.
vec3 tip(vec3 point, float angle) {
	return vec3(point.x, point.y * cos(angle) - point.z * sin(angle), point.z * cos(angle) + point.y * sin(angle));
}

void vertex() {
	float beat = INSTANCE_CUSTOM.r;
	float strength = INSTANCE_CUSTOM.g;
	float fold = INSTANCE_CUSTOM.b;
	// From 0 to 1, the legs come out and the tail opens. Below zero, the bird stands and its beak goes to the ground.
	float legs = max(INSTANCE_CUSTOM.a, fold);
	float fan = max(INSTANCE_CUSTOM.a, 0.0) * (1.0 - fold);
	float peck = max(-INSTANCE_CUSTOM.a, 0.0);
	vec3 other = CUSTOM0.xyz;
	vec3 other_normal = CUSTOM1.xyz;
	if (UV.y > 3.5) {
		// Only the head and the neck, which are before the shoulder.
		float bow = -peck * 0.75 * smoothstep(-shoulder * 1.2, -shoulder * 3.0, VERTEX.z);
		VERTEX = tip(VERTEX, bow);
		NORMAL = tip(NORMAL, bow);
	} else if (UV.y > 2.5) {
		VERTEX = mix(VERTEX, other, fan);
	} else if (UV.y > 1.5) {
		VERTEX = mix(VERTEX, other, legs);
		NORMAL = normalize(mix(NORMAL, other_normal, legs));
	} else if (UV.y > 0.5) {
		// The arm goes first, and the hand follows it a little later. On the way up, the hand folds back.
		float arm = 0.12 + (sin(beat) * 0.80 + 0.05) * strength;
		float hand = arm - 0.10 + sin(beat - 0.95) * 0.75 * strength;
		float rise = max(cos(beat), 0.0) * strength;
		float side = sign(VERTEX.x);
		float reach = abs(VERTEX.x) - shoulder;
		float inner = min(reach, wrist);
		float outer = max(reach - wrist, 0.0) * (1.0 - rise * 0.22);
		float angle = reach > wrist ? hand : arm;
		vec3 open = vec3(side * (shoulder + inner * cos(arm) + outer * cos(hand)), VERTEX.y + inner * sin(arm) + outer * sin(hand), VERTEX.z + outer * rise * 0.55);
		vec3 open_normal = vec3(NORMAL.x * cos(angle) - side * NORMAL.y * sin(angle), NORMAL.y * cos(angle) + side * NORMAL.x * sin(angle), NORMAL.z);
		VERTEX = mix(open, other, fold);
		NORMAL = normalize(mix(open_normal, other_normal, fold));
	}
	if (UV.y < 1.5 || UV.y > 2.5) {
		float up = fold * STANDS - peck * 0.72;
		VERTEX = hip + tip(VERTEX - hip, up);
		NORMAL = tip(NORMAL, up);
	}
	if (to_sun > 0.0) {
		VERTEX += transpose(mat3(MODEL_MATRIX)) * INV_VIEW_MATRIX[2].xyz * to_sun;
	}
	place = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	cloud = cloud_light(place.xz);
}
