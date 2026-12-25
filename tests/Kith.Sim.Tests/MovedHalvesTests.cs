using System.Text.Json.Nodes;
using Kith.Sim.Core;
using Kith.Sim.Determinism;
using Kith.Sim.Logging;
using Kith.Sim.Persistence;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

/// <summary>
/// ⭐ A building that is a store and a workplace on one ground — a barn, a market, a market stall, a trading post — moves as the one
/// building it is (D1388, `move-revamp.md §6`; Joe: <i>"Start the fix"</i>). Until then the store went and the workplace stayed.
/// </summary>
public sealed class MovedHalvesTests
{
    private readonly ITestOutputHelper _output;

    public MovedHalvesTests(ITestOutputHelper output) => _output = output;

    private const int Sheep = 1;

    internal static SimLoop AVillage(InMemoryLogSink? sink = null)
    {
        SimLoop loop = SimFactory.CreatePhase0(ShippedConfig.Established(), sink ?? new InMemoryLogSink());
        loop.World.TownHall ??= new TownHall { Position = Point.CentreOf(loop.World.Map.FoundingSite), Name = "the hall", RaisedAtTick = 1 };
        loop.World.MarketStallLearned = true;
        return loop;
    }

    /// <summary>One of <paramref name="kind"/>, raised by the sim where the sim allows it: its two halves.</summary>
    internal static (StoreBuilding Store, Workplace Work) Raise(SimWorld world, BuildingKind kind)
    {
        Workplace work = kind switch
        {
            BuildingKind.Barn => HerdTests.RaiseABarn(world),
            BuildingKind.TradingPost => TradeTests.RaiseAPost(world),
            _ => FoodChainTests.RaiseA(world, kind),
        };
        StoreBuilding store = Assert.Single(world.StoreBuildings, s => s.Position == work.Position);
        Assert.Equal((kind, kind), (world.BuildingKindOf(store)!.Value, world.BuildingKindOf(work)!.Value));
        return (store, work);
    }

    /// <summary>Ground clear of <paramref name="from"/> that the building on it may be moved to, or a turn where it stands.</summary>
    private static Point ASpotFor(SimWorld world, GridPos from, Angle facing)
    {
        BuildingKind kind = world.WhatStandsAt(from)!.Value;
        HashSet<GridPos> was = world.FootprintOn(from)!.Value.CoveredTiles().ToHashSet();
        for (int ring = 2; ring < 60; ring++)
        {
            for (int dy = -ring; dy <= ring; dy++)
            {
                for (int dx = -ring; dx <= ring; dx += Math.Abs(dy) == ring ? 1 : 2 * ring)
                {
                    var at = new GridPos(from.X + dx, from.Y + dy);
                    if (!world.Map.Contains(at))
                    {
                        continue;
                    }

                    Point spot = world.AnchorOn(kind, at);
                    List<GridPos> ground = world.FootprintOf(kind, spot, facing).CoveredTiles();
                    if (!ground.Exists(was.Contains) && !ground.Exists(world.HasSomethingToHarvest) && world.CanMoveTo(from, spot, facing).Allowed)
                    {
                        return spot;
                    }
                }
            }
        }

        throw new InvalidOperationException($"No ground to move the {kind} to.");
    }

    private static void Empty(StoreBuilding store)
    {
        foreach (Goods goods in Enum.GetValues<Goods>())
        {
            store.Store.TakeAll(goods);
        }
    }

    private static Workplace MarkTheMove(SimWorld world, GridPos from, Point to, Angle facing)
    {
        PlacementVerdict verdict = world.MarkRelocation(from, to, facing);
        Assert.True(verdict.Allowed, verdict.Reason);
        return Assert.Single(world.Workplaces, w => w.Construction?.MovingFrom is not null);
    }

    private static void Finish(SimWorld world, Workplace site)
    {
        for (int i = site.Construction!.WorkDone; i < site.Construction.Recipe.WorkTicks; i++)
        {
            site.Construction.Work();
        }

        world.Complete(site);
    }

    private static Workplace Move(SimWorld world, GridPos from, Point to, Angle facing)
    {
        Workplace site = MarkTheMove(world, from, to, facing);
        Finish(world, site);
        return site;
    }

    /// <summary>Nothing stands on any of <paramref name="ground"/>, whoever is asked.</summary>
    private static void AssertBare(SimWorld world, IEnumerable<GridPos> ground)
    {
        foreach (GridPos tile in ground)
        {
            Assert.Null(world.WhatStandsAt(tile));
            Assert.Null(world.WorkplaceCovering(tile));
            Assert.Null(world.StoreAt(tile));
            Assert.False(world.StandsOn(tile), $"something still stands on {tile}");
            Assert.Null(world.MoveUnderWay(tile));
        }
    }

    /// <summary>⭐ Both halves arrive as the one building: the new ground and facing, and everything each half had.</summary>
    [Theory]
    [InlineData(BuildingKind.Barn)]
    [InlineData(BuildingKind.Market)]
    [InlineData(BuildingKind.MarketStall)]
    [InlineData(BuildingKind.TradingPost)]
    public void BothHalvesMoveTogether(BuildingKind kind)
    {
        SimLoop loop = AVillage();
        SimWorld world = loop.World;
        (StoreBuilding store, Workplace work) = Raise(world, kind);
        GridPos from = work.Tile;
        Point stood = work.Position;
        List<GridPos> old = work.Footprint.CoveredTiles();
        Assert.True(world.Rename(store, "Longacre").Allowed);
        Assert.True(world.Rename(work, "Longacre").Allowed);
        Villager hand = world.Villagers.First(v => v.Alive && v.WorkplaceId == 0);
        hand.WorkplaceId = work.Id;
        work.WorkerIds.Add(hand.Id);
        work.StaffingOverride = 1;
        work.HandcartUses = 9;
        work.RepairedAtTick = 3;
        store.RepairedAtTick = 3;
        if (kind == BuildingKind.Barn)
        {
            HerdTests.GivePasture(world, work, 24);
            Assert.True(world.SetHerdKind(work, Sheep).Allowed);
            work.HerdHead = 4;
            work.HayPutOut = 5;
        }

        List<int> pasture = world.Zones.WorkGroundOf(work.Id).ToList();
        long takes = store.AllowedGoods;
        (int Store, int Work) ids = (store.Id, work.Id);
        int stores = world.StoreBuildings.Count, works = world.Workplaces.Count;

        Angle facing = work.Facing;
        Point to = ASpotFor(world, from, facing);
        Workplace site = MarkTheMove(world, from, to, facing);

        // It works where it stands until the builders finish, so goods may go in meanwhile: they go along.
        store.Store.Receive(Goods.Logs, 11);
        work.Store.Receive(Goods.Stone, 7);
        Finish(world, site);

        Assert.Equal((to, facing), (store.Position, store.Facing));
        Assert.Equal((to, facing), (work.Position, work.Facing));
        Assert.Same(store, world.StoreAt(work.Tile));
        Assert.Same(work, world.StandingWorkplaceCovering(store.Tile));
        Assert.Equal(ids, (store.Id, work.Id));
        Assert.Equal((site.Id, site.Id), (store.RaisedFromSiteId, work.RaisedFromSiteId));
        Assert.Equal((stores, works), (world.StoreBuildings.Count, world.Workplaces.Count));
        Assert.Equal(("Longacre", "Longacre"), (store.Name, work.Name));
        Assert.Equal((hand.Id, work.Id), (Assert.Single(work.WorkerIds), hand.WorkplaceId));
        Assert.Equal((1, 9, 3UL, 3UL), (work.StaffingOverride, work.HandcartUses, work.RepairedAtTick, store.RepairedAtTick));
        Assert.Equal((11, 7, takes), (store.Store[Goods.Logs], work.Store[Goods.Stone], store.AllowedGoods));
        Assert.Equal(pasture, world.Zones.WorkGroundOf(work.Id));
        if (kind == BuildingKind.Barn)
        {
            Assert.Equal((Sheep, 4, 5), (work.HerdKind, work.HerdHead, work.HayPutOut));
            Assert.Same(store, world.BarnStoreOf(work));
        }
        else if (kind == BuildingKind.TradingPost)
        {
            Assert.Same(store, world.PostStoreOf(work));
            Assert.Same(store, world.TheOpenPost());
        }

        // ⭐ And the old ground is anybody's: the same building could go up on it.
        AssertBare(world, old);
        Assert.Equal("There is nothing there to move.", world.WhyItStaysPut(from));
        PlacementVerdict again = world.CanBuildAt(kind, stood, facing: facing);
        Assert.True(again.Allowed, again.Reason);
    }

    /// <summary>The market the village is founded with was never raised from a site; it moves whole too.</summary>
    [Fact]
    public void TheFoundersMarketMovesWhole()
    {
        SimWorld world = AVillage().World;
        Workplace work = Assert.Single(world.Workplaces, w => w.Kind == JobKind.Marketer);
        StoreBuilding store = world.StoreAt(work.Tile)!;
        Empty(store);
        List<GridPos> old = work.Footprint.CoveredTiles();
        Move(world, work.Tile, ASpotFor(world, work.Tile, work.Facing), work.Facing);
        Assert.Equal((store.Position, store.Facing), (work.Position, work.Facing));
        AssertBare(world, old);
    }

    /// <summary>⭐ It moves again, turned this time, and turns where it stands.</summary>
    [Theory]
    [InlineData(BuildingKind.Barn)]
    [InlineData(BuildingKind.Market)]
    [InlineData(BuildingKind.MarketStall)]
    [InlineData(BuildingKind.TradingPost)]
    public void ItMovesAgain(BuildingKind kind)
    {
        SimWorld world = AVillage().World;
        (StoreBuilding store, Workplace work) = Raise(world, kind);
        var left = new List<GridPos>();
        Angle[] facings = { work.Facing, Angle.FromDegrees(90), Angle.FromDegrees(180) };
        foreach (Angle facing in facings)
        {
            List<GridPos> old = work.Footprint.CoveredTiles();
            Point to = ASpotFor(world, work.Tile, facing);
            Workplace site = Move(world, work.Tile, to, facing);
            Assert.Equal((to, facing, site.Id), (store.Position, store.Facing, store.RaisedFromSiteId));
            Assert.Equal((to, facing, site.Id), (work.Position, work.Facing, work.RaisedFromSiteId));
            left.AddRange(old);
        }

        AssertBare(world, left.Except(work.Footprint.CoveredTiles()));
    }

    /// <summary>⭐ Saved with the move half done, it finishes from the save as it would have without one.</summary>
    [Theory]
    [InlineData(BuildingKind.Barn)]
    [InlineData(BuildingKind.Market)]
    [InlineData(BuildingKind.MarketStall)]
    [InlineData(BuildingKind.TradingPost)]
    public void ASaveInTheMiddleOfAMoveFinishesIt(BuildingKind kind)
    {
        SimLoop loop = AVillage();
        SimWorld world = loop.World;
        (StoreBuilding store, Workplace work) = Raise(world, kind);
        List<GridPos> old = work.Footprint.CoveredTiles();
        Workplace site = MarkTheMove(world, work.Tile, ASpotFor(world, work.Tile, work.Facing), work.Facing);
        for (int i = 0; i < site.Construction!.Recipe.WorkTicks / 2; i++)
        {
            site.Construction.Work();
        }

        SimWorld back = Reopened(loop).World;
        Finish(world, site);
        Finish(back, Assert.Single(back.Workplaces, w => w.Construction?.MovingFrom is not null));
        Assert.Equal(StateHash.Compute(world), StateHash.Compute(back));
        Workplace works = back.FindWorkplace(work.Id)!;
        StoreBuilding stores = back.StoreBuildings.Single(s => s.Id == store.Id);
        Assert.Equal((work.Position, work.Position), (works.Position, stores.Position));
        AssertBare(back, old);
    }

    private static SimLoop Reopened(SimLoop loop) => SaveGame.Load(DocumentOf(loop), loop.World.Config, null);

    internal static JsonObject DocumentOf(SimLoop loop) =>
        JsonNode.Parse(SaveFile.TextOf(SaveGame.Capture(loop, "test", "2026-12-25 12:00", "test")))!.AsObject();

    /// <summary>⭐ Pulled down after a move, all of it goes: no half of it left on the old ground or the new.</summary>
    [Theory]
    [InlineData(BuildingKind.Barn)]
    [InlineData(BuildingKind.Market)]
    [InlineData(BuildingKind.MarketStall)]
    [InlineData(BuildingKind.TradingPost)]
    public void AMovedOnePulledDownIsGone(BuildingKind kind)
    {
        SimWorld world = AVillage().World;
        (StoreBuilding store, Workplace work) = Raise(world, kind);
        List<GridPos> ground = work.Footprint.CoveredTiles();
        Move(world, work.Tile, ASpotFor(world, work.Tile, work.Facing), work.Facing);
        ground.AddRange(store.Footprint.CoveredTiles());

        Assert.True(world.MarkDemolition(store.Tile).Allowed);
        Finish(world, world.DemolitionSiteAt(store.Tile)!);
        Assert.DoesNotContain(store, world.StoreBuildings);
        Assert.DoesNotContain(work, world.Workplaces);
        AssertBare(world, ground);
    }

    /// <summary>
    /// ⭐ EVERY KIND THERE IS: raised, moved, and nothing left on the ground it stood on — no list to remember to add a kind to.
    /// </summary>
    [Fact]
    public void NoKindLeavesAnythingBehind()
    {
        int kinds = 0, both = 0;
        foreach (BuildingKind kind in Enum.GetValues<BuildingKind>())
        {
            SimWorld world = SimFactory.CreatePhase0(VillageFixtures.Village, new InMemoryLogSink()).World;
            bool home = kind is BuildingKind.Home or BuildingKind.Cottage or BuildingKind.Manor;
            if (home || world.BuildingsCatalog[kind] is not BuildingRow row || row.SpansWater || row.Paves > 0 || kind == BuildingKind.PastureFence)
            {
                continue;
            }

            // Two bare spots, far enough apart that no kind's ground touches the other's. What may stand where is not the question here.
            GridPos centre = world.Map.FoundingSite;
            Point here = world.AnchorOn(kind, new GridPos(centre.X, centre.Y + 25)), there = world.AnchorOn(kind, new GridPos(centre.X, centre.Y - 25));
            Finish(world, ASite(world, kind, here, null));
            Footprint? raised = world.FootprintOn(here.ToTile());
            Assert.True(raised is not null, $"no {kind} went up");
            List<GridPos> old = raised.Value.CoveredTiles();
            both += world.StoreAt(here.ToTile()) is not null && world.StandingWorkplaceCovering(here.ToTile()) is not null ? 1 : 0;

            Finish(world, ASite(world, kind, there, here.ToTile()));
            AssertBare(world, old);
            Assert.Equal(kind, world.WhatStandsAt(there.ToTile()));
            kinds++;
        }

        _output.WriteLine($"{kinds} kinds moved, {both} of them a store and a workplace");
        Assert.True(kinds > 35 && both == 4, $"{kinds} kinds, {both} of them both");

        static Workplace ASite(SimWorld world, BuildingKind kind, Point at, GridPos? movingFrom)
        {
            (int width, int height) = world.ExtentOf(kind);
            var site = new Workplace
            {
                Store = new Stockpile(world.GoodsCatalog.Count),
                Id = 90_000 + world.Workplaces.Count,
                Kind = JobKind.Builder,
                Name = $"the test's {kind} (building)",
                Position = at,
                Capacity = 0,
                ExtentWidth = width,
                ExtentHeight = height,
                Construction = new ConstructionSite(new BuildingRecipe(1)) { Kind = kind, Name = $"the test's {kind}", MovingFrom = movingFrom },
            };
            world.Workplaces.Add(site);
            return site;
        }
    }

    /// <summary>⭐ Beasts on their way to a barn or a pen that moves turn to where it stands now, not to the ground it left.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ADroveFollowsTheMove(bool aBarn)
    {
        SimLoop loop = AVillage();
        SimWorld world = loop.World;
        Assert.True(world.SetJobLimit(JobKind.Herdsman, 0).Allowed);
        TradeTests.RaiseAPost(world);
        GridPos from;
        Func<int> held;
        if (aBarn)
        {
            Workplace barn = HerdTests.RaiseABarn(world);
            HerdTests.GivePasture(world, barn, 30);
            Assert.True(world.SetHerdKind(barn, Sheep).Allowed);
            (from, held) = (barn.Tile, () => barn.HerdHead);
        }
        else
        {
            Pen pen = HoldingPenTests.RaiseAPen(world);
            (from, held) = (pen.Tile, () => pen.HeadOf(Sheep));
        }

        world.LandTheBeasts(Sheep, 4);
        Drove drove = Assert.Single(world.Droves);
        loop.StepOnce();
        loop.StepOnce();
        GridPos met = drove.Standing;
        GridPos was = drove.Route[^1];
        Workplace site = MarkTheMove(world, from, ASpotFor(world, from, world.FacingOfWhatStandsAt(from)), world.FacingOfWhatStandsAt(from));
        GridPos now = site.Tile;
        Finish(world, site);

        Assert.Same(drove, Assert.Single(world.Droves));
        Assert.Equal(met, drove.Route[0]);
        Assert.NotEqual(was, drove.Route[^1]);
        Assert.True(drove.Route[^1].ManhattanDistanceTo(now) <= 4, $"the drove walks to {drove.Route[^1]}, and its goal stands at {now}");
        for (int t = 0; t < 3000 && world.Droves.Count > 0; t++)
        {
            loop.StepOnce();
        }

        Assert.Empty(world.Droves);
        Assert.Equal(4, held());
    }

    /// <summary>⭐ The roof goes too, whichever of the building's tiles the player pointed at to pick it up.</summary>
    [Fact]
    public void TheRoofGoesWhicheverTileWasPointedAt()
    {
        SimWorld world = AVillage().World;
        (StoreBuilding store, Workplace work) = Raise(world, BuildingKind.Barn);
        GridPos stood = store.Tile;
        world.RoofsLaid.Add(new RoofMark(stood, BuildingKind.Barn, Goods.Slate));
        GridPos corner = work.Footprint.CoveredTiles().First(t => t != stood);
        Move(world, corner, ASpotFor(world, corner, work.Facing), work.Facing);
        Assert.Null(world.RoofAt(stood, BuildingKind.Barn));
        Assert.Equal(Goods.Slate, world.RoofAt(store.Tile, BuildingKind.Barn));
    }

    /// <summary>⛔ A pasture is not fenced while its barn is on the move, as a fenced barn is not moved (D598).</summary>
    [Fact]
    public void ABarnOnTheMoveIsNotFenced()
    {
        SimWorld world = AVillage().World;
        (_, Workplace work) = Raise(world, BuildingKind.Barn);
        HerdTests.GivePasture(world, work, 24);
        string? before = world.WhyNotFence(work); // the ground's own answer, whatever it is here
        Assert.DoesNotContain("being moved", before ?? string.Empty, StringComparison.Ordinal);
        Workplace site = MarkTheMove(world, work.Tile, ASpotFor(world, work.Tile, work.Facing), work.Facing);
        Assert.Contains("being moved", world.WhyNotFence(work), StringComparison.Ordinal);
        Assert.Contains("being moved", world.FenceThePasture(work).Reason, StringComparison.Ordinal);
        world.CancelConstruction(site);
        Assert.Equal(before, world.WhyNotFence(work));
    }

    /// <summary>⭐ The market goes on being worked: its marketer comes to it on its new ground, and nobody walks to the old.</summary>
    [Fact]
    public void TheMarketerWorksWhereItStandsNow()
    {
        SimLoop loop = AVillage();
        SimWorld world = loop.World;
        Workplace work = Assert.Single(world.Workplaces, w => w.Kind == JobKind.Marketer);
        StoreBuilding store = world.StoreAt(work.Tile)!;
        loop.Step(world.Config.TicksPerDay * 10);
        Empty(store);
        GridPos old = work.Tile;
        Move(world, old, ASpotFor(world, old, work.Facing), work.Facing);

        int stocked = 0, stale = 0;
        for (int t = 0; t < world.Config.TicksPerSeason * 2; t++)
        {
            loop.StepOnce();
            stocked += world.Villagers.Exists(v => v.WorkplaceId == work.Id && v.Tile == work.Tile) ? 1 : 0;
            stale += world.Villagers.Exists(v => v.State == VillagerState.StockingTheMarket && v.LegTarget == old && v.LegTicks > Fixed.Zero) ? 1 : 0;
        }

        _output.WriteLine($"a marketer at the moved market {stocked} ticks, on the way to the old ground {stale}; it holds {store.Store.Held}");
        Assert.True(stocked > 0, "no marketer ever came to the moved market");
        Assert.Equal(0, stale);
        Assert.True(store.Store.Held > 0, "nothing was carried to the moved market");
    }

    /// <summary>⭐ The scorch of a fire goes with the building it is on, and is mended off it where it stands now.</summary>
    [Fact]
    public void AScorchMarkGoesWithIt()
    {
        SimWorld world = AVillage().World;
        (StoreBuilding store, Workplace work) = Raise(world, BuildingKind.Barn);
        GridPos stood = store.Tile;
        world.FireMarks.Add(new FireMark(stood, 5, Scorched: true));
        GridPos corner = work.Footprint.CoveredTiles().First(t => t != stood);
        Move(world, corner, ASpotFor(world, corner, work.Facing), work.Facing);
        Assert.Equal(new[] { new FireMark(store.Tile, 5, Scorched: true) }, world.FireMarks);
    }

    /// <summary>
    /// ⛔ A mend asked for while the move was under way does not stand on in the empty ground: what the builders were doing to the building
    /// is called off when it goes, as it is when the move is marked.
    /// </summary>
    [Fact]
    public void AMendAskedForMidMoveDoesNotStayBehind()
    {
        SimWorld world = AVillage().World;
        (StoreBuilding store, Workplace work) = Raise(world, BuildingKind.Barn);
        List<GridPos> old = work.Footprint.CoveredTiles();
        Workplace site = MarkTheMove(world, work.Tile, ASpotFor(world, work.Tile, work.Facing), work.Facing);
        world.Workplaces.Add(new Workplace
        {
            Store = new Stockpile(world.GoodsCatalog.Count),
            Id = 90_000,
            Kind = JobKind.Builder,
            Name = "a mend",
            Position = store.Position,
            Capacity = 0,
            ExtentWidth = store.ExtentWidth,
            ExtentHeight = store.ExtentHeight,
            Facing = store.Facing,
            Construction = new ConstructionSite(new BuildingRecipe(4)) { Kind = BuildingKind.Barn, Name = "a mend", Repairing = true },
        });
        Assert.NotNull(world.RepairSiteAt(work.Tile));
        Finish(world, site);
        Assert.DoesNotContain(world.Workplaces, w => w.Id == 90_000);
        AssertBare(world, old);
    }

    /// <summary>⛔ One thing at a time: what is coming down is not picked up, by any of its tiles, and what is to come down is not moved.</summary>
    [Fact]
    public void AMoveAndAPullingDownAreNeverBothOnOneBuilding()
    {
        SimWorld world = AVillage().World;
        (_, Workplace work) = Raise(world, BuildingKind.Barn);
        MarkTheMove(world, work.Tile, ASpotFor(world, work.Tile, work.Facing), work.Facing);
        Assert.True(world.MarkDemolition(work.Tile).Allowed);
        Assert.DoesNotContain(world.Workplaces, w => w.Construction?.MovingFrom is not null);
        foreach (GridPos tile in work.Footprint.CoveredTiles())
        {
            Assert.EndsWith("is being pulled down.", world.WhyItStaysPut(tile), StringComparison.Ordinal);
        }

        Assert.True(world.CancelDemolition(work.Tile));
        Assert.Null(world.WhyItStaysPut(work.Tile));
    }

    /// <summary>⭐ The carter turns on the road for the trading post's new ground, and draws up at it.</summary>
    [Fact]
    public void TheCarterTurnsForTheMovedPost()
    {
        Workplace? post = null;
        (SimLoop loop, InMemoryLogSink log) = CarterTests.Coming(CarterTests.Carting, w => post = TradeTests.RaiseAPost(w));
        SimWorld world = loop.World;
        StoreBuilding store = world.PostStoreOf(post!)!;
        CarterVisit visit = world.Carter!;
        Assert.Equal(world.DoorOf(store)!.Value.Doorstep, visit.Stand);
        loop.Step(3);
        Empty(store);
        List<GridPos> walked = visit.Route.Take(visit.Reached).ToList();
        Assert.True(!visit.Arrived && walked.Count > 1, "he was not on the road");
        int marked = visit.Felled;
        GridPos was = visit.Stand;
        Move(world, post!.Tile, ASpotFor(world, post.Tile, post.Facing), post.Facing);

        GridPos doorstep = world.DoorOf(store)!.Value.Doorstep;
        Assert.NotEqual(was, doorstep);
        Assert.Equal((doorstep, doorstep, walked.Count, marked), (visit.Stand, visit.Route[^1], visit.Reached, visit.Felled));
        Assert.Equal(walked, visit.Route.Take(walked.Count)); // the road he has come is the road he came
        Assert.Equal(visit.Route.Count, visit.ReachedAt.Count);
        for (int i = 1; i < visit.Route.Count; i++)
        {
            Assert.True(visit.Route[i].ManhattanDistanceTo(visit.Route[i - 1]) <= 2 && visit.ReachedAt[i] >= visit.ReachedAt[i - 1], $"he jumps at {i}");
        }

        CarterTests.ToHisStand(loop);
        Assert.Contains(log.Entries, e => e.Message.Contains("has drawn up at the trading post", StringComparison.Ordinal));

        // Moved again while he stands there: he stays where he drew up, and is not said to be by a cart he is nowhere near.
        Empty(store);
        Move(world, post.Tile, ASpotFor(world, post.Tile, post.Facing), post.Facing);
        Assert.Equal(doorstep, visit.Stand);
        GridPos camp = world.BandCamp.ToTile();
        bool near = Math.Abs(doorstep.X - camp.X) <= 3 && Math.Abs(doorstep.Y - camp.Y) <= 3;
        Assert.Equal(near ? world.WhereTheBandCamps : "by the roadside", world.WhereTheCarterStands);
        _output.WriteLine($"he stands {world.WhereTheCarterStands}, at {doorstep}; the bands camp at {camp}");
    }

    /// <summary>⭐ And the minstrel for the tavern's.</summary>
    [Fact]
    public void TheMinstrelTurnsForTheMovedTavern()
    {
        SimLoop loop = SimFactory.CreatePhase0(MinstrelTests.Config, new InMemoryLogSink());
        SimWorld world = loop.World;
        Workplace tavern = MinstrelTests.AnOpenTavern(world);
        MinstrelTests.Named(world, "Smith", JobKind.Smith, MinstrelTests.FiveYears(world));
        MinstrelTests.Until(loop, w => w.Minstrel?.Visit is not null, tavern);
        loop.Step(3);
        MinstrelVisit visit = world.Minstrel!.Visit!;
        GridPos was = visit.Stand;
        Assert.False(visit.Arrived);
        Move(world, tavern.Tile, ASpotFor(world, tavern.Tile, tavern.Facing), tavern.Facing);
        GridPos doorstep = world.DoorOf(tavern)!.Value.Doorstep;
        Assert.NotEqual(was, doorstep);
        Assert.Equal((doorstep, doorstep), (visit.Stand, visit.Route[^1]));
        MinstrelTests.Until(loop, w => w.Minstrel?.Visit is { Arrived: true }, tavern);
        Assert.Equal(visit.Route.Count, visit.ReachedAt.Count);
    }

    /// <summary>Put its workplace back where it stood, as every move left it before D1388.</summary>
    private static List<GridPos> SplitAsItUsedToBe(SimWorld world, Workplace work)
    {
        (Point stood, Angle faced, int site) = (work.Position, work.Facing, work.RaisedFromSiteId);
        Move(world, work.Tile, ASpotFor(world, work.Tile, work.Facing), work.Facing);
        work.MoveTo(stood, faced);
        work.RaisedFromSiteId = site;
        return work.Footprint.CoveredTiles();
    }

    /// <summary>⭐ A village saved with one left in two opens with it whole, where its store stands: as if the move had been right.</summary>
    [Theory]
    [InlineData(BuildingKind.Barn)]
    [InlineData(BuildingKind.Market)]
    [InlineData(BuildingKind.MarketStall)]
    [InlineData(BuildingKind.TradingPost)]
    public void ASplitOneIsPutTogetherAsItIsRead(BuildingKind kind)
    {
        SimLoop loop = AVillage();
        SimWorld world = loop.World;
        (StoreBuilding store, Workplace work) = Raise(world, kind);
        List<GridPos> old = SplitAsItUsedToBe(world, work);
        SimWorld back = Reopened(loop).World;

        StoreBuilding kept = back.StoreBuildings.Single(s => s.Id == store.Id);
        Workplace joined = back.FindWorkplace(work.Id)!;
        Assert.Equal((store.Position, store.Facing), (kept.Position, kept.Facing));
        Assert.Equal((store.Position, store.Facing, store.RaisedFromSiteId), (joined.Position, joined.Facing, joined.RaisedFromSiteId));
        AssertBare(back, old);

        work.MoveTo(store.Position, store.Facing);
        work.RaisedFromSiteId = store.RaisedFromSiteId;
        Assert.Equal(StateHash.Compute(world), StateHash.Compute(back));
    }

    /// <summary>⭐ And one that was turned where it stood, whose store faces one way and whose workplace the other.</summary>
    [Fact]
    public void ATurnedOneIsPutTogetherAsItIsRead()
    {
        SimLoop loop = AVillage();
        (StoreBuilding store, Workplace work) = Raise(loop.World, BuildingKind.Barn);
        store.MoveTo(store.Position, store.Facing + Angle.Right);
        store.RaisedFromSiteId = 77;
        Assert.NotEqual(store.Facing, work.Facing);
        Workplace joined = Reopened(loop).World.FindWorkplace(work.Id)!;
        Assert.Equal((store.Position, store.Facing, 77), (joined.Position, joined.Facing, joined.RaisedFromSiteId));
    }

    /// <summary>⛔ Two in two: each workplace goes to its own store, by the name it was born with — and where that does not tell them
    /// apart, or there is no store left to go to, nothing is guessed and all is left as it was saved.</summary>
    [Fact]
    public void NothingIsGuessedAboutASplitOne()
    {
        SimLoop loop = AVillage();
        SimWorld world = loop.World;
        (StoreBuilding aStore, Workplace a) = Raise(world, BuildingKind.Barn);
        (StoreBuilding bStore, Workplace b) = Raise(world, BuildingKind.Barn);
        SplitAsItUsedToBe(world, a);
        SplitAsItUsedToBe(world, b);
        Point aStood = a.Position, bStood = b.Position;

        SimWorld told = Reopened(loop).World;
        Assert.Equal((aStore.Position, bStore.Position), (told.FindWorkplace(a.Id)!.Position, told.FindWorkplace(b.Id)!.Position));

        JsonObject same = DocumentOf(loop);
        int renamed = 0;
        foreach (JsonNode? half in same["world"]!["workplaces"]!.AsArray().Concat(same["world"]!["stores"]!.AsArray()))
        {
            if ((string?)half!["born_as"] == b.BornAs)
            {
                half["born_as"] = a.BornAs;
                renamed++;
            }
        }

        Assert.Equal(2, renamed);
        SimWorld untold = SaveGame.Load(same, world.Config, null).World;
        Assert.Equal((aStood, bStood), (untold.FindWorkplace(a.Id)!.Position, untold.FindWorkplace(b.Id)!.Position));

        world.StoreBuildings.Remove(aStore);
        SimWorld alone = Reopened(loop).World;
        Assert.Equal((aStood, bStore.Position), (alone.FindWorkplace(a.Id)!.Position, alone.FindWorkplace(b.Id)!.Position));
    }
}
