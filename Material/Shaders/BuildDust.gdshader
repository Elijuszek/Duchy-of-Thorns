shader_type canvas_item;
// Dust along the front of something that was just built: puffs that start on the ground, spread, rise a little and fade.

uniform vec3 tint : source_color = vec3(0.80, 0.72, 0.60);
uniform float strength = 0.95;
// From 0 to 1.
instance uniform float age = 0.0;
// Of the picture, in pixels. The ground is a little above its lower edge.
instance uniform vec2 size = vec2(56.0, 144.0);

// Between two puffs, and how many next to a place can reach it.
const float SPACING = 24.0;
const int REACH = 3;
const int ROWS = 2;
const float GROUND = 26.0;

varying flat float place_seed;

float random(float n) {
	return fract(sin(n * 91.345) * 47453.5453);
}

void vertex() {
	place_seed = MODEL_MATRIX[3].x * 0.37 + MODEL_MATRIX[3].y * 0.61;
}

void fragment() {
	vec2 place = UV * size;
	float left = 1.0 - age;
	float spread = 1.0 - left * left * left;
	float clear = 1.0;
	for (int n = -REACH; n <= REACH; n++) {
		float puff = floor(place.x / SPACING) + float(n);
		vec2 start = vec2((puff + 0.5) * SPACING, size.y - GROUND);
		if (start.x < SPACING * 1.5 || start.x > size.x - SPACING * 1.5) {
			continue;
		}
		for (int row = 0; row < ROWS; row++) {
			float seed = puff + place_seed + float(row) * 17.3;
			vec2 middle = start;
			middle.x += (random(seed) - 0.5) * SPACING * 1.2 + (start.x / size.x - 0.5) * 34.0 * spread;
			// The second row rises higher.
			middle.y -= float(row) * 10.0 + (4.0 + 26.0 * (random(seed + 0.3) + float(row))) * spread;
			float radius = mix(13.0, 22.0 + 14.0 * random(seed + 0.6), spread);
			float away = length((place - middle) * vec2(1.0, 1.2));
			clear *= 1.0 - 0.9 * left * smoothstep(radius, radius * 0.4, away);
		}
	}
	COLOR = vec4(tint * COLOR.rgb, (1.0 - clear) * strength * COLOR.a);
}
