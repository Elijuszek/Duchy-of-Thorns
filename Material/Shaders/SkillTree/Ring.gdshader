shader_type canvas_item;
// A glint that goes round the ring of a learned skill.

uniform float speed = 1.3;

void fragment() {
	vec2 place = UV - 0.5;
	float wave = 0.5 + 0.5 * cos(atan(place.y, place.x) - TIME * speed);
	COLOR.rgb += vec3(0.75) * pow(wave, 14.0);
}
