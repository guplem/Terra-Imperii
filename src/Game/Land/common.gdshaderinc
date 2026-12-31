// What all the materials of the land share: the pictures, the shadow of the clouds and the soft light.

#include "res://World/air.gdshaderinc"
#include "res://World/seasons.gdshaderinc"

global uniform float night;

uniform sampler2D ground_map : repeat_disable, filter_linear;
// What kind of ground this is: `LandTextures.Kinds` explains the four values.
uniform sampler2D kind_map : repeat_disable, filter_linear;
// Red is the wood before the last change and green is the wood after it. Blue and alpha are the same for the ground that a
// building or a road uses, with a soft border around it.
uniform sampler2D wood_map : repeat_disable, filter_linear;
uniform sampler2D noise_map : repeat_enable, filter_linear_mipmap;

// The colors of this land. `Play/Maps/LandCharacter.cs` has those of each place.
uniform vec3 lush_color = vec3(0.39, 0.49, 0.24);
uniform vec3 meadow_color = vec3(0.56, 0.59, 0.33);
uniform vec3 dry_color = vec3(0.70, 0.64, 0.44);
uniform vec3 earth_color = vec3(0.59, 0.48, 0.34);
uniform vec3 rock_color = vec3(0.67, 0.63, 0.55);

// The share of the ground under trees. After a change, it goes slowly to the new value.
uniform float wood_change;

float wood_at(vec4 wood) {
	return mix(wood.r, wood.g, wood_change);
}

// The ground beside a building or a road: 1 is on it, and less is near it.
float verge_at(vec4 wood) {
	return mix(wood.b, wood.a, wood_change);
}

// Where people wore the grass away: 0 is fresh grass, and 1 is bare earth. Red is the wear before the last change, and
// green the one after it. See `Land/TrailView.cs`.
global uniform sampler2D worn_map : repeat_disable, filter_linear;
global uniform float worn_change;
global uniform float worn_length;

float worn_at(vec2 place) {
	vec2 worn = textureLod(worn_map, place / worn_length, 0.0).rg;
	return mix(worn.r, worn.g, worn_change);
}

// The size of a small plant or stone: many feet take it away.
float untrodden(vec2 root) {
	return 1.0 - smoothstep(0.22, 0.50, worn_at(root));
}

// A thing smaller than a pixel, such as a butterfly, gets a color from outside its triangle. Without the limit, it can be so
// bright, or no number at all, that the glow draws a white ball for one picture.
vec3 painted(vec3 color) {
	color = clamp(color, 0.0, 1.0);
	return mix(color / 12.92, pow((color + 0.055) / 1.055, vec3(2.4)), step(0.04045, color));
}

// Earth that many feet made hard: calm patches, and some small stones that show only from near. The ground of a yard, the
// floor of a base and the way to a building use it, so they look like one ground. `tone` is the light part of the earth.
vec3 trodden(vec3 tone, vec2 at, vec2 across, vec2 down) {
	vec4 wide = textureGrad(noise_map, at / 9.0, across / 9.0, down / 9.0);
	vec4 middle = textureGrad(noise_map, at / 2.3, across / 2.3, down / 2.3);
	vec4 fine = textureGrad(noise_map, at / 0.7, across / 0.7, down / 0.7);
	float light = smoothstep(0.34, 0.66, wide.r * 0.42 + middle.g * 0.36 + fine.b * 0.22);
	vec3 color = tone * mix(vec3(0.66, 0.62, 0.60), vec3(1.0), light) * (0.93 + 0.14 * wide.b);
	float near = 1.0 - smoothstep(0.004, 0.02, length(across) + length(down));
	float stone = smoothstep(0.68, 0.73, fine.r * 0.7 + middle.a * 0.3) * near;
	return mix(color, dot(tone, vec3(0.4)) * vec3(1.45, 1.36, 1.18), stone * 0.55);
}

// At night a person sees less color, and more blue. The light of a lamp shows the true color.
vec3 seen(vec3 color) {
	return mix(color, dot(color, vec3(0.30, 0.55, 0.15)) * vec3(0.56, 0.70, 0.86), night * 0.55);
}

float cloud_light(vec2 place) {
	float cloud = texture(noise_map, place / 940.0 + cloud_drift * vec2(0.0022, 0.0011)).r;
	return mix(1.0, 0.62, smoothstep(0.53, 0.68, cloud));
}

// The light of the lamps on a thing over the ground: a wall, a roof or a person. The picture of the lamps is from
// above, so a wall takes the light of the ground in front of it. A lamp hangs under the roof, so the roof stays dark.
// `way` is the direction of the surface, and `over` its height.
vec3 lamp_on(vec3 place, vec3 way, float over) {
	return lamp_light(place.xz + way.xz * 1.5) * exp(-max(over, 0.0) * 0.42) * (1.0 - 0.75 * smoothstep(2.1, 3.4, over)) * mix(1.0, 0.08, clamp(way.y * 1.3, 0.0, 1.0) * smoothstep(1.2, 2.4, over));
}

// The light goes around the shape a little, so no side is black. The edge of the shade is soft but clear.
float soft_light(vec3 normal, vec3 light) {
	float side = dot(normal, light);
	return mix(smoothstep(-0.25, 0.95, side), max(side, 0.0), 0.45);
}

// The grass is fresh in spring and drier in summer.
float season_green() {
	return spring() * 0.05 - summer() * 0.13 - autumn() * 0.10 - winter() * 0.05;
}

// In autumn the trees are the feast, so the grass becomes only a bit dry and golden. In winter it is pale and grey.
vec3 season_grass(vec3 color, float any) {
	float light = dot(color, vec3(0.35, 0.5, 0.15));
	vec3 gold = vec3(1.22, 1.03, 0.62) * mix(light, 0.56, 0.35);
	color = mix(color, gold, autumn() * mix(0.30, 0.52, smoothstep(0.40, 0.62, any)));
	return mix(color, mix(vec3(light), vec3(0.62, 0.58, 0.44), 0.5), winter() * 0.75);
}

// The orange light of a low sun takes the green away, and a calm meadow would look like mud. An eye still sees the green.
vec3 in_low_sun(vec3 color, float part) {
	float evening = (1.0 - smoothstep(0.05, 0.42, abs(sun_way.y))) * (1.0 - night);
	return color * mix(vec3(1.0), vec3(0.95, 1.12, 0.84), evening * part * (1.0 - 0.6 * autumn()) * (1.0 - winter()));
}

// The color of the grass, for the ground and for the blades on it. `high` is the part of the high grass. It has ripe tips, so
// it is a bit darker and warmer than the short grass.
vec3 grass_color(float green, float high, float any) {
	green += season_green();
	vec3 color = mix(dry_color, meadow_color, smoothstep(0.10, 0.42, green));
	color = mix(color, lush_color, smoothstep(0.42, 0.86, green));
	color *= mix(vec3(1.0), vec3(0.98, 0.95, 0.85), high);
	return in_low_sun(season_grass(color, any), 1.0);
}
