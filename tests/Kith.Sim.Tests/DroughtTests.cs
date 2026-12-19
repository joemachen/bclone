using System.Text.Json.Nodes;
using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Determinism;
using Kith.Sim.Logging;
using Kith.Sim.Persistence;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

/// <summary>
/// ⭐ W8 piece 1, drought (`specs/drought.md`; Joe's ten calls, D1010: <i>"All as recommended"</i>). A dry year touches the fields
/// only; it is foretold at Spring's first day (Winter's with a living graduate); at the ripening half the ripe tiles out of reach of
/// water wither; a well within twelve tiles (six until D1099), or the river within two, saves them; none comes — and nothing shows — until the fields
/// have ripened three autumns; then 12–20 years apart (6–10 until D1314), by hash, never two running.
/// </summary>
public sealed class DroughtTests
{
    private readonly ITestOutputHelper _output;

    public DroughtTests(ITestOutputHelper output) => _output = output;

    /// <summary>The village fixture with drought on at the shipped gate — the fixture keeps it off (D955's rule).</summary>
    private static SimConfig On => VillageFixtures.Village with { DroughtAfterHarvests = 3 };

    private static SimLoop AVillage(SimConfig config) => SimFactory.CreatePhase0(config, new InMemoryLogSink());

    private static Workplace AFarmUnderSeed(SimWorld world, int reach = 3)
    {
        Workplace farm = FarmFixtures.RaiseAFarm(world);
        FarmFixtures.GiveItGround(world, farm, reach);
        FarmFixtures.SowEveryTileOf(world, farm);
        return farm;
    }

    [Fact]
    public void ShippedDataTurnsItOnAndTheFixtureLeavesItOff()
    {
        SimConfig shipped = ShippedConfig.Load();
        Assert.Equal((3, 3, 12, 8, 50, 12, 2), (shipped.DroughtAfterHarvests, shipped.DroughtFirstWithinYears, shipped.DroughtYearsBetweenFloor,
            shipped.DroughtYearsBetweenSpread, shipped.DroughtWithersPercent, shipped.DroughtWellReachTiles, shipped.DroughtRiverReachTiles));
        Assert.Equal(0, VillageFixtures.Village.DroughtAfterHarvests);
    }

    [Theory]
    [InlineData("negative gate")]
    [InlineData("two running")]
    [InlineData("over a hundred")]
    public void AConfigThatWouldBreakItIsRefused(string pose)
    {
        SimConfig bad = pose switch
        {
            "negative gate" => VillageFixtures.Village with { DroughtAfterHarvests = -1 },
            "two running" => On with { DroughtYearsBetweenFloor = 1 },
            _ => On with { DroughtWithersPercent = 101 },
        };
        Assert.Throws<SimConfigException>(() => bad.Validate());
    }

    /// <summary>Off (the fixture), a ripening counts nothing and nothing is ever scheduled or shown.</summary>
    [Fact]
    public void OffARipeningCountsNothing()
    {
        SimLoop loop = AVillage(VillageFixtures.Village);
        AFarmUnderSeed(loop.World);
        FarmFixtures.StepToTheStartOf(loop, Season.Fall);
        Assert.True(loop.World.Map.Tiles.Count(t => t == Terrain.Ripe) > 0, "nothing ripened, so the pose asked nothing");
        Assert.Equal((0, 0, false), (loop.World.HarvestsRipened, loop.World.NextDryYear, loop.World.DroughtShown));
    }

    /// <summary>⭐ Call 6: nothing of drought until the fields have ripened three autumns; then the first dry year 1–3 years on.</summary>
    [Fact]
    public void TheGateOpensAtTheThirdRipeningAndNotBefore()
    {
        SimLoop loop = AVillage(On);
        SimWorld world = loop.World;
        Workplace farm = AFarmUnderSeed(world);
        for (int autumn = 1; autumn <= 3; autumn++)
        {
            FarmFixtures.StepToTheStartOf(loop, Season.Fall);
            Assert.Equal(autumn, world.HarvestsRipened);
            if (autumn < 3)
            {
                Assert.Equal(0, world.NextDryYear);
                Assert.False(world.DroughtShown);
                FarmFixtures.StepToTheStartOf(loop, Season.Spring);
                FarmFixtures.SowEveryTileOf(world, farm);
            }
        }

        _output.WriteLine($"gate opened in Year {world.Clock.Year}; first dry year {world.NextDryYear}");
        Assert.True(world.DroughtShown);
        Assert.InRange(world.NextDryYear, world.Clock.Year + 1, world.Clock.Year + 3);
    }

    /// <summary>Call 5: after a dry year the next is 12–20 years on (6–10 until D1314), by the seed's hash — the same seed, the same years.</summary>
    [Fact]
    public void TheNextDryYearIsTwelveToTwentyYearsOnByTheSeed()
    {
        var gaps = new List<int>();
        for (ulong seed = 1; seed <= 40; seed++)
        {
            int Gap()
            {
                SimWorld w = AVillage(On with { Seed = seed }).World;
                w.HarvestsRipened = 3;
                w.NextDryYear = w.Clock.Year;
                w.AtTheFrost();
                return w.NextDryYear - w.Clock.Year;
            }

            int gap = Gap();
            Assert.Equal(gap, Gap());
            gaps.Add(gap);
        }

        _output.WriteLine($"gaps: {string.Join(' ', gaps)}");
        Assert.All(gaps, g => Assert.InRange(g, 12, 20));
        Assert.True(gaps.Distinct().Count() >= 3, "every seed drew the same gap — the hash is not spreading it");
    }

    /// <summary>⭐ §5.4: told at Spring's first day of the dry year — a moment with its mark — and not before.</summary>
    [Fact]
    public void ADryYearIsToldAtSpringsFirstDay()
    {
        SimLoop loop = AVillage(On);
        SimWorld world = loop.World;
        FarmFixtures.StepToTheStartOf(loop, Season.Summer);
        world.HarvestsRipened = 3;
        world.NextDryYear = world.Clock.Year + 1;
        int moments = world.Moments.Count;
        FarmFixtures.StepToTheStartOf(loop, Season.Winter);
        Assert.Empty(DryYearMoments(world, moments));
        Assert.False(world.DryYearForetold);

        FarmFixtures.StepToTheStartOf(loop, Season.Spring);
        Moment told = Assert.Single(DryYearMoments(world, moments));
        _output.WriteLine($"{told.Title}: {told.Body}");
        Assert.Equal(world.NextDryYear, world.DryYearToldFor);
        Assert.True(world.DryYearNow);
    }

    /// <summary>⭐ Call 7 (D753 B(ii)): a village with a living graduate hears it a season sooner, at Winter's first day.</summary>
    [Fact]
    public void AGraduateHearsItAtWintersFirstDay()
    {
        // The fixture keeps the school's reading of the year off (`school_heed_percent` 0); the shipped game has it at 80.
        SimLoop loop = AVillage(On with { SchoolHeedPercent = 80 });
        SimWorld world = loop.World;
        Villager reader = world.Villagers.First(v => v.Alive && v.CanWork);
        reader.SchoolTicks = world.Config.SchoolTermTicks;
        FarmFixtures.StepToTheStartOf(loop, Season.Summer);
        world.HarvestsRipened = 3;
        world.NextDryYear = world.Clock.Year + 1;
        int moments = world.Moments.Count;

        FarmFixtures.StepToTheStartOf(loop, Season.Winter);
        Moment told = Assert.Single(DryYearMoments(world, moments));
        _output.WriteLine($"{told.Title}: {told.Body}");
        Assert.Contains(reader.FullName, told.Body);
        Assert.True(world.DryYearForetold);

        FarmFixtures.StepToTheStartOf(loop, Season.Spring);
        Assert.Single(DryYearMoments(world, moments));
        Assert.True(world.DryYearNow);
    }

    /// <summary>
    /// ⭐ Calls 2–4: at a dry year's ripening a watered tile never withers; about half the unwatered do, back to bare field with their
    /// crop kept; the farm learns nothing from the dry autumn; at the frost the withered are forgotten and the next is set.
    /// </summary>
    [Fact]
    public void TheDryRipeningWithersHalfTheUnwateredAndNoneByAWell()
    {
        SimLoop loop = AVillage(On with { DroughtWellReachTiles = 2, DroughtRiverReachTiles = 0 });
        SimWorld world = loop.World;
        Workplace farm = AFarmUnderSeed(world, reach: 4);
        RaiseAWellAtTheFieldsCorner(world, farm);
        int learned = farm.FieldTilesLearned;
        FarmFixtures.StepToTheStartOf(loop, Season.Summer);
        world.HarvestsRipened = 3;
        world.NextDryYear = world.Clock.Year;
        world.DryYearToldFor = world.Clock.Year;
        var sown = Enumerable.Range(0, world.Map.Tiles.Count).Where(i => world.Map.Tiles[i] == Terrain.Sown)
            .Select(i => world.Zones.PositionOf(i)).ToList();

        FarmFixtures.StepToTheStartOf(loop, Season.Fall);
        int watered = sown.Count(world.IsWatered), dry = sown.Count - watered;
        int withered = world.WitheredTiles.Count;
        _output.WriteLine($"{sown.Count} sown: {watered} watered, {dry} not; {withered} withered");
        Assert.True(watered > 0 && dry >= 8, "the pose needs tiles on both sides of the well's reach");
        Assert.All(world.WitheredTiles, t => Assert.False(world.IsWatered(t)));
        Assert.All(world.WitheredTiles, t => Assert.NotEqual(0, world.Map.CropAt(t)));
        Assert.InRange(withered, dry / 4, dry * 3 / 4);
        Assert.All(sown.Where(world.IsWatered), t => Assert.NotEqual(Terrain.Field, world.Map.TerrainAt(t)));

        int year = world.Clock.Year;
        FarmFixtures.StepToTheStartOf(loop, Season.Winter);
        Assert.Empty(world.WitheredTiles);
        Assert.InRange(world.NextDryYear, year + 12, year + 20);
        Assert.Equal(learned, farm.FieldTilesLearned);
    }

    private static IEnumerable<Moment> DryYearMoments(SimWorld world, int from) =>
        world.Moments.Skip(from).Where(m => m.Marks.Contains(MomentMark.DryYear));

    /// <summary>A well on the farm's sown tile nearest its ground's top-left corner — a well in the field (24 of his 25 take one).</summary>
    private static void RaiseAWellAtTheFieldsCorner(SimWorld world, Workplace farm)
    {
        GridPos at = world.Zones.WorkGroundOf(farm.Id).Select(world.Zones.PositionOf)
            .Where(t => world.Map.TerrainAt(t) == Terrain.Sown && world.CanBuildAt(BuildingKind.Well, t).Allowed)
            .OrderBy(t => t.X + t.Y).First();
        Assert.True(world.Mark(BuildingKind.Well, at).Allowed);
        ConstructionSite plan = world.Workplaces.Last(w => w.Tile == at && w.IsSite).Construction!;
        foreach (MaterialCost owed in plan.Recipe.Materials)
        {
            plan.Deliver(owed.Goods, owed.Amount);
        }

        while (!plan.IsFinished)
        {
            plan.Work();
        }

        world.Complete(world.Workplaces.Last(w => w.Tile == at && w.IsSite));
    }

    /// <summary>Save → load: drought's state comes back, and the hash with it.</summary>
    [Fact]
    public void ItsStateIsSavedAndHashed()
    {
        SimLoop loop = AVillage(On);
        SimWorld world = loop.World;
        ulong before = StateHash.Compute(world);
        world.HarvestsRipened = 3;
        world.NextDryYear = 9;
        world.DryYearToldFor = 9;
        world.WitheredTiles.Add(new GridPos(2, 3));
        ulong posed = StateHash.Compute(world);
        Assert.NotEqual(before, posed);
        world.NextDryYear = 10;
        Assert.NotEqual(posed, StateHash.Compute(world));
        world.NextDryYear = 9;
        world.DryYearToldFor = 8;
        Assert.NotEqual(posed, StateHash.Compute(world));
        world.DryYearToldFor = 9;
        world.HarvestsRipened = 4;
        Assert.NotEqual(posed, StateHash.Compute(world));
        world.HarvestsRipened = 3;
        world.WitheredTiles[0] = new GridPos(2, 4);
        Assert.NotEqual(posed, StateHash.Compute(world));
        world.WitheredTiles[0] = new GridPos(2, 3);
        Assert.Equal(posed, StateHash.Compute(world));

        JsonObject document = SaveGame.Capture(loop, "test", "2026-11-30 12:00", "test");
        SimLoop loaded = SaveGame.Load(JsonNode.Parse(SaveFile.TextOf(document))!.AsObject(), world.Config, null);
        Assert.Equal((3, 9, 9), (loaded.World.HarvestsRipened, loaded.World.NextDryYear, loaded.World.DryYearToldFor));
        Assert.Equal(new GridPos(2, 3), Assert.Single(loaded.World.WitheredTiles));
        Assert.Equal(StateHash.Compute(world), StateHash.Compute(loaded.World));
    }
}
