using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Logging;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

/// <summary>
/// ⭐ What's here says what is happening to a field (D1094; Joe, 2026-12-06: <i>"the whats here window should say what's happening
/// with spoiled crops"</i>) — <see cref="SimWorld.SayTheField"/>: a blackened tile is blighted, a browned one withered, and before the
/// ripening a sown tile the year's blight or drought will take says so; plain ground reads as it did.
/// </summary>
public sealed class FieldWordsTests
{
    private const int Wheat = 1;
    private const int Barley = 2;

    private readonly ITestOutputHelper _output;

    public FieldWordsTests(ITestOutputHelper output) => _output = output;

    private static SimConfig On => VillageFixtures.Village with { BlightAfterHarvests = 3, DroughtAfterHarvests = 3 };

    private static (SimLoop Loop, Workplace Farm) AFarm(SimConfig config, int crop)
    {
        SimLoop loop = SimFactory.CreatePhase0(config, new InMemoryLogSink());
        SimWorld world = loop.World;
        world.BarleyLearned = true;
        Workplace farm = FarmFixtures.RaiseAFarm(world);
        FarmFixtures.GiveItGround(world, farm, 2);
        FarmFixtures.SowEveryTileOf(world, farm);
        foreach (GridPos tile in Sown(world, farm))
        {
            world.Map.SetCrop(tile, (byte)crop);
        }

        return (loop, farm);
    }

    private static List<GridPos> Sown(SimWorld world, Workplace farm) =>
        world.Zones.WorkGroundOf(farm.Id).Select(world.Zones.PositionOf).Where(t => world.Map.TerrainAt(t) == Terrain.Sown).ToList();

    /// <summary>A blackened tile says the blight took it, a browned one the dry year, by the crop's name; a bare one reads as before.</summary>
    [Fact]
    public void ABlightedOrWitheredTileSaysSo()
    {
        (SimLoop loop, Workplace farm) = AFarm(On, Wheat);
        SimWorld world = loop.World;
        List<GridPos> sown = Sown(world, farm);
        Assert.True(sown.Count >= 3, "the pose needs three sown tiles");

        // As the ripening leaves them: bare Field, the crop kept, listed until Winter's turn.
        foreach (GridPos tile in sown.Take(3))
        {
            world.SetTerrain(tile, Terrain.Field);
            world.Map.SetCrop(tile, Wheat);
        }

        world.BlightedTiles.Add(sown[0]);
        world.WitheredTiles.Add(sown[1]);

        string blighted = world.SayTheField(sown[0])!, withered = world.SayTheField(sown[1])!, bare = world.SayTheField(sown[2])!;
        _output.WriteLine(blighted);
        _output.WriteLine(withered);
        _output.WriteLine(bare);

        Assert.StartsWith("Blighted — the wheat here blackened in the field at the harvest and gave nothing.", blighted, StringComparison.Ordinal);
        Assert.StartsWith("Withered — the wheat here dried in the field in the dry year and gave nothing.", withered, StringComparison.Ordinal);
        Assert.Contains($"within {world.Config.DroughtWellReachTiles} tiles of a well", withered, StringComparison.Ordinal);
        Assert.Equal("Ploughed field, bare. It will be sown in spring.", bare);
        Assert.Null(world.SayTheField(world.Map.FoundingSite));
    }

    /// <summary>In a blight year's summer the struck crop's sown tiles say they will blacken; the other crop's do not.</summary>
    [Fact]
    public void ABlightYearsSownTileSaysItWillBlacken()
    {
        (SimLoop loop, Workplace farm) = AFarm(On, Wheat);
        SimWorld world = loop.World;
        FarmFixtures.StepToTheStartOf(loop, Season.Summer);
        world.HarvestsRipened = 3;
        world.NextBlightYear = world.Clock.Year;
        world.BlightToldFor = world.Clock.Year;
        world.BlightCrop = Wheat;
        Assert.True(world.BlightNow);

        List<GridPos> sown = Sown(world, farm);
        string wheat = world.SayTheField(sown[0])!;
        world.Map.SetCrop(sown[1], Barley);
        string barley = world.SayTheField(sown[1])!;
        _output.WriteLine(wheat);
        _output.WriteLine(barley);

        Assert.Equal("A sown field of wheat. It will stand ripe in autumn. But blight is in the wheat: it will blacken at the harvest.", wheat);
        Assert.Equal("A sown field of barley. It will stand ripe in autumn.", barley);
    }

    /// <summary>
    /// In a dry year's summer a sown tile out of a well's and the river's reach says it may wither, and the same tile with water
    /// in reach (the river's reach posed wide) does not.
    /// </summary>
    [Fact]
    public void ADryYearsUnwateredTileSaysItMayWither()
    {
        string Said(SimConfig config)
        {
            (SimLoop loop, Workplace farm) = AFarm(config, Wheat);
            SimWorld world = loop.World;
            FarmFixtures.StepToTheStartOf(loop, Season.Summer);
            world.HarvestsRipened = 3;
            world.NextDryYear = world.Clock.Year;
            world.DryYearToldFor = world.Clock.Year;
            Assert.True(world.DryYearNow);
            GridPos tile = Sown(world, farm)[0];
            return $"{world.IsWatered(tile)}: {world.SayTheField(tile)}";
        }

        string dry = Said(On), watered = Said(On with { DroughtRiverReachTiles = 400 });
        _output.WriteLine(dry);
        _output.WriteLine(watered);

        Assert.Equal(
            $"False: A sown field of wheat. It will stand ripe in autumn. A dry year, and this ground is not within {On.DroughtWellReachTiles} tiles of a well "
            + "or by the river: what grows here may wither before the harvest.",
            dry);
        Assert.Equal("True: A sown field of wheat. It will stand ripe in autumn.", watered);
    }
}
