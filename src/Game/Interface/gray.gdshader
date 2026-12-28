shader_type canvas_item;

// What the city cannot build yet. A pale picture keeps its red roof and looks like another kind of building, so all color goes.
void fragment() {
	vec4 seen = texture(TEXTURE, UV);
	float light = dot(seen.rgb, vec3(0.3, 0.59, 0.11));
	COLOR = vec4(vec3(mix(light, 0.72, 0.3)), seen.a * 0.6);
}
