using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Sim.Systems;

public sealed partial class BehaviorSystem
{
    // ---------------------------------------------------------------
    //  The market (D14, spec §14)
    // ---------------------------------------------------------------

    /// <summary>One leg of a marketer's round, chosen cost-first from where they stand.</summary>
    /// <param name="Source">Where the goods are picked up — a storehouse for the counter, a dead family's larder, or a producer's buffer.</param>
    /// <param name="Goods">What is being moved.</param>
    /// <remarks>
    /// ⛔ NO LEG CARRIES ANYTHING TO A HOUSE (D372, Joe: *"deliveries go"*). The <c>HouseholdId</c>
    /// and <c>Delivering</c> this record carried from D14 to D371 went with the delivery leg;
    /// what the load is for is derived where it is picked up (<see cref="LoadForTheRound"/>).
    /// </remarks>
    internal readonly record struct MarketErrand(GridPos Source, Goods Goods);

    /// <summary>
    /// What a marketer does next.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>A marketer never walks empty-handed</b>, and that single rule is what the
    /// spec's "if the distances make sense" turned into (§14.2). Every leg is picked
    /// cost-first from wherever they are standing <em>right now</em> — the same
    /// principle the labour allocator uses (D15, D23), off the same travel-cost field.
    /// </para>
    /// <para>
    /// So "pick up food from the granary on the way back" is not a special case in
    /// here. After a delivery near the granary, the granary is simply the cheapest next
    /// stop. There is no detour to evaluate and no threshold to tune, because there is
    /// no round trip — only the next-cheapest useful leg.
    /// </para>
    /// </remarks>
    private static void WorkTheMarket(SimWorld world, Villager villager, Workplace job)
    {
        // ⭐ A HANDCART FOR THE MARKET (`handcart.md §13.2`; Joe, 2026-11-05: "one more owner of the same good") — the
        // household's errand one owner over, asked of the marketer when the market has none and they are free.
        if (TryFetchTheWorksCart(world, villager, job))
        {
            return;
        }

        // ⭐ A pusher deciding at the market's door parks its cart first (`handcart.md §13.2`): a round trip ends here.
        if (villager.CartForTheWorks && villager.PushingACart && villager.Tile == job.Tile)
        {
            ParkTheWorksCart(world, villager, job);
        }

        MarketErrand? next = PlanMarketErrand(world, villager);
        if (next is null)
        {
            // ⭐ THE MARKET'S CART GOES HOME WITH THEM (`handcart.md §13.2b`; Joe, 2026-11-06: "can the marketer take the cart
            // home with him at the end of the day so it's there at the beginning of the day?"): a pusher away from the market
            // with nothing left to carry for it — a haul that ended at the granary — pushes it home for the night rather than
            // back to the market's door (D693's empty leg), and tomorrow's errand leaves the doorstep carted. A pusher does
            // no spare work: a cart is parked at a door, never left on a heap's tile.
            if (villager.CartForTheWorks && villager.PushingACart)
            {
                GoHomeWithTheWorksCart(world, villager, job);
                return;
            }

            villager.WorkNote =
                $"Nothing to move — {job.Name} is stocked, and no larder or buffer wants clearing.";

            // ⭐ AND THEN SPARE WORK, AS A STOOD-DOWN FORAGER OR A WOODCUTTER WITH AN EMPTY YARD
            // TAKES IT (D372). The counter is an errand as long as the households draw from it,
            // so a village with one spare hand now keeps a marketer for good — and that hand
            // used to be the laborer who fetched a heap of logs off the ground. Ten logs lay a
            // year beside a pile with room for them (`AGoodTheShedRefusesStillReachesAStoreThatWillHaveIt`).
            if (!TryTidyGround(world, villager) && !TryHelpWithHarvest(world, villager))
            {
                // ⭐ And the day ends with the cart (`handcart.md §13.2b`): at the market's door with nothing to do the marketer
                // takes it home for the night; anywhere else they go home as before and the first leg (§13.2a) fetches it tomorrow.
                TakeTheWorksCart(world, villager, job);
                GoHomeWithTheWorksCart(world, villager, job);
            }

            return;
        }

        // ⭐ THE FIRST LEG (`handcart.md §13.2a`; Joe, 2026-11-06: "have the marketer's day begin with a walk to the market so the
        // cart gets used on nearly every trip"): an errand to run, the market's cart parked at its door, and the marketer not
        // there — at home after a rest, or at the store a haul ended at — walks to the market first and sets out from it with
        // the cart. D693 measured half the counter trips beginning away from the door and going on foot under §4's rule. No
        // cart, or a colleague out with it, and the errand starts here on foot, as before.
        if (villager.Tile != job.Tile && !villager.IsCarrying && !villager.PushingACart && TheWorksCartIsParked(world, job))
        {
            villager.WorkNote = string.Empty;
            villager.ErrandX = job.Tile.X;
            villager.ErrandY = job.Tile.Y;
            villager.State = VillagerState.WalkingToTheMarket;
            Travel(world, villager, job.Position, VillagerState.WalkingToTheMarket);
            return;
        }

        villager.WorkNote = string.Empty;
        villager.ErrandX = next.Value.Source.X;
        villager.ErrandY = next.Value.Source.Y;

        // ⭐ THE MARKET'S CART GOES WITH THEM, FROM THE MARKET'S DOOR (`handcart.md §13.2`; §4's rule one owner over): only an
        // errand that starts at the door takes it — a cart kept anywhere but the start of the trip costs a walk to get it.
        TakeTheWorksCart(world, villager, job);
        villager.State = VillagerState.CollectingForMarket;
        Travel(world, villager, next.Value.Source, VillagerState.CollectingForMarket);
    }

    /// <summary>
    /// Offer the leg that <b>puts something in the market</b> (`storage-and-distribution.md
    /// §14.8`, D197; §14.9, D372).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>The market is short of a good, and a bigger store has some.</b> No threshold and no
    /// detour arithmetic — one more useful thing to carry, offered on cost like every other leg
    /// (§14.2).
    /// </para>
    /// <para>
    /// <b>⛔ NEVER SOURCED FROM THE MARKET ITSELF</b>, which would be a marketer carrying a load
    /// out of a building and back into it for ever. The store it takes from is the nearest one
    /// holding the good that is <em>not</em> this market.
    /// </para>
    /// <para>
    /// <b>The target is the counter's own limit</b> (D372) — the player's number for this market
    /// and this good, or the derived <c>MarketStockWanted</c> when they have not said — read
    /// through <see cref="SimWorld.CounterShortOf"/>, the one predicate the labour quota reads too.
    /// The derived default is what stops the market quietly becoming the real store as the
    /// village grows, which is the failure `market_stock_per_household` exists to prevent.
    /// </para>
    /// </remarks>
    private static void OfferMarketRestock(
        SimWorld world, Villager villager, ref MarketErrand? best, ref int bestCost)
    {
        // ⭐⭐ THE EMPTIEST SHELF FIRST (Joe, D601) — the good furthest below its counter limit, as a share of the limit
        // (per mille, integers), and only between goods equally short does the nearer store win. Cost-first alone let
        // the nearest good win every trip while every limit stood far above what was held: Joe's market held 545 of the
        // village's 620 firewood, and no meat, with 2,500 in the granaries.
        int bestShare = int.MaxValue;

        // ⭐ A plan, writing nothing: what the village knows is held still through it (D1284) — this was 85 % of the behaviour
        // system's time on the clean playthrough, every market's room for every good asking what the village knows of every good.
        using SimWorld.KnowledgeHold held = world.HoldWhatTheVillageKnows();

        // ⭐⭐ THEIR OWN COUNTER FIRST (W14, `market-stand.md §5.2`, Joe's call 1, D852). While the counter of the market
        // this marketer works at wants stocking, only its shelves are offered; once it is at its limits, every market's
        // are, as D601 had it. ⛔ Without it a stall out among the far houses stood with its keeper seated and its shelf
        // empty — the emptiest shelf of ANY market chose the good, the load went to the counter nearest the granary, and
        // Oakhaven's far families walked past it more often than they had walked with no stall (§4.3). With one market a
        // village the two readings are the same counter, which is why no village without a second market moves.
        // ⚠️ THE PLAN IS THE WHOLE RULE: the load already goes to their own counter — `StockingTheMarket` walks to their
        // workplace and `PutItInTheMarket` puts it on the counter they stand at. A first cut also sent a marketer's OTHER
        // loads (a buffer, a dead larder) to their own counter in `StoreForTheLoad`, and moved a one-market village
        // (`MarketTests.TheMarketKeepsLardersFromRunningDry`): that path takes the nearest STORE of any kind with room.
        StoreBuilding? own = OwnCounterOf(world, villager);
        if (own is not null && !world.CounterWantsStocking(own))
        {
            own = null;
        }

        for (int i = 0; i < world.StoreBuildings.Count; i++)
        {
            StoreBuilding market = world.StoreBuildings[i];
            if (market.Kind != StoreKind.Market || market.Store.IsFull || (own is not null && market != own))
            {
                continue;
            }

            Goods[] carried = MarketGoodsIn(world);
            for (int g = 0; g < carried.Length; g++)
            {
                Goods goods = carried[g];

                // ⭐⭐ TO THE COUNTER'S LIMIT, NOT TO WHAT THE BUILDING HOLDS — and room for a whole
                // armful, in the shape D165 had to learn on the farm: room for a fraction of a
                // load is not room, and taking it turns one walk into two. Filling the capacity
                // once had a marketer hauling stock for twenty households to a village of five.
                // ⭐ Asked of the world (D185): the same question `MarketersWanted` counts.
                if (!world.CounterShortOf(market, goods))
                {
                    continue;
                }

                // ⛔ FROM STORAGE, NEVER FROM A COUNTER (D372). A market is not a source for a
                // market — that was a load carried out of one shop and into another for ever.
                StoreBuilding? source = NearestStorageHolding(world, villager.Tile, goods);
                if (source is null)
                {
                    continue;
                }

                int cost = world.TravelCost.TicksBetween(villager.Tile, source.Tile);
                int share = market.Store[goods] * 1000 / Math.Max(1, world.MarketStockLimit(market, goods));
                if (share > bestShare || (share == bestShare && cost >= bestCost))
                {
                    continue;
                }

                bestShare = share;
                bestCost = cost;
                best = new MarketErrand(source.Tile, goods);
            }
        }
    }

    /// <summary>Food and firewood — what a market is allowed to hold (D141's filter aside).</summary>
    /// <summary>
    /// What a market is allowed to hold and move — <b>read from the catalogue, not typed here</b>.
    /// </summary>
    /// <remarks>
    /// ⛔⛔ <b>THIS WAS <c>{ Goods.Produce, Goods.Firewood }</c>, AND FISH COULD NEVER REACH A
    /// MARKET</b> (2026-09-03). Worse, <see cref="LoadForTheMarket"/> looped over this array and
    /// then branched <c>if (goods == Goods.Produce) … else … Goods.Firewood</c> inside the loop — so
    /// a third good would have been **picked up as itself and put down as firewood**. *A
    /// two-element array and a two-armed branch agree with each other right up until there are
    /// three.*
    /// </remarks>
    private static Goods[] MarketGoodsIn(SimWorld world)
    {
        var carried = new List<Goods>();
        for (int id = 0; id < world.GoodsCatalog.Count; id++)
        {
            var goods = (Goods)id;
            if (world.GoodsCatalog.StoredBy(goods, StoreKind.Market))
            {
                carried.Add(goods);
            }
        }

        return carried.ToArray();
    }

    /// <summary>
    /// Take an armful for the market's own store (`storage-and-distribution.md §14.8`, D197).
    /// </summary>
    /// <remarks>
    /// <b>Which good is re-derived here rather than carried through the walk</b>, so a load can
    /// never be picked up for a shortage that was filled while the marketer was walking. Whole
    /// armfuls only — D165's rule, learned on the farm: <em>room for a fraction of a load is not
    /// room</em>, and taking it turns one walk into two.
    /// </remarks>
    private static void LoadForTheMarket(SimWorld world, Villager villager, StoreBuilding source)
    {
        StoreBuilding? market = TheMarketNearest(world, villager.Tile);
        if (market is null || ReferenceEquals(market, source))
        {
            GoHome(world, villager);
            return;
        }

        // ⭐ THE CART IS WHAT A CART BUYS, FOR THE COUNTER TOO (`handcart.md §13.3`): with the market's handcart in hand the
        // load is `cart_armfuls` armfuls — whole armfuls only, as many as the counter's room allows (D165's rule, the cart's
        // size); on foot the one armful it always was. `carry_capacity` is untouched (D537).
        int armful = world.Config.CarryCapacity;
        int load = SchoolGives.Load(world.Config, villager, armful) * (villager.CartForTheWorks ? world.Config.CartArmfuls : 1);

        Goods[] carried = MarketGoodsIn(world);
        // ⭐ Held still through the reading (D1284): the loop's one write, the take, is its last step — it returns after it.
        using SimWorld.KnowledgeHold held = world.HoldWhatTheVillageKnows();
        for (int g = 0; g < carried.Length; g++)
        {
            Goods goods = carried[g];

            // Room under THIS counter's limit (D372), by the one door (D612): the limit less what it holds, within the room.
            int room = market.RoomFor(goods);

            if (!market.Accepts(goods) || room < armful)
            {
                continue;
            }

            int take = Smallest(load, HeldOf(source.Store, goods), room - (room % armful));
            if (take <= 0 || !source.Store.TryTake(goods, take))
            {
                continue;
            }

            // ⛔ THE GOOD THAT WAS ACTUALLY TAKEN. This was an if/else over food and firewood
            // inside a loop over the market's goods — correct while there were exactly two, and a
            // silent corruption the moment there were three: a load of fish would have been taken
            // from the source and received as FIREWOOD.
            villager.Carried.Receive(goods, take);

            villager.State = VillagerState.StockingTheMarket;
            return;
        }

        // The shortage filled itself while they walked. Nothing taken, nothing owed.
        GoHome(world, villager);
    }

    /// <summary>
    /// Put the armful into the market's own store — the end of the restock leg (§14.8, D197).
    /// </summary>
    /// <remarks>
    /// <b>Whatever will not fit goes on by the ordinary path</b> (<see cref="HaulOrSetDown"/>),
    /// which ends in a heap on the ground rather than in goods leaving the world (D96). That
    /// should not happen — the leg is only offered when the market has room for a whole armful —
    /// but *"should not happen"* is exactly what D96 and D144 both destroyed goods on.
    /// </remarks>
    private static void PutItInTheMarket(SimWorld world, Villager villager)
    {
        StoreBuilding? market = TheMarketNearest(world, villager.Tile);

        if (market is not null)
        {
            // ⛔ EVERY GOOD THE MARKET STORES, NOT TWO BY NAME (D348). This deposited produce
            // and firewood and nothing else, while `LoadForTheMarket` loads whatever the market's
            // row says it holds — so an armful of wheat bound for market would have been
            // carried in, not put down, and walked back out again.
            for (int g = 0; g < world.GoodsCatalog.Count; g++)
            {
                var goods = (Goods)g;
                if (villager.Carried[goods] > 0 && world.GoodsCatalog.StoredBy(goods, StoreKind.Market))
                {
                    villager.Carried.TryTake(goods, market.Put(goods, villager.Carried[goods]));
                }
            }
        }

        // ⭐ AND THE MARKET'S CART IS PARKED AT ITS DOOR (`handcart.md §13.2`) — the counter is where its round trip ends.
        if (villager.CartForTheWorks && WorkplaceOf(world, villager) is Workplace works)
        {
            ParkTheWorksCart(world, villager, works);
        }

        // ⭐ AND THE MARKETER STANDS AT THE COUNTER FOR THE TICK THEY STOCK IT (D373) — this
        // went straight to `Decide`, and the next errand's first step, in the arrival's tick.
        villager.State = villager.IsCarrying ? VillagerState.HaulingToStore : VillagerState.Idle;
    }

    /// <summary>Households with somebody still living in them.</summary>
    /// <remarks>
    /// <b>Live count, not the roster</b> — a market should not keep stock for families that no
    /// longer exist, which is the same rule <c>WorkGroundAllowanceFor</c> applies to a farm's
    /// hands (D86).
    /// </remarks>
    /// <summary>The nearest market store, or null where the village has none.</summary>
    private static StoreBuilding? TheMarketNearest(SimWorld world, GridPos from)
    {
        StoreBuilding? best = null;
        int bestCost = int.MaxValue;

        for (int i = 0; i < world.StoreBuildings.Count; i++)
        {
            StoreBuilding store = world.StoreBuildings[i];
            if (store.Kind != StoreKind.Market)
            {
                continue;
            }

            int cost = world.TravelCost.Cost(from, store.Tile);
            if (cost != TravelCostField.Unreachable && cost < bestCost)
            {
                bestCost = cost;
                best = store;
            }
        }

        return best;
    }

    /// <summary>The nearest storehouse holding this good — never a counter (D372).</summary>
    private static StoreBuilding? NearestStorageHolding(SimWorld world, GridPos from, Goods goods)
    {
        StoreBuilding? best = null;
        int bestCost = int.MaxValue;

        for (int i = 0; i < world.StoreBuildings.Count; i++)
        {
            StoreBuilding store = world.StoreBuildings[i];
            if (!store.IsStorage || HeldOf(store.Store, goods) <= 0)
            {
                continue;
            }

            int cost = world.TravelCost.Cost(from, store.Tile);
            if (cost != TravelCostField.Unreachable && cost < bestCost)
            {
                bestCost = cost;
                best = store;
            }
        }

        return best;
    }

    /// <summary>
    /// The cheapest useful leg from where this marketer is standing, or null.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐⭐ THE COUNTER FIRST (D372, Joe: <em>"the marketer replenishes their market from the
    /// granary"</em>).</b> The restock leg was offered LAST from D197 to D371 — *"once houses are
    /// full"* — behind the deliveries to homes that no longer exist. The market is the shop the
    /// households walk to now, so stocking it is the marketer's first job, not their slack-time
    /// one; then a dead family's larder (§14.3 *in*, D34's promise that no larder is stranded);
    /// then, with nothing more pressing, a producer's buffer to storage (D370).
    /// </para>
    /// <para>
    /// <b>⛔ NO LEG TO A HOUSE.</b> The *out* leg — a store to a household below target,
    /// `DeliveringToHome`, `HandOverAtHome`, and D161's *"a farm counts, but only if it happens
    /// to be nearer"* comparison that fed it — is deleted, not switched off. §14.4's *"switch the
    /// market off and the village survives"* is unchanged and stays the acceptance test: a market
    /// is convenience, never lives.
    /// </para>
    /// <para>
    /// Each stage is sequential, not offered on cost against the others, because they are in
    /// order of what the shop is for. Within a stage the cheapest source from here wins, in id
    /// order on a tie (D15).
    /// </para>
    /// </remarks>
    /// <remarks>Internal for one guard (D601): what a marketer would carry next, asked from where they stand.</remarks>
    internal static MarketErrand? PlanMarketErrand(SimWorld world, Villager villager)
    {
        MarketErrand? best = null;
        int bestCost = int.MaxValue;

        // ⭐⭐ A SWOLLEN FOOD HUT FIRST WHILE THE SHELVES ARE THIN (`food-in-the-huts.md §3`, Joe's "7", D964). Joe's Ravenscar
        // starved the Fullers beside 1,914 meat in the lodge, the shelves at 318: the counter was stocked first and the lodge
        // reached only "when nothing more pressing" (D370) — which, with the families short, it is. D370's carriers are
        // unchanged (the producer, then the marketer); only the marketer's order, and only while the shelves are thin.
        if (world.TheShelvesAreThin(world.Config.MarketHutsFirstPerHead))
        {
            for (int i = 0; i < world.Workplaces.Count; i++)
            {
                Workplace hut = world.Workplaces[i];
                // ⭐ Every swollen buffer, not three named kinds (D1184, `food-reaches-the-table.md §3.2`): the barn's cull and the farm's reap
                // are food the village cannot eat until it is carried, as the lodge's catch is.
                if (world.BufferIsSwollen(hut) && world.BufferWorthClearing(hut)
                    && !world.SomebodyIsClearing(hut.Tile)
                    && world.GoodWorthClearing(hut) is Goods food && world.GoodsCatalog.Edible(food))
                {
                    Offer(hut.Tile, food);
                }
            }

            if (best is not null)
            {
                return best;
            }
        }

        OfferMarketRestock(world, villager, ref best, ref bestCost);

        // IN: goods in a house with nobody left in it — the stranded larder D34 left behind,
        // which nothing else in the sim can reach.
        //
        // ONLY empty houses. Collecting "surplus" from a living household was the obvious
        // generalisation and it wrecked the village: a home sits above target every time its
        // forager walks in the door, so marketers stripped families the moment they got ahead,
        // carried it off, and the households fetched it straight back. Pure churn — and worse,
        // the granary stopped filling, so the birth gate never opened and the settlement died
        // out at five people. A trader moves what nobody is using, not what somebody has just
        // earned. Only a house can strand goods: a homeless family has no shelf for anything to
        // sit on.
        if (best is null)
        {
            for (int i = 0; i < world.Households.Count; i++)
            {
                Household household = world.Households[i];
                if (world.LivingMembersOf(household) > 0 || household.HomeTile is not GridPos larder)
                {
                    continue;
                }

                if (world.FoodIn(household.Stockpile) > 0)
                {
                    Offer(larder, Goods.Produce);
                }
                else if (household.Stockpile.Firewood > 0)
                {
                    Offer(larder, Goods.Firewood);
                }
            }
        }

        // ⭐ THE BUFFERS LAST — when nothing is more pressing (D370, Joe: *"the marketer (when
        // they have nothing more pressing)"*), and never one somebody is already walking to
        // (the producer clears their own first).
        //
        // ⭐ THE CONDITION IS DERIVED, NOT TUNED (D16, D171): a buffer is worth clearing exactly
        // when it can no longer take a whole armful — which is precisely when `HaulTheHarvest`
        // stops choosing it. Asked of the world (D185) so that `MarketersWanted` counts the same
        // errand: it used to be two lines here and nowhere else, and the village never staffed
        // anybody to run this leg.
        if (best is null)
        {
            for (int i = 0; i < world.Workplaces.Count; i++)
            {
                Workplace workplace = world.Workplaces[i];
                if (!world.BufferWorthClearing(workplace) || world.SomebodyIsClearing(workplace.Tile))
                {
                    continue;
                }

                // ⛔ WHAT THE BUFFER ACTUALLY HOLDS, NOT `Goods.Produce` (2026-09-03): a marketer
                // once walked to a hut brimming with fish and collected nothing, because the errand
                // had asked for something that was not there. The same question the errand's
                // predicate asked — food first, then a hide (D420).
                if (world.GoodWorthClearing(workplace) is Goods holding)
                {
                    Offer(workplace.Tile, holding);
                }
            }
        }

        return best;

        void Offer(GridPos source, Goods goods)
        {
            int cost = world.TravelCost.TicksBetween(villager.Tile, source);
            if (cost < bestCost)
            {
                bestCost = cost;
                best = new MarketErrand(source, goods);
            }
        }
    }

    /// <summary>The nearest store that has some of this good, or null.</summary>
    private static StoreBuilding? NearestStoreHolding(SimWorld world, GridPos from, Goods goods)
    {
        StoreBuilding? best = null;
        int bestCost = int.MaxValue;

        for (int i = 0; i < world.StoreBuildings.Count; i++)
        {
            StoreBuilding store = world.StoreBuildings[i];
            if (!store.Gives(goods) || HeldOf(store.Store, goods) <= 0)
            {
                continue;
            }

            int cost = world.TravelCost.TicksBetween(from, store.Tile);
            if (cost < bestCost)
            {
                bestCost = cost;
                best = store;
            }
        }

        return best;
    }

    /// <summary>
    /// How much of a good a store holds — <b>the indexer, which was always the right answer</b>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⛔ THIS WAS A HAND-WRITTEN SWITCH AND ITS DEFAULT ARM WAS WRONG</b> (D210):
    /// <c>Goods.Produce =&gt; store.Food, Goods.Logs =&gt; store.Logs, _ =&gt; store.Firewood</c> —
    /// so *"how much stone?"*, *"how much iron?"* and *"how much in tools?"* all answered with
    /// <b>the firewood count</b>.
    /// </para>
    /// <para>
    /// <b>It was latent rather than live, and that was traced rather than assumed.</b> All six
    /// callers reach it only with food, logs or firewood today — the three it got right. It would
    /// have gone live the moment a builder asked for stone, which is exactly what multi-material
    /// building costs bring (`content-inventory.md` finding 2). *A bug that is unreachable today
    /// and becomes reachable with the next feature is still a bug; it is just one nobody has met.*
    /// </para>
    /// <para>
    /// <b>⭐ And <see cref="Stockpile"/> has had <c>this[Goods]</c> the whole time</b>, handling
    /// every good correctly — the helper you need may already exist. Kept as a named method rather
    /// than inlined at six call sites so the reasoning above has somewhere to live.
    /// </para>
    /// </remarks>
    private static int HeldOf(Stockpile store, Goods goods) => store[goods];
}
