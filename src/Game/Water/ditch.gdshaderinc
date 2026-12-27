// Where the ground has a hole for a canal. The picture has the distance to the middle of the nearest ditch, in widths of
// the ditch. `DitchMap.cs` makes it, and `ChannelShape.Cut` is the same border.
uniform sampler2D ditch_map : repeat_disable, filter_linear, hint_default_white;
// The place of the picture and its size, in metres.
uniform vec4 ditch_area = vec4(0.0, 0.0, 1.0, 1.0);

const float DITCH_CUT = 1.04;

float ditch_side(vec2 place) {
	return textureLod(ditch_map, (place - ditch_area.xy) / ditch_area.zw, 0.0).r * 2.0;
}
