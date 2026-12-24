shader_type canvas_item;

// Cuts a square picture to a circle with a soft edge.
void fragment() {
	float away = distance(UV, vec2(0.5));
	COLOR.a *= 1.0 - smoothstep(0.5 - fwidth(away) * 1.5, 0.5, away);
}
