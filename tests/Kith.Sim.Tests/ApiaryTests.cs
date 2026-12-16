using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Logging;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

/// <summary>
/// ⭐ 7C, the apiary — <c>specs/orchards-bees.md §5.6–§5.7</c> (Joe's calls 4 and 6, D1236): learned with the orchard; one beekeeper a
/// standing apiary; honey in spring and summer only, under honey's limit; and fields and orchards within twelve tiles of an apiary with
/// a beekeeper seated bearing fifteen per cent more — said on the cards with the number.
/// </summary>
public sealed class ApiaryTests
{
    private readonly ITestOutputHelper _output;

    public ApiaryTests(ITestOutputHelper output) => _output = output;

    private static SimConfig Config => VillageFixtures.Village;

    private static Workplace AnApiary(SimWorld world)
    {
        world.OrchardLearned = true;
        return FoodChainTests.RaiseA(world, BuildingKind.Apiary);
    }

    /// <summary>Seat a beekeeper by hand, the share-out switched off so the pass does not unseat them.</summary>
    private static Villager Keep(SimWorld world, Workplace apiary)
    {
        world.VillageSharesOutWork = false;
        Villager hand = world.Villagers.First(v => v.Alive && v.CanTakeAJob);
        foreach (Workplace other in world.Workplaces)
        {
            other.WorkerIds.Remove(hand.Id);
        }

        apiary.WorkerIds.Add(hand.Id);
        hand.WorkplaceId = apiary.Id;
        return hand;
    }

    /// <summary>⭐ §5.4: the apiary is learned with the orchard — refused before, with the orchard's sentence; allowed after.</summary>
    [Fact]
    public void TheApiaryIsLearnedWithTheOrchard()
    {
        SimWorld world = SimWorld.Create(Config);
        string? why = world.WhyNotYet(BuildingKind.Apiary);
        _output.WriteLine(why);
        Assert.NotNull(why);
        Assert.Contains("Hives come with the orchard", why, StringComparison.Ordinal);

        world.OrchardLearned = true;
        Assert.Null(world.WhyNotYet(BuildingKind.Apiary));
    }

    /// <summary>⭐ §5.6: one beekeeper a standing apiary, all year; the build card says the bees' reach with its number.</summary>
    [Fact]
    public void AnApiaryWantsOneBeekeeperAndItsCardSaysTheBees()
    {
        SimWorld world = SimWorld.Create(Config);
        Assert.Equal(0, LabourQuota.BeekeepersWanted(world));
        AnApiary(world);
        Assert.Equal(1, LabourQuota.BeekeepersWanted(world));

        BuildCardRule bees = Assert.Single(world.BuildCardOf(BuildingKind.Apiary).Rules, r => r.Rule == CardRule.Bees);
        _output.WriteLine(bees.Text);
        Assert.Contains($"{Config.BeesReachTiles} tiles", bees.Text, StringComparison.Ordinal);
        Assert.Contains($"{Config.BeesBonusPercent}% more", bees.Text, StringComparison.Ordinal);
        Assert.DoesNotContain(world.BuildCardOf(BuildingKind.Farmhouse).Rules, r => r.Rule == CardRule.Bees);
    }

    /// <summary>⭐ §5.6: a day's tending is <c>honey_per_day</c> in spring and summer — none in autumn or winter, none at a met limit.</summary>
    [Fact]
    public void HoneyComesInSpringAndSummerOnlyAndUnderItsLimit()
    {
        SimWorld world = SimWorld.Create(Config);
        Workplace apiary = AnApiary(world);
        SimConfig c = world.Config;
        ulong season = (ulong)c.TicksPerDay * (ulong)c.DaysPerSeason;

        Assert.Equal(Season.Spring, world.Clock.Season);
        Assert.Equal(c.HoneyPerDay, world.HoneyFromADay(apiary));
        world.Tick = season; // summer
        Assert.Equal(c.HoneyPerDay, world.HoneyFromADay(apiary));
        world.Tick = season * 2; // autumn
        Assert.Equal(0, world.HoneyFromADay(apiary));
        world.Tick = season * 3; // winter
        Assert.Equal(0, world.HoneyFromADay(apiary));
        Assert.Equal(2 * c.HoneyPerDay, apiary.Store[Goods.Honey]);

        world.Tick = season * 4; // spring again
        world.StockLimits.Set(Goods.Honey, 0);
        Assert.Equal(0, world.HoneyFromADay(apiary));
    }

    /// <summary>
    /// ⭐ §5.6, played: a beekeeper pinned to the trade is seated at the standing apiary, and their spring puts honey in the village — at
    /// the apiary, in arms, or in a store.
    /// </summary>
    [Fact]
    public void APinnedBeekeepersSpringBringsHoneyHome()
    {
        SimLoop loop = SimFactory.CreatePhase0(Config, new InMemoryLogSink());
        SimWorld world = loop.World;
        Workplace apiary = AnApiary(world);
        Villager pinned = world.Villagers.First(v => v.Alive && v.CanWork);
        world.SetPinnedTrade(pinned, JobKind.Beekeeper);

        loop.Step(world.Config.TicksPerDay * 20);
        Villager keeper = world.Villagers.Single(v => v.Alive && v.WorkplaceId == apiary.Id);
        int honey = apiary.Store[Goods.Honey] + world.Villagers.Sum(v => v.Carried[Goods.Honey])
            + world.StoreBuildings.Sum(s => s.Store[Goods.Honey]);
        _output.WriteLine($"{keeper.Name}: {keeper.State}; honey {honey} ({apiary.Store[Goods.Honey]} at the apiary)");
        Assert.True(honey > 0, "Twenty spring days of a beekeeper made no honey.");
    }

    /// <summary>⭐ §5.7: a tile within the reach of an apiary with a keeper bears 15% more; one beyond, or with no keeper, does not.</summary>
    [Fact]
    public void TheBeesReachTwelveTilesWhileABeekeeperIsSeated()
    {
        SimWorld world = SimWorld.Create(Config);
        Workplace apiary = AnApiary(world);
        int reach = world.Config.BeesReachTiles;
        var near = new GridPos(apiary.Tile.X + reach, apiary.Tile.Y);
        var far = new GridPos(apiary.Tile.X + reach + 1, apiary.Tile.Y);

        Assert.False(world.IsBeeReached(near)); // no keeper yet
        Assert.Equal(100, world.WithTheBees(near, 100));
        Assert.Equal("No beekeeper — the hives are untended, and the fields bear as before.", world.SayTheApiary(apiary).Sentence);

        Keep(world, apiary);
        Assert.True(world.IsBeeReached(near));
        Assert.False(world.IsBeeReached(far));
        Assert.Equal(100 + world.Config.BeesBonusPercent, world.WithTheBees(near, 100));
        Assert.Equal(100, world.WithTheBees(far, 100));
        _output.WriteLine(world.SayTheApiary(apiary).Sentence);
        Assert.Contains($"{world.Config.BeesBonusPercent}% more", world.SayTheApiary(apiary).Sentence, StringComparison.Ordinal);
    }

    /// <summary>⭐ §5.7: a farm's card counts the tiles the bees reach, with the number; nothing when none is.</summary>
    [Fact]
    public void AFarmsCardCountsItsTilesInTheBeesReach()
    {
        SimWorld world = SimWorld.Create(Config);
        Workplace farm = FarmFixtures.RaiseAFarm(world);
        Assert.True(FarmFixtures.GiveItGround(world, farm, 3) > 0);
        Assert.Null(world.SayTheBeesOn(farm));
        GridPos field = world.Zones.WorkGroundOf(farm.Id).Select(world.Zones.PositionOf).First(t => world.Map.TerrainAt(t) == Terrain.Field);
        Assert.Null(world.SayTheBeesAt(field)); // a field, no bees yet

        Workplace apiary = AnApiary(world);
        Keep(world, apiary);
        string? line = world.SayTheBeesOn(farm);
        _output.WriteLine($"{line} (apiary {apiary.Tile}, farm {farm.Tile})");
        Assert.NotNull(line);
        Assert.Contains($"bear {world.Config.BeesBonusPercent}% more", line, StringComparison.Ordinal);

        // And the tile's own sentence, on a field tile the bees reach — never on open ground beside it.
        Assert.True(world.IsBeeReached(field), "The pose needs the field within the bees' reach.");
        Assert.Equal($"Within the bees' reach — it bears {world.Config.BeesBonusPercent}% more.", world.SayTheBeesAt(field));
        Assert.Null(world.SayTheBeesAt(apiary.Tile));
    }
}
