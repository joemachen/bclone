using Godot;
using Kith.Sim.World;

namespace Kith.Game;

/// <summary>The probe's <c>workshop things:</c> line (A651).</summary>
public partial class VillageMap
{
    /// <summary>
    /// ⭐ What stands in the first six of the rarer workshops' yards is painted, and nothing lies on anything else (A651,
    /// <c>awaiting-paint.md §10</c>). Every expectation is written here, off the sheets Joe approved, never read back from the code's lists
    /// (art traps 17, 25): (a) the sheet there, 1024 square and mipmapped, each of its thirty-five boxes clear of the sheet's edge and of the
    /// others; (b) each thing, laid alone, its paintings counted, its solid pixels as large as they were approved, its own colour in it;
    /// (c) the six yards and the town hall's, all three versions, the door on all four sides and at each end of a wall, at work and idle:
    /// everything there a painting, none drawn, the ore, the fire, the cloth and the wool only at work; (d) read through the paintings' own
    /// solid pixels: no doorstep over any of it and nothing on anything else but what belongs there; (e) a sheet of many things is never
    /// repeated, a roof's painting still is, and nothing painted stands beside the bench or the sundial in the room their edges are blurred over.
    /// </summary>
    /// <remarks>⚠️ Nothing is drawn headless (D340): the look is the pictures'.</remarks>
    internal string TheWorkshopThingsHold()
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

            Image? Read(RoofMaterial of)
            {
                Image? read = RoofTextureOf(of)?.DiffuseTexture?.GetImage();
                if (read?.IsCompressed() == true)
                {
                    read.Decompress();
                }

                return read;
            }

            Image? image = Read(RoofMaterial.WorkshopThings);
            string? path = RoofTextureOf(RoofMaterial.WorkshopThings)?.DiffuseTexture?.ResourcePath;
            if (path != "res://textures/buildings/workshop_things.png" || image is null || image.GetWidth() != 1024 || image.GetHeight() != 1024 || !image.HasMipmaps())
            {
                return $"[widths] workshop things: ⛔ the sheet is {(image is null ? "missing" : $"{path}, {image.GetWidth()} × {image.GetHeight()}, mipmaps {image.HasMipmaps()}")} (want workshop_things.png, 1024 square, mipmapped)";
            }

            WorkshopThing[] every = Enum.GetValues<WorkshopThing>();
            Want(every.Length == 35, $"{every.Length} things on the sheet (want 35)");
            foreach (WorkshopThing a in every)
            {
                Rect2 box = WorkshopThingBox(a);
                Want(new Rect2(8, 8, 1008, 1008).Encloses(box) && !every.Any(b => b > a && box.Grow(7f).Intersects(WorkshopThingBox(b))), $"the {a}'s box is within 8 pixels of the sheet's edge or of another");
            }

            // (e) No sheet of many things wraps round; a roof's painting does.
            foreach (RoofMaterial many in new[] { RoofMaterial.YardThings, RoofMaterial.GardenBeds, RoofMaterial.HomeThings, RoofMaterial.GoodsThings, RoofMaterial.WorkThings, RoofMaterial.RareThings, RoofMaterial.WorkshopThings })
            {
                Want(RoofTextureOf(many)?.TextureRepeat == TextureRepeatEnum.Disabled, $"the {many} sheet repeats: what is at one edge shows beside what is at the other");
            }

            Want(RoofTextureOf(RoofMaterial.Shingle)?.TextureRepeat == TextureRepeatEnum.ParentNode, "a shingle roof's painting is told not to repeat");
            Image? home = Read(RoofMaterial.HomeThings);
            foreach ((HomeThing thing, int margin) in new[] { (HomeThing.Bench, 8), (HomeThing.Sundial, 40) })
            {
                var box = new Rect2I((Vector2I)HomeThingBox(thing).Position, (Vector2I)HomeThingBox(thing).Size);
                Rect2I round = box.Grow(margin);
                bool clear = home is not null, there = false;
                for (int x = round.Position.X; home is not null && x < round.End.X; x++)
                {
                    for (int y = round.Position.Y; y < round.End.Y; y++)
                    {
                        bool inked = home.GetPixel(Mathf.PosMod(x, 1024), Mathf.PosMod(y, 1024)).A > 0.1f;
                        there |= inked && box.HasPoint(new Vector2I(x, y));
                        clear &= !inked || box.HasPoint(new Vector2I(x, y));
                    }
                }

                if (thing == HomeThing.Sundial)
                {
                    Want(new[] { 0, 126 }.All(x => new[] { 0, 126 }.All(y => home!.GetPixel(box.Position.X + x, box.Position.Y + y).A < 0.1f && home.GetPixel(box.Position.X + (x == 0 ? 6 : 120), box.Position.Y + (y == 0 ? 24 : 102)).A < 0.1f)),
                        "a scrap of another painting is in a corner of the sundial's box");
                }

                Want(clear && there, $"the {thing} is {(there ? "crowded by another painting on its sheet" : "not where its box is")}");
            }

            const int fine = 40;
            Color At(RoofPiece p, float along, float down)
            {
                Vector2 uv = p.Uvs![0] + ((p.Uvs[1] - p.Uvs[0]) * along) + ((p.Uvs[3] - p.Uvs[0]) * down);
                return image.GetPixel(Mathf.Clamp((int)(uv.X * 1024f), 0, 1023), Mathf.Clamp((int)(uv.Y * 1024f), 0, 1023));
            }

            List<Vector2> Solid(RoofPiece p)
            {
                var on = new List<Vector2>();
                for (int i = 0; i < fine * fine; i++)
                {
                    float u = ((i % fine) + 0.5f) / fine, v = ((i / fine) + 0.5f) / fine;
                    if (At(p, u, v).A > 0.5f)
                    {
                        on.Add(p.Points[0] + ((p.Points[1] - p.Points[0]) * u) + ((p.Points[3] - p.Points[0]) * v));
                    }
                }

                return on;
            }

            bool Painted(RoofPiece p) => p.Kind == RoofPieceKind.Textured && p.Material == RoofMaterial.WorkshopThings;

            float Share(RoofPiece p, Func<Color, bool> of)
            {
                List<Color> seen = Enumerable.Range(0, fine * fine).Select(i => At(p, ((i % fine) + 0.5f) / fine, ((i / fine) + 0.5f) / fine)).Where(c => c.A > 0.5f).ToList();
                return seen.Count == 0 ? 0f : seen.Count(of) / (float)seen.Count;
            }

            List<RoofPiece> Laid(Action<YardKit> lay)
            {
                var pieces = new List<RoofPiece>();
                lay(new YardKit(pieces, new RoofFrame(Vector2.Zero, 0, 1f)));
                return pieces;
            }

            // (b) Each alone: how many paintings, how wide and deep the first one's solid pixels are, and how much of it is its own colour.
            bool Iron(Color c) => c.B >= c.R && c.Luminance < 0.6f;
            bool Rust(Color c) => c.R > c.B + 0.15f && c.R < 0.85f;
            bool Fire(Color c) => c.R > 0.85f && c.G > 0.4f && c.B < 0.4f;
            bool Red(Color c) => c.R > c.G + 0.25f && c.R > c.B + 0.25f && c.G < 0.45f;
            bool Blue(Color c) => c.B > c.R + 0.15f;
            bool Pale(Color c) => c.Luminance > 0.75f;
            bool Stone(Color c) => c.Luminance > 0.55f && Mathf.Abs(c.R - c.B) < 0.2f;
            bool Wood(Color c) => c.R > c.B + 0.1f;
            bool Green(Color c) => c.G > c.R + 0.06f && c.G > c.B;
            bool Violet(Color c) => c.B > c.G + 0.1f && c.R > c.G;
            bool Orange(Color c) => c.R > 0.8f && c.G is > 0.4f and < 0.75f && c.B < 0.3f;
            bool Plum(Color c) => c.R > c.G + 0.12f && c.B > c.G + 0.05f;
            Action<YardKit> Bed(int nth) => k => HerbBed(k, "herb bed", WorkshopThing.Sage + nth, Vector2.Zero, 0f, 0.5f);
            Action<YardKit> Ill(bool taken, bool tended, bool fevered) => k => SickBed(k, new Vector2(-0.2f, 0f), new Vector2(0.2f, 0f), 0.4f, 0.24f, WardBlankets[1], taken, tended, 1f, fevered, 0);
            foreach ((string what, Action<YardKit> lay, string part, int paintings, float wide, float deep, Func<Color, bool> own, float least, float most) in new (string, Action<YardKit>, string, int, float, float, Func<Color, bool>, float, float)[]
            {
                ("a mine's tub", k => MineYard(k, new YardLayout(Vector2.Zero, 0.4f, 0.4f, Vector2.Zero, Vector2.Right, 0.215f, 0.5f, 0f), false), "tub", 1, 0.27f, 0.21f, Iron, 0.7f, 1f),
                ("a mine's full tub", k => MineYard(k, new YardLayout(Vector2.Zero, 0.4f, 0.4f, Vector2.Zero, Vector2.Right, 0.215f, 0.5f, 0f), true), "full tub", 1, 0.27f, 0.21f, Rust, 0.1f, 0.5f),
                ("a heap of ore", k => MineYard(k, new YardLayout(Vector2.Zero, 0.4f, 0.4f, Vector2.Zero, Vector2.Right, 0.215f, 0.5f, 0f), true), "ore", 1, 0.32f, 0.27f, Rust, 0.5f, 1f),
                ("a mine's rails", k => MineYard(k, new YardLayout(Vector2.Zero, 0.4f, 0.4f, Vector2.Zero, Vector2.Right, 0.215f, 0.5f, 0f), false), "rails", 1, 0.44f, 0.17f, Wood, 0.4f, 1f),
                ("an oven", k => Oven(k, Vector2.Zero, 0.2f, false), "oven", 1, 0.43f, 0.44f, Fire, 0f, 0.002f),
                ("a lit oven", k => Oven(k, Vector2.Zero, 0.2f, true), "lit oven", 1, 0.43f, 0.44f, Fire, 0.008f, 0.1f),
                ("a line of cloth", k => ClothLine(k, Vector2.Zero, new Vector2(0.6f, 0f), true), "cloth", 1, 0.65f, 0.19f, Red, 0.15f, 0.45f),
                ("a line of cloth's blue", k => ClothLine(k, Vector2.Zero, new Vector2(0.6f, 0f), true), "cloth", 1, 0.65f, 0.19f, Blue, 0.15f, 0.45f),
                ("a bare line", k => ClothLine(k, Vector2.Zero, new Vector2(0.6f, 0f), false), "cloth line", 1, 0.65f, 0.06f, Pale, 0f, 1f),
                ("two sacks of wool", k => Bales(k, Vector2.Zero, Vector2.Down, 2), "bale", 2, 0.17f, 0.11f, Pale, 0.5f, 1f),
                ("a paving", k => Paving(k, Vector2.Zero, 0.66f, 0.155f, 0f), "paving", 2, 0.66f, 0.31f, Stone, 0.6f, 1f),
                ("a path", k => HerbPath(k, new YardLayout(Vector2.Zero, 0.4f, 0.4f, Vector2.Zero, Vector2.Right, 0.92f, 0.47f, 0f), 0f), "garden path", 1, 0.13f, 0.94f, Stone, 0.3f, 0.9f),
                ("a bed of sage", Bed(0), "herb bed", 1, 0.51f, 0.15f, Green, 0.12f, 0.9f),
                ("a bed of lavender", Bed(1), "herb bed", 1, 0.51f, 0.15f, Violet, 0.2f, 0.9f),
                ("a bed of calendula", Bed(2), "herb bed", 1, 0.51f, 0.15f, Orange, 0.15f, 0.9f),
                ("a bed of yarrow", Bed(3), "herb bed", 1, 0.51f, 0.15f, Pale, 0.2f, 0.9f),
                ("a bed of mint", Bed(4), "herb bed", 1, 0.51f, 0.15f, Green, 0.35f, 0.9f),
                ("a bed of borage", Bed(5), "herb bed", 1, 0.51f, 0.15f, Blue, 0.2f, 0.9f),
                ("a bare bed", k => HerbBed(k, "bare", WorkshopThing.BareBed, Vector2.Zero, 0f, 0.5f), "bare", 1, 0.51f, 0.15f, Green, 0f, 0.005f),
                ("a bed of seedlings", k => HerbBed(k, "seedlings", WorkshopThing.SeededBed, Vector2.Zero, 0f, 0.5f), "seedlings", 1, 0.51f, 0.15f, Green, 0.05f, 0.4f),
                ("a length of wattle", k => HerbWattle(k, new[] { (Vector2.Zero, new Vector2(0.72f, 0f)) }), "wattle", 2, 0.37f, 0.03f, Wood, 0.6f, 1f),
                ("a rack of herbs", k => HerbRack(k, Vector2.Zero, 0f, 0.46f, true), "drying rack hung", 1, 0.48f, 0.19f, Green, 0.1f, 0.9f),
                ("a bare rack", k => HerbRack(k, Vector2.Zero, 0f, 0.46f, false), "drying rack", 1, 0.48f, 0.1f, Green, 0f, 0.005f),
                ("a shelf of five jars", k => RemedyShelf(k, Vector2.Zero, 0f, 5), "remedy", 5, 0.09f, 0.09f, Plum, 0.1f, 0.9f),
                ("a line of sheets", k => WardSheets(k, Vector2.Zero, new Vector2(0.8f, 0f)), "sheet", 1, 0.84f, 0.18f, Pale, 0.6f, 1f),
                ("a bed", Ill(false, false, false), "bed", 1, 0.41f, 0.25f, Pale, 0.5f, 0.95f),
                ("a taken bed", Ill(true, false, false), "blanket", 1, 0.25f, 0.23f, Pale, 0.7f, 1f),
                ("a tended bed", Ill(true, true, false), "bedside remedy", 1, 0.06f, 0.06f, Plum, 0.1f, 0.9f),
                ("a damp cloth", Ill(true, false, true), "damp cloth", 1, 0.04f, 0.08f, Pale, 0.5f, 1f),
            })
            {
                List<RoofPiece> laid = Laid(lay);
                RoofPiece[] done = laid.Where(p => p.Part == part && Painted(p)).ToArray();
                Want(done.Length == paintings && laid.All(p => Painted(p) || p.Part.EndsWith(" shadow", StringComparison.Ordinal)), $"{what} is {done.Length} paintings of its {part} among {laid.Count} pieces (want {paintings}, and nothing drawn but shade)");
                if (done.Length == 0)
                {
                    continue;
                }

                List<Vector2> solid = Solid(done[0]);
                float Across(Func<Vector2, float> axis) => solid.Count == 0 ? 0f : solid.Max(axis) - solid.Min(axis) + (done[0].Points.Max(axis) - done[0].Points.Min(axis)) / fine;
                Want(Mathf.Abs(Across(p => p.X) - wide) < 0.025f && Mathf.Abs(Across(p => p.Y) - deep) < 0.025f, $"{what} is {Across(p => p.X):F2} by {Across(p => p.Y):F2} tiles (want {wide} by {deep})");
                float share = Share(done[0], own);
                Want(share >= least && share <= most, $"{what} shows {share:P1} of its own colour (want {least:P1} to {most:P0})");
            }

            // A blanket and a face are painted pale and take their colour here: six blankets, and a fevered face redder than a well one.
            Want(WardBlankets.Select(b => Laid(k => SickBed(k, new Vector2(-0.2f, 0f), new Vector2(0.2f, 0f), 0.4f, 0.24f, b, true, false, 1f, false, 0)).First(p => p.Part == "blanket").Colour).Distinct().Count() == 6, "the ward's six blankets are not six colours");
            Color FaceOf(bool fevered) => Laid(Ill(true, false, fevered)).First(p => p.Part == "sleeper head").Colour;
            Want(FaceOf(true).R - FaceOf(true).G > FaceOf(false).R - FaceOf(false).G, "a fevered face is no redder than a well one");

            // The boards run on: the pieces of a floor meet, and cover all of it, whatever its shape.
            Vector2[] room = { new(-1.2f, -0.5f), new(1.3f, -0.45f), new(1.1f, 0.6f), new(-1.3f, 0.4f) };
            RoofPiece[] floor = Laid(k => WardBoards(k, "ward floor", room, new Vector2(0.1f, 0f), Vector2.Right)).ToArray();
            Rect2 boards = WorkshopThingBox(WorkshopThing.WardBoards);
            float worst = floor.Max(p => Enumerable.Range(1, p.Points.Length - 1).Max(i =>
            {
                Vector2 step = p.Points[i] - p.Points[0], painted = (p.Uvs![i] - p.Uvs[0]) * 1024f;
                return new Vector2((step.X * 512f) - painted.X, (step.Y * 200f / 0.39f) - painted.Y).Length();
            }));
            Want(floor.All(Painted) && Mathf.Abs(floor.Sum(p => AreaInside(p.Points)) - AreaInside(room)) < 0.005f && worst < 0.5f && floor.All(p => p.Uvs!.All(u => boards.Grow(0.1f).HasPoint(u * 1024f))),
                $"a floor of {AreaInside(room):F2} tiles is laid in {floor.Length} pieces of {floor.Sum(p => AreaInside(p.Points)):F2}, its boards out by {worst:F1} pixels");

            // (c), (d) The yards as they stand.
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

            string[] old = { "rails sleeper", "tub ore", "oven mouth", "cloth line post", "herb", "herb bundle", "remedy cover", "sheet line", "sheet line post", "ward boards", "stove", "stove glow", "pillow", "bed sheet", "sleeper", "blanket turned", "bedside remedy cover" };
            var ownParts = new HashSet<string>
            {
                "ore", "rails", "tub", "full tub", "oven", "lit oven", "cloth", "cloth line", "bale", "paving", "garden path", "herb bed", "wattle", "drying rack hung", "remedy", "remedy shelf", "sheet",
                "ward floor", "bed", "blanket", "blanket folded", "sleeper head", "sleeper hair", "stool", "bedside remedy",
            };

            // What lies on what it belongs on: the tub on its rails, a jar on its shelf, who lies in a bed.
            bool Belongs(string a, string b)
            {
                bool Both(string on, params string[] under) => (a == on && under.Contains(b)) || (b == on && under.Contains(a));
                return a == b && a is "wattle" or "paving" or "ward floor" or "remedy" || Both("rails", "tub", "full tub") || Both("remedy", "remedy shelf") || Both("bed", "blanket", "blanket folded", "sleeper head", "sleeper hair")
                    || Both("sleeper head", "sleeper hair", "blanket") || Both("bedside remedy", "stool") || a == "ward floor" || b == "ward floor";
            }

            int yards = 0;
            foreach ((string what, RoofLook look, float w, float d, string[] always, string[] idle, string[] busy) in new (string, RoofLook, float, float, string[], string[], string[])[]
            {
                ("mine", RoofOf(JobKind.Miner), 1.6f, 0.8f, new[] { "rails" }, new[] { "tub" }, new[] { "full tub", "ore" }),
                ("bakery", RoofOf(JobKind.Baker), 1.6f, 0.8f, Array.Empty<string>(), new[] { "oven" }, new[] { "lit oven" }),
                ("tailor", RoofOf(JobKind.Tailor), 1.6f, 0.8f, Array.Empty<string>(), new[] { "cloth line" }, new[] { "cloth", "bale" }),
                ("library", RoofOf(BuildingKind.Library), 1.6f, 1.6f, new[] { "paving" }, Array.Empty<string>(), Array.Empty<string>()),
                ("town hall", RoofOf(BuildingKind.TownHall), 2.85f, 1.9f, new[] { "paving" }, Array.Empty<string>(), Array.Empty<string>()),
                ("herbalist", RoofOf(JobKind.Herbalist), 1.6f, 1.6f, new[] { "garden path", "herb bed", "wattle", "drying rack hung" }, Array.Empty<string>(), new[] { "remedy", "remedy shelf" }),
                ("infirmary", InfirmaryLook, 2.4f, 1.6f, Array.Empty<string>(), Array.Empty<string>(), new[] { "remedy", "remedy shelf", "sheet", "ward floor", "bed", "blanket", "blanket folded", "sleeper head", "sleeper hair", "stool", "bedside remedy" }),
            })
            {
                for (int version = 0; version < VersionsOfAKind; version++)
                {
                    foreach (Compass side in new[] { Compass.North, Compass.East, Compass.South, Compass.West })
                    {
                        foreach (float end in new[] { -1f, 1f })
                        {
                            float farX = (w / 0.8f / 2f) - 0.5f, farY = (d / 0.8f / 2f) - 0.5f;
                            var tile = side switch
                            {
                                Compass.North => new Vector2(end * farX, -farY),
                                Compass.South => new Vector2(end * farX, farY),
                                Compass.East => new Vector2(farX, end * farY),
                                _ => new Vector2(-farX, end * farY),
                            };
                            var door = new Door(default, default, side, Compass.North, DoorBlock.None, default, false);
                            foreach (bool working in new[] { false, true })
                            {
                                YardState state = !working ? default : look == InfirmaryLook ? WardState(5, 4, 2) : new YardState(Stock: 3, Working: true);
                                List<RoofPiece> drawn = RoofDrawing(look, Vector2.Zero, w, d, 0, Colors.White, 1f, door, tile, 4, false, state, null, GroundOf(version));
                                string where = $"the {what}'s version {version + 1}, its door {side} at {tile}, {(working ? "at work" : "idle")}";
                                yards++;
                                RoofPiece[] things = drawn.Where(Painted).ToArray();
                                string[] there = things.Select(p => p.Part).Distinct().OrderBy(p => p, StringComparer.Ordinal).ToArray();
                                string[] want = always.Concat(working ? busy : idle).OrderBy(p => p, StringComparer.Ordinal).ToArray();
                                Want(there.SequenceEqual(want), $"{where}: painted there are {string.Join(", ", there)} (want {string.Join(", ", want)})");
                                int herbs = things.Where(p => p.Part == "herb bed").Select(p => p.Uvs![0]).Distinct().Count();
                                Want(what != "herbalist" || herbs == 6, $"{where}: its beds hold {herbs} herbs (want six)");
                                string[] drawnStill = drawn.Where(p => old.Contains(p.Part) || (ownParts.Contains(p.Part) && p.Kind == RoofPieceKind.Fill)).Select(p => p.Part).Distinct().ToArray();
                                Want(drawnStill.Length == 0, $"{where}: {string.Join(", ", drawnStill)} still drawn");

                                RoofPiece? step = drawn.LastOrDefault(p => p.Part == "step" && p.Kind == RoofPieceKind.Textured);
                                RoofPiece[] benches = drawn.Where(p => p.Part is "bench" or "sundial" or "oven wood" && p.Kind == RoofPieceKind.Textured).ToArray();
                                RoofPiece[] quads = things.Where(p => p.Part is not ("ward floor" or "paving")).ToArray();
                                List<Vector2>[] solid = quads.Select(Solid).ToArray();
                                for (int i = 0; i < quads.Length; i++)
                                {
                                    float Over(Func<Vector2, bool> on) => solid[i].Count(on) / (float)Mathf.Max(1, solid[i].Count);
                                    float under = step is null || quads[i].Part == "garden path" ? 0f : Over(q => Geometry2D.IsPointInPolygon(q, step.Points));
                                    Want(under < 0.02f, $"{where}: its doorstep lies over {under:P0} of its {quads[i].Part}");
                                    foreach (RoofPiece bench in benches)
                                    {
                                        float on = Over(q => Geometry2D.IsPointInPolygon(q, bench.Points));
                                        Want(on < 0.01f, $"{where}: {on:P0} of its {quads[i].Part} lies with its {bench.Part}");
                                    }

                                    for (int j = 0; j < quads.Length; j++)
                                    {
                                        if (i != j && !Belongs(quads[i].Part, quads[j].Part))
                                        {
                                            float over = Over(q => On(quads[j], q));
                                            Want(over < 0.01f, $"{where}: {over:P0} of its {quads[i].Part} lies with its {quads[j].Part}");
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            }

            // Whether a painting is solid at a point.
            bool On(RoofPiece p, Vector2 q)
            {
                Vector2 a = p.Points[1] - p.Points[0], b = p.Points[3] - p.Points[0], d = q - p.Points[0];
                float along = d.Dot(a) / a.LengthSquared(), down = d.Dot(b) / b.LengthSquared();
                return along is >= 0f and < 1f && down is >= 0f and < 1f && At(p, along, down).A > 0.5f;
            }

            return faults.Count == 0
                ? $"[widths] workshop things: ✅ the sheet there and mipmapped, its thirty-five boxes clear of its edge and apart; an oven cold and lit, cloth and a bare line, wool, flagstones, a path, six beds each its own herb, a bed bare and in seedlings, wattle, a rack hung and bare, jars, sheets and a bed free, taken, tended and fevered each its own painting, its size and its own colour; a floor of any shape covered, its boards running on; in {yards} yards — a mine, a bakery, a tailor, a library, a town hall, a herbalist and an infirmary, three versions, eight doors, at work and idle — all of it painted and none of it drawn, the ore, the fire, the cloth and the wool only at work, no doorstep over any of it and nothing on what it does not belong on; no sheet of many things repeats, and nothing crowds the bench or the sundial on theirs"
                : "[widths] workshop things: ⛔ " + string.Join("; ", faults);
        }
        catch (Exception e)
        {
            return $"[widths] workshop things: ⛔ threw {e.GetType().Name}: {e.Message}";
        }
    }
}
