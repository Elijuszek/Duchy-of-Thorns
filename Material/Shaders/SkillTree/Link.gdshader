shader_type canvas_item;
// Sparks that flow from a learned skill to the next one.

uniform float speed = 0.45;

void fragment() {
	float spark = fract(UV.x - TIME * speed);
	COLOR.rgb = COLOR.rgb * 0.85 + vec3(0.55) * smoothstep(0.80, 0.98, spark) * (1.0 - smoothstep(0.98, 1.0, spark));
}
