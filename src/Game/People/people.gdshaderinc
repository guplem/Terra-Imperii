// The look of a person. A shader that defines MIXED is for a person who changes the detail at this moment.
#include "res://Land/common.gdshaderinc"
#include "res://Land/change.gdshaderinc"

// The row of a person has the colors of the skin, the hair and the clothes after the bones.
#include "bones.gdshaderinc"

const int BONE_TEXELS = 81;
const int HEAD = 4;

// The bones of the upper arms. The LAST bones after each one are the lower arm, the hand and its three
// parts. The place is the left shoulder.
const int LEFT_ARM = 6;
const int RIGHT_ARM = 17;
const int LAST = 5;
const vec3 SHOULDER = vec3(0.169, 1.307, -0.050);

// How far the iris goes for one radian: a little less than the radius of the eye, so it stays between the lids.
const vec2 IRIS = vec2(0.0105, 0.0075);

varying flat vec3 tint;
varying float cloud;
varying vec3 place;
varying float wet;
#ifdef MIXED
varying flat float changed;
#endif

// How far the eyes are closed. The colors of a person give the rhythm, because the row can change.
float blink(int row) {
	vec3 colors = texelFetch(bones, ivec2(BONE_TEXELS + 1, row), 0).rgb + 3.0 * texelFetch(bones, ivec2(BONE_TEXELS + 2, row), 0).rgb;
	float own = fract(dot(colors, vec3(12.99, 78.23, 37.72)));
	float moment = mod(TIME + own * 30.0, 3.4 + own * 2.6);
	return smoothstep(0.0, 0.02, moment) * (1.0 - smoothstep(0.12, 0.15, moment));
}

void vertex() {
#ifdef MIXED
	changed = fract(INSTANCE_CUSTOM.w);
#endif
	int row = int(INSTANCE_CUSTOM.x + 0.5);
	int slot = int(UV.x + 0.5);
	int option = int(UV.y + 0.5);
	tint = slot == 0 ? vec3(1.0) : texelFetch(bones, ivec2(BONE_TEXELS + slot - 1, row), 0).rgb;
	if (slot == 0 && option == 0 && int(CUSTOM0.x) == HEAD && abs(COLOR.r - COLOR.b) < 0.3) {
		// The eyes are the only parts of the head with no slot. They get the color of the eyelid when a person sleeps or is dead, and
		// for a moment when a person blinks. Only the eyes of the model for near have the mark for that.
		bool closed = INSTANCE_CUSTOM.w > 0.5 && INSTANCE_CUSTOM.w < 1.5;
		float shut = closed ? 1.0 : UV.x > 0.2 ? blink(row) : 0.0;
		tint = mix(tint, texelFetch(bones, ivec2(BONE_TEXELS, row), 0).rgb, shut);
		COLOR.rgb = mix(COLOR.rgb, UV.x > 0.2 ? vec3(0.92, 0.82, 0.79) : vec3(0.80, 0.66, 0.61), shut);
	}
	if (slot == 0 && UV.x > 0.35) {
		// The iris, the pupil and the light in it slide over the ball of the eye. The normal keeps them on it.
		vec3 look = vec3(vec2(texelFetch(bones, ivec2(BONE_TEXELS, row), 0).a, texelFetch(bones, ivec2(BONE_TEXELS + 1, row), 0).a) * IRIS, 0.0);
		VERTEX += look - NORMAL * dot(NORMAL, look);
	}
	// The water makes the clothes, the hair and the skin darker, up to the height where it was. The body stands straight here.
	float line = texelFetch(bones, ivec2(BONE_TEXELS + 2, row), 0).a;
	float depth = texelFetch(bones, ivec2(BONE_TEXELS + 3, row), 0).a * (1.0 - smoothstep(line - 0.10, line + 0.05, VERTEX.y));
	wet = depth * (slot == 1 ? 0.35 : slot == 2 ? 0.7 : 1.0);
	cloud = cloud_light(MODEL_MATRIX[3].xz);
	if (option > 0 && ((int(INSTANCE_CUSTOM.y + 0.5) >> (option - 1)) & 1) == 0) {
		// This person does not have the part, so all its corners go to one point.
		VERTEX = vec3(0.0, 0.5, 0.0);
	} else {
		vec4 weights = CUSTOM0;
		if (INSTANCE_CUSTOM.w > 1.5) {
			// The camera is at the eyes, so only the arms and their sleeves show. All the rest goes into the two shoulders,
			// which are always outside of the picture.
			bool is_left = VERTEX.x > 0.0;
			int arm = is_left ? LEFT_ARM : RIGHT_ARM;
			int bone = int(CUSTOM0[0]);
			if (bone < arm || bone > arm + LAST) {
				VERTEX = is_left ? SHOULDER : SHOULDER * vec3(-1.0, 1.0, 1.0);
				weights = vec4(float(arm) + 0.999, 0.0, 0.0, 0.0);
			}
			for (int i = 0; i < 4; i++) {
				// The chest does not pull at the sleeve.
				int pull = int(weights[i]);
				weights[i] = pull < arm || pull > arm + LAST ? float(arm) + fract(weights[i]) : weights[i];
			}
		}
		follow_bones(weights, row, VERTEX, NORMAL);
	}

	// From far, a person is a little wider, most of all in the clothes, because they have the color. For the shadow the
	// number is below zero: a thinner body makes no spots of shadow on its own clothes.
	float wider = INSTANCE_CUSTOM.z;
	VERTEX += NORMAL * wider * (wider < 0.0 ? 1.0 : slot >= 3 ? 1.3 : slot == 2 ? 0.4 : 0.7);
	if (slot == 2) {
		// Black hair alone would look like dark dust.
		tint = mix(tint, vec3(0.52, 0.40, 0.30), 0.45 * smoothstep(0.0, 0.024, wider));
	}
	place = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
#ifdef MIXED
	// Up to 0.25 the new detail comes. After it, the old one goes.
	bool goes = changed > 0.25;
	float part = (changed - (goes ? 0.26 : 0.02)) / 0.2;
	if ((grain(FRAGCOORD.xy) < part) == goes) {
		discard;
	}
#endif
	vec3 color = COLOR.rgb * tint;
	if (!FRONT_FACING) {
		// The inside of the clothes.
		color *= vec3(0.62, 0.54, 0.56);
	}
	color *= mix(vec3(1.0), vec3(0.56, 0.58, 0.64), wet);
	// A person keeps the true colors at night, so that the player finds each one.
	ALBEDO = painted(clamp(color, 0.0, 1.0));
	EMISSION = ALBEDO * lamp_on(place, (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz, 0.5);
	FOG = person_air_at(place, CAMERA_POSITION_WORLD);
	ROUGHNESS = 1.0;
}

void light() {
	DIFFUSE_LIGHT += soft_light(NORMAL, LIGHT) * ATTENUATION * (LIGHT_IS_DIRECTIONAL ? cloud : room_light(place.xz)) * LIGHT_COLOR / PI;
}
