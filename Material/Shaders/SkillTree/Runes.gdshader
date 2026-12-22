shader_type canvas_item;
// Light that goes round a ring of runes.

/** The middle of the ring in the picture. */
uniform vec2 middle = vec2(0.0, 1.0);
/** How many lights go round. */
uniform float lights = 3.0;
uniform float speed = 0.35;
uniform vec3 light_color : source_color = vec3(1.0, 0.82, 0.45);
varying vec2 place;

void vertex() {
	// A picture can be one quarter of the ring, turned.
	place = normalize(MODEL_MATRIX[0].xy) * (UV.x - middle.x) + normalize(MODEL_MATRIX[1].xy) * (UV.y - middle.y);
}

void fragment() {
	vec4 gold = texture(TEXTURE, UV);
	float wave = 0.5 + 0.5 * cos(atan(place.y, place.x) * lights - TIME * speed * lights);
	float light = pow(wave, 7.0);
	COLOR = vec4(mix(gold.rgb, light_color, light * 0.6), gold.a * (0.8 + 1.2 * light));
}
