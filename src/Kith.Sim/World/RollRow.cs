namespace Kith.Sim.World;

/// <summary>
/// ⭐ One villager who has held a job at a workplace — the building's roll (`specs/building-history.md §2.2`, D1172).
/// </summary>
/// <remarks>
/// <para>
/// A row is added the first tick the villager is seen in the workplace's <see cref="Workplace.WorkerIds"/>, and
/// <see cref="TicksWorked"/> grows by one each tick they hold the job — counted where the job is held
/// (<c>SimWorld.KeepTheRolls</c>), never rebuilt from a scan (CLAUDE.md's rule). A villager who leaves the job, or dies,
/// keeps the row: the roll is history.
/// </para>
/// <para>
/// ⛔ Saved and hashed — a fact about the village, as the spec says. The index that finds a villager's row is the
/// workplace's own cache, never saved or hashed (D335).
/// </para>
/// </remarks>
public sealed class RollRow
{
    public RollRow(int villagerId, ulong firstTick, ulong ticksWorked = 0)
    {
        VillagerId = villagerId;
        FirstTick = firstTick;
        TicksWorked = ticksWorked;
    }

    /// <summary>Who.</summary>
    public int VillagerId { get; }

    /// <summary>The tick their row began: the first tick they held the job here, or the load of an older save.</summary>
    public ulong FirstTick { get; }

    /// <summary>Every tick they have held the job here, in all their spells at it.</summary>
    public ulong TicksWorked { get; internal set; }
}
