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
    private Batch TheCoatToSew(JobKind trade, Batch own, Batch sewn)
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
            return own;
        }

        (int young, int grown) = CoatWantsBeside(sewn.Output);
        if (young > InStores(own.Output) && StoreHoldingABatchOf(shop.Tile, own) is not null)
        {
            return own;
        }

        return grown > InStores(sewn.Output) && !LimitIsMet(sewn.Output) && StoreHoldingABatchOf(shop.Tile, sewn) is not null
            ? sewn
            : own;
    }
}
