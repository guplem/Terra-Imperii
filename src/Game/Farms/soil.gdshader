shader_type spatial;
render_mode specular_disabled;

#include "res://Land/common.gdshaderinc"

// The way down the hill, so that the rows follow lines of equal height.
uniform vec2 across = vec2(0.0, 1.0);
uniform float row_width = 0.8;
uniform float rows = 1.0;
uniform vec4 earth : source_color = vec4(0.44, 0.33, 0.22, 1.0);
uniform vec4 crumbs : source_color = vec4(0.60, 0.46, 0.31, 1.0);

// The bare earth around a new house spreads from its middle, from 0 to 1.
instance uniform float shown : hint_range(0.0, 1.0) = 1.0;

varying vec3 place;
varying float cloud;

void vertex() {
	place = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	cloud = cloud_light(place.xz);
}

void fragment() {
	vec4 small = texture(noise_map, place.xz / 7.0);
	vec4 tiny = texture(noise_map, place.xz / 2.1);
	float inside = COLOR.a + (small.r - 0.5) * 0.35 + (tiny.g - 0.5) * 0.12 - (1.0 - shown) * 0.75;
	if (inside < 0.5) {
		discard;
	}
	float row = mix(small.g + 0.1, abs(fract(dot(place.xz, across) / row_width) - 0.5) * 2.0, rows);
	vec3 color = mix(earth.rgb * 0.80, crumbs.rgb, smoothstep(0.15, 0.95, row + (tiny.b - 0.5) * 0.5));
	color *= 0.86 + small.b * 0.28;
	if (rows < 0.5) {
		color = trodden(crumbs.rgb, place.xz, dFdx(place.xz), dFdy(place.xz));
	}
	color = mix(crumbs.rgb * 0.94, color, smoothstep(0.5, 0.62, inside));
	color = mix(color, painted(SNOW), snow(0.97, place.y, small.b * 0.5 + tiny.r * 0.2 + (1.0 - row) * 0.3) * 0.8);
	ALBEDO = seen(color);
	// Red earth in orange light looks like fire, so it takes less of it.
	EMISSION = color * vec3(0.5, 0.62, 0.7) * lamp_light(place.xz);
	FOG = air_at(place, CAMERA_POSITION_WORLD);
	ROUGHNESS = 1.0;
}

void light() {
	float sun = mix(soft_light(NORMAL, LIGHT), dot(NORMAL, LIGHT) * 1.55 - 0.20, 0.6);
	DIFFUSE_LIGHT += max(sun, 0.0) * ATTENUATION * cloud * LIGHT_COLOR / PI;
}
