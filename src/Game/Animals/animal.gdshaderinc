// The look of an animal. A shader that defines MIXED is for one that changes the detail at this moment.
#include "res://Land/common.gdshaderinc"
#include "res://Land/change.gdshaderinc"
#include "res://Land/camp.gdshaderinc"
#include "res://People/bones.gdshaderinc"

// Metres that a shadow moves to the sun. The light keeps a space against false shadows, and with it the shadow of a small
// animal begins far from its feet.
uniform float to_sun = 0.0;
// From 0 to 1: how much the animal shines for the hunters' camp of the player.
uniform float shine = 0.0;

varying float cloud;
varying vec3 place;
#ifdef MIXED
varying flat float changed;
#endif

// The numbers of a copy: its row of bones, how much thinner it is for its shadow, the change of the detail, and
// the part of the wool that is gone. The second UV value is the metres of wool that a point can lose.
void vertex() {
#ifdef MIXED
	changed = INSTANCE_CUSTOM.z;
#endif
	cloud = cloud_light(MODEL_MATRIX[3].xz);
	VERTEX -= NORMAL * UV.y * INSTANCE_CUSTOM.w;
	follow_bones(CUSTOM0, int(INSTANCE_CUSTOM.x + 0.5), VERTEX, NORMAL);
	VERTEX -= NORMAL * INSTANCE_CUSTOM.y;
	if (to_sun > 0.0) {
		// In the pass of the shadows, the eye is the sun.
		VERTEX += transpose(mat3(MODEL_MATRIX)) * INV_VIEW_MATRIX[2].xyz * to_sun;
	}
	place = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
#ifdef MIXED
	// Above zero the new detail comes, and below zero the old one goes.
	if ((grain(FRAGCOORD.xy) < abs(changed)) == (changed < 0.0)) {
		discard;
	}
#endif
	vec3 color = shine_tint(COLOR.rgb, shine * 0.6);
	vec3 paint = painted(clamp(color, 0.0, 1.0));
	if (!FRONT_FACING) {
		NORMAL = -NORMAL;
	}
	ALBEDO = seen(paint);
	EMISSION = paint * lamp_on(place, (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz, 0.5) + shine_glow(shine * 0.6, distance(place, CAMERA_POSITION_WORLD));
	FOG = air_at(place, CAMERA_POSITION_WORLD);
	ROUGHNESS = 1.0;
}

void light() {
	DIFFUSE_LIGHT += soft_light(NORMAL, LIGHT) * ATTENUATION * cloud * LIGHT_COLOR / PI;
}
