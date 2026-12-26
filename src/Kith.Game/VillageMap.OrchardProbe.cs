using Godot;
using Kith.Sim.World;

namespace Kith.Game;

/// <remarks>
/// The probe's <c>orchard and its bees:</c> line (A497, <c>specs/orchard-art.md §4</c>) — every expectation named from the spec, never
/// read back from the code's own tables (art traps 17, 25). Rides on the painted buildings' line.
/// </remarks>
public partial class VillageMap
{
    internal string TheOrchardAndTheBeesHold()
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

            // §2: the orchard a small shingled shed with its own yard; the apiary no roof at all — its own form.
            Want(OrchardLook.Form == RoofForm.Roof && OrchardLook.Material == RoofMaterial.Shingle && OrchardLook.Yard == YardKind.Orchard,
                $"the orchard is a {OrchardLook.Form} in {OrchardLook.Material} with a {OrchardLook.Yard} yard (want a shingled roof, its own yard)");
            Want(RoofOf(JobKind.Beekeeper).Form == RoofForm.Apiary, $"the apiary is a {RoofOf(JobKind.Beekeeper).Form} (want its bench and skeps)");

            // The shed's roof its own olive-grey, not the farmer's orange, and weathered as every roof.
            Color farmer = TradeGlyph.ColourOf(JobKind.Farmer);
            Want(OrchardRoof.Luminance > farmer.Luminance + 0.12f && RoofOf(JobKind.Farmer) != OrchardLook,
                $"the orchard's shed is the farmhouse, or near the farmer's dark ({OrchardRoof.Luminance:F2} against {farmer.Luminance:F2})");
            Want(!Weathered(OrchardRoof, Condition.Worn).IsEqualApprox(OrchardRoof), "a worn orchard's shed is as fresh as a sound one's");

            // Drawn at 40 px a tile, the door north at no turn: the orchard on its 2 × 1, the apiary on its 1 × 1, at 0.8 of them.
            const float ppt = 40f;
            var centre = new Vector2(500f, 500f);
            var door = new Door(default, default, Compass.North, Compass.North, DoorBlock.None, default, false);
            bool Has(List<RoofPiece> pieces, string part) => pieces.Any(p => p.Part == part);
            int Count(List<RoofPiece> pieces, string part) => pieces.Count(p => p.Part == part && p.Kind == RoofPieceKind.Fill);
            List<RoofPiece> Orchard(byte stock, bool fallenIn) =>
                RoofDrawing(OrchardLook, centre, 1.6f, 0.8f, 0, OrchardRoof, ppt, door, centre, 7, fallenIn, new YardState(Stock: stock, Stock2: 1));
            List<RoofPiece> Apiary(byte honey, bool worn, bool fallenIn) =>
                RoofDrawing(ApiaryLook, centre, 0.8f, 0.8f, 0, TradeGlyph.ColourOf(JobKind.Beekeeper), ppt, door, centre, 7, fallenIn, new YardState(Stock: honey, Stock2: (byte)(worn ? 1 : 0)));

            List<RoofPiece> shed = Orchard(3, false), bare = Orchard(0, false);
            Want(shed.Any(p => p.Kind == RoofPieceKind.Textured) && Has(shed, "ladder") && Has(shed, "crate"), "the orchard lacks its shingled roof, its ladder or its crates");
            Want(Has(shed, "fruit") && !Has(bare, "fruit"), "the orchard's fruit is not shown while held, or shown when there is none");

            List<RoofPiece> hives = Apiary(4, false, false), empty = Apiary(0, false, false), worn = Apiary(4, true, false), ruin = Apiary(4, false, true);
            Want(!hives.Any(p => p.Kind == RoofPieceKind.Textured && p.Part != "honey crock"), "the apiary has a roof");
            Want(Has(hives, "bench") && Count(hives, "skep") == 3 && Has(hives, "skep coil") && Has(hives, "skep mouth"), $"the apiary is not a bench and three coiled skeps ({Count(hives, "skep")} skeps)");
            int crocks = hives.Count(p => p.Part == "honey crock");
            Want(crocks == 4 && !Has(empty, "honey crock"), $"the apiary shows {crocks} crocks at a level of 4, or some with none");
            Want(Has(worn, "skep hole") && !Has(hives, "skep hole") && worn.Any(p => p.Part == "grass"), "a worn apiary has no holed skep or grass, or a sound one has the hole");
            Want(Count(ruin, "bench") == 2 && Count(ruin, "skep") == 3 && !Has(ruin, "skep coil"), "a ruined apiary's bench is not in two, or its skeps stand");
            Want(!hives.Any(p => p.Part.StartsWith("bee", StringComparison.Ordinal) && p.Part != "bench" && p.Part != "bench shadow"), "the apiary's picture holds bees (they fly, they are not in the picture)");

            // Everything on its ground: no point past the whole tiles it stands on (and the yards probe's 0.03 of a tile) but the
            // shadows, the step and the trodden ground — the yards probe's rule.
            foreach ((string name, List<RoofPiece> pieces, float wide, float deep) in new[] { ("orchard", shed, 1.6f, 0.8f), ("apiary", hives, 0.8f, 0.8f), ("ruined apiary", ruin, 0.8f, 0.8f) })
            {
                float reachX = ((wide / 0.8f / 2f) + 0.03f) * ppt, reachY = ((deep / 0.8f / 2f) + 0.03f) * ppt;
                RoofPiece[] off = pieces.Where(p => !p.Part.Contains("shadow", StringComparison.Ordinal) && !p.Part.Contains("ground", StringComparison.Ordinal) && p.Part != "step"
                    && p.Points.Any(q => Mathf.Abs(q.X - centre.X) > reachX || Mathf.Abs(q.Y - centre.Y) > reachY)).ToArray();
                float worst = off.SelectMany(p => p.Points).Select(q => Mathf.Max(Mathf.Abs(q.X - centre.X) - reachX, Mathf.Abs(q.Y - centre.Y) - reachY)).DefaultIfEmpty(0f).Max() / ppt;
                Want(off.Length == 0, $"the {name}'s {string.Join(", ", off.Select(p => p.Part).Distinct())} off its ground (by {worst:F2} of a tile)");
            }

            // The fruit trees: young for the first third of the wait, growing until it bears, bearing after (§2).
            Want(AgeOf(0, 20) == FruitAge.Young && AgeOf(6, 20) == FruitAge.Young && AgeOf(7, 20) == FruitAge.Growing && AgeOf(19, 20) == FruitAge.Growing && AgeOf(20, 20) == FruitAge.Bearing,
                "a tree's age is not young, growing, bearing at a third and the whole of its wait");

            // A bearing tree blossoms in spring, leafs in summer, turns in autumn, bare in winter, in fruit while the ground says so;
            // the young and the growing only leaf and go bare.
            Want(LookOf(FruitAge.Bearing, 0, false) == FruitLook.Blossom && LookOf(FruitAge.Bearing, 1, false) == FruitLook.Leaf
                && LookOf(FruitAge.Bearing, 2, false) == FruitLook.Turned && LookOf(FruitAge.Bearing, 3, false) == FruitLook.Bare && LookOf(FruitAge.Bearing, 2, true) == FruitLook.Fruit,
                "a bearing tree's year is not blossom, leaf, turned, bare, and fruit while fruiting");
            Want(LookOf(FruitAge.Young, 0, false) == FruitLook.Young && LookOf(FruitAge.Young, 3, false) == FruitLook.YoungBare
                && LookOf(FruitAge.Growing, 1, false) == FruitLook.Growing && LookOf(FruitAge.Growing, 3, false) == FruitLook.GrowingBare,
                "a young or growing tree blossoms, or keeps its leaves in winter");

            // The season's turn crossfades: halfway from spring to summer the blossom whole and the leaf half over it; into winter the
            // leaves fade as the branches come.
            (FruitLook f0, float a0, FruitLook t0, float b0) = FruitTreeAt(FruitAge.Bearing, 0.5f, false);
            Want(f0 == FruitLook.Blossom && t0 == FruitLook.Leaf && Mathf.IsEqualApprox(a0, 1f) && Mathf.IsEqualApprox(b0, 0.5f), $"spring into summer is {f0} {a0:F2} under {t0} {b0:F2}");
            (FruitLook f1, float a1, FruitLook t1, float b1) = FruitTreeAt(FruitAge.Bearing, 2.25f, false);
            Want(f1 == FruitLook.Turned && t1 == FruitLook.Bare && Mathf.IsEqualApprox(a1, 0.75f) && Mathf.IsEqualApprox(b1, 0.25f), $"autumn into winter is {f1} {a1:F2} under {t1} {b1:F2}");
            (FruitLook f2, _, _, float b2) = FruitTreeAt(FruitAge.Bearing, 1f, false);
            Want(f2 == FruitLook.Leaf && b2 == 0f, "a season's first day crossfades");

            // The atlas: two trees a fruit, apples, pears, cherries; nine looks; loaded and the size it was painted.
            Want(FruitRowOf("apples", 0) == 0 && FruitRowOf("apples", 1) == 1 && FruitRowOf("pears", 0) == 2 && FruitRowOf("cherries", 1) == 5 && FruitRowOf("quinces", 0) == 0,
                "the atlas's rows are not apples, pears, cherries, two each, a stranger as apples");
            Texture2D? atlas = TheFruitAtlas()?.DiffuseTexture;
            Want(atlas is not null && atlas.GetWidth() == 9 * FruitCell && atlas.GetHeight() == 6 * FruitCell,
                $"the fruit trees' atlas is {(atlas is null ? "missing" : $"{atlas.GetWidth()}x{atlas.GetHeight()}")} (want 9 × 6 cells of {FruitCell})");

            // The bees: at the closest two zoom steps only; each within its reach of the skeps, moving, no two on one path.
            Want(BeesShowAt(MaxPixelsPerTile) && BeesShowAt(MaxPixelsPerTile / ZoomStep) && !BeesShowAt(MaxPixelsPerTile / ZoomStep / ZoomStep),
                "the bees do not show at the closest two zoom steps, or show at the third");
            Want(BeesFlyAbout(true, Condition.Worn) && !BeesFlyAbout(true, Condition.Ruin) && !BeesFlyAbout(false, Condition.Sound), "bees fly about a ruin or a closed apiary, or not about a worn one");
            int strays = 0, still = 0;
            for (int seed = 1; seed <= 20; seed++)
            {
                for (int i = 0; i < BeesInTheAir; i++)
                {
                    for (double t = 0; t < 30; t += 0.7)
                    {
                        Vector2 at = BeeAt(seed, i, t);
                        if (Mathf.Abs(at.X) > 1.6f + 0.001f || Mathf.Abs(at.Y) > 1.12f + 0.001f)
                        {
                            strays++;
                        }

                        if (BeeAt(seed, i, t + 0.25).DistanceTo(at) < 0.01f)
                        {
                            still++;
                        }
                    }
                }
            }

            Want(strays == 0, $"{strays} bees out past a tile and six tenths of their skeps");
            Want(still < 20, $"{still} bees stand still a quarter second on");
            Want(BeeAt(5, 0, 3.0).DistanceTo(BeeAt(5, 1, 3.0)) > 0.01f || BeeAt(5, 0, 7.0).DistanceTo(BeeAt(5, 1, 7.0)) > 0.01f, "two bees fly one path");

            // The beekeeper veiled, a smoker at work — and nobody else.
            Want(PersonPainter.HeadAndToolOf(JobKind.Beekeeper) == "Veiled Smoker", $"the beekeeper wears {PersonPainter.HeadAndToolOf(JobKind.Beekeeper)} (want Veiled Smoker)");
            string[] veiled = Enum.GetValues<JobKind>().Where(j => j != JobKind.Beekeeper && PersonPainter.HeadAndToolOf(j).StartsWith("Veiled ", StringComparison.Ordinal)).Select(j => j.ToString()).ToArray();
            Want(veiled.Length == 0, $"{string.Join(", ", veiled)} veiled too");

            // Piled: fruit in baskets, honey in crocks.
            foreach ((Goods good, string part) in new[] { (Goods.Apples, "basket"), (Goods.Pears, "basket"), (Goods.Cherries, "basket"), (Goods.Honey, "Honey") })
            {
                var pile = new List<RoofPiece>();
                PileOf(new YardKit(pile, new RoofFrame(centre, 0, ppt)), good, 3, Vector2.Zero, 0.3f, 0.2f, 7, true);
                Want(Has(pile, part) && Has(pile, good.ToString()), $"{good} is piled without a {part}, or not as itself");
            }

            return faults.Count == 0
                ? "[widths] orchard and its bees: ✅ the orchard a shingled shed in its own olive, weathered, its ladder and crates, fruit only while held; the apiary roofless, a bench and three coiled skeps, a crock a level, worn holed and grassy, ruined bench in two and skeps over, no bees in its picture; all on its ground; the fruit trees young, growing, bearing at a third and the whole wait, blossom, leaf, turned, bare and fruit, crossfaded, three fruits two trees each, the atlas 9 × 6; the bees at the closest two zooms only, never about a ruin or a closed apiary, within reach, moving, each its own path; the beekeeper veiled with a smoker and nobody else; fruit piled in baskets, honey in crocks"
                : $"[widths] orchard and its bees: ⛔ {string.Join("; ", faults)}";
        }
        catch (Exception e)
        {
            GD.PushError($"[Kith] the orchard and its bees probe threw: {e}");
            return $"[widths] orchard and its bees: ⛔ threw {e.GetType().Name}: {e.Message}";
        }
    }
}
