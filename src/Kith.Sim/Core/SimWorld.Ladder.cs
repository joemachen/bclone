using Kith.Sim.World;

namespace Kith.Sim.Core;

/// <summary>
/// ⭐ Why they have eaten only one food — one ladder, said wherever a plain diet is (`food-reaches-the-table.md §5`, D1186): the
/// person's card, the village's <i>A plain diet</i> and <i>Run down</i> moments. Joe's Willowdale, Year 65: the banner told him to
/// build a farm, a hunter's lodge or a forager's hut when all three stood — the food was in another granary, and in a barn.
/// </summary>
/// <remarks>
/// The first true case: <b>(b)</b> other food is in the stores and their shop does not keep it — the shop and the stores named;
/// <b>(c)</b> other food waits in a workplace's buffer — the building and the amount, after (b) when both are true; <b>(a)</b> no
/// other food is held anywhere — only the buildings that do not stand, or that nothing is coming in. Words only: derived, never
/// saved or hashed.
/// </remarks>
public sealed partial class SimWorld
{
    /// <summary>
    /// The ladder's sentence for a diet of <paramref name="plainOn"/>, for <paramref name="home"/> (null: the village's stores) —
    /// or null when their shop already gives another food, so the caller keeps its own words (the meal rule is already at work).
    /// </summary>
    public string? WhyOnlyOne(FoodGroup plainOn, Household? home)
    {
        if (plainOn == FoodGroup.None)
        {
            return null;
        }

        List<FoodGroup> others = RaisedGroups().Where(g => g != plainOn).ToList();
        string? stuck = OtherFoodStuck(others);

        // (b) — the stores hold another food.
        var holding = new List<(StoreBuilding Store, int Food)>();
        for (int i = 0; i < StoreBuildings.Count; i++)
        {
            StoreBuilding store = StoreBuildings[i];
            int food = others.Sum(g => GroupItWillGiveUp(store, g));
            if (food > 0)
            {
                holding.Add((store, food));
            }
        }

        if (holding.Count > 0)
        {
            StoreBuilding? shop = home is not null ? ShopOf(home)?.Shop : null;
            if (shop is not null && others.Any(g => GroupItWillGiveUp(shop, g) > 0))
            {
                return stuck;
            }

            List<FoodGroup> there = others.Where(g => holding.Any(h => GroupItWillGiveUp(h.Store, g) > 0)).ToList();
            List<string> names = holding.OrderByDescending(h => h.Food).Select(h => h.Store.Name).ToList();
            string where = names.Count <= 2 ? ListedAnd(names) : $"{names[0]}, {names[1]} and {CountWord(names.Count - 2)} more";
            string inStores = $"the village's {ListedAnd(there.Select(FoodGroups.Word).ToList())} {(there.Count == 1 ? "is" : "are")} in {where}";
            string said = shop is null || home is null
                ? $"{Capitalised(inStores)}."
                : $"The {home.Name} household fetches from {shop.Name}, which {WhatTheShopKeeps(shop, plainOn, others)}; {inStores}.";
            return stuck is null ? said : $"{said} {stuck}";
        }

        // (c) — only a buffer holds another food.
        if (stuck is not null)
        {
            return stuck;
        }

        // (a) — nothing else is held: the buildings that would give it, only those that do not stand.
        List<string> missing = others.Select(BuildingThatGives).OfType<(JobKind Kind, string Words)>()
            .Where(b => !Workplaces.Any(w => !w.IsSite && (w.Kind == b.Kind || (b.Kind == JobKind.Hunter && w.Kind == JobKind.Herdsman))))
            .Select(b => b.Words).ToList();

        // ⭐ 7E (`wild-split.md §5.6`): the meat's lodge and the fowl's are one building — said once, never "a hunter's lodge, a
        // hunter's lodge by the river" (`Answers`' rule, health's own list).
        int meat = missing.IndexOf("a hunter's lodge");
        if (meat >= 0 && missing.Remove("a hunter's lodge by the river"))
        {
            missing[meat] = "a hunter's lodge (by the river, for fowl)";
        }

        return missing.Count > 0
            ? $"{Capitalised(Listed(missing))} would give them something else."
            : "No other food is coming in just now.";
    }

    /// <summary>
    /// (b)'s shop clause: <i>"keeps only fish"</i> when its own setting refuses every other food (the player's, which they can
    /// change), <i>"holds only fish just now"</i> when it would take them and has none.
    /// </summary>
    private string WhatTheShopKeeps(StoreBuilding shop, FoodGroup plainOn, List<FoodGroup> others)
    {
        bool refuses = others.All(g => !GoodsCatalog.EdibleGoods.Any(e => GoodsCatalog.FoodGroupOf(e) == g && shop.PlayerAllows(e) && shop.CanEverHold(e)));
        if (!refuses)
        {
            return $"holds only {FoodGroups.Word(plainOn)} just now";
        }

        List<string> keeps = FoodGroups.All
            .Where(g => GoodsCatalog.EdibleGoods.Any(e => GoodsCatalog.FoodGroupOf(e) == g && shop.PlayerAllows(e) && shop.CanEverHold(e)))
            .Select(FoodGroups.Word).ToList();
        return keeps.Count == 0 ? "keeps no food" : $"keeps only {ListedAnd(keeps)}";
    }

    /// <summary>
    /// (c): <i>"21,600 meat waits in barn 1, not yet carried to a granary."</i> — the workplace buffer holding the most of one of
    /// <paramref name="others"/>, at least an armful of it; null with none.
    /// </summary>
    private string? OtherFoodStuck(List<FoodGroup> others)
    {
        Workplace? most = null;
        FoodGroup group = FoodGroup.None;
        int amount = 0;
        for (int i = 0; i < Workplaces.Count; i++)
        {
            Workplace w = Workplaces[i];
            if (w.IsSite)
            {
                continue;
            }

            foreach (FoodGroup g in others)
            {
                int here = GroupIn(w.Store, g);
                if (here > amount)
                {
                    most = w;
                    group = g;
                    amount = here;
                }
            }
        }

        return most is null || amount < Config.CarryCapacity
            ? null
            : $"{amount.Grouped()} {FoodGroups.Word(group)} waits in {most.Name}, not yet carried to a granary.";
    }

    /// <summary>
    /// The stood-down note's buffer (§5): while workplaces' buffers hold half or more of the <paramref name="held"/> units of
    /// <paramref name="food"/> counted against its row, the one holding most and how much — null otherwise.
    /// </summary>
    private (Workplace Hut, int There)? WaitingInABuffer(Goods food, int held)
    {
        Workplace? most = null;
        int mostThere = 0;
        long inBuffers = 0;
        for (int i = 0; i < Workplaces.Count; i++)
        {
            Workplace w = Workplaces[i];
            int here = 0;
            if (!w.IsSite)
            {
                // ⭐ 7E: the row's every good (`wild-split.md §5.4`) — a lodge's venison and boar wait as meat.
                IReadOnlyList<Goods> row = GoodsCatalog.HeldWith(food);
                for (int k = 0; k < row.Count; k++)
                {
                    here += w.Store[row[k]];
                }
            }

            inBuffers += here;
            if (here > mostThere)
            {
                most = w;
                mostThere = here;
            }
        }

        return most is null || held <= 0 || inBuffers * 2 < held ? null : (most, mostThere);
    }

    /// <summary>The building whose trade gives a group, and how (a) names it.</summary>
    private static (JobKind Kind, string Words)? BuildingThatGives(FoodGroup group) => group switch
    {
        FoodGroup.Forage => (JobKind.Forager, "a forager's hut"),
        FoodGroup.Fish => (JobKind.Fisher, "a fishery"),
        FoodGroup.Meat => (JobKind.Hunter, "a hunter's lodge"),
        FoodGroup.Poultry => (JobKind.Hunter, "a hunter's lodge by the river"), // ⭐ 7E: wildfowl (`wild-split.md §5.6`)
        FoodGroup.Grain => (JobKind.Farmer, "a farm"),
        _ => null,
    };

    /// <summary>The household most of <paramref name="newly"/> belong to — the moments' (b) — or null with none housed.</summary>
    private Household? CommonestHousehold(IReadOnlyList<Villager> newly) =>
        newly.Where(v => v.HouseholdId != 0).GroupBy(v => v.HouseholdId).OrderByDescending(g => g.Count()).ThenBy(g => g.Key)
            .Select(g => FindHousehold(g.Key)).FirstOrDefault(h => h is not null);

    private static string ListedAnd(IReadOnlyList<string> items) => items.Count switch
    {
        0 => "nothing",
        1 => items[0],
        _ => string.Join(", ", items.Take(items.Count - 1)) + " and " + items[^1],
    };
}
