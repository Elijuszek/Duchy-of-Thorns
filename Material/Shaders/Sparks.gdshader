shader_type canvas_item;
render_mode blend_add, unshaded;
// Small sparks that fly around the middle of the picture, or rise from the middle of its lower edge.

// How bright the day is, from 0 to 1. Set by DayNightCycle.
global uniform float daylight;

uniform vec3 tint : source_color = vec3(1.0, 0.5, 0.15);
uniform float speed = 0.1;
uniform bool rises = false;
// The share that is left by day.
uniform float day = 0.7;

const int SPARKS = 7;
const float RADIUS = 1.7;

varying float phase;

void vertex() {
	phase = fract(MODEL_MATRIX[3].x * 0.0137 + MODEL_MATRIX[3].y * 0.0171);
}

void fragment() {
	vec2 size = 1.0 / TEXTURE_PIXEL_SIZE;
	vec2 place = UV * size;
	float light = 0.0;
	for (int i = 0; i < SPARKS; i++) {
		float turn = float(i) / float(SPARKS) + phase;
		float seed = fract(sin(float(i) * 78.233 + phase * 9.0) * 43758.5453);
		vec2 middle;
		float bright;
		if (rises) {
			float age = fract(TIME * speed * (0.8 + 0.5 * seed) + turn);
			middle = vec2(size.x * (0.5 + 0.30 * age * age + 0.16 * sin(turn * 31.0 + TIME * 1.7) * age), size.y * (1.0 - age) - RADIUS);
			bright = (1.0 - age) * smoothstep(0.0, 0.08, age);
		} else {
			float angle = TAU * (TIME * speed + turn);
			middle = size * (0.5 + vec2(cos(angle), 0.4 * sin(angle)) * (0.32 + 0.12 * seed) + vec2(0.0, 0.10 * sin(TIME * 1.3 + turn * 17.0)));
			bright = 0.55 + 0.45 * sin(TIME * 4.0 + turn * 40.0);
		}
		float away = length(place - middle);
		light += (smoothstep(RADIUS, RADIUS * 0.4, away) + 0.25 * smoothstep(RADIUS * 3.5, 0.0, away)) * bright;
	}
	COLOR = vec4(tint * COLOR.rgb, min(light, 1.0) * mix(1.0, day, daylight) * COLOR.a);
}
