using Kith.Sim.Core;

namespace Kith.Sim.World;

/// <summary>
/// ⭐ WHEN THE PLAYER'S NUMBERS ASK FOR MORE PEOPLE THAN THERE ARE (D1329, `professions.md §3.0a`; Joe: <i>"Yes, food first"</i>).
/// </summary>
/// <remarks>
/// <para>
/// The + button refuses a number past the able adults, and then people grow old. Joe's Elderwood asked for 71 of 56, each number
/// obeyed by itself, and the seats are filled fewest first (<c>LabourAllocator.KindsByScarcity</c>) — so the two biggest trades, six
/// farmers and six builders, stood empty for years beside two smiths and two masons, and nothing said so (D1328).
/// </para>
/// <para>
/// So the shortage is shared here, where the numbers are decided, and the allocator goes on seating fewest first: the sum never
/// passes the hands, so nobody is last in the queue for nothing. ⛔ The player's numbers are never written to: the day there are
/// people enough, every one of them is obeyed again.
/// </para>
/// <para>
/// ⛔ <b>Only the player's own numbers.</b> A village left to decide spends each hand once (<c>Take(ref free)</c>) and cannot ask too
/// much, so nothing here runs for it.
/// </para>
/// </remarks>
public readonly partial record struct LabourQuota
{
    /// <summary>The food trades, filled first: what brings food in, not what makes it better (the mill, the oven, the dairy).</summary>
    private static readonly JobKind[] BringsFoodIn = { JobKind.Forager, JobKind.Fisher, JobKind.Hunter, JobKind.Farmer };

    /// <summary>
    /// Every other trade, the first to give up a hand first where two ask the same: <c>LabourAllocator.KindsInOrder</c> backwards,
    /// but for the builder, who gives up after all but the woodcutter — a village that cannot mend loses every other trade's roof.
    /// </summary>
    private static readonly JobKind[] GivesUpFirst =
    {
        JobKind.Marketer, JobKind.Teacher, JobKind.Priest, JobKind.Groundskeeper, JobKind.TavernKeeper, JobKind.Merchant,
        JobKind.Beekeeper, JobKind.Herdsman, JobKind.Potter, JobKind.ClayDigger, JobKind.Mason, JobKind.Sawyer, JobKind.Smoker,
        JobKind.DairyHand, JobKind.Brewer, JobKind.Baker, JobKind.Miller, JobKind.Miner, JobKind.Quarrier, JobKind.Herbalist,
        JobKind.Carpenter, JobKind.Tailor, JobKind.Smith, JobKind.Forester, JobKind.Builder, JobKind.Woodcutter,
    };

    /// <summary>How many people the player's numbers ask for, each no more than its seats — what the professions panel says.</summary>
    public static int AskedFor(SimWorld world)
    {
        ArgumentNullException.ThrowIfNull(world);
        int asked = 0;
        for (int i = 0; i < JobLimits.Kinds.Count; i++)
        {
            if (world.JobLimits.For(JobLimits.Kinds[i]) is int number)
            {
                asked += Math.Min(number, TotalCapacityFor(world, JobLimits.Kinds[i]));
            }
        }

        return asked;
    }

    /// <summary>Whether they ask for more than there are.</summary>
    public static bool AsksForTooMany(SimWorld world) => AskedFor(world) > world.AbleAdults;

    /// <summary>Whether this trade is making do with fewer than the player asked, for want of people — what the sentences ask.</summary>
    public static bool MakesDo(SimWorld world, JobKind kind, KeptLabourPlan? kept = null)
    {
        ArgumentNullException.ThrowIfNull(world);
        return world.JobLimits.For(kind) is int number
            && AsksForTooMany(world)
            && KeptLabourPlan.OrFresh(kept, world).For(kind) < Math.Min(number, TotalCapacityFor(world, kind));
    }

    /// <summary>⭐ The numbers brought down to the hands there are. Nothing changes while there are enough.</summary>
    private static LabourQuota WithTheShortageShared(SimWorld world, LabourQuota decided)
    {
        if (!world.JobLimits.AnySet)
        {
            return decided;
        }

        var seats = new int[decided.Slots];
        var kept = new int[decided.Slots];
        int asked = 0;
        for (int k = 0; k < seats.Length; k++)
        {
            var kind = (JobKind)k;
            kept[k] = AtLeastPinned(world, kind, 0);

            // A trade he set no number for is the village's own wish, and waits behind every number he did set.
            seats[k] = world.JobLimits.For(kind) is null ? kept[k] : decided.For(kind);
            asked += seats[k];
        }

        if (asked <= decided.Hands)
        {
            return decided;
        }

        ShareTheShortage(seats, kept, decided.Hands);
        Array.Copy(seats, decided._byJob, seats.Length);
        return decided with { StallKeepers = Math.Min(decided.StallKeepers, decided.Marketers) };
    }

    /// <summary>
    /// One hand at a time until <paramref name="seats"/> adds up to <paramref name="hands"/>: the biggest trade that brings no food in
    /// gives one up, down to one each; then those trades give up their last, all but the woodcutter's; then the food trades, biggest
    /// first. Never below <paramref name="kept"/>, the people the player keeps on a trade.
    /// </summary>
    internal static void ShareTheShortage(int[] seats, int[] kept, int hands)
    {
        int over = seats.Sum() - hands;
        ReadOnlySpan<JobKind> others = GivesUpFirst;
        GiveUp(others, leaving: 1);
        GiveUp(others[..^1], leaving: 0);
        GiveUp(BringsFoodIn, leaving: 1);
        GiveUp(others, leaving: 0);
        GiveUp(BringsFoodIn, leaving: 0);

        // The biggest of them gives up a hand, the first in the list where two are as big, until enough have or none can.
        void GiveUp(ReadOnlySpan<JobKind> trades, int leaving)
        {
            while (over > 0)
            {
                int biggest = -1;
                for (int i = 0; i < trades.Length; i++)
                {
                    int k = (int)trades[i];
                    if (seats[k] > Math.Max(leaving, kept[k]) && (biggest < 0 || seats[k] > seats[biggest]))
                    {
                        biggest = k;
                    }
                }

                if (biggest < 0)
                {
                    return;
                }

                seats[biggest]--;
                over--;
            }
        }
    }
}
