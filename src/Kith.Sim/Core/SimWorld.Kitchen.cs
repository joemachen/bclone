using Kith.Sim.Logging;
using Kith.Sim.World;

namespace Kith.Sim.Core;

/// <summary>
/// ⭐ 7G — the kitchen (`specs/kitchen.md`; every call decided under Joe's overnight word, his to overrule): what bread gave grain,
/// for every food group — <b>more from the same</b>. Milk from the cattle and goats a barn keeps goes to a <b>creamery</b> for cheese;
/// meat and fish to a <b>smokehouse</b>, which burns firewood; and a tavern keeper puts a <b>pot</b> on, a hot meal for a hungry
/// visitor that is a share of every food group in it. ⛔ <b>Never keeping for winter</b>: nothing rots here (D37, D208). Cheese and
/// smoked food are worth twice a plain unit, as bread is — the whole of their point.
/// </summary>
public sealed partial class SimWorld
{
    /// <summary>
    /// ⭐ Whether the village has learned the creamery (§0 call 6) — set on a spring's first day when a standing barn keeps a kind that
    /// gives milk, with a herdsman seated. Read by <see cref="WhyNotYet"/> and the <c>creamery</c> node in Lore.
    /// </summary>
    /// <remarks>⛔ State, hashed sparsely (a tag byte when true) — <see cref="OrchardLearned"/>'s shape. Saved as <c>creamery_learned</c>.</remarks>
    public bool CreameryLearned { get; internal set; }

    /// <summary>
    /// ⭐ Whether the village has learned the smokehouse (§0 call 6) — set where <see cref="SmokeableEver"/> crosses
    /// <c>smokehouse_unlock_food</c>. State, hashed sparsely; saved as <c>smokehouse_learned</c>.
    /// </summary>
    public bool SmokehouseLearned { get; internal set; }

    /// <summary>
    /// ⭐ Whether a tavern keeper puts a pot on (§0 call 7) — set at the village's first cheese or first smoked food: the kitchen's own
    /// moment. Until then a tavern pours and nothing more. State, hashed sparsely; saved as <c>hot_meal_learned</c>.
    /// </summary>
    public bool HotMealLearned { get; internal set; }

    /// <summary>
    /// Whether the pot's alert waits for a tavern (D1395): the first cheese or smoked food came out while none stood, and only the log
    /// said so. Set in <see cref="TheKitchenMade"/>, taken off where a tavern is finished (<see cref="ThePotIsToldAtItsTavern"/>).
    /// </summary>
    /// <remarks>
    /// Saved as <c>hot_meal_alert_is_owed</c>, never hashed: it says what the player has still to be told, and nothing in the village turns
    /// on it. A save from before it has none, and its village was told already.
    /// </remarks>
    internal bool HotMealAlertIsOwed { get; private set; }

    /// <summary>
    /// ⭐ Every unit of the goods a smokehouse smokes from that the village ever brought in — its meats and its fish (§0 call 6) — the
    /// smokehouse's own count. A statistic, as <see cref="ForagedEver"/> is: the latch is what is hashed.
    /// </summary>
    public int SmokeableEver
    {
        get
        {
            IReadOnlyList<Goods> from = SmokedFromGoods;
            int all = 0;
            for (int k = 0; k < from.Count; k++)
            {
                all += FoodEverProducedOf(from[k]);
            }

            return all;
        }
    }

    /// <summary>Every good some row is smoked from, in id order — read off the catalogue once, which never changes in a game.</summary>
    private IReadOnlyList<Goods> SmokedFromGoods => _smokedFromGoods ??= SmokedFromIn();

    private IReadOnlyList<Goods>? _smokedFromGoods;

    private List<Goods> SmokedFromIn()
    {
        var from = new SortedSet<Goods>();
        for (int id = 0; id < GoodsCatalog.Count; id++)
        {
            if (GoodsCatalog[id] is GoodRow row)
            {
                from.UnionWith(row.SmokedFrom);
            }
        }

        return from.ToList();
    }

    /// <summary>Whether a good is a milk — laid by a kind a barn keeps, and not food (§0 call 1): only a creamery's batch turns it into one.</summary>
    public bool IsAMilk(Goods goods)
    {
        for (int i = 0; i < Config.Animals.Count; i++)
        {
            if (Config.Animals[i].Lays == goods)
            {
                return !GoodsCatalog.Edible(goods);
            }
        }

        return false;
    }

    /// <summary><see cref="IsAMilk"/> asked of a config — at the founding, before the catalogues stand (the orchard's way).</summary>
    private static bool IsAMilkIn(Config.SimConfig config, Goods goods)
    {
        for (int i = 0; i < config.Animals.Count; i++)
        {
            if (config.Animals[i].Lays == goods)
            {
                return !config.GoodsCatalog.Any(row => row.Id == (int)goods && row.Category == GoodCategory.Food);
            }
        }

        return false;
    }

    /// <summary>
    /// ⭐ Whether a good waits on the creamery (§7): a milk, or what a batch makes of one (cheese). Asked of a config, at the founding.
    /// </summary>
    private static bool WaitsOnTheCreameryIn(Config.SimConfig config, Goods goods)
    {
        if (IsAMilkIn(config, goods))
        {
            return true;
        }

        for (int i = 0; i < config.BatchRows.Count; i++)
        {
            if (config.BatchRows[i].Output == goods && IsAMilkIn(config, config.BatchRows[i].Input))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Whether a good waits on the smokehouse (§7): a good smoked from another.</summary>
    private static bool WaitsOnTheSmokehouseIn(Config.SimConfig config, Goods goods) =>
        config.GoodsCatalog.Any(row => row.Id == (int)goods && row.SmokedFrom.Count > 0);

    /// <summary>Whether a good is the kitchen's (§7) — the creamery's or the smokehouse's: its starting limit is held back from the founding.</summary>
    internal static bool WaitsOnTheKitchenIn(Config.SimConfig config, Goods goods) =>
        WaitsOnTheCreameryIn(config, goods) || WaitsOnTheSmokehouseIn(config, goods);

    /// <summary><see cref="WaitsOnTheCreameryIn"/> asked of this world's catalogues — a milk, or what a batch makes of one.</summary>
    private bool WaitsOnTheCreamery(Goods goods)
    {
        if (IsAMilk(goods))
        {
            return true;
        }

        for (int r = 0; r < Batches.Rows.Count; r++)
        {
            if (Batches.Rows[r].Output == goods && IsAMilk(Batches.Rows[r].Input))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Whether a good is smoked from another — the smokehouse's.</summary>
    private bool WaitsOnTheSmokehouse(Goods goods) =>
        (int)goods >= 0 && (int)goods < GoodsCatalog.Count && GoodsCatalog[goods].SmokedFrom.Count > 0;

    /// <summary>The kitchen's starting limits that wait on one of its latches — set the day it is learned, never over the player's own.</summary>
    private void SetTheKitchensStartingLimits(Func<Goods, bool> waits)
    {
        for (int id = 0; id < GoodsCatalog.Count; id++)
        {
            if (waits((Goods)id)
                && StockLimits.For((Goods)id) is null
                && GoodsCatalog[id] is GoodRow row
                && Config.StartingStockLimits.TryGetValue(row.Name, out int limit))
            {
                StockLimits.Set((Goods)id, limit);
            }
        }
    }

    // ---------------------------------------------------------------
    //  The two finds (§5.5)
    // ---------------------------------------------------------------

    /// <summary>
    /// Spring's first day (<c>CropSystem</c>): the creamery learned if a standing barn keeps a kind that gives milk, with head in it and a
    /// herdsman seated — the herd kept through a winter, and somebody there to milk it.
    /// </summary>
    internal void TheCreameryIsLearnedIfDue()
    {
        if (CreameryLearned)
        {
            return;
        }

        for (int i = 0; i < Workplaces.Count; i++)
        {
            Workplace barn = Workplaces[i];
            if (barn.Kind != JobKind.Herdsman || barn.IsSite || barn.HerdHead <= 0 || barn.WorkerIds.Count == 0
                || AnimalOf(barn) is not { Lays: Goods laid } animal || !IsAMilk(laid))
            {
                continue;
            }

            CreameryLearned = true;
            SetTheKitchensStartingLimits(WaitsOnTheCreamery);
            LearnedByDoing(
                "Milk set for cheese",
                $"The {animal.Plural} at {barn.Name} came through the winter, and somebody there thought to set their milk for cheese. "
                + "The village can build a creamery now: while one stands, the herders milk in spring and summer, and its dairy hands "
                + $"make the milk into cheese — worth twice as much as plain food, and in the meat group. {Clock.SeasonAndYear()}.");
            return;
        }
    }

    /// <summary>
    /// A meat or a fish has come in (<see cref="RecordFoodProduced"/>): the smokehouse learned where the count crosses
    /// <c>smokehouse_unlock_food</c> — once in a village's life.
    /// </summary>
    private void TheSmokehouseIsLearnedIfDue(Goods goods)
    {
        if (SmokehouseLearned || !SmokedFromGoods.Contains(goods) || SmokeableEver < Config.SmokehouseUnlockFood)
        {
            return;
        }

        SmokehouseLearned = true;
        SetTheKitchensStartingLimits(WaitsOnTheSmokehouse);
        LearnedByDoing(
            "Hung over a slow fire",
            $"The village has brought in {Config.SmokehouseUnlockFood.Grouped()} meat and fish, and somebody has hung some over a slow "
            + "fire. It can build a smokehouse now: its smokers smoke the fish, or a meat the card is set to, and burn firewood doing it — "
            + $"smoked, a unit is worth twice as much. {Clock.SeasonAndYear()}.");
    }

    /// <summary>Why a creamery cannot be marked yet (§5.5).</summary>
    private static string WhyNoCreameryYet() =>
        "Nobody here makes cheese yet — keep cattle or goats in a barn with a herder into a spring, and somebody will think to.";

    /// <summary>Why a smokehouse cannot be marked yet (§5.5), with the count and the knob.</summary>
    private string WhyNoSmokehouseYet() =>
        $"Nobody here smokes meat or fish yet — the village has brought in {SmokeableEver.Grouped()} of the "
        + $"{Config.SmokehouseUnlockFood.Grouped()} meat and fish it takes to learn.";

    /// <summary>
    /// ⭐ Whether a laid good may be laid today (§5.1): a food always; a milk only while a creamery stands to take it — nobody milks for
    /// milk nobody can use, and none is ever thrown away.
    /// </summary>
    internal bool SomebodyTakesTheLaid(Goods laid)
    {
        if (!IsAMilk(laid))
        {
            return true;
        }

        for (int r = 0; r < Batches.Rows.Count; r++)
        {
            if (Batches.Rows[r].Input != laid)
            {
                continue;
            }

            for (int i = 0; i < Workplaces.Count; i++)
            {
                if (Workplaces[i] is { IsSite: false, Closed: false } hut && hut.Kind == Batches.Rows[r].Trade)
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>A batch row that takes a milk: the building it works at, for <see cref="KnowsOf(Goods)"/> — or null.</summary>
    private BuildingKind? WhereTheMilkGoes(Goods milk)
    {
        for (int r = 0; r < Batches.Rows.Count; r++)
        {
            if (Batches.Rows[r].Input == milk && JobsCatalog.WorksAt(Batches.Rows[r].Trade) is BuildingKind at)
            {
                return at;
            }
        }

        return null;
    }

    // ---------------------------------------------------------------
    //  The smokehouse's pick (§5.3) — the brewery's shape
    // ---------------------------------------------------------------

    /// <summary>Whether a batch row smokes — its own output is a smoked good (the smokehouse's smoked fish, or a modder's).</summary>
    private bool IsSmoking(BatchRow row) =>
        !row.FromTheProduct && (int)row.Output >= 0 && (int)row.Output < GoodsCatalog.Count && GoodsCatalog[row.Output].SmokedFrom.Count > 0;

    /// <summary>The smoked good made from <paramref name="raw"/> — the first row smoked from it, in id order — or null.</summary>
    private Goods? SmokedGoodOf(Goods raw)
    {
        for (int id = 0; id < GoodsCatalog.Count; id++)
        {
            if (GoodsCatalog[id] is GoodRow row && row.SmokedFrom.Contains(raw))
            {
                return (Goods)id;
            }
        }

        return null;
    }

    /// <summary>
    /// One smoking of <paramref name="raw"/> on a smoking row — the row's pace, its batch and its firing, the raw good in and its smoked
    /// good out. Null for a row that does not smoke, a good nothing is smoked from, and one the village does not know of yet.
    /// </summary>
    private Batch? SmokeBatch(BatchRow row, Goods raw)
    {
        if (!IsSmoking(row) || SmokedGoodOf(raw) is not Goods smoked || !KnowsOf(raw))
        {
            return null;
        }

        return new Batch(
            row.Trade, raw, row.InputPerBatch, smoked, row.OutputPerBatch,
            row.Firing, row.Ticks, row.PerStint, row.Verb, Worded(row.OneOf, smoked));
    }

    /// <summary>
    /// What a smokehouse can be set to smoke on its card — its row's own (fish) first, then every other good smoked from that the
    /// village knows of, in id order. Empty for a workplace that smokes nothing.
    /// </summary>
    public IReadOnlyList<Goods> GoodsSmokedAt(Workplace smokehouse)
    {
        ArgumentNullException.ThrowIfNull(smokehouse);
        if (Batches.For(smokehouse.Kind) is not BatchRow row || !IsSmoking(row))
        {
            return Array.Empty<Goods>();
        }

        var goods = new List<Goods> { row.Input };
        IReadOnlyList<Goods> all = SmokedFromGoods;
        for (int i = 0; i < all.Count; i++)
        {
            if (all[i] != row.Input && SmokeBatch(row, all[i]) is not null)
            {
                goods.Add(all[i]);
            }
        }

        return goods;
    }

    /// <summary>What a smokehouse is set to smoke — its pick, or its row's own (fish). Null for a workplace that smokes nothing.</summary>
    public Goods? SmokedAt(Workplace smokehouse)
    {
        ArgumentNullException.ThrowIfNull(smokehouse);
        return Batches.For(smokehouse.Kind) is BatchRow row && IsSmoking(row) ? smokehouse.Smokes ?? row.Input : null;
    }

    /// <summary>
    /// Set what a smokehouse smokes (§5.3, a player input on its card). ⛔ Refused for a workplace that smokes nothing, for a good no
    /// smoked good is made from, and for one the village does not know of yet. Takes effect at the next batch.
    /// </summary>
    public PlacementVerdict SetSmokes(Workplace smokehouse, Goods raw)
    {
        ChangedOutsideTheTick();
        ArgumentNullException.ThrowIfNull(smokehouse);
        if (Batches.For(smokehouse.Kind) is not BatchRow row || !IsSmoking(row))
        {
            return PlacementVerdict.No($"{smokehouse.Name} smokes nothing.");
        }

        if (SmokedGoodOf(raw) is null)
        {
            return PlacementVerdict.No($"{smokehouse.Name} smokes meat and fish, and nothing else.");
        }

        if (raw != row.Input && SmokeBatch(row, raw) is null)
        {
            return PlacementVerdict.No($"{smokehouse.Name} cannot smoke {GoodsCatalog.NameOf(raw)} — the village has had none yet.");
        }

        Goods? set = raw == row.Input ? null : raw;
        if (smokehouse.Smokes != set)
        {
            smokehouse.Smokes = set;
            if (Logs(LogLevel.Info))
            {
                Log(LogLevel.Info, "labour", $"{smokehouse.Name} is set to smoke {GoodsCatalog.NameOf(raw)} — {Clock}.");
            }
        }

        return PlacementVerdict.Fine;
    }

    // ---------------------------------------------------------------
    //  The batches (§5.2) — what came out, and the moment it first did
    // ---------------------------------------------------------------

    /// <summary>
    /// A kitchen batch has come out (<see cref="Batched"/>): the first cheese or smoked food is when a tavern keeper first puts a pot on
    /// (§0 call 7). ⭐ The alert waits for a tavern to stand (D1395, Joe's Millbrook: <i>"'a pot on the tavern' shows up even though i dont
    /// have a tavern built"</i>): with none, the log has a line, and the alert comes the day one is finished.
    /// </summary>
    /// <remarks>The line names a tavern only where the village may build one (D1381).</remarks>
    private void TheKitchenMade(Goods made)
    {
        if (HotMealLearned || !(WaitsOnTheCreamery(made) || WaitsOnTheSmokehouse(made)))
        {
            return;
        }

        HotMealLearned = true;
        string makings = $"With {GoodsCatalog.NameOf(made)} on the shelves, the village has the makings of a hot meal";
        if (!ATavernStands())
        {
            HotMealAlertIsOwed = true;
            Narrate(
                makings + (IsUnlocked(BuildingKind.Tavern) ? ", and a tavern could serve one now. " : ", and nowhere yet to serve one. ")
                + $"{Clock.SeasonAndYear()}.",
                LogCategory.Discovery);
            return;
        }

        RaiseThePotsAlert($"{makings}.");
    }

    /// <summary>A building is finished (<see cref="RaiseFinished"/>): the pot's alert, if it has waited for a tavern and one stands now.</summary>
    private void ThePotIsToldAtItsTavern()
    {
        if (!HotMealAlertIsOwed || !ATavernStands())
        {
            return;
        }

        HotMealAlertIsOwed = false;
        RaiseThePotsAlert("The tavern stands, and the village has the makings of a hot meal.");
    }

    private void RaiseThePotsAlert(string opening) =>
        RaiseMoment(
            "A pot on at the tavern",
            $"{opening} A tavern keeper puts a pot on "
            + "now, from every kind of food in the stores, and somebody who comes in hungry of an evening eats there: a share of every "
            + $"food group in the pot, and worth twice a plain meal. {Clock.SeasonAndYear()}.",
            stops: false);

    /// <summary>Whether a tavern stands, open or shut — not one still going up.</summary>
    private bool ATavernStands()
    {
        for (int i = 0; i < Workplaces.Count; i++)
        {
            if (Workplaces[i] is { Kind: JobKind.TavernKeeper, IsSite: false })
            {
                return true;
            }
        }

        return false;
    }

    // ---------------------------------------------------------------
    //  The tavern's pot (§5.4)
    // ---------------------------------------------------------------

    /// <summary>The most food a tavern's pot holds: <c>tavern_pot_helpings</c> plain meals' worth.</summary>
    public int PotHolds => Config.TavernPotHelpings * Config.FoodPerMeal;

    /// <summary>
    /// Whether a tavern keeper should fetch for the pot: a pot is put on (<see cref="HotMealLearned"/>), the village is not short of
    /// food (a hungry village feeds its homes first), and the pot holds less than <see cref="PotHolds"/>.
    /// </summary>
    public bool PotWantsFood(Workplace tavern)
    {
        ArgumentNullException.ThrowIfNull(tavern);
        return HotMealLearned && FoodIn(tavern.Store) < PotHolds && !LabourQuota.VillageIsShortOfFood(this);
    }

    /// <summary>
    /// The nearest store a keeper may fetch for the pot from — any food — never a market (D358) or a cart. The drink's rule (D713's
    /// shape): unreachable stores skipped, ties to the lower id.
    /// </summary>
    public StoreBuilding? StoreHoldingFoodForThePot(GridPos from)
    {
        StoreBuilding? best = null;
        int bestCost = int.MaxValue;
        for (int i = 0; i < StoreBuildings.Count; i++)
        {
            StoreBuilding store = StoreBuildings[i];
            if (store.Kind is StoreKind.Market or StoreKind.Cart || FoodIn(store.Store) <= 0)
            {
                continue;
            }

            int cost = TravelCost.Cost(from, store.Tile);
            if (cost != TravelCostField.Unreachable && cost < bestCost)
            {
                bestCost = cost;
                best = store;
            }
        }

        return best;
    }

    /// <summary>
    /// ⭐ A keeper's armful for the pot (§5.4): up to <c>hot_meal_share</c> of each food group the store holds, in the groups' order and
    /// within a group the most filling first (D1185's own choice, <see cref="FoodToTake(Stockpile, int, FoodGroup)"/>) — so the pot holds
    /// every group the stores do — no more than an armful, nor than the pot has room for.
    /// </summary>
    internal void FillAnArmfulForThePot(Stockpile from, Stockpile arms, Workplace tavern)
    {
        int room = Math.Min(Config.CarryCapacity, PotHolds - FoodIn(tavern.Store));
        IReadOnlyList<FoodGroup> groups = FoodGroups.All;
        for (int g = 0; g < groups.Count && room > 0; g++)
        {
            List<(Goods Good, int Amount)> take = FoodToTake(from, Math.Min(room, Config.HotMealShare), groups[g]);
            for (int k = 0; k < take.Count; k++)
            {
                if (from.TryTake(take[k].Good, take[k].Amount))
                {
                    arms.Add(take[k].Good, take[k].Amount);
                    room -= take[k].Amount;
                }
            }
        }
    }

    /// <summary>
    /// ⭐ A HOT MEAL AT THE TAVERN (§5.4; §0 call 7): a helping out of the pot — <b>a share of every food group in it</b>, the group the
    /// eater has had least of this season first where the shares do not come out even — onto the eater's plate by group, counted as a
    /// meal and as food eaten, every unit worth <c>hot_meal_nutrition</c> at least. False, touching nothing, when the pot is short.
    /// </summary>
    /// <remarks>
    /// One good on the plate and no recipes (`food-catalog.md §7`): the helping is the pot as it stands, never a dish. The food it is
    /// made of is real food carried in from the stores, so the ledger needs no door of its own (D397): it is held in the tavern until
    /// it is eaten, and recorded eaten here.
    /// </remarks>
    public bool TakeAHotMeal(Workplace tavern, Villager eater, int cost, out int worth, out Goods best)
    {
        ArgumentNullException.ThrowIfNull(tavern);
        ArgumentNullException.ThrowIfNull(eater);
        worth = 0;
        best = Goods.Produce;
        Stockpile pot = tavern.Store;
        if (cost <= 0 || FoodIn(pot) < cost)
        {
            return false;
        }

        // The groups in the pot, the least had first (ties in the groups' own order) — a stable order, so it is deterministic.
        var groups = new List<FoodGroup>();
        for (int g = 0; g < FoodGroups.All.Count; g++)
        {
            if (GroupIn(pot, FoodGroups.All[g]) > 0)
            {
                groups.Add(FoodGroups.All[g]);
            }
        }

        groups = groups.OrderBy(group => eater.AteThisSeason[FoodGroups.Slot(group)]).ToList();

        int owed = cost;
        for (int k = 0; k < groups.Count && owed > 0; k++)
        {
            int left = groups.Count - k;
            int want = Math.Min((owed + left - 1) / left, GroupIn(pot, groups[k]));
            owed -= TakeFromThePot(pot, FoodToTake(pot, want, groups[k]), eater, ref worth, ref best, owed == cost);
        }

        if (owed > 0)
        {
            owed -= TakeFromThePot(pot, FoodToTake(pot, owed), eater, ref worth, ref best, owed == cost);
        }

        if (Config.HealthOn)
        {
            eater.MealsThisSeason++;
        }

        RecordFoodEaten(cost - owed);
        worth = Math.Max(worth, (cost - owed) * Config.HotMealNutrition);
        return owed == 0;
    }

    private int TakeFromThePot(Stockpile pot, List<(Goods Good, int Amount)> plate, Villager eater, ref int worth, ref Goods best, bool first)
    {
        int taken = 0;
        for (int i = 0; i < plate.Count; i++)
        {
            (Goods good, int take) = plate[i];
            if (!pot.TryTake(good, take))
            {
                continue;
            }

            if (first && taken == 0)
            {
                best = good;
            }

            taken += take;
            worth += take * GoodsCatalog.NutritionOf(good);
            if (Config.HealthOn)
            {
                eater.AteThisSeason[FoodGroups.Slot(GoodsCatalog.FoodGroupOf(good))] += take;
            }
        }

        return taken;
    }

    /// <summary>
    /// The pot's line on the tavern's card (§5.4) — how many helpings it holds and of how many food groups, or why it is empty; null
    /// while no pot is put on.
    /// </summary>
    public string? SayThePot(Workplace tavern)
    {
        ArgumentNullException.ThrowIfNull(tavern);
        if (!HotMealLearned)
        {
            return null;
        }

        int food = FoodIn(tavern.Store);
        int helpings = food / Math.Max(1, Config.FoodPerMeal);
        if (helpings == 0)
        {
            return LabourQuota.VillageIsShortOfFood(this)
                ? "The pot is empty — the village is short of food, and its homes come first."
                : "The pot is empty until the keeper carries food in.";
        }

        int groups = 0;
        for (int g = 0; g < FoodGroups.All.Count; g++)
        {
            groups += GroupIn(tavern.Store, FoodGroups.All[g]) > 0 ? 1 : 0;
        }

        return $"A pot on — {helpings} hot {(helpings == 1 ? "meal" : "meals")}, of {groups} food {(groups == 1 ? "group" : "groups")}, "
            + $"for anyone who comes in hungry.";
    }
}
