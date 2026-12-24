shader_type spatial;
// The light is worked out here in three flat steps, so no light nodes are needed and characters match the pixel art.
render_mode unshaded, cull_disabled, shadows_disabled;

// How bright the day is, from 0 to 1. Set by DayNightCycle.
global uniform float daylight;

// Vertex colours are sRGB. Alpha 0 marks cloth, which is tinted with this colour, and 0.9 marks metal, which shines.
instance uniform vec4 team_color : source_color = vec4(0.16, 0.27, 0.55, 1.0);
// How clear the edge in that colour is. Only troops have one.
instance uniform float accent = 0.0;

// From the upper left, in view space, like the light in the texture pack.
const vec3 LIGHT_DIRECTION = vec3(-0.45, 0.72, 0.53);
const vec3 SHADE = vec3(0.52, 0.56, 0.74);
const vec3 DEEP_SHADE = vec3(0.30, 0.32, 0.50);

// How near the sun is to a figure. Not far away, so its reflection runs along a flat blade that moves.
const float SUN_DISTANCE = 2.2;
const vec3 SKY = vec3(0.55, 0.66, 0.82);
const vec3 SUN = vec3(1.0, 0.95, 0.80);

// How far from the edge the accent goes, and how bright it is by day and at night, when the whole picture gets darker.
const float ACCENT_EDGE = 0.52;
const float ACCENT_DAY = 1.6;
const float ACCENT_NIGHT = 2.6;

void fragment() {
	vec3 base = pow(COLOR.rgb, vec3(2.2));
	base = mix(base * team_color.rgb * 1.5, base, step(0.5, COLOR.a));
	vec3 normal = normalize(NORMAL);
	float light = dot(normal, LIGHT_DIRECTION);
	vec3 tone = mix(DEEP_SHADE, SHADE, step(-0.12, light));
	tone = mix(tone, vec3(1.0), step(0.30, light));
	tone += 0.22 * step(0.90, light);
	ALBEDO = base * tone;
	if (COLOR.a > 0.8 && COLOR.a < 0.95) {
		vec3 place = VERTEX - NODE_POSITION_VIEW;
		// The sky, on what looks up.
		ALBEDO = mix(ALBEDO, SKY, 0.35 * daylight * step(0.45, reflect(vec3(0.0, 0.0, -1.0), normal).y));
		// The sun, halfway between the light and the camera.
		vec3 halfway = normalize(normalize(LIGHT_DIRECTION * SUN_DISTANCE - place) + vec3(0.0, 0.0, 1.0));
		float shine = dot(normal, halfway);
		ALBEDO = mix(ALBEDO, SUN, daylight * (0.55 * step(0.93, shine) + 0.45 * step(0.975, shine)));
		// A gleam that runs over it now and then, at another moment for every figure.
		float gleam = abs(place.x * 0.6 + place.y - mix(-2.0, 9.0, fract(TIME * 0.22 + NODE_POSITION_WORLD.x * 0.37)));
		ALBEDO = mix(ALBEDO, SUN, 0.75 * daylight * step(gleam, 0.05));
	}
	vec3 edge = team_color.rgb * mix(ACCENT_NIGHT, ACCENT_DAY, daylight);
	ALBEDO = mix(ALBEDO, edge, accent * 0.85 * step(ACCENT_EDGE, 1.0 - normal.z));
}
