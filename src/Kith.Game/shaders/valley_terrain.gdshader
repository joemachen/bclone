// THE VALLEY through the terrain shader (`specs/terrain-shader.md §5`, A22–A25): the lab's approved look on the real
// ground's mix, drawn by VillageMap's valley layer behind the map, behind the *paint the valley in watercolour* tick.
//
// One rect over the whole map. Outside the valley it is the map's Beyond; left of the before/after line it is the
// valley exactly as the bake draws it today; right of it, the new look: Joe's grass (grass_approved.tres) Multiply over
// the parchment and the painted ground kinds, the edges splatted and bled at A7's values, the snow on the season (A23),
// and the paper's grain on the ground only (A23, call 3 — paths, fields and everything standing are drawn over it).
//
// ⭐ THE LOOK IS NOT HERE. Every value comes from res://looks/grass_approved.tres and res://looks/terrain_lab.tres via
// VillageMap; the defaults below are placeholders, nothing more. The functions are the lab's own (terrain_lab and
// grass_antitile includes, unedited), so the valley draws what Joe approved in the lab.
//
// ⚠️ LEAN (Joe, A23): a painted kind is sampled only where its share can move a byte (VALLEY_SEEN), the snow's noise
// only while there is snow, and the before side of the line pays for one texture read.
shader_type canvas_item;

#include "res://shaders/grass_seasons.gdshaderinc"
#include "res://shaders/grass_antitile.gdshaderinc"
#include "res://shaders/terrain_lab.gdshaderinc"

// Where the valley is on the layer, in its own pixels: the rect ValleyTexture bakes, half a tile past the outermost
// tile centres (D338).
uniform vec2 valley_origin_px = vec2(0.0);
uniform vec2 valley_size_px = vec2(1.0);
uniform float px_per_tile = 16.0;

// Today's valley, the bake. ⚠️ Sampled nowhere since A489 deleted the before/after line (`split_u`, A25), which play never
// set: still declared because the map binds it and its probe asks that the compiled shader declares it and that it is bound
// (VillageMap.Watercolour.cs, the systems lane's) — theirs to drop with the binding.
uniform sampler2D valley_colour : hint_default_black, filter_linear, repeat_disable;

// The young share of the wood (R) and the iron share of the seam (G), beside the mix (ValleyTexture, A24).
uniform sampler2D ground_map_shares : hint_default_black, filter_linear, repeat_disable;
// The shares as they were before the last change, faded from by `ground_fade` as the mix is (A300).
uniform sampler2D ground_map_shares_from : hint_default_black, filter_linear, repeat_disable;

// The map's colours, sRGB-encoded as written.
uniform vec3 beyond_srgb = vec3(0.77, 0.71, 0.56);
uniform vec3 ground_srgb = vec3(0.902, 0.839, 0.690);

// The grass look (grass_approved.tres). Version mixing and the linear blend were rejected (D632) and are not here.
uniform float tiles_per_repeat = 63.0;
uniform float grass_strength = 0.8;
uniform bool macro_on = true;
uniform float macro_cycle_tiles = 85.0;
uniform float macro_strength_amount = 0.37;
uniform float macro_season_amount = 0.1;
uniform bool hex_on = true;
uniform float hex_sharpness = 8.5;
uniform bool height_blend = true;

// The terrain look (terrain_lab.tres; A7, A9). The coverage's fade is the lab's fake map's, not approved (§5.3).
uniform float coverage_fade = 0.25;
uniform float splat_sharpness = 5.5;
uniform float bleed_reach_tiles = 0.33;
uniform float bleed_scale_tiles = 0.3;
uniform vec3 snow_srgb = vec3(1.0);
uniform int snow_blend = 0;
uniform float snow_amount = 0.0;
uniform float snow_patchiness = 0.03;
uniform float snow_patch_tiles = 3.0;
uniform float grain_amount = 0.12;
uniform float grain_scale_tiles = 0.065;

// The ink and the pooling (A27–A28, `terrain-shader.md §7`; valley_watercolour.tres): a pen stroke on the river's bank —
// ⛔ only there: woods and seams are not outlined (Joe, A28: "the trees themselves have an outline, but the ground isn't
// outlined") — and the river's wash darker at its own edge. Off at 0 strength.
uniform vec3 ink_srgb = vec3(0.23, 0.18, 0.13);
uniform float ink_strength = 0.0;
uniform float ink_width_px = 1.8;
// The pen's pressure: how far the width swells and thins along the stroke (0 even, 1 from nothing to double), and how
// long one swell is, in tiles.
uniform float ink_pressure = 0.0;
uniform float ink_pressure_tiles = 2.5;
// Where the pressure is lowest the pen lifts: the share of the pressure's range under which the stroke breaks.
uniform float ink_lifts = 0.0;
// How far the ink's edge creeps into the paper's fibres, in screen pixels.
uniform float ink_feather_px = 0.0;
uniform float pool_strength = 0.0;
uniform float pool_width_px = 3.0;

// Winter with structure (A41, `terrain-shader.md §7` piece 4, as A26 call 3 settled it): the snow's peak below a blanket so
// it lies in patches; cool shadows on the drifts' down-right flanks; the river darker in its channel with an icy rim inside
// the bank. All scaled by the year's snow (snow_amount), so nothing here shows outside winter.
uniform float snow_peak = 1.0;
uniform vec3 snow_shadow_srgb = vec3(1.0);
uniform float snow_shadow_strength = 0.0;
uniform vec3 ice_srgb = vec3(1.0);
uniform float ice_width_tiles = 0.0;
uniform float ice_strength = 0.0;
uniform float river_winter_darken = 0.0;

// The river drawn (A45, `specs/river-drawn.md`): echo lines just inside the bank, the channel darker down the middle,
// ripples drifting downstream. Off at 0 strength, each. The river's own coordinates come from RiverTable — one row a
// step down its course (middle, half-width, distance down, lean), read once a water pixel.
uniform bool river_on = false;
// The hills (A66, `hill-edges.md`): baked once a valley at four texels a tile — R the height (water filled from the land
// beside it), G 1 where the sim calls a tile steep (`slope_steep_at`) and 0 elsewhere, both softened over half a tile so a
// line drawn from them is smooth. Light and shade from the upper left on every slope; steep banks darker; an inked lip
// along the top of each steep bank, on the steep mask's halfway line.
uniform bool hills_on = false;
uniform sampler2D heights_map : hint_default_black, filter_linear, repeat_disable;
uniform float hill_full_tilt_levels = 16.0;
// ⭐ The land's height drawn as a map (A265–A267, `specs/topography.md`; Joe's play note 3, his A on the mocks): a thin
// contour every `topo_step` levels, every `topo_index`th heavier; where they would crowd into a smear (a steep bank, zoomed
// out) the plain lines fade and short strokes down the slope tell it instead, on the ground the sim calls steep. Off by
// default — its own tick in Settings. ⛔ Not the everyday look: contours as the valley's look were refused (D740).
uniform bool topo_on = false;
uniform float topo_step = 10.0;
uniform int topo_index = 5;
uniform vec3 topo_ink = vec3(0.45, 0.29, 0.16);
uniform float topo_width_px = 1.3;
uniform float topo_strength = 0.75;
uniform float topo_hatch = 1.0;
// ⭐ The green ground (A68, `specs/green-ground.md`, Joe's C on a mock): the grass's own ground a green wash by height
// instead of the parchment, its hue turned by the land's shape and the light, the brush and the tuft marks laid along
// the contours, hachures down the steep banks. Placeholders, as every value here: the look is in valley_watercolour.tres.
uniform bool green_on = false;
uniform vec3 green_deep = vec3(0.5);
uniform vec3 green_low = vec3(0.5);
uniform vec3 green_mid = vec3(0.5);
uniform vec3 green_high = vec3(0.5);
uniform vec3 green_crest = vec3(0.5);
uniform vec3 green_warm = vec3(0.5);
uniform vec3 green_cool = vec3(0.5);
uniform vec3 green_spring = vec3(1.0);
uniform vec3 green_summer = vec3(1.0);
uniform vec3 green_autumn = vec3(1.0);
uniform vec3 green_winter = vec3(1.0);
uniform vec2 green_levels = vec2(0.0, 255.0);
uniform float green_flat_level = 90.0;
uniform float green_wander = 0.0;
uniform vec2 green_crest_turn = vec2(0.0);
uniform float green_hollow = 0.0;
uniform vec2 green_warm_turn = vec2(0.0);
uniform float green_cool_turn = 0.0;
uniform float green_steep = 0.0;
uniform float green_kinds_share = 0.0;
uniform vec2 green_wood = vec2(0.0, 1.0);
uniform float green_grass_share = 1.0;
uniform float brush_strength = 0.0;
uniform vec2 brush_tiles = vec2(0.9, 0.07);
uniform float tuft_strength = 0.0;
uniform float tuft_cell_tiles = 1.0;
uniform vec2 tuft_length_tiles = vec2(0.22, 0.42);
uniform float tuft_share = 0.7;
uniform float tuft_width_px = 1.2;
uniform float tuft_fade_px = 14.0;
// The hachures (A68): one stroke a texel, baked once a world (VillageMap.HillHachures) - RG where it starts, from the
// texel's own centre, in quarter-texels; B its direction; A its length, 0 where no stroke is near. Read unfiltered.
uniform sampler2D hachure_map : hint_default_black, filter_nearest, repeat_disable;
uniform float hachure_texels_per_tile = 8.0;
uniform float hachure_strength = 0.0;
uniform float hachure_width_share = 0.7;
uniform float hachure_fade_px = 10.0;
// ⭐ The painted paths (A72, `specs/painted-paths.md`): the worn tracks painted into the ground from a field baked once a
// network (VillageMap.PathField) — R the signed distance to a track's edge (path_field_range, tiles, inside negative), G
// its half-width (thousandths of a tile), B packed. Off until a field is handed over: unset, it reads "inside" everywhere.
uniform bool paths_on = false;
uniform sampler2D path_map : hint_default_black, filter_linear, repeat_disable;
uniform vec2 path_field_range = vec2(-0.25, 0.6);
uniform vec3 path_worn_srgb = vec3(0.85, 0.78, 0.61);
uniform vec3 path_packed_srgb = vec3(0.82, 0.73, 0.54);
uniform vec3 path_halo_srgb = vec3(0.72, 0.68, 0.42);
uniform vec2 path_halo_tiles = vec2(0.1, 0.14);
uniform vec2 path_halo_strength = vec2(0.45, 0.45);
uniform vec2 path_mottle = vec2(0.2, 0.08);
uniform vec2 path_rim = vec2(0.16, 0.07);
uniform float path_ruts = 0.07;
uniform float path_wobble_tiles = 0.035;
uniform float path_pen_strength = 0.0;
uniform float path_pen_worn_share = 0.5;
uniform float path_pen_width_share = 0.65;
uniform float path_pen_fade_px = 14.0;
uniform float path_snow_clear = 0.65;
// ⭐ The trampled trail (A82, `painted-paths.md §3.5`; Joe's concept sheet 08, tier II, then "Build it"): lightly worn ground
// is grass flattened and yellowed, not bare — path_trail x how far it turns toward the halo's yellow, y and z the noise over
// which the earth shows in flecks, w how bare a fleck is; path_trail_feet the two foot-lines the flecks keep to (x and y
// across the lane, 0 one edge to 2 the other; z their width). Packed ground stays A72's worn footpath (tier III).
uniform vec4 path_trail = vec4(0.55, 0.5, 0.75, 0.75);
uniform vec3 path_trail_feet = vec3(0.55, 1.45, 0.22);
// The paths' fade (art piece (a), `path-crossfade.md`): the old network's field blended to the new one's.
#include "res://shaders/path_fade.gdshaderinc"
// ⭐ The roads (A391, `specs/paving-art.md`, Joe: "All as recommended", A337): gravel a fine pale grit, cobbles to the edge,
// a clean join, a stretch being paved staked out with string and pegs and a heap of stone, an unused road ageing. Laid where
// the path is painted, at the width it wore to. pave_map is a texel a tile (VillageMap.PavingField): R gravel laid, G cobble
// laid, B staked, A how far the road has aged (the wear faded under the stone) — linear, so a grade's edge is the tile's edge
// at a half. pave_map_from is what showed before the last change, pave_fade how far toward pave_map (a tile laid fades in).
uniform bool pave_on = false;
uniform sampler2D pave_map : hint_default_black, filter_linear, repeat_disable;
uniform sampler2D pave_map_from : hint_default_black, filter_linear, repeat_disable;
uniform float pave_fade = 1.0;
// The stones fade to their average between these px a tile, so nothing shimmers far out.
uniform vec2 pave_detail_px = vec2(16.0, 34.0);
// x the grit's grain, y a cobble's cell, in tiles.
uniform vec2 pave_cells = vec2(0.022, 0.072);
uniform vec3 pave_gravel_srgb = vec3(0.765, 0.735, 0.665);
uniform vec3 pave_cobble_srgb = vec3(0.60, 0.585, 0.56);
uniform vec3 pave_cobble_warm_srgb = vec3(0.69, 0.62, 0.53);
uniform vec3 pave_cobble_far_srgb = vec3(0.56, 0.53, 0.49);
uniform vec3 pave_joint_srgb = vec3(0.36, 0.32, 0.27);
uniform vec3 pave_string_srgb = vec3(0.95, 0.91, 0.80);
uniform vec3 pave_peg_srgb = vec3(0.30, 0.21, 0.14);
uniform vec3 pave_moss_srgb = vec3(0.47, 0.53, 0.31);
// ⭐ A made road (A481, Joe's pick B of the roads' read, D1223: *"its not clear which paths have been painting and which ahvent
// been painted"*): a laid road is drawn this many tiles wider each side than the path it was laid on, its pen firmer — x its
// width times the path's pen close in (1 far out, where the pen is already most of a road), y its strength — and seen at every
// zoom; a stretch staked out is chalked this pale over the road's coming width, between its red strings. 0 widens nothing.
uniform float pave_widen = 0.0;
uniform vec2 pave_road_pen = vec2(1.0, 0.0);
uniform vec3 pave_staked_ground_srgb = vec3(0.93, 0.90, 0.82);
// Winter on cobbles: x how much of the untrodden snow lies in the joints, y how much the stones clear beyond a track.
uniform vec2 pave_snow = vec2(0.9, 0.55);
// The heaps of stone at the works (S3: a stretch's site, its delivered stone less what is laid): xy where (the ground's
// corner coordinates), z the radius in tiles, w 0 cobble stones, 1 gravel.
uniform vec4 pave_heaps[16];
uniform int pave_heap_count = 0;

// The nearest and second-nearest of a jittered lattice's points, cells `cell` tiles across.
void pave_voronoi(vec2 p, float cell, uint salt, out vec2 centre, out ivec2 id, out float d1, out float d2) {
    vec2 q = p / cell;
    vec2 base = floor(q);
    d1 = 1e9;
    d2 = 1e9;
    centre = vec2(0.0);
    id = ivec2(0);
    for (int j = -1; j <= 1; j++) {
        for (int i = -1; i <= 1; i++) {
            ivec2 c = ivec2(base) + ivec2(i, j);
            vec2 at = (vec2(c) + 0.15 + 0.7 * vec2(at_rand(c, salt), at_rand(c, salt + 1u))) * cell;
            float d = length(p - at);
            if (d < d1) {
                d2 = d1;
                d1 = d;
                centre = at;
                id = c;
            } else if (d < d2) {
                d2 = d;
            }
        }
    }
}

// A stone's colour: grey, warm or cool by the stone, round in the light from the upper left; the joint between, dark.
vec3 pave_stone(vec2 p, vec2 centre, ivec2 id, float d1, float d2, float cell, vec3 grey, vec3 warm, float joint_w, float aa,
        uint salt, out float stone) {
    float r1 = at_rand(id, salt + 5u);
    float r2 = at_rand(id, salt + 6u);
    vec3 base = mix(grey, warm, r1) * (0.86 + 0.24 * r2);
    float lit = 1.0 + 0.36 * dot((p - centre) / cell, vec2(-0.707, -0.707));
    stone = smoothstep(joint_w - aa, joint_w + aa, d2 - d1);
    // a darker crescent toward the joint on the stone's lower right
    float rim = smoothstep(0.0, joint_w * 3.0, d2 - d1);
    return mix(pave_joint_srgb, base * lit * mix(0.88, 1.0, rim), stone);
}

// The road layers at a point of the ground: the last change faded in.
// ⭐ A heap's light (A394, Joe: *"what is that circle that has gravel? that doesnt look like a path"*): `d` is the place in heap
// radii from its middle. A cone at gravel's slope, its crown rounded, lit from the upper left as the map is: the near flank
// bright, the far one in shade, so it stands up off the ground instead of lying on it as a disc.
float pave_heap_light(vec2 d) {
    float r = length(d);
    vec2 dir = r > 1e-4 ? d / r : vec2(0.0);
    vec3 normal = normalize(vec3(dir * 0.55 * smoothstep(0.0, 0.5, r), 1.0));
    vec3 sun = normalize(vec3(-0.55, -0.6, 0.6));
    return 0.62 + 0.38 * clamp(dot(normal, sun), 0.0, 1.0) / sun.z;
}

vec4 pave_at(vec2 corner_at) {
    vec2 uv = corner_at / ground_map_tiles;
    return mix(textureLod(pave_map_from, uv, 0.0), textureLod(pave_map, uv, 0.0), pave_fade);
}
// ⭐ The snow lying from its snowfalls (A76, `specs/snowfall.md`): snow_amount is now how much has fallen, not the
// calendar's ramp. A frost first (snow_dust: whole by x, strength y + z where its gentle unevenness is fullest), then drifts
// whose threshold is read off the land (snow_drift: x a unit of the crest, y the light's tilt, z the year's patch noise,
// w the edge's softness): hollows and slopes turned from the light fill first, crests and lit slopes last, and the thaw
// clears them in that order reversed. snow_year shifts the patch noise so each winter's shapes are its own.
uniform float snow_year = 0.0;
uniform vec3 snow_dust = vec3(0.45, 0.22, 0.2);
uniform vec4 snow_drift = vec4(0.35, 0.75, 0.35, 0.13);
uniform vec2 snow_drift_gain = vec2(1.35, 0.12);
// ⭐ The snow settling by the land's shape (A77, Joe: "the snow on the map should 'contour' the map heights/depths in a way
// that shows it settling in a 'natural' way"): snow_land x the snow line (the high ground whitens first, so the snow's edge
// follows the heights and the thaw draws it back uphill), y the steep banks shedding it, z the drift's painted edge (px either
// side of the contour), w how much of the drift is that edge rather than A76's soft field; snow_relief x how quickly a slope
// turned from the light washes toward the snow's cool shadow colour (at snow_shadow_strength — A41's cool shadows, now read
// off the land, not the patch noise; a mix toward a colour, never a grey: A67), y the contour brush showing through the
// snow, z the pool where the ground's wash meets the snow — the wash's own pigment gathered at its edge as it dried, so the
// snow's edge is drawn along the land's contours.
uniform vec4 snow_land = vec4(0.0, 0.0, 2.5, 0.0);
uniform vec3 snow_relief = vec3(0.0);
uniform float hill_lip_strength = 0.8;
uniform float hill_lip_width_share = 0.8;
uniform sampler2D river_table : hint_default_black, filter_linear, repeat_disable;
uniform float river_rows = 1.0;
uniform vec2 river_along = vec2(1.0, 0.0);
uniform vec2 river_across = vec2(0.0, 1.0);
uniform float river_offset = 0.0;
uniform float channel_strength = 0.0;
uniform float echo_strength = 0.0;
uniform float echo_width_share = 0.5;
// The raw water weight at each echo's depth on a straight bank (VillageMap.BankWeightAt), and the depths, in tiles.
uniform vec2 echo_levels = vec2(0.7, 0.9);
uniform vec2 echo_tiles = vec2(0.15, 0.32);
uniform float echo_lifts = 0.5;
uniform float echo_dash_tiles = 1.2;
uniform float echo_fade_px = 3.0;
// ⭐ The bridge in the stream (A370, `river-drawn.md §10`): round each post a bridge stands on in the water, a pale crescent
// upstream, a short wake of dashes below sliding down on the ripples' clock, the ripples cleared in its lee, and the echo lines
// broken at the deck. Posts and bridges come in two float rows (VillageMap.WakeTablesOf); off until the map hands them over.
uniform bool wake_on = false;
uniform sampler2D wake_posts : filter_nearest, repeat_disable;
uniform sampler2D wake_bridges : filter_nearest, repeat_disable;
uniform int wake_bridge_count = 0;
uniform float wake_strength = 0.0;
uniform float wake_length_tiles = 1.8;
uniform float wake_pillow = 1.0;
uniform float wake_lee = 1.0;
uniform float wake_echo_break = 1.0;
// ⭐ The water parts round each post (A518, `river-drawn.md §11`; Joe: "where the bridge supports in the water make the currents
// change, we shouldn't see the typical, normal flow currents"): the ripples follow streamlines that part at a post's nose and hug
// its flanks (wake_part, 0 to 1); below it eddies are shed off each side by turns and drift away turning (wake_eddies, their ink);
// and the wake's straight arms are kept to the first wake_arm_share of its length, so they no longer read as the river's own lines.
uniform float wake_part = 0.0;
uniform float wake_eddies = 0.0;
uniform float wake_arm_share = 1.0;
uniform float ripple_strength = 0.0;
uniform float ripple_width_px = 1.0;
uniform vec2 ripple_cell_tiles = vec2(1.6, 0.6);
uniform float ripple_share = 0.45;
uniform vec2 ripple_length_tiles = vec2(0.5, 0.9);
uniform float ripple_bow_tiles = 0.06;
uniform float ripple_bank_tiles = 0.35;
// The raw water weight a straight bank has ripple_bank_tiles inside it (VillageMap.BankWeightAt): the ripples keep to
// water weighed above it, so they keep off the drawn bank itself, step for step, whatever the table's smoothed middle does.
uniform float ripple_bank_level = 0.93;
uniform float ripple_drift = 0.35;
uniform float ripple_life_s = 6.0;
uniform float ripple_fade_px = 12.0;
uniform int ripple_repeat_cells = 256;
// The view's clock (never the sim's): real seconds while the game runs, still while it is paused (A26 call 2), the same
// at every speed (A45 call 1), wrapped at flow_period_s — a whole number of lives and of cells' drift, so no jump.
uniform float flow_seconds = 0.0;
uniform float flow_period_s = 1170.0;

// Hex lattice vertices per repeat: the grass's own (grass_lab.gdshader's HEX_PER_REPEAT).
const float VALLEY_HEX_PER_REPEAT = 2.0;
// A share below this moves no byte of the colour (under half a level of 255), so the kind's painting is not read.
const float VALLEY_SEEN = 0.002;

varying vec2 local_px;

void vertex() {
    local_px = VERTEX;
}

// A share sharpened at the splat's power, the way every land edge meets (A22: young wood and iron are shares, not
// the lab's pick, so they meet their neighbour as a splatted edge rather than a hard line).
float valley_share(float s, float k) {
    float a = pow(s, k);
    float b = pow(1.0 - s, k);
    return a / max(a + b, 1e-6);
}

// How far this pixel lies, in screen pixels, from where a share crosses one half — that share's own contour, which is
// where the colour changes kind. The share's slope on screen turns its distance from a half into pixels, so a line drawn
// at a fixed distance is the same width at every zoom.
float valley_px_from_half(float share) {
    vec2 slope = vec2(dFdx(share), dFdy(share));
    return abs(share - 0.5) / max(length(slope), 1e-5);
}

// ⭐ An ink stroke on a contour (A28, Joe: "i want it to look like actual ink"), how dark it lies at this pixel, 0 to 1.
// Three things a pen does that a vector line does not: its PRESSURE swells and thins the stroke along its length, and the
// ink is a touch denser where it is laid thick; where the pressure is lightest the pen LIFTS and the stroke breaks; and
// its edge FEATHERS into the paper's fibres, ragged at a pixel's scale. All three are world-anchored noise, so the stroke
// holds still on the land as the view pans, and is the same stroke every time a place is seen.
// The pen itself, for the bank and its echoes (A45): a width, how long a swell of pressure is, where it lifts, and a salt
// so each line breaks in its own places.
float valley_pen(vec2 tile, float px_away, float width_px, float pressure_tiles, float lifts, uint salt) {
    float pressure = at_value_noise(tile / max(pressure_tiles, 1e-3), salt);
    float width = width_px * max(0.0, 1.0 + ink_pressure * (2.0 * pressure - 1.0));
    float lifted = smoothstep(lifts, lifts + 0.12, pressure);
    // Fibres about two and a half screen pixels across, wherever the zoom: the paper's scale, not the land's.
    float fibre = (at_value_noise(tile * px_per_tile / 2.5, 92u) - 0.5) * 2.0 * ink_feather_px;
    float edge = 0.5 * width;
    float body = 1.0 - smoothstep(edge - 0.5, edge + 0.5 + ink_feather_px, px_away + fibre);
    return body * lifted * mix(0.8, 1.0, pressure);
}

float valley_ink_stroke(vec2 tile, float px_away) {
    return valley_pen(tile, px_away, ink_width_px, ink_pressure_tiles, ink_lifts, 91u);
}

// ⭐ The ripples (A45, `river-drawn.md §4.3`), how dark at this pixel, 0 to 1: short bowed pen marks laid on a grid in the
// river's own coordinates — `down` the river and `across` it, in tiles — that drifts downstream with the clock. Each cell
// holds a ripple for a life of `ripple_life_s`, fading in over its first third and out over its last, drawn anew each
// life, so the water is never a conveyor belt. One cell is asked: a ripple never leaves its own.
// `gain` (A518): how fast `across` changes against the river's own across here — 1 on open water, more or less where the water
// parts round a post — so a ripple is drawn the same width on screen however the streamlines are squeezed.
float valley_ripples(float down, float across, float water, float gain) {
    float u = down - ripple_drift * flow_seconds;
    float ci = floor(u / ripple_cell_tiles.x);
    float cj = floor(across / ripple_cell_tiles.y);
    vec2 local = vec2(u - ci * ripple_cell_tiles.x, across - cj * ripple_cell_tiles.y);
    // The cell's place down the river, wrapped at ripple_repeat_cells: the clock's wrap moves the grid that many cells.
    float repeat = float(ripple_repeat_cells);
    int im = int(ci - repeat * floor(ci / repeat));
    ivec2 cell = ivec2(im, int(cj));
    float age = flow_seconds / ripple_life_s + at_rand(cell, 81u);
    int lives = max(1, int(round(flow_period_s / ripple_life_s)));
    int life = int(floor(age)) % lives;
    ivec2 drawn = ivec2(im + ripple_repeat_cells * life, int(cj));
    if (at_rand(drawn, 82u) >= ripple_share) {
        return 0.0;
    }

    float len = mix(ripple_length_tiles.x, ripple_length_tiles.y, at_rand(drawn, 83u));
    float cu = mix(0.5 * ripple_length_tiles.y, ripple_cell_tiles.x - 0.5 * ripple_length_tiles.y, at_rand(drawn, 84u));
    float margin = ripple_bow_tiles + 0.1;
    float cw = mix(margin, ripple_cell_tiles.y - margin, at_rand(drawn, 85u));
    float bow = at_rand(drawn, 86u) < 0.5 ? -ripple_bow_tiles : ripple_bow_tiles;
    float x = (local.x - cu) / (0.5 * len);
    if (abs(x) >= 1.0) {
        return 0.0;
    }

    float rise = 1.0 - x * x;
    float px_away = abs(local.y - (cw + bow * rise)) * px_per_tile / gain;
    float edge = 0.5 * ripple_width_px * sqrt(rise);
    float body = 1.0 - smoothstep(edge - 0.5, edge + 0.5, px_away);
    float f = fract(age);
    float lived = smoothstep(0.0, 1.0 / 3.0, f) * (1.0 - smoothstep(2.0 / 3.0, 1.0, f));
    float off_bank = smoothstep(ripple_bank_level, 1.0, water);
    return body * lived * off_bank;
}

// ⭐ The water round a bridge's posts (A370, `river-drawn.md §10`), at a water pixel `corner` with the river's own `down` and
// `across` there: x the wake's dashes, y the lee (how much of the ripples to clear), z the crescent upstream, w the echo lines'
// share kept beside a deck. Each post's own down and across are read from the table exactly as the pixel's are, so the wake
// bends with the river. Only the bridges whose box holds the pixel are asked, and only their posts.
// ⭐ A518: `part` gathers how the posts part the water here — x what to add to the ripples' `across`, yz how that addition changes
// with down and across — and the eddies shed below each post go into x with the wake's dashes.
vec4 valley_wake(vec2 corner, float down, float across, inout vec3 part) {
    vec4 w = vec4(0.0, 0.0, 0.0, 1.0);
    for (int b = 0; b < wake_bridge_count; b++) {
        vec4 box = texelFetch(wake_bridges, ivec2(3 * b, 0), 0);
        if (corner.x < box.x || corner.y < box.y || corner.x > box.z || corner.y > box.w) {
            continue;
        }

        // The echo lines break where the deck crosses them: faded within about half a tile of its line.
        vec4 deck = texelFetch(wake_bridges, ivec2(3 * b + 1, 0), 0);
        vec2 ab = deck.zw - deck.xy;
        float t = clamp(dot(corner - deck.xy, ab) / max(dot(ab, ab), 1e-4), 0.0, 1.0);
        w.w = min(w.w, mix(1.0, smoothstep(0.45, 0.95, length(corner - (deck.xy + ab * t))), wake_echo_break));

        vec4 range = texelFetch(wake_bridges, ivec2(3 * b + 2, 0), 0);
        int first = int(range.x + 0.5);
        int last = first + int(range.y + 0.5);
        for (int i = first; i < last; i++) {
            vec4 post = texelFetch(wake_posts, ivec2(i, 0), 0);
            float len = wake_length_tiles * (0.55 + post.w);
            float reach = len + post.w + 0.6;
            if (distance(corner, post.xy) > reach) {
                continue;
            }

            vec4 row = textureLod(river_table, vec2((dot(post.xy, river_along) + river_offset) / river_rows, 0.5), 0.0);
            float da = across - (dot(post.xy, river_across) - row.x) * row.w;
            float dd = down - row.z - post.z;

            // ⭐ A518: the streamlines round the post — the ripples' across becomes ψ = da (1 − r²^−k) about an ellipse a tenth of a
            // tile round the post (r² ≥ 1 outside it): a line that would meet the post is drawn along its flank, the rest bow out
            // and close again below. k under 1 so the parting reaches a little way out, not only the post's skin; faded out well
            // inside the reach, so nothing steps where the next post's pixels stop asking this one.
            if (wake_part > 0.0) {
                float dc = dd + post.z;
                float ea = post.z + 0.1;
                float eb = post.w + 0.1;
                float r2 = (dc / ea) * (dc / ea) + (da / eb) * (da / eb);
                float k = 0.6;
                float inv = pow(max(r2, 1.0), -k);
                float slope = r2 > 1.0 ? da * k * inv / r2 : 0.0;
                float near = wake_part * (1.0 - smoothstep(0.35 * reach, 0.75 * reach, length(vec2(dc, da))));
                part.x += near * (-da * inv);
                part.yz += near * vec2(slope * 2.0 * dc / (ea * ea), -inv + slope * 2.0 * da / (eb * eb));
                // Inside the ellipse every streamline has closed onto the post: no ripple drawn there at all (into the lee).
                w.y = max(w.y, near * (1.0 - smoothstep(0.8, 1.0, r2)));
            }

            // Two arms opening downstream from the post's sides, wider for a wider post; dashes sliding on the ripples' clock.
            // ⭐ A518: drawn only down the first wake_arm_share of the wake; the eddies take it on from there.
            float arm = 0.8 * post.w + mix(0.2, 0.32, clamp(post.w * 2.5, 0.0, 1.0)) * max(dd, 0.0);
            if (dd > 0.0 && dd < len) {
                float fade = pow(1.0 - dd / len, 0.8) * smoothstep(0.0, 0.08, dd);
                float kept = 1.0 - smoothstep(0.7 * wake_arm_share * len, wake_arm_share * len, dd);
                float half_px = 0.8 * ripple_width_px * (1.0 - 0.4 * dd / len);
                float body = 1.0 - smoothstep(half_px - 0.5, half_px + 0.5, abs(abs(da) - arm) * px_per_tile);
                float phase = fract((dd - ripple_drift * flow_seconds) / 0.45 + 0.37 * float(i));
                float dash = smoothstep(0.0, 0.08, phase) * (1.0 - smoothstep(0.62, 0.72, phase));
                w.x = max(w.x, body * dash * fade * kept);
                w.y = max(w.y, (1.0 - smoothstep(0.6 * arm, arm + 0.1, abs(da))) * (1.0 - smoothstep(0.0, 0.8 * len, dd)));
            }

            // ⭐ A518: the eddies — four a post, shed off its sides by turns at its tail, drifting down the wake a little slower than
            // the ripples, spreading out and growing as they go, each a curl of ink, wound and turning the opposite way to its partner off the other side, faint at its eye; in over
            // the first eighth of a life, out over its last half. On the ripples' clock: still when the game is paused.
            if (wake_eddies > 0.0 && dd > -0.3 && dd < len + 0.4) {
                for (int e = 0; e < 4; e++) {
                    float life = fract(0.8 * ripple_drift * flow_seconds / len + 0.25 * float(e) + 0.13 * float(i));
                    float s = life * len;
                    float side = (e % 2 == 0) ? 1.0 : -1.0;
                    float rr = (0.55 * post.w + 0.05) * (0.8 + 0.7 * life);
                    vec2 rel = vec2(dd - s, da - side * (post.w + 0.04 + 0.16 * s));
                    float rho = length(rel);
                    if (rho > 1.15 * rr) {
                        continue;
                    }

                    float turn = fract((side * atan(rel.y, rel.x) - 2.2 * flow_seconds) / 6.2831853 + 0.37 * float(e));
                    float coil = rr * (0.3 + 0.7 * turn);
                    float half_px = 0.5 * ripple_width_px;
                    float line = 1.0 - smoothstep(half_px - 0.5, half_px + 0.5, abs(rho - coil) * px_per_tile);
                    float drawn = smoothstep(0.1, 0.4, turn) * (1.0 - smoothstep(0.86, 0.96, turn));
                    float lived = smoothstep(0.0, 0.12, life) * (1.0 - smoothstep(0.5, 1.0, life));
                    w.x = max(w.x, wake_eddies * line * drawn * lived);
                }
            }

            // The crescent: a thin arc just upstream, bowed into the current.
            float up = row.z - post.z - down;
            float r = post.w + 0.12;
            if (up > -0.05 && up < 0.25 && abs(da) < r) {
                float arc = up - 0.07 * (1.0 - (da / r) * (da / r));
                float line = 1.0 - smoothstep(0.6, 1.4, abs(arc) * px_per_tile);
                w.z = max(w.z, line * (1.0 - smoothstep(0.7 * r, r, abs(da))));
            }
        }
    }

    return w;
}

// Pigment pooled at a wash's edge: whole at the contour, gone `reach` pixels inside — and nothing outside the wash.
float valley_pool(float share, float px_away, float reach) {
    return share > 0.5 ? 1.0 - smoothstep(0.0, max(reach, 1e-3), px_away) : 0.0;
}

// One octave of the paper's world-anchored grain (paper_grain.gdshader's, A3): whole from two pixels a cycle, faded
// to its own mean at one, so zooming out loses fibres without lightening the page.
float valley_grain_octave(vec2 tile, float cycle, uint salt) {
    float keep = smoothstep(1.0, 2.0, cycle * px_per_tile);
    return mix(0.5, at_value_noise(tile / cycle, salt), keep);
}

// ⭐ The brush (A68): faint streaks in the wash, long along `dir` and thin across it. One streak noise read at four
// fixed turns, an eighth of a circle apart, and mixed by how near `dir` lies to each (a direction and its opposite are
// the same stroke, so the weight is the cosine of twice the angle between them): at most two are ever read.
// World-anchored, and gone before a streak is thinner than a pixel. -1 to 1.
const vec2 VALLEY_TURNS[4] = vec2[](vec2(1.0, 0.0), vec2(0.70710678, 0.70710678), vec2(0.0, 1.0), vec2(-0.70710678, 0.70710678));

float valley_brush(vec2 tile, vec2 dir) {
    float keep = smoothstep(1.0, 2.0, brush_tiles.y * px_per_tile);
    if (keep <= 0.0) {
        return 0.0;
    }

    float sum = 0.0;
    float weights = 0.0;
    for (int k = 0; k < 4; k++) {
        vec2 u = VALLEY_TURNS[k];
        float along = dot(dir, u);
        float w = max(0.0, 2.0 * along * along - 1.0);
        if (w > 0.0) {
            vec2 at_ = vec2(dot(tile, u) / brush_tiles.x, dot(tile, vec2(-u.y, u.x)) / brush_tiles.y);
            float streak = 0.65 * at_value_noise(at_, 100u + uint(k)) + 0.35 * at_value_noise(at_ * vec2(1.7, 2.3), 104u + uint(k));
            sum += w * (2.0 * streak - 1.0);
            weights += w;
        }
    }

    return keep * sum / max(weights, 1e-4);
}

// ⭐ The tuft marks (A68): the reference's short paired pen dashes over the meadows, one hashed mark a cell, lying
// along `dir`. A mark may sit anywhere in its cell, so the four cells nearest are asked. How dark at this pixel, 0 to 1.
float valley_tufts(vec2 tile, vec2 dir) {
    float seen = smoothstep(tuft_fade_px * (2.0 / 3.0), tuft_fade_px, px_per_tile);
    if (seen <= 0.0) {
        return 0.0;
    }

    vec2 across = vec2(-dir.y, dir.x);
    ivec2 first = ivec2(floor(tile / tuft_cell_tiles - 0.5));
    float mark = 0.0;
    for (int j = 0; j < 2; j++) {
        for (int i = 0; i < 2; i++) {
            ivec2 cell = first + ivec2(i, j);
            if (at_rand(cell, 110u) >= tuft_share) {
                continue;
            }

            vec2 centre = (vec2(cell) + vec2(at_rand(cell, 111u), at_rand(cell, 112u))) * tuft_cell_tiles;
            float len = mix(tuft_length_tiles.x, tuft_length_tiles.y, at_rand(cell, 113u));
            vec2 rel = tile - centre;
            float a = dot(rel, dir);
            float b = dot(rel, across);
            float pressed = mix(0.55, 1.0, at_rand(cell, 114u));
            // The first dash, and for most marks a second, shorter, beside and a little along it.
            float x = a / (0.5 * len);
            if (abs(x) < 1.0) {
                float edge = 0.5 * tuft_width_px * sqrt(1.0 - x * x);
                mark = max(mark, pressed * (1.0 - smoothstep(edge - 0.5, edge + 0.5, abs(b) * px_per_tile)));
            }

            if (at_rand(cell, 115u) < 0.6) {
                float x2 = (a - 0.25 * len) / (0.4 * len);
                if (abs(x2) < 1.0) {
                    float edge = 0.5 * tuft_width_px * sqrt(1.0 - x2 * x2);
                    mark = max(mark, pressed * (1.0 - smoothstep(edge - 0.5, edge + 0.5, abs(b - 0.4 * len) * px_per_tile)));
                }
            }
        }
    }

    return seen * mark;
}

// ⭐ The hachures (A68): pen strokes from a steep bank's lip down it. The bake names, for each texel, the one stroke
// nearest it; the distance to that stroke is worked out here, so the pen is as thin on screen at every zoom as the
// bank's own. A stroke tapers toward its tail and bows a touch, as a hand's does. `corner` is tiles from the valley's
// corner. How dark at this pixel, 0 to 1.
float valley_hachures(vec2 corner) {
    float seen = smoothstep(hachure_fade_px * (2.0 / 3.0), hachure_fade_px, px_per_tile);
    if (seen <= 0.0) {
        return 0.0;
    }

    vec2 texel = floor(corner * hachure_texels_per_tile);
    vec4 s = round(texelFetch(hachure_map, ivec2(texel), 0) * 255.0);
    if (s.a < 0.5) {
        return 0.0;
    }

    vec2 start = (texel + 0.5 + (s.rg - 128.0) * 0.25) / hachure_texels_per_tile;
    float angle = s.b * (6.28318530718 / 256.0);
    vec2 d = vec2(cos(angle), sin(angle));
    float len = s.a / 128.0;
    vec2 rel = corner - start;
    float x = dot(rel, d) / len;
    if (x < 0.0 || x > 1.0) {
        return 0.0;
    }

    ivec2 id = ivec2(round(start * hachure_texels_per_tile * 4.0));
    float bow = (at_rand(id, 120u) - 0.5) * 0.12 * len;
    float away = abs(dot(rel, vec2(-d.y, d.x)) - bow * 4.0 * x * (1.0 - x)) * px_per_tile;
    float edge = 0.5 * ink_width_px * hachure_width_share * mix(1.0, 0.3, x);
    float pressed = mix(0.7, 1.0, at_rand(id, 121u));
    return seen * pressed * (1.0 - smoothstep(edge - 0.5, edge + 0.5, away));
}

// ⭐ The night view (A249, `specs/night-view.md §4`): the whole layer multiplied by one colour, its own colour first taken part way to grey.
// The defaults are daylight and change no pixel; the map hands the night's over.
uniform vec3 night_tint = vec3(1.0);
uniform float night_grey = 0.0;

vec3 night_of(vec3 c) {
    return mix(c, vec3(dot(c, vec3(0.299, 0.587, 0.114))), night_grey) * night_tint;
}

void fragment() {
    vec2 uv = (local_px - valley_origin_px) / valley_size_px;
    // Tiles from the valley's centre — where the mix's own UV is 0.5 (terrain_weights).
    vec2 tile = (uv - 0.5) * ground_map_tiles;
    vec2 tile_uv = tile / tiles_per_repeat;
    // Derivatives first, where every pixel runs, before any branch.
    vec2 gx = dFdx(tile_uv);
    vec2 gy = dFdy(tile_uv);
    vec2 tx = dFdx(tile);
    vec2 ty = dFdy(tile);

    if (uv.x < 0.0 || uv.y < 0.0 || uv.x > 1.0 || uv.y > 1.0) {
        COLOR = vec4(night_of(beyond_srgb), 1.0);
    } else {
        // The grass masks: hex-tiled with the height blend, as approved (D632), or the plain repeat.
        vec4 m;
        if (hex_on) {
            vec3 w;
            ivec2 v1;
            ivec2 v2;
            ivec2 v3;
            at_tri_grid(tile_uv * VALLEY_HEX_PER_REPEAT, w, v1, v2, v3);
            w = pow(w, vec3(hex_sharpness));
            w = w / max(w.x + w.y + w.z, 1e-6);
            mat2 r1 = at_turn(v1);
            mat2 r2 = at_turn(v2);
            mat2 r3 = at_turn(v3);
            vec4 s1 = textureGrad(grass_masks, r1 * tile_uv + at_shift(v1), r1 * gx, r1 * gy);
            vec4 s2 = textureGrad(grass_masks, r2 * tile_uv + at_shift(v2), r2 * gx, r2 * gy);
            vec4 s3 = textureGrad(grass_masks, r3 * tile_uv + at_shift(v3), r3 * gx, r3 * gy);
            vec3 k = at_blend(w, vec3(at_height(s1), at_height(s2), at_height(s3)), height_blend);
            m = s1 * k.x + s2 * k.y + s3 * k.z;
        } else {
            m = textureGrad(grass_masks, tile_uv, gx, gy);
        }

        float season = grass_season;
        float strength = grass_strength;
        if (macro_on) {
            vec2 n = at_macro(tile, macro_cycle_tiles);
            strength *= 1.0 - macro_strength_amount * n.x;
            season += macro_season_amount * (2.0 * n.y - 1.0);
        }

        // The ground under the grass: the mix, its land edges bled and splatted, the water's contour kept (§3.2).
        vec4 weights = terrain_weights(tile);
        vec3 land = terrain_bleed_land(tile, weights.rgb, bleed_reach_tiles, bleed_scale_tiles);
        vec4 kinds = terrain_splat_keeping_water(weights, land, splat_sharpness);
        float grass_weight = land.x / max(land.x + land.y + land.z, 1e-4) * (1.0 - weights.a);
        vec2 shares = texture(ground_map_shares, tile / ground_map_tiles + 0.5).rg;
        if (ground_fade < 1.0) {
            shares = mix(texture(ground_map_shares_from, tile / ground_map_tiles + 0.5).rg, shares, ground_fade);
        }
        float young = valley_share(shares.r, splat_sharpness);
        float iron = valley_share(shares.g, splat_sharpness);

        // The bank's contour, in screen pixels — taken here, outside every branch below, because it is a derivative (A27).
        // The water's weight is unwarped (D342), so the stroke lies on the bank the villagers cannot cross.
        // ⚠️ From the RAW weight, not the drawn (hard) share (A28): the drawn share goes from land to water in about three
        // pixels and is flat either side, so its slope says nothing past them — a stroke or a pooling measured from it could
        // never be wider than three pixels, whatever the file asked (seen: 1.2 and 2.6 px drew the same line). The raw
        // weight changes over a tile, and crosses a half on the drawn bank wherever two kinds meet.
        // ⚠️ Only the bank (A28): A27 also inked the woods' and seams' edges (on the unbled edge, after the bled one drew A7's
        // fray as a ragged line), and Joe ruled the ground is not outlined — the trees are.
        float from_water = valley_px_from_half(weights.a);
        // The water weight's slope on screen, for the echo lines' own contours (A45) — a derivative, so taken here.
        float water_slope = max(length(vec2(dFdx(weights.a), dFdy(weights.a))), 1e-5);

        vec3 wood = kind_wood;
        vec3 seam = kind_stone;
        vec3 deep = kind_water;
        vec3 shallows = kind_shallows;
        if (kinds.y > VALLEY_SEEN) {
            wood = terrain_painted(ground_wood, tile, tx, ty, hex_sharpness)
                * mix(vec3(1.0), kind_young / max(kind_wood, vec3(1e-3)), young);
        }
        if (kinds.z > VALLEY_SEEN) {
            vec3 stone = iron < 1.0 - VALLEY_SEEN ? terrain_stone(tile, tx, ty, hex_sharpness) : vec3(0.0);
            vec3 ore = iron > VALLEY_SEEN ? terrain_iron(tile, tx, ty, hex_sharpness) : vec3(0.0);
            seam = mix(stone, ore, iron);
        }
        if (kinds.w > VALLEY_SEEN) {
            deep = terrain_water(tile, tx, ty, hex_sharpness);
            shallows = terrain_shallows(deep);
        }
        // The hills' field (A66, `hill-edges.md §4`): the height, the steep mask and (A68) the crest at this pixel, and the
        // first two's slopes from a tile's width either side.
        vec2 corner = tile + 0.5 * ground_map_tiles;
        vec2 hill_slope = vec2(0.0);
        vec2 steep_slope = vec2(0.0);
        vec3 hill = vec3(green_flat_level, 0.0, 0.0);
        if (hills_on) {
            vec2 at_ = corner / ground_map_tiles;
            vec2 ex = vec2(0.5, 0.0) / ground_map_tiles;
            vec2 ey = vec2(0.0, 0.5) / ground_map_tiles;
            vec2 east = textureLod(heights_map, at_ + ex, 0.0).rg, west = textureLod(heights_map, at_ - ex, 0.0).rg;
            vec2 south = textureLod(heights_map, at_ + ey, 0.0).rg, north = textureLod(heights_map, at_ - ey, 0.0).rg;
            hill_slope = vec2(east.r - west.r, south.r - north.r);
            steep_slope = vec2(east.g - west.g, south.g - north.g);
            hill = textureLod(heights_map, at_, 0.0).rgb;
        }

        // ⭐ The green ground (A68, `specs/green-ground.md §3`). The grass's own ground: a green by height, the same green
        // for the same height in every valley; a crest turned toward the crest's yellow and a hollow toward the deep green;
        // a slope turned warmer facing the light and cooler facing away; steep ground the coolest. ⛔ Every step is a mix
        // toward a colour, never a multiply toward black: four grey washes were refused as shadows (A67).
        vec3 own = ground_srgb;
        vec3 turn = vec3(1.0);
        vec2 brush_dir = vec2(1.0, 0.0);
        if (green_on) {
            vec3 normal = normalize(vec3(-hill_slope, hill_full_tilt_levels));
            vec3 light = normalize(vec3(-0.62, -0.62, 0.48));
            float lit = dot(normal, light) - light.z;
            float t = (hill.r - green_levels.x) / max(green_levels.y - green_levels.x, 1.0);
            t = clamp(t + green_wander * (2.0 * at_value_noise(tile / 14.0, 70u) - 1.0), 0.0, 1.0);
            vec3 plain = mix(green_deep, green_low, clamp(t / 0.2, 0.0, 1.0));
            plain = mix(plain, green_mid, clamp((t - 0.2) / 0.4, 0.0, 1.0));
            plain = mix(plain, green_high, clamp((t - 0.6) / 0.4, 0.0, 1.0));
            vec3 g = mix(plain, green_crest, min(max(hill.b, 0.0) * green_crest_turn.x, green_crest_turn.y));
            g = mix(g, green_deep, clamp(-hill.b * green_hollow, 0.0, 1.0));
            g = mix(g, green_warm, min(max(lit, 0.0) * green_warm_turn.x, green_warm_turn.y));
            g = mix(g, green_cool, clamp(-lit * green_cool_turn, 0.0, 1.0));
            g = mix(g, green_cool, green_steep * hill.g);
            // The seams keep their own paintings and take a share of the same turn (§3.7).
            turn = mix(vec3(1.0), g / max(plain, vec3(1e-3)), green_kinds_share);
            // The season's tint over the summer's green (§3.6), turning as the grass's season turns.
            float of_year = mod(season, 4.0);
            vec3 from_tint = of_year < 1.0 ? green_spring : of_year < 2.0 ? green_summer : of_year < 3.0 ? green_autumn : green_winter;
            vec3 to_tint = of_year < 1.0 ? green_summer : of_year < 2.0 ? green_autumn : of_year < 3.0 ? green_winter : green_spring;
            own = g * mix(from_tint, to_tint, fract(of_year));
            strength *= green_grass_share;
            // The woods' floor (§3.7): the same green a little deeper, carrying its own painting's light and dark (and the
            // young wood's lift), so a wood stands on the land's colour and not on a pale clearing.
            wood = mix(wood * turn, own * green_wood.y * wood / max(kind_wood, vec3(1e-3)), green_wood.x);
            seam *= turn;

            // The brush's direction (§3.5): along the contour where the land slopes, the painter's own wandering hand
            // where it is flat. Mixed as doubled angles, where a direction and its opposite are one, so it never flips.
            float tilt = length(hill_slope) / 16.0;
            float wander = (at_value_noise(tile / 9.0, 71u) - 0.5) * 1.2;
            vec2 doubled = vec2(cos(2.0 * wander), sin(2.0 * wander));
            if (tilt > 1e-4) {
                vec2 contour = vec2(-hill_slope.y, hill_slope.x) / length(hill_slope);
                vec2 contour2 = vec2(contour.x * contour.x - contour.y * contour.y, 2.0 * contour.x * contour.y);
                doubled = mix(doubled, contour2, smoothstep(0.12, 0.42, tilt));
            }

            float lie = 0.5 * atan(doubled.y, doubled.x);
            brush_dir = vec2(cos(lie), sin(lie));
        }

        vec3 ground = terrain_ground(kinds, weights.a, own, wood, seam, deep, shallows);
        float covered = terrain_coverage(grass_weight, coverage_fade);
        strength *= covered;

        vec3 grass = grass_recolor_srgb(m, tile_uv, season, grass_jitter);
        vec3 colour = ground * mix(vec3(1.0), grass, strength);
        float brush_here = 0.0;
        if (green_on) {
            // The brush in the wash, on all the land; the tuft marks on the grass only, off the steep banks (the
            // hachures' ground), under the snow.
            brush_here = valley_brush(tile, brush_dir);
            colour *= 1.0 + brush_strength * (1.0 - kinds.a) * brush_here;
            if (tuft_strength > 0.0) {
                float marks = valley_tufts(tile, brush_dir) * covered * (1.0 - smoothstep(0.2, 0.5, hill.g));
                colour = mix(colour, ink_srgb, tuft_strength * marks);
            }
        }

        // ⭐ The painted paths (A72, `painted-paths.md §3`): over the grass's marks (the track covers them), under the snow.
        // The yellowed grass where feet stray, then the dirt: mottled, granulated, pooled at its rim, rutted where packed.
        // The edge wanders a little, so a lane's two sides are never ruled parallel; the pen follows the wandered edge.
        float path_s = 1.0;
        float path_inside = 0.0;
        float path_packed = 0.0;
        float pave_cob_here = 0.0;
        float pave_stone_here = 0.0;
        float pave_heap_here = 0.0;
        float pave_laid_here = 0.0;
        vec3 ground_before_path = colour;
        if (paths_on) {
            vec3 pf = path_field_faded(corner / ground_map_tiles, tile);
            path_s = mix(path_field_range.x, path_field_range.y, pf.r);
            if (path_s < path_halo_tiles.x + path_halo_tiles.y + path_wobble_tiles) {
                float on_land = 1.0 - kinds.a;
                path_packed = pf.b;
                float path_half = max(pf.g * 0.255, 1e-3);
                path_s += path_wobble_tiles * (2.0 * at_value_noise(tile / 0.9, 130u) - 1.0);
                // ⭐ A made road (A481): wider than the path it was laid on, so everything that follows the edge — the stone,
                // the pen, the halo, the snow cleared, the ageing's creep — follows the road's own. Tapers over half a tile
                // where a road ends, and fades in with the laying.
                if (pave_on) {
                    vec4 laid_pv = pave_at(corner);
                    pave_laid_here = smoothstep(0.35, 0.6, max(laid_pv.r, laid_pv.g));
                    path_s -= pave_widen * pave_laid_here;
                }
                float patch = at_value_noise(tile / 0.7, 131u);
                float reach = path_halo_tiles.x + path_halo_tiles.y * patch;
                float halo = (1.0 - smoothstep(0.0, reach, path_s)) * (path_halo_strength.x + path_halo_strength.y * patch);
                colour = mix(colour, path_halo_srgb, clamp(halo * mix(0.7, 1.0, path_packed), 0.0, 1.0) * on_land);

                float aa = 0.6 / max(px_per_tile, 1e-3);
                path_inside = (1.0 - smoothstep(-aa, aa, path_s)) * on_land;
                float mottle = 0.6 * at_value_noise(tile / 0.45, 132u) + 0.3 * at_value_noise(tile / 0.22, 133u)
                    + 0.1 * at_value_noise(tile / 0.11, 134u);
                float granules = valley_grain_octave(tile, 0.035, 135u);
                vec3 dirt = mix(path_worn_srgb, path_packed_srgb, path_packed);
                dirt *= (1.0 + path_mottle.x * (mottle - 0.5)) * (1.0 + path_mottle.y * (granules - 0.5));
                dirt *= 1.0 - path_rim.x * smoothstep(-path_rim.y, -0.005, path_s);
                float across = clamp((path_s + path_half) / path_half, 0.0, 2.0);
                float rut = exp(-pow((across - 0.45) / 0.12, 2.0)) * path_packed * (0.5 + 0.5 * at_value_noise(tile / 0.5, 136u));
                dirt *= 1.0 - path_ruts * rut;
                // The trampled trail (A82): lightly worn, the grass flattened and yellowed, the earth only in broken flecks along
                // two foot-lines, no rim (and no pen: path_pen_worn_share). Packed, A72's footpath as before.
                float feet = max(exp(-pow((across - path_trail_feet.x) / path_trail_feet.z, 2.0)),
                    exp(-pow((across - path_trail_feet.y) / path_trail_feet.z, 2.0)));
                float flecks = smoothstep(path_trail.y, path_trail.z, 0.7 * mottle + 0.3 * at_value_noise(tile / 0.18, 137u)) * feet;
                vec3 trodden = mix(colour, path_halo_srgb, path_trail.x);
                vec3 trail = mix(trodden, path_worn_srgb * (1.0 + path_mottle.x * (mottle - 0.5)), path_trail.w * flecks);
                colour = mix(colour, mix(trail, dirt, path_packed), path_inside * mix(1.0, 0.95, path_packed));

                if (pave_on) {
                    vec4 pv = pave_at(corner);
                    if (max(max(pv.r, pv.g), pv.b) > 0.004) {
                        float detail = smoothstep(pave_detail_px.x, pave_detail_px.y, px_per_tile);
                        // The join (call 3 A, clean): at the tile's edge, wandering a little. Gravel runs on under the cobbles,
                        // so where the two meet there is no dirt between.
                        float wander = 0.12 * (at_value_noise(tile / 0.3, 160u) - 0.5);
                        float g_laid = smoothstep(0.47, 0.53, (pv.r > 0.02 ? pv.r + pv.g : pv.r) + wander);

                        // GRAVEL (call 1 A): a fine pale grit — grains, a darker rim, a little spilled over the edge.
                        ivec2 gi = ivec2(floor(tile / pave_cells.x));
                        float gr = at_rand(gi, 170u);
                        float gr2 = at_rand(gi, 171u);
                        // its grains kept part-seen far out (A481), so the grit never thins to a flat wash the dirt's tone
                        float grit_seen = max(detail, 0.7);
                        float grain = gr < 0.28 ? mix(1.0, 0.72, grit_seen)
                            : gr > 0.86 ? mix(1.0, 1.1, grit_seen) : 1.0 + 0.06 * (gr2 - 0.5) * grit_seen;
                        vec3 gravel = pave_gravel_srgb * grain * (1.0 + 0.16 * (mottle - 0.5));
                        gravel *= 1.0 - 0.12 * smoothstep(-0.05, -0.005, path_s);
                        float spill = path_s > 0.0 && path_s < 0.06 && gr < 0.42 * (1.0 - path_s / 0.06) ? 1.0 : 0.0;

                        // COBBLE (call 2 A): to the edge, the pen down each side. A stone is laid whole, by where its middle is.
                        vec2 cc; ivec2 cid; float d1; float d2;
                        pave_voronoi(tile, pave_cells.y, 161u, cc, cid, d1, d2);
                        float c_laid = step(0.5, pave_at(cc + 0.5 * ground_map_tiles).g);
                        float stone;
                        vec3 cobble = pave_stone(tile, cc, cid, d1, d2, pave_cells.y, pave_cobble_srgb, pave_cobble_warm_srgb,
                            0.0075, aa * 0.5, 163u, stone);
                        // far out, the stones fade to the cobbles' average, so they never shimmer
                        cobble = mix(pave_cobble_far_srgb * (1.0 + 0.1 * (mottle - 0.5)), cobble * (1.0 + 0.1 * (mottle - 0.5)), detail);
                        stone = mix(0.8, stone, detail);

                        // BEING PAVED (call 4 A): the stakes not yet laid — the ground raked level for the stone, a pale string
                        // down each side just inside the edge, pegs on it. Staked cobbles over laid gravel keep the gravel.
                        float planned = smoothstep(0.45, 0.55, pv.b) * (1.0 - c_laid);
                        if (planned > 0.0) {
                            float e = 0.125;
                            vec2 grad = vec2(textureLod(path_map, (corner + vec2(e, 0.0)) / ground_map_tiles, 0.0).r
                                - textureLod(path_map, (corner - vec2(e, 0.0)) / ground_map_tiles, 0.0).r,
                                textureLod(path_map, (corner + vec2(0.0, e)) / ground_map_tiles, 0.0).r
                                - textureLod(path_map, (corner - vec2(0.0, e)) / ground_map_tiles, 0.0).r);
                            vec2 n = length(grad) > 1e-5 ? normalize(grad) : vec2(1.0, 0.0);
                            // ⭐ One unbroken string a side (A394, Joe: *"what is the weird zebra pattern that is showing up on the path
                            // edges?"*): it lies on the contour just inside the edge, so it can never cross the path, even at a fork.
                            // Until A394 it was dashed by a direction taken from the field, which swings at a fork and turned the dashes
                            // across the path. The pegs sit where it crosses a tile's middle line — the one square to its run — so
                            // there is one a tile a side, and a peg is a dot whatever the direction does.
                            // ⭐ At the coming road's edge (A481): the string lies where the made road's edge will, so the
                            // stretch shows the width it is to have; over laid gravel the road is that wide already.
                            float to_be = path_s - pave_widen * (1.0 - pave_laid_here);
                            float line_s = to_be + 0.05;
                            float string_px = abs(line_s) * px_per_tile;
                            float cord = 1.0 - smoothstep(0.9, 1.6, string_px);
                            vec2 run = vec2(-n.y, n.x);
                            bool runs_x = abs(run.x) >= abs(run.y);
                            float peg_u = fract((runs_x ? tile.x : tile.y) + 0.5) - 0.5;
                            float peg_along = abs(peg_u) / max(runs_x ? abs(run.x) : abs(run.y), 0.7);
                            float peg = 1.0 - smoothstep(max(0.05, 2.0 / px_per_tile), max(0.065, 2.8 / px_per_tile),
                                length(vec2(peg_along, line_s)));
                            float inside_to_be = (1.0 - smoothstep(-aa, aa, to_be)) * on_land;
                            // A481: the string louder close in, a little quieter far out, where it is most of the stretch.
                            float loud = mix(0.65, 0.95, smoothstep(14.0, 30.0, px_per_tile));
                            colour = mix(colour, pave_staked_ground_srgb * (1.0 + 0.08 * (mottle - 0.5)),
                                0.75 * inside_to_be * planned * (1.0 - g_laid));
                            colour = mix(colour, pave_string_srgb, loud * cord * planned * on_land);
                            colour = mix(colour, pave_peg_srgb, 0.95 * peg * planned * on_land);
                        }

                        // AN UNUSED ROAD AGES (call 6 A): grass in the joints, then moss on some stones and the grit greening
                        // in patches, the edges softened — at its oldest still plainly a road, half in the turf.
                        float a = pv.a;
                        if (a > 0.004) {
                            vec3 green = ground_before_path * (1.0 + 0.08 * (mottle - 0.5));
                            float creep = smoothstep(-0.035 * a - 0.01, 0.0, path_s + 0.04 * a * (at_value_noise(tile / 0.25, 190u) - 0.5));
                            float lost = step(at_rand(cid, 191u), 0.16 * a * a);
                            vec3 aged = mix(cobble, mix(green, pave_moss_srgb, 0.3), (1.0 - stone) * 0.8 * smoothstep(0.0, 1.0, a));
                            aged = mix(aged, mix(aged, pave_moss_srgb, 0.4), step(at_rand(cid, 192u), 0.4 * a) * stone);
                            cobble = mix(aged, green, max(lost, creep * 0.7 * a));
                            float patchy = smoothstep(0.78 - 0.4 * a, 0.98 - 0.35 * a,
                                at_value_noise(tile / 0.3, 193u) * 0.7 + at_value_noise(tile / 0.09, 194u) * 0.3);
                            gravel = mix(gravel, mix(green, pave_moss_srgb, 0.2),
                                clamp(max(patchy, creep * 0.7) * (0.2 + 0.55 * a), 0.0, 1.0) * smoothstep(0.0, 0.15, a));
                        }
                        colour = mix(colour, gravel, (g_laid * path_inside + spill * g_laid * 0.85 * detail) * (1.0 - c_laid * path_inside));
                        colour = mix(colour, cobble, c_laid * path_inside);
                        pave_cob_here = c_laid * path_inside;
                        pave_stone_here = stone;
                        path_packed = max(path_packed, max(g_laid, c_laid));
                    }
                }
            }
        }

        // ⭐ The heaps of stone at the paving's works (A391, call 4 A): cobble stones heaped, or a cone of grit; its shadow.
        if (paths_on && pave_on) {
            for (int h = 0; h < pave_heap_count; h++) {
                vec4 heap = pave_heaps[h];
                float hd = length(corner - heap.xy) / heap.z;
                if (hd >= 2.2) {
                    continue;
                }

                float haa = 0.6 / max(px_per_tile, 1e-3);
                vec2 hdv = (corner - heap.xy) / heap.z;
                // its shadow, cast down and to the right as the trees' are, longer than the heap is wide
                float sd = length(hdv - vec2(0.42, 0.48)) / 1.05;
                colour *= 1.0 - 0.3 * (1.0 - smoothstep(0.7, 1.05, sd)) * smoothstep(0.75, 1.0, hd);
                if (heap.w < 0.5) {
                    vec2 hc; ivec2 hid; float h1; float h2;
                    pave_voronoi(corner, 0.06, 180u, hc, hid, h1, h2);
                    float hcd = length(hc - heap.xy) / heap.z;
                    float in_heap = step(hcd, 0.9 + 0.2 * at_rand(hid, 181u));
                    float stray = step(hcd, 1.9) * step(at_rand(hid, 182u), 0.2 * (1.9 - hcd)) * step(0.9, hcd);
                    float hs;
                    vec3 hst = pave_stone(corner, hc, hid, h1, h2, 0.06, pave_cobble_srgb, pave_cobble_warm_srgb, 0.006, haa * 0.5, 183u, hs);
                    float mound = mix(1.0, pave_heap_light(hdv) * mix(0.82, 1.0, smoothstep(1.0, 0.6, hcd)), in_heap);
                    float show = max(in_heap, stray * smoothstep(0.003, 0.012, h2 - h1));
                    colour = mix(colour, hst * mound, show * (in_heap > 0.5 ? 1.0 : hs));
                    pave_heap_here = max(pave_heap_here, in_heap);
                } else {
                    ivec2 gi2 = ivec2(floor(corner / pave_cells.x));
                    float g = at_rand(gi2, 184u);
                    // a cone of grit, its edge ragged where it slumped, its foot darker, grains spilled round it
                    float ragged = 0.34 * (at_value_noise(corner / (0.5 * heap.z), 185u) - 0.5) + 0.12 * (at_value_noise(corner / 0.03, 186u) - 0.5);
                    float edge = 1.0 - smoothstep(0.86, 0.98, hd - ragged);
                    vec3 gh = pave_gravel_srgb * 0.95 * (g < 0.3 ? 0.74 : g > 0.84 ? 1.08 : 1.0)
                        * pave_heap_light(hdv)
                        * mix(0.78, 1.0, smoothstep(0.98, 0.7, hd - ragged));
                    colour = mix(colour, gh, edge);
                    // the pen round its shaded foot, as round a tree's crown
                    float rim = edge * (1.0 - smoothstep(0.0, 1.6 * haa / heap.z, abs(hd - ragged - 0.92)));
                    colour = mix(colour, ink_srgb, 0.55 * rim * smoothstep(-0.2, 0.6, dot(normalize(hdv + 1e-4), vec2(0.66, 0.75))));
                    ivec2 gs = ivec2(floor(corner / 0.035));
                    float spilled = step(at_rand(gs, 187u), 0.22 * (1.0 - smoothstep(0.95, 1.35, hd))) * (1.0 - edge)
                        * (1.0 - smoothstep(0.22, 0.4, length(fract(corner / 0.035) - 0.5)));
                    colour = mix(colour, pave_gravel_srgb * (at_rand(gs, 188u) < 0.4 ? 0.62 : 0.95), 0.85 * spilled);
                    pave_heap_here = max(pave_heap_here, edge);
                }
            }
        }

        // The river's own coordinates (A45, `river-drawn.md §3`): one row of the table, read only where water is drawn.
        // `across` is square to the river (the lean undoes the course's square), `down` how far it has run.
        float river_down = 0.0;
        float river_across_tiles = 0.0;
        float river_half = 0.0;
        bool on_river = river_on && kinds.a > VALLEY_SEEN;
        if (on_river) {
            vec2 corner = tile + 0.5 * ground_map_tiles;
            vec4 row = textureLod(river_table, vec2((dot(corner, river_along) + river_offset) / river_rows, 0.5), 0.0);
            river_across_tiles = (dot(corner, river_across) - row.x) * row.w;
            river_half = row.y * row.w;
            river_down = row.z;

            // The channel (§4.2): the wash darker toward the middle, easing to nothing at the bank.
            if (channel_strength > 0.0) {
                float deep = smoothstep(0.0, 1.0, 1.0 - clamp(abs(river_across_tiles) / max(river_half, 1e-3), 0.0, 1.0));
                colour *= 1.0 - channel_strength * deep * kinds.a;
            }
        }

        // Pooling (A27): the river's wash darker at its own edge, as pigment gathers where a wash dries. Only the river's
        // since A28 — on the woods and seams a darker rim read as the outline Joe ruled out. Under the snow.
        if (pool_strength > 0.0) {
            colour *= 1.0 - pool_strength * valley_pool(weights.a, from_water, pool_width_px);
        }

        // Snow on the season's amount (A23), in the approved blend (Lerp, A9): its noise is asked only while there is snow.
        if (snow_amount > 0.0) {
            // The river in winter (A41): darker in its channel, and an icy rim just inside the bank, before the snow (which
            // keeps off the water) and under the ink.
            if (kinds.a > 0.0) {
                colour *= 1.0 - river_winter_darken * snow_amount * kinds.a;
                float rim = weights.a > 0.5 ? 1.0 - smoothstep(0.0, max(ice_width_tiles * px_per_tile, 1e-3), from_water) : 0.0;
                colour = mix(colour, ice_srgb, ice_strength * snow_amount * rim * kinds.a);
            }

            // The snow (A76): a frost, then drifts read off the land, peaking at snow_peak (A26 call 3: the crests stay patchy).
            vec2 snow_shift = vec2(7.3, 5.1) * snow_year;
            float threshold = terrain_snow_threshold(tile + snow_shift, snow_patch_tiles);
            vec3 snow_normal = normalize(vec3(-hill_slope, hill_full_tilt_levels));
            vec3 snow_light = normalize(vec3(-0.62, -0.62, 0.48));
            float snow_lit = dot(snow_normal, snow_light) - snow_light.z;
            float frost = smoothstep(0.0, snow_dust.x, snow_amount)
                * (snow_dust.y + snow_dust.z * (0.7 * at_value_noise(tile, 150u) + 0.3 * at_value_noise(tile / 0.4, 151u)));
            // The height's share of the valley's span, low ground 0, high 1 (A77's snow line).
            float rise = clamp((hill.r - green_levels.x) / max(green_levels.y - green_levels.x, 1.0), 0.0, 1.0);
            float land_t = 0.5 + snow_drift.x * clamp(hill.b, -0.75, 0.75) + snow_drift.y * clamp(snow_lit, -0.25, 0.25)
                + snow_drift.z * (threshold - 0.5) - snow_land.x * (rise - 0.5) + snow_land.y * hill.g;
            float above = snow_amount * snow_peak * snow_drift_gain.x - snow_drift_gain.y - land_t;
            // The drift's edge on its contour, a few pixels wide at every zoom (A77), over A76's soft bleed; its distance in
            // screen pixels from the field's own slope.
            float above_px = fwidth(above);
            // Feathered into the paper's fibres, about two and a half screen pixels across, as the pen's edge is.
            float edge_at = above / max(above_px, 1e-5) + 1.6 * (at_value_noise(tile * px_per_tile / 2.5, 92u) - 0.5);
            float drift = mix(smoothstep(-snow_drift.w, snow_drift.w, above),
                smoothstep(-snow_land.z, snow_land.z, edge_at), snow_land.w);
            float cover = max(frost, drift) * terrain_snow_off_water(kinds.a);
            // Trodden (A72): the snow lies thinner on a track, so the network still reads in winter.
            float cover_untrodden = cover;
            cover *= 1.0 - path_snow_clear * path_inside;
            // ⭐ Cobbles in winter (A391, call 2): snow in the joints, the stones showing.
            cover = mix(cover, cover_untrodden * pave_snow.x, pave_cob_here * (1.0 - pave_stone_here));
            cover *= 1.0 - pave_snow.y * pave_cob_here * pave_stone_here;
            // A heap of stone at the works shows through, the snow only dusting it.
            cover *= 1.0 - 0.6 * pave_heap_here;
            // The pool just outside the drift's painted edge (A77), on the ground's side; none where the field is too flat to
            // have an edge.
            if (snow_relief.z > 0.0 && above_px > 1e-4) {
                float pool = 1.0 - smoothstep(0.0, 1.4, abs(edge_at + snow_land.z + 1.0));
                colour *= 1.0 - snow_relief.z * pool * (1.0 - kinds.a);
            }

            colour = terrain_snow(colour, snow_srgb, cover, snow_blend);
            // The land's relief on the snow (A77): a slope turned from the light cool, and the brush along the contours.
            float turned = clamp(-snow_lit * snow_relief.x, 0.0, 1.0);
            colour = mix(colour, snow_shadow_srgb, snow_shadow_strength * cover * turned);
            colour = mix(colour, snow_shadow_srgb, snow_relief.y * cover * max(-brush_here, 0.0) * (1.0 - kinds.a));

        }

        // The ink (A27–A28): a pen stroke on the river's bank — over the snow, so the map still reads in winter, and under
        // the paper's grain, which is the paper's tooth under the pen.
        // The river drawn (A45): the echo lines and the ripples, in the same ink, under the bank's own stroke.
        if (on_river && weights.a > 0.5) {
            // The water round a bridge's posts (A370): asked once here, used by the echoes, the ripples and its own marks.
            // ⭐ A518: and how the posts part the water here, for the ripples (`part`).
            vec3 part = vec3(0.0);
            vec4 wake = wake_on ? valley_wake(tile + 0.5 * ground_map_tiles, river_down, river_across_tiles, part) : vec4(0.0, 0.0, 0.0, 1.0);
            if (echo_strength > 0.0) {
                // Two contours of the raw water weight, each at the weight a straight bank has at its depth (§4.1), held
                // still; each fades out where it would lie within echo_fade_px of the bank (the wide zoom).
                vec2 seen = smoothstep(vec2(echo_fade_px), vec2(2.0 * echo_fade_px), echo_tiles * px_per_tile) * wake.w;
                float near = valley_pen(tile, abs(weights.a - echo_levels.x) / water_slope, ink_width_px * echo_width_share,
                    echo_dash_tiles, echo_lifts, 93u);
                float far = valley_pen(tile, abs(weights.a - echo_levels.y) / water_slope, ink_width_px * echo_width_share,
                    echo_dash_tiles, echo_lifts, 94u);
                colour = mix(colour, ink_srgb, echo_strength * seen.x * near * kinds.a);
                colour = mix(colour, ink_srgb, echo_strength * seen.y * far * kinds.a);
            }

            if (ripple_strength > 0.0) {
                float seen = smoothstep(ripple_fade_px * (2.0 / 3.0), ripple_fade_px, px_per_tile);
                if (seen > 0.0) {
                    float gain = max(length(vec2(part.y, 1.0 + part.z)), 0.5);
                    float ripple = valley_ripples(river_down, river_across_tiles + part.x, weights.a, gain) * (1.0 - wake_lee * wake.y);
                    colour = mix(colour, ink_srgb, ripple_strength * seen * ripple * kinds.a);
                }
            }

            // The crescent in the foam's white, the wake's dashes in the ink — faded out with the ripples (A370).
            if (wake_on && wake_strength > 0.0) {
                float seen = smoothstep(ripple_fade_px * (2.0 / 3.0), ripple_fade_px, px_per_tile);
                colour = mix(colour, vec3(0.95, 0.97, 0.97), 0.55 * wake_pillow * seen * wake.z * kinds.a);
                colour = mix(colour, ink_srgb, wake_strength * seen * wake.x * kinds.a);
            }
        }

        // ⭐ The pen on the hills: A66's lip, and (A68) the hachures down the bank from it. A66's light, shade and darker
        // bank are gone (A67: Joe, *"cloud shadows"*); the green ground above tells the slope instead.
        if (hills_on) {
            float land = 1.0 - kinds.a;
            // The lip: the steep mask's halfway line, on the uphill side of the band only (going uphill the mask falls, so
            // its gradient and the height's point opposite ways). ⚠️ The mask, not the steepness itself: a Rolling valley's
            // banks are only just steep, so a line where the steepness crosses 8 was a faint, uncertain thing; the mask goes
            // 0 to 1 across a bank's edge however steep the bank. Its distance in screen pixels is taken from the mask's own
            // slope, sampled a tile across as the light is (⚠️ not screen derivatives: they work in 2 × 2 blocks and inked a
            // square wherever the line hovered over a patch). A lone steep tile softens below a half and draws no lip.
            float f = hill.g - 0.5;
            float across_tile = length(steep_slope);
            float f_px = abs(f) / max(across_tile, 1e-3) * px_per_tile;
            float top = step(dot(steep_slope, hill_slope), 0.0);
            float crisp = smoothstep(0.08, 0.25, across_tile);
            float lip = valley_pen(tile, f_px, ink_width_px * hill_lip_width_share, ink_pressure_tiles, ink_lifts, 95u);
            colour = mix(colour, ink_srgb, hill_lip_strength * lip * top * crisp * land);
            if (hachure_strength > 0.0) {
                colour = mix(colour, ink_srgb, hachure_strength * valley_hachures(corner) * land);
            }
        }

        // The pen down each side of a track (A72): the bank's ink, over the snow, full on packed ground and fainter and more
        // broken on lightly worn; faded out where the valley is small on screen.
        if (paths_on && path_pen_strength > 0.0 && path_s < 0.2) {
            float seen = smoothstep(path_pen_fade_px * (2.0 / 3.0), path_pen_fade_px, px_per_tile);
            // ⭐ A made road's edge (A481): firmer and wider than a footpath's, and seen however far out.
            seen = max(seen, pave_laid_here);
            float road_pen = mix(1.0, mix(1.0, pave_road_pen.x, smoothstep(14.0, 30.0, px_per_tile)), pave_laid_here);
            float pen = valley_pen(tile, abs(path_s) * px_per_tile, ink_width_px * path_pen_width_share * road_pen,
                ink_pressure_tiles * 0.3, ink_lifts + mix(0.25, 0.1, path_packed), 137u);
            float strength = path_pen_strength * mix(path_pen_worn_share, 1.0, path_packed);
            strength = mix(strength, pave_road_pen.y, pave_laid_here);
            colour = mix(colour, ink_srgb, strength * seen * pen * (1.0 - kinds.a));
        }

        if (ink_strength > 0.0) {
            colour = mix(colour, ink_srgb, ink_strength * valley_ink_stroke(tile, from_water));
        }

        // ⭐ The land's height (A267, `topography.md §3`): over the land only, on the ground as the grid is — under the woods,
        // the buildings and the people.
        if (topo_on && hills_on) {
            float land_here = 1.0 - smoothstep(0.35, 0.65, weights.a);
            float tiles_per_px = max(length(vec2(tx.x, ty.x)), 1e-5);
            float levels_per_px = max(length(hill_slope), 1e-4) * tiles_per_px;
            float f = hill.r / topo_step;
            float d_px = abs(fract(f + 0.5) - 0.5) * topo_step / levels_per_px;
            bool index_line = int(floor(f + 0.5)) % topo_index == 0;
            float w = index_line ? topo_width_px * 1.8 : topo_width_px;
            float line = 1.0 - smoothstep(w * 0.5, w * 0.5 + 1.0, d_px);
            float spacing_px = topo_step / levels_per_px;
            line *= index_line ? smoothstep(2.0, 4.0, spacing_px) : smoothstep(4.0, 9.0, spacing_px);
            colour = mix(colour, topo_ink, line * topo_strength * land_here * (index_line ? 1.0 : 0.8));
            // Steep ground (nothing is built there, D814): short strokes down the slope.
            if (topo_hatch > 0.0 && hill.g > 0.05 && length(hill_slope) > 1e-3) {
                vec2 down_dir = hill_slope / length(hill_slope);
                vec2 along = vec2(-down_dir.y, down_dir.x);
                float across = dot(tile, along) * 3.5;
                float down = dot(tile, down_dir) * 2.2;
                float stripe = 1.0 - smoothstep(0.06, 0.06 + 7.5 * tiles_per_px, abs(fract(across) - 0.5));
                float dash = step(0.25, fract(down + 0.37 * floor(across)));
                float steep = smoothstep(0.25, 0.75, hill.g);
                colour = mix(colour, topo_ink, stripe * dash * steep * topo_hatch * 0.85 * land_here);
            }
        }

        // The paper's grain on the ground (A23, call 3), over the snow (§2), world-anchored at A9's scale.
        float s = grain_scale_tiles;
        float n = 0.5 * valley_grain_octave(tile, s, 61u) + 0.3 * valley_grain_octave(tile, s * (5.0 / 1.3), 62u)
            + 0.2 * valley_grain_octave(tile, s * (37.0 / 1.3), 63u);
        colour *= 1.0 - grain_amount * n;

        COLOR = vec4(night_of(colour), 1.0);
    }
}
