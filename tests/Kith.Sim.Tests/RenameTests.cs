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
/// The player names their buildings — <c>specs/the-cards.md §3</c> (D376, Joe: *"the ability to
/// rename the building (from woodcutter's hut 1 to whatever the user types in)"*).
/// </summary>
public sealed class RenameTests
{
    private readonly ITestOutputHelper _output;

    public RenameTests(ITestOutputHelper output) => _output = output;

    private static SimWorld Build() =>
        SimFactory.CreatePhase0(VillageFixtures.Village, new InMemoryLogSink()).World;

    /// <summary>A given name is what the village calls it, a blank hands the born name back, and the log says so.</summary>
    [Fact]
    public void ABuildingTakesTheNameItIsGivenAndABlankHandsTheOldOneBack()
    {
        var sink = new InMemoryLogSink();
        SimWorld world = SimFactory.CreatePhase0(VillageFixtures.Village, sink).World;
        StoreBuilding granary = world.AnyStoreOf(StoreKind.Granary);
        string born = granary.Name;

        Assert.True(world.Rename(granary, "  The Long Barn  ").Allowed);
        Assert.Equal("The Long Barn", granary.Name);
        Assert.Equal("The Long Barn", granary.GivenName);
        Assert.Equal(born, granary.BornAs);
        Assert.Contains(sink.Entries, e => e.Message.Contains($"{born} is called The Long Barn now"));

        Assert.True(world.Rename(granary, "   ").Allowed);
        Assert.Equal(born, granary.Name);
        Assert.Null(granary.GivenName);

        Workplace hut = world.Workplaces.First(w => !w.IsSite);
        Assert.True(world.Rename(hut, "Wendell's yard").Allowed);
        Assert.Equal("Wendell's yard", hut.Name);

        Household home = world.Households[0];
        Assert.True(world.Rename(home, "the Ashfords").Allowed);
        Assert.Equal("the Ashfords", home.Name);

        _output.WriteLine($"granary born {born}; hut now {hut.Name}; home now {home.Name}");
    }

    /// <summary>A name past the limit is refused with the reason, and nothing changes.</summary>
    [Fact]
    public void ANameTooLongIsRefused()
    {
        SimWorld world = Build();
        StoreBuilding granary = world.AnyStoreOf(StoreKind.Granary);
        string born = granary.Name;

        PlacementVerdict verdict = world.Rename(granary, new string('x', SimWorld.NameLengthLimit + 1));
        _output.WriteLine(verdict.Reason);
        Assert.False(verdict.Allowed);
        Assert.Contains($"{SimWorld.NameLengthLimit}", verdict.Reason);
        Assert.Equal(born, granary.Name);

        Assert.True(world.Rename(granary, new string('x', SimWorld.NameLengthLimit)).Allowed);
    }

    /// <summary>
    /// ⛔ A given name is state the hash sees (D7's anti-vacuity), and the born name is not — a
    /// village where nobody renamed anything hashes as it did before renaming existed.
    /// </summary>
    [Fact]
    public void TheHashSeesAGivenNameAndNotABornOne()
    {
        SimWorld world = Build();
        ulong before = StateHash.Compute(world);

        StoreBuilding granary = world.AnyStoreOf(StoreKind.Granary);
        Assert.True(world.Rename(granary, "The Long Barn").Allowed);
        ulong renamed = StateHash.Compute(world);
        Assert.NotEqual(before, renamed);

        Assert.True(world.Rename(granary, "The Long Barm").Allowed);
        Assert.NotEqual(renamed, StateHash.Compute(world));

        Assert.True(world.Rename(granary, null).Allowed);
        Assert.Equal(before, StateHash.Compute(world));

        Workplace hut = world.Workplaces.First(w => !w.IsSite);
        Assert.True(world.Rename(hut, "Wendell's yard").Allowed);
        Assert.NotEqual(before, StateHash.Compute(world));
        Assert.True(world.Rename(hut, string.Empty).Allowed);

        Household home = world.Households[0];
        Assert.True(world.Rename(home, "the Ashfords").Allowed);
        Assert.NotEqual(before, StateHash.Compute(world));
        Assert.True(world.Rename(home, string.Empty).Allowed);
        Assert.Equal(before, StateHash.Compute(world));
    }

    /// <summary>
    /// ⭐ A barn, a market, a market stall and a trading post are each a store and a workplace, and the name is the building's: both
    /// halves take it, whichever card it was typed on, a blank hands both back, and the log says it once (D1389).
    /// </summary>
    [Theory]
    [InlineData(BuildingKind.Barn, true)]
    [InlineData(BuildingKind.Barn, false)]
    [InlineData(BuildingKind.Market, true)]
    [InlineData(BuildingKind.Market, false)]
    [InlineData(BuildingKind.MarketStall, true)]
    [InlineData(BuildingKind.MarketStall, false)]
    [InlineData(BuildingKind.TradingPost, true)]
    [InlineData(BuildingKind.TradingPost, false)]
    public void ABuildingThatIsTwoThingsHasOneName(BuildingKind kind, bool onTheStoresCard)
    {
        var sink = new InMemoryLogSink();
        SimWorld world = MovedHalvesTests.AVillage(sink).World;
        (StoreBuilding store, Workplace work) = MovedHalvesTests.Raise(world, kind);
        string born = store.Name;
        Assert.Equal(born, work.Name);

        Assert.True(Type("Longacre").Allowed);
        Assert.Equal(("Longacre", "Longacre"), (store.Name, work.Name));
        Assert.Single(sink.Entries, e => e.Message.Contains($"{born} is called Longacre now"));

        Assert.False(Type(new string('x', SimWorld.NameLengthLimit + 1)).Allowed);
        Assert.Equal(("Longacre", "Longacre"), (store.Name, work.Name));

        Assert.True(Type("  ").Allowed);
        Assert.Equal((born, born), (store.Name, work.Name));
        Assert.Equal((null, null), (store.GivenName, work.GivenName));

        PlacementVerdict Type(string name) => onTheStoresCard ? world.Rename(store, name) : world.Rename(work, name);
    }

    /// <summary>⛔ A mend stands on the building's own point and is not its other half: neither one's name lands on the other.</summary>
    [Fact]
    public void AMendOnTheSamePointKeepsItsOwnName()
    {
        SimWorld world = MovedHalvesTests.AVillage().World;
        (StoreBuilding store, Workplace work) = MovedHalvesTests.Raise(world, BuildingKind.Barn);
        world.RaiseARepairIfNoneFor(BuildingKind.Barn, store.Position, store.Name, store.Facing, BuildingRecipe.For(BuildingKind.Barn, world.Config));
        Workplace site = world.RepairSiteAt(store.Tile)!;
        Assert.Equal(store.Position, site.Position);
        string siteWas = site.Name, born = store.Name;

        Assert.True(world.Rename(store, "Longacre").Allowed);
        Assert.Equal(("Longacre", "Longacre", siteWas), (store.Name, work.Name, site.Name));

        Assert.True(world.Rename(store, null).Allowed);
        Assert.True(world.Rename(site, "the menders").Allowed);
        Assert.Equal((born, born, "the menders"), (store.Name, work.Name, site.Name));
    }

    /// <summary>
    /// ⭐ A save from before D1389 may hold two names for one building. Where one name was typed, both halves read back with it (Joe's
    /// Hollowmere: a barn's herders at Ranch Dressing, its hayloft still barn 1); where two were, neither is guessed to be the later.
    /// </summary>
    [Theory]
    [InlineData("Ranch Dressing", null, "Ranch Dressing", "Ranch Dressing")]
    [InlineData(null, "Ranch Dressing", "Ranch Dressing", "Ranch Dressing")]
    [InlineData("Ranch Dressing", "Longacre", "Ranch Dressing", "Longacre")]
    [InlineData(null, null, null, null)]
    public void ASavesTwoNamesAreJoinedOnlyWhereOneWasTyped(string? onTheStore, string? onTheWork, string? storeReads, string? workReads)
    {
        SimLoop loop = MovedHalvesTests.AVillage();
        (StoreBuilding store, Workplace work) = MovedHalvesTests.Raise(loop.World, BuildingKind.Barn);
        JsonObject document = MovedHalvesTests.DocumentOf(loop);
        Saved("stores", store.Id)["given_name"] = onTheStore;
        Saved("workplaces", work.Id)["given_name"] = onTheWork;

        SimWorld back = SaveGame.Load(document, loop.World.Config, null).World;
        Assert.Equal((storeReads, workReads),
            (back.StoreBuildings.Single(s => s.Id == store.Id).GivenName, back.FindWorkplace(work.Id)!.GivenName));

        JsonNode Saved(string list, int id) => document["world"]![list]!.AsArray().Single(x => (int)x!["id"]! == id)!;
    }
}
