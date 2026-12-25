using Godot;
using Kith.Sim.World;

namespace Kith.Game;

/// <summary>A thing painted on the goods sheet (A631; <c>stock-piles.md §12</c>).</summary>
internal enum GoodsThing
{
    Basket,
    ToolCrate,
    WhiteCloth,
    WornEarth,
    DarkStone,
    Produce,
    Bread,
    Apples,
    Pears,
    Cherries,
    Nuts,
    Roots,
    Cabbage,
    Onions,
    Carrots,
    Turnips,
    Beans,
    Eggs,
    Cheese,
    Honey,
    Milk,
    Fish,
    SmokedFish,
    Meat,
    Venison,
    Boar,
    Pork,
    Chicken,
    SmokedMeat,
    Rabbit,
    Wildfowl,
    Leather,
    Wool,
    Clothing,
    WoolCoat,
    StoneTools,
    IronTools,
    Wheat,
    Barley,
    Rye,
    Herbs,
    Remedy,
    Ale,
    Cider,
    Perry,
    Mead,
    PaleStone,
    CutStone,
    Ore,
    Clay,
    Bricks,
    RoofTiles,
    Slate,
    Hay,
}

/// <remarks>
/// ⭐⭐ THE GOODS PAINTED (A631; Joe's <i>"A for all"</i>, 2026-12-25, to the mocks of batch 3; <c>stock-piles.md §12</c>): one Photoshop
/// sheet, <c>textures/buildings/goods_things.png</c>, 1024 square, eight cells by eight, each a good seen from above and lit from the upper
/// left, or what it lies in. Fruit, vegetables, bread and nuts lie in round baskets; meat, fish and game on a white cloth; grain in open
/// sacks; drink in casks, each with its mark; the tools in a crate; a heap on open ground on worn earth. Every place a good is shown lays it
/// through <see cref="PileOf"/>: a heap, a stockpile, a store's yard, a market's aisle, a stall's counter, the founders' cart. Logs, firewood,
/// planks and sacks are the yard things' (A562) and the handcart the home things' (A620). They are drawn only with the watercolour on, so
/// there is no drawn twin to fall back to.
/// </remarks>
public partial class VillageMap
{
    internal const string GoodsThingsAt = "res://textures/buildings/goods_things.png";

    /// <summary>The sheet's cells a side.</summary>
    internal const int GoodsCells = 8;

    /// <summary>What of a cell's side is left off all round, so the mipmaps never bleed one good into the next (nothing is painted there).</summary>
    internal const float GoodsCellInset = 0.032f;

    /// <summary>Each thing's cell: column, row.</summary>
    internal static (int Column, int Row) GoodsCellOf(GoodsThing thing) => thing switch
    {
        GoodsThing.Basket => (0, 0), GoodsThing.ToolCrate => (1, 0), GoodsThing.WhiteCloth => (4, 0), GoodsThing.WornEarth => (6, 0), GoodsThing.DarkStone => (7, 0),
        GoodsThing.Produce => (0, 1), GoodsThing.Bread => (1, 1), GoodsThing.Apples => (2, 1), GoodsThing.Pears => (3, 1),
        GoodsThing.Cherries => (4, 1), GoodsThing.Nuts => (5, 1), GoodsThing.Roots => (6, 1), GoodsThing.Cabbage => (7, 1),
        GoodsThing.Onions => (0, 2), GoodsThing.Carrots => (1, 2), GoodsThing.Turnips => (2, 2), GoodsThing.Beans => (3, 2),
        GoodsThing.Eggs => (4, 2), GoodsThing.Cheese => (5, 2), GoodsThing.Honey => (6, 2), GoodsThing.Milk => (7, 2),
        GoodsThing.Fish => (0, 3), GoodsThing.SmokedFish => (1, 3), GoodsThing.Meat => (2, 3), GoodsThing.Venison => (3, 3),
        GoodsThing.Boar => (4, 3), GoodsThing.Pork => (5, 3), GoodsThing.Chicken => (6, 3), GoodsThing.SmokedMeat => (7, 3),
        GoodsThing.Rabbit => (0, 4), GoodsThing.Wildfowl => (1, 4), GoodsThing.Leather => (2, 4), GoodsThing.Wool => (3, 4),
        GoodsThing.Clothing => (4, 4), GoodsThing.WoolCoat => (5, 4), GoodsThing.StoneTools => (6, 4), GoodsThing.IronTools => (7, 4),
        GoodsThing.Wheat => (3, 5), GoodsThing.Barley => (4, 5), GoodsThing.Rye => (5, 5), GoodsThing.Herbs => (6, 5), GoodsThing.Remedy => (7, 5),
        GoodsThing.Ale => (0, 6), GoodsThing.Cider => (1, 6), GoodsThing.Perry => (2, 6), GoodsThing.Mead => (3, 6),
        GoodsThing.PaleStone => (0, 7), GoodsThing.CutStone => (1, 7), GoodsThing.Ore => (2, 7), GoodsThing.Clay => (3, 7),
        GoodsThing.Bricks => (4, 7), GoodsThing.RoofTiles => (5, 7), GoodsThing.Slate => (6, 7), _ => (7, 7),
    };

    /// <summary>What lies in a round basket (Joe's pick 1), or null.</summary>
    internal static GoodsThing? InABasket(Goods goods) => goods switch
    {
        Goods.Produce => GoodsThing.Produce, Goods.Bread => GoodsThing.Bread, Goods.Apples => GoodsThing.Apples, Goods.Pears => GoodsThing.Pears,
        Goods.Cherries => GoodsThing.Cherries, Goods.Nuts => GoodsThing.Nuts, Goods.Roots => GoodsThing.Roots, Goods.Cabbage => GoodsThing.Cabbage,
        Goods.Onions => GoodsThing.Onions, Goods.Carrots => GoodsThing.Carrots, Goods.Turnips => GoodsThing.Turnips, Goods.Beans => GoodsThing.Beans,
        Goods.Eggs => GoodsThing.Eggs,
        _ => null,
    };

    /// <summary>What lies on a white cloth (his pick 2), or null.</summary>
    internal static GoodsThing? OnACloth(Goods goods) => goods switch
    {
        Goods.Fish => GoodsThing.Fish, Goods.SmokedFish => GoodsThing.SmokedFish, Goods.Meat => GoodsThing.Meat, Goods.Venison => GoodsThing.Venison,
        Goods.Boar => GoodsThing.Boar, Goods.Pork => GoodsThing.Pork, Goods.Chicken => GoodsThing.Chicken, Goods.SmokedMeat => GoodsThing.SmokedMeat,
        Goods.Rabbit => GoodsThing.Rabbit, Goods.Wildfowl => GoodsThing.Wildfowl,
        _ => null,
    };

    /// <summary>What lies as itself (his picks 3, 4 and 5): its painting, half its cell's side in tiles, and how far apart two lie; or null.</summary>
    internal static (GoodsThing Thing, float Half, float Pitch)? LyingAsItself(Goods goods) => goods switch
    {
        Goods.Wheat => (GoodsThing.Wheat, 0.095f, 0.17f), Goods.Barley => (GoodsThing.Barley, 0.095f, 0.17f), Goods.Rye => (GoodsThing.Rye, 0.095f, 0.17f),
        Goods.Ale => (GoodsThing.Ale, 0.095f, 0.165f), Goods.Cider => (GoodsThing.Cider, 0.095f, 0.165f),
        Goods.Perry => (GoodsThing.Perry, 0.095f, 0.165f), Goods.Mead => (GoodsThing.Mead, 0.095f, 0.165f),
        Goods.Cheese => (GoodsThing.Cheese, 0.085f, 0.16f), Goods.Honey => (GoodsThing.Honey, 0.08f, 0.135f), Goods.Milk => (GoodsThing.Milk, 0.085f, 0.155f),
        Goods.Herbs => (GoodsThing.Herbs, 0.095f, 0.165f), Goods.Remedy => (GoodsThing.Remedy, 0.075f, 0.12f),
        Goods.Leather => (GoodsThing.Leather, 0.094f, 0.17f), Goods.Wool => (GoodsThing.Wool, 0.095f, 0.17f),
        Goods.Clothing => (GoodsThing.Clothing, 0.095f, 0.16f), Goods.WoolCoat => (GoodsThing.WoolCoat, 0.095f, 0.16f),
        Goods.CutStone => (GoodsThing.CutStone, 0.085f, 0.14f), Goods.Clay => (GoodsThing.Clay, 0.09f, 0.155f), Goods.Bricks => (GoodsThing.Bricks, 0.09f, 0.155f),
        Goods.RoofTiles => (GoodsThing.RoofTiles, 0.09f, 0.155f), Goods.Slate => (GoodsThing.Slate, 0.09f, 0.155f),
        _ => null,
    };

    /// <summary>One cell of the sheet about <paramref name="at"/>, <paramref name="half"/> half its side in tiles (<paramref name="halfShort"/> across, where it is not square).</summary>
    private static void GoodsQuad(YardKit k, string part, GoodsThing thing, Vector2 at, float half, float turn = 0f, float? halfShort = null)
    {
        (int column, int row) = GoodsCellOf(thing);
        const float cell = 1f / GoodsCells;
        const float shown = 1f - (2f * GoodsCellInset);
        var uv = new Rect2((column + GoodsCellInset) * cell, (row + GoodsCellInset) * cell, shown * cell, shown * cell);
        PaintedQuad(k, part, RoofMaterial.GoodsThings, uv, at, half * shown, (halfShort ?? half) * shown, turn, Colors.White);
    }

    /// <summary>The soft shade a good stands in.</summary>
    private static void GoodsShade(YardKit k, Vector2 at, float r) => k.Shade("goods shadow", Oval(at, r, r, 0f, 12), 0.22f);

    /// <summary>A round basket heaped with <paramref name="crop"/>, turned a little by its seed; <paramref name="scale"/> 1 is a basket on the ground.</summary>
    private static void BasketOf(YardKit k, string part, GoodsThing crop, Vector2 at, float scale, int seed)
    {
        GoodsShade(k, at, 0.085f * scale);
        GoodsQuad(k, "basket", GoodsThing.Basket, at, 0.094f * scale);
        GoodsQuad(k, part, crop, at, 0.103f * scale, (Hash01(seed, 5, 7) - 0.5f) * 1.2f);
    }
}
