using Kith.Sim.World;

namespace Kith.Sim.Core;

/// <summary>
/// ⭐ Two coats (W10, `specs/warm-clothing.md §5.5`): the leather coat, a roof you wear, from five; the wool coat, which keeps the
/// cold out, cut for a grown body. The tailor sews the warmest a store in reach has a batch for, for whoever is short of one.
/// </summary>
/// <remarks>
/// ⚠️ <b>Nothing here runs before the village has held a coat's worth of wool</b> (<see cref="WoolCoatsLearned"/>): until then the
/// tailor's batch is its own row's, asked as it always was, and no count over the villagers is added anywhere.
/// </remarks>
public sealed partial class SimWorld
{
    /// <summary>Whether the tailor sews the warmer coat yet — the village has held <c>wool_coat_unlock_wool</c> (W10, §5.5).</summary>
    public bool WoolCoatsLearned => WoolEverHeld >= Config.WoolCoatUnlockWool;

    /// <summary>The age a coat of this good is first worn from — its row's <c>worn_from_age</c>, or <c>coat_from_age</c>.</summary>
    public int WornFrom(Goods coat) => GoodsCatalog[coat].WornFromAge ?? Config.CoatAge;

    /// <summary>How warm the coat on their back keeps them — 0 with none (W10, <see cref="GoodRow.CoatWarmth"/>).</summary>
    public int CoatWarmthOf(Villager villager)
    {
        ArgumentNullException.ThrowIfNull(villager);
        return villager.CoatDays > 0 ? GoodsCatalog[villager.CoatGood].CoatWarmth : 0;
    }

    /// <summary>What one of this coat is called on a back — <i>"leather coat"</i>, <i>"wool coat"</i>.</summary>
    public string CoatNameOf(Goods coat) => GoodsCatalog[coat].CoatName ?? "coat";

    /// <summary>Every coat held against its limit, of every kind — what the tailor's derived stop counts (W10).</summary>
    internal int CoatsHeld()
    {
        int held = 0;
        IReadOnlyList<Goods> coats = GoodsCatalog.CoatsBestFirst;
        for (int i = 0; i < coats.Count; i++)
        {
            held += HeldAgainstItsLimit(coats[i]);
        }

        return held;
    }

    /// <summary>
    /// The warmer coat a coat trade can sew (W10, §5.5) — the warmest coat row with a <c>sewn_from</c> that is not the row's own coat,
    /// once the village has learned it; null before, and for any row that does not sew a coat.
    /// </summary>
    private Batch? SewnCoatBatch(BatchRow row)
    {
        if (!WoolCoatsLearned || (int)row.Output < 0 || (int)row.Output >= GoodsCatalog.Count || !GoodsCatalog[row.Output].IsCoat)
        {
            return null;
        }

        IReadOnlyList<Goods> coats = GoodsCatalog.CoatsBestFirst;
        for (int i = 0; i < coats.Count; i++)
        {
            if (coats[i] != row.Output && GoodsCatalog[coats[i]].SewnFrom is { Count: > 0 } recipe)
            {
                return new Batch(
                    row.Trade, recipe[0].Goods, recipe[0].Amount, coats[i], row.OutputPerBatch,
                    row.Firing, row.Ticks, row.PerStint, row.Verb, Worded(row.OneOf, coats[i]));
            }
        }

        return null;
    }

    /// <summary>
    /// ⭐ Who wants a coat beside the warmer one (W10, §5.5): <b>the young</b> — past <c>coat_from_age</c>, short of the warm coat's
    /// age, with no coat (only the leather is theirs) — and <b>what the grown want of the warm one</b>: those with no coat, and a
    /// year's wear (<see cref="LabourQuota.ClothingWanted"/>'s shape, over the grown). A count over the villagers, read where the
    /// work is decided — never per tick, and never before the warm coat is learned.
    /// </summary>
    internal (int Young, int Grown) CoatWantsBeside(Goods warm)
    {
        int from = WornFrom(warm);
        int young = 0;
        int grown = 0;
        int grownBare = 0;
        for (int i = 0; i < Villagers.Count; i++)
        {
            Villager villager = Villagers[i];
            if (!villager.Alive || villager.AgeYears < Config.CoatAge)
            {
                continue;
            }

            if (villager.AgeYears < from)
            {
                young += villager.CoatDays > 0 ? 0 : 1;
                continue;
            }

            grown++;
            grownBare += villager.CoatDays > 0 ? 0 : 1;
        }

        int winters = GoodsCatalog[warm].CoatWinters;
        return (young, grownBare + (winters > 0 ? (grown + winters - 1) / winters : 0));
    }

    /// <summary>
    /// ⭐ THE COAT TO SEW (W10, `warm-clothing.md §5.5`): <b>leather while the children are short of it</b> and a store in reach has
    /// the hides; else <b>the warm coat while the grown want it</b>, its limit is not met, and a store in reach has its cloth; else
    /// leather. No player switch — the card says which and why.
    /// </summary>
    private Batch TheCoatToSew(JobKind trade, Batch own, Batch sewn) => ChooseTheCoat(trade, own, sewn).Batch;

    /// <summary>Why the tailor sews the coat it sews (W10) — what <see cref="SayWhichCoat"/> puts in words.</summary>
    private enum CoatReason
    {
        NoShop,
        ChildrenShort,
        Warm,
        WarmLimitMet,
        NobodyWantsWarm,
        NoClothInReach,
    }

    /// <summary><see cref="TheCoatToSew"/> and its reason — one copy of the choice, so the card and the work cannot disagree.</summary>
    private (Batch Batch, CoatReason Why) ChooseTheCoat(JobKind trade, Batch own, Batch sewn)
    {
        Workplace? shop = null;
        for (int i = 0; i < Workplaces.Count && shop is null; i++)
        {
            if (Workplaces[i] is { IsSite: false } hut && hut.Kind == trade)
            {
                shop = hut;
            }
        }

        if (shop is null)
        {
            return (own, CoatReason.NoShop);
        }

        (int young, int grown) = CoatWantsBeside(sewn.Output);
        if (young > InStores(own.Output) && StoreHoldingABatchOf(shop.Tile, own) is not null)
        {
            return (own, CoatReason.ChildrenShort);
        }

        return grown <= InStores(sewn.Output) ? (own, CoatReason.NobodyWantsWarm)
            : LimitIsMet(sewn.Output) ? (own, CoatReason.WarmLimitMet)
            : StoreHoldingABatchOf(shop.Tile, sewn) is null ? (own, CoatReason.NoClothInReach)
            : (sewn, CoatReason.Warm);
    }

    /// <summary>
    /// ⭐ THE TAILOR'S CARD SAYS WHICH COAT AND WHY (W10, `warm-clothing.md §5.5`, call 7) — <i>"sewing wool coats — the grown want
    /// them, and wool is in reach"</i>, <i>"sewing leather coats — no wool in reach"</i>. Null before the village has learned the
    /// warmer coat (call 8: nothing of it shows), and for any workplace that does not sew coats.
    /// </summary>
    public string? SayWhichCoat(Workplace shop)
    {
        ArgumentNullException.ThrowIfNull(shop);
        if (shop.IsSite || Batches.For(shop.Kind) is not BatchRow row || SewnCoatBatch(row) is not Batch sewn
            || BatchFrom(row, choose: false) is not Batch own)
        {
            return null;
        }

        (_, CoatReason why) = ChooseTheCoat(row.Trade, own, sewn);
        string leather = GoodsCatalog.ShownNameOf(own.Output);
        string warm = GoodsCatalog.ShownNameOf(sewn.Output);
        string cloth = GoodsCatalog.NameOf(sewn.Input);
        return why switch
        {
            CoatReason.Warm => $"sewing {warm} — the grown want them, and {cloth} is in reach",
            CoatReason.ChildrenShort => $"sewing {leather} — the children are short of them (a {CoatNameOf(sewn.Output)} is cut for the grown)",
            CoatReason.WarmLimitMet => $"sewing {leather} — you asked the village to keep {StockLimits.For(sewn.Output)} {warm}",
            CoatReason.NobodyWantsWarm => $"sewing {leather} — every grown villager has a {CoatNameOf(sewn.Output)} or one on the shelf",
            CoatReason.NoClothInReach => $"sewing {leather} — no {cloth} in reach",
            _ => null,
        };
    }

    /// <summary>
    /// ⭐ Whether the village knows of wool yet (W10, call 8) — a flock of a fleeced kind kept, a fleece ever held, or wool or a wool
    /// coat in a store (a boat's). Until then wool, the wool coat and shearing appear nowhere. Asked where the view's lists are
    /// filled, never per tick: a walk of the workplaces.
    /// </summary>
    /// <summary>The goods <see cref="WoolIsKnown"/> hides (W10, call 8) — wool and the wool coat.</summary>
    public static bool WaitsOnTheFirstSheep(Goods goods) => goods is Goods.Wool or Goods.WoolCoat;

    public bool WoolIsKnown()
    {
        if (WoolEverHeld > 0 || InStores(Goods.Wool) > 0 || InStores(Goods.WoolCoat) > 0)
        {
            return true;
        }

        for (int i = 0; i < Workplaces.Count; i++)
        {
            if (Workplaces[i] is { Kind: JobKind.Herdsman, IsSite: false, HerdHead: > 0 } barn && AnimalOf(barn) is { FleecePerHead: > 0 })
            {
                return true;
            }
        }

        return false;
    }
}
