// The look of a thing in the hands of a person. A shader that defines FADES is for a thing near the camera.
#include "res://Land/common.gdshaderinc"
#ifdef FADES
#include "res://Land/change.gdshaderinc"
#endif

varying float cloud;
varying vec3 place;
#ifdef FADES
varying flat float gone;
#endif

void vertex() {
#ifdef FADES
	// The same number as in `people.gdshaderinc`, so that the thing goes together with its person.
	gone = (INSTANCE_CUSTOM.w - 0.26) / 0.2;
#endif
	cloud = cloud_light(MODEL_MATRIX[3].xz);
	place = MODEL_MATRIX[3].xyz;
}

void fragment() {
#ifdef FADES
	// The shadow stays whole.
	if (!IN_SHADOW_PASS && grain(FRAGCOORD.xy) < gone) {
		discard;
	}
#endif
	ALBEDO = painted(COLOR.rgb);
	EMISSION = ALBEDO * lamp_light(place.xz) * 0.8;
	FOG = person_air_at(place, CAMERA_POSITION_WORLD);
	ROUGHNESS = 1.0;
}

void light() {
	DIFFUSE_LIGHT += soft_light(NORMAL, LIGHT) * ATTENUATION * (LIGHT_IS_DIRECTIONAL ? cloud : room_light(place.xz)) * LIGHT_COLOR / PI;
}
