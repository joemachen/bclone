using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Logging;
using Kith.Sim.Systems;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

/// <summary>
/// ⭐ The player's numbers asking for more people than there are (D1329, `professions.md §3.0a`; Joe, on his Elderwood of 71 asked and
/// 56 able: <i>"my builders weren't getting anything repaired/built"</i>, then <i>"Yes, food first"</i>).
/// </summary>
public sealed class LabourShortageTests
{
    private readonly ITestOutputHelper _output;

    public LabourShortageTests(ITestOutputHelper output) => _output = output;

    /// <summary>It costs nothing but its ground, so it stands the moment it is marked.</summary>
    private static void RaiseAHutForBuilders(SimWorld world)
    {
        if (LabourQuota.TotalCapacityFor(world, JobKind.Builder) == 0)
        {
            Assert.True(world.Mark(BuildingKind.BuilderHut, FarmFixtures.ClearGroundNear(world)).Allowed);
        }
    }

    private static int[] Seats(params (JobKind Kind, int Asked)[] asked)
    {
        var seats = new int[Enum.GetValues<JobKind>().Length];
        foreach ((JobKind kind, int number) in asked)
        {
            seats[(int)kind] = number;
        }

        return seats;
    }

    private static int[] Shared(int hands, int[] seats, int[]? kept = null)
    {
        int[] shared = (int[])seats.Clone();
        LabourQuota.ShareTheShortage(shared, kept ?? new int[seats.Length], hands);
        return shared;
    }

    /// <summary>
    /// ⭐⭐ His Elderwood of Year 82, number for number. The four food trades have all sixteen, nobody else who was asked for is left with
    /// none, and no trade gives up a hand while a bigger one has two more than it.
    /// </summary>
    [Fact]
    public void HisElderwoodKeepsItsFarmersAndItsBuilders()
    {
        int[] asked = Seats(
            (JobKind.Forager, 3), (JobKind.Forester, 2), (JobKind.Woodcutter, 2), (JobKind.Marketer, 5), (JobKind.Builder, 6),
            (JobKind.Farmer, 6), (JobKind.Fisher, 4), (JobKind.Hunter, 3), (JobKind.Smith, 2), (JobKind.Quarrier, 2), (JobKind.Miner, 2),
            (JobKind.Miller, 2), (JobKind.Baker, 2), (JobKind.Herdsman, 1), (JobKind.Merchant, 1), (JobKind.Tailor, 2),
            (JobKind.Carpenter, 2), (JobKind.Teacher, 2), (JobKind.Brewer, 4), (JobKind.TavernKeeper, 2), (JobKind.Groundskeeper, 1),
            (JobKind.Herbalist, 3), (JobKind.Priest, 1), (JobKind.Beekeeper, 1), (JobKind.DairyHand, 1), (JobKind.Smoker, 2),
            (JobKind.Sawyer, 2), (JobKind.Mason, 2), (JobKind.ClayDigger, 2), (JobKind.Potter, 1));
        Assert.Equal(71, asked.Sum());

        int[] shared = Shared(56, asked);
        _output.WriteLine(string.Join(", ", Enum.GetValues<JobKind>().Select(k => $"{k} {shared[(int)k]}/{asked[(int)k]}")));

        Assert.Equal(56, shared.Sum());
        Assert.Equal((6, 4, 3, 3), (shared[(int)JobKind.Farmer], shared[(int)JobKind.Fisher], shared[(int)JobKind.Hunter], shared[(int)JobKind.Forager]));
        Assert.Equal((2, 2), (shared[(int)JobKind.Builder], shared[(int)JobKind.Woodcutter]));
        Assert.Equal(1, shared[(int)JobKind.Marketer]);
        for (int k = 0; k < asked.Length; k++)
        {
            Assert.True(asked[k] == 0 || shared[k] > 0, $"{(JobKind)k} was asked for {asked[k]} and has nobody.");
            Assert.InRange(shared[k], 0, asked[k]);
        }
    }

    /// <summary>Enough people, or exactly enough: every number stands.</summary>
    [Theory]
    [InlineData(9)]
    [InlineData(20)]
    public void EnoughPeopleAndNothingIsTaken(int hands)
    {
        int[] asked = Seats((JobKind.Builder, 4), (JobKind.Farmer, 3), (JobKind.Smith, 2));
        Assert.Equal(asked, Shared(hands, asked));
    }

    /// <summary>
    /// ⛔ Shorter and shorter: the others go down to one each before any goes to none, the builder after every other, and the woodcutter's
    /// last hand is kept past the food trades' first — a village that does not split its wood freezes fed.
    /// </summary>
    [Theory]
    [InlineData(9, 4, 2, 1, 1, 1)]
    [InlineData(8, 4, 2, 1, 1, 0)]
    [InlineData(7, 4, 2, 1, 0, 0)]
    [InlineData(6, 3, 2, 1, 0, 0)]
    [InlineData(5, 2, 2, 1, 0, 0)]
    [InlineData(3, 1, 1, 1, 0, 0)]
    [InlineData(2, 1, 1, 0, 0, 0)]
    [InlineData(0, 0, 0, 0, 0, 0)]
    public void TheShorterItIsTheLessIsLeftBesideFoodAndWood(int hands, int farmers, int fishers, int woodcutters, int builders, int masons)
    {
        int[] shared = Shared(hands, Seats(
            (JobKind.Farmer, 4), (JobKind.Fisher, 2), (JobKind.Woodcutter, 2), (JobKind.Builder, 3), (JobKind.Mason, 2)));
        Assert.Equal(
            (farmers, fishers, woodcutters, builders, masons),
            (shared[(int)JobKind.Farmer], shared[(int)JobKind.Fisher], shared[(int)JobKind.Woodcutter], shared[(int)JobKind.Builder], shared[(int)JobKind.Mason]));
    }

    /// <summary>⛔ Somebody the player keeps on a trade is never shared away: the next trade gives up the hand.</summary>
    [Fact]
    public void AKeptPersonKeepsTheirSeat()
    {
        int[] asked = Seats((JobKind.Farmer, 2), (JobKind.Marketer, 3), (JobKind.Builder, 2));
        int[] kept = Seats((JobKind.Marketer, 3));
        int[] shared = Shared(5, asked, kept);
        Assert.Equal((2, 3, 0), (shared[(int)JobKind.Farmer], shared[(int)JobKind.Marketer], shared[(int)JobKind.Builder]));
    }

    /// <summary>⛔ A trade added to the game and left out of the order would never give up a hand: every one is in it, once.</summary>
    [Fact]
    public void EveryTradeHasItsPlace()
    {
        foreach (JobKind kind in Enum.GetValues<JobKind>())
        {
            Assert.Equal(0, Shared(0, Seats((kind, 3))).Sum());
        }
    }

    /// <summary>
    /// ⭐⭐ In a village: the builders and the farmers are seated though theirs are the biggest numbers, the numbers the player typed are as
    /// they typed them, the card of a trade left with nobody says why, and the day there are enough asked for again all are obeyed.
    /// </summary>
    [Fact]
    public void TheBiggestNumbersAreNoLongerTheOnesLeftEmpty()
    {
        SimConfig config = VillageFixtures.Village;
        SimLoop loop = SimFactory.CreatePhase0(config, new InMemoryLogSink());
        SimWorld world = loop.World;
        loop.Step(config.TicksPerYear * 10);
        foreach (JobKind kind in JobLimits.Kinds)
        {
            world.SetJobLimit(kind, 0);
        }

        // Seats enough for everybody twice over, in three trades the village has huts for.
        Workplace farm = FarmFixtures.RaiseAFarm(world);
        RaiseAHutForBuilders(world);
        FoodChainTests.RaiseA(world, BuildingKind.Market);
        int able = world.AbleAdults;
        int farmers = Math.Min(farm.Capacity, able - 2);
        world.SetJobLimit(JobKind.Woodcutter, 1);
        world.SetJobLimit(JobKind.Marketer, 2);
        world.SetJobLimit(JobKind.Farmer, farmers);
        world.SetJobLimit(JobKind.Builder, 3);
        int asked = LabourQuota.AskedFor(world);
        LabourQuota quota = LabourQuota.For(world);
        _output.WriteLine($"{able} able, {asked} asked: {quota}; farmers {quota.For(JobKind.Farmer)} of {farmers}, builders {quota.For(JobKind.Builder)}, marketers {quota.For(JobKind.Marketer)}");
        Assert.True(LabourQuota.AsksForTooMany(world), $"{asked} asked of {able}: nothing is short, so this proves nothing.");

        Assert.Equal(farmers, quota.For(JobKind.Farmer));
        Assert.Equal(able, JobLimits.Kinds.Sum(k => quota.For(k)));
        Assert.Equal(3, world.JobLimits.For(JobKind.Builder));
        Assert.Equal(farmers, world.Villagers.Count(v => v.Alive && v.WorkplaceId == farm.Id));
        Assert.Equal(quota.For(JobKind.Builder), world.Villagers.Count(v => v.Alive && world.FindWorkplace(v.WorkplaceId)?.Kind == JobKind.Builder));

        // Nobody is told the village has all the builders it needs, with two of them asked for and not there.
        Villager[] hands = world.Villagers.Where(v => v.Alive && v.HasJob).ToArray();
        foreach (Villager hand in hands)
        {
            _output.WriteLine($"{hand.Name}: {hand.JobReason}");
        }

        LabourAllocator.Reshuffle(world);
        Assert.DoesNotContain(hands, v => v.JobReason.Contains("the village has all the builders it needs", StringComparison.Ordinal));
        Assert.Contains(hands, v => v.JobReason.Contains("but your numbers ask for more people than there are", StringComparison.Ordinal));

        // Whoever is left with nobody says it is for want of people, and not that the village wants none.
        JobKind none = JobLimits.Kinds.First(k => world.JobLimits.For(k) > 0 && quota.For(k) == 0);
        Assert.Equal("your numbers ask for more people than there are", LabourQuota.WhyTheVillageWantsNone(world, none));

        world.SetJobLimit(JobKind.Farmer, 0);
        world.SetJobLimit(JobKind.Marketer, 0);
        Assert.False(LabourQuota.AsksForTooMany(world));
        Assert.Equal(Math.Min(3, world.AbleAdults), LabourQuota.For(world).For(JobKind.Builder));
        Assert.Null(LabourQuota.WhyTheVillageWantsNone(world, JobKind.Woodcutter));
    }

    /// <summary>⛔ A builder let go for want of people is told that, and not that the village needs no more of them.</summary>
    [Fact]
    public void SomebodyLetGoIsToldWhy()
    {
        SimConfig config = VillageFixtures.Village;
        SimLoop loop = SimFactory.CreatePhase0(config, new InMemoryLogSink());
        SimWorld world = loop.World;
        loop.Step(config.TicksPerYear * 10);
        foreach (JobKind kind in JobLimits.Kinds)
        {
            world.SetJobLimit(kind, 0);
        }

        Workplace farm = FarmFixtures.RaiseAFarm(world);
        RaiseAHutForBuilders(world);
        world.SetJobLimit(JobKind.Builder, 3);
        Villager[] builders = world.Villagers.Where(v => v.Alive && world.FindWorkplace(v.WorkplaceId)?.Kind == JobKind.Builder).ToArray();
        Assert.Equal(3, builders.Length);

        // The number alone, so what is read is the letting go and not whoever took them on next.
        world.JobLimits.Set(JobKind.Farmer, Math.Min(farm.Capacity, world.AbleAdults - 1));
        LabourQuota quota = LabourQuota.For(world);
        Assert.InRange(quota.For(JobKind.Builder), 1, 2);
        LabourAllocator.ShedSurplus(world, quota);

        Villager[] letGo = builders.Where(v => !v.HasJob).ToArray();
        Assert.Equal(3 - quota.For(JobKind.Builder), letGo.Length);
        Assert.All(letGo, v => Assert.StartsWith("No work as before: your numbers ask for more people than there are, so builders make do with", v.JobReason));
        _output.WriteLine(letGo[0].JobReason);
    }
}
