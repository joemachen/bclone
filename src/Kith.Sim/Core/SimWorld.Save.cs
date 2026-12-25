using System.Text.Json.Nodes;
using Kith.Sim.Config;
using Kith.Sim.Determinism;
using Kith.Sim.Logging;
using Kith.Sim.Persistence;
using Kith.Sim.World;

namespace Kith.Sim.Core;

public sealed partial class SimWorld
{
    // ---------------------------------------------------------------
    //  Save and load (`specs/save-load.md`, D507)
    // ---------------------------------------------------------------
    //
    // ⭐⭐ THE HASH IS NOT THE SAVE. `StateHash` is a fingerprint and was always allowed to skip what never
    // changes the future — and some of what it skips DOES (§5.2): a half-built site, last spring's path
    // prices, the next workplace id, the narration latches a loaded village would otherwise say twice.
    // So this is every field of the village, and `SaveLoadTests`' field guard holds it to that: a field
    // in no list fails, by name, the day it is added.
    //
    // ⛔ Not saved, and why (each is in the field guard's list): the catalogues and the config (rebuilt
    // from today's data, §4); every D335 index (`_onTheGround`, the `_standing*` arrays, the free-ground
    // sweep, the plot memo) and every generation counter, rebuilt on the first ask; `_trialWalls` /
    // `_trialHome`, which exist only inside one site-chooser call; `AlwaysSweepTheWholeValley`, a test's knob.

    /// <summary>The whole village, as the JSON a save holds under <c>"world"</c> (§6).</summary>
    internal JsonObject CaptureTheVillage()
    {
        static JsonArray All<T>(IEnumerable<T> items, Func<T, JsonNode> save)
        {
            var array = new JsonArray();
            foreach (T item in items)
            {
                array.Add(save(item));
            }

            return array;
        }

        var knowledge = new JsonArray();
        for (int i = 0; i < KnowledgeStates.Length; i++)
        {
            knowledge.Add(new JsonObject
            {
                ["state"] = SaveWriter.Enum(KnowledgeStates[i]),
                ["last_knower"] = LastKnowerIds[i],
            });
        }

        // Each food the village has ever produced, as [good, amount] in id order — the keys it holds, no more.
        var foodOf = new JsonArray();
        for (int id = 0; id < GoodsCatalog.Count; id++)
        {
            if (_foodEverProducedOf.TryGetValue((Goods)id, out int amount))
            {
                foodOf.Add(SaveWriter.Ints(new[] { id, amount }));
            }
        }

        var atRisk = new List<(int Villager, int Skill)>(_saidKnowledgeIsAtRisk);
        atRisk.Sort();
        var waiting = new List<int>(_saidSiteIsWaiting);
        waiting.Sort();

        return new JsonObject
        {
            ["seed"] = SaveWriter.Hex(Seed),
            ["tick"] = SaveWriter.Hex(Tick),
            ["rng"] = new JsonObject { ["state"] = SaveWriter.Hex(Rng.State), ["inc"] = SaveWriter.Hex(Rng.Inc) },
            ["map"] = Map.ToSave(),
            ["paths"] = Paths.ToSave(),
            ["travel_cost"] = TravelCost.ToSave(),
            ["zones"] = Zones.ToSave(),
            ["stock_limits"] = StockLimits.ToSave(),
            ["job_limits"] = JobLimits.ToSave(),
            ["shares_out_work"] = VillageSharesOutWork,
            ["villagers"] = All(Villagers, v => v.ToSave()),
            ["households"] = All(Households, h => h.ToSave()),
            ["workplaces"] = All(Workplaces, w => w.ToSave()),
            ["stores"] = All(StoreBuildings, s => s.ToSave()),
            ["store_kinds_follow_their_row"] = true, // D1337: absent, the save is from before the rule and its stores are filled once
            ["libraries"] = All(Libraries, l => l.ToSave()),
            ["town_hall"] = TownHall?.ToSave(),
            ["wells"] = All(Wells, w => w.ToSave()),
            ["monuments"] = Monuments.Count > 0 ? All(Monuments, m => m.ToSave()) : null,
            ["pens"] = Pens.Count > 0 ? All(Pens, p => p.ToSave()) : null, // ⭐ `holding-pen.md §6`: only once one stands
            ["next_pen_id"] = NextPenId > 1 ? NextPenId : null,
            ["droves"] = Droves.Count > 0 ? All(Droves, d => d.ToSave()) : null, // ⭐ §5.8, W10: a drove is saved mid-walk
            ["next_drove_id"] = NextDroveId > 1 ? NextDroveId : null,
            ["bridges"] = All(Bridges, b => b.ToSave()),
            ["ground_stacks"] = All(GroundStacks, g => g.ToSave()),
            ["carcasses"] = Carcasses.Count > 0 ? All(Carcasses, c => c.ToSave()) : null,
            ["carcasses_left_this_season"] = CarcassesLeftThisSeason > 0 ? CarcassesLeftThisSeason : null,
            ["harvests_ripened"] = HarvestsRipened > 0 ? HarvestsRipened : null,
            ["next_dry_year"] = NextDryYear > 0 ? NextDryYear : null,
            ["dry_year_told_for"] = DryYearToldFor > 0 ? DryYearToldFor : null,
            ["withered_tiles"] = WitheredTiles.Count > 0 ? All(WitheredTiles, t => (JsonNode)new JsonArray(t.X, t.Y)) : null,
            ["next_blight_year"] = NextBlightYear > 0 ? NextBlightYear : null,
            ["blight_told_for"] = BlightToldFor > 0 ? BlightToldFor : null,
            ["blight_crop"] = BlightCrop > 0 ? BlightCrop : null,
            ["blighted_tiles"] = BlightedTiles.Count > 0 ? All(BlightedTiles, t => (JsonNode)new JsonArray(t.X, t.Y)) : null,
            ["fire_done_for"] = FireDoneFor > 0 ? FireDoneFor : null,
            ["fire_marks"] = FireMarks.Count > 0
                ? All(FireMarks, m => (JsonNode)new JsonArray(m.Site.X, m.Site.Y, (long)m.AtTick, m.Scorched))
                : null,
            ["taken_in"] = TakenIn.Count > 0 ? All(TakenIn.ToList(), t => (JsonNode)new JsonArray(t.Key, t.Value)) : null,
            ["buildings_waiting"] = All(_waitingOnTheGround, p => new JsonObject
            {
                ["at"] = SaveWriter.Point(p.Position),
                ["kind"] = SaveWriter.Enum(p.Kind),
                ["facing"] = SaveWriter.Angle(p.Facing),
            }),
            ["moments"] = All(Moments, m => m.ToSave()),
            ["knowledge"] = knowledge,
            ["first_granary_tick"] = SaveWriter.Hex(FirstGranaryTick),
            ["first_illness_tick"] = FirstIllnessTick is ulong ill ? SaveWriter.Hex(ill) : null,
            ["first_outbreak_tick"] = FirstOutbreakTick is ulong outbreak ? SaveWriter.Hex(outbreak) : null,
            ["first_fever_tick"] = FirstFeverTick is ulong fever ? SaveWriter.Hex(fever) : null,
            ["founders_healer"] = FoundersHealerId != 0 ? FoundersHealerId : null,
            ["founders_chest_kept"] = FoundersChestKept != 0 ? FoundersChestKept : null,
            ["founders_chest_household"] = FoundersChestHousehold != 0 ? FoundersChestHousehold : null,
            ["food_produced_this_year"] = FoodProducedThisYear,
            ["food_produced_last_year"] = FoodProducedLastYear,
            ["food_ledger_years"] = FoodLedgerYears,
            ["food_eaten_this_year"] = FoodEatenThisYear,
            ["food_eaten_last_year"] = FoodEatenLastYear,
            ["food_ever_produced"] = FoodEverProduced,
            ["food_ever_brought_in"] = FoodEverBroughtIn,
            ["food_ever_produced_of"] = foodOf,
            ["food_ever_eaten"] = FoodEverEaten,
            ["a_free_library_is_owed"] = AFreeLibraryIsOwed,
            ["a_free_smithy_is_owed"] = AFreeSmithyIsOwed,
            ["great_library_learned"] = GreatLibraryLearned ? true : null,
            ["a_free_great_library_is_owed"] = AFreeGreatLibraryIsOwed ? true : null,
            ["fountain_ticks"] = FountainTicks != 0 ? FountainTicks : null,
            ["fountain_learned"] = FountainLearned ? true : null,
            ["a_free_fountain_is_owed"] = AFreeFountainIsOwed ? true : null,
            ["shining_rock_ticks"] = ShiningRockTicks != 0 ? ShiningRockTicks : null,
            ["shining_rock_found"] = ShiningRockFound ? true : null,
            ["a_free_shining_rock_is_owed"] = AFreeShiningRockIsOwed ? true : null,
            ["shining_rock_finder"] = ShiningRockFinderId,
            ["shining_rock_found_at"] = ShiningRockFoundAtTick != 0UL ? SaveWriter.Hex(ShiningRockFoundAtTick) : null,
            ["burials_from"] = SaveWriter.Hex(BurialsFromTick),
            ["a_free_cemetery_is_owed"] = AFreeCemeteryIsOwed,
            ["a_first_path_has_worn"] = AFirstPathHasWorn,
            ["a_town_hall_is_owed"] = ATownHallIsOwed,
            ["said_the_founders_are_gone"] = SaidTheFoundersAreGone,
            ["said_they_can_write"] = SaidTheyCanWrite,
            ["shown_the_tech_tree"] = ShownTheTechTree,
            ["needs_more_residential_land"] = NeedsMoreResidentialLand,
            ["silenced_moments"] = _silencedMoments.Count == 0
                ? null
                : new System.Text.Json.Nodes.JsonArray(_silencedMoments.Select(k => (System.Text.Json.Nodes.JsonNode?)k).ToArray()),
            ["work_is_going_undone"] = WorkIsGoingUndone,
            ["work_seen_undone_once"] = WorkSeenUndoneOnce,
            ["said_there_is_nowhere_for"] = SaveWriter.Bools(_saidThereIsNowhereFor),
            ["said_knowledge_is_at_risk"] = All(atRisk, said => SaveWriter.Ints(new[] { said.Villager, said.Skill })),
            ["said_site_is_waiting"] = SaveWriter.Ints(waiting),
            ["next_workplace_id"] = _nextWorkplaceId,
            ["buildings_named"] = SaveWriter.Ints(_buildingsNamed),
            ["logs_ever_felled"] = LogsEverFelled,
            ["logs_ever_split"] = LogsEverSplit,
            ["stone_ever_dug"] = StoneEverDug,
            ["stone_ever_laid"] = StoneEverLaid, // ⚠️ always written, nought too: a save without it is an older one, back-filled (D1266)
            ["iron_ever_dug"] = IronEverDug,
            ["iron_ever_mined"] = IronEverMined,
            ["tools_ever_forged"] = ToolsEverForged,
            ["iron_tools_ever_forged"] = IronToolsEverForged,
            ["wheat_ever_reaped"] = WheatEverReaped,
            ["leather_ever_held"] = LeatherEverHeld,
            ["wool_ever_held"] = WoolEverHeld != 0 ? WoolEverHeld : null,
            ["coats_ever_sewn"] = CoatsEverSewn,
            ["handcarts_ever_made"] = HandcartsEverMade,
            ["workshop_learned"] = WorkshopLearned,

            // The long walk (W14) — each only when set, so a save of a village before it reads as one from before it existed.
            ["market_stall_learned"] = MarketStallLearned ? true : null,
            ["households_that_walked_far"] = HouseholdsThatWalkedFar > 0 ? HouseholdsThatWalkedFar : null,

            // Only when learned (W7), so a save of a village before it reads as one from before barley existed.
            ["barley_learned"] = BarleyLearned ? true : null,

            // Only when learned (7C), so a save of a village before it reads as one from before orchards existed.
            ["orchard_learned"] = OrchardLearned ? true : null,
            ["rye_learned"] = RyeLearned ? true : null,
            ["creamery_learned"] = CreameryLearned ? true : null,
            ["smokehouse_learned"] = SmokehouseLearned ? true : null,
            ["hot_meal_learned"] = HotMealLearned ? true : null,
            ["hot_meal_alert_is_owed"] = HotMealAlertIsOwed ? true : null,

            // Only when learned or laid (7H), so a save of a village before it reads as one from before the materials existed.
            ["sawpit_learned"] = SawpitLearned ? true : null,
            ["masons_yard_learned"] = MasonsYardLearned ? true : null,
            ["kiln_learned"] = KilnLearned ? true : null,
            ["roofs"] = RoofsLaid.Count > 0
                ? All(RoofsLaid, r => (JsonNode)new JsonArray(r.Site.X, r.Site.Y, (int)r.Kind, (int)r.Roof)) // by id: a modder's has no name
                : null,
            ["garden_learned"] = GardenLearned ? true : null,
            ["school_learned"] = SchoolLearned,
            ["schools_are_full"] = SchoolsAreFull,
            ["cottage_learned"] = CottageLearned,
            ["manor_learned"] = ManorLearned,
            ["homes_built_as"] = SaveWriter.Enum(HomesBuiltAs),

            // Only when off (D723) — so a save without it, every format-13 save before piece 5, reads the rebuilds on.
            ["rebuilds_older_homes"] = RebuildsOlderHomes ? null : false,
            ["bridge_crossings"] = BridgeCrossings,
            ["flour_ever_ground"] = FlourEverGround,
            ["bread_ever_baked"] = BreadEverBaked,
            ["tools_ever_taken"] = ToolsEverTaken,
            ["work_actions_begun"] = SaveWriter.Ints(WorkActionsBegun),
            ["bands_ever_knocked"] = BandsEverKnocked,
            ["crop_stands_until_day"] = CropStandsUntilDay,
            ["next_knock_year"] = NextKnockYear,

            // ⭐ The band walking in or waiting to be greeted (D1101) — only while there is one, so every save before reads as none.
            ["band_coming"] = BandComing is BandOnTheRoad coming ? BandToSave(coming) : null,

            // ⭐ W11's carter (`caravan.md §5.9`): written only once he has left a trace — a village he never touched saves as it did.
            ["carter"] = CarterHasHistory ? CarterToSave() : null,
            ["midwinter_fire"] = MidwinterFireToSave(), // D1324: only once found
            ["minstrel"] = MinstrelToSave(),
            ["songs"] = SongsToSave(),
            ["refoundings"] = Refoundings,
            ["nomads_enabled"] = NomadsEnabled,
            ["letters_enabled"] = LettersEnabled ? null : false,
            ["region_awake_since"] = SaveWriter.Hex(RegionAwakeSince),
            ["trade_keep"] = TradeKeep.ToSave(),
            ["trade_keep_at_the_post"] = true, // D1361: "trade_keep" is what the post holds; a save without this kept it at home
            ["trade_buy"] = TradeBuy.ToSave(),
            ["boat"] = Boat is TradeBoat boat
                ? new JsonObject
                {
                    ["neighbour"] = boat.NeighbourId,
                    ["appears_at"] = SaveWriter.Hex(boat.AppearsAtTick),
                    ["docks_at"] = SaveWriter.Hex(boat.DocksAtTick),
                    ["leaves_at"] = SaveWriter.Hex(boat.LeavesAtTick),
                    ["waited_days"] = boat.WaitedDays, // D1364: a save without it is from before the boat could wait
                    ["head_left_aboard"] = boat.HeadLeftAboard is int[] aboard ? new JsonArray(aboard.Select(h => (JsonNode)h).ToArray()) : null,
                    ["goods_left_aboard"] = boat.GoodsLeftAboard is int[] goodsAboard ? new JsonArray(goodsAboard.Select(n => (JsonNode)n).ToArray()) : null,
                }
                : null,
            ["boats_ever_came"] = BoatsEverCame,

            // ⭐ W13's records (`town-hall.md §12.7`): statistics, saved and not hashed; a save without them is from before.
            ["records"] = RecordsToSave(),
            // ⭐ The chronicle (`chronicle.md §5`): statistics, saved and not hashed; a save without it is from before (§5.2).
            ["chronicle"] = ChronicleToSave(),
            ["trade_buy_head"] = TradeBuyHead,
            ["trade_buy_heads_after_cattle"] = TheOrdersAfterCattle(),
            ["neighbours"] = new JsonArray(NeighbourStocks
                .Select(n => (JsonNode)new JsonObject
                {
                    ["held"] = SaveWriter.Ints(n.Held),
                    ["animals"] = n.Animals,

                    // W10: the herds after cattle, always — its absence is how a load knows a save from before sheep.
                    ["herds"] = SaveWriter.Ints(n.Herds),

                    // D1363: the season each want over its size was last within it — nought for every other good.
                    ["over_since"] = SaveWriter.Ints(n.OverSince),
                })
                .ToArray()),
        };
    }

    /// <summary>
    /// The village a save holds, built whole on today's config (§4) — or a <see cref="SaveFormatException"/>
    /// and no world at all (§7: never half-loaded).
    /// </summary>
    internal static SimWorld Restore(SimConfig config, JsonObject village, ISimLogger? logger = null)
    {
        ArgumentNullException.ThrowIfNull(config);
        ArgumentNullException.ThrowIfNull(village);
        config.Validate();

        var goods = new GoodsCatalog(config.GoodsCatalog);
        var save = new SaveReader(village, "world", goods.Count);
        var world = new SimWorld(config, logger ?? NullSimLogger.Instance, save.ULong("seed"), save);
        world.Log(LogLevel.Info, "sim", $"Village loaded from a save at tick {world.Tick} (seed={world.Seed}).");

        // ⭐ A save from before D1384 whose founders' chest is gone already gets the herbalist's hut as it loads, and is told — Joe's
        // Hollowmere went fifteen years without. A newer save learned it when the chest went, so this finds nothing there.
        world.TheChestMayBeGone(loading: true);

        // ⭐ D1392: a save from before a building kept the door it was raised with goes on looking as it looks — by the door it has today.
        world.KeepTheDoorsAsRaised();
        return world;
    }

    /// <summary>Everything but the map, the wear's wiring and the catalogues — those are the constructor's.</summary>
    private void ReadTheVillage(SaveReader save)
    {
        Tick = save.ULong("tick");
        SaveReader rng = save.Object("rng");
        Rng = DeterministicRandom.FromState(rng.ULong("state"), rng.ULong("inc"));

        Paths.ReadSave(save.Object("paths"));
        TravelCost.ReadSave(save.Object("travel_cost"));
        Zones.ReadSave(save.Object("zones"));
        StockLimits.ReadSave(save, "stock_limits");
        JobLimits.ReadSave(save.Object("job_limits"));
        VillageSharesOutWork = save.Bool("shares_out_work");

        foreach (SaveReader villager in save.Objects("villagers"))
        {
            Villagers.Add(Villager.FromSave(villager));
        }

        foreach (SaveReader household in save.Objects("households"))
        {
            Households.Add(Household.FromSave(household, Config.WaterJar));
        }

        foreach (SaveReader workplace in save.Objects("workplaces"))
        {
            Workplaces.Add(Workplace.FromSave(workplace, Tick, BuildingsCatalog));
        }

        // ⭐ A BUFFER SAVED WITH NO ROOM TAKES ITS ROW'S (D1184, `food-reaches-the-table.md §3.1`): every barn until now. ⛔ Nothing in
        // it is lost — a barn holding 21,600 meat keeps it, takes no more while it is over, and is carried down like any swollen buffer.
        foreach (Workplace workplace in Workplaces)
        {
            if (!workplace.IsSite && workplace.Store.Capacity == int.MaxValue
                && (workplace.RaisedAs ?? JobsCatalog.WorksAt(workplace.Kind)) is BuildingKind raised
                && BuildingsCatalog[raised] is { LocalStoreCap: > 0 } row)
            {
                workplace.Store.Capacity = row.LocalStoreCap;
            }
        }

        // ⭐ A batch hand's words are derived from their trade's row (W1, D792) and put back here, after the workplaces —
        // the workshop's product names them. Never saved.
        foreach (Villager villager in Villagers)
        {
            if (villager.BatchTrade is JobKind trade && Batches.For(trade) is not null)
            {
                SetBatchOf(villager, trade);
            }
        }

        foreach (SaveReader store in save.Objects("stores"))
        {
            StoreBuildings.Add(KnowItsGoods(StoreBuilding.FromSave(store, GoodsCatalog)));
        }

        PutSplitBuildingsTogether();
        GiveBothHalvesTheTypedName();

        // ⭐ D1337 (`wild-split.md §5.4`, Joe: "Build as recommended"): a save from before a row took every good counted as it is read as
        // if the rule had always been there — each store that takes a row takes every kind of it it can hold. A row refused is left.
        if (!save.HasValue("store_kinds_follow_their_row"))
        {
            foreach (StoreBuilding store in StoreBuildings)
            {
                store.AllowedGoods = TakingEveryKindOfARowTaken(store);
            }
        }

        // ⭐ A store a save left emptying with nothing it can be emptied of is closed, as the last armful closes one (D1256): Joe's
        // cart sat *being emptied* for years with only the founders' chest in it.
        foreach (StoreBuilding stuck in StoreBuildings)
        {
            if (stuck.Emptying && stuck.Cargo <= 0)
            {
                stuck.Stocking = Stocking.Closed;
            }
        }

        foreach (SaveReader library in save.Objects("libraries"))
        {
            Libraries.Add(Library.FromSave(library, BuildingsCatalog));
        }

        TownHall = save.NullableObject("town_hall") is SaveReader hall ? TownHall.FromSave(hall, BuildingsCatalog) : null;
        foreach (SaveReader well in save.Objects("wells"))
        {
            Wells.Add(Well.FromSave(well, BuildingsCatalog));
        }

        if (save.HasValue("monuments"))
        {
            foreach (SaveReader monument in save.Objects("monuments"))
            {
                Monuments.Add(Monument.FromSave(monument, BuildingsCatalog));
            }
        }

        if (save.HasValue("pens"))
        {
            foreach (SaveReader pen in save.Objects("pens"))
            {
                Pens.Add(Pen.FromSave(pen, BuildingsCatalog));
            }
        }

        NextPenId = save.HasValue("next_pen_id") ? save.Int("next_pen_id") : 1;
        if (save.HasValue("droves"))
        {
            foreach (SaveReader drove in save.Objects("droves"))
            {
                Droves.Add(Drove.FromSave(drove));
            }
        }

        NextDroveId = save.HasValue("next_drove_id") ? save.Int("next_drove_id") : 1;


        // ⭐ The deck index is derived from these and rebuilt on the next ask (D546) — never saved.
        foreach (SaveReader bridge in save.Objects("bridges"))
        {
            Bridges.Add(Bridge.FromSave(bridge));
        }

        // ⭐ The heaps' per-good totals are an index (D335) and are summed once here, never saved.
        foreach (SaveReader heap in save.Objects("ground_stacks"))
        {
            GroundStack stack = GroundStack.FromSave(heap);
            GroundStacks.Add(stack);
            _onTheGround[(int)stack.Goods] += stack.Amount;
        }

        // D1004: optional keys — a save from before has no carcass, and a format bump would refuse every save Joe has.
        if (save.HasValue("carcasses"))
        {
            foreach (SaveReader carcass in save.Objects("carcasses"))
            {
                Carcasses.Add(Carcass.FromSave(carcass));
            }
        }

        CarcassesLeftThisSeason = save.HasValue("carcasses_left_this_season") ? save.Int("carcasses_left_this_season") : 0;

        // W8 (D1011): optional keys, as the carcass's — a save from before has no drought, and its gate counts from the load.
        HarvestsRipened = save.HasValue("harvests_ripened") ? save.Int("harvests_ripened") : 0;
        NextDryYear = save.HasValue("next_dry_year") ? save.Int("next_dry_year") : 0;
        DryYearToldFor = save.HasValue("dry_year_told_for") ? save.Int("dry_year_told_for") : 0;
        if (save.HasValue("withered_tiles"))
        {
            foreach (JsonNode? pair in save.Array("withered_tiles"))
            {
                WitheredTiles.Add(new GridPos((int)pair![0]!, (int)pair[1]!));
            }
        }

        // W8 piece 2 (D1017): blight's, optional the same way — a save from before has none, and its gate opens from the load.
        NextBlightYear = save.HasValue("next_blight_year") ? save.Int("next_blight_year") : 0;
        BlightToldFor = save.HasValue("blight_told_for") ? save.Int("blight_told_for") : 0;
        BlightCrop = save.HasValue("blight_crop") ? save.Int("blight_crop") : 0;
        if (save.HasValue("blighted_tiles"))
        {
            foreach (JsonNode? pair in save.Array("blighted_tiles"))
            {
                BlightedTiles.Add(new GridPos((int)pair![0]!, (int)pair[1]!));
            }
        }

        // W8 piece 2, build B (D1021): fire's, optional the same way — a save from before has none.
        FireDoneFor = save.HasValue("fire_done_for") ? save.Int("fire_done_for") : 0;
        if (save.HasValue("fire_marks"))
        {
            foreach (JsonNode? mark in save.Array("fire_marks"))
            {
                FireMarks.Add(new FireMark(new GridPos((int)mark![0]!, (int)mark[1]!), (ulong)(long)mark[2]!, (bool)mark[3]!));
            }
        }

        if (save.HasValue("taken_in"))
        {
            foreach (JsonNode? pair in save.Array("taken_in"))
            {
                TakenIn[(int)pair![0]!] = (int)pair[1]!;
            }
        }

        foreach (SaveReader pending in save.Objects("buildings_waiting"))
        {
            _waitingOnTheGround.Add(new PendingBuilding(
                pending.Point("at"), pending.Enum<BuildingKind>("kind"), pending.Angle("facing")));
        }

        foreach (SaveReader moment in save.Objects("moments"))
        {
            Moments.Add(Moment.FromSave(moment));
        }

        // ⭐ Techniques are appended, never reordered (the row's id is its place), so a save from before one was added opens
        // with the newcomers unknown, as a new village has them (D933: W5 appended seven inside format 13, and until this every
        // save Joe had was refused). One that knows MORE than this data was written by data this game does not have.
        List<SaveReader> knowledge = save.Objects("knowledge").ToList();
        if (knowledge.Count > KnowledgeStates.Length)
        {
            throw new SaveDataException("a different list of techniques",
                $"{save.Path}.knowledge: {knowledge.Count} techniques where this game's data has {KnowledgeStates.Length}.");
        }

        for (int i = 0; i < knowledge.Count; i++)
        {
            KnowledgeStates[i] = knowledge[i].Enum<KnowledgeState>("state");
            LastKnowerIds[i] = knowledge[i].Int("last_knower");
        }

        FirstGranaryTick = save.ULong("first_granary_tick");
        FirstIllnessTick = save.HasValue("first_illness_tick") ? save.ULong("first_illness_tick") : null;
        FirstOutbreakTick = save.HasValue("first_outbreak_tick") ? save.ULong("first_outbreak_tick") : null;
        FirstFeverTick = save.HasValue("first_fever_tick") ? save.ULong("first_fever_tick") : null;

        // ⭐ A save from before D990 with a fever on its record has had its first fever (`health.md §7.11b`): past the gate, and shown.
        if (!save.HasValue("first_fever_tick") && Villagers.Exists(v => v.FeverYear > 0))
        {
            FirstFeverTick = Tick;
        }
        FoundersHealerId = save.HasValue("founders_healer") ? save.Int("founders_healer") : 0;
        FoundersChestKept = save.HasValue("founders_chest_kept") ? save.Int("founders_chest_kept") : 0;
        FoundersChestHousehold = save.HasValue("founders_chest_household") ? save.Int("founders_chest_household") : 0;
        FoodProducedThisYear = save.Int("food_produced_this_year");
        FoodProducedLastYear = save.Int("food_produced_last_year");
        FoodLedgerYears = save.Int("food_ledger_years");
        FoodEatenThisYear = save.Int("food_eaten_this_year");
        FoodEatenLastYear = save.Int("food_eaten_last_year");
        FoodEverProduced = save.Int("food_ever_produced");
        FoodEverBroughtIn = save.HasValue("food_ever_brought_in") ? save.Int("food_ever_brought_in") : 0;
        foreach ((int Good, int Amount) food in save.Pairs("food_ever_produced_of"))
        {
            if (food.Good < 0 || food.Good >= GoodsCatalog.Count)
            {
                throw new SaveDataException($"good {food.Good}", $"{save.Path}.food_ever_produced_of: good {food.Good}, which this game's data no longer has.");
            }

            _foodEverProducedOf[(Goods)food.Good] = food.Amount;
        }

        FoodEverEaten = save.Int("food_ever_eaten");
        AFreeLibraryIsOwed = save.Bool("a_free_library_is_owed");
        AFreeSmithyIsOwed = save.Bool("a_free_smithy_is_owed");
        GreatLibraryLearned = save.HasValue("great_library_learned") && save.Bool("great_library_learned");
        AFreeGreatLibraryIsOwed = save.HasValue("a_free_great_library_is_owed") && save.Bool("a_free_great_library_is_owed");

        // ⭐ The tier-2 gifts (W12): an older save has none of these, and its boxes are asked at the next season's turn (§5.5).
        FountainTicks = save.HasValue("fountain_ticks") ? save.Int("fountain_ticks") : 0;
        FountainLearned = save.HasValue("fountain_learned") && save.Bool("fountain_learned");
        AFreeFountainIsOwed = save.HasValue("a_free_fountain_is_owed") && save.Bool("a_free_fountain_is_owed");
        ShiningRockTicks = save.HasValue("shining_rock_ticks") ? save.Int("shining_rock_ticks") : 0;
        ShiningRockFound = save.HasValue("shining_rock_found") && save.Bool("shining_rock_found");
        AFreeShiningRockIsOwed = save.HasValue("a_free_shining_rock_is_owed") && save.Bool("a_free_shining_rock_is_owed");
        ShiningRockFinderId = save.HasValue("shining_rock_finder") ? save.Int("shining_rock_finder") : null;
        ShiningRockFoundAtTick = save.HasValue("shining_rock_found_at") ? save.ULong("shining_rock_found_at") : 0UL;
        // W4 (D905): a save from before has no mark, and every death in it is before its own tick — those dead are gone.
        BurialsFromTick = save.HasValue("burials_from") ? save.ULong("burials_from") : Tick;

        // An older save with dead in it is learned on load and owed the small one, with no moment (call 10, D906 — Joe: *"unlock
        // on load as recommended"*). It can hold no cemetery: there were none.
        RebuildTheDeathsEver();
        AFreeCemeteryIsOwed = save.HasValue("a_free_cemetery_is_owed") ? save.Bool("a_free_cemetery_is_owed") : DeathsEver > 0;
        AFirstPathHasWorn = save.Bool("a_first_path_has_worn");
        ATownHallIsOwed = save.Bool("a_town_hall_is_owed");
        SaidTheFoundersAreGone = save.Bool("said_the_founders_are_gone");
        SaidTheyCanWrite = save.Bool("said_they_can_write");
        ShownTheTechTree = save.Bool("shown_the_tech_tree");
        NeedsMoreResidentialLand = save.Bool("needs_more_residential_land");
        if (save.HasValue("silenced_moments"))
        {
            foreach (System.Text.Json.Nodes.JsonNode? key in save.Array("silenced_moments"))
            {
                _silencedMoments.Add(key!.GetValue<string>());
            }
        }
        WorkIsGoingUndone = save.Bool("work_is_going_undone");
        WorkSeenUndoneOnce = save.Bool("work_seen_undone_once");
        save.GoodsBoolsInto("said_there_is_nowhere_for", _saidThereIsNowhereFor);
        foreach ((int Villager, int Skill) said in save.Pairs("said_knowledge_is_at_risk"))
        {
            _saidKnowledgeIsAtRisk.Add(said);
        }

        foreach (int site in save.Ints("said_site_is_waiting"))
        {
            _saidSiteIsWaiting.Add(site);
        }

        _nextWorkplaceId = save.Int("next_workplace_id");
        List<int> named = save.Ints("buildings_named");

        // ⭐ FEWER IS A SAVE FROM BEFORE A KIND WAS APPENDED (D598) — `BuildingKind` is appended to and never renumbered,
        // so the kinds it lacks are the newest, and nothing of theirs was ever named: their counters start at none. The
        // pasture fence (25) arrived inside format 8, and Joe's saves from that morning must still open. ⛔ More is a
        // save from data that had a kind this data has lost — still refused.
        if (named.Count > _buildingsNamed.Length)
        {
            throw new SaveDataException("a different list of buildings", $"{save.Path}.buildings_named: {named.Count} kinds of building where this game's data has {_buildingsNamed.Length}.");
        }

        named.CopyTo(_buildingsNamed);
        LogsEverFelled = save.Int("logs_ever_felled");
        LogsEverSplit = save.Int("logs_ever_split");
        StoneEverDug = save.Int("stone_ever_dug");
        StoneEverLaid = save.HasValue("stone_ever_laid") ? save.Int("stone_ever_laid") : -1; // back-filled below, once the buildings are in
        IronEverDug = save.Int("iron_ever_dug");
        IronEverMined = save.HasValue("iron_ever_mined") ? save.Int("iron_ever_mined") : -1; // seeded below, once the stores are in
        ToolsEverForged = save.Int("tools_ever_forged");
        IronToolsEverForged = save.Int("iron_tools_ever_forged");
        WheatEverReaped = save.Int("wheat_ever_reaped");
        LeatherEverHeld = save.Int("leather_ever_held");
        WoolEverHeld = save.HasValue("wool_ever_held") ? save.Int("wool_ever_held") : 0;
        CoatsEverSewn = save.Int("coats_ever_sewn");
        HandcartsEverMade = save.Int("handcarts_ever_made");
        WorkshopLearned = save.Bool("workshop_learned");
        MarketStallLearned = save.HasValue("market_stall_learned") && save.Bool("market_stall_learned");
        HouseholdsThatWalkedFar = save.HasValue("households_that_walked_far") ? save.Int("households_that_walked_far") : 0;
        BarleyLearned = save.HasValue("barley_learned") && save.Bool("barley_learned");
        OrchardLearned = save.HasValue("orchard_learned") && save.Bool("orchard_learned");
        RyeLearned = save.HasValue("rye_learned") && save.Bool("rye_learned");
        CreameryLearned = save.HasValue("creamery_learned") && save.Bool("creamery_learned");
        SmokehouseLearned = save.HasValue("smokehouse_learned") && save.Bool("smokehouse_learned");
        HotMealLearned = save.HasValue("hot_meal_learned") && save.Bool("hot_meal_learned");
        HotMealAlertIsOwed = save.HasValue("hot_meal_alert_is_owed") && save.Bool("hot_meal_alert_is_owed");
        SawpitLearned = save.HasValue("sawpit_learned") && save.Bool("sawpit_learned");
        MasonsYardLearned = save.HasValue("masons_yard_learned") && save.Bool("masons_yard_learned");
        KilnLearned = save.HasValue("kiln_learned") && save.Bool("kiln_learned");
        if (save.HasValue("roofs"))
        {
            foreach (JsonNode? roof in save.Array("roofs"))
            {
                RoofsLaid.Add(new RoofMark(
                    new GridPos((int)roof![0]!, (int)roof[1]!),
                    (BuildingKind)(int)roof[2]!, (Goods)(int)roof[3]!));
            }
        }
        GardenLearned = save.HasValue("garden_learned") && save.Bool("garden_learned");

        // ⚠️ A save from before the school (D754) has no key, and may already have a library standing: the latch is the
        // library's, so it is set here from what stands rather than read as false (the knob-lowered load's shape, §4.1a).
        SchoolLearned = (save.HasValue("school_learned") && save.Bool("school_learned")) || save.Array("libraries").Count > 0;
        SchoolsAreFull = save.HasValue("schools_are_full") && save.Bool("schools_are_full");
        CottageLearned = save.Bool("cottage_learned");
        ManorLearned = save.Bool("manor_learned");
        HomesBuiltAs = save.Enum<BuildingKind>("homes_built_as");
        RebuildsOlderHomes = !save.HasValue("rebuilds_older_homes") || save.Bool("rebuilds_older_homes");
        BridgeCrossings = save.Int("bridge_crossings");
        FlourEverGround = save.Int("flour_ever_ground");
        BreadEverBaked = save.Int("bread_ever_baked");
        ToolsEverTaken = save.Int("tools_ever_taken");
        WorkActionsBegun = save.Ints("work_actions_begun").ToArray();
        BandsEverKnocked = save.Int("bands_ever_knocked");
        CropStandsUntilDay = save.Has("crop_stands_until_day") ? save.Int("crop_stands_until_day") : 0; // W5; older saves 0
        NextKnockYear = save.Int("next_knock_year");
        BandComing = save.NullableObject("band_coming") is SaveReader coming ? BandFromSave(coming) : null;
        if (save.NullableObject("carter") is SaveReader carter)
        {
            CarterFromSave(carter);
        }

        MidwinterFire = save.HasValue("midwinter_fire") ? MidwinterFireFromSave(save.Object("midwinter_fire")) : null;
        Minstrel = save.HasValue("minstrel") ? MinstrelFromSave(save.Object("minstrel")) : null;
        SongsFromSave(save.HasValue("songs") ? save.Objects("songs") : Array.Empty<SaveReader>());
        Refoundings = save.HasValue("refoundings") ? save.Int("refoundings") : 0;
        NomadsEnabled = save.Bool("nomads_enabled");
        LettersEnabled = !save.HasValue("letters_enabled") || save.Bool("letters_enabled");
        RegionAwakeSince = save.ULong("region_awake_since");

        // Trade and the herd (D590, format 8).
        TradeKeep.ReadSave(save, "trade_keep");
        if (!save.HasValue("trade_keep_at_the_post") && TradeKeep.AnySet)
        {
            // ⭐ Joe agreed his old numbers read the new way (`trade-economy.md §4`, D1361) — said once, at the load.
            Log(LogLevel.Info, "trade", "The trading post's numbers now mean what it holds ready to trade.");
        }

        TradeBuy.ReadSave(save, "trade_buy");
        if (save.NullableObject("boat") is SaveReader boat)
        {
            Boat = new TradeBoat
            {
                NeighbourId = boat.Int("neighbour"),
                AppearsAtTick = boat.ULong("appears_at"),
                DocksAtTick = boat.ULong("docks_at"),
                LeavesAtTick = boat.ULong("leaves_at"),
                WaitedDays = boat.HasValue("waited_days") ? boat.Int("waited_days") : 0,
                HeadLeftAboard = boat.HasValue("head_left_aboard") ? boat.Ints("head_left_aboard").ToArray() : null,
                GoodsLeftAboard = boat.HasValue("goods_left_aboard") ? boat.Ints("goods_left_aboard").ToArray() : null,
            };
        }

        BoatsEverCame = save.Int("boats_ever_came");
        TradeBuyHead = save.NullableInt("trade_buy_head");
        ReadTheOrdersAfterCattle(save);
        List<SaveReader> neighbours = save.Objects("neighbours").ToList();
        if (neighbours.Count != NeighbourStocks.Count)
        {
            throw new SaveFormatException(
                $"The save knows {neighbours.Count} neighbours and today's data has {NeighbourStocks.Count}.");
        }

        for (int i = 0; i < neighbours.Count; i++)
        {
            // ⭐ A save from before a good was added (D827) holds fewer: those read, and the new good keeps what a fresh
            // neighbour holds of it (the lowlands' barley). More than the data's goods is a good gone, and refused.
            List<int> held = neighbours[i].Ints("held");
            if (held.Count > NeighbourStocks[i].Held.Length)
            {
                throw new SaveFormatException(
                    $"Neighbour {i} in the save holds {held.Count} goods and today's data has {NeighbourStocks[i].Held.Length}.");
            }

            held.CopyTo(NeighbourStocks[i].Held);
            NeighbourStocks[i].Animals = neighbours[i].Int("animals");

            // ⭐ D1363: a save from before towns remembered has no stamps. Every want reads as within its size until the next
            // season's turn finds it over, and its price then says "last season" — the count was never told when it crossed.
            if (neighbours[i].HasValue("over_since"))
            {
                List<int> over = neighbours[i].Ints("over_since");
                if (over.Count > NeighbourStocks[i].OverSince.Length)
                {
                    throw new SaveFormatException(
                        $"Neighbour {i} in the save stamps {over.Count} goods and today's data has {NeighbourStocks[i].OverSince.Length}.");
                }

                over.CopyTo(NeighbourStocks[i].OverSince);
            }

            // ⭐ W10: a save from before sheep holds none of the herds after cattle. Where the region is awake each neighbour
            // keeps them at its size — the hills have always kept their flock — so his old villages can ask for sheep at once.
            NeighbourStock stock = NeighbourStocks[i];
            List<int> herds = neighbours[i].HasValue("herds") ? neighbours[i].Ints("herds") : new List<int>();
            if (herds.Count > stock.Herds.Length)
            {
                throw new SaveFormatException(
                    $"Neighbour {i} in the save keeps {herds.Count} kinds of herd after cattle and today's data has {stock.Herds.Length}.");
            }

            for (int kind = 1; kind <= stock.Herds.Length; kind++)
            {
                stock.SetHeadOf(kind, kind - 1 < herds.Count
                    ? herds[kind - 1]
                    : neighbours[i].HasValue("herds") || RegionAwakeSince == 0UL ? 0 : Config.Neighbours[i].HeadMadeOf(kind));
            }
        }

        // ⭐ W12 (`specs/gifts.md §5.5`): a save from before the Rock's count is seeded from what it shows — the hand's count,
        // or the iron in store and in every iron tool forged, whichever is more. The mine's iron was counted nowhere before.
        if (IronEverMined < 0)
        {
            int ironPerTool = GoodsCatalog[Goods.IronTools].ForgedFrom.AmountOf(Goods.Iron); // 7A (D1228): the recipe, not iron_per_tool
            IronEverMined = Math.Max(IronEverDug, InStores(Goods.Iron) + (ironPerTool * IronToolsEverForged));
        }

        // ⭐ D1266 (`materials.md §5.2`): a save from before the stone laid was counted is back-filled from the buildings standing.
        // The yard is not learned here — no moment is raised in a load — but on the next spring's first day, or the next site to stand.
        if (StoneEverLaid < 0)
        {
            StoneEverLaid = StoneInTheBuildingsStanding();
        }

        // The bridges came in after anything that might have asked: the deck index is rebuilt on the next ask.
        _bridgeIndexBuiltAt = -1;

        // ⭐ The pastures' fences (D598): their locks, and the walls of those that stand — derived from the barns' facts.
        RebuildThePastureFences();

        // W4: who lies unburied, who lies where, and who is being carried — derived from the villagers, read above.
        RebuildTheUnburied();
        RebuildTheGraves();

        // ⭐ W13's records — last, because a save from before them is filled in from everything read above (§12.7).
        ReadTheRecords(save.NullableObject("records"));

        // ⭐ The chronicle — after the villagers and households, which a save from before it fills the parents in from (§5.2).
        ReadTheChronicle(save.NullableObject("chronicle"));
    }

    /// <summary>
    /// What the founding's stores hold, as the founding line says it — <i>" with a cart: 1,200 food and 20 stone tools"</i>
    /// (the food first, as <see cref="FoodTheVillageHolds"/> counts it, then every other good held in the catalogue's
    /// order), or nothing when the stores are empty.
    /// </summary>
    internal string WhatTheFoundingHolds(out bool food)
    {
        var items = new List<string>();
        int edible = FoodTheVillageHolds();
        food = edible > 0;
        if (food)
        {
            items.Add($"{edible.Grouped()} food");
        }

        for (int id = 0; id < GoodsCatalog.Count; id++)
        {
            var goods = (Goods)id;
            int held = GoodsCatalog.Edible(goods) ? 0 : InStores(goods);
            if (held > 0)
            {
                items.Add($"{held.Grouped()} {GoodsCatalog.NameOf(goods)}");
            }
        }

        if (items.Count == 0)
        {
            return string.Empty;
        }

        string list = items.Count == 1 ? items[0] : string.Join(", ", items.Take(items.Count - 1)) + " and " + items[^1];
        return (TheCart is not null ? " with a cart: " : " with stores of ") + list;
    }
}
