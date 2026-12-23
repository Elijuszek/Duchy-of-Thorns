shader_type canvas_item;
// The worn edges of the pages around the map of stars, as if the map was painted on the whole page: the paint gets thin where
// the paper ends. Drawn over the edges of the map with the picture of the book, which is also below it. In pixels of the book.

uniform vec2 book = vec2(1212.0, 652.0);
// Left, top, right and bottom of the paint, and how round its corners are.
uniform vec4 page = vec4(92.0, 20.5, 1190.0, 631.5);
uniform float corner = 14.0;
// How far the paper shines through the paint.
uniform float wash = 11.0;
uniform vec2 seal = vec2(176.0, 616.0);

void fragment() {
	vec2 place = UV * book;
	vec2 half_size = (page.zw - page.xy) * 0.5;
	vec2 far = abs(place - (page.xy + page.zw) * 0.5) - half_size + corner;
	float depth = corner - length(max(far, 0.0)) - min(max(far.x, far.y), 0.0);
	// The stains of an empty part of the page make the paint uneven.
	float uneven = texture(TEXTURE, vec2(0.14, 0.2) + UV * vec2(0.3, 0.55)).g - 0.68;
	float thin = clamp(1.0 - (depth + uneven * 30.0) / wash, 0.0, 1.0);
	float cover = depth < 0.0 ? 1.0 : thin * thin;
	// The paint also went into the paper a little.
	vec3 paper = COLOR.rgb * mix(vec3(1.0), vec3(0.62, 0.50, 0.55), smoothstep(-3.0, 3.0, depth));
	// The seal of wax lies on top.
	float wax = smoothstep(0.02, 0.12, COLOR.r - 1.6 * COLOR.g) * (1.0 - step(34.0, distance(place, seal)));
	COLOR = vec4(mix(paper, COLOR.rgb, wax), max(cover, wax));
}
