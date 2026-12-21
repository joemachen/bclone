using System.Text.Json.Nodes;
using Kith.Sim.Core;
using Kith.Sim.Determinism;
using Kith.Sim.Logging;
using Kith.Sim.Persistence;
using Kith.Sim.World;
using Xunit;

namespace Kith.Sim.Tests;

/// <summary>
/// ⭐ THE DROVE (`specs/holding-pen.md §5.8`, slice B; Joe's W1–W10, <i>"All as recommended"</i>, D1343) — beasts walking on the map on
/// their own: a road taken once, room spoken for while they walk, a lost goal turned from, the edge walked off and turned back from,
/// and a save mid-walk.
/// </summary>
public sealed class DroveTests
{
    private const int Sheep = 1;

    private static SimLoop AVillage(InMemoryLogSink? sink = null)
    {
        SimLoop loop = SimFactory.CreatePhase0(ShippedConfig.Established(), sink ?? new InMemoryLogSink());
        Assert.True(loop.World.SetJobLimit(JobKind.Herdsman, 0).Allowed);
        loop.World.TownHall ??= new TownHall { Position = Point.CentreOf(loop.World.Map.FoundingSite), Name = "the hall", RaisedAtTick = 1 };
        return loop;
    }

    private static Workplace ASheepBarn(SimWorld world, int pasture, int head)
    {
        Workplace barn = HerdTests.RaiseABarn(world);
        HerdTests.GivePasture(world, barn, pasture);
        Assert.True(world.SetHerdKind(barn, Sheep).Allowed);
        barn.HerdHead = head;
        return barn;
    }

    private static bool Said(InMemoryLogSink sink, string words) =>
        sink.Entries.Any(e => e.Message.Contains(words, StringComparison.Ordinal));

    private static void WalkThemIn(SimLoop loop)
    {
        for (int t = 0; t < 3000 && loop.World.Droves.Count > 0; t++)
        {
            loop.StepOnce();
        }

        Assert.Empty(loop.World.Droves);
    }

    /// <summary>W1, W2: bought beasts walk from the post to the barn of their kind, every head of them on the map, and land when they get there.</summary>
    [Fact]
    public void ADroveWalksFromThePostToTheBarn()
    {
        var sink = new InMemoryLogSink();
        SimLoop loop = AVillage(sink);
        SimWorld world = loop.World;
        TradeTests.RaiseAPost(world);
        Workplace barn = ASheepBarn(world, 30, 0);

        world.LandTheBeasts(Sheep, 4);
        Drove drove = Assert.Single(world.Droves);
        Assert.Equal((DroveGoal.Barn, barn.Id, 4), (drove.Goal, drove.GoalId, drove.Head));
        Assert.True(drove.Route.Count > 2, $"a road of {drove.Route.Count} tiles");
        Assert.Equal(0, barn.HerdHead);

        loop.StepOnce();
        loop.StepOnce();
        Assert.True(drove.Reached >= 2, $"reached {drove.Reached} of {drove.Route.Count} after two ticks");
        Assert.Equal(0, barn.HerdHead);

        WalkThemIn(loop);
        Assert.Equal(4, barn.HerdHead);
        Assert.True(Said(sink, $"The 4 sheep from the trading post reached {barn.Name}'s pasture"));
    }

    /// <summary>W10: a drove is saved mid-walk and walks on after the load, tick for tick as it would have.</summary>
    [Fact]
    public void ADroveIsSavedMidWalk()
    {
        SimLoop loop = AVillage();
        SimWorld world = loop.World;
        TradeTests.RaiseAPost(world);
        Workplace barn = ASheepBarn(world, 30, 0);
        world.LandTheBeasts(Sheep, 4);
        loop.StepOnce();
        loop.StepOnce();
        Assert.Single(world.Droves);

        JsonObject document = SaveGame.Capture(loop, "test", "2026-12-21 12:00", "test");
        SimLoop loaded = SaveGame.Load(JsonNode.Parse(SaveFile.TextOf(document))!.AsObject(), world.Config, null);
        Assert.Equal(StateHash.Compute(world), StateHash.Compute(loaded.World));
        Drove back = Assert.Single(loaded.World.Droves);
        Assert.Equal(world.Droves[0].Reached, back.Reached);
        Assert.Equal(world.Droves[0].Route, back.Route);
        Assert.Equal(world.Droves[0].ReachedAt, back.ReachedAt);

        for (int t = 0; t < 400 && (world.Droves.Count > 0 || loaded.World.Droves.Count > 0); t++)
        {
            loop.StepOnce();
            loaded.StepOnce();
        }

        Assert.Empty(loaded.World.Droves);
        Assert.Equal(4, loaded.World.FindWorkplace(barn.Id)!.HerdHead);
        Assert.Equal(StateHash.Compute(world), StateHash.Compute(loaded.World));
    }

    /// <summary>W3: the barn a drove walks to is pulled down — it turns from where it stands to the next place with room, and the log says why.</summary>
    [Fact]
    public void ADroveWhoseBarnIsPulledDownTurnsToAPen()
    {
        var sink = new InMemoryLogSink();
        SimLoop loop = AVillage(sink);
        SimWorld world = loop.World;
        TradeTests.RaiseAPost(world);
        Pen pen = HoldingPenTests.RaiseAPen(world);
        Workplace barn = ASheepBarn(world, 30, 0);
        world.LandTheBeasts(Sheep, 4);
        Assert.Equal(DroveGoal.Barn, Assert.Single(world.Droves).Goal); // the barn first, though the pen is there (W2)

        while (world.Tick % (ulong)world.Config.TicksPerDay != 2UL)
        {
            loop.StepOnce(); // off the day's beat, so it is the guard that turns them, not the daily judging
        }

        world.Demolish(barn);
        loop.StepOnce();
        Drove turned = Assert.Single(world.Droves);
        Assert.Equal((DroveGoal.Pen, pen.Id), (turned.Goal, turned.GoalId));
        Assert.True(Said(sink, $"The 4 sheep from the trading post lost the place they were walking to and set off for {pen.Name}"),
            string.Join("\n", sink.Entries.TakeLast(5).Select(e => e.Message)));

        WalkThemIn(loop);
        Assert.Equal(4, pen.HeadOf(Sheep));
    }

    /// <summary>W4: beasts with nowhere to go walk for the valley's edge — and turn back, on the next day's beat, when a pen is built.</summary>
    [Fact]
    public void ADroveDrivenOffTurnsBackWhenAPenIsBuilt()
    {
        var sink = new InMemoryLogSink();
        SimLoop loop = AVillage(sink);
        SimWorld world = loop.World;
        TradeTests.RaiseAPost(world);
        world.LandTheBeasts(Sheep, 3);
        Drove off = Assert.Single(world.Droves);
        Assert.Equal(DroveGoal.Edge, off.Goal);
        Assert.True(off.Route.Count > world.Config.TicksPerDay * 2, $"the edge is {off.Route.Count} tiles off — too near to test a turn");

        Pen pen = HoldingPenTests.RaiseAPen(world);
        for (int t = 0; t < world.Config.TicksPerDay && world.Droves[0].Goal == DroveGoal.Edge; t++)
        {
            loop.StepOnce();
        }

        Assert.Equal(DroveGoal.Pen, Assert.Single(world.Droves).Goal);
        Assert.True(Said(sink, $"The 3 sheep from the trading post turned back from the valley's edge and set off for {pen.Name}"));
        WalkThemIn(loop);
        Assert.Equal(3, pen.HeadOf(Sheep));
    }

    /// <summary>W4: a drove that reaches the edge is gone for good, and the log says so.</summary>
    [Fact]
    public void ADroveReachingTheEdgeIsGoneAndSaid()
    {
        var sink = new InMemoryLogSink();
        SimLoop loop = AVillage(sink);
        SimWorld world = loop.World;
        TradeTests.RaiseAPost(world);
        world.LandTheBeasts(Sheep, 2);
        Assert.Equal(DroveGoal.Edge, Assert.Single(world.Droves).Goal);

        WalkThemIn(loop);
        Assert.True(Said(sink, "The 2 sheep from the trading post walked off the valley — there was no room for them anywhere."));
    }

    /// <summary>§5.8: the road is taken once, when the drove sets out — never re-found as it walks (a counter, the fold's way).</summary>
    [Fact]
    public void ADroveRouteIsTakenOnceNotPerTick()
    {
        SimLoop loop = AVillage();
        SimWorld world = loop.World;
        TradeTests.RaiseAPost(world);
        _ = ASheepBarn(world, 30, 0);
        world.LandTheBeasts(Sheep, 4);
        int taken = world.DroveRoutesTaken;
        Assert.True(world.Droves[0].Route.Count > 2);

        WalkThemIn(loop);
        Assert.Equal(taken, world.DroveRoutesTaken);
    }

    /// <summary>§5.8: a pen's room counts the head walking to it — two droves never fill one place twice.</summary>
    [Fact]
    public void RoomCountsTheHeadOnTheirWay()
    {
        SimLoop loop = AVillage();
        SimWorld world = loop.World;
        TradeTests.RaiseAPost(world);
        Pen pen = HoldingPenTests.RaiseAPen(world);

        world.LandTheBeasts(Sheep, 8);
        Assert.Equal(2, world.RoomIn(pen));
        Assert.Equal(8, world.WalkingTo(DroveGoal.Pen, pen.Id));

        world.LandTheBeasts(Sheep, 5);
        Assert.Equal(0, world.RoomIn(pen));
        Assert.Equal(10, world.WalkingTo(DroveGoal.Pen, pen.Id));
        Assert.Contains(world.Droves, d => d.Goal == DroveGoal.Edge && d.Head == 3);

        WalkThemIn(loop);
        Assert.Equal(10, pen.HeadOf(Sheep));
    }

    /// <summary>§6: every field of a drove moves the hash — each poked alone and put back.</summary>
    [Fact]
    public void ADroveIsHashed()
    {
        SimLoop loop = AVillage();
        SimWorld world = loop.World;
        TradeTests.RaiseAPost(world);
        _ = ASheepBarn(world, 30, 0);
        world.LandTheBeasts(Sheep, 4);
        Drove drove = Assert.Single(world.Droves);
        ulong before = StateHash.Compute(world);
        foreach (Action<int> poke in new Action<int>[]
            {
                n => drove.Head += n, n => drove.Reached += n, n => drove.GoalId += n, n => drove.ReachedAt[^1] = (ulong)((long)drove.ReachedAt[^1] + n),
            })
        {
            poke(1);
            Assert.NotEqual(before, StateHash.Compute(world));
            poke(-1);
            Assert.Equal(before, StateHash.Compute(world));
        }
    }

    /// <summary>§5.8: a pen filled while a drove walks to it — the drove lands what fits, and the rest walk on, said.</summary>
    [Fact]
    public void ADroveFindingTooLittleRoomLandsWhatFits()
    {
        var sink = new InMemoryLogSink();
        SimLoop loop = AVillage(sink);
        SimWorld world = loop.World;
        TradeTests.RaiseAPost(world);
        Pen pen = HoldingPenTests.RaiseAPen(world);
        world.LandTheBeasts(Sheep, 4);
        pen.AddHead(0, 8); // eight cattle put in while the sheep walk

        WalkThemIn(loop);
        Assert.Equal(2, pen.HeadOf(Sheep));
        Assert.True(Said(sink, "2 of the sheep from the trading post found no room when they got there"),
            string.Join("\n", sink.Entries.TakeLast(6).Select(e => e.Message)));
    }

    /// <summary>
    /// P10 with walking: a never-picked barn is claimed by the first drove that sets out for it — no other kind walks there too. Cattle
    /// first, whose kind (0) leaves <c>HerdKind</c> null: only the head walking says the barn is spoken for.
    /// </summary>
    [Fact]
    public void ABarnNeverPickedIsClaimedByTheFirstDroveToSetOut()
    {
        SimLoop loop = AVillage();
        SimWorld world = loop.World;
        TradeTests.RaiseAPost(world);
        Workplace barn = HerdTests.RaiseABarn(world);
        HerdTests.GivePasture(world, barn, 30);
        world.LandTheBeasts(0, 3);
        Assert.Null(barn.HerdKind);
        Assert.Equal(3, world.WalkingTo(DroveGoal.Barn, barn.Id));

        world.LandTheBeasts(Sheep, 2); // the barn is spoken for, by cattle
        Assert.DoesNotContain(world.Droves, d => d.Goal == DroveGoal.Barn && d.Animal == Sheep);
        world.LandTheBeasts(2, 2); // and pigs
        Assert.DoesNotContain(world.Droves, d => d.Goal == DroveGoal.Barn && d.Animal == 2);
    }

    /// <summary>§5.8: a barn's room counts the head walking to it — a second drove takes only what is left, the rest go on.</summary>
    [Fact]
    public void ABarnsRoomCountsTheHeadOnTheirWay()
    {
        SimLoop loop = AVillage();
        SimWorld world = loop.World;
        TradeTests.RaiseAPost(world);
        Workplace barn = ASheepBarn(world, 30, 0);
        int room = world.BarnRoomFor(barn, Sheep);
        Assert.True(room > 4, $"a 30-tile sheep barn has room for {room}");

        world.LandTheBeasts(Sheep, room - 2);
        Assert.Equal(2, world.BarnRoomFor(barn, Sheep));
        world.LandTheBeasts(Sheep, 5);
        Assert.Equal(room, world.WalkingTo(DroveGoal.Barn, barn.Id));
        Assert.Contains(world.Droves, d => d.Goal == DroveGoal.Edge && d.Head == 3);
    }
}
