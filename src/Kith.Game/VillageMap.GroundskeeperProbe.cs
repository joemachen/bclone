using Kith.Sim.World;
using Godot;

namespace Kith.Game;

/// <remarks>
/// The probe's <c>groundskeeper:</c> line (A356, <c>specs/cemetery-leftovers-art.md §4</c>), named from the spec's calls 6–10: the look
/// (the yew gown, the felt hat), the hand-bier out empty and back laden and set down by the gate once the grave is begun, dig then fill
/// by the work's days left, the rake, the family's clasped hands, bowed head and posy turned to the stone, the posy at the stone through
/// their days, and the digger at the place the sim will give. It rides on <c>cemetery:</c>'s return (trap 73).
/// </remarks>
public partial class VillageMap
{
    internal static string TheGroundskeeperHolds()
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

            // A colour as painted: lit from the left, so up to 18 % of the pen's ink mixed in toward the right (Finish).
            static bool Is(byte[] px, int i, PersonPainter.Rgb c)
            {
                if (px[i + 3] <= 200)
                {
                    return false;
                }

                for (int k = 0; k <= 18; k++)
                {
                    float d = k / 100f;
                    if (Math.Abs(px[i] - Mix(c.R, PersonPainter.Ink.R, d)) <= 8 && Math.Abs(px[i + 1] - Mix(c.G, PersonPainter.Ink.G, d)) <= 8
                        && Math.Abs(px[i + 2] - Mix(c.B, PersonPainter.Ink.B, d)) <= 8)
                    {
                        return true;
                    }
                }

                return false;
            }

            static float Mix(byte a, byte b, float d) => a + ((b - a) * d);

            static int Count(PaintedFigure p, PersonPainter.Rgb c)
            {
                int n = 0;
                for (int i = 0; i < p.Rgba.Length; i += 4)
                {
                    n += Is(p.Rgba, i, c) ? 1 : 0;
                }

                return n;
            }

            static int RightmostInk(PaintedFigure p)
            {
                int most = -1;
                for (int i = 0; i < p.Rgba.Length; i += 4)
                {
                    if (p.Rgba[i + 3] > 128)
                    {
                        most = Math.Max(most, (i / 4) % p.Width);
                    }
                }

                return most;
            }

            const int id = 66;
            JobKind gk = JobKind.Groundskeeper;
            FigureKey Key(VillagerState s, Vector2 heading, JobKind? trade = JobKind.Groundskeeper, LifeStage stage = LifeStage.Adult) =>
                PersonKeyOf(id, stage, trade, s, heading, null, coat: false, cart: false);

            // Call 6 A: the yew gown and the dark felt hat, the spade.
            PersonPainter.Rgb yew = PersonPainter.Pigment(PersonPainter.GroundskeeperYew), felt = PersonPainter.Rgb.Hex("#4a3a2e");
            PaintedFigure keeper = PersonPainter.Paint(Key(VillagerState.Idle, new Vector2(1f, 0f)));
            PaintedFigure labourer = PersonPainter.Paint(Key(VillagerState.Idle, new Vector2(1f, 0f), trade: null));
            int yewPx = Count(keeper, yew), feltPx = Count(keeper, felt);
            Want(yewPx > 150 && feltPx > 10 && Count(labourer, yew) < 5, $"the keeper's yew gown is {yewPx} px and the felt hat {feltPx} (call 6 A: want > 150 and > 10, none on a labourer)");

            // Call 7 B: the bier out empty, back laden; set down by the gate once the grave is begun.
            Want(BierOf(VillagerState.FetchingTheDead, false) == BierLoad.Empty && BierOf(VillagerState.CarryingTheDead, true) == BierLoad.Laden
                && BierOf(VillagerState.Burying, true) == BierLoad.None && BierOf(VillagerState.Resting, false) == BierLoad.None,
                "the bier: not out empty fetching, laden carrying, and gone burying (call 7 B)");
            Want(LaidByTheGate(VillagerState.Burying, true) && !LaidByTheGate(VillagerState.CarryingTheDead, true) && !LaidByTheGate(VillagerState.Burying, false),
                "the dead are not set down by the gate while the grave is dug, or are while carried (call 8)");
            Vector2 at = ByTheGateLocal(2.4f);
            Want(at.Y > 2.4f && Mathf.Abs(at.X) < LychgateWide / 2f, $"by the gate is {at} in the cemetery's frame (want just outside the lychgate, y > 2.4, |x| < {LychgateWide / 2f})");
            var feet = new Vector2(100f, 100f);
            BierShape east = BierAt(feet, 43f, new Vector2(1f, 0f), 60f), south = BierAt(feet, 43f, new Vector2(0f, 1f), 60f);
            Vector2 hands = feet + new Vector2(0f, -0.42f * 43f);
            float reach = Mathf.Max(east.Shafts[1].DistanceTo(hands), east.Shafts[3].DistanceTo(hands));
            Want(east.Centre.X < feet.X - 20f && south.Centre.Y < feet.Y - 20f && reach < 0.2f * 43f,
                $"the bier walking east is at {east.Centre.X - feet.X:0} px across, walking toward us {south.Centre.Y - feet.Y:0} px down, the shafts {reach:0} px from the hands (want it trailing behind, more than 20 px, the shafts at the hands)");

            // Call 8: dig, then fill through the last grave_fill_ticks' share of however long the work takes.
            Want(!GraveIsFilling(12, 12, 8, 4) && !GraveIsFilling(5, 12, 8, 4) && GraveIsFilling(4, 12, 8, 4) && GraveIsFilling(1, 12, 8, 4)
                && !GraveIsFilling(3, 6, 8, 4) && GraveIsFilling(2, 6, 8, 4),
                "the fill is not the grave's last share (4 of 12 days; 2 of a master's 6)");
            Want(AtWork(VillagerState.Burying) && AtWork(VillagerState.KeepingTheCemetery), "burying or keeping the cemetery is not at work");
            HashSet<int> Beats(VillagerState s, bool filling)
            {
                var seen = new HashSet<int>();
                for (int k = 0; k < 400; k++)
                {
                    if (RhythmAt(gk, s, id, k * 0.05, filling) is RhythmMoment m)
                    {
                        seen.Add(m.Beat);
                    }
                }

                return seen;
            }

            HashSet<int> digging = Beats(VillagerState.Burying, false), filling = Beats(VillagerState.Burying, true), raking = Beats(VillagerState.KeepingTheCemetery, false);
            Want(digging.Contains(PersonPainter.DigDrive) && digging.Contains(PersonPainter.DigLift) && digging.Contains(PersonPainter.DigToss) && !digging.Contains(PersonPainter.FillTip),
                $"digging works in beats {string.Join(",", digging)} (want drive, lift, toss and never the tip)");
            Want(filling.Contains(PersonPainter.FillTip) && !filling.Contains(PersonPainter.DigToss), $"filling works in beats {string.Join(",", filling)} (want the tip, never the toss)");
            FigureKey digger = Key(VillagerState.Burying, Vector2.Zero);
            Want(digger.Hold == FigureHold.Tool && digger.ToolOut, "the digger has no spade out");
            PaintedFigure lifted = PersonPainter.Paint(digger with { Beat = PersonPainter.DigLift });
            PaintedFigure tossed = PersonPainter.Paint(digger with { Beat = PersonPainter.DigToss });
            PaintedFigure tipped = PersonPainter.Paint(digger with { Beat = PersonPainter.FillTip });
            PaintedFigure driven = PersonPainter.Paint(digger with { Beat = PersonPainter.DigDrive });
            PersonPainter.Rgb clod = PersonPainter.Clod;
            // The earth where the painter says it is: each clod's own middle painted in the earth's colour.
            bool EarthAt(PaintedFigure p, float x, float y)
            {
                int px = (int)MathF.Round(p.FeetX + (x * PersonPainter.BakeHeight)), py = (int)MathF.Round(p.FeetY + (y * PersonPainter.BakeHeight));
                return px >= 0 && py >= 0 && px < p.Width && py < p.Height && Is(p.Rgba, ((py * p.Width) + px) * 4, clod);
            }

            (float X, float Y, float R)[] tossedEarth = PersonPainter.EarthOf(PersonPainter.DigToss), tippedEarth = PersonPainter.EarthOf(PersonPainter.FillTip);
            int tossX = tossedEarth.Take(2).Count(e => e.X > 0.3f && EarthAt(tossed, e.X, e.Y)), tipX = tippedEarth.Take(2).Count(e => e.Y > 0f && Mathf.Abs(e.X) < 0.2f && EarthAt(tipped, e.X, e.Y));
            bool onTheSpade = PersonPainter.ClodOnTheSpadeAt(PersonPainter.DigLift) is (float sx, float sy) && EarthAt(lifted, sx, sy);
            bool noneElse = PersonPainter.ClodOnTheSpadeAt(PersonPainter.DigDrive) is null && PersonPainter.EarthOf(PersonPainter.DigLift).Length == 0 && PersonPainter.EarthOf(PersonPainter.DigDrive).Length == 0;
            Want(onTheSpade && noneElse && tossX == 2 && tipX == 2,
                $"the earth: a clod on the lifted spade {onTheSpade}, none on the driven one or in the air but at the toss and the tip {noneElse}, {tossX} of 2 clods thrown right onto the heap, {tipX} of 2 tipped down into the grave before the feet (want all)");

            // Call 9 C: the rake reached out and drawn in.
            Want(raking.Contains(PersonPainter.RakeReach) && raking.Contains(PersonPainter.RakePull) && !raking.Contains(PersonPainter.DigToss),
                $"keeping the cemetery works in beats {string.Join(",", raking)} (want the rake's reach and pull)");
            PaintedFigure reached = PersonPainter.Paint(digger with { Beat = PersonPainter.RakeReach });
            int rakeOut = RightmostInk(reached) - RightmostInk(driven);
            Want(rakeOut > 6, $"the rake reaches {rakeOut} px past the spade (want the long rake out, > 6)");

            // Call 10 B: the family at the grave — still, the hands clasped round a posy, the head bowed, the elder's stick laid by.
            FigureKey mourner = Key(VillagerState.AtTheGrave, Vector2.Zero, trade: JobKind.Farmer);
            FigureKey elder = Key(VillagerState.AtTheGrave, Vector2.Zero, trade: null, stage: LifeStage.Elder);
            FigureKey onTheWay = Key(VillagerState.WalkingToTheGrave, new Vector2(1f, 0f), trade: JobKind.Farmer);
            Want(mourner.Hold == FigureHold.Mourn && !mourner.ToolOut && mourner.Posy && elder.Hold == FigureHold.Mourn && !elder.ToolOut
                && onTheWay.Posy && onTheWay.Hold == FigureHold.None,
                "at the grave: not clasped round a posy, or an elder still on the stick, or no posy on the way there");
            PaintedFigure standing = PersonPainter.Paint(mourner);
            PaintedFigure plain = PersonPainter.Paint(mourner with { Hold = FigureHold.None, Posy = false });
            int posyPx = Differing(standing, PersonPainter.Paint(mourner with { Posy = false }));
            int bowedTop = TopInk(standing), upTop = TopInk(plain);
            Want(posyPx > 8 && bowedTop > upTop, $"the posy is {posyPx} px and the bowed head's crown at row {bowedTop} (standing up {upTop}; want > 8 and lower)");
            Want(FacingToward(Vector2.Zero, new Vector2(-10f, 1f)) == (FigurePose.Side, true) && FacingToward(Vector2.Zero, new Vector2(10f, -1f)) == (FigurePose.Side, false)
                && FacingToward(Vector2.Zero, new Vector2(1f, 10f)).Pose == FigurePose.Front && FacingToward(Vector2.Zero, new Vector2(1f, -10f)).Pose == FigurePose.Back,
                "a mourner is not turned to the stone (left: from the side, mirrored; right; in front: facing us; behind: their back)");
            ulong days = 30UL * 4UL;
            Want(PosyLies(100, 100, days) && PosyLies(100 + days, 100, days) && !PosyLies(101 + days, 100, days) && !PosyLies(50, 100, days),
                "the posy at the stone does not lie from the burial through the family's 30 days, and no longer");

            // The digger at the place the sim gives (`SimWorld.PlaceFor`'s rule): by the partner, by the household, else the lowest free.
            int[] row = { 9, 9, 0, 0, 0, 0, 0, 0 };
            int[] endOfRow = { 0, 0, 0, 9, 0, 0, 0, 0 };
            Want(NextPlaceOf(row, 4, 1, Array.Empty<int>()) == 2 && NextPlaceOf(endOfRow, 4, 3, Array.Empty<int>()) == 2
                && NextPlaceOf(new[] { 9, 0, 0, 0 }, 4, null, new[] { 0 }) == 1 && NextPlaceOf(row, 4, null, Array.Empty<int>()) == 2
                && NextPlaceOf(new[] { 9, 9 }, 2, null, Array.Empty<int>()) is null,
                "the next place is not the sim's (by the partner, by the household, the lowest free, none when full)");
            // The digger in the grave (the fill falls at the feet; beside an edge grave they stood in the hedge), the heap beyond the
            // hole's side where the toss lands.
            float landsAt = DiggerFromGrave.X + (tossedEarth[0].X * PersonTiles);
            Want(DiggerFacesLeft(new Vector2(10f, 0f), Vector2.Zero) && !DiggerFacesLeft(new Vector2(-10f, 0f), Vector2.Zero) && HeapFrom(true).X < -0.3f && HeapFrom(false).X > 0.3f,
                "a digger at a grave right of the yard's middle does not mirror, tossing inward onto a heap on the left (or one on the left does)");
            Want(DiggerFromGrave.Length() < 0.08f && HeapFromGrave.X > 0.3f && Mathf.Abs(HeapFromGrave.X - landsAt) < 0.1f,
                $"the digger stands at {DiggerFromGrave} from the grave and the heap at {HeapFromGrave}, the toss landing {landsAt:0.00} across (want in the grave, the heap off its side where the toss lands)");

            // The family side by side along the mound on the yard's inner side, never on one spot; the keeper raking inside the hedge.
            var stoneLeft = new Vector2(-1.5f, 1f);
            Vector2[] family = Enumerable.Range(0, 4).Select(k => MournerLocal(stoneLeft, k)).ToArray();
            float closest = float.MaxValue;
            for (int a1 = 0; a1 < family.Length; a1++)
            {
                for (int b1 = a1 + 1; b1 < family.Length; b1++)
                {
                    closest = Mathf.Min(closest, family[a1].DistanceTo(family[b1]));
                }
            }

            Want(closest > 0.15f && family.All(f => f.X > 0f) && MournerLocal(new Vector2(1.5f, 1f), 0).X < 0f,
                $"four of a family stand {closest:0.00} tiles apart at the closest (want > 0.15), on the yard's inner side of the mound");
            Want(StoodByTheCemetery(VillagerState.Burying) && StoodByTheCemetery(VillagerState.AtTheGrave) && StoodByTheCemetery(VillagerState.KeepingTheCemetery)
                && !StoodByTheCemetery(VillagerState.WalkingToTheGrave) && !StoodByTheCemetery(VillagerState.CarryingTheDead),
                "the cemetery does not stand the digger, the family and the raker itself (the sim's tile is its door's: drawn at the step, outside the hedge), or stands a walker");
            Want(Mathf.Abs(RakingLocal.X) > 0.15f && Mathf.Abs(RakingLocal.X) < 1.9f * 0.5f && Mathf.Abs(RakingLocal.Y) < 2.3f,
                $"the keeper rakes at {RakingLocal} in the cemetery's frame (want on the grass beside the worn line, inside the hedge)");

            // …and the place's stone where the yard draws it (`GraveHeadLocal` is `Cemetery`'s `HeadOf`).
            RoofLook look = RoofOf(gk);
            float hw = 4f * CemeteryShare / 2f, hd = 5f * CemeteryShare / 2f;
            float worst = 0f;
            foreach (int k in new[] { 0, 3, 6, 13 })
            {
                string graves = new string('.', k) + "s" + new string('.', 19 - k);
                List<RoofPiece> drawn = RoofDrawing(look, new Vector2(10f, 10f), 2f * hw, 2f * hd, 0, Colors.White, 1f, null, new Vector2(10f, 10f), 5, false,
                    new YardState(Stock: 0, Graves: graves, GravesWide: 4, Season: 1));
                RoofPiece stone = drawn.First(p => p.Part == "stone" && p.Kind == RoofPieceKind.Fill);
                Vector2 head = new Vector2(10f, 10f) + GraveHeadLocal(k, hw, hd, 4, 20);
                float cx = stone.Points.Average(q => q.X), foot = stone.Points.Max(q => q.Y);
                worst = Mathf.Max(worst, Mathf.Max(Mathf.Abs(cx - head.X), Mathf.Abs(foot - head.Y)));
            }

            Want(worst < 0.04f, $"a place's stone is drawn {worst:0.00} tiles from where the figures stand it (want < 0.04)");

            // ⭐ A599 (Joe: "seeing some animations where villager's heads are misaligned"): a coat's collar is the fur's own under the
            // chin, facing us and from behind — the neck was laid over it, a pink chin under the collar on every coated figure drawn.
            int neckOnFur = 0, furSeen = 0;
            foreach (FigurePose pose in new[] { FigurePose.Front, FigurePose.Back })
            {
                foreach (int beat in new[] { 0, PersonPainter.RakeReach })
                {
                    var coated = new FigureKey(7, LifeStage.Adult, JobKind.Groundskeeper, pose, false, beat == 0 ? FigureHold.None : FigureHold.Tool, false, beat != 0, null, true, false, false, beat);
                    PaintedFigure fig = PersonPainter.Paint(coated);
                    float k = PersonPainter.BakeHeight, top = PersonPainter.GownTop(beat == 0 ? 0f : PersonPainter.DigStoop(beat));
                    for (float y = top + 0.015f; y <= top + 0.035f; y += 0.5f / k) // inside both collars (front to top + 0.07, back to top + 0.04)
                    {
                        for (float x = -0.02f; x <= 0.07f; x += 0.5f / k) // the neck's foot, leaned with a rake's stoop
                        {
                            int px = (int)(fig.FeetX + (x * k)), py = (int)(fig.FeetY + (y * k));
                            int i = ((py * fig.Width) + px) * 4;
                            if (Is(fig.Rgba, i, PersonPainter.Fur))
                            {
                                furSeen++;
                            }
                            else if (fig.Rgba[i] > fig.Rgba[i + 2] + 40 && fig.Rgba[i + 3] > 200)
                            {
                                neckOnFur++; // warm and opaque where the fur should be: the skin
                            }
                        }
                    }
                }
            }

            Want(neckOnFur == 0 && furSeen > 0, $"a coat's collar shows {neckOnFur} px of neck over its fur ({furSeen} px of fur seen)");

            return faults.Count == 0
                ? $"[widths] groundskeeper: ✅ the yew gown ({yewPx} px) and felt hat; the bier out empty, back laden, gone once the grave is begun and the dead by the gate; dig (drive, lift a clod, toss it right onto the heap) then fill (tip it into the grave before them) by the days left; the rake {rakeOut} px out, inside the hedge; the family clasped round a posy ({posyPx} px), bowed, the elder's stick laid by, side by side along the mound, turned to the stone; a posy there 30 days; the digger at the sim's next place, its stone where the yard draws it ({worst:0.00}) (A356)"
                : $"[widths] groundskeeper: ⛔ {string.Join("; ", faults)}";
        }
        catch (Exception e)
        {
            return $"[widths] groundskeeper: ⛔ threw {e.GetType().Name}: {e.Message}";
        }
    }

    /// <summary>Pixels that differ between two paintings of the same size.</summary>
    private static int Differing(PaintedFigure a, PaintedFigure b)
    {
        int n = 0;
        for (int i = 0; i + 3 < Math.Min(a.Rgba.Length, b.Rgba.Length); i += 4)
        {
            if (Math.Abs(a.Rgba[i] - b.Rgba[i]) + Math.Abs(a.Rgba[i + 1] - b.Rgba[i + 1]) + Math.Abs(a.Rgba[i + 2] - b.Rgba[i + 2]) + Math.Abs(a.Rgba[i + 3] - b.Rgba[i + 3]) > 40)
            {
                n++;
            }
        }

        return n;
    }

    private static int TopInk(PaintedFigure p)
    {
        for (int i = 0; i < p.Rgba.Length; i += 4)
        {
            if (p.Rgba[i + 3] > 128)
            {
                return (i / 4) / p.Width;
            }
        }

        return -1;
    }
}
