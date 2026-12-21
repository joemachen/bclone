using System.Text.Json.Nodes;
using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Logging;
using Kith.Sim.Persistence;
using Kith.Sim.World;
using Xunit;

namespace Kith.Sim.Tests;

/// <summary>
/// ⭐ A store's switch for a row takes every good counted as it (D1337, `wild-split.md §5.4`), Joe's Stonebridge, 2026-12-20:
/// <i>"Granaries: switching on "meat" takes every kind of meat, and new granaries take all of them."</i> His granary 3 took meat and
/// refused wildfowl and chicken, which a hut held with nowhere to go.
/// </summary>
public sealed class StoreRowTests
{
    private static readonly Goods[] Kinds = { Goods.Venison, Goods.Boar, Goods.Rabbit, Goods.Wildfowl, Goods.Pork, Goods.Chicken };

    private static SimWorld World(SimConfig? config = null) =>
        SimFactory.CreatePhase0(config ?? VillageFixtures.Village, new InMemoryLogSink()).World;

    private static StoreBuilding GranaryIn(SimWorld world) => world.StoreBuildings.First(s => s.Kind == StoreKind.Granary);

    /// <summary>
    /// Meat off is every kind off and meat on is every kind on — the kinds read off the rows (<c>HeldWith</c>), which are the six the
    /// shipped file counts as meat; smoked meat is its own switch, and a kind's own switch is still its own.
    /// </summary>
    [Fact]
    public void SwitchingARowSwitchesEveryKindCountedAsIt()
    {
        SimWorld world = World();
        StoreBuilding granary = GranaryIn(world);
        Assert.Equal(Kinds, world.GoodsCatalog.HeldWith(Goods.Meat).Where(g => g != Goods.Meat));

        Assert.True(world.SetStoreAccepts(granary, Goods.Meat, accepted: false).Allowed);
        Assert.False(granary.PlayerAllows(Goods.Meat));
        Assert.All(Kinds, k => Assert.False(granary.PlayerAllows(k)));
        Assert.True(granary.PlayerAllows(Goods.SmokedMeat));
        Assert.True(granary.PlayerAllows(Goods.Eggs));

        Assert.True(world.SetStoreAccepts(granary, Goods.Meat, accepted: true).Allowed);
        Assert.All(Kinds, k => Assert.True(granary.PlayerAllows(k)));

        Assert.True(world.SetStoreAccepts(granary, Goods.Venison, accepted: false).Allowed);
        Assert.False(granary.PlayerAllows(Goods.Venison));
        Assert.True(granary.PlayerAllows(Goods.Meat));
        Assert.True(granary.PlayerAllows(Goods.Boar));

        Assert.True(world.SetStoreAccepts(granary, Goods.Produce, accepted: false).Allowed); // forage, with nuts and roots
        Assert.All(new[] { Goods.Produce, Goods.Nuts, Goods.Roots }, g => Assert.False(granary.PlayerAllows(g)));
    }

    /// <summary>
    /// ⛔ Never a list of names: a row a modder counts as meat is switched with it. Here smoked meat is made a kind of meat in the data
    /// alone, and the meat switch takes it.
    /// </summary>
    [Fact]
    public void ARowCountedAsMeatInTheDataIsSwitchedWithIt()
    {
        GoodRow[] rows = VillageFixtures.Village.GoodsCatalog.ToArray();
        rows[(int)Goods.SmokedMeat] = rows[(int)Goods.SmokedMeat] with { CountedAs = Goods.Meat };
        SimWorld world = World(VillageFixtures.Village with { GoodsList = rows });
        StoreBuilding granary = GranaryIn(world);
        Assert.True(world.SetStoreAccepts(granary, Goods.Meat, accepted: false).Allowed);
        Assert.False(granary.PlayerAllows(Goods.SmokedMeat));
    }

    /// <summary>A granary raised today has said nothing about its goods, and takes every kind of meat.</summary>
    [Fact]
    public void ANewGranaryTakesEveryKindOfMeat()
    {
        SimWorld world = World();
        world.TownHall ??= new TownHall { Position = Point.CentreOf(world.Map.FoundingSite), Name = "the hall", RaisedAtTick = 1 };
        Assert.True(world.Mark(BuildingKind.Granary, HerdTests.BuildableNear(world, BuildingKind.Granary)).Allowed);
        Workplace site = Assert.Single(world.Workplaces, w => w.Construction?.Kind == BuildingKind.Granary);
        BuildFixtures.StockTheSite(site);
        for (int i = 0; i <= site.Construction!.Recipe.WorkTicks; i++)
        {
            site.Construction.Work();
        }

        int before = world.StoreBuildings.Count;
        world.Complete(site);
        StoreBuilding raised = Assert.Single(world.StoreBuildings.Skip(before));
        Assert.Equal(StoreKind.Granary, raised.Kind);
        Assert.Equal(0L, raised.AllowedGoods);
        Assert.All(Kinds.Append(Goods.Meat), k => Assert.True(raised.Accepts(k), $"A new granary refuses {k}."));
    }

    /// <summary>
    /// ⭐ An old save is read as if the rule had always been there (Joe: <i>"Build as recommended"</i>): a store that takes meat takes
    /// every kind of it once loaded, whatever it refused; a store with meat off is left as it was. A save written since keeps a kind
    /// refused under a meat row that is on.
    /// </summary>
    [Fact]
    public void AnOldSaveTakesEveryKindWhereItTakesTheRow()
    {
        SimWorld world = World();
        StoreBuilding takes = GranaryIn(world);
        StoreBuilding refuses = world.StoreBuildings.First(s => s != takes && s.CanEverHold(Goods.Meat));
        Assert.True(world.SetStoreAccepts(takes, Goods.Wildfowl, accepted: false).Allowed); // Joe's granary 3
        Assert.True(world.SetStoreAccepts(takes, Goods.Chicken, accepted: false).Allowed);
        Assert.True(world.SetStoreAccepts(refuses, Goods.Meat, accepted: false).Allowed);
        Assert.True(world.SetStoreAccepts(refuses, Goods.Venison, accepted: true).Allowed);
        long refusing = refuses.AllowedGoods;

        SimWorld since = Reloaded(world, old: false);
        Assert.False(since.StoreBuildings.Single(s => s.Id == takes.Id).PlayerAllows(Goods.Wildfowl));

        SimWorld old = Reloaded(world, old: true);
        StoreBuilding filled = old.StoreBuildings.Single(s => s.Id == takes.Id);
        Assert.All(Kinds, k => Assert.True(filled.PlayerAllows(k), $"An old save's granary still refuses {k}."));
        Assert.Equal(refusing, old.StoreBuildings.Single(s => s.Id == refuses.Id).AllowedGoods);

        // Loaded once and saved again, it is a save written since: the rule is not run twice.
        Assert.True(old.SetStoreAccepts(filled, Goods.Rabbit, accepted: false).Allowed);
        Assert.False(Reloaded(old, old: false).StoreBuildings.Single(s => s.Id == takes.Id).PlayerAllows(Goods.Rabbit));
    }

    private static SimWorld Reloaded(SimWorld world, bool old)
    {
        var loop = new SimLoop(world, Array.Empty<ISimSystem>());
        JsonObject document = JsonNode.Parse(SaveFile.TextOf(SaveGame.Capture(loop, "test", "2026-12-20 12:00", "test")))!.AsObject();
        if (old)
        {
            JsonObject village = document["world"]!.AsObject();
            Assert.True(village.Remove("store_kinds_follow_their_row"), "The save wrote no store_kinds_follow_their_row to drop.");
        }

        return SaveGame.Load(document, world.Config).World;
    }
}
