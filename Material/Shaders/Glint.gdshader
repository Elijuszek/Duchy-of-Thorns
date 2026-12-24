shader_type canvas_item;
render_mode blend_add, unshaded;
// Gold that catches the light: now and then a small star with four points.

// How bright the day is, from 0 to 1. Set by DayNightCycle.
global uniform float daylight;

// From one to the next, and the share of that time in which it is seen.
uniform float seconds = 5.0;
uniform float share = 0.16;
// The share that is left at night.
uniform float night = 0.45;

varying flat float power;

void vertex() {
	float turn = fract(TIME / seconds + MODEL_MATRIX[3].x * 0.0137 + MODEL_MATRIX[3].y * 0.0171) / share;
	power = turn < 1.0 ? sin(turn * PI) * mix(night, 1.0, daylight) : 0.0;
	VERTEX *= step(0.02, power);
}

void fragment() {
	vec2 away = abs(UV - 0.5) * 2.0;
	float rays = (1.0 - away.x) * smoothstep(0.12, 0.0, away.y) + (1.0 - away.y) * smoothstep(0.12, 0.0, away.x);
	COLOR.a = min(rays + smoothstep(0.4, 0.0, length(away)), 1.0) * power * COLOR.a;
}
