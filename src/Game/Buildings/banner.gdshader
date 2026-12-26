shader_type spatial;
render_mode specular_disabled;

#include "res://Buildings/painted.gdshaderinc"

// A cloth on the wall is over a person, where no snow lies.
const float HIGH = 2.0;

void vertex() {
	// UV.x is 0 at the bar and 1 at the free end. The middle of the movement is before the wall, so the cloth never goes in.
	float beat = TIME * 1.3 + MODEL_MATRIX[3].x * 0.9 + MODEL_MATRIX[3].z * 0.6;
	float swing = 0.05 + 0.05 * sin(beat * 0.41) + 0.035 * sin(beat - UV.x * 2.6);
	VERTEX.z += swing * UV.x;
	place = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	over = HIGH;
	cloud = cloud_light(place.xz);
}

void fragment() {
	if (is_hidden(FRAGCOORD.xy)) {
		discard;
	}
	vec3 way = (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz;
	vec3 paint = painted(clamp(COLOR.rgb, 0.0, 1.0));
	ALBEDO = warmed(seen(paint), clamp(dot(NORMAL, VIEW), 0.0, 1.0));
	EMISSION = paint * lamp_on(place, way, over);
	FOG = air_at(place, CAMERA_POSITION_WORLD);
	ROUGHNESS = 1.0;
}

void light() {
	DIFFUSE_LIGHT += soft_light(NORMAL, LIGHT) * ATTENUATION * (LIGHT_IS_DIRECTIONAL ? cloud : room_light(place.xz)) * LIGHT_COLOR / PI;
}
