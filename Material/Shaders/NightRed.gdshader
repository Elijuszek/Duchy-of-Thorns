shader_type canvas_item;
// The night takes away most of all red and little of blue, so of two sides in a battle only the blue one would be seen.
// This gives characters their clear red back: the cloth and the edge of enemies, and not skin or leather.

// How bright the day is, from 0 to 1. Set by DayNightCycle.
global uniform float daylight;

// How many times as bright at night, and how clear a red has to be for that.
const float BOOST = 2.0;
const float SOME = 0.55;
const float CLEAR = 0.72;

void fragment() {
	float clear = 1.0 - max(COLOR.g, COLOR.b) / max(COLOR.r, 0.001);
	COLOR.rgb *= mix(mix(1.0, BOOST, smoothstep(SOME, CLEAR, clear)), 1.0, daylight);
}
