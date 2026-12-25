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
            (RoofForm.Apiary, ApiaryLook, 0.8f, 0.8f, ColourOf(JobKind.Beekeeper)),
            (RoofForm.Chapel, RoofOf(JobKind.Priest), 2.4f, 1.6f, ColourOf(JobKind.Priest)),
            (RoofForm.Church, ChurchLook, 2.4f, 1.6f, ColourOf(JobKind.Priest)),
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
                bool belled = form is RoofForm.Chapel or RoofForm.Church;
                Color wears = belled ? ChapelRoofColour(form == RoofForm.Church, colour) : form == RoofForm.Apiary ? HiveStraw(colour) : colour;
                Want(new[] { shape.Colour.R - wears.R, shape.Colour.G - wears.G, shape.Colour.B - wears.B }.All(off => Mathf.Abs(off) < 0.012f), $"{called} is painted in {shape.Colour.ToHtml(false)}, and its kind drawn in {wears.ToHtml(false)}");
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
                Want(drawn.Any(p => p.Part == "ground" && p.Sheet == sheet) == (floored || form == RoofForm.Apiary) && ruin.Any(p => p.Part == "ground" && p.Dashed) == floored, $"{called}'s own ground is {(floored ? "missing, or whole when fallen in" : "drawn, and it has none")}");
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
                        float eaves = belled || form == RoofForm.Apiary ? 0.06f : 0.03f, porch = belled ? 0.2f : eaves; // a chapel's porch, a cross's arms: within the three tiles by two it stands on
                        Want(placed.Outline.SelectMany(r => r).All(p => Mathf.Abs(p.X) < w + eaves && Mathf.Abs(p.Y) < d + porch), $"{laid} runs off its ground");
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
                        else if (belled)
                        {
                            NaveHolds(own, placed, laid, door, Want);
                        }
                        else if (form == RoofForm.Apiary)
                        {
                            // Its hives' mouths to its door, the honey before them and none of it under them.
                            List<(Vector2 At, float Hx, float Hy)> crocks = BaysBetweenTheTents(placed, 4);
                            Want(placed.Way(new Vector2(0f, -1f)).Dot(door) > 0.99f, $"{laid}: its hives look {placed.Way(new Vector2(0f, -1f))}");
                            Want(crocks.Count == 4 && crocks.All(a => crocks.Count(b => Overlap(a, b)) == 1) && crocks.SelectMany(Corners).All(p => !Roofed(placed, p)) && crocks.All(c => c.At.Dot(door) > 0f), $"{laid}: {crocks.Count} crocks (want 4, apart, before its hives)");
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

                if (form == RoofForm.Apiary)
                {
                    int Crocks(byte honey, bool gone = false) => RoofDrawing(own, at, wide, deep, 0, colour, 1f, null, at, 4, gone, new YardState(Stock: honey), null, ground).Count(p => p.Part == "honey crock" && p.Kind == RoofPieceKind.Fill);
                    int Tufts(byte worn) => RoofDrawing(own, at, wide, deep, 0, colour, 1f, null, at, 4, false, new YardState(Stock2: worn), null, ground).Count(p => p.Part == "grass");
                    Want(Crocks(0) == 0 && Crocks(2) == 2 && Crocks(4) == 4 && Crocks(4, gone: true) == 0, $"{called} with 0, 2 and 4 of honey shows {Crocks(0)}, {Crocks(2)}, {Crocks(4)} crocks, a ruin {Crocks(4, gone: true)}");
                    Want(Tufts(0) == 0 && Tufts(1) > 0, $"{called} worn has no grass up, or a sound one has");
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
            ? $"[widths] open versions: ✅ {OpenInVersions.Count} kinds, {VersionsOfAKind} each, {drawings} drawn from their own sheets by the ground alone; goods on their own counters and clear of their tents, both ways round at four doors; a mill's four sails one turning run under its body, its ladder to its door; a well's trough at its open side; hives to their door and their honey before them; a chapel's and a church's bell in its own bell-cote or tower, only it swinging, its step at its porch; sites, ruins, wear and fire in their own shape"
            : "[widths] open versions: ⛔ " + string.Join("; ", faults);
    }

    /// <summary>
    /// A chapel or a church in its painted version (A617): its porch to its door and its step before it, or at the wall when its door is at
    /// an end; its low end the same whichever side its door is; its bell under what it hangs in, a run of its own; a ruin without one.
    /// </summary>
    private static void NaveHolds(RoofLook own, PlacedShape placed, string laid, Vector2 door, Action<bool, string> want)
    {
        bool church = own.Form == RoofForm.Church;
        var frame = new RoofFrame(Vector2.Zero, 0, 1f);
        List<RoofPiece> Drawn(bool fallenIn, bool? shut = false)
        {
            var pieces = new List<RoofPiece>();
            NaveVersion(pieces, frame, placed, Weathered(ColourOf(JobKind.Priest), fallenIn ? Condition.Ruin : Condition.Sound), church, fallenIn, door, shut, () => pieces.Add(new RoofPiece(RoofPieceKind.Fill, "wall step", frame.Box(Vector2.Zero, 0.1f, 0.1f), Colors.White)));
            return pieces;
        }

        List<RoofPiece> drawn = Drawn(false), ruin = Drawn(true);
        Vector2 front = placed.Way(new Vector2(0f, -1f));
        bool onTheLongSide = door.Y != 0f;
        want(Mathf.Abs(front.Y) > 0.99f && (!onTheLongSide || front.Dot(door) > 0.99f) && placed.Way(new Vector2(-1f, 0f)).X < -0.99f, $"{laid}: its porch looks {front}, its low end {placed.Way(new Vector2(-1f, 0f))} (want its door, and the west)");
        RoofPiece? step = drawn.FirstOrDefault(p => p.Part == "step" && p.Kind == RoofPieceKind.Textured);
        want((step is not null) == onTheLongSide && drawn.Any(p => p.Part == "wall step") != onTheLongSide, $"{laid}: its step is {(onTheLongSide ? "not at its porch" : "at its porch")}");
        if (step is not null)
        {
            Vector2 middle = CentreOf(step.Points);
            float reach = placed.Reach(new Vector2(middle.X, 0f), front) ?? 0f;
            want(Mathf.Abs(middle.Dot(front) - reach - 0.06f) < 0.03f && Mathf.Abs(middle.X - placed.On(placed.Shape.Porch).X) < 0.01f && placed.Outline.SelectMany(r => r).Max(p => p.Dot(front)) - reach < 0.03f, $"{laid}: its step is {middle.Dot(front) - reach:F2} from the wall behind it (want against its porch, which stands farthest out)");
        }

        // The tower's painting is round the place the bell hangs in, and the bell in front of it on the screen.
        Vector2 at = placed.On(new Vector2(placed.Shape.Bell[0], placed.Shape.Bell[1])), half = placed.Half(new Vector2(placed.Shape.Bell[2], placed.Shape.Bell[3]));
        Rect2 paint = placed.Shape.Levels[1].Paint;
        want(placed.On(paint.GetCenter()).DistanceTo(at) < 0.03f && (placed.Half(paint.Size / 2f) - half).Abs().X < 0.05f && (placed.Half(paint.Size / 2f) - half).Abs().Y < 0.05f, $"{laid}: its bell is not in what was painted for it");
        Vector2 bell = MiddleOf(drawn.Where(p => p.Part == "hung bell"));
        want(bell.Y > at.Y && Mathf.Abs(bell.X - at.X) < 0.05f && drawn.Any(p => p.Part == "belfry"), $"{laid}: its bell hangs at {bell - at} from its tower's middle (want before it)");
        List<RoofRun> runs = RoofRuns(drawn, 40f);
        want(runs.Count(r => r.Turns) >= 1 && drawn.Where(Swings).All(p => p.Part == "hung bell") && HubOf(drawn).DistanceTo(bell) < 0.2f && Mathf.Abs(BellScaleOf(drawn) - placed.Shape.Bell[4]) < 0.01f, $"{laid}: its bell is no run of its own, or something else swings with it");
        float wallTop = ruin.FirstOrDefault(p => p.Part == "storey eave")?.Colour.Luminance ?? 0f;
        want(!church || wallTop > 0.8f, $"{laid} fallen in: its tower's wall top at {wallTop:F2} of its light (want its stone pale, over 0.8)");
        want(ruin.All(p => p.Part is not ("hung bell" or "hub" or "belfry")) && ruin.Any(p => p.Part == (church ? "tower" : "bell-cote")) && ruin.Any(p => p.Part.StartsWith("storey", StringComparison.Ordinal)) == church, $"{laid} fallen in keeps its bell, or loses its {(church ? "tower's walls" : "bell-cote's stump")}");
    }
}
