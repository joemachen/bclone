using Godot;

namespace Kith.Game;

/// <remarks>The probe's <c>shearing:</c> line (A404, Joe's A403 picks; `warm-clothing.md §8`).</remarks>
public partial class VillageMap
{
    /// <summary>
    /// ⭐ The shearing, a sheep at a time: a head under the shears goes from fleeced at its countdown's start to shorn at its end,
    /// never backwards, and eased; the look between is the sheep's at 0 and the shorn sheep's at 1; the last three shorn keep their
    /// fleece on the grass while the flock is still being shorn, and none does once it is done. Expectations from the pick, not read
    /// back from the code's own numbers.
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

            // The fleeces on the grass: 14 head, 7 shorn — heads 4, 5, 6 keep theirs; 3 and 7 do not; all 14 shorn, none.
            int[] lying = Enumerable.Range(0, 14).Where(b => FleeceLies(b, 7, 14)).ToArray();
            if (!lying.SequenceEqual(new[] { 4, 5, 6 }))
            {
                faults.Add($"7 of 14 shorn lays fleeces by heads {string.Join(",", lying)} (want 4,5,6)");
            }

            if (Enumerable.Range(0, 14).Any(b => FleeceLies(b, 14, 14)) || Enumerable.Range(0, 14).Any(b => FleeceLies(b, 0, 14)))
            {
                faults.Add("a fleece lies on the grass before the shearing or after the flock is done");
            }

            if (WhereTheFleeceLies(Vector2.Zero, 2).DistanceTo(Vector2.Zero) is < 0.1f or > 0.4f)
            {
                faults.Add("the fleece does not lie beside the sheep");
            }

            return faults.Count == 0
                ? "[widths] shearing: ✅ a head under the shears slims 0 to 1 over its countdown, eased and never backwards (one tick and three); the look between the sheep and the shorn sheep; fleeces by the last three shorn while the flock is shorn, none before or after; beside the sheep"
                : $"[widths] shearing: ⛔ {string.Join("; ", faults)}";
        }
        catch (Exception e)
        {
            GD.PushError($"shearing probe threw: {e}");
            return $"[widths] shearing: ⛔ threw {e.GetType().Name}: {e.Message}";
        }
    }
}
