shader_type canvas_item;
render_mode unshaded;
// The same line as Outline.gdshader, for a picture that is drawn over something else, such as a panel.

uniform vec4 line_color : source_color = vec4(0.09, 0.07, 0.11, 1.0);
/** In texture pixels. */
uniform float width = 1.0;

void fragment() {
	vec2 pixel = TEXTURE_PIXEL_SIZE * width;
	float near = max(
		max(texture(TEXTURE, UV + vec2(pixel.x, 0.0)).a, texture(TEXTURE, UV - vec2(pixel.x, 0.0)).a),
		max(texture(TEXTURE, UV + vec2(0.0, pixel.y)).a, texture(TEXTURE, UV - vec2(0.0, pixel.y)).a));
	vec4 inside = texture(TEXTURE, UV);
	COLOR = vec4(mix(line_color.rgb, inside.rgb, inside.a), max(inside.a, near) * COLOR.a);
}
