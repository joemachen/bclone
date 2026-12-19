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
/// ⭐ W8 piece 2, build A — blight (`specs/fire-and-blight.md §5.1`; Joe's twelve calls, D1016: <i>"All as recommended"</i>). No
/// blight — and nothing of it shown — until the village knows barley and its fields have ripened three autumns; then about one
/// year in twenty (ten until D1314), never within four years of a dry one, never two running, by hash; told at Winter's first day (the Fall turn with a living graduate)
/// naming the crop most farms are set to grow; at the ripening every ripe tile of that crop blackens, half where crop rotation is
/// known; the other crop stands.
/// </summary>
public sealed class BlightTests
{
    private const int Wheat = 1;
    private const int Barley = 2;

    private readonly ITestOutputHelper _output;

    public BlightTests(ITestOutputHelper output) => _output = output;

    /// <summary>The village fixture with blight on at the shipped gate and drought left off — the fixture keeps both off (D955's rule).</summary>
    private static SimConfig On => VillageFixtures.Village with { BlightAfterHarvests = 3 };

    private static SimLoop AVillage(SimConfig config) => SimFactory.CreatePhase0(config, new InMemoryLogSink());

    /// <summary>A farm with ground round it, every tile sown to <paramref name="crop"/> and the card set to it.</summary>
    private static Workplace AFarmUnder(SimWorld world, int crop, GridPos? at = null, int reach = 2)
    {
        Workplace farm = FarmFixtures.RaiseAFarm(world, at);
        FarmFixtures.GiveItGround(world, farm, reach);
        FarmFixtures.SowEveryTileOf(world, farm);
        foreach (int i in world.Zones.WorkGroundOf(farm.Id))
        {
            GridPos tile = world.Zones.PositionOf(i);
            if (world.Map.TerrainAt(tile) == Terrain.Sown)
            {
                world.Map.SetCrop(tile, (byte)crop);
            }
        }

        Assert.True(world.SetGrows(farm, crop).Allowed);
        return farm;
    }

    /// <summary>Two farms, wheat and barley, far enough apart that their grounds never touch.</summary>
    private static (Workplace Wheat, Workplace Barley) TwoFarms(SimWorld world)
    {
        world.BarleyLearned = true;
        Workplace wheat = AFarmUnder(world, Wheat);
        GridPos far = Enumerable.Range(8, 20).SelectMany(d => new[] { new GridPos(wheat.Tile.X + d, wheat.Tile.Y), new GridPos(wheat.Tile.X - d, wheat.Tile.Y) })
            .First(t => world.Map.Contains(t) && world.Map.TerrainAt(t) == Terrain.Grass && world.CanBuildAt(BuildingKind.Farmhouse, t).Allowed);
        Workplace barley = AFarmUnder(world, Barley, far);
        return (wheat, barley);
    }

    private static IEnumerable<Moment> BlightMoments(SimWorld world, int from) =>
        world.Moments.Skip(from).Where(m => m.Marks.Contains(MomentMark.Blight));

    private static List<GridPos> SownTo(SimWorld world, Workplace farm, int crop) =>
        world.Zones.WorkGroundOf(farm.Id).Select(world.Zones.PositionOf)
            .Where(t => world.Map.TerrainAt(t) == Terrain.Sown && world.Map.CropAt(t) == crop).ToList();

    [Fact]
    public void ShippedDataTurnsItOnAndTheFixtureLeavesItOff()
    {
        SimConfig shipped = ShippedConfig.Load();
        Assert.Equal((3, 2, 2, 16, 8, 4, 50), (shipped.BlightAfterHarvests, shipped.BlightFirstFloorYears, shipped.BlightFirstSpreadYears,
            shipped.BlightYearsBetweenFloor, shipped.BlightYearsBetweenSpread, shipped.BadYearsApart, shipped.BlightRotationSparesPercent));
        Assert.Equal(0, VillageFixtures.Village.BlightAfterHarvests);
    }

    [Theory]
    [InlineData("negative gate")]
    [InlineData("two running")]
    [InlineData("over a hundred")]
    [InlineData("before drought's gate")]
    [InlineData("no year clear of two dry ones")]
    [InlineData("no gap at all")]
    public void AConfigThatWouldBreakItIsRefused(string pose)
    {
        SimConfig bad = pose switch
        {
            "negative gate" => VillageFixtures.Village with { BlightAfterHarvests = -1 },
            "two running" => On with { BlightYearsBetweenFloor = 1 },
            "over a hundred" => On with { BlightRotationSparesPercent = 101 },
            "no year clear of two dry ones" => On with { DroughtAfterHarvests = 3, DroughtYearsBetweenFloor = 7 },
            "no gap at all" => On with { BadYearsApart = 0 },
            // A blight's gate opening before drought's could tell a blight for a year drought then makes dry (call 6).
            _ => On with { DroughtAfterHarvests = 4 },
        };
        Assert.Throws<SimConfigException>(() => bad.Validate());
    }

    /// <summary>Off (the fixture), barley known and the fields ripening, nothing is ever scheduled or shown.</summary>
    [Fact]
    public void OffNothingIsScheduled()
    {
        SimLoop loop = AVillage(VillageFixtures.Village);
        loop.World.BarleyLearned = true;
        AFarmUnder(loop.World, Wheat);
        FarmFixtures.StepToTheStartOf(loop, Season.Fall);
        Assert.True(loop.World.Map.Tiles.Count(t => t == Terrain.Ripe) > 0, "nothing ripened, so the pose asked nothing");
        Assert.Equal((0, 0, false), (loop.World.HarvestsRipened, loop.World.NextBlightYear, loop.World.BlightShown));
    }

    /// <summary>
    /// ⭐ Call 2: three ripenings without barley open nothing — the harvests are counted (blight on, drought off), the gate stays
    /// shut; the first ripening after barley is learned opens it, the first blight 2–4 years on.
    /// </summary>
    [Fact]
    public void NoBlightUntilBarleyIsKnownAndThreeHarvestsRipened()
    {
        SimLoop loop = AVillage(On);
        SimWorld world = loop.World;
        Workplace farm = AFarmUnder(world, Wheat);
        for (int autumn = 1; autumn <= 3; autumn++)
        {
            FarmFixtures.StepToTheStartOf(loop, Season.Fall);
            Assert.Equal(autumn, world.HarvestsRipened);
            Assert.Equal(0, world.NextBlightYear);
            Assert.False(world.BlightShown);
            FarmFixtures.StepToTheStartOf(loop, Season.Spring);
            FarmFixtures.SowEveryTileOf(world, farm);
        }

        world.BarleyLearned = true;
        FarmFixtures.StepToTheStartOf(loop, Season.Fall);
        _output.WriteLine($"gate opened in Year {world.Clock.Year}; first blight {world.NextBlightYear}");
        Assert.True(world.BlightShown);
        Assert.InRange(world.NextBlightYear, world.Clock.Year + 2, world.Clock.Year + 4);
    }

    /// <summary>
    /// ⭐ Call 2's other half (D1017 — the red-check scored the harvest count zero without it): barley known from the founding,
    /// the first two ripenings open nothing; the third does.
    /// </summary>
    [Fact]
    public void BarleyKnownFromTheStartStillWaitsForTheThirdRipening()
    {
        SimLoop loop = AVillage(On);
        SimWorld world = loop.World;
        world.BarleyLearned = true;
        Workplace farm = AFarmUnder(world, Wheat);
        for (int autumn = 1; autumn <= 3; autumn++)
        {
            FarmFixtures.StepToTheStartOf(loop, Season.Fall);
            Assert.Equal(autumn, world.HarvestsRipened);
            if (autumn < 3)
            {
                Assert.Equal(0, world.NextBlightYear);
                Assert.False(world.BlightShown);
                FarmFixtures.StepToTheStartOf(loop, Season.Spring);
                FarmFixtures.SowEveryTileOf(world, farm);
            }
        }

        Assert.InRange(world.NextBlightYear, world.Clock.Year + 2, world.Clock.Year + 4);
    }

    /// <summary>Call 6: after a blight the next is 16–24 years on (8–12 until D1314), by the seed's hash — the same seed, the same years.</summary>
    [Fact]
    public void TheNextBlightIsSixteenToTwentyFourYearsOnByTheSeed()
    {
        var gaps = new List<int>();
        for (ulong seed = 1; seed <= 40; seed++)
        {
            int Gap()
            {
                SimWorld w = AVillage(On with { Seed = seed }).World;
                w.NextBlightYear = w.Clock.Year;
                w.BlightToldFor = w.Clock.Year;
                w.AtTheFrost();
                return w.NextBlightYear - w.Clock.Year;
            }

            int gap = Gap();
            Assert.Equal(gap, Gap());
            gaps.Add(gap);
        }

        _output.WriteLine($"gaps: {string.Join(' ', gaps)}");
        Assert.All(gaps, g => Assert.InRange(g, 16, 24));
        Assert.True(gaps.Distinct().Count() >= 3, "every seed drew the same gap — the hash is not spreading it");
    }

    /// <summary>⛔ Call 6: a blight that would fall in a dry year is put off before it is told — never told for a dry year; four years past it (D1314).</summary>
    [Fact]
    public void ABlightNeverFallsInADryYear()
    {
        SimLoop loop = AVillage(On with { DroughtAfterHarvests = 3 });
        SimWorld world = loop.World;
        FarmFixtures.StepToTheStartOf(loop, Season.Summer);
        world.HarvestsRipened = 3;
        world.NextDryYear = world.Clock.Year + 1;
        world.NextBlightYear = world.Clock.Year + 1;
        int moments = world.Moments.Count;

        FarmFixtures.StepToTheStartOf(loop, Season.Winter);
        Assert.Empty(BlightMoments(world, moments));
        Assert.Equal(0, world.BlightToldFor);
        Assert.Equal(world.Clock.Year + 5, world.NextBlightYear);
        Assert.NotEqual(world.NextDryYear, world.NextBlightYear);
    }

    /// <summary>
    /// ⭐ D1314: the blight keeps four years clear of a dry one on either side — the year before one, the years after the last, and where
    /// clear of the last is too near the next. <paramref name="blight"/> is what was drawn, due next year (Year 2); the dry years are
    /// the last told and the next.
    /// </summary>
    [Theory]
    [InlineData(0, 3, 7)] // the year before a dry one: four past it
    [InlineData(0, 5, 9)] // three before: still too near
    [InlineData(0, 6, 2)] // four before: it comes
    [InlineData(1, 14, 5)] // the year after one: four past it
    [InlineData(1, 8, 12)] // clear of the last (5) is three before the next: four past that
    public void ABlightKeepsFourYearsClearOfADryOne(int lastDry, int nextDry, int blight)
    {
        SimLoop loop = AVillage(On with { DroughtAfterHarvests = 3 });
        SimWorld world = loop.World;
        FarmFixtures.StepToTheStartOf(loop, Season.Summer);
        Assert.Equal(1, world.Clock.Year);
        world.HarvestsRipened = 3;
        (world.DryYearToldFor, world.NextDryYear, world.NextBlightYear) = (lastDry, nextDry, 2);

        FarmFixtures.StepToTheStartOf(loop, Season.Winter);
        Assert.Equal(blight, world.NextBlightYear);
        Assert.Equal(blight == 2, world.BlightForetold);
        Assert.Equal(nextDry, world.NextDryYear); // the dry year never moves
    }

    /// <summary>
    /// ⭐ D1314, the whole calendar: three hundred years of thirty seeds, only the turns of the seasons run. No two bad years nearer than
    /// four, dry years 12–20 apart, blights never nearer than sixteen but for the wait, every one that was told came, and about one year
    /// in ten is bad where one in five was.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)] // a living graduate hears a blight at the Fall turn, before drought has drawn its next
    public void NoTwoBadYearsStandNearerThanFour(bool graduate)
    {
        int bad = 0, nearest = int.MaxValue, waited = 0;
        const int Years = 300;
        for (ulong seed = 1; seed <= 30; seed++)
        {
            SimConfig config = On with { DroughtAfterHarvests = 3, Seed = seed, SchoolHeedPercent = 80 };
            SimWorld world = AVillage(config).World;
            world.BarleyLearned = true;
            world.HarvestsRipened = 3;
            foreach (Villager v in world.Villagers)
            {
                v.SchoolTicks = graduate ? config.SchoolTermTicks : 0;
            }

            ulong season = (ulong)(config.TicksPerDay * config.DaysPerSeason);
            var told = new SortedSet<int>();
            for (int year = 1; year <= Years; year++)
            {
                ulong spring = (ulong)(year - 1) * season * 4UL;
                world.Tick = spring;
                world.AtTheThaw();
                world.Tick = spring + (2UL * season);
                Assert.Equal((year, Season.Fall), (world.Clock.Year, world.Clock.Season));
                world.AtTheRipening(0);
                told.Add(world.BlightToldFor);
                world.Tick = spring + (3UL * season);
                world.AtTheFrost();
                told.Add(world.BlightToldFor);
            }

            List<int> dry = world.HardYears.Where(h => h.Kind == HardYearKind.Dry).Select(h => h.Year).ToList();
            List<int> blights = world.HardYears.Where(h => h.Kind == HardYearKind.Blight).Select(h => h.Year).ToList();
            Assert.Equal(told.Where(y => y is > 0 and <= Years), blights);
            List<int> all = dry.Concat(blights).OrderBy(y => y).ToList();
            bad += all.Count;
            nearest = Math.Min(nearest, all.Zip(all.Skip(1), (a, b) => b - a).Min());
            Assert.All(dry.Zip(dry.Skip(1), (a, b) => b - a), g => Assert.InRange(g, 12, 20));
            List<int> between = blights.Zip(blights.Skip(1), (a, b) => b - a).ToList();
            Assert.All(between, g => Assert.InRange(g, 16, 24 + 7)); // drawn three before a dry year at worst, and four past it
            waited += between.Count(g => g > 24);
        }

        _output.WriteLine($"{bad} bad years in {30 * Years}, the nearest two {nearest} apart; {waited} blights waited past 24 years");
        Assert.True(nearest >= 4, $"two bad years stood {nearest} apart");
        Assert.InRange(bad, 30 * Years / 12, 30 * Years / 8);
        Assert.True(waited > 0, "no blight ever waited, so the gap was never asked");
    }

    /// <summary>
    /// ⭐ Calls 3–4: told at Winter's first day — not at the Fall turn without a graduate — with its mark, naming the crop most
    /// farms are set to grow (two farms on barley: barley), and said once; through the next spring and summer it is under way.
    /// </summary>
    [Fact]
    public void ABlightIsToldAtWintersFirstDayNamingTheCropMostFarmsGrow()
    {
        SimLoop loop = AVillage(On);
        SimWorld world = loop.World;
        (Workplace one, Workplace _) = TwoFarms(world);
        Assert.True(world.SetGrows(one, Barley).Allowed); // its wheat stands this year; both cards now say barley
        FarmFixtures.StepToTheStartOf(loop, Season.Summer);
        world.HarvestsRipened = 3;
        world.NextBlightYear = world.Clock.Year + 1;
        int moments = world.Moments.Count;

        FarmFixtures.StepToTheStartOf(loop, Season.Fall);
        Assert.Empty(BlightMoments(world, moments));
        Assert.False(world.BlightForetold);

        FarmFixtures.StepToTheStartOf(loop, Season.Winter);
        Moment told = Assert.Single(BlightMoments(world, moments));
        _output.WriteLine($"{told.Title}: {told.Body}");
        Assert.Equal(Barley, world.BlightCrop);
        Assert.Contains("barley", told.Body, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("wheat will stand", told.Body, StringComparison.Ordinal);
        Assert.True(world.BlightForetold);
        Assert.NotNull(world.BlightLineFor(one));

        FarmFixtures.StepToTheStartOf(loop, Season.Spring);
        Assert.Single(BlightMoments(world, moments));
        Assert.True(world.BlightNow);
        Assert.False(world.BlightForetold);
    }

    /// <summary>Call 4's tie: one farm on each crop — the lower crop id, wheat.</summary>
    [Fact]
    public void ATieGoesToTheLowerCrop()
    {
        SimWorld world = AVillage(On).World;
        (Workplace wheat, Workplace barley) = TwoFarms(world);
        Assert.Equal(Wheat, world.TheCropMostFarmsGrow());
        Assert.True(world.SetGrows(wheat, Barley).Allowed);
        Assert.Equal(Barley, world.TheCropMostFarmsGrow());
        Assert.NotNull(barley);
    }

    /// <summary>⭐ Call 3 (D753 B(ii)): a village with a living graduate hears it a season sooner, at the Fall turn.</summary>
    [Fact]
    public void AGraduateHearsItAtTheFallTurn()
    {
        SimLoop loop = AVillage(On with { SchoolHeedPercent = 80 });
        SimWorld world = loop.World;
        Villager reader = world.Villagers.First(v => v.Alive && v.CanWork);
        reader.SchoolTicks = world.Config.SchoolTermTicks;
        world.BarleyLearned = true;
        AFarmUnder(world, Wheat);
        FarmFixtures.StepToTheStartOf(loop, Season.Summer);
        world.HarvestsRipened = 3;
        world.NextBlightYear = world.Clock.Year + 1;
        int moments = world.Moments.Count;

        FarmFixtures.StepToTheStartOf(loop, Season.Fall);
        Moment told = Assert.Single(BlightMoments(world, moments));
        _output.WriteLine($"{told.Title}: {told.Body}");
        Assert.Contains(reader.FullName, told.Body);
        Assert.Equal(Wheat, world.BlightCrop);
        Assert.True(world.BlightForetold);

        FarmFixtures.StepToTheStartOf(loop, Season.Winter);
        Assert.Single(BlightMoments(world, moments));
    }

    /// <summary>
    /// ⭐ Calls 4 and 6: at a blighted ripening every ripe tile of the struck crop blackens — bare field, its crop kept, listed — and
    /// none of the other's; the struck farm learns nothing from the autumn; at the frost the tiles are forgotten and the next set.
    /// </summary>
    [Fact]
    public void TheBlightedRipeningBlackensEveryTileOfTheCropAndNoneOfTheOther()
    {
        SimLoop loop = AVillage(On);
        SimWorld world = loop.World;
        (Workplace wheat, Workplace barley) = TwoFarms(world);
        FarmFixtures.StepToTheStartOf(loop, Season.Summer);
        world.HarvestsRipened = 3;
        world.NextBlightYear = world.Clock.Year;
        world.BlightToldFor = world.Clock.Year;
        world.BlightCrop = Wheat;
        List<GridPos> wheatTiles = SownTo(world, wheat, Wheat), barleyTiles = SownTo(world, barley, Barley);
        Assert.True(wheatTiles.Count >= 8 && barleyTiles.Count >= 8, "the pose needs both crops in the ground");

        FarmFixtures.StepToTheStartOf(loop, Season.Fall);
        _output.WriteLine($"{wheatTiles.Count} wheat, {barleyTiles.Count} barley sown; {world.BlightedTiles.Count} blackened");
        Assert.Equal(wheatTiles.OrderBy(t => t.Y).ThenBy(t => t.X), world.BlightedTiles.OrderBy(t => t.Y).ThenBy(t => t.X));
        Assert.All(wheatTiles, t => Assert.Equal((Terrain.Field, (byte)Wheat), (world.Map.TerrainAt(t), world.Map.CropAt(t))));
        Assert.All(barleyTiles, t => Assert.NotEqual(Terrain.Field, world.Map.TerrainAt(t)));
        Assert.True(world.BlightNow);

        // The autumn's record posed (the fixture's farms have no hands to make one): a farm that sowed ten tiles a hand and has
        // nothing standing would learn ten — its blackened field reads as all brought in. Struck, it learns nothing (§5.1.2).
        wheat.FieldTilesLearned = 1;
        wheat.FieldSixteenthsSown = 10 * SubTile.PerWholeTile;
        wheat.FieldHandsAtAutumn = 1;
        int year = world.Clock.Year;
        FarmFixtures.StepToTheStartOf(loop, Season.Winter);
        Assert.Empty(world.BlightedTiles);
        Assert.False(world.BlightNow);
        Assert.InRange(world.NextBlightYear, year + 16, year + 24);
        Assert.Equal(1, wheat.FieldTilesLearned);
    }

    /// <summary>⭐ Call 5: where crop rotation is known, about half the struck crop's ripe tiles blacken; the rest ripen.</summary>
    [Fact]
    public void CropRotationHalvesIt()
    {
        SimLoop loop = AVillage(On);
        SimWorld world = loop.World;
        world.BarleyLearned = true;
        Workplace farm = AFarmUnder(world, Wheat, reach: 4);
        int rotation = world.TechniquesCatalog.FromSkill(world.SkillGrownBy(JobKind.Farmer)!.Id);
        FarmFixtures.StepToTheStartOf(loop, Season.Summer);
        world.HarvestsRipened = 3;
        world.NextBlightYear = world.Clock.Year;
        world.BlightToldFor = world.Clock.Year;
        world.BlightCrop = Wheat;
        List<GridPos> sown = SownTo(world, farm, Wheat);

        // Known posed each tick, as `HerbalistTests` does: with nobody alive who knows it the knowledge pass would forget it again.
        for (int fallTicks = 0; fallTicks < 2;)
        {
            world.KnowledgeStates[rotation] = KnowledgeState.Known;
            loop.StepOnce();
            fallTicks += world.Clock.Season == Season.Fall ? 1 : 0;
        }

        int blackened = world.BlightedTiles.Count;
        _output.WriteLine($"{sown.Count} sown, {blackened} blackened under rotation");
        Assert.True(sown.Count >= 16, "the pose needs a field big enough to halve");
        Assert.InRange(blackened, sown.Count / 4, sown.Count * 3 / 4);
        Assert.Equal(sown.Count - blackened, sown.Count(t => world.Map.TerrainAt(t) == Terrain.Ripe));
    }

    /// <summary>§5.1.3: the farm card's line — the struck crop's farm counts its tiles and names the answer; the other's stands.</summary>
    [Fact]
    public void TheFarmCardSaysWhatWillBlackenAndWhatWillStand()
    {
        SimLoop loop = AVillage(On);
        SimWorld world = loop.World;
        (Workplace wheat, Workplace barley) = TwoFarms(world);
        Assert.Null(world.BlightLineFor(wheat));
        world.HarvestsRipened = 3;
        world.NextBlightYear = world.Clock.Year + 1;
        world.BlightToldFor = world.Clock.Year + 1;
        world.BlightCrop = Wheat;

        string struck = world.BlightLineFor(wheat)!, stands = world.BlightLineFor(barley)!;
        _output.WriteLine(struck);
        _output.WriteLine(stands);
        Assert.Contains("every tile of wheat this farm sows will blacken", struck, StringComparison.Ordinal);
        Assert.Contains("Set this farm to barley before spring", struck, StringComparison.Ordinal);
        Assert.Contains("barley will stand", stands, StringComparison.Ordinal);

        // ⚠️ D1017: once sown it counts the wheat in the ground, never the farm's whole ground (Joe's Millbrook: 47 ground, 16 sown).
        List<GridPos> sown = SownTo(world, wheat, Wheat);
        world.SetTerrain(sown[0], Terrain.Field);
        world.Map.SetCrop(sown[1], (byte)Barley); // a tile of the other crop in its ground is not counted either
        int inTheGround = sown.Count - 2;
        int ground = world.Zones.WorkGroundOf(wheat.Id).Count(i => world.Map.Tiles[i] is Terrain.Field or Terrain.Sown or Terrain.Ripe);
        world.NextBlightYear = world.Clock.Year;
        world.BlightToldFor = world.Clock.Year;
        string now = world.BlightLineFor(wheat)!;
        _output.WriteLine(now);
        Assert.True(ground > inTheGround, "the pose needs ground that is not sown");
        Assert.Contains($"the {inTheGround} tiles of wheat here will blacken", now, StringComparison.Ordinal);
    }

    /// <summary>Save → load: blight's state comes back, and the hash with it; each field moves the hash.</summary>
    [Fact]
    public void ItsStateIsSavedAndHashed()
    {
        SimLoop loop = AVillage(On);
        SimWorld world = loop.World;
        ulong before = StateHash.Compute(world);
        world.NextBlightYear = 9;
        world.BlightToldFor = 9;
        world.BlightCrop = Barley;
        world.BlightedTiles.Add(new GridPos(2, 3));
        ulong posed = StateHash.Compute(world);
        Assert.NotEqual(before, posed);
        world.NextBlightYear = 10;
        Assert.NotEqual(posed, StateHash.Compute(world));
        world.NextBlightYear = 9;
        world.BlightToldFor = 8;
        Assert.NotEqual(posed, StateHash.Compute(world));
        world.BlightToldFor = 9;
        world.BlightCrop = Wheat;
        Assert.NotEqual(posed, StateHash.Compute(world));
        world.BlightCrop = Barley;
        world.BlightedTiles[0] = new GridPos(2, 4);
        Assert.NotEqual(posed, StateHash.Compute(world));
        world.BlightedTiles[0] = new GridPos(2, 3);
        Assert.Equal(posed, StateHash.Compute(world));

        JsonObject document = SaveGame.Capture(loop, "test", "2026-12-01 12:00", "test");
        SimLoop loaded = SaveGame.Load(JsonNode.Parse(SaveFile.TextOf(document))!.AsObject(), world.Config, null);
        Assert.Equal((9, 9, Barley), (loaded.World.NextBlightYear, loaded.World.BlightToldFor, loaded.World.BlightCrop));
        Assert.Equal(new GridPos(2, 3), Assert.Single(loaded.World.BlightedTiles));
        Assert.Equal(StateHash.Compute(world), StateHash.Compute(loaded.World));
    }
}
