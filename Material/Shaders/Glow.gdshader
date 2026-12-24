shader_type canvas_item;
render_mode blend_add, unshaded;
// Light around a lamp, a window or a crystal. It pulses, and shines most at night.

// How bright the day is, from 0 to 1. Set by DayNightCycle.
global uniform float daylight;

uniform float strength = 0.6;
uniform float seconds = 2.4;
// The share that is left by day.
instance uniform float day = 0.0;

varying flat float power;

void vertex() {
	float phase = MODEL_MATRIX[3].x * 0.0137 + MODEL_MATRIX[3].y * 0.0171;
	power = strength * (0.82 + 0.18 * sin((TIME / seconds + phase) * TAU)) * mix(1.0, day, daylight);
	// Nothing is drawn while nobody would see it.
	VERTEX *= step(0.02, power);
}

void fragment() {
	COLOR.a *= power;
}
