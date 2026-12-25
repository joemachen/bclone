using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Determinism;
using Kith.Sim.Logging;
using Kith.Sim.Persistence;
using Kith.Sim.Systems;
using Kith.Sim.World;
using System.Text.Json.Nodes;
using Xunit;

namespace Kith.Sim.Tests;

/// <summary>
/// ⭐ The wandering carter (W11, `specs/caravan.md §6`, D1104–D1106; Joe: <i>"he comes once in a blue moon or when certain
/// conditions are met … it should feel like a bit of an event"</i>; <i>"he's the unofficial historian"</i>).
/// </summary>
/// <remarks>
/// Posed on the fixture village with the switch on and his blue moon brought to Year 2 — <b>stepped to his coming</b>, never built
/// by hand (D157). The clock's own numbers are read on the shipped ones.
/// </remarks>
public sealed class CarterTests
{
    /// <summary>The fixture village with the carter coming in Year 2's spring, and allowed back two years on.</summary>
    internal static SimConfig Carting => VillageFixtures.Village with
    {
        CarterComes = true,
        CarterFirstYear = 1,
        CarterBlueMoonFloor = 1,
        CarterBlueMoonSpread = 0,
        CarterYearsBetween = 2,
    };

    private static string Said(InMemoryLogSink sink) => string.Join(" | ", sink.Entries.Select(e => e.Message));

    /// <summary>Step until he comes onto the map — within Year 2's spring and summer.</summary>
    internal static (SimLoop Loop, InMemoryLogSink Log) Coming(SimConfig config, Action<SimWorld>? before = null)
    {
        var log = new InMemoryLogSink();
        SimLoop loop = SimFactory.CreatePhase0(config, log);
        before?.Invoke(loop.World);
        int bound = loop.World.Config.TicksPerYear * 2;
        while (loop.World.Carter is null && bound-- > 0)
        {
            loop.StepOnce();
        }

        Assert.NotNull(loop.World.Carter);
        return (loop, log);
    }

    /// <summary>Step until he stands at his stand.</summary>
    internal static void ToHisStand(SimLoop loop)
    {
        int bound = loop.World.Config.TicksPerYear;
        while (loop.World.Carter is { Arrived: false } && bound-- > 0)
        {
            loop.StepOnce();
        }

        Assert.True(loop.World.Carter!.Arrived);
    }

    /// <summary>A store that gives <paramref name="goods"/>, stocked with <paramref name="units"/> of it.</summary>
    private static void Stock(SimWorld world, Goods goods, int units)
    {
        StoreBuilding store = world.StoreBuildings.First(s => s.Gives(goods));
        Assert.Equal(units, store.Store.Add(goods, units));
    }

    [Fact]
    public void ItIsOffInTheCodeOnInTheDataAndHisNameIsTobin()
    {
        Assert.False(new SimConfig().CarterComes);
        Assert.False(VillageFixtures.Village.CarterComes);
        Assert.True(ShippedConfig.Load().CarterComes);
        Assert.Equal("Tobin", new SimConfig().CarterName);
        Assert.Equal("Tobin", ShippedConfig.Load().CarterName);
    }

    /// <summary>§5.7: no trader of carts comes now, so coats and handcarts ride the river — a boat from upriver may bring them.</summary>
    [Fact]
    public void CoatsAndHandcartsComeByTheRiverNow()
    {
        foreach (SimConfig config in new[] { new SimConfig(), ShippedConfig.Load() })
        {
            SimWorld world = SimFactory.CreatePhase0(config, new InMemoryLogSink()).World;
            Assert.Null(world.NoBoatBrings(Goods.Clothing));
            Assert.Null(world.NoBoatBrings(Goods.Handcart));
            NeighbourRow overland = config.Neighbours.Single(n => n.Direction == NeighbourDirection.Overland);
            Assert.DoesNotContain(overland.Makes, m => m.Goods is Goods.Clothing or Goods.Handcart);
        }
    }

    [Fact]
    public void TheFirstBlueMoonIsTwentyFourToThirtyFourYearsOnByTheSeed()
    {
        var years = new HashSet<int>();
        for (ulong seed = 1; seed <= 12; seed++)
        {
            SimWorld world = SimFactory.CreatePhase0(VillageFixtures.Village with { CarterComes = true, Seed = seed }, new InMemoryLogSink()).World;
            int year = world.CarterBlueMoonYear();
            Assert.InRange(year, 25, 35); // Year 1 + 24..34 (D1353; 16..26 until then)
            Assert.Equal(year, world.CarterDueYear());
            years.Add(year);
        }

        Assert.True(years.Count >= 3, $"the blue moon fell on {years.Count} years in 12 seeds: not by the seed");
    }

    /// <summary>
    /// ⭐ Joe's Larkspur (D1353): *"tobin should not arrive before year 25"* — a call heard long before (here a tavern, heard
    /// in the first year) is kept, and he is due no sooner than <see cref="SimConfig.CarterFirstYear"/>.
    /// </summary>
    [Fact]
    public void ACallHeardBeforeYearTwentyFiveWaitsForIt()
    {
        SimWorld world = SimFactory.CreatePhase0(VillageFixtures.Village with { CarterComes = true }, new InMemoryLogSink()).World;
        world.HearTheCarterCall(CarterCall.Tavern);
        Assert.NotEqual(0, world.CarterCallsHeard);
        Assert.Equal(25, world.CarterDueYear());

        SimWorld early = SimFactory.CreatePhase0(VillageFixtures.Village with { CarterComes = true, CarterFirstYear = 1 }, new InMemoryLogSink()).World;
        early.HearTheCarterCall(CarterCall.Tavern);
        Assert.Equal(1, early.CarterDueYear());
    }

    [Fact]
    public void WithTheSwitchOffHeNeverComesAndNothingIsKept()
    {
        SimLoop loop = SimFactory.CreatePhase0(Carting with { CarterComes = false }, new InMemoryLogSink());
        loop.Step(loop.World.Config.TicksPerYear * 2);
        Assert.Null(loop.World.Carter);
        Assert.False(loop.World.CarterHasHistory);
    }

    [Fact]
    public void BeforeAnythingHappensTheHashIsTheVillagesWithoutHim()
    {
        SimLoop on = SimFactory.CreatePhase0(Carting, new InMemoryLogSink());
        SimLoop off = SimFactory.CreatePhase0(Carting with { CarterComes = false }, new InMemoryLogSink());
        on.Step(200);
        off.Step(200);
        Assert.False(on.World.CarterHasHistory);
        Assert.Equal(StateHash.Compute(off.World), StateHash.Compute(on.World));
    }

    [Fact]
    public void HeComesInSpringOfHisYearAndTheGameStops()
    {
        (SimLoop loop, _) = Coming(Carting);
        SimWorld world = loop.World;
        CarterVisit visit = world.Carter!;

        Assert.Equal(2, world.Clock.Year);
        Assert.Equal(CarterCall.BlueMoon, visit.Call);
        Moment moment = world.Moments[^1];
        Assert.StartsWith("A stranger's cart is on the ", moment.Title, StringComparison.Ordinal);
        Assert.True(moment.WaitsToBeDismissed, "the game did not stop when he came");
        Assert.Contains("once in a blue moon", moment.Body, StringComparison.Ordinal);
        Assert.Equal(new[] { MomentMark.Carter }, moment.Marks); // his own face, the first time too (A543)
        Assert.InRange(visit.Wares.Count, 1, 3);
    }

    [Fact]
    public void NeverOntoTheMapWhileABoatIsOnIt()
    {
        ulong far = (ulong)VillageFixtures.Village.TicksPerYear * 3;
        var log = new InMemoryLogSink();
        SimLoop loop = SimFactory.CreatePhase0(Carting, log);
        loop.World.Boat = new TradeBoat { NeighbourId = 0, AppearsAtTick = 1, DocksAtTick = far, LeavesAtTick = far };
        loop.Step(loop.World.Config.TicksPerYear * 2);
        Assert.Null(loop.World.Carter);

        // The boat gone, he comes on his day of the year's spring — the boat only kept him off the map.
        loop.World.Boat = null;
        int bound = loop.World.Config.TicksPerSeason * 2;
        while (loop.World.Carter is null && bound-- > 0)
        {
            loop.StepOnce();
        }

        Assert.NotNull(loop.World.Carter);
        Assert.Equal(3, loop.World.Clock.Year);
    }

    /// <summary>
    /// ⭐ With no post and no hall he draws up BESIDE the founders' cart, never on it (Joe's Larkspur, 2026-12-21: <i>"his cart stopped on
    /// top of the existing cart - revise"</i>; `caravan.md §5.3`). Until then his stand was the cart's own tile, and his wagon was drawn
    /// over the founders' — the nearest free ground beside it now, still <i>"by the cart"</i>.
    /// </summary>
    [Fact]
    public void WithNoPostOrHallHeDrawsUpBesideTheFoundersCartNeverOnIt()
    {
        // The cold village keeps the founders' wagon (the warm fixture has none), its opening played as `NomadTests` plays it.
        SimConfig cold = ColdStartTests.ColdVillage with { CarterComes = true, CarterFirstYear = 1, CarterBlueMoonFloor = 1, CarterBlueMoonSpread = 0, CarterYearsBetween = 2 };
        (SimLoop loop, _) = Coming(cold, ColdStartTests.PlayTheOpening);
        SimWorld world = loop.World;
        StoreBuilding cart = Assert.IsType<StoreBuilding>(world.TheCart);
        Assert.Null(world.TownHall);
        GridPos stand = world.Carter!.Stand;

        Assert.NotEqual(cart.Tile, stand);
        Assert.True(Math.Max(Math.Abs(stand.X - cart.Tile.X), Math.Abs(stand.Y - cart.Tile.Y)) <= 2, $"{stand} is not beside the cart at {cart.Tile}");
        Assert.False(world.SomethingStandsAt(stand), $"something stands on his stand {stand}");
        Assert.True(world.IsWalkable(stand));
        Assert.Equal(stand, world.Carter.Route[^1]);
        Assert.Equal("by the cart", world.WhereTheCarterStands);
    }

    [Fact]
    public void HisRoadIsTheOneFieldsFromAnEdgeKeptAndEachTileMarkedWhenReached()
    {
        (SimLoop loop, _) = Coming(Carting);
        SimWorld world = loop.World;
        CarterVisit visit = world.Carter!;
        List<GridPos> route = visit.Route.ToList();

        Assert.True(route.Count > 2, "no road to drive");
        Assert.Equal(visit.Stand, route[^1]);
        GridPos edge = route[0];
        int maxX = world.Map.MinX + world.Map.Width - 1, maxY = world.Map.MinY + world.Map.Height - 1;
        int side = edge.Y == world.Map.MinY ? 0 : edge.Y == maxY ? 1 : edge.X == world.Map.MinX ? 2 : edge.X == maxX ? 3 : -1;
        Assert.Equal(visit.InSide, side);
        Assert.Equal(route.Skip(1), world.TravelCost.RouteFrom(edge, visit.Stand));

        // Half way: what he has reached is trodden to the ceiling and wheeled; what he has not, untouched by him.
        int half = route.Count / 2;
        while (visit.Reached < half)
        {
            loop.StepOnce();
        }

        for (int i = 0; i < visit.Reached; i++)
        {
            Assert.True(world.Paths.WheeledAt(route[i]), $"tile {i} reached and not wheeled");
        }

        for (int i = visit.Reached; i < route.Count; i++)
        {
            Assert.False(world.Paths.WheeledAt(route[i]), $"tile {i} wheeled before he reached it");
        }

        // ⭐ Only his cart: nothing else in the valley carries the ruts.
        Assert.Equal(visit.Reached, world.Paths.WheeledTiles);
        Assert.Equal(route, visit.Route);
    }

    [Fact]
    public void ATreeOnHisRouteIsCutAndNoneOffIt()
    {
        (SimLoop loop, _) = Coming(Carting);
        SimWorld world = loop.World;
        CarterVisit visit = world.Carter!;
        GridPos ahead = visit.Route[^3];
        Assert.False(world.SomethingStandsAt(ahead));
        world.SetTerrain(ahead, Terrain.Forest);
        GridPos off = Enumerable.Range(0, world.Map.Width * world.Map.Height)
            .Select(world.Paths.PositionOf)
            .First(t => world.Map.TerrainAt(t) == Terrain.Forest && !visit.Route.Contains(t));

        ToHisStand(loop);

        Assert.Equal(Terrain.Grass, world.Map.TerrainAt(ahead));
        Assert.Equal(Terrain.Forest, world.Map.TerrainAt(off));
        Assert.True(visit.Felled >= 1);
    }

    [Fact]
    public void TheWoodStaysOffHisTrackWhileTheRutsAreOnIt()
    {
        SimWorld world = SimFactory.CreatePhase0(VillageFixtures.Village, new InMemoryLogSink()).World;
        // A tree felled at the wood's edge: ground the wood would creep back onto — but for the ruts.
        GridPos tile = Enumerable.Range(0, world.Map.Width * world.Map.Height)
            .Select(world.Paths.PositionOf)
            .Where(t => world.Map.TerrainAt(t) == Terrain.Forest)
            .First(t =>
            {
                world.SetTerrain(t, Terrain.Grass);
                if (RegrowthSystem.CanGrowHere(world, t))
                {
                    return true;
                }

                world.SetTerrain(t, Terrain.Forest);
                return false;
            });
        world.Paths.Wheel(tile);
        Assert.False(RegrowthSystem.CanGrowHere(world, tile), "the wood may creep back onto his track while it is one");
    }

    [Fact]
    public void AtHisStandHeWaitsUngreetedForEverAndTakesDownTheVillage()
    {
        (SimLoop loop, InMemoryLogSink log) = Coming(Carting);
        SimWorld world = loop.World;
        ToHisStand(loop);

        Assert.True(world.CarterWaiting);
        Assert.Contains("stands waiting to be greeted", Said(log), StringComparison.Ordinal);
        Assert.Single(world.CarterRecord);
        CarterMemory record = world.CarterRecord[0];
        Assert.Equal(2, record.Year);
        Assert.Equal(world.Population, record.Souls);
        Assert.Equal(world.Villagers.Where(v => v.Alive).MaxBy(v => v.AgeYears)!.Name, record.Elder);
        Assert.Equal(world.CountTheBuildings().Standing, record.Standing);

        // A year on and more, ungreeted: still there.
        loop.Step(world.Config.TicksPerYear + world.Config.TicksPerSeason);
        Assert.True(world.CarterWaiting);
        Assert.Single(world.CarterRecord);
    }

    [Fact]
    public void GreetedHeStaysFiveDaysThenDrivesOutAndIsGone()
    {
        (SimLoop loop, InMemoryLogSink log) = Coming(Carting);
        SimWorld world = loop.World;
        ToHisStand(loop);
        CarterVisit visit = world.Carter!;

        Assert.True(world.GreetTheCarter());
        Assert.False(world.GreetTheCarter());
        ulong greeted = world.Tick;
        loop.Step((world.Config.CarterStaysDays * world.Config.TicksPerDay) - 1);
        Assert.False(visit.Leaving);
        loop.Step(2);
        Assert.True(visit.Leaving);
        Assert.InRange(visit.OutSide, 0, 3);
        Assert.Equal(visit.Stand, visit.Route[0]);

        int bound = world.Config.TicksPerYear;
        while (world.Carter is not null && bound-- > 0)
        {
            loop.StepOnce();
        }

        Assert.Null(world.Carter);
        Assert.Contains($"Old Tobin left by the", Said(log), StringComparison.Ordinal);
        Assert.Contains("The village took nothing from him.", Said(log), StringComparison.Ordinal);
        Assert.True(world.Tick > greeted);
    }

    [Fact]
    public void TheCallForOneCropBringsBarleyFirstAndTakingItTeachesBarleyPaidFromTheStores()
    {
        (SimLoop loop, InMemoryLogSink log) = Coming(Carting, w => w.HearTheCarterCall(CarterCall.OneCrop));
        SimWorld world = loop.World;
        CarterVisit visit = world.Carter!;
        Assert.Equal(CarterCall.OneCrop, visit.Call);
        Assert.Equal(CarterWareKind.Barley, world.Config.CarterWares[visit.Wares[0].Row].Kind);
        Assert.Equal(0, world.CarterCallsHeard);
        Assert.NotEqual(0, world.CarterCallsSpent & (1 << (int)CarterCall.OneCrop));
        ToHisStand(loop);

        Assert.NotNull(world.TakeFromTheCarter(0)); // not greeted
        Assert.True(world.GreetTheCarter());
        Stock(world, Goods.Tools, 40);
        Goods[] takes = world.Config.CarterTakes.ToArray();
        int[] before = takes.Select(world.InStores).ToArray();
        (List<(Goods Goods, int Units)> price, int shortBy) = world.CarterPriceOf(visit.Wares[0]);
        Assert.Equal(0, shortBy);

        Assert.Null(world.TakeFromTheCarter(0));

        Assert.True(world.BarleyLearned);
        int worth = 0;
        for (int i = 0; i < takes.Length; i++)
        {
            int units = price.Where(p => p.Goods == takes[i]).Sum(p => p.Units);
            Assert.Equal(before[i] - units, world.InStores(takes[i]));
            worth += units * world.GoodsCatalog[takes[i]]!.TradeWorth;
        }

        Assert.True(worth >= world.Config.CarterWares[visit.Wares[0].Row].Worth, $"paid {worth}, under his price");
        Assert.NotNull(world.TakeFromTheCarter(1)); // one ware a visit
        Assert.Equal(visit.Wares[0], world.CarterRecord[^1].Sold);
        Assert.Contains("barley seed", Said(log), StringComparison.Ordinal);
    }

    [Fact]
    public void AWareTheStoresCannotPayForIsRefusedAndNothingMoves()
    {
        (SimLoop loop, _) = Coming(Carting);
        SimWorld world = loop.World;
        ToHisStand(loop);
        world.GreetTheCarter();
        foreach (StoreBuilding store in world.StoreBuildings)
        {
            foreach (Goods g in world.Config.CarterTakes)
            {
                if (store.Gives(g))
                {
                    store.Store.TryTake(g, store.Store[g]);
                }
            }
        }

        ulong hash = StateHash.Compute(world);
        string? why = world.TakeFromTheCarter(0);
        Assert.NotNull(why);
        Assert.Contains("short", why, StringComparison.Ordinal);
        Assert.Equal(-1, world.Carter!.Taken);
        Assert.Equal(hash, StateHash.Compute(world));
    }

    [Fact]
    public void ATechniqueIsTaughtToTheMostSkilledAndKeptByThemAsAMastersWouldBe()
    {
        (SimLoop loop, _) = Coming(Carting);
        SimWorld world = loop.World;
        CarterVisit visit = world.Carter!;
        int at = visit.Wares.FindIndex(w => world.Config.CarterWares[w.Row].Kind == CarterWareKind.Technique);
        Assert.True(at >= 0, "no technique laid out in the fixture's Year 2");
        ToHisStand(loop);
        world.GreetTheCarter();
        Stock(world, Goods.Tools, 60);
        int id = visit.Wares[at].Technique;
        TechniqueRow technique = world.TechniquesCatalog[id]!;
        Villager best = world.MostSkilledIn(technique.Skill)!;

        Assert.Null(world.TakeFromTheCarter(at));
        Assert.Equal(KnowledgeState.Known, world.KnowledgeStates[id]);
        Assert.True(world.Carries(best, technique));
        Assert.Equal(best.Name, world.CarterRecord[^1].SoldTo);

        loop.Step(world.Config.TicksPerDay * 3);
        Assert.Equal(KnowledgeState.Known, world.KnowledgeStates[id]);
    }

    [Fact]
    public void BeastsBoughtTeachTheBarnBeforeTheHall()
    {
        (SimLoop loop, InMemoryLogSink sink) = Coming(Carting);
        SimWorld world = loop.World;
        Assert.Null(world.TownHall);
        Assert.False(world.IsUnlocked(BuildingKind.Barn));
        CarterVisit visit = world.Carter!;
        int at = visit.Wares.FindIndex(w => world.Config.CarterWares[w.Row].Kind == CarterWareKind.Beasts);
        Assert.True(at >= 0, "no beasts laid out in the fixture's Year 2");
        ToHisStand(loop);
        world.GreetTheCarter();
        Stock(world, Goods.Tools, 100);
        CarterWareRow row = world.Config.CarterWares[visit.Wares[at].Row];

        Assert.Null(world.TakeFromTheCarter(at));
        Assert.True(world.IsUnlocked(BuildingKind.Barn));
        Assert.False(world.IsUnlocked(BuildingKind.TradingPost));
        Assert.Equal(row.Head, world.CarterOwes(row.Animal));

        // ⭐ And where they are is said (D1223, Joe's walk: "where in the UI should I see that?") — the day they are bought,
        // and on the barn's build card while they wait.
        string? waiting = world.BeastsWaitingForABarn(row.Animal);
        Assert.NotNull(waiting);
        Assert.StartsWith($"{row.Head} ", waiting, StringComparison.Ordinal);
        Assert.Contains("wait for room — they come to the first barn that keeps them, or a holding pen with room", waiting, StringComparison.Ordinal);
        Assert.Contains(sink.Entries, e => e.Message.Contains("wait for room — they come to the first barn that keeps them, or a holding pen with room", StringComparison.Ordinal));
        Assert.Contains("wait for room — they come to the first barn that keeps them, or a holding pen with room", world.BuildCardOf(BuildingKind.Barn).Description, StringComparison.Ordinal);
        Assert.DoesNotContain("wait for room", world.BuildCardOf(BuildingKind.Granary).Description, StringComparison.Ordinal);
    }

    /// <summary>
    /// ⭐ A mark moves no <see cref="PathWear.Generation"/> (D1109): that counter tells the view the wear was re-applied, and the
    /// view re-collected the whole trail network on it — a tile a tick while he drove, each restarting the paths' 60-tick fade, so
    /// Joe's replay showed no track at all. The view reads <see cref="PathWear.WheeledTiles"/> for the ruts instead.
    /// </summary>
    [Fact]
    public void AMarkMovesTheWheeledCountAndNotTheWearsGeneration()
    {
        SimWorld world = SimFactory.CreatePhase0(VillageFixtures.Village, new InMemoryLogSink()).World;
        GridPos tile = world.Paths.PositionOf(world.Map.Width + 3);
        int generation = world.Paths.Generation;
        world.Paths.Wheel(tile);
        Assert.Equal(1, world.Paths.WheeledTiles);
        Assert.Equal(generation, world.Paths.Generation);
    }

    [Fact]
    public void TheRutsLiftWhenTheTileIsNoLongerPackedAndNotBefore()
    {
        SimWorld world = SimFactory.CreatePhase0(VillageFixtures.Village, new InMemoryLogSink()).World;
        GridPos tile = world.Paths.PositionOf(world.Map.Width + 3);
        world.Paths.Tread(tile, world.Config.PathWearCeiling);
        world.Paths.Wheel(tile);
        world.Paths.Decay(0, reprice: false);
        Assert.Equal(2, world.Paths.ClassAt(tile));
        int seasons = 0;
        while (world.Paths.ClassAt(tile) == 2)
        {
            Assert.True(world.Paths.WheeledAt(tile), $"the ruts went at season {seasons} while the tile was packed");
            world.Paths.Decay(world.Config.PathWearDecayPerSeason, reprice: false);
            seasons++;
        }

        Assert.False(world.Paths.WheeledAt(tile));
        Assert.Equal(0, world.Paths.WheeledTiles);
        Assert.InRange(seasons, 12, 16);
    }

    [Fact]
    public void ASaveMidDriveAndWaitingComesBackWhole()
    {
        (SimLoop loop, _) = Coming(Carting);
        SimConfig config = loop.World.Config;
        loop.Step(3);
        AssertRoundTrip(loop, config);
        ToHisStand(loop);
        loop.World.GreetTheCarter();
        AssertRoundTrip(loop, config);
    }

    private static void AssertRoundTrip(SimLoop loop, SimConfig config)
    {
        JsonObject document = SaveGame.Capture(loop, "test", "2026-12-07 12:00", "test");
        SimLoop back = SaveGame.Load(JsonNode.Parse(SaveFile.TextOf(document))!.AsObject(), config, new InMemoryLogSink());
        Assert.Equal(StateHash.Compute(loop.World), StateHash.Compute(back.World));
        Assert.Contains(loop.World.Moments, m => m.Marks.Contains(MomentMark.Carter));
        Assert.Equal(loop.World.Moments.Select(m => string.Join(",", m.Marks)), back.World.Moments.Select(m => string.Join(",", m.Marks)));
        loop.Step(40);
        back.Step(40);
        Assert.Equal(StateHash.Compute(loop.World), StateHash.Compute(back.World));
    }

    [Fact]
    public void OnHisNextVisitHeRecallsWhatIsTrueNow()
    {
        (SimLoop loop, _) = Coming(Carting);
        SimWorld world = loop.World;
        (int[] standing, _) = world.CountTheBuildings();
        var then = new CarterMemory
        {
            Year = 1,
            Call = CarterCall.BlueMoon,
            InSide = 0,
            Souls = 2,
            Elder = "Steve Hale",
            Standing = standing.Select(n => n + 99).ToArray(),
            GoingUp = new int[standing.Length],
            Sold = new CarterWare(2, -1),
            SoldTo = "Bram Hale",
        };

        string recalled = world.WhatHeRecalls(then);
        Assert.Contains("only had near 5 souls", recalled, StringComparison.Ordinal);
        Assert.Contains("Steve Hale was the village elder back then", recalled, StringComparison.Ordinal);
        Assert.Contains("Year 1, was it?", recalled, StringComparison.Ordinal);
        Assert.Contains("I sold Bram Hale barley seed, that time.", recalled, StringComparison.Ordinal);
        Assert.DoesNotContain("went up", recalled, StringComparison.Ordinal);
        Assert.DoesNotContain("going up", recalled, StringComparison.Ordinal);
    }

    [Fact]
    public void TheGreetingAndTheRecordAreInTheHash()
    {
        (SimLoop loop, _) = Coming(Carting);
        SimWorld world = loop.World;
        ToHisStand(loop);
        ulong waiting = StateHash.Compute(world);
        world.GreetTheCarter();
        Assert.NotEqual(waiting, StateHash.Compute(world));
        ulong greetedHash = StateHash.Compute(world);
        world.Carter!.Greeted = false; // the bit itself, the tick kept
        Assert.NotEqual(greetedHash, StateHash.Compute(world));
        world.Carter.Greeted = true;

        ulong greeted = StateHash.Compute(world);
        world.CarterRecord[0].SoldTo = "Bram Hale";
        Assert.NotEqual(greeted, StateHash.Compute(world));
    }

    [Theory]
    [InlineData(1UL)]
    [InlineData(2UL)]
    [InlineData(3UL)]
    [InlineData(4UL)]
    [InlineData(5UL)]
    [InlineData(6UL)]
    [InlineData(7UL)]
    [InlineData(8UL)]
    public void HisNextVisitComesInByAnotherSideAsOldTobinAndRemembersTheLast(ulong seed)
    {
        (SimLoop loop, _) = Coming(Carting with { Seed = seed });
        SimWorld world = loop.World;
        int firstIn = world.Carter!.InSide;
        ToHisStand(loop);
        world.GreetTheCarter();
        int bound = world.Config.TicksPerYear * 4;
        while (world.Carter is not null && bound-- > 0)
        {
            loop.StepOnce();
        }

        while (world.Carter is null && bound-- > 0)
        {
            loop.StepOnce();
        }

        CarterVisit again = world.Carter!;
        Assert.Equal(2 + world.Config.CarterYearsBetween, world.Clock.Year);
        Assert.NotEqual(firstIn, again.InSide);
        Moment moment = world.Moments[^1];
        Assert.StartsWith("Old Tobin's cart is on the ", moment.Title, StringComparison.Ordinal);
        Assert.Contains("The first time he has come since Year 2, 2 years ago.", moment.Body, StringComparison.Ordinal);
        Assert.Contains("was the village elder back then", moment.Body, StringComparison.Ordinal);
    }

    [Fact]
    public void WheatAloneForItsSummersCallsHimOnce()
    {
        SimLoop loop = SimFactory.CreatePhase0(Carting with { CarterBlueMoonFloor = 40, CarterOneCropSummers = 2 }, new InMemoryLogSink());
        SimWorld world = loop.World;
        FarmFixtures.RaiseAFarm(world);
        FarmFixtures.StepToTheStartOf(loop, Season.Summer);
        loop.StepOnce();
        Assert.Equal(1, world.CarterOneCropSummers);
        Assert.Equal(0, world.CarterCallsHeard);
        // The second summer's turn: word reaches the road, and — a summer day, the call heard — he sets off that day.
        loop.Step(world.Config.TicksPerYear);
        Assert.False(world.BarleyLearned);
        Assert.Equal(CarterCall.OneCrop, world.Carter?.Call);
        Assert.Equal(1 << (int)CarterCall.OneCrop, world.CarterCallsSpent);
        Assert.Equal(0, world.CarterCallsHeard);
    }

    [Fact]
    public void HeRecallsABuildingThatWentUpSinceAndOneThatWasGoingUp()
    {
        (SimLoop loop, _) = Coming(Carting);
        SimWorld world = loop.World;
        (int[] standing, _) = world.CountTheBuildings();
        int kind = Array.FindIndex(standing, n => n >= 1);
        Assert.True(kind >= 0 && (BuildingKind)kind is not (BuildingKind.Pile or BuildingKind.Home), $"first standing kind {(BuildingKind)kind}");
        string name = world.BuildingsCatalog.NameOf((BuildingKind)kind).ToLowerInvariant();
        int[] fewer = standing.ToArray();
        fewer[kind] = 0;
        var then = new CarterMemory
        {
            Year = 1, Call = CarterCall.BlueMoon, InSide = 0, Souls = world.Population, Elder = null,
            Standing = fewer, GoingUp = new int[standing.Length],
        };
        Assert.Equal($"I was here before you had a {name} at all.", world.WhatHeRecalls(then));

        then.GoingUp[kind] = 1;
        Assert.Equal($"The {name} was still going up, last I came through.", world.WhatHeRecalls(then));
    }
}
