using System.Text.Json.Nodes;
using Kith.Sim.Core;
using Kith.Sim.Determinism;
using Kith.Sim.Logging;
using Kith.Sim.Persistence;
using Kith.Sim.World;
using Xunit;

namespace Kith.Sim.Tests;

/// <summary>
/// ⭐ Trade step 5 (`trade-economy.md §7`, D1364): <i>Ask it to wait</i> — Joe's <i>"maybe the boat can be asked to wait a few
/// days"</i>. Each press keeps a tied-up boat <c>trade_boat_wait_days</c> (5) longer, <c>trade_boat_wait_most_days</c> (10) at most
/// a visit, and never so late it cannot sail off the map before winter. It costs nothing. Saved and hashed, so the cap holds
/// across a save and a load.
/// </summary>
public sealed class AskTheBoatToWaitTests
{
    /// <summary>A post with the region awake and a boat from the hills tied up, docked <paramref name="dockedOnDay"/> of its season.</summary>
    private static (SimLoop Loop, SimWorld World) TiedUp(Season season = Season.Summer, int dockedOnDay = 3)
    {
        SimLoop loop = SimFactory.CreatePhase0(ShippedConfig.Established(), new InMemoryLogSink());
        TradeTests.RaiseAPost(loop.World);
        while (loop.World.RegionAwakeSince == 0)
        {
            loop.StepOnce();
        }

        SimWorld world = loop.World;
        ulong year = world.Tick / (ulong)world.Config.TicksPerYear;
        ulong docks = (year * (ulong)world.Config.TicksPerYear) + ((ulong)season * (ulong)world.Config.TicksPerSeason)
            + ((ulong)(dockedOnDay - 1) * (ulong)world.Config.TicksPerDay);
        if (docks <= world.Tick)
        {
            docks += (ulong)world.Config.TicksPerYear;
        }

        while (world.Tick < docks)
        {
            loop.StepOnce();
        }

        world.Boat = new TradeBoat
        {
            NeighbourId = 0,
            AppearsAtTick = world.Tick - world.BoatSailTicks,
            DocksAtTick = world.Tick - 1,
            LeavesAtTick = world.Tick - 1 + world.BoatDockTicks,
            GoodsLeftAboard = new int[world.GoodsCatalog.Count],
            HeadLeftAboard = new int[world.Config.Animals.Count],
        };
        Assert.True(world.BoatIsDocked);
        return (loop, world);
    }

    private static ulong Days(SimWorld world, int days) => (ulong)days * (ulong)world.Config.TicksPerDay;

    /// <summary>A press keeps it five days more and says until when; a second makes ten; a third is refused at the cap.</summary>
    [Fact]
    public void EachPressKeepsItFiveDaysAndTenAtMost()
    {
        (_, SimWorld world) = TiedUp();
        ulong leaves = world.Boat!.LeavesAtTick;
        Assert.Equal(5, world.Config.TradeBoatWaitDays);
        Assert.Equal(10, world.Config.TradeBoatWaitMostDays);

        PlacementVerdict first = world.AskTheBoatToWait();
        Assert.True(first.Allowed, first.Reason);
        Assert.Equal(leaves + Days(world, 5), world.Boat!.LeavesAtTick);
        Assert.Equal(5, world.Boat!.WaitedDays);
        Assert.Equal($"The boat from {world.NeighbourName(0)} will wait until the {world.SayTheDayOf(world.Boat!.LeavesAtTick)}.", first.Warning);

        Assert.True(world.AskTheBoatToWait().Allowed);
        Assert.Equal(leaves + Days(world, 10), world.Boat!.LeavesAtTick);
        Assert.Equal(10, world.Boat!.WaitedDays);

        PlacementVerdict third = world.AskTheBoatToWait();
        Assert.False(third.Allowed);
        Assert.Equal($"It has waited 10 days already — it leaves on the {world.SayTheDayOf(world.Boat!.LeavesAtTick)}.", third.Reason);
        Assert.Equal(leaves + Days(world, 10), world.Boat!.LeavesAtTick);
    }

    /// <summary>Late in autumn it waits only as long as it can and still sail off the map before winter — then not at all.</summary>
    [Fact]
    public void ItIsNeverKeptSoLateItCannotBeHomeBeforeWinter()
    {
        int days = ShippedConfig.Established().DaysPerSeason;
        (_, SimWorld world) = TiedUp(Season.Fall, days - 15); // ⚠️ a day earlier and five days land exactly on the last day: the cap went untested
        ulong year = world.Tick / (ulong)world.Config.TicksPerYear;
        ulong winter = (year * (ulong)world.Config.TicksPerYear) + (3UL * (ulong)world.Config.TicksPerSeason);
        ulong latest = winter - world.BoatSailTicks - 1;
        Assert.True(world.Boat!.LeavesAtTick < latest && world.Boat!.LeavesAtTick + Days(world, 5) > latest,
            "the premise: five days more would carry it past winter");

        for (int press = 0; press < 3 && world.Boat!.LeavesAtTick < latest; press++)
        {
            Assert.True(world.AskTheBoatToWait().Allowed);
        }

        Assert.Equal(latest, world.Boat!.LeavesAtTick);
        Assert.True(world.Boat!.LeavesAtTick + world.BoatSailTicks < winter, "it is off the map before winter's first tick");
        PlacementVerdict refused = world.AskTheBoatToWait();
        Assert.False(refused.Allowed);
        Assert.Equal($"It must be home before winter — it leaves on the {world.SayTheDayOf(latest)}.", refused.Reason);
    }

    /// <summary>Refused, and said why, with no boat tied up.</summary>
    [Fact]
    public void WithNoBoatTiedUpItIsRefused()
    {
        (_, SimWorld world) = TiedUp();
        world.Boat = world.Boat! with { DocksAtTick = world.Tick + 5, LeavesAtTick = world.Tick + 50 };
        PlacementVerdict said = world.AskTheBoatToWait();
        Assert.False(said.Allowed);
        Assert.Equal("No boat is tied up at the post.", said.Reason);
    }

    /// <summary>Saved and loaded mid-wait, the days waited hold, so the cap holds; and they are in the hash.</summary>
    [Fact]
    public void TheDaysWaitedAreSavedAndHashed()
    {
        (SimLoop loop, SimWorld world) = TiedUp();
        ulong before = StateHash.Compute(world);
        Assert.True(world.AskTheBoatToWait().Allowed);
        ulong waited = StateHash.Compute(world);
        Assert.NotEqual(before, waited);

        world.Boat = world.Boat! with { WaitedDays = 6 };
        Assert.NotEqual(waited, StateHash.Compute(world)); // the days themselves, not only the tick they moved
        world.Boat = world.Boat! with { WaitedDays = 5 };

        JsonObject saved = SaveGame.Capture(loop, "test", "now", "code");
        SimWorld back = SaveGame.Load(JsonNode.Parse(SaveFile.TextOf(saved))!.AsObject(), world.Config, new InMemoryLogSink()).World;
        Assert.Equal(5, back.Boat!.WaitedDays);
        Assert.Equal(waited, StateHash.Compute(back));
        Assert.True(back.AskTheBoatToWait().Allowed);
        Assert.False(back.AskTheBoatToWait().Allowed); // ten in all: the load did not reset the cap

        // A save from before the boat could wait has waited nothing.
        Assert.True(saved["world"]!["boat"]!.AsObject().Remove("waited_days"));
        SimWorld old = SaveGame.Load(JsonNode.Parse(SaveFile.TextOf(saved))!.AsObject(), world.Config, new InMemoryLogSink()).World;
        Assert.Equal(0, old.Boat!.WaitedDays);
    }

    /// <summary>The waiting boat really stays: it is still tied up the day it would have left, and gone the tick after its new day.</summary>
    [Fact]
    public void TheBoatStaysTiedUpUntilItsNewDay()
    {
        (SimLoop loop, SimWorld world) = TiedUp();
        ulong leaves = world.Boat!.LeavesAtTick;
        Assert.True(world.AskTheBoatToWait().Allowed);
        while (world.Tick <= leaves)
        {
            loop.StepOnce();
        }

        Assert.True(world.BoatIsDocked, "it left on its old day");
        while (world.Tick <= leaves + Days(world, 5))
        {
            loop.StepOnce();
        }

        Assert.False(world.BoatIsDocked);
    }

    /// <summary>A day of the season, in words: <i>"24th of summer"</i>, with the right ending.</summary>
    [Fact]
    public void ADayIsSaidWithItsEnding()
    {
        SimWorld world = TiedUp().World;
        ulong year = world.Tick / (ulong)world.Config.TicksPerYear * (ulong)world.Config.TicksPerYear;
        ulong summer = year + (ulong)world.Config.TicksPerSeason;
        foreach ((int day, string said) in new[] { (1, "1st"), (2, "2nd"), (3, "3rd"), (4, "4th"), (11, "11th"), (12, "12th"), (13, "13th"), (21, "21st"), (22, "22nd"), (23, "23rd"), (24, "24th") })
        {
            if (day <= world.Config.DaysPerSeason)
            {
                Assert.Equal($"{said} of summer", world.SayTheDayOf(summer + Days(world, day - 1)));
            }
        }
    }
}
