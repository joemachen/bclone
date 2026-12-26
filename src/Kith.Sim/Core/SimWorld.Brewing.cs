using Kith.Sim.Logging;
using Kith.Sim.World;

namespace Kith.Sim.Core;

/// <summary>
/// ⭐ What a brewery brews (7C, `specs/orchards-bees.md §5.5`; Joe's call 5, D1236): ale, or a drink brewed from the orchard's fruit
/// or the apiary's honey — cider from apples, perry from pears, mead from honey. The tailor's coat choice one building over (D1057):
/// the player's pick on the card, never switched by the brewery, read by every reader that knows the hut through
/// <see cref="BatchAt"/>.
/// </summary>
public sealed partial class SimWorld
{
    /// <summary>
    /// A hut's chosen batch: the drink its brewery is set to, else the coat its shop is set to, else the row's own (D1057, 7C).
    /// </summary>
    private Batch ChosenBatchAt(Workplace hut, BatchRow row, Batch own) =>
        hut.Brews is Goods drink && drink != own.Output && BrewBatch(row, drink) is Batch brewed ? brewed
        : hut.Smokes is Goods raw && raw != own.Input && SmokeBatch(row, raw) is Batch smoked ? smoked // 7G: the smokehouse's pick
        : OtherOutputBatch(row, own) is Batch other ? other // 7H: the mason's yard's and the kiln's own choice
        : CoatBatchAt(hut, row, own);

    /// <summary>
    /// One brew of <paramref name="drink"/> on a brewing row — the row's pace and its batch, the drink's <c>brewed_from</c> in, the drink
    /// out. Null for a row whose own output is not a drink, a good that is not one, or a drink whose input the village does not know of.
    /// </summary>
    private Batch? BrewBatch(BatchRow row, Goods drink)
    {
        if (!IsBrewing(row) || (int)drink < 0 || (int)drink >= GoodsCatalog.Count
            || GoodsCatalog[drink] is not { Drink: true, BrewedFrom: { Count: > 0 } recipe }
            || !KnowsOf(recipe[0].Goods))
        {
            return null;
        }

        return new Batch(
            row.Trade, recipe[0].Goods, recipe[0].Amount, drink, row.OutputPerBatch,
            row.Firing, row.Ticks, row.PerStint, row.Verb, Worded(row.OneOf, drink));
    }

    /// <summary>Whether a batch row brews — its own output is a drink (the brewery's ale, or a modder's).</summary>
    private bool IsBrewing(BatchRow row) =>
        !row.FromTheProduct && (int)row.Output >= 0 && (int)row.Output < GoodsCatalog.Count && GoodsCatalog[row.Output].Drink;

    /// <summary>
    /// The drinks a brewery can be set to on its card (7C) — its row's own first, then every other drink whose fruit or honey the
    /// village knows of, in id order. Only the row's own while nothing else can be brewed, and empty for a workplace that brews nothing.
    /// </summary>
    public IReadOnlyList<Goods> DrinksBrewedAt(Workplace brewery)
    {
        ArgumentNullException.ThrowIfNull(brewery);
        if (Batches.For(brewery.Kind) is not BatchRow row || !IsBrewing(row))
        {
            return Array.Empty<Goods>();
        }

        var drinks = new List<Goods> { row.Output };
        IReadOnlyList<Goods> all = GoodsCatalog.Drinks;
        for (int i = 0; i < all.Count; i++)
        {
            if (all[i] != row.Output && BrewBatch(row, all[i]) is not null)
            {
                drinks.Add(all[i]);
            }
        }

        return drinks;
    }

    /// <summary>The drink a brewery is set to brew — its pick, or its row's own (ale). Null for a workplace that brews nothing.</summary>
    public Goods? DrinkBrewedAt(Workplace brewery)
    {
        ArgumentNullException.ThrowIfNull(brewery);
        return Batches.For(brewery.Kind) is BatchRow row && IsBrewing(row) ? brewery.Brews ?? row.Output : null;
    }

    /// <summary>
    /// Set which drink a brewery brews (7C, a player input on its card). ⛔ Refused for a workplace that brews nothing, for a good that
    /// is not a drink, and for a drink whose fruit or honey the village does not know of yet. Takes effect at the next batch.
    /// </summary>
    public PlacementVerdict SetBrews(Workplace brewery, Goods drink)
    {
        ChangedOutsideTheTick();
        ArgumentNullException.ThrowIfNull(brewery);
        if (Batches.For(brewery.Kind) is not BatchRow row || !IsBrewing(row))
        {
            return PlacementVerdict.No($"{brewery.Name} brews nothing.");
        }

        bool aDrink = (int)drink >= 0 && (int)drink < GoodsCatalog.Count && GoodsCatalog[drink].Drink;
        if (!aDrink)
        {
            return PlacementVerdict.No($"{brewery.Name} brews drinks, and only drinks.");
        }

        if (drink != row.Output && BrewBatch(row, drink) is null)
        {
            string from = GoodsCatalog[drink].BrewedFrom is { Count: > 0 } recipe ? GoodsCatalog.NameOf(recipe[0].Goods) : "nothing";
            return PlacementVerdict.No(
                $"{brewery.Name} cannot brew {GoodsCatalog.NameOf(drink)} yet — it is brewed from {from}, and the village has none to know of.");
        }

        Goods? set = drink == row.Output ? null : drink;
        if (brewery.Brews != set)
        {
            brewery.Brews = set;
            if (Logs(LogLevel.Info))
            {
                Log(LogLevel.Info, "labour", $"{brewery.Name} is set to brew {GoodsCatalog.NameOf(drink)} — {Clock}.");
            }
        }

        return PlacementVerdict.Fine;
    }
}
