using Kith.Sim.Logging;
using Kith.Sim.World;

namespace Kith.Sim.Core;

/// <summary>
/// ⭐ W6 piece 2 (`specs/health.md §6.1`, D952–D954): fever — who is weak against it, giving one, its words on the card and in the
/// log, and its epitaph. The draws themselves are <c>HealthSystem</c>'s.
/// </summary>
public sealed partial class SimWorld
{
    /// <summary>
    /// ⭐ Weak against fever: the <b>run down</b>, the <b>old</b> (frail — <see cref="LifeStage.Elder"/>) and children under
    /// <c>fever_young_age</c> (5). Only the weak may die of it; they also start one and catch one more readily (§6.1).
    /// </summary>
    public bool IsWeakAgainstFever(Villager villager)
    {
        ArgumentNullException.ThrowIfNull(villager);
        return IsRunDown(villager) || villager.LifeStage == LifeStage.Elder || villager.AgeYears < Config.FeverYoungAge;
    }

    /// <summary>Run down by the plain seasons alone — whatever else they are (ill, fevered) at the moment.</summary>
    internal bool IsRunDown(Villager villager) => Config.HealthOn && villager.PlainSeasons >= Config.HealthRunDownSeasons;

    /// <summary>
    /// A fever starts today: its first day, this winter's, <c>fever_days</c> in bed once home (<see cref="Villager.SickDays"/>,
    /// as piece 1's illness); the village's first illness remembered if it is one; the log told.
    /// </summary>
    public void GiveAFever(Villager villager)
    {
        ArgumentNullException.ThrowIfNull(villager);
        villager.FeverDay = 1;
        villager.FeverYear = Clock.Year;
        villager.SickDays = Config.FeverDays;
        FirstIllnessTick ??= Tick;
        Narrate($"{villager.FullName} has a fever. {Clock.SeasonAndYear()}.");
    }

    /// <summary>⛔ Whether fever may kill here yet (Joe's call 3): a full <c>fever_grace_years</c> since the village's first illness.</summary>
    internal bool FeverCanKill =>
        FirstIllnessTick is ulong first && Tick >= first + ((ulong)Config.FeverGraceYears * (ulong)Config.TicksPerYear);

    /// <summary>The village's line, once a winter on its first case: <i>"Fever has come to Fernhollow with the winter."</i></summary>
    internal void SayFeverHasCome() =>
        Narrate($"Fever has come to {Name} with the winter. {Clock.SeasonAndYear()}.", LogCategory.Warning);

    /// <summary><i>"Ada Fern's fever has broken."</i> — said as they get out of bed.</summary>
    internal void SayTheFeverHasBroken(Villager villager) =>
        Narrate($"{villager.FullName}'s fever has broken. {Clock.SeasonAndYear()}.");

    /// <summary>The card's sentence for a fever: <i>"Ada has a fever, four days in. Nobody has tended them yet."</i></summary>
    private string FeverNoteFor(Villager villager)
    {
        string days = villager.FeverDay == 1 ? "a day" : $"{CountWord(villager.FeverDay)} days";
        return $"{villager.Name} has a fever, {days} in. Nobody has tended them yet.";
    }

    /// <summary>
    /// ⭐ The epitaph (§6.1): who they were and that nobody came — <i>"Mabel Fern died of fever at 68, Winter, Year 12, in bed.
    /// They had eaten nothing but forage for six years. Nobody tended them."</i>; the old <i>"They were old and frail."</i> Written
    /// before the death is recorded, while they are still in bed.
    /// </summary>
    internal string FeverEpitaph(Villager villager)
    {
        string where = villager.State == VillagerState.SickInBed ? "in bed" : "on the way home to bed";
        string why = IsRunDown(villager)
            ? $" They had eaten nothing but {FoodGroups.Word(villager.PlainOn)} for {YearsWord(villager.PlainSeasons)}."
            : villager.LifeStage == LifeStage.Elder ? " They were old and frail." : string.Empty;
        return $"{villager.FullName} died of fever at {villager.AgeYears}, {Clock}, {where}.{why} Nobody tended them.";
    }
}
