// ⭐ The cloud frame (A520, `specs/skies.md` §5; Joe, 2026-12-17: "cloud vignette around the edges when fully zoomed out (with
// medieval water paint style)"). At the farthest zoom, painted clouds gather round the view's edges, as the border of a manuscript
// map — and draw back as the player zooms in, gone two steps in (VillageMap.CloudFrameAt), so nothing at a play zoom is ever under
// them. ⛔ Not shadows on the land (Joe hated those, A67): a frame on the view, screen-anchored, never over its middle.
// Painted as the map is: a paper-white body, cool shade in its hollows, the wash pooled at its edge as a wash dries, a thin broken
// ink line round it, the paper's tooth. It drifts slowly on the people's clock, so it holds still while the village is paused.

shader_type canvas_item;

// Each frame, from the map: how far in the frame is (0 gone – 1 the farthest zoom), the layer's size, the clock, the night's tint.
uniform float strength = 0.0;
uniform vec2 size_px = vec2(1600.0, 1000.0);
uniform float clock_s = 0.0;
uniform vec3 night_tint = vec3(1.0);

// How far in the clouds reach at the farthest zoom, as a share of the view's short side (their billows reach about half again).
const float REACH = 0.15;
const vec3 PAPER_SRGB = vec3(0.975, 0.962, 0.93);
const vec3 SHADE_SRGB = vec3(0.8, 0.84, 0.88);
const vec3 WASH_SRGB = vec3(0.64, 0.7, 0.77);
const vec3 INK_SRGB = vec3(0.33, 0.38, 0.46);

varying vec2 local_px;

void vertex() {
	local_px = VERTEX;
}

float hash(vec2 p) {
	vec3 p3 = fract(vec3(p.xyx) * 0.1031);
	p3 += dot(p3, p3.yzx + 33.33);
	return fract((p3.x + p3.y) * p3.z);
}

float vnoise(vec2 p) {
	vec2 i = floor(p);
	vec2 f = fract(p);
	vec2 u = f * f * f * (f * (f * 6.0 - 15.0) + 10.0);
	return mix(mix(hash(i), hash(i + vec2(1.0, 0.0)), u.x), mix(hash(i + vec2(0.0, 1.0)), hash(i + vec2(1.0, 1.0)), u.x), u.y);
}

float fbm(vec2 p, int octaves) {
	float v = 0.0;
	float a = 0.5;
	for (int i = 0; i < octaves; i++) {
		v += a * vnoise(p);
		// Each octave turned and shifted, so no two share the lattice and no square shows.
		p = mat2(vec2(0.8, 0.6), vec2(-0.6, 0.8)) * p * 2.03 + vec2(1.7, 9.2);
		a *= 0.5;
	}
	return v;
}

void fragment() {
	float s = min(size_px.x, size_px.y);
	vec2 px = local_px;
	float dx = min(px.x, size_px.x - px.x) / s;
	float dy = min(px.y, size_px.y - px.y) / s;
	// A soft minimum: the corners sit deeper in cloud than the middles of the sides.
	float d = -log(exp(-dx * 14.0) + exp(-dy * 14.0)) / 14.0;
	// Zooming in, the clouds draw back to the edges rather than thinning to a haze over the map.
	float reach = REACH * mix(0.15, 1.0, strength);
	if (strength <= 0.0 || d > reach * 1.7) {
		COLOR = vec4(0.0);
	} else {
		vec2 q = px / s;
		vec2 drift = vec2(clock_s * 0.006, clock_s * 0.002);
		float n = fbm(q * 4.0 + drift, 5);
		// ⭐ Cost (A520's fps): the billows' edge is known from the broad noise alone, give or take the fine noise's 0.0075 and the
		// ink's width; beyond it the body and the ink are both 0, as they were before this test — so the fine noise, the tooth and
		// the ink are worked only inside it, and nothing drawn changes.
		if (d > reach * (0.45 + 1.1 * n) + 0.0075 + 2.0 / s) {
			COLOR = vec4(0.0);
		} else {
			float n2 = fbm(q * 9.0 - drift * 1.3 + 7.0, 5);
			float edge = reach * (0.45 + 1.1 * n) + 0.015 * (n2 - 0.5);
			float inside = edge - d;
			float aa = 1.2 / s;
			float body = smoothstep(-aa, aa, inside);
			// The wash pooled at the edge as it dried; the cool shade in the billows' hollows; the paper's tooth.
			float pool = 1.0 - smoothstep(0.0, 0.028, inside);
			float shade = smoothstep(0.52, 0.28, n2) * smoothstep(0.0, 0.06, inside);
			float tooth = vnoise(px * 0.45);
			vec3 col = mix(PAPER_SRGB, SHADE_SRGB, shade * 0.6);
			col = mix(col, WASH_SRGB, pool * 0.72);
			col *= 0.97 + 0.05 * tooth;
			// A thin ink line round it, broken by the paper.
			float ink = (1.0 - smoothstep(0.5 / s, 1.6 / s, abs(inside))) * smoothstep(0.25, 0.6, tooth) * 0.7;
			col = mix(col, INK_SRGB, ink * (1.0 - body * 0.5));
			float a = body * mix(0.82, 1.0, smoothstep(0.0, 0.08, inside));
			a = max(a, ink);
			COLOR = vec4(col * night_tint, a * smoothstep(0.0, 0.45, strength));
		}
	}
}
