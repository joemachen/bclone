using Kith.Sim.Logging;
using Kith.Sim.World;

namespace Kith.Sim.Core;

/// <summary>
/// ⭐ A spring in their step (D1331, `specs/minstrels-and-bonfire.md §6.3`; Joe: <i>"yes, faster walking is the boost for the minstrel, like you said, a
/// spring in their step"</i>): for a season from the minstrel's first evening everybody in the village walks <c>song_walk_times</c> as fast.
/// </summary>
/// <remarks>
/// ⛔ <b>The pace, never the price</b>: a tick's walk is longer and the one cost field is not touched, so no flow field is cleared, no
/// catchment or choice of store changes, and the ground is worn by the same steps. One date on the minstrel's record is the whole of it.
/// </remarks>
public sealed partial class SimWorld
{
    /// <summary>Whether everybody is walking with a spring in their step this tick.</summary>
    public bool ASpringInTheirStep => Config.SongWalkTimes > 1 && Minstrel is { SpringyUntil: > 0UL } m && Tick <= m.SpringyUntil;

    /// <summary>The ticks of ordinary walking one tick covers: 1, or <c>song_walk_times</c> while the songs last. What every walk begins its tick with.</summary>
    public int WalkingPace => ASpringInTheirStep ? Config.SongWalkTimes : 1;

    /// <summary><see cref="WalkingPace"/> as it was on the tick just taken — the stride the view is drawing.</summary>
    private int TheLastTicksPace => Config.SongWalkTimes > 1 && Minstrel is { SpringyUntil: > 0UL } m && Tick <= m.SpringyUntil + 1UL ? Config.SongWalkTimes : 1;

    /// <summary><i>"Everybody walks twice as fast until Day 14, Summer, Year 12: Perrin's songs have put a spring in their step."</i>, or null.</summary>
    public string? WhyEverybodyIsQuick => ASpringInTheirStep
        ? $"Everybody walks {TimesInWords()} as fast until {SimClock.FromTick(Minstrel!.SpringyUntil, Config)}: {Config.MinstrelName}'s songs have put a spring in their step."
        : null;

    /// <summary>All the songs are doing now, in one breath — the log, the songs' window and Lore — or null.</summary>
    public string? WhatTheSongsDo => (WhyNobodyEats, WhyEverybodyIsQuick) switch
    {
        (string, string) when Minstrel!.NotHungryUntil == Minstrel.SpringyUntil =>
            $"Until {SimClock.FromTick(Minstrel.SpringyUntil, Config)} nobody needs to eat, being too full of {Config.MinstrelName}'s songs, and everybody walks {TimesInWords()} as fast, with a spring in their step.",
        (string full, string quick) => $"{full} {quick}",
        (string full, null) => full,
        (null, string quick) => quick,
        _ => null,
    };

    /// <summary>What their card says of it: <i>"A spring in their step, from Perrin's songs — walking twice as fast for another 12 days."</i>, or null.</summary>
    public string? SpringNote(Villager villager)
    {
        ArgumentNullException.ThrowIfNull(villager);
        if (!ASpringInTheirStep || !villager.Alive)
        {
            return null;
        }

        int left = Math.Max(1, (int)((Minstrel!.SpringyUntil - Tick + (ulong)Config.TicksPerDay - 1UL) / (ulong)Config.TicksPerDay));
        return $"A spring in their step, from {Config.MinstrelName}'s songs — walking {TimesInWords()} as fast for another {left} {(left == 1 ? "day" : "days")}.";
    }

    /// <summary>
    /// ⭐ Where they turned on the tick just taken, before where they ended it (D1331) — empty but for a springy walk that passed a corner. A tick
    /// of it can cover three tiles and go round a house, and the view draws the way they went, not the straight line through the wall.
    /// </summary>
    public IReadOnlyList<Point> TurnsOnTheTickJustTaken(Villager villager)
    {
        ArgumentNullException.ThrowIfNull(villager);
        return villager.Turns is { Count: > 0 } turns && villager.PacedOnTick + 1UL == Tick ? turns : Array.Empty<Point>();
    }

    private void PutASpringInTheirStep(Minstrel minstrel)
    {
        if (Config.SongWalkTimes > 1 && Config.SongWalkDays > 0)
        {
            minstrel.SpringyUntil = Tick + (ulong)(Config.SongWalkDays * Config.TicksPerDay);
        }
    }

    /// <summary>Both dates looked at once a tick: whichever has passed is cleared, and said, in one line where they pass together.</summary>
    private void LetTheSongsWearThin(Minstrel minstrel)
    {
        bool hungry = minstrel.NotHungryUntil > 0UL && Tick > minstrel.NotHungryUntil;
        bool slow = minstrel.SpringyUntil > 0UL && Tick > minstrel.SpringyUntil;
        minstrel.NotHungryUntil = hungry ? 0UL : minstrel.NotHungryUntil;
        minstrel.SpringyUntil = slow ? 0UL : minstrel.SpringyUntil;
        if (Population > 0 && (hungry || slow))
        {
            string now = hungry && slow ? "is hungry again and back to its old pace" : hungry ? "is hungry again" : "is back to its old pace";
            Narrate($"{Config.MinstrelName}'s songs are wearing thin, and the village {now}.", LogCategory.Life);
        }
    }

    private string EverybodyWillWalkFaster() => Config.SongWalkTimes <= 1 || Config.SongWalkDays <= 0 ? string.Empty
        : Config.SongWalkDays == Config.SongFillsDays ? $"And all that while everybody walks {TimesInWords()} as fast, with a spring in their step. "
        : $"From the first evening everybody walks {TimesInWords()} as fast for {ASeasonOrDays(Config.SongWalkDays)}, with a spring in their step. ";

    private string TimesInWords() => Config.SongWalkTimes switch { 2 => "twice", _ => $"{InWords(Config.SongWalkTimes)} times" };
}
