using Kith.Sim.World;

namespace Kith.Sim.Core;

/// <summary>
/// ⭐ The meal rule and its fetch (`health.md §5.7`, `food-reaches-the-table.md §4`, D1185; Joe, D935: <i>"as long as we include the
/// meal rule at some point"</i>): a household short of a food group walks a little out of its way for it, comes home with the larder
/// evened out, and a plate eats first the group its eater has had least of this season. Read only while health is.
/// </summary>
/// <remarks>
/// Joe's Willowdale, Year 65: every household whose shop was granary 2 — set by him to fish — ate fish for years, because a household
/// fetched from the nearest store holding any food (D372, D671) and the plate took a share of each food in proportion to the pile
/// (D523), so a larder 90 % fish gave a plate 90 % fish: the plain line. Three halves of one rule, each sayable on a card.
/// </remarks>
public sealed partial class SimWorld
{
    /// <summary>Whether a household's variety is asked at all — only while health is read (§4), so a village with health off shops,
    /// fetches and eats as before it.</summary>
    public bool VarietyIsAsked => Config.HealthOn;

    /// <summary>
    /// The share of a larder under which a group is short (§4.1): <c>100 − health_plain_percent</c> — 10 % today, exactly the larder
    /// a plain plate comes from.
    /// </summary>
    public int ShortUnderPercent => 100 - Config.HealthPlainPercent;

    /// <summary>How much of <paramref name="group"/>'s food a pile holds.</summary>
    public int GroupIn(Stockpile pile, FoodGroup group)
    {
        ArgumentNullException.ThrowIfNull(pile);
        int total = 0;
        IReadOnlyList<Goods> edible = GoodsCatalog.EdibleGoods;
        for (int i = 0; i < edible.Count; i++)
        {
            if (GoodsCatalog.FoodGroupOf(edible[i]) == group)
            {
                total += pile[edible[i]];
            }
        }

        return total;
    }

    /// <summary>How much of <paramref name="group"/>'s food a store would hand over — only the goods it gives (D372's <c>Gives</c>).</summary>
    public int GroupItWillGiveUp(StoreBuilding store, FoodGroup group)
    {
        ArgumentNullException.ThrowIfNull(store);
        int total = 0;
        IReadOnlyList<Goods> edible = GoodsCatalog.EdibleGoods;
        for (int i = 0; i < edible.Count; i++)
        {
            if (GoodsCatalog.FoodGroupOf(edible[i]) == group && store.Gives(edible[i]))
            {
                total += store.Store[edible[i]];
            }
        }

        return total;
    }

    /// <summary>Whether some store in the village gives any of <paramref name="group"/> — a group nobody holds is not one to walk for.</summary>
    private bool SomeStoreGives(FoodGroup group)
    {
        for (int i = 0; i < StoreBuildings.Count; i++)
        {
            if (GroupItWillGiveUp(StoreBuildings[i], group) > 0)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// ⭐ §4.1: the groups a larder is short of — under <see cref="ShortUnderPercent"/> of the food in it, held by
    /// <paramref name="held"/> (a count a group, in the groups' order, the larder with what is being carried home) — and that some
    /// store gives, least held first, ties in the groups' order. Empty for an empty larder (its shortfall is food, not variety) and
    /// while variety is not asked.
    /// </summary>
    public List<FoodGroup> GroupsShortIn(int[] held)
    {
        ArgumentNullException.ThrowIfNull(held);
        var shorts = new List<FoodGroup>();
        long total = 0;
        for (int g = 0; g < held.Length; g++)
        {
            total += held[g];
        }

        if (!VarietyIsAsked || total <= 0)
        {
            return shorts;
        }

        for (int g = 0; g < held.Length; g++)
        {
            FoodGroup group = FoodGroups.All[g];
            if ((long)held[g] * 100 < total * ShortUnderPercent && SomeStoreGives(group))
            {
                shorts.Add(group);
            }
        }

        // Least held first; a stable sort keeps the groups' own order between equals.
        return shorts.OrderBy(g => held[FoodGroups.Slot(g)]).ToList();
    }

    /// <summary>A pile's food by group, in the groups' order — the count §4 reads.</summary>
    public int[] ByGroup(Stockpile pile)
    {
        ArgumentNullException.ThrowIfNull(pile);
        var held = new int[FoodGroups.Count];
        for (int g = 0; g < held.Length; g++)
        {
            held[g] = GroupIn(pile, FoodGroups.All[g]);
        }

        return held;
    }

    /// <summary>
    /// ⭐ §4.3, the household's own fetch: up to <paramref name="upTo"/> food out of <paramref name="from"/> into
    /// <paramref name="into"/>, <b>each unit to the group the larder — <paramref name="held"/>, with this armful — holds least of</b>,
    /// among the groups the store holds; within a group the most filling first and, between foods of one worth, a share of each in
    /// proportion to the pile (D523). Returns how much moved. Only the household's fetch: the marketer, the sharing between
    /// households and every other <see cref="MoveFood"/> keep D523's share.
    /// </summary>
    public int MoveFoodEvenly(Stockpile from, Stockpile into, int upTo, int[] held)
    {
        ArgumentNullException.ThrowIfNull(from);
        ArgumentNullException.ThrowIfNull(into);
        ArgumentNullException.ThrowIfNull(held);
        if (upTo <= 0)
        {
            return 0;
        }

        int groups = FoodGroups.Count;
        var there = new int[groups];
        var taking = new int[groups];
        for (int g = 0; g < groups; g++)
        {
            there[g] = GroupIn(from, FoodGroups.All[g]);
        }

        for (int left = upTo; left > 0; left--)
        {
            int least = -1;
            for (int g = 0; g < groups; g++)
            {
                if (taking[g] < there[g] && (least < 0 || held[g] + taking[g] < held[least] + taking[least]))
                {
                    least = g;
                }
            }

            if (least < 0)
            {
                break;
            }

            taking[least]++;
        }

        int moved = 0;
        for (int g = 0; g < groups; g++)
        {
            if (taking[g] <= 0)
            {
                continue;
            }

            List<(Goods Good, int Amount)> load = FoodToTake(from, taking[g], FoodGroups.All[g]);
            for (int k = 0; k < load.Count; k++)
            {
                (Goods goods, int take) = load[k];
                if (from.TryTake(goods, take))
                {
                    into.Receive(goods, take);
                    moved += take;
                }
            }
        }

        return moved;
    }

    /// <summary>
    /// ⭐ §4.4, the plate: <paramref name="cost"/> food from <paramref name="store"/>, <b>the group <paramref name="eater"/> has had
    /// least of this season first</b> (<see cref="Villager.AteThisSeason"/>), all of the meal from it if the pile holds enough, then the
    /// next; within a group the most filling first and, between foods of one worth, D523's share. Ties in the groups' order.
    /// </summary>
    private List<(Goods Good, int Amount)> PlateFor(Stockpile store, int cost, Villager eater)
    {
        int[] order = Enumerable.Range(0, FoodGroups.Count).OrderBy(g => eater.AteThisSeason[g]).ToArray();
        var plate = new List<(Goods Good, int Amount)>();
        int owed = cost;
        for (int k = 0; k < order.Length && owed > 0; k++)
        {
            FoodGroup group = FoodGroups.All[order[k]];
            int here = GroupIn(store, group);
            int take = here < owed ? here : owed;
            if (take > 0)
            {
                plate.AddRange(FoodToTake(store, take, group));
                owed -= take;
            }
        }

        return plate;
    }
}
