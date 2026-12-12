using Kith.Sim.World;

namespace Kith.Sim.Core;

/// <summary>One line of a building's roll, for the window (`building-history.md §4`, D1172).</summary>
/// <param name="VillagerId">Whose — the link to their page is drawn from this id, never from the name (§4).</param>
/// <param name="Name">Their full name.</param>
/// <param name="Served">How long they have held a job here, in words: <i>11 years</i>, <i>3 seasons</i>.</param>
/// <param name="Since">When their row began: <i>first here in Spring, Year 36</i>.</param>
/// <param name="HereNow">Whether they hold a job here now.</param>
/// <param name="Alive">Whether they are living.</param>
public readonly record struct RollLine(int VillagerId, string Name, string Served, string Since, bool HereNow, bool Alive);

/// <summary>A building's history, said (`building-history.md §4`): what it made, and everyone who has worked it, longest first.</summary>
/// <param name="Made">The sentence: <i>Made since it was raised: 1,080 bread.</i></param>
/// <param name="Roll">Everyone on its roll, the longest-serving first.</param>
/// <param name="Summary">The fold's own line, read without opening it: <i>1,080 bread · 6 have worked here</i>.</param>
public sealed record BuildingHistory(string Made, IReadOnlyList<RollLine> Roll, string Summary);

public sealed partial class SimWorld
{
    /// <summary>
    /// ⭐ <paramref name="amount"/> of <paramref name="good"/> made at <paramref name="at"/> (`building-history.md §2.1`, D1172) —
    /// called on the line beside the village's own tally, by the same amount, so the workplaces' sum is the village's count of
    /// what was made at a workplace. A good made with nobody's workplace behind it (a laborer's clearing, a boat's cargo)
    /// counts for the village only; a site makes nothing.
    /// </summary>
    internal void MadeAt(Workplace? at, Goods good, int amount)
    {
        if (at is null || at.IsSite || amount <= 0)
        {
            return;
        }

        at.Made(good, amount);
    }

    /// <summary>
    /// ⭐ Each workplace's roll, one tick on (`building-history.md §2.2`, D1172): every hand in its <see cref="Workplace.WorkerIds"/>
    /// has a row — added the first tick they are seen, with that tick — and the row grows by one.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Run as the labour system's last step every tick (<c>LabourSystem.Execute</c>), after the tick's share-out, so a job
    /// taken this tick is counted this tick, and after the pass that lets the dead go (D47: the dead are released at the next
    /// tick's labour step, before this runs), so a dead hand never adds a tick.
    /// </para>
    /// <para>
    /// ⛔ A counter kept where the job is held, never rebuilt from a scan (CLAUDE.md's rule): one dictionary step a hand. A site
    /// keeps no roll — its builders are not the building's, and the building raised is a new workplace.
    /// </para>
    /// </remarks>
    internal void KeepTheRolls()
    {
        for (int i = 0; i < Workplaces.Count; i++)
        {
            Workplace place = Workplaces[i];
            if (place.IsSite)
            {
                continue;
            }

            for (int k = 0; k < place.WorkerIds.Count; k++)
            {
                place.WorkedATick(place.WorkerIds[k], Tick);
            }
        }
    }

    /// <summary>
    /// ⭐ A building's history in words — what it has made and who has worked it, the longest-serving first (`building-history.md
    /// §4`). On a building loaded from a save older than the history, it says the year the history began to be kept.
    /// </summary>
    public BuildingHistory TheHistoryOf(Workplace place)
    {
        ArgumentNullException.ThrowIfNull(place);

        var made = place.MadeEver.OrderByDescending(m => m.Value).ThenBy(m => m.Key).ToList();
        var parts = made.Select(m => $"{m.Value:N0} {GoodsCatalog.NameOf(m.Key)}").ToList();
        string listed = parts.Count switch
        {
            0 => string.Empty,
            1 => parts[0],
            _ => string.Join(", ", parts.Take(parts.Count - 1)) + " and " + parts[^1],
        };

        string since = place.KeptSince is ulong kept
            ? $"since Year {SimClock.FromTick(kept, Config).Year}, when its history began to be kept"
            : "since it was raised";
        string sentence = parts.Count == 0 ? $"Nothing made here {since}." : $"Made {since}: {listed}.";

        var roll = place.Roll
            .OrderByDescending(r => r.TicksWorked).ThenBy(r => r.FirstTick).ThenBy(r => r.VillagerId)
            .Select(r =>
            {
                Villager? who = FindVillager(r.VillagerId);
                return new RollLine(
                    r.VillagerId,
                    who?.FullName ?? "someone the village no longer remembers",
                    Served(r.TicksWorked),
                    $"first here in {SimClock.FromTick(r.FirstTick, Config).SeasonAndYear()}",
                    place.WorkerIds.Contains(r.VillagerId),
                    who?.Alive ?? false);
            })
            .ToList();

        string hands = roll.Count switch
        {
            0 => "nobody has worked here yet",
            1 => "1 has worked here",
            _ => $"{roll.Count} have worked here",
        };
        string summary = made.Count == 0 ? Capitalised(hands) : $"{parts[0]} · {hands}";
        return new BuildingHistory(sentence, roll, summary);
    }

    /// <summary>How long a hand has held a job, in the largest whole unit: <i>11 years</i>, <i>3 seasons</i>, <i>5 days</i>.</summary>
    private string Served(ulong ticks)
    {
        ulong years = ticks / (ulong)Config.TicksPerYear;
        if (years >= 1)
        {
            return years == 1 ? "1 year" : $"{years} years";
        }

        ulong seasons = ticks / (ulong)Config.TicksPerSeason;
        if (seasons >= 1)
        {
            return seasons == 1 ? "1 season" : $"{seasons} seasons";
        }

        ulong days = ticks / (ulong)Config.TicksPerDay;
        return days <= 1 ? "a day" : $"{days} days";
    }
}
