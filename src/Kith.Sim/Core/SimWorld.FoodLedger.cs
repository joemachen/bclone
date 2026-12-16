using Kith.Sim.Logging;
using Kith.Sim.World;

namespace Kith.Sim.Core;

public sealed partial class SimWorld
{
    // ---------------------------------------------------------------
    //  The food ledger (D387, `specs/storage-and-distribution.md §12.4`)
    // ---------------------------------------------------------------
    //
    // ⭐⭐ THE BIRTH GATE READS THE HARVEST, NOT THE GRANARY. §12.3 said it in July: *the granary
    // is a stock and the gate wants a rate — a proportional birth gate is the real answer.* The
    // stock gate (D153/D385) opens whenever the granary holds what everyone alive would want, and
    // a full granary says nothing about whether the huts can feed one more; an unattended village
    // bred to the granary's ceiling of twenty-six on two forager seats that feed fourteen, and
    // starved, every time the dice fell that way (D385 recovered; D386's plots did not). The
    // ledger is what the village actually brought in — every gather, catch, kill and reaped
    // tile, the year it happened — and a couple has a child only if last year's harvest fed
    // everyone alive with one more mouth to spare. ⛔ Hashed, all three: they decide births.

    /// <summary>Food produced since the year began — every gather, catch, kill and reaped tile.</summary>
    public int FoodProducedThisYear { get; private set; }

    /// <summary>What the last full year brought in.</summary>
    public int FoodProducedLastYear { get; private set; }

    /// <summary>How many full years the ledger has closed. Zero means there is no harvest to judge by yet.</summary>
    public int FoodLedgerYears { get; private set; }

    /// <summary>Food eaten since the year began — every meal, from a larder, a shelf or somebody's arms.</summary>
    /// <remarks>
    /// ⭐⭐ THE HARVEST IS JUDGED AGAINST WHAT WAS EATEN, NOT WHAT WOULD BE. The first draft
    /// compared the ledger to the meals everyone alive <em>would</em> eat in a year, and the
    /// shipped village — shelves full, foragers idle, bringing in exactly what was eaten —
    /// read as short by a tenth every year, bred nothing for thirty, and aged out for want of a
    /// generation: people eat when they are hungry, not on the calendar the sum assumes. What
    /// came in against what went down is the one pair that says whether the village lived
    /// within its harvest, and at a full shelf the two are equal, which is what a full shelf
    /// means. ⚠️ Three other readings were built and measured first — a year the shelves stood
    /// full at a season's turn (they refill every summer through a growing deficit), the
    /// hands' idle ticks credited as harvest (a thinning ring does not scale), and the shelf
    /// level year on year (it bounces round full and the gate with it) — and every one of them
    /// let the fixture breed to twenty and starve.
    /// </remarks>
    public int FoodEatenThisYear { get; private set; }

    /// <summary>What was eaten over the last full year.</summary>
    public int FoodEatenLastYear { get; private set; }

    /// <summary>A producer put food into the world (D387). Called where the food comes into being, never where it is put down.</summary>
    internal void RecordFoodProduced(Goods goods, int amount)
    {
        if (amount > 0)
        {
            FoodProducedThisYear += amount;
            FoodEverProduced += amount;
            _foodEverProducedOf[goods] = FoodEverProducedOf(goods) + amount;
            NoteFirstBroughtIn(goods);
            TheSmokehouseIsLearnedIfDue(goods); // 7G (`kitchen.md §5.5`): learned by the meat and fish brought in
        }
    }

    /// <summary>Somebody ate (D387). Called from the one place a meal is taken.</summary>
    internal void RecordFoodEaten(int amount)
    {
        if (amount > 0)
        {
            FoodEatenThisYear += amount;
            FoodEverEaten += amount;
        }
    }

    /// <summary>Every unit of food any source ever produced, and every unit ever eaten (D397).</summary>
    /// <remarks>
    /// <para>
    /// ⭐ <b>The two ends of the food journey, for the conservation guard</b> — Joe: *"double
    /// check the journey for all food from all sources … through the delivery to the granary /
    /// market then to the villager's homes and then being consumed."* Produced − eaten − held
    /// anywhere (<see cref="FoodHeldAnywhere"/>) must read zero on every tick, or a unit has gone
    /// somewhere the village cannot name. The founding cart's food was never produced, so the
    /// guard reads what is held at tick zero as its baseline.
    /// </para>
    /// <para>
    /// Statistics, not state — the shape of <see cref="LogsEverFelled"/>: nothing in the sim
    /// reads them, so they are not hashed.
    /// </para>
    /// </remarks>
    public int FoodEverProduced { get; private set; }

    /// <summary>
    /// Food that came up the valley with a band of nomads (D572) — neither produced nor eaten here, so the ledger's
    /// third door: produced + brought in − eaten = held. Saved; not hashed, like its siblings.
    /// </summary>
    public int FoodEverBroughtIn { get; internal set; }

    /// <summary>What each edible good's sources ever produced — the same counter, by good (D397).</summary>
    public int FoodEverProducedOf(Goods goods) =>
        _foodEverProducedOf.TryGetValue(goods, out int amount) ? amount : 0;

    public int FoodEverEaten { get; private set; }

    /// <summary>
    /// Every unit of food anywhere in the valley — every stockpile (shelves, larders, huts),
    /// every villager's hands, and every heap on the ground (D397).
    /// </summary>
    /// <remarks>
    /// ⚠️ Not <see cref="FoodTheVillageHolds"/>, which is the number the RULES read (shelves that
    /// accept food, and huts) and deliberately leaves out larders, a closed store's shelves, hands
    /// and the ground. This is the accountant's number, for the conservation guard alone.
    /// </remarks>
    public int FoodHeldAnywhere()
    {
        int total = 0;
        foreach (Stockpile store in AllStores())
        {
            total += FoodIn(store);
        }

        for (int i = 0; i < Villagers.Count; i++)
        {
            total += FoodIn(Villagers[i].Carried);
        }

        IReadOnlyList<Goods> edible = GoodsCatalog.EdibleGoods;
        for (int i = 0; i < GroundStacks.Count; i++)
        {
            for (int g = 0; g < edible.Count; g++)
            {
                if (GroundStacks[i].Goods == edible[g])
                {
                    total += GroundStacks[i].Amount;
                }
            }
        }

        return total;
    }

    /// <summary>The year turned: last year's harvest is what this year's births are judged by (D387).</summary>
    internal void CloseTheFoodYear()
    {
        FoodProducedLastYear = FoodProducedThisYear;
        FoodEatenLastYear = FoodEatenThisYear;
        FoodProducedThisYear = 0;
        FoodEatenThisYear = 0;
        FoodLedgerYears++;

        if (!TheHarvestFeedsOneMore() && Population > 0)
        {
            Narrate(
                $"Last year the village brought in {FoodProducedLastYear.Grouped()} food and ate "
                + $"{FoodEatenLastYear.Grouped()} — no room at the table for another child until "
                + $"the harvest catches up. {Clock.SeasonAndYear()}.", LogCategory.Season);
        }
    }

    /// <summary>
    /// Whether the village lived within its harvest last year (D387) — what came in was at least
    /// what was eaten — and so may have one more mouth. True until a first full year has been
    /// recorded, because there is nothing to judge by.
    /// </summary>
    /// <remarks>
    /// <b>No margin, on purpose.</b> At a full shelf the two are equal, and a margin of even a
    /// child's share held the gate shut through whole generations. A village at its harvest's
    /// edge bears a child in a year the ledger says it can, eats a little more the next, and
    /// the ledger says it cannot — that is the damped hover at capacity D155 called pressure,
    /// against the twenty-two-to-five crash the level gate alone allowed.
    /// </remarks>
    public bool TheHarvestFeedsOneMore() =>
        FoodLedgerYears == 0
        || FoodProducedLastYear >= FoodEatenLastYear;
}
