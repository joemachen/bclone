using Kith.Sim.Logging;
using Kith.Sim.World;

namespace Kith.Sim.Core;

/// <summary>
/// ⭐ Two coats (W10, `specs/warm-clothing.md §5.5`): the leather coat, a roof you wear, from five; the wool coat, which keeps the
/// cold out, cut for a grown body. The tailor sews the coat its card is set to (D1057) — leather unless the player picks wool.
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

    /// <summary>
    /// Where a coat comes from, for the coatless person's card — led by its space, and nothing at all until the village can build the shop
    /// it names (D1381).
    /// </summary>
    public string WhereACoatComesFrom => IsUnlocked(BuildingKind.TailorShop)
        ? " A tailor's shop sews coats from leather; any adult fetches one from a store."
        : string.Empty;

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
    /// ⭐ THE COAT A SHOP SEWS IS ITS PICK (Joe, D1057, `warm-clothing.md §12.2`; it replaced W10's own choice, call 7): the warmer
    /// coat when the shop is set to it and the village has learned it, else the row's own (leather). <b>Never switched by the shop</b>
    /// — set to wool with no wool in reach, it waits and says so (<see cref="WhyTheBatchWaits"/>).
    /// </summary>
    private Batch CoatBatchAt(Workplace shop, BatchRow row, Batch own) =>
        shop.SewsCoat is Goods coat && coat != own.Output && SewnCoatBatch(row) is Batch sewn && sewn.Output == coat ? sewn : own;

    /// <summary>
    /// The coats a shop can be set to on its card (D1057) — its row's own and the warmer one, once the village has learned it; empty
    /// before (call 8: nothing of wool shows), and for any workplace that does not sew coats.
    /// </summary>
    public IReadOnlyList<Goods> CoatsSewnAt(Workplace shop)
    {
        ArgumentNullException.ThrowIfNull(shop);
        return Batches.For(shop.Kind) is BatchRow row && SewnCoatBatch(row) is Batch sewn
            ? new[] { row.Output, sewn.Output }
            : Array.Empty<Goods>();
    }

    /// <summary>The coat a shop is set to sew — its pick, or its row's own (D1057). Null for a workplace that sews no coat.</summary>
    public Goods? CoatSewnAt(Workplace shop)
    {
        ArgumentNullException.ThrowIfNull(shop);
        return Batches.For(shop.Kind) is BatchRow row && GoodsCatalog[row.Output].IsCoat ? shop.SewsCoat ?? row.Output : null;
    }

    /// <summary>
    /// Set which coat a tailor's shop sews (D1057, a player input on its card). ⛔ Refused for a workplace that sews no coat, and for
    /// a coat its row cannot sew — the wool coat before the village has held a coat's worth of wool.
    /// </summary>
    public PlacementVerdict SetSewsCoat(Workplace shop, Goods coat)
    {
        ChangedOutsideTheTick();
        ArgumentNullException.ThrowIfNull(shop);
        if (Batches.For(shop.Kind) is not BatchRow row || (int)row.Output < 0 || (int)row.Output >= GoodsCatalog.Count
            || !GoodsCatalog[row.Output].IsCoat)
        {
            return PlacementVerdict.No($"{shop.Name} sews no coats.");
        }

        if (coat != row.Output && (SewnCoatBatch(row) is not Batch sewn || sewn.Output != coat))
        {
            return (int)coat >= 0 && (int)coat < GoodsCatalog.Count && GoodsCatalog[coat].IsCoat
                ? PlacementVerdict.No(
                    $"{shop.Name} cannot sew {GoodsCatalog.ShownNameOf(coat)} yet — the village has not held a coat's worth of its cloth.")
                : PlacementVerdict.No($"{shop.Name} sews coats, and only coats.");
        }

        Goods? set = coat == row.Output ? null : coat;
        if (shop.SewsCoat != set)
        {
            shop.SewsCoat = set;
            if (Logs(LogLevel.Info))
            {
                Log(LogLevel.Info, "labour", $"{shop.Name} is set to sew {GoodsCatalog.ShownNameOf(coat)} — {Clock}.");
            }
        }

        return PlacementVerdict.Fine;
    }

    /// <summary>
    /// ⭐ Why a shop set to the warmer coat has no work beyond its stuff and its limit (D1057): every grown villager has one or one on
    /// the shelf. A count over the villagers, read where the work is decided — the old choice's count, in the same place.
    /// </summary>
    private IdleReason? NobodyWantsTheWarmCoat(Batch batch)
    {
        if (Batches.For(batch.Trade) is not BatchRow row || batch.Output == row.Output || !GoodsCatalog[batch.Output].IsCoat)
        {
            return null;
        }

        return CoatWantsBeside(batch.Output).Grown <= InStores(batch.Output)
            ? new IdleReason(IdleKind.EnoughAlready, $"Nothing to {batch.Verb} — every grown villager has {WithArticle(CoatNameOf(batch.Output))} or one on the shelf"
                + $" ({InStores(batch.Output)} stored).")
            : null;
    }

    /// <summary>Whether any standing shop of the trade is set to this coat.</summary>
    private bool AShopSews(JobKind trade, Goods coat)
    {
        for (int i = 0; i < Workplaces.Count; i++)
        {
            if (Workplaces[i] is { IsSite: false } shop && shop.Kind == trade && CoatSewnAt(shop) == coat)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// ⭐ THE TAILOR'S CARD SAYS WHICH COAT (W10; D1057) — *"sewing wool coats"*, *"sewing leather coats"* — and, at a shop on wool,
    /// when the children are short of leather and no shop sews it (`warm-clothing.md §12.2`). Null before the village has learned the
    /// warmer coat (call 8: nothing of it shows), and for any workplace that does not sew coats.
    /// </summary>
    public string? SayWhichCoat(Workplace shop)
    {
        ArgumentNullException.ThrowIfNull(shop);
        if (shop.IsSite || Batches.For(shop.Kind) is not BatchRow row || SewnCoatBatch(row) is not Batch sewn
            || CoatSewnAt(shop) is not Goods sews)
        {
            return null;
        }

        string leather = GoodsCatalog.ShownNameOf(row.Output);
        if (sews == row.Output)
        {
            return $"sewing {leather}";
        }

        string warm = GoodsCatalog.ShownNameOf(sewn.Output);
        return CoatWantsBeside(sewn.Output).Young > InStores(row.Output) && !AShopSews(row.Trade, row.Output)
            ? $"sewing {warm} — the children are short of {leather} and no shop sews them; set one to {leather}"
            : $"sewing {warm}";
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
