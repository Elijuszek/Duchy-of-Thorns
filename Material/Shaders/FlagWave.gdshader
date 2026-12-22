shader_type canvas_item;
// A flag in the wind. The pole is at the left edge of the picture, and there is empty room above and below for the waves.

// How far the loose end moves, in pixels.
uniform float height = 3.0;
uniform float speed = 6.0;

varying float phase;

void vertex() {
	phase = MODEL_MATRIX[3].x * 0.05;
}

void fragment() {
	vec2 texel = TEXTURE_PIXEL_SIZE;
	// Whole pixels, so it stays as sharp as the rest of the picture.
	vec2 place = floor((UV - REGION_RECT.xy) / texel);
	float loose = place.x * texel.x / REGION_RECT.z;
	float wave = place.x * 0.21 - TIME * speed + phase;
	float shift = height * (0.75 * smoothstep(0.0, 0.5, loose) * sin(wave) + 0.6 * loose * sin(place.x * 0.08 - TIME * speed * 0.43 + phase));
	vec2 from = REGION_RECT.xy + (place + vec2(0.5, 0.5 + round(shift))) * texel;
	bool outside = from.y < REGION_RECT.y || from.y > REGION_RECT.y + REGION_RECT.w;
	COLOR = outside ? vec4(0.0) : texture(TEXTURE, from) * vec4(vec3(1.0 + 0.28 * smoothstep(0.0, 0.3, loose) * cos(wave)), 1.0);
}
