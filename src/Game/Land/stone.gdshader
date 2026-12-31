shader_type spatial;
render_mode specular_disabled;

#include "common.gdshaderinc"
#include "change.gdshaderinc"
#include "camp.gdshaderinc"

// True for a small stone, which goes away under many feet. A large rock of the rules stays.
uniform bool is_low = false;
uniform bool is_source = false;

varying vec3 place;
varying float cloud;
varying flat vec2 sight;
varying flat float shine;

void vertex() {
	VERTEX *= grown(INSTANCE_CUSTOM.a) * (is_low ? untrodden(MODEL_MATRIX[3].xz) : 1.0) * drawn(MODEL_MATRIX[3].xz);
	place = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	cloud = cloud_light(place.xz);
	sight = sight_at(MODEL_MATRIX[3].xz);
	shine = is_source ? source_light(MODEL_MATRIX[3].xz) : 0.0;
}

void fragment() {
	vec3 face = normalize(cross(dFdy(VERTEX), dFdx(VERTEX)));
	face *= dot(face, NORMAL) < 0.0 ? -1.0 : 1.0;
	vec3 up = normalize((INV_VIEW_MATRIX * vec4(face, 0.0)).xyz);
	vec3 side = abs((INV_VIEW_MATRIX * vec4(face, 0.0)).xyz);
	vec2 around = side.y > max(side.x, side.z) ? place.xz : side.x > side.z ? place.zy : place.xy;
	float patches = texture(noise_map, around / 6.0).g;
	vec3 color = COLOR.rgb * (0.88 + patches * 0.24);
	// Moss grows on the flat parts.
	color = mix(color, vec3(0.52, 0.56, 0.28), smoothstep(0.55, 0.62, patches * 0.5 + up.y * 0.36) * 0.6);
	NORMAL = normalize(mix(normalize(NORMAL), face, 0.8));
	color = mix(color, SNOW, snow(up.y, place.y, patches));
	color = shine_tint(color, shine);
	vec3 paint = painted(clamp(color, 0.0, 1.0));
	ALBEDO = seen(paint);
	ROUGHNESS = 1.0;
	EMISSION = paint * lamp_light(place.xz) + shine_glow(shine, distance(place, CAMERA_POSITION_WORLD));
	FOG = haze_of(place, CAMERA_POSITION_WORLD, mist_at(place, texture(shape_map, map_place(place.xz)), 0.5), sight);
}

void light() {
	// The picture of the lamps already gives the light of the lamps.
	if (LIGHT_IS_DIRECTIONAL) {
		DIFFUSE_LIGHT += soft_light(NORMAL, LIGHT) * ATTENUATION * cloud * LIGHT_COLOR / PI;
	}
}
