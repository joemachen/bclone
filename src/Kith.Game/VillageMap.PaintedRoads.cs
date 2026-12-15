using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.World;
using Godot;

namespace Kith.Game;

/// <summary>
/// ⭐ THE PAINTED ROADS (A391, <c>specs/paving-art.md</c>, Joe: <i>"All as recommended"</i>, A337): W9's gravel and cobbles
/// painted into the ground by the valley's shader, over the worn paths they were laid on and at the width those paths wore
/// to — a fine pale grit; cobbles to the edge, snow in their joints in winter; a clean join where one grade meets the next;
/// a stretch being paved staked out with string and pegs and a heap of its stone beside its site; an unused road ageing,
/// never gone.
/// </summary>
/// <remarks>
/// View only. The sim's road layers (<c>paving.md §4.1</c>) are read, never written; the field is never hashed or saved
/// (D335). <b>Baked when the wear's or the stakes' generation moves, never a frame</b> (CLAUDE.md): laying or lifting a tile
/// and the season's decay move the one, staking the other. The heaps are asked once a tick — stone is delivered and laid on
/// ticks, not frames — and handed over only when they change. With the tick off, the flat map's roads as before
/// (<c>VillageMap.Paving.cs</c>).
/// </remarks>
public partial class VillageMap
{
    /// <summary>The most heaps the shader draws at once — a heap each for the stretches being laid; more than this is never seen at one time.</summary>
    internal const int MostRoadHeaps = 16;

    private ImageTexture? _roadsTexture;
    private ImageTexture? _roadsTextureFrom;
    private byte[]? _roadsShown;
    private byte[]? _roadsWas;
    private PathWear? _roadsOf;
    private ShaderMaterial? _roadsMaterial;
    private (int Laid, int Staked) _roadsBakedAt = (-1, -1);
    private double _roadsFadeStart = double.NegativeInfinity;
    private float _roadsFadeHanded = 1f;
    private ulong _roadHeapsAt = ulong.MaxValue;
    private Vector4[] _roadHeapsShown = System.Array.Empty<Vector4>();

    /// <summary>How many times the road field was baked, and how many fades began — for the probe's <c>paving:</c> line.</summary>
    internal int RoadBakes { get; private set; }

    internal int RoadFades { get; private set; }

    /// <summary>
    /// The roads to the shader: the field <b>only when a generation moved</b> (or the layer is new), the fade's clock while it
    /// runs, the heaps once a tick.
    /// </summary>
    private void HandThePavingOver() => HandThePavingOver(_world is null ? 0.0 : _world.Tick + _alpha);

    /// <summary>The same at a game time — the probe's own clock.</summary>
    private void HandThePavingOver(double now)
    {
        if (_watercolourMaterial is not ShaderMaterial material || _world is not SimWorld world)
        {
            return;
        }

        PathWear paths = world.Paths;
        bool sameLayer = ReferenceEquals(material, _roadsMaterial);
        if (!sameLayer || !ReferenceEquals(paths, _roadsOf) || paths.Generation != _roadsBakedAt.Laid
            || paths.StakesGeneration != _roadsBakedAt.Staked)
        {
            bool sameWorld = sameLayer && ReferenceEquals(paths, _roadsOf) && _roadsShown is not null;
            _roadsMaterial = material;
            _roadsOf = paths;
            _roadsBakedAt = (paths.Generation, paths.StakesGeneration);
            SimConfig config = world.Config;
            TakeTheRoadField(material, RoadField(paths, config.MapWidth, config.MapHeight, config.PathWornAt), sameWorld, now);
            RoadBakes++;
            _roadHeapsAt = ulong.MaxValue;
        }
        else if (_roadsFadeHanded < 1f)
        {
            HandTheRoadFadeOver(material, now);
        }

        if (world.Tick != _roadHeapsAt)
        {
            _roadHeapsAt = world.Tick;
            Vector4[] heaps = RoadHeapsOf(world);
            if (!heaps.AsSpan().SequenceEqual(_roadHeapsShown))
            {
                _roadHeapsShown = heaps;
                var padded = new Vector4[MostRoadHeaps];
                heaps.CopyTo(padded, 0);
                material.SetShaderParameter("pave_heaps", padded);
                material.SetShaderParameter("pave_heap_count", heaps.Length);
            }
        }
    }

    /// <summary>
    /// ⭐ The road field: a texel a tile, RGBA — R gravel laid, G cobble laid, B staked (any grade, taken by a site or not), A how
    /// far the road has aged. Pure: the same layers, the same bytes.
    /// </summary>
    /// <remarks>
    /// ⭐ <b>The age is the wear under the stone</b> (S6, <c>paving.md §10</c>): it goes on counting and fading beneath a laid
    /// tile, so a road the village still walks stays clean, and one whose wear has fallen below a worn path's
    /// (<c>path_worn_at</c>) ages as it falls to nothing — about two years from a trail's worth of walking to none at the
    /// season's decay; walked again, it comes back clean. Read off the layers, no new state (call 6 A, A336). Each laid tile's
    /// age is spread to the bare tiles round it, so the texture's blend does not halve it where a road ends.
    /// </remarks>
    internal static byte[] RoadField(PathWear paths, int width, int height, int wornAt)
    {
        var field = new byte[width * height * 4];
        if (paths.PavedTiles == 0 && paths.StakedTiles == 0)
        {
            return field;
        }

        IReadOnlyList<ushort> wear = paths.Tiles;
        int count = Math.Min(wear.Count, width * height);
        for (int i = 0; i < count; i++)
        {
            byte grade = paths.PavedGradeAt(i);
            int o = i * 4;
            if (grade == PathWear.Gravel)
            {
                field[o] = 255;
            }
            else if (grade == PathWear.Cobble)
            {
                field[o + 1] = 255;
            }

            if (paths.StakedGradeAt(i) != 0)
            {
                field[o + 2] = 255;
            }

            if (grade != 0)
            {
                field[o + 3] = RoadAge(wear[i], wornAt);
            }
        }

        // The age to the bare tiles round a road: the most of any laid neighbour's.
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int i = (y * width) + x;
                if (i >= count || paths.PavedGradeAt(i) != 0)
                {
                    continue;
                }

                byte most = 0;
                for (int dy = -1; dy <= 1; dy++)
                {
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int nx = x + dx, ny = y + dy, n = (ny * width) + nx;
                        if (nx >= 0 && ny >= 0 && nx < width && ny < height && n < count && paths.PavedGradeAt(n) != 0)
                        {
                            most = Math.Max(most, field[(n * 4) + 3]);
                        }
                    }
                }

                field[(i * 4) + 3] = most;
            }
        }

        return field;
    }

    /// <summary>A laid tile's age from the wear under it: 0 at a worn path's wear or more, 255 at none.</summary>
    internal static byte RoadAge(int wear, int wornAt) =>
        (byte)Math.Clamp(255 - (wear * 255 / Math.Max(wornAt, 1)), 0, 255);

    /// <summary>
    /// ⭐ The heaps (S3, call 4 A): each stretch being laid has its stone beside its site — what was delivered less what the
    /// laid tiles took — heaped on the side of its middle tile away from the road, cobble stones or a cone of grit, its size
    /// by the stone. ⛔ Nothing is drawn that the sim does not hold (<c>building-yards.md §2</c>): no stone, no heap.
    /// </summary>
    internal static Vector4[] RoadHeapsOf(SimWorld world)
    {
        var heaps = new List<Vector4>();
        SimConfig config = world.Config;
        foreach (Workplace workplace in world.Workplaces)
        {
            if (workplace.Construction is not { PavesTiles: { Count: > 0 } tiles } site)
            {
                continue;
            }

            int left = RoadHeapLeft(site);
            if (left <= 0)
            {
                continue;
            }

            GridPos at = workplace.Position.ToTile();
            Vector2 side = RoadHeapSide(world, at);
            float radius = RoadHeapRadius(left);
            heaps.Add(new Vector4(at.X - config.MapMinX + 0.5f + side.X, at.Y - config.MapMinY + 0.5f + side.Y, radius,
                site.Kind == BuildingKind.CobbledRoad ? 0f : 1f));
            if (heaps.Count == MostRoadHeaps)
            {
                break;
            }
        }

        return heaps.ToArray();
    }

    /// <summary>A stretch's stone still in its heap: what was delivered less the laid tiles' share of the whole.</summary>
    internal static int RoadHeapLeft(ConstructionSite site) =>
        site.PavesTiles is { Count: > 0 } tiles ? site.TotalDelivered - (site.Recipe.TotalMaterials * site.TilesWorked / tiles.Count) : 0;

    /// <summary>A heap's radius in tiles by its stone: a fifth of a tile for a couple, two fifths at most.</summary>
    internal static float RoadHeapRadius(int stone) => Math.Min(0.4f, 0.12f + (0.05f * MathF.Sqrt(stone)));

    private static readonly (int X, int Y)[] HeapSides = { (1, 0), (0, 1), (-1, 0), (0, -1), (1, 1), (-1, 1), (-1, -1), (1, -1) };

    /// <summary>
    /// Which way off the site's tile its heap lies: toward the neighbour on land with no road, no stake and the least wear —
    /// off the path, where the stakes and the stone being laid still show. The first such in a fixed order; none, on the tile.
    /// </summary>
    internal static Vector2 RoadHeapSide(SimWorld world, GridPos at)
    {
        PathWear paths = world.Paths;
        (int X, int Y)? best = null;
        int least = int.MaxValue;
        foreach ((int dx, int dy) in HeapSides)
        {
            var n = new GridPos(at.X + dx, at.Y + dy);
            if (!world.Map.Contains(n) || world.Map.TerrainAt(n) == Terrain.Water || paths.PavedAt(n) != 0 || paths.StakedAt(n) != 0)
            {
                continue;
            }

            int wear = paths.At(n);
            if (wear < least)
            {
                least = wear;
                best = (dx, dy);
            }
        }

        return best is (int X, int Y) d ? new Vector2(d.X, d.Y).Normalized() * 0.62f : Vector2.Zero;
    }

    /// <summary>A new road field to the layer: snapped to (a new world or layer), faded to, or — the same bytes — nothing uploaded.</summary>
    private void TakeTheRoadField(ShaderMaterial material, byte[] field, bool sameWorld, double now)
    {
        SimConfig config = _world!.Config;
        int w = config.MapWidth, h = config.MapHeight;
        if (sameWorld && field.AsSpan().SequenceEqual(_roadsShown))
        {
            field = _roadsShown!;
        }
        else if (sameWorld)
        {
            // ⭐ Each tile turning to stone as it is laid (call 4 A) fades in at the buildings' pace (A388): the texture that
            // showed the old field is faded from; mid-fade, what was on screen is baked into it once.
            float t = RoadFadeAt(now);
            byte[] was = t >= 1f || _roadsWas is null ? _roadsShown! : LerpPathField(_roadsWas, _roadsShown!, t);
            (_roadsTexture, _roadsTextureFrom) = (_roadsTextureFrom, _roadsTexture);
            if (!ReferenceEquals(was, _roadsShown) || _roadsTextureFrom is null)
            {
                Upload(ref _roadsTextureFrom, was);
            }

            _roadsWas = was;
            _roadsFadeStart = now;
            RoadFades++;
        }
        else
        {
            _roadsWas = null;
            _roadsFadeStart = double.NegativeInfinity;
        }

        if (!ReferenceEquals(field, _roadsShown) || _roadsTexture is null)
        {
            _roadsShown = field;
            Upload(ref _roadsTexture, field);
        }

        void Upload(ref ImageTexture? texture, byte[] bytes)
        {
            using Image image = Image.CreateFromData(w, h, false, Image.Format.Rgba8, bytes); // ⛔ `using` (A45)
            if (texture is null || texture.GetWidth() != w || texture.GetHeight() != h)
            {
                texture = ImageTexture.CreateFromImage(image);
            }
            else
            {
                texture.Update(image);
            }
        }

        material.SetShaderParameter("pave_map", _roadsTexture!);
        material.SetShaderParameter("pave_map_from", _roadsTextureFrom ?? _roadsTexture!);
        HandTheRoadFadeOver(material, now);
        material.SetShaderParameter("pave_on", true);
    }

    /// <summary>The fade at a game time: 0 the old field, 1 the new, eased, over the look's <see cref="ValleyWatercolourLook.PaveFadeTicks"/>.</summary>
    private float RoadFadeAt(double now) => RoadFadeAfter(now - _roadsFadeStart, ValleyWatercolourLook.Current.PaveFadeTicks);

    internal static float RoadFadeAfter(double ticks, float over)
    {
        float u = over <= 0f ? 1f : (float)Math.Clamp(ticks / over, 0.0, 1.0);
        return u * u * (3f - (2f * u));
    }

    private void HandTheRoadFadeOver(ShaderMaterial material, double now)
    {
        float t = RoadFadeAt(now);
        _roadsFadeHanded = t;
        material.SetShaderParameter("pave_fade", t);
    }

    /// <summary>The look's road values to the layer, once, as it is built; the field handed again at the next draw.</summary>
    private void HandTheRoadLookOver(ShaderMaterial material, ValleyWatercolourLook look)
    {
        // Off until a field is handed over, as the paths are.
        material.SetShaderParameter("pave_on", false);
        material.SetShaderParameter("pave_heap_count", 0);
        material.SetShaderParameter("pave_detail_px", look.PaveDetailPxPerTile);
        material.SetShaderParameter("pave_cells", look.PaveCellTiles);
        material.SetShaderParameter("pave_gravel_srgb", Srgb(look.PaveGravel));
        material.SetShaderParameter("pave_cobble_srgb", Srgb(look.PaveCobble));
        material.SetShaderParameter("pave_cobble_warm_srgb", Srgb(look.PaveCobbleWarm));
        material.SetShaderParameter("pave_cobble_far_srgb", Srgb(look.PaveCobbleFar));
        material.SetShaderParameter("pave_joint_srgb", Srgb(look.PaveJoint));
        material.SetShaderParameter("pave_string_srgb", Srgb(look.PaveString));
        material.SetShaderParameter("pave_peg_srgb", Srgb(look.PavePeg));
        material.SetShaderParameter("pave_moss_srgb", Srgb(look.PaveMoss));
        material.SetShaderParameter("pave_snow", look.PaveSnow);
        material.SetShaderParameter("pave_staked_ground_srgb", Srgb(look.PaveStakedGround));
        material.SetShaderParameter("pave_widen", look.PaveWidenTiles);
        material.SetShaderParameter("pave_road_pen", look.PaveRoadPen);
        _roadsMaterial = null;
        _roadHeapsShown = System.Array.Empty<Vector4>();
    }

    /// <summary>Whether a site is a stretch of road being laid — drawn as its stakes and its heap, not as a building's site.</summary>
    private bool IsAPaintedRoadSite(Workplace workplace) => PathsArePainted && workplace.Construction is { PavesTiles: not null };
}
