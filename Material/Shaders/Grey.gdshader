shader_type canvas_item;
// Takes the colour out of a picture, such as the icon of something that can't be bought.

uniform float brightness = 0.5;

void fragment() {
	COLOR.rgb = vec3(dot(COLOR.rgb, vec3(0.30, 0.59, 0.11)) * brightness);
}
