using Kith.Sim.Logging;
using Kith.Sim.World;

namespace Kith.Sim.Core;

public sealed partial class SimWorld
{
    /// <summary>
    /// ⭐ Whether a workplace stood up this tick or the last and nobody holds a seat in it yet (D1134, Joe: *"1&amp;2"*) — the
    /// labour system's cue to fill it now rather than at the next slack pass, up to fifteen days off.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Joe's Thornfield (2026-12-10): the builder's hut stood on Day 23 of spring and was first worked on Day 1 of summer;
    /// the woodcutter's hut stood on Day 23 of fall and was first worked on Day 1 of winter. The founders froze on Day 16 of
    /// winter with the first firewood split on Day 13. A death's vacancy (D47) and the player's own numbers (D396) already
    /// run the pass off its cadence; a building that has just stood is the third thing nobody should wait a season for.
    /// </para>
    /// <para>
    /// <b>Detected from the state, D47's shape:</b> <see cref="Workplace.RaisedAtTick"/> is saved, so a village loaded
    /// between the raise and the pass asks the same question and gets the same answer. Raised this tick or the last,
    /// because a building can stand in a system before the labour system's turn (caught the same tick) or after it — the
    /// builders' and the clearers' — (caught the next). Two passes for one building is harmless: the second finds nothing
    /// to do. A building raised at tick 0 is the founding's, which the tick-0 reshuffle already staffs.
    /// </para>
    /// <para>
    /// ⛔ <b>Not a scan per tick</b> (CLAUDE.md, Joe's 2026-09-10 rule): the newest raise is kept per
    /// <see cref="StandingGeneration"/> — the counter every raise moves — and the workplaces are walked only on the tick or
    /// two after one. Not hashed: it restates the workplaces' own ticks (D335).
    /// </para>
    /// </remarks>
    internal bool AWorkplaceJustStoodEmpty()
    {
        if (_newestRaiseGeneration != StandingGeneration)
        {
            _newestRaiseGeneration = StandingGeneration;
            _newestRaiseAt = 0;
            for (int i = 0; i < Workplaces.Count; i++)
            {
                if (!Workplaces[i].IsSite && Workplaces[i].RaisedAtTick > _newestRaiseAt)
                {
                    _newestRaiseAt = Workplaces[i].RaisedAtTick;
                }
            }
        }

        if (_newestRaiseAt == 0 || _newestRaiseAt + 1 < Tick)
        {
            return false;
        }

        for (int i = 0; i < Workplaces.Count; i++)
        {
            Workplace workplace = Workplaces[i];
            if (!workplace.IsSite && workplace.RaisedAtTick > 0 && workplace.RaisedAtTick + 1 >= Tick
                && workplace.WorkerIds.Count == 0)
            {
                return true;
            }
        }

        return false;
    }

    private int _newestRaiseGeneration = -1;
    private ulong _newestRaiseAt;

    /// <summary>
    /// Set or clear how many people should be on a kind of work, and say what it will cost.
    /// </summary>
    /// <remarks>
    /// <b>Always obeyed, and warned about when it takes hands off something that keeps people
    /// alive</b> — D62's shape exactly. A game that refuses the player's number is arguing with
    /// them; one that obeys silently has killed them without saying so. The warning fires once,
    /// when the number is set, rather than every tick the village is short (D42's rule about
    /// the distance warning).
    /// </remarks>
    public PlacementVerdict SetJobLimit(JobKind kind, int? target)
    {
        if (!JobLimits.Set(kind, target))
        {
            return PlacementVerdict.Fine;
        }

        // ⭐ THE CHANGE LANDS THE SAME CALL, NOT ON THE NEXT SLACK PASS (D396, Joe's QA pass:
        // a number typed on the professions panel took up to fifteen days to move anybody —
        // `labour_slack_ticks` is 60 — and read as the sim ignoring him). The death rule (D47)
        // already runs the slack pass off-cadence; a player's instruction is at least as urgent.
        // Only when something changed: `JobLimits.Set` returned false above for a no-op.
        Systems.LabourAllocator.TakeUpSlack(this);

        if (target is not int asked)
        {
            Log(Logging.LogLevel.Info, "labour",
                $"{Describe(kind)} is left to the village again. {Clock.SeasonAndYear()}.");
            return PlacementVerdict.Fine;
        }

        int seats = 0;
        for (int i = 0; i < Workplaces.Count; i++)
        {
            if (Workplaces[i].Kind == kind)
            {
                seats += Workplaces[i].Capacity;
            }
        }

        Log(Logging.LogLevel.Info, "labour",
            $"You asked for {asked} on {Describe(kind)}. {Clock.SeasonAndYear()}.");

        if (asked > seats)
        {
            return PlacementVerdict.Yes(
                $"There is only room for {seats} on {Describe(kind)}, so {asked} cannot all be "
                + "put to work. Build somewhere for them first.");
        }

        // ⛔ NO WARNING FOR A ZERO (D373, Joe: *"remove the firewood warning from the control
        // bar"*). This said *"Nobody will be put on splitting firewood at all"* the moment the
        // row read 0 and sat on the placement line for the rest of the session — a sentence about
        // a number the player had just typed and could see. The row is the warning.
        return PlacementVerdict.Fine;
    }

    // ⭐ Six arms naming six trades; the gerund is a column on the row now (D218). The old
    // default arm — `kind.ToString().ToLowerInvariant()` — is gone with them: a trade that
    // reaches here has a row, because the validator refuses a catalogue missing a built-in id.
    private string Describe(JobKind kind) => JobsCatalog.DoingOf(kind);

    /// <summary>
    /// Everyone old enough and well enough to hold a job — the number
    /// <see cref="Laborers"/> is the remainder of.
    /// </summary>
    /// <remarks>
    /// <b>Beside <see cref="Laborers"/> on purpose (D148).</b> The professions panel showed
    /// *"Laborer 1"* to a player with four villagers who had assigned all four, and there was
    /// no figure anywhere saying what the 1 was one *of*. Keeping the two definitions adjacent
    /// is what stops them drifting into disagreeing about who counts.
    /// </remarks>
    public int AbleAdults
    {
        get
        {
            int count = 0;
            for (int i = 0; i < Villagers.Count; i++)
            {
                // A pupil is not one of the village's hands (D754) — at school instead of at work, which is the cost.
                if (Villagers[i].Alive && Villagers[i].CanTakeAJob)
                {
                    count++;
                }
            }

            return count;
        }
    }

    /// <summary>Able adults with no job — the hands everything spare is done by (D63).</summary>
    public int Laborers
    {
        get
        {
            int count = 0;
            for (int i = 0; i < Villagers.Count; i++)
            {
                if (Villagers[i].IsLaborer)
                {
                    count++;
                }
            }

            return count;
        }
    }

    /// <summary>
    /// Let a workplace's people go — <b>both halves of "who works here"</b>.
    /// </summary>
    /// <remarks>
    /// ⛔ <b>THE `WorkerIds.Clear()` WAS MISSING UNTIL 2026-09-01.</b> The doc on
    /// <c>RetireWorkplace</c> says *"the next thing a workplace owns gets released here and
    /// nowhere else"*, and <c>WorkerIds</c> is a thing it owns. It was safe only because the
    /// caller discards the whole object forty lines later — **between those two points the world
    /// genuinely disagreed with itself**, and an early return added anywhere in that stretch
    /// would leave a phantom that nothing but a three-yearly reshuffle can clear
    /// (<c>LabourAllocator.Release</c> carries the full argument).
    /// </remarks>
    /// <summary>
    /// What share of a working day survives the walk, at this travel cost.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐ ONE COPY OF THE ARITHMETIC, TWO SENTENCES.</b> The placement warning
    /// (<see cref="CanBuildAt(BuildingKind, Point, bool, Angle)"/>) and the commute note on a villager
    /// (<c>LabourAllocator.DescribeTheCommute</c>) are the same fact told at two moments — before
    /// you build, and about the person who ended up walking it. *Two copies of one calculation is
    /// how they come to disagree*, which is D139's and D195's recorded shape.
    /// </para>
    /// <para>
    /// ⚠️ <b><c>GatherTicks</c> is the yardstick for every trade, deliberately.</b> It is the one
    /// job whose round trip is entirely walk-plus-work, so it is the honest unit for *"how much of
    /// the day is road"*; using each trade's own work ticks would make the same distance report
    /// different costs and turn a warning into a puzzle.
    /// </para>
    /// </remarks>
    public int ShareOfTheDayThatIsWork(int travelCost)
    {
        int walking = TravelCost.TicksForCost(travelCost) * 2;
        int atTheDoor = Config.GatherTicks;
        int whole = walking + atTheDoor;

        return whole <= 0 ? 100 : atTheDoor * 100 / whole;
    }

    private void ReleaseWorkers(Workplace workplace)
    {
        for (int i = 0; i < Villagers.Count; i++)
        {
            if (Villagers[i].WorkplaceId == workplace.Id)
            {
                Villagers[i].WorkplaceId = 0;
                Villagers[i].JobReason = $"{workplace.Name} is gone.";
            }
        }

        workplace.WorkerIds.Clear();
    }

    /// <summary>Look up a workplace by id, or null.</summary>
    /// <summary>
    /// Tell the village how many hands to put on a workplace, or null to let it decide
    /// again (D51).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>This sets a number, never a person</b>, and that distinction is the whole
    /// reason it is allowed to exist. D15 removed the API that named a villager and put
    /// them in a job, and that stays removed: proximity, household and catchment still
    /// choose who goes where, so every "why is Elias at the stand?" sentence remains
    /// true. The player shapes the field; they do not command anybody — §2.2's
    /// philosophy, and the same trade D42 made for housing.
    /// </para>
    /// <para>
    /// <b>Zero is meaningful and different from null.</b> Zero is "nobody works here,
    /// I mean it"; null is "I have no opinion, do what you think best". The market has
    /// shipped a switched-off setting since D36, so a workplace nobody staffs is a
    /// supported state rather than a broken one.
    /// </para>
    /// <para>
    /// The village does not re-plan on the spot: the change lands at the next labour
    /// pass, which is at worst a season away and immediately if a job has just fallen
    /// vacant (D47). Re-running the allocator from a UI click would make staffing the
    /// one decision in this game that stops the world.
    /// </para>
    /// </remarks>
    /// <summary>Keep this person on a trade, or hand them back to the village.</summary>
    /// <remarks>
    /// <para>
    /// <b>⭐ Joe, 2026-08-22, and overruled into existence 2026-08-28.</b> Raised against D182's
    /// finding that careers are discontinuous — Agnes held foraging 44% of her adult life against
    /// Mabel's 70% on trading. **His ruling on the discontinuity itself was that it is fine**
    /// (*"that is just the natural flow of life"*); what he wanted beside it was agency.
    /// </para>
    /// <para>
    /// <b>⛔ IT TAKES A TRADE AND NOT A WORKPLACE, WHICH IS WHY §2.2 SURVIVES IT.</b> The pattern
    /// that pillar deletes is naming a worker into a *building*;
    /// <c>LabourTests.NoPublicApiLetsACallerAssignAVillagerToAWorkplace</c> makes that
    /// unexpressible and **this signature does not trip it, deliberately.** The player says what
    /// Hattie does; **the sim still says which hut**, so every <c>JobReason</c> stays answerable.
    /// ⭐ *Joe offered to overrule that guard. It turned out not to need overruling — which is a
    /// better answer than taking him up on it.*
    /// </para>
    /// <para>
    /// <b>Null hands them back.</b> There is no separate "unpin" verb, for the reason D139 records
    /// about stock limits: a control with two ways to say *the player has no opinion* grows a
    /// state where neither is true.
    /// </para>
    /// <para>
    /// ⚠️ <b>Like <c>SetStaffing</c>, the village does not re-plan on the spot</b> — it lands at
    /// the next labour pass. Re-running the allocator from a UI click would make this the one
    /// decision in the game that stops the world.
    /// </para>
    /// </remarks>
    public void SetPinnedTrade(Villager villager, JobKind? trade)
    {
        ChangedOutsideTheTick();
        ArgumentNullException.ThrowIfNull(villager);

        if (villager.PinnedTrade == trade)
        {
            return;
        }

        villager.PinnedTrade = trade;

        Narrate(
            trade is JobKind kept
                ? $"{villager.Name} is to stay on {JobsCatalog.NameOf(kept)} from now on. "
                    + $"{Clock.SeasonAndYear()}."
                : $"{villager.Name} goes back to whatever the village needs. "
                    + $"{Clock.SeasonAndYear()}.",
            LogCategory.Ordinary);
    }

    public void SetStaffing(Workplace workplace, int places)
    {
        ChangedOutsideTheTick();
        ArgumentNullException.ThrowIfNull(workplace);

        if (places < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(places), places, "A workplace cannot be staffed by fewer than nobody.");
        }

        if (workplace.StaffingOverride == places)
        {
            return;
        }

        workplace.StaffingOverride = places;

        Narrate($"{workplace.Name} is to be worked by {places} " +
            $"{(places == 1 ? "person" : "people")} from now on. {Clock.SeasonAndYear()}.", LogCategory.Building);

        // The same tick, for the same reason as `SetJobLimit` (D396). Still a ceiling, not a
        // summons (D146): the pass fills the seat only if the village wants a hand there.
        Systems.LabourAllocator.TakeUpSlack(this);
    }
}
