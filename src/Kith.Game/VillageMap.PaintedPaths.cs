using System.Diagnostics;
using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.World;
using Godot;

namespace Kith.Game;

/// <summary>
/// ⭐ The painted paths (A72, <c>specs/painted-paths.md</c>, Joe: <i>"B, painted track"</i>): with the watercolour tick on,
/// the worn tracks are painted into the ground by the valley's shader from a field baked once a network — the same lanes,
/// widths, tapers and junctions the mesh draws, so where a path is drawn does not change; only how it looks.
/// </summary>
/// <remarks>
/// View only. The sim's paths (<c>desire-paths.md</c>) are read, never written; the field is never hashed or saved (D335).
/// With the tick off the mesh is drawn as before, byte for byte.
/// </remarks>
public partial class VillageMap
{
    /// <summary>Texels of the path field a tile (§4): a straight lane's distance is linear across a texel, so eight is exact.</summary>
    internal const int PathTexelsPerTile = 8;

    /// <summary>The signed distance to a track's edge the field holds, tiles: inside negative, nothing past the far end.</summary>
    internal const float PathFieldNear = -0.25f;

    internal const float PathFieldFar = 0.6f;

    /// <summary>The field's texture, the network it was baked for, and how many bakes there have been — for the probe.</summary>
    private ImageTexture? _pathsTexture;

    private TrailNetwork? _pathsOf;

    internal int PathFieldBakes { get; private set; }

    internal double LastPathFieldMs { get; private set; }

    /// <summary>Whether the paths are painted into the ground rather than meshed: the tick on, the look's switch on.</summary>
    private bool PathsArePainted => _watercolour && _watercolourMaterial is not null && ValleyWatercolourLook.Current.PathOn;

    /// <summary>
    /// The field to the shader — <b>only when the network is new</b>: every build of <see cref="TrailNetwork"/> is a new
    /// object, made once a collection (the paths' generation, the walls'), never a frame (CLAUDE.md, D338).
    /// </summary>
    private void HandThePathsOver()
    {
        ShaderMaterial? material = _watercolourMaterial;
        if (material is null)
        {
            return;
        }

        if (ReferenceEquals(_pathsOf, _network))
        {
            // The same network: only the fade's clock, and only while it runs.
            if (_pathFadeHanded < 1f)
            {
                HandThePathFadeOver();
            }

            return;
        }

        long started = Stopwatch.GetTimestamp();
        _pathsOf = _network;
        SimConfig config = _world!.Config;
        byte[] field = PathField(_network.Lanes, _network.Junctions, config.MapMinX, config.MapMinY, config.MapWidth, config.MapHeight);
        TakeThePathField(material, field);
        PathFieldBakes++;
        LastPathFieldMs = (Stopwatch.GetTimestamp() - started) * 1000.0 / Stopwatch.Frequency;
    }

    /// <summary>A new field to the layers: snapped to, faded to, or — the same bytes as shown — nothing uploaded.</summary>
    private void TakeThePathField(ShaderMaterial material, byte[] field)
    {
        SimConfig config = _world!.Config;
        int w = config.MapWidth * PathTexelsPerTile, h = config.MapHeight * PathTexelsPerTile;

        // ⭐ The fade (A169, `path-crossfade.md`): the texture that showed the old field becomes the one faded FROM, and the
        // other takes the new field — no copy in the usual case. Mid-fade, what was on screen is baked into the "from" side
        // once. A new world (a load, a founding) or a first field snaps; a field byte for byte the one shown leaves a running
        // fade running and uploads nothing.
        double now = _world.Tick + _alpha;
        bool sameWorld = _pathFieldShown is not null && ReferenceEquals(_pathsWorld, _world.Paths) && _pathFieldShown.Length == field.Length;
        _pathsWorld = _world.Paths;
        if (sameWorld && field.AsSpan().SequenceEqual(_pathFieldShown))
        {
            field = _pathFieldShown!;
        }
        else if (sameWorld)
        {
            float t = PathFadeAt(now);
            byte[] was = t >= 1f || _pathFieldWas is null ? _pathFieldShown! : LerpPathField(_pathFieldWas, _pathFieldShown!, t);
            (_pathsTexture, _pathsTextureFrom) = (_pathsTextureFrom, _pathsTexture);
            if (!ReferenceEquals(was, _pathFieldShown))
            {
                Upload(ref _pathsTextureFrom, was);
                PathFadeMidBakes++;
            }

            _pathFieldWas = was;
            _pathFadeStart = now;
            _pathFadeShort = _pathFadeByWheels;
            PathFades++;
        }
        else
        {
            _pathFieldWas = null;
            _pathFadeStart = double.NegativeInfinity;
        }

        if (!ReferenceEquals(field, _pathFieldShown) || _pathsTexture is null)
        {
            _pathFieldShown = field;
            Upload(ref _pathsTexture, field);
        }

        void Upload(ref ImageTexture? texture, byte[] bytes)
        {
            using Image image = Image.CreateFromData(w, h, false, Image.Format.Rgb8, bytes); // ⛔ `using` (A45)
            if (texture is null || texture.GetWidth() != w || texture.GetHeight() != h)
            {
                texture = ImageTexture.CreateFromImage(image);
            }
            else
            {
                texture.Update(image);
            }
        }

        material.SetShaderParameter("path_map", _pathsTexture!);
        if (_pathsTextureFrom is not null)
        {
            material.SetShaderParameter("path_map_from", _pathsTextureFrom);
        }

        HandThePathFadeOver();
        material.SetShaderParameter("paths_on", true);
    }

    // ⭐ The fade's state, kept where the network changes (CLAUDE.md: nothing derivable rebuilt per frame): the bytes each
    // texture holds, the world they were baked for, and the game time the fade began. A frame only reads the clock.
    private ImageTexture? _pathsTextureFrom;
    private byte[]? _pathFieldShown;
    private byte[]? _pathFieldWas;
    private PathWear? _pathsWorld;
    private double _pathFadeStart = double.NegativeInfinity;

    /// <summary>
    /// Whether the last collection was the carter's wheels alone (W11, D1109), and whether the running fade began from one.
    /// </summary>
    /// <remarks>
    /// ⭐ Joe, of D1108's replay: <i>"now no tracks show"</i>. While he drives the trails are re-collected once a day, and each new
    /// field restarted the look's 60-tick fade from what was on screen — a stretch got a fifteenth of the way in a day, and a
    /// distance field shows nothing until most of the way, so his track trailed him by weeks. A fade his wheels began runs a day
    /// (<see cref="PathFadeTicksFor"/>), so each day's stretch is in before the next is laid.
    /// </remarks>
    private bool _pathFadeByWheels;

    private bool _pathFadeShort;
    private float _pathFadeHanded = 1f;

    /// <summary>How many fades have started, and how many of them began mid-fade (the "from" field baked) — for the probe.</summary>
    internal int PathFades { get; private set; }

    internal int PathFadeMidBakes { get; private set; }

    /// <summary>
    /// The fade at a game time: 0 the old field, 1 the new. Over the look's <see cref="ValleyWatercolourLook.PathFadeTicks"/>
    /// of game time from the tick the network changed, so a pause holds it and the game's speed scales it (A169).
    /// </summary>
    private float PathFadeAt(double now)
    {
        float ticks = PathFadeTicksFor(ValleyWatercolourLook.Current.PathFadeTicks, _pathFadeShort, _world?.Config.TicksPerDay ?? 1);
        return ticks <= 0f ? 1f : (float)Math.Clamp((now - _pathFadeStart) / ticks, 0.0, 1.0);
    }

    /// <summary>How long a fade runs, in ticks: the look's, or at most a day when the carter's wheels began it (D1109). Pure.</summary>
    internal static float PathFadeTicksFor(float look, bool byWheels, int ticksPerDay) => byWheels ? Math.Min(look, ticksPerDay) : look;

    /// <summary>The fade to both layers — a uniform from the game clock, each draw while it runs (as the season is).</summary>
    private void HandThePathFadeOver()
    {
        if (_world is null)
        {
            return;
        }

        float t = PathFadeAt(_world.Tick + _alpha);
        _pathFadeHanded = t;
        float patch = ValleyWatercolourLook.Current.PathFadePatch;
        Hand(_watercolourMaterial);
        Hand(_fieldsMaterial);

        // The fields' layer cuts the crop with the same blend (`painted-paths.md §3.7`), so it takes the same three.
        void Hand(ShaderMaterial? m)
        {
            if (m is null)
            {
                return;
            }

            m.SetShaderParameter("path_fade", t);
            m.SetShaderParameter("path_fade_patch", patch);
            if (_pathsTextureFrom is not null)
            {
                m.SetShaderParameter("path_map_from", _pathsTextureFrom);
            }
        }
    }

    /// <summary>Two fields blended byte by byte at t — what the shader shows mid-fade, less the patches.</summary>
    internal static byte[] LerpPathField(byte[] from, byte[] to, float t)
    {
        var mixed = new byte[to.Length];
        // ⭐ Every core a band, and a byte the same on both sides is itself at any t (D1313): the ground's mix is 3.7 MB of mostly that.
        const int band = 1 << 17;
        System.Threading.Tasks.Parallel.For(0, (to.Length + band - 1) / band, b =>
        {
            int last = Math.Min(to.Length, (b + 1) * band);
            for (int i = b * band; i < last; i++)
            {
                mixed[i] = from[i] == to[i] ? to[i] : (byte)Math.Clamp(MathF.Round(from[i] + ((to[i] - from[i]) * t)), 0f, 255f);
            }
        });

        return mixed;
    }

    /// <summary>The look's path values to the layer, once, as it is built.</summary>
    private static void HandThePathLookOver(ShaderMaterial material, ValleyWatercolourLook look)
    {
        // Off until a field is handed over: an unset field reads black, which would say "inside a track" everywhere.
        material.SetShaderParameter("paths_on", false);
        material.SetShaderParameter("path_field_range", new Vector2(PathFieldNear, PathFieldFar));
        material.SetShaderParameter("path_worn_srgb", Srgb(look.PathWorn));
        material.SetShaderParameter("path_packed_srgb", Srgb(look.PathPacked));
        material.SetShaderParameter("path_halo_srgb", Srgb(look.PathHalo));
        material.SetShaderParameter("path_halo_tiles", look.PathHaloTiles);
        material.SetShaderParameter("path_halo_strength", look.PathHaloStrength);
        material.SetShaderParameter("path_mottle", look.PathMottle);
        material.SetShaderParameter("path_rim", look.PathRim);
        material.SetShaderParameter("path_ruts", look.PathRuts);
        material.SetShaderParameter("path_wobble_tiles", look.PathWobbleTiles);
        material.SetShaderParameter("path_pen_strength", look.PathPenStrength);
        material.SetShaderParameter("path_pen_worn_share", look.PathPenWornShare);
        material.SetShaderParameter("path_pen_width_share", look.PathPenWidthShare);
        material.SetShaderParameter("path_pen_fade_px", look.PathPenFadePxPerTile);
        material.SetShaderParameter("path_snow_clear", look.PathSnowClear);
        material.SetShaderParameter("path_trail", look.PathTrail);
        material.SetShaderParameter("path_trail_feet", look.PathTrailFeet);
    }

    /// <summary>
    /// ⭐ The path field (§4): for every texel of the map, eight a tile, the lane feature whose edge lies nearest — R its
    /// signed distance to the edge (tiles, <see cref="PathFieldNear"/> to <see cref="PathFieldFar"/>, inside negative),
    /// G its half-width there (thousandths of a tile), B whether it is packed. Pure: the same network, the same bytes.
    /// </summary>
    /// <remarks>
    /// The features are the mesh's own (<c>LayTrails</c>): every segment of a lane at the worn half-width, or the packed one
    /// where both its points are packed; a dead end tapering to <see cref="TrailEndWidthShare"/> over its last segment (a
    /// two-point lane dead at both ends from its middle); a lone point a disc; a junction a disc
    /// <see cref="TrailJunctionWidening"/> wider. The least signed distance wins, so a junction's wider disc covers its lanes
    /// as the mesh's does.
    /// </remarks>
    internal static byte[] PathField(
        IReadOnlyList<TrailNetwork.Lane> lanes, IReadOnlyList<(Vector2 At, byte Grade)> junctions, int minX, int minY, int width, int height,
        int rows = PathTexelsPerTile * 4)
    {
        int m = PathTexelsPerTile, bw = width * m, bh = height * m;
        var best = new float[bw * bh];
        Array.Fill(best, PathFieldFar);
        var bytes = new byte[bw * bh * 3];
        for (int i = 0; i < bw * bh; i++)
        {
            bytes[i * 3] = 255;
        }

        var features = new List<(Vector2 A, Vector2 B, float Ha, float Hb, bool Packed)>();
        foreach (TrailNetwork.Lane lane in lanes)
        {
            Vector2[] p = lane.Points;
            int n = p.Length;
            if (n == 1)
            {
                bool lone = lane.Grades[0] >= 2;
                float half = lone ? TrailHalfWidth : WornTrailHalfWidth;
                Feature(p[0], p[0], half, half, lone);
                continue;
            }

            int segments = lane.Closed ? n : n - 1;
            for (int k = 0; k < segments; k++)
            {
                Vector2 a = p[k], b = p[(k + 1) % n];
                bool packed = lane.Grades[k] >= 2 && lane.Grades[(k + 1) % n] >= 2;
                float baseHalf = packed ? TrailHalfWidth : WornTrailHalfWidth;
                bool deadStart = !lane.Closed && k == 0 && lane.StartsAtADeadEnd;
                bool deadEnd = !lane.Closed && k == segments - 1 && lane.EndsAtADeadEnd;
                if (deadStart && deadEnd)
                {
                    Vector2 middle = (a + b) / 2f;
                    Feature(a, middle, baseHalf * TrailEndWidthShare, baseHalf, packed);
                    Feature(middle, b, baseHalf, baseHalf * TrailEndWidthShare, packed);
                    continue;
                }

                Feature(a, b, deadStart ? baseHalf * TrailEndWidthShare : baseHalf, deadEnd ? baseHalf * TrailEndWidthShare : baseHalf, packed);
            }
        }

        foreach ((Vector2 at, byte grade) in junctions)
        {
            bool packed = grade >= 2;
            float half = (packed ? TrailHalfWidth : WornTrailHalfWidth) * TrailJunctionWidening;
            Feature(at, at, half, half, packed);
        }

        // ⭐ Laid in bands of rows, every core a band (D1313): each band takes every feature in its order over its own rows alone, so
        // the bytes are the ones a single pass lays.
        System.Threading.Tasks.Parallel.For(0, (bh + rows - 1) / rows, band =>
        {
            foreach ((Vector2 a, Vector2 b, float ha, float hb, bool packed) in features)
            {
                Lay(a, b, ha, hb, packed, band * rows, Math.Min(bh, (band + 1) * rows) - 1);
            }
        });

        return bytes;

        void Feature(Vector2 a, Vector2 b, float ha, float hb, bool packed) => features.Add((a, b, ha, hb, packed));

        // A capsule from a to b whose half-width runs from ha to hb, over the texels within reach of it.
        void Lay(Vector2 a, Vector2 b, float ha, float hb, bool packed, int firstRow, int lastRow)
        {
            float reach = Math.Max(ha, hb) + PathFieldFar;
            // Texel (tx, ty)'s centre is at tile minX − ½ + (tx + ½) / m.
            int x0 = Math.Max(0, (int)MathF.Floor((Math.Min(a.X, b.X) - reach - minX + 0.5f) * m));
            int x1 = Math.Min(bw - 1, (int)MathF.Ceiling((Math.Max(a.X, b.X) + reach - minX + 0.5f) * m));
            int y0 = Math.Max(firstRow, (int)MathF.Floor((Math.Min(a.Y, b.Y) - reach - minY + 0.5f) * m));
            int y1 = Math.Min(lastRow, (int)MathF.Ceiling((Math.Max(a.Y, b.Y) + reach - minY + 0.5f) * m));
            Vector2 ab = b - a;
            float length2 = ab.LengthSquared();
            for (int ty = y0; ty <= y1; ty++)
            {
                float py = minY - 0.5f + ((ty + 0.5f) / m);
                for (int tx = x0; tx <= x1; tx++)
                {
                    float px = minX - 0.5f + ((tx + 0.5f) / m);
                    var at = new Vector2(px, py);
                    float t = length2 > 1e-8f ? Math.Clamp((at - a).Dot(ab) / length2, 0f, 1f) : 0f;
                    float half = ha + ((hb - ha) * t);
                    float signed = (at - (a + (ab * t))).Length() - half;
                    int i = (ty * bw) + tx;
                    if (signed < best[i])
                    {
                        best[i] = signed;
                        float r = (Math.Max(signed, PathFieldNear) - PathFieldNear) / (PathFieldFar - PathFieldNear);
                        bytes[i * 3] = (byte)Math.Clamp(MathF.Round(r * 255f), 0f, 255f);
                        bytes[(i * 3) + 1] = (byte)Math.Clamp(MathF.Round(half * 1000f), 0f, 255f);
                        bytes[(i * 3) + 2] = packed ? (byte)255 : (byte)0;
                    }
                }
            }
        }
    }

    /// <summary>The field's signed distance at a texel, back in tiles — for the probe.</summary>
    internal static float PathFieldSignedAt(byte[] field, int bw, int tx, int ty) =>
        PathFieldNear + (field[((ty * bw) + tx) * 3] / 255f * (PathFieldFar - PathFieldNear));

    /// <summary>The texel whose centre is nearest a tile-space point, for a field whose map starts at minX, minY.</summary>
    internal static (int X, int Y) PathTexelOf(Vector2 at, int minX, int minY) =>
        ((int)MathF.Floor((at.X - minX + 0.5f) * PathTexelsPerTile), (int)MathF.Floor((at.Y - minY + 0.5f) * PathTexelsPerTile));

    /// <summary>
    /// ⭐ The probe's <c>painted paths:</c> line (A72, <c>painted-paths.md §6</c>): the field on a made-up network, then on
    /// the probe's own valley with the tick on — the field built for the network, the look handed over, the mesh not drawn.
    /// </summary>
    /// <remarks>⚠️ The shader runs only inside a drawn frame, which never happens headless (D340): renders are its check.</remarks>
    internal string ThePaintedPathsHold()
    {
        if (_world is not SimWorld world)
        {
            return "[widths] painted paths: ⛔ no world";
        }

        var faults = new List<string>();
        try
        {
            // A made-up network on a 12 × 6 map whose corner tile is (0, 0): a packed lane along y = 1 from x = 1 to 10; a worn
            // lane down x = 5 from y = 1 to a dead end at y = 5; a packed junction where they meet.
            var packedLane = new TrailNetwork.Lane(new[] { new Vector2(1, 1), new Vector2(5, 1), new Vector2(10, 1) }, new byte[] { 2, 2, 2 }, false, false, false);
            var wornLane = new TrailNetwork.Lane(new[] { new Vector2(5, 1), new Vector2(5, 3), new Vector2(5, 5) }, new byte[] { 1, 1, 1 }, false, false, true);
            var lanes = new[] { packedLane, wornLane };
            var meets = new[] { (new Vector2(5, 1), (byte)2) };
            byte[] field = PathField(lanes, meets, 0, 0, 12, 6);
            int bw = 12 * PathTexelsPerTile;
            float At(float x, float y)
            {
                (int tx, int ty) = PathTexelOf(new Vector2(x, y), 0, 0);
                return PathFieldSignedAt(field, bw, tx, ty);
            }

            byte PackedAt(float x, float y)
            {
                (int tx, int ty) = PathTexelOf(new Vector2(x, y), 0, 0);
                return field[(((ty * bw) + tx) * 3) + 2];
            }

            // ⚠️ Every point asked is a texel's centre (multiples of an eighth, less a sixteenth), so the field is compared with
            // the exact distance there, not with a texel's neighbour's.
            // On the packed lane's middle: inside by its half-width less a sixteenth; a tile off it: past the field's reach.
            float middle = At(8.0625f, 1.0625f), off = At(8.0625f, 2.0625f);
            if (MathF.Abs(middle - (0.0625f - TrailHalfWidth)) > 0.005f || off < PathFieldFar - 0.005f)
            {
                faults.Add($"the packed lane reads {middle:0.####} on its middle and {off:0.###} a tile off (want {0.0625f - TrailHalfWidth:0.####}, and the reach {PathFieldFar})");
            }

            // Packed on the packed lane, not on the worn one; and each lane's half-width, for the ruts, in thousandths.
            if (PackedAt(8.0625f, 1.0625f) != 255 || PackedAt(5.0625f, 3.0625f) != 0)
            {
                faults.Add($"packed reads {PackedAt(8.0625f, 1.0625f)} on the packed lane and {PackedAt(5.0625f, 3.0625f)} on the worn one (want 255, 0)");
            }

            (int hx, int hy) = PathTexelOf(new Vector2(8.0625f, 1.0625f), 0, 0);
            (int wx, int wy) = PathTexelOf(new Vector2(5.0625f, 2.0625f), 0, 0);
            byte packedHalf = field[(((hy * bw) + hx) * 3) + 1], wornHalf = field[(((wy * bw) + wx) * 3) + 1];
            if (packedHalf != 170 || wornHalf != 140)
            {
                faults.Add($"the half-widths read {packedHalf} on the packed lane and {wornHalf} on the worn (want 170, 140 thousandths)");
            }

            // The edges where the mesh's are: the packed lane's at 0.17 of a tile, the worn's at 0.14 — a texel 0.1875 out reads
            // the difference, outside by a little on both.
            float packedEdge = At(8.0625f, 1.1875f), wornEdge = At(5.1875f, 3.0625f);
            if (MathF.Abs(packedEdge - (0.1875f - TrailHalfWidth)) > 0.005f || MathF.Abs(wornEdge - (0.1875f - WornTrailHalfWidth)) > 0.005f)
            {
                faults.Add($"0.1875 out the packed lane reads {packedEdge:0.####} and the worn {wornEdge:0.####} (want {0.1875f - TrailHalfWidth:0.####} and {0.1875f - WornTrailHalfWidth:0.####}: the edges at 0.17 and 0.14)");
            }

            // The dead end narrower than its lane: a sixteenth off its line is outside by its tip, inside two tiles back.
            float atTheTip = At(5.0625f, 4.9375f), alongIt = At(5.0625f, 3.0625f);
            if (!(atTheTip > 0f) || !(alongIt < 0f))
            {
                faults.Add($"the dead end reads {atTheTip:0.####} by its tip and {alongIt:0.####} two tiles back (want outside, inside)");
            }

            // The junction wider than its lanes: on the far side of the packed lane from the worn one, just past the packed
            // lane's edge, the junction's disc still holds the texel — and without the junction it does not.
            float byTheJunction = At(5.0625f, 0.8125f);
            byte[] noJunction = PathField(lanes, Array.Empty<(Vector2, byte)>(), 0, 0, 12, 6);
            (int jx, int jy) = PathTexelOf(new Vector2(5.0625f, 0.8125f), 0, 0);
            float withoutIt = PathFieldSignedAt(noJunction, bw, jx, jy);
            if (!(byTheJunction < 0f) || !(withoutIt > 0f))
            {
                faults.Add($"beside the junction the field reads {byTheJunction:0.####} and without the junction {withoutIt:0.####} (want inside, outside: the disc is wider)");
            }

            // The same bytes twice; an empty network bakes nothing.
            if (!field.AsSpan().SequenceEqual(PathField(lanes, meets, 0, 0, 12, 6)))
            {
                faults.Add("the same network baked twice is not the same bytes");
            }

            byte[] empty = PathField(Array.Empty<TrailNetwork.Lane>(), Array.Empty<(Vector2, byte)>(), 0, 0, 12, 6);
            for (int i = 0; i < empty.Length; i += 3)
            {
                if (empty[i] != 255)
                {
                    faults.Add("an empty network marks a texel");
                    break;
                }
            }

            // The probe's own valley, the tick on: the field baked for the network on screen, the look handed over, no mesh.
            bool wasOn = _watercolour;
            ShowWatercolour(true);
            CollectTheTrailsIfTheyMoved(world);
            _pathsOf = null;
            HandThePathsOver();
            ShaderMaterial? material = _watercolourMaterial;
            ValleyWatercolourLook look = ValleyWatercolourLook.Current;
            SimConfig config = world.Config;
            bool painted = PathsArePainted;
            ShowWatercolour(false);
            bool paintedOff = PathsArePainted;
            ShowWatercolour(wasOn);
            if (!painted || paintedOff || !ReferenceEquals(_pathsOf, _network) || _pathsTexture is null
                || _pathsTexture.GetWidth() != config.MapWidth * PathTexelsPerTile || _pathsTexture.GetHeight() != config.MapHeight * PathTexelsPerTile)
            {
                faults.Add($"with the tick on the paths are painted {painted} (want true), off {paintedOff} (want false); the field {_pathsTexture?.GetWidth()} × {_pathsTexture?.GetHeight()} (want eight texels a tile), baked for the network on screen {ReferenceEquals(_pathsOf, _network)}");
            }

            if (material is null
                || !material.GetShaderParameter("paths_on").AsBool()
                || material.GetShaderParameter("path_map").AsGodotObject() != _pathsTexture
                || material.GetShaderParameter("path_field_range").AsVector2() != new Vector2(PathFieldNear, PathFieldFar)
                || material.GetShaderParameter("path_worn_srgb").AsVector3() != Srgb(look.PathWorn)
                || material.GetShaderParameter("path_packed_srgb").AsVector3() != Srgb(look.PathPacked)
                || material.GetShaderParameter("path_halo_srgb").AsVector3() != Srgb(look.PathHalo)
                || material.GetShaderParameter("path_halo_tiles").AsVector2() != look.PathHaloTiles
                || material.GetShaderParameter("path_halo_strength").AsVector2() != look.PathHaloStrength
                || material.GetShaderParameter("path_mottle").AsVector2() != look.PathMottle
                || material.GetShaderParameter("path_rim").AsVector2() != look.PathRim
                || material.GetShaderParameter("path_ruts").AsSingle() != look.PathRuts
                || material.GetShaderParameter("path_wobble_tiles").AsSingle() != look.PathWobbleTiles
                || material.GetShaderParameter("path_pen_strength").AsSingle() != look.PathPenStrength
                || material.GetShaderParameter("path_pen_worn_share").AsSingle() != look.PathPenWornShare
                || material.GetShaderParameter("path_pen_width_share").AsSingle() != look.PathPenWidthShare
                || material.GetShaderParameter("path_pen_fade_px").AsSingle() != look.PathPenFadePxPerTile
                || material.GetShaderParameter("path_snow_clear").AsSingle() != look.PathSnowClear
                || material.GetShaderParameter("path_trail").AsVector4() != look.PathTrail
                || material.GetShaderParameter("path_trail_feet").AsVector3() != look.PathTrailFeet)
            {
                faults.Add("a painted path value on the layer is not the look file's, or the field not handed over");
            }

            // ⭐ The crossfade (A169), with the tick on again.
            ShowWatercolour(true);
            ThePathFadeHolds(world, faults);
            ShowWatercolour(wasOn);

            // The look draws a track: on, the dirt lighter than the halo, the packed dirt deeper than the worn, a pen.
            if (!look.PathOn || !(look.PathWorn.Luminance > look.PathPacked.Luminance) || !(look.PathPacked.Luminance > look.PathHalo.Luminance)
                || look.PathPenStrength <= 0f || !(look.PathPenWornShare < 1f) || look.PathWobbleTiles >= WornTrailHalfWidth * 0.5f)
            {
                faults.Add($"{ValleyWatercolourLook.Path} draws no track: on {look.PathOn}, the worn dirt not lighter than the packed or the packed not lighter than the halo, no pen, the worn pen not fainter, or the edge wandering half a lane");
            }

            // The trampled trail (A82): the grass turned part way, never all the way to bare; the flecks' noise band in order and
            // inside 0–1; a fleck some earth; the two foot-lines inside the lane (0 to 2 across) and apart.
            Vector4 trail = look.PathTrail;
            Vector3 feet = look.PathTrailFeet;
            if (!(trail.X > 0f && trail.X < 1f) || !(trail.Y >= 0f && trail.Y < trail.Z && trail.Z <= 1f) || !(trail.W > 0f && trail.W <= 1f)
                || !(feet.X > 0f && feet.X < feet.Y && feet.Y < 2f && feet.Z > 0f))
            {
                faults.Add($"{ValleyWatercolourLook.Path} draws no trampled trail as §3.5 says: {trail}, the feet {feet}");
            }

            return faults.Count == 0
                ? $"[widths] painted paths: ✅ on a made-up network the lanes inside and a tile off outside, packed apart from worn, the edges at the mesh's widths, the dead end narrower and the junction wider, the same bytes twice, nothing from no network; the valley's field {config.MapWidth * PathTexelsPerTile} × {config.MapHeight * PathTexelsPerTile} for {_network.Lanes.Count} lanes in {LastPathFieldMs:F1}ms; the look's values handed over; the mesh not drawn with the tick, drawn without; the fade {ValleyWatercolourLook.Current.PathFadeTicks:0} ticks: a new world and an unchanged field draw as they are, a change fades from the texture that showed the old (no copy) 0 → ½ → 1 in game time on both layers, mid-fade from what was shown"
                : $"[widths] painted paths: ⛔ {string.Join("; ", faults)}";
        }
        catch (Exception e)
        {
            // Trap 33: a probe line that throws never reaches `done.` and leaves a headless Godot running.
            return $"[widths] painted paths: ⛔ threw {e.GetType().Name}: {e.Message}";
        }
    }

    /// <summary>
    /// The probe's half of the crossfade (A169, <c>path-crossfade.md §7</c>), on the probe's valley with the tick on: two
    /// made-up fields handed over in turn, the valley's own put back after. ⚠️ The blend and its patches are the shader's,
    /// draw-time, so the renders check them; this checks what reaches it.
    /// </summary>
    private void ThePathFadeHolds(SimWorld world, List<string> faults)
    {
        if (_watercolourMaterial is not ShaderMaterial material)
        {
            faults.Add("the fade: switched on, no valley layer");
            return;
        }

        // The spec's numbers, not the file's (trap 25): half a season, 60 ticks, inside the season so a fade ends before the
        // next turn; patchy, but short of 1, where no place would move until the very end.
        ValleyWatercolourLook look = ValleyWatercolourLook.Current;
        SimConfig config = world.Config;
        int season = config.TicksPerDay * config.DaysPerSeason;
        float ticks = look.PathFadeTicks;
        if (ticks != 60f || ticks > season || !(look.PathFadePatch > 0f && look.PathFadePatch < 1f))
        {
            faults.Add($"the fade lasts {ticks} ticks (want 60, half a season, inside the season's {season}) at patchiness {look.PathFadePatch} (want between 0 and 1)");
        }

        // Two made-up networks in the valley's own frame: a packed lane across its middle, then a worn one two tiles over.
        int cx = config.MapMinX + (config.MapWidth / 2), cy = config.MapMinY + (config.MapHeight / 2);
        TrailNetwork.Lane LaneAt(int y, byte grade) =>
            new(new[] { new Vector2(cx - 6, y), new Vector2(cx, y), new Vector2(cx + 6, y) }, new[] { grade, grade, grade }, false, false, false);
        byte[] Bake(TrailNetwork.Lane lane) =>
            PathField(new[] { lane }, Array.Empty<(Vector2, byte)>(), config.MapMinX, config.MapMinY, config.MapWidth, config.MapHeight);
        byte[] first = Bake(LaneAt(cy, 2)), second = Bake(LaneAt(cy + 2, 1));
        double now = world.Tick + _alpha;
        int fades = PathFades, midBakes = PathFadeMidBakes;
        static float FadeOn(ShaderMaterial m) => m.GetShaderParameter("path_fade").AsSingle();

        // A new world — a load, a founding — is drawn as it is.
        _pathsWorld = null;
        TakeThePathField(material, first);
        if (PathFades != fades || FadeOn(material) != 1f || !ReferenceEquals(_pathFieldShown, first))
        {
            faults.Add($"a new world faded ({PathFades - fades} fades, path_fade {FadeOn(material)}): want it drawn as it is");
        }

        // The same bytes again: no fade, nothing uploaded.
        ImageTexture? shown = _pathsTexture;
        TakeThePathField(material, (byte[])first.Clone());
        if (PathFades != fades || !ReferenceEquals(_pathsTexture, shown) || !ReferenceEquals(_pathFieldShown, first))
        {
            faults.Add("an unchanged field started a fade or was uploaded again");
        }

        // A change: the texture that showed the old field is the one faded from (no copy), the other takes the new; 0 at once.
        TakeThePathField(material, second);
        HandTheFieldsThePaths();
        if (PathFades != fades + 1 || PathFadeMidBakes != midBakes || shown is null || !ReferenceEquals(_pathsTextureFrom, shown)
            || _pathsTexture is null || ReferenceEquals(_pathsTexture, shown) || !ReferenceEquals(_pathFieldShown, second) || !ReferenceEquals(_pathFieldWas, first)
            || !ReferenceEquals(material.GetShaderParameter("path_map").AsGodotObject(), _pathsTexture)
            || !ReferenceEquals(material.GetShaderParameter("path_map_from").AsGodotObject(), shown)
            || FadeOn(material) != 0f || !Mathf.IsEqualApprox(material.GetShaderParameter("path_fade_patch").AsSingle(), look.PathFadePatch))
        {
            faults.Add($"a changed field: {PathFades - fades} fades (want 1), {PathFadeMidBakes - midBakes} bakes of the old (want 0), faded from the texture that showed it {ReferenceEquals(_pathsTextureFrom, shown)}, the new in the other {_pathsTexture is not null && !ReferenceEquals(_pathsTexture, shown)}, both on the layer, path_fade {FadeOn(material)} (want 0) at the look's patchiness");
        }

        // The crop's cut fades with the track, to the pixel: the fields' layer holds the same three.
        if (_fieldsMaterial is ShaderMaterial fields
            && (FadeOn(fields) != 0f || !ReferenceEquals(fields.GetShaderParameter("path_map_from").AsGodotObject(), shown)
                || !ReferenceEquals(fields.GetShaderParameter("path_map").AsGodotObject(), _pathsTexture)
                || !Mathf.IsEqualApprox(fields.GetShaderParameter("path_fade_patch").AsSingle(), look.PathFadePatch)))
        {
            faults.Add($"the fields' layer does not fade with the valley's: path_fade {FadeOn(fields)} (want 0), the two fields not the valley's");
        }

        // In game time, through the frame's own call (the network unchanged): halfway at half the ticks, the same again at the
        // same time (a pause holds it), whole at the end.
        _pathsOf = _network;
        _pathFadeStart = now - (ticks / 2);
        HandThePathsOver();
        float half = FadeOn(material);
        HandThePathsOver();
        float held = FadeOn(material);
        _pathFadeStart = now - ticks;
        HandThePathsOver();
        float whole = FadeOn(material);
        if (!Mathf.IsEqualApprox(half, 0.5f) || held != half || whole != 1f || _pathFadeHanded != 1f)
        {
            faults.Add($"the fade reads {half} halfway, {held} again at the same time, {whole} at the end (want 0.5, the same, 1)");
        }

        // A change mid-fade starts from what was on screen — the old and new blended there — so nothing jumps back.
        _pathFadeStart = now - (ticks / 2);
        float midway = PathFadeAt(now);
        TakeThePathField(material, first);
        byte[] blended = LerpPathField(first, second, midway);
        if (PathFades != fades + 2 || PathFadeMidBakes != midBakes + 1 || _pathFieldWas is null || !_pathFieldWas.AsSpan().SequenceEqual(blended)
            || blended.AsSpan().SequenceEqual(first) || blended.AsSpan().SequenceEqual(second) || !ReferenceEquals(_pathFieldShown, first) || FadeOn(material) != 0f)
        {
            faults.Add($"a change mid-fade: {PathFadeMidBakes - midBakes} bakes of what was shown (want 1), from the blend at {midway} {_pathFieldWas is not null && _pathFieldWas.AsSpan().SequenceEqual(blended)}, path_fade {FadeOn(material)} (want 0)");
        }

        // The valley's own field put back after the tick goes off and on — the field was not kept up while it was off, so it
        // is drawn as it is, never faded to from a field gone stale.
        ShowWatercolour(false);
        ShowWatercolour(true);
        _pathsOf = null;
        HandThePathsOver();
        HandTheFieldsThePaths();
        if (FadeOn(material) != 1f || PathFades != fades + 2 || _pathFieldShown is null || _pathFieldShown.AsSpan().SequenceEqual(first))
        {
            faults.Add($"the tick off and on again, the valley's own field faded in (path_fade {FadeOn(material)}, {PathFades - fades - 2} more fades) or was not put back");
        }
    }
}
