shader_type canvas_item;
// Makes a painting live: it slowly comes closer, stars twinkle in its sky, mist drifts between the things in it,
// and a fire or a spell flickers. Its depth picture says what is in front: 0 is near, 1 is the sky.

uniform sampler2D depth : filter_linear, repeat_disable, hint_default_white;
uniform float zoom = 0.05;

group_uniforms stars;
/** The tile of the skill tree: red is the moment of each star, green its colour and alpha its light. */
uniform sampler2D stars : filter_linear, repeat_enable, hint_default_transparent;
uniform float star_light = 0.0;
/** Stars fade out down to this height, from the top. */
uniform float star_horizon = 0.6;
uniform vec3 cold : source_color = vec3(0.72, 0.84, 1.0);
uniform vec3 warm : source_color = vec3(1.0, 0.88, 0.68);

group_uniforms mist;
uniform sampler2D clouds : filter_linear, repeat_enable, hint_default_black;
/** Two colours that flow into each other. Alpha is how thick it is. */
uniform vec4 mist_one : source_color = vec4(0.0);
uniform vec4 mist_two : source_color = vec4(0.0);
/** The depth at which it begins, and where it is thickest. */
uniform float mist_near = 0.15;
uniform float mist_far = 0.6;
/** How much of it goes up into the sky. */
uniform float mist_sky = 0.2;
uniform float mist_speed = 1.0;

group_uniforms glow;
uniform vec2 glow_place = vec2(0.5);
uniform float glow_size = 0.4;
uniform vec4 glow_color : source_color = vec4(0.0);
uniform float glow_speed = 1.0;

const float WIDE = 16.0 / 9.0;

vec3 star_tile(vec2 place, float moment) {
	vec4 star = texture(stars, place);
	float pace = 1.3 + 2.6 * fract(star.r * 7.31);
	float wave = 0.5 + 0.5 * sin(TIME * pace + star.r * TAU + moment);
	return mix(cold, warm, star.g) * star.a * mix(0.10, 1.5, wave * wave);
}

void fragment() {
	float size = 1.0 - zoom * (0.6 + 0.4 * sin(TIME * 0.10));
	vec2 uv = (UV - 0.5) * size + 0.5 + vec2(sin(TIME * 0.13), cos(TIME * 0.11)) * zoom * 0.08;
	vec2 square = uv * vec2(WIDE, 1.0);
	vec3 color = texture(TEXTURE, uv).rgb;
	float far = texture(depth, uv).r;
	float sky = smoothstep(0.965, 0.995, far);

	// Bright things in the sky, such as the moon, hide the stars.
	float dark = 1.0 - smoothstep(0.35, 0.80, max(color.r, max(color.g, color.b)));
	float high = 1.0 - smoothstep(star_horizon * 0.4, star_horizon, uv.y);
	// Some parts of the sky have fewer stars, which hides that the tile repeats.
	float many = smoothstep(0.25, 0.75, texture(clouds, square * 0.55 + 0.1).r);
	float few = smoothstep(0.25, 0.75, texture(clouds, square * 0.47 + 0.6).r);
	color += (star_tile(square * 1.35, 0.0) * many + star_tile(square.yx * 0.93 + 0.37, 2.0) * few) * 1.25 * sky * dark * high * star_light;

	float time = TIME * mist_speed;
	float one = texture(clouds, square * vec2(0.45, 0.80) + vec2(time * 0.022, time * 0.003)).r;
	float two = texture(clouds, square * vec2(0.80, 1.30) + vec2(-time * 0.015, time * 0.007) + 0.4).r;
	float puffs = smoothstep(0.22, 0.95, one * 0.62 + two * 0.38 + 0.12 * sin(time * 0.35 + uv.x * 4.0));
	float between = smoothstep(mist_near, mist_far, far) * mix(1.0, mist_sky, sky);
	vec4 mist = mix(mist_one, mist_two, smoothstep(0.3, 0.7, two));
	color = mix(color, mist.rgb, puffs * between * mist.a);

	float beat = TIME * glow_speed;
	float flicker = 0.55 + 0.25 * sin(beat * 5.1) * sin(beat * 3.3 + 1.0) + 0.20 * sin(beat * 1.7);
	float near = 1.0 - smoothstep(0.0, glow_size, distance(square, glow_place * vec2(WIDE, 1.0)));
	color += (color * 1.4 + 0.10) * glow_color.rgb * near * near * flicker * glow_color.a;

	// The alpha is kept, so that it fades with the screen.
	COLOR.rgb = color;
}
