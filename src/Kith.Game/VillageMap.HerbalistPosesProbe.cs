using Kith.Sim.World;
using Godot;

namespace Kith.Game;

/// <remarks>
/// The probe's <c>herbalist's poses:</c> line (A345, <c>specs/herbalist-art.md §6</c>), named from the spec (art traps 17, 25): the
/// look, the sickle's cut stooped, the trug, the remedy jar in both hands, the bedside housed by the patient's house, the hut's
/// errands in at its door, and the jar beside a tended face. It rides on <c>herbalist's hut:</c>'s return (trap 73).
/// </remarks>
public partial class VillageMap
{
    internal static string TheHerbalistsPosesHold()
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

            // §6.6: the states the view keys on.
            Want(AtWork(VillagerState.GatheringHerbs) && !AtWork(VillagerState.TendingTheSick), "gathering herbs is not at work, or tending is");
            Want(GoingToWork(VillagerState.WalkingToTheHerbs) && !GoingToWork(VillagerState.WalkingToTheSick), "out to the herbs is not going to work, or to the sick is");
            Want(WorksInPhrases(JobKind.Herbalist, VillagerState.GatheringHerbs), "the herbalist's cut has no phrase (§6.2: the forager's, with the sickle)");
            Want(PersonPainter.SwingSeconds(JobKind.Herbalist, LifeStage.Adult) > 0f, "the sickle has no swing");

            const int id = 7;
            FigureKey Key(VillagerState s, Vector2 heading, Goods? good, JobKind? trade = JobKind.Herbalist) =>
                PersonKeyOf(id, LifeStage.Adult, trade, s, heading, good, coat: false, cart: false);
            FigureKey walkingOut = Key(VillagerState.WalkingToTheHerbs, new Vector2(0f, 1f), null);
            FigureKey cutting = Key(VillagerState.GatheringHerbs, Vector2.Zero, null);
            FigureKey toTheSick = Key(VillagerState.WalkingToTheSick, new Vector2(0f, 1f), Goods.Remedy);
            FigureKey home = Key(VillagerState.BringingARemedyHome, new Vector2(0f, 1f), Goods.Remedy, trade: null);
            Want(walkingOut.Hold == FigureHold.Tool && walkingOut.ToolOut, "out to the herbs without the sickle in hand");
            Want(cutting.Hold == FigureHold.Tool && cutting.ToolOut && !cutting.Walking, "at the herbs without the sickle out");
            Want(toTheSick.Hold == FigureHold.Front && !toTheSick.ToolOut, "to the sick without the remedy in both hands");
            Want(home.Hold == FigureHold.Front, "a housemate bringing a remedy home without it in both hands");

            // §6.1–§6.3 painted: count the colours that say it.
            // A colour as painted: lit from the left, so up to 16 % of the pen's ink mixed in toward the right (Finish).
            static bool Is(byte[] px, int i, PersonPainter.Rgb c)
            {
                if (px[i + 3] <= 200)
                {
                    return false;
                }

                for (int k = 0; k <= 18; k++)
                {
                    float d = k / 100f;
                    if (Math.Abs(px[i] - Lerp(c.R, PersonPainter.Ink.R, d)) <= 8 && Math.Abs(px[i + 1] - Lerp(c.G, PersonPainter.Ink.G, d)) <= 8
                        && Math.Abs(px[i + 2] - Lerp(c.B, PersonPainter.Ink.B, d)) <= 8)
                    {
                        return true;
                    }
                }

                return false;
            }

            static float Lerp(byte a, byte b, float d) => a + ((b - a) * d);

            static int Count(PaintedFigure p, PersonPainter.Rgb c)
            {
                int n = 0;
                for (int i = 0; i < p.Rgba.Length; i += 4)
                {
                    if (Is(p.Rgba, i, c))
                    {
                        n++;
                    }
                }

                return n;
            }

            static (float X, float Y) Centroid(PaintedFigure p, PersonPainter.Rgb c)
            {
                float sx = 0f, sy = 0f;
                int n = 0;
                for (int i = 0; i < p.Rgba.Length; i += 4)
                {
                    if (Is(p.Rgba, i, c))
                    {
                        sx += (i / 4) % p.Width;
                        sy += (i / 4) / p.Width;
                        n++;
                    }
                }

                return n == 0 ? (float.NaN, float.NaN) : (sx / n, sy / n);
            }

            PersonPainter.Rgb blade = PersonPainter.Rgb.Hex("#c2c8d0"), basket = PersonPainter.Rgb.Hex("#a8804a");
            PersonPainter.Rgb hood = PersonPainter.HerbalistHood, jar = PersonPainter.RemedyJar, cover = PersonPainter.JarCover;
            PaintedFigure held = PersonPainter.Paint(cutting with { Beat = 0 });
            PaintedFigure reached = PersonPainter.Paint(cutting with { Beat = 1 });
            PaintedFigure drawnBack = PersonPainter.Paint(cutting with { Beat = 2 });
            PaintedFigure forager = PersonPainter.Paint(cutting with { Trade = JobKind.Forager });
            int hoodPx = Count(held, hood), bladePx = Count(held, blade), trugPx = Count(held, basket);
            Want(hoodPx > 80, $"the plum hood is {hoodPx} px (§6.1 A: want it to read, > 80)");
            Want(bladePx > 4, $"the sickle's blade is {bladePx} px (want > 4)");
            Want(trugPx > 12, $"the trug is {trugPx} px (want > 12)");
            Want(Count(forager, blade) == 0 && Count(forager, hood) == 0, "a forager has the herbalist's sickle or hood");
            (float _, float y0) = Centroid(held, blade);
            (float x1, float y1) = Centroid(reached, blade);
            (float x2, float y2) = Centroid(drawnBack, blade);
            Want(y1 - y0 > 6f, $"reached down, the blade is {y1 - y0:0.0} px lower than held (want > 6)");
            Want(Mathf.Abs(x2 - x1) + Mathf.Abs(y2 - y1) > 2f, "the cut drawn back is the reach");
            float lean = Centroid(reached, hood).X - Centroid(held, hood).X;
            Want(lean > 3f, $"reached down, the hood leans {lean:0.0} px into the cut (§6.2 A stooped: want > 3)");

            // A348: the arms hang from the leaned shoulders, the cut within an arm's length of them, the head over them.
            float top = PersonPainter.GownTop(PersonPainter.SickleStoop);
            Want(Mathf.Abs(PersonPainter.Shoulder(-1f, top, PersonPainter.SickleStoop).X - (-0.15f + PersonPainter.SickleStoop)) < 0.001f,
                "the shoulders do not lean with the body (A348: the left arm a pole beside it)");
            (float sx, float sy) = PersonPainter.Shoulder(1f, top, PersonPainter.SickleStoop);
            float reach = 0f;
            foreach (int b in new[] { 1, 2 })
            {
                (float hx, float hy) = PersonPainter.WorkHand(JobKind.Herbalist, b);
                reach = Mathf.Max(reach, Mathf.Sqrt(((hx - sx) * (hx - sx)) + ((hy - sy) * (hy - sy))));
            }

            Want(reach <= 0.31f, $"the cut's hand is {reach:0.00} from the shoulder (an arm hangs 0.27: want 0.31 or less, A348)");
            float forward = PersonPainter.HeadForward(PersonPainter.SickleStoop, elder: false) - PersonPainter.SickleStoop;
            Want(forward >= 0f && forward <= 0.03f, $"the head sits {forward:0.00} past the leaned shoulders (want 0–0.03, A348)");
            Want(Mathf.Abs(PersonPainter.HeadForward(0.05f, elder: true) - 0.08f) < 0.001f, "the elder's head no longer pokes forward (A93)");

            PaintedFigure carrying = PersonPainter.Paint(toTheSick);
            PaintedFigure away = PersonPainter.Paint(toTheSick with { Pose = FigurePose.Back });
            PaintedFigure housemate = PersonPainter.Paint(home);
            PaintedFigure emptyHanded = PersonPainter.Paint(toTheSick with { Good = null, Hold = FigureHold.None });
            PaintedFigure awayEmpty = PersonPainter.Paint(toTheSick with { Good = null, Hold = FigureHold.None, Pose = FigurePose.Back });
            // the hood's plum is near the jar's: the jar is what carrying it adds
            int jarPx = Count(carrying, jar) - Count(emptyHanded, jar), coverPx = Count(carrying, cover) - Count(emptyHanded, cover);
            Want(jarPx > 25 && coverPx > 3, $"the remedy jar is {jarPx} px and its cover {coverPx} (§6.3: want > 25 and > 3)");
            Want(Count(carrying, blade) == 0 && Count(carrying, basket) == 0, "the herbalist carries the sickle or the trug to the sick");
            Want(Count(away, jar) - Count(awayEmpty, jar) <= 2, "the jar shows through the back of someone walking away");
            Want(Count(housemate, jar) > 25, "a housemate's remedy is not the jar");
            PaintedFigure herbs = PersonPainter.Paint(Key(VillagerState.CarryingHerbs, new Vector2(0f, 1f), Goods.Herbs));
            Want(Count(herbs, PersonPainter.Rgb.Hex("#7f9a5a")) > 6, "the herbs carried home are not a green bunch");

            // §6.3 A and §6.6: the bedside housed by the PATIENT's house; the hut's errands in at its door.
            Want(HousedFor(VillagerState.TendingTheSick, ownHome: false, patientHome: true), "tending asks for the herbalist's own house (A320's trap)");
            Want(!HousedFor(VillagerState.TendingTheSick, ownHome: true, patientHome: false), "tending a patient with no roof is housed by the herbalist's");
            Want(HousedFor(VillagerState.Resting, ownHome: true, patientHome: false) && !HousedFor(VillagerState.Cutting, true, true), "the other states' houses moved");
            Want(!ShownAsAPerson(VillagerState.TendingTheSick, housed: true) && ShownAsAPerson(VillagerState.TendingTheSick, housed: false),
                "at a housed bedside the herbalist is drawn, or with no roof is not");
            Want(GoesInByTheDoor(VillagerState.FetchingARemedy) && GoesInByTheDoor(VillagerState.FetchingARemedyForHome) && GoesInByTheDoor(VillagerState.CarryingHerbs),
                "a hut errand does not go in at its door (A141)");
            Want(!GoesInByTheDoor(VillagerState.WalkingToTheSick) && !GoesInByTheDoor(VillagerState.GatheringHerbs), "the walk to the sick or the gathering goes in at a door");

            // §6.3 A: the jar beside a tended face.
            Want(UiIcons.Find("goods", "remedy") is Texture2D, "the remedy icon is not there to draw (icons/goods/remedy.png)");
            var face = new Vector2(100f, 100f);
            Rect2 beside = RemedyRectBeside(face);
            Want(beside.Position.X > face.X && Mathf.Abs(beside.End.Y - (face.Y + (SickFacePixels * 0.5f))) < 0.5f,
                "the jar is not to the right of the face, its foot at the chin");
            Want(RemedyJarPixels < SickFacePixels && RemedyJarPixels >= 16f, $"the jar is {RemedyJarPixels} px (want under the face's {SickFacePixels}, 16 or more)");

            return faults.Count == 0
                ? $"[widths] herbalist's poses: ✅ the plum hood ({hoodPx} px), the sickle and the trug out to the herbs and at them; the cut reached down {y1 - y0:0} px and drawn back, stooped {lean:0} px, in the forager's phrase, the arms from the leaned shoulders (the hand {reach:0.00} from them) and the head over them; the remedy jar in both hands ({jarPx} px), hidden from behind, a housemate's too; the herbs a green bunch; the bedside housed by the patient's house; the hut's errands in at its door; the jar beside a tended face (A345)"
                : $"[widths] herbalist's poses: ⛔ {string.Join("; ", faults)}";
        }
        catch (Exception e)
        {
            return $"[widths] herbalist's poses: ⛔ threw {e.GetType().Name}: {e.Message}";
        }
    }
}
