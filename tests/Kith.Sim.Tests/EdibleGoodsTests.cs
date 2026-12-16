using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Logging;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

/// <summary>
/// ⭐⭐ Food is a <b>capability</b> now, not the name of one good.
/// </summary>
/// <remarks>
/// <para>
/// <b>`goods-catalog.md §2.2` predicted this day and named the shape of it.</b> That ruling kept
/// fish, meat, wheat, cheese and apples as one good — *"varieties are flavour and unlock, not new
/// goods"* — and wrote its own expiry: *"when that lands, **every reader of 'how much food has the
/// village got' has to ask a capability question instead of naming a good** — D76's seam, on the
/// one axis the whole economy is derived from."* Joe asked for fish and meat as real goods on
/// 2026-09-02.
/// </para>
/// <para>
/// ⛔ <b>The slice ships with food as the only edible good</b>, so the village behaves exactly as
/// it did and no golden moves — D82's pattern for Stone, *"do the indexed-goods refactor when the
/// first new good lands, not before and not after."* **These guards are what stop that being
/// indistinguishable from having done nothing.**
/// </para>
/// </remarks>
public sealed class EdibleGoodsTests
{
    private readonly ITestOutputHelper _output;

    public EdibleGoodsTests(ITestOutputHelper output) => _output = output;

    /// <summary>A second edible good is counted as food by the whole village.</summary>
    /// <remarks>
    /// <b>⛔ THE RED CHECK FOR THE ENTIRE SLICE.</b> Every conversion in it is a no-op while one
    /// good is edible, so *"the suite is green"* proves only that nothing broke — it cannot tell
    /// a finished refactor from an untouched one. This poses the second good and watches the
    /// totals move.
    /// </remarks>
    [Fact]
    public void ASecondEdibleGoodCountsAsFood()
    {
        SimConfig config = VillageFixtures.Village;
        var rows = new List<GoodRow>(config.GoodsCatalog);
        for (int i = 0; i < rows.Count; i++)
        {
            if (rows[i].Id == (int)Goods.Logs)
            {
                // Logs are stored by the granary nowhere, so this also proves the count is not
                // quietly restricted to one kind of building.
                rows[i] = rows[i] with
                {
                    Nutrition = config.GoodsCatalog[(int)Goods.Produce].Nutrition,

                    // An edible good sits under Food (D409), or the load refuses it.
                    Category = GoodCategory.Food,

                    // …and counts toward a food group (W6, `health.md §5.1`), or the load refuses it.
                    FoodGroup = FoodGroup.Forage,
                    StoredBy = new[] { StoreKind.Granary, StoreKind.Warehouse, StoreKind.Cart, StoreKind.Pile },
                };
            }
        }

        SimConfig edibleLogs = config with { GoodsList = rows };
        SimWorld world = SimFactory.CreatePhase0(edibleLogs, new InMemoryLogSink()).World;

        // Produce, fish, meat, wheat (D348), bread (D522), barley (D825), 7C's apples, pears, cherries and honey (D1236) and 7D's
        // rye (D1241) ship edible; the posed logs make twelve.
        Assert.Equal(29, world.GoodsCatalog.EdibleGoods.Count); // 26 until 7G's cheese and the two smoked goods (D1253); 23 until 7F's pork, chicken and eggs (D1249); 17 until 7E's nuts, roots and game (D1245); 12 until 7D's garden (D1243)

        int before = world.FoodTheVillageHolds();
        StoreBuilding granary = world.StoreBuildings.First(s => s.Kind == StoreKind.Granary);
        granary.Store.Receive(Goods.Logs, 100);
        int after = world.FoodTheVillageHolds();

        _output.WriteLine($"the village held {before} food; 100 edible logs later it holds {after}");

        Assert.Equal(before + 100, after);
    }

    /// <summary>⭐ Two edible goods worth different amounts now load (D522) — this guard's inverse.</summary>
    /// <remarks>
    /// <b>It was the guard that kept the survival floor honest</b>, and it threw: *"a second edible
    /// good is allowed and a second VALUE is not"*, until somebody answered `food-catalog.md`'s
    /// question — the floor solved against *"the worst food a village might be living on"*.
    /// `food-chain.md §3.1` answered it: the floor counts units at nutrition 1, the least an edible
    /// unit can be worth, so it holds for every diet (`NutritionTests.TheFloorReadsNoNutrition`).
    /// A negative worth is still refused — that is the food the floor could not survive.
    /// </remarks>
    [Fact]
    public void TwoFoodsWorthDifferentAmountsNowLoad()
    {
        SimConfig config = VillageFixtures.Village;
        var rows = new List<GoodRow>(config.GoodsCatalog);
        for (int i = 0; i < rows.Count; i++)
        {
            if (rows[i].Id == (int)Goods.Logs)
            {
                rows[i] = rows[i] with { Nutrition = config.GoodsCatalog[(int)Goods.Produce].Nutrition + 1, Category = GoodCategory.Food, FoodGroup = FoodGroup.Forage };
            }
        }

        (config with { GoodsList = rows }).Validate();

        for (int i = 0; i < rows.Count; i++)
        {
            if (rows[i].Id == (int)Goods.Logs)
            {
                rows[i] = rows[i] with { Nutrition = -1 };
            }
        }

        SimConfigException blew =
            Assert.Throws<SimConfigException>(() => (config with { GoodsList = rows }).Validate());
        _output.WriteLine(blew.Message);
        Assert.Contains("nutrition -1", blew.Message, System.StringComparison.Ordinal);
    }

    /// <summary>Exactly the foods the game ships are edible — no more, no fewer.</summary>
    /// <remarks>
    /// The anti-vacuity half (D7): the two guards above would both pass on a catalogue where
    /// everything was edible, which is not the game. ⚠️ **It is a whitelist rather than a count**,
    /// so a good that becomes edible by accident fails here by name.
    /// </remarks>
    [Fact]
    public void OnlyFoodIsEdibleToday()
    {
        SimWorld world = SimFactory.CreatePhase0(
            ShippedConfig.Load(), new InMemoryLogSink()).World;

        _output.WriteLine(string.Join(", ", world.GoodsCatalog.EdibleGoods));

        // ⭐ Best first (`food-chain.md §3.3`): bread, then the foods worth one in id order — 7C's fruit and honey (D1236), then 7D's rye (D1241).
        Assert.Equal(
            new[]
            {
                Goods.Bread, Goods.Cheese, Goods.SmokedMeat, Goods.SmokedFish, // 7G's, worth two as bread is, after it in id order (D1253)
                Goods.Produce, Goods.Fish, Goods.Meat, Goods.Wheat, Goods.Barley,
                Goods.Apples, Goods.Pears, Goods.Cherries, Goods.Honey, Goods.Rye,
                Goods.Cabbage, Goods.Onions, Goods.Carrots, Goods.Turnips, Goods.Beans, // 7D's garden (D1243)
                Goods.Nuts, Goods.Roots, Goods.Venison, Goods.Boar, Goods.Rabbit, Goods.Wildfowl, // 7E's wild split (D1245)
                Goods.Pork, Goods.Chicken, Goods.Eggs, // 7F's farmyard (D1249)
            },
            world.GoodsCatalog.EdibleGoods);
    }
}
