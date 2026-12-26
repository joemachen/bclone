using Kith.Sim.Logging;
using Kith.Sim.World;

namespace Kith.Sim.Core;

public sealed partial class SimWorld
{
    /// <summary>
    /// Why this workplace cannot do its job right now, or <c>null</c> if it can.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐ THE MAP MARKER'S RULE, IN ONE PLACE (Joe, D147).</b> <i>"Idle huts should get an
    /// indicator like full storage buildings."</i> D140 put an amber ring on a store with no
    /// room; this is the same idea for a building that is not working — and it earns its place
    /// because <b>three separate times this session a building looked idle for a reason set on
    /// a different panel</b> (a log limit, a firewood limit, ground nobody ever painted). §1.1
    /// is the whole argument: the player cannot answer a problem they cannot see.
    /// </para>
    /// <para>
    /// <b>⚠️ "IDLE" IS NOT ONE FACT THE WAY "FULL" IS, AND THAT IS WHAT THIS METHOD IS FOR.</b>
    /// A store is full or it is not. A workplace has half a dozen reasons for having nothing to
    /// do and most of them are fine — so a marker that lit up for all of them would be
    /// wallpaper, which is exactly what D42 and D123 moved <em>out</em> of the Overview. The
    /// rule is therefore narrow: <b>this building cannot do its job, and the fix is the
    /// player's.</b>
    /// </para>
    /// <list type="bullet">
    /// <item><b>Not flagged: a hut the player emptied on purpose.</b> <c>StaffingOverride == 0</c>
    /// is an instruction, not a fault, and D42's rule is that an instruction is obeyed rather
    /// than argued with. This is why the null-versus-zero distinction D136 fought for matters
    /// here as well.</item>
    /// <item><b>Not flagged: a gatherer in winter.</b> Seasonal, expected, and nothing the
    /// player can do about it — the definition of a marker that teaches people to ignore
    /// markers.</item>
    /// <item><b>Not flagged: a forester that is replanting.</b> It is working (D146).</item>
    /// <item><b>Flagged: a met stock limit.</b> The one case where "the player already knows"
    /// is <em>not</em> a good enough answer, because the number lives on another panel
    /// entirely — which is the finding that made this feature worth building.</item>
    /// </list>
    /// <para>
    /// A sentence rather than a flag, so the panel and the marker cannot drift apart, and so
    /// every reason has to be sayable before it is allowed to light anything up.
    /// </para>
    /// </remarks>
    /// <param name="workplace">The building asked about.</param>
    /// <param name="kept">⭐ <see cref="KeptPlan"/> from the map and the panels, which ask every frame (D1403); left out, a fresh plan is made.</param>
    public string? IdleNote(Workplace workplace, KeptLabourPlan? kept = null) => IdleReasonOf(workplace, kept)?.Note;

    /// <summary>
    /// ⭐ <see cref="IdleNote"/>'s whole answer (D1396, `the-cards.md §2b`): the kind of reason and the good it turns on, beside the
    /// sentence and from the branch that writes it, or <c>null</c> when the building can do its job.
    /// </summary>
    /// <remarks>
    /// What the badge over a stopped building is chosen by, so the view never reads a reason out of a sentence's words. Every
    /// branch below names its <see cref="IdleKind"/> as it is written; `IdleReasonTests` finds each in the source and wants it posed.
    /// </remarks>
    /// <param name="workplace">The building asked about.</param>
    /// <param name="kept">As <see cref="IdleNote"/>'s.</param>
    public IdleReason? IdleReasonOf(Workplace workplace, KeptLabourPlan? kept = null)
    {
        ArgumentNullException.ThrowIfNull(workplace);

        // A site is not a workplace yet; the build queue is where it explains itself.
        if (workplace.IsSite)
        {
            return null;
        }

        // It has fallen in: nobody works a ruin until the builders mend it (`building-condition.md §4.5`, D555).
        if (workplace.Closed)
        {
            return new IdleReason(IdleKind.FallenIn, $"{Capitalised(workplace.Name)} has fallen in — it waits on the builders.");
        }

        // "Nobody here" is an instruction when the player typed it (D136's null-versus-zero).
        if (workplace.StaffingOverride == 0)
        {
            return null;
        }

        if (workplace.WorkerIds.Count == 0)
        {
            // ⛔⛔ AN EMPTY BUILDING THE VILLAGE HAS NO USE FOR IS NOT A FAULT (Joe, 2026-08-30).
            // This fired for every unstaffed workplace, so a forester's hut standing quiet
            // because the player's own log limit was met got the same marker as one the village
            // was crying out for. **That is D147's own rule broken by D147's own method**: *"a
            // marker that fired for all of them would be the always-on alert D42 and D123
            // deleted."*
            //
            // ⭐ The sentence has not been lost, it has moved to where it can be complete: the
            // inspector says *"nobody works here — the village needs no foresters at the moment,
            // because the logs limit of 200 is met"*, which is the thing Joe actually wanted and
            // which a one-line marker could never carry.
            //
            // ⚠️ Still flagged when the village DOES want hands here, because that is a real
            // shortage with a real remedy — and `LabourSystem` narrates the same state on its edge.
            return KeptLabourPlan.OrFresh(kept, this).For(workplace.Kind) > 0
                ? new IdleReason(IdleKind.NobodyWorksHere, $"Nobody is working {workplace.Name}.")
                : null;
        }

        // ⭐ An infirmary makes nothing (W6 piece 3, Joe's call 11, D987): the batch's reasons are not its, and it is never idle
        // for want of herbs — found by the art lane mocking it (every infirmary wore the idle ring all the time).
        if (IsAnInfirmary(workplace))
        {
            return null;
        }

        // ⭐ A herbalist's hut gathers what it makes from (D1397): short of herbs is its ordinary day, not a fault.
        if (workplace.Kind == JobKind.Herbalist)
        {
            return AtTheBuilding(workplace, HerbalistIdleReason(workplace));
        }

        // Every batch trade by its row (W1): the one copy of its reasons.
        if (Batches.For(workplace.Kind) is not null)
        {
            return AtTheBuilding(workplace, BatchIdleReason(workplace));
        }

        return workplace.Kind switch
        {
            JobKind.Forester => ForesterIdleReason(workplace),
            JobKind.Woodcutter => WoodcutterIdleReason(workplace),
            JobKind.Smith => AtTheBuilding(workplace, ForgeIdleReason(workplace)),
            JobKind.Quarrier or JobKind.Miner => AtTheBuilding(workplace, FaceIdleReason(workplace)),
            JobKind.Forager => ForagerIdleReason(workplace),
            JobKind.Farmer => FarmIdleReason(workplace),

            // Builders and marketers are idle whenever the village has nothing to build or
            // move, which is the ordinary state of a settled village rather than a fault.
            _ => null,
        };
    }

    /// <summary>A reason a trade's own method gives, its sentence opened with the building's name for the card.</summary>
    private static IdleReason? AtTheBuilding(Workplace workplace, IdleReason? reason) =>
        reason is IdleReason stopped ? stopped with { Note = $"{workplace.Name}: {stopped.Note}" } : null;

    /// <summary>
    /// Whether this workplace's own buffer is <b>worth a trader's trip</b> (D171, D185).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐⭐ ONE CONDITION, TWO CALLERS, AND THE BUG THIS METHOD EXISTS TO CLOSE WAS THE
    /// SECOND CALLER NOT HAVING IT.</b> `crops-and-orchards.md §3.2` has said since the farm
    /// shipped that the buffer is free and *"running it dry is the market's job"*, and D171
    /// built the leg in <c>BehaviorSystem.PlanMarketErrand</c> that does it. But
    /// <see cref="World.LabourQuota.MarketersWanted"/> counted errands by looping over
    /// households **and nothing else** — so **the village never staffed a marketer because a
    /// farm needed emptying.** A trader who happened to be working would clear it; if every
    /// household was content, nobody was working, and the farm sat full however long it stood.
    /// </para>
    /// <para>
    /// <b>The behaviour existed and the demand did not</b>, which is D36's own rule —
    /// *"bounded by errands and never by spare hands"* — applied to two of three leg types.
    /// **The fix is not a second copy of the comparison**: two copies of one sum is how they
    /// come to disagree (D142's three call sites, D148's two meanings), and this bug is that
    /// failure one level up. So both callers ask here.
    /// </para>
    /// <para>
    /// <b>⭐ THE CONDITION IS DERIVED, NOT TUNED</b> (D16, and D171's own standard). A buffer is
    /// worth clearing exactly when it can no longer take a whole armful — which is precisely
    /// when <c>HaulTheHarvest</c> stops choosing it and starts sending the farmer to the
    /// granary. No threshold, no new number, one comparison.
    /// </para>
    /// <para>
    /// <b>A workplace with no store of its own has <c>int.MaxValue</c> capacity</b>, so this is
    /// also what keeps every other building out without naming a kind.
    /// </para>
    /// </remarks>
    /// <summary>
    /// How long this villager takes over one action of <paramref name="trade"/> — <b>where
    /// mastery finally bites</b> (`skills-catalog.md §3.3`, Phase 3 landing 2).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐⭐ THIS IS THE METHOD THAT STOPS THE SKILL PILLAR BEING DECORATIVE.</b> Landing 1
    /// shipped proficiency that accrues, is hashed and is visible and **changes nothing** —
    /// which is the exact shape of D56's clothing, measured as a no-op over 300 years and
    /// blocked for it. Everything before this call site was bookkeeping.
    /// </para>
    /// <para>
    /// <b>⛔ A NOVICE GETS EXACTLY TODAY'S NUMBER, TO THE TICK.</b> Zero progress scales nothing,
    /// so `VillageEconomy`'s survival floor — solved about the least skilled person in the
    /// valley — is untouched and every number derived from it still holds (§3.2). **Nobody is
    /// ever worse than today**; a master is simply better.
    /// </para>
    /// <para>
    /// <b>Linear in work up to mastery, then flat.</b> Traceable rather than clever (§1.6): a
    /// villager halfway to mastery is halfway to the bonus, and the player can be told that in
    /// one sentence. A curve would need a reason, and nothing in the design supplies one.
    /// </para>
    /// <para>
    /// <b>⚠️ IN PRACTICE IT IS A STEP, NOT A RAMP, AND THE DURATIONS ARE WHY.</b> A three-tick
    /// action can only become two, so the bonus buys nothing until it rounds to a whole tick —
    /// at 34% that is around 84% of the way to mastery. **That is the tier model arriving
    /// through arithmetic rather than through a design decision**, and it is worth knowing
    /// before §12's tier names get chosen: the sim already behaves as though there are two
    /// tiers, because it cannot express any others at these durations.
    /// </para>
    /// <para>
    /// <b>Never below one tick.</b> An action that costs nothing is an action that happens
    /// infinitely often, which is a hang rather than a fast farmer.
    /// </para>
    /// <para>
    /// <b>⭐ THE TOOL IN HAND COUNTS HERE TOO (D429, `tools-and-the-smith.md §3.4`).</b> Joe moved
    /// the tool's bonus onto the ticks (D395), and his call on stacking was <b>multiply, one
    /// rounding</b>: ticks left = base × (1 − mastery) × (1 − tool), rounded once, so the order the
    /// two are applied in cannot change the answer. A master's three ticks go to one with a tool;
    /// a master's four stay at two. With no tool the product is exactly the mastery arithmetic it
    /// always was, to the unit — so a village with no tools hashes as it did.
    /// </para>
    /// </remarks>
    public int WorkTicksFor(Villager villager, JobKind trade, int baseTicks)
    {
        ArgumentNullException.ThrowIfNull(villager);

        if (baseTicks <= 1)
        {
            return baseTicks;
        }

        // Each bonus as a percentage off; zero where it does not apply. Mastery is scaled by the
        // share of the way there (hundredths of a percent, out of 10,000); the tool is whole.
        long masteryOff = MasteryOffFor(villager, trade);
        int toolOff = ToolWorksFor(villager, trade)
            ? GoodsCatalog[villager.ToolGood].ToolSpeedBonusPercent
            : 0;

        if (masteryOff <= 0 && toolOff <= 0)
        {
            return baseTicks;
        }

        // Integer throughout (D2), and ONE rounding: what is left is (10,000 − mastery) out of
        // 10,000 times (100 − tool) out of 100, so the reduction is base × (1,000,000 − that) out of
        // 1,000,000, rounded down. With no tool this is base × mastery / 10,000 — today's number.
        // `long` because the product is where an int overflow would hide if the durations grew.
        long left = (10000 - masteryOff) * (100 - toolOff);
        long faster = (long)baseTicks * (1_000_000 - left) / 1_000_000;
        int ticks = baseTicks - (int)faster;

        return ticks < 1 ? 1 : ticks;
    }

    /// <summary>
    /// Mastery's share of an action's ticks, in hundredths of a percent (0 to
    /// <c>mastery_speed_bonus_percent</c> × 100) — linear in work up to mastery, then flat.
    /// </summary>
    private long MasteryOffFor(Villager villager, JobKind trade)
    {
        if (Config.MasterySpeedBonusPercent <= 0 || SkillGrownBy(trade) is not SkillRow skill)
        {
            return 0;
        }

        int mastery = Config.MasteryWorkFor(skill);
        SkillProgress? progress = mastery <= 0 ? null : villager.FindProgressIn(skill.Id);
        if (progress is null || progress.Work <= 0)
        {
            return 0;
        }

        // Share of the way to mastery, 0–100. Capped rather than allowed to run on: a master
        // who keeps working is a master, not somebody who eventually works in no time at all.
        long share = (long)progress.Work * 100 / mastery;
        if (share > 100)
        {
            share = 100;
        }

        return Config.MasterySpeedBonusPercent * share;
    }

    /// <summary>
    /// Begin one work action: wear the tool in this villager's hands by a use, and say how many
    /// ticks the action takes (D391, `specs/tools-and-the-smith.md §3.3`).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐ THE ONE PLACE A TOOL WEARS, AND IT IS WHERE EVERY ACTION BEGINS.</b> The ten sites
    /// that used to call <see cref="WorkTicksFor"/> call this: a gather, a fell or a planting, a
    /// split, a cast, a hunt, a tile sown or reaped, a forge. <see cref="WorkTicksFor"/> stays the
    /// pure reader its name says it is; the wear is the one thing this adds.
    /// </para>
    /// <para>
    /// <b>The tool in hand and the action's trade, not the job held.</b> A forager who helps clear
    /// painted ground swings the axe in their hands and wears it — the work in hand is what wears
    /// a tool. A trade whose row says no tool (the marketer, the builder for now) wears nothing.
    /// </para>
    /// <para>
    /// When the last use goes the log says so, and the villager works on at today's number: the
    /// slide back to the baseline is one use at a time and visible on the card (D353, no cliff).
    /// </para>
    /// <para>
    /// <b>⭐ The ticks are read BEFORE the wear (D429).</b> The tool that begins an action is the
    /// tool that quickens it, so the last use speeds its own action and the next one is bare.
    /// </para>
    /// </remarks>
    /// <summary>
    /// ⭐ The extra units of a site's work a builder's tool does this tick (D617, `tools-and-the-smith.md §10.2`) — so the
    /// site takes about <c>1 − bonus</c> of the time, as a tool takes its bonus off any action's ticks: stone's 34 % one
    /// extra unit about every other tick, iron's 50 % one every tick.
    /// </summary>
    /// <remarks>
    /// Derived from the world's tick — <c>⌊(t+1)·b ÷ (100−b)⌋ − ⌊t·b ÷ (100−b)⌋</c> — so nothing new is stored or hashed.
    /// Nothing for a builder with empty hands, or when the builder's row says no tool. The tool wears through
    /// <see cref="BeginWork"/> when the builder sets to work, not here.
    /// </remarks>
    /// <summary>
    /// ⭐ Whether the tool in these hands works for this trade (D617) — the one answer for the ticks, the yield, the wear and
    /// a builder's extra work: a tool in hand, a trade whose row carries one, and, for a trade whose tool waits for the
    /// smithy (the builder, the herdsman), a smithy standing. Before it, a tool kept from another trade is neither worn nor
    /// used at that work — the founders' few stay whole for the trades that feed and warm the village.
    /// </summary>
    public bool ToolWorksFor(Villager villager, JobKind trade)
    {
        ArgumentNullException.ThrowIfNull(villager);
        return villager.ToolUses > 0 && JobsCatalog.UsesTool(trade)
            && (!JobsCatalog.ToolWaitsForTheSmithy(trade) || ASmithyStands());
    }

    /// <summary>
    /// Whether a finished smithy stands — tools can be made (D617). Kept on <see cref="StandingGeneration"/>, which moves
    /// whenever a building appears, finishes or goes: asked on every building tick, so never a walk of the workplaces per
    /// ask (Joe's 2026-09-10 rule). Derived, never hashed.
    /// </summary>
    public bool ASmithyStands()
    {
        if (_smithyCheckedAt != StandingGeneration)
        {
            _smithyCheckedAt = StandingGeneration;
            _aSmithyStands = false;
            for (int i = 0; i < Workplaces.Count && !_aSmithyStands; i++)
            {
                _aSmithyStands = Workplaces[i].Kind == JobKind.Smith && !Workplaces[i].IsSite;
            }
        }

        return _aSmithyStands;
    }

    public int ToolWorkThisTick(Villager villager)
    {
        ArgumentNullException.ThrowIfNull(villager);
        if (!ToolWorksFor(villager, JobKind.Builder))
        {
            return 0;
        }

        long bonus = GoodsCatalog[villager.ToolGood].ToolSpeedBonusPercent;
        if (bonus <= 0 || bonus >= 100)
        {
            return 0;
        }

        long t = (long)Tick;
        return (int)((((t + 1) * bonus) / (100 - bonus)) - ((t * bonus) / (100 - bonus)));
    }

    public int BeginWork(Villager villager, JobKind trade, int baseTicks)
    {
        ArgumentNullException.ThrowIfNull(villager);

        if (WorkActionsBegun.Length < JobsCatalog.Count)
        {
            WorkActionsBegun = new int[JobsCatalog.Count];
        }

        WorkActionsBegun[(int)trade]++;

        int ticks = HummedAlong(trade, WorkTicksFor(villager, trade, baseTicks));

        if (ToolWorksFor(villager, trade))
        {
            villager.ToolUses--;
            if (villager.ToolUses == 0 && Logs(LogLevel.Debug))
            {
                Log(LogLevel.Debug, "behavior", $"{villager.Name}'s tool is worn out — {Clock}.");
            }
        }

        return ticks;
    }

    /// <summary>
    /// What one action brings in for this villager — the village's technique, then the tool in
    /// their hands (D391, `specs/tools-and-the-smith.md §3.4`).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>The sibling of <see cref="YieldWithTechnique"/>, one villager closer.</b> A technique is
    /// the village's and takes no villager; a tool is in one pair of hands. Both are percentages
    /// on today's number, integer and rounded down (D2), so neither invents a unit. Called where
    /// the action completes — the forager's trip, the farm's reaped tile, the forester's fell, the
    /// fisher's cast, the hunter's kill, the woodcutter's split, the smith's forge.
    /// </para>
    /// <para>
    /// <b>⭐ Beside the ticks, not instead of them (D429).</b> D395 moved the tool's bonus to the
    /// ticks (<see cref="WorkTicksFor"/>); measured, ticks alone were worth about half of this,
    /// because a forager's trip is one gather between two walks. Joe kept both.
    /// </para>
    /// <para>
    /// <b>⛔ Nothing here reaches <see cref="VillageEconomy"/>.</b> No tool is today's number to
    /// the unit; a tool is upside above the floor, as a technique is. A null villager — the
    /// harvest brush asking what a tile is worth — gets the technique alone.
    /// </para>
    /// </remarks>
    public int YieldFor(Villager? villager, JobKind trade, int baseAmount) =>
        WithTool(villager, trade, YieldWithTechnique(trade, baseAmount));

    /// <summary>
    /// The tool's share alone, on an amount the technique is already counted in — for the two
    /// sites whose base number folds the technique in before the villager is known
    /// (<see cref="GatherYieldAt"/>, <see cref="CropYield"/>, which the panels quote).
    /// </summary>
    /// <remarks>
    /// So the tool is a percentage of what the action brings in <em>with</em> the village's
    /// technique everywhere — one rule, whichever way a site happens to be written.
    /// </remarks>
    public int WithTool(Villager? villager, JobKind trade, int amount)
    {
        if (amount <= 0 || villager is null || !ToolWorksFor(villager, trade))
        {
            return amount;
        }

        // The held tool's own row (`tools-and-the-smith.md §9.2`) — stone is today's number.
        int bonus = GoodsCatalog[villager.ToolGood].ToolYieldBonusPercent;
        return bonus <= 0 ? amount : amount + (amount * bonus / 100);
    }

    /// <summary>
    /// The uses a tool of this kind starts with when a villager takes it up — its row's, and a quarter more while the
    /// village knows tempering (W5, `skills-for-every-trade.md §4`; <see cref="TechniqueRow.ToolUsesBonusPercent"/>).
    /// </summary>
    /// <remarks>Integer and rounded down (D2); every known technique with the column counts, in id order.</remarks>
    public int ToolUsesWhenTaken(Goods kind)
    {
        int uses = GoodsCatalog[kind].ToolUses;
        int bonus = 0;
        for (int id = 0; id < TechniquesCatalog.Count; id++)
        {
            if (TechniquesCatalog[id] is { ToolUsesBonusPercent: > 0 } row && KnowledgeStates[id] != KnowledgeState.Unknown)
            {
                bonus += row.ToolUsesBonusPercent;
            }
        }

        return bonus <= 0 ? uses : uses + (uses * bonus / 100);
    }

    public int YieldWithTechnique(JobKind trade, int baseAmount)
    {
        if (baseAmount <= 0)
        {
            return baseAmount;
        }

        SkillRow? skill = SkillGrownBy(trade);
        if (skill is null)
        {
            return baseAmount;
        }

        int id = TechniquesCatalog.FromSkill(skill.Id);
        if (id < 0 || KnowledgeStates[id] == KnowledgeState.Unknown)
        {
            return baseAmount;
        }

        int bonus = TechniquesCatalog[id].YieldBonusPercent;

        // Integer only (D2). Rounded down, so a technique never invents a unit out of rounding —
        // the village's gain has to come from the percentage being real.
        return bonus <= 0 ? baseAmount : baseAmount + (baseAmount * bonus / 100);
    }


    /// <summary>How practised this villager is in one skill, in words (§3.2c, D190).</summary>
    /// <remarks>
    /// <para>
    /// <b>A reading of the one integer, computed every time and never stored</b> — see
    /// <see cref="SkillTier"/> for why a stored tier would be two sources of truth for one fact.
    /// </para>
    /// <para>
    /// <b>The bands are halves, which is the plainest thing that could be true:</b> a novice has
    /// done none of it, an apprentice is on the way, a journeyman is past halfway, and a master
    /// has arrived. **<see cref="SkillProgress.Mastered"/> is what makes the top one permanent**
    /// — it is §5.4's record of achievement, so somebody who mastered a trade and moved on is
    /// still a master of it.
    /// </para>
    /// <para>
    /// ⚠️ <b>The speed step falls at about 70% of mastery, inside the journeyman band</b> (D187).
    /// So the tier a player reads and the speed the sim runs at change at different moments, and
    /// that is a consequence of three-tick actions rather than a design.
    /// </para>
    /// </remarks>
    public SkillTier TierOf(Villager villager, SkillRow skill)
    {
        ArgumentNullException.ThrowIfNull(villager);
        ArgumentNullException.ThrowIfNull(skill);

        SkillProgress? progress = villager.FindProgressIn(skill.Id);
        if (progress is null || progress.Work <= 0)
        {
            return SkillTier.Novice;
        }

        if (progress.Mastered)
        {
            return SkillTier.Master;
        }

        int mastery = Config.MasteryWorkFor(skill);
        if (mastery <= 0)
        {
            return SkillTier.Novice;
        }

        return progress.Work * 2 >= mastery ? SkillTier.Journeyman : SkillTier.Apprentice;
    }

    /// <summary>The skill this kind of work grows, or null if no row claims it.</summary>
    /// <remarks>
    /// <b>⚠️ Not assumed to be one-to-one</b> (§4.3). The catalogue happens to be 1:1 today and
    /// **the model must not depend on it**, because a skill two jobs grow — a smith and a
    /// farrier — is obviously coming. The first row that claims the trade wins, in catalogue
    /// order, which is stated so it cannot become an unordered tie (D15).
    /// </remarks>
    public SkillRow? SkillGrownBy(JobKind trade)
    {
        for (int i = 0; i < Config.Skills.Count; i++)
        {
            if (Config.Skills[i].GrownBy == trade)
            {
                return Config.Skills[i];
            }
        }

        return null;
    }
}
