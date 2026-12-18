using System.Text.Json.Nodes;
using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Logging;
using Kith.Sim.Persistence;
using Kith.Sim.World;
using Xunit;

namespace Kith.Sim.Tests;

/// <summary>
/// ⭐ No <i>"1"</i> after a building a village can have only one of (D1296, Joe, the screens review's finding 25: <i>"drop the "1"
/// only for buildings a village can have just one of, like the town hall."</i>). The rule reads the data's <c>singleton</c>
/// column; a save from before keeps loading, and its <i>"town hall 1"</i> reads <i>"town hall"</i>.
/// </summary>
public sealed class OnlyOneNameTests
{
    /// <summary>The four kinds the shipped data allows one of lose the number; every other kind keeps it.</summary>
    [Fact]
    public void AKindTheVillageMayHaveOneOfIsNamedWithoutANumber()
    {
        SimWorld world = SimFactory.CreatePhase0(ShippedConfig.Load(), new InMemoryLogSink()).World;
        BuildingsCatalog buildings = world.BuildingsCatalog;

        var singletons = new List<BuildingKind>();
        for (int id = 0; id < buildings.Count; id++)
        {
            if (buildings.Has(id) && buildings[id].Singleton)
            {
                singletons.Add((BuildingKind)id);
            }
        }

        Assert.Equal(
            new[] { BuildingKind.TownHall, BuildingKind.GreatLibrary, BuildingKind.Fountain, BuildingKind.ShiningRock }.OrderBy(k => k),
            singletons.OrderBy(k => k));

        Assert.Equal("town hall", buildings.NameFor(BuildingKind.TownHall, 1));
        Assert.Equal("great library", buildings.NameFor(BuildingKind.GreatLibrary, 3));
        Assert.Equal("fountain", buildings.NameFor(BuildingKind.Fountain, 1));
        Assert.Equal("Shining Rock", buildings.NameFor(BuildingKind.ShiningRock, 1));

        // A second may stand of these, so each keeps its number.
        Assert.Equal("barn 2", buildings.NameFor(BuildingKind.Barn, 2));
        Assert.Equal("library 1", buildings.NameFor(BuildingKind.Library, 1));
        Assert.Equal("well 1", buildings.NameFor(BuildingKind.Well, 1));
        Assert.Equal("small cemetery 1", buildings.NameFor(BuildingKind.CemeterySmall, 1));
    }

    /// <summary>Only a singleton's born name, a space and digits (and a site's suffix) loses its number when a save is read.</summary>
    [Fact]
    public void ASavedNameLosesOnlyASingletonsNumber()
    {
        BuildingsCatalog buildings = SimFactory.CreatePhase0(ShippedConfig.Load(), new InMemoryLogSink()).World.BuildingsCatalog;

        Assert.Equal("town hall", buildings.NameAsItReadsToday(BuildingKind.TownHall, "town hall 1"));
        Assert.Equal("town hall (building)", buildings.NameAsItReadsToday(BuildingKind.TownHall, "town hall 1 (building)"));
        Assert.Equal("great library", buildings.NameAsItReadsToday(BuildingKind.GreatLibrary, "great library 2"));
        Assert.Equal("Shining Rock", buildings.NameAsItReadsToday(BuildingKind.ShiningRock, "Shining Rock 1"));

        // Kept word for word: a name of today, a kind a second may stand of, and anything that is not the row's word and a number.
        Assert.Equal("town hall", buildings.NameAsItReadsToday(BuildingKind.TownHall, "town hall"));
        Assert.Equal("barn 1", buildings.NameAsItReadsToday(BuildingKind.Barn, "barn 1"));
        Assert.Equal("town hall of Ashby", buildings.NameAsItReadsToday(BuildingKind.TownHall, "town hall of Ashby"));
        Assert.Equal("town hall 1st", buildings.NameAsItReadsToday(BuildingKind.TownHall, "town hall 1st"));
        Assert.Equal("Moot House", buildings.NameAsItReadsToday(BuildingKind.TownHall, "Moot House"));
    }

    /// <summary>
    /// A town hall marked today is <i>"town hall (building)"</i> while it is raised and <i>"town hall"</i> once it stands; a save
    /// from before the change, its site and its hall still numbered, loads and reads the same.
    /// </summary>
    [Fact]
    public void ATownHallIsTheTownHallAndAnOldSavesHallLosesItsNumber()
    {
        SimConfig config = VillageFixtures.Village;
        var sink = new InMemoryLogSink();
        SimLoop loop = SimFactory.CreatePhase0(config, sink);
        SimWorld world = loop.World;
        world.ATownHallIsOwed = true;
        world.SaidTheFoundersAreGone = true; // the hall is raised once the last founder is gone (W13)

        GridPos spot = SomewhereAHallFits(world);
        PlacementVerdict verdict = world.Mark(BuildingKind.TownHall, spot);
        Assert.True(verdict.Allowed, verdict.Reason);
        Workplace site = SiteAt(world, spot);
        Assert.Equal("town hall (building)", site.Name);
        Assert.Equal("town hall", site.Construction!.Name);

        // A save from before D1296: the same village with its site's names numbered as they were.
        JsonObject document = SaveGame.Capture(loop, "test", "2026-12-18 12:00", "test");
        JsonObject saved = Assert.Single(
            document["world"]!["workplaces"]!.AsArray().Select(w => w!.AsObject()),
            w => w["born_as"]!.GetValue<string>() == "town hall (building)");
        saved["born_as"] = "town hall 1 (building)";
        saved["construction"]!["name"] = "town hall 1";
        SimLoop older = SaveGame.Load(JsonNode.Parse(SaveFile.TextOf(document))!.AsObject(), config);
        Workplace olderSite = SiteAt(older.World, spot);
        Assert.Equal("town hall (building)", olderSite.Name);
        Assert.Null(olderSite.GivenName);
        Assert.Equal("town hall", olderSite.Construction!.Name);

        // Raised, it is the town hall; and a save of the hall itself, numbered, reads the same.
        Finish(world, site);
        Assert.Equal("town hall", world.TownHall!.Name);
        Assert.DoesNotContain(sink.Entries, e => e.Message.Contains("town hall 1", StringComparison.Ordinal));

        document = SaveGame.Capture(loop, "test", "2026-12-18 12:00", "test");
        document["world"]!["town_hall"]!["name"] = "town hall 1";
        older = SaveGame.Load(JsonNode.Parse(SaveFile.TextOf(document))!.AsObject(), config);
        Assert.Equal("town hall", older.World.TownHall!.Name);
    }

    private static GridPos SomewhereAHallFits(SimWorld world)
    {
        for (int y = 0; y < world.Map.Height; y++)
        {
            for (int x = 0; x < world.Map.Width; x++)
            {
                var at = new GridPos(x, y);
                if (world.Map.TerrainAt(at) == Terrain.Grass && world.CanBuildAt(BuildingKind.TownHall, at).Allowed)
                {
                    return at;
                }
            }
        }

        throw new InvalidOperationException("No buildable tile in the valley.");
    }

    private static Workplace SiteAt(SimWorld world, GridPos spot) =>
        world.Workplaces.Last(w => w.IsSite && w.Tile == spot);

    private static void Finish(SimWorld world, Workplace site)
    {
        ConstructionSite plan = site.Construction!;
        foreach (MaterialCost owed in plan.Recipe.Materials)
        {
            plan.Deliver(owed.Goods, owed.Amount);
        }

        while (!plan.IsFinished)
        {
            plan.Work();
        }

        world.Complete(site);
    }
}
