using Kith.Sim.Core;
using Kith.Sim.World;
using Godot;

namespace Kith.Game;

/// <summary>
/// ⭐ The carter's ruts on the map (W11, `specs/caravan.md §5.4`, D1107; Joe, playing D1106's save: <i>"there were no cart
/// tracks"</i>): two dark wheel lines along every tile the sim has marked wheeled (<see cref="PathWear.WheeledAt(GridPos)"/>),
/// laid as his wagon reaches each tile and gone when the sim lifts the mark.
/// </summary>
/// <remarks>
/// <para>
/// 🎨 <b>A stand-in, the systems lane's</b>, until the art lane's R2 (two ruts and a grass crown, `caravan-art.md`) paints them.
/// Until D1107 the sim laid the ruts and the view drew nothing for them: the trodden ground under them shows only at the next
/// season's sweep (the trails are cached on <see cref="PathWear.Generation"/>), so a whole visit could pass with no mark at all.
/// </para>
/// <para>
/// Each tile's two lines run along the way the wheeled tiles around it run — the main axis of the wheeled tiles within two
/// (<see cref="RutAt"/>) — through the mean of the wheeled tiles beside it, so a four-connected staircase draws as one straight
/// track, not as steps.
/// </para>
/// <para>
/// ⛔ <b>Nothing here is rebuilt a frame or scanned a tick</b> (CLAUDE.md). The wheeled tiles are collected from the whole map
/// only when the sweep may have lifted some (<see cref="PathWear.Generation"/> moved) or the world is new; between sweeps a
/// tile is marked only by the carter reaching it, so the tiles his road has reached since are added from his route. The mesh is
/// rebuilt only when that collection grows or is re-collected.
/// </para>
/// </remarks>
public partial class VillageMap
{
    /// <summary>The ruts' earth — darker than any worn path, so the wheels read over the trodden ground.</summary>
    private static readonly Color RutStandIn = new(0.27f, 0.20f, 0.13f, 1f);

    /// <summary>How far either wheel line runs from the track's middle, in tiles.</summary>
    internal const float RutGauge = 0.2f;

    /// <summary>Half a wheel line's width, in tiles — in tile space, so the cached mesh holds at every zoom.</summary>
    private const float RutHalfWidth = 0.05f;

    private readonly ArrayMesh _rutsMesh = new();
    private readonly MeshBuilder _rutsBuilder = new();
    private readonly HashSet<GridPos> _ruts = new();
    private PathWear? _rutsOf;
    private int _rutsCollectedAt = -1;
    private List<GridPos>? _rutsRoute;
    private int _rutsRouteRead;
    private bool _rutsDirty;

    /// <summary>How many wheeled tiles the last build drew — the probe's door.</summary>
    internal int RutsDrawn { get; private set; }

    /// <summary>The carter's ruts, over the trails and the roads and under everything that stands.</summary>
    private void DrawTheRuts()
    {
        SimWorld world = _world!;
        PathWear paths = world.Paths;
        CollectTheRuts(world, paths);
        if (_rutsDirty)
        {
            _rutsDirty = false;
            BuildTheRutsMesh(paths);
        }

        if (_rutsMesh.GetSurfaceCount() > 0)
        {
            RenderingServer.CanvasItemAddMesh(GetCanvasItem(), _rutsMesh.GetRid(), TileToScreen());
        }
    }

    /// <summary>Keeps <see cref="_ruts"/> the wheeled tiles: the whole map at a sweep or a new world, else his road since.</summary>
    private void CollectTheRuts(SimWorld world, PathWear paths)
    {
        if (!ReferenceEquals(paths, _rutsOf) || paths.Generation != _rutsCollectedAt)
        {
            _rutsOf = paths;
            _rutsCollectedAt = paths.Generation;
            _ruts.Clear();
            if (paths.WheeledTiles > 0)
            {
                for (int i = 0; i < paths.Tiles.Count; i++)
                {
                    if (paths.WheeledAt(i))
                    {
                        _ruts.Add(paths.PositionOf(i));
                    }
                }
            }

            _rutsDirty = true;
        }

        if (world.Carter is not CarterVisit visit)
        {
            return;
        }

        if (!ReferenceEquals(visit.Route, _rutsRoute))
        {
            _rutsRoute = visit.Route;
            _rutsRouteRead = 0;
        }

        for (int reached = Math.Min(visit.Reached, visit.Route.Count); _rutsRouteRead < reached; _rutsRouteRead++)
        {
            GridPos tile = visit.Route[_rutsRouteRead];
            if (paths.WheeledAt(tile) && _ruts.Add(tile))
            {
                _rutsDirty = true;
            }
        }
    }

    /// <summary>The probe's door: collects the wheeled tiles and builds the mesh now, as the next frame would.</summary>
    internal void CountTheRutsNow()
    {
        _rutsOf = null;
        CollectTheRuts(_world!, _world!.Paths);
        BuildTheRutsMesh(_world.Paths);
        _rutsDirty = false;
    }

    private void BuildTheRutsMesh(PathWear paths)
    {
        _rutsMesh.ClearSurfaces();
        _rutsBuilder.Clear();
        foreach (GridPos tile in _ruts)
        {
            (Vector2 centre, Vector2 along) = RutAt(tile, paths.WheeledAt);
            Vector2 across = new Vector2(-along.Y, along.X) * RutGauge;
            foreach (float side in new[] { -1f, 1f })
            {
                Vector2 middle = centre + (across * side);
                _rutsBuilder.Band(middle - (along * 0.62f), middle + (along * 0.62f), RutHalfWidth, RutStandIn);
            }
        }

        if (_rutsBuilder.VertexCount > 0)
        {
            _rutsBuilder.AddSurfaceTo(_rutsMesh);
        }

        RutsDrawn = _ruts.Count;
    }

    /// <summary>
    /// Where one wheeled tile's stretch of track runs, in the view's tile space: its middle the mean of the wheeled tiles' centres
    /// beside it (itself among them), kept inside its own tile; its way the main axis of the wheeled tiles within two, so a
    /// staircase faces its diagonal. A tile with no wheeled neighbour runs across the map. Pure, so the probe can pose it.
    /// </summary>
    internal static (Vector2 Centre, Vector2 Along) RutAt(GridPos tile, Func<GridPos, bool> wheeled)
    {
        Vector2 sum = Vector2.Zero;
        int near = 0;
        float xx = 0f, xy = 0f, yy = 0f;
        for (int dy = -2; dy <= 2; dy++)
        {
            for (int dx = -2; dx <= 2; dx++)
            {
                if (!wheeled(new GridPos(tile.X + dx, tile.Y + dy)))
                {
                    continue;
                }

                if (Math.Abs(dx) <= 1 && Math.Abs(dy) <= 1)
                {
                    sum += new Vector2(dx, dy);
                    near++;
                }

                xx += dx * dx;
                xy += dx * dy;
                yy += dy * dy;
            }
        }

        Vector2 pull = near > 0 ? sum / near : Vector2.Zero;
        Vector2 centre = new Vector2(tile.X, tile.Y) + new Vector2(Mathf.Clamp(pull.X, -0.45f, 0.45f), Mathf.Clamp(pull.Y, -0.45f, 0.45f));
        float angle = xx + yy > 0f ? 0.5f * Mathf.Atan2(2f * xy, xx - yy) : 0f;
        return (centre, new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)));
    }
}
