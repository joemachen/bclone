using System.Text.Json.Nodes;
using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Logging;
using Kith.Sim.Persistence;
using Kith.Sim.Systems;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

/// <summary>
/// Food reaches the table — <c>specs/food-reaches-the-table.md</c> (D1183–). Joe's Willowdale, Year 65: 21,600 meat in barn 1's
/// buffer with no room, so never swollen and carried by nobody but the herdsman; it met the meat row and stood the hunters down. §3:
/// every food buffer has room and drains — one swollen rule, a laborer's carry with one claim a hut, the cull waiting on room.
/// </summary>
public sealed class FoodReachesTheTableTests
{
    private readonly ITestOutputHelper _output;

    public FoodReachesTheTableTests(ITestOutputHelper output) => _output = output;

    /// <summary>An established village with a barn raised outright, its herd and pasture, and nobody carrying anything.</summary>
    private static (SimLoop Loop, Workplace Barn) ABarn(int head = 6)
    {
        SimLoop loop = SimFactory.CreatePhase0(ShippedConfig.Established(), new InMemoryLogSink());
        Workplace barn = HerdTests.RaiseABarn(loop.World);
        HerdTests.GivePasture(loop.World, barn, 40);
        barn.HerdKind = 0;
        barn.HerdHead = head;
        return (loop, barn);
    }

    private static void NobodyClearing(SimWorld world)
    {
        foreach (Villager villager in world.Villagers)
        {
            if (villager.State is VillagerState.ClearingABuffer or VillagerState.CollectingForMarket)
            {
                villager.State = VillagerState.Idle;
                villager.ErrandX = 0;
                villager.ErrandY = 0;
            }
        }
    }

    /// <summary>A grown villager made a laborer: unseated, empty-handed, idle where they stand.</summary>
    private static Villager ALaborer(SimWorld world, int skip = 0)
    {
        Villager v = world.Villagers.Where(x => x.Alive && x.CanWork && !x.IsPupil).Skip(skip).First();
        if (world.FindWorkplace(v.WorkplaceId) is Workplace job)
        {
            job.WorkerIds.Remove(v.Id);
        }

        v.WorkplaceId = 0;
        v.Carried.TakeAll(Goods.Meat);
        v.State = VillagerState.Idle;
        Assert.True(v.IsLaborer, "the premise: a laborer");
        Assert.False(v.IsCarrying, "the premise: empty-handed");
        return v;
    }

    // ---------------------------------------------------------------
    //  §3.1 — every food buffer has room
    // ---------------------------------------------------------------

    /// <summary>⭐ §3.1: a barn's own buffer has the row's room — the lodge's number, 2,700 — not <see cref="int.MaxValue"/>.</summary>
    [Fact]
    public void TheBarnsBufferHasRoom()
    {
        (SimLoop loop, Workplace barn) = ABarn();
        Assert.Equal(loop.World.Config.BarnStoreCap, barn.Store.Capacity);
        Assert.Equal(2700, barn.Store.Capacity);
    }

    /// <summary>⛔ §3.1: a row whose trade puts food in its own buffer and states no room is refused at load.</summary>
    [Fact]
    public void AFoodBufferWithNoRoomIsRefused()
    {
        SimConfigException refused = Assert.Throws<SimConfigException>(() => ShippedConfig.Load().WithBuilding(BuildingKind.Barn, row => row with { LocalStoreCap = 0 }).Validate());
        _output.WriteLine(refused.Message);
        Assert.Contains("barn", refused.Message, StringComparison.Ordinal);
        Assert.Contains("local_store_cap", refused.Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// ⭐ §3.1: a barn saved with no room (every barn until D1184) takes its row's when the save opens — and keeps every unit of
    /// the 21,600 it holds; it takes no more while it is over.
    /// </summary>
    [Fact]
    public void ABarnSavedWithNoRoomTakesItsRowsRoomAndKeepsItsMeat()
    {
        (SimLoop loop, Workplace barn) = ABarn();
        barn.Store.Capacity = int.MaxValue;
        barn.Store.Add(Goods.Meat, 21_600);

        JsonObject document = SaveGame.Capture(loop, "test", "now", "test");
        SimLoop opened = SaveGame.Load(JsonNode.Parse(SaveFile.TextOf(document))!.AsObject(), loop.World.Config, null);
        Workplace again = opened.World.Workplaces.Single(w => w.Id == barn.Id);

        Assert.Equal(2700, again.Store.Capacity);
        Assert.Equal(21_600, again.Store[Goods.Meat]);
        Assert.Equal(0, again.Store.Add(Goods.Meat, 300));
        Assert.Equal(21_600, again.Store[Goods.Meat]);
    }

    // ---------------------------------------------------------------
    //  §3.2 — one swollen rule
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐ §3.2: a barn holding half its room in food is swollen, and is the warning's hut while the shelves are thin — the barn is
    /// a food buffer like the lodge, not a kind left off a list.
    /// </summary>
    [Fact]
    public void ASwollenBarnIsAFoodBufferForTheWarning()
    {
        (SimLoop loop, Workplace barn) = ABarn();
        SimWorld world = loop.World;
        foreach (StoreBuilding store in world.StoreBuildings)
        {
            foreach (Goods goods in world.GoodsCatalog.EdibleGoods)
            {
                store.Store.TakeAll(goods);
            }
        }

        barn.Store.Add(Goods.Meat, 1_350);
        Assert.True(world.BufferIsSwollen(barn));
        Assert.Same(barn, world.FoodWaitingInAHut());
        Assert.Contains("1,350", world.FoodWaitingNote(barn), StringComparison.Ordinal);
    }

    /// <summary>§3.2: under half its room, not swollen — the anti-vacuity half.</summary>
    [Fact]
    public void ABarnUnderHalfIsNotSwollen()
    {
        (SimLoop loop, Workplace barn) = ABarn();
        barn.Store.Add(Goods.Meat, 1_349);
        Assert.False(loop.World.BufferIsSwollen(barn));
    }

    // ---------------------------------------------------------------
    //  §3.3 — a laborer carries a swollen buffer nobody is walking to
    // ---------------------------------------------------------------

    /// <summary>⭐ §3.3: a laborer with nothing better walks to a swollen barn — its tile is their errand.</summary>
    [Fact]
    public void ALaborerCarriesASwollenBufferNobodyIsWalkingTo()
    {
        (SimLoop loop, Workplace barn) = ABarn();
        SimWorld world = loop.World;
        barn.Store.Add(Goods.Meat, 2_000);
        NobodyClearing(world);
        Villager laborer = ALaborer(world);

        Assert.True(BehaviorSystem.TryCarryASwollenBufferForTest(world, laborer));
        Assert.Equal(VillagerState.ClearingABuffer, laborer.State);
        Assert.Equal(barn.Tile, new GridPos(laborer.ErrandX, laborer.ErrandY));
    }

    /// <summary>⭐ §3.3: one claim a hut — a second laborer does not follow the first (D370's seven).</summary>
    [Fact]
    public void OnlyOneLaborerWalksToAHut()
    {
        (SimLoop loop, Workplace barn) = ABarn();
        SimWorld world = loop.World;
        barn.Store.Add(Goods.Meat, 2_000);
        NobodyClearing(world);
        Villager first = ALaborer(world);
        Villager second = ALaborer(world, skip: 1);

        Assert.True(BehaviorSystem.TryCarryASwollenBufferForTest(world, first));
        Assert.False(BehaviorSystem.TryCarryASwollenBufferForTest(world, second));
        Assert.NotEqual(VillagerState.ClearingABuffer, second.State);
    }

    /// <summary>
    /// ⭐ §3.3, D1189 (Joe: <i>"b - more carriers"</i>): a buffer over its room — an old save's — takes one laborer per room's worth
    /// it holds, rounded up: 6,000 in a barn of 2,700 takes three at once and not a fourth; back at its room, one claim again.
    /// </summary>
    [Fact]
    public void ABufferOverItsRoomTakesACarrierPerRoomsWorth()
    {
        (SimLoop loop, Workplace barn) = ABarn();
        SimWorld world = loop.World;
        int room = barn.Store.Capacity;
        Assert.Equal(world.Config.BarnStoreCap, room);
        barn.Store.Capacity = int.MaxValue;
        barn.Store.Add(Goods.Meat, 6_000);
        barn.Store.Capacity = room;
        NobodyClearing(world);
        Villager[] laborers = Enumerable.Range(0, 4).Select(k => ALaborer(world, skip: k)).ToArray();

        Assert.True(BehaviorSystem.TryCarryASwollenBufferForTest(world, laborers[0]));
        Assert.True(BehaviorSystem.TryCarryASwollenBufferForTest(world, laborers[1]));
        Assert.True(BehaviorSystem.TryCarryASwollenBufferForTest(world, laborers[2]));
        Assert.False(BehaviorSystem.TryCarryASwollenBufferForTest(world, laborers[3]));

        NobodyClearing(world);
        barn.Store.TakeAll(Goods.Meat);
        barn.Store.Add(Goods.Meat, room);
        Assert.True(BehaviorSystem.TryCarryASwollenBufferForTest(world, laborers[0]));
        Assert.False(BehaviorSystem.TryCarryASwollenBufferForTest(world, laborers[1]));
    }

    /// <summary>
    /// ⭐ D1251 (`farmyard.md §5.3`, 7F's pig stall on Joe's Hollowmere): a barn whose kind is slaughtered takes a laborer for each
    /// whole quarter of its room held — full, four at once (the fixture's village has four hands, so the fifth is the rule's
    /// own count); three quarters, three and not a fourth; just over half, two and not a third; a quarter, one,
    /// and a pork short of it none — where a cattle barn as full keeps D1184's one claim.
    /// </summary>
    [Fact]
    public void ASlaughterBarnTakesACarrierPerQuarterOfItsRoom()
    {
        (SimLoop loop, Workplace barn) = ABarn(head: 4);
        SimWorld world = loop.World;
        int room = barn.Store.Capacity;
        barn.Store.Add(Goods.Pork, room);
        NobodyClearing(world);
        Villager[] laborers = Enumerable.Range(0, 4).Select(k => ALaborer(world, skip: k)).ToArray();

        Assert.Equal(1, world.CarriersAllowedAt(barn));
        Assert.True(BehaviorSystem.TryCarryASwollenBufferForTest(world, laborers[0]));
        Assert.False(BehaviorSystem.TryCarryASwollenBufferForTest(world, laborers[1]));

        NobodyClearing(world);
        barn.HerdKind = world.Config.Animals.Select((a, i) => (a, i)).Single(p => p.a.Name == "pig").i;
        for (int k = 0; k < 4; k++)
        {
            Assert.True(BehaviorSystem.TryCarryASwollenBufferForTest(world, laborers[k]), $"carrier {k + 1} of 4");
        }

        Assert.Equal(4, world.CarriersAllowedAt(barn));

        NobodyClearing(world);
        barn.Store.TakeAll(Goods.Pork);
        barn.Store.Add(Goods.Pork, room * 3 / 4);
        for (int k = 0; k < 3; k++)
        {
            Assert.True(BehaviorSystem.TryCarryASwollenBufferForTest(world, laborers[k]), $"carrier {k + 1} of 3");
        }

        Assert.False(BehaviorSystem.TryCarryASwollenBufferForTest(world, laborers[3]));

        // A quarter of its room is one laborer, where a cattle barn waits to be swollen (`ABufferUnderHalfIsLeftToItsOwnHands`); a
        // pork short of a quarter, none — the herdsman's.
        NobodyClearing(world);
        barn.Store.TakeAll(Goods.Pork);
        barn.Store.Add(Goods.Pork, room / 4);
        Assert.True(BehaviorSystem.TryCarryASwollenBufferForTest(world, laborers[0]));
        Assert.False(BehaviorSystem.TryCarryASwollenBufferForTest(world, laborers[1]));
        NobodyClearing(world);
        barn.Store.TakeAll(Goods.Pork);
        barn.Store.Add(Goods.Pork, (room / 4) - 1);
        barn.Store.Add(Goods.Hay, 100); // the hay laid in is the barn's own: food is what counts
        Assert.False(BehaviorSystem.TryCarryASwollenBufferForTest(world, laborers[0]));
        barn.Store.TakeAll(Goods.Hay);

        // Whole parts only: just over half its room is two carriers, not three.
        NobodyClearing(world);
        barn.Store.TakeAll(Goods.Pork);
        barn.Store.Add(Goods.Pork, (room / 2) + 1);
        Assert.True(BehaviorSystem.TryCarryASwollenBufferForTest(world, laborers[0]));
        Assert.True(BehaviorSystem.TryCarryASwollenBufferForTest(world, laborers[1]));
        Assert.False(BehaviorSystem.TryCarryASwollenBufferForTest(world, laborers[2]));
    }

    /// <summary>§3.3: a job-holder does not — D370's crowd was them too.</summary>
    [Fact]
    public void AJobHolderDoesNotCarryAnotherBuffer()
    {
        (SimLoop loop, Workplace barn) = ABarn();
        SimWorld world = loop.World;
        barn.Store.Add(Goods.Meat, 2_000);
        NobodyClearing(world);
        Villager worker = ALaborer(world);
        Workplace job = world.Workplaces.First(w => !w.IsSite && w.Id != barn.Id);
        worker.WorkplaceId = job.Id;
        job.WorkerIds.Add(worker.Id);
        Assert.True(worker.HasJob, "the premise: a job-holder");

        Assert.False(BehaviorSystem.TryCarryASwollenBufferForTest(world, worker));
    }

    /// <summary>§3.3: a buffer under half is its producer's — no laborer walks to it.</summary>
    [Fact]
    public void ABufferUnderHalfIsLeftToItsOwnHands()
    {
        (SimLoop loop, Workplace barn) = ABarn();
        SimWorld world = loop.World;
        barn.Store.Add(Goods.Meat, 1_200);
        NobodyClearing(world);
        Villager laborer = ALaborer(world);

        Assert.False(BehaviorSystem.TryCarryASwollenBufferForTest(world, laborer));
    }

    // ---------------------------------------------------------------
    //  §3.4 — a full barn makes the cull wait
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐ §3.4: a cull owed into a full barn waits — no beast taken, nothing destroyed — and the card says so; with room, it is
    /// taken and its meat goes in.
    /// </summary>
    [Fact]
    public void AFullBarnMakesTheCullWait()
    {
        (SimLoop loop, Workplace barn) = ABarn(head: 9);
        SimWorld world = loop.World;
        Assert.True(world.CullIsOwed(barn), $"the premise: a cull owed ({barn.HerdHead} head, pasture {world.PastureFor(barn)})");
        AnimalRow cattle = world.Config.Animals[0];
        int yield = cattle.MeatPerHead + cattle.LeatherPerHead + cattle.FleeceOnCull;
        barn.Store.Add(Goods.Meat, 2_700 - yield + 1);
        int head = barn.HerdHead;

        Assert.False(world.RoomForTheCull(barn));
        Assert.False(world.CullABeast(barn));
        Assert.Equal(head, barn.HerdHead);
        Assert.Equal(2_700 - yield + 1, barn.Store[Goods.Meat]);
        string card = world.SayTheHerd(barn);
        _output.WriteLine(card);
        Assert.Contains("the cull waits", card, StringComparison.Ordinal);

        barn.Store.TryTake(Goods.Meat, 1);
        Assert.True(world.RoomForTheCull(barn));
        Assert.True(world.CullABeast(barn));
        Assert.Equal(head - 1, barn.HerdHead);
        Assert.Equal(2_700, barn.Store.Held);
    }

    /// <summary>§3.4: the herdsman does not walk to a cull the barn has no room for.</summary>
    [Fact]
    public void TheHerdsmanDoesNotGoToACullWithNoRoom()
    {
        (SimLoop loop, Workplace barn) = ABarn(head: 9);
        SimWorld world = loop.World;
        barn.Store.Add(Goods.Meat, 2_700);
        Villager herdsman = ALaborer(world);
        herdsman.WorkplaceId = barn.Id;
        barn.WorkerIds.Add(herdsman.Id);

        BehaviorSystem.DecideForTest(world, herdsman);
        Assert.NotEqual(VillagerState.Culling, herdsman.State);
    }

    /// <summary>§3.4: a shearing owed into a full barn waits too, and the card says so; with room for a fleece, it goes on.</summary>
    [Fact]
    public void AFullBarnMakesTheShearingWait()
    {
        SimLoop loop = SimFactory.CreatePhase0(ShippedConfig.Established(), new InMemoryLogSink());
        SimWorld world = loop.World;
        Workplace barn = HerdTests.RaiseABarn(world);
        HerdTests.GivePasture(world, barn, 60);
        int sheep = world.Config.Animals.Select((a, i) => (a, i)).First(x => x.a.FleecePerHead > 0).i;
        Assert.True(world.SetHerdKind(barn, sheep).Allowed);
        barn.HerdHead = 10;
        do
        {
            loop.StepOnce();
        }
        while (!(world.Clock.Season == Season.Summer && world.Clock.DayOfSeason == 1));

        barn.HerdHead = 10;
        Assert.True(world.ShearIsOwed(barn), "the premise: a shearing owed");
        barn.Store.Add(Goods.Meat, barn.Store.FreeSpace);

        Assert.False(world.RoomForAFleece(barn));
        Assert.False(world.ShearAHead(barn));
        string card = world.SayTheHerd(barn);
        _output.WriteLine(card);
        Assert.Contains("the shearing waits", card, StringComparison.Ordinal);

        barn.Store.TryTake(Goods.Meat, world.Config.Animals[sheep].FleecePerHead);
        Assert.True(world.ShearAHead(barn));
    }

    /// <summary>
    /// ⭐ §3.2: while the shelves are thin a marketer goes to a swollen barn first, as to a swollen lodge (D964) — the barn was off the
    /// list of three kinds until D1184.
    /// </summary>
    [Fact]
    public void WhileTheShelvesAreThinAMarketerGoesToASwollenBarnFirst()
    {
        SimConfig config = VillageFixtures.Village with { StartingHouseholds = 4 };
        SimLoop loop = SimFactory.CreatePhase0(config, new InMemoryLogSink());
        SimWorld world = loop.World;
        Workplace barn = HerdTests.RaiseABarn(world);
        loop.Step(config.TicksPerYear + 1);
        foreach (StoreBuilding store in world.StoreBuildings)
        {
            foreach (Goods goods in world.GoodsCatalog.EdibleGoods)
            {
                store.Store.TakeAll(goods);
            }
        }

        StoreBuilding granary = world.StoreBuildings.First(s => s.Kind == StoreKind.Granary);
        int shelves = world.Population * config.MarketHutsFirstPerHead - 1;
        Assert.Equal(shelves, granary.Put(Goods.Produce, shelves));
        foreach (Goods goods in world.GoodsCatalog.EdibleGoods)
        {
            barn.Store.TakeAll(goods);
        }

        barn.Store.Add(Goods.Meat, 2_000);
        Workplace market = world.Workplaces.First(w => w.Kind == JobKind.Marketer && !w.IsSite);
        Villager marketer = world.Villagers.First(v => v.Alive && v.CanWork && v.WorkplaceId != barn.Id);
        marketer.WorkplaceId = market.Id;
        if (!market.WorkerIds.Contains(marketer.Id))
        {
            market.WorkerIds.Add(marketer.Id);
        }

        NobodyClearing(world);
        Assert.True(world.BufferIsSwollen(barn), "the premise: the barn is swollen");

        BehaviorSystem.MarketErrand? next = BehaviorSystem.PlanMarketErrand(world, marketer);
        Assert.Equal(barn.Tile, next?.Source);
        Assert.Equal(Goods.Meat, next?.Goods);
    }

    /// <summary>§3.3, wired: a laborer's own decision reaches the carry — with nothing more pressing, they set off for the swollen barn.</summary>
    [Fact]
    public void ALaborersDecisionReachesTheCarry()
    {
        (SimLoop loop, Workplace barn) = ABarn();
        SimWorld world = loop.World;
        barn.Store.Add(Goods.Meat, 2_000);
        NobodyClearing(world);
        Villager laborer = ALaborer(world);
        laborer.Hunger = 0;
        laborer.StandAt(world.HomePoint(laborer));

        // A full larder and a stacked woodpile, so no fetch comes first.
        Household home = world.HouseKeptBy(laborer);
        home.Stockpile.Receive(Goods.Produce, world.TargetFoodFor(home));
        home.Stockpile.Receive(Goods.Firewood, home.Stockpile.FreeSpace / 2);

        BehaviorSystem.DecideForTest(world, laborer);
        _output.WriteLine($"{laborer.Name}: {laborer.State}, errand ({laborer.ErrandX},{laborer.ErrandY}), barn {barn.Tile}");
        Assert.Equal(VillagerState.ClearingABuffer, laborer.State);
        Assert.Equal(barn.Tile, new GridPos(laborer.ErrandX, laborer.ErrandY));
    }

    // ---------------------------------------------------------------
    //  §4 — the meal rule and its fetch (health.md §5.7)
    // ---------------------------------------------------------------

    /// <summary>A village whose every store is emptied of food — the §4 tests put back exactly what they mean.</summary>
    private static SimWorld NoFoodAnywhere(SimConfig config)
    {
        SimWorld world = SimFactory.CreatePhase0(config, new InMemoryLogSink()).World;
        foreach (StoreBuilding store in world.StoreBuildings)
        {
            foreach (Goods goods in world.GoodsCatalog.EdibleGoods)
            {
                store.Store.TakeAll(goods);
            }
        }

        foreach (Workplace hut in world.Workplaces)
        {
            foreach (Goods goods in world.GoodsCatalog.EdibleGoods)
            {
                hut.Store.TakeAll(goods);
            }
        }

        return world;
    }

    private static int[] Held(int grain = 0, int meat = 0, int poultry = 0, int fish = 0, int forage = 0)
    {
        var held = new int[FoodGroups.Count];
        held[FoodGroups.Slot(FoodGroup.Grain)] = grain;
        held[FoodGroups.Slot(FoodGroup.Meat)] = meat;
        held[FoodGroups.Slot(FoodGroup.Poultry)] = poultry;
        held[FoodGroups.Slot(FoodGroup.Fish)] = fish;
        held[FoodGroups.Slot(FoodGroup.Forage)] = forage;
        return held;
    }

    /// <summary>
    /// ⭐ §4.1: a group under a tenth of the larder is short — if some store gives it — least held first; at exactly a tenth it is not;
    /// a group no store gives is not one to walk for.
    /// </summary>
    [Fact]
    public void AGroupUnderATenthOfTheLarderIsShort()
    {
        SimWorld world = NoFoodAnywhere(ShippedConfig.Established());
        StoreBuilding granary = world.StoreBuildings.First(s => s.Gives(Goods.Wheat) && s.Gives(Goods.Meat));
        granary.Store.Add(Goods.Wheat, 100);
        granary.Store.Add(Goods.Meat, 100);
        Assert.Equal(10, world.ShortUnderPercent);

        Assert.Equal([FoodGroup.Grain, FoodGroup.Meat], world.GroupsShortIn(Held(meat: 5, fish: 95)));
        Assert.Equal([FoodGroup.Grain], world.GroupsShortIn(Held(meat: 10, fish: 90)));
        Assert.Empty(world.GroupsShortIn(Held()));
    }

    /// <summary>§4: with health off, nothing is short — the village shops and eats as before.</summary>
    [Fact]
    public void WithHealthOffNoGroupIsShort()
    {
        SimWorld world = NoFoodAnywhere(ShippedConfig.Established() with { HealthPlainPercent = 0 });
        world.StoreBuildings.First(s => s.Gives(Goods.Wheat)).Store.Add(Goods.Wheat, 100);
        Assert.False(world.VarietyIsAsked);
        Assert.Empty(world.GroupsShortIn(Held(fish: 100)));
    }

    /// <summary>
    /// Two granaries, the shop holding fish and a second further on holding wheat, and a household all fish — the §4.2 premise.
    /// Returns the world, the shop, the other and the walk between them.
    /// </summary>
    private static (SimWorld World, StoreBuilding Shop, StoreBuilding Other, int Walk) FishHereWheatThere(SimConfig config)
    {
        SimWorld world = NoFoodAnywhere(config);
        StoreBuilding shop = world.StoreBuildings.First(s => s.Kind == StoreKind.Granary);
        // The second store on the far side of the shop from the homes, so a home's own shop is the first.
        double homesX = world.Households.Where(h => h.HomeTile is not null).Average(h => h.HomeTile!.Value.X);
        int away = shop.Tile.X >= homesX ? 12 : -12;
        StoreBuilding other = WorkshopTests.RaiseAStoreBeside(world, BuildingKind.Granary, new GridPos(shop.Tile.X + away, shop.Tile.Y));
        Assert.True(other.Gives(Goods.Wheat), "the premise: the second store gives wheat");
        shop.Store.Add(Goods.Fish, 500);
        other.Store.Add(Goods.Wheat, 500);
        int walk = world.TravelCost.TicksBetween(shop.Tile, other.Tile);
        Assert.True(walk > 0 && walk != TravelCostField.Unreachable, $"the premise: a walk between them ({walk})");
        return (world, shop, other, walk);
    }

    /// <summary>
    /// ⭐ §4.2: a household short of grain whose shop holds none walks to the store that does — within the margin, and not one tick
    /// past it. The margin is <c>food_variety_detour_ticks</c>; the walk is measured, so the test holds whatever the map.
    /// </summary>
    [Fact]
    public void AHouseholdShortOfAGroupWalksALittleFurtherForIt()
    {
        (_, _, _, int walk) = FishHereWheatThere(ShippedConfig.Established());

        (SimWorld within, StoreBuilding shopW, StoreBuilding otherW, _) =
            FishHereWheatThere(ShippedConfig.Established() with { FoodVarietyDetourTicks = walk });
        Assert.Same(shopW, BehaviorSystem.FoodShopFrom(within, shopW.Tile, 80));
        Assert.Same(otherW, BehaviorSystem.FoodShopFrom(within, shopW.Tile, 80, 200, Held(fish: 100)));

        (SimWorld past, StoreBuilding shopP, _, _) =
            FishHereWheatThere(ShippedConfig.Established() with { FoodVarietyDetourTicks = walk - 1 });
        Assert.Same(shopP, BehaviorSystem.FoodShopFrom(past, shopP.Tile, 80, 200, Held(fish: 100)));
        _output.WriteLine($"walk {walk} ticks");
    }

    /// <summary>§4.2: a household not short of anything keeps its shop, however near the other store.</summary>
    [Fact]
    public void AHouseholdNotShortKeepsItsShop()
    {
        (SimWorld world, StoreBuilding shop, _, _) = FishHereWheatThere(ShippedConfig.Established() with { FoodVarietyDetourTicks = 10_000 });
        Assert.Same(shop, BehaviorSystem.FoodShopFrom(world, shop.Tile, 80, 200, Held(grain: 20, fish: 80)));
    }

    /// <summary>§4.2: with health off, the margin is never read — the shop as D372 and D671 have it.</summary>
    [Fact]
    public void WithHealthOffTheShopIsTheShop()
    {
        (SimWorld world, StoreBuilding shop, _, _) =
            FishHereWheatThere(ShippedConfig.Established() with { HealthPlainPercent = 0, FoodVarietyDetourTicks = 10_000 });
        Assert.Same(shop, BehaviorSystem.FoodShopFrom(world, shop.Tile, 80, 200, Held(fish: 100)));
    }

    /// <summary>§4.2: a shop that holds enough of the short group keeps the trip.</summary>
    [Fact]
    public void AShopHoldingTheGroupKeepsTheTrip()
    {
        (SimWorld world, StoreBuilding shop, _, _) = FishHereWheatThere(ShippedConfig.Established() with { FoodVarietyDetourTicks = 10_000 });
        shop.Store.Add(Goods.Wheat, 20);
        Assert.Same(shop, BehaviorSystem.FoodShopFrom(world, shop.Tile, 80, 200, Held(fish: 100)));
    }

    /// <summary>
    /// ⛔ §4.2 (D1188): <b>a detour is only to a store that fills the trip.</b> Found on Joe's Willowdale: the Wrights' fetcher walked to
    /// a store holding enough of the missing group but little food at all and came home with 24 instead of a trip's worth, and
    /// the house starved. The store out of the way must pass the shop's own test (D372) too — a trip's worth of food.
    /// </summary>
    [Fact]
    public void ADetourIsOnlyToAStoreThatFillsTheTrip()
    {
        (SimWorld world, StoreBuilding shop, StoreBuilding other, _) = FishHereWheatThere(ShippedConfig.Established() with { FoodVarietyDetourTicks = 10_000 });
        other.Store.TakeAll(Goods.Wheat);
        other.Store.Add(Goods.Wheat, 20);
        Assert.Same(shop, BehaviorSystem.FoodShopFrom(world, shop.Tile, 80, 200, Held(fish: 100)));

        other.Store.Add(Goods.Wheat, 60);
        Assert.Same(other, BehaviorSystem.FoodShopFrom(world, shop.Tile, 80, 200, Held(fish: 100)));
    }

    /// <summary>
    /// ⛔ D1189 (Joe: <i>"fix it here"</i>): <b>a child on an errand does not keep an able adult home.</b> On his Willowdale the
    /// Meads' two-year-old was on the emergency restock for 66 ticks and brought home 31; the one-fetcher claim (D372) read that
    /// as somebody fetching, neither grown-up went, and the house starved. A child no longer holds the claim against an adult; an
    /// adult still holds it against an adult.
    /// </summary>
    [Fact]
    public void AChildOnAnErrandDoesNotKeepAnAdultHome()
    {
        (SimWorld world, StoreBuilding shop, _, _) = FishHereWheatThere(ShippedConfig.Established() with { FoodVarietyDetourTicks = 0 });
        Household home = world.Households.First(h => h.HomeTile is not null
            && h.MemberIds.Count(id => world.FindVillager(id) is { Alive: true }) >= 2);
        foreach (Goods goods in world.GoodsCatalog.EdibleGoods)
        {
            home.Stockpile.TakeAll(goods);
        }

        home.Stockpile.Receive(Goods.Fish, 10);
        foreach (Villager v in world.Villagers)
        {
            v.WorkplaceId = 0;
        }

        List<Villager> members = home.MemberIds.Select(world.FindVillager).OfType<Villager>().Where(v => v.Alive).ToList();
        Villager adult = members[0];
        Villager other = members[1];
        adult.Carried.TakeAll(Goods.Fish);
        adult.PushingACart = false;
        other.State = VillagerState.FetchingFromStore;

        other.LifeStage = LifeStage.Adult;
        Assert.Null(BehaviorSystem.PlanFetchForTest(world, adult));

        other.LifeStage = LifeStage.Child;
        Assert.Same(shop, BehaviorSystem.PlanFetchForTest(world, adult));

        // And a child still holds it against a child — the claim's own reader, the one the emergency restock asks.
        adult.LifeStage = LifeStage.Child;
        Assert.Null(BehaviorSystem.PlanFetchForTest(world, adult));
    }

    /// <summary>A household with a home and someone in it, its larder holding <paramref name="fish"/> fish and nothing else, and a
    /// grown member of it with nobody in the village seated (so no spare hand takes the trip).</summary>
    private static (Household Home, Villager Shopper) AFishHousehold(SimWorld world, int fish)
    {
        Household home = world.Households.First(h => h.HomeTile is not null && world.LivingMembersOf(h) > 0
            && world.Villagers.Any(v => v.Alive && v.CanWork && v.HouseholdId == h.Id));
        foreach (Goods goods in world.GoodsCatalog.EdibleGoods)
        {
            home.Stockpile.TakeAll(goods);
        }

        home.Stockpile.Receive(Goods.Fish, fish);
        foreach (Villager v in world.Villagers)
        {
            v.WorkplaceId = 0;
        }

        Villager shopper = world.Villagers.First(v => v.Alive && v.CanWork && v.HouseholdId == home.Id);
        shopper.Carried.TakeAll(Goods.Fish);
        shopper.Carried.TakeAll(Goods.Wheat);
        shopper.PushingACart = false;
        return (home, shopper);
    }

    /// <summary>⭐ §4.2, wired: the shopper's own plan walks to the store holding the group the larder lacks.</summary>
    [Fact]
    public void TheShopperPlansTheWalkForTheMissingGroup()
    {
        (SimWorld world, StoreBuilding shop, StoreBuilding other, _) = FishHereWheatThere(ShippedConfig.Established() with { FoodVarietyDetourTicks = 10_000 });
        (_, Villager shopper) = AFishHousehold(world, 10);
        shopper.StandAt(shop.Position);
        Assert.Same(shop, BehaviorSystem.FoodShopFrom(world, shopper.Tile, 80));

        Assert.Same(other, BehaviorSystem.PlanFetchForTest(world, shopper));
    }

    /// <summary>§4.2, wired: with health off the same shopper plans the walk to the shop.</summary>
    [Fact]
    public void WithHealthOffTheShopperPlansTheShop()
    {
        (SimWorld world, StoreBuilding shop, _, _) =
            FishHereWheatThere(ShippedConfig.Established() with { HealthPlainPercent = 0, FoodVarietyDetourTicks = 10_000 });
        (_, Villager shopper) = AFishHousehold(world, 10);
        shopper.StandAt(shop.Position);

        Assert.Same(shop, BehaviorSystem.PlanFetchForTest(world, shopper));
    }

    /// <summary>⭐ §4.2, wired: the home card names the store the shopper would walk to for the missing group (D744: one rule).</summary>
    [Fact]
    public void TheHomeCardNamesTheWalkForTheMissingGroup()
    {
        (SimWorld world, StoreBuilding shop, StoreBuilding other, _) = FishHereWheatThere(ShippedConfig.Established() with { FoodVarietyDetourTicks = 10_000 });
        (Household home, _) = AFishHousehold(world, 10);
        Assert.Same(shop, BehaviorSystem.FoodShopFrom(world, home.HomeTile!.Value, 80));

        Assert.Same(other, world.ShopOf(home)!.Value.Shop);
    }

    /// <summary>
    /// ⭐ §4.4: the plate eats first the group its eater has had least of this season — wheat for a fish-eater, fish for a
    /// bread-eater — from one larder holding both.
    /// </summary>
    [Fact]
    public void ThePlateTakesTheGroupHadLeastFirst()
    {
        SimWorld world = NoFoodAnywhere(ShippedConfig.Established());
        Villager eater = world.Villagers.First(v => v.Alive);
        int cost = world.Config.FoodPerMeal;
        var larder = new Stockpile(world.GoodsCatalog.Count);
        larder.Add(Goods.Wheat, 100);
        larder.Add(Goods.Fish, 100);

        Array.Clear(eater.AteThisSeason);
        eater.AteThisSeason[FoodGroups.Slot(FoodGroup.Fish)] = 50;
        Assert.True(world.TakeAMealFrom(larder, cost, eater, out _, out _));
        Assert.Equal(100 - cost, larder[Goods.Wheat]);
        Assert.Equal(100, larder[Goods.Fish]);
        Assert.Equal(cost, eater.AteThisSeason[FoodGroups.Slot(FoodGroup.Grain)]);

        Array.Clear(eater.AteThisSeason);
        eater.AteThisSeason[FoodGroups.Slot(FoodGroup.Grain)] = 50;
        Assert.True(world.TakeAMealFrom(larder, cost, eater, out _, out _));
        Assert.Equal(100 - cost, larder[Goods.Wheat]);
        Assert.Equal(100 - cost, larder[Goods.Fish]);
    }

    /// <summary>§4.4: a group the larder holds too little of starts the plate and the next fills it.</summary>
    [Fact]
    public void AThinGroupStartsThePlateAndTheNextFillsIt()
    {
        SimWorld world = NoFoodAnywhere(ShippedConfig.Established());
        Villager eater = world.Villagers.First(v => v.Alive);
        int cost = world.Config.FoodPerMeal;
        var larder = new Stockpile(world.GoodsCatalog.Count);
        larder.Add(Goods.Wheat, 2);
        larder.Add(Goods.Fish, 100);
        Array.Clear(eater.AteThisSeason);
        eater.AteThisSeason[FoodGroups.Slot(FoodGroup.Fish)] = 50;

        Assert.True(world.TakeAMealFrom(larder, cost, eater, out _, out _));
        Assert.Equal(0, larder[Goods.Wheat]);
        Assert.Equal(100 - (cost - 2), larder[Goods.Fish]);
    }

    /// <summary>§4.4: with health off, the plate is D523's, unchanged.</summary>
    [Fact]
    public void WithHealthOffThePlateIsTheOldOne()
    {
        SimWorld world = NoFoodAnywhere(ShippedConfig.Established() with { HealthPlainPercent = 0 });
        Villager eater = world.Villagers.First(v => v.Alive);
        int cost = world.Config.FoodPerMeal;
        var larder = new Stockpile(world.GoodsCatalog.Count);
        larder.Add(Goods.Wheat, 100);
        larder.Add(Goods.Fish, 100);
        eater.AteThisSeason[FoodGroups.Slot(FoodGroup.Fish)] = 50;
        List<(Goods Good, int Amount)> old = world.FoodToTake(larder, cost);

        Assert.True(world.TakeAMealFrom(larder, cost, eater, out _, out _));
        foreach ((Goods good, int amount) in old)
        {
            Assert.Equal(100 - amount, larder[good]);
        }
    }

    // ---------------------------------------------------------------
    //  §5 — the words say what is true: one ladder
    // ---------------------------------------------------------------

    /// <summary>The §5 pose: fish in the household's shop, wheat in a granary further on, and a household with an empty larder whose
    /// shop is the first (the detour at 0, so the meal rule does not walk it to the wheat).</summary>
    private static (SimWorld World, StoreBuilding Shop, StoreBuilding Other, Household Home) TheDalesPose()
    {
        (SimWorld world, StoreBuilding shop, StoreBuilding other, _) = FishHereWheatThere(ShippedConfig.Established() with { FoodVarietyDetourTicks = 0 });
        (Household home, _) = AFishHousehold(world, 0);
        Assert.Same(shop, world.ShopOf(home)!.Value.Shop);
        return (world, shop, other, home);
    }

    /// <summary>
    /// ⭐ §5 (b): other food is in the stores and their shop's own setting refuses it — the shop and where the food is, named:
    /// <i>"The Dale household fetches from granary 1, which keeps only fish; the village's grain is in granary 2."</i>
    /// </summary>
    [Fact]
    public void TheirShopDoesNotKeepIt()
    {
        (SimWorld world, StoreBuilding shop, StoreBuilding other, Household home) = TheDalesPose();
        foreach (Goods goods in world.GoodsCatalog.EdibleGoods)
        {
            if (goods != Goods.Fish)
            {
                Assert.True(world.SetStoreAccepts(shop, goods, false).Allowed);
            }
        }

        string why = world.WhyOnlyOne(FoodGroup.Fish, home)!;
        _output.WriteLine(why);
        Assert.Equal($"The {home.Name} household fetches from {shop.Name}, which keeps only fish; the village's grain is in {other.Name}.", why);
    }

    /// <summary>§5 (b): a shop that would take the other food and has none just now says so — not <i>keeps only</i>.</summary>
    [Fact]
    public void TheirShopHoldsOnlyTheOneJustNow()
    {
        (SimWorld world, StoreBuilding shop, StoreBuilding other, Household home) = TheDalesPose();

        string why = world.WhyOnlyOne(FoodGroup.Fish, home)!;
        _output.WriteLine(why);
        Assert.Equal($"The {home.Name} household fetches from {shop.Name}, which holds only fish just now; the village's grain is in {other.Name}.", why);
    }

    /// <summary>
    /// ⭐ §5 (c): other food held only in a workplace's buffer — the building and the amount: <i>"21,600 meat waits in barn 1, not
    /// yet carried to a granary."</i>
    /// </summary>
    [Fact]
    public void ItWaitsInABuffer()
    {
        SimWorld world = NoFoodAnywhere(ShippedConfig.Established());
        Workplace barn = HerdTests.RaiseABarn(world);
        barn.Store.Capacity = int.MaxValue;
        barn.Store.Add(Goods.Meat, 21_600);

        string why = world.WhyOnlyOne(FoodGroup.Fish, null)!;
        _output.WriteLine(why);
        Assert.Equal($"21,600 meat waits in {barn.Name}, not yet carried to a granary.", why);
    }

    /// <summary>§5: (b) and (c) both true — (b) first, then (c).</summary>
    [Fact]
    public void TheShopFirstThenTheBuffer()
    {
        (SimWorld world, StoreBuilding shop, StoreBuilding other, Household home) = TheDalesPose();
        Workplace barn = HerdTests.RaiseABarn(world);
        barn.Store.Add(Goods.Meat, 2_000);

        string why = world.WhyOnlyOne(FoodGroup.Fish, home)!;
        _output.WriteLine(why);
        Assert.StartsWith($"The {home.Name} household fetches from {shop.Name}", why, StringComparison.Ordinal);
        Assert.EndsWith($" 2,000 meat waits in {barn.Name}, not yet carried to a granary.", why, StringComparison.Ordinal);
    }

    /// <summary>§5: a shop that already gives another food — the meal rule is at work — leaves the old words (null).</summary>
    [Fact]
    public void AShopGivingAnotherFoodLeavesTheOldWords()
    {
        (SimWorld world, StoreBuilding shop, _, Household home) = TheDalesPose();
        shop.Store.Add(Goods.Wheat, 100);
        Assert.Null(world.WhyOnlyOne(FoodGroup.Fish, home));
    }

    /// <summary>
    /// ⭐ §5 (a): nothing else is held — only the buildings that do not stand are named. Joe's banner named a farm, a lodge and a
    /// forager's hut that all stood.
    /// </summary>
    [Fact]
    public void NothingElseIsHeldAndOnlyWhatDoesNotStandIsNamed()
    {
        SimWorld world = NoFoodAnywhere(ShippedConfig.Established());
        HuntingTests.RaiseALodgeFor(world);
        foreach (Workplace hut in world.Workplaces)
        {
            hut.Store.TakeAll(Goods.Meat);
        }

        string why = world.WhyOnlyOne(FoodGroup.Forage, null)!;
        _output.WriteLine(why);
        Assert.DoesNotContain("hunter's lodge", why, StringComparison.Ordinal);
        Assert.True(why.EndsWith(" would give them something else.", StringComparison.Ordinal) || why == "No other food is coming in just now.", why);
    }

    /// <summary>⭐ §5 (a): with every one standing — <i>"No other food is coming in just now."</i></summary>
    [Fact]
    public void WithEveryOneStandingNothingIsComingIn()
    {
        SimWorld world = NoFoodAnywhere(ShippedConfig.Established());
        HuntingTests.RaiseALodgeFor(world);
        FarmFixtures.RaiseAFarm(world);
        FishingTests.RaiseAFishery(world);
        foreach (Workplace hut in world.Workplaces)
        {
            foreach (Goods goods in world.GoodsCatalog.EdibleGoods)
            {
                hut.Store.TakeAll(goods);
            }
        }

        Assert.Equal("No other food is coming in just now.", world.WhyOnlyOne(FoodGroup.Forage, null));
    }

    /// <summary>⭐ §5: the village's moment says the ladder for the household most of the newly plain belong to.</summary>
    [Fact]
    public void ThePlainDietMomentSaysTheLadder()
    {
        (SimWorld world, StoreBuilding shop, StoreBuilding other, Household home) = TheDalesPose();
        Villager one = world.Villagers.First(v => v.Alive && v.HouseholdId == home.Id);
        one.PlainOn = FoodGroup.Fish;

        world.SayThePlainDiet(1, [one]);
        Moment told = world.Moments.Last(m => m.Title == "A plain diet");
        _output.WriteLine(told.Body);
        Assert.Contains($"fetches from {shop.Name}", told.Body, StringComparison.Ordinal);
        Assert.Contains($"the village's grain is in {other.Name}.", told.Body, StringComparison.Ordinal);
    }

    /// <summary>⭐ §5: the village's <i>Run down</i> moment — Joe's banner — says the ladder too.</summary>
    [Fact]
    public void TheRunDownMomentSaysTheLadder()
    {
        (SimWorld world, StoreBuilding shop, StoreBuilding other, Household home) = TheDalesPose();
        Villager one = world.Villagers.First(v => v.Alive && v.HouseholdId == home.Id);
        one.PlainOn = FoodGroup.Fish;

        world.SayTheFirstRunDown(1, [one]);
        Moment told = world.Moments.Last(m => m.Title == "Run down");
        _output.WriteLine(told.Body);
        Assert.Contains($"fetches from {shop.Name}", told.Body, StringComparison.Ordinal);
        Assert.Contains($"the village's grain is in {other.Name}.", told.Body, StringComparison.Ordinal);
        Assert.DoesNotContain("would give them something else", told.Body, StringComparison.Ordinal);
    }

    /// <summary>⭐ §5: the card's run-down sentence says it too.</summary>
    [Fact]
    public void TheRunDownCardSaysTheLadder()
    {
        (SimWorld world, StoreBuilding shop, _, Household home) = TheDalesPose();
        Villager one = world.Villagers.First(v => v.Alive && v.HouseholdId == home.Id && v.CanWork);
        one.PlainOn = FoodGroup.Fish;
        one.PlainSeasons = world.Config.HealthRunDownSeasons;

        string card = world.HealthNoteFor(one)!;
        _output.WriteLine(card);
        Assert.Contains($"and it's telling. The {home.Name} household fetches from {shop.Name}", card, StringComparison.Ordinal);
    }

    /// <summary>
    /// ⭐ §5, the stood-down note: a row met mostly by a buffer says where — <i>"…and it has 21,600 — 21,600 of it waits in barn 1, not
    /// yet carried in"</i>; met by the stores, <i>"stored"</i> as before.
    /// </summary>
    [Fact]
    public void TheStoodDownNoteSaysWhereTheMeatWaits()
    {
        SimWorld world = NoFoodAnywhere(ShippedConfig.Established());
        Assert.True(world.SetStockLimit(Goods.Meat, 2_500).Allowed);
        Workplace barn = HerdTests.RaiseABarn(world);
        barn.Store.Capacity = int.MaxValue;
        barn.Store.Add(Goods.Meat, 21_600);

        string note = world.WhyTheVillageWantsNoMoreOf(Goods.Meat)!;
        _output.WriteLine(note);
        Assert.Equal($"you asked the village to keep 2,500 meat and game and it has 21,600 — 21,600 of it waits in {barn.Name}, not yet carried in", note);

        barn.Store.TakeAll(Goods.Meat);
        barn.Store.Add(Goods.Meat, 1_000);
        int shelved = world.StoreBuildings.First(s => s.Kind == StoreKind.Granary).Store.Add(Goods.Meat, 3_000);
        Assert.True(shelved > 1_000 && 1_000 + shelved >= 2_500, $"the premise: the stores hold most of a met row ({shelved})");
        Assert.Equal($"you asked the village to keep 2,500 meat and game and it has {(1_000 + shelved).Grouped()} stored", world.WhyTheVillageWantsNoMoreOf(Goods.Meat));
    }
}
