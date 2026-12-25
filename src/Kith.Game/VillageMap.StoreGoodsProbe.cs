using Godot;
using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

/// <summary>The probe's <c>carcass and store goods:</c> line (A442).</summary>
public partial class VillageMap
{
    /// <summary>
    /// ⭐ The painted carcass and a store's goods as themselves, checked headless. Every expectation is written here, never read back
    /// from the code's own list (art traps 17, 25): (a) a carcass's rot from the sim's numbers — none the tick it falls, half at half
    /// its life, whole at its end and after; (b) it shows whole until it fades, fades over its last tenth without a jump, and is gone
    /// at its end; the crows come after it falls and leave before it fades, and it is bones before it fades; (c) the stores whose
    /// picture holds their goods — granary, warehouse, market, trading post, barn and the founders' cart (A631), never the stockpile —
    /// and a barn's yard is its own; (d) a posed shelf of eight goods shows its six biggest in catalogue order, a stall its four;
    /// (e) the bays lie inside a warehouse's yard and a trading post's, in a market's aisle and along a stall's counter, side by
    /// side without touching; (f) every store in the village the rule names shows as many goods as it holds, up to six (the cart four).
    /// </summary>
    /// <remarks>⚠️ Nothing is drawn headless (D340): the look is the renders'.</remarks>
    internal string TheCarcassAndStoreGoodsHold()
    {
        try
        {
            var faults = new List<string>();

            // (a) The rot, over a life of 10 days of 24 ticks.
            const ulong life = 240;
            foreach ((ulong tick, float want) in new[] { (1000UL, 0f), (1120UL, 0.5f), (1240UL, 1f), (1300UL, 1f) })
            {
                float rot = CarcassRot(tick, 1240UL, life);
                if (Mathf.Abs(rot - want) > 1e-4f)
                {
                    faults.Add($"a carcass rotting at tick 1240 over {life} is {rot:F3} rotted at {tick} (want {want})");
                }
            }

            // (b) Whole, then a fade with no jump, then gone; the stages in their order.
            float last = 1f;
            for (int i = 0; i <= 100; i++)
            {
                float rot = i / 100f, shows = CarcassShows(rot);
                if ((rot <= 0.9f && shows != 1f) || shows > last + 1e-5f || last - shows > 0.11f)
                {
                    faults.Add($"at {rot:F2} rotted it shows {shows:F2} after {last:F2}");
                    break;
                }

                last = shows;
            }

            if (last != 0f)
            {
                faults.Add($"it still shows {last:F2} at its end");
            }

            float[] stages = { 0f, CrowsFrom, BonesFrom, FadesFrom, 1f };
            if (stages.Zip(stages.Skip(1)).Any(p => p.First >= p.Second) || CrowsUntil >= FadesFrom)
            {
                faults.Add($"the stages out of order: crows {CrowsFrom}–{CrowsUntil}, bones {BonesFrom}, fading {FadesFrom}");
            }

            // (c) The rule.
            foreach ((StoreKind kind, bool paints, bool yard) in new[]
            {
                (StoreKind.Granary, true, true), (StoreKind.Warehouse, true, true), (StoreKind.Market, true, true),
                (StoreKind.TradingPost, true, true), (StoreKind.Barn, true, false), (StoreKind.Pile, false, false), (StoreKind.Cart, true, true),
            })
            {
                if (PaintsItsGoods(kind) != paints || YardHoldsItsGoods(kind) != yard)
                {
                    faults.Add($"{kind}: paints its goods {PaintsItsGoods(kind)}, its yard holds them {YardHoldsItsGoods(kind)} (want {paints}, {yard})");
                }
            }

            // (d) Eight goods by id.size: the six biggest, earlier first among equals, back in catalogue order; a stall's four.
            const string shelf = "0.2,1.6,2.1,3.5,4.4,5.3,6.6,7.2";
            string six = string.Join(",", YardGoodsOf(shelf, MostYardGoods).Select(g => (int)g.Goods));
            string four = string.Join(",", YardGoodsOf(shelf, MostCounterGoods).Select(g => (int)g.Goods));
            if (six != "0,1,3,4,5,6" || four != "1,3,4,6")
            {
                faults.Add($"the shelf {shelf} shows {six} in a yard and {four} on a counter (want 0,1,3,4,5,6 and 1,3,4,6)");
            }

            // (e) The bays, posed: a 3 × 2 warehouse and a trading post with their doors south; a 2 × 2 market; a 2 × 1 stall.
            foreach ((YardKind kind, float hw, float hd) in new[] { (YardKind.Warehouse, 1.2f, 0.8f), (YardKind.TradingPost, 1.2f, 0.8f) })
            {
                YardLayout l = LayoutOf(kind, hw, hd, new Vector2(0, 1), new Vector2(0, hd), 4);
                List<(Vector2 At, float Hx, float Hy)> bays = YardGoodsBays(l, MostYardGoods, market: false);
                bool alongX = Mathf.Abs(l.YardAlong.X) > 0.5f;
                Vector2 across = new(-l.YardAlong.Y, l.YardAlong.X);
                for (int i = 0; i < bays.Count; i++)
                {
                    (Vector2 at, float hx, float hy) = bays[i];
                    float a = (at - l.YardAt).Dot(l.YardAlong), c = (at - l.YardAt).Dot(across);
                    float ea = alongX ? hx : hy, ec = alongX ? hy : hx;
                    if (Mathf.Abs(a) + ea > l.YardLong + 1e-4f || Mathf.Abs(c) + ec > l.YardShort + 1e-4f)
                    {
                        faults.Add($"{kind}'s bay {i} reaches past its yard ({a:F2}±{ea:F2} of {l.YardLong:F2}, {c:F2}±{ec:F2} of {l.YardShort:F2})");
                    }

                    if (i > 0 && (bays[i - 1].At - l.YardAt).Dot(l.YardAlong) + ea >= a - ea)
                    {
                        faults.Add($"{kind}'s bays {i - 1} and {i} touch");
                    }
                }
            }

            YardLayout market = LayoutOf(YardKind.Market, 0.8f, 0.8f, new Vector2(0, 1), new Vector2(0, 0.8f), 4);
            foreach ((Vector2 at, float hx, float hy) in YardGoodsBays(market, MostYardGoods, market: true))
            {
                float sy = market.RoofHd / 0.8f;
                if (Mathf.Abs(at.X) + hx > market.RoofHw || at.Y < -0.01f * sy || at.Y > 0.16f * sy)
                {
                    faults.Add($"a market bay at {at} ±{hx:F2} lies outside the aisle between its stalls");
                }
            }

            foreach ((Vector2 at, float hx, float _) in CounterBays(MostCounterGoods, 1f / 0.8f, 0.22f, true, (u, v) => new Vector2(u, v)))
            {
                if (Mathf.Abs(at.X) + hx > 0.64f / 0.8f || Mathf.Abs(at.Y - 0.22f) > 1e-4f)
                {
                    faults.Add($"a stall's counter bay at {at} ±{hx:F2} lies off its counter");
                }
            }

            // (f) The village's own stores.
            SimWorld world = _world!;
            int stores = 0;
            foreach (StoreBuilding store in world.StoreBuildings)
            {
                if (!YardHoldsItsGoods(store.Kind))
                {
                    continue;
                }

                int kinds = 0;
                for (int id = 0; id < world.GoodsCatalog.Count; id++)
                {
                    kinds += store.Store[(Goods)id] > 0 ? 1 : 0;
                }

                int most = store.Kind == StoreKind.Cart ? 4 : 6;
                YardState yard = new(Piles: PileSizesOf(store.Store, world.GoodsCatalog.Count) ?? string.Empty);
                List<RoofPiece> pieces = RoofDrawing(StoreLookOf(store.Kind, null)!.Value, Vector2.Zero, 1.6f, 1.6f, 0, MarketColour, 1f, null, Vector2.Zero, 3, false, yard);
                int shown = Enumerable.Range(0, world.GoodsCatalog.Count).Count(id => pieces.Any(p => p.Part.Equals(((Goods)id).ToString(), StringComparison.OrdinalIgnoreCase) || (p.Part == "cart" && id == (int)Goods.Handcart)));
                if (shown != Mathf.Min(kinds, most))
                {
                    faults.Add($"{store.Name} holds {kinds} goods and shows {shown}");
                }

                stores++;
            }

            return faults.Count == 0
                ? $"[widths] carcass and store goods: ✅ a carcass rots from the sim's numbers, shows whole until {FadesFrom:F1} and fades out "
                  + $"without a jump, crows {CrowsFrom:F2}–{CrowsUntil:F2}, bones from {BonesFrom:F2}; six kinds of store paint their goods, "
                  + $"never the stockpile; the six biggest of eight in catalogue order, a stall's four; the bays inside a "
                  + $"warehouse's and a post's yard, a market's aisle and a stall's counter; {stores} stores here show what they hold"
                : $"[widths] carcass and store goods: ⛔ {string.Join("; ", faults)}";
        }
        catch (Exception e)
        {
            GD.PushError($"[Kith] the carcass and store goods probe threw: {e}");
            return $"[widths] carcass and store goods: ⛔ threw {e.GetType().Name}: {e.Message}";
        }
    }
}
