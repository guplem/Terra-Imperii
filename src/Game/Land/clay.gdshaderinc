// The red ground at the rivers, where people dig clay. Include it after `fords.gdshaderinc` and `dug.gdshaderinc`.

const vec3 CLAY = vec3(0.62, 0.37, 0.25);
const vec3 WET_CLAY = vec3(0.44, 0.24, 0.17);
const vec3 DRY_CLAY = vec3(0.68, 0.48, 0.34);
// Iron ore: darker than clay, like rust.
const vec3 RUST = vec3(0.36, 0.17, 0.11);

// Grass keeps some islands on the poor border. Where people dug, the fresh clay is dark and wet.
vec3 with_clay(vec3 color, vec2 place, vec2 bent, float brush, float large, float small, float far) {
	vec2 soil = texture(ford_map, map_place(bent)).gb;
	float clay = soil.x;
	vec2 dug = texture(dug_map, (place + 1.0) / dug_length).rg;
	float red = smoothstep(0.35, 0.65, clay + brush * 0.35);
	red *= 1.0 - 0.85 * smoothstep(0.52, 0.64, large + small * 0.2 - dug.g * 0.35);
	vec3 ground = mix(CLAY, DRY_CLAY, smoothstep(0.35, 0.75, small * 0.6 + large * 0.4));
	// Water stands in the low places, so soft dark patches show there.
	ground = mix(ground, WET_CLAY, smoothstep(0.50, 0.30, large) * 0.55);
	ground = mix(ground, WET_CLAY * (0.9 + small * 0.3), smoothstep(0.1, 0.7, dug.r) * 0.7);
	ground = mix(ground, RUST * (0.85 + small * 0.3), smoothstep(0.25, 0.6, soil.y + brush * 0.2));
	return mix(color, ground, red * 0.92);
}
