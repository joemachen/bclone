// ⭐ The rain (A520, `specs/skies.md` §4; Joe, 2026-12-17: "rain effect"). A see-through layer over the map, shown only while a
// shower falls (VillageMap.Rain.cs: the showers are the calendar's, from the world's seed, and none fall in a dry year).
// Light by rule — the map must read through it (Non-Negotiable 1): fine cool strokes, sparse, a faint ring where each lands, and
// the lightest veil. The map is seen from above (A31), and the snowfalls' convention holds (A77): what is high is drawn up and to
// the left of where it lands, so a drop falls INTO the valley along the light's way, its streak shortening as it nears the ground,
// and lands in a ring — rain for the village, not down the player's screen. World-anchored; a cell holds at most one drop, and the
// cells are never smaller than CELL_PX on screen, so a far zoom is no denser than a near one. No particles and no CPU: the clock
// is the only thing that changes.

shader_type canvas_item;

// Each frame, from the map: how hard it rains (0–1), the zoom, where tile (0, 0)'s centre is on screen, the clock (the people's,
// wrapped at VillageMap.RainClockPeriod), the night's tint. Once: a drop's life — its fall (x) and its ring (y), seconds; the two
// together go a whole number of times into the clock's wrap.
uniform float falling = 0.0;
uniform float px_per_tile = 32.0;
uniform vec2 tile_origin_px = vec2(0.0);
uniform float clock_s = 0.0;
uniform vec2 drop_life = vec2(0.625, 0.375);
uniform vec3 night_tint = vec3(1.0);

// A cell a drop (tiles), never under CELL_PX on screen; the share of cells holding one in the heaviest shower.
const float CELL_TILES = 0.65;
const float CELL_PX = 18.0;
const float SHARE = 0.55;
// How far a drop's fall carries it across the map (tiles), its streak at the top of the fall (tiles), and the way it falls: the
// valley's light is from the upper left, so what is high lies up-left of its landing (as a snowflake from its shadow).
const float FALL_TILES = 0.9;
const float STREAK_TILES = 0.3;
const vec2 FALL_WAY = vec2(0.5432, 0.8396);
// The paint, as a snowflake's (A77): the streak's pale body and the cool ink edge round it, each with its strength; the ring's;
// the veil's.
const vec3 STREAK_SRGB = vec3(0.9, 0.93, 0.96);
const float STREAK_ALPHA = 0.6;
const vec3 EDGE_SRGB = vec3(0.3, 0.37, 0.46);
const float EDGE_ALPHA = 0.32;
const vec3 RING_SRGB = vec3(0.86, 0.9, 0.94);
const float RING_ALPHA = 0.45;
const vec3 VEIL_SRGB = vec3(0.55, 0.6, 0.66);
const float VEIL_ALPHA = 0.06;

varying vec2 local_px;

void vertex() {
	local_px = VERTEX;
}

float hash12(vec2 p) {
	vec3 p3 = fract(vec3(p.xyx) * 0.1031);
	p3 += dot(p3, p3.yzx + 33.33);
	return fract((p3.x + p3.y) * p3.z);
}

float seg_dist(vec2 p, vec2 a, vec2 b) {
	vec2 pa = p - a;
	vec2 ba = b - a;
	float h = clamp(dot(pa, ba) / dot(ba, ba), 0.0, 1.0);
	return length(pa - ba * h);
}

void fragment() {
	vec2 tile = (local_px - tile_origin_px) / px_per_tile;
	float cell = max(CELL_TILES, CELL_PX / px_per_tile);
	vec2 g = floor(tile / cell);
	float life = drop_life.x + drop_life.y;
	float width_px = clamp(0.04 * px_per_tile, 1.0, 2.0);
	float a_streak = 0.0;
	float a_edge = 0.0;
	float a_ring = 0.0;
	for (int j = -1; j <= 1; j++) {
		for (int i = -1; i <= 1; i++) {
			vec2 c = g + vec2(float(i), float(j));
			float t = clock_s / life + hash12(c * 0.731 + 4.7);
			float n = floor(t);
			if (hash12(c + vec2(n * 0.37, 9.1)) > SHARE * falling) {
				continue;
			}
			float u = (t - n) * life;
			vec2 lands = (c + vec2(hash12(c + n * vec2(17.31, 5.17)), hash12(c * 1.7 + n * vec2(3.1, 11.7)))) * cell;
			if (u < drop_life.x) {
				float f = u / drop_life.x;
				float high = 1.0 - f;
				vec2 head = lands - FALL_WAY * FALL_TILES * high;
				vec2 tail = head - FALL_WAY * STREAK_TILES * (0.45 + 0.55 * high);
				float d = seg_dist(tile, tail, head) * px_per_tile;
				float seen = smoothstep(0.0, 0.2, f);
				a_streak = max(a_streak, (1.0 - smoothstep(width_px * 0.5, width_px * 0.5 + 0.6, d)) * STREAK_ALPHA * seen);
				a_edge = max(a_edge, smoothstep(width_px * 0.5 - 0.2, width_px * 0.5 + 0.4, d) * (1.0 - smoothstep(width_px * 0.5 + 0.9, width_px * 0.5 + 1.6, d)) * EDGE_ALPHA * seen);
			} else {
				float r_t = (u - drop_life.x) / drop_life.y;
				vec2 dv = tile - lands;
				dv.y /= 0.55;
				float r_px = max((0.02 + 0.08 * r_t) * px_per_tile, 1.2 + 3.0 * r_t);
				float d = abs(length(dv) * px_per_tile - r_px);
				a_ring = max(a_ring, (1.0 - smoothstep(0.5, 1.3, d)) * RING_ALPHA * (1.0 - r_t));
			}
		}
	}

	// Over: the veil, the rings on it, the streaks on top — premultiplied.
	float veil = VEIL_ALPHA * falling;
	vec4 acc = vec4(VEIL_SRGB * veil, veil);
	acc = vec4(RING_SRGB * a_ring, a_ring) + acc * (1.0 - a_ring);
	acc = vec4(EDGE_SRGB * a_edge, a_edge) + acc * (1.0 - a_edge);
	acc = vec4(STREAK_SRGB * a_streak, a_streak) + acc * (1.0 - a_streak);
	COLOR = vec4(acc.rgb / max(acc.a, 1e-5) * night_tint, acc.a);
}
