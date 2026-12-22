shader_type canvas_item;
// A bar in a golden frame. What fills it flows, like fire, mist or lightning, in the colours of the painting.
// A medallion rides on its end; the emblem in it is a node on top.

uniform sampler2D clouds : filter_linear, repeat_enable, hint_default_black;
/** The size of the node, in pixels. The bar begins and ends this far from its sides. */
uniform vec2 size = vec2(680.0, 88.0);
uniform float margin = 48.0;
uniform float value : hint_range(0, 1) = 0.5;
uniform vec4 low : source_color = vec4(0.45, 0.16, 0.05, 1.0);
uniform vec4 high : source_color = vec4(1.0, 0.75, 0.25, 1.0);
uniform float flow = 1.0;
/** How much lightning runs through it. */
uniform float bolts = 0.0;

const float THICK = 11.0;
const vec3 GOLD_LIGHT = vec3(1.0, 0.86, 0.52);
const vec3 GOLD_DARK = vec3(0.42, 0.23, 0.07);
const vec3 INK = vec3(0.05, 0.035, 0.03);

float pill(vec2 p, float from, float to, float r) {
	return distance(p, vec2(clamp(p.x, from, max(from, to)), 0.0)) - r;
}

vec4 over(vec4 below, vec3 color, float alpha) {
	float both = alpha + below.a * (1.0 - alpha);
	return vec4((color * alpha + below.rgb * below.a * (1.0 - alpha)) / max(both, 0.0001), both);
}

void fragment() {
	vec2 p = UV * size - vec2(0.0, size.y * 0.5);
	float soft = fwidth(p.y);
	float from = margin, to = size.x - margin, tip = mix(from, to, value);
	float bar = pill(p, from, to, THICK);
	float beat = 0.85 + 0.15 * sin(TIME * 2.6);

	vec4 out_color = vec4(high.rgb, exp(-max(pill(p, from, tip, THICK), 0.0) / 8.0) * 0.55 * beat);
	out_color.a *= smoothstep(0.0, 14.0, min(min(UV.x * size.x, (1.0 - UV.x) * size.x), size.y * 0.5 - abs(p.y)));

	vec3 gold = mix(GOLD_LIGHT, GOLD_DARK, smoothstep(-THICK - 4.0, THICK + 4.0, p.y));
	// A pointed end on each side.
	float ends = min(abs(p.x - from + 14.0) * 0.75 + abs(p.y), abs(p.x - to - 14.0) * 0.75 + abs(p.y)) - 14.0;
	out_color = over(out_color, INK, 1.0 - smoothstep(1.5, 1.5 + soft, ends));
	out_color = over(out_color, gold, 1.0 - smoothstep(-0.5, -0.5 + soft, ends));
	out_color = over(out_color, mix(low.rgb, high.rgb, beat * 0.7), 1.0 - smoothstep(-7.0, -7.0 + soft, ends));

	out_color = over(out_color, INK, 1.0 - smoothstep(5.0, 5.0 + soft, bar));
	out_color = over(out_color, gold, 1.0 - smoothstep(3.2, 3.2 + soft, bar));
	out_color = over(out_color, INK, 1.0 - smoothstep(0.8, 0.8 + soft, bar));
	float inside = 1.0 - smoothstep(-0.6, -0.6 + soft, bar);
	out_color = over(out_color, low.rgb * 0.16 + INK, inside);

	float time = TIME * flow;
	float one = texture(clouds, vec2(p.x * 0.0042 - time * 0.11, p.y * 0.014 + time * 0.05)).r;
	float two = texture(clouds, vec2(p.x * 0.0085 - time * 0.21, p.y * 0.020 - time * 0.04 + 0.5)).r;
	float stream = smoothstep(0.15, 0.95, one * 0.6 + two * 0.4 + 0.25 * smoothstep(120.0, 0.0, tip - p.x));
	vec3 fill = mix(low.rgb, high.rgb, stream);
	fill += high.rgb * pow(stream, 5.0) * 0.7;
	float line = abs(p.y + (one - 0.5) * 26.0 + (two - 0.5) * 16.0);
	fill += vec3(0.75, 0.9, 1.0) * bolts * (exp(-line * 0.9) + 0.35 * exp(-line * 0.25)) * (0.7 + 0.3 * sin(TIME * 17.0));
	fill += vec3(0.30) * smoothstep(3.5, 0.0, abs(p.y + 6.5)) * 0.6;
	fill *= 0.72 + 0.28 * smoothstep(THICK, -2.0, p.y);
	out_color = over(out_color, fill, inside * (1.0 - smoothstep(tip, tip + soft, p.x)));

	float round_one = distance(p, vec2(tip, 0.0));
	out_color = over(out_color, high.rgb, exp(-max(round_one - 28.0, 0.0) / 6.0) * 0.6 * beat);
	out_color = over(out_color, INK, 1.0 - smoothstep(30.0, 30.0 + soft, round_one));
	out_color = over(out_color, mix(GOLD_LIGHT, GOLD_DARK, smoothstep(-26.0, 26.0, p.y)), 1.0 - smoothstep(28.0, 28.0 + soft, round_one));
	out_color = over(out_color, INK, 1.0 - smoothstep(25.0, 25.0 + soft, round_one));
	vec3 plate = mix(mix(low.rgb, high.rgb, 0.35 + 0.3 * two), low.rgb * 0.22, smoothstep(0.0, 25.0, round_one));
	out_color = over(out_color, plate, 1.0 - smoothstep(23.5, 23.5 + soft, round_one));
	COLOR = vec4(out_color.rgb, out_color.a * COLOR.a);
}
