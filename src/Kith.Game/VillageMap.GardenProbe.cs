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

            // §2: each vegetable's growing bed in its own leaf, and its ready bed with the crop showing — a part only ready has.
            (Goods Veg, string Leaf, string Crop)[] looks =
            {
                (Goods.Cabbage, "cabbage", "cabbage heart"), (Goods.Onions, "onion spikes", "onion bulb"), (Goods.Carrots, "carrot fern", "carrot shoulder"),
                (Goods.Turnips, "turnip leaf", "turnip root"), (Goods.Beans, "bean leaf", "bean pod"),
            };
            foreach ((Goods veg, string leafPart, string cropPart) in looks)
            {
                List<RoofPiece> growing = Bed('G', veg), ready = Bed('R', veg);
                Color crop = GardenColours(veg).Crop;
                bool shows(List<RoofPiece> pieces) => pieces.Any(p => p.Part == cropPart && p.Kind == RoofPieceKind.Fill && p.Colour.IsEqualApprox(crop));
                Want(Has(growing, leafPart) && !shows(growing), $"{veg} growing has no {leafPart}, or its crop already shows");
                Want(shows(ready), $"{veg} ready shows no {cropPart} in its crop's colour");
            }

            // Bare: dug, the drills dark, nothing in it; sown: a seedling along the drills and no vegetable yet.
            string[] plants = { "cabbage", "onion spikes", "onion bulb", "carrot fern", "turnip leaf", "bean leaf", "bean canes", "garden seedling" };
            List<RoofPiece> bare = Bed('B', Goods.Onions), sown = Bed('S', Goods.Onions);
            Want(Has(bare, "garden bed") && Has(bare, "garden drills") && Has(bare, "garden wattle") && !bare.Any(p => plants.Contains(p.Part)),
                "a bare bed is not dug earth, drills and its wattle, or something grows in it");
            Want(sown.Count(p => p.Part == "garden seedling") >= 9 && !sown.Any(p => p.Part != "garden seedling" && plants.Contains(p.Part)),
                "a sown bed has no seedlings along its drills, or a vegetable already");

            // Every bed inside its tile, a path left between two that touch: nothing past 0.4 of a tile from its middle but its shadow.
            int beyond = 0;
            foreach (Goods veg in five)
            {
                foreach (char stage in "BSGR")
                {
                    beyond += Bed(stage, veg).Count(p => !p.Part.Contains("shadow", StringComparison.Ordinal)
                        && p.Points.Any(q => Mathf.Abs(q.X - centre.X) > 0.4f * ppt || Mathf.Abs(q.Y - centre.Y) > 0.4f * ppt));
                }
            }

            Want(beyond == 0, $"{beyond} pieces of a bed reach past 0.4 of a tile (no path left between beds)");

            // The five crops' colours apart from one another and from the dug earth.
            for (int i = 0; i < five.Length; i++)
            {
                Color a = GardenColours(five[i]).Crop;
                Want(GardenColourDistance(a, GardenEarth) > 0.25f, $"{five[i]}'s crop is near the dug earth's colour");
                for (int j = i + 1; j < five.Length; j++)
                {
                    Want(GardenColourDistance(a, GardenColours(five[j]).Crop) > 0.12f, $"{five[i]} and {five[j]} are near one colour");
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
                ? "[widths] kitchen garden and rye: ✅ each of the five growing in its own leaf and ready with its crop showing, in its own colour; bare dug with its drills and wattle, sown in seedlings; every bed inside 0.4 of a tile; the gardener's fork in hand at the bed and on the way whatever the trade, none for a child, the lift set down at the bed and carried to the store; sowing in spring, lifting in autumn; a smith's hammer and an elder's stick laid by for the fork; the five carried each its own, none as produce; piled in baskets; rye in sacks and on the shoulder"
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
