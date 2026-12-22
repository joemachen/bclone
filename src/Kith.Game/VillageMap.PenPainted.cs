using Godot;
using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

/// <remarks>
/// ⭐⭐ THE HOLDING PEN AND THE DROVE PAINTED (A564; Joe's Larkspur pick, <i>"All as recommended"</i>: painted hurdles, not the wattle,
/// and the drove in the pasture's paintings; <c>larkspur-art.md §5</c>). With the watercolour on the pen is a ring of woven hurdles —
/// the hurdle strip Joe saw on sheet 4, painted at Stonebridge (<c>textures/ground/hurdle.png</c>, 1152 × 96, four panels a repeat) —
/// laid along each side of its footprint, each side starting on a panel's edge; and every beast in it, and every beast in a drove,
/// is the painted beast its pasture draws: a sheep fleeced, a cow, a pig, a goat or a hen from its row. A drove's beasts face the way
/// the road goes and walk; a pen's graze, each facing its own way. With the watercolour off, or the strip missing, D1342's stand-ins.
/// </remarks>
public partial class VillageMap
{
    internal const string HurdleAt = "res://textures/ground/hurdle.png";

    /// <summary>How wide the hurdle strip lies across, in tiles, and how far one repeat runs along — the wattle's (A557), the same size.</summary>
    internal const float HurdleWidth = 0.26f, HurdleRepeatTiles = 1152f * HurdleWidth / 96f;

    /// <summary>The hurdles stand on this share of the pen's footprint, as D1342's outer ring did.</summary>
    internal const float HurdleRing = 0.92f;

    private CanvasTexture? _hurdlePainting;
    private bool _hurdleLooked;

    /// <summary>A pen's hurdle strips in view tiles, kept until the pen moves or turns (never rebuilt per frame).</summary>
    private readonly Dictionary<int, (Point At, ushort Facing, List<(Vector2[] Points, Vector2[] Uvs)> Strips)> _hurdleStrips = new();

    private static readonly int[] StripIndices = { 0, 1, 2, 0, 2, 3 };

    internal CanvasTexture? ThePaintedHurdles()
    {
        if (!_hurdleLooked)
        {
            _hurdleLooked = true;
            _hurdlePainting = AStripPainting(HurdleAt, "the holding pen: the hurdles");
        }

        return _hurdlePainting;
    }

    /// <summary>Pure: one side's hurdles from <paramref name="a"/> to <paramref name="b"/> (view tiles) — the strip along it, its first panel at <paramref name="a"/>.</summary>
    internal static (Vector2[] Points, Vector2[] Uvs) HurdleStrip(Vector2 a, Vector2 b)
    {
        Vector2 along = b - a;
        float length = along.Length();
        Vector2 d = length > 1e-6f ? along / length : Vector2.Right;
        Vector2 n = new Vector2(-d.Y, d.X) * (HurdleWidth / 2f);
        Vector2[] points = { a - n, b - n, b + n, a + n };
        float u = length / HurdleRepeatTiles;
        Vector2[] uvs = { new(0f, 0f), new(u, 0f), new(u, 1f), new(0f, 1f) };
        return (points, uvs);
    }

    /// <summary>Pure: a pen's four sides of hurdles about <paramref name="centre"/> (view tiles), turned by <paramref name="facing"/>.</summary>
    internal static List<(Vector2[] Points, Vector2[] Uvs)> HurdlesRound(Vector2 centre, float width, float height, ushort facing)
    {
        Vector2[] quad = FootprintQuadAt(centre, width * HurdleRing, height * HurdleRing, facing, 1f);
        var strips = new List<(Vector2[] Points, Vector2[] Uvs)>(4);
        for (int i = 0; i < quad.Length; i++)
        {
            strips.Add(HurdleStrip(quad[i], quad[(i + 1) % quad.Length]));
        }

        return strips;
    }

    /// <summary>Pure (A564): which way a drove faces at its leader's <paramref name="lead"/> — right (+1) while the road runs east or straight north or south, left (−1) west.</summary>
    internal static float DroveFacing(IReadOnlyList<GridPos> route, float lead) =>
        (AlongTheRoad(route, lead + 0.25f) - AlongTheRoad(route, lead - 0.25f)).X >= 0f ? 1f : -1f;

    /// <summary>The pen's hurdles painted, if the watercolour is on and the strip is there; false draws D1342's rings instead.</summary>
    private bool DrawThePaintedPen(Pen pen, Condition worn)
    {
        if (!_watercolour || ThePaintedHurdles() is not CanvasTexture painting)
        {
            return false;
        }

        if (!_hurdleStrips.TryGetValue(pen.Id, out var kept) || kept.At != pen.Position || kept.Facing != pen.Facing.Raw)
        {
            kept = (pen.Position, pen.Facing.Raw, HurdlesRound(InViewTiles(pen.Position), pen.ExtentWidth, pen.ExtentHeight, pen.Facing.Raw));
            _hurdleStrips[pen.Id] = kept;
        }

        // A ruin's hurdles lean and gap: faint, as a fallen fence is (A557's shows).
        Color shows = AtNight(Weathered(Colors.White, worn) with { A = worn == Condition.Ruin ? 0.35f : 1f });
        Rid canvas = GetCanvasItem();
        foreach ((Vector2[] points, Vector2[] uvs) in kept.Strips)
        {
            RenderingServer.CanvasItemAddTriangleArray(canvas, StripIndices, OnScreen(points), new[] { shows }, uvs, texture: painting.GetRid());
        }

        return true;
    }

    /// <summary>
    /// A penned or droving beast painted as its pasture draws it (A564): false with the watercolour off, for the stand-in disc.
    /// <paramref name="facing"/> is ±1, <paramref name="grazing"/> its head down, <paramref name="step"/> its walk.
    /// </summary>
    private bool DrawAPaintedBeastOf(Vector2 feet, AnimalRow? animal, float facing, bool grazing, float step, uint seed)
    {
        if (!PaintsPeople)
        {
            return false;
        }

        FarmBeast farm = FarmBeastOf(animal);
        if (farm != FarmBeast.None)
        {
            DrawAFarmyardBeast(feet, farm, facing, grazing, step, seed, 1f);
        }
        else if (animal is { FleecePerHead: > 0 })
        {
            DrawTheLook(feet, LookOf(fleeced: true, shorn: false)!, facing, grazing, step, seed);
        }
        else
        {
            DrawTheBeast(feet, false, facing, grazing, step, seed);
        }

        return true;
    }
    /// <summary>
    /// The probe's look at the painted pen (A564): the hurdle strip painted and mipmapped; a pen's four sides of hurdles on its
    /// ring's edges, each as long as its side, its panels from the corner it starts at, as wide as the wattle; turned a quarter,
    /// the same four sides; a drove facing the way its road runs.
    /// </summary>
    internal string ThePaintedPenHolds()
    {
        var faults = new List<string>();
        Texture2D? strip = ThePaintedHurdles()?.DiffuseTexture;
        if (strip is null || strip.ResourcePath != HurdleAt || strip.GetWidth() != 1152 || strip.GetHeight() != 96 || strip.GetImage() is not Image { } image || !image.HasMipmaps())
        {
            faults.Add($"the hurdle strip is {(strip is null ? "missing" : $"{strip.ResourcePath}, {strip.GetWidth()} × {strip.GetHeight()}, mipmaps {strip.GetImage()?.HasMipmaps()}")}, want {HurdleAt}, 1152 × 96, mipmapped");
        }

        var centre = new Vector2(20f, 12f);
        foreach (ushort facing in new ushort[] { 0, 16384 }) // unturned, and a quarter turn (a 16-bit angle)
        {
            Vector2[] ring = FootprintQuadAt(centre, 3f * HurdleRing, 2f * HurdleRing, facing, 1f);
            List<(Vector2[] Points, Vector2[] Uvs)> sides = HurdlesRound(centre, 3f, 2f, facing);
            if (sides.Count != 4)
            {
                faults.Add($"facing {facing}: {sides.Count} sides of hurdles, want 4");
                continue;
            }

            for (int i = 0; i < 4; i++)
            {
                (Vector2[] p, Vector2[] uv) = sides[i];
                Vector2 a = ring[i], b = ring[(i + 1) % 4];
                float along = a.DistanceTo(b);
                Vector2 middle = (p[0] + p[1] + p[2] + p[3]) / 4f;
                if (middle.DistanceTo((a + b) / 2f) > 1e-4f || Mathf.Abs(p[0].DistanceTo(p[1]) - along) > 1e-4f || Mathf.Abs(p[1].DistanceTo(p[2]) - HurdleWidth) > 1e-4f
                    || uv[0].X != 0f || Mathf.Abs(uv[1].X - (along / HurdleRepeatTiles)) > 1e-4f || uv[0].Y != 0f || uv[2].Y != 1f)
                {
                    faults.Add($"facing {facing}, side {i}: the strip's middle {middle} (want {(a + b) / 2f}), {p[0].DistanceTo(p[1])} long × {p[1].DistanceTo(p[2])} (want {along} × {HurdleWidth}), u {uv[0].X}…{uv[1].X} (want 0…{along / HurdleRepeatTiles})");
                }
            }
        }

        var east = new List<GridPos> { new(2, 5), new(3, 5), new(4, 5) };
        var west = new List<GridPos> { new(4, 5), new(3, 5), new(2, 5) };
        if (DroveFacing(east, 1f) != 1f || DroveFacing(west, 1f) != -1f)
        {
            faults.Add($"a drove faces {DroveFacing(east, 1f)} going east, {DroveFacing(west, 1f)} going west (want 1, −1)");
        }

        return faults.Count == 0
            ? "[widths] painted pen: ✅ the hurdle strip painted, 1152 × 96, mipmapped; a pen's four sides on its ring's edges, each its side's length from its corner, the wattle's width, turned or not; a drove facing its road"
            : "[widths] painted pen: ⛔ " + string.Join("; ", faults);
    }
}
