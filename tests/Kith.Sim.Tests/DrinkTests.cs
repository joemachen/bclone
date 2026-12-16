using System.Text.Json.Nodes;
using Kith.Sim.Core;
using Kith.Sim.Determinism;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

/// <summary>
/// ⭐ 7C, the drinks — <c>specs/orchards-bees.md §5.5</c> (Joe's call 5, D1236): a brewery set to cider, perry or mead brews it from the
/// fruit or the honey; the tavern pours any drink it holds; a brewery left on ale changes nothing.
/// </summary>
public sealed class DrinkTests
{
    private readonly ITestOutputHelper _output;

    public DrinkTests(ITestOutputHelper output) => _output = output;

    private static SimWorld AVillage() => SimWorld.Create(ShippedConfig.Load());

    /// <summary>A brewery raised, barley known — and the orchard too when <paramref name="orchard"/>.</summary>
    private static Workplace ABrewery(SimWorld world, bool orchard)
    {
        world.BarleyLearned = true;
        world.OrchardLearned = orchard;
        return FoodChainTests.RaiseA(world, BuildingKind.Brewery);
    }

    /// <summary>⭐ The card's choice: refused for what is not a drink, and for a drink whose fruit is unknown — each with its sentence.</summary>
    [Fact]
    public void ABreweryIsSetOnlyToADrinkItsVillageKnowsTheFruitOf()
    {
        SimWorld world = AVillage();
        Workplace brewery = ABrewery(world, orchard: false);

        Assert.Equal(new[] { Goods.Ale }, world.DrinksBrewedAt(brewery));
        PlacementVerdict bread = world.SetBrews(brewery, Goods.Bread);
        Assert.False(bread.Allowed);
        Assert.Contains("only drinks", bread.Reason, StringComparison.Ordinal);

        PlacementVerdict cider = world.SetBrews(brewery, Goods.Cider);
        _output.WriteLine(cider.Reason);
        Assert.False(cider.Allowed);
        Assert.Contains("apples", cider.Reason, StringComparison.Ordinal);
        Assert.Null(brewery.Brews);

        world.OrchardLearned = true;
        Assert.Equal(new[] { Goods.Ale, Goods.Cider, Goods.Perry, Goods.Mead }, world.DrinksBrewedAt(brewery));
        Assert.True(world.SetBrews(brewery, Goods.Cider).Allowed);
        Assert.Equal(Goods.Cider, brewery.Brews);
        Assert.Equal(Goods.Cider, world.DrinkBrewedAt(brewery));

        // Back to ale is back to nothing set — the coat's rule.
        Assert.True(world.SetBrews(brewery, Goods.Ale).Allowed);
        Assert.Null(brewery.Brews);
    }

    /// <summary>⭐ A brewery on cider turns apples into cider at the row's pace, and says so in its words; at cider's limit it waits.</summary>
    [Fact]
    public void ABreweryOnCiderBrewsItFromApplesAndStopsAtItsLimit()
    {
        SimWorld world = AVillage();
        Workplace brewery = ABrewery(world, orchard: true);
        Batch ale = world.BatchAt(brewery)!.Value;
        Assert.Equal(Goods.Barley, ale.Input);

        Assert.True(world.SetBrews(brewery, Goods.Cider).Allowed);
        Batch cider = world.BatchAt(brewery)!.Value;
        Assert.Equal(Goods.Apples, cider.Input);
        Assert.Equal(Goods.Cider, cider.Output);
        Assert.Equal(ale.InputPerBatch, cider.InputPerBatch);
        Assert.Equal(ale.OutputPerBatch, cider.OutputPerBatch);

        BatchWords words = world.WordsFor(JobKind.Brewer, brewery);
        Assert.Equal("brewing cider", words.Working);
        Assert.Equal("mashing the apples", words.FirstBatch);

        // ⭐ And back on ale, the words ale always had — "{input}" is the barley.
        Assert.True(world.SetBrews(brewery, Goods.Ale).Allowed);
        Assert.Equal("brewing ale", world.WordsFor(JobKind.Brewer, brewery).Working);
        Assert.Equal("mashing the barley", world.WordsFor(JobKind.Brewer, brewery).FirstBatch);
        Assert.True(world.SetBrews(brewery, Goods.Cider).Allowed);

        world.StockLimits.Set(Goods.Cider, 0);
        string? waits = world.WhyTheBatchWaits(brewery);
        _output.WriteLine(waits);
        Assert.NotNull(waits);
        Assert.Contains("cider", waits, StringComparison.Ordinal);
        Assert.Equal(0, LabourQuota.BatchHandsWanted(world, world.Batches.For(JobKind.Brewer)!));
    }

    /// <summary>
    /// ⭐ §5.5, the smith's shape: a brewer is stood down by the limit of what the breweries are SET to brew — a met ale limit says
    /// nothing to a brewery on cider, and a met cider limit stands them down by name.
    /// </summary>
    [Fact]
    public void ABrewerIsStoodDownByTheLimitOfWhatTheBreweryBrews()
    {
        SimWorld world = AVillage();
        Workplace brewery = ABrewery(world, orchard: true);
        Assert.True(world.SetStockLimit(Goods.Ale, 0).Allowed);
        Assert.True(world.SetStockLimit(Goods.Cider, 50).Allowed);

        // On ale, at the ale limit: stood down, named.
        Assert.Equal("the ale limit of 0 is met", LabourQuota.WhyTheVillageWantsNone(world, JobKind.Brewer));

        // On cider, the ale limit says nothing to the brewer, and nothing in the ale's sentence names them.
        Assert.True(world.SetBrews(brewery, Goods.Cider).Allowed);
        Assert.Null(LabourQuota.WhyTheVillageWantsNone(world, JobKind.Brewer));
        Assert.DoesNotContain("brewers", world.WhyTheLimitIsMet(Goods.Ale), StringComparison.Ordinal);

        // And a cider limit met stands them down by name.
        Assert.True(world.SetStockLimit(Goods.Cider, 0).Allowed);
        Assert.Equal("the cider limit of 0 is met", LabourQuota.WhyTheVillageWantsNone(world, JobKind.Brewer));
        Assert.Contains("the brewers have stopped", world.WhyTheLimitIsMet(Goods.Cider), StringComparison.Ordinal);
    }

    /// <summary>⭐ The tavern pours any drink: open on cider alone, an evening's cup of the one it holds most of, ties to ale.</summary>
    [Fact]
    public void TheTavernIsOpenOnAnyDrinkAndPoursTheOneItHoldsMostOf()
    {
        SimWorld world = AVillage();
        world.BarleyLearned = true;
        world.OrchardLearned = true;
        Workplace tavern = FoodChainTests.RaiseA(world, BuildingKind.Tavern);
        world.VillageSharesOutWork = false;
        Villager keeper = world.Villagers.First(v => v.Alive && v.CanTakeAJob);
        foreach (Workplace other in world.Workplaces)
        {
            other.WorkerIds.Remove(keeper.Id);
        }

        tavern.WorkerIds.Add(keeper.Id);
        keeper.WorkplaceId = tavern.Id;

        string? dry = world.WhyTheTavernIsShut(tavern);
        _output.WriteLine(dry);
        Assert.Contains("ale, cider, perry or mead", dry, StringComparison.Ordinal);

        tavern.Store.Add(Goods.Cider, 5);
        Assert.True(world.TavernIsOpen(tavern));
        Assert.Equal(Goods.Cider, world.GoodsCatalog.DrinkMostHeldIn(tavern.Store));

        tavern.Store.Add(Goods.Ale, 5);
        Assert.Equal(Goods.Ale, world.GoodsCatalog.DrinkMostHeldIn(tavern.Store)); // a tie goes to the lower id
        Assert.Equal(10, world.GoodsCatalog.DrinkIn(tavern.Store));
    }

    /// <summary>⭐ The keeper fetches cider: a granary holding only cider is a store holding a drink.</summary>
    [Fact]
    public void TheKeeperFetchesCiderFromAGranaryHoldingNoAle()
    {
        SimWorld world = SimWorld.Create(VillageFixtures.Village);
        world.BarleyLearned = true;
        world.OrchardLearned = true;
        Workplace tavern = FoodChainTests.RaiseA(world, BuildingKind.Tavern);
        StoreBuilding granary = world.StoreBuildings.First(s => s.Kind == StoreKind.Granary);
        Assert.Null(world.StoreHoldingDrink(tavern.Tile));

        granary.Store.Add(Goods.Cider, 12);
        Assert.Same(granary, world.StoreHoldingDrink(tavern.Tile));
        Assert.True(world.TavernWantsDrink(tavern));
    }

    /// <summary>⭐ §7: a brewery on ale mixes nothing new; set to cider it does, under its own tag; and the pick survives a save.</summary>
    [Fact]
    public void ABreweryOnAleHashesAsBeforeAndItsPickSurvivesASave()
    {
        SimWorld world = AVillage();
        Workplace brewery = ABrewery(world, orchard: true);
        ulong onAle = StateHash.Compute(world);

        Assert.True(world.SetBrews(brewery, Goods.Cider).Allowed);
        ulong onCider = StateHash.Compute(world);
        Assert.NotEqual(onAle, onCider);

        JsonObject saved = brewery.ToSave();
        Assert.Equal((int)Goods.Cider, saved["brews"]!.GetValue<int>());

        Assert.True(world.SetBrews(brewery, Goods.Ale).Allowed);
        Assert.Equal(onAle, StateHash.Compute(world));
        Assert.Null(brewery.ToSave()["brews"]);
    }
}
