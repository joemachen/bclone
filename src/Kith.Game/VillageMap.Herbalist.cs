using Godot;

namespace Kith.Game;

/// <remarks>
/// ⭐⭐ THE HERBALIST'S HUT, DRAWN AHEAD OF ITS SYSTEMS (A326, <c>specs/herbalist-art.md</c>; Joe: <i>"All as recommended"</i> on the
/// six calls — the herb garden in front, A). W6 piece 2 (<c>health.md §6</c>) makes the herbalist, herbs and the remedy; this is
/// the yard its hut wears, built before them so the slice adds only its rows (<c>herbalist-art.md §3</c>): <c>RoofOf</c>'s
/// <c>JobKind.Herbalist</c> (thatch, a chimney, <see cref="YardKind.Herbalist"/>) and <c>StockReadOf</c>'s remedy read.
/// ⭐ Painted since A651 (<c>VillageMap.WorkshopThings.cs</c>); this file is where each thing stands.
/// The hut at the back of its plot; in front a wattle-fenced garden, a path from the door to a gate, six raised beds each its own
/// herb, herbs drying on a rack by the wall, and <b>the remedies kept at the hut as jars on a shelf by the door, two a level</b> —
/// empty in spring, full by autumn, the way the tavern's casks show its ale (<c>health.md §6.2</c>: autumn's stock is the
/// winter's answer). Recommended footprint 2 × 2: at 2 × 1 the garden was too thin to read (A325).
/// </remarks>
public partial class VillageMap
{
    /// <summary>The garden's slots across its width: six beds and the path, which takes the slot nearest the door.</summary>
    private const int HerbSlots = 7;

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
        HerbPath(k, l, pathAt);
        int bed = 0;
        for (int slot = 0; slot < HerbSlots; slot++)
        {
            if (slot != path)
            {
                Vector2 at = l.P(HerbSlotAlong(slot), -0.25f);
                k.Shade("herb bed shadow", Box(at, l.YardShort * 1.1f, 0.13f, t + (Mathf.Pi / 2f)), 0.25f);
                HerbBed(k, "herb bed", WorkshopThing.Sage + bed, at, t + (Mathf.Pi / 2f), l.YardShort * 1.1f);
                bed++;
            }
        }

        // The wattle round the garden's three open sides, the gate where the path meets it.
        HerbWattle(k, HerbFenceRuns(l, pathAt));

        // The jars on the roomier side of the path by the wall; the drying rack on the other.
        float roomy = HerbRoomySide(pathAt, seed);
        RemedyShelf(k, l.P(pathAt + (roomy * 0.3f), 0.55f), t, Mathf.Min(s.Stock * 2, RemedyJarsMost));
        HerbRack(k, HerbRackAt(l, pathAt, seed), t, l.YardLong * 0.5f, hung: true);
    }

    /// <summary>The fence's four corners and the gate's two posts, where the path meets it.</summary>
    private static (Vector2 A, Vector2 B, Vector2 C, Vector2 D, Vector2 GateFrom, Vector2 GateTo) HerbFence(YardLayout l, float pathAt) =>
        (l.P(-0.97f, -0.95f), l.P(0.97f, -0.95f), l.P(0.97f, 0.95f), l.P(-0.97f, 0.95f), l.P(pathAt - 0.09f, -0.95f), l.P(pathAt + 0.09f, -0.95f));

    /// <summary>The fence as it stands: the garden's three open sides, from the gate round to the gate.</summary>
    private static (Vector2 From, Vector2 To)[] HerbFenceRuns(YardLayout l, float pathAt)
    {
        (Vector2 a, Vector2 b, Vector2 c, Vector2 d, Vector2 g0, Vector2 g1) = HerbFence(l, pathAt);
        return new[] { (g1, b), (b, c), (d, a), (a, g0) };
    }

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
                WorkshopQuad(k, "garden peg", WorkshopThing.Peg, peg, 0f, 640f);
            }
        }

        // The path laid from the gate, stone by stone.
        int stones = Mathf.CeilToInt(Share(shown, 0.1f, FootingsBy + 0.08f) * PathStones);
        if (stones > 0)
        {
            HerbPath(k, l, pathAt, stones);
        }

        // The beds dug and boarded, one after another; then planted, one after another, with seedlings, two by two.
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
            if (share > 0f)
            {
                HerbBed(k, share < 1f ? "bed dug" : "herb bed", WorkshopThing.BareBed, at, turn, length, share);
            }

            // The painting's seedlings stand eight pairs along it, 31 pixels apart, the first 30 from its end.
            int pairs = Mathf.RoundToInt(8f * Mathf.Clamp(planted - bed, 0f, 1f));
            if (share >= 1f && pairs > 0)
            {
                HerbBed(k, "seedlings", WorkshopThing.SeededBed, at, turn, length, pairs == 8 ? 1f : (15f + (31f * pairs)) / WorkshopThingBox(WorkshopThing.SeededBed).Size.X);
            }

            bed++;
        }

        // The wattle woven round from the gate, panel by panel: its stakes first.
        float woven = Share(shown, PlatesBy - 0.06f, RaftersBy + 0.03f);
        if (woven > 0f)
        {
            (Vector2 From, Vector2 To)[] runs = HerbFenceRuns(l, pathAt);
            foreach ((Vector2 from, Vector2 to) in runs)
            {
                int stakes = Mathf.Max(1, Mathf.RoundToInt(from.DistanceTo(to) / 0.16f));
                for (int i = 0; i <= stakes; i++)
                {
                    WorkshopQuad(k, "stake", WorkshopThing.Peg, from.Lerp(to, i / (float)stakes), 0f, 1100f);
                }
            }

            HerbWattle(k, runs, woven);
        }

        if (shown > 0.85f)
        {
            HerbRack(k, HerbRackAt(l, pathAt, seed), t, l.YardLong * 0.5f, hung: false);
        }
    }
}
