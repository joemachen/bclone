using Godot;
using Kith.Sim.World;

namespace Kith.Game;

/// <summary>The probe's <c>trade things:</c> line (A653).</summary>
public partial class VillageMap
{
    /// <summary>
    /// ⭐ What stands in the other eight rarer workshops' yards is painted, and nothing lies on anything else (A653,
    /// <c>awaiting-paint.md §10</c>). Every expectation is written here, off the sheets Joe approved, never read back from the code's lists
    /// (art traps 17, 25): (a) the sheet there, 1024 square and mipmapped, never repeated, each of its thirty-six boxes clear of the sheet's
    /// edge and of the others; (b) each of the thirty-six where it is laid, its solid pixels as large as they were approved, its own colour in
    /// it; (c) the seven yards, all three versions, the door on all four sides and at each end of a wall, idle and at each thing they make:
    /// everything there a painting, none drawn, what is made only as it is made; (d) read through the paintings' own solid pixels, the logs',
    /// the wood's, the crates' and the baskets' too: no doorstep over any of it and nothing on anything else but fruit in what holds it;
    /// (e) the kiln's one flue in the middle of its painted crown; (f) every version of the apiary, its crocks and its grass on its own ground.
    /// </summary>
    /// <remarks>⚠️ Nothing is drawn headless (D340): the look is the pictures'.</remarks>
    internal string TheTradeThingsHold()
    {
        try
        {
            var faults = new List<string>();
            void Want(bool ok, string what)
            {
                if (!ok && faults.Count < 14)
                {
                    faults.Add(what);
                }
            }

            var sheets = new Dictionary<RoofMaterial, Image?>();
            Image? Read(RoofMaterial of)
            {
                if (!sheets.TryGetValue(of, out Image? read))
                {
                    read = RoofTextureOf(of)?.DiffuseTexture?.GetImage();
                    if (read?.IsCompressed() == true)
                    {
                        read.Decompress();
                    }

                    sheets[of] = read;
                }

                return read;
            }

            Image? image = Read(RoofMaterial.TradeThings);
            string? path = RoofTextureOf(RoofMaterial.TradeThings)?.DiffuseTexture?.ResourcePath;
            if (path != "res://textures/buildings/trade_things.png" || image is null || image.GetWidth() != 1024 || image.GetHeight() != 1024 || !image.HasMipmaps())
            {
                return $"[widths] trade things: ⛔ the sheet is {(image is null ? "missing" : $"{path}, {image.GetWidth()} × {image.GetHeight()}, mipmaps {image.HasMipmaps()}")} (want trade_things.png, 1024 square, mipmapped)";
            }

            TradeThing[] every = Enum.GetValues<TradeThing>();
            Want(every.Length == 36, $"{every.Length} things on the sheet (want 36)");
            Want(RoofTextureOf(RoofMaterial.TradeThings)?.TextureRepeat == TextureRepeatEnum.Disabled, "the sheet repeats: what is at one edge shows beside what is at the other");
            foreach (TradeThing a in every)
            {
                Rect2 box = TradeThingBox(a);
                Want(new Rect2(8, 8, 1008, 1008).Encloses(box) && !every.Any(b => b > a && box.Grow(7f).Intersects(TradeThingBox(b))), $"the {a}'s box is within 8 pixels of the sheet's edge or of another");
            }

            const int fine = 40;
            Color At(RoofPiece p, float along, float down)
            {
                Image of = Read(p.Material)!;
                Vector2 uv = p.Uvs![0] + ((p.Uvs[1] - p.Uvs[0]) * along) + ((p.Uvs[3] - p.Uvs[0]) * down);
                return of.GetPixel(Mathf.Clamp((int)(uv.X * of.GetWidth()), 0, of.GetWidth() - 1), Mathf.Clamp((int)(uv.Y * of.GetHeight()), 0, of.GetHeight() - 1));
            }

            List<(Vector2 At, Color Colour)> Solid(RoofPiece p)
            {
                var on = new List<(Vector2, Color)>();
                for (int i = 0; i < fine * fine; i++)
                {
                    float u = ((i % fine) + 0.5f) / fine, v = ((i / fine) + 0.5f) / fine;
                    Color c = At(p, u, v);
                    if (c.A > 0.5f)
                    {
                        on.Add((p.Points[0] + ((p.Points[1] - p.Points[0]) * u) + ((p.Points[3] - p.Points[0]) * v), c));
                    }
                }

                return on;
            }

            // Whether a painting is solid at a point.
            bool On(RoofPiece p, Vector2 q)
            {
                Vector2 a = p.Points[1] - p.Points[0], b = p.Points[3] - p.Points[0], d = q - p.Points[0];
                float along = d.Dot(a) / a.LengthSquared(), down = d.Dot(b) / b.LengthSquared();
                return along is >= 0f and < 1f && down is >= 0f and < 1f && At(p, along, down).A > 0.5f;
            }

            bool Painted(RoofPiece p) => p.Kind == RoofPieceKind.Textured && p.Material == RoofMaterial.TradeThings;

            // (b) What each is, by the part it is laid as: how long and deep its solid pixels are, and how much of it is its own colour.
            bool Iron(Color c) => c.B >= c.R && c.Luminance is > 0.2f and < 0.8f;
            bool Gold(Color c) => c.R > 0.8f && c.G > 0.65f && c.B < 0.55f;
            bool White(Color c) => c.Luminance > 0.85f && c.R - c.B < 0.15f;
            bool Fish(Color c) => c.R > 0.7f && c.G is > 0.4f and < 0.8f && c.B < 0.45f;
            bool Meat(Color c) => c.R > 0.4f && c.G < 0.3f && c.B < 0.3f;
            bool Dark(Color c) => c.Luminance < 0.25f;
            bool Wood(Color c) => c.R > c.B + 0.15f && c.Luminance > 0.5f;
            bool Pale(Color c) => c.Luminance > 0.7f && c.R - c.B < 0.15f;
            bool Slate(Color c) => c.B > c.R + 0.03f && c.Luminance is > 0.25f and < 0.6f;
            bool Clay(Color c) => c.R > c.B + 0.1f && c.Luminance is > 0.35f and < 0.7f;
            bool Brick(Color c) => c.R > c.G + 0.2f && c.R > 0.5f;
            bool Fire(Color c) => c.R > 0.85f && c.G > 0.4f && c.B < 0.45f;
            bool Water(Color c) => c.B > c.R + 0.15f;
            bool Green(Color c) => c.G > c.R + 0.06f && c.G > c.B + 0.1f;
            bool Lime(Color c) => c.G > c.B + 0.3f && c.R > 0.5f && c.G > 0.55f;
            bool Cherry(Color c) => c.R > c.G + 0.25f && c.G < 0.3f;
            var known = new Dictionary<TradeThing, (string Part, float Long, float Deep, Func<Color, bool> Own, float Least, float Most)>
            {
                [TradeThing.CheesePress] = ("cheese press", 0.20f, 0.19f, Iron, 0.02f, 0.5f),
                [TradeThing.CheeseBoard] = ("cheese board", 0.47f, 0.135f, Gold, 0f, 0.1f),
                [TradeThing.CheesesOnTheBoard] = ("cheeses", 0.47f, 0.135f, Gold, 0.2f, 0.7f),
                [TradeThing.Churn] = ("churn", 0.13f, 0.125f, White, 0f, 0.1f),
                [TradeThing.MilkPail] = ("milk pail", 0.11f, 0.105f, White, 0.2f, 0.7f),
                [TradeThing.UpturnedPail] = ("upturned pail", 0.11f, 0.105f, White, 0f, 0.02f),
                [TradeThing.SmokeRack] = ("smoke rack", 0.73f, 0.225f, Fish, 0f, 0.02f),
                [TradeThing.FishRack] = ("smoke rack of fish", 0.73f, 0.225f, Fish, 0.15f, 0.7f),
                [TradeThing.MeatRack] = ("smoke rack of meat", 0.73f, 0.225f, Meat, 0.2f, 0.8f),
                [TradeThing.SawPit] = ("saw pit", 0.73f, 0.30f, Dark, 0.2f, 0.7f),
                [TradeThing.SawPitAtWork] = ("saw pit at work", 0.73f, 0.30f, Wood, 0.1f, 0.6f),
                [TradeThing.Planks] = ("sawn stack", 0.515f, 0.235f, Wood, 0.6f, 1f),
                [TradeThing.FullPlanks] = ("full sawn stack", 0.51f, 0.235f, Wood, 0.6f, 1f),
                [TradeThing.Banker] = ("banker", 0.23f, 0.185f, Pale, 0.2f, 0.8f),
                [TradeThing.StoneOnTheBanker] = ("banker with stone", 0.325f, 0.285f, Pale, 0.1f, 0.7f),
                [TradeThing.SlateOnTheBanker] = ("banker with slate", 0.325f, 0.285f, Slate, 0.2f, 0.7f),
                [TradeThing.Blocks] = ("dressed blocks", 0.285f, 0.17f, Pale, 0.5f, 1f),
                [TradeThing.FullBlocks] = ("full dressed blocks", 0.285f, 0.17f, Pale, 0.5f, 1f),
                [TradeThing.SlateRack] = ("slate rack", 0.285f, 0.165f, Slate, 0.15f, 0.7f),
                [TradeThing.FullSlateRack] = ("full slate rack", 0.285f, 0.165f, Slate, 0.3f, 0.9f),
                [TradeThing.ClayCut] = ("clay cut", 0.64f, 0.33f, Water, 0.02f, 0.15f),
                [TradeThing.ClayCutAtWork] = ("clay cut at work", 0.66f, 0.33f, Water, 0.005f, 0.05f),
                [TradeThing.CutClay] = ("cut clay", 0.09f, 0.065f, Clay, 0.5f, 1f),
                [TradeThing.Kiln] = ("kiln", 0f, 0f, Fire, 0f, 0.002f),
                [TradeThing.LitKiln] = ("lit kiln", 0f, 0f, Fire, 0.005f, 0.05f),
                [TradeThing.GreenBrick] = ("green brick", 0.055f, 0.08f, Clay, 0.3f, 1f),
                [TradeThing.Bricks] = ("brick stack", 0.135f, 0.13f, Brick, 0.5f, 1f),
                [TradeThing.FullBricks] = ("full brick stack", 0.20f, 0.195f, Brick, 0.4f, 1f),
                [TradeThing.Tiles] = ("tile stack", 0.20f, 0.085f, Brick, 0.5f, 1f),
                [TradeThing.FullTiles] = ("full tile stack", 0.20f, 0.18f, Brick, 0.5f, 1f),
                [TradeThing.Ladder] = ("ladder", 0f, 0.15f, Wood, 0.02f, 1f),
                [TradeThing.Apples] = ("fruit", 0.09f, 0.08f, Brick, 0.5f, 1f),
                [TradeThing.Pears] = ("fruit", 0.09f, 0.08f, Lime, 0.4f, 1f),
                [TradeThing.Cherries] = ("fruit", 0.08f, 0.07f, Cherry, 0.5f, 1f),
                [TradeThing.HoneyCrock] = ("honey crock", 0f, 0f, White, 0.1f, 0.8f),
                [TradeThing.Tuft] = ("grass", 0.08f, 0.04f, Green, 0.5f, 1f),
            };
            var seen = new HashSet<TradeThing>();

            // Which thing a painting is, by the box its middle lies in.
            TradeThing ThingOf(RoofPiece p) => every.First(t => TradeThingBox(t).HasPoint(p.Uvs!.Aggregate(Vector2.Zero, (a, b) => a + b) / p.Uvs!.Length * 1024f));

            // Measured once for each, the first time it is laid.
            void Measure(RoofPiece p, List<(Vector2 At, Color Colour)> solid, string where)
            {
                TradeThing thing = ThingOf(p);
                if (!known.TryGetValue(thing, out var is_))
                {
                    Want(false, $"{where}: a {thing} nobody approved");
                    return;
                }

                Want(is_.Part == p.Part, $"{where}: its {p.Part} is painted as the {thing}");
                if (!seen.Add(thing))
                {
                    return;
                }

                Vector2 x = (p.Points[1] - p.Points[0]).Normalized(), y = (p.Points[3] - p.Points[0]).Normalized();
                float Across(Vector2 axis, float whole) => solid.Max(s => s.At.Dot(axis)) - solid.Min(s => s.At.Dot(axis)) + (whole / fine);
                float wide = Across(x, p.Points[0].DistanceTo(p.Points[1])), deep = Across(y, p.Points[0].DistanceTo(p.Points[3]));
                Want((is_.Long == 0f || Mathf.Abs(wide - is_.Long) < 0.02f) && (is_.Deep == 0f || Mathf.Abs(deep - is_.Deep) < 0.02f), $"the {thing} is {wide:F2} by {deep:F2} tiles (want {is_.Long} by {is_.Deep})");
                float share = solid.Count(s => is_.Own(s.Colour)) / (float)solid.Count;
                Want(share >= is_.Least && share <= is_.Most, $"the {thing} shows {share:P1} of its own colour (want {is_.Least:P1} to {is_.Most:P0})");
            }

            GridPos GroundOf(int version)
            {
                for (int x = 0; ; x++)
                {
                    if (VersionOf(new GridPos(x, 11)) == version)
                    {
                        return new GridPos(x, 11);
                    }
                }
            }

            // (c), (d), (e) The seven yards as they stand.
            string[] old =
            {
                "press stone", "press screw", "cheese press post", "cheese", "cheese top", "churn lid", "churn dasher", "churn hoop", "churn splash", "milk", "milk churn", "milk churn base", "rack trestle",
                "rack pole", "kipper", "kipper back", "flitch", "flitch fat", "chopping block", "axe", "saw pit floor", "sawdust", "pit bearer", "pit log", "pit saw", "pit saw tiller", "pit saw box", "sawn plank",
                "sawn plank end", "sawn stack bearer", "sawn stack sticker", "stone chips", "slate slab", "split slate", "block on the banker", "tooled face", "mallet", "mallet haft", "chisel", "dressed block",
                "dressed block tooling", "slate", "slate edge", "clay cut floor", "clay spits", "clay water", "clay spade", "clay spade haft", "clay spade grip", "cut clay sheen", "clay plank", "kiln course",
                "kiln joints", "kiln crown", "kiln mouth", "kiln fire", "brick courses", "tile row", "tile curves", "fruit light", "crock cloth",
            };
            string[] parts = known.Values.Select(v => v.Part).Distinct().ToArray();
            var fish = new YardState(Working: true, Stock2: RackFish);
            var meat = new YardState(Working: true, Stock2: RackMeat);
            var first = new YardState(Working: true, Stock2: MakingFirst);
            var second = new YardState(Working: true, Stock2: MakingSecond);
            RoofLook creamery = RoofOf(JobKind.DairyHand), smokehouse = RoofOf(JobKind.Smoker), sawpit = RoofOf(JobKind.Sawyer), mason = RoofOf(JobKind.Mason), pit = RoofOf(JobKind.ClayDigger), kiln = RoofOf(JobKind.Potter);
            int yards = 0;
            foreach ((string what, RoofLook look, float w, float d, YardState state, string[] want) in new (string, RoofLook, float, float, YardState, string[])[]
            {
                ("creamery idle", creamery, 1.6f, 0.8f, default, new[] { "cheese press", "cheese board", "upturned pail" }),
                ("creamery at work", creamery, 1.6f, 0.8f, first, new[] { "cheese press", "cheeses", "churn", "milk pail", "milk pail" }),
                ("smokehouse idle", smokehouse, 1.6f, 0.8f, new YardState(Stock2: RackFish), new[] { "smoke rack" }),
                ("smokehouse at fish", smokehouse, 1.6f, 0.8f, fish, new[] { "smoke rack of fish" }),
                ("smokehouse at meat", smokehouse, 1.6f, 0.8f, meat, new[] { "smoke rack of meat" }),
                ("sawpit idle", sawpit, 1.6f, 0.8f, default, new[] { "saw pit", "sawn stack" }),
                ("sawpit at work", sawpit, 1.6f, 0.8f, first, new[] { "saw pit at work", "full sawn stack" }),
                ("mason's yard idle", mason, 1.6f, 0.8f, new YardState(Stock2: MakingSecond), new[] { "banker", "dressed blocks", "slate rack" }),
                ("mason's yard at stone", mason, 1.6f, 0.8f, first, new[] { "banker with stone", "full dressed blocks", "slate rack" }),
                ("mason's yard at slate", mason, 1.6f, 0.8f, second, new[] { "banker with slate", "dressed blocks", "full slate rack" }),
                ("clay pit idle", pit, 0.8f, 0.8f, default, new[] { "clay cut" }),
                ("clay pit at work", pit, 0.8f, 0.8f, first, new[] { "clay cut at work", "cut clay", "cut clay", "cut clay", "cut clay" }),
                ("kiln idle, bricks", kiln, 0.8f, 0.8f, default, new[] { "kiln", "brick stack" }.Concat(Enumerable.Repeat("green brick", 8)).ToArray()),
                ("kiln idle, tiles", kiln, 0.8f, 0.8f, new YardState(Stock2: MakingSecond), new[] { "kiln", "tile stack" }.Concat(Enumerable.Repeat("green brick", 8)).ToArray()),
                ("kiln at bricks", kiln, 0.8f, 0.8f, first, new[] { "lit kiln", "full brick stack" }.Concat(Enumerable.Repeat("green brick", 8)).ToArray()),
                ("kiln at tiles", kiln, 0.8f, 0.8f, second, new[] { "lit kiln", "full tile stack" }.Concat(Enumerable.Repeat("green brick", 8)).ToArray()),
                ("orchard with nothing in", OrchardLook, 1.6f, 0.8f, default, new[] { "ladder" }),
                ("orchard with a few apples", OrchardLook, 1.6f, 0.8f, new YardState(Stock: 1), new[] { "ladder", "fruit", "fruit" }),
                ("orchard with pears", OrchardLook, 1.6f, 0.8f, new YardState(Stock: 2, Stock2: 1), new[] { "ladder", "fruit", "fruit", "fruit", "fruit" }),
                ("orchard with cherries", OrchardLook, 1.6f, 0.8f, new YardState(Stock: 3, Stock2: 2), new[] { "ladder", "fruit", "fruit", "fruit", "fruit", "fruit", "fruit" }),
            })
            {
                string[] sorted = want.OrderBy(p => p, StringComparer.Ordinal).ToArray();
                for (int nth = 0; nth < VersionsOfAKind * 8; nth++)
                {
                    int version = nth / 8;
                    var side = new[] { Compass.North, Compass.East, Compass.South, Compass.West }[nth % 8 / 2];
                    float end = nth % 2 == 0 ? -1f : 1f, farX = (w / 0.8f / 2f) - 0.5f, farY = (d / 0.8f / 2f) - 0.5f;
                    var tile = side switch
                    {
                        Compass.North => new Vector2(end * farX, -farY),
                        Compass.South => new Vector2(end * farX, farY),
                        Compass.East => new Vector2(farX, end * farY),
                        _ => new Vector2(-farX, end * farY),
                    };
                    var door = new Door(default, default, side, Compass.North, DoorBlock.None, default, false);
                    List<RoofPiece> drawn = RoofDrawing(look, Vector2.Zero, w, d, 0, Colors.White, 1f, door, tile, 4, false, state, null, GroundOf(version));
                    string where = $"the {what}, version {version + 1}, its door {side} at {tile}";
                    yards++;
                    string[] there = drawn.Where(Painted).Select(p => p.Part).OrderBy(p => p, StringComparer.Ordinal).ToArray();
                    Want(there.SequenceEqual(sorted), $"{where}: painted there are {string.Join(", ", there)} (want {string.Join(", ", sorted)})");
                    string[] drawnStill = drawn.Where(p => old.Contains(p.Part) || (parts.Contains(p.Part) && !Painted(p))).Select(p => p.Part).Distinct().ToArray();
                    Want(drawnStill.Length == 0, $"{where}: {string.Join(", ", drawnStill)} still drawn");

                    RoofPiece? step = drawn.LastOrDefault(p => p.Part == "step" && p.Kind == RoofPieceKind.Textured);
                    RoofPiece[] quads = drawn.Where(p => Painted(p) || (p.Kind == RoofPieceKind.Textured && p.Part is "waiting log" or "smokehouse wood" or "kiln wood" or "rough stone" or "crate" or "basket")).ToArray();
                    List<(Vector2 At, Color Colour)>[] solid = quads.Select(Solid).ToArray();
                    for (int i = 0; i < quads.Length; i++)
                    {
                        float Over(Func<Vector2, bool> on) => solid[i].Count(s => on(s.At)) / (float)Mathf.Max(1, solid[i].Count);
                        if (Painted(quads[i]))
                        {
                            Measure(quads[i], solid[i], where);
                        }

                        float under = step is null ? 0f : Over(q => Geometry2D.IsPointInPolygon(q, step.Points));
                        Want(under < 0.02f, $"{where}: its doorstep lies over {under:P0} of its {quads[i].Part}");
                        for (int j = 0; j < quads.Length; j++)
                        {
                            bool held = (quads[i].Part == "fruit" && quads[j].Part is "crate" or "basket") || (quads[j].Part == "fruit" && quads[i].Part is "crate" or "basket");
                            bool alike = quads[i].Part == quads[j].Part && !Painted(quads[i]);
                            float over = i == j || held || alike ? 0f : Over(q => On(quads[j], q));
                            Want(over < 0.01f, $"{where}: {over:P0} of its {quads[i].Part} lies with its {quads[j].Part}");
                        }
                    }

                    if (look == OrchardLook)
                    {
                        TradeThing grown = state.Stock2 switch { 0 => TradeThing.Apples, 1 => TradeThing.Pears, _ => TradeThing.Cherries };
                        Want(quads.Where(p => p.Part == "fruit").All(p => ThingOf(p) == grown), $"{where}: its fruit is not {grown}");
                    }

                    if (look == kiln)
                    {
                        RoofPiece[] vents = drawn.Where(p => p.Part == KilnVent).ToArray(), domes = quads.Where(p => p.Part is "kiln" or "lit kiln").ToArray();
                        Vector2 Middle(RoofPiece p) => p.Points.Aggregate(Vector2.Zero, (a, b) => a + b) / p.Points.Length;
                        Want(vents.Length == 1 && domes.Length == 1 && Middle(vents[0]).DistanceTo(Middle(domes[0])) < 0.02f, $"{where}: its flue is not the one in the middle of its crown");
                    }
                }
            }

            // (f) The apiary, every version of it, and as it is drawn where it has none.
            for (int version = -1; version < VersionsOfAKind; version++)
            {
                List<RoofPiece> Hives(byte honey, bool worn) =>
                    RoofDrawing(ApiaryLook, Vector2.Zero, 0.8f, 0.8f, 0, Colors.White, 1f, null, Vector2.Zero, 4, false, new YardState(Stock: honey, Stock2: (byte)(worn ? 1 : 0)), null, version < 0 ? null : GroundOf(version));
                List<RoofPiece> full = Hives(4, true), bare = Hives(0, false);
                RoofPiece[] crocks = full.Where(p => p.Part == "honey crock").ToArray(), tufts = full.Where(p => p.Part == "grass").ToArray();
                string where = $"the apiary, version {version + 1}";
                Want(crocks.Length == 4 && tufts.Length == 6 && crocks.Concat(tufts).All(Painted), $"{where} full and worn shows {crocks.Length} crocks and {tufts.Length} tufts (want 4 and 6, painted)");
                Want(!bare.Any(Painted) && !full.Concat(bare).Any(p => old.Contains(p.Part)), $"{where} empty and sound shows a crock or grass, or either is still drawn");
                foreach (RoofPiece p in crocks.Concat(tufts))
                {
                    List<(Vector2 At, Color Colour)> solid = Solid(p);
                    Measure(p, solid, where);
                    Want(solid.All(s => Mathf.Abs(s.At.X) < 0.5f && Mathf.Abs(s.At.Y) < 0.5f), $"{where}: a {p.Part} is off its own tile");
                    Want(p.Part == "grass" || crocks.All(o => o == p || !solid.Any(s => On(o, s.At))), $"{where}: two of its crocks lie together");
                }
            }

            Want(seen.Count == 36, $"never laid: {string.Join(", ", every.Except(seen))}");
            return faults.Count == 0
                ? $"[widths] trade things: ✅ the sheet there and mipmapped, never repeated, its thirty-six boxes clear of its edge and apart; each of the thirty-six laid somewhere, its size and its own colour as approved; in {yards} yards — a creamery, a smokehouse at fish and at meat, a sawpit, a mason at stone and at slate, a clay pit, a kiln at bricks and at tiles, an orchard with its three fruits, three versions, eight doors, idle and at work — all of it painted and none of it drawn, what is made only as it is made, no doorstep over any of it, nothing on anything else but fruit in its crate or basket; the kiln's one flue in the middle of its crown; the apiary's crocks and grass painted, on its own tile, in every version"
                : "[widths] trade things: ⛔ " + string.Join("; ", faults);
        }
        catch (Exception e)
        {
            return $"[widths] trade things: ⛔ threw {e.GetType().Name}: {e.Message}";
        }
    }
}
