using Godot;
using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

/// <summary>
/// ⭐ The probe's <c>tools:</c> line (A622, <c>varied-work.md §2</c>'s rule made whole; Joe: <i>"villagers should only have their tools out when
/// walking to/from/current working a specific job"</i>): whose tool is in the hand, and when — every trade at nobody's work, harvest ground's
/// axe and pick, both ways of the walk, and a real founder asked as the map asks them.
/// </summary>
public partial class VillageMap
{
    private string TheToolsHold()
    {
        try
        {
            var faults = new List<string>();
            Vector2 on = new(1f, 0.2f), standing = Vector2.Zero;
            FigureKey K(JobKind? trade, VillagerState state, Vector2 heading, HarvestTool harvest = HarvestTool.None, bool fromWork = false,
                LifeStage stage = LifeStage.Adult, bool cart = false, Goods? good = null) =>
                PersonKeyOf(7, stage, trade, state, heading, good, false, cart, harvest: harvest, fromWork: fromWork);

            // ---- nobody's work: no trade's tool, whoever does it, walking or standing ----
            JobKind?[] trades = System.Enum.GetValues<JobKind>().Select(t => (JobKind?)t).Append(null).ToArray();
            int asked = 0;
            foreach (VillagerState state in new[] { VillagerState.Clearing, VillagerState.TidyingGround, VillagerState.ClearingAStore, VillagerState.ClearingABuffer, VillagerState.DrawingWater })
            {
                foreach (JobKind? trade in trades)
                {
                    asked++;
                    if (K(trade, state, on).ToolOut || K(trade, state, standing).ToolOut)
                    {
                        faults.Add($"a {trade?.ToString() ?? "labourer"} {state} on ground that asks for none has a tool out");
                    }
                }
            }

            // ---- harvest ground: what each terrain asks for, and that in every trade's hand — Joe's fisher sent for iron first ----
            (Terrain Ground, HarvestTool Wants)[] grounds =
            {
                (Terrain.Forest, HarvestTool.Axe), (Terrain.Sapling, HarvestTool.Axe), (Terrain.Rock, HarvestTool.Pick), (Terrain.IronDeposit, HarvestTool.Pick),
                (Terrain.Grass, HarvestTool.None), (Terrain.Water, HarvestTool.None),
            };
            foreach ((Terrain ground, HarvestTool wants) in grounds)
            {
                if (HarvestToolOf(ground) != wants)
                {
                    faults.Add($"{ground} asks for {HarvestToolOf(ground)} (want {wants})");
                }
            }

            foreach (JobKind? trade in trades)
            {
                foreach ((HarvestTool tool, JobKind swungAs) in new[] { (HarvestTool.Axe, JobKind.Woodcutter), (HarvestTool.Pick, JobKind.Quarrier) })
                {
                    FigureKey going = K(trade, VillagerState.Clearing, on, tool), at = K(trade, VillagerState.Clearing, standing, tool);
                    if (going.Hold != FigureHold.Tool || at.Hold != FigureHold.Tool || going.Harvest != tool || at.Harvest != tool || PersonPainter.ToolTradeOf(at) != swungAs)
                    {
                        faults.Add($"a {trade?.ToString() ?? "labourer"} harvesting holds {at.Hold}, {at.Harvest}, swung as a {PersonPainter.ToolTradeOf(at)} (want the {tool})");
                    }
                }
            }

            // ---- the way back: the tool of the work just left, but not from anywhere else, on a cart, or standing about ----
            FigureKey rod = K(JobKind.Fisher, VillagerState.TravelingHome, on, fromWork: true), ironBack = K(JobKind.Fisher, VillagerState.HaulingToStore, on, HarvestTool.Pick, true);
            if (rod.Hold != FigureHold.Tool || rod.Harvest != HarvestTool.None || ironBack.Hold != FigureHold.Tool || ironBack.Harvest != HarvestTool.Pick)
            {
                faults.Add($"a fisher coming back holds {rod.Hold} and {rod.Harvest} from the water, {ironBack.Hold} and {ironBack.Harvest} from the iron (want the rod, then the pick)");
            }

            if (K(JobKind.Fisher, VillagerState.TravelingHome, on).ToolOut || K(JobKind.Fisher, VillagerState.TravelingHome, standing, fromWork: true).ToolOut
                || K(JobKind.Fisher, VillagerState.TravelingHome, on, fromWork: true, cart: true).ToolOut || K(JobKind.Fisher, VillagerState.TravelingHome, on, HarvestTool.Pick, true, good: Goods.Stone).ToolOut
                || K(JobKind.Fisher, VillagerState.FetchingFromStore, on, fromWork: true).ToolOut)
            {
                faults.Add("a fisher going home from no work, standing, pushing a cart, with stone in the arms or fetching from a store has a tool out");
            }

            if (K(null, VillagerState.Clearing, standing, HarvestTool.Axe, stage: LifeStage.Child).ToolOut || K(null, VillagerState.Clearing, standing, HarvestTool.Axe, stage: LifeStage.Elder).Harvest != HarvestTool.None)
            {
                faults.Add("a child, or an elder with their stick, has the axe");
            }

            // ---- what is remembered of the work, state to state ----
            LastWork iron = new(JobKind.Fisher, HarvestTool.Pick), water = new(JobKind.Fisher, HarvestTool.None);
            LastWork? Then(LastWork? was, VillagerState state, HarvestTool ground = HarvestTool.None) => WorkNoted(was, JobKind.Fisher, state, ground);
            (string What, LastWork? Is, LastWork? Want)[] notes =
            {
                ("at the iron", Then(null, VillagerState.Clearing, HarvestTool.Pick), iron), ("the iron dug out", Then(iron, VillagerState.Clearing), iron),
                ("hauling it", Then(iron, VillagerState.HaulingToStore), iron), ("a moment between", Then(iron, VillagerState.Idle), iron),
                ("going home", Then(iron, VillagerState.TravelingHome), iron), ("home", Then(iron, VillagerState.Resting), null),
                ("fishing after", Then(iron, VillagerState.Fishing), water), ("at the well after", Then(water, VillagerState.DrawingWater), null),
                ("tidying after", Then(water, VillagerState.TidyingGround), null),
            };
            foreach ((string what, LastWork? held, LastWork? want) in notes)
            {
                if (held != want)
                {
                    faults.Add($"the work remembered {what} is {held?.ToString() ?? "none"} (want {want?.ToString() ?? "none"})");
                }
            }

            // ---- painted: the fisher with the pick is not the fisher with the rod, nor empty-handed, nor with the axe ----
            byte[][] painted = new[] { K(JobKind.Fisher, VillagerState.Fishing, standing), K(JobKind.Fisher, VillagerState.Clearing, standing, HarvestTool.Pick),
                K(JobKind.Fisher, VillagerState.Clearing, standing, HarvestTool.Axe), K(JobKind.Fisher, VillagerState.Clearing, standing) }.Select(k => PersonPainter.Paint(k).Rgba).ToArray();
            for (int i = 0; i < painted.Length; i++)
            {
                for (int j = i + 1; j < painted.Length; j++)
                {
                    if (painted[i].AsSpan().SequenceEqual(painted[j]))
                    {
                        faults.Add($"a fisher's paintings {i} and {j} of the rod, the pick, the axe and empty hands are the same picture");
                    }
                }
            }

            // ---- ⭐ and a real founder, as the map asks: sent to a tree and to stone, then home from it; put back at once ----
            string real = "no founder to ask";
            if (_world is { } world && world.Villagers.FirstOrDefault(v => v.Alive && v.LifeStage == LifeStage.Adult) is { } founder)
            {
                (VillagerState state, int x, int y) = (founder.State, founder.ErrandX, founder.ErrandY);
                LastWork? noted = _lastWork.TryGetValue(founder.Id, out LastWork held) ? held : null;
                try
                {
                    int found = 0;
                    foreach ((Terrain ground, HarvestTool wants) in new[] { (Terrain.Forest, HarvestTool.Axe), (Terrain.Rock, HarvestTool.Pick), (Terrain.IronDeposit, HarvestTool.Pick) })
                    {
                        if (FirstTileOf(world, ground) is not { } tile)
                        {
                            continue;
                        }

                        found++;
                        (founder.State, founder.ErrandX, founder.ErrandY) = (VillagerState.Clearing, tile.X, tile.Y);
                        FigureKey there = PersonKeyOf(founder, world, standing);
                        NoteTheWork(world);
                        (founder.State, founder.ErrandX, founder.ErrandY) = (VillagerState.TravelingHome, 0, 0);
                        NoteTheWork(world);
                        FigureKey back = PersonKeyOf(founder, world, on);
                        founder.State = VillagerState.Resting;
                        NoteTheWork(world);
                        founder.State = VillagerState.TravelingHome;
                        FigureKey later = PersonKeyOf(founder, world, on);
                        if (there.Harvest != wants || back.Harvest != wants || later.ToolOut)
                        {
                            faults.Add($"founder {founder.Id} sent to {ground} at {tile} holds {there.Harvest} there and {back.Harvest} coming back, and a tool the next time home {later.ToolOut} (want {wants}, {wants}, none)");
                        }
                    }

                    real = $"founder {founder.Id} asked at {found} grounds";
                    if (found == 0)
                    {
                        faults.Add("no tree, stone or iron in the valley to send a founder to");
                    }
                }
                finally
                {
                    (founder.State, founder.ErrandX, founder.ErrandY) = (state, x, y);
                    if (noted is { } was)
                    {
                        _lastWork[founder.Id] = was;
                    }
                    else
                    {
                        _lastWork.Remove(founder.Id);
                    }
                }
            }
            else
            {
                faults.Add(real);
            }

            return faults.Count == 0
                ? $"[widths] tools: ✅ no trade's tool at {asked} trades' turns of nobody's work; the axe for a tree and the pick for stone and iron, whoever goes; the tool of the work just left on the way back, never on a cart, with stone in the arms or home; the rod, the pick, the axe and empty hands four paintings; {real}, there, back and later"
                : $"[widths] tools: ⛔ {string.Join("; ", faults)}";
        }
        catch (System.Exception e)
        {
            return $"[widths] tools: ⛔ threw {e.GetType().Name}: {e.Message}";
        }
    }

    /// <summary>The valley's first tile of this ground, row by row — the probe's.</summary>
    private static GridPos? FirstTileOf(SimWorld world, Terrain ground)
    {
        for (int y = world.Map.MinY; y < world.Map.MinY + world.Map.Height; y++)
        {
            for (int x = world.Map.MinX; x < world.Map.MinX + world.Map.Width; x++)
            {
                if (world.Map.TerrainAt(new GridPos(x, y)) == ground)
                {
                    return new GridPos(x, y);
                }
            }
        }

        return null;
    }
}
