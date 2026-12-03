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
/// ⭐ W8 piece 2, build B — fire (`specs/fire-and-blight.md §5.2`; Joe's twelve calls, D1016: <i>"All as recommended"</i>). One
/// fire in each dry year's summer, on a hashed day, at a hashed hearth — never with no builder at work; a well within drought's
/// reach puts it out (scorched); without one it burns down with what is inside, is raised again at full price ahead of all
/// mending, and leaps once to what touches it with no well near. Stone houses never burn. A burnt-out family is taken in. A burnt
/// library loses its records.
/// </summary>
public sealed class FireTests
{
    private readonly ITestOutputHelper _output;

    public FireTests(ITestOutputHelper output) => _output = output;

    /// <summary>The shipped game — drought and fire on — founded with its buildings, fever off so it lives to be asked.</summary>
    private static SimConfig On => ShippedConfig.EstablishedWithNoFever();

    /// <summary>An established village with somebody kept at the builder's hut — fire needs a builder at work (call 7).</summary>
    private static SimLoop AVillage(bool builder = true)
    {
        SimLoop loop = SimFactory.CreatePhase0(On, new InMemoryLogSink());
        SimWorld world = loop.World;
        if (builder)
        {
            world.SetPinnedTrade(world.Villagers.First(v => v.Alive && v.CanWork), JobKind.Builder);
            for (int i = 0; i < 400 && !world.ABuilderAtWork(); i++)
            {
                loop.Step(1);
            }

            Assert.True(world.ABuilderAtWork(), "the pose kept nobody at the builder's hut");
        }

        return loop;
    }

    /// <summary>
    /// The founding homes, the one out of reach of any water first — the river reaches one of the established village's two
    /// houses (drought's reach counts it, two tiles), and there the neighbours would put a fire out.
    /// </summary>
    private static List<Household> Homes(SimWorld world) =>
        world.Households.Where(h => h.HasHome && world.LivingMembersOf(h) > 0)
            .OrderBy(h => world.HomeFootprintOf(h)!.Value.CoveredTiles().Any(world.IsWatered) ? 1 : 0).ThenBy(h => h.Id).ToList();

    /// <summary>Step to the first day of a spring (through a winter first) and pose it dry.</summary>
    private static void ToADrySpring(SimLoop loop)
    {
        FarmFixtures.StepToTheStartOf(loop, Season.Winter);
        FarmFixtures.StepToTheStartOf(loop, Season.Spring);
        PoseADryYear(loop.World);
    }

    private static GridPos SiteOf(SimWorld world, Household household) => world.FireSiteOf(household)!.Value;

    /// <summary>A dry year told and under way, this year — drought's own state, as its spring sets it.</summary>
    private static void PoseADryYear(SimWorld world)
    {
        world.NextDryYear = world.Clock.Year;
        world.DryYearToldFor = world.Clock.Year;
        Assert.True(world.DryYearNow);
    }

    private static Well AWellAt(SimWorld world, GridPos at)
    {
        var well = new Well { Position = Point.CentreOf(at), Name = "well 1", Kind = BuildingKind.Well };
        world.Wells.Add(well);
        world.StandingChanged();
        return well;
    }

    private static IEnumerable<Moment> FireMoments(SimWorld world, int from = 0) =>
        world.Moments.Skip(from).Where(m => m.Marks.Contains(MomentMark.Fire));

    /// <summary>The tiles beside a footprint, corners too, that are not under it.</summary>
    private static IEnumerable<GridPos> Beside(Footprint footprint)
    {
        var under = footprint.CoveredTiles().ToHashSet();
        return under.SelectMany(t => Enumerable.Range(-1, 3).SelectMany(dy => Enumerable.Range(-1, 3).Select(dx => new GridPos(t.X + dx, t.Y + dy))))
            .Where(t => !under.Contains(t)).Distinct().OrderBy(t => t.Y).ThenBy(t => t.X);
    }

    /// <summary>A library posed on a tile touching this footprint, holding the first technique's record.</summary>
    private static Library ALibraryTouching(SimWorld world, Footprint footprint)
    {
        GridPos at = Beside(footprint).First(t => world.Map.TerrainAt(t) == Terrain.Grass && !world.IsWatered(t)
            && world.HouseholdAt(t) is null && world.WorkplaceCovering(t) is null && world.StoreAt(t) is null);
        var library = new Library { Position = Point.CentreOf(at), Name = "library 1", Shelves = 4 };
        library.Records.Add(new LibraryRecord(0, "Ada", 1));
        world.Libraries.Add(library);
        world.StandingChanged();
        return library;
    }

    // ---------------------------------------------------------------
    //  The data (calls 8, 10)
    // ---------------------------------------------------------------

    [Fact]
    public void ShippedDataTurnsItOnAndTheFixtureLeavesItOff()
    {
        Assert.True(ShippedConfig.Load().FireInDrySummers);
        Assert.False(VillageFixtures.Village.FireInDrySummers);

        // Fire needs drought's dry years: the flag alone is not enough (D1021, a red-check's zero).
        SimLoop loop = SimFactory.CreatePhase0(On with { DroughtAfterHarvests = 0, BlightAfterHarvests = 0 }, new InMemoryLogSink());
        Assert.True(loop.World.Config.FireInDrySummers);
        Assert.False(loop.World.FireOn);
        Assert.True(AVillage().World.FireOn);
    }

    /// <summary>⭐ Stone houses do not burn (call 10); a fire starts only where one is kept (call 8); the builder's hut never burns.</summary>
    [Fact]
    public void WhatBurnsAndWhatKeepsAFireAreTheRows()
    {
        var rows = ShippedConfig.Load().BuildingRows.ToDictionary(r => (BuildingKind)r.Id);
        foreach (BuildingKind kind in new[] { BuildingKind.Home, BuildingKind.Smithy, BuildingKind.Bakery, BuildingKind.Brewery, BuildingKind.Tavern, BuildingKind.School })
        {
            Assert.True(rows[kind].Burns && rows[kind].KeepsAFire, $"{kind} should keep a fire and burn");
        }

        foreach (BuildingKind kind in new[] { BuildingKind.Granary, BuildingKind.Warehouse, BuildingKind.Library, BuildingKind.WoodcutterHut, BuildingKind.Market })
        {
            Assert.True(rows[kind].Burns && !rows[kind].KeepsAFire, $"{kind} should burn and keep no fire");
        }

        foreach (BuildingKind kind in new[] { BuildingKind.Cottage, BuildingKind.Manor, BuildingKind.Well, BuildingKind.Bridge, BuildingKind.StoneBridge, BuildingKind.Quarry, BuildingKind.Mine, BuildingKind.PastureFence, BuildingKind.CemeterySmall, BuildingKind.TownHall, BuildingKind.BuilderHut, BuildingKind.Pile })
        {
            Assert.False(rows[kind].Burns, $"{kind} should never burn");
        }

        // ⭐ What burns is raised again (D1021): a row that costs no work could never be — measured, a burnt stockpile's
        // rebuild stood three years with nobody sent to it (millbrook-brook-meadow-46). An open pile has no thatch.
        foreach (BuildingRow row in rows.Values.Where(r => r.Burns))
        {
            Assert.True(row.WorkTicks > 0, $"{(BuildingKind)row.Id} burns but costs no work to raise again");
        }
    }

    // ---------------------------------------------------------------
    //  When (call 7) — a dry year's summer, a builder at work, one a year on its hashed day
    // ---------------------------------------------------------------

    /// <summary>⭐ A dry summer with a builder at work: exactly one fire, on its hashed day, and the year marked done.</summary>
    [Fact]
    public void OneFireInADrySummerOnItsDay()
    {
        SimLoop loop = AVillage();
        SimWorld world = loop.World;
        FarmFixtures.StepToTheStartOf(loop, Season.Summer);
        PoseADryYear(world);
        int day = world.FireDayThisYear, from = world.Moments.Count;
        loop.Step(((day - 1) * world.Config.TicksPerDay) - 2);
        Assert.Empty(FireMoments(world, from));
        Assert.Equal(0, world.FireDoneFor);

        // The fire has come: the summer's flames come off the map (D1021, a red-check's zero).
        loop.Step(world.Config.TicksPerDay + 2);
        Assert.Equal(Season.Summer, world.Clock.Season);
        Assert.Equal(world.Clock.Year, world.FireDoneFor);
        Assert.Empty(world.HearthsAtRisk);
        loop.Step(world.Config.TicksPerSeason - ((day - 1) * world.Config.TicksPerDay) + 1);
        _output.WriteLine(string.Join("\n", FireMoments(world, from).Select(m => m.Body)));
        Assert.Single(FireMoments(world, from));
        Assert.Equal(world.Clock.Year, world.FireDoneFor);
        FireMark mark = Assert.Single(world.FireMarks, m => m.AtTick > 0);
        Assert.Equal(day, SimClock.FromTick(mark.AtTick, world.Config).DayOfSeason);
    }

    /// <summary>
    /// A dry year's autumn shows no risk and brings no fire, even with the summer's fire never come — a save from before fire,
    /// loaded in a dry autumn (D1021, a red-check's zero).
    /// </summary>
    [Fact]
    public void NoRiskAndNoFireInADryAutumn()
    {
        SimLoop loop = AVillage();
        SimWorld world = loop.World;
        FarmFixtures.StepToTheStartOf(loop, Season.Fall);
        PoseADryYear(world);
        Assert.Equal(0, world.FireDoneFor);
        GridPos site = SiteOf(world, Homes(world)[0]);
        Assert.False(world.FireAtRisk(site));
        Assert.Empty(world.HearthsAtRisk);
        int from = world.Moments.Count;
        loop.Step(world.Config.TicksPerSeason - world.Config.TicksPerDay);
        Assert.Empty(FireMoments(world, from));
    }

    [Fact]
    public void NoFireWithNoBuilderAtWork()
    {
        SimLoop loop = AVillage(builder: false);
        SimWorld world = loop.World;
        FarmFixtures.StepToTheStartOf(loop, Season.Summer);
        PoseADryYear(world);
        Assert.False(world.ABuilderAtWork());
        int from = world.Moments.Count;
        loop.Step(world.Config.TicksPerSeason);
        Assert.Empty(FireMoments(world, from));
        Assert.Empty(world.FireMarks);
        Assert.Equal(world.Clock.Year, world.FireDoneFor);
    }

    /// <summary>No dry year: a whole year with a builder at work and no fire, nothing scheduled.</summary>
    [Fact]
    public void NoFireOutsideADrySummer()
    {
        SimLoop loop = AVillage();
        SimWorld world = loop.World;
        int from = world.Moments.Count;
        loop.Step(world.Config.TicksPerYear);
        Assert.False(world.DryYearNow);
        Assert.Empty(FireMoments(world, from));
        Assert.Equal(0, world.FireDoneFor);
    }

    /// <summary>A dry spring is a dry year too, but a fire comes only in its summer.</summary>
    [Fact]
    public void NoFireInADrySpring()
    {
        SimLoop loop = AVillage();
        SimWorld world = loop.World;
        ToADrySpring(loop);
        int from = world.Moments.Count;
        loop.Step(world.Config.TicksPerSeason - world.Config.TicksPerDay);
        Assert.Equal(Season.Spring, world.Clock.Season);
        Assert.Empty(FireMoments(world, from));
        Assert.Equal(0, world.FireDoneFor);
    }

    // ---------------------------------------------------------------
    //  The well (call 8), the burning (call 9), the family (call 11)
    // ---------------------------------------------------------------

    /// <summary>⭐ With a well within reach the neighbours put it out: scorched, a repair at the repair's price, nothing lost.</summary>
    [Fact]
    public void AWellNearPutsItOutAndOnlyScorches()
    {
        SimLoop loop = AVillage();
        SimWorld world = loop.World;
        Household family = Homes(world)[0];
        GridPos site = SiteOf(world, family);
        AWellAt(world, Beside(world.HomeFootprintOf(family)!.Value).First(t => world.Map.TerrainAt(t) == Terrain.Grass));
        int food = world.FoodIn(family.Stockpile);
        world.StartAFire(site);
        Assert.False(family.HomeClosed);
        Assert.Equal(food, world.FoodIn(family.Stockpile));
        Assert.True(Assert.Single(world.FireMarks).Scorched);
        Workplace repair = world.RepairSiteAt(site)!;
        Assert.NotNull(repair);
        Assert.False(repair.Construction!.AfterAFire);
        Assert.Empty(world.TakenIn);
        Assert.Contains("put it out", Assert.Single(FireMoments(world)).Body, StringComparison.Ordinal);
    }

    /// <summary>
    /// ⭐ With no well near it burns down: closed, its larder emptied, raised again at full price ahead of everything but a
    /// demolition — and the family taken in by the nearest household with a bed free, sleeping at its door and eating from its
    /// larder until the rebuild is done; then home.
    /// </summary>
    [Fact]
    public void ABurntHouseIsClosedEmptiedRaisedAgainFirstAndItsFamilyTakenIn()
    {
        SimLoop loop = AVillage();
        SimWorld world = loop.World;
        (Household burnt, Household host) = (Homes(world)[0], Homes(world)[1]);
        GridPos site = SiteOf(world, burnt);
        burnt.Stockpile.Receive(Goods.Produce, 40);

        // A site already in the queue, ahead of anything marked after it — the rebuild must still go first (D1021: with no
        // other site standing, the rank guard read true of nothing and the red-check scored it zero).
        GridPos elsewhere = Enumerable.Range(-20, 41).SelectMany(dy => Enumerable.Range(-20, 41).Select(dx => new GridPos(site.X + dx, site.Y + dy)))
            .OrderByDescending(t => Math.Abs(t.X - site.X) + Math.Abs(t.Y - site.Y)).ThenBy(t => t.Y).ThenBy(t => t.X)
            .First(t => world.CanBuildAt(BuildingKind.Well, t).Allowed);
        Assert.True(world.Mark(BuildingKind.Well, elsewhere).Allowed);
        int hostTarget = world.TargetFoodFor(host);
        Villager member = world.Villagers.First(v => v.Alive && v.HouseholdId == burnt.Id);

        world.StartAFire(site);
        Assert.True(burnt.HomeClosed);
        Assert.Equal(0, world.FoodIn(burnt.Stockpile));
        Assert.False(Assert.Single(world.FireMarks).Scorched);
        Workplace rebuild = world.RepairSiteAt(site)!;
        Assert.True(rebuild.Construction!.AfterAFire);
        Assert.Equal(BuildingRecipe.For(burnt.HomeKind, world.Config).WorkTicks, rebuild.Construction.Recipe.WorkTicks);
        var others = world.Workplaces.Where(w => w.IsSite && w != rebuild && w.Construction is { Demolishing: false }).ToList();
        Assert.NotEmpty(others);
        Assert.True(others.All(w => w.EffectiveQueueRank > rebuild.EffectiveQueueRank));
        Assert.Contains("burned to the ground", Assert.Single(FireMoments(world)).Body, StringComparison.Ordinal);

        Assert.Equal(host.Id, world.TakenIn[burnt.Id]);
        Assert.Same(host, world.HouseKeptBy(member));
        Assert.Equal(host.HomePosition, world.HomePoint(member));
        Assert.True(world.TargetFoodFor(host) >= hostTarget);
        Assert.Equal(world.LivingMembersOf(burnt), world.LodgersAt(host));
        Assert.True(world.IsTakenIn(burnt));

        // Raised again: the family goes home, the mark is gone.
        foreach (MaterialCost owed in rebuild.Construction.Recipe.Materials)
        {
            rebuild.Construction.Deliver(owed.Goods, owed.Amount);
        }

        while (!rebuild.Construction.IsFinished)
        {
            rebuild.Construction.Work();
        }

        world.Complete(rebuild);
        Assert.False(burnt.HomeClosed);
        Assert.Empty(world.TakenIn);
        Assert.Empty(world.FireMarks);
        Assert.Same(burnt, world.HouseKeptBy(member));
        Assert.Equal(burnt.HomePosition, world.HomePoint(member));
    }

    /// <summary>A workplace that burns is emptied, closed and its hands let go (call 9; D1021, a red-check's zero).</summary>
    [Fact]
    public void ABurntWorkplaceIsEmptiedClosedAndItsHandsLetGo()
    {
        SimLoop loop = AVillage();
        SimWorld world = loop.World;
        Workplace? burnt = null;
        foreach (Workplace place in world.Workplaces.Where(w => !w.IsSite && !w.Closed && w.Kind != JobKind.Builder && w.WorkerIds.Count > 0
            && !w.Footprint.CoveredTiles().Any(world.IsWatered)).ToList())
        {
            place.Store.Receive(Goods.Logs, 5);
            try
            {
                world.StartAFire(place.Tile);
                burnt = place;
                break;
            }
            catch (ArgumentException)
            {
                place.Store.TryTake(Goods.Logs, 5);
            }
        }

        Assert.NotNull(burnt);
        _output.WriteLine($"burnt {burnt!.Name}");
        Assert.True(burnt.Closed);
        Assert.Equal(0, burnt.Store[Goods.Logs]);
        Assert.Empty(burnt.WorkerIds);
        Assert.True(world.RepairSiteAt(burnt.Tile)!.Construction!.AfterAFire);
    }

    /// <summary>A house that took a family in burns too: its guests are not left lodging in a ruin (D1021, a red-check's zero).</summary>
    [Fact]
    public void WhenTheHostBurnsItsGuestsAreNotLeftLodgingInTheRuin()
    {
        SimLoop loop = AVillage();
        SimWorld world = loop.World;
        // The river reaches the other house, so it cannot burn: it is posed as already burnt out and lodging with the dry one.
        (Household host, Household guest) = (Homes(world)[0], Homes(world)[1]);
        guest.HomeClosed = true;
        world.TakenIn[guest.Id] = host.Id;
        world.StandingChanged();
        world.StartAFire(SiteOf(world, host));
        Assert.True(host.HomeClosed);
        Assert.DoesNotContain(host.Id, world.TakenIn.Values);
    }

    /// <summary>⭐ A stone house never burns (call 10): it is not a place a fire can start, nor at risk in a dry year.</summary>
    [Fact]
    public void AStoneHouseNeverBurns()
    {
        SimLoop loop = AVillage();
        SimWorld world = loop.World;
        Household family = Homes(world)[0];
        world.SetHomeKind(family, BuildingKind.Cottage);
        world.StandingChanged();
        Assert.Throws<ArgumentException>(() => world.StartAFire(SiteOf(world, family)));
        ToADrySpring(loop);
        Assert.False(world.FireAtRisk(SiteOf(world, family)));
    }

    /// <summary>⭐ The leap (call 9): what touches the burning house burns; a well beside that one spares it; nothing two steps off.</summary>
    [Fact]
    public void ItLeapsOnceToWhatTouchesItAndALibraryLosesItsRecords()
    {
        SimLoop loop = AVillage();
        SimWorld world = loop.World;
        Household family = Homes(world)[0];
        Footprint house = world.HomeFootprintOf(family)!.Value;
        Library library = ALibraryTouching(world, house);
        string technique = world.TechniquesCatalog[0].Name;

        world.StartAFire(SiteOf(world, family));
        Assert.True(library.Closed);
        Assert.Empty(library.Records);
        Assert.Equal(2, world.FireMarks.Count);
        Assert.True(world.RepairSiteAt(library.Tile)!.Construction!.AfterAFire);
        string said = Assert.Single(FireMoments(world)).Body;
        _output.WriteLine(said);
        Assert.Contains("library 1", said, StringComparison.Ordinal);
        Assert.Contains(technique, said, StringComparison.Ordinal);
    }

    /// <summary>A building touching the burning one, with a well near itself, does not catch.</summary>
    [Fact]
    public void AWellBesideTheNeighbourKeepsItFromCatching()
    {
        SimLoop loop = AVillage();
        SimWorld world = loop.World;
        Household family = Homes(world)[0];
        Footprint house = world.HomeFootprintOf(family)!.Value;
        Library library = ALibraryTouching(world, house);

        // A well that reaches the library but not the house: on the far side of the library, past the house's reach (drought's
        // reach is a circle, squared distance within reach², D1011). ⚠️ This guard returned early when no tile fitted, and the
        // red-check scored it zero (D1021): the old bound asked for more than the reach, and no tile met it. It must find one.
        int reach = world.Config.DroughtWellReachTiles;
        var houseTiles = house.CoveredTiles();
        GridPos? spot = Enumerable.Range(-reach, (2 * reach) + 1).SelectMany(dy => Enumerable.Range(-reach, (2 * reach) + 1).Select(dx => new GridPos(library.Tile.X + dx, library.Tile.Y + dy)))
            .Where(t => world.Map.TerrainAt(t) == Terrain.Grass && world.HouseholdAt(t) is null && world.StoreAt(t) is null && world.WorkplaceCovering(t) is null)
            .Where(t => Sq(t, library.Tile) <= reach * reach && houseTiles.All(h => Sq(t, h) > reach * reach))
            .OrderBy(t => t.Y).ThenBy(t => t.X)
            .Cast<GridPos?>().FirstOrDefault();
        Assert.True(spot.HasValue, "no tile reaches the library and not the house — the pose cannot be made here");

        AWellAt(world, spot!.Value);
        Assert.False(houseTiles.Any(world.IsWatered), "the pose watered the house");
        Assert.True(world.IsWatered(library.Tile), "the pose left the library dry");
        world.StartAFire(SiteOf(world, family));
        Assert.False(library.Closed);
        Assert.Single(library.Records);
        Assert.Contains("kept library 1 from catching", Assert.Single(FireMoments(world)).Body, StringComparison.Ordinal);
    }

    private static int Sq(GridPos a, GridPos b) => ((a.X - b.X) * (a.X - b.X)) + ((a.Y - b.Y) * (a.Y - b.Y));

    /// <summary>Nothing two steps off: a library touching only the library that touches the house stands.</summary>
    [Fact]
    public void NeverTwoSteps()
    {
        SimLoop loop = AVillage();
        SimWorld world = loop.World;
        Household family = Homes(world)[0];
        Footprint house = world.HomeFootprintOf(family)!.Value;
        Library near = ALibraryTouching(world, house);
        var houseRing = Beside(house).Concat(house.CoveredTiles()).ToHashSet();
        GridPos far = Beside(near.Footprint).First(t => !houseRing.Contains(t) && world.Map.TerrainAt(t) == Terrain.Grass
            && world.HouseholdAt(t) is null && world.WorkplaceCovering(t) is null && world.StoreAt(t) is null && world.LibraryCovering(t) is null);
        var second = new Library { Position = Point.CentreOf(far), Name = "library 2", Shelves = 4 };
        world.Libraries.Add(second);
        world.StandingChanged();

        world.StartAFire(SiteOf(world, family));
        Assert.True(near.Closed);
        Assert.False(second.Closed);
    }

    // ---------------------------------------------------------------
    //  The risk (§5.2.3)
    // ---------------------------------------------------------------

    /// <summary>⭐ In a dry spring a hearth with no well near is marked and its card says so; a well within reach clears it.</summary>
    [Fact]
    public void AHearthWithNoWellNearIsMarkedInADrySpring()
    {
        SimLoop loop = AVillage();
        SimWorld world = loop.World;
        Household family = Homes(world)[0];
        GridPos site = SiteOf(world, family);
        Assert.False(world.FireAtRisk(site));
        Assert.Null(world.FireLineAt(site));
        ToADrySpring(loop);
        Assert.True(world.FireAtRisk(site));
        Assert.StartsWith("No well within six tiles", world.FireLineAt(site), StringComparison.Ordinal);

        // Once this year's fire has come — wherever it came — nothing is shown at risk (D1021: the after-the-fire guard read an
        // empty map either way, the only other hearth being by the river, and the red-check scored it zero).
        world.FireDoneFor = world.Clock.Year;
        Assert.False(world.FireAtRisk(site));
        Assert.Empty(world.HearthsAtRisk);
        world.FireDoneFor = 0;
        Assert.True(world.FireAtRisk(site));
        AWellAt(world, Beside(world.HomeFootprintOf(family)!.Value).First(t => world.Map.TerrainAt(t) == Terrain.Grass));
        Assert.False(world.FireAtRisk(site));
    }

    /// <summary>The dry year's warning gains the tinder sentence while fire is on and a builder is at work.</summary>
    [Fact]
    public void TheDryYearsWarningSaysTheThatchIsDry()
    {
        SimLoop loop = AVillage();
        SimWorld world = loop.World;
        FarmFixtures.StepToTheStartOf(loop, Season.Winter);
        world.NextDryYear = world.Clock.Year + 1;
        int from = world.Moments.Count;
        FarmFixtures.StepToTheStartOf(loop, Season.Spring);
        Moment told = Assert.Single(world.Moments.Skip(from), m => m.Marks.Contains(MomentMark.DryYear));
        Assert.Contains("dry as tinder", told.Body, StringComparison.Ordinal);
    }

    // ---------------------------------------------------------------
    //  Saved and hashed (§5.4)
    // ---------------------------------------------------------------

    [Fact]
    public void ItsStateIsSavedAndHashed()
    {
        SimLoop loop = AVillage();
        SimWorld world = loop.World;
        ulong before = StateHash.Compute(world);
        world.StartAFire(SiteOf(world, Homes(world)[0]));
        world.FireDoneFor = world.Clock.Year;
        ulong burnt = StateHash.Compute(world);
        Assert.NotEqual(before, burnt);
        int host = world.TakenIn.Values.Single();
        world.TakenIn[world.TakenIn.Keys.Single()] = host + 1;
        Assert.NotEqual(burnt, StateHash.Compute(world));
        world.TakenIn[world.TakenIn.Keys.Single()] = host;
        world.FireDoneFor++;
        Assert.NotEqual(burnt, StateHash.Compute(world));
        world.FireDoneFor--;
        Assert.Equal(burnt, StateHash.Compute(world));

        JsonObject document = SaveGame.Capture(loop, "test", "2026-12-02 12:00", "test");
        SimLoop loaded = SaveGame.Load(JsonNode.Parse(SaveFile.TextOf(document))!.AsObject(), world.Config, null);
        Assert.Equal(world.FireDoneFor, loaded.World.FireDoneFor);
        Assert.Equal(world.FireMarks, loaded.World.FireMarks);
        Assert.Equal(world.TakenIn, loaded.World.TakenIn);
        Assert.True(loaded.World.Workplaces.Single(w => w.Construction is { AfterAFire: true }).Construction!.AfterAFire);
        Assert.Equal(StateHash.Compute(world), StateHash.Compute(loaded.World));
    }
}
