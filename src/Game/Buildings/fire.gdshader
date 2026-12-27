shader_type spatial;
render_mode unshaded, shadows_disabled;

// The flames of a fire. They give light, so they stay bright at night, and they lick a little.
#include "res://Buildings/painted.gdshaderinc"

void vertex() {
	place = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	over = place.y - MODEL_MATRIX[3].y;
	float time = TIME * 4.0 + MODEL_MATRIX[3].x * 1.7 + MODEL_MATRIX[3].z * 2.3;
	// Each flame is some triangles, so a soft wave through the place bends it as one piece.
	VERTEX.xz += vec2(sin(time + VERTEX.y * 14.0), cos(time * 0.8 + VERTEX.y * 11.0)) * 0.012;
	cloud = 0.94 + 0.06 * sin(time * 0.9) * sin(time * 1.7);
}

void fragment() {
	if (is_hidden(FRAGCOORD.xy)) {
		discard;
	}
	vec3 paint = painted(clamp(COLOR.rgb, 0.0, 1.0));
	ALBEDO = (paint * 1.5 + vec3(0.35, 0.10, 0.0)) * cloud;
	FOG = air_at(place, CAMERA_POSITION_WORLD);
}
