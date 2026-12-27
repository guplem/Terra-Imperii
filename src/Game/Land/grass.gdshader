shader_type spatial;
render_mode specular_disabled, cull_disabled;

#include "common.gdshaderinc"
#include "wet.gdshaderinc"
#include "res://Water/ditch.gdshaderinc"

uniform float reach;
uniform sampler2D ford_map : repeat_disable, filter_linear;

varying vec3 tint;
varying float cloud;
varying vec3 place;
varying float mist;

void vertex() {
	vec3 corner = MODEL_MATRIX[3].xyz;
	vec2 root = corner.xz + UV;
	vec4 ground = textureLod(ground_map, map_place(root), 0.0);
	vec4 kind = textureLod(kind_map, map_place(root), 0.0);
	vec4 wood = textureLod(wood_map, map_place(root), 0.0);
	float forest = wood_at(wood);
	vec4 shape = textureLod(shape_map, map_place(root), 0.0);
	float any = fract(COLOR.a * 7.31 + texture(noise_map, root / 3.7).r * 5.0);
	float patches = textureLod(noise_map, root / 13.0, 0.0).g;

	// No grass on sand, stone, clay or wet ground, and only little of it under the trees.
	float grows = (1.0 - smoothstep(0.25, 0.5, ground.r)) * (1.0 - smoothstep(0.2, 0.45, ground.g));
	grows *= 1.0 - smoothstep(0.3, 0.6, textureLod(ford_map, map_place(root), 0.0).g);
	grows *= (1.0 - smoothstep(-0.6, -0.3, shape.r)) * (1.0 - 0.6 * smoothstep(0.3, 0.9, forest));
	grows *= (1.0 - smoothstep(0.22, 0.6, verge_at(wood))) * (1.0 - 0.8 * smoothstep(0.35, 0.75, kind.r)) * (1.0 - 0.6 * kind.a);
	grows *= smoothstep(0.32, 0.52, patches + any * 0.18);
	float far = distance(vec3(root.x, shape.g, root.y), CAMERA_POSITION_WORLD);
	float size = step(0.15, grows) * mix(0.55, 1.35, any) * mix(0.8, 1.5, kind.g) * (0.5 + 0.5 * grows) * (1.0 - smoothstep(reach * 0.55, reach, far));
	size *= 1.0 - smoothstep(0.06, 0.46, worn_at(root) + (any - 0.5) * 0.16);

	// The blades grow up to the bank of a canal, but not in it.
	size *= smoothstep(1.15, 1.40, ditch_side(root) + (any - 0.5) * 0.12);

	size *= drawn(root);

	float gust = textureLod(noise_map, root / 60.0 - TIME * 0.06, 0.0).g;
	vec3 blade = VERTEX * size;
	blade.xz += COLOR.r * size * vec2(0.13, 0.07) * (gust * 2.0 - 0.6 + 0.3 * sin(TIME * 2.6 + root.x * 1.3));
	VERTEX = vec3(UV.x, shape.g - corner.y - 0.02, UV.y) + blade;
	NORMAL = normalize(vec3(blade.x, 1.2, blade.z));

	place = vec3(root.x, shape.g, root.y);
	mist = mist_at(place, shape, 0.2);
	vec3 base = grass_color(ground.a, smoothstep(0.12, 0.88, kind.g), any);
	base = mix(base, vec3(0.33, 0.42, 0.18), smoothstep(0.2, 0.8, forest) * 0.8);
	base = thirsty(base, root, any, 1.0);
	tint = base * mix(0.86, 1.18, COLOR.r) * (0.94 + any * 0.14);
	tint = mix(tint, SNOW, snow(1.0, place.y, patches * 0.6 + any * 0.4) * (0.4 + 0.6 * COLOR.r));
	cloud = cloud_light(root);
}

void fragment() {
	NORMAL = FRONT_FACING ? normalize(NORMAL) : -normalize(NORMAL);
	vec3 paint = painted(clamp(tint, 0.0, 1.0));
	ALBEDO = seen(paint);
	ROUGHNESS = 1.0;
	EMISSION = paint * lamp_light(place.xz);
	FOG = haze(place, CAMERA_POSITION_WORLD, mist);
}

void light() {
	// The picture of the lamps already gives the light of the lamps.
	if (LIGHT_IS_DIRECTIONAL) {
		float through = pow(max(dot(-VIEW, LIGHT), 0.0), 3.0) * 0.4;
		DIFFUSE_LIGHT += (soft_light(NORMAL, LIGHT) + through) * ATTENUATION * cloud * LIGHT_COLOR / PI;
	}
}
