// The look of an animal of `Shape`. The code gives the place and four numbers.
#include "res://Land/common.gdshaderinc"

varying vec3 place;
varying float cloud;

void fragment() {
	if (is_out_of_sight(FRAGCOORD.xy, place.xz)) {
		discard;
	}
	NORMAL = FRONT_FACING ? normalize(NORMAL) : -normalize(NORMAL);
	vec3 paint = painted(clamp(COLOR.rgb, 0.0, 1.0));
	ALBEDO = seen(paint);
	ROUGHNESS = 1.0;
	EMISSION = paint * lamp_light(place.xz) * 0.6;
	FOG = air_at(place, CAMERA_POSITION_WORLD);
}

void light() {
	if (LIGHT_IS_DIRECTIONAL) {
		DIFFUSE_LIGHT += soft_light(NORMAL, LIGHT) * ATTENUATION * cloud * LIGHT_COLOR / PI;
	}
}
