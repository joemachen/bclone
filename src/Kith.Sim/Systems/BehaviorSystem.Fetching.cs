using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Logging;
using Kith.Sim.World;

namespace Kith.Sim.Systems;

public sealed partial class BehaviorSystem
{
    /// <summary>
    /// The store worth walking to, or null if no trip would achieve anything.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>"Short of it" and "a store has it" have to be one decision, not two.</b>
    /// Splitting them killed a founding household in the first winter: they were short
    /// of food <em>and</em> firewood, the granary was picked because food comes first,
    /// the granary was empty — so they walked there and back for ten days and froze
    /// with a hundred and sixteen firewood sitting in the warehouse.
    /// </para>
    /// <para>
    /// Food before firewood where both are available, because hunger kills in six days
    /// and an unheated house in twenty-five (D45).
    /// </para>
    /// </remarks>
    /// <summary>
    /// Drop everything and refill a household that is nearly out of food or fuel (D77).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Emergency only</b>, at <see cref="SimConfig.RestockEmergencyPercent"/> of what the
    /// household needs. This errand outranks a job, and an errand that outranks a job has to
    /// be rare or it empties the berry patch (D52).
    /// </para>
    /// <para>
    /// <b>Children may go.</b> Carrying is not work, and a family with both adults at the
    /// tree stand still has legs in it — which is why this is not gated on
    /// <see cref="Villager.CanWork"/> the way the ordinary errand is.
    /// </para>
    /// <para>
    /// <b>One at a time, asked rather than recorded.</b> Without the limit a family of five
    /// all down tools for the same armful. It is a <em>reader</em> over the household's
    /// members rather than a flag, because a flag is one more thing that can be set and not
    /// cleared (D66, D71).
    /// </para>
    /// <para>
    /// <b>Judged on distribution, not distance</b> (D78): this raises how far households
    /// walk and takes the time they spend on an empty larder to zero. The second is what the
    /// errand is for, and what the guard measures.
    /// </para>
    /// </remarks>
    private static bool TryEmergencyRestock(SimWorld world, Villager villager)
    {
        SimConfig config = world.Config;
        int share = config.RestockEmergencyPercent;
        if (share <= 0)
        {
            return false;
        }

        // ⭐ Nor one on the way for a remedy (call 16(a), D961): a fever's errand is finished first — their own warmth still comes
        // before it — and the larder is asked again when they are home.
        if (villager.State is VillagerState.FetchingARemedyForHome or VillagerState.BringingARemedyHome)
        {
            return false;
        }

        Household household = world.HouseKeptBy(villager);

        // Already on the way — keep going rather than reconsidering every tick, or they
        // shuttle between the two nearest stores forever.
        bool alreadyGoing = villager.State == VillagerState.FetchingFromStore;

        Goods? wanted = WhatTheHouseholdIsNearlyOutOf(world, household, share);
        if (wanted is null)
        {
            return false;
        }

        if (!alreadyGoing && SomebodyElseIsFetching(world, household, villager))
        {
            return false;
        }

        // ⛔ NOR ONE WITH ANYTHING IN THEIR ARMS (D623) — D372's bug, the rest of it. D372 stopped the emergency sending
        // back a villager carrying the very thing home; carrying anything else, it still sent them. A marketer at the
        // stall, the household out of firewood, was sent to the nearest store holding firewood — the stall they stood on —
        // and collected forage there, which is what the larder took first: arrived at once, still no firewood, sent again
        // next tick. 274 forage in their arms by the fifth tick, and no step home (`NobodyEverCarriesMoreThanAnArmful`;
        // doors moved who stood where when, and a marketer came to stand on the stall in a firewood emergency). Whatever
        // is in the arms is delivered first — a few ticks — and the emergency is asked again with them empty.
        if (!alreadyGoing && villager.IsCarrying)
        {
            return false;
        }

        // ⛔ A VILLAGER CARRYING THE VERY THING HOME IS NOT AN EMERGENCY (D372). This fired again
        // every tick at a villager one tile from the door with the firewood in her arms: Dorcas
        // loaded forty at the warehouse eight ticks running — 320 firewood carried, 630 in a
        // larder that wanted 43 — because the larder read empty until she got home and this
        // sent her back for more before she could. The deliveries used to hide it: a marketer
        // kept every larder above the line year-round, so no household ever met autumn at zero.
        if (Carrying(world, villager, wanted.Value))
        {
            return false;
        }

        StoreBuilding? source = NearestStoreHolding(world, villager.Tile, wanted.Value);
        if (source is null)
        {
            return false;
        }

        villager.ActionTicksRemaining = 0;
        if (!alreadyGoing)
        {
            TakeTheCartFromTheDoorstep(world, villager);
        }

        villager.State = VillagerState.FetchingFromStore;
        Travel(world, villager, source.Position, VillagerState.FetchingFromStore);
        return true;
    }

    /// <summary>Food first, then fuel — the one that kills soonest (D45's ordering).</summary>
    private static Goods? WhatTheHouseholdIsNearlyOutOf(
        SimWorld world, Household household, int share)
    {
        if (world.LivingMembersOf(household) == 0)
        {
            return null;
        }

        int foodFloor = world.TargetFoodFor(household) * share / 100;
        if (world.FoodIn(household.Stockpile) < foodFloor)
        {
            return Goods.Produce;
        }

        // Fuel only matters where it is burned. Hauling it about in spring is time not
        // spent on the food store that gets them to the winter they would burn it in.
        if (SeasonRules.IsGatherable(world.Clock.Season) && world.Clock.Season != Season.Fall)
        {
            return null;
        }

        int fuelFloor =
            world.FirewoodWantedFor(household) * share / 100;

        return household.Stockpile.Firewood < fuelFloor ? Goods.Firewood : null;
    }

    /// <summary>Whether a housemate is already away fetching. Asked, never recorded.</summary>
    /// <summary>Whether the villager has this good in their arms — any food, for produce (D372).</summary>
    private static bool Carrying(SimWorld world, Villager villager, Goods goods) =>
        goods == Goods.Produce ? world.FoodIn(villager.Carried) > 0 : villager.Carried[goods] > 0;

    /// <summary>A living, working-age housemate with no seat — the one to send for an armful (D385).</summary>
    private static bool SomebodySpareCouldFetch(SimWorld world, Household household, Villager villager)
    {
        for (int i = 0; i < household.MemberIds.Count; i++)
        {
            int id = household.MemberIds[i];
            if (id == villager.Id)
            {
                continue;
            }

            Villager? housemate = world.FindVillager(id);
            if (housemate is { Alive: true, CanWork: true, HasJob: false })
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// What a household's larder will hold once the loads housemates are walking home with are in
    /// — the larder's own count of <paramref name="held"/>, plus what is in their arms (D422).
    /// </summary>
    /// <remarks>
    /// D372's one-fetcher rule lets go the moment the fetcher turns for home, and until D422 the
    /// next member read the larder without that armful in it and went for the same shortfall; the
    /// second load did not fit and was walked back to storage (shipped 12345: 108 arrivals turned
    /// away holding 1,877 food in fifteen years). ⚠️ Counted, not blocked: a far household whose
    /// shortfall is bigger than the armful on its way still sends a second pair of hands — measured,
    /// blocking them made a family 25 ticks from the granary take six trips where it took four.
    /// </remarks>
    private static int HeldOnceHome(
        SimWorld world, Household household, Villager villager, Func<Stockpile, int> held) =>
        held(household.Stockpile) + InHousematesArms(world, household, villager, held);

    /// <summary>What housemates walking home are carrying, as <paramref name="held"/> counts it (D422).</summary>
    private static int InHousematesArms(
        SimWorld world, Household household, Villager villager, Func<Stockpile, int> held)
    {
        // ⚠️ One pass over the villagers, not `FindVillager` per member: that is a scan of everyone
        // who ever lived, and this is asked up to five times a fetch decision (D422's clock).
        int total = 0;
        for (int i = 0; i < world.Villagers.Count; i++)
        {
            Villager housemate = world.Villagers[i];
            if (housemate is { Alive: true, State: VillagerState.TravelingHome }
                && housemate.HouseholdId == household.Id
                && housemate.Id != villager.Id)
            {
                total += held(housemate.Carried);
            }
        }

        return total;
    }

    private static bool SomebodyElseIsFetching(
        SimWorld world, Household household, Villager villager)
    {
        for (int i = 0; i < household.MemberIds.Count; i++)
        {
            int id = household.MemberIds[i];
            if (id == villager.Id)
            {
                continue;
            }

            Villager? housemate = world.FindVillager(id);

            // ⛔ A child's errand does not keep an able adult home (D1189, Joe: "fix it here"): the Meads' two-year-old was on the
            // emergency restock for 66 ticks and brought home 31, and this read it as somebody fetching — neither grown-up went,
            // and the house starved beside a village holding 1,400. Children still fetch and still hold the claim against each other.
            if (housemate is { Alive: true, State: VillagerState.FetchingFromStore } && (housemate.CanWork || !villager.CanWork))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Whether a shortfall is big enough to be worth walking for (Joe, 2026-08-16).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐ THIS IS THE JITTER JOE WATCHED FOR MONTHS, ANSWERED AT ITS CAUSE.</b> A fetch used
    /// to fire the instant a larder dipped below its floor, so a household two firewood short
    /// sent somebody out for two firewood — and with a store one tile from the door that is a
    /// villager bouncing between two squares. D166 measured it in his own audit trail: runs of
    /// four to six flips every thirty-odd ticks, for ever.
    /// </para>
    /// <para>
    /// <b>The smaller of two bars, and both are needed.</b> An armful says what a trip is worth
    /// carrying; the good's own target says what the household is trying to keep. The armful
    /// alone would set a bar of ten on firewood a household only wants eleven of — nobody would
    /// fetch fuel until they were nearly out, in winter, which is how people freeze.
    /// </para>
    /// <para>
    /// <b>⚠️ Never below one</b>, or a village with a tiny target would stop fetching entirely
    /// — the degenerate case D98 keeps warning about, where a derived number reaches zero and
    /// silently switches a system off.
    /// </para>
    /// </remarks>
    private static bool WorthTheTrip(SimConfig config, int shortfall, int wanted)
    {
        int byArmful = config.CarryCapacity * config.FetchWorthThisSharePercent / 100;
        int byTarget = wanted * config.FetchWorthThisSharePercent / 100;

        int bar = byArmful < byTarget ? byArmful : byTarget;
        return shortfall >= (bar < 1 ? 1 : bar);
    }

    /// <summary>
    /// The nearest store the player has asked to be cleared that still has something in it.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐ NEAREST, AND ONLY IF THERE IS SOMEWHERE FOR THE LOAD TO GO.</b> A village with one
    /// store and no room anywhere else would otherwise send people to fetch armfuls they could
    /// only put back — *"emptying" a store into itself*, for ever. **The errand simply does not
    /// exist when there is nowhere to take things**, which is the honest answer and leaves the
    /// refusal on the relocate button telling the player the truth.
    /// </para>
    /// <para>
    /// ⚠️ <b>Their arms have to be free.</b> Somebody already carrying a harvest has a nearer
    /// obligation, and taking a second load would silently drop the first.
    /// </para>
    /// </remarks>
    private static StoreBuilding? PlanEmptying(SimWorld world, Villager villager)
    {
        if (villager.Carried.Held > 0)
        {
            return null;
        }

        StoreBuilding? nearest = null;
        int best = int.MaxValue;

        for (int i = 0; i < world.StoreBuildings.Count; i++)
        {
            StoreBuilding store = world.StoreBuildings[i];
            if (!store.Emptying || store.Cargo <= 0)
            {
                continue;
            }

            if (!AnywhereElseWouldTakeSomethingFrom(world, store))
            {
                continue;
            }

            int cost = world.TravelCost.Cost(villager.Tile, store.Tile);
            if (cost != TravelCostField.Unreachable && cost < best)
            {
                best = cost;
                nearest = store;
            }
        }

        return nearest;
    }

    /// <summary>Whether any other store would take at least one good out of this one.</summary>
    private static bool AnywhereElseWouldTakeSomethingFrom(SimWorld world, StoreBuilding emptying)
    {
        for (int g = 0; g < world.GoodsCatalog.Count; g++)
        {
            var goods = (Goods)g;
            if (emptying.Store[goods] <= 0)
            {
                continue;
            }

            for (int i = 0; i < world.StoreBuildings.Count; i++)
            {
                StoreBuilding other = world.StoreBuildings[i];
                if (!ReferenceEquals(other, emptying)
                    && other.HasRoomFor(goods))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static StoreBuilding? PlanFetch(SimWorld world, Villager villager)
    {
        Household household = world.HouseKeptBy(villager);
        SimConfig config = world.Config;

        // ⭐ ONE FETCHER PER HOUSEHOLD AT A TIME (D372) — the emergency's own claim, applied to the
        // ordinary trip. Three adults of a household wanting 43 firewood each set off for an
        // armful the same tick and came home with 120; with the top-up flag that is three trips
        // where one would do. The one already out re-plans as before.
        if (villager.State != VillagerState.FetchingFromStore && SomebodyElseIsFetching(world, household, villager))
        {
            return null;
        }

        // ⭐ THE SPARE HAND GOES FIRST (D385). With every gather pooled in the granary the
        // forager's own household shops like every other, and a household's fetch is planned
        // by whichever member decides first — a farmer in autumn as readily as the daughter
        // with no seat. D32's inequality is *hands to send*: a household with somebody spare
        // sends them, and its farmer stays in the field (the farm guards read 58–70 % reaped
        // with the farmer fetching armfuls in autumn). Nobody spare, and the job-holder goes.
        if (villager.State != VillagerState.FetchingFromStore
            && villager.HasJob
            && SomebodySpareCouldFetch(world, household, villager))
        {
            return null;
        }

        // ⭐ AT HALF A LARDER, THEN BACK TO TARGET (D372, Joe: *"when larder items get to 50% of
        // their total maximum, not as soon as it is below 99%"*). This fired below the sharing
        // floor (80%) — a walk for every dip. Now the trigger is `fetch_below_share_percent`,
        // and once it has fired the household keeps fetching, an armful at a time, until the
        // larder is at target: `ToppingUpFood` is the one bit that remembers the trigger fired,
        // so a family of two wanting 190 makes three trips back to back instead of hovering
        // between a half and a half-plus-an-armful for ever. `WorthTheTrip` (D166) is still the
        // bar on the last, small armful; `TryEmergencyRestock` (20%) is still the floor beneath.
        //
        // ⛔ THE HISTORY THE OLD COMMENT CARRIED STILL HOLDS: a low floor once strangled a village
        // — *"households sit at two-thirds of target, and births are gated on the larder"*. The
        // birth gate reads the village's food now, not the larder's (`HouseholdSystem`), and the
        // topping-up is what keeps a larder near target between trips rather than at the floor.
        int foodWanted = world.TargetFoodFor(household);
        int atHome = HeldOnceHome(world, household, villager, world.FoodIn);
        household.ToppingUpFood = StillShort(config, atHome, foodWanted, household.ToppingUpFood);
        // ⭐ A trip's worth is the cart's when the cart goes (`handcart.md §5`): a market stocked for an armful is not stocked
        // for three, so the scrap rule (D372) asks for the load the shopper will actually carry.
        int armfuls = ArmfulsFor(world, villager);
        if (household.ToppingUpFood)
        {
            // ⭐ Short of a food group, a little out of the way for it (D1185, §4.2); with health off, the shop as ever.
            StoreBuilding? source = world.VarietyIsAsked
                ? FoodShopFrom(world, villager.Tile, ATripsWorth(config, foodWanted - atHome, armfuls), foodWanted,
                    HeldByGroupOnceHome(world, household, villager))
                : FoodShopFrom(world, villager.Tile, ATripsWorth(config, foodWanted - atHome, armfuls));
            if (source is not null)
            {
                return source;
            }
        }

        // Firewood only matters where it is burned, so there is no point hauling fuel
        // about in spring instead of building the food store that gets them through
        // the winter they would be hauling it for.
        if (SeasonRules.IsGatherable(world.Clock.Season) && world.Clock.Season != Season.Fall)
        {
            return null;
        }

        int firewoodFloor = world.FirewoodWantedFor(household);
        int firewoodAtHome = HeldOnceHome(world, household, villager, larder => larder.Firewood);
        household.ToppingUpFirewood = StillShort(
            config, firewoodAtHome, firewoodFloor, household.ToppingUpFirewood);

        return household.ToppingUpFirewood
            ? NearestShopHolding(
                world, villager.Tile, ATripsWorth(config, firewoodFloor - firewoodAtHome, armfuls),
                (store, atLeast) => store.Gives(Goods.Firewood) && HeldOf(store.Store, Goods.Firewood) >= atLeast)
            : null;
    }

    /// <summary>
    /// What a fetch would carry — the shortfall, up to an armful (D372), or up to <c>cart_armfuls</c> of them with the
    /// household's handcart in hand (`handcart.md §5`, Slice H).
    /// </summary>
    internal static int ATripsWorth(SimConfig config, int shortfall, int armfuls)
    {
        int load = config.CarryCapacity * armfuls;
        return shortfall < load ? shortfall : load;
    }

    /// <summary>
    /// ⭐ How many armfuls this shopper's trip can carry (`handcart.md §5`): <c>cart_armfuls</c> with the household's cart in
    /// their hands — already pushing it, or about to take it from the doorstep — and one otherwise. <c>carry_capacity</c>
    /// itself is untouched (D537: one armful, one meaning); the cart is what multiplies it.
    /// </summary>
    private static int ArmfulsFor(SimWorld world, Villager villager) =>
        PushingTheHouseholdsCart(villager) || CanTakeTheCartFromTheDoorstep(world, villager) ? world.Config.CartArmfuls : 1;

    /// <summary>
    /// Whether a household is (still) short enough of a good to go for it — the trigger at
    /// <c>fetch_below_share_percent</c>, or a top-up already under way that has not reached
    /// target, either way for a load worth carrying (D372).
    /// </summary>
    private static bool StillShort(SimConfig config, int held, int wanted, bool toppingUp) =>
        held < wanted
        && WorthTheTrip(config, wanted - held, wanted)
        && (toppingUp || held * 100 <= wanted * config.FetchBelowSharePercent);

    /// <summary>Take one armful out of a store being cleared, whatever it happens to hold.</summary>
    /// <remarks>
    /// <b>⭐ IN GOOD ORDER, NOT BY WHAT IS MOST PLENTIFUL</b> — the goods catalogue's own order, so
    /// two runs of one seed empty a store in the same sequence. *An errand whose choice depends on
    /// iteration order is a determinism bug waiting for a second good.*
    /// </remarks>
    private static void TakeALoadOutOf(SimWorld world, Villager villager, StoreBuilding store)
    {
        int room = SchoolGives.Load(world.Config, villager, world.Config.CarryCapacity);

        for (int g = 0; g < world.GoodsCatalog.Count && room > 0; g++)
        {
            var goods = (Goods)g;
            int there = store.Store[goods];

            // ⭐ Its cargo only (D1256): the founders' chest stays in the cart — an armful of remedies has no store to go to, and
            // the first test of D1256 found the clearing errand carrying the chest out with the firewood.
            if (there <= 0 || !store.CanEverHold(goods))
            {
                continue;
            }

            int took = there < room ? there : room;
            if (store.Store.TryTake(goods, took))
            {
                villager.Carried.Add(goods, took);
                room -= took;
            }
        }
    }

    private static void CollectFromStore(SimWorld world, Villager villager)
    {
        Household household = world.HouseKeptBy(villager);
        SimConfig config = world.Config;

        // ⭐ THE CART IS WHAT A CART BUYS (`handcart.md §5`, Slice H): with the household's handcart in their hands the trip
        // carries `cart_armfuls` armfuls — D668's shopping walk was consumption ÷ armful, and this is the one term the
        // village could change. `carry_capacity` is untouched (D537); the arms are still the arms.
        int load = SchoolGives.Load(config, villager, config.CarryCapacity) * (PushingTheHouseholdsCart(villager) ? config.CartArmfuls : 1);

        // Whatever store they are actually standing at, rather than a plan made
        // before they set off — the village may have changed while they walked.
        StoreBuilding? target = null;
        for (int i = 0; i < world.StoreBuildings.Count; i++)
        {
            if (world.StoreBuildings[i].Tile == villager.Tile)
            {
                target = world.StoreBuildings[i];
            }
        }

        if (target is null)
        {
            return;
        }

        // WHAT THEY CAME FOR AND WHAT THIS PLACE HAS — not what kind of building it is.
        //
        // This used to read "granary? take food; anything else? take firewood", which
        // was right while only a granary held food. The market holds both (D14), and
        // PlanFetch sends people to the NEAREST store with what they need — so a
        // household nearer the market than the granary walked over for food and came
        // home with firewood, every time, and starved with the granary full. Joe
        // watched it happen: "people seem to not be able to find anything to eat."
        //
        // Food first where both are short, for the same reason PlanFetch prefers it:
        // hunger kills in six days and an unheated house in twenty-five (D45).
        //
        // ⛔⭐ BUT FIRST IS NOT INSTEAD OF, AND CONFLATING THE TWO COST A WHOLE TRIP IN THREE.
        // This used to `return` the moment it had taken any food, so a villager who filled
        // fifteen of their forty carrying food walked home with a free hand and came straight
        // back for two firewood. **Found in Joe's audit trail, in the jitter he reported
        // twice:** Otto fetching 40 food, then 25 food, then 2 firewood from a store one tile
        // from his door — six ticks of a man visibly bouncing between two squares.
        //
        // Priority and exclusivity are different rules and only one of them was wanted. That is
        // D142's shape exactly — a rule that reached some of its call sites — and the fix is
        // the same: both halves in one place, with the second reading what the first left.
        //
        // ⚠️ AND NO MORE FOOD THAN THE LARDER HAS ROOM FOR (D422) — firewood has read the walls
        // since D407 and food did not, so an armful bigger than the room was carried home and
        // walked back to storage.
        //
        // ⚠️ AND A LOAD A HOUSEMATE IS CARRYING HOME IS ALREADY IN THE LARDER, FOR THIS SUM (D422).
        int foodShort = world.TargetFoodFor(household) - HeldOnceHome(world, household, villager, world.FoodIn);
        int foodRoom = household.Stockpile.FreeSpace
            - InHousematesArms(world, household, villager, load => world.FoodIn(load) + load.Firewood);
        // ⚠️ D523's share, health or not: the larder evened by group (D1185's §4.3) was taken out at D1188 — it bought nothing on
        // Joe's saves and cost the unplayed openings their winters (`food-reaches-the-table.md §4.3`).
        int foodTaken = world.MoveFood(target.Store, villager.Carried, Smallest(foodShort, load, foodRoom));
        load -= foodTaken;

        // ⭐⭐ A TOP-UP ENDS WITH THE TRIP THAT FILLS THE LARDER (D422, Joe's loop). This trip
        // carries all the larder was short of — or all it has room for — so the run of trips is
        // over, here at the counter, not when the load lands. D372 cleared the flag only at
        // target, and a trip sized to the shortfall never gets there: the family eats while it is
        // carried home, lands a meal or two short, and that is worth another trip — one household
        // made 54 of them to close 116, bringing in about what it ate on the way. The next run
        // starts where the first did, at half a larder.
        if (foodTaken >= foodShort || foodTaken >= foodRoom)
        {
            household.ToppingUpFood = false;
        }

        // ⭐ THE LONG WALK IS COUNTED HERE, AT THE COUNTER (W14, `market-stand.md §5.4`) — once a collection, never per tick.
        if (foodTaken > 0)
        {
            world.WalkedToShop(household, villager, target);
        }

        // ⚠️ A FREE HAND, NOT A FREE TRIP. If food took the whole armful there is nothing left
        // to carry and this does nothing — the second trip is then carry capacity doing its
        // job (D32), which is the inequality distant households are supposed to feel, and not
        // something to optimise away.
        if (load <= 0)
        {
            return;
        }

        int firewoodShort = world.FirewoodWantedFor(household)
            - HeldOnceHome(world, household, villager, larder => larder.Firewood);

        // ⚠️ NO MORE THAN THE LARDER HAS ROOM FOR (D407). A larder's walls are shared by food and
        // firewood (D399), and a fetch took what the hearth wanted whether or not it would fit once
        // this trip's food was in — the rest stayed in the carrier's arms (D399's rule, nothing
        // destroyed), went foraging with them, and was set down at the granary, which takes no
        // firewood. Found by `AVillageWithRoomNeverSetsAnythingDown` once homes fetched firewood in
        // earnest (the last logs burn now).
        int room = foodRoom - foodTaken;
        int firewood = Smallest(firewoodShort, load, Smallest(target.Store.Firewood, room, room));
        if (firewood > 0 && target.Store.TryTake(Goods.Firewood, firewood))
        {
            villager.Carried.Receive(Goods.Firewood, firewood);
            if (foodTaken == 0)
            {
                world.WalkedToShop(household, villager, target);
            }
        }

        // The same end for the hearth's run (D422): all it was short of, or all there was room for.
        if (firewood >= firewoodShort || firewood >= room)
        {
            household.ToppingUpFirewood = false;
        }
    }


    /// <summary>
    /// Where a household shops: <b>the nearest market holding what they want, unless a storehouse
    /// holding it is nearer by more than <see cref="SimConfig.MarketDetourTicks"/>; a storehouse
    /// also when no market is reachable or none holds it</b> (D372, Joe; <i>nearby</i> given its
    /// number D670–D671).
    /// </summary>
    /// <remarks>
    /// <para>
    /// Joe: *"villagers should be going to the market and the marketer replenishes their market
    /// from the granary. the villagers should only go to the granary if there is no market nearby
    /// or the market doesnt have any food."* Nearest-of-any-store was §14.5's rule since D14, and
    /// with the granary beside the homes the market never won a trip — his *"bum rushing the
    /// granary"*. Two passes in one loop: a market beats any storehouse; among markets, or among
    /// storehouses, the nearest wins; unreachable never.
    /// </para>
    /// <para>
    /// ⭐ <b><i>Nearby</i> was built as <i>reachable</i>, and D668 measured a fifth of every adult's
    /// ticks as the shopping.</b> D670's sweep of ten of Joe's villages found two kinds of gap: a
    /// market standing beside the granary, 3–4 ticks further for most homes (D372's own layout —
    /// that market must keep winning), and a second granary built out among the homes, 5–17 ticks
    /// nearer for a few. So the margin: a stocked market still beats a storehouse up to
    /// <see cref="SimConfig.MarketDetourTicks"/> one-way ticks further (4), and beyond that the
    /// nearer storehouse wins. ⚠️ Not a fence (D201) — nobody is refused a walk; the margin only
    /// picks between two shops that both hold the good. 0 is nearest-first; a very large number
    /// is D372 as first built. The scrap tier below is untouched by it.
    /// </para>
    /// <para>
    /// ⛔⛔ <b>A SCRAP AT THE COUNTER IS NOT A STOCKED COUNTER.</b> A market "holding the good" is
    /// one holding <paramref name="aTripsWorth"/> of it — the shortfall, up to an armful — while a
    /// storehouse counts with a single unit, as it always did. Written as "any at all" this
    /// captured every trip for the three fish the last fetch left behind, and in a village living
    /// on the edge the granary's last armful was for ever in the marketer's arms on its way to a
    /// counter households then emptied a scrap at a time: the no-seam founding read 11 people
    /// against its control's 28 (`AFoundingThatPaintsNoSeamStillLives`), 23 against 31 with this.
    /// </para>
    /// <para>
    /// ⛔ <c>holding</c> is the caller's predicate because *"holds food"* is not
    /// *"holds produce"*: a granary holding nothing but fish <b>was not a source</b> once, so the
    /// errand never fired and the larders ran down in silence beside it (<see cref="FoodItWillGiveUp"/>).
    /// </para>
    /// </remarks>
    /// <summary>
    /// ⭐ Where a household fetches food from, from <paramref name="from"/>, for a trip of <paramref name="aTripsWorth"/> —
    /// the one rule the shopper walks by and the home card says (D744, `phase-5-exit-gate.md §4`), so the two never disagree.
    /// </summary>
    internal static StoreBuilding? FoodShopFrom(SimWorld world, GridPos from, int aTripsWorth) =>
        NearestShopHolding(world, from, aTripsWorth, (store, atLeast) => FoodItWillGiveUp(world, store) >= atLeast);

    /// <summary>
    /// ⭐ <see cref="FoodShopFrom(SimWorld, GridPos, int)"/> for a household that may be short of a food group (D1185,
    /// `food-reaches-the-table.md §4.2`, `health.md §5.7`): its shop as ever — unless it is short of a group (under
    /// <c>100 − health_plain_percent</c> of its larder, <paramref name="held"/> a count a group) and its shop does not hold enough of
    /// it, when the nearest store that does — and that holds a trip's worth of food, as a shop must (D1188) — takes the trip, if that
    /// walk is no more than <c>food_variety_detour_ticks</c> further.
    /// Short groups are tried least held first. ⚠️ Not a fence (D201): the margin only says how far a household goes for variety.
    /// </summary>
    internal static StoreBuilding? FoodShopFrom(SimWorld world, GridPos from, int aTripsWorth, int foodWanted, int[] held)
    {
        StoreBuilding? shop = FoodShopFrom(world, from, aTripsWorth);
        List<FoodGroup> shorts = world.GroupsShortIn(held);
        if (shorts.Count == 0)
        {
            return shop;
        }

        int shopCost = shop is null ? TravelCostField.Unreachable : world.TravelCost.TicksBetween(from, shop.Tile);
        for (int k = 0; k < shorts.Count; k++)
        {
            FoodGroup group = shorts[k];

            // Enough of it: what would lift the group off short, or the trip's worth if smaller — never less than one.
            int lift = (int)(((long)foodWanted * world.ShortUnderPercent + 99) / 100) - held[FoodGroups.Slot(group)];
            int enough = Math.Max(1, Math.Min(aTripsWorth, lift));
            if (shop is not null && world.GroupItWillGiveUp(shop, group) >= enough)
            {
                return shop;
            }

            StoreBuilding? nearest = null;
            int nearestCost = int.MaxValue;
            for (int i = 0; i < world.StoreBuildings.Count; i++)
            {
                StoreBuilding store = world.StoreBuildings[i];

                // ⛔ And a trip's worth of food, the shop's own test (D372; D1188): a store holding just enough of the group and
                // little else sent the Wrights' fetcher home with 24, on Joe's Willowdale, and the house starved.
                if (world.GroupItWillGiveUp(store, group) < enough || FoodItWillGiveUp(world, store) < aTripsWorth)
                {
                    continue;
                }

                int cost = world.TravelCost.TicksBetween(from, store.Tile);
                if (cost != TravelCostField.Unreachable && cost < nearestCost)
                {
                    nearestCost = cost;
                    nearest = store;
                }
            }

            if (nearest is not null && (shop is null || (long)nearestCost <= (long)shopCost + world.Config.FoodVarietyDetourTicks))
            {
                return nearest;
            }
        }

        return shop;
    }

    /// <summary>A household's food by group once home — the larder and what housemates are carrying in (D422's count, a group at a time).</summary>
    private static int[] HeldByGroupOnceHome(SimWorld world, Household household, Villager villager)
    {
        var held = new int[FoodGroups.Count];
        for (int g = 0; g < held.Length; g++)
        {
            FoodGroup group = FoodGroups.All[g];
            held[g] = HeldOnceHome(world, household, villager, pile => world.GroupIn(pile, group));
        }

        return held;
    }

    private static StoreBuilding? NearestShopHolding(
        SimWorld world, GridPos from, int aTripsWorth, Func<StoreBuilding, int, bool> holding)
    {
        // Three answers, in order: a market stocked for the trip; a storehouse with any at all; a
        // market with a scrap — the last so that a village whose only food is thirty fish at the
        // counter still eats them (the scrap rule alone read eight guards red for exactly that).
        // Between the first two, the margin (D671): a storehouse STOCKED FOR THE TRIP and nearer by
        // more than market_detour_ticks takes the trip from a stocked market. ⛔ Stocked, not "any at
        // all": written against `storehouse` the first time, a granary out among the homes holding
        // three fish took every trip from a full market four ticks further, and the five-valley
        // ledger lost two people to it — D372's scrap at the counter, moved to the granary.
        StoreBuilding? stockedMarket = null, storehouse = null, stockedStorehouse = null, scrapMarket = null;
        int stockedMarketCost = int.MaxValue, storehouseCost = int.MaxValue, stockedStorehouseCost = int.MaxValue,
            scrapMarketCost = int.MaxValue;

        for (int i = 0; i < world.StoreBuildings.Count; i++)
        {
            StoreBuilding store = world.StoreBuildings[i];
            if (!holding(store, 1))
            {
                continue;
            }

            int cost = world.TravelCost.TicksBetween(from, store.Tile);
            if (cost == TravelCostField.Unreachable)
            {
                continue;
            }

            if (store.Kind != StoreKind.Market)
            {
                Take(ref storehouse, ref storehouseCost);
                if (holding(store, aTripsWorth))
                {
                    Take(ref stockedStorehouse, ref stockedStorehouseCost);
                }
            }
            else if (holding(store, aTripsWorth))
            {
                Take(ref stockedMarket, ref stockedMarketCost);
            }
            else
            {
                Take(ref scrapMarket, ref scrapMarketCost);
            }

            void Take(ref StoreBuilding? best, ref int bestCost)
            {
                if (cost < bestCost)
                {
                    bestCost = cost;
                    best = store;
                }
            }
        }

        if (stockedMarket != null && stockedStorehouse != null
            && stockedMarketCost > stockedStorehouseCost + world.Config.MarketDetourTicks)
        {
            return stockedStorehouse;
        }

        return stockedMarket ?? storehouse ?? scrapMarket;
    }

    /// <summary>How much food this store is holding that it would actually hand over.</summary>
    private static int FoodItWillGiveUp(SimWorld world, StoreBuilding store)
    {
        IReadOnlyList<Goods> edible = world.GoodsCatalog.EdibleGoods;
        int food = 0;

        for (int i = 0; i < edible.Count; i++)
        {
            if (store.Gives(edible[i]))
            {
                food += store.Store[edible[i]];
            }
        }

        return food;
    }

    private static int Smallest(int a, int b, int c)
    {
        int smallest = a < b ? a : b;
        return smallest < c ? smallest : c;
    }

    /// <summary>
    /// Put down whatever they are carrying, into their own household's store —
    /// <b>except logs</b>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Logs are never household goods, and letting them become so is a leak that
    /// cannot drain.</b> A house is paid for by the whole village out of a warehouse (D25),
    /// and goods live in buildings (D30) — so `TryTakeBuildingTimber`, the woodcutter
    /// and every builder all read warehouses. Nothing anywhere reads
    /// <c>Household.Stockpile.Logs</c> except the state hash. A log that reaches a
    /// larder is dead for the rest of the run.
    /// </para>
    /// <para>
    /// <b>Measured, because it was killing villages.</b> A villager arrives home still
    /// holding timber whenever a trip is interrupted — the season turns, the yearly
    /// reshuffle takes their job, they stop to eat. Those armfuls accumulated: 240 logs
    /// frozen in two houses for twenty years while a construction site wanted 28 and a
    /// waiting couple wanted 30. Nobody starved and nobody froze; the village simply
    /// could not build, so no new household ever formed and it aged out with a full
    /// granary. This is D25's bug returning by a different road, and D30 was supposed
    /// to have closed it.
    /// </para>
    /// <para>
    /// So the timber stays in their arms and <see cref="ArriveAt"/> turns them round
    /// toward a warehouse. Keeping it on the villager rather than teleporting it is the
    /// point: goods move only by trips people make.
    /// </para>
    /// </remarks>
    private static void UnloadAtHome(SimWorld world, Villager villager)
    {
        if (!villager.IsCarrying)
        {
            return;
        }

        Stockpile larder = world.HouseKeptBy(villager).Stockpile;

        // Received, not produced — the lifetime counters mean "this household made
        // this much", and a fetch is goods changing hands (see Stockpile.Receive).
        // Food carried straight back from a gather IS production, though, so that
        // one is added rather than received.
        // ⛔⛔ TAKE ONLY WHAT THE LARDER ACTUALLY TOOK (D399). A larder has walls now, and this
        // line put the whole armful in and emptied the arms regardless — which with a cap
        // **destroys food**, the one thing `FoodConservationTests` exists to catch. What will not
        // fit stays in their hands; the caller turns anyone still holding something toward a store.
        villager.Carried.TryTake(Goods.Firewood, larder.Receive(Goods.Firewood, villager.CarriedFirewood));

        // ⛔ EVERY EDIBLE, NOT `Goods.Produce` — AND THE COMMENT BELOW IS WHY THIS WAS MISSED.
        // *"Everything else stays in their arms"* is the right rule for a log and the wrong
        // one for a fish, and it read as correct because the sentence is about TIMBER. So a
        // villager fetched fish from the granary, walked home, and **stood in the doorway
        // holding it** — the last link in the chain Joe spotted from the other end: *"I don't
        // see any fish in any home larders."*
        IReadOnlyList<Goods> edible = world.GoodsCatalog.EdibleGoods;
        for (int i = 0; i < edible.Count; i++)
        {
            int carried = villager.Carried[edible[i]];
            if (carried > 0)
            {
                villager.Carried.TryTake(edible[i], larder.Add(edible[i], carried));
            }
        }

        // ⭐ EVERYTHING ELSE STAYS IN THEIR ARMS, WHICH IS THE RULE THIS ALWAYS HELD FOR
        // TIMBER (D211). A larder is what a household eats and burns; a log in one is a log
        // nobody can spend, and so is a block of stone. The caller turns anyone still holding
        // something round toward a store.
        //
        // The degenerate case, handled rather than assumed away: a village with nowhere at all
        // to put a good has nowhere to send them, and sending them to a store that does not
        // exist would throw. Put it down and say so loudly — never silently (METHODOLOGY §4).
        for (int g = 0; g < villager.Carried.Slots; g++)
        {
            var goods = (Goods)g;
            int held = villager.Carried[goods];
            // ⛔ Nor a remedy (D961, D959's trap): it has a shelf, and `TryFetchARemedy` takes it home to a patient or back there.
            if (held == 0 || AnywhereToPut(world, goods) || goods == Goods.Remedy)
            {
                continue;
            }

            world.Log(
                LogLevel.Warn,
                "goods",
                $"{villager.Name} came home with {held} {world.GoodsCatalog.NameOf(goods)} and "
                + "the village has nowhere to put them, so they are stranded in the larder "
                + "where nothing can spend them. Build a stockpile or a warehouse.");

            villager.Carried.TryTake(goods, larder.Receive(goods, held));
        }
    }

    /// <summary>
    /// What a harvester could not carry away stays on the tile rather than ceasing to exist.
    /// </summary>
    /// <remarks>
    /// <para>
    /// D133. Called from both felling paths, which had drifted into two copies of the same
    /// arithmetic and the same leak. Goods move only by trips people make (D96) — so the
    /// remainder is set down where it fell, and the tidy-ground errand brings it in.
    /// </para>
    /// <para>
    /// <b>⭐ IT TAKES THE GOOD NOW RATHER THAN ASSUMING TIMBER (D211).</b> Both callers had
    /// already asked <c>world.Harvest</c> what the tile yields and then thrown the answer away
    /// unless it was <see cref="Goods.Logs"/> — which is precisely how a stone seam came to be
    /// spent for nothing.
    /// </para>
    /// </remarks>
    private static void LeaveTheRestOnTheGround(
        SimWorld world, GridPos where, Goods goods, int amount)
    {
        if (amount > 0)
        {
            world.SetDown(where, goods, amount);
        }
    }

    /// <summary>Is there anywhere in the village at all that will take this good?</summary>
    /// <remarks>
    /// <para>
    /// <b>⭐ IT ASKS WHAT IT NEEDS TO KNOW, WHICH IS NOT "IS THERE A WAREHOUSE" (D132).</b> This was
    /// <c>AnyShedStanding</c> and it compared <c>Kind == StoreKind.Warehouse</c> — so a village with
    /// a <b>storage pile and no warehouse</b> was told it had nowhere to put timber, and every
    /// interrupted trip emptied its armful into a larder where nothing can spend it. **A pile
    /// takes anything**; it is the one store that does.
    /// </para>
    /// <para>
    /// <b>Joe caught it in his own game:</b> <i>"even with no one cutting wood, and laborers
    /// clearing forest, I can barely get enough logs. Nothing extra is being built."</i> His
    /// village held <b>31 logs in store and 50 in the Thatcher household's larder</b> — more
    /// timber in one family's house than in the whole settlement — while the woodcutter sat
    /// idle for want of the six logs a batch needs. The felling was fine and the hauling was
    /// fine. This is the leak, and it is precisely the failure the comment above already
    /// describes ("240 logs frozen in two houses for twenty years"), returning through a
    /// predicate rather than through the code it guards.
    /// </para>
    /// <para>
    /// <c>Accepts</c> is the question every other timber path already asks —
    /// <see cref="SimWorld.LogsInWarehouses"/> counts by it, <c>HaulOrSetDown</c> falls back to it
    /// (D76). This one place asked by name instead, and needed telling about each new kind of
    /// store. Asking "what will take this?" needs telling about none of them.
    /// </para>
    /// <para>
    /// <b>⭐ And it takes the good now rather than naming timber (D211)</b>, for the same reason
    /// one paragraph up: a villager can come home holding stone, and <c>Goods.Logs</c> would
    /// have answered a question nobody asked.
    /// </para>
    /// </remarks>
    private static bool AnywhereToPut(SimWorld world, Goods goods)
    {
        for (int i = 0; i < world.StoreBuildings.Count; i++)
        {
            if (world.StoreBuildings[i].Accepts(goods))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// A marketer picks up their armful — from a storehouse for the counter, from a producer's
    /// buffer for storage, or from a home with nobody left in it.
    /// </summary>
    /// <remarks>
    /// <b>What the load is for is derived from where they are standing</b>, so there is no flag
    /// on the villager that could be set and not cleared (D47's rule about bookkeeping state).
    /// A store building is uniquely the restock leg; a workplace is uniquely a buffer; a house is
    /// uniquely a stranded larder (D372 — the household legs that once shared these branches are
    /// gone).
    /// </remarks>
    private static void LoadForTheRound(SimWorld world, Villager villager)
    {
        // The cart's load out of a buffer or a dead larder (`handcart.md §13.3`), the counter's rule.
        int load = SchoolGives.Load(world.Config, villager, world.Config.CarryCapacity) * (villager.CartForTheWorks ? world.Config.CartArmfuls : 1);

        // Standing at a storehouse: the counter's own load (§14.8, D197).
        for (int i = 0; i < world.StoreBuildings.Count; i++)
        {
            StoreBuilding store = world.StoreBuildings[i];
            if (store.Tile == villager.Tile)
            {
                LoadForTheMarket(world, villager, store);
                return;
            }
        }

        // ⭐ OR STANDING AT A WORKPLACE WHOSE BUFFER THEY CAME FOR (§3.2a, D171).
        //
        // ⛔ THIS IS THE HALF THAT WOULD HAVE BEEN MISSED, AND D144 IS THE RECORD OF MISSING
        // IT. *"A control tested at its predicate and never at its deposit is a control nobody
        // has tested."* Where it goes is the existing path and deliberately not a new one:
        // falling out of this method carrying something ends in `HaulingToStore` →
        // `HaulOrSetDown` → the nearest storage with room (D370). A second store-finding rule
        // here would be D145's *two ways to do the thing*.
        //
        // ⛔⛔ WHATEVER IS EDIBLE, NOT `Goods.Produce`: a hut holding three hundred fish was once
        // asked for produce, and the marketer went home empty-handed for ever.
        for (int i = 0; i < world.Workplaces.Count; i++)
        {
            Workplace workplace = world.Workplaces[i];
            if (workplace.IsSite || workplace.Tile != villager.Tile)
            {
                continue;
            }

            // ⭐ The good that sent the marketer (D664): a food, or the hides — one kind of store per armful (D420).
            TakeTheArmfulThatSentThem(world, villager, workplace, load, intoStorage: false);
            break;
        }

        // Otherwise they are standing at a home, collecting what it does not need —
        // the direction that unsticks a dead family's larder (spec §14.3).
        for (int i = 0; i < world.Households.Count; i++)
        {
            Household household = world.Households[i];
            if (household.HomeTile != villager.Tile)
            {
                continue;
            }

            // Only ever from a house with nobody in it — see PlanMarketErrand for the
            // village this killed when it also took "surplus" from living families.
            if (world.LivingMembersOf(household) > 0)
            {
                break;
            }

            // Everything, because there is nobody left to keep any of it for.
            int food = world.MoveFood(household.Stockpile, villager.Carried, load);

            int fuel = Smallest(household.Stockpile.Firewood, load - food, household.Stockpile.Firewood);
            if (fuel > 0 && household.Stockpile.TryTake(Goods.Firewood, fuel))
            {
                villager.Carried.Receive(Goods.Firewood, fuel);
            }

            break;
        }

        // Empty-handed after all — whatever was here has gone. Reconsider next tick
        // rather than standing about; the errand is stale, not the job.
        villager.State = villager.IsCarrying
            ? VillagerState.HaulingToStore
            : VillagerState.Idle;
    }

    /// <summary>The leg that ends at a cart owner's door — the market's counter, or the post (`handcart.md §13.2`).</summary>
    /// <remarks>
    /// ⚠️ A hut's new cart walks in under the market's arrival too (`food-in-the-huts.md §5`, D965): <c>PutItInTheMarket</c> parks
    /// any works' cart at its own building's door, so a hut's walk-in of its own scored zero on the red-check and was deleted.
    /// </remarks>
    private static VillagerState StockingStateOf(Workplace works) =>
        works.Kind == JobKind.Merchant ? VillagerState.StockingThePost : VillagerState.StockingTheMarket;
}
