shader_type canvas_item;
// A glow that breathes.

uniform float speed = 1.6;
uniform float low = 0.55;

void fragment() {
	COLOR.a *= mix(low, 1.0, 0.5 + 0.5 * sin(TIME * speed));
}
