shader_type spatial;
render_mode specular_disabled, cull_disabled;

// A fish or a dolphin. Its numbers: the time of the tail, the strength of its beats, and how much the body bends.
#include "creature.gdshaderinc"

// The direction of the beats: up for a dolphin and to the side for a fish.
uniform vec3 beats;

void vertex() {
	float behind = max(VERTEX.z + 0.15, 0.0);
	float wave = INSTANCE_CUSTOM.r - VERTEX.z * 5.0;
	VERTEX += beats * sin(wave) * behind * behind * INSTANCE_CUSTOM.g;
	VERTEX.y -= VERTEX.z * VERTEX.z * INSTANCE_CUSTOM.b;
	NORMAL = normalize(NORMAL + vec3(0.0, 0.0, 2.0 * VERTEX.z * INSTANCE_CUSTOM.b * NORMAL.y));
	place = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	cloud = cloud_light(place.xz);
}
