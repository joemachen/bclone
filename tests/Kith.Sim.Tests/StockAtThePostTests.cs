using System.Text.Json.Nodes;
using Kith.Sim.Core;
using Kith.Sim.Logging;
using Kith.Sim.Persistence;
using Kith.Sim.World;
using Xunit;

namespace Kith.Sim.Tests;

/// <summary>
/// ⭐ Trade step 2 (`trade-economy.md §4`, D1361): the post's number is <b>what it should hold, ready to trade</b> — Joe's
/// <i>"i want to store X amount of each item ... in the trading post, ready to "spend" as currency when boats arrive"</i>. The
/// merchant carries a good down until the post holds N, and never takes firewood or food the village needs for its winter.
/// An old save's numbers read the new way, said once at the load.
/// </summary>
public sealed class StockAtThePostTests
{
    private static (SimLoop Loop, SimWorld World, StoreBuilding Post) APost(InMemoryLogSink? log = null)
    {
        SimLoop loop = SimFactory.CreatePhase0(ShippedConfig.Established(), log ?? new InMemoryLogSink());
        Workplace post = TradeTests.RaiseAPost(loop.World);
        return (loop, loop.World, loop.World.PostStoreOf(post)!);
    }

    private static void IntoTheStores(SimWorld world, Goods goods, int units)
    {
        int put = 0;
        foreach (StoreBuilding store in world.StoreBuildings.Where(s => s.Kind != StoreKind.TradingPost))
        {
            if (put < units && store.Catalog.StoredBy(goods, store.Kind))
            {
                put += store.Put(goods, units - put);
            }
        }

        Assert.Equal(units, put);
    }

    /// <summary>Of two goods the post is short of, the one it is furthest below its number of goes down; among equals, the first.</summary>
    [Fact]
    public void TheGoodFurthestBelowItsNumberGoesFirst()
    {
        (_, SimWorld world, StoreBuilding post) = APost();
        IntoTheStores(world, Goods.Stone, 500);
        IntoTheStores(world, Goods.Iron, 500);
        world.TradeKeep.Set(Goods.Stone, 100);
        world.TradeKeep.Set(Goods.Iron, 300);
        post.Put(Goods.Iron, 150);

        Assert.Equal(Goods.Iron, world.GoodToSell(post));     // 150 short against stone's 100, though stone comes first
        post.Put(Goods.Iron, 50);
        Assert.Equal(Goods.Stone, world.GoodToSell(post));    // 100 short each: the first
        Assert.Equal(100, world.ToCarryDown(Goods.Iron, post));
    }

    /// <summary>
    /// ⛔ The winter guard on firewood: never below what every household keeps against a winter, and the row says why the
    /// post holds less than its number.
    /// </summary>
    [Fact]
    public void AWintersFirewoodNeverGoesToThePost()
    {
        (_, SimWorld world, StoreBuilding post) = APost();
        int wanted = world.Households.Sum(world.FirewoodWantedFor);
        Assert.True(wanted > 0, "the premise: the village keeps firewood against a winter");
        IntoTheStores(world, Goods.Firewood, Math.Max(0, wanted + 60 - world.InStores(Goods.Firewood)));
        int spare = world.InStores(Goods.Firewood) - wanted;
        Assert.True(spare > 0, $"the premise: firewood to spare ({world.InStores(Goods.Firewood)} held, {wanted} wanted)");
        Assert.Equal(spare, world.SpareForThePost(Goods.Firewood));

        // Asked for no more than the village can spare: he carries it all, and there is nothing to say.
        world.TradeKeep.Set(Goods.Firewood, spare);
        Assert.Equal(spare, world.ToCarryDown(Goods.Firewood, post));
        Assert.Null(world.SayWhyThePostIsShort(Goods.Firewood, post));

        // Asked for more: he carries what can be spared, no more, and the row says why the post will hold less.
        world.TradeKeep.Set(Goods.Firewood, spare + 500);
        Assert.Equal(spare, world.ToCarryDown(Goods.Firewood, post));
        Assert.NotNull(world.SayWhyThePostIsShort(Goods.Firewood, post));

        // Carried down as the merchant carries it — taken from the stores, put at the post — the village is at its winter's
        // firewood, and nothing more goes down.
        TakeFromTheStores(world, Goods.Firewood, spare);
        post.Put(Goods.Firewood, spare);
        Assert.Equal(wanted, world.InStores(Goods.Firewood));
        Assert.Equal(0, world.ToCarryDown(Goods.Firewood, post));
        string? why = world.SayWhyThePostIsShort(Goods.Firewood, post);
        Assert.NotNull(why);
        Assert.EndsWith("— the village needs the rest of its firewood for the winter.", why, StringComparison.Ordinal);
    }

    /// <summary>⛔ The winter guard on food: a food goes down only while the village holds more food than its floor.</summary>
    [Fact]
    public void TheVillagesWinterFoodNeverGoesToThePost()
    {
        (_, SimWorld world, StoreBuilding post) = APost();
        IntoTheStores(world, Goods.Meat, 300);
        world.TradeKeep.Set(Goods.Meat, 100_000);
        int above = world.TotalFood() - world.FoodFloor(); // nothing at the post yet

        Assert.Equal(Math.Clamp(above, 0, world.InStores(Goods.Meat)), world.ToCarryDown(Goods.Meat, post));

        // Every food but the floor's worth gone: no meat goes down, and the row says so.
        foreach (Goods food in Enum.GetValues<Goods>().Where(g => (int)g < world.GoodsCatalog.Count && world.GoodsCatalog[g].Nutrition > 0))
        {
            TakeFromTheStores(world, food, world.InStores(food));
        }

        // The floor's worth back in the stores, and as much again at the post: the post's is not the village's winter.
        int floor = world.FoodFloor() - (world.TotalFood() - post.Store[Goods.Meat]);
        Assert.True(floor > 0, $"the premise: the homes hold less than the floor ({world.FoodFloor()})");
        IntoTheStores(world, Goods.Meat, floor);
        post.Put(Goods.Meat, 50);
        Assert.Equal(0, world.ToCarryDown(Goods.Meat, post));
        Assert.EndsWith("the village needs the rest of its food for the winter.", world.SayWhyThePostIsShort(Goods.Meat, post), StringComparison.Ordinal);
    }

    /// <summary>
    /// An old save's numbers read as the post's, said once in the log at the load (Joe agreed, reversing his earlier
    /// <i>"keep N at home, sell the rest"</i>); a save from now says nothing.
    /// </summary>
    [Fact]
    public void AnOldSavesNumbersReadAsThePostsAndTheLoadSaysSo()
    {
        (SimLoop loop, SimWorld world, _) = APost();
        world.TradeKeep.Set(Goods.Stone, 250);
        const string Said = "The trading post's numbers now mean what it holds ready to trade.";

        JsonObject now = SaveGame.Capture(loop, "test", "now", "code");
        var fresh = new InMemoryLogSink();
        SimLoop loaded = SaveGame.Load(JsonNode.Parse(SaveFile.TextOf(now))!.AsObject(), world.Config, fresh);
        Assert.Equal(250, loaded.World.TradeKeep.For(Goods.Stone));
        Assert.DoesNotContain(fresh.Entries, e => e.Message == Said);

        JsonObject old = SaveGame.Capture(loop, "test", "then", "code");
        Assert.True(old["world"]!.AsObject().Remove("trade_keep_at_the_post"), "the premise: a save from before D1361 lacks the mark");
        var then = new InMemoryLogSink();
        SimLoop oldLoaded = SaveGame.Load(JsonNode.Parse(SaveFile.TextOf(old))!.AsObject(), world.Config, then);
        Assert.Equal(250, oldLoaded.World.TradeKeep.For(Goods.Stone));
        Assert.Single(then.Entries, e => e.Message == Said);
    }

    private static void TakeFromTheStores(SimWorld world, Goods goods, int units)
    {
        foreach (StoreBuilding store in world.StoreBuildings.Where(s => s.Kind != StoreKind.TradingPost))
        {
            int take = Math.Min(units, store.Store[goods]);
            if (take > 0)
            {
                Assert.True(store.Store.TryTake(goods, take));
                units -= take;
            }
        }

        Assert.Equal(0, units);
    }
}
