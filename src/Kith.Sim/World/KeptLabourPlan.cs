using Kith.Sim.Core;

namespace Kith.Sim.World;

/// <summary>
/// ⭐ The village's labour plan, made once and handed back until something it reads may have changed (D1403,
/// `specs/labour-plan-once.md`) — <b>for the screen's questions only</b>.
/// </summary>
/// <remarks>
/// <para>
/// A building with nobody in it is badged only if the village wants hands there, and the map asks that of every building every
/// frame. Each asking made a whole plan: 23 a frame in a village of 207 (D1400).
/// </para>
/// <para>
/// <b>What the plan reads changes in two ways only,</b> so those are what is watched: a tick, and the player's hand between two
/// ticks, which comes in through a public method that calls <see cref="SimWorld.ChangedOutsideTheTick"/> or moves a counter of its own.
/// </para>
/// <para>
/// ⛔ <b>The sim never reads this.</b> <c>LabourAllocator</c> and <c>LabourSystem</c> ask part-way through a tick, while people are
/// being moved; a kept plan would be wrong there, and whether there was one would turn on whether anybody was looking. Never hashed,
/// never saved. `KeptLabourPlanTests` holds all of it.
/// </para>
/// </remarks>
public sealed class KeptLabourPlan
{
    private readonly SimWorld _world;
    private Stamp? _madeAt;
    private LabourQuota _plan;

    internal KeptLabourPlan(SimWorld world) => _world = world;

    /// <summary>Everything that moves when something the plan reads may have changed.</summary>
    private readonly record struct Stamp(ulong Tick, int ByHand, int Numbers, int Limits, int Painted, int Ground);

    /// <summary>The plan as it stands now.</summary>
    public LabourQuota Now()
    {
        var now = new Stamp(
            _world.Tick, _world.ChangesOutsideTheTick, _world.JobLimits.Edits, _world.StockLimits.Edits, _world.Zones.Edits, _world.TerrainGeneration);
        if (_madeAt != now)
        {
            _plan = LabourQuota.For(_world);
            _madeAt = now;
        }

        return _plan;
    }

    /// <summary>The kept plan where one was handed over, otherwise a fresh one: what a question both sides ask reads.</summary>
    internal static LabourQuota OrFresh(KeptLabourPlan? kept, SimWorld world) => kept?.Now() ?? LabourQuota.For(world);
}
