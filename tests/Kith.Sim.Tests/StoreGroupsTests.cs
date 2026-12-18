using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Logging;
using Kith.Sim.World;
using Xunit;

namespace Kith.Sim.Tests;

/// <summary>
/// ⭐ The goods in groups, and a group's toggle on a store (D1272, Joe's Ravenscar: <i>"the granary window needs an all on/off toggle and
/// logical category grouping with its own on/off toggle for each category. same with market and warehouse and stores (the same category
/// grouping, that is), trading post, etc, and the 'more' dropdown menu"</i>).
/// </summary>
public sealed class StoreGroupsTests
{
    private static SimConfig Config => VillageFixtures.Village;

    /// <summary>
    /// Every shipped good names a group in <c>goods_groups</c> — none falls to <i>Other</i> — and the groups lay every good out once, in
    /// the list's order, each group holding at least one.
    /// </summary>
    [Fact]
    public void EveryShippedGoodIsInANamedGroupOnce()
    {
        SimConfig shipped = ShippedConfig.Load();
        var catalog = new GoodsCatalog(shipped.GoodsCatalog);
        Assert.All(shipped.GoodsCatalog, row => Assert.Contains(row.Group, shipped.GoodsGroups));

        IReadOnlyList<(string Group, IReadOnlyList<Goods> Goods)> laid = catalog.InGroups(shipped.GoodsGroups);
        Assert.Equal(shipped.GoodsGroups, laid.Select(g => g.Group));
        List<Goods> every = laid.SelectMany(g => g.Goods).ToList();
        Assert.Equal(catalog.Count, every.Count);
        Assert.Equal(catalog.Count, every.Distinct().Count());
        Assert.Contains(Goods.Barley, laid.Single(g => g.Group == "Grain and bread").Goods);
        Assert.Contains(Goods.SmokedFish, laid.Single(g => g.Group == "Fish").Goods);
    }

    /// <summary>A group the list does not name is refused at load, saying which it may be; a good naming none is shown under Other, last.</summary>
    [Fact]
    public void AMisspeltGroupIsRefusedAndNoneIsOtherLast()
    {
        GoodRow[] rows = Config.GoodsCatalog.ToArray();
        rows[(int)Goods.Logs] = rows[(int)Goods.Logs] with { Group = "Buliding" };
        SimConfigException refused = Assert.Throws<SimConfigException>(() => (Config with { GoodsList = rows }).Validate());
        Assert.Contains("'Buliding'", refused.Message, StringComparison.Ordinal);
        Assert.Contains("Building", refused.Message, StringComparison.Ordinal);

        rows[(int)Goods.Logs] = rows[(int)Goods.Logs] with { Group = string.Empty };
        SimConfig none = Config with { GoodsList = rows };
        none.Validate();
        var catalog = new GoodsCatalog(none.GoodsCatalog);
        Assert.Equal(GoodsCatalog.OtherGroup, catalog.GroupOf(Goods.Logs));
        (string Group, IReadOnlyList<Goods> Goods) last = catalog.InGroups(none.GoodsGroups)[^1];
        Assert.Equal(GoodsCatalog.OtherGroup, last.Group);
        Assert.Equal(new[] { Goods.Logs }, last.Goods);
    }

    /// <summary>
    /// A group's toggle refuses every good of the group the store keeps and leaves the rest; one it can never keep is passed over, not
    /// refused; taken back, the group is taken whole; all off, it says it takes nothing.
    /// </summary>
    [Fact]
    public void AGroupsToggleTakesOrRefusesTheLot()
    {
        SimWorld world = SimFactory.CreatePhase0(Config, new InMemoryLogSink()).World;
        StoreBuilding warehouse = world.StoreBuildings.First(s => s.Kind == StoreKind.Warehouse);
        IReadOnlyList<(string Group, IReadOnlyList<Goods> Goods)> laid = world.GoodsCatalog.InGroups(world.Config.GoodsGroups);
        IReadOnlyList<Goods> building = laid.Single(g => g.Group == "Building").Goods;

        Assert.True(world.SetStoreAccepts(warehouse, building, accepted: false).Allowed);
        Assert.All(building.Where(warehouse.CanEverHold), g => Assert.False(warehouse.PlayerAllows(g)));
        Assert.True(warehouse.PlayerAllows(Goods.Firewood));
        Assert.True(warehouse.PlayerAllows(Goods.Iron));

        // Wheat is a granary's: a warehouse's list with it in is passed over, never a refusal.
        PlacementVerdict taken = world.SetStoreAccepts(warehouse, building.Append(Goods.Wheat).ToList(), accepted: true);
        Assert.True(taken.Allowed);
        Assert.All(building.Where(warehouse.CanEverHold), g => Assert.True(warehouse.PlayerAllows(g)));

        IReadOnlyList<Goods> every = laid.SelectMany(g => g.Goods).ToList();
        PlacementVerdict none = world.SetStoreAccepts(warehouse, every, accepted: false);
        Assert.Contains("will take nothing now", none.Warning, StringComparison.Ordinal);
        Assert.All(every.Where(warehouse.CanEverHold), g => Assert.False(warehouse.PlayerAllows(g)));
    }
}
