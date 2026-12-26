using Kith.Sim.Logging;
using Kith.Sim.World;

namespace Kith.Sim.Core;

public sealed partial class SimWorld
{
    /// <summary>
    /// Why the forge is not running, in a sentence naming the store — or null when it can run
    /// (D391, `tools-and-the-smith.md §3.7`).
    /// </summary>
    /// <remarks>
    /// <b>One copy, read by the smith before the walk and after every forge, and by the card</b>
    /// — so a stint ends for exactly the reasons it would not have started, and the card says
    /// the same thing (D76's lesson: two copies of a rule is how they come to disagree). The
    /// three reasons in the order they are cheapest to say: the player's limit, the winter's
    /// firewood, the input.
    /// </remarks>
    public string? WhyTheForgeIsCold(Workplace smithy) => ForgeIdleReason(smithy)?.Note;

    /// <summary><see cref="WhyTheForgeIsCold"/> with its kind and the good it turns on (D1396).</summary>
    private IdleReason? ForgeIdleReason(Workplace smithy)
    {
        ArgumentNullException.ThrowIfNull(smithy);

        // What the card says to forge (`tools-and-the-smith.md §9.3`) — its own limit and recipe.
        Goods tool = smithy.ForgeGood;
        GoodRow row = GoodsCatalog[tool];
        int held = HeldAgainstItsLimit(tool);
        if (LimitIsMet(tool))
        {
            return new IdleReason(IdleKind.EnoughAlready, $"Nothing to forge — you asked the village to keep "
                + $"{StockLimits.For(tool)} {row.Name} and it has {held} stored.");
        }

        if (row.ForgedFrom.Count == 0)
        {
            return new IdleReason(IdleKind.GoodMissing, $"Nothing to forge — {row.Name} are not made at a forge.", tool);
        }

        // ⛔ Only a recipe with fire in it asks after the winter's firewood (§3.7): a stone tool
        // takes none, so it never waits on the homes' woodpile.
        if (TakesFirewood(row) && LabourQuota.FirewoodShortfall(this) > 0)
        {
            // ⭐ And when it is the player's own limit that keeps the village short, the forge says so (D600) — the
            // smithy was the place Joe looked, and *"needs its firewood for the winter"* did not name his limit.
            if (TheWinterOutgrewTheLimit() is string limitIsWhy)
            {
                return new IdleReason(IdleKind.KeptForTheVillage,
                    $"Nothing to forge — the firewood limit is too low. {limitIsWhy} Raise it in Stores, or set the smithy to stone tools, which take no fire.",
                    Goods.Firewood);
            }

            return new IdleReason(IdleKind.KeptForTheVillage, "Nothing to forge — the village needs its firewood for the winter.", Goods.Firewood);
        }

        if (NearestStoreForTheForge(smithy.Tile, tool) is null)
        {
            return new IdleReason(IdleKind.GoodMissing, $"Nothing to forge — no store within reach of {smithy.Name} has the "
                + $"{DescribeRecipe(row.ForgedFrom)} a forge of {row.Name} takes.", ShortOfForTheForge(smithy.Tile, row.ForgedFrom));
        }

        return null;
    }

    /// <summary>
    /// Which part of a recipe no store lets the forge have (D1396): the first that no store in reach holds enough of; or, when each is
    /// somewhere and no store holds them together, the first the store with the recipe's own first good is short of.
    /// </summary>
    /// <remarks>Asked only of a forge already found cold for want of stock, so a working one pays nothing for it.</remarks>
    private Goods ShortOfForTheForge(GridPos from, IReadOnlyList<MaterialCost> recipe)
    {
        StoreBuilding? first = null;
        for (int i = 0; i < recipe.Count; i++)
        {
            MaterialCost part = recipe[i];
            StoreBuilding? holds = NearestStoreAccepting(from, part.Goods, store => store.Store[part.Goods] >= part.Amount);
            if (holds is null)
            {
                return part.Goods;
            }

            first ??= holds;
        }

        for (int i = 1; i < recipe.Count; i++)
        {
            if (first!.Store[recipe[i].Goods] < recipe[i].Amount)
            {
                return recipe[i].Goods;
            }
        }

        return recipe[0].Goods;
    }

    /// <summary>Whether one forge of this tool burns firewood.</summary>
    private static bool TakesFirewood(GoodRow row)
    {
        for (int i = 0; i < row.ForgedFrom.Count; i++)
        {
            if (row.ForgedFrom[i].Goods == Goods.Firewood)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary><em>"4 iron and 4 firewood"</em> — a recipe in the village's words.</summary>
    private string DescribeRecipe(IReadOnlyList<MaterialCost> recipe)
    {
        var parts = new List<string>(recipe.Count);
        for (int i = 0; i < recipe.Count; i++)
        {
            parts.Add($"{recipe[i].Amount} {GoodsCatalog.NameOf(recipe[i].Goods)}");
        }

        return parts.Count <= 1
            ? string.Concat(parts)
            : string.Join(", ", parts.GetRange(0, parts.Count - 1)) + " and " + parts[^1];
    }

    /// <summary>
    /// The nearest store holding everything one forge of this tool takes — the woodyard's question
    /// asked of the whole recipe at once, because a forge that found its iron in one store and its
    /// firewood in another would be two walks the stint does not price.
    /// </summary>
    /// <remarks>
    /// Null for a good with no recipe: nothing forges it.
    /// <para>
    /// ⭐ <b>BUT A ROW MAY FETCH ITS FIRING FROM THE WOODPILE (`materials.md §13.4`, Joe: <i>"yes, forge does burn firewood"</i>).</b>
    /// Measured on his Ravenscar: every iron in a warehouse that kept no firewood, 1,096 firewood in the others, and the smithy cold 93
    /// days of 120. For such a row this is the nearest store holding the rest of the recipe, its firewood there or in the nearest
    /// woodpile (<see cref="FiringForTheForge"/>) — the kiln's answer (D1255), one row over.
    /// </para>
    /// </remarks>
    public StoreBuilding? NearestStoreForTheForge(GridPos from, Goods tool)
    {
        GoodRow row = GoodsCatalog[tool];
        IReadOnlyList<MaterialCost> recipe = row.ForgedFrom;
        if (recipe.Count == 0)
        {
            return null;
        }

        // The woodpile asked once, and only where it could matter — a store holding the rest of the recipe without the firing.
        int firing = row.FiringFromTheWoodpile ? FiringOf(recipe) : 0;
        bool? woodpile = null;
        bool AWoodpileHoldsTheFiring() => woodpile ??= WoodpileFor(from, firing) is not null;
        return NearestStoreAccepting(
            from,
            recipe[0].Goods,
            store =>
            {
                for (int i = 0; i < recipe.Count; i++)
                {
                    if (recipe[i].Goods == Goods.Firewood && firing > 0)
                    {
                        continue;
                    }

                    if (store.Store[recipe[i].Goods] < recipe[i].Amount)
                    {
                        return false;
                    }
                }

                return firing == 0 || store.Store[Goods.Firewood] >= firing || AWoodpileHoldsTheFiring();
            });
    }

    /// <summary>
    /// Where a forge's firewood comes from, the rest of its recipe found in <paramref name="source"/> (§13.4): that store if it holds
    /// the firing — or the recipe burns none — else, for a row fired from the woodpile, the nearest woodpile; null when nowhere does.
    /// </summary>
    public StoreBuilding? FiringForTheForge(GridPos from, Goods tool, StoreBuilding source)
    {
        ArgumentNullException.ThrowIfNull(source);
        GoodRow row = GoodsCatalog[tool];
        int firing = FiringOf(row.ForgedFrom);
        if (firing == 0 || source.Store[Goods.Firewood] >= firing)
        {
            return source;
        }

        return row.FiringFromTheWoodpile ? WoodpileFor(from, firing) : null;
    }

    /// <summary>The firewood one forge of a recipe burns.</summary>
    private static int FiringOf(IReadOnlyList<MaterialCost> recipe)
    {
        int firing = 0;
        for (int i = 0; i < recipe.Count; i++)
        {
            if (recipe[i].Goods == Goods.Firewood)
            {
                firing += recipe[i].Amount;
            }
        }

        return firing;
    }

    /// <summary>
    /// Set what a smithy forges (`tools-and-the-smith.md §9.3`) — refused, in a sentence, for
    /// anything that is not a smithy or a good no forge makes.
    /// </summary>
    public PlacementVerdict SetForgeGood(Workplace smithy, Goods tool)
    {
        ChangedOutsideTheTick();
        ArgumentNullException.ThrowIfNull(smithy);

        if (smithy.Kind != JobKind.Smith)
        {
            return PlacementVerdict.No($"{smithy.Name} is not a smithy; nothing is forged there.");
        }

        // A recipe is what makes a good forgeable, and the config refuses one on anything that is not
        // a tool — so this one test refuses stone, leather and a tool nobody forges alike.
        if ((int)tool < 0 || (int)tool >= GoodsCatalog.Count || GoodsCatalog[tool] is not { } row
            || row.ForgedFrom.Count == 0)
        {
            return PlacementVerdict.No("A smithy forges tools, and only tools a forge can make.");
        }

        if (smithy.ForgeGood != tool)
        {
            smithy.ForgeGood = tool;
            if (Logs(LogLevel.Info))
            {
                Log(LogLevel.Info, "labour", $"{smithy.Name} is set to forge {row.Name} — {Clock}.");
            }
        }

        return PlacementVerdict.Fine;
    }

    /// <summary>
    /// Set what a workshop makes (`workshop-and-the-carpenter.md §4.3`, D678) — <see cref="SetForgeGood"/>'s twin: refused,
    /// in a sentence, for anything that is not a workshop or a good with no <c>made_from</c>.
    /// </summary>
    public PlacementVerdict SetMakeGood(Workplace workshop, Goods made)
    {
        ChangedOutsideTheTick();
        ArgumentNullException.ThrowIfNull(workshop);

        // A hut whose recipe is the product's (the workshop, by its batch row — W1).
        if (Batches.For(workshop.Kind) is not { FromTheProduct: true })
        {
            return PlacementVerdict.No($"{workshop.Name} is not a workshop; nothing is made there.");
        }

        if ((int)made < 0 || (int)made >= GoodsCatalog.Count || GoodsCatalog[made] is not { } row
            || row.MadeFrom.Count == 0)
        {
            return PlacementVerdict.No("A workshop makes only what a carpenter has a recipe for.");
        }

        if (workshop.MakeGood != made)
        {
            workshop.MakeGood = made;
            if (Logs(LogLevel.Info))
            {
                Log(LogLevel.Info, "labour", $"{workshop.Name} is set to make {row.Name} — {Clock}.");
            }
        }

        return PlacementVerdict.Fine;
    }
}
