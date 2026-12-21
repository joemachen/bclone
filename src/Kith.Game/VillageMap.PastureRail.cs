using Godot;
using Kith.Sim.World;

namespace Kith.Game;

/// <remarks>
/// ⭐ THE BARN'S POST AND RAIL, SMOOTHED THROUGH THE TILE STEPS (A555, <c>specs/pasture-rail.md</c>; Joe's Stonebridge notes, 2026-12-20: <i>"barn
/// fencing?"</i> and <i>"why do the barn fences have staircasing?"</i>, and of the mocks the painted post and rail, smoothed, at his <i>"All but the
/// cemetery"</i>). With the watercolour on, a pasture's fence is a painted strip of posts and two rails (<see cref="PastureRailAt"/>) laid along
/// its line instead of the pen's thin brown one. The line is D610's — the fenced tiles traced and rounded — with a running mean a tile and a
/// half wide taken along it twice (<see cref="SmoothedAround"/>), so a diagonal side made of whole-tile steps runs straight through their
/// middles; then the gate is cut out of it, as before. The caps to the pasture's side, the shadow to the outside. A fence still being built
/// is drawn faint, as the line was.
/// <para>
/// ⭐ Under the leaves: the fence is drawn with the ground, before the painted canopy (A36), so a crown overhanging it hides it as a real one
/// would — Joe's <i>"we'll need to figure out how fences and tree canopies work together"</i>. The strip is built with the trace, never a frame.
/// ⛔ View only: the walls are the sim's, unmoved — the smoothing moves the drawing, never where a beast or a walker is stopped.
/// </para>
/// </remarks>
public partial class VillageMap
{
    /// <summary>The post and rail: 1152 × 96, a post every 144 pixels, the caps at the top.</summary>
    internal const string PastureRailAt = "res://textures/ground/rail.png";

    /// <summary>How wide the strip is across the line, in tiles, centred on it.</summary>
    internal const float PastureRailWidth = 0.36f;

    /// <summary>How long one repeat of the strip is along the line, in tiles (eight posts), before it is fitted a whole number of times along.</summary>
    internal const float PastureRailRepeatTiles = 4.32f;

    /// <summary>The running mean's width along the fence, in tiles, and how many times it is taken.</summary>
    internal const float PastureSmoothTiles = 1.6f;

    internal const int PastureSmoothPasses = 2;

    /// <summary>How far apart the line is sampled before it is smoothed, in tiles.</summary>
    private const float PastureSampleTiles = 0.1f;

    /// <summary>Each pasture fence's painted strip in tile space, and how much of it shows (a fence being built, faint).</summary>
    private readonly List<(Vector2[] Points, Vector2[] Uvs, int[] Indices, float Shows)> _pastureRails = new();

    /// <summary>The pasture fences' lines in <see cref="_zoneOutlines"/>, so the painted map draws the rail instead.</summary>
    private readonly HashSet<Vector2[]> _pastureFenceLoops = new(ReferenceEqualityComparer.Instance);

    private CanvasTexture? _pastureRailPainting;
    private bool _pastureRailLooked;

    /// <summary>The painted strips of one pasture's fence, kept beside its outlines (the trace).</summary>
    private void KeepThePastureRails(IReadOnlyList<GridPos> tiles, (GridPos Inside, GridPos Outside)? gate, bool stands)
    {
        foreach ((Vector2[] points, Vector2[] uvs, int[] indices) in PastureRails(tiles, gate))
        {
            _pastureRails.Add((points, uvs, indices, stands ? 1f : 0.35f));
        }
    }

    /// <summary>
    /// Pure: a pasture's painted fence — D610's traced loops, smoothed (<see cref="SmoothedAround"/>), the gate cut out, each run a strip
    /// (<see cref="StripAlong"/>) with the caps to the pasture's side. In tile space.
    /// </summary>
    internal static List<(Vector2[] Points, Vector2[] Uvs, int[] Indices)> PastureRails(IReadOnlyList<GridPos> tiles, (GridPos Inside, GridPos Outside)? gate)
    {
        var strips = new List<(Vector2[], Vector2[], int[])>();
        foreach ((Vector2[] line, bool closed, float side) in PastureRailLines(tiles, gate))
        {
            if (StripAlong(line, closed, side, PastureRailWidth / 2f, PastureRailWidth / 2f, PastureRailRepeatTiles) is (Vector2[] points, Vector2[] uvs, int[] indices))
            {
                strips.Add((points, uvs, indices));
            }
        }

        return strips;
    }

    /// <summary>Pure: the smoothed lines the rail is laid along, whether each is a whole loop, and which side of it the pasture lies.</summary>
    internal static List<(Vector2[] Line, bool Closed, float Side)> PastureRailLines(IReadOnlyList<GridPos> tiles, (GridPos Inside, GridPos Outside)? gate)
    {
        var set = new HashSet<Vector2I>(tiles.Count);
        for (int t = 0; t < tiles.Count; t++)
        {
            set.Add(new Vector2I(tiles[t].X, tiles[t].Y));
        }

        Vector2? gap = gate is { } g ? new Vector2((g.Inside.X + g.Outside.X) / 2f, (g.Inside.Y + g.Outside.Y) / 2f) : null;
        var smoothed = new List<Vector2[]>();
        foreach (Vector2[] loop in ZoneOutline.Trace(set, 1, float.PositiveInfinity))
        {
            smoothed.Add(SmoothedAround(loop, PastureSmoothTiles, PastureSmoothPasses));
        }

        float side = FieldSideOf(smoothed);
        var lines = new List<(Vector2[], bool, float)>();
        foreach (Vector2[] loop in smoothed)
        {
            var round = new Vector2[loop.Length + 1];
            loop.CopyTo(round, 0);
            round[loop.Length] = loop[0];
            foreach (List<Vector2> run in CutAtTheGate(round, gap))
            {
                bool closed = run.Count > 2 && run[0].DistanceSquaredTo(run[^1]) <= 1e-8f;
                lines.Add((run.ToArray(), closed, side));
            }
        }

        return lines;
    }

    /// <summary>
    /// Pure: a closed loop (a repeated last point is dropped) sampled every tenth of a tile and smoothed by a running mean
    /// <paramref name="windowTiles"/> long, <paramref name="passes"/> times, round the loop — the first point not repeated.
    /// </summary>
    internal static Vector2[] SmoothedAround(Vector2[] loop, float windowTiles, int passes)
    {
        int count = loop.Length;
        if (count > 1 && loop[0].DistanceSquaredTo(loop[^1]) <= 1e-8f)
        {
            count--;
        }

        if (count < 3)
        {
            return loop[..count];
        }

        // Evenly along the loop.
        var even = new List<Vector2>();
        float carried = 0f;
        for (int i = 0; i < count; i++)
        {
            Vector2 a = loop[i], b = loop[(i + 1) % count];
            float run = a.DistanceTo(b);
            float t = carried;
            while (t < run)
            {
                even.Add(a.Lerp(b, t / run));
                t += PastureSampleTiles;
            }

            carried = t - run;
        }

        int n = even.Count;
        int half = Mathf.Max(1, Mathf.RoundToInt(windowTiles / PastureSampleTiles / 2f));
        if (n <= (half * 2) + 1)
        {
            return even.ToArray();
        }

        Vector2[] line = even.ToArray();
        for (int pass = 0; pass < passes; pass++)
        {
            var next = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                Vector2 sum = Vector2.Zero;
                for (int k = -half; k <= half; k++)
                {
                    sum += line[(((i + k) % n) + n) % n];
                }

                next[i] = sum / ((half * 2) + 1);
            }

            line = next;
        }

        return line;
    }

    /// <summary>The pasture fences painted, with the ground and under the leaves (in <see cref="DrawTheZoneOutlines"/>).</summary>
    private void DrawThePastureRails()
    {
        if (_pastureRails.Count == 0 || ThePastureRailPainting() is not CanvasTexture painting)
        {
            return;
        }

        PenGivesWay();
        foreach ((Vector2[] points, Vector2[] uvs, int[] indices, float shows) in _pastureRails)
        {
            RenderingServer.CanvasItemAddTriangleArray(
                GetCanvasItem(), indices, OnScreen(points), new[] { AtNight(Colors.White with { A = shows }) }, uvs, texture: painting.GetRid());
        }
    }

    /// <summary>The post and rail, repeating along its length; null (and said once) if it is missing — the pen's line is drawn instead.</summary>
    internal CanvasTexture? ThePastureRailPainting()
    {
        if (!_pastureRailLooked)
        {
            _pastureRailLooked = true;
            _pastureRailPainting = AStripPainting(PastureRailAt, "pastures: the post and rail");
        }

        return _pastureRailPainting;
    }
}
