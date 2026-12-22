shader_type canvas_item;
render_mode blend_add;
// The shine of a learned skill. With each level it is brighter, its rays are longer, and one more spark circles it.

const float SPARKS = 5.0;

// From 0 to 1, the part of its levels that is learned.
instance uniform float strength = 1.0;
// So they don't all shimmer at the same time.
instance uniform float phase = 0.0;

// A thin ray along x, that ends at reach.
float ray(vec2 place, float reach, float thin) {
	float along = max(1.0 - abs(place.x) / reach, 0.0);
	return along * along * exp(-abs(place.y) * thin / (0.25 + along));
}

void fragment() {
	vec2 place = UV * 2.0 - 1.0;
	float far = length(place);
	float light = 0.0;
	float rays = 0.0;
	if (far < 1.0) {
		float time = TIME + phase;
		float shimmer = 0.86 + 0.14 * sin(time * 1.7) * sin(time * 2.9 + 1.0);
		float edge = 1.0 - far;
		light = exp(-far * mix(4.6, 2.3, strength)) * mix(1.0, 2.7, strength) * edge;

		float turn = 0.06 * sin(time * 0.5);
		vec2 leaning = mat2(vec2(cos(turn), sin(turn)), vec2(-sin(turn), cos(turn))) * place;
		vec2 crossed = vec2(leaning.x + leaning.y, leaning.y - leaning.x) * 0.7071;
		float reach = mix(0.50, 1.0, strength) * shimmer;
		rays = (ray(leaning, reach, 30.0) + ray(leaning.yx, reach, 30.0)) * mix(1.0, 3.4, strength);
		rays += (ray(crossed, reach * 0.78, 40.0) + ray(crossed.yx, reach * 0.78, 40.0)) * strength * 2.2;
		rays *= edge;
		light *= shimmer;

		for (float i = 0.0; i < floor(strength * SPARKS + 0.5); i++) {
			float angle = time * (0.55 + 0.07 * i) + i * 6.2832 / SPARKS;
			vec2 spark = vec2(cos(angle), sin(angle)) * (0.46 + 0.05 * sin(time * 1.3 + i * 2.0));
			vec2 away = place - spark;
			rays += 0.0022 / (dot(away, away) + 0.0007) * smoothstep(0.24, 0.0, length(away)) * (0.7 + 0.3 * sin(time * 4.0 + i * 1.7));
		}
	}
	// The rays and sparks are nearly white, like the stars of the sky.
	COLOR = vec4(COLOR.rgb * light + mix(COLOR.rgb, vec3(1.0, 0.96, 0.88), 0.55) * rays, COLOR.a);
}
