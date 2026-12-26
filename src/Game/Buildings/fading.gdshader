shader_type spatial;
render_mode specular_disabled;

#include "res://Buildings/painted.gdshaderinc"
#include "res://Buildings/floors.gdshaderinc"

// A building that grows shows only up to this height over its ground, in metres.
instance uniform float built = 1000.0;
// The part that goes away is this much smaller, so that it never lies in one plane with the part that comes.
instance uniform float inward = 0.0;
// Goods of others: they are there only while somebody looks.
uniform bool is_theirs = false;

// The border of a part that grows is soft and not straight, as if each stone came by itself.
bool is_not_built(vec2 pixel) {
	float border = built + (texture(noise_map, place.xz / 4.0).r - 0.5) * 0.6;
	return grain(pixel) >= (border - over) / 0.4;
}

void vertex() {
	VERTEX -= NORMAL * inward;
	place = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	over = place.y - MODEL_MATRIX[3].y;
	cloud = cloud_light(place.xz);
}

void fragment() {
	if (is_hidden(FRAGCOORD.xy) || is_not_built(FRAGCOORD.xy) || (is_theirs && is_out_of_sight(FRAGCOORD.xy, place.xz))) {
		discard;
	}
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
