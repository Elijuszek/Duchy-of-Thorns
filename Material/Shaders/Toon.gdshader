shader_type spatial;
// The light is worked out here in three flat steps, so no light nodes are needed and characters match the pixel art.
render_mode unshaded, cull_disabled, shadows_disabled;

// Vertex colours are sRGB. Alpha 0 marks cloth, which is tinted with this colour.
instance uniform vec4 team_color : source_color = vec4(0.16, 0.27, 0.55, 1.0);

// From the upper left, in view space, like the light in the texture pack.
const vec3 LIGHT_DIRECTION = vec3(-0.45, 0.72, 0.53);
const vec3 SHADE = vec3(0.52, 0.56, 0.74);
const vec3 DEEP_SHADE = vec3(0.30, 0.32, 0.50);

void fragment() {
	vec3 base = pow(COLOR.rgb, vec3(2.2));
	base = mix(base * team_color.rgb * 1.5, base, COLOR.a);
	float light = dot(normalize(NORMAL), LIGHT_DIRECTION);
	vec3 tone = mix(DEEP_SHADE, SHADE, step(-0.12, light));
	tone = mix(tone, vec3(1.0), step(0.30, light));
	tone += 0.22 * step(0.90, light);
	ALBEDO = base * tone;
}
