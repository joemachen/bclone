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
/// ⭐ 7D, rye (`specs/fields-garden.md §5.1`; Joe's calls 1 and 2, D1241: <i>all as recommended</i>). Crop 6: learned when the
/// village's first dry year is told — at the thaw, or the winter before from a schooled reader — eaten as grain, and in a dry year
/// a quarter of its unwatered tiles wither against the field's half, on the same draw.
/// </summary>
public sealed class RyeTests
{
    private const int Rye = 6;

    private readonly ITestOutputHelper _output;

    public RyeTests(ITestOutputHelper output) => _output = output;

    /// <summary>The village fixture with drought on at the shipped gate — the fixture keeps it off (D955's rule).</summary>
    private static SimConfig On => VillageFixtures.Village with { DroughtAfterHarvests = 3 };

    private static SimLoop AVillage(SimConfig config) => SimFactory.CreatePhase0(config, new InMemoryLogSink());

    private static TechNodeRow RyeNode(SimWorld world) => world.Config.TechNodeRows.Single(n => n.Id == "rye");

    private static IEnumerable<Moment> DryYearMoments(SimWorld world, int from) =>
        world.Moments.Skip(from).Where(m => m.Marks.Contains(MomentMark.DryYear));

    /// <summary>
    /// ⭐ Call 2: a dry year's draw is the same hash a tile, read against its own crop's rate — rye's 25 (`withers_percent`), wheat's
    /// the config's 50 (no column: <c>drought_withers_percent</c>). So every withered rye tile is one wheat would have lost too.
    /// </summary>
    [Fact]
    public void RyeWithersAtItsOwnRateOnTheSameDraw()
    {
        SimLoop loop = AVillage(On with { DroughtWellReachTiles = 0, DroughtRiverReachTiles = 0 });
        SimWorld world = loop.World;
        Workplace farm = FarmFixtures.RaiseAFarm(world);
        FarmFixtures.GiveItGround(world, farm, 5);
        FarmFixtures.SowEveryTileOf(world, farm);
        var sown = Enumerable.Range(0, world.Map.Tiles.Count).Where(i => world.Map.Tiles[i] == Terrain.Sown).ToList();
        for (int k = 0; k < sown.Count; k++)
        {
            world.Map.SetCrop(world.Zones.PositionOf(sown[k]), k % 2 == 0 ? (byte)1 : (byte)Rye);
        }

        FarmFixtures.StepToTheStartOf(loop, Season.Summer);
        world.HarvestsRipened = 3;
        world.NextDryYear = world.Clock.Year;
        world.DryYearToldFor = world.Clock.Year;
        FarmFixtures.StepToTheStartOf(loop, Season.Fall);

        var expected = new HashSet<GridPos>();
        int ryeDry = 0, wheatDry = 0;
        foreach (int i in sown)
        {
            GridPos at = world.Zones.PositionOf(i);
            if (world.IsWatered(at))
            {
                continue;
            }

            bool rye = world.Map.CropAt(at) == Rye;
            ryeDry += rye ? 1 : 0;
            wheatDry += rye ? 0 : 1;
            if ((int)(NameHash.Mix(world.Seed, i, NameHash.WitherSalt, world.Clock.Year) % 100UL) < (rye ? 25 : 50))
            {
                expected.Add(at);
            }
        }

        int ryeWithered = world.WitheredTiles.Count(t => world.Map.CropAt(t) == Rye);
        int wheatWithered = world.WitheredTiles.Count - ryeWithered;
        _output.WriteLine($"rye: {ryeWithered} of {ryeDry} withered; wheat: {wheatWithered} of {wheatDry}");
        Assert.True(ryeDry >= 20 && wheatDry >= 20, "the pose needs both crops beyond water");
        Assert.Equal(expected.OrderBy(t => (t.Y, t.X)), world.WitheredTiles.OrderBy(t => (t.Y, t.X)));
        Assert.True(ryeWithered > 0, "no rye withered — the draw never read rye's own rate");
        Assert.True(ryeWithered * 100 / ryeDry < wheatWithered * 100 / wheatDry, "rye withered as often as wheat");
    }

    /// <summary>
    /// ⭐ Call 1 (A): unknown at the founding — the farm cannot sow it, no limit is held for it, its node is not known — and learned
    /// at the first dry year's telling at the thaw, the moment saying so; its limit is set then. Told once: the next dry year's
    /// warning does not say it again.
    /// </summary>
    [Fact]
    public void RyeIsLearnedWhenTheFirstDryYearIsToldAtTheThaw()
    {
        // The fixture holds no starting limits; the shipped file's 2,000 for rye, posed here.
        SimLoop loop = AVillage(On with { StartingStockLimits = new Dictionary<string, int> { ["rye"] = 2000 } });
        SimWorld world = loop.World;
        Assert.False(world.RyeLearned);
        string? why = world.WhyCannotGrow(Rye);
        _output.WriteLine(why);
        Assert.Contains("dry year", why);
        Assert.Null(world.StockLimits.For(Goods.Rye));
        Assert.NotEqual(TechState.Known, TechTree.StateOf(world, RyeNode(world)).State);

        FarmFixtures.StepToTheStartOf(loop, Season.Summer);
        world.HarvestsRipened = 3;
        world.NextDryYear = world.Clock.Year + 1;
        int moments = world.Moments.Count;
        FarmFixtures.StepToTheStartOf(loop, Season.Winter);
        Assert.False(world.RyeLearned);

        FarmFixtures.StepToTheStartOf(loop, Season.Spring);
        Moment told = Assert.Single(DryYearMoments(world, moments));
        _output.WriteLine($"{told.Title}: {told.Body}");
        Assert.True(world.RyeLearned);
        Assert.Contains("remember rye", told.Body);
        Assert.Null(world.WhyCannotGrow(Rye));
        Assert.Equal(2000, world.StockLimits.For(Goods.Rye));
        Assert.Equal(TechState.Known, TechTree.StateOf(world, RyeNode(world)).State);

        FarmFixtures.StepToTheStartOf(loop, Season.Summer);
        world.NextDryYear = world.Clock.Year + 1;
        moments = world.Moments.Count;
        FarmFixtures.StepToTheStartOf(loop, Season.Spring);
        Moment again = Assert.Single(DryYearMoments(world, moments));
        Assert.DoesNotContain("rye", again.Body);
    }

    /// <summary>⭐ Call 1, the other door: a schooled reader's warning the winter before teaches it too, a season sooner.</summary>
    [Fact]
    public void AGraduatesWarningTeachesItTheWinterBefore()
    {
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
        Assert.True(world.RyeLearned);
        Assert.Contains("remember rye", told.Body);
    }

    /// <summary>A save told a dry year before rye existed learns it at its next telling — the latch, never a count beneath it.</summary>
    [Fact]
    public void NoDryYearToldMeansNoRye()
    {
        SimLoop loop = AVillage(On);
        SimWorld world = loop.World;
        for (int year = 0; year < 3; year++)
        {
            FarmFixtures.StepToTheStartOf(loop, Season.Summer);
            FarmFixtures.StepToTheStartOf(loop, Season.Spring);
        }

        Assert.Equal(0, world.DryYearToldFor);
        Assert.False(world.RyeLearned);
    }

    /// <summary>⭐ §5.1, §7: the latch is hashed sparsely (a tag byte when set) and saved, a save without the key reading false.</summary>
    [Fact]
    public void TheLatchIsSavedAndHashedSparsely()
    {
        SimLoop loop = AVillage(On);
        SimWorld world = loop.World;
        ulong before = StateHash.Compute(world);

        world.RyeLearned = true;
        Assert.NotEqual(before, StateHash.Compute(world));

        JsonObject document = SaveGame.Capture(loop, "test", "2026-12-15 12:00", "test");
        SimLoop loaded = SaveGame.Load(JsonNode.Parse(SaveFile.TextOf(document))!.AsObject(), world.Config, null);
        Assert.True(loaded.World.RyeLearned);
        Assert.Equal(StateHash.Compute(world), StateHash.Compute(loaded.World));
    }

    /// <summary>⭐ §4.2: in a dry year the farm's card counts its rye beyond water apart, and says why it matters.</summary>
    [Fact]
    public void TheDryYearLineCountsRyeApart()
    {
        SimLoop loop = AVillage(On with { DroughtWellReachTiles = 0, DroughtRiverReachTiles = 0 });
        SimWorld world = loop.World;
        Workplace farm = FarmFixtures.RaiseAFarm(world);
        FarmFixtures.GiveItGround(world, farm, 3);
        int sown = FarmFixtures.SowEveryTileOf(world, farm);
        world.HarvestsRipened = 3;
        world.NextDryYear = world.Clock.Year;
        world.DryYearToldFor = world.Clock.Year;
        string? wheatOnly = world.DryYearLineFor(farm);
        _output.WriteLine(wheatOnly);
        Assert.Equal($"A dry year: {sown} of this farm's {sown} tiles lie beyond a well's reach.", wheatOnly);

        var tiles = world.Zones.WorkGroundOf(farm.Id).Select(world.Zones.PositionOf).Where(t => world.Map.TerrainAt(t) == Terrain.Sown).Take(4);
        foreach (GridPos t in tiles)
        {
            world.Map.SetCrop(t, Rye);
        }

        string? line = world.DryYearLineFor(farm);
        _output.WriteLine(line);
        Assert.Contains($"{sown} of this farm's {sown}", line);
        Assert.Contains("4 of them rye", line);
    }

    /// <summary>A crop's own rate is a percent: the config refuses one outside 0–100.</summary>
    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    public void AWithersPercentOutsideAHundredIsRefused(int percent)
    {
        SimConfig config = VillageFixtures.Village;
        var crops = config.Crops.Select(c => c.Id == Rye ? c with { WithersPercent = percent } : c).ToArray();
        SimConfigException refused = Assert.Throws<SimConfigException>(() => (config with { Crops = crops }).Validate());
        _output.WriteLine(refused.Message);
        Assert.Contains("withers_percent", refused.Message);
    }
}
