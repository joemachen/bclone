using Kith.Sim.Config;
using Kith.Sim.Logging;
using Kith.Sim.Systems;

namespace Kith.Sim.Core;

/// <summary>
/// Builds a ready-to-run simulation with the systems in their canonical order.
/// </summary>
/// <remarks>
/// One place defines the tick order, so the view layer, the tests, and any future
/// headless tool all run <em>the same simulation</em>. If system order lived at each
/// call site, two of them would eventually disagree and the difference would show up
/// as a mysterious determinism failure.
/// </remarks>
public static class SimFactory
{
    /// <summary>
    /// The canonical Phase 0 tick order (spec §5). This ordering is part of the
    /// determinism contract — see DESIGN.md §7, decision D5.
    /// </summary>
    public static IReadOnlyList<ISimSystem> CreatePhase0Systems() => new ISimSystem[]
    {
        new ClockSystem(),      // 1. advance the calendar, narrate season/year turns
        new CropSystem(),       // 2. and the ground answers it: autumn ripens, winter rots (D161)
        new PathWearSystem(),   // 2b. and the grass recovers a little where people walked (§2.6, D358)
        new AgeingSystem(),     // 3. age becomes declining vigour and life stage
        new HouseholdSystem(),  // 4. households grow
        new NeedsSystem(),      // 5. hunger rises
        new HearthSystem(),     // 6. homes burn firewood; cold homes chill their people
        new HerdSystem(),       // 6b. the herds graze, eat their hay, grow and starve (D592) — a day at a time
        new RegionSystem(),     // 6c. the neighbours wake with a trading post and step a season at a time (D594)
        new HealthSystem(),     // 6d. and at a season's turn, what each body ate (W6, `health.md`) — before anyone decides
        new LabourSystem(),     // 7. villagers take work themselves
        new BehaviorSystem(),   // 8. decide and act
        new MortalitySystem(),  // 9. old age, starvation, or cold
        new RegrowthSystem(),   // 10. the valley grows back (D125)
        new CarcassSystem(),    // 10b. and what the hunters left for the hides rots (D1004) — nothing, with none
        new SkillSystem(),      // 11. and the people who worked it got better at it (Phase 3)
        new SchoolSystem(),     // 11b. and the pupils at school count their term (D754) — nothing, with no school
        new KnowledgeSystem(),  // 12. and what the village knows is what those people know (Phase 4)
        new CivicSystem(),      // 13. and what the village makes of itself: the founders' hall (D252)
        new ContentmentSystem(), // 14. and, at a season's turn, whether the people are settled there (W2, D798–D800)
    };

    // ⭐ WHY KNOWLEDGE TICKS LAST, AND DIRECTLY AFTER SKILL (Phase 4). The order is part of the
    // determinism contract (D5), so this is a decision rather than a detail.
    //
    // The causal sentence is *somebody worked, so they got better, so the village knows what they
    // know* — and the middle step is `SkillSystem`, which is the only thing that ever sets
    // `Mastered`. Reading the village's knowledge **before** that runs would mean a master's
    // technique arrived a tick late, every time, for ever.
    //
    // ⚠️ AND IT MUST FOLLOW `MortalitySystem` TOO, which it does by a wider margin: the whole
    // system is a scan for living masters, so a technique lost to a death is only lost once the
    // death has happened. Running it earlier would leave the village doing a dead woman's trick
    // for one more tick — invisible, harmless, and exactly the kind of off-by-one that turns up
    // three phases later as *"sometimes the log line is a day out."*

    // ⭐ WHY THE CROPS TURN AT STEP 2 AND NOT AT THE END (D161). The order is part of the
    // determinism contract (D5), so a new system's position is a decision rather than a
    // detail. It goes directly after the calendar because the causal sentence is *the season
    // turned, so the ground changed, so people acted on it* — which means a farmer reaching
    // BehaviorSystem on the first tick of autumn finds the fields already ripe and can reap
    // that same day. Placed after BehaviorSystem it would be a day late every year, and the
    // village would spend the first day of winter reaping a harvest that had already rotted.
    //
    // It is a no-op for every village that has never sown, so adding it moves no golden —
    // which is the property that let it ship before farming did.

    /// <summary>Create a world and loop wired with the Phase 0 systems.</summary>
    public static SimLoop CreatePhase0(SimConfig config, ISimLogger? logger = null, ulong? seedOverride = null)
    {
        SimWorld world = SimWorld.Create(config, logger, seedOverride);
        return new SimLoop(world, CreatePhase0Systems());
    }
}
