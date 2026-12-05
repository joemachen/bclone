using Godot;
using Kith.Sim.World;

namespace Kith.Game;

/// <remarks>The probe's <c>shearing:</c> line (A404, Joe's A403 picks; re-keyed and the herdsman's poses, A409; `warm-clothing.md §8`).</remarks>
public partial class VillageMap
{
    /// <summary>
    /// ⭐ The shearing, a sheep at a time: a head under the shears goes from fleeced at its countdown's start to shorn at its end,
    /// never backwards, and eased; the look between is the sheep's at 0 and the shorn sheep's at 1; the last three shorn behind the frontier keep their fleece on
    /// the grass, latest first (A409). The herdsman (A409, Joe's A408 yes): he comes to his beast in the first fifth of his work's first
    /// tick and stands after; tending is at work, the crook out; shearing snips in two beats painted apart. Expectations from the pick,
    /// not read back from the code's own numbers.
    /// </summary>
    /// <remarks>⚠️ Nothing is drawn headless (D340): how the slimming and the fleece look are the renders'.</remarks>
    internal string TheShearingHolds()
    {
        try
        {
            var faults = new List<string>();

            // The countdown: one tick (today's shear_ticks) and three.
            if (ShornSoFar(1, 1, 0.0) > 0.001f || ShornSoFar(1, 1, 1.0) < 0.999f || Mathf.Abs(ShornSoFar(1, 1, 0.5) - 0.5f) > 0.001f)
            {
                faults.Add($"one tick's shearing reads {ShornSoFar(1, 1, 0.0):0.00} / {ShornSoFar(1, 1, 0.5):0.00} / {ShornSoFar(1, 1, 1.0):0.00} (want 0 / 0.5 / 1)");
            }

            if (ShornSoFar(3, 3, 0.0) > 0.001f || ShornSoFar(3, 1, 1.0) < 0.999f || ShornSoFar(3, 2, 0.25) >= ShornSoFar(3, 2, 0.5))
            {
                faults.Add("a three-tick shearing does not run 0 to 1 forward");
            }

            float was = -1f;
            for (int step = 0; step <= 20; step++)
            {
                float now = ShornSoFar(1, 1, step / 20.0);
                if (now < was)
                {
                    faults.Add($"the shearing goes backwards at {step / 20.0:0.00} of the tick");
                    break;
                }

                was = now;
            }

            if (ShornSoFar(1, 1, 0.1) >= 0.1f)
            {
                faults.Add("the slimming is not eased in (a tenth of the tick is a tenth shorn)");
            }

            // The look between.
            if (Between(Sheep, ShornSheep, 0f) != Sheep || Between(Sheep, ShornSheep, 1f) is not { } shorn
                || !Mathf.IsEqualApprox(shorn.Rx, ShornSheep.Rx) || !Mathf.IsEqualApprox(shorn.Ry, ShornSheep.Ry)
                || !Mathf.IsEqualApprox(shorn.Fleece, ShornSheep.Fleece) || !shorn.Hide.IsEqualApprox(ShornSheep.Hide))
            {
                faults.Add("the look between is not the sheep at 0 and the shorn sheep at 1");
            }

            if (Between(Sheep, ShornSheep, 0.5f).Rx is var half && (half >= Sheep.Rx || half <= ShornSheep.Rx))
            {
                faults.Add("halfway is not between the fleeced and the shorn");
            }

            // The fleeces on the grass (A409): keys 50, 10, 90, 30, 70 behind a frontier of 80 — the last three shorn are 70, 50, 30 (heads 4,
            // 0, 3); a frontier of 0, none; past them all, the three highest.
            long[] keys = { 50, 10, 90, 30, 70 };
            if (!LastShornOf(keys, 80, 3).SequenceEqual(new[] { 4, 0, 3 }) || LastShornOf(keys, 0, 3).Count != 0
                || !LastShornOf(keys, 1000, 3).SequenceEqual(new[] { 2, 4, 0 }))
            {
                faults.Add($"the last shorn behind 80 read {string.Join(",", LastShornOf(keys, 80, 3))} (want 4,0,3)");
            }

            // The herdsman comes in (A409): none of the way at the tick's start, all of it by a fifth, eased; stood from the second tick on.
            if (ComesIn(1, 1, 0.0) > 0.001f || ComesIn(1, 1, ShepherdComesIn) < 0.999f || ComesIn(1, 1, 0.05) >= 0.25f
                || ComesIn(3, 4, 0.0) < 0.999f || ComesIn(4, 4, 0.5) < 0.999f)
            {
                faults.Add($"the herdsman comes in {ComesIn(1, 1, 0.0):0.00} / {ComesIn(1, 1, 0.05):0.00} / {ComesIn(1, 1, ShepherdComesIn):0.00} of the way (want 0 / under 0.25 / 1)");
            }

            // H1: tending is at work, the crook out. H2: the shearing snips in its own two beats, and they are painted apart.
            FigureKey tending = PersonKeyOf(71, LifeStage.Adult, JobKind.Herdsman, VillagerState.TendingTheHerd, Vector2.Zero, null, false, false);
            if (!AtWork(VillagerState.TendingTheHerd) || tending.Hold != FigureHold.Tool || !tending.ToolOut)
            {
                faults.Add("a herdsman tending does not stand at work with the crook out");
            }

            var beats = new HashSet<int>();
            for (int k = 0; k < 400; k++)
            {
                if (RhythmAt(JobKind.Herdsman, VillagerState.Shearing, 72, k * 0.05) is { Part: RhythmPart.Work } m)
                {
                    beats.Add(m.Beat);
                }
            }

            if (!beats.SetEquals(new[] { PersonPainter.ShearOpen, PersonPainter.ShearSnip }))
            {
                faults.Add($"the shearing works in beats {string.Join(",", beats)} (want the shears opened and the snip)");
            }

            FigureKey shearing = PersonKeyOf(73, LifeStage.Adult, JobKind.Herdsman, VillagerState.Shearing, Vector2.Zero, null, false, false);
            byte[] crook = PersonPainter.Paint(shearing with { Beat = 0 }).Rgba, open = PersonPainter.Paint(shearing with { Beat = PersonPainter.ShearOpen }).Rgba,
                snip = PersonPainter.Paint(shearing with { Beat = PersonPainter.ShearSnip }).Rgba;
            if (open.SequenceEqual(crook) || snip.SequenceEqual(open))
            {
                faults.Add("the shears are not painted: the opened shears, the snip and the crook are one picture");
            }

            if (WhereTheFleeceLies(Vector2.Zero, 2).DistanceTo(Vector2.Zero) is < 0.1f or > 0.4f)
            {
                faults.Add("the fleece does not lie beside the sheep");
            }

            return faults.Count == 0
                ? "[widths] shearing: ✅ a head under the shears slims 0 to 1 over its countdown, eased and never backwards (one tick and three); the look between the sheep and the shorn sheep; fleeces by the last three shorn behind the frontier, latest first; beside the sheep; the herdsman comes in by a fifth of the tick, eased; tending at work with the crook; the shears in two beats, painted"
                : $"[widths] shearing: ⛔ {string.Join("; ", faults)}";
        }
        catch (Exception e)
        {
            GD.PushError($"shearing probe threw: {e}");
            return $"[widths] shearing: ⛔ threw {e.GetType().Name}: {e.Message}";
        }
    }
}
