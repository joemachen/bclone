using Kith.Sim.Core;
using Kith.Sim.World;
using Godot;

namespace Kith.Game;

/// <summary>
/// ⭐ W9, PAVING (`specs/paving.md §5`): the paving brush — drag along a worn path to stake out gravel or cobbles, right-drag to
/// pull the stakes up — and <i>Take up road</i>; and the stand-in picture of what is staked and what is laid, until the art
/// lane paints it (`specs/paving-art.md`, A334–A338).
/// </summary>
public partial class VillageMap
{
    /// <summary>Which road the paving brush stakes out, or null when that is not the tool.</summary>
    private BuildingKind? _road;

    /// <summary>Whether the brush in hand takes roads up (S7).</summary>
    private bool _takingUp;

    /// <summary>Which road the brush is staking, for the bar to light its button.</summary>
    public BuildingKind? PendingRoad => _road;

    /// <summary>Start or stop staking out a road along the worn paths (W9).</summary>
    public void BeginPaving(BuildingKind road, int direction) =>
        SetTool(direction < 0 ? MapTool.Unpaving : MapTool.Paving, road: road, brush: direction);

    /// <summary>Pick up the brush that takes a laid road up again (W9, S7).</summary>
    public void BeginTakingUpRoad() => SetTool(MapTool.TakingUpRoad, brush: 1);

    /// <summary>The road's own words for the brush in hand — tested before the residential arms, which claim any brush.</summary>
    private string? ThePavingSentence()
    {
        if (_takingUp)
        {
            return _brush < 0
                ? $"Drag to pull up stakes not yet laid{TheBrushKeys(erasing: true)}"
                : $"Drag over a road to take it up — some of its stone comes back to store{TheBrushKeys(erasing: false)}";
        }

        if (_road is BuildingKind road)
        {
            string what = road == BuildingKind.CobbledRoad ? "cobbles" : "gravel";
            return _brush < 0
                ? $"Drag to pull the stakes up{TheBrushKeys(erasing: true)}"
                : $"Drag along a worn path to stake out {what} for the builders to lay{TheBrushKeys(erasing: false)}";
        }

        return null;
    }

    /// <summary>
    /// One stroke of the paving brush or of <i>Take up road</i> over the tiles under it — each tile once, however many of its
    /// quarters the brush covers; one sentence for the stroke (D42's shape).
    /// </summary>
    private void PaveAround(SubTile centre, int direction)
    {
        SimWorld world = _world!;
        var done = new HashSet<GridPos>();
        string? refused = null;
        int lifted = 0;
        foreach (SubTile at in UnderTheBrush(centre))
        {
            GridPos tile = at.Tile;
            if (!done.Add(tile))
            {
                continue;
            }

            if (direction < 0)
            {
                world.ErasePaving(tile);
                continue;
            }

            if (_takingUp)
            {
                if (world.Paths.PavedAt(tile) != 0 && world.LiftPaving(tile).Allowed)
                {
                    lifted++;
                }

                continue;
            }

            PlacementVerdict staked = world.PaintPaving(tile, _road!.Value);
            if (!staked.Allowed)
            {
                refused = staked.Reason;
            }
        }

        if (lifted > 0)
        {
            PlacementMessageChanged?.Invoke(lifted == 1 ? "1 tile of road taken up." : $"{lifted} tiles of road taken up.");
        }
        else if (refused is not null)
        {
            PlacementMessageChanged?.Invoke(refused);
        }
    }

    /// <summary>What the paving brush would do to this tile, for the brush's preview — the sim's own verdict.</summary>
    private PlacementVerdict ThePavingVerdictOn(GridPos tile) =>
        _takingUp
            ? (_world!.Paths.PavedAt(tile) != 0 ? PlacementVerdict.Fine : PlacementVerdict.No("No road is laid there."))
            : _world!.CanPaintPaving(tile, _road!.Value);

    // ---------------------------------------------------------------
    //  The flat map's roads (the watercolour tick off)
    // ---------------------------------------------------------------

    /// <summary>
    /// The flat map's road, with the watercolour tick off: flat stone and pegged string, as W9 first drew it. With the tick on
    /// the roads are painted into the ground instead (A391, <c>VillageMap.PaintedRoads.cs</c>).
    /// </summary>
    private static readonly Color GravelStandIn = new(0.66f, 0.61f, 0.52f, 0.92f);

    private static readonly Color CobbleStandIn = new(0.52f, 0.53f, 0.56f, 0.95f);

    private static readonly Color SettStandIn = new(0.40f, 0.41f, 0.44f, 0.95f);

    private static readonly Color StakeStandIn = new(0.86f, 0.70f, 0.38f, 0.95f);

    private readonly ArrayMesh _pavingMesh = new();
    private readonly MeshBuilder _pavingBuilder = new();
    private PathWear? _pavingOf;
    private (int Laid, int Staked) _pavingCollectedAt = (-1, -1);

    /// <summary>Tiles the last build drew laid and staked — for the probe's <c>paving brush:</c> line.</summary>
    internal (int Laid, int Staked) PavingDrawn { get; private set; }

    /// <summary>
    /// The roads and the stakes as one mesh, <b>built when either changes, never a frame</b> (D366's rule): the wear's own
    /// generation moves when a tile is laid, the stakes' when one is put down or taken up.
    /// </summary>
    private void DrawPaving()
    {
        // ⭐ With the watercolour on, the roads are painted into the ground with the paths they were laid on (A391).
        if (PathsArePainted)
        {
            HandThePavingOver();
            return;
        }

        PathWear paths = _world!.Paths;
        if (!ReferenceEquals(paths, _pavingOf) || paths.Generation != _pavingCollectedAt.Laid
            || paths.StakesGeneration != _pavingCollectedAt.Staked)
        {
            _pavingOf = paths;
            _pavingCollectedAt = (paths.Generation, paths.StakesGeneration);
            BuildThePavingMesh(paths);
        }

        if (_pavingMesh.GetSurfaceCount() > 0)
        {
            RenderingServer.CanvasItemAddMesh(GetCanvasItem(), _pavingMesh.GetRid(), TileToScreen());
        }
    }

    private void BuildThePavingMesh(PathWear paths)
    {
        _pavingMesh.ClearSurfaces();
        _pavingBuilder.Clear();
        int laid = 0, staked = 0;
        if (paths.PavedTiles > 0 || paths.StakedTiles > 0)
        {
            for (int i = 0; i < paths.Tiles.Count; i++)
            {
                byte grade = paths.PavedGradeAt(i);
                GridPos tile = paths.PositionOf(i);
                var c = new Vector2(tile.X, tile.Y);
                if (grade != 0)
                {
                    laid++;
                    _pavingBuilder.Band(c - new Vector2(0.49f, 0f), c + new Vector2(0.49f, 0f), 0.49f,
                        grade == PathWear.Cobble ? CobbleStandIn : GravelStandIn);
                    if (grade == PathWear.Cobble)
                    {
                        for (int s = 0; s < 4; s++)
                        {
                            _pavingBuilder.Disc(c + new Vector2(s % 2 == 0 ? -0.22f : 0.22f, s < 2 ? -0.22f : 0.22f), 0.13f, SettStandIn);
                        }
                    }
                }

                if (paths.StakedAt(tile) != 0)
                {
                    staked++;
                    Vector2[] corners =
                    {
                        c + new Vector2(-0.4f, -0.4f), c + new Vector2(0.4f, -0.4f), c + new Vector2(0.4f, 0.4f), c + new Vector2(-0.4f, 0.4f),
                    };
                    for (int k = 0; k < 4; k++)
                    {
                        _pavingBuilder.Band(corners[k], corners[(k + 1) % 4], 0.025f, StakeStandIn);
                        _pavingBuilder.Disc(corners[k], 0.07f, StakeStandIn);
                    }
                }
            }
        }

        if (_pavingBuilder.VertexCount > 0)
        {
            _pavingBuilder.AddSurfaceTo(_pavingMesh);
        }

        PavingDrawn = (laid, staked);
    }

    /// <summary>
    /// ⭐ The probe's <c>paving brush:</c> half on the map (W9): a cobbled tile and a staked one posed beside each other are drawn — the
    /// mesh rebuilt because the wear's and the stakes' generations moved, not a frame — and taken away again, the count back.
    /// </summary>
    internal List<string> ARoadIsDrawn()
    {
        var faults = new List<string>();
        SimWorld world = _world!;
        PathWear paths = world.Paths;
        GridPos? found = null;
        for (int i = 0; i < world.Map.Tiles.Count && found is null; i++)
        {
            GridPos t = world.Zones.PositionOf(i);
            var n = new GridPos(t.X + 1, t.Y);
            if (world.Map.Tiles[i] == Terrain.Grass && world.Map.Contains(n) && world.Map.TerrainAt(n) == Terrain.Grass
                && paths.PavedAt(t) == 0 && paths.StakedAt(t) == 0 && paths.PavedAt(n) == 0 && paths.StakedAt(n) == 0)
            {
                found = t;
            }
        }

        if (found is not GridPos tile)
        {
            faults.Add("no two grass tiles to pose a road on");
            return faults;
        }

        var beside = new GridPos(tile.X + 1, tile.Y);
        BuildThePavingMesh(paths);
        (int Laid, int Staked) before = PavingDrawn;
        int generation = paths.Generation, stakes = paths.StakesGeneration;

        paths.Pave(tile, PathWear.Cobble);
        paths.Stake(beside, PathWear.Gravel);
        if (paths.Generation == generation || paths.StakesGeneration == stakes)
        {
            faults.Add("laying or staking moved no generation, so the picture would never be rebuilt");
        }

        BuildThePavingMesh(paths);
        if (PavingDrawn != (before.Laid + 1, before.Staked + 1))
        {
            faults.Add($"posed one cobbled tile and one stake, drew {PavingDrawn} from {before}");
        }

        paths.Unstake(beside);
        paths.Unpave(tile);
        paths.HandPavingToTheRoutes();
        BuildThePavingMesh(paths);
        if (PavingDrawn != before)
        {
            faults.Add($"taken away again, still drew {PavingDrawn}");
        }

        _pavingCollectedAt = (-1, -1);
        return faults;
    }
}
