using Kith.Sim.World;
using Godot;

namespace Kith.Game;

/// <remarks>The probe's <c>open versions:</c> line (A615, <c>specs/building-versions.md §9</c>): the market, the stall, the mill and the well.</remarks>
public partial class VillageMap
{
    internal string TheOpenVersionsHold()
    {
        var faults = new List<string>();
        void Want(bool holds, string fault)
        {
            if (!holds && faults.Count < 12)
            {
                faults.Add(fault);
            }
        }

        static GridPos GroundOf(int version, bool mirrored)
        {
            for (int x = 0; ; x++)
            {
                var ground = new GridPos(x, 11);
                if (VersionOf(ground) == version && LaidMirrored(ground) == mirrored)
                {
                    return ground;
                }
            }
        }

        var kinds = new (RoofForm Form, RoofLook Look, float Wide, float Deep, Color Colour)[]
        {
            (RoofForm.Market, RoofOf(StoreKind.Market)!.Value, 1.6f, 1.6f, ColourOf(StoreKind.Market)),
            (RoofForm.Stall, RoofOf(BuildingKind.MarketStall), 1.6f, 0.8f, ColourOf(StoreKind.Market)),
            (RoofForm.Mill, RoofOf(JobKind.Miller), 1.6f, 1.6f, ColourOf(JobKind.Miller)),
            (RoofForm.Well, RoofOf(BuildingKind.Well), 0.7f, 0.7f, WellColour),
        };
        Want(kinds.Select(k => k.Form).ToHashSet().SetEquals(OpenInVersions.Keys), "a kind in the open painted in versions is not guarded here");
        Vector2 at = new(10f, 10f);
        var frame = new RoofFrame(Vector2.Zero, 0, 1f);
        Vector2[] sides = { new(0f, -1f), new(1f, 0f), new(0f, 1f), new(-1f, 0f) };
        static bool Overlap((Vector2 At, float Hx, float Hy) a, (Vector2 At, float Hx, float Hy) b) =>
            Mathf.Abs(a.At.X - b.At.X) < a.Hx + b.Hx - 0.001f && Mathf.Abs(a.At.Y - b.At.Y) < a.Hy + b.Hy - 0.001f;
        static IEnumerable<Vector2> Corners((Vector2 At, float Hx, float Hy) b) =>
            new[] { b.At, b.At + new Vector2(-b.Hx, -b.Hy), b.At + new Vector2(b.Hx, -b.Hy), b.At + new Vector2(b.Hx, b.Hy), b.At + new Vector2(-b.Hx, b.Hy) };
        static bool Roofed(PlacedShape on, Vector2 p) => on.Outline.Any(r => Geometry2D.IsPointInPolygon(p, r));
        int drawings = 0;
        foreach ((RoofForm form, RoofLook own, float wide, float deep, Color colour) in kinds)
        {
            (string name, RoofMaterial material) = OpenInVersions[form];
            Want(own.Form == form && own.Material == material, $"the {name}'s look is {own.Form} in {own.Material}");
            float hw = wide / 2f, hd = deep / 2f;
            for (int v = 0; v < VersionsOfAKind; v++)
            {
                string called = $"the {name} {(char)('A' + v)}", sheet = $"{VersionsAt}{name}_{(char)('a' + v)}.png";
                GridPos ground = GroundOf(v, mirrored: false);
                BuildingShape? shape = ShapeOf(own, ground);
                if (shape is null || shape.Sheet != sheet)
                {
                    Want(false, $"{called} wears {shape?.Sheet ?? "nothing"} (want {sheet})");
                    continue;
                }

                Texture2D? painting = ShapeSheetOf(sheet)?.DiffuseTexture;
                Want(painting is not null && painting.GetSize() == shape.SheetSize && painting.GetImage().HasMipmaps(), $"{sheet} is missing, not {shape.SheetSize}, or has no mipmaps");
                Want(new[] { shape.Colour.R - colour.R, shape.Colour.G - colour.G, shape.Colour.B - colour.B }.All(off => Mathf.Abs(off) < 0.004f), $"{called} is painted in {shape.Colour.ToHtml(false)}, and its kind drawn in {colour.ToHtml(false)}");
                var sheetBox = new Rect2(Vector2.Zero, shape.SheetSize);
                Want(new[] { shape.Floor, shape.Under }.Concat(shape.Levels).All(l => l is null || (sheetBox.Grow(0.5f).HasPoint(l.At + (l.Paint.Position * ShapePixels)) && sheetBox.Grow(0.5f).HasPoint(l.At + (l.Paint.End * ShapePixels)))), $"a layer of {called} reads off its sheet");

                // Its state: goods as themselves, more kinds than it can show.
                string held = string.Join(",", new[] { Goods.Firewood, Goods.Meat, Goods.Tools, Goods.Clothing, Goods.Bread, Goods.Leather }.Select(g => $"{(int)g}.4"));
                List<RoofPiece> Draw(int seed = 4, bool fallenIn = false, Color? inColour = null, bool noGround = false, string? piles = null, byte stock = 0) =>
                    RoofDrawing(own, at, wide, deep, 0, inColour ?? colour, 1f, null, at, seed, fallenIn, new YardState(Stock: stock, Working: true, Piles: piles), null, noGround ? null : ground);
                List<RoofPiece> drawn = Draw(piles: held);
                drawings++;
                Want(drawn.Any(p => p.Part == "face" && p.Sheet == sheet) && drawn.All(p => p.Sheet is null || p.Sheet == sheet), $"{called} is not drawn from its sheet");
                Want(Draw(seed: 731).Concat(Draw(fallenIn: true)).All(p => p.Sheet is null || p.Sheet == sheet), $"{called} is another version with another number, or fallen in");
                Want(Draw(noGround: true).All(p => p.Sheet is null), $"{called} drawn from its sheet with no ground given");
                Want(RoofRuns(drawn, 40f).Count(r => r.Sheet is not null) is > 0 and <= 3, $"{called} is {RoofRuns(drawn, 40f).Count(r => r.Sheet is not null)} painted runs (want at most 3)");
                List<RoofPiece> ruin = Draw(fallenIn: true);
                Want(drawn.Where(p => p.Part == "face eave").All(p => !p.Dashed) && ruin.Where(p => p.Part == "face eave").All(p => p.Dashed) && ruin.Any(p => p.Part == "face eave"), $"{called}'s edge broken when sound, or whole when fallen in");
                bool floored = form is RoofForm.Market or RoofForm.Stall;
                Want(drawn.Any(p => p.Part == "ground" && p.Sheet == sheet) == floored && ruin.Any(p => p.Part == "ground" && p.Dashed) == floored, $"{called}'s own ground is {(floored ? "missing, or whole when fallen in" : "drawn, and it has none")}");
                if (floored)
                {
                    // Worn, its earth stays earth: it loses less than its cloth does.
                    List<RoofPiece> worn = Draw(inColour: Weathered(colour, Condition.Ruin));
                    float earth = worn.First(p => p.Part == "ground").Colour.Luminance, cloth = worn.First(p => p.Part == "face eave").Colour.Luminance;
                    Want(earth > cloth + 0.1f && earth < 0.97f, $"{called} worn out: its ground at {earth:F2} of its light and its cloth at {cloth:F2} (want the ground dulled, and less)");
                }

                foreach (bool round in new[] { false, true })
                {
                    foreach (Vector2 door in sides)
                    {
                        bool turned = form == RoofForm.Stall && door.X != 0f; // a stall's door is on its long side
                        (float w, float d) = turned ? (hd, hw) : (hw, hd);
                        PlacedShape placed = PlacedOn(own, GroundOf(v, round), w, d, door, LayoutOf(own.Yard, w, d, door, door * d, 4))!;
                        string laid = $"{called}{(round ? ", the other way round," : string.Empty)} with its door to {door}";
                        Want(placed.Shape.Levels.All(l => l.Faces.All(f => f.Out == Vector2.Zero || (placed.On(f.Out) - placed.On(Vector2.Zero)).Normalized().Dot(placed.Way(f.Out)) > 0.99f)), $"{laid} has a face lit from the wrong side");
                        Want(placed.Outline.SelectMany(r => r).All(p => Mathf.Abs(p.X) < w + 0.03f && Mathf.Abs(p.Y) < d + 0.03f), $"{laid} runs off its ground");
                        if (form == RoofForm.Stall)
                        {
                            for (int n = 1; n <= MostCounterGoods; n++)
                            {
                                List<(Vector2 At, float Hx, float Hy)> bays = BaysOnTheCounters(placed, n);
                                bool apart = bays.All(a => bays.Count(b => Overlap(a, b)) == 1);
                                bool clear = bays.SelectMany(Corners).All(p => !Roofed(placed, p) && Mathf.Abs(p.X) < w && Mathf.Abs(p.Y) < d);
                                bool on = bays.All(b => shape.Counters.Any(c => (placed.On(new Vector2((c[0] + c[1]) / 2f, c[2])) - b.At).Length() + (turned ? b.Hy : b.Hx) <= ((c[1] - c[0]) / 2f) + 0.001f));
                                int bare = shape.Counters.Count(c => bays.All(b => (placed.On(new Vector2((c[0] + c[1]) / 2f, c[2])) - b.At).Length() > (c[1] - c[0]) / 2f));
                                Want(bare == Math.Max(0, shape.Counters.Length - n), $"{laid}: {n} goods leave {bare} of its {shape.Counters.Length} counters bare");
                                Want(bays.Count == n && apart && clear && on && bays.All(b => b.At.Dot(door) > 0.1f), $"{laid}: {n} goods on {bays.Count} places, {(apart ? string.Empty : "touching, ")}{(clear ? string.Empty : "under its awning, ")}{(on ? string.Empty : "off its counters, ")}nearest the door {bays.Min(b => b.At.Dot(door)):F2}");
                            }
                        }
                        else if (form == RoofForm.Market)
                        {
                            List<(Vector2 At, float Hx, float Hy)> bays = BaysBetweenTheTents(placed, MostYardGoods);
                            int under = bays.SelectMany(Corners).Count(p => Roofed(placed, p)), off = bays.SelectMany(Corners).Count(p => Mathf.Abs(p.X) > w || Mathf.Abs(p.Y) > d);
                            Want(bays.Count == MostYardGoods && under == 0 && off == 0 && bays.All(a => bays.Count(b => Overlap(a, b)) == 1), $"{laid}: {bays.Count} places for goods (want {MostYardGoods}), {under} corners under its tents, {off} off its ground, or two touching");
                        }
                        else if (form == RoofForm.Mill)
                        {
                            Want(placed.Way(new Vector2(0f, 1f)).Dot(door) > 0.99f, $"{laid}: its ladder comes down to {placed.Way(new Vector2(0f, 1f))}");
                        }
                        else
                        {
                            var beside = new List<RoofPiece>();
                            BesideTheWell(new YardKit(beside, frame), placed);
                            Vector2[] trough = beside.Where(p => p.Part == "trough").SelectMany(p => p.Points).ToArray();
                            Vector2 middle = trough.Aggregate(Vector2.Zero, (a, b) => a + b) / Mathf.Max(1, trough.Length);
                            Want(trough.Length > 0 && !Roofed(placed, middle) && beside.SelectMany(p => p.Points).All(p => Mathf.Abs(p.X) < 0.5f && Mathf.Abs(p.Y) < 0.5f), $"{laid}: its trough is under it, or off its tile");
                            Want(shape.Under is null || middle.Dot(placed.Way(new Vector2(0f, 1f))) < -0.2f, $"{laid}: its trough is behind its roof, not at its open side");
                            Want(beside.Any(p => p.Part == "bucket") == (shape.Bays.Length > 0) && (v == 1) == (shape.Bays.Length == 0), $"{laid}: a pail beside the one painted on its kerb, or none");
                        }
                    }
                }

                // Its goods are on it: each named good drawn, none when it holds none; and with none named, by its stock.
                if (floored)
                {
                    PlacedShape shaded = PlacedOn(own, ground, hw, hd, new Vector2(0f, 1f), default!)!;
                    int under = drawn.Count(p => p.Sheet is null && p.Part != "ground" && Roofed(shaded, (p.Points.Aggregate(Vector2.Zero, (a, b) => a + b) / p.Points.Length) - at));
                    Want(under == 0, $"{called}: {under} pieces of its goods are drawn over its awnings");
                    int Things(string? piles, byte stock) => Draw(piles: piles, stock: stock).Count(p => p.Sheet is null && p.Part != "ground");
                    Want(Things(held, 0) > Things($"{(int)Goods.Firewood}.4", 0) && Things($"{(int)Goods.Firewood}.4", 0) > 0 && Things(string.Empty, 0) == 0, $"{called}'s goods are not drawn as it holds them");
                    Want(Things(null, 0) == 0 && Things(null, 2) > Things(null, 1) && Things(null, 1) > 0, $"{called} with no goods named does not fill with its stock");
                }

                if (form == RoofForm.Mill)
                {
                    List<RoofRun> runs = RoofRuns(drawn, 40f);
                    int turning = runs.Count(r => r.Turns), sails = drawn.Count(TurnsWithTheSails), first = drawn.FindIndex(TurnsWithTheSails), body = drawn.FindIndex(p => p.Part == "face eave");
                    Want(turning == 1 && sails == 4 && runs.First(r => r.Turns).Triangles == 8 && runs.First(r => r.Turns).Sheet == sheet && first < body, $"{called} has {turning} turning runs of {sails} sails (want 1 of 4, painted, under its body)");
                    Want(HubOf(drawn).IsEqualApprox(at), $"{called}'s sails turn about {HubOf(drawn)} (want {at})");
                    float tip = drawn.Where(TurnsWithTheSails).SelectMany(p => p.Points).Max(p => p.DistanceTo(at));
                    Want(tip is > 0.9f and < 1.02f, $"{called}'s sails reach {tip:F2} tiles (want about one)");
                }

                // Going up and burning in its own shape: the two that are framed, and all that burn.
                PlacedShape stands = PlacedOn(own, ground, hw, hd, new Vector2(0f, 1f), default!)!;
                if (RaisedAsAFrame(form))
                {
                    List<RoofPiece> Site(float shown) => SiteFrameDrawing(own, at, wide, deep, 0, colour, null, at, 4, shown, ground);
                    int corners = stands.Shape.Levels[0].Walls.Sum(r => r.Length);
                    Want(Site(FootingsBy).Count(p => p.Part == "site footing") >= corners && Site(PlatesBy).Count(p => p.Part == "site plate") == corners && Site(RaftersBy).All(p => p.Part != "site roof"), $"{called}'s site does not go up on its own walls");
                    float roofed = Site(1f).Where(p => p.Part == "site roof").Sum(p => TrianglesArea(p.Points)), whole = TrianglesArea(stands.Shape.Levels[0].Ground);
                    Want(roofed > whole * 0.85f && Site(1f).Where(p => p.Part == "site roof").All(p => p.Sheet == sheet), $"{called}'s site is roofed over {roofed:F2} of {whole:F2} tiles");
                    Want(Site(FootingsBy).Any(p => p.Part == "site mound") == (form == RoofForm.Mill && v == 2), $"{called}'s site {(v == 2 ? "has no mound under its post" : "has a mound")}");
                }

                if (form != RoofForm.Well)
                {
                    _fireShapes.Remove(at);
                    int before = FireShapeLayings;
                    var signature = new RoofSignature(own, at, wide, deep, 0, colour, false, null, at, 4, default, ground);
                    FireShape? fire = FireShapeOf(signature);
                    FireShapeOf(signature with { FallenIn = true });
                    Want(fire is not null && FireShapeLayings == before + 1 && fire.Ridge[3..^3].All(p => Roofed(stands, p - at)), $"{called}'s flames stand off its roof, or it is laid {FireShapeLayings - before} times");
                    Want(fire is null || stands.Outline.All(r => fire.Ridge.Any(p => Geometry2D.IsPointInPolygon(p - at, r))), $"{called} burns and one of its tents does not");
                    _fireShapes.Remove(at);
                }
            }
        }

        return faults.Count == 0
            ? $"[widths] open versions: ✅ {OpenInVersions.Count} kinds, {VersionsOfAKind} each, {drawings} drawn from their own sheets by the ground alone; goods on their own counters and clear of their tents, both ways round at four doors; a mill's four sails one turning run under its body, its ladder to its door; a well's trough at its open side; sites, ruins, wear and fire in their own shape"
            : "[widths] open versions: ⛔ " + string.Join("; ", faults);
    }
}
