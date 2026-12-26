using Kith.Sim.World;

namespace Kith.Sim.Core;

/// <remarks>The labour plan kept for the screen, and what puts it out of date (D1403, `specs/labour-plan-once.md`).</remarks>
public sealed partial class SimWorld
{
    private KeptLabourPlan? _keptPlan;

    /// <summary>⭐ The labour plan the map and the panels share. ⛔ Never read by the sim: see <see cref="KeptLabourPlan"/>.</summary>
    public KeptLabourPlan KeptPlan => _keptPlan ??= new KeptLabourPlan(this);

    /// <summary>Moves each time the village may have been changed other than by a tick. Never hashed, never saved.</summary>
    internal int ChangesOutsideTheTick { get; private set; }

    /// <summary>
    /// ⛔ <b>Called by every public method through which the player changes the village</b> and that no other counter in
    /// <see cref="KeptLabourPlan"/> already notices, before it changes anything. One that forgets leaves a paused badge wrong until the
    /// next tick; `KeptLabourPlanTests.NoDoorIsForgotten` finds it.
    /// </summary>
    internal void ChangedOutsideTheTick() => ChangesOutsideTheTick++;

    /// <summary>How many labour plans have been made for this village, by anybody. A count for the guards; never hashed, never saved.</summary>
    public int LabourPlansMade { get; internal set; }

    /// <summary>What a forester's hut does with its ground: fell and plant, or plant only (D146).</summary>
    public void SetWorkMode(Workplace workplace, WorkMode mode)
    {
        ArgumentNullException.ThrowIfNull(workplace);
        ChangedOutsideTheTick();
        workplace.Mode = mode;
    }
}
