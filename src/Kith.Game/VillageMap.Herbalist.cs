using Godot;

namespace Kith.Game;

/// <remarks>
/// ⭐⭐ THE HERBALIST'S HUT, DRAWN AHEAD OF ITS SYSTEMS (A326, <c>specs/herbalist-art.md</c>; Joe: <i>"All as recommended"</i> on the
/// six calls — the herb garden in front, A). W6 piece 2 (<c>health.md §6</c>) makes the herbalist, herbs and the remedy; this is
/// the yard its hut wears, built before them so the slice adds only its rows (<c>herbalist-art.md §3</c>): <c>RoofOf</c>'s
/// <c>JobKind.Herbalist</c> (thatch, a chimney, <see cref="YardKind.Herbalist"/>) and <c>StockReadOf</c>'s remedy read.
/// The hut at the back of its plot; in front a wattle-fenced garden, a path from the door to a gate, six raised beds each its own
/// herb, herbs drying on a rack by the wall, and <b>the remedies kept at the hut as jars on a shelf by the door, two a level</b> —
/// empty in spring, full by autumn, the way the tavern's casks show its ale (<c>health.md §6.2</c>: autumn's stock is the
/// winter's answer). Recommended footprint 2 × 2: at 2 × 1 the garden was too thin to read (A325).
/// </remarks>
public partial class VillageMap
{
    /// <summary>The six beds' herbs, in their order along the garden: sage, lavender, calendula, yarrow, mint, borage.</summary>
    internal static readonly Color[] HerbBedColours =
    {
        new("#9aa886"), new("#8e7bb5"), new("#e09a3a"), new("#e8e0c4"), new("#5e9a52"), new("#6f86c4"),
    };

    /// <summary>The garden's slots across its width: six beds and the path, which takes the slot nearest the door.</summary>
    private const int HerbSlots = 7;

    private static readonly Color HerbBedEarth = new("#6e5238");
    private static readonly Color HerbPath = new("#cdb88f");
    private static readonly Color BundleFresh = new("#7f9a5a");
    private static readonly Color BundleDried = new("#a89060");
    private static readonly Color BundleTwine = new("#c4983e");
    private static readonly Color RemedyJar = new("#7a4a6e");
    private static readonly Color RemedyCover = new("#e8dcc0");

    /// <summary>The most jars the shelf holds: two a level, to the third.</summary>
    internal const int RemedyJarsMost = 6;

    /// <summary>The hut at the back of its plot, the garden the front part, across the door's way.</summary>
    private static YardLayout HerbalistLayout(float fw, float fd, Vector2 doorOut, Vector2 doorLocal, float gap)
    {
        Vector2 way = DominantAxis(doorOut);
        Vector2 across = new(-way.Y, way.X);
        bool wayIsX = Mathf.Abs(way.X) > 0.5f;
        float depthHalf = (wayIsX ? fw : fd) * 0.92f;
        float widthHalf = (wayIsX ? fd : fw) * 0.92f;
        float roofDepthHalf = depthHalf * 0.44f;
        float roofWidthHalf = widthHalf * 0.74f;
        float roofCentre = -(depthHalf - roofDepthHalf);
        float inner = roofCentre + roofDepthHalf + gap;
        float yardDepth = (depthHalf - inner) / 2f;
        return new YardLayout(way * roofCentre, wayIsX ? roofDepthHalf : roofWidthHalf, wayIsX ? roofWidthHalf : roofDepthHalf,
            way * (inner + yardDepth), across, widthHalf, yardDepth, Mathf.Clamp(doorLocal.Dot(across) / widthHalf, -1f, 1f));
    }

    /// <summary>The slot (0..6) the path takes: the one nearest the door, along the garden.</summary>
    internal static int HerbPathSlot(float doorAt) =>
        Mathf.Clamp(Mathf.RoundToInt((doorAt - HerbSlotAlong(0)) / (HerbSlotAlong(1) - HerbSlotAlong(0))), 0, HerbSlots - 1);

    private static float HerbSlotAlong(int slot) => -0.84f + (slot * 1.68f / (HerbSlots - 1));

    private static void HerbalistYard(YardKit k, YardLayout l, YardState s, int seed)
    {
        float t = l.Turn;
        YardGround(k, l.YardAt, l.YardLong * 0.95f, l.YardShort, t, seed, null, 0.35f);

        // The path from the door to the gate, in the slot nearest the door; a bed in each of the other six.
        int path = HerbPathSlot(l.DoorAt);
        float pathAt = HerbSlotAlong(path);
        k.Fill("garden path", Box(l.P(pathAt, 0f), 0.13f, l.YardShort * 2f, t), HerbPath);
        int bed = 0;
        for (int slot = 0; slot < HerbSlots; slot++)
        {
            if (slot != path)
            {
                HerbBed(k, l.P(HerbSlotAlong(slot), -0.25f), t + (Mathf.Pi / 2f), l.YardShort * 1.1f, 0.13f, HerbBedColours[bed], seed + bed);
                bed++;
            }
        }

        // The wattle round the garden's three open sides, the gate where the path meets it.
        (Vector2 a, Vector2 b, Vector2 c, Vector2 d, Vector2 g0, Vector2 g1) = HerbFence(l, pathAt);
        k.Strokes("wattle", new List<Vector2> { a, g0, g1, b, b, c, d, a }, Wicker, 0f, 2f);

        // The jars on the roomier side of the path by the wall; the drying rack on the other.
        float roomy = HerbRoomySide(pathAt, seed);
        RemedyShelf(k, l.P(pathAt + (roomy * 0.3f), 0.55f), t, s.Stock);
        HerbRack(k, HerbRackAt(l, pathAt, seed), t, l.YardLong * 0.5f, 5, seed);
    }

    /// <summary>The fence's four corners and the gate's two posts, where the path meets it.</summary>
    private static (Vector2 A, Vector2 B, Vector2 C, Vector2 D, Vector2 GateFrom, Vector2 GateTo) HerbFence(YardLayout l, float pathAt) =>
        (l.P(-0.97f, -0.95f), l.P(0.97f, -0.95f), l.P(0.97f, 0.95f), l.P(-0.97f, 0.95f), l.P(pathAt - 0.09f, -0.95f), l.P(pathAt + 0.09f, -0.95f));

    /// <summary>The side of the path with the more room by the wall: the jars'; the drying rack takes the other.</summary>
    private static float HerbRoomySide(float pathAt, int seed) => pathAt > 0.05f ? -1f : pathAt < -0.05f ? 1f : (seed & 2) == 0 ? 1f : -1f;

    private static Vector2 HerbRackAt(YardLayout l, float pathAt, int seed) => l.P(Mathf.Clamp(pathAt - (HerbRoomySide(pathAt, seed) * 0.45f), -0.7f, 0.7f), 0.78f);

    /// <summary>
    /// ⭐ The garden laid out as its hut goes up (A622, Joe: <i>"okay"</i> to the mock), by the share the site shows and in the frame's own
    /// stages (<see cref="FootingsBy"/> … <see cref="RaftersBy"/>), every piece where the finished garden has it: corded with the footings;
    /// the path trodden in and the beds dug, one after another, with the posts and the plates; the wattle woven with the rafters; planted as
    /// the roof goes on; the drying rack last, still empty. Until then the garden, half the plot, was bare earth to the last day.
    /// </summary>
    private static void HerbGardenGoingUp(YardKit k, YardLayout l, int seed, float shown)
    {
        static float Share(float t, float from, float to) => Mathf.Clamp((t - from) / (to - from), 0f, 1f);

        float t = l.Turn;
        int path = HerbPathSlot(l.DoorAt);
        float pathAt = HerbSlotAlong(path);
        (Vector2 a, Vector2 b, Vector2 c, Vector2 d, Vector2 g0, Vector2 g1) = HerbFence(l, pathAt);
        YardGround(k, l.YardAt, l.YardLong * 0.95f, l.YardShort, t, seed, null, 0.35f);

        // Pegged and corded.
        if (shown < PlatesBy)
        {
            k.Strokes("garden cord", new List<Vector2> { a, b, b, c, c, d, d, a }, SiteString, 0f, 1.2f);
            foreach (Vector2 peg in new[] { a, b, c, d, g0, g1 })
            {
                k.Thing("garden peg", Box(peg, 0.055f, 0.055f, t), TimberLight, 0.8f);
            }
        }

        // The path trodden in from the gate.
        float walked = Share(shown, 0.1f, FootingsBy + 0.08f);
        if (walked > 0f)
        {
            k.Fill("garden path", Box(l.P(pathAt, -1f + walked), 0.13f, l.YardShort * 2f * walked, t), HerbPath);
        }

        // The beds dug and boarded, one after another; then planted, one after another, with seedlings.
        float dug = Share(shown, FootingsBy, PlatesBy) * (HerbSlots - 1), planted = Share(shown, RaftersBy - 0.06f, 0.94f) * (HerbSlots - 1);
        float turn = t + (Mathf.Pi / 2f), length = l.YardShort * 1.1f;
        int bed = 0;
        for (int slot = 0; slot < HerbSlots; slot++)
        {
            if (slot == path)
            {
                continue;
            }

            Vector2 at = l.P(HerbSlotAlong(slot), -0.25f);
            float share = Mathf.Clamp(dug - bed, 0f, 1f);
            if (share is > 0f and < 1f)
            {
                k.Fill("bed dug", Box(at, length * share, 0.12f, turn), HerbBedEarth with { A = 0.75f });
            }
            else if (share >= 1f)
            {
                k.Thing("herb bed", Box(at, length, 0.13f, turn), HerbBedEarth, 0.7f);
                k.Line("furrow", Tn(at, -length * 0.44f, 0f, turn), Tn(at, length * 0.44f, 0f, turn), HerbBedEarth.Darkened(0.3f), 1f);
                int cols = Mathf.Max(2, Mathf.RoundToInt(length / 0.075f));
                int set = Mathf.RoundToInt(cols * 2 * Mathf.Clamp(planted - bed, 0f, 1f));
                for (int i = 0; i < set; i++)
                {
                    Vector2 p = Tn(at, (-length / 2f) + (((i / 2) + 0.5f) * length / cols), i % 2 == 0 ? -0.03f : 0.03f, turn);
                    k.Fill("seedling", Blob(p, 0.019f, 0.019f, 0f, seed + i, 0.25f, 7), Seedling.Lerp(HerbBedColours[bed], 0.35f));
                }
            }

            bed++;
        }

        // The wattle woven round from the gate: its stakes first.
        float woven = Share(shown, PlatesBy - 0.06f, RaftersBy + 0.03f);
        if (woven > 0f)
        {
            (Vector2 From, Vector2 To)[] runs = { (g1, b), (b, c), (c, d), (d, a), (a, g0) };
            float left = woven * runs.Sum(r => r.From.DistanceTo(r.To));
            foreach ((Vector2 from, Vector2 to) in runs)
            {
                float run = from.DistanceTo(to);
                int stakes = Mathf.Max(1, Mathf.RoundToInt(run / 0.16f));
                for (int i = 0; i <= stakes; i++)
                {
                    k.Fill("stake", Box(from.Lerp(to, i / (float)stakes), 0.03f, 0.03f, t), TimberDark);
                }

                if (left > 0f)
                {
                    k.Strokes("wattle", new List<Vector2> { from, from.Lerp(to, Mathf.Min(1f, left / run)) }, Wicker, 0f, 2f);
                }

                left -= run;
            }
        }

        if (shown > 0.85f)
        {
            HerbRack(k, HerbRackAt(l, pathAt, seed), t, l.YardLong * 0.5f, 0, seed);
        }
    }

    /// <summary>A raised bed of one herb: a timber-edged box of earth, clumps of the herb in it.</summary>
    private static void HerbBed(YardKit k, Vector2 at, float turn, float length, float depth, Color herb, int seed)
    {
        k.Thing("herb bed", Box(at, length, depth, turn), HerbBedEarth, 0.7f);
        int cols = Mathf.Max(2, Mathf.RoundToInt(length / 0.075f));
        int rows = Mathf.Max(1, Mathf.RoundToInt(depth / 0.075f));
        for (int j = 0; j < rows; j++)
        {
            for (int i = 0; i < cols; i++)
            {
                float x = (-length / 2) + ((i + 0.5f) * length / cols);
                float y = (-depth / 2) + ((j + 0.5f) * depth / rows);
                float r = 0.026f + (0.01f * Hash01(seed, (j * 31) + i, 97));
                Color c = herb.Lightened(0.12f * Hash01(seed, (j * 31) + i, 98)).Darkened(0.1f * Hash01(seed, (j * 31) + i, 99));
                k.Fill("herb", Blob(Tn(at, x, y, turn), r, r, 0f, seed + i + (j * 7), 0.25f, 8), c);
            }
        }
    }

    /// <summary>The remedies: jars on a shelf by the door, two a level, none at none.</summary>
    private static void RemedyShelf(YardKit k, Vector2 at, float turn, int level)
    {
        int n = Mathf.Min(level * 2, RemedyJarsMost);
        if (n == 0)
        {
            return;
        }

        int pairs = (n + 1) / 2;
        k.Thing("remedy shelf", Box(at, (0.1f * pairs) + 0.06f, 0.17f, turn), TimberLight, 0.8f);
        for (int i = 0; i < n; i++)
        {
            Vector2 c = Tn(at, (-0.05f * (pairs - 1)) + (0.1f * (i / 2)), (i % 2 == 0) ? -0.04f : 0.04f, turn);
            k.Thing("remedy", Oval(c, 0.038f, 0.038f, 0f, 12), RemedyJar, 0.85f);
            k.Fill("remedy cover", Oval(c, 0.018f, 0.018f, 0f, 8), RemedyCover);
        }
    }

    /// <summary>Herbs drying: a frame by the wall hung with bundles, green to straw.</summary>
    private static void HerbRack(YardKit k, Vector2 at, float turn, float length, int hung, int seed)
    {
        k.Strokes("drying rack", new List<Vector2>
        {
            Tn(at, -length / 2, 0, turn), Tn(at, length / 2, 0, turn),
            Tn(at, -length / 2, -0.1f, turn), Tn(at, -length / 2, 0.1f, turn),
            Tn(at, length / 2, -0.1f, turn), Tn(at, length / 2, 0.1f, turn),
        }, TimberDark, 0f, 1.5f);
        for (int i = 0; i < hung; i++)
        {
            float x = (-length / 2) + ((i + 0.5f) * length / hung);
            Color c = BundleFresh.Lerp(BundleDried, Hash01(seed, i, 61));
            k.Thing("herb bundle", new[] { Tn(at, x - 0.04f, 0f, turn), Tn(at, x + 0.04f, 0f, turn), Tn(at, x + 0.018f, 0.15f, turn), Tn(at, x - 0.018f, 0.15f, turn) }, c, 0.75f);
            k.Fill("herb bundle tie", Box(Tn(at, x, 0.025f, turn), 0.07f, 0.018f, turn), BundleTwine);
        }
    }
}
