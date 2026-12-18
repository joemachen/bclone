using Kith.Sim.Core;
using Kith.Sim.Logging;
using Kith.Sim.World;

namespace Kith.Sim.Systems;

/// <summary>
/// ⭐ What the hunters left in the woods rots (`store-limits-by-trade.md §4.2`, D1004), and at a season's turn the village log
/// says how many they left that season — once, not per kill. A village with no carcass does nothing here.
/// </summary>
public sealed class CarcassSystem : ISimSystem
{
    public string Name => "carcasses";

    public void Execute(SimWorld world)
    {
        ArgumentNullException.ThrowIfNull(world);

        if (world.Carcasses.Count > 0)
        {
            world.Carcasses.RemoveAll(c => c.RotsAtTick <= world.Tick);
        }

        if (world.CarcassesLeftThisSeason == 0 || world.Tick == 0UL)
        {
            return;
        }

        SimClock current = world.Clock;
        SimClock before = SimClock.FromTick(world.Tick - 1UL, world.Config);
        if (current.Season == before.Season)
        {
            return;
        }

        int left = world.CarcassesLeftThisSeason;
        world.CarcassesLeftThisSeason = 0;
        world.Narrate(
            $"The hunters left {left} {(left == 1 ? "carcass" : "carcasses")} in the woods this {SeasonRules.Named(before.Season).ToLowerInvariant()} "
            + $"— the village had its meat, and wanted the hides. {before.SeasonAndYear()}.",
            LogCategory.Season);
    }
}
