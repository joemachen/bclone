using Godot;
using Kith.Sim.World;

namespace Kith.Game;

/// <remarks>
/// ⭐⭐ A STORE'S GOODS AS THEMSELVES (A442; Joe's D419 wish, <i>"when we get to visuals, i would like this to manifest as visual goods
/// being added to / removed from each building"</i>; his pick S1 on the small-fixes sheet, <i>"Yes, K1 and S1"</i>). With the
/// watercolour on, the coloured bars over a store's roof are gone: a granary's, warehouse's, market's or trading post's goods lie in
/// its own yard as the stockpile's are (A159's <see cref="PileOf"/>, six sizes by amount), the market's in the aisle between its
/// stalls and the market stall's on its counter. The biggest <see cref="MostYardGoods"/> show (the stall's
/// <see cref="MostCounterGoods"/>); the card lists every good. A barn's yard already draws its only goods as themselves (the rick
/// and the fleeces, A86, A400), so it loses its bars and gains nothing. ⛔ Nothing is drawn that the store does not hold
/// (<c>building-yards.md §2</c>), and with the watercolour off the bars draw as before (D417–D423), to the byte.
/// </remarks>
public partial class VillageMap
{
    /// <summary>The most goods a store's yard shows (A442): the biggest, by size; the card lists the rest.</summary>
    internal const int MostYardGoods = 6;

    /// <summary>The most goods a market stall's counter shows (A442).</summary>
    internal const int MostCounterGoods = 4;

    /// <summary>The most goods the founders' cart shows lying in it (A631); its card lists every one.</summary>
    internal const int MostWagonGoods = 4;

    /// <summary>
    /// Pure: where the goods lie in the founders' cart's bed, in its frame, clear of the canvas at its back and the rails at its sides — one
    /// the whole bed, two one beside the other across it, three and four two by two.
    /// </summary>
    internal static List<(Vector2 At, float Hx, float Hy)> WagonBays(int goods)
    {
        const float x = 0.0475f, hx = 0.0725f, y = 0.082f, hy = 0.075f; // the middle of the open bed, and a quarter of it each way
        return goods switch
        {
            <= 0 => new(),
            1 => new() { (new Vector2(x, 0f), 2f * hx, 2f * hy) },
            2 => new() { (new Vector2(x, -y), 2f * hx, hy), (new Vector2(x, y), 2f * hx, hy) },
            _ => Enumerable.Range(0, Mathf.Min(goods, MostWagonGoods)).Select(i => (new Vector2(x + (((i % 2 * 2) - 1) * hx), ((i / 2 * 2) - 1) * y), 0.068f, hy)).ToList(),
        };
    }

    /// <summary>
    /// Pure: whether a store, painted, shows its goods in its own picture rather than as bars (A442) — every store but the
    /// stockpile (its piles are its picture already, A159); the founders' cart too since A631 (Joe's pick 7, its goods lying in it).
    /// </summary>
    internal static bool PaintsItsGoods(StoreKind kind) =>
        kind is StoreKind.Granary or StoreKind.Warehouse or StoreKind.Market or StoreKind.TradingPost or StoreKind.Barn or StoreKind.Cart;

    /// <summary>Pure: whether a store's yard is laid with its goods by size (A442) — a barn's yard draws its own already.</summary>
    internal static bool YardHoldsItsGoods(StoreKind kind) => PaintsItsGoods(kind) && kind != StoreKind.Barn;

    /// <summary>
    /// Pure: the goods a yard shows, from <see cref="PileSizesOf"/>'s string — the <paramref name="most"/> biggest by size, the
    /// earlier in the catalogue first among equals, laid back in catalogue order so a pile never jumps sideways when another grows.
    /// </summary>
    internal static List<(Goods Goods, byte Level)> YardGoodsOf(string? piles, int most) =>
        PileSizesRead(piles)
            .Select((held, at) => (held, at))
            .OrderByDescending(x => x.held.Level)
            .ThenBy(x => x.at)
            .Take(most)
            .OrderBy(x => x.at)
            .Select(x => x.held)
            .ToList();

    /// <summary>
    /// Pure: the bays a store's goods lie in, in the building's frame — each (centre, half width, half depth). In a yard, side by
    /// side along its strip; in a market, across the aisle between the back stalls and the front one (the market's stalls as
    /// <c>Market</c> places them, scaled to the ground).
    /// </summary>
    internal static List<(Vector2 At, float Hx, float Hy)> YardGoodsBays(YardLayout l, int n, bool market)
    {
        var bays = new List<(Vector2, float, float)>();
        for (int i = 0; i < n; i++)
        {
            float share = (i + 0.5f) / n;
            if (market)
            {
                float sx = l.RoofHw / 0.8f;
                float sy = l.RoofHd / 0.8f;
                bays.Add((new Vector2((-0.62f + (1.24f * share)) * sx, 0.06f * sy), 1.24f * sx / n / 2f * 0.9f, 0.08f * sy));
                continue;
            }

            bool alongX = Mathf.Abs(l.YardAlong.X) > 0.5f;
            float along = l.YardLong * 0.9f / n * 0.92f;
            float across = l.YardShort * 0.72f;
            bays.Add((l.P(-0.9f + (1.8f * share), 0.05f), alongX ? along : across, alongX ? across : along));
        }

        return bays;
    }

    /// <summary>A store's goods in its yard (or its market's aisle), each as itself (A442).</summary>
    private static void GoodsInYard(YardKit k, YardLayout l, string piles, int seed, bool market, PlacedShape? tents = null)
    {
        if (!market)
        {
            YardGround(k, l.YardAt, l.YardLong, l.YardShort, l.Turn, seed);
        }

        List<(Goods Goods, byte Level)> held = YardGoodsOf(piles, MostYardGoods);
        List<(Vector2 At, float Hx, float Hy)> bays = tents is null ? YardGoodsBays(l, held.Count, market) : BaysBetweenTheTents(tents, held.Count);
        for (int i = 0; i < held.Count; i++)
        {
            PileOf(k, held[i].Goods, held[i].Level, bays[i].At, bays[i].Hx, bays[i].Hy, seed + (i * 101), tidy: true);
        }
    }

    /// <summary>
    /// Pure: a market stall's counter bays (A442), in its frame — along the counter <c>Stall</c> draws, from −0.64 to 0.64 of its
    /// scale, its middle <paramref name="v"/> across; <paramref name="place"/> turns (u, v) into the frame as the stall's own does.
    /// </summary>
    internal static List<(Vector2 At, float Hx, float Hy)> CounterBays(int n, float s, float v, bool alongX, Func<float, float, Vector2> place)
    {
        var bays = new List<(Vector2, float, float)>();
        for (int i = 0; i < n; i++)
        {
            float u = (-0.64f + (1.28f * (i + 0.5f) / n)) * s;
            float along = 1.28f * s / n / 2f * 0.88f;
            const float across = 0.075f;
            bays.Add((place(u, v), alongX ? along : across, alongX ? across : along));
        }

        return bays;
    }
}
