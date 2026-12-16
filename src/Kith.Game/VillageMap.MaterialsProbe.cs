using Godot;
using Kith.Sim.World;

namespace Kith.Game;

/// <remarks>
/// The probe's <c>materials:</c> line (A512, <c>specs/materials-art.md §7</c>) — every expectation named from the spec, never read back
/// from the code's own tables (art traps 17, 25). Printed with the people's lines, after <c>kitchen:</c>. The fourteen icons are checked on
/// <c>ui icons:</c>, the four build cards on the build bar's own line. ⚠️ Nothing is drawn headless (D340): the four on the map, the kiln's
/// smoke and a re-roofed home are the window's proof.
/// </remarks>
public partial class VillageMap
{
    private string TheMaterialsHold()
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

            static bool Has(List<RoofPiece> pieces, string part) => pieces.Any(p => p.Part == part);

            // §2: the four by their trades — the sawpit and the kiln shingled (they burn, as their rows say), the mason's yard in slate and
            // the clay pit under turf (they never burn); each over its own yard.
            RoofLook sawpit = RoofOf(JobKind.Sawyer), masons = RoofOf(JobKind.Mason), clayPit = RoofOf(JobKind.ClayDigger), kiln = RoofOf(JobKind.Potter);
            Want(sawpit.Material == RoofMaterial.Shingle && sawpit.Yard == YardKind.Sawpit, "the sawpit is not a shingled shed over its own yard");
            Want(masons.Material == RoofMaterial.Slate && masons.Yard == YardKind.MasonsYard, "the mason's yard is not slated over its own yard");
            Want(clayPit.Material == RoofMaterial.Turf && clayPit.Yard == YardKind.ClayPit, "the clay pit is not a turf shelter over its own yard");
            Want(kiln.Material == RoofMaterial.Shingle && kiln.Yard == YardKind.Kiln, "the kiln is not a shingled shed over its own yard");

            // §2.3, §2.4: the clay pit's turf in turf's green, the kiln's shed in weathered boards — never the potter's red, a tile's colour.
            Want(ColourOf(JobKind.ClayDigger) == new Color("#76804e"), $"the clay pit's turf is {ColourOf(JobKind.ClayDigger).ToHtml(false)} (want 76804e)");
            Want(ColourOf(JobKind.Potter) == new Color("#7d6650"), $"the kiln's shed is {ColourOf(JobKind.Potter).ToHtml(false)} (want 7d6650)");

            const float ppt = 40f;
            var centre = new Vector2(500f, 500f);
            Color colour = new("#9a7a52");
            List<RoofPiece> Draw(RoofLook look, YardState s) => RoofDrawing(look, centre, 2f, 2f, 0, colour, ppt, null, centre, 5, false, s);
            var stone = new YardState(Working: true, Stock2: MakingFirst);
            var second = new YardState(Working: true, Stock2: MakingSecond);
            var idle = new YardState(Working: false, Stock2: MakingSecond);

            // §2.4: the kiln smokes from its crown — its vent the one flue, and no chimney; the other three keep no fire at all.
            int kilnFlues = FluesOf(Draw(kiln, stone)).Length;
            int cold = FluesOf(Draw(sawpit, stone)).Length + FluesOf(Draw(masons, stone)).Length + FluesOf(Draw(clayPit, stone)).Length;
            Want(kilnFlues == 1 && Has(Draw(kiln, stone), KilnVent) && !Has(Draw(kiln, stone), "chimney"), $"the kiln has {kilnFlues} flues (want its crown's vent, one, and no chimney)");
            Want(cold == 0, $"the sawpit, the mason's yard and the clay pit have {cold} flues (want none: they keep no fire)");

            // §2.1: the sawpit — the pit and its log always, the planks stacked; the saw, the sawdust only while it saws.
            List<RoofPiece> saws = Draw(sawpit, stone), sawStill = Draw(sawpit, idle);
            Want(Has(saws, "saw pit") && Has(saws, "pit log") && Has(saws, "pit saw") && Has(saws, "pit saw tiller") && Has(saws, "sawdust") && Has(saws, "sawn plank"),
                "a working sawpit lacks the pit, the log, the saw with its tiller, the sawdust or the planks");
            Want(Has(sawStill, "saw pit") && Has(sawStill, "pit log") && Has(sawStill, "sawn plank") && !Has(sawStill, "pit saw") && !Has(sawStill, "sawdust"),
                "an idle sawpit shows the saw or the sawdust, or has lost its pit, log or planks");

            // §2.2: the mason's yard — a block on the banker, tooled, while it cuts stone; a slab split into slates while it makes slate;
            // the mallet, chisel and chips only at work; the blocks and the slates always.
            List<RoofPiece> cuts = Draw(masons, stone), splits = Draw(masons, second), masonStill = Draw(masons, idle);
            Want(Has(cuts, "block on the banker") && Has(cuts, "tooled face") && !Has(cuts, "slate slab") && Has(cuts, "mallet") && Has(cuts, "chisel") && Has(cuts, "stone chips"),
                "a mason cutting stone has no tooled block on the banker, or a slab, or no mallet, chisel or chips");
            Want(Has(splits, "slate slab") && Has(splits, "split slate") && !Has(splits, "block on the banker"), "a mason making slate is not splitting a slab on the banker");
            Want(!Has(masonStill, "mallet") && !Has(masonStill, "stone chips") && !Has(masonStill, "slate slab") && Has(masonStill, "dressed block") && Has(masonStill, "slate"),
                "an idle mason's yard has the tools out or a slab split, or has lost its blocks or slates");

            // §2.3: the clay pit — the wet cut and its water always; the spade, the cut blocks and the plank only while it digs.
            List<RoofPiece> digs = Draw(clayPit, stone), clayStill = Draw(clayPit, idle);
            Want(Has(digs, "clay cut") && Has(digs, "clay water") && Has(digs, "clay spade") && Has(digs, "cut clay") && Has(digs, "clay plank"),
                "a working clay pit lacks the cut, the water, the spade, the cut blocks or the plank");
            Want(Has(clayStill, "clay cut") && Has(clayStill, "clay water") && !Has(clayStill, "clay spade") && !Has(clayStill, "cut clay"),
                "an idle clay pit shows the spade or cut blocks, or has lost its cut or water");

            // §2.4: the kiln — the dome and its mouth always, the green bricks drying; the fire in its mouth only while it fires; bricks
            // stacked when it makes bricks, tiles when it makes tiles.
            List<RoofPiece> bricks = Draw(kiln, stone), tiles = Draw(kiln, second), kilnStill = Draw(kiln, idle);
            Want(Has(bricks, "kiln") && Has(bricks, "kiln mouth") && Has(bricks, "kiln fire") && Has(bricks, "green brick") && Has(bricks, "brick stack") && !Has(bricks, "tile row"),
                "a kiln firing bricks lacks its dome, mouth, fire, green bricks or brick stack, or stacks tiles");
            Want(Has(tiles, "tile row") && !Has(tiles, "brick stack"), "a kiln firing roof tiles does not stack tiles, or stacks bricks");
            Want(Has(kilnStill, "kiln") && !Has(kilnStill, "kiln fire"), "an idle kiln's mouth is lit, or its dome is gone");

            // §2.2, §2.4: which of its two a hut is making — its own good 1, its second 2, else 0.
            Want(MakingOf(null, Goods.CutStone, Goods.Slate) == 0 && MakingOf(Goods.CutStone, Goods.CutStone, Goods.Slate) == 1
                && MakingOf(Goods.Slate, Goods.CutStone, Goods.Slate) == 2 && MakingOf(Goods.Bricks, Goods.Bricks, Goods.RoofTiles) == 1
                && MakingOf(Goods.RoofTiles, Goods.Bricks, Goods.RoofTiles) == 2 && MakingOf(Goods.Logs, Goods.CutStone, Goods.Slate) == 0
                && MakingOf(Goods.Slate, Goods.Planks, null) == 0, "a hut's making is not 1 for its own good, 2 for its second and 0 otherwise");

            // §2.5: a re-roof takes its roof's own colour — slate a dark grey, tiles fired terracotta; anything else, and no pitched roof, its own.
            Color own = new("#a8823e");
            RoofLook pitched = new(RoofForm.Roof, RoofMaterial.Thatch), market = new(RoofForm.Market, RoofMaterial.Thatch);
            Want(RoofPaintOf(own, pitched, Goods.Slate) == new Color("#5d6267") && RoofPaintOf(own, pitched, Goods.RoofTiles) == new Color("#9a4528"),
                "a slate re-roof is not 5d6267, or a tile re-roof not 9a4528");
            Want(RoofPaintOf(own, pitched, null) == own && RoofPaintOf(own, market, Goods.Slate) == own && RoofPaintOf(own, null, Goods.RoofTiles) == own,
                "a roof never re-laid, or a look that is no pitched roof, lost its own colour");

            // §4: carried — the planks on the shoulder, the bricks in a hod there; the cut stone, the clay, the tiles and the slates in the arms.
            Want(PersonPainter.OnTheShoulder(Goods.Planks) && PersonPainter.OnTheShoulder(Goods.Bricks) && !PersonPainter.OnTheShoulder(Goods.CutStone)
                && !PersonPainter.OnTheShoulder(Goods.Clay) && !PersonPainter.OnTheShoulder(Goods.RoofTiles) && !PersonPainter.OnTheShoulder(Goods.Slate),
                "the planks or the bricks are not on the shoulder, or the stone, clay, tiles or slate are");
            FigureHold HoldFor(Goods g) => PersonPainter.OnTheShoulder(g) ? FigureHold.None : FigureHold.Front;
            PaintedFigure Carrying(Goods? g, FigureHold hold) =>
                PersonPainter.Paint(new FigureKey(61, LifeStage.Adult, null, FigurePose.Front, false, hold, false, false, g, false, false, false));
            bool[] Shape(Goods g)
            {
                PaintedFigure with = Carrying(g, HoldFor(g)), bare = Carrying(null, HoldFor(g));
                if (with.Width != bare.Width || with.Height != bare.Height)
                {
                    return Array.Empty<bool>();
                }

                var mine = new bool[with.Rgba.Length / 4];
                for (int i = 0; i < mine.Length; i++)
                {
                    for (int ch = 0; ch < 4 && !mine[i]; ch++)
                    {
                        mine[i] = Math.Abs(with.Rgba[(i * 4) + ch] - bare.Rgba[(i * 4) + ch]) > 8;
                    }
                }

                return mine;
            }

            static float Apart(bool[] a, bool[] b)
            {
                if (a.Length != b.Length || a.Length == 0)
                {
                    return 1f;
                }

                int either = 0, one = 0;
                for (int i = 0; i < a.Length; i++)
                {
                    either += a[i] || b[i] ? 1 : 0;
                    one += a[i] != b[i] ? 1 : 0;
                }

                return either == 0 ? 0f : one / (float)either;
            }

            const float AlikeBelow = 0.05f;
            Goods[] six = { Goods.Planks, Goods.CutStone, Goods.Clay, Goods.Bricks, Goods.RoofTiles, Goods.Slate };
            Goods[] others = { Goods.Logs, Goods.Stone, Goods.Firewood, Goods.Iron, Goods.Bread, Goods.Cheese };
            float closest = 1f;
            string closestTwo = "";
            int alike = 0;
            foreach (Goods g in six)
            {
                foreach (Goods o in six.Where(x => x > g).Concat(others))
                {
                    float apart = Apart(Shape(g), Shape(o));
                    alike += apart < AlikeBelow ? 1 : 0;
                    if (apart < closest)
                    {
                        closest = apart;
                        closestTwo = $"{g} and {o}";
                    }
                }
            }

            Want(alike == 0, $"{alike} pairs of the materials' carried in one shape (the closest, {closestTwo}, {closest:P0} apart, want {AlikeBelow:P0})");

            // §4: piled — boards on bearers, dressed blocks, wet lumps, brick stacks, tiles in rows, slates racked; none as a sack or a log.
            List<RoofPiece> Pile(Goods g)
            {
                var pieces = new List<RoofPiece>();
                PileOf(new YardKit(pieces, new RoofFrame(centre, 0, ppt)), g, 3, Vector2.Zero, 0.3f, 0.2f, 7, true);
                return pieces;
            }

            Want(Has(Pile(Goods.Planks), "plank") && Has(Pile(Goods.CutStone), "dressed block") && Has(Pile(Goods.Clay), "clay")
                && Has(Pile(Goods.Bricks), "brick stack") && Has(Pile(Goods.RoofTiles), "tile row") && Has(Pile(Goods.Slate), "slate")
                && !six.Any(g => Has(Pile(g), "sack") || Has(Pile(g), "log")),
                "planks, cut stone, clay, bricks, roof tiles or slate are not piled as boards, blocks, lumps, stacks, tile rows and slates (or as sacks or logs)");

            return faults.Count == 0
                ? $"[widths] materials: ✅ the sawpit and the kiln shingled, the mason's yard slated, the clay pit under turf in turf green, the kiln's shed in boards' brown; the kiln smoking from its crown ({kilnFlues} flue, no chimney), the other three fireless; the saw and the sawdust only while the pit saws; the mason's block tooled for stone and the slab split for slate, his tools out only at work; the clay pit's spade and cut blocks only while it digs; the kiln's fire only while it fires, bricks or tiles stacked as it makes them; a re-roof slate 5d6267 or tiles 9a4528, anything else its own; planks and the hod on the shoulder, the rest in the arms, the closest, {closestTwo}, {closest:P0} apart; piled as boards, blocks, lumps, stacks, tile rows and slates"
                : $"[widths] materials: ⛔ {string.Join("; ", faults)}";
        }
        catch (Exception e)
        {
            GD.PushError($"[Kith] the materials probe threw: {e}");
            return $"[widths] materials: ⛔ threw {e.GetType().Name}: {e.Message}";
        }
    }
}
