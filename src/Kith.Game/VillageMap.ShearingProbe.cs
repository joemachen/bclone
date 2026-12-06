using Godot;
using Kith.Sim.World;

namespace Kith.Game;

/// <remarks>The probe's <c>shearing:</c> line (A404, Joe's A403 picks; re-keyed and the herdsman's poses, A409; his path, A410; `warm-clothing.md §8`).</remarks>
public partial class VillageMap
{
    /// <summary>
    /// ⭐ The shearing, a sheep at a time: a head under the shears goes from fleeced at its countdown's start to shorn at its end,
    /// never backwards, and eased; the look between is the sheep's at 0 and the shorn sheep's at 1; the last three shorn behind the frontier keep their fleece on
    /// the grass, latest first (A409). The herdsman (A409, Joe's A408 yes; A410): walked in, stood and walked on, he
    /// never jumps nor goes faster than about twice a walk, and the sheep slims only once he stands; the fold (A413, <see cref="TheFoldHolds"/>); tending is at work, the crook out; shearing snips in two beats painted apart. Expectations from the pick,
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

            // The herdsman's path (A410, Joe: "they seem to teleport around the field"): a tick's walk, the walk in to his beast, the
            // tick he leaves, a walk on — sampled finely, no step more than 2.1 times the walk's, so no jump and no dash, and every tick
            // starts and ends where the glide does. He stands once stopped and until he goes; the beast comes to him and goes back; the
            // shears wait until he is there.
            var (a0, b0, c0, d0, e0) = (new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(2f, 0.3f), new Vector2(3f, 0.3f), new Vector2(4f, 0f));
            var path = new List<Vector2>();
            const int Samples = 200;
            for (int tick = 0; tick < 4; tick++)
            {
                for (int k = 0; k < Samples; k++)
                {
                    float t = k / (float)Samples;
                    path.Add(tick switch
                    {
                        0 => a0.Lerp(b0, t),
                        1 => ShepherdOn(b0, c0, false, true, t)?.At ?? new Vector2(99f, 99f),
                        2 => ShepherdOn(c0, d0, true, false, t)?.At ?? new Vector2(99f, 99f),
                        _ => d0.Lerp(e0, t),
                    });
                }
            }

            path.Add(e0);
            float fastest = 0f;
            for (int k = 1; k < path.Count; k++)
            {
                fastest = Mathf.Max(fastest, path[k].DistanceTo(path[k - 1]) * Samples);
            }

            if (fastest > 2.1f * c0.DistanceTo(d0))
            {
                faults.Add($"the herdsman moves {fastest / c0.DistanceTo(d0):0.00} times his walk at the fastest on his way to and from a sheep (want 2.1 at most: no jump, no dash)");
            }

            if (ShepherdOn(a0, b0, false, true, ShepherdArrives + 0.05f) is not { Standing: true } || ShepherdOn(a0, b0, false, true, 0.4f) is not { Standing: false }
                || ShepherdOn(b0, c0, true, false, 0.2f) is not { Standing: true } || ShepherdOn(b0, c0, true, false, 0.6f) is not { Standing: false }
                || ShepherdOn(b0, b0, true, true, 0.5f) is not { Standing: true } || ShepherdOn(a0, b0, false, false, 0.5f) is not null)
            {
                faults.Add("the herdsman does not stand at his sheep once stopped, until he goes");
            }

            if (SnipsFrom(ShepherdArrives - 0.05) > 0.0 || SnipsFrom(1.0) < 0.999 || SnipsFrom(0.85) <= SnipsFrom(0.8))
            {
                faults.Add($"the shears do not wait for him: {SnipsFrom(ShepherdArrives - 0.05):0.00} shorn before he stops, {SnipsFrom(1.0):0.00} at the tick's end (want 0, 1)");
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

            TheFoldHolds(faults);

            return faults.Count == 0
                ? "[widths] shearing: ✅ a head under the shears slims 0 to 1 over its countdown, eased and never backwards (one tick and three); the look between the sheep and the shorn sheep; fleeces by the last three shorn behind the frontier, latest first; the herdsman walks in, stands and walks on with no jump and no dash, the shears once he stands; the fold (A413): its pen past him from the barn, roomy enough, its gate at his hand, the queue a cell a step, a sheep's summer — in from the grass, up the queue, out to him, back to the grass — with no jump, no dash and never a slide, the hurdles up only for a flock owed with a hand, the fleeces laid outside; tending at work with the crook; the shears in two beats, painted"
                : $"[widths] shearing: ⛔ {string.Join("; ", faults)}";
        }
        catch (Exception e)
        {
            GD.PushError($"shearing probe threw: {e}");
            return $"[widths] shearing: ⛔ threw {e.GetType().Name}: {e.Message}";
        }
    }

    /// <summary>
    /// ⭐ The fold (A413, `warm-clothing.md §13.4`; Joe's <i>"sucked to the herdsman like a magnet"</i>): for a barn on each side of its
    /// fold and pastures from one head to thirty-two, the pen stands past the herdsman, holds the room, keeps him and his hand outside,
    /// its gate's cell nearest his hand and a step from it, each cell of the queue a step from the last; one sheep's summer, sampled
    /// finely — in from the grass, up the queue, out to his hand, shorn, back to the grass — never jumps, never goes faster than two
    /// tiles a tick, and never moves without its legs going; the hurdles up only for a fleeced flock owed its shearing with a hand and
    /// a fold; the fleeces laid outside the pen, by his hand.
    /// </summary>
    private static void TheFoldHolds(List<string> faults)
    {
        var fold = new Vector2(10f, 10f);
        foreach (Vector2 barnAt in new[] { new Vector2(10f, 7f), new Vector2(10f, 13f), new Vector2(7f, 10.5f), new Vector2(13f, 9.5f) })
        {
            foreach (int room in new[] { 1, 3, 8, 16, 32 })
            {
                FoldPen pen = PenAt(fold, barnAt, room);
                Vector2 hand = HandAt(fold, pen.HandSide);
                string where = $"a barn at {barnAt - fold}, room {room}";
                if (pen.Hand.DistanceTo(hand) > 1e-5f)
                {
                    faults.Add($"{where}: the pen's hand is not beside his feet");
                }

                if (pen.AlongCount * pen.AwayCount < room)
                {
                    faults.Add($"{where}: the pen holds {pen.AlongCount * pen.AwayCount}");
                }

                if ((pen.Middle - fold).Dot(fold - barnAt) <= 0f)
                {
                    faults.Add($"{where}: the pen is not past the herdsman from the barn");
                }

                if (pen.Holds(fold) || pen.Holds(hand))
                {
                    faults.Add($"{where}: the herdsman or his hand stands inside the hurdles");
                }

                float nearest = float.MaxValue;
                for (int r = 0; r < room; r++)
                {
                    Vector2 cell = PenPlace(pen, r);
                    nearest = Mathf.Min(nearest, cell.DistanceTo(hand));
                    if (!pen.Holds(cell))
                    {
                        faults.Add($"{where}: the {r}th in the queue stands outside the hurdles");
                        break;
                    }

                    if (r > 0 && cell.DistanceTo(PenPlace(pen, r - 1)) > Mathf.Max(pen.AlongStep, pen.AwayStep) + 1e-4f)
                    {
                        faults.Add($"{where}: stepping up from {r} to {r - 1} crosses the pen ({cell.DistanceTo(PenPlace(pen, r - 1)):0.00} tiles)");
                        break;
                    }
                }

                if (PenPlace(pen, 0).DistanceTo(hand) > nearest + 1e-4f || PenPlace(pen, 0).DistanceTo(hand) > 0.6f)
                {
                    faults.Add($"{where}: the gate's sheep is {PenPlace(pen, 0).DistanceTo(hand):0.00} tiles from his hand (want the nearest, 0.6 at most)");
                }

                for (uint seed = 0; seed < 64; seed += 7)
                {
                    Vector2 laid = FleeceByTheFold(pen, seed);
                    if (pen.Holds(laid) || laid.DistanceTo(hand) is < 0.3f or > 0.8f)
                    {
                        faults.Add($"{where}: a fleece is laid {(pen.Holds(laid) ? "inside the hurdles" : $"{laid.DistanceTo(hand):0.00} tiles from his hand (want 0.3 to 0.8, past the sheep there)")}");
                        break;
                    }
                }
            }
        }

        // One sheep's summer: from its grazing 3 tiles off into the queue's fourth cell, up the queue a cell a tick, out to his hand,
        // shorn there, and back to its grazing.
        FoldPen at = PenAt(fold, new Vector2(10f, 7f), 8);
        Vector2 right = HandAt(fold, at.HandSide);
        Vector2 grass = fold + new Vector2(-2.5f, 1.8f);
        const int Samples = 200;
        var walk = new List<SheepStep>();
        for (int tick = 0; tick < 4; tick++)
        {
            for (int k = 0; k < Samples; k++)
            {
                walk.Add(InThePen(grass, PenPlace(at, 3), PenPlace(at, 3), 3, tick + (k / (float)Samples), k / (float)Samples));
            }
        }

        for (int rank = 3; rank > 0; rank--)
        {
            for (int k = 0; k < Samples; k++)
            {
                walk.Add(InThePen(grass, PenPlace(at, rank), PenPlace(at, rank - 1), rank - 1, 99.0, k / (float)Samples));
            }
        }

        for (int k = 0; k < Samples; k++)
        {
            walk.Add(OutToHim(PenPlace(at, 0), right, k / (float)Samples));
        }

        for (int k = 0; k < Samples * 5; k++)
        {
            walk.Add(OffToGraze(right, grass, k / (double)Samples));
        }

        float fastest = 0f;
        for (int k = 1; k < walk.Count; k++)
        {
            float moved = walk[k].At.DistanceTo(walk[k - 1].At);
            fastest = Mathf.Max(fastest, moved * Samples);
            if (moved > 1e-5f && !walk[k].Walking && !walk[k - 1].Walking)
            {
                faults.Add($"a sheep slides {moved * Samples:0.00} tiles a tick with its legs still, at sample {k} (A410's magnet)");
                break;
            }
        }

        if (fastest > 2f)
        {
            faults.Add($"a sheep at the fold moves {fastest:0.00} tiles a tick at the fastest (want 2 at most: no jump, no dash)");
        }

        if (walk[^1].At.DistanceTo(grass) > 1e-4f || walk[0].At.DistanceTo(grass) > 1e-4f)
        {
            faults.Add("a sheep's summer at the fold does not start and end at its grazing");
        }

        if (!FoldIsUp(true, true, 1, true) || FoldIsUp(false, true, 1, true) || FoldIsUp(true, false, 1, true) || FoldIsUp(true, true, 0, true)
            || FoldIsUp(true, true, 2, false))
        {
            faults.Add("the hurdles are not up for a fleeced flock owed its shearing, with a hand and a fold, and only then");
        }
    }
}
