// The look of every plant with a mesh. A shader that defines NEAR also hides a tree in front of the camera. With FALLING,
// it is a tree that falls: it has no foot, and its branches go away until only the trunk is there. With THINS, it is a
// near crown that loses its leaves in small groups.
#include "common.gdshaderinc"
#include "change.gdshaderinc"
#include "camp.gdshaderinc"

// True for a bush, a flower and high grass, which go away under many feet. A tree stays.
uniform bool is_low = false;
// True for a thing that people gather.
uniform bool is_source = false;
#ifdef NEAR
// Where the look of a near crown begins to go away, and where it is gone. `NearLeaves.LookAt` gives both.
global uniform vec2 near_look;
#endif

varying vec3 place;
varying float leaf;
varying float cloud;
varying vec3 turned;
varying float mist;
// What the city knows of the place, and how much the tree shines for the camp in the hand. One shader has room for few of them.
varying flat vec3 sight;
// The light of a lamp is on the ground, so the top of a tree gets less of it.
varying float lamp_part;
#ifdef NEAR
varying float gone;
#endif
#if !defined(NEAR) || defined(MIXED)
#define FLAT
// The round body of a flat crown: its middle, its size, the direction to the camera, and the way from the middle of the
// picture of it to the border. The size is 0 for all other shapes.
varying flat vec3 body;
varying flat vec2 body_size;
varying flat vec3 front;
varying vec3 across;
#endif
#ifdef MIXED
varying flat float mark;
#endif
#ifdef FALLING
// The height of the cut. `Land/StumpMeshes.cs` has the same number.
uniform float cut = 0.62;
// The part of the leaves that is gone, and the part of the limbs.
uniform float stripped = 0.0;
uniform float trimmed = 0.0;
// The middle and the radius of the straight trunk that `Falls/TrunkLogs.cs` cuts into logs, and its upper end.
uniform vec3 core = vec3(0.0, 0.0, 0.3);
uniform float core_top = 4.0;
// 1 at the last blow: a tree that was hidden for the camera comes back softly.
uniform float hides = 0.0;
varying float leafy;
#endif
#if defined(FALLING) || defined(THINS)
// The place in the tree and its side, and the part of the leaves that the winter takes.
varying vec3 spot;
varying vec3 spot_side;
varying float thin;

// The winter takes the leaves in groups. It lays the pattern on each side of the crown, so that no group gets long.
bool is_bare(vec3 at, vec3 way, vec2 pixel) {
	vec3 side = abs(way);
	vec2 around = side.y > max(side.x, side.z) ? at.xz : side.x > side.z ? at.zy : at.xy;
	return thin > smoothstep(0.25, 0.75, texture(noise_map, around * 0.42).g) * 0.8 + grain(pixel) * 0.2;
}
#endif

float any_of(vec3 root) {
	return fract(root.x * 3.7 + root.z * 5.3);
}

// The push of the wind in the space of the plant. Grass that grows again is short and nearly as wide as before, so each axis
// needs its own size. A short plant also moves less, so its stalks keep their angle.
vec3 sway_of(mat4 model, vec3 push) {
	vec3 size = vec3(dot(model[0].xyz, model[0].xyz), dot(model[1].xyz, model[1].xyz), dot(model[2].xyz, model[2].xyz));
	return push * mat3(model) / max(size, vec3(0.000001)) * min(1.0, sqrt(size.y / max(size.x, 0.000001)));
}

void vertex() {
	vec3 root = MODEL_MATRIX[3].xyz;
	vec3 facing = vec3(0.0);
	vec3 crown = VERTEX;
	if (CUSTOM0.z > 0.0) {
		// A far tree is flat and looks at the camera: see `Sculpt.Flat`. The point goes to the outline of a round body, so
		// the tree has the right form from each side. Its middle looks at the camera and its border to the side.
		vec3 eye_way = normalize(CAMERA_POSITION_WORLD - root);
		vec3 right = normalize(cross(vec3(0.0, 1.0, 0.0), eye_way) + vec3(0.00001, 0.0, 0.0));
		vec3 way = right * CUSTOM0.x + cross(eye_way, right) * CUSTOM0.y;
		vec3 size = CUSTOM0.zwz;
		mat3 turn = mat3(normalize(MODEL_MATRIX[0].xyz), normalize(MODEL_MATRIX[1].xyz), normalize(MODEL_MATRIX[2].xyz));
		vec3 rim = size * size * way / length(size * way);
		// The crown lies on the front of the body. In its middle, it would be in the shadow of its own tree.
		VERTEX += (rim + eye_way * CUSTOM0.w) * turn;
		NORMAL = normalize(way * 0.8 + eye_way * 0.6) * turn;
		facing = eye_way * 0.9 + way * 0.3;
#ifdef FLAT
		front = eye_way;
		across = way;
#endif
	}
	place = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	leaf = COLOR.a;
	// The mark in UV.y is 1 for a petal and 0.5 for the middle of a flower.
	COLOR.rgb = UV.y > 0.75 ? INSTANCE_CUSTOM.rgb : UV.y > 0.25 ? mix(INSTANCE_CUSTOM.rgb, vec3(1.0, 0.86, 0.45), 0.6) : COLOR.rgb;
	// 1 for a tree that loses its leaves in winter. Not a varying: Metal has room for only 31.
	float falls = UV.y > 0.1 && UV.y < 0.24 ? 1.0 : 0.0;
	// A flower opens in spring and goes away in autumn. No two flowers do it at the same moment.
	bool flower = INSTANCE_CUSTOM.r > 0.0;
	VERTEX *= flower ? smoothstep(any_of(root) * 0.5, any_of(root) * 0.5 + 0.5, bloom()) : 1.0;
#ifdef MIXED
	mark = INSTANCE_CUSTOM.a;
#else
	VERTEX *= grown(INSTANCE_CUSTOM.a);
#endif
	VERTEX *= (is_low ? untrodden(root.xz) : 1.0) * drawn(root.xz);
	sight = vec3(sight_at(root.xz), is_source ? source_light(root.xz) : is_low ? 0.0 : camp_light(root.xz));
	float any = any_of(root);
	float is_limb = step(0.14, UV.y) * step(UV.y, 0.18);
	float bare = falls * winter() * (1.0 - is_limb);
#ifdef FALLING
	leafy = step(0.5, COLOR.a);
#endif
	bare *= step(0.1, leaf);
	// The limbs of a near tree grow first, inside its crown. Then the crown gets more and more holes, and stays at its
	// place. A far tree has no limbs, so its crown shrinks a little. TreeMeshes gives the marks.
	float is_far = step(0.13, UV.y);
#if defined(FALLING) || defined(THINS)
	spot = VERTEX;
	spot_side = NORMAL;
	thin = bare * (1.0 - is_far) * 1.01;
#endif
	float back = max(bare * is_far * 0.26, is_limb * falls * (1.0 - smoothstep(0.0, 0.3, winter())));
	VERTEX = mix(VERTEX, vec3(0.0, 3.3, 0.0), back);
#ifdef FLAT
	body = (MODEL_MATRIX * vec4(mix(crown, vec3(0.0, 3.3, 0.0), back), 1.0)).xyz;
	body_size = CUSTOM0.w > 0.0 ? CUSTOM0.zw * vec2(length(MODEL_MATRIX[0].xyz), length(MODEL_MATRIX[1].xyz)) * (1.0 - back) : vec2(0.0);
#endif
#ifdef FALLING
	// The leaves and the limbs become smaller, until they are in the trunk.
	vec2 out_of = VERTEX.xz - core.xy;
	vec2 inside = out_of * min(1.0, core.z * 0.8 / max(length(out_of), 0.001));
	float part = leafy > 0.5 ? stripped * 0.7 : trimmed;
	VERTEX.xz = mix(VERTEX.xz, core.xy + inside, part);
	VERTEX.y = mix(VERTEX.y, min(VERTEX.y, core_top), part);
#endif
	vec3 gold = mix(vec3(0.86, 0.62, 0.20), vec3(0.78, 0.34, 0.14), smoothstep(0.35, 0.75, any));
	float light_part = dot(COLOR.rgb, vec3(0.4, 0.5, 0.1));
	float turning = falls * leaf * smoothstep(any * 0.45, any * 0.45 + 0.5, gilded());
	COLOR.rgb = mix(COLOR.rgb, gold * (0.35 + light_part * 1.35), turning);
	COLOR.rgb = mix(COLOR.rgb, vec3(0.56, 0.48, 0.42) * (0.5 + light_part), bare);
	COLOR.rgb = mix(COLOR.rgb, vec3(light_part) * vec3(0.96, 1.0, 0.92), leaf * winter() * 0.28 * (1.0 - falls));
	float is_blade = step(0.03, UV.y) * step(UV.y, 0.09);
	COLOR.rgb = mix(COLOR.rgb, vec3(0.92, 0.78, 0.50) * (0.25 + light_part), is_blade * (summer() * 0.25 + autumn() * 0.55 + winter() * 0.5));
	cloud = cloud_light(root.xz);

	// A slow wave of wind goes over the land, and each leaf also shakes a little.
	float gust = 0.35 + texture(noise_map, root.xz / 130.0 - TIME * 0.035).g;
	float beat = TIME * 1.5 + root.x * 0.21 + root.z * 0.13;
	vec3 push = vec3(sin(beat) + 0.6, 0.0, sin(beat * 0.8 + 1.7) * 0.6) * 0.075 * gust;
	push += vec3(sin(TIME * 4.1 + place.x * 2.3 + place.y), 0.0, cos(TIME * 3.7 + place.z * 2.1)) * 0.018 * gust;
	push *= UV.x * step(0.01, leaf);
	// The dabs lie on the side that a thing shows. On a flat tree they would become long stripes at its border.
	turned = CUSTOM0.z > 0.0 ? facing : mat3(MODEL_MATRIX) * NORMAL;
	lamp_part = 0.85 * exp(-max(place.y - root.y, 0.0) * 0.16);
	mist = mist_at(vec3(root.x, place.y, root.z), textureLod(shape_map, map_place(root.xz), 0.0), place.y - root.y);

#ifdef NEAR
	// A tree between the player and the city goes away. At eye level it stays, because then the player is in the wood.
	vec3 eye = CAMERA_POSITION_WORLD - root;
	gone = smoothstep(2.8, 3.6, eye.y) * (1.0 - smoothstep(9.0, 15.0, length(eye - vec3(0.0, 5.0, 0.0))));
#ifdef FALLING
	gone *= hides;
#endif
	VERTEX *= gone > 0.98 ? 0.0 : 1.0;
#endif
	VERTEX += sway_of(MODEL_MATRIX, push);
}

void fragment() {
#ifdef NEAR
	// It loses more and more points, in a fine and even pattern.
	if (gone > 0.01 && grain(FRAGCOORD.xy) < gone) {
		discard;
	}
#endif
#ifdef FALLING
	// Only leaves go in small groups. Wood never gets holes.
	float group = smoothstep(0.28, 0.72, texture(noise_map, spot.xy * 1.3 + spot.z * 0.9).g) * 0.7 + grain(FRAGCOORD.xy) * 0.3;
	if (leafy < 0.5 ? spot.y < cut : stripped > group) {
		discard;
	}
#endif
#if defined(FALLING) || defined(THINS)
	if (is_bare(spot, spot_side, FRAGCOORD.xy)) {
		discard;
	}
#endif
#ifdef MIXED
	if (is_mixed_out(FRAGCOORD.xy, mark)) {
		discard;
	}
#endif
	// The back of a leaf gets the light of its front.
	vec3 normal = normalize(NORMAL);
	NORMAL = FRONT_FACING ? normal : -normal;
	float far = length(VERTEX);
	vec3 face = normalize(cross(dFdy(VERTEX), dFdx(VERTEX)));
	face *= dot(face, NORMAL) < 0.0 ? -1.0 : 1.0;
	float edge = 0.32 * (1.0 - smoothstep(50.0, 160.0, far));
#ifdef NEAR
	// Only the nearest trees have leaves of their own. This part ends before they change to the next detail.
	float near = is_low ? 0.0 : 1.0 - smoothstep(near_look.x, near_look.y, far);
	edge *= 1.0 - near * 0.5;
#endif
	NORMAL = normalize(mix(NORMAL, face, edge));

	float up = normalize(turned).y;
	vec3 leaves = COLOR.rgb;
#ifdef FLAT
	if (body_size.x > 0.0) {
		// Each point of a flat crown gets the light of its point on the round body. So the evening has a dark side, and the
		// next trees throw their shadow on it.
		float near_part = sqrt(max(1.0 - dot(across, across), 0.0));
		vec3 side_of = normalize(across + front * near_part);
		// The camera looks a little from above, so the middle shows more of the light top.
		leaves *= 1.0 + 0.2 * front.y * near_part;
		vec3 size = body_size.xyx;
		vec3 point = size * size * side_of / length(size * side_of);
		// The ball that makes the shadow has few faces and lies further inside. Without the 0.65, no crown would have its own
		// dark side at a low sun.
		LIGHT_VERTEX = (VIEW_MATRIX * vec4(body + point * 0.65, 1.0)).xyz;
		// The normal of the round crowns of `TreeMeshes.Crown`.
		vec3 round = side_of * 0.55 + normalize(point + vec3(0.0, size.y * 0.4, 0.0)) * 0.6;
		NORMAL = normalize(mat3(VIEW_MATRIX) * round);
		up = normalize(round).y;
	}
#endif

	// Dabs of light and dark, as from a brush.
	vec3 side = abs(turned);
	vec2 around = side.y > max(side.x, side.z) ? place.xz : side.x > side.z ? place.zy : place.xy;
	float dabs = texture(noise_map, around / 6.0).b * 0.5 + texture(noise_map, around / 2.6 + 0.3).g * 0.5;
	float dab = smoothstep(0.38, 0.62, dabs);
#ifdef NEAR
	// Large dabs make a near crown look like painted cloth. So they are as small as leaves there, and soft.
	float small = dot(texture(noise_map, around / 1.1).gb, vec2(0.5));
	dab = mix(dab, 0.5 + (smoothstep(0.42, 0.58, small) - 0.5) * mix(0.3, 1.2, smoothstep(near_look.x * 0.8, near_look.y, far)), near);
#endif
	dab *= smoothstep(0.1, 0.4, leaf);
	vec3 color = leaves * mix(0.88, 1.12, dab);
	color.r += dab * 0.025 * step(0.1, leaf);
	// Snow lies on the top of the leaves.
	color = mix(color, SNOW, snow(0.62 + up * 0.36, place.y, dabs) * smoothstep(0.0, 0.5, up));
	color = is_source ? shine_tint(color, sight.z) : mix(color, vec3(0.72, 0.93, 0.30) * (0.55 + dot(color, vec3(0.6))), sight.z * 0.6);
	vec3 paint = painted(clamp(color, 0.0, 1.0));
	ALBEDO = seen(paint);
	ROUGHNESS = 1.0;
	EMISSION = paint * lamp_light(place.xz) * lamp_part + (is_source ? shine_glow(sight.z, distance(place, CAMERA_POSITION_WORLD)) : vec3(0.0));
	FOG = haze_of(place, CAMERA_POSITION_WORLD, mist, sight.xy);
}

void light() {
	// The picture of the lamps already gives the light of the lamps.
	if (LIGHT_IS_DIRECTIONAL) {
		float sun = soft_light(NORMAL, LIGHT);
		// Leaves let some light pass, so a tree in front of the sun has a warm border.
		float through = pow(max(dot(-VIEW, LIGHT), 0.0), 3.0) * 0.5 * smoothstep(0.1, 0.4, leaf);
		DIFFUSE_LIGHT += (sun + through) * ATTENUATION * cloud * LIGHT_COLOR / PI;
	}
}
