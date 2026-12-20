using Kith.Sim.World;

namespace Kith.Sim.Core;

public sealed partial class SimWorld
{
    /// <summary>How much edible food a pile holds — <b>a larder, a pair of arms, a buffer</b>.</summary>
    /// <remarks>
    /// <para>
    /// ⛔⛔ <b>D277 CONVERTED THE VILLAGE TOTALS AND LEFT THE LARDER NAMING `Goods.Produce`, AND
    /// THAT MADE FISH DECORATIVE.</b> `FoodTheVillageHolds` counted fish from the day it shipped,
    /// so the birth gate and the food limit believed the village fed — while `TryEat` could only
    /// take `Goods.Produce` and a household holding nothing but fish **starved beside it**. Measured
    /// on the fishery guard: *population 3 → 0, five starved.*
    /// </para>
    /// <para>
    /// ⭐ That is D79's recorded failure exactly — *"a village must never starve with a full
    /// granary and an empty larder"* — reached by a new road: **the granary was full of something
    /// the eating code could not see.**
    /// </para>
    /// </remarks>
    public int FoodIn(Stockpile store)
    {
        ArgumentNullException.ThrowIfNull(store);

        int total = 0;
        IReadOnlyList<Goods> edible = GoodsCatalog.EdibleGoods;
        for (int i = 0; i < edible.Count; i++)
        {
            total += store[edible[i]];
        }

        return total;
    }

    /// <summary>
    /// Take a meal's worth out of a pile, from whatever is edible — <b>a varied diet</b>
    /// (<see cref="FoodToTake(Stockpile, int)"/>): the best food first, and among foods worth the same, a share of each.
    /// </summary>
    public bool TakeAMealFrom(Stockpile store, int cost) => TakeAMealFrom(store, cost, out _, out _);

    /// <summary>
    /// Take a meal, and say what it was worth (<paramref name="worth"/>: units × nutrition) and the best
    /// food in it — `food-chain.md §3.2`. Worth equals <paramref name="cost"/> for any meal of foods
    /// worth one.
    /// </summary>
    public bool TakeAMealFrom(Stockpile store, int cost, out int worth, out Goods best) =>
        TakeAMealFrom(store, cost, null, out worth, out best);

    /// <summary>
    /// The same meal, eaten by <paramref name="eater"/> — <b>what they ate goes on their season's plate by food group</b> (W6,
    /// `health.md §5.2`), with one meal counted. Null for a meal nobody is keeping count of.
    /// </summary>
    public bool TakeAMealFrom(Stockpile store, int cost, Villager? eater, out int worth, out Goods best)
    {
        ArgumentNullException.ThrowIfNull(store);

        worth = 0;
        best = Goods.Produce;
        if (cost <= 0 || FoodIn(store) < cost)
        {
            return false;
        }

        int owed = cost;

        // ⭐ The meal rule (D1185, `health.md §5.7`): with an eater named and health read, the group they have had least of this
        // season first; otherwise D523's plate, unchanged.
        List<(Goods Good, int Amount)> plate = eater is not null && VarietyIsAsked ? PlateFor(store, cost, eater) : FoodToTake(store, cost);
        for (int k = 0; k < plate.Count; k++)
        {
            (Goods good, int take) = plate[k];
            if (store.TryTake(good, take))
            {
                if (owed == cost)
                {
                    best = good;
                }

                owed -= take;
                worth += take * GoodsCatalog.NutritionOf(good);
                if (eater is not null && Config.HealthOn)
                {
                    eater.AteThisSeason[FoodGroups.Slot(GoodsCatalog.FoodGroupOf(good))] += take;
                }
            }
        }

        // ⭐ Counted only while health is read: with it off nothing of W6 is kept, so a village plays and hashes as before it.
        if (eater is not null && Config.HealthOn)
        {
            eater.MealsThisSeason++;
        }

        RecordFoodEaten(cost - owed);
        return owed == 0;
    }

    /// <summary>
    /// ⭐ What a meal or a fetch takes out of a pile — <b>a varied diet</b> (Joe, D523; `food-chain.md §3.3`).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>The best food first</b>, all of it that is needed (bread before grain, Joe's §9 call 4). <b>Among
    /// foods worth the same, a share of each in proportion to what the pile holds</b> — a plate is a mix of
    /// what the larder has, and a fetch brings home a mix of what the store has. Rounded by largest
    /// remainder (ties to the bigger pile, then the lower id), so it is exact, integer and deterministic.
    /// </para>
    /// <para>
    /// ⛔⛔ <b>Why not id order, which this was:</b> forage is good 0 and wheat good 9, so a village with forage
    /// never ate a grain of its wheat — the larders held nothing else, the granary's wheat met its limit after
    /// one harvest and the farm stood idle for fifty years (D521 §8.1, 13 of 13 valleys).
    /// </para>
    /// <para>
    /// ⛔ <b>And not "the biggest pile first"</b>, which was built first and measured: forage's limit (2,000)
    /// sits above wheat's (1,000), so the foragers kept forage the bigger pile for ever and the farm still
    /// stalled (1,494 reaped by Year 3 and by Year 6). In proportion, wheat is always eaten at its share, so
    /// a farm is never stood down by wheat nobody eats — which is what keeps a 5,000–10,000 mill unlock
    /// reachable (Joe: <i>"1000 wheat should be reapable within one season. that is much too fast"</i>).
    /// </para>
    /// <para>
    /// Built per call over the edible goods — it reads the pile as it is now, so there is no index to keep
    /// (CLAUDE.md's rule is about derivable state, and it is not a zero-allocation rule).
    /// </para>
    /// </remarks>
    public List<(Goods Good, int Amount)> FoodToTake(Stockpile from, int upTo) => FoodToTake(from, upTo, FoodGroup.None);

    /// <summary>
    /// <see cref="FoodToTake(Stockpile, int)"/> within one food group (D1185, `health.md §5.7`): the most filling of the group first,
    /// D523's share between foods of one worth. <see cref="FoodGroup.None"/> is every food.
    /// </summary>
    public List<(Goods Good, int Amount)> FoodToTake(Stockpile from, int upTo, FoodGroup only)
    {
        ArgumentNullException.ThrowIfNull(from);

        var taken = new List<(Goods Good, int Amount)>();
        IReadOnlyList<Goods> edible = GoodsCatalog.EdibleGoods;
        int owed = upTo;
        int i = 0;
        while (i < edible.Count && owed > 0)
        {
            // One worth at a time, best first — `EdibleGoods` is ordered that way.
            int worth = GoodsCatalog.NutritionOf(edible[i]);
            int end = i;
            long held = 0;
            while (end < edible.Count && GoodsCatalog.NutritionOf(edible[end]) == worth)
            {
                held += Counted(edible[end]);
                end++;
            }

            if (held > 0)
            {
                int take = held < owed ? (int)held : owed;
                int count = end - i;
                var shares = new int[count];
                var remainders = new long[count];
                int given = 0;
                for (int k = 0; k < count; k++)
                {
                    long exact = (long)take * Counted(edible[i + k]);
                    shares[k] = (int)(exact / held);
                    remainders[k] = exact % held;
                    given += shares[k];
                }

                // The units the floors left over go to the largest remainders — each at most one more, which
                // never takes a pile past what it holds.
                while (given < take)
                {
                    int best = -1;
                    for (int k = 0; k < count; k++)
                    {
                        if (remainders[k] > 0 && (best < 0
                            || remainders[k] > remainders[best]
                            || (remainders[k] == remainders[best] && Counted(edible[i + k]) > Counted(edible[i + best]))))
                        {
                            best = k;
                        }
                    }

                    shares[best]++;
                    remainders[best] = 0;
                    given++;
                }

                for (int k = 0; k < count; k++)
                {
                    if (shares[k] > 0)
                    {
                        taken.Add((edible[i + k], shares[k]));
                    }
                }

                owed -= take;
            }

            i = end;
        }

        return taken;

        // Outside the group a food counts as none, so it is never taken (D1185).
        int Counted(Goods good) => only == FoodGroup.None || GoodsCatalog.FoodGroupOf(good) == only ? from[good] : 0;
    }

    /// <summary>
    /// What the card says about a full belly (Joe, `food-chain.md §9` call 5) — or null when this
    /// villager's last meal holds nothing off.
    /// </summary>
    public string? FullNote(Villager villager)
    {
        ArgumentNullException.ThrowIfNull(villager);
        // ⭐ Full of song first (`minstrels-and-bonfire.md §6.2`): it is why nobody is eating.
        if (NobodyNeedsToEat && villager.Alive)
        {
            int left = Math.Max(1, (int)((Minstrel!.NotHungryUntil - Tick + (ulong)Config.TicksPerDay - 1UL) / (ulong)Config.TicksPerDay));
            return $"Full of {Config.MinstrelName}'s songs — no need to eat for another {left} {(left == 1 ? "day" : "days")}.";
        }

        if (villager.FullFor <= 0)
        {
            return null;
        }

        int perDay = Config.TicksPerDay < 1 ? 1 : Config.TicksPerDay;
        int days = (villager.FullFor + (perDay / 2)) / perDay;
        days = days < 1 ? 1 : days;
        return $"Full from a meal of {GoodsCatalog.NameOf(villager.FullFrom)} — not hungry for another "
            + $"{days} {(days == 1 ? "day" : "days")}.";
    }

    /// <summary>Whether a store would ever take anything anybody can eat.</summary>
    /// <remarks>
    /// <b>⭐ THE "IS THIS A FOOD STORE?" QUESTION, ASKED OF THE CATALOGUE.</b> It used to be
    /// `CanEverHold(Goods.Produce)` in three places — correct while food was one good, and wrong the
    /// moment a fishery fills a granary with fish. `goods-catalog.md §2.2` named this exact seam:
    /// *"every reader of 'how much food has the village got' has to ask a capability question
    /// instead of naming a good."*
    /// </remarks>
    public bool CanEverHoldFood(StoreBuilding store)
    {
        ArgumentNullException.ThrowIfNull(store);

        IReadOnlyList<Goods> edible = GoodsCatalog.EdibleGoods;
        for (int i = 0; i < edible.Count; i++)
        {
            if (store.CanEverHold(edible[i]))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Whether a store would take anything edible <em>right now</em>.</summary>
    /// <remarks>
    /// The narrower sibling of <see cref="CanEverHoldFood"/>: this one respects the player's
    /// filter and whether the store is being emptied, so it answers *"is there anywhere to put
    /// this catch?"* rather than *"is this the kind of building food lives in?"*.
    /// </remarks>
    public bool AcceptsFood(StoreBuilding store)
    {
        ArgumentNullException.ThrowIfNull(store);

        IReadOnlyList<Goods> edible = GoodsCatalog.EdibleGoods;
        for (int i = 0; i < edible.Count; i++)
        {
            if (store.Accepts(edible[i]))
            {
                return true;
            }
        }

        return false;
    }
}
