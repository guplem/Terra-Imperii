// The red ground at the rivers, where people dig clay. Include it after `fords.gdshaderinc` and `dug.gdshaderinc`.

const vec3 CLAY = vec3(0.70, 0.36, 0.23);
const vec3 WET_CLAY = vec3(0.45, 0.20, 0.13);
const vec3 DRY_CLAY = vec3(0.79, 0.49, 0.33);

// Grass keeps some islands on the poor border. Where people dug, the fresh clay is dark and wet.
vec3 with_clay(vec3 color, vec2 place, vec2 bent, float brush, float large, float small, float far) {
	float clay = texture(ford_map, map_place(bent)).g;
	vec2 dug = texture(dug_map, (place + 1.0) / dug_length).rg;
	float red = smoothstep(0.35, 0.65, clay + brush * 0.35);
	red *= 1.0 - 0.85 * smoothstep(0.52, 0.64, large + small * 0.2 - dug.g * 0.35);
	vec3 ground = mix(CLAY, DRY_CLAY, smoothstep(0.35, 0.75, small * 0.6 + large * 0.4));
	// Water stands in the low places, so soft dark patches show there.
	ground = mix(ground, WET_CLAY, smoothstep(0.50, 0.30, large) * 0.55);
	ground = mix(ground, WET_CLAY * (0.9 + small * 0.3), smoothstep(0.1, 0.7, dug.r) * 0.7);
	return mix(color, ground, red * 0.92);
}
