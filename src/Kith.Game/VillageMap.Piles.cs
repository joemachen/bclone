using Kith.Sim.World;
using Godot;

namespace Kith.Game;

/// <remarks>
/// ⭐⭐ STOCK PILES (A159, `specs/stock-piles.md`; Joe's play note (d): <i>"stockpiles show piles of each good they hold (the
/// bars stay on other buildings for now), and goods on the ground show as piles, not the coloured block"</i>, then <i>"A,
/// all as recommended"</i>). With the watercolour on, a stockpile's goods are piles in bays over its yard, and a heap on the
/// ground is its good's pile on worn earth — each good painted as itself (§12, A631), six sizes by amount (§5).
/// ⛔ Nothing is drawn that the sim does not hold (`building-yards.md §2`). Tick off, the bars and the chips as before.
/// </remarks>
public partial class VillageMap
{
    /// <summary>An amount as a pile's size (§5): 0 none; 1–9, 10–29, 30–69, 70–149, 150–399, 400 + → 1–6.</summary>
    internal static byte PileLevel(int amount) => amount switch
    {
        <= 0 => 0,
        < 10 => 1,
        < 30 => 2,
        < 70 => 3,
        < 150 => 4,
        < 400 => 5,
        _ => 6,
    };

    /// <summary>
    /// A store's held goods as their sizes, in catalogue order — <c>"id.size,…"</c>, or null when it holds nothing. In the
    /// stockpile's <see cref="YardState"/>, so it is laid again only when a good arrives, runs out or changes size (§5).
    /// A string rather than packed bits, so a good a mod adds past any fixed width still has its pile.
    /// </summary>
    internal static string? PileSizesOf(Stockpile store, int goodsCount)
    {
        System.Text.StringBuilder? sizes = null;
        for (int id = 0; id < goodsCount; id++)
        {
            byte level = PileLevel(store[(Goods)id]);
            if (level > 0)
            {
                sizes ??= new System.Text.StringBuilder();
                if (sizes.Length > 0)
                {
                    sizes.Append(',');
                }

                sizes.Append(id).Append('.').Append(level);
            }
        }

        return sizes?.ToString();
    }

    /// <summary>The goods and sizes <see cref="PileSizesOf"/> wrote, in its order.</summary>
    internal static List<(Goods Goods, byte Level)> PileSizesRead(string? sizes)
    {
        var held = new List<(Goods, byte)>();
        if (string.IsNullOrEmpty(sizes))
        {
            return held;
        }

        foreach (string one in sizes.Split(','))
        {
            int dot = one.IndexOf('.');
            held.Add(((Goods)int.Parse(one[..dot], System.Globalization.CultureInfo.InvariantCulture), byte.Parse(one[(dot + 1)..], System.Globalization.CultureInfo.InvariantCulture)));
        }

        return held;
    }

    /// <summary>The most goods a stockpile draws (§6): a 3 × 3 of bays; the card lists the rest.</summary>
    internal const int MostBays = 9;

    /// <summary>
    /// ⭐ The stockpile's bays over its yard (§6), in its frame: one good the whole yard; two or three side by side in strips;
    /// four a 2 × 2; five or six 3 × 2; seven to nine 3 × 3. Each is (centre, half width, half depth). Pure — the probe asks it.
    /// </summary>
    internal static List<(Vector2 At, float Hx, float Hy)> PileBays(int goods, float hw, float hd)
    {
        var bays = new List<(Vector2, float, float)>();
        int n = Mathf.Min(goods, MostBays);
        if (n <= 0)
        {
            return bays;
        }

        int columns = n switch { <= 3 => n, 4 => 2, _ => 3 };
        int rows = (n + columns - 1) / columns;
        float bw = hw * 2f * 0.9f / columns;
        float bh = hd * 2f * 0.9f / rows;
        for (int i = 0; i < n; i++)
        {
            int c = i % columns;
            int r = i / columns;
            bays.Add((new Vector2((-hw * 0.9f) + (bw * (c + 0.5f)), (-hd * 0.9f) + (bh * (r + 0.5f))), bw / 2f, bh / 2f));
        }

        return bays;
    }

    /// <summary>The stockpile's goods in their bays (§6), laid square to its posts.</summary>
    private static void PilesOnTheYard(YardKit k, float hw, float hd, string? sizes, int seed)
    {
        List<(Goods Goods, byte Level)> held = PileSizesRead(sizes);
        List<(Vector2 At, float Hx, float Hy)> bays = PileBays(held.Count, hw, hd);
        for (int i = 0; i < bays.Count; i++)
        {
            PileOf(k, held[i].Goods, held[i].Level, bays[i].At, bays[i].Hx, bays[i].Hy, seed + (i * 101), tidy: true);
        }
    }

    /// <summary>
    /// ⭐ One good's pile in a bay (half-sizes in tiles), its size 1–6 (§5, §12): each good painted as itself, laid along the
    /// bay's long side; tumbled a little when <paramref name="tidy"/> is false (a heap set down, §7). A good no painter names
    /// is sacks in its colour, so a new good needs no art to appear.
    /// </summary>
    private static void PileOf(YardKit k, Goods goods, int level, Vector2 at, float hx, float hy, int seed, bool tidy)
    {
        float grow = level / 6f;
        float turn = tidy ? 0f : (Hash01(seed, 1, 301) - 0.5f) * 0.8f;

        // Laid along the bay's long side: the long half is hx from here on.
        bool deep = hy > hx * 1.15f;
        if (deep)
        {
            turn += Mathf.Pi / 2f;
            (hx, hy) = (hy, hx);
        }

        float h = Mathf.Min(hx, hy);
        float small = Mathf.Min(1f, h / 0.09f); // a counter's or the cart's bay is shallower than a basket
        int count = PileCount(level);
        string part = goods.ToString();
        if (InABasket(goods) is GoodsThing crop)
        {
            Grid(at, hx, hy, deep, count, 0.17f, seed, (p, s) => BasketOf(k, part, crop, p, small, s));
            return;
        }

        if (OnACloth(goods) is GoodsThing flesh)
        {
            bool longOnes = goods is Goods.Fish or Goods.SmokedFish or Goods.Rabbit or Goods.Wildfowl;
            Grid(at, hx, hy, deep, count, goods == Goods.Fish ? 0.19f : 0.17f, seed, (p, s) =>
            {
                GoodsShade(k, p, 0.08f * small);
                GoodsQuad(k, "white cloth", GoodsThing.WhiteCloth, p, 0.093f * small, turn);
                GoodsQuad(k, part, flesh, p, (longOnes ? 0.082f : 0.074f) * small, turn);
            });
            return;
        }

        if (LyingAsItself(goods) is (GoodsThing thing, float half, float pitch))
        {
            float fit = Mathf.Min(1f, h / (half * 0.9f));
            Grid(at, hx, hy, deep, count, pitch, seed, (p, s) =>
            {
                GoodsShade(k, p, half * 0.8f * fit);
                GoodsQuad(k, part, thing, p, half * fit, turn);
            });
            return;
        }

        switch (goods)
        {
            case Goods.Logs:
            {
                // A stack: a bottom row and a row on it, the ends showing.
                float r = Mathf.Clamp(hy * 0.95f / 5f, 0.03f, 0.07f);
                float length = Mathf.Min(hx * 1.85f, 0.66f) * (0.7f + (0.3f * grow));
                int bottom = (count + 1) / 2;
                int top = count - bottom;
                r = Mathf.Min(r, hy / (1.025f * bottom)); // thinner in a counter's or the cart's bay, so the stack stays in it
                k.Shade("logs shadow", Box(at, length, bottom * 2.05f * r, turn));
                for (int i = 0; i < bottom; i++)
                {
                    Log(k, "logs", Tn(at, 0, (i - ((bottom - 1) / 2f)) * 2.05f * r, turn), turn, length, r);
                }

                for (int i = 0; i < top; i++)
                {
                    Log(k, "logs", Tn(at, 0.02f, (i - ((top - 1) / 2f)) * 2.05f * r, turn), turn, length * 0.92f, r * 0.95f);
                }

                break;
            }

            case Goods.Firewood:
            {
                // A counter's or the cart's bay is shallower than a row: one row as deep as the bay, longer with the size (A631).
                if (hy < 0.1f)
                {
                    float shortLength = Mathf.Min(hx * 1.95f, 0.66f) * (0.55f + (0.45f * grow));
                    k.Shade("firewood shadow", Box(at, shortLength, hy * 1.9f, turn));
                    Firewood(k, "firewood", at, turn, shortLength, 4, Mathf.Min(0.18f, hy * 1.9f));
                    break;
                }

                // Split wood stacked in rows — a cord: longer, then deeper, with the size.
                int rowsOf = level <= 1 ? 1 : level <= 3 ? 2 : level <= 4 ? 3 : 4;
                float rowLength = Mathf.Min(hx * 1.85f, 0.66f) * Mathf.Min(1f, (level + 2) / 5f);
                float depth = Mathf.Min(0.16f, hy * 1.85f / 4f);
                k.Shade("firewood shadow", Box(at, rowLength, depth * rowsOf, turn));
                for (int r = 0; r < rowsOf; r++)
                {
                    Firewood(k, "firewood", Tn(at, 0, (r - ((rowsOf - 1) / 2f)) * depth, turn), turn, rowLength, 4, Mathf.Min(0.18f, (hy * 1.9f) - ((rowsOf - 1) * depth)));
                }

                break;
            }

            case Goods.Stone or Goods.Iron:
            {
                // A mound: the stones packed as wide as the size, the outer ones first so the middle sits on top; two stones by turns, or ore.
                float tight = h < 0.1f ? 0.8f : 1f; // in a counter's or the cart's bay
                float sx = hx * (0.3f + (0.55f * grow)) * tight;
                float sy = hy * (0.3f + (0.5f * grow)) * tight;
                k.Shade("mound shadow", Oval(at, sx * 1.15f, sy * 1.15f, turn, 16), 0.3f);
                int stones = 3 + (count * 2);
                for (int i = stones - 1; i >= 0; i--)
                {
                    float a = (i * 2.4f) + Hash01(seed, i, 51);
                    float d = Mathf.Sqrt((i + 0.5f) / stones);
                    float s = Mathf.Clamp(h * 0.42f, 0.05f, 0.085f) * (0.8f + (0.4f * Hash01(seed, i, 53)));
                    GoodsThing stone = goods == Goods.Iron ? GoodsThing.Ore : i % 3 == 1 ? GoodsThing.DarkStone : GoodsThing.PaleStone;
                    GoodsQuad(k, part, stone, Tn(at, Mathf.Cos(a) * d * sx, Mathf.Sin(a) * d * sy, turn), s, (Hash01(seed, i, 54) - 0.5f) * 1.2f);
                }

                break;
            }

            // Planks stacked flat, longer and deeper with the size (the yard things' own).
            case Goods.Planks:
                Planks(k, at, turn, Mathf.Min(hx * 1.85f, 0.6f) * (0.7f + (0.3f * grow)), Mathf.Min(0.035f * (2 + Mathf.Min(count, 6)), hy * 1.8f));
                break;

            case Goods.Hay:
            {
                float r = h * (0.4f + (0.55f * grow));
                k.Shade("hay shadow", Oval(at, r, r, 0f, 16), 0.5f);
                GoodsQuad(k, part, GoodsThing.Hay, at, r * 1.12f);
                break;
            }

            // The tools in an open crate, their handles across it: stone heads, or iron.
            case Goods.Tools or Goods.IronTools:
                Grid(at, hx, hy, deep, count, 0.19f, seed, (p, s) =>
                {
                    GoodsShade(k, p, 0.08f * small);
                    GoodsQuad(k, "tool crate", GoodsThing.ToolCrate, p, 0.1f * small, turn);
                    GoodsQuad(k, part, goods == Goods.Tools ? GoodsThing.StoneTools : GoodsThing.IronTools, p, 0.093f * small, turn);
                });
                break;

            case Goods.Handcart:
                // The carts themselves, two at most, and one where two do not fit.
                int carts = hy < 0.2f ? 1 : Mathf.Min(count, 2);
                for (int i = 0; i < carts; i++)
                {
                    Handcart(k, "cart", Tn(at, 0, (i - 0.5f) * 0.25f * (carts > 1 ? 1 : 0), turn), turn, Mathf.Min(1f, hx * 2.2f));
                }

                break;

            // Flour, and any good a mod adds: tied sacks in its colour.
            default:
                Color own = Washed(GoodsPalette.ColourOf(goods));
                Grid(at, hx, hy, deep, count, 0.16f, seed, (p, s) => Sack(k, part, p, turn + ((Hash01(s, 2, 302) - 0.5f) * 0.6f), own, small));
                break;
        }
    }

    /// <summary>How many things a pile of a size is (§5): 1, 2, 3, 5, 7, 9.</summary>
    internal static int PileCount(int level) => level switch { <= 0 => 0, 1 => 1, 2 => 2, 3 => 3, 4 => 5, 5 => 7, _ => 9 };

    /// <summary>Up to <paramref name="count"/> things set out in a little grid inside a bay, centred.</summary>
    private static void Grid(Vector2 at, float hx, float hy, bool deep, int count, float pitch, int seed, Action<Vector2, int> thing)
    {
        int across = Mathf.Max(1, Mathf.FloorToInt(hx * 2f / pitch));
        int down = Mathf.Max(1, Mathf.FloorToInt(hy * 2f / pitch));
        int n = Mathf.Min(count, across * down);
        int cols = Mathf.Min(across, Mathf.CeilToInt(Mathf.Sqrt(n)));
        int rows = (n + cols - 1) / cols;
        float s = Mathf.Min(1f, Mathf.Min(hx * 2f / (cols * pitch), hy * 2f / (rows * pitch)));
        for (int i = 0; i < n; i++)
        {
            float along = ((i % cols) - ((cols - 1) / 2f)) * pitch * s, over = ((i / cols) - ((rows - 1) / 2f)) * pitch * s;
            Vector2 p = at + (deep ? new Vector2(over, along) : new Vector2(along, over)); // a bay deeper than wide: its rows run down it (A631)
            p += new Vector2((Hash01(seed, i, 303) - 0.5f) * 0.02f, (Hash01(seed, i, 304) - 0.5f) * 0.02f);
            thing(p, seed + i);
        }
    }

    // ------------------------------------------------------------------ goods on the ground (§7)

    /// <summary>A ground heap's drawn width in tiles at a size (§7): about a third of a tile at the first, two thirds at the sixth.</summary>
    internal static float HeapWidthOf(int level) => 2.1f * (0.12f + (0.035f * level));

    /// <summary>Narrower than this on screen a heap is today's chip (§7): a pile of a few pixels is a smear.</summary>
    private const float SmallestPilePixels = 7f;

    /// <summary>A ground heap's pieces, centred on <paramref name="centre"/> — pure, so the probe reads what the draw lays.</summary>
    internal static List<RoofPiece> HeapDrawing(Goods goods, int level, int seed, Vector2 centre)
    {
        var pieces = new List<RoofPiece>();
        var kit = new YardKit(pieces, new RoofFrame(centre, 0, 1f));
        float h = HeapWidthOf(level) / 2.1f;

        // ⭐ A631 (Joe's pick 6): worn earth under the things, where the spill in the good's colour was; as wide as the heap's box, a mark a click finds.
        GoodsQuad(kit, "heap ground", GoodsThing.WornEarth, Vector2.Zero, h * 1.14f, 0f, h * 1.05f);
        PileOf(kit, goods, level, Vector2.Zero, h * 0.9f, h * 0.78f, seed, tidy: false);
        return pieces;
    }

    /// <summary>A heap's laid runs and when it was last drawn.</summary>
    private sealed class HeapCache
    {
        public required List<RoofRun> Runs { get; init; }

        public ulong LastSeen { get; set; }
    }

    /// <summary>The ground heaps' meshes, one entry a heap, keyed by where it lies, its good and its size (CLAUDE.md: laid once).</summary>
    private readonly Dictionary<(Vector2 At, Goods Goods, byte Level), HeapCache> _heapCache = new();

    /// <summary>How many times a heap's pieces were laid (the probe asks; never hashed).</summary>
    internal int HeapLayings { get; private set; }

    /// <summary>
    /// ⭐ The ground heaps as piles (§7): at each chip's place, on worn earth, tumbled, as big as its size; today's
    /// chip where it would be narrower than <see cref="SmallestPilePixels"/>. Laid once per heap and size, never per frame.
    /// </summary>
    private void DrawPiledHeaps()
    {
        ulong frame = Engine.GetProcessFrames();
        Transform2D toScreen = TileToScreen();
        Rid canvas = GetCanvasItem();
        foreach ((GroundStack heap, Rect2 box) in EveryHeapChip())
        {
            _pilesDrawn.Add((heap, box)); // ⭐ A516: the tags over the leaves read them after the canopy
            if (box.Size.X < SmallestPilePixels)
            {
                DrawRect(box, GoodsPalette.ColourOf(heap.Goods));
                DrawRect(box, HeapEdge, filled: false, width: 2f);
                continue;
            }

            HeapCache held = CachedHeap(heap, box);
            held.LastSeen = frame;
            for (int i = 0; i < held.Runs.Count; i++)
            {
                RoofRun run = held.Runs[i];
                if (run.Lines is { } lines && run.LinePpt != _pixelsPerTile)
                {
                    run = held.Runs[i] = RelaidForTheZoom(run, lines, _pixelsPerTile);
                }

                if (run.Mesh.GetSurfaceCount() > 0)
                {
                    AddRun(canvas, run, toScreen);
                }
            }
        }

        // A heap hauled away, or grown a size, is forgotten a few frames later.
        if (_heapCache.Count > 0 && frame % 30 == 0)
        {
            foreach ((Vector2, Goods, byte) gone in _heapCache.Where(e => e.Value.LastSeen + 2 < frame).Select(e => e.Key).ToList())
            {
                _heapCache.Remove(gone);
            }
        }
    }

    /// <summary>A heap's runs — the kept ones while it lies where it lay at the size it was, laid (and counted) otherwise.</summary>
    private HeapCache CachedHeap(GroundStack heap, Rect2 box)
    {
        byte level = PileLevel(heap.Amount);
        Vector2 at = RoofRounded(((box.GetCenter() - (Size / 2f)) / _pixelsPerTile) + _centreTile);
        (Vector2, Goods, byte) key = (at, heap.Goods, level);
        if (!_heapCache.TryGetValue(key, out HeapCache? held))
        {
            HeapLayings++;
            int seed = (heap.Position.X * 7919) + (heap.Position.Y * 104729) + (int)heap.Goods;
            held = new HeapCache { Runs = RoofRuns(HeapDrawing(heap.Goods, level, seed, at), _pixelsPerTile) };
            _heapCache[key] = held;
        }

        return held;
    }
}
