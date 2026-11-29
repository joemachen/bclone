using Kith.Sim.World;

namespace Kith.Sim.Core;

/// <summary>
/// ⭐ W6 piece 3, the infirmary (`specs/health.md §7`; Joe's calls, D983): learned the first time three lie fevered at once; a
/// bigger herbalist's house with six beds, where the fevered within three days' walk of home lie <b>kept apart</b> from their
/// families (they pass the fever to nobody's roof) and are <b>tended as they lie down</b>. Measured first (D982): about half of all
/// fever is caught from someone under the same roof — the half no herbalist's visit reaches.
/// </summary>
public sealed partial class SimWorld
{
    /// <summary>The infirmary's refusal until the village's first outbreak (§7.2), and the floor's years (call 13(a), D987).</summary>
    internal string NoOutbreakYet =>
        Config.InfirmaryAfterHerbsYears <= 0
            ? "Fever has not yet come to several at once — the infirmary is learned at the first outbreak."
            : "The infirmary is learned at an outbreak — three fevered at once — once the herbs have been known "
                + $"{(Config.InfirmaryAfterHerbsYears == 1 ? "a year" : $"{CountWord(Config.InfirmaryAfterHerbsYears)} years")}.";

    /// <summary>Whether <paramref name="workplace"/> is an infirmary — the herbalist's trade raised as one (Joe's call 3).</summary>
    public static bool IsAnInfirmary(Workplace workplace)
    {
        ArgumentNullException.ThrowIfNull(workplace);
        return workplace.Kind == JobKind.Herbalist && workplace.RaisedAs == BuildingKind.Infirmary;
    }

    /// <summary>
    /// ⭐ The first outbreak (§7.2; Joe's call 2; its last words call 11, D987 — a hut keeps it in remedies): on a fever's day, after its draws, <c>infirmary_outbreak_at</c> (3) or more lying
    /// fevered at once teaches the infirmary — once, with its moment, as the first death teaches the cemetery. No draw of its own.
    /// </summary>
    internal void CountTheOutbreak()
    {
        if (!Config.FeverOn || Config.InfirmaryOutbreakAt <= 0 || FirstOutbreakTick is not null)
        {
            return;
        }

        // ⭐ The floor (Joe's call 13(a), D987): not before the herbs have been known `infirmary_after_herbs_years` — the hut first.
        ulong floor = (ulong)Config.InfirmaryAfterHerbsYears * (ulong)Config.TicksPerYear;
        if (FirstIllnessTick is not ulong herbs || Tick < herbs + floor)
        {
            return;
        }

        int fevered = 0;
        for (int i = 0; i < Villagers.Count; i++)
        {
            if (Villagers[i] is { Alive: true, FeverDay: > 0 })
            {
                fevered++;
            }
        }

        if (fevered < Config.InfirmaryOutbreakAt)
        {
            return;
        }

        FirstOutbreakTick = Tick;
        RaiseMoment(
            "The first outbreak",
            $"{Capitalised(Spelled(fevered))} lie fevered in {Name} at once. Kept apart from their families in a house of beds, the "
                + "sick would not pass it round the homes — an infirmary can be built now; the herbalist's hut will keep it in remedies.");
    }

    /// <summary>The walk from home an infirmary reaches — the hut card's <c>fever_crisis_day</c> − 2 days (three, at the shipped five).</summary>
    internal int InfirmaryReachTicks => Math.Max(1, Config.FeverCrisisDay - 2) * Config.TicksPerDay;

    /// <summary>The beds taken at <paramref name="infirmary"/>: the living whose bed is there. Read when asked, never kept (D335).</summary>
    public int BedsTakenAt(Workplace infirmary)
    {
        ArgumentNullException.ThrowIfNull(infirmary);
        int taken = 0;
        for (int i = 0; i < Villagers.Count; i++)
        {
            if (Villagers[i] is { Alive: true } v && v.BedAt == infirmary.Id)
            {
                taken++;
            }
        }

        return taken;
    }

    /// <summary>
    /// ⭐ The infirmary a fevered person goes to (§7.3; Joe's call 4): the nearest standing one, its herbalist seated, with a bed
    /// free, within <see cref="InfirmaryReachTicks"/> of their home; null otherwise — and they go home, as piece 2 has it.
    /// </summary>
    internal Workplace? AnInfirmaryBedFor(Villager villager)
    {
        ArgumentNullException.ThrowIfNull(villager);
        if (!Config.FeverOn || villager.FeverDay == 0)
        {
            return null;
        }

        GridPos home = HouseholdOf(villager).HomeTile ?? villager.Tile;
        Workplace? best = null;
        int bestWalk = int.MaxValue;
        for (int i = 0; i < Workplaces.Count; i++)
        {
            Workplace w = Workplaces[i];
            if (!IsAnInfirmary(w) || w.IsSite || w.Closed || w.WorkerIds.Count == 0 || BedsTakenAt(w) >= Config.InfirmaryBeds)
            {
                continue;
            }

            int walk = TravelCost.TicksBetween(w.Tile, home);
            if (walk <= InfirmaryReachTicks && walk < bestWalk)
            {
                best = w;
                bestWalk = walk;
            }
        }

        return best;
    }

    /// <summary>
    /// ⭐ A fevered person on their way to bed takes a bed at an infirmary if one is free and in reach (§7.3) — from now they are kept
    /// apart. Said once: <i>"Ada Fern has gone to the infirmary with a fever."</i> True when a bed was taken.
    /// </summary>
    internal bool TakeAnInfirmaryBed(Villager villager)
    {
        ArgumentNullException.ThrowIfNull(villager);
        // With a load in arms they go home first, as anyone ill does (it would go into a cupboard at the infirmary otherwise).
        if (villager.BedAt != 0 || villager.IsCarrying || villager.PushingACart || AnInfirmaryBedFor(villager) is not Workplace infirmary)
        {
            return false;
        }

        villager.BedAt = infirmary.Id;
        Narrate($"{villager.FullName} has gone to {infirmary.Name} with a fever. {Clock.SeasonAndYear()}.");
        return true;
    }

    /// <summary>The standing infirmary <paramref name="villager"/> has a bed at, or null — at home, or the building gone.</summary>
    public Workplace? InfirmaryBedOf(Villager villager)
    {
        ArgumentNullException.ThrowIfNull(villager);
        return villager.BedAt != 0 && FindWorkplace(villager.BedAt) is Workplace w && IsAnInfirmary(w) && !w.IsSite ? w : null;
    }

    internal void SayTheyAreTendedAtTheInfirmary(Villager herbalist, Villager patient, Workplace infirmary) =>
        Narrate($"{herbalist.FullName} is tending {patient.FullName} at {infirmary.Name}. {Clock.SeasonAndYear()}.");

    /// <summary>The standing herbalist's huts — the herbs' buildings, not an infirmary (call 11, D987).</summary>
    public static bool IsAHut(Workplace workplace)
    {
        ArgumentNullException.ThrowIfNull(workplace);
        return workplace.Kind == JobKind.Herbalist && !IsAnInfirmary(workplace) && !workplace.IsSite && !workplace.Closed;
    }

    /// <summary>
    /// ⭐ What an infirmary's herbalist fetches from a hut (call 11, D987): its shelf up to a remedy a bed, but never more than half
    /// what the hut holds (rounded up) — the hut keeps the rest for its own visits. 0 when nothing is wanted or the hut holds none.
    /// </summary>
    public int RemediesToStockFrom(Workplace infirmary, Workplace hut)
    {
        ArgumentNullException.ThrowIfNull(infirmary);
        ArgumentNullException.ThrowIfNull(hut);
        int wanted = Config.InfirmaryBeds - infirmary.Store[Goods.Remedy];
        int spare = (hut.Store[Goods.Remedy] + 1) / 2;
        return Math.Max(0, Math.Min(wanted, spare));
    }

    /// <summary>The nearest hut <paramref name="infirmary"/> can stock from (a remedy to spare), or null.</summary>
    internal Workplace? AHutToStock(Workplace infirmary)
    {
        ArgumentNullException.ThrowIfNull(infirmary);
        Workplace? best = null;
        int bestWalk = int.MaxValue;
        for (int i = 0; i < Workplaces.Count; i++)
        {
            Workplace w = Workplaces[i];
            if (IsAHut(w) && RemediesToStockFrom(infirmary, w) > 0)
            {
                int walk = TravelCost.TicksBetween(infirmary.Tile, w.Tile);
                if (walk < bestWalk)
                {
                    best = w;
                    bestWalk = walk;
                }
            }
        }

        return best;
    }

    /// <summary>
    /// The infirmary's card line before the hut's (§7.5): <i>"Four of six beds taken."</i>, and in winter a cold stove said — empty
    /// for a hut.
    /// </summary>
    internal string BedsLineOf(Workplace workplace)
    {
        if (!IsAnInfirmary(workplace))
        {
            return string.Empty;
        }

        int taken = BedsTakenAt(workplace);
        string beds = taken == 0
            ? $"All {CountWord(Config.InfirmaryBeds)} beds free. "
            : $"{Capitalised(Spelled(taken))} of {CountWord(Config.InfirmaryBeds)} beds taken. ";

        // ⭐ No hut, no remedies (call 11, D987): said, as call 7 said a hut with no woods.
        bool hut = false;
        for (int i = 0; i < Workplaces.Count && !hut; i++)
        {
            hut = IsAHut(Workplaces[i]);
        }

        if (!hut)
        {
            beds += "No herbalist's hut keeps it in remedies. ";
        }

        // ⭐ The school's words for a cold stove (D764): a cold infirmary sends its sick out to the nearest fire.
        return Clock.IsWinter && ShelterAt(workplace.Tile) != Shelter.Fire
            ? beds + "The stove is cold — the homes need the village's firewood first. "
            : beds;
    }

    /// <summary>
    /// The epitaph's last clause at an infirmary, or for one turned away (§7.5): <i>"There were no remedies left on its shelf."</i> /
    /// <i>"The infirmary's beds were full."</i> Null when neither, and the herbalist's clauses stand.
    /// </summary>
    private string? InfirmaryClauseFor(Villager villager)
    {
        if (InfirmaryBedOf(villager) is Workplace bed)
        {
            return bed.Store[Goods.Remedy] == 0 ? " There were no remedies left on its shelf." : null;
        }

        GridPos home = HouseholdOf(villager).HomeTile ?? villager.Tile;
        for (int i = 0; i < Workplaces.Count; i++)
        {
            Workplace w = Workplaces[i];
            if (IsAnInfirmary(w) && !w.IsSite && !w.Closed && w.WorkerIds.Count > 0
                && TravelCost.TicksBetween(w.Tile, home) <= InfirmaryReachTicks && BedsTakenAt(w) >= Config.InfirmaryBeds)
            {
                return $" The beds at {w.Name} were full.";
            }
        }

        return null;
    }
}
