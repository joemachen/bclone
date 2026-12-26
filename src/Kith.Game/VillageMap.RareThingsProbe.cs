using Godot;
using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

/// <summary>The probe's <c>rare things:</c> line (A649).</summary>
public partial class VillageMap
{
    /// <summary>
    /// ⭐ What stands in the rarer yards is painted, and nothing lies on anything else (A649, <c>awaiting-paint.md §8</c>). Every
    /// expectation is written here, off the sheet Joe approved, never read back from the code's lists (art traps 17, 25): (a) the sheet
    /// there, 1024 square and mipmapped, its twenty boxes on it and apart; (b) each thing, laid alone, one painting beside its shade, its
    /// solid pixels as large as they were approved, a point on it its own colour; (c) the yards themselves, all three versions, the door on
    /// all four sides and at each end of a wall, stocked and empty: everything there a painting, none drawn; (d) read through the paintings'
    /// own solid pixels: no doorstep over any of it, and a tavern's, a brewery's, a playground's and a barn's things clear of one another;
    /// (e) the rope and the snow: strips that repeat, the rope's lay never stretched; the fold's hurdles whole panels; (f) the boat's stakes
    /// off the trading post when there is bank beside it.
    /// </summary>
    /// <remarks>⚠️ Nothing is drawn headless (D340): the look is the pictures'.</remarks>
    internal string TheRareThingsHold()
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

            Texture2D? sheet = RoofTextureOf(RoofMaterial.RareThings)?.DiffuseTexture;
            Image? image = sheet?.GetImage();
            if (sheet?.ResourcePath != "res://textures/buildings/rare_things.png" || image is null || image.GetWidth() != 1024 || image.GetHeight() != 1024 || !image.HasMipmaps())
            {
                return $"[widths] rare things: ⛔ the sheet is {(image is null ? "missing" : $"{sheet!.ResourcePath}, {image.GetWidth()} × {image.GetHeight()}, mipmaps {image.HasMipmaps()}")} (want rare_things.png, 1024 square, mipmapped)";
            }

            if (image.IsCompressed())
            {
                image.Decompress();
            }

            RareThing[] every = Enum.GetValues<RareThing>();
            Want(every.Length == 20, $"{every.Length} things on the sheet (want 20)");
            foreach (RareThing a in every)
            {
                Want(new Rect2(0, 0, 1024, 1024).Encloses(RareThingBox(a)) && !every.Any(b => b > a && RareThingBox(a).Intersects(RareThingBox(b))), $"the {a}'s box runs off the sheet or over another");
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

            bool Painted(RoofPiece p) => p.Kind == RoofPieceKind.Textured && p.Material == RoofMaterial.RareThings;

            // (b) Each alone: how many paintings, how wide and deep its solid pixels are, a point on it (of its box) and the colour there.
            bool Wood(Color c) => c.R > c.B + 0.1f && c.R < 0.8f;
            bool Hay(Color c) => c.R > 0.6f && c.B < 0.55f;
            bool Mud(Color c) => c.R > c.B && c.R is > 0.3f and < 0.65f;
            bool White(Color c) => c.Luminance > 0.8f;
            bool Red(Color c) => c.R > c.G + 0.2f;
            bool Gold(Color c) => c.R > c.B + 0.25f && c.G > c.B + 0.1f;
            bool Dark(Color c) => c.Luminance < 0.5f && c.R >= c.B;
            foreach ((string what, Action<YardKit> lay, int paintings, float wide, float deep, Func<Color, bool>? shows, float x, float y) in new (string, Action<YardKit>, int, float, float, Func<Color, bool>?, float, float)[]
            {
                ("a sty", k => Sty(k, Vector2.Zero, 0f), 1, 0.72f, 0.64f, Mud, 0.7f, 0.55f),
                ("a coop", k => Coop(k, Vector2.Zero, 0f), 1, 0.66f, 0.38f, Hay, 0.3f, 0.25f),
                ("a shut copper", k => CopperVessel(k, Vector2.Zero, 0.15f, false), 1, 0.38f, 0.38f, Wood, 0.6f, 0.3f),
                ("an open copper", k => CopperVessel(k, Vector2.Zero, 0.15f, true), 1, 0.38f, 0.4f, Dark, 0.62f, 0.62f),
                ("a mash tun", k => MashTun(k, Vector2.Zero, 0.085f), 1, 0.17f, 0.17f, Gold, 0.5f, 0.5f),
                ("a stillage", k => Stillage(k, Vector2.Zero, 0f), 1, 0.39f, 0.19f, Wood, 0.4f, 0.4f),
                ("a cask", k => CaskLying(k, "ale", Vector2.Zero, 0f, 0.17f), 1, 0.17f, 0.11f, Wood, 0.4f, 0.4f),
                ("a table", k => Trestle(k, Vector2.Zero, 0f), 1, 0.48f, 0.4f, Wood, 0.45f, 0.5f),
                ("a pot", k => PotOnTheFire(k, Vector2.Zero), 1, 0.25f, 0.26f, null, 0f, 0f),
                ("a sign", k => HangingSign(k, Vector2.Zero, Vector2.Right, Vector2.Down), 1, 0.31f, 0.23f, Red, 0.28f, 0.8f),
                ("a hopscotch", k => Hopscotch(k, Vector2.Zero, 0f), 1, 0.75f, 0.23f, null, 0f, 0f),
                ("a hoop", k => Hoop(k, Vector2.Zero, 0f), 1, 0.39f, 0.2f, null, 0f, 0f),
                ("a ball", k => LeatherBall(k, Vector2.Zero), 1, 0.08f, 0.08f, Red, 0.6f, 0.6f),
                ("a bell", k => SchoolBell(k, Vector2.Zero, 0f), 1, 0.31f, 0.23f, null, 0f, 0f),
                ("a hay rack", k => HayRack(k, Vector2.Zero, 0f), 1, 0.45f, 0.16f, null, 0f, 0f),
                ("three barrels of pork", k => SaltBarrels(k, Vector2.Zero, 0f, 3), 3, 0.16f, 0.16f, null, 0f, 0f),
                ("four baskets of eggs", k => EggBaskets(k, Vector2.Zero, 0f, 4), 4, 0.17f, 0.17f, null, 0f, 0f),
                ("two fleeces", k => Fleeces(k, Vector2.Zero, 0f, 2, 3), 2, 0f, 0f, White, 0.45f, 0.5f),
            })
            {
                var laid = new List<RoofPiece>();
                lay(new YardKit(laid, new RoofFrame(Vector2.Zero, 0, 1f)));
                RoofPiece[] done = laid.Where(Painted).ToArray();
                Want(done.Length == paintings && laid.All(p => Painted(p) || p.Part.EndsWith(" shadow", StringComparison.Ordinal)), $"{what} is {done.Length} paintings among {laid.Count} pieces (want {paintings}, and its shade)");
                if (done.Length == 0)
                {
                    continue;
                }

                List<Vector2> solid = Solid(done[0]);
                float across = solid.Count == 0 ? 0f : solid.Max(p => p.X) - solid.Min(p => p.X) + (done[0].Points[0].DistanceTo(done[0].Points[1]) / fine), down = solid.Count == 0 ? 0f : solid.Max(p => p.Y) - solid.Min(p => p.Y) + (done[0].Points[0].DistanceTo(done[0].Points[3]) / fine);
                Want(wide == 0f || (Mathf.Abs(across - wide) < 0.03f && Mathf.Abs(down - deep) < 0.03f), $"{what} is {across:F2} by {down:F2} tiles (want {wide} by {deep})");
                Color seen = shows is null ? default : At(done[0], x, y);
                Want(shows is null || (seen.A > 0.9f && shows(seen)), $"{what} shows {seen.ToHtml()} at {x}, {y} of its box");
            }

            // The sign's arm starts at the wall whichever way out is: laid the other way out, the painting is its own mirror, never turned over.
            Vector2[] Sign(Vector2 outward)
            {
                var laid = new List<RoofPiece>();
                HangingSign(new YardKit(laid, new RoofFrame(Vector2.Zero, 0, 1f)), Vector2.Zero, Vector2.Right, outward);
                return laid.First(Painted).Points;
            }

            Want(Sign(Vector2.Down).Zip(Sign(Vector2.Up)).All(z => z.First.DistanceTo(new Vector2(z.Second.X, -z.Second.Y)) < 1e-3f), "a sign on the wall's other side is not the first one's mirror: its arm hangs out from the board");

            // A box holds what it is called: the lid off one barrel shows red joints, a shut one none; the wort is not the lid; the goats' rack holds hay.
            float Share(RareThing thing, Func<Color, bool> of)
            {
                var laid = new List<RoofPiece>();
                RareQuad(new YardKit(laid, new RoofFrame(Vector2.Zero, 0, 1f)), "x", thing, Vector2.Zero, 0f, 500f);
                var seen = Enumerable.Range(0, fine * fine).Select(i => At(laid[0], ((i % fine) + 0.5f) / fine, ((i / fine) + 0.5f) / fine)).Where(c => c.A > 0.5f).ToList();
                return seen.Count == 0 ? 0f : seen.Count(of) / (float)seen.Count;
            }

            bool Joint(Color c) => c.R > c.G + 0.2f && c.B > 0.3f && c.R > 0.6f;
            bool Straw(Color c) => c.R > 0.7f && c.B < 0.5f && c.G > 0.5f;
            Want(Share(RareThing.OpenPork, Joint) > 0.06f && Share(RareThing.Pork, Joint) < 0.02f, $"red joints are {Share(RareThing.OpenPork, Joint):P0} of an open barrel and {Share(RareThing.Pork, Joint):P0} of a shut one");
            Want(Share(RareThing.HayRack, Straw) > 0.12f && Share(RareThing.Eggs, White) > 0.08f && Share(RareThing.Fleece, White) > 0.5f,
                $"hay is {Share(RareThing.HayRack, Straw):P0} of the rack, eggs {Share(RareThing.Eggs, White):P0} of a basket, white {Share(RareThing.Fleece, White):P0} of a fleece");
            Want(Share(RareThing.Stake, Wood) > 0.3f && RareThingBox(RareThing.Stake).Size == new Vector2(100f, 100f), "the boat's stake is not timber");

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

            string[] old = { "copper setting", "wort", "paddle", "copper lid", "trestle bench", "cup", "sign arm", "sign tankard", "pot tripod", "pot embers", "hopscotch home", "pebble", "hoop stick", "bell post", "bell beam", "sty shelter", "wattle", "coop thatch", "coop ladder", "hay rack slats", "barrel hoop", "pork", "egg" };
            int yards = 0;
            RoofLook barn = RoofOf(StoreKind.Barn)!.Value;
            foreach ((string what, RoofLook look, float w, float d, byte herd, string[] always, string[] stocked) in new (string, RoofLook, float, float, byte, string[], string[])[]
            {
                ("brewery", RoofOf(JobKind.Brewer), 1.6f, 0.8f, 0, new[] { "mash tun", "stillage" }, new[] { "open copper" }),
                ("tavern", RoofOf(JobKind.TavernKeeper), 1.6f, 1.6f, 0, new[] { "trestle", "sign" }, new[] { "ale", "pot" }),
                ("school", RoofOf(JobKind.Teacher), 1.6f, 1.6f, 0, new[] { "hopscotch", "hoop", "ball", "bell" }, Array.Empty<string>()),
                ("barn of pigs", barn, 2.4f, 1.6f, FarmyardSty, new[] { "sty" }, new[] { "hay rick", "open salt barrel", "salt barrel" }),
                ("barn of hens", barn, 2.4f, 1.6f, FarmyardCoop, new[] { "coop" }, new[] { "hay rick", "egg basket" }),
                ("barn of goats", barn, 2.4f, 1.6f, FarmyardRack, new[] { "hay rack", "trough" }, new[] { "hay rick", "fleece" }),
                ("barn of sheep", barn, 2.4f, 1.6f, 0, new[] { "trough" }, new[] { "hay rick", "fleece" }),
            })
            {
                for (int version = 0; version < VersionsOfAKind; version++)
                {
                    foreach (Compass side in new[] { Compass.North, Compass.East, Compass.South, Compass.West })
                    {
                        foreach (float end in new[] { -1f, 1f })
                        {
                            // The door's tile: at one end or the other of its wall, or in the middle of a barn's odd one's.
                            float farX = (w / 0.8f / 2f) - 0.5f, farY = (d / 0.8f / 2f) - 0.5f;
                            var tile = side switch
                            {
                                Compass.North => new Vector2(end * farX, -farY),
                                Compass.South => new Vector2(end * farX, farY),
                                Compass.East => new Vector2(farX, end * farY),
                                _ => new Vector2(-farX, end * farY),
                            };
                            var door = new Door(default, default, side, Compass.North, DoorBlock.None, default, false);
                            foreach (byte level in new byte[] { 0, 1, 4 })
                            {
                                var state = new YardState(Stock: level, Stock2: level, Working: level > 0, Herd: herd);
                                List<RoofPiece> drawn = RoofDrawing(look, Vector2.Zero, w, d, 0, Colors.White, 1f, door, tile, 4, false, state, null, GroundOf(version));
                                string where = $"the {what}'s version {version + 1}, its door {side} at {tile}, level {level}";
                                yards++;
                                string[] want = level == 0 ? always : always.Concat(stocked).Where(p => p != "salt barrel" || level > 1).ToArray();
                                foreach (string part in want)
                                {
                                    RoofPiece[] of = drawn.Where(p => p.Part == part).ToArray();
                                    Want(of.Length > 0 && of.All(p => p.Kind == RoofPieceKind.Textured), $"{where}: its {part} is {(of.Length == 0 ? "missing" : "drawn, not painted")}");
                                }

                                Want(!drawn.Any(p => old.Contains(p.Part)), $"{where}: {string.Join(", ", drawn.Where(p => old.Contains(p.Part)).Select(p => p.Part).Distinct())} of the old drawing is still there");
                                Want(level > 0 || !drawn.Any(p => stocked.Contains(p.Part)), $"{where}: stock stands there with none kept");

                                // Clear of the doorstep, of one another and of the rick and trough (the first sheet's, round and long).
                                RoofPiece? step = drawn.LastOrDefault(p => p.Part == "step" && p.Kind == RoofPieceKind.Textured);
                                RoofPiece[] things = drawn.Where(Painted).ToArray();
                                RoofPiece[] others = drawn.Where(p => p.Kind == RoofPieceKind.Textured && p.Part is "hay rick" or "trough").ToArray();
                                List<Vector2>[] solid = things.Select(Solid).ToArray();
                                for (int i = 0; i < things.Length; i++)
                                {
                                    float Over(Func<Vector2, bool> on) => solid[i].Count(on) / (float)Mathf.Max(1, solid[i].Count);
                                    float under = step is null ? 0f : Over(q => Geometry2D.IsPointInPolygon(q, step.Points));
                                    Want(under < 0.02f, $"{where}: its doorstep lies over {under:P0} of its {things[i].Part}");
                                    for (int j = 0; j < things.Length; j++)
                                    {
                                        float over = i == j ? 0f : Over(q => On(things[j], q, p => At(things[j], p.X, p.Y).A > 0.5f));
                                        Want(over < 0.01f, $"{where}: {over:P0} of its {things[i].Part} lies with its {things[j].Part}");
                                    }

                                    foreach (RoofPiece other in others)
                                    {
                                        float over = Over(q => On(other, q, p => other.Part == "hay rick" ? p.DistanceTo(new Vector2(0.5f, 0.5f)) < 0.45f : p.Y is > 0.2f and < 0.8f && p.X is > 0.05f and < 0.95f));
                                        Want(over < 0.01f, $"{where}: {over:P0} of its {things[i].Part} lies with its {other.Part}");
                                    }
                                }
                            }
                        }
                    }
                }
            }

            // Where a point falls in a painting's own box, and whether that place of it counts.
            static bool On(RoofPiece p, Vector2 q, Func<Vector2, bool> counts)
            {
                Vector2 a = p.Points[1] - p.Points[0], b = p.Points[3] - p.Points[0], d = q - p.Points[0];
                var at = new Vector2(d.Dot(a) / a.LengthSquared(), d.Dot(b) / b.LengthSquared());
                return at.X is >= 0f and < 1f && at.Y is >= 0f and < 1f && counts(at);
            }

            // (e) The strips.
            Want(ThePaintedRope() is { DiffuseTexture: Texture2D rope, TextureRepeat: TextureRepeatEnum.Enabled } && rope.GetWidth() == 448 && rope.GetHeight() == 32 && rope.GetImage()?.HasMipmaps() == true,
                "the rope's painting is missing, not 448 × 32, does not repeat, or has no mipmaps");
            foreach ((Vector2 from, Vector2 to) in new[] { (new Vector2(2f, 2f), new Vector2(2.4f, 3.3f)), (new Vector2(5f, 1f), new Vector2(4.6f, 1.4f)) })
            {
                (Vector2[] p, Vector2[] uv, int[] ix) = RopeStrip(from, to);
                Vector2 Mid(int i) => (p[i * 2] + p[(i * 2) + 1]) / 2f;
                int last = (p.Length / 2) - 1;
                float worst = Enumerable.Range(1, last).Max(i => Mathf.Abs((Mid(i).DistanceTo(Mid(i - 1)) / 1.1375f) - (uv[i * 2].X - uv[(i - 1) * 2].X)));
                float width = Enumerable.Range(0, last + 1).Max(i => Mathf.Abs(p[i * 2].DistanceTo(p[(i * 2) + 1]) - 0.084f));
                Want(Mid(0).DistanceTo(from) < 1e-3f && Mid(last).DistanceTo(to) < 1e-3f && worst < 1e-3f && width < 1e-3f && ix.Length == last * 6 && ix.Max() == p.Length - 1,
                    $"a rope from {from} to {to} runs {Mid(0)} to {Mid(last)}, its lay stretched by {worst:F4}, its width out by {width:F4}");
            }

            foreach ((Vector2 from, Vector2 to, float panels) in new[] { (new Vector2(4f, 2f), new Vector2(1f, 2f), 4f), (new Vector2(3f, 1f), new Vector2(3f, 2.6f), 2f), (new Vector2(0f, 0f), new Vector2(0.2f, 0f), 1f) })
            {
                (Vector2[] p, Vector2[] uv) = FoldHurdle(from, to);
                Vector2 middle = (p[0] + p[2]) / 2f;
                Want(uv[1].X * 4f == panels && middle.DistanceTo((from + to) / 2f) < 0.06f && Mathf.Abs(p[1].DistanceTo(p[2]) - 0.26f) < 1e-3f, $"a hurdle from {from} to {to} is {uv[1].X * 4f} panels about {middle} (want {panels}, on its line, 0.26 wide)");
            }

            // (f) Water above y = 3, a trading post on the bank from x 3.7 to 6: the stakes on land, and off the post, where the nearest bank is under it.
            bool Water(Vector2 q) => q.Y < 3f;
            bool Post(Vector2 q) => q.X is > 3.7f and < 6f && q.Y > 3.05f;
            var berth = new Vector2(5f, 2.3f);
            List<(Vector2 From, Vector2 Stake)> plain = BoatRoute.RopesOf(berth, Vector2.Right, new Vector2(5f, 4f), Water), kept = BoatRoute.RopesOf(berth, Vector2.Right, new Vector2(5f, 4f), Water, built: Post);
            List<(Vector2 From, Vector2 Stake)> hemmed = BoatRoute.RopesOf(berth, Vector2.Right, new Vector2(5f, 4f), Water, built: q => q.Y > 3.05f);
            Want(plain.Count == 2 && plain.Any(r => Post(r.Stake)) && kept.Count == 2 && kept.All(r => !Water(r.Stake) && !Post(r.Stake)),
                $"the boat's stakes stand at {string.Join(", ", kept.Select(r => r.Stake))} (want two, on land, off the post)");
            Want(hemmed.Count == 2 && hemmed.Zip(plain).All(z => z.First.Stake == z.Second.Stake), "with a building all along the bank the boat is not tied where it was");
            foreach ((int turned, float x, bool touches) in new[] { (0, 5.6f, true), (0, 5.7f, false), (45, 5.85f, true), (45, 6.1f, false) })
            {
                var hut = new Footprint { Origin = new Point(Fixed.FromInt(5), Fixed.FromInt(5)), Width = 2, Height = 2, Facing = Angle.FromDegrees(turned) };
                Want(BoatRoute.StakeTouches(hut, new Vector2(x, 4.5f)) == touches, $"a stake at {x} {(touches ? "clears" : "touches")} a two-tile hut turned {turned}° whose side or corner is at {(turned == 0 ? 5.5f : 5.91f)}");
            }

            return faults.Count == 0
                ? $"[widths] rare things: ✅ the sheet there and mipmapped, its twenty boxes apart; a copper shut and open, a mash tun, casks, a table, a sign, a pot, a hopscotch, a hoop, a ball, a bell, a sty, a coop, a hay rack, pork, eggs and fleeces each its own painting, its size and its own colour; in {yards} yards — a brewery, a tavern, a school and a barn of pigs, hens, goats and sheep, three versions, eight doors, three levels of stock — all of it painted and none of it drawn, no doorstep over any of it and nothing on anything else; the rope's lay never stretched, the fold's hurdles whole panels, the boat's stakes off the trading post"
                : "[widths] rare things: ⛔ " + string.Join("; ", faults);
        }
        catch (Exception e)
        {
            return $"[widths] rare things: ⛔ threw {e.GetType().Name}: {e.Message}";
        }
    }
}
