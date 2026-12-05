using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Logging;
using Kith.Sim.Systems;
using Kith.Sim.World;
using Xunit;

namespace Kith.Sim.Tests;

/// <summary>
/// ⭐ THE HERDSMAN TENDS HIS HERD (D1060; Joe, 2026-12-05: <i>"the herdsmen should 'tend' their livestock ... i havent seen any
/// workers in the sheep field"</i>; <c>warm-clothing.md §12.4</c> call 14, <i>"Call 14 agree"</i>): with the herd's work done
/// and no ground to tidy or harvest to help with, out to a beast where it grazes for a day, spring to autumn, cattle and sheep
/// alike — where until now he went home to wait. The look only: nothing made, grown or learned (the farmer's tending, D511).
/// </summary>
public sealed class HerdTendingTests
{
    private const int Sheep = 1;

    /// <summary>
    /// A flock with its pasture, a year on (the founding's food first, ShearingTests' shape), stepped to <paramref name="season"/>.
    /// Two grown villagers are pinned to the herd, so its seats stay filled when it asks for nothing — as his Ashbourne's two
    /// hands stayed seated all summer and autumn — and the test is of what a seated herdsman does, not of the quota.
    /// </summary>
    private static (SimLoop Loop, Workplace Barn) AKeptFlock(Season season, SimConfig? config = null)
    {
        SimLoop loop = SimFactory.CreatePhase0(config ?? ShippedConfig.Established(), new InMemoryLogSink());
        SimWorld world = loop.World;
        Workplace barn = HerdTests.RaiseABarn(world);
        HerdTests.GivePasture(world, barn, 60);
        Assert.True(world.SetHerdKind(barn, Sheep).Allowed);
        barn.HerdHead = 10;
        foreach (Villager hand in world.Villagers.Where(v => v.Alive && v.CanWork).OrderBy(v => v.Id).Take(2))
        {
            world.SetPinnedTrade(hand, JobKind.Herdsman);
        }

        StepToTheStartOf(loop, Season.Spring);
        barn.HerdHead = 10;
        StepToTheStartOf(loop, season);
        return (loop, barn);
    }

    private static void HayIn(SimWorld world, Workplace barn)
    {
        StoreBuilding store = world.BarnStoreOf(barn)!;
        int wanted = world.WinterHayWanted(barn) - store.Store[Goods.Hay];
        if (wanted > 0)
        {
            store.Store.Receive(Goods.Hay, wanted);
        }
    }

    private static void StepToTheStartOf(SimLoop loop, Season season)
    {
        do
        {
            loop.StepOnce();
        }
        while (!(loop.World.Clock.Season == season && loop.World.Clock.DayOfSeason == 1
            && loop.World.Tick % (ulong)loop.World.Config.TicksPerDay == 0UL));
    }

    /// <summary>Ticks the barn's hands spent tending, each checked standing at a beast of the herd, where it grazes.</summary>
    private static int TendingTicks(SimLoop loop, Workplace barn, int days, HashSet<GridPos>? at = null)
    {
        SimWorld world = loop.World;
        int ticks = 0;
        for (int t = 0; t < days * world.Config.TicksPerDay; t++)
        {
            loop.StepOnce();
            HayIn(world, barn);
            foreach (int id in barn.WorkerIds)
            {
                Villager v = world.FindVillager(id)!;
                if (v.State != VillagerState.TendingTheHerd || v.ActionTicksRemaining <= 0)
                {
                    continue;
                }

                Assert.Contains(v.Tile, Enumerable.Range(0, barn.HerdHead).Select(head => world.WhereToTend(barn, head)).OfType<GridPos>());
                Assert.Equal("tending the herd", BehaviorSystem.Describe(v.State));
                if (!v.JustAte)
                {
                    Assert.Equal($"tending the herd at {barn.Name}", v.DescribeState(barn.Name));
                }
                at?.Add(v.Tile);
                ticks++;
            }
        }

        return ticks;
    }

    /// <summary>
    /// ⭐ Out among the herd: a summer with the flock shorn and the hay in, the herdsmen spend days at the beasts — several of them,
    /// not one — and go home between (the farmer's shape, D511): nobody tends from anywhere but a rest at home.
    /// </summary>
    [Fact]
    public void AHerdsmanWithTheHerdsWorkDoneTendsIt()
    {
        (SimLoop loop, Workplace barn) = AKeptFlock(Season.Summer);
        SimWorld world = loop.World;
        for (int t = 0; t < world.Config.TicksPerSeason / 2 && world.ShearIsOwed(barn); t++)
        {
            loop.StepOnce();
        }

        Assert.False(world.ShearIsOwed(barn), "the flock was not shorn by the summer's half");
        var at = new HashSet<GridPos>();
        int ticks = TendingTicks(loop, barn, 10, at);

        Assert.True(barn.WorkerIds.Count > 0, "nobody keeps the herd");
        Assert.True(ticks >= 8, $"only {ticks} ticks tending in ten summer days with the work done");
        Assert.True(at.Count >= 2, $"the herd was tended at only {at.Count} beasts");

        // The look only, as the farmer's (D511): no trade grows from it.
        Assert.False(SkillSystem.OutOnTheWork(VillagerState.TendingTheHerd));
    }

    /// <summary>
    /// ⭐ A tend is set out on from a rest at home, never straight from the herd's branch (D1060): a herdsman who tended beast after
    /// beast was the one free in his household every few ticks, took its fetches — which come before any job — and on his
    /// Ashbourne sheared 19 of 32. Every tend here begins with its herdsman last seen resting at home.
    /// </summary>
    [Fact]
    public void AHerdsmanSetsOutToTendFromARestAtHome()
    {
        (SimLoop loop, Workplace barn) = AKeptFlock(Season.Fall);
        SimWorld world = loop.World;
        var before = new Dictionary<int, VillagerState>();
        int setOut = 0;
        for (int t = 0; t < 20 * world.Config.TicksPerDay; t++)
        {
            foreach (int id in barn.WorkerIds)
            {
                before[id] = world.FindVillager(id)!.State;
            }

            loop.StepOnce();
            HayIn(world, barn);
            foreach (int id in barn.WorkerIds)
            {
                if (world.FindVillager(id)!.State == VillagerState.TendingTheHerd && before.GetValueOrDefault(id) != VillagerState.TendingTheHerd)
                {
                    Assert.Equal(VillagerState.Resting, before.GetValueOrDefault(id));
                    setOut++;
                }
            }
        }

        Assert.True(setOut >= 2, $"only {setOut} tends set out on in twenty autumn days");
    }

    /// <summary>
    /// Winter is the hay's — put out, not tended: tended through an autumn, then at winter's turn no tend is set out on, and one
    /// under way when it turns is given up on arriving.
    /// </summary>
    [Fact]
    public void NobodyTendsTheHerdInWinter()
    {
        (SimLoop loop, Workplace barn) = AKeptFlock(Season.Fall);
        SimWorld world = loop.World;
        int autumn = 0, winter = 0;
        for (int t = 0; t < world.Config.TicksPerSeason + 10 * world.Config.TicksPerDay; t++)
        {
            int set = SetOut(loop, barn, out int working);
            if (world.Clock.IsWinter)
            {
                winter += set + working;
            }
            else
            {
                autumn += set;
            }
        }

        Assert.True(autumn > 0, "nobody tended in the autumn to try it");
        Assert.Equal(0, winter);
    }

    /// <summary>One tick: how many of the barn's hands set out to tend on it, and how many stand tending.</summary>
    private static int SetOut(SimLoop loop, Workplace barn, out int working)
    {
        SimWorld world = loop.World;
        var before = barn.WorkerIds.ToDictionary(id => id, id => world.FindVillager(id)!.State);
        loop.StepOnce();
        HayIn(world, barn);
        int set = 0;
        working = 0;
        foreach (int id in barn.WorkerIds)
        {
            Villager v = world.FindVillager(id)!;
            set += v.State == VillagerState.TendingTheHerd && before.GetValueOrDefault(id) != VillagerState.TendingTheHerd ? 1 : 0;
            working += v.State == VillagerState.TendingTheHerd && v.ActionTicksRemaining > 0 ? 1 : 0;
        }

        return set;
    }

    /// <summary>
    /// ⭐ The herd's work comes first: with its winter's hay still to cut, the herdsmen cut it — the tending is only where they went
    /// home to wait.
    /// </summary>
    [Fact]
    public void TheHerdsWorkComesBeforeTheTending()
    {
        (SimLoop loop, Workplace barn) = AKeptFlock(Season.Fall);
        SimWorld world = loop.World;
        BarnEmpty(world, barn);
        barn.HayCutThisYear = 0;
        Assert.NotNull(world.NextPastureToCut(barn));
        int setOut = 0, cutting = 0;
        for (int t = 0; t < 8 * world.Config.TicksPerDay; t++)
        {
            var before = barn.WorkerIds.ToDictionary(id => id, id => world.FindVillager(id)!.State);
            loop.StepOnce();
            foreach (int id in barn.WorkerIds)
            {
                VillagerState s = world.FindVillager(id)!.State;
                setOut += s == VillagerState.TendingTheHerd && before.GetValueOrDefault(id) != s && world.NextPastureToCut(barn) is not null ? 1 : 0;
                cutting += s == VillagerState.CuttingHay ? 1 : 0;
            }
        }

        Assert.True(cutting > 0, "nobody cut the hay");
        Assert.Equal(0, setOut);
    }

    private static void BarnEmpty(SimWorld world, Workplace barn)
    {
        StoreBuilding store = world.BarnStoreOf(barn)!;
        store.Store.TryTake(Goods.Hay, store.Store[Goods.Hay]);
    }

    /// <summary><c>herd_tend_ticks</c> 0 switches it off — he goes home to wait, as before; a negative is refused.</summary>
    [Fact]
    public void HerdTendTicksZeroSwitchesItOff()
    {
        (SimLoop loop, Workplace barn) = AKeptFlock(Season.Summer, ShippedConfig.Established() with { HerdTendTicks = 0 });
        Assert.True(barn.WorkerIds.Count > 0, "nobody keeps the herd");
        Assert.Equal(0, TendingTicks(loop, barn, 30));
        Assert.Equal(4, ShippedConfig.Load().HerdTendTicks);
        Assert.Throws<SimConfigException>(() => (ShippedConfig.Established() with { HerdTendTicks = -1 }).Validate());
    }
}
