using Godot;

namespace Kith.Game;

/// <summary>A thing painted on the second workshops' sheet (A652, A653; <c>awaiting-paint.md §10</c>).</summary>
internal enum TradeThing
{
    CheesePress,
    CheeseBoard,
    CheesesOnTheBoard,
    Churn,
    MilkPail,
    UpturnedPail,
    SmokeRack,
    FishRack,
    MeatRack,
    SawPit,
    SawPitAtWork,
    Planks,
    FullPlanks,
    Banker,
    StoneOnTheBanker,
    SlateOnTheBanker,
    Blocks,
    FullBlocks,
    SlateRack,
    FullSlateRack,
    ClayCut,
    ClayCutAtWork,
    CutClay,
    Kiln,
    LitKiln,
    GreenBrick,
    Bricks,
    FullBricks,
    Tiles,
    FullTiles,
    Ladder,

    // The fruit, by which an orchard grows (`OrchardYardOf`).
    Apples,
    Pears,
    Cherries,
    HoneyCrock,
    Tuft,
}

/// <remarks>
/// ⭐⭐ WHAT STANDS IN THE RARER WORKSHOPS' YARDS, PAINTED, THE OTHER EIGHT (A653; Joe's <i>"A for all"</i> to the mocks of A652;
/// <c>awaiting-paint.md §10</c>): the creamery's press, cheeses, churn and pails; the smokehouse's rack; the sawpit; the mason's bench,
/// blocks and slates; the clay pit; the kiln, its bricks and its roof tiles; the orchard's ladder and fruit; the apiary's crocks and the
/// grass up through a worn one's ground. Each is laid as one textured quad in its building's frame, once, never a frame. What a yard shows
/// only at work is painted at work: a second painting of the same thing, laid in its place.
/// </remarks>
public partial class VillageMap
{
    internal const string TradeThingsAt = "res://textures/buildings/trade_things.png";

    /// <summary>The second workshops' sheet, its side in pixels.</summary>
    internal const float TradeSheet = 1024f;

    /// <summary>Each thing's box on the sheet, in its pixels: none touches the sheet's edge or another, so neither shows beside it.</summary>
    internal static Rect2 TradeThingBox(TradeThing thing) => thing switch
    {
        TradeThing.CheesePress => new Rect2(724, 593, 118, 114),
        TradeThing.CheeseBoard => new Rect2(294, 846, 250, 77),
        TradeThing.CheesesOnTheBoard => new Rect2(294, 931, 248, 77),
        TradeThing.Churn => new Rect2(719, 778, 75, 73),
        TradeThing.MilkPail => new Rect2(802, 715, 67, 65),
        TradeThing.UpturnedPail => new Rect2(802, 788, 67, 65),
        TradeThing.SmokeRack => new Rect2(8, 364, 402, 129),
        TradeThing.FishRack => new Rect2(418, 364, 402, 129),
        TradeThing.MeatRack => new Rect2(8, 501, 402, 129),
        TradeThing.SawPit => new Rect2(8, 8, 387, 165),
        TradeThing.SawPitAtWork => new Rect2(403, 8, 387, 165),
        TradeThing.Planks => new Rect2(702, 181, 278, 132),
        TradeThing.FullPlanks => new Rect2(8, 846, 278, 132),
        TradeThing.Banker => new Rect2(552, 908, 130, 106),
        TradeThing.StoneOnTheBanker => new Rect2(828, 321, 186, 158),
        TradeThing.SlateOnTheBanker => new Rect2(798, 8, 180, 160),
        TradeThing.Blocks => new Rect2(462, 696, 159, 98),
        TradeThing.FullBlocks => new Rect2(552, 802, 159, 98),
        TradeThing.SlateRack => new Rect2(552, 590, 164, 98),
        TradeThing.FullSlateRack => new Rect2(849, 487, 166, 98),
        TradeThing.ClayCut => new Rect2(364, 181, 330, 175),
        TradeThing.ClayCutAtWork => new Rect2(8, 181, 348, 175),
        TradeThing.CutClay => new Rect2(877, 847, 59, 45),
        TradeThing.Kiln => new Rect2(8, 638, 219, 200),
        TradeThing.LitKiln => new Rect2(235, 638, 219, 200),
        TradeThing.GreenBrick => new Rect2(754, 715, 36, 47),
        TradeThing.Bricks => new Rect2(462, 590, 82, 80),
        TradeThing.FullBricks => new Rect2(850, 593, 116, 114),
        TradeThing.Tiles => new Rect2(629, 715, 117, 55),
        TradeThing.FullTiles => new Rect2(690, 908, 117, 105),
        TradeThing.Ladder => new Rect2(418, 501, 423, 81),
        TradeThing.Apples => new Rect2(949, 715, 66, 58),
        TradeThing.Pears => new Rect2(949, 781, 66, 58),
        TradeThing.Cherries => new Rect2(877, 785, 60, 54),
        TradeThing.HoneyCrock => new Rect2(877, 715, 64, 62),
        _ => new Rect2(719, 859, 75, 39),
    };

    /// <summary>One of these workshops' things about <paramref name="at"/>, <paramref name="perTile"/> of the sheet's pixels to a tile, or <paramref name="perShort"/> across it.</summary>
    private static void TradeQuad(YardKit k, string part, TradeThing thing, Vector2 at, float turn, float perTile, float perShort = 0f)
    {
        Rect2 box = TradeThingBox(thing);
        PaintedQuad(k, part, RoofMaterial.TradeThings, new Rect2(box.Position / TradeSheet, box.Size / TradeSheet), at,
            box.Size.X / 2f / perTile, box.Size.Y / 2f / (perShort > 0f ? perShort : perTile), turn, Colors.White);
    }

    // ------------------------------------------------------------------ the creamery

    /// <summary>
    /// ⭐ The creamery's yard (`kitchen-art.md §2.1`), in the bakery's layout: the press under its round stone and the cheese board always; while it
    /// works (a batch keeps no stock, its things show while working), new wheels on the board, the plunger churn and two pails of milk.
    /// Idle, one pail stands scrubbed and upturned.
    /// </summary>
    private static void CreameryYard(YardKit k, YardLayout l, YardState s, int seed)
    {
        float across = l.Turn + (Mathf.Pi / 2f);
        YardGround(k, l.YardAt, l.YardLong, l.YardShort, l.Turn, seed, new Color("#c2b9a2"));
        Vector2 press = l.P(0f, -0.66f), board = l.P(0f, 0.02f);
        k.Shade("cheese press shadow", Box(press, 0.19f, 0.19f, l.Turn), 0.4f);
        TradeQuad(k, "cheese press", TradeThing.CheesePress, press, l.Turn, 545f);
        k.Shade("cheese board shadow", Box(board, 0.46f, 0.11f, across), 0.3f);
        TradeQuad(k, s.Working ? "cheeses" : "cheese board", s.Working ? TradeThing.CheesesOnTheBoard : TradeThing.CheeseBoard, board, across, 510f);
        void Tub(string part, TradeThing thing, float along, float down, float r, float perTile)
        {
            k.Shade(part + " shadow", Oval(l.P(along, down), r, r, 0f, 14), 0.5f);
            TradeQuad(k, part, thing, l.P(along, down), 0f, perTile);
        }

        if (s.Working)
        {
            Tub("churn", TradeThing.Churn, -0.34f, 0.64f, 0.062f, 515f);
            Tub("milk pail", TradeThing.MilkPail, 0.42f, 0.58f, 0.05f, 540f);
            Tub("milk pail", TradeThing.MilkPail, 0.3f, 0.82f, 0.047f, 575f);
        }
        else
        {
            Tub("upturned pail", TradeThing.UpturnedPail, 0.2f, 0.64f, 0.05f, 540f);
        }
    }

    // ------------------------------------------------------------------ the smokehouse

    /// <summary>
    /// ⭐ The smokehouse's yard (`kitchen-art.md §2.2`), in the bakery's layout: the rack of three poles always; while it smokes, split fish or
    /// sides of bacon hung on it, by its card's pick, and more of the wood for its fire.
    /// </summary>
    private static void SmokehouseYard(YardKit k, YardLayout l, YardState s, int seed)
    {
        float across = l.Turn + (Mathf.Pi / 2f);
        YardGround(k, l.YardAt, l.YardLong, l.YardShort, l.Turn, seed, new Color("#9e8f78"));
        (string part, TradeThing thing) = (s.Working ? s.Stock2 : (byte)0) switch
        {
            RackFish => ("smoke rack of fish", TradeThing.FishRack),
            RackMeat => ("smoke rack of meat", TradeThing.MeatRack),
            _ => ("smoke rack", TradeThing.SmokeRack),
        };
        Vector2 rack = l.P(0f, -0.24f);
        k.Shade("smoke rack shadow", Box(rack, 0.72f, 0.2f, across), 0.3f);
        TradeQuad(k, part, thing, rack, across, 540f);
        Firewood(k, "smokehouse wood", l.P(0f, 0.74f), across, 0.24f, s.Working ? 4 : 1);
    }

    // ------------------------------------------------------------------ the sawpit

    /// <summary>
    /// ⭐ The sawpit's yard (`materials-art.md §2.1`): the pit across it, a log over it on two bearers; while it saws, the long saw down through
    /// the log, a plank coming off beside it and sawdust below. The planks stacked by the side, more at work, and a log or two waiting.
    /// </summary>
    private static void SawpitYard(YardKit k, YardLayout l, YardState s, int seed)
    {
        float across = l.Turn + (Mathf.Pi / 2f);
        YardGround(k, l.YardAt, l.YardLong, l.YardShort, l.Turn, seed, new Color("#c9b08a"));
        TradeQuad(k, s.Working ? "saw pit at work" : "saw pit", s.Working ? TradeThing.SawPitAtWork : TradeThing.SawPit, l.P(-0.08f, -0.06f), across, 520f);
        Vector2 stack = l.P(0.64f, 0.05f);
        k.Shade("sawn stack shadow", Box(stack, 0.52f, 0.2f, across), s.Working ? 0.6f : 0.4f);
        TradeQuad(k, s.Working ? "full sawn stack" : "sawn stack", s.Working ? TradeThing.FullPlanks : TradeThing.Planks, stack, across, 525f);
        Log(k, "waiting log", l.P(-0.72f, 0.12f), across, 0.5f, 0.05f);
        if (s.Working)
        {
            Log(k, "waiting log", l.P(-0.72f, -0.18f), across + 0.08f, 0.46f, 0.048f);
        }
    }

    // ------------------------------------------------------------------ the mason

    /// <summary>
    /// ⭐ The mason's yard (`materials-art.md §2.2`): the banker — a squared stone bench — with a block on it, rough stone waiting, the dressed
    /// blocks stacked and the slates on edge in their rack, the one it is making the fuller. At work, the block tooled or a slab split
    /// into slates, the mallet and the chisel by it and the chips about.
    /// </summary>
    private static void MasonsYardYard(YardKit k, YardLayout l, YardState s, int seed)
    {
        float t = l.Turn;
        bool slate = s.Working && s.Stock2 == MakingSecond, stone = s.Working && !slate;
        YardGround(k, l.YardAt, l.YardLong, l.YardShort, t, seed, new Color("#d3cbb8"));
        Vector2 banker = l.P(-0.14f, -0.2f), blocks = l.P(0.52f, -0.35f), rack = l.P(0.4f, 0.5f);
        k.Shade("banker shadow", Box(banker, 0.22f, 0.18f, t), 0.5f);
        TradeQuad(k, slate ? "banker with slate" : stone ? "banker with stone" : "banker", slate ? TradeThing.SlateOnTheBanker : stone ? TradeThing.StoneOnTheBanker : TradeThing.Banker, banker, t, 525f);
        Stones(k, "rough stone", l.P(-0.72f, 0.4f), 4, seed + 1, 0.09f, YardStone, 0.08f);
        k.Shade("dressed blocks shadow", Box(blocks, 0.29f, 0.17f, t), 0.45f);
        TradeQuad(k, stone ? "full dressed blocks" : "dressed blocks", stone ? TradeThing.FullBlocks : TradeThing.Blocks, blocks, t, 525f);
        k.Shade("slate rack shadow", Box(rack, 0.28f, 0.15f, t), 0.4f);
        TradeQuad(k, slate ? "full slate rack" : "slate rack", slate ? TradeThing.FullSlateRack : TradeThing.SlateRack, rack, t, 550f);
    }

    // ------------------------------------------------------------------ the clay pit

    /// <summary>
    /// ⭐ The clay pit (`materials-art.md §2.3`): the wet cut, dug down in steps, water in its floor; while it digs, a plank down into it, the
    /// spade in the clay and the cut blocks laid out beside it, wet. Idle, the water stands wider and the ground beside it is bare.
    /// </summary>
    private static void ClayPitYard(YardKit k, YardLayout l, YardState s, int seed)
    {
        float t = l.Turn;
        YardGround(k, l.YardAt, l.YardLong, l.YardShort, t, seed, new Color("#a8916f"));
        TradeQuad(k, s.Working ? "clay cut at work" : "clay cut", s.Working ? TradeThing.ClayCutAtWork : TradeThing.ClayCut, l.P(0f, -0.16f), t + (Mathf.Pi / 2f), 500f);
        for (int i = 0; s.Working && i < 4; i++)
        {
            Vector2 block = l.P(-0.42f + ((i % 2) * 0.5f), 0.6f + ((i / 2) * 0.2f));
            float askew = t + (Hash01(seed, i, 71) * 0.25f);
            k.Shade("cut clay shadow", Box(block, 0.085f, 0.065f, askew), 0.3f);
            TradeQuad(k, "cut clay", TradeThing.CutClay, block, askew, 565f);
        }
    }

    // ------------------------------------------------------------------ the kiln

    /// <summary>The kiln's vent in its crown — a flue, as a chimney's mouth is (A139's smoke rises from it).</summary>
    internal const string KilnVent = "kiln vent";

    /// <summary>
    /// ⭐ The kiln's yard (`materials-art.md §2.4`): the kiln, a round brick dome, its mouth glowing while it fires and the vent in its crown
    /// (<see cref="KilnVent"/>, where the smoke rises); green bricks set out to dry; what it has fired stacked, bricks or roof tiles by what it is
    /// making now, more at work; and the wood for its fire while it fires.
    /// </summary>
    private static void KilnYard(YardKit k, YardLayout l, YardState s, int seed)
    {
        float t = l.Turn, r = Mathf.Min(l.YardLong, l.YardShort) * 0.8f;
        YardGround(k, l.YardAt, l.YardLong, l.YardShort, t, seed, new Color("#b59a78"));
        Vector2 at = l.P(0f, -0.42f), stack = l.P(-0.45f, 0.78f);
        k.Shade("kiln shadow", Oval(at, r, r, 0f, 20), 0.8f);
        TradeQuad(k, s.Working ? "lit kiln" : "kiln", s.Working ? TradeThing.LitKiln : TradeThing.Kiln, at, t, 100f / r);
        k.Pieces.Add(new RoofPiece(RoofPieceKind.Fill, KilnVent, k.On(Oval(at, r * 0.1f, r * 0.1f, 0f, 10)), ChimneyFlue));
        for (int i = 0; i < 8; i++)
        {
            TradeQuad(k, "green brick", TradeThing.GreenBrick, l.P(-0.6f + ((i % 4) * 0.4f), 0.2f + ((i / 4) * 0.18f)), t, 500f);
        }

        bool tiles = s.Stock2 == MakingSecond;
        k.Shade("fired stack shadow", Box(stack, 0.17f, 0.17f, t), 0.4f);
        TradeQuad(k, (s.Working ? "full " : string.Empty) + (tiles ? "tile stack" : "brick stack"),
            tiles ? (s.Working ? TradeThing.FullTiles : TradeThing.Tiles) : s.Working ? TradeThing.FullBricks : TradeThing.Bricks, stack, t, 540f);
        if (s.Working)
        {
            Firewood(k, "kiln wood", l.P(0.5f, 0.78f), t + (Mathf.Pi / 2f), 0.24f, 3);
        }
    }

    // ------------------------------------------------------------------ the orchard

    /// <summary>The orchard's yard: the picking ladder laid along it, the crates, the fruit in them and in baskets while the shed holds any.</summary>
    private static void OrchardYard(YardKit k, YardLayout l, YardState s, int seed)
    {
        float t = l.Turn;
        YardGround(k, l.YardAt, l.YardLong, l.YardShort, t, seed);
        TradeQuad(k, "ladder", TradeThing.Ladder, l.P(-0.05f, -0.62f), t, 400f / (l.YardLong * 1.6f), 500f);
        TradeThing fruit = s.Stock2 switch { 1 => TradeThing.Pears, 2 => TradeThing.Cherries, _ => TradeThing.Apples };
        for (int i = 0; i < 2 + Math.Min(2, (int)s.Stock); i++)
        {
            Vector2 at = l.P(-0.55f + (i * 0.34f), 0.35f);
            Crate(k, "crate", at, t + ((Hash01(seed, i, 501) - 0.5f) * 0.2f), 0.15f);
            if (i < s.Stock)
            {
                TradeQuad(k, "fruit", fruit, at, i * 1.3f, 625f);
            }
        }

        for (int i = 0; i < Math.Min(3, (int)s.Stock); i++)
        {
            Vector2 at = l.P(0.58f - (i * 0.34f), -0.14f);
            Basket(k, at);
            TradeQuad(k, "fruit", fruit, at, i * 2.1f, 575f);
        }
    }

    // ------------------------------------------------------------------ the apiary

    /// <summary>A crock of honey from above, a cloth tied over it, <paramref name="r"/> to its side.</summary>
    private static void HoneyCrock(YardKit k, Vector2 at, float r)
    {
        k.Shade("crock shadow", Oval(at, r, r, 0f, 12), 0.35f);
        TradeQuad(k, "honey crock", TradeThing.HoneyCrock, at, 0f, 26f / r);
    }

    /// <summary>A tuft of grass come up through the trodden ground of a worn apiary, its foot at <paramref name="at"/>.</summary>
    private static void GrassTuft(YardKit k, Vector2 at) => TradeQuad(k, "grass", TradeThing.Tuft, at, 0f, 850f);
}
