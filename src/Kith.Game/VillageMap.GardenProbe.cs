using Godot;
using Kith.Sim.World;

namespace Kith.Game;

/// <remarks>
/// The probe's <c>kitchen garden and rye:</c> line (A500, <c>specs/garden-art.md §4</c>) — every expectation named from the spec, never
/// read back from the code's own tables (art traps 17, 25). Rides on the painted buildings' line. Rye's paintings are checked on the
/// <c>painted crops:</c> and <c>dry year art:</c> lines, its icon and the five vegetables' on <c>ui icons:</c>.
/// </remarks>
public partial class VillageMap
{
    internal string TheKitchenGardenHolds()
    {
        try
        {
            var faults = new List<string>();
            void Want(bool ok, string what)
            {
                if (!ok)
                {
                    faults.Add(what);
                }
            }

            const float ppt = 40f;
            var centre = new Vector2(500f, 500f);
            List<RoofPiece> Bed(char stage, Goods veg)
            {
                var pieces = new List<RoofPiece>();
                GardenBed(new YardKit(pieces, new RoofFrame(centre, 0, ppt)), Vector2.Zero, stage, veg, 7);
                return pieces;
            }

            bool Has(List<RoofPiece> pieces, string part) => pieces.Any(p => p.Part == part);
            Goods[] five = { Goods.Cabbage, Goods.Onions, Goods.Carrots, Goods.Turnips, Goods.Beans };

            // §2: each bed one painting of dug earth, inside its tile with a path left (0.4 of a tile from its middle), and what grows in
            // it one painting over it, on the same ground; a bare bed the earth alone.
            foreach (Goods veg in five)
            {
                foreach (char stage in "BSGR")
                {
                    List<RoofPiece> bed = Bed(stage, veg);
                    Want(bed.Count == (stage == 'B' ? 1 : 2) && bed[0].Part == "garden bed"
                        && bed.All(p => p.Kind == RoofPieceKind.Textured && p.Material == RoofMaterial.GardenBeds && p.Points.SequenceEqual(bed[0].Points)),
                        $"{veg} at {stage} is {string.Join(" + ", bed.Select(p => p.Part))}, not the painted bed and what grows in it");
                    Want(!bed.Any(p => p.Points.Any(q => Mathf.Abs(q.X - centre.X) > (0.4f * ppt) + 1e-3f || Mathf.Abs(q.Y - centre.Y) > (0.4f * ppt) + 1e-3f)),
                        $"{veg} at {stage} reaches past 0.4 of a tile (no path left between beds)");
                }
            }

            var beside = new List<RoofPiece>();
            GardenBed(new YardKit(beside, new RoofFrame(centre, 0, ppt)), Vector2.Zero, 'B', Goods.Onions, 8);
            Want(beside[0].Uvs![0].X == Bed('B', Goods.Onions)[0].Uvs![1].X, "the next bed is not turned over");

            // The sheet, and what is painted in each cell a bed reads: only a ready bed shows its crop in the crop's own colour.
            Image? sheet = RoofTextureOf(RoofMaterial.GardenBeds)?.DiffuseTexture?.GetImage();
            if (sheet is null || sheet.GetWidth() != 1024 || sheet.GetHeight() != 1024 || !sheet.HasMipmaps())
            {
                faults.Add("the garden's sheet is missing, not 1024 square, or not mipmapped");
            }
            else
            {
                if (sheet.IsCompressed())
                {
                    sheet.Decompress();
                }

                int Points(RoofPiece piece, Func<Color, bool> asked)
                {
                    Vector2 a = piece.Uvs![0] * 1024f, b = piece.Uvs[2] * 1024f;
                    int found = 0;
                    for (int x = (int)Mathf.Min(a.X, b.X); x < (int)Mathf.Max(a.X, b.X); x += 2)
                    {
                        for (int y = (int)a.Y; y < (int)b.Y; y += 2)
                        {
                            Color c = sheet.GetPixel(x, y);
                            found += c.A > 0.9f && asked(c) ? 1 : 0;
                        }
                    }

                    return found;
                }

                // Cabbage's pale heart, the onion's amber bulb, the carrot's orange shoulder, the turnip's purple crown, the bean's pale pod.
                (Goods Veg, Func<Color, bool> Crop)[] crops =
                {
                    (Goods.Cabbage, c => c.G > 0.85f && c.R > 0.75f && c.B < 0.85f),
                    (Goods.Onions, c => c.R > 0.75f && c.G is > 0.45f and < 0.68f && c.B < 0.35f),
                    (Goods.Carrots, c => c.R > 0.8f && c.G is > 0.3f and < 0.52f && c.B < 0.3f),
                    (Goods.Turnips, c => c.R > c.G + 0.15f && c.B > c.G + 0.1f),
                    (Goods.Beans, c => c.G > 0.7f && c.R is > 0.6f and < 0.85f && c.B < 0.55f),
                };
                static bool Leaf(Color c) => c.G > c.R + 0.05f && c.G > c.B + 0.02f;
                foreach ((Goods veg, Func<Color, bool> crop) in crops)
                {
                    RoofPiece growing = Bed('G', veg)[^1], ready = Bed('R', veg)[^1];
                    int before = Points(growing, crop), after = Points(ready, crop), leaf = Points(growing, Leaf);
                    Want(leaf > 150 && after > 60 && before * 4 < after, $"{veg}: {leaf} leafy points growing, its crop on {before} growing and {after} ready (want leaf, and the crop only when ready)");
                }

                Want(Points(Bed('B', Goods.Onions)[0], c => c.R > c.G && c.G > c.B) > 6000 && Points(Bed('B', Goods.Onions)[0], Leaf) < 60,
                    "a bare bed is not painted in dug earth, or something grows in it");
                int seedlings = Points(Bed('S', Goods.Onions)[^1], Leaf);
                Want(seedlings is > 30 and < 1200, $"a sown bed shows {seedlings} green points (want seedlings, no vegetable yet)");
            }

            // The five heaped in baskets apart from one another.
            for (int i = 0; i < five.Length; i++)
            {
                for (int j = i + 1; j < five.Length; j++)
                {
                    Want(GardenColourDistance(GardenCropColour(five[i]), GardenCropColour(five[j])) > 0.12f, $"{five[i]} and {five[j]} are near one colour");
                }
            }

            // The gardener: the fork in hand at the bed and on the way, whatever the trade; a child none; the lift set down at the bed.
            FigureKey Key(VillagerState state, LifeStage stage, Goods? good) => PersonKeyOf(41, stage, JobKind.Smith, state, Vector2.Zero, good, false, false);
            FigureKey at = Key(VillagerState.InTheGarden, LifeStage.Adult, Goods.Onions);
            FigureKey walking = PersonKeyOf(41, LifeStage.Adult, JobKind.Smith, VillagerState.WalkingToTheGarden, new Vector2(1f, 0f), null, false, false);
            Want(at.Garden && at.Hold == FigureHold.Tool && at.Good is null, $"at a bed the smith holds {at.Hold} with {at.Good?.ToString() ?? "nothing"} (want the fork, the lift set down)");
            Want(walking.Garden && walking.Hold == FigureHold.Tool, $"out to the garden the smith holds {walking.Hold} (want the fork)");
            Want(!Key(VillagerState.InTheGarden, LifeStage.Child, null).Garden && !Key(VillagerState.Idle, LifeStage.Adult, null).Garden,
                "a child in the garden, or an idle adult, has the garden's fork");
            Want(Key(VillagerState.HaulingToStore, LifeStage.Adult, Goods.Onions) is { Hold: FigureHold.Front, Good: Goods.Onions, Garden: false },
                "the lift is not carried in the arms to the store");

            // Sowing in spring (the farmer's basket and seed), the fork's lift in autumn; anyone not in the garden their own trade.
            Want(GardenWorkOf(VillagerState.InTheGarden, Season.Spring) == (JobKind.Farmer, VillagerState.Sowing)
                && GardenWorkOf(VillagerState.InTheGarden, Season.Fall) == (JobKind.Farmer, VillagerState.Reaping)
                && GardenWorkOf(VillagerState.Forging, Season.Spring) is null,
                "the garden's work is not the sowing in spring and the lift in autumn, or reaches someone not in the garden");

            // Painted: the garden's fork in a smith's hand (a smith's own is the hammer); an elder's stick laid by for it.
            byte[] Painted(FigureKey k) => PersonPainter.Paint(k).Rgba;
            FigureKey smithAt = new(41, LifeStage.Adult, JobKind.Smith, FigurePose.Front, false, FigureHold.Tool, false, true, null, false, false, false);
            FigureKey farmerAt = smithAt with { Trade = JobKind.Farmer };
            Want(!Painted(smithAt with { Garden = true }).AsSpan().SequenceEqual(Painted(smithAt))
                && Painted(farmerAt with { Garden = true }).AsSpan().SequenceEqual(Painted(farmerAt)),
                "a smith in the garden holds the hammer, or a farmer's fork is not the garden's");
            FigureKey elder = smithAt with { Stage = LifeStage.Elder };
            Want(!Painted(elder with { Garden = true }).AsSpan().SequenceEqual(Painted(elder)), "an elder in the garden keeps the stick");

            // Carried in a basket, each its own: no two of the five alike, and none produce's red heap.
            FigureKey Carrying(Goods g) => new(41, LifeStage.Adult, null, FigurePose.Front, false, FigureHold.Front, false, false, g, false, false, false);
            var carried = five.Select(g => Painted(Carrying(g))).ToList();
            byte[] produce = Painted(Carrying(Goods.Produce));
            int alike = 0;
            for (int i = 0; i < five.Length; i++)
            {
                alike += carried[i].AsSpan().SequenceEqual(produce) ? 1 : 0;
                for (int j = i + 1; j < five.Length; j++)
                {
                    alike += carried[i].AsSpan().SequenceEqual(carried[j]) ? 1 : 0;
                }
            }

            Want(alike == 0, $"{alike} pairs of the five carried alike, or as produce");

            // Piled in baskets, never sacks; rye in sacks as the grains are.
            foreach (Goods g in five)
            {
                var pile = new List<RoofPiece>();
                PileOf(new YardKit(pile, new RoofFrame(centre, 0, ppt)), g, 3, Vector2.Zero, 0.3f, 0.2f, 7, true);
                Want(Has(pile, "basket") && !Has(pile, "sack"), $"{g} is piled without a basket, or in sacks");
            }

            var ryePile = new List<RoofPiece>();
            PileOf(new YardKit(ryePile, new RoofFrame(centre, 0, ppt)), Goods.Rye, 3, Vector2.Zero, 0.3f, 0.2f, 7, true);
            Want(ryePile.Any(p => p.Part.Contains("sack", StringComparison.Ordinal) || p.Part == "Rye"), "rye is not piled in sacks");
            Want(PersonPainter.OnTheShoulder(Goods.Rye), "rye is not carried as a sheaf on the shoulder");

            return faults.Count == 0
                ? "[widths] kitchen garden and rye: ✅ every bed its painting inside 0.4 of a tile, what grows in it painted over; each of the five in leaf growing and its crop's colour showing only when ready; bare dug earth, sown in seedlings; the gardener's fork in hand at the bed and on the way whatever the trade, none for a child, the lift set down at the bed and carried to the store; sowing in spring, lifting in autumn; a smith's hammer and an elder's stick laid by for the fork; the five carried each its own, none as produce; piled in baskets; rye in sacks and on the shoulder"
                : $"[widths] kitchen garden and rye: ⛔ {string.Join("; ", faults)}";
        }
        catch (Exception e)
        {
            GD.PushError($"[Kith] the kitchen garden probe threw: {e}");
            return $"[widths] kitchen garden and rye: ⛔ threw {e.GetType().Name}: {e.Message}";
        }
    }

    private static float GardenColourDistance(Color a, Color b) => Mathf.Sqrt(((a.R - b.R) * (a.R - b.R)) + ((a.G - b.G) * (a.G - b.G)) + ((a.B - b.B) * (a.B - b.B)));
}
