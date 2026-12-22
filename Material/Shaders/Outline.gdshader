shader_type canvas_item;
render_mode unshaded, blend_disabled;
// Draws a dark line around a sprite, like the ones in the texture pack.

uniform vec4 line_color : source_color = vec4(0.09, 0.07, 0.11, 1.0);
/** In texture pixels. */
uniform float width = 1.0;

varying vec4 tint;

void vertex() {
	tint = COLOR;
}

void fragment() {
	vec2 pixel = TEXTURE_PIXEL_SIZE * width;
	float near = max(
		max(texture(TEXTURE, UV + vec2(pixel.x, 0.0)).a, texture(TEXTURE, UV - vec2(pixel.x, 0.0)).a),
		max(texture(TEXTURE, UV + vec2(0.0, pixel.y)).a, texture(TEXTURE, UV - vec2(0.0, pixel.y)).a));
	vec4 inside = texture(TEXTURE, UV);
	COLOR = vec4(mix(line_color.rgb, inside.rgb, inside.a), max(inside.a, near)) * tint;
}
