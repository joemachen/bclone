using Kith.Sim.World;
using Godot;

namespace Kith.Game;

public partial class VillageMap
{
    /// <summary>
    /// ⭐ THE PAINTED VERSIONS (A609, `specs/building-versions.md`): every version of every kind painted, in its own roof and in slate and
    /// tile, its sheet the size its data says and mipmapped, its shape inside its ground and closed; the version and the way round from the
    /// ground alone, each about as often as the others, the same whoever's number the building has, for a site, a finished building, a
    /// worn one and a ruin; one painted run a roof, its flues found; no ground given, today's drawing; the step, the butt and the larder at
    /// the wall that version has, the woodcutter's logs clear of its porch; a ruin's eaves broken; a site's five stages on the shape and
    /// nothing outside it; a fire on the shape, its flames over the roof, laid once; a worn warm roof never cooler than it was painted warm.
    /// </summary>
    internal string TheVersionsHold()
    {
        var faults = new List<string>();
        void Want(bool holds, string fault)
        {
            if (!holds && faults.Count < 12)
            {
                faults.Add(fault);
            }
        }

        // The ground each version stands on, the first found, laid either way round.
        GridPos GroundOf(int version, bool mirrored)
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

        int[] worn = new int[VersionsOfAKind];
        int turned = 0;
        for (int i = 0; i < 9600; i++)
        {
            var ground = new GridPos(i % 120, i / 120);
            worn[VersionOf(ground)]++;
            turned += LaidMirrored(ground) ? 1 : 0;
        }

        Want(worn.All(n => n is > 2900 and < 3500) && turned is > 4500 and < 5100, $"over 9,600 tiles the versions fall {string.Join("/", worn)} and {turned} mirrored (want about a third each, half mirrored)");
        int alike = Enumerable.Range(0, 1000).Count(i => VersionOf(new GridPos(i, 7)) == VersionOf(new GridPos(i + 2, 7)));
        Want(alike is > 260 and < 410, $"{alike} of 1,000 neighbours two tiles apart alike (want about a third: a street mixed)");

        var kinds = new (YardKind Yard, RoofLook Look, float Wide, float Deep, Color Colour)[]
        {
            (YardKind.Cabin, RoofOf(BuildingKind.Home), 1.6f, 0.8f, DwellingRoofColourOf(BuildingKind.Home)),
            (YardKind.Cottage, RoofOf(BuildingKind.Cottage), 1.6f, 0.8f, DwellingRoofColourOf(BuildingKind.Cottage)),
            (YardKind.Manor, RoofOf(BuildingKind.Manor), 1.84f, 0.92f, DwellingRoofColourOf(BuildingKind.Manor)),
            (YardKind.Woodcutter, RoofOf(JobKind.Woodcutter), 1.6f, 0.8f, HutColour),
            (YardKind.Library, RoofOf(BuildingKind.Library), 1.6f, 1.6f, LibraryColour),
            (YardKind.Builder, RoofOf(JobKind.Builder), 1.6f, 0.8f, ColourOf(JobKind.Builder)),
            (YardKind.Granary, RoofOf(StoreKind.Granary)!.Value, 1.6f, 1.6f, GranaryColour),
            (YardKind.Warehouse, RoofOf(StoreKind.Warehouse)!.Value, 1.6f, 1.6f, WarehouseColour),
            (YardKind.Forager, RoofOf(JobKind.Forager), 0.8f, 0.8f, ColourOf(JobKind.Forager)),
            (YardKind.Forester, RoofOf(JobKind.Forester), 0.8f, 0.8f, ColourOf(JobKind.Forester)),
            (YardKind.Farmhouse, RoofOf(JobKind.Farmer), 1.6f, 1.6f, ColourOf(JobKind.Farmer)),
            (YardKind.Fisher, RoofOf(JobKind.Fisher), 0.8f, 0.8f, ColourOf(JobKind.Fisher)),
            (YardKind.Hunter, RoofOf(JobKind.Hunter), 1.6f, 0.8f, ColourOf(JobKind.Hunter)),
            (YardKind.School, RoofOf(JobKind.Teacher), 1.6f, 1.6f, ColourOf(JobKind.Teacher)),
            (YardKind.Smith, RoofOf(JobKind.Smith), 1.6f, 0.8f, ColourOf(JobKind.Smith)),
            (YardKind.Tailor, RoofOf(JobKind.Tailor), 1.6f, 0.8f, ColourOf(JobKind.Tailor)),
            (YardKind.Workshop, RoofOf(JobKind.Carpenter), 1.6f, 0.8f, ColourOf(JobKind.Carpenter)),
            (YardKind.Herbalist, RoofOf(JobKind.Herbalist), 1.6f, 1.6f, ColourOf(JobKind.Herbalist)),
            (YardKind.Bakery, RoofOf(JobKind.Baker), 1.6f, 0.8f, ColourOf(JobKind.Baker)),
            (YardKind.TradingPost, RoofOf(StoreKind.TradingPost)!.Value, 1.6f, 0.8f, ColourOf(StoreKind.TradingPost)),
            (YardKind.Barn, RoofOf(StoreKind.Barn)!.Value, 2.4f, 1.6f, ColourOf(StoreKind.Barn)),
            (YardKind.Brewery, RoofOf(JobKind.Brewer), 1.6f, 0.8f, ColourOf(JobKind.Brewer)),
            (YardKind.Tavern, RoofOf(JobKind.TavernKeeper), 1.6f, 1.6f, ColourOf(JobKind.TavernKeeper)),
            (YardKind.Sawpit, RoofOf(JobKind.Sawyer), 1.6f, 0.8f, ColourOf(JobKind.Sawyer)),
            (YardKind.MasonsYard, RoofOf(JobKind.Mason), 1.6f, 0.8f, ColourOf(JobKind.Mason)),
            (YardKind.ClayPit, RoofOf(JobKind.ClayDigger), 0.8f, 0.8f, ColourOf(JobKind.ClayDigger)),
            (YardKind.Kiln, RoofOf(JobKind.Potter), 0.8f, 0.8f, ColourOf(JobKind.Potter)),
            (YardKind.Creamery, RoofOf(JobKind.DairyHand), 1.6f, 0.8f, ColourOf(JobKind.DairyHand)),
            (YardKind.Orchard, OrchardLook, 1.6f, 0.8f, OrchardRoof),
            (YardKind.Smokehouse, RoofOf(JobKind.Smoker), 1.6f, 0.8f, ColourOf(JobKind.Smoker)),
            (YardKind.Infirmary, InfirmaryLook, 2.4f, 1.6f, ColourOf(JobKind.Herbalist)),
        };
        Want(kinds.Select(k => k.Yard).ToHashSet().SetEquals(PaintedInVersions.Keys), "a kind painted in versions is not guarded here");
        var at = new Vector2(10f, 10f);
        var tile = new GridPos(10, 10);
        var north = new Door(tile, tile, (Compass)0, (Compass)0, default, tile, false);
        int sheets = 0, drawings = 0;
        foreach ((YardKind yard, RoofLook own, float wide, float deep, Color colour) in kinds)
        {
            string name = PaintedInVersions[yard].Name;
            Want(own.Material == PaintedInVersions[yard].Own && own.Yard == yard, $"the {name}'s own roof is {own.Material} in the {own.Yard} yard");
            for (int v = 0; v < VersionsOfAKind; v++)
            {
                string called = $"the {name} {(char)('A' + v)}";
                foreach (RoofMaterial? reroofed in new RoofMaterial?[] { null, RoofMaterial.Slate, RoofMaterial.Tile })
                {
                    if (reroofed == RoofMaterial.Slate && own.Material == RoofMaterial.Slate)
                    {
                        continue; // slate over slate: its own painting, in the new slate's colour
                    }

                    RoofMaterial material = reroofed ?? own.Material;
                    BuildingShape? shape = ShapeNamed(name, v, reroofed);
                    string sheet = $"{VersionsAt}{name}_{(char)('a' + v)}{(reroofed is null ? string.Empty : material == RoofMaterial.Slate ? "_slate" : "_tile")}.png";
                    if (shape is null || shape.Sheet != sheet)
                    {
                        Want(false, $"{called} in {material} wears {shape?.Sheet ?? "nothing"} (want {sheet})");
                        continue;
                    }

                    RoofLook laid = LaidAnewIn(own, reroofed is null ? null : material == RoofMaterial.Tile ? Goods.RoofTiles : Goods.Slate);
                    Want(ShapeOf(laid, GroundOf(v, mirrored: false))?.Sheet == sheet, $"{called} {(reroofed is null ? "in its own roof" : $"re-roofed in {material}")} is drawn from {ShapeOf(laid, GroundOf(v, mirrored: false))?.Sheet ?? "nothing"} (want {sheet})");
                    Texture2D? painting = ShapeSheetOf(shape.Sheet)?.DiffuseTexture;
                    Want(painting is not null && painting.GetSize() == shape.SheetSize && painting.GetImage().HasMipmaps(),
                        $"{sheet} is {(painting is null ? "missing" : $"{painting.GetSize()}, mipmaps {painting.GetImage().HasMipmaps()}")} (want {shape.SheetSize}, mipmapped)");
                    sheets++;

                    ShapeLevel roof = shape.Levels[0];
                    var bounds = new Rect2(-shape.Half, shape.Half * 2f).Grow(yard is YardKind.Woodcutter or YardKind.Builder or YardKind.Sawpit ? 0.16f : yard == YardKind.Fisher ? 0.07f : 0.05f); // a porch, a lean-to, a sawpit's middle bay reaches into its yard; a boat's two ends
                    Want(own.Material == RoofMaterial.Slate || reroofed is not null || new[] { shape.Colour.R - colour.R, shape.Colour.G - colour.G, shape.Colour.B - colour.B }.All(off => Mathf.Abs(off) < 0.004f), $"{called} is painted in {shape.Colour.ToHtml(false)}, and its kind drawn in {colour.ToHtml(false)}");
                    Want(roof.Ring.Length > 0 && roof.Ring.SelectMany(r => r).All(bounds.HasPoint), $"{called}'s eaves run off its ground");
                    Want(roof.Walls.Length > 0 && roof.Walls.SelectMany(r => r).All(p => roof.Ring.Any(r => Geometry2D.IsPointInPolygon(p, r))), $"{called}'s walls stand outside its eaves");
                    float covered = TrianglesArea(roof.Ground), within = roof.Ring.Sum(r => AreaInside(r));
                    Want(Mathf.Abs(covered - within) < 0.06f * within, $"{called}'s ground is {covered:F2} tiles and its eaves hold {within:F2}");
                    var sheetBox = new Rect2(Vector2.Zero, shape.SheetSize);
                    Want(shape.Levels.All(l => l.Faces.Length > 0 && l.Faces.All(f => f.Triangles.All(p => sheetBox.HasPoint(l.At + (p * ShapePixels))))), $"{called}'s faces read off its sheet");
                }

                GridPos ground = GroundOf(v, mirrored: false);
                List<RoofPiece> Draw(RoofLook look, int seed = 4, bool fallenIn = false, GridPos? on = null, Color? inColour = null, bool noGround = false, YardState state = default, Vector2[]? tiles = null) =>
                    RoofDrawing(look, at, wide, deep, 0, inColour ?? colour, 1f, north, at, seed, fallenIn, state, tiles, noGround ? null : on ?? ground);
                bool Shaped(RoofPiece p) => p.Part is "face" or "storey";
                List<RoofPiece> drawn = Draw(own);
                drawings++;
                string wears = ShapeNamed(name, v, null)?.Sheet ?? string.Empty;
                Want(drawn.Any(Shaped) && drawn.Where(Shaped).All(p => p.Sheet == wears), $"{called} drawn in {drawn.FirstOrDefault(Shaped)?.Sheet ?? "no sheet"} (want {wears})");
                Want(Draw(own, seed: 731).Where(Shaped).All(p => p.Sheet == wears) && Draw(own, fallenIn: true).Where(Shaped).All(p => p.Sheet == wears), $"{called} is another version with another number, or fallen in");
                Want(Draw(own, noGround: true).All(p => p.Sheet is null), $"{called} drawn from its sheet with no ground given");
                Want(RoofRuns(drawn, 40f).Count(r => r.Sheet is not null) is > 0 and <= 4, $"{called} is {RoofRuns(drawn, 40f).Count(r => r.Sheet is not null)} painted runs (want at most 4)");
                BuildingShape worn3 = ShapeNamed(name, v, null)!;
                int flues = worn3.Chimneys.Length + worn3.Vents.Length + (yard == YardKind.Kiln ? 1 : 0); // the kiln's own crown, in its yard
                Want(FluesOf(drawn).Length == flues, $"{called} smokes from {FluesOf(drawn).Length} flues (want {flues})");

                // A ruin's eaves are broken; a sound one's whole.
                bool Eave(RoofPiece p) => p.Part == "face eave";
                Want(drawn.Where(Eave).All(p => !p.Dashed && p.Sheet == wears) && drawn.Any(Eave) && Draw(own, fallenIn: true).Where(Eave).All(p => p.Dashed) && Draw(own, fallenIn: true).Any(Eave), $"{called}'s eaves broken when sound, or whole when fallen in");

                List<RoofPiece> brokenEave = Draw(own, fallenIn: true).Where(Eave).ToList();
                float inkedLength = EaveInked(brokenEave, 100f), wholeLength = EaveInked(brokenEave.Select(p => p with { Dashed = false }).ToList(), 100f);
                Want(inkedLength > wholeLength * 0.35f && inkedLength < wholeLength * 0.8f, $"{called} fallen in: {inkedLength / wholeLength:P0} of its eave is inked (want a broken line, bends and all)");

                // Where it stands: its shape, for the step, the site and the fire.
                float hw = wide / 2f, hd = deep / 2f;
                var frame = new RoofFrame(at, 0, 1f);
                (Vector2 way, Vector2 middle) = DoorInFrame(frame, wide, deep, 0, north, at, 1f);
                YardLayout layout = LayoutOf(yard, hw, hd, way, middle, 4);
                PlacedShape placed = PlacedOn(own, ground, hw, hd, way, layout)!;
                bool Within(Vector2 p, float over)
                {
                    Vector2 local = p - at;
                    return placed.Outline.Any(r => Geometry2D.IsPointInPolygon(local, r) || DistanceToRing(local, r) <= over);
                }

                RoofPiece? step = drawn.FirstOrDefault(p => p.Part == "step");
                Want(step is not null && step.Points.Count(p => Within(p, 0.04f)) is 2 or 3, $"{called}'s step does not lie along its wall");
                foreach (bool round in new[] { false, true })
                {
                    // Laid either way round, a face looks the way it falls: its light is right.
                    PlacedShape laid = PlacedOn(own, GroundOf(v, round), hw, hd, way, layout)!;
                    Want(laid.Shape.Levels.All(l => l.Faces.All(f => f.Out == Vector2.Zero || (laid.On(f.Out) - laid.On(Vector2.Zero)).Normalized().Dot(laid.Way(f.Out)) > 0.99f)), $"{called} laid {(round ? "the other way round " : string.Empty)}has a face lit from the wrong side");
                }


                // Its site: the stages on its shape.
                int footings = placed.Shape.Levels[0].Walls.Sum(r => r.Length);
                List<RoofPiece> Site(float shown) => SiteFrameDrawing(own, at, wide, deep, 0, colour, north, at, 4, shown, ground);
                int Count(List<RoofPiece> list, string part) => list.Count(p => p.Part == part);
                Want(Count(Site(0f), "site footing") == 0 && Count(Site(FootingsBy), "site footing") >= footings && Count(Site(FootingsBy), "site post") == 0, $"{called}'s footings: {Count(Site(FootingsBy), "site footing")} (want at least its {footings} corners, no post)");
                Want(Count(Site(PostsBy), "site post") == Count(Site(PostsBy), "site footing") && Count(Site(PostsBy), "site plate") == 0, $"{called}: a footing without its post, or a plate too soon");
                Want(Count(Site(PlatesBy), "site plate") == footings && Count(Site(PlatesBy), "site rafter") == 0, $"{called}: {Count(Site(PlatesBy), "site plate")} plates (want {footings}), or a rafter too soon");
                Want(Count(Site(RaftersBy), "site rafter") + Count(Site(RaftersBy), "site ridge") >= placed.Shape.Levels[0].Beams.Length && Count(Site(RaftersBy), "site roof") == 0, $"{called}'s timbers not up at the rafters' end, or a roof too soon");
                Want(placed.Shape.Levels[0].Faces.Length > 1 || Count(Site(RaftersBy), "site rafter") >= 2, $"{called}'s one slope is roofed over {Count(Site(RaftersBy), "site rafter")} rafters (want two at least)");
                float AreaOfRoof(float shown) => Site(shown).Where(p => p.Part == "site roof").Sum(p => TrianglesArea(p.Points));
                float half = AreaOfRoof((RaftersBy + 1f) / 2f), full = AreaOfRoof(1f);
                float bare = placed.Outline.Sum(r => Enumerable.Range(0, r.Length).Sum(i => r[i].DistanceTo(r[(i + 1) % r.Length]))) * 0.025f; // the inked eave's own width
                float toRoof = (TrianglesArea(placed.Shape.Levels[0].Ground) - bare) * 0.96f;
                Want(full > toRoof, $"{called}'s site is roofed over {full:F3} tiles (want {toRoof:F3})");
                Want(half > full * 0.3f && half < full * 0.75f, $"{called}'s roof is {half:F2} of {full:F2} tiles on halfway through the roofing");
                Want(Site(1f).Where(p => p.Part is "site roof" or "site post" or "site plate" or "site rafter" or "site ridge" or "site footing").SelectMany(p => p.Points).All(p => Within(p, 0.12f)), $"{called}'s site stands outside its shape");
                Want(Site(1f).Where(p => p.Part == "site roof").All(p => p.Sheet == wears), $"{called}'s site is roofed in another version");

                // On fire: laid once, its flames over its own roof (none stands at a ridge's very end).
                _fireShapes.Remove(at);
                int before = FireShapeLayings;
                var signature = new RoofSignature(own, at, wide, deep, 0, colour, false, north, at, 4, default, ground);
                FireShape? fire = FireShapeOf(signature);
                FireShapeOf(signature with { FallenIn = true, Colour = Weathered(colour, Condition.Ruin) });
                Want(fire is not null && FireShapeLayings == before + 1, $"{called}'s fire laid {FireShapeLayings - before} times (want once, whatever its wear)");
                Want(fire is null || fire.Ridge[3..^3].All(p => placed.Outline.Any(r => Geometry2D.IsPointInPolygon(p - signature.At, r))), $"{called}'s flames stand off its roof");
                _fireShapes.Remove(signature.At);

                // Which kinds turn their front to the door is asked of where the yard lies, not of the list that turns them (A613).
                YardLayout laidOut = LayoutOf(yard, hw, hd, new Vector2(0f, -1f), new Vector2(0f, -hd), 4);
                bool strip = !IsAHome(yard) && (laidOut.YardAt - laidOut.RoofAt).Normalized().Y < -0.9f;
                Want(strip == YardBeforeTheDoor(yard), $"{called}'s yard is {(strip ? "before its door and its front does not turn to it" : "beside it and its front turns to its door")}");

                // What stands against its walls.
                if (IsAHome(yard))
                {
                    foreach (float side in new[] { -1f, 1f })
                    {
                        Vector2 butt = ButtBeside(placed, new Vector2(side, 0f), new Vector2(0f, 1f), hw, hd);
                        float off = placed.Outline.Min(r => DistanceToRing(butt, r));
                        Want(off is > 0.03f and < 0.1f && !placed.Outline.Any(r => Geometry2D.IsPointInPolygon(butt, r)), $"{called}'s water butt is {off:F2} from its wall");
                        Vector2[] larder = LarderAgainst(placed, new Vector2(0f, 1f), side, hw, hd);
                        Want(larder.All(p => !placed.Outline.Any(r => Geometry2D.IsPointInPolygon(p, r))) && larder.Min(p => placed.Outline.Min(r => DistanceToRing(p, r))) < 0.13f, $"{called}'s larder is under its roof or off its wall");
                    }
                }
                else if (YardBeforeTheDoor(yard))
                {
                    // Whichever side its door is on, its front — and the shape's step, its gable — is to it, on the ground the roof has.
                    foreach (Vector2 side in new[] { new Vector2(0f, -1f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(-1f, 0f) })
                    {
                        YardLayout l = LayoutOf(yard, hw, hd, side, side * hw, 4);
                        PlacedShape faced = PlacedOn(own, ground, hw, hd, side, l)!;
                        var roofBox = new Rect2(l.RoofAt - new Vector2(l.RoofHw, l.RoofHd), new Vector2(l.RoofHw, l.RoofHd) * 2f).Grow(RoofEaves + (yard == YardKind.Fisher ? 0.07f : 0.03f)); // a boat's two ends
                        bool atItsEnd = yard == YardKind.Infirmary && side.X != 0f; // a ward's door at its end: it lies along its ground all the same
                        Want(atItsEnd ? Mathf.Abs(faced.Way(new Vector2(1f, 0f)).X) > 0.99f : faced.Way(new Vector2(0f, -1f)).Dot(side) > 0.99f, $"{called}'s front looks {faced.Way(new Vector2(0f, -1f))} with its door to {side}");
                        if (yard == YardKind.Infirmary)
                        {
                            WardHolds(faced, $"{called} with its door to {side}", Want);
                        }

                        Want(faced.Outline.SelectMany(r => r).All(roofBox.HasPoint), $"{called} runs off its roof's ground with its door to {side}");
                        if (yard == YardKind.Tavern)
                        {
                            // Its five lit windows and door in the walls it has, wherever its door is along the front.
                            foreach (float along in new[] { -0.4f, 0f, 0.4f })
                            {
                                YardLayout inn = LayoutOf(yard, hw, hd, side, (side * hw) + (new Vector2(-side.Y, side.X) * along), 4);
                                PlacedShape hall = PlacedOn(own, ground, hw, hd, side, inn)!;
                                var yardPieces = new List<RoofPiece>();
                                YardUnder(yardPieces, new RoofFrame(Vector2.Zero, 0, 1f), yard, inn, new YardState(Stock: 3), 4, hall);
                                var slits = yardPieces.Where(p => IsLamplight(p) && p.Kind == RoofPieceKind.Line).ToList();
                                int off = slits.Count(p => !hall.Outline.Any(r => DistanceToRing((p.Points[0] + p.Points[1]) / 2f, r) < 0.02f));
                                Want(slits.Count == 5 && off == 0, $"{called}'s light: {slits.Count} windows, {off} not in its walls, its door to {side} at {along:F1}");
                            }
                        }
                    }
                }
                else if (yard is YardKind.Hunter or YardKind.Smith or YardKind.Tailor or YardKind.Workshop or YardKind.Bakery or YardKind.TradingPost or YardKind.Barn or YardKind.Brewery
                    or YardKind.Sawpit or YardKind.MasonsYard or YardKind.ClayPit or YardKind.Kiln or YardKind.Creamery or YardKind.Orchard or YardKind.Smokehouse)
                {
                    // The side it was drawn with a yard at is to its yard, whichever side that is, and nothing of its roof reaches in.
                    foreach (bool east in new[] { true, false })
                    {
                        YardLayout l = LayoutOf(yard, hw, hd, new Vector2(0f, -1f), new Vector2(east ? hw / 2f : -hw / 2f, -hd), 4);
                        PlacedShape shop = PlacedOn(own, ground, hw, hd, new Vector2(0f, -1f), l)!;
                        Vector2 toYard = (l.YardAt - l.RoofAt).Normalized();
                        float over = shop.Outline.SelectMany(r => r).Max(p => (p - l.RoofAt).Dot(toYard)) - l.RoofHw;
                        bool bay = yard == YardKind.Sawpit && v == 2; // its middle bay over the ends of the planks
                        Want(shop.Way(new Vector2(1f, 0f)).Dot(toYard) > 0.99f && (bay ? over is > 0.1f and < 0.17f : over < RoofEaves + 0.03f), $"{called}'s yard side looks {shop.Way(new Vector2(1f, 0f))} with its yard to {toYard}, {over:F2} over it");
                    }

                    if (yard is YardKind.Sawpit or YardKind.MasonsYard or YardKind.ClayPit or YardKind.Kiln or YardKind.Creamery or YardKind.Orchard or YardKind.Smokehouse)
                    {
                        // The work in its yard is out from under its roof; only planks may lie half sheltered, under a sawpit's middle bay.
                        YardLayout l = LayoutOf(yard, hw, hd, way, middle, 4);
                        var things = new List<RoofPiece>();
                        YardUnder(things, new RoofFrame(Vector2.Zero, 0, 1f), yard, l, new YardState(Stock: 3, Working: true), 4, placed);
                        bool Roofed(Vector2 p) => placed.Outline.Any(r => Geometry2D.IsPointInPolygon(p, r));
                        string[] planks = yard == YardKind.Sawpit ? things.Where(p => p.Part.Contains("plank") || p.Part.Contains("stack") || p.Part.Contains("bearer")).Select(p => p.Part).Distinct().ToArray() : Array.Empty<string>();
                        var covered = things.Where(p => p.Part.Length > 0 && !p.Part.Contains("ground") && !p.Part.Contains("shadow") && !planks.Contains(p.Part) && Roofed(p.Points.Aggregate(Vector2.Zero, (a, b) => a + b) / p.Points.Length)).Select(p => p.Part).Distinct().ToList();
                        Want(things.Count > 5 && covered.Count == 0, $"{called}'s {string.Join(", ", covered)} under its roof");
                    }

                    if (yard is YardKind.Smith or YardKind.Bakery)
                    {
                        RoofPiece? slit = LampsOf(new RoofSignature(own, at, wide, deep, 0, colour, false, north, at, 4, default, ground)).FirstOrDefault(p => p.Part == "lamplight door window");
                        Want(slit is not null && slit.Points.All(p => placed.Outline.Any(r => DistanceToRing(p - at, r) < 0.03f)), $"{called}'s fire light is not in its wall");
                    }
                }
                else if (yard is YardKind.Woodcutter or YardKind.Builder)
                {
                    foreach (bool east in new[] { true, false })
                    {
                        var doorway = new Vector2(east ? 0.4f : -0.4f, -hd);
                        YardLayout l = LayoutOf(yard, hw, hd, new Vector2(0f, -1f), doorway, 4);
                        PlacedShape hut = PlacedOn(own, ground, hw, hd, new Vector2(0f, -1f), l)!;
                        Vector2 toYard = (l.YardAt - l.RoofAt).Normalized();
                        var yardPieces = new List<RoofPiece>();
                        YardUnder(yardPieces, new RoofFrame(Vector2.Zero, 0, 1f), yard, l, new YardState(Stock: 3, Stock2: 4, Working: true), 4, hut);
                        string[] stock = yard == YardKind.Woodcutter ? new[] { "log pile" } : new[] { "planks", "cut stone" };
                        float clear = yard == YardKind.Woodcutter ? 0.05f : 0.01f; // boards lean near the wall they were sawn for
                        int under = yardPieces.Where(p => stock.Contains(p.Part)).SelectMany(p => p.Points).Count(p => hut.Outline.Any(r => Geometry2D.IsPointInPolygon(p, r) || DistanceToRing(p, r) < clear));
                        Want(stock.All(part => yardPieces.Any(p => p.Part == part)) && under == 0, $"{called}'s {string.Join(" and ", stock)}: {under} of their corners under its roof or against it");
                        float reach = hut.Outline.SelectMany(r => r).Max(p => (p - l.RoofAt).Dot(toYard)), away = hut.Outline.SelectMany(r => r).Max(p => (l.RoofAt - p).Dot(toYard));
                        Want(v == 2 ? reach > away + 0.05f : Mathf.Abs(reach - away) < 0.02f, $"{called} reaches {reach:F2} to its yard and {away:F2} away from it (want the third's porch or lean-to to the yard)");
                    }
                }
            }
        }

        // Dulled with age, straw and shakes stay warm: a silver one is slate, which does not burn.
        Color warm = DwellingRoofColourOf(BuildingKind.Home);
        Color tint = TintOf(Weathered(warm, Condition.Ruin), warm);
        Want(tint.B / tint.R < 1.35f && tint.Luminance < 0.8f && TintOf(warm, warm).IsEqualApprox(Colors.White), $"a ruined thatch is tinted {tint} (want darker, and little cooler)");

        Color turf = ColourOf(JobKind.Forester);
        Color aged = TintOf(Weathered(turf, Condition.Ruin), turf);
        Want(aged.R / aged.G < 1.15f && aged.B / aged.G < 1.15f && aged.Luminance < 0.8f, $"a ruined forester's turf is tinted {aged} (want darker, and no pinker: its boards are wood)");
        float[] wash = Enum.GetValues<Condition>().Order().Select(c => WearOver(Weathered(turf, c), turf).A).ToArray();
        Want(wash[0] == 0f && wash.Zip(wash.Skip(1)).All(w => w.Second > w.First + 0.03f) && WearOver(Weathered(warm, Condition.Ruin), warm).A == 0f, $"turf washed {string.Join("/", wash.Select(w => w.ToString("F2")))} as it wears (want none sound, thicker each step, and none on straw)");
        Want(RoofDrawing(RoofOf(JobKind.Forester), at, 0.8f, 0.8f, 0, Weathered(turf, Condition.Failing), 1f, north, at, 4, false, default, null, GroundOf(0, false)).Any(p => p.Part == "face wear")
            && RoofDrawing(RoofOf(JobKind.Forester), at, 0.8f, 0.8f, 0, turf, 1f, north, at, 4, false, default, null, GroundOf(0, false)).All(p => p.Part != "face wear"), "a failing forester's hut is not washed duller, or a sound one is");

        Color cloth = ColourOf(JobKind.Tailor);
        Want(WearOver(Weathered(cloth, Condition.Ruin), cloth).A > 0.2f && TintOf(Weathered(cloth, Condition.Ruin), cloth) is { } old && old.R / old.G < 1.15f, "a ruined tailor's green tiles go pink, or are not washed duller");

        // The strong colours (A613): washed duller step by step, never tinted toward another; the browns, the slates and the blues not washed.
        foreach (JobKind trade in new[] { JobKind.TavernKeeper, JobKind.Herbalist, JobKind.Brewer })
        {
            Color dye = ColourOf(trade);
            float[] over = Enum.GetValues<Condition>().Order().Select(c => WearOver(Weathered(dye, c), dye).A).ToArray();
            Color dulled = TintOf(Weathered(dye, Condition.Ruin), dye);
            Want(over[0] == 0f && over.Zip(over.Skip(1)).All(w => w.Second > w.First + 0.03f) && dulled.B / dulled.R < 1.05f, $"the {trade}'s roof washed {string.Join("/", over.Select(w => w.ToString("F2")))} as it wears, a ruin's tint {dulled} (want none sound, thicker each step, and no bluer)");
        }

        Want(new[] { ColourOf(JobKind.Baker), ColourOf(StoreKind.Barn), ColourOf(StoreKind.TradingPost), ColourOf(JobKind.Builder), LibraryColour, SlateRoofColour, TileRoofColour, ChapelRoofColour(true, ColourOf(JobKind.Priest)), ChapelRoofColour(false, ColourOf(JobKind.Priest)) }.All(c => WearOver(Weathered(c, Condition.Ruin), c).A == 0f), "a brown, a slate or a red tile roof is washed over as it wears");

        // Tile laid over tile (A613): a bakery's or a barn's roof tiles are a painting of their own, as the tailor's are.
        foreach (YardKind tiled in new[] { YardKind.Bakery, YardKind.Barn, YardKind.Tailor })
        {
            Color relaid = ShapeNamed(PaintedInVersions[tiled].Name, 0, RoofMaterial.Tile)?.Colour ?? default, before = ShapeNamed(PaintedInVersions[tiled].Name, 0, null)?.Colour ?? default;
            Want(relaid.IsEqualApprox(TileRoofColour) && !before.IsEqualApprox(relaid), $"the {tiled}'s roof tiles are painted in {relaid.ToHtml(false)}, its own in {before.ToHtml(false)} (want {TileRoofColour.ToHtml(false)}, and its own another)");
        }

        // A home's version and way round are its ground's: the two ways round are each other's mirror.
        Want(PlacedOn(RoofOf(BuildingKind.Home), GroundOf(1, false), 0.8f, 0.4f, new Vector2(0f, -1f), default!) is { } one
            && PlacedOn(RoofOf(BuildingKind.Home), GroundOf(1, true), 0.8f, 0.4f, new Vector2(0f, 1f), default!) is { } other
            && one.Outline[0].Zip(other.Outline[0]).All(p => p.First.IsEqualApprox(p.Second * new Vector2(-1f, 1f))), "a home laid the other way round is not its mirror, or turned with its door");

        // Kept, not laid again a frame.
        int laidBefore = RoofLayings;
        var kept = new RoofSignature(RoofOf(BuildingKind.Home), new Vector2(-900f, -900f), 1.6f, 0.8f, 0, warm, false, null, new Vector2(-900f, -900f), 3, default, GroundOf(1, false));
        RoofCache first = CachedRoof(kept, null);
        Want(ReferenceEquals(first, CachedRoof(kept, null)) && RoofLayings == laidBefore + 1, $"a version laid {RoofLayings - laidBefore} times over two frames (want once)");
        _roofCache.Remove(kept.At);

        return faults.Count == 0
            ? $"[widths] building versions: ✅ {PaintedInVersions.Count} kinds, {VersionsOfAKind} each, {sheets} sheets painted, sized and mipmapped; the version from the ground alone ({string.Join("/", worn)} of 9,600), the same for a site, a ruin and any number; {drawings} drawn, sited and burnt in their own shape, each laid once; steps, butts, larders, logs, planks and a tavern's windows at the wall it has; its front to its door's side; no ground given, as before"
            : "[widths] building versions: ⛔ " + string.Join("; ", faults);
    }

    /// <summary>
    /// An infirmary's ward with its roof off (A617): six beds on its own floor, none on another or on the stove, the stove under the
    /// chimney it was painted with, a sleeper in each bed taken; and nothing of its louvre or dormers left on it.
    /// </summary>
    private static void WardHolds(PlacedShape placed, string called, Action<bool, string> want)
    {
        var frame = new RoofFrame(Vector2.Zero, 0, 1f);
        var drawn = new List<RoofPiece>();
        PaintedVersion(drawn, frame, placed, placed.Shape.Colour, false, () => { }, () => OpenWard(new YardKit(drawn, frame), WardState(0, 4, 2), 4, WardIn(placed)));
        static Rect2 Bounds(RoofPiece p)
        {
            var low = new Vector2(p.Points.Min(q => q.X), p.Points.Min(q => q.Y));
            return new Rect2(low, new Vector2(p.Points.Max(q => q.X), p.Points.Max(q => q.Y)) - low);
        }

        List<RoofPiece> Of(string part) => drawn.Where(p => p.Part == part && p.Kind == RoofPieceKind.Fill).ToList();
        Vector2[][] walls = WardIn(placed).Walls;
        List<Rect2> beds = Of("bed").Select(b => Bounds(b).Grow(-0.005f)).ToList();
        want(beds.Count == InfirmaryBeds && Of("sleeper head").Count == 4 && Of("blanket folded").Count == 2 && Of("bedside remedy").Count == 2, $"{called}: {beds.Count} beds, {Of("sleeper head").Count} sleepers, {Of("blanket folded").Count} made (want 6, 4, 2)");
        want(drawn.Where(p => p.Part is "bed" or "stool" or "stove").SelectMany(p => p.Points).All(p => walls.Any(w => Geometry2D.IsPointInPolygon(p, w))), $"{called}: a bed, a stool or the stove is in its wall");
        want(beds.All(a => beds.Count(b => a.Intersects(b)) == 1), $"{called}: two beds in one place");
        List<RoofPiece> stoves = Of("stove");
        want(stoves.Count == 1 && FluesOf(drawn).Length == 1 && Bounds(stoves[0]).HasPoint(FluesOf(drawn)[0]) && beds.All(b => !b.Intersects(Bounds(stoves[0]))), $"{called}: its stove is not under its chimney, or a bed is on it");
        want(drawn.All(p => !p.Part.StartsWith("storey", StringComparison.Ordinal)), $"{called}: its roof is off and its louvre still there");
        float floor = Of("ward floor").Sum(p => AreaInside(p.Points)), room = walls.Sum(AreaInside);
        want(room > 1f && Mathf.Abs(floor - room) < 0.02f * room, $"{called}: {floor:F2} tiles of floor in walls round {room:F2}");
    }

    /// <summary>How much of an eave is inked at a zoom, in tiles: its pen's area over its width.</summary>
    private static float EaveInked(List<RoofPiece> eave, float ppt)
    {
        var points = (Vector2[])RoofLineRun(eave, ppt).Mesh.SurfaceGetArrays(0)[(int)Mesh.ArrayType.Vertex];
        return TrianglesArea(points) * ppt / 3f;
    }

    private static float TrianglesArea(Vector2[] triangles)
    {
        float area = 0f;
        for (int i = 0; i + 2 < triangles.Length; i += 3)
        {
            area += Mathf.Abs((triangles[i + 1] - triangles[i]).Cross(triangles[i + 2] - triangles[i])) / 2f;
        }

        return area;
    }

    private static float AreaInside(Vector2[] ring)
    {
        float twice = 0f;
        for (int i = 0; i < ring.Length; i++)
        {
            twice += ring[i].Cross(ring[(i + 1) % ring.Length]);
        }

        return Mathf.Abs(twice) / 2f;
    }

    private static float DistanceToRing(Vector2 p, Vector2[] ring) =>
        Enumerable.Range(0, ring.Length).Min(i => p.DistanceTo(Geometry2D.GetClosestPointToSegment(p, ring[i], ring[(i + 1) % ring.Length])));
}
