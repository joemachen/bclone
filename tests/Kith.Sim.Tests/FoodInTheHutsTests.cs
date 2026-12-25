using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Logging;
using Kith.Sim.Systems;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

/// <summary>
/// Food in the huts — <c>specs/food-in-the-huts.md</c> (D964–D965). Joe's Ravenscar: the Fullers starved beside 1,914 meat in
/// the lodge, the shelves at 318. Piece A: the marketers go to a swollen food hut first while the shelves are thin (§3), and the
/// hut's card and the season's log say where the food is (§4).
/// </summary>
public sealed class FoodInTheHutsTests
{
    private readonly ITestOutputHelper _output;

    public FoodInTheHutsTests(ITestOutputHelper output) => _output = output;

    private static SimConfig Config => VillageFixtures.Village with { StartingHouseholds = 4 };

    /// <summary>
    /// A settled village with a lodge holding <paramref name="meat"/>, a marketer seated at the market, every store's food taken
    /// out and <paramref name="shelves"/> produce put back in a granary (a storehouse holding food, so the counter has a restock
    /// to offer), and the counter empty.
    /// </summary>
    private static (SimLoop Loop, Workplace Lodge, Villager Marketer, StoreBuilding Granary) APose(SimConfig config, int meat, Func<SimWorld, int> shelves)
    {
        SimLoop loop = SimFactory.CreatePhase0(config, new InMemoryLogSink());
        SimWorld world = loop.World;
        Workplace lodge = HuntingTests.RaiseALodgeFor(world);
        loop.Step(config.TicksPerYear + 1);
        return Pose(world, lodge, meat, shelves, loop);
    }

    private static (SimLoop Loop, Workplace Lodge, Villager Marketer, StoreBuilding Granary) Pose(
        SimWorld world, Workplace lodge, int meat, Func<SimWorld, int> shelves, SimLoop loop)
    {
        foreach (StoreBuilding store in world.StoreBuildings)
        {
            foreach (Goods goods in world.GoodsCatalog.EdibleGoods)
            {
                store.Store.TakeAll(goods);
            }
        }

        StoreBuilding granary = world.StoreBuildings.First(s => s.Kind == StoreKind.Granary);
        int put = shelves(world);
        Assert.Equal(put, granary.Put(Goods.Produce, put));
        Assert.Equal(put, world.FoodInGranaries());

        // ⭐ 7E (D1246): a year's hunting left venison, boar or wildfowl in the lodge too — the pose is "the lodge holds this much
        // meat", so every edible good is taken out of it first, as the stores' are above.
        foreach (Goods goods in world.GoodsCatalog.EdibleGoods)
        {
            lodge.Store.TakeAll(goods);
        }

        lodge.Store.Add(Goods.Meat, meat);

        Workplace market = world.Workplaces.First(w => w.Kind == JobKind.Marketer && !w.IsSite);
        Villager marketer = world.Villagers.First(v => v.Alive && v.CanWork && v.WorkplaceId != lodge.Id);
        marketer.WorkplaceId = market.Id;
        if (!market.WorkerIds.Contains(marketer.Id))
        {
            market.WorkerIds.Add(marketer.Id);
        }

        // Nobody walking to the lodge already: the marketer's claim is one a hut (D370).
        foreach (Villager villager in world.Villagers)
        {
            // ⭐ A marketer collecting at the lodge is a claim too (`SomebodyIsClearing`): after 7E's year one was walking there (D1246).
            if (villager.State is VillagerState.ClearingABuffer or VillagerState.CollectingForMarket)
            {
                villager.State = VillagerState.Idle;
                villager.ErrandX = 0;
                villager.ErrandY = 0;
            }
        }

        return (loop, lodge, marketer, granary);
    }

    private static int JustUnder(SimWorld world, int perHead) => world.Population * perHead - 1;

    private static int AtTheLine(SimWorld world, int perHead) => world.Population * perHead;

    private const int Swollen = 2_000; // the lodge holds 2,700 (`hunting_lodge_buffer`): half or more is swollen

    // ---------------------------------------------------------------
    //  §3 — the marketers first
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐⭐ §3: the shelves a unit under 15 a head and the lodge swollen — the marketer's errand is the lodge's meat, ahead of
    /// a counter that wants stocking from a granary that holds food.
    /// </summary>
    [Fact]
    public void WhileTheShelvesAreThinAMarketerGoesToASwollenHutFirst()
    {
        (SimLoop loop, Workplace lodge, Villager marketer, StoreBuilding granary) =
            APose(Config, Swollen, w => JustUnder(w, w.Config.MarketHutsFirstPerHead));
        SimWorld world = loop.World;
        Assert.True(world.BufferIsSwollen(lodge), "the premise: the lodge is swollen");
        Assert.True(granary.Store[Goods.Produce] > 0, "the premise: a storehouse holds food for the counter");

        BehaviorSystem.MarketErrand? next = BehaviorSystem.PlanMarketErrand(world, marketer);
        _output.WriteLine($"{marketer.Name} plans {next?.Goods} from ({next?.Source.X},{next?.Source.Y}); lodge at {lodge.Tile}");

        Assert.Equal(lodge.Tile, next?.Source);
        Assert.Equal(Goods.Meat, next?.Goods);
    }

    /// <summary>§3: at the line the old order stands — the counter first, from the granary.</summary>
    [Fact]
    public void WithTheShelvesAtTheLineTheCounterComesFirst()
    {
        (SimLoop loop, Workplace lodge, Villager marketer, StoreBuilding granary) =
            APose(Config, Swollen, w => AtTheLine(w, w.Config.MarketHutsFirstPerHead));
        SimWorld world = loop.World;

        BehaviorSystem.MarketErrand? next = BehaviorSystem.PlanMarketErrand(world, marketer);
        _output.WriteLine($"{marketer.Name} plans {next?.Goods} from ({next?.Source.X},{next?.Source.Y})");

        Assert.NotNull(next);
        Assert.NotEqual(lodge.Tile, next!.Value.Source);
        Assert.Equal(granary.Tile, next.Value.Source);
    }

    /// <summary>§3: at nought the rule is off — the thin shelves and the swollen lodge, and the counter still comes first.</summary>
    [Fact]
    public void AtNoughtTheMarketersKeepTheOldOrder()
    {
        (SimLoop loop, Workplace lodge, Villager marketer, StoreBuilding granary) =
            APose(Config with { MarketHutsFirstPerHead = 0 }, Swollen, _ => 10);
        SimWorld world = loop.World;

        BehaviorSystem.MarketErrand? next = BehaviorSystem.PlanMarketErrand(world, marketer);

        Assert.NotNull(next);
        Assert.Equal(granary.Tile, next!.Value.Source);
        Assert.NotEqual(lodge.Tile, next.Value.Source);
    }

    /// <summary>§3: a hut below half is not swollen, and waits its turn as before.</summary>
    [Fact]
    public void AHutBelowHalfIsNotFirst()
    {
        (SimLoop loop, Workplace lodge, Villager marketer, StoreBuilding granary) =
            APose(Config, 1_000, w => JustUnder(w, w.Config.MarketHutsFirstPerHead));
        SimWorld world = loop.World;
        Assert.False(world.BufferIsSwollen(lodge), "the premise: below half");

        BehaviorSystem.MarketErrand? next = BehaviorSystem.PlanMarketErrand(world, marketer);

        Assert.Equal(granary.Tile, next?.Source);
    }

    /// <summary>§3: a hut somebody is already walking to is never the marketer's (D370's one claim).</summary>
    [Fact]
    public void NeverAHutSomebodyIsClearing()
    {
        (SimLoop loop, Workplace lodge, Villager marketer, StoreBuilding granary) =
            APose(Config, Swollen, w => JustUnder(w, w.Config.MarketHutsFirstPerHead));
        SimWorld world = loop.World;
        Villager other = world.Villagers.First(v => v.Alive && v.CanWork && v.Id != marketer.Id);
        other.State = VillagerState.ClearingABuffer;
        other.ErrandX = lodge.Tile.X;
        other.ErrandY = lodge.Tile.Y;
        Assert.True(world.SomebodyIsClearing(lodge.Tile));

        BehaviorSystem.MarketErrand? next = BehaviorSystem.PlanMarketErrand(world, marketer);

        Assert.Equal(granary.Tile, next?.Source);
    }

    // ---------------------------------------------------------------
    //  §4 — the warning
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐ §4: the warning holds with the shelves a unit under 10 a head and the lodge swollen, and names the lodge; at the line,
    /// with the lodge below half, or at nought, it does not.
    /// </summary>
    [Fact]
    public void TheWarningHoldsOnlyWhileTheShelvesAreThinBesideASwollenHut()
    {
        (SimLoop loop, Workplace lodge, _, _) = APose(Config, Swollen, w => JustUnder(w, w.Config.HutWarningPerHead));
        SimWorld world = loop.World;
        Assert.Same(lodge, world.FoodWaitingInAHut());

        (SimLoop atLine, _, _, _) = APose(Config, Swollen, w => AtTheLine(w, w.Config.HutWarningPerHead));
        Assert.Null(atLine.World.FoodWaitingInAHut());

        (SimLoop belowHalf, _, _, _) = APose(Config, 1_000, w => JustUnder(w, w.Config.HutWarningPerHead));
        Assert.Null(belowHalf.World.FoodWaitingInAHut());

        (SimLoop off, _, _, _) = APose(Config with { HutWarningPerHead = 0 }, Swollen, _ => 0);
        Assert.Null(off.World.FoodWaitingInAHut());
    }

    /// <summary>
    /// ⭐ §4: the lodge's card leads with the warning — the shelves, the people, what waits here, who carries it, and what
    /// would bring it in — and says what it said before once the shelves are filled.
    /// </summary>
    [Fact]
    public void TheHutsCardSaysWhereTheFoodIs()
    {
        (SimLoop loop, Workplace lodge, _, StoreBuilding granary) = APose(Config, Swollen, w => JustUnder(w, w.Config.HutWarningPerHead));
        SimWorld world = loop.World;
        world.WorkshopLearned = true; // a handcart is offered only to a village that can make one (D1381)

        string note = world.SwollenBufferNote(lodge);
        _output.WriteLine(note);
        Assert.StartsWith($"Only {world.FoodInGranaries().Grouped()} food on the shelves for {world.Population} people", note);
        Assert.Contains("2,000 waiting here", note);
        Assert.Contains("More hands here, a handcart for it, or a granary beside it, would bring it in.", note); // no cart yet (§5)
        string who = lodge.WorkerIds.Count switch
        {
            0 => "nobody is carrying it in",
            1 => $"{world.FindVillager(lodge.WorkerIds[0])!.Name} carries it in alone",
            _ => "carry it in",
        };
        Assert.Contains(who, note);

        granary.Put(Goods.Produce, world.Population * world.Config.HutWarningPerHead);
        Assert.StartsWith("Working — 2,000 waiting to be carried in", world.SwollenBufferNote(lodge));
    }

    /// <summary>§4: who carries it in, by the seats filled — one by name and alone, two by name, nobody said so.</summary>
    [Fact]
    public void TheCardNamesWhoCarriesItIn()
    {
        (SimLoop loop, Workplace lodge, _, _) = APose(Config, Swollen, _ => 0);
        SimWorld world = loop.World;
        var hands = world.Villagers.Where(v => v.Alive && v.CanWork).Take(2).ToList();
        Assert.Equal(2, hands.Count);

        lodge.WorkerIds.Clear();
        Assert.Contains("— nobody is carrying it in.", world.SwollenBufferNote(lodge));

        lodge.WorkerIds.Add(hands[0].Id);
        Assert.Contains($"— {hands[0].Name} carries it in alone.", world.SwollenBufferNote(lodge));

        lodge.WorkerIds.Add(hands[1].Id);
        Assert.Contains($"— {hands[0].Name} and {hands[1].Name} carry it in.", world.SwollenBufferNote(lodge));
    }

    /// <summary>
    /// ⭐ §4: at a season's turn with the warning holding, one Warning line in the log naming the hut and the shelves — and none
    /// at nought.
    /// </summary>
    [Theory]
    [InlineData(10, 1)]
    [InlineData(0, 0)]
    public void TheSeasonsTurnSaysWhereTheFoodIs(int perHead, int lines)
    {
        var sink = new InMemoryLogSink(LogLevel.Info);
        SimConfig config = Config with { HutWarningPerHead = perHead };
        SimLoop loop = SimFactory.CreatePhase0(config, sink);
        SimWorld world = loop.World;
        Workplace lodge = HuntingTests.RaiseALodgeFor(world);
        loop.Step(config.TicksPerYear + 1);
        ulong season = (ulong)config.TicksPerDay * (ulong)config.DaysPerSeason;
        while (world.Tick % season != 0UL) // the systems see the tick before it advances (`SimLoop`)
        {
            loop.Step(1);
        }

        Pose(world, lodge, 2_600, _ => 0, loop);
        sink.Clear();
        loop.Step(1);

        var said = sink.Entries.Where(e => e.Message.StartsWith("The food is waiting in the huts", StringComparison.Ordinal)).ToList();
        foreach (LogEntry e in said)
        {
            _output.WriteLine(e.ToString());
        }

        Assert.Equal(lines, said.Count);
        if (lines > 0)
        {
            Assert.Equal(LogCategory.Warning, said[0].Category);
            Assert.Contains($"in the {lodge.Name}", said[0].Message);
        }

        // And not again the next day: once a season.
        sink.Clear();
        loop.Step(config.TicksPerDay);
        Assert.DoesNotContain(sink.Entries, e => e.Message.StartsWith("The food is waiting in the huts", StringComparison.Ordinal));
    }

    // ---------------------------------------------------------------
    //  §5 — the hut's own cart (D965)
    // ---------------------------------------------------------------

    /// <summary>The hunters of a lodge (the fixture seats three).</summary>
    private static List<Villager> HuntersOf(SimWorld world, Workplace lodge) =>
        lodge.WorkerIds.Select(id => world.FindVillager(id)!).Where(v => v.Alive).ToList();

    private static bool PushingTheHutsCart(Villager v) => v.CartForTheWorks && v.PushingACart;

    /// <summary>
    /// ⭐ §5: a lodge with no cart, a store racking handcarts — a hunter walks for one and pushes it to the lodge, where it is
    /// parked with every trip in it (a new cart's walk in wears none).
    /// </summary>
    [Fact]
    public void ALodgeFetchesItsOwnCart()
    {
        (SimLoop loop, Workplace lodge, _, _) = APose(Config, Swollen, w => JustUnder(w, 15));
        SimWorld world = loop.World;
        Assert.Equal(0, lodge.HandcartUses);
        world.StoreBuildings.First(s => s.Kind == StoreKind.Warehouse).Store.Add(Goods.Handcart, 20);

        bool pushedIn = false;
        for (int t = 0; t < 240 && lodge.HandcartUses == 0; t++)
        {
            loop.Step(1);
            pushedIn |= HuntersOf(world, lodge).Any(h => h.CartForTheWorks && h.State == VillagerState.PushingAHandcart);
        }

        _output.WriteLine($"the lodge's cart: {lodge.HandcartUses} trips, pushed in by a hunter: {pushedIn}");
        Assert.True(pushedIn, "a hunter pushes the new cart in");
        Assert.True(lodge.HandcartUses >= world.Config.HandcartUses - 1, $"parked with its trips in it ({lodge.HandcartUses})");
    }

    /// <summary>§5: the fisher's branch fetches the fishing hut's cart as the hunter's does the lodge's.</summary>
    [Fact]
    public void AFishingHutFetchesItsOwnCart()
    {
        SimLoop loop = SimFactory.CreatePhase0(Config, new InMemoryLogSink());
        SimWorld world = loop.World;
        loop.Step(Config.TicksPerYear + 1);
        Workplace fishery = FishingTests.RaiseAFishery(world);
        world.SetJobLimit(JobKind.Fisher, 1);
        LabourAllocator.TakeUpSlack(world);
        Assert.NotEmpty(fishery.WorkerIds);
        world.StoreBuildings.First(s => s.Kind == StoreKind.Warehouse).Store.Add(Goods.Handcart, 20);

        bool pushedIn = false;
        for (int t = 0; t < 240 && fishery.HandcartUses == 0; t++)
        {
            loop.Step(1);
            pushedIn |= fishery.WorkerIds.Any(id => world.FindVillager(id) is { CartForTheWorks: true, State: VillagerState.PushingAHandcart });
        }

        Assert.True(pushedIn, "the fisher pushes the new cart in");
        Assert.True(fishery.HandcartUses > 0);
    }

    /// <summary>
    /// ⭐⭐ §5: with the lodge's cart parked and the lodge swollen, a hunter takes it at the door and carries
    /// <c>cart_armfuls</c> armfuls of meat — then pushes it back to the lodge with empty arms, where it is parked, a trip worn.
    /// Never two at once, never out hunting, and never home with the hunter.
    /// </summary>
    [Fact]
    public void AHunterCarriesThreeArmfulsWithTheLodgesCartAndPushesItBack()
    {
        (SimLoop loop, Workplace lodge, _, _) = APose(Config, Swollen, w => JustUnder(w, 15));
        SimWorld world = loop.World;
        SimConfig c = world.Config;
        lodge.HandcartUses = c.HandcartUses;
        int load = c.CarryCapacity * c.CartArmfuls;
        bool aCartLoad = false; // a schooled hand packs fuller (D761): three of their own armfuls

        int biggest = 0, pushersAtOnce = 0, wentBack = 0, worn = 0, hunting = 0, homeWithIt = 0;
        var last = new Dictionary<int, VillagerState>();
        for (int t = 0; t < 480; t++)
        {
            int usesBefore = lodge.HandcartUses;
            loop.Step(1);
            worn += Math.Max(0, usesBefore - lodge.HandcartUses);
            List<Villager> hunters = HuntersOf(world, lodge);
            pushersAtOnce = Math.Max(pushersAtOnce, hunters.Count(PushingTheHutsCart));
            foreach (Villager h in hunters)
            {
                if (PushingTheHutsCart(h))
                {
                    biggest = Math.Max(biggest, h.Carried[Goods.Meat]);
                    aCartLoad |= h.Carried[Goods.Meat] == SchoolGives.Load(c, h, c.CarryCapacity) * c.CartArmfuls;
                    if (h.State is VillagerState.TravelingToGame or VillagerState.Hunting) { hunting++; }
                    if (h.State == VillagerState.Resting && h.Tile == world.HomePlaceOf(h)) { homeWithIt++; }
                    if (h.State == VillagerState.ClearingABuffer && !h.IsCarrying
                        && last.GetValueOrDefault(h.Id) == VillagerState.HaulingToStore)
                    {
                        wentBack++;
                        Assert.Equal("pushing the hut's handcart back", h.DescribeState());
                    }
                }

                last[h.Id] = h.State;
            }
        }

        _output.WriteLine($"biggest load {biggest} (cart {load}), pushers at once {pushersAtOnce}, back to the lodge {wentBack}, "
            + $"trips worn {worn}, hunting with it {hunting}, resting at home with it {homeWithIt}");
        Assert.True(aCartLoad, $"a load of {c.CartArmfuls} of the hunter's own armfuls (biggest {biggest})");
        Assert.True(biggest >= load, "more than two armfuls");
        Assert.Equal(1, pushersAtOnce);
        Assert.True(wentBack > 0, "the cart goes back to the lodge after a haul");
        Assert.True(worn > 0, "a round trip wears the cart a use");
        Assert.Equal(0, hunting);
    }

    /// <summary>
    /// §5: a hunter pulled away with the lodge's cart — at home with it, deciding afresh — takes it back to the lodge before
    /// anything else, where it is parked (`Decide`'s works-first clause). Not left at their door for good.
    /// </summary>
    [Fact]
    public void APusherPulledAwayTakesTheCartBack()
    {
        (SimLoop loop, Workplace lodge, _, _) = APose(Config, 0, w => JustUnder(w, 15));
        SimWorld world = loop.World;
        lodge.HandcartUses = world.Config.HandcartUses;
        Villager hunter = HuntersOf(world, lodge)[0];
        hunter.Position = world.HomePoint(hunter);
        hunter.State = VillagerState.Idle;
        hunter.ActionTicksRemaining = 0;
        hunter.CartForTheWorks = true;
        hunter.PushingACart = true;

        bool atTheLodgeWithIt = false;
        for (int t = 0; t < 120 && hunter.CartForTheWorks; t++)
        {
            loop.Step(1);
            atTheLodgeWithIt |= hunter.CartForTheWorks && hunter.Tile == lodge.Tile;
        }

        Assert.False(hunter.CartForTheWorks, "the cart is parked again");
        Assert.True(atTheLodgeWithIt, "it went back to the lodge");
        Assert.Equal(world.Config.HandcartUses - 1, lodge.HandcartUses);
    }

    /// <summary>§5: a lodge holding one armful is cleared on foot — a cart is for a load, never an armful.</summary>
    [Fact]
    public void NeverTakenForOneArmful()
    {
        (SimLoop loop, Workplace lodge, _, _) = APose(Config, 0, w => JustUnder(w, 15));
        SimWorld world = loop.World;
        lodge.HandcartUses = world.Config.HandcartUses;
        lodge.Store.Add(Goods.Meat, world.Config.CarryCapacity);
        Villager hunter = HuntersOf(world, lodge)[0];
        hunter.State = VillagerState.ClearingABuffer;
        hunter.ErrandX = lodge.Tile.X;
        hunter.ErrandY = lodge.Tile.Y;

        bool carried = false;
        for (int t = 0; t < 120 && !carried; t++)
        {
            loop.Step(1);
            if (hunter.Carried[Goods.Meat] > 0)
            {
                carried = true;
                Assert.False(PushingTheHutsCart(hunter), "one armful goes on foot");
            }
        }

        Assert.True(carried, "the premise: the hunter carried the armful");
        Assert.Equal(world.Config.HandcartUses, lodge.HandcartUses);
    }

    /// <summary>
    /// ⭐⭐ §5a (D1280, Joe: <i>"Build (A)"</i>): Ravenscar's fish heap in miniature. The lodge swollen and its cart parked, the one
    /// storage that takes meat with room for 30 — nobody empties the lodge of more than the stores have room for at that moment,
    /// and the rest stays in the lodge. It took the cart's 240 and set 210 down at the granary's door. No marketers: theirs is
    /// the counter's errand, which §5a leaves as it was. ⚠️ The ground is written out, not asserted: two carriers can still
    /// meet one gap (a laborer's armful and the cart, §5a), which the next test's carry-back covers for the hut's own workers.
    /// </summary>
    [Fact]
    public void AHutIsEmptiedOnlyAsFarAsTheStoresHaveRoom()
    {
        (SimLoop loop, Workplace lodge, Villager marketer, StoreBuilding granary) = APose(Config, Swollen, w => JustUnder(w, 15));
        SimWorld world = loop.World;
        lodge.HandcartUses = world.Config.HandcartUses;
        Assert.True(world.SetJobLimit(JobKind.Marketer, 0).Allowed);
        foreach (Workplace market in world.Workplaces.Where(w => w.Kind == JobKind.Marketer))
        {
            market.WorkerIds.Clear();
        }

        marketer.WorkplaceId = 0;
        foreach (StoreBuilding store in world.StoreBuildings.Where(s => s.IsStorage && !ReferenceEquals(s, granary)))
        {
            Assert.True(world.SetStoreAccepts(store, Goods.Meat, false).Allowed, $"{store.Kind} set not to take meat");
        }

        const int room = 30;
        granary.Put(Goods.Produce, granary.RoomFor(Goods.Meat) - room);
        Assert.Equal(room, granary.RoomFor(Goods.Meat));
        Assert.Equal(0, world.OnTheGround(Goods.Meat));

        int mostOnTheGround = 0, loads = 0, overRoom = 0, mostTaken = 0;
        for (int t = 0; t < 480; t++)
        {
            int roomBefore = world.StorageRoomFor(Goods.Meat); // room can open within the tick (a family takes food out first)
            int inTheLodgeBefore = lodge.Store[Goods.Meat];
            var heldBefore = world.Villagers.ToDictionary(v => v.Id, v => v.Carried[Goods.Meat]);
            loop.Step(1);
            mostOnTheGround = Math.Max(mostOnTheGround, world.OnTheGround(Goods.Meat));
            foreach (Villager v in world.Villagers.Where(v => v.Alive && v.Tile == lodge.Tile && heldBefore.GetValueOrDefault(v.Id) == 0))
            {
                int taken = v.Carried[Goods.Meat];
                if (taken > 0 && lodge.Store[Goods.Meat] < inTheLodgeBefore)
                {
                    loads++;
                    mostTaken = Math.Max(mostTaken, taken);
                    overRoom += taken > Math.Max(roomBefore, world.StorageRoomFor(Goods.Meat)) ? 1 : 0;
                }
            }
        }

        _output.WriteLine($"{loads} loads out of the lodge, the biggest {mostTaken}, {overRoom} over the room storage had; most meat on the "
            + $"ground {mostOnTheGround}; in the granary {granary.Store[Goods.Meat]}, left in the lodge {lodge.Store[Goods.Meat]} of {Swollen}");
        Assert.True(loads > 0 && granary.Store[Goods.Meat] > 0, "the premise: the lodge was emptied into the granary");
        Assert.Equal(0, overRoom);
        Assert.True(lodge.Store[Goods.Meat] > 0, $"the rest stays in the lodge ({lodge.Store[Goods.Meat]})");
    }

    /// <summary>
    /// ⭐⭐ §5a's other half (D1280): a hunter clears an armful from the lodge while the granary has room for it, and the room is
    /// gone before they arrive — the granary filled on the way, as Ravenscar's tidiers filled it, so they find it full at its door;
    /// or set not to take meat at all, so they learn it on the walk — and the load goes back into the lodge, not onto the ground
    /// (D96/D370's last resort, kept for laborers). At the turn it is still counted against the limit, and the card says why.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AHutWorkersLoadWithNowhereToGoGoesBackIntoTheHut(bool noStoreTakesIt)
    {
        (SimLoop loop, Workplace lodge, _, StoreBuilding granary) = APose(Config, 0, w => JustUnder(w, 15));
        SimWorld world = loop.World;
        Assert.True(world.SetJobLimit(JobKind.Marketer, 0).Allowed);
        foreach (StoreBuilding store in world.StoreBuildings.Where(s => s.IsStorage && !ReferenceEquals(s, granary)))
        {
            Assert.True(world.SetStoreAccepts(store, Goods.Meat, false).Allowed);
        }

        int armful = world.Config.CarryCapacity;
        lodge.Store.Add(Goods.Meat, armful);
        Villager hunter = HuntersOf(world, lodge)[0];
        hunter.State = VillagerState.ClearingABuffer;
        hunter.ErrandX = lodge.Tile.X;
        hunter.ErrandY = lodge.Tile.Y;

        bool tookIt = false, setNot = false, atTheDoor = false, turned = false, sawItSaid = false, countedAtTheTurn = false;
        int mostOnTheGround = 0, broughtBack = 0;
        for (int t = 0; t < 360 && !(tookIt && lodge.Store[Goods.Meat] > 0 && !hunter.IsCarrying); t++)
        {
            VillagerState was = hunter.State;
            int heldBefore = world.HeldAgainstItsLimit(Goods.Meat), carriedBefore = hunter.Carried[Goods.Meat];
            loop.Step(1);
            tookIt |= hunter.Carried[Goods.Meat] > 0;
            if (noStoreTakesIt && !setNot && tookIt && hunter.Tile != lodge.Tile)
            {
                setNot = true; // on the walk, out of the lodge's door
                Assert.True(world.SetStoreAccepts(granary, Goods.Meat, false).Allowed);
            }

            if (tookIt)
            {
                granary.Put(Goods.Produce, granary.RoomFor(Goods.Produce)); // the room is gone while they walk, and stays gone
            }

            atTheDoor |= tookIt && hunter.Tile == granary.Tile;
            mostOnTheGround = Math.Max(mostOnTheGround, world.OnTheGround(Goods.Meat));
            if (hunter.State == VillagerState.ClearingABuffer && hunter.Carried[Goods.Meat] > 0)
            {
                sawItSaid |= hunter.DescribeState() == "taking it back to the hut — no store has room";
                broughtBack = hunter.Carried[Goods.Meat]; // a hungry hunter may eat from it on the way (D10)
                if (was == VillagerState.HaulingToStore)
                {
                    // The turn: the one tick the load changes errand. Whatever they ate is gone; the rest is still held.
                    turned = true;
                    countedAtTheTurn = world.HeldAgainstItsLimit(Goods.Meat) == heldBefore - (carriedBefore - broughtBack);
                }
            }
        }

        _output.WriteLine($"no store takes it {noStoreTakesIt}: took it {tookIt}, at the granary's door {atTheDoor}, turned {turned}, most on the "
            + $"ground {mostOnTheGround}, brought back {broughtBack}, back in the lodge {lodge.Store[Goods.Meat]}, the hunter {hunter.State} "
            + $"holding {hunter.Carried[Goods.Meat]}");
        Assert.True(tookIt && turned, "the premise: the hunter took the armful, set off with it and turned back");
        Assert.True(noStoreTakesIt || atTheDoor, "the premise: with the granary full, they found it so at its door");
        Assert.Equal(0, mostOnTheGround);
        Assert.True(broughtBack > 0, "the premise: they walked back holding it");
        Assert.Equal(broughtBack, lodge.Store[Goods.Meat]);
        Assert.True(sawItSaid, "the walk back says why");
        Assert.True(countedAtTheTurn, "the load turned back still counts against the limit");
    }

    /// <summary>§5: a pusher who loses the seat leaves the cart where it counts — back at the lodge, its trips untouched.</summary>
    [Fact]
    public void ASeatLostLeavesTheCartAtTheHut()
    {
        (SimLoop loop, Workplace lodge, _, _) = APose(Config, Swollen, w => JustUnder(w, 15));
        SimWorld world = loop.World;
        lodge.HandcartUses = world.Config.HandcartUses;
        Villager? pusher = null;
        for (int t = 0; t < 240 && pusher is null; t++)
        {
            loop.Step(1);
            pusher = HuntersOf(world, lodge).FirstOrDefault(PushingTheHutsCart);
        }

        Assert.NotNull(pusher);
        int uses = lodge.HandcartUses;
        lodge.WorkerIds.Remove(pusher!.Id);
        pusher.WorkplaceId = 0;
        for (int t = 0; t < 40 && pusher.CartForTheWorks; t++)
        {
            loop.Step(1);
        }

        Assert.False(pusher.CartForTheWorks);
        Assert.False(pusher.PushingACart);
        Assert.Equal(uses, lodge.HandcartUses);
    }

    /// <summary>
    /// §5: the lodge and the fishing hut own a cart, the forager's hut does not; and the carpenter counts a lodge with none
    /// (`LabourQuota.HandcartsWanted`), as it counts the market.
    /// </summary>
    [Fact]
    public void TheLodgeAndTheFishingHutOwnACartAndTheCarpenterCountsThem()
    {
        (SimLoop loop, Workplace lodge, _, _) = APose(Config, Swollen, _ => 0);
        SimWorld world = loop.World;
        Assert.True(lodge.IsAHutCartOwner);
        Assert.True(lodge.IsACartOwner);
        Workplace fishery = FishingTests.RaiseAFishery(world);
        Assert.True(fishery.IsAHutCartOwner);
        Workplace forage = FoodChainTests.RaiseA(world, BuildingKind.GathererHut);
        Assert.Equal(JobKind.Forager, forage.Kind);
        Assert.False(forage.IsACartOwner);

        int wanted = LabourQuota.HandcartsWanted(world);
        lodge.HandcartUses = world.Config.HandcartUses;
        Assert.Equal(wanted - 1, LabourQuota.HandcartsWanted(world));
    }

    /// <summary>§4 with §5: the card offers a handcart only while the hut has none.</summary>
    [Fact]
    public void TheWarningOffersACartOnlyWhileTheHutHasNone()
    {
        (SimLoop loop, Workplace lodge, _, _) = APose(Config, Swollen, _ => 0);
        SimWorld world = loop.World;
        world.WorkshopLearned = false;
        Assert.EndsWith("More hands here, or a granary beside it, would bring it in.", world.SwollenBufferNote(lodge)); // nobody can make one yet (D1381)
        world.WorkshopLearned = true;
        Assert.EndsWith("More hands here, a handcart for it, or a granary beside it, would bring it in.", world.SwollenBufferNote(lodge));
        lodge.HandcartUses = 1;
        Assert.EndsWith("More hands here, or a granary beside it, would bring it in.", world.SwollenBufferNote(lodge));
    }

    /// <summary>
    /// ⭐⭐ §5b (the economy review's F8, D1304): a fisher casts only when the hut can take the whole catch. With the hut unable to
    /// take the next one and no store set to take fish, they stand down and say why — nothing cast, nothing on the grass. With a store
    /// with room, the hut is carried in instead — and so it is when an iron tool lifts the catch over one load, with the hut "full" for
    /// the catch but not by a load's measure. And from an empty hut, they fill it to the brim and stop there.
    /// </summary>
    [Theory]
    [InlineData(true, false, false)]
    [InlineData(true, true, false)]
    [InlineData(true, true, true)]
    [InlineData(false, false, false)]
    public void AFisherCastsOnlyWhatTheHutCanTake(bool hutFull, bool aStoreHasRoom, bool anIronTool)
    {
        SimLoop loop = SimFactory.CreatePhase0(Config, new InMemoryLogSink());
        SimWorld world = loop.World;
        loop.Step(Config.TicksPerYear + 1);
        Workplace fishery = FishingTests.RaiseAFishery(world);
        Assert.True(world.SetJobLimit(JobKind.Fisher, 1).Allowed);
        Assert.True(world.SetJobLimit(JobKind.Marketer, 0).Allowed);
        LabourAllocator.TakeUpSlack(world);
        Villager fisher = world.FindVillager(Assert.Single(fishery.WorkerIds))!;
        world.StockLimits.Set(Goods.Fish, 1_000_000); // the village wants fish, so only the hut and the stores decide
        if (anIronTool)
        {
            fisher.ToolGood = Goods.IronTools;
            fisher.ToolUses = 50;
            Assert.True(world.NextCatchOf(fisher) > world.Config.FishYield, $"the premise: the tool lifts the catch over a load ({world.NextCatchOf(fisher)})");
        }

        foreach (StoreBuilding store in world.StoreBuildings.Where(s => s.IsStorage))
        {
            store.Store.TakeAll(Goods.Fish);
            if (!aStoreHasRoom)
            {
                Assert.True(world.SetStoreAccepts(store, Goods.Fish, false).Allowed);
            }
        }

        Assert.Equal(aStoreHasRoom, world.SomewhereToPut(Goods.Fish));
        fishery.Store.TakeAll(Goods.Fish);
        if (hutFull)
        {
            fishery.Store.Add(Goods.Fish, fishery.Store.FreeSpace - world.NextCatchOf(fisher) + 1);
        }

        int inTheHut = fishery.Store[Goods.Fish], onTheGround = world.OnTheGround(Goods.Fish);
        bool cast = false, said = false, waited = false;
        int mostOnTheGround = onTheGround;
        for (int t = 0; t < world.Config.TicksPerYear / 4; t++)
        {
            loop.Step(1);
            cast |= fisher.State == VillagerState.Fishing;
            said |= fisher.WorkNote.StartsWith("The hut is full and the catch has nowhere to go — no store is set to take it", StringComparison.Ordinal);
            waited |= fisher.WorkNote.StartsWith("The hut is full — waiting", StringComparison.Ordinal);
            mostOnTheGround = Math.Max(mostOnTheGround, world.OnTheGround(Goods.Fish));
        }

        _output.WriteLine($"hut full {hutFull}, a store with room {aStoreHasRoom}, an iron tool {anIronTool}: cast {cast}, said {said}, waited {waited} ('{fisher.WorkNote}'), the hut "
            + $"{inTheHut} -> {fishery.Store[Goods.Fish]} of {fishery.Store.Capacity}, in the stores {world.InStores(Goods.Fish)}, on the ground "
            + $"{onTheGround} -> most {mostOnTheGround}");
        Assert.Equal(onTheGround, mostOnTheGround);
        if (hutFull && !aStoreHasRoom)
        {
            Assert.False(cast, "a catch that will not fit is never cast");
            Assert.True(said, "the stood-down fisher says why");
            Assert.Equal(inTheHut, fishery.Store[Goods.Fish]);
        }
        else if (hutFull)
        {
            Assert.True(world.InStores(Goods.Fish) > 0, "the hut is carried in");
            Assert.False(waited, "by the fisher, at once — never stood down waiting for somebody else to carry it");
        }
        else
        {
            Assert.True(cast, "an empty hut is fished into");
            Assert.True(world.TheNextCatchWillNotFit(fishery, fisher), $"filled to the brim ({fishery.Store[Goods.Fish]})");
            Assert.True(said, "and then stood down, saying why");
        }
    }

    /// <summary>The two numbers ship as measured, and neither may be negative (§3, §4).</summary>
    [Fact]
    public void TheNumbersShipAsMeasured()
    {
        SimConfig c = ShippedConfig.Load();
        Assert.Equal(15, c.MarketHutsFirstPerHead);
        Assert.Equal(10, c.HutWarningPerHead);
        Assert.Throws<SimConfigException>(() => (c with { MarketHutsFirstPerHead = -1 }).Validate());
        Assert.Throws<SimConfigException>(() => (c with { HutWarningPerHead = -1 }).Validate());
    }
}
