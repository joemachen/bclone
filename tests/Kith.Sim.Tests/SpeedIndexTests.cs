using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Logging;
using Kith.Sim.World;
using Xunit;

namespace Kith.Sim.Tests;

/// <summary>
/// ⭐ The indexes and memos of D1284 (the code review's speed findings) give the answers the scans they replace gave — each held
/// against its scan on a running village, so an index that goes stale goes red here, not in a golden that moved for no reason.
/// </summary>
public sealed class SpeedIndexTests
{
    private sealed record Thing(int Id);

    private static SimLoop AVillage(int years)
    {
        SimConfig config = VillageFixtures.Village;
        SimLoop loop = SimFactory.CreatePhase0(config, new InMemoryLogSink(LogLevel.Warn));
        loop.Step(config.TicksPerYear * years);
        return loop;
    }

    [Fact]
    public void AnIdIndexAnswersAsTheScanDoesThroughAddsAndRemovals()
    {
        var list = new List<Thing>();
        var index = new IdIndex<Thing>(list, t => t.Id);
        for (int id = 1; id <= 6; id++)
        {
            list.Add(new Thing(id));
        }

        Assert.Same(list[2], index.Find(3));
        list.RemoveAt(1); // every later one moves down a place
        Assert.Null(index.Find(2));
        Assert.Same(list[1], index.Find(3));
        Assert.Same(list[4], index.Find(6));
        list.Add(new Thing(9));
        Assert.Same(list[^1], index.Find(9));
        list.Clear();
        Assert.Null(index.Find(3));
        list.Add(new Thing(3));
        Assert.Same(list[0], index.Find(3));
    }

    [Fact]
    public void TheLookupsLivingCountsHeldAndWellsAgreeWithTheirScansAcrossAVillagesYears()
    {
        SimConfig config = VillageFixtures.Village;
        SimLoop loop = SimFactory.CreatePhase0(config, new InMemoryLogSink(LogLevel.Warn));
        SimWorld world = loop.World;
        int checkedHouseholds = 0;
        int checkedWellTiles = 0;

        for (int year = 1; year <= 40; year++)
        {
            loop.Step(config.TicksPerYear);

            // Wells raised and pulled down, so the rings have to follow both ways (the fixture valley builds none of its own).
            if (year == 10)
            {
                ObstacleTests.RaiseAWellNearTheFounding(world);
            }

            if (year == 20)
            {
                ObstacleTests.RaiseAWellNearTheFounding(world, from: 7);
            }

            if (year == 30)
            {
                world.Demolish(world.Wells[0]);
            }

            foreach (Villager v in world.Villagers)
            {
                Assert.Same(v, world.FindVillager(v.Id));
            }

            foreach (Workplace w in world.Workplaces)
            {
                Assert.Same(w, world.FindWorkplace(w.Id));
            }

            foreach (Household h in world.Households)
            {
                Assert.Same(h, world.FindHousehold(h.Id));
                int byScan = world.Villagers.Count(v => v.Alive && v.HouseholdId == h.Id);
                Assert.Equal(byScan, world.LivingMembersOf(h));
                checkedHouseholds++;
            }

            int[] heldOfEach = world.HeldOfEveryGood();
            for (int g = 0; g < world.GoodsCatalog.Count; g++)
            {
                Assert.Equal(world.HeldAgainstItsLimit((Goods)g), world.HeldAgainstItsLimitFrom((Goods)g, heldOfEach));
            }

            if (year % 5 == 0)
            {
                for (int y = world.Map.MinY - 1; y <= world.Map.MinY + world.Map.Height; y++)
                {
                    for (int x = world.Map.MinX - 1; x <= world.Map.MinX + world.Map.Width; x++)
                    {
                        var tile = new GridPos(x, y);
                        bool byScan = world.BesideAWellByScan(tile);
                        Assert.Equal(byScan, world.BesideAWell(tile));
                        checkedWellTiles += byScan ? 1 : 0;
                    }
                }
            }
        }

        Assert.True(checkedHouseholds > 40, $"only {checkedHouseholds} household-years were checked");
        Assert.True(checkedWellTiles > 0, "no tile beside a well was ever checked — the village built no well");
    }

    [Fact]
    public void ALivingCountMovesTheMomentSomebodyDiesOrMovesHouse()
    {
        SimWorld world = AVillage(5).World;
        Villager someone = world.Villagers.First(v => v.Alive);
        Household home = world.FindHousehold(someone.HouseholdId)!;
        Household other = world.Households.First(h => h.Id != home.Id);
        int before = world.LivingMembersOf(home);
        int otherBefore = world.LivingMembersOf(other);

        someone.HouseholdId = other.Id;
        Assert.Equal(before - 1, world.LivingMembersOf(home));
        Assert.Equal(otherBefore + 1, world.LivingMembersOf(other));

        someone.Alive = false;
        Assert.Equal(otherBefore, world.LivingMembersOf(other));
    }

    [Fact]
    public void WhatTheVillageKnowsIsNeverHeldThroughAChange()
    {
        SimConfig config = VillageFixtures.Village;
        SimLoop loop = SimFactory.CreatePhase0(config, new InMemoryLogSink(LogLevel.Warn));
        loop.World.CheckHeldKnowledge = true;

        // Any held answer that differs from a fresh one throws, which faults the loop and fails here.
        loop.Step(config.TicksPerYear * 30);

        Assert.True(loop.World.HeldAnswersChecked > 1000,
            $"only {loop.World.HeldAnswersChecked} held answers were checked — the holds were not exercised");
    }
}
