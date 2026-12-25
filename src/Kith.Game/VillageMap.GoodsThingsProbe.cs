using Godot;
using Kith.Sim.World;

namespace Kith.Game;

/// <summary>The probe's <c>goods painted:</c> line (A631).</summary>
public partial class VillageMap
{
    /// <summary>
    /// ⭐ Every good in every place it is shown is its own painting (A631, <c>stock-piles.md §12</c>). Every expectation is written here, off
    /// the sheet Joe approved and his picks, never read back from the code's lists (art traps 17, 25): (a) the sheet there, 1024 square and
    /// mipmapped; (b) every good in the catalogue, at every size, in a heap on open ground, on a stockpile, in the four stores' yards, on a
    /// stall's counter and in the founders' cart, laid as painted quads whose painting is there and nothing drawn but shade; (c) each good's
    /// quad read through its own corners, its colour whole and at its heart nearest that good's of all forty-eight; (d) fruit, vegetables,
    /// bread, nuts and eggs in a basket, meat, fish and game on a pale cloth, tools in a crate, and nothing else in any of them; (e) the
    /// cart's goods its four biggest, each inside its open bed, clear of the canvas, and no two in one place.
    /// </summary>
    /// <remarks>⚠️ Nothing is drawn headless (D340): the look is the pictures'.</remarks>
    internal string TheGoodsArePainted()
    {
        try
        {
            var faults = new List<string>();
            Texture2D? sheet = RoofTextureOf(RoofMaterial.GoodsThings)?.DiffuseTexture;
            Image? image = sheet?.GetImage();
            if (sheet?.ResourcePath != "res://textures/buildings/goods_things.png" || image is null || image.GetWidth() != 1024 || image.GetHeight() != 1024 || !image.HasMipmaps())
            {
                return $"[widths] goods painted: ⛔ the sheet is {(image is null ? "missing" : $"{sheet!.ResourcePath}, {image.GetWidth()} × {image.GetHeight()}, mipmaps {image.HasMipmaps()}")} (want goods_things.png, 1024 square, mipmapped)";
            }

            if (image.IsCompressed())
            {
                image.Decompress();
            }

            // A quad's colour, whole and at its heart: the mean of its solid pixels, read between its own corners.
            (Vector3 Whole, Vector3 Heart) Looks(RoofPiece piece)
            {
                Vector3 whole = Vector3.Zero, heart = Vector3.Zero;
                int n = 0, m = 0;
                for (int y = 0; y < 60; y++)
                {
                    for (int x = 0; x < 60; x++)
                    {
                        Vector2 uv = piece.Uvs![0] + ((piece.Uvs[1] - piece.Uvs[0]) * ((x + 0.5f) / 60f)) + ((piece.Uvs[3] - piece.Uvs[0]) * ((y + 0.5f) / 60f));
                        Color c = image.GetPixel((int)(uv.X * 1024f), (int)(uv.Y * 1024f));
                        if (c.A < 0.78f)
                        {
                            continue;
                        }

                        var rgb = new Vector3(c.R, c.G, c.B);
                        (whole, n) = (whole + rgb, n + 1);
                        if (x is >= 23 and < 37 && y is >= 23 and < 37)
                        {
                            (heart, m) = (heart + rgb, m + 1);
                        }
                    }
                }

                whole /= Mathf.Max(1, n);
                return (whole, m > 0 ? heart / m : whole);
            }

            static Vector3 Rgb(string hex) => new Color(hex) is var c ? new Vector3(c.R, c.G, c.B) : default;

            var frame = new RoofFrame(Vector2.Zero, 0, 1f);
            List<RoofPiece> At(StoreKind kind, string piles, float wide, float deep) =>
                RoofDrawing(RoofOf(kind)!.Value, Vector2.Zero, wide, deep, 0, MarketColour, 1f, null, Vector2.Zero, 5, false, new YardState(Piles: piles));
            List<RoofPiece> Stalled(string piles) =>
                RoofDrawing(RoofOf(BuildingKind.MarketStall), Vector2.Zero, 1.6f, 0.8f, 0, MarketColour, 1f, null, Vector2.Zero, 5, false, new YardState(Piles: piles));
            var places = new (string Where, Func<string, List<RoofPiece>> Draw)[]
            {
                ("on a stockpile", p => At(StoreKind.Pile, p, 0.8f, 0.8f)), ("in a granary's yard", p => At(StoreKind.Granary, p, 1.6f, 1.6f)),
                ("in a warehouse's yard", p => At(StoreKind.Warehouse, p, 2.4f, 1.6f)), ("in a market's aisle", p => At(StoreKind.Market, p, 1.6f, 1.6f)),
                ("in a trading post's yard", p => At(StoreKind.TradingPost, p, 1.6f, 0.8f)), ("on a stall's counter", Stalled),
                ("in the founders' cart", p => At(StoreKind.Cart, p, 0.8f, 0.8f)),
            };

            // (b) Everywhere, at every size: what holding it adds to the place is paint and shade, and the paint is there.
            int seen = 0;
            foreach (Goods goods in Enumerable.Range(0, _world!.GoodsCatalog.Count).Select(id => (Goods)id))
            {
                for (int level = 1; level <= 6; level++)
                {
                    foreach ((string where, Func<string, List<RoofPiece>> draw) in places.Prepend(("on open ground", _ => HeapDrawing(goods, level, 7, Vector2.Zero))))
                    {
                        var bare = where == "on open ground" ? new HashSet<string>() : draw(string.Empty).Select(p => p.Part).ToHashSet();
                        List<RoofPiece> added = draw($"{(int)goods}.{level}").Where(p => !bare.Contains(p.Part) && !p.Part.EndsWith("shadow", StringComparison.Ordinal)).ToList();
                        string[] drawn = added.Where(p => p.Kind != RoofPieceKind.Textured).Select(p => p.Part).Distinct().ToArray();
                        if (added.Count == 0 || drawn.Length > 0)
                        {
                            faults.Add($"{goods} {where} at size {level} is {(added.Count == 0 ? "not there" : $"drawn in code ({string.Join(", ", drawn)})")}");
                        }

                        int blank = RoofRuns(added, 48f).Count(run => PaintingOf(run)?.DiffuseTexture is null);
                        if (blank > 0)
                        {
                            faults.Add($"{goods} {where} at size {level} has {blank} blank runs");
                        }

                        seen++;
                    }
                }
            }

            // (c) Each its own painting: whole, and at its heart, off the sheet he approved.
            (Goods Goods, string Whole, string Heart)[] looks =
            {
            (Goods.Produce, "884c44", "967156"), (Goods.Bread, "9f6b38", "a9723b"), (Goods.Apples, "95352f", "8f3a31"), (Goods.Pears, "988e3d", "9c923d"),
            (Goods.Cherries, "692931", "6e2a33"), (Goods.Nuts, "7f5b3b", "6f4f33"), (Goods.Roots, "71583d", "75593d"), (Goods.Cabbage, "627553", "5e7351"),
            (Goods.Onions, "9d6c39", "996a39"), (Goods.Carrots, "92612f", "bc662b"), (Goods.Turnips, "9d7c8a", "b596a4"), (Goods.Beans, "68783f", "6b7c41"),
            (Goods.Eggs, "bea782", "b8aa96"), (Goods.Cheese, "b59247", "e2c05f"), (Goods.Honey, "92622a", "b07a2b"), (Goods.Milk, "a0978d", "fbf8f0"),
            (Goods.Fish, "6f8494", "7c93a5"), (Goods.SmokedFish, "a17743", "aa793f"), (Goods.Meat, "98534d", "b13c3d"), (Goods.Venison, "783c39", "7a2023"),
            (Goods.Boar, "5e352e", "63332c"), (Goods.Pork, "b38b7f", "d38581"), (Goods.Chicken, "bea17f", "d9b88f"), (Goods.SmokedMeat, "7b4233", "884231"),
            (Goods.Rabbit, "907d6a", "816f5c"), (Goods.Wildfowl, "5e5440", "75634c"), (Goods.Leather, "7f5732", "a5703d"), (Goods.Wool, "c9beaa", "e2d7be"),
            (Goods.Clothing, "43603e", "54774f"), (Goods.WoolCoat, "8e8676", "b2a68d"), (Goods.Tools, "7c6b58", "63482f"), (Goods.IronTools, "6e6761", "7c5c3c"),
            (Goods.Wheat, "a18551", "dba83d"), (Goods.Barley, "a4926d", "dfcd94"), (Goods.Rye, "8c795a", "8c7755"), (Goods.Herbs, "586143", "52603e"),
            (Goods.Remedy, "8c777a", "b6b99b"), (Goods.Ale, "6f563d", "af9670"), (Goods.Cider, "70523d", "9e4133"), (Goods.Perry, "736143", "9d8d41"),
            (Goods.Mead, "674e36", "a57e34"), (Goods.CutStone, "b7b2a7", "d8d5cb"), (Goods.Iron, "763f2e", "864630"), (Goods.Clay, "8a654d", "a87e60"),
            (Goods.Bricks, "894131", "974635"), (Goods.RoofTiles, "9b5237", "9e5337"), (Goods.Slate, "53504f", "55575b"), (Goods.Hay, "b79a56", "ac8f4d"),
            };
            foreach ((Goods goods, _, _) in looks)
            {
                RoofPiece? piece = HeapDrawing(goods, 3, 7, Vector2.Zero).FirstOrDefault(p => p.Part == goods.ToString() && p.Uvs is not null);
                if (piece is null)
                {
                    faults.Add($"a heap of {goods} has no {goods} in it");
                    continue;
                }

                (Vector3 whole, Vector3 heart) = Looks(piece);
                (Goods nearest, float off) = looks.Select(l => (l.Goods, whole.DistanceTo(Rgb(l.Whole)) + heart.DistanceTo(Rgb(l.Heart)))).MinBy(l => l.Item2);
                if (nearest != goods || off > 0.12f)
                {
                    faults.Add($"{goods} looks like {nearest} ({off:F3} off)");
                }
            }

            // (d) What each lies in.
            Goods[] baskets =
            {
                Goods.Produce, Goods.Bread, Goods.Apples, Goods.Pears, Goods.Cherries, Goods.Nuts, Goods.Roots, Goods.Cabbage, Goods.Onions, Goods.Carrots,
                Goods.Turnips, Goods.Beans, Goods.Eggs,
            };
            Goods[] cloths = { Goods.Fish, Goods.SmokedFish, Goods.Meat, Goods.Venison, Goods.Boar, Goods.Pork, Goods.Chicken, Goods.SmokedMeat, Goods.Rabbit, Goods.Wildfowl };
            Goods[] crates = { Goods.Tools, Goods.IronTools };
            foreach (Goods goods in Enumerable.Range(0, _world.GoodsCatalog.Count).Select(id => (Goods)id))
            {
                List<RoofPiece> heap = HeapDrawing(goods, 3, 7, Vector2.Zero);
                foreach ((string part, Goods[] those) in new[] { ("basket", baskets), ("white cloth", cloths), ("tool crate", crates) })
                {
                    int under = heap.FindIndex(p => p.Part == part), over = heap.FindIndex(p => p.Part == goods.ToString());
                    if (those.Contains(goods) != (under >= 0) || under > over)
                    {
                        faults.Add($"{goods} is {(under < 0 ? "not in" : "in")} a {part}{(under > over ? ", and under it" : string.Empty)}");
                    }
                }
            }

            RoofPiece? wicker = HeapDrawing(Goods.Apples, 1, 7, Vector2.Zero).FirstOrDefault(p => p.Part == "basket"), linen = HeapDrawing(Goods.Meat, 1, 7, Vector2.Zero).FirstOrDefault(p => p.Part == "white cloth");
            float pale = linen is null ? 0f : Looks(linen).Whole.Y, brown = wicker is null ? 1f : Looks(wicker).Heart.Y;
            if (pale < 0.75f || brown > 0.4f)
            {
                faults.Add($"the cloth is {pale:F2} light and a basket's inside {brown:F2} (want a pale cloth, a dark inside)");
            }

            // (e) The cart: its four biggest, in its open bed, each in a place of its own.
            for (int n = 1; n <= 6; n++)
            {
                Goods[] shelf = new[] { Goods.Produce, Goods.Logs, Goods.Firewood, Goods.Tools, Goods.Clothing, Goods.Herbs }.Take(n).ToArray();
                List<RoofPiece> cart = At(StoreKind.Cart, string.Join(",", shelf.OrderBy(g => (int)g).Select(g => $"{(int)g}.4")), 0.8f, 0.8f);
                int shown = shelf.Count(g => cart.Any(p => p.Part.Equals(g.ToString(), StringComparison.OrdinalIgnoreCase)));
                // Its open bed to its rails' outer edge, and as far back as the canvas hides.
                Vector2[] corners = cart.Where(p => p.Kind == RoofPieceKind.Textured && p.Part != "wagon bucket").SelectMany(p => p.Points).ToArray();
                var bed = new Rect2(-0.13f, -0.2f, 0.35f, 0.4f);
                int off = corners.Count(c => !bed.HasPoint(c));
                if (shown != Mathf.Min(n, 4) || off > 0)
                {
                    faults.Add($"a cart holding {n} goods shows {shown}, {off} of their corners off its open bed (from {corners.Aggregate((a, b) => a.Min(b))} to {corners.Aggregate((a, b) => a.Max(b))})");
                }

                // Every good, at every size, first of so many: none over a rail.
                foreach (Goods goods in Enumerable.Range(0, _world.GoodsCatalog.Count).Select(id => (Goods)id))
                {
                    for (int level = 1; level <= 6 && n <= 4; level++)
                    {
                        var pieces = new List<RoofPiece>();
                        (Vector2 bay, float hx, float hy) = WagonBays(n)[0];
                        PileOf(new YardKit(pieces, frame), goods, level, bay, hx, hy, 5, tidy: true);
                        Vector2[] reach = pieces.Where(p => !p.Part.EndsWith("shadow", StringComparison.Ordinal)).SelectMany(p => p.Points).ToArray();
                        if (reach.Any(c => !bed.HasPoint(c)))
                        {
                            faults.Add($"{goods} at size {level}, one of {n} in the cart, runs from {reach.Aggregate((a, b) => a.Min(b))} to {reach.Aggregate((a, b) => a.Max(b))}");
                        }
                    }
                }

                List<(Vector2 At, float Hx, float Hy)> bays = WagonBays(n);
                if (bays.Any(a => bays.Count(b => Mathf.Abs(a.At.X - b.At.X) < a.Hx + b.Hx - 1e-4f && Mathf.Abs(a.At.Y - b.At.Y) < a.Hy + b.Hy - 1e-4f) != 1))
                {
                    faults.Add($"two of {n} goods in the cart lie in one place");
                }
            }

            // (f) Every thing of a pile stands in its own bay, whichever way the bay runs: none on its neighbour's.
            foreach (Vector2 half in new[] { new Vector2(0.12f, 0.21f), new Vector2(0.21f, 0.12f) })
            {
                foreach (Goods goods in Enumerable.Range(0, _world.GoodsCatalog.Count).Select(id => (Goods)id))
                {
                    var pieces = new List<RoofPiece>();
                    PileOf(new YardKit(pieces, frame), goods, 6, Vector2.Zero, half.X, half.Y, 5, tidy: true);
                    Vector2 far = pieces.Select(p => p.Points.Aggregate(Vector2.Zero, (a, b) => a + b) / p.Points.Length).Aggregate(Vector2.Zero, (a, b) => a.Max(b.Abs()));
                    if (far.X > half.X || far.Y > half.Y)
                    {
                        faults.Add($"a pile of {goods} in a bay {half.X * 2f:F2} by {half.Y * 2f:F2} stands {far} from its middle");
                    }
                }
            }

            return faults.Count == 0
                ? $"[widths] goods painted: ✅ the sheet there, 1024 square, mipmapped; every one of {_world.GoodsCatalog.Count} goods at six sizes in eight places — open ground, a stockpile, a granary's, a warehouse's and a trading post's yard, a market's aisle, a stall's counter, the founders' cart — paint and shade alone, none blank ({seen} looked at); {looks.Length} each nearest its own colours off the sheet Joe approved; fruit, vegetables, bread, nuts and eggs in baskets, meat, fish and game on a pale cloth, tools in a crate, nothing else in any; the cart's four biggest inside its open bed, each in its own place; every pile inside its bay, wide or deep"
                : $"[widths] goods painted: ⛔ {faults.Count} faults: {string.Join("; ", faults.Take(12))}";
        }
        catch (Exception e)
        {
            GD.PushError($"[Kith] the painted goods probe threw: {e}");
            return $"[widths] goods painted: ⛔ threw {e.GetType().Name}: {e.Message}";
        }
    }
}
