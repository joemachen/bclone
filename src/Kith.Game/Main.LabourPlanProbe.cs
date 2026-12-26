using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

/// <summary>The probe's <c>labour plan:</c> line (D1403, <c>specs/labour-plan-once.md</c>).</summary>
public partial class Main
{
    /// <summary>
    /// <c>labour plan:</c> — four empty workplaces posed and the game paused: ten frames of every badge and every panel make one plan
    /// between them, where each building used to make its own; and a number changed by hand is in the very next badge.
    /// </summary>
    private string TheLabourPlanIsMadeOnce()
    {
        const int Frames = 10;
        SimWorld world = _loop.World;
        JobKind[] kinds = { JobKind.Fisher, JobKind.Hunter, JobKind.Smith, JobKind.Woodcutter };
        var posed = kinds.Select((kind, i) => new Workplace
        {
            Store = new Stockpile(world.GoodsCatalog.Count),
            Id = 990_021 + i,
            Kind = kind,
            Name = $"Posed {kind}",
            Position = world.StoreBuildings[0].Position,
            Capacity = 2,
        }).ToList();
        var was = kinds.ToDictionary(k => k, k => world.JobLimits.For(k));
        var faults = new List<string>();
        int made, alone, moved = 0;

        void AFrame()
        {
            Refresh();
            foreach (Workplace place in world.Workplaces)
            {
                _map.IdleBadgeOf(world, place);
            }
        }

        string Says(KeptLabourPlan? kept) => string.Join(" | ", posed.Select(p => world.IdleReasonOf(p, kept)?.Note ?? "working"));

        world.Workplaces.AddRange(posed);
        try
        {
            // The number moved with the huts, as a hut raised in the game moves a counter of its own.
            foreach (JobKind kind in kinds)
            {
                world.JobLimits.Set(kind, 2);
            }

            int before = world.LabourPlansMade;
            for (int i = 0; i < Frames; i++)
            {
                AFrame();
            }

            made = world.LabourPlansMade - before;
            before = world.LabourPlansMade;
            Says(null);
            alone = world.LabourPlansMade - before;

            foreach (JobKind kind in kinds)
            {
                string old = Says(world.KeptPlan);
                world.JobLimits.Set(kind, 0);
                string now = Says(world.KeptPlan), fresh = Says(null);
                moved += old == now ? 0 : 1;
                if (now != fresh)
                {
                    faults.Add($"with no {kind} asked for, a badge says '{now}' and a fresh plan '{fresh}'");
                }
            }
        }
        finally
        {
            world.Workplaces.RemoveAll(posed.Contains);
            foreach ((JobKind kind, int? number) in was)
            {
                world.JobLimits.Set(kind, number);
            }
        }

        Refresh();
        if (made != 1)
        {
            faults.Add($"{Frames} paused frames made {made} plans (want 1)");
        }

        if (alone < 2 || moved == 0)
        {
            faults.Add($"the premise: {alone} plans for one asking the old way, {moved} numbers moved a badge");
        }

        return faults.Count == 0
            ? $"[widths] labour plan: ✅ {Frames} paused frames of every badge and panel made {made} plan, where {posed.Count} empty huts alone made {alone} a frame; {moved} of {kinds.Length} numbers put to nought were in the next badge, each as a fresh plan says it"
            : $"[widths] labour plan: ⛔ {string.Join("; ", faults)}";
    }
}
