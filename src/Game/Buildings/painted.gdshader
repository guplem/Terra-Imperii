shader_type spatial;
render_mode specular_disabled;

#include "res://Buildings/painted.gdshaderinc"
#include "res://Buildings/floors.gdshaderinc"

void vertex() {
	place = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	over = place.y - MODEL_MATRIX[3].y;
	cloud = cloud_light(place.xz);
}

void fragment() {
	vec3 way = (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz;
	vec3 paint = floored(painted(snowed(clamp(COLOR.rgb, 0.0, 1.0), way)), COLOR.a, dFdx(place.xz), dFdy(place.xz));
	ALBEDO = warmed(seen(paint), clamp(dot(NORMAL, VIEW), 0.0, 1.0));
	EMISSION = paint * lamp_on(place, way, over);
	FOG = air_at(place, CAMERA_POSITION_WORLD);
	ROUGHNESS = 1.0;
}

void light() {
	DIFFUSE_LIGHT += soft_light(NORMAL, LIGHT) * ATTENUATION * (LIGHT_IS_DIRECTIONAL ? cloud : room_light(place.xz)) * LIGHT_COLOR / PI;
}
