using System.Reflection;
using System.Text.Json.Nodes;
using Kith.Sim.Core;
using Kith.Sim.Determinism;
using Kith.Sim.Logging;
using Kith.Sim.Persistence;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

/// <summary>
/// ⭐ A building keeps the door it was raised with (D1392, `doors.md §13`): its door moves with the ground round it, which is right, and its
/// roof followed it round, which was not. The sim keeps the first door and the view lays the building out by it (the probe's <c>door moved:</c>).
/// </summary>
public sealed class DoorAsRaisedTests
{
    private readonly ITestOutputHelper _output;

    public DoorAsRaisedTests(ITestOutputHelper output) => _output = output;

    private static SimLoop AVillage() => SimFactory.CreatePhase0(VillageFixtures.Village, new InMemoryLogSink());

    /// <summary>A tile with nothing on or near it: open grass thirteen tiles across, the village's own ground.</summary>
    private static GridPos OpenGround(SimWorld world)
    {
        GridPos centre = world.Map.FoundingSite;
        return Enumerable.Range(0, 81 * 81).Select(i => new GridPos(centre.X + (i % 81) - 40, centre.Y + (i / 81) - 40))
            .Where(at => Enumerable.Range(0, 169).Select(i => new GridPos(at.X + (i % 13) - 6, at.Y + (i / 13) - 6))
                .All(t => world.Map.Contains(t) && world.Map.TerrainAt(t) == Terrain.Grass && !world.StandsOn(t)))
            .OrderBy(at => Math.Abs(at.X - centre.X) + Math.Abs(at.Y - centre.Y)).ThenBy(at => at.X).ThenBy(at => at.Y).First();
    }

    private static Workplace Mark(SimWorld world, BuildingKind kind, GridPos at)
    {
        BuildingRow row = world.BuildingsCatalog[kind]!;
        // The sim's own way of putting up a site, asked past what the village has learned and may place: a private door, as the probe uses it.
        MethodInfo raise = typeof(SimWorld).GetMethod("RaiseSiteFor", BindingFlags.Instance | BindingFlags.NonPublic)!;
        raise.Invoke(world, raise.GetParameters().Select(p => p.Name switch
        {
            "kind" => kind,
            "position" => world.AnchorOn(kind, at),
            "name" => $"the test's {kind}",
            "recipe" => new BuildingRecipe(1),
            "forHouseholdId" => 0,
            _ => p.DefaultValue is DBNull or null ? null : p.DefaultValue,
        }).ToArray());
        Workplace site = world.Workplaces[^1];
        Assert.Equal((kind, row.ExtentWidth), (site.Construction!.Kind, site.ExtentWidth));
        return site;
    }

    private static object Raise(SimWorld world, Workplace site)
    {
        site.Construction!.Work();
        world.Complete(site);
        return Standing(world, site.Tile);
    }

    private static object Standing(SimWorld world, GridPos at) =>
        world.StoreBuildings.FirstOrDefault(s => s.Footprint.Covers(at)) ?? world.Workplaces.FirstOrDefault(w => !w.IsSite && w.Footprint.Covers(at))
        ?? world.Libraries.FirstOrDefault(l => l.Footprint.Covers(at)) ?? (object?)world.TownHall ?? throw new InvalidOperationException($"nothing stands at {at}");

    private static DoorPlace? Kept(object building) => building switch
    {
        StoreBuilding s => s.DoorAsRaised,
        Workplace w => w.DoorAsRaised,
        Library l => l.DoorAsRaised,
        TownHall h => h.DoorAsRaised,
        _ => throw new ArgumentOutOfRangeException(nameof(building)),
    };

    private static DoorPlace? Now(SimWorld world, object building) => (building switch
    {
        StoreBuilding s => world.DoorOf(s),
        Workplace w => world.DoorOf(w),
        Library l => world.DoorOf(l),
        TownHall h => world.DoorOf(h),
        _ => throw new ArgumentOutOfRangeException(nameof(building)),
    }) is Door d ? new DoorPlace(d.Tile, d.Faces) : null;

    /// <summary>A builder's hut on every tile the building's side faces, so its door must go to another: what somebody else built there.</summary>
    private static List<GridPos> BlockTheSide(SimWorld world, object building, Compass way)
    {
        Footprint shape = building switch { StoreBuilding s => s.Footprint, Workplace w => w.Footprint, Library l => l.Footprint, TownHall h => h.Footprint, _ => default };
        (int dx, int dy) = way switch { Compass.North => (0, -1), Compass.East => (1, 0), Compass.South => (0, 1), _ => (-1, 0) };
        List<GridPos> tiles = shape.CoveredTiles();
        List<GridPos> steps = tiles.Select(t => new GridPos(t.X + dx, t.Y + dy)).Where(t => !tiles.Contains(t)).ToList();
        foreach (GridPos step in steps)
        {
            Raise(world, Mark(world, BuildingKind.BuilderHut, step));
        }

        return steps;
    }

    private static BuildingKind[] Doored(SimWorld world) => Enum.GetValues<BuildingKind>().Where(k => world.BuildingsCatalog[k] is BuildingRow row && SimWorld.HasADoor(k)
        && !row.SpansWater && k is not (BuildingKind.Home or BuildingKind.Cottage or BuildingKind.Manor)
        && (row.Stores is not null || row.Shelves > 0 || row.Civic || world.BuildingsCatalog.EmployedBy(k) is not null)).ToArray();

    /// <summary>⭐ Every kind with a door, blocked at its door once it stands: the door goes to another wall, and the one it was raised with is kept.</summary>
    [Fact]
    public void EveryKindKeepsTheDoorItWasRaisedWithWhenItsDoorMoves()
    {
        int kinds = 0;
        foreach (BuildingKind kind in Doored(AVillage().World))
        {
            SimWorld world = AVillage().World;
            Workplace site = Mark(world, kind, OpenGround(world));
            DoorPlace? marked = site.DoorAsRaised;
            Assert.True(marked is not null && marked == Now(world, site), $"a {kind}'s site has {marked}, its door is {Now(world, site)}");
            object building = Raise(world, site);
            Assert.Equal(marked, Kept(building));

            BlockTheSide(world, building, marked!.Value.Faces);
            Assert.NotEqual(marked.Value.Faces, Now(world, building)!.Value.Faces);
            Assert.True(Kept(building) == marked, $"a {kind} raised with its door at {marked} says {Kept(building)} once it moved");
            kinds++;
        }

        _output.WriteLine($"{kinds} kinds");
        Assert.True(kinds >= 28, $"only {kinds} kinds were asked");
    }

    /// <summary>
    /// ⭐ The way it comes about in a played village, where nothing may be built on a door in use: what stood before a building's front when it
    /// was marked is pulled down, and the door goes to the front. Marked, half built or standing, the building stays as its frame was laid.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TheFrontComingClearMovesTheDoorAndNotTheBuilding(bool whileItIsASite)
    {
        SimWorld world = AVillage().World;
        GridPos at = OpenGround(world);
        Workplace site = Mark(world, BuildingKind.Granary, at);
        Compass front = world.DoorOf(site)!.Value.Front;
        List<GridPos> before = BlockTheSide(world, site, front);
        world.CancelConstruction(site);

        site = Mark(world, BuildingKind.Granary, at);
        DoorPlace marked = site.DoorAsRaised!.Value;
        Assert.NotEqual(front, marked.Faces);
        object building = whileItIsASite ? site : Raise(world, site);
        foreach (GridPos step in before)
        {
            for (int two = 0; two < 2 && world.StandsOn(step); two++) // a hut is two tiles wide: the next one's is over this step too
            {
                Assert.True(world.MarkDemolition(step).Allowed);
                if (world.Workplaces.SingleOrDefault(w => w.Construction is { Demolishing: true }) is Workplace crew)
                {
                    world.Complete(crew);
                }
            }

            Assert.False(world.StandsOn(step));
        }

        Assert.Equal(front, Now(world, building)!.Value.Faces);
        building = whileItIsASite ? Raise(world, site) : building;
        Assert.Equal((marked, front), (Kept(building)!.Value, Now(world, building)!.Value.Faces));
    }

    /// <summary>A player is not let build on a door in use (D622) — so a door only moves when its ground does, and this is not the everyday case.</summary>
    [Fact]
    public void NothingIsLetBeBuiltOnADoorInUse()
    {
        SimWorld world = AVillage().World;
        object granary = Raise(world, Mark(world, BuildingKind.Granary, OpenGround(world)));
        GridPos step = world.DoorOf((StoreBuilding)granary)!.Value.Doorstep;
        PlacementVerdict verdict = world.CanBuildAt(BuildingKind.BuilderHut, step);
        Assert.False(verdict.Allowed);
        Assert.Contains("door", verdict.Reason);
    }

    /// <summary>⭐ A move is a new frame on new ground: the building stands by the door the move was marked with, both halves of it, a library and the hall too.</summary>
    [Theory]
    [InlineData(BuildingKind.Bakery)]
    [InlineData(BuildingKind.Granary)]
    [InlineData(BuildingKind.Market)]
    [InlineData(BuildingKind.Library)]
    [InlineData(BuildingKind.TownHall)]
    public void AMovedBuildingTakesTheMovesDoor(BuildingKind kind)
    {
        SimWorld world = AVillage().World;
        object building = Raise(world, Mark(world, kind, OpenGround(world)));
        DoorPlace first = Kept(building)!.Value;
        GridPos from = first.Tile;
        GridPos to = Enumerable.Range(0, 4000).Select(i => OpenGroundOrNull(world, i)).First(at => at is GridPos t && world.CanMoveTo(from, world.AnchorOn(kind, t), default).Allowed)!.Value;
        Assert.True(world.MarkRelocation(from, world.AnchorOn(kind, to), default).Allowed);
        Workplace site = Assert.Single(world.Workplaces, w => w.Construction?.MovingFrom is not null);
        DoorPlace marked = site.DoorAsRaised!.Value;
        Assert.Equal(first, Kept(building));
        BuildFixtures.StockTheSite(site);
        for (int i = 0; i < site.Construction!.Recipe.WorkTicks; i++)
        {
            site.Construction.Work();
        }

        world.Complete(site);
        Assert.NotEqual(first, marked);
        Assert.Equal(marked, Kept(building));
        Assert.All(world.Workplaces.Where(w => !w.IsSite && w.Footprint.Covers(marked.Tile)), w => Assert.Equal(marked, w.DoorAsRaised));

        static GridPos? OpenGroundOrNull(SimWorld world, int skip)
        {
            GridPos centre = world.Map.FoundingSite;
            var at = new GridPos(centre.X + (skip % 60) - 30, centre.Y + (skip / 60) - 30);
            return world.Map.Contains(at) ? at : null;
        }
    }

    /// <summary>The founders' buildings have theirs from the first day; a barn and a farmhouse, open on every side, have none; one laid out free has its own at once.</summary>
    [Fact]
    public void TheFoundersHaveTheirsAndWhatHasNoDoorHasNone()
    {
        SimWorld world = AVillage().World;
        Assert.True(world.StoreBuildings.Count > 1 && world.Workplaces.Count > 1);
        Assert.All(world.StoreBuildings, s => Assert.Equal(Now(world, s), s.DoorAsRaised));
        Assert.All(world.Workplaces, w => Assert.Equal(Now(world, w), w.DoorAsRaised));
        Assert.Contains(world.StoreBuildings, s => s.DoorAsRaised is not null);

        object barn = Raise(world, Mark(world, BuildingKind.Barn, OpenGround(world)));
        Assert.Null(Kept(barn));
        Assert.Null(world.Workplaces[^1].DoorAsRaised);

        // One that costs nothing is laid out where it is marked, with no site before it, and has its own at once.
        GridPos open = OpenGround(world);
        int before = world.Workplaces.Count;
        Assert.True(world.Mark(BuildingKind.BuilderHut, open).Allowed);
        Assert.Equal((before + 1, false), (world.Workplaces.Count, world.Workplaces[^1].IsSite));
        Assert.NotNull(world.Workplaces[^1].DoorAsRaised);
        Assert.Equal(Now(world, world.Workplaces[^1]), world.Workplaces[^1].DoorAsRaised);
    }

    /// <summary>
    /// ⭐ Saved, on all four, and read back as it was though the door has moved since; a save from before reads the door the building has
    /// today, so nothing standing looks different. ⛔ Not in the fingerprint: only the view reads it.
    /// </summary>
    [Fact]
    public void ItIsSavedAndNotHashedAndAnOldSaveReadsTheDoorOfToday()
    {
        SimLoop loop = AVillage();
        SimWorld world = loop.World;
        var raised = new List<(BuildingKind Kind, GridPos At, DoorPlace Marked)>();
        foreach (BuildingKind kind in new[] { BuildingKind.Bakery, BuildingKind.Granary, BuildingKind.Library, BuildingKind.TownHall })
        {
            Workplace site = Mark(world, kind, OpenGround(world));
            object building = Raise(world, site);
            BlockTheSide(world, building, Kept(building)!.Value.Faces);
            raised.Add((kind, site.Tile, Kept(building)!.Value));
        }

        ulong hash = StateHash.Compute(world);
        JsonObject document = JsonNode.Parse(SaveFile.TextOf(SaveGame.Capture(loop, "test", "2026-12-25 12:00", "test")))!.AsObject();
        SimWorld back = SaveGame.Load(document.DeepClone().AsObject(), world.Config, null).World;
        Assert.Equal(hash, StateHash.Compute(back));
        Assert.All(raised, r => Assert.Equal(r.Marked, Kept(Standing(back, r.At))));
        Assert.All(raised, r => Assert.NotEqual(r.Marked, Now(back, Standing(back, r.At))));

        Assert.True(TakeOut(document) >= 4);
        SimWorld old = SaveGame.Load(document, world.Config, null).World;
        Assert.Equal(hash, StateHash.Compute(old));
        Assert.All(raised, r => Assert.Equal(Now(world, Standing(world, r.At)), Kept(Standing(old, r.At))));
        Assert.All(old.Workplaces, w => Assert.Equal(Now(old, w), w.DoorAsRaised));
        var elsewhere = new DoorPlace(new GridPos(1234, -987), Compass.West);
        old.Workplaces.ForEach(w => w.DoorAsRaised = elsewhere);
        old.StoreBuildings.ForEach(s => s.DoorAsRaised = elsewhere);
        old.Libraries.ForEach(l => l.DoorAsRaised = elsewhere);
        old.TownHall!.DoorAsRaised = elsewhere;
        Assert.Equal(hash, StateHash.Compute(old));
        old = SaveGame.Load(document, world.Config, null).World;
        Assert.All(old.StoreBuildings, s => Assert.Equal(Now(old, s), s.DoorAsRaised));

        static int TakeOut(JsonNode? node) => node switch
        {
            JsonArray list => list.Sum(TakeOut),
            JsonObject read => (read["door_as_raised"] is null ? 0 : 1) + (read.Remove("door_as_raised") ? 0 : 0) + read.Sum(p => TakeOut(p.Value)),
            _ => 0,
        };
    }
}
