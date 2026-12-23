shader_type canvas_item;
// The paper around the map of stars, as if the map was painted on the page: the paint stops at the line of ink and is thin
// along it. Drawn over the edges of the map with the picture of the book, which has the same paper below. In pixels of the book.

uniform vec2 book = vec2(1198.0, 580.0);
// Left, top, right and bottom of the line.
uniform vec4 line = vec4(94.5, 35.5, 1159.5, 544.5);
// The square that is left out in every corner.
uniform float notch = 13.0;
// How far the paper shines through the paint.
uniform float wash = 30.0;
uniform vec3 ink : source_color = vec3(0.16, 0.08, 0.04);
uniform vec2 seal = vec2(166.0, 544.0);

void fragment() {
	vec2 place = UV * book;
	vec2 inside = min(place - line.xy, line.zw - place);
	float depth = min(min(inside.x, inside.y), max(inside.x, inside.y) - notch);
	// The stains of an empty part of the page make the paint uneven.
	float uneven = texture(TEXTURE, vec2(0.14, 0.2) + UV * vec2(0.3, 0.55)).g - 0.68;
	vec3 paper = COLOR.rgb;
	float thin = clamp(1.0 - (depth + uneven * 60.0) / wash, 0.0, 1.0);
	float cover = depth < 0.0 ? 1.0 : thin * thin * 0.85;
	// Paint that went into the paper.
	paper *= mix(vec3(1.0), vec3(0.72, 0.60, 0.62), depth < 0.0 ? exp(depth / 2.5) : 1.0);
	float stroke = 1.0 - smoothstep(0.5, 1.3, abs(depth));
	paper = mix(paper, ink, stroke * 0.85);
	cover = max(cover, stroke * 0.9);
	// The seal of wax lies on top.
	float wax = smoothstep(0.02, 0.12, COLOR.r - 1.6 * COLOR.g) * (1.0 - step(34.0, distance(place, seal)));
	COLOR = vec4(mix(paper, COLOR.rgb, wax), max(cover, wax));
}
