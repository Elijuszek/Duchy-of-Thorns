shader_type canvas_item;
// Leaves in the wind. Only the corners of a sprite or tile move, so it costs almost nothing.
// A sprite bends from its origin, which is where it stands on the ground.

// How far the top moves, as a part of the height.
uniform float sway : hint_range(0.0, 0.2) = 0.02;
// For tiles: every corner moves this many pixels. Neighbours share their corners, so no gaps appear.
uniform float ripple = 0.0;
// From 0 to 1, while somebody walks through.
instance uniform float rustle = 0.0;

void vertex() {
	vec2 origin = MODEL_MATRIX[3].xy;
	float height = max(-VERTEX.y, 0.0);
	float phase = origin.x * 0.011 + origin.y * 0.007;
	float wind = sin(TIME * 1.1 - phase) + 0.45 * sin(TIME * 2.7 - phase * 2.3);
	vec2 corner = (MODEL_MATRIX * vec4(VERTEX, 0.0, 1.0)).xy;
	float wave = sin(TIME * 1.6 - corner.x * 0.021 - corner.y * 0.013) + 0.5 * sin(TIME * 3.1 + corner.x * 0.034);
	VERTEX.x += height * (sway * wind + 0.22 * rustle * sin(TIME * 24.0)) + ripple * wave;
}
