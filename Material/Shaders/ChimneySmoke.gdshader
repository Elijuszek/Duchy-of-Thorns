shader_type canvas_item;
// Smoke from a chimney: soft puffs that rise, grow and drift away. The chimney is at the lower left of the picture.

uniform vec3 tint : source_color = vec3(0.80, 0.79, 0.77);
uniform float strength = 0.55;
uniform float speed = 0.13;

const int PUFFS = 7;

varying float phase;

void vertex() {
	phase = fract(MODEL_MATRIX[3].x * 0.0137 + MODEL_MATRIX[3].y * 0.0171);
}

void fragment() {
	float cover = 0.0;
	for (int i = 0; i < PUFFS; i++) {
		float turn = float(i) / float(PUFFS) + phase;
		float age = fract(TIME * speed + turn);
		vec2 middle = vec2(0.22 + 0.42 * age * age + 0.05 * age * sin(turn * 31.0 + TIME * 0.7), 0.96 - 0.82 * age);
		// The picture is twice as tall as it is wide.
		float away = length((UV - middle) * vec2(1.0, 2.0));
		cover += smoothstep(mix(0.08, 0.30, age), 0.0, away) * (1.0 - age) * smoothstep(0.0, 0.08, age);
	}
	COLOR = vec4(tint * COLOR.rgb, min(cover, 1.0) * strength * COLOR.a);
}
