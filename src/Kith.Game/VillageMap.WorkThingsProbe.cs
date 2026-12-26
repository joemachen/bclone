using Godot;
using Kith.Sim.World;

namespace Kith.Game;

/// <summary>The probe's <c>work things:</c> line (A647).</summary>
public partial class VillageMap
{
    /// <summary>
    /// ⭐ What stands in the yards of most villages is painted, and nothing lies on anything else (A647, <c>awaiting-paint.md §8</c>). Every
    /// expectation is written here, off the sheet Joe approved, never read back from the code's lists (art traps 17, 25): (a) the sheet
    /// there, 1024 square and mipmapped, the twenty-five boxes on it and apart; (b) each thing, laid alone, one painting beside its shade,
    /// as large as it was drawn (its solid pixels measured), its middle its own colour; (c) in the yards themselves, all three versions of
    /// each building, its door on all four sides, at work and idle: everything standing there a painting, none drawn; (d) read through the
    /// paintings' own solid pixels: a doorstep over none of it, and a smith's four things, a forager's, a fisher's all clear of one another.
    /// </summary>
    /// <remarks>⚠️ Nothing is drawn headless (D340): the look is the pictures'.</remarks>
    internal string TheWorkThingsHold()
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

            Texture2D? sheet = RoofTextureOf(RoofMaterial.WorkThings)?.DiffuseTexture;
            Image? image = sheet?.GetImage();
            if (sheet?.ResourcePath != "res://textures/buildings/work_things.png" || image is null || image.GetWidth() != 1024 || image.GetHeight() != 1024 || !image.HasMipmaps())
            {
                return $"[widths] work things: ⛔ the sheet is {(image is null ? "missing" : $"{sheet!.ResourcePath}, {image.GetWidth()} × {image.GetHeight()}, mipmaps {image.HasMipmaps()}")} (want work_things.png, 1024 square, mipmapped)";
            }

            if (image.IsCompressed())
            {
                image.Decompress();
            }

            WorkThing[] every = Enum.GetValues<WorkThing>();
            Want(every.Length == 25, $"{every.Length} things on the sheet (want 25)");
            foreach (WorkThing a in every)
            {
                Want(new Rect2(0, 0, 1024, 1024).Encloses(WorkThingBox(a)) && !every.Any(b => b > a && WorkThingBox(a).Intersects(WorkThingBox(b))), $"the {a}'s box runs off the sheet or over another");
            }

            // A painting's solid pixels, where they fall in the yard: read through its own corners.
            const int fine = 32;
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

            bool SolidAt(RoofPiece p, Vector2 q)
            {
                Vector2 a = p.Points[1] - p.Points[0], b = p.Points[3] - p.Points[0], d = q - p.Points[0];
                float u = d.Dot(a) / a.LengthSquared(), v = d.Dot(b) / b.LengthSquared();
                return u is >= 0f and < 1f && v is >= 0f and < 1f && At(p, u, v).A > 0.5f;
            }

            bool Painted(RoofPiece p) => p.Kind == RoofPieceKind.Textured && p.Material == RoofMaterial.WorkThings;

            // (b) Each alone: what it is, how wide and deep its solid pixels are, a point on it (of its box) and the colour there.
            bool Wood(Color c) => c.R > c.B + 0.1f;
            bool Hay(Color c) => c.R > 0.6f && c.B < 0.5f;
            bool Dark(Color c) => c.Luminance < 0.35f;
            bool Stone(Color c) => c.Luminance > 0.55f && Mathf.Abs(c.R - c.B) < 0.17f;
            bool Water(Color c) => c.B > c.R + 0.1f;
            bool Steel(Color c) => c.B >= c.R && c.Luminance is > 0.2f and < 0.8f;
            bool Red(Color c) => c.R > c.G + 0.2f;
            bool Green(Color c) => c.G > c.R + 0.02f && c.G > c.B + 0.1f;
            foreach ((string what, Action<YardKit> lay, int paintings, float wide, float deep, Func<Color, bool>? shows, float x, float y) in new (string, Action<YardKit>, int, float, float, Func<Color, bool>?, float, float)[]
            {
                ("a hide on its frame", k => HideFrame(k, Vector2.Zero, 0f, true), 1, 0.52f, 0.52f, Wood, 0.42f, 0.4f),
                ("an empty frame", k => HideFrame(k, Vector2.Zero, 0f, false), 1, 0.52f, 0.52f, null, 0f, 0f),
                ("a rick", k => HayRick(k, Vector2.Zero, 0.2f), 1, 0.4f, 0.4f, Hay, 0.5f, 0.42f),
                ("charcoal", k => CharcoalHeap(k, Vector2.Zero, 0.17f), 1, 0.32f, 0.3f, Dark, 0.5f, 0.5f),
                ("a grindstone", k => Grindstone(k, Vector2.Zero, 0.125f), 1, 0.25f, 0.25f, Stone, 0.35f, 0.6f),
                ("iron", k => IronBars(k, Vector2.Zero, 0f), 1, 0.36f, 0.2f, Steel, 0.5f, 0.5f),
                ("a seedling bed", k => SeedlingBed(k, Vector2.Zero, 0f, 0.52f), 1, 0.53f, 0.19f, null, 0f, 0f),
                ("a dock", k => Dock(k, Vector2.Zero, 0f, 0.9f), 1, 0.89f, 0.33f, Wood, 0.52f, 0.62f),
                ("a boat", k => Boat(k, Vector2.Zero, 0f), 1, 0.7f, 0.23f, Wood, 0.6f, 0.5f),
                ("a trough", k => Trough(k, Vector2.Zero, 0f), 1, 0.51f, 0.14f, Water, 0.5f, 0.55f),
                ("a net", k => NetFrame(k, Vector2.Zero, 0f, 0.34f), 1, 0.38f, 0.24f, null, 0f, 0f),
                ("the tools", k => ToolRack(k, Vector2.Zero, 0f), 1, 0.47f, 0.19f, null, 0f, 0f),
                ("a barrow", k => Barrow(k, Vector2.Zero, 0f, false), 1, 0.48f, 0.18f, Wood, 0.45f, 0.56f),
                ("a barrow of stone", k => Barrow(k, Vector2.Zero, 0f, true), 1, 0.48f, 0.18f, null, 0f, 0f),
                ("a basket", k => Basket(k, Vector2.Zero), 1, 0.17f, 0.17f, Dark, 0.5f, 0.5f),
                ("a basket of berries", k => Basket(k, Vector2.Zero, WorkThing.Berries), 1, 0.17f, 0.17f, Red, 0.56f, 0.7f),
                ("a basket of greens", k => Basket(k, Vector2.Zero, WorkThing.Greens), 1, 0.17f, 0.17f, null, 0f, 0f),
                ("creels", k => Creels(k, Vector2.Zero, 0f), 1, 0.27f, 0.18f, null, 0f, 0f),
                ("chips", k => Chips(k, Vector2.Zero, 0.15f, 4), 1, 0.33f, 0.33f, null, 0f, 0f),
                ("a joint on a rack", k => Rack(k, "smoking rack", WorkThing.Meat, Vector2.Zero, 0f, 0.55f, 3), 4, 0f, 0f, null, 0f, 0f),
                ("two fish on a rack", k => Rack(k, "fish rack", WorkThing.Fish, Vector2.Zero, 0f, 0.34f, 2), 3, 0f, 0f, null, 0f, 0f),
            })
            {
                var laid = new List<RoofPiece>();
                lay(new YardKit(laid, new RoofFrame(Vector2.Zero, 0, 1f)));
                RoofPiece[] done = laid.Where(Painted).ToArray();
                Want(done.Length == paintings && laid.All(p => Painted(p) || p.Part.EndsWith(" shadow", StringComparison.Ordinal)), $"{what} is {done.Length} paintings among {laid.Count} pieces (want {paintings}, and its shade)");
                if (done.Length == 0 || wide == 0f)
                {
                    continue;
                }

                List<Vector2> solid = Solid(done[0]);
                float across = solid.Count == 0 ? 0f : solid.Max(p => p.X) - solid.Min(p => p.X) + (done[0].Points[0].DistanceTo(done[0].Points[1]) / fine), down = solid.Count == 0 ? 0f : solid.Max(p => p.Y) - solid.Min(p => p.Y) + (done[0].Points[0].DistanceTo(done[0].Points[3]) / fine);
                Want(Mathf.Abs(across - wide) < 0.04f && Mathf.Abs(down - deep) < 0.04f, $"{what} is {across:F2} by {down:F2} tiles (want {wide} by {deep})");
                Color seen = shows is null ? default : At(done[0], x, y);
                Want(shows is null || (seen.A > 0.9f && shows(seen)), $"{what} shows {seen.ToHtml()} at its middle");
            }

            // What a sheet's boxes hold is what they are called: each fill's own colour is commonest in its own basket.
            float Share(WorkThing thing, Func<Color, bool> of)
            {
                var laid = new List<RoofPiece>();
                WorkQuad(new YardKit(laid, new RoofFrame(Vector2.Zero, 0, 1f)), "x", thing, Vector2.Zero, 0f, 500f);
                var seen = Enumerable.Range(0, fine * fine).Select(i => At(laid[0], ((i % fine) + 0.5f) / fine, ((i / fine) + 0.5f) / fine)).Where(c => c.A > 0.5f).ToList();
                return seen.Count == 0 ? 0f : seen.Count(of) / (float)seen.Count;
            }

            Want(Share(WorkThing.Berries, Red) > 0.15f && Share(WorkThing.Basket, Red) < 0.35f, "the berries are not red in their basket");
            Want(Share(WorkThing.Greens, Green) > 0.12f && Share(WorkThing.Mushrooms, Green) < 0.02f && Share(WorkThing.Herbs, Green) > 0.4f && Share(WorkThing.SeedlingBed, Green) > 0.1f,
                $"the greens {Share(WorkThing.Greens, Green):P0}, the herbs {Share(WorkThing.Herbs, Green):P0} or the seedlings {Share(WorkThing.SeedlingBed, Green):P0} are not green");
            Want(Share(WorkThing.FullBarrow, Stone) > 0.1f && Share(WorkThing.Barrow, Stone) < 0.03f, $"cut stone is {Share(WorkThing.FullBarrow, Stone):P0} of a quarry's barrow and {Share(WorkThing.Barrow, Stone):P0} of a farm's");
            Want(Share(WorkThing.Meat, Red) > 0.4f && Share(WorkThing.Fish, Steel) > 0.4f, "the joints are not red, or the fish not silver");

            // (c), (d) The yards as they stand: every version, the door on every side.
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

            string[] smith = { "quench", "grindstone", "charcoal", "iron" };
            string[] forager = { "basket", "full basket", "herb rack", "herb rack hung" };
            string[] fisher = { "net", "creel", "fish rack", "fish rack hung" };
            int yards = 0;
            foreach ((string what, RoofLook look, float w, float d, string[] stands, string[]? apart) in new (string, RoofLook, float, float, string[], string[]?)[]
            {
                ("woodcutter", RoofOf(JobKind.Woodcutter), 1.6f, 0.8f, new[] { "chips" }, null),
                ("carpenter", RoofOf(JobKind.Carpenter), 1.6f, 0.8f, new[] { "chips" }, null),
                ("hunter", RoofOf(JobKind.Hunter), 1.6f, 0.8f, new[] { "hide", "smoking rack", "smoking rack hung" }, new[] { "hide", "smoking rack", "smoking rack hung" }),
                ("forager", RoofOf(JobKind.Forager), 0.8f, 0.8f, forager.Skip(1).ToArray(), forager),
                ("forester", RoofOf(JobKind.Forester), 0.8f, 0.8f, new[] { "seedling bed" }, null),
                ("fishing hut", RoofOf(JobKind.Fisher), 0.8f, 0.8f, fisher.Append("dock").Append("boat").ToArray(), fisher),
                ("smithy", RoofOf(JobKind.Smith), 1.6f, 0.8f, smith.Skip(1).ToArray(), smith),
                ("quarry", RoofOf(JobKind.Quarrier), 1.6f, 0.8f, new[] { "full barrow" }, null),
                ("farmhouse", RoofOf(JobKind.Farmer), 1.6f, 1.6f, new[] { "tool rack", "barrow" }, new[] { "tool rack", "barrow" }),
                ("barn", RoofOf(StoreKind.Barn)!.Value, 2.4f, 1.6f, new[] { "hay rick", "trough" }, new[] { "hay rick", "trough" }),
                ("well", RoofOf(BuildingKind.Well), 0.7f, 0.7f, new[] { "trough" }, null),
            })
            {
                for (int version = 0; version < VersionsOfAKind; version++)
                {
                    foreach (Compass side in new[] { Compass.North, Compass.East, Compass.South, Compass.West })
                    {
                        // The door as the sim gives it: in the middle of a one-tile hut's wall, a tile's middle on a longer one's.
                        bool end = side is Compass.East or Compass.West;
                        var tile = new Vector2(w > 1f && !end ? 0.5f : end ? (side == Compass.East ? 1f : -1f) * Mathf.Max(0f, (w / 0.8f / 2f) - 0.5f) : 0f, 0f);
                        var door = new Door(default, default, side, Compass.North, DoorBlock.None, default, false);
                        foreach (bool working in new[] { true, false })
                        {
                            var state = new YardState(Stock: (byte)(working ? 2 : 0), Stock2: (byte)(working ? 2 : 0), Working: working, Water: (sbyte)(((int)side + 2) & 3));
                            List<RoofPiece> drawn = RoofDrawing(look, Vector2.Zero, w, d, 0, Colors.White, 1f, door, tile, 4, false, state, null, GroundOf(version));
                            string where = $"the {what}'s version {version + 1}, its door {side}, {(working ? "at work" : "idle")}";
                            foreach (string part in working ? stands : Array.Empty<string>())
                            {
                                RoofPiece[] of = drawn.Where(p => p.Part == part).ToArray();
                                Want(of.Length > 0 && of.All(Painted), $"{where}: its {part} is {(of.Length == 0 ? "missing" : "drawn, not painted")}");
                            }

                            Want(drawn.All(p => p.Part is not ("basket goods" or "wheel" or "tool" or "seedling" or "dock post" or "net pole" or "barrow load" or "trough water")), $"{where}: something of the old drawing is still there");
                            RoofPiece[] things = drawn.Where(Painted).ToArray();
                            yards++;

                            RoofPiece? step = drawn.LastOrDefault(p => p.Part == "step" && p.Kind == RoofPieceKind.Textured);
                            foreach (RoofPiece thing in step is null ? Array.Empty<RoofPiece>() : things)
                            {
                                List<Vector2> solid = Solid(thing);
                                float under = solid.Count(q => Geometry2D.IsPointInPolygon(q, step!.Points)) / (float)Mathf.Max(1, solid.Count);
                                Want(under < 0.02f, $"{where}: its doorstep lies over {under:P0} of its {thing.Part}");
                            }

                            // Clear of one another: a rack and what hangs on it are one thing.
                            static string Whole(RoofPiece p) => p.Part.Replace(" hung", string.Empty, StringComparison.Ordinal);
                            RoofPiece[] kept = apart is null ? Array.Empty<RoofPiece>() : drawn.Where(p => apart.Contains(p.Part) && p.Kind == RoofPieceKind.Textured).ToArray();
                            for (int i = 0; i < kept.Length; i++)
                            {
                                for (int j = 0; j < kept.Length; j++)
                                {
                                    if (i == j || !Painted(kept[i]) || (Whole(kept[i]) == Whole(kept[j]) && kept[i].Part.Contains("rack")))
                                    {
                                        continue;
                                    }

                                    RoofPiece other = kept[j];
                                    List<Vector2> solid = Solid(kept[i]);
                                    float over = solid.Count(q => Painted(other) ? SolidAt(other, q) : q.DistanceTo((other.Points[0] + other.Points[2]) / 2f) < 0.1f) / (float)Mathf.Max(1, solid.Count);
                                    Want(over < 0.02f, $"{where}: {over:P0} of its {kept[i].Part} lies with its {other.Part}");
                                }
                            }
                        }
                    }
                }
            }

            return faults.Count == 0
                ? $"[widths] work things: ✅ the sheet there and mipmapped, its twenty-five boxes apart; a hide, a rick, charcoal, a grindstone, iron, seedlings, a dock, a boat, a trough, a net, tools, two barrows, baskets, creels, chips and what hangs on a rack each its own painting, the size it was and its own colour; in {yards} yards — eleven kinds, three versions, four door sides, at work and idle — all of it painted and none of it drawn, no doorstep over any of it, and a smith's, a forager's, a fisher's, a hunter's, a farm's and a barn's things clear of one another"
                : "[widths] work things: ⛔ " + string.Join("; ", faults);
        }
        catch (Exception e)
        {
            return $"[widths] work things: ⛔ threw {e.GetType().Name}: {e.Message}";
        }
    }
}
