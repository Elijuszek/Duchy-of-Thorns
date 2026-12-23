shader_type canvas_item;
// The mist slowly turns and breathes.

uniform float drift = 0.012;
// What is behind it, so that its edge isn't seen.
uniform vec3 night : source_color = vec3(0.0392157, 0.0352941, 0.0705882);

void fragment() {
	vec2 wave = vec2(sin(UV.y * 9.0 + TIME * 0.21), cos(UV.x * 8.0 - TIME * 0.17));
	vec3 one = texture(TEXTURE, UV + wave * drift).rgb;
	vec3 two = texture(TEXTURE, UV - wave.yx * drift).rgb;
	float mixing = 0.5 + 0.5 * sin(TIME * 0.31 + UV.x * 5.0 - UV.y * 4.0);
	vec3 mist = mix(one, two, mixing);
	mist *= 1.0 + 0.16 * sin(TIME * 0.45 + UV.y * 7.0);
	vec2 far = abs(UV - 0.5);
	COLOR = vec4(mix(mist, night, smoothstep(0.38, 0.49, max(far.x, far.y))), 1.0);
}
