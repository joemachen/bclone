using Kith.Sim.Config;
using Kith.Sim.World;
using Xunit;

namespace Kith.Sim.Tests;

/// <summary>
/// ⭐ The economy review's numbers (`specs/economy-review.md`, D1292), each measured on copies of Joe's saves before it was typed.
/// Every one is his to overrule; this holds them where they ship, in the data file and in the built-in copy alike.
/// </summary>
public sealed class EconomyReviewTests
{
    /// <summary>
    /// The shipped file says what was measured: a tavern stocks an armful, a tended day gives 10 honey into an apiary's store of an
    /// armful, the drinks start at 150, handcarts at 10, planks and roof tiles at their one building's need (D1267's rule). Red with any
    /// of them back at its old number.
    /// </summary>
    [Fact]
    public void TheReviewsNumbersShip()
    {
        foreach (SimConfig config in new[] { ShippedConfig.Load(), new SimConfig() })
        {
            Assert.Equal(80, config.TavernStock);
            Assert.Equal(10, config.HoneyPerDay);
            Assert.Equal(80, config.BuildingRows.Single(b => b.Id == (int)BuildingKind.Apiary).LocalStoreCap);
        }

        IReadOnlyDictionary<string, int> limits = ShippedConfig.Load().StartingStockLimits;
        foreach (string drink in new[] { "ale", "cider", "perry", "mead" })
        {
            Assert.Equal(150, limits[drink]);
        }

        Assert.Equal(10, limits["handcarts"]);
        Assert.Equal(20, limits["planks"]);
        Assert.Equal(20, limits["roof tiles"]);
    }
}
