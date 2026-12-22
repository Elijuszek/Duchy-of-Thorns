shader_type canvas_item;
// Twinkling stars. In the texture, red is the moment of each star, green its colour and alpha its light.

uniform float speed = 1.0;
uniform vec3 cold : source_color = vec3(0.72, 0.84, 1.0);
uniform vec3 warm : source_color = vec3(1.0, 0.88, 0.68);

void fragment() {
	vec4 star = texture(TEXTURE, UV);
	float pace = speed * (0.7 + 1.8 * fract(star.r * 7.31));
	float wave = 0.5 + 0.5 * sin(TIME * pace + star.r * TAU);
	COLOR = vec4(mix(cold, warm, star.g), star.a * mix(0.25, 1.35, wave * wave));
}
