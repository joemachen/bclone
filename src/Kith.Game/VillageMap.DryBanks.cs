using Godot;
using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

/// <remarks>
/// ⭐⭐ NO BUILDING STANDS ON PAINTED WATER (A524; Joe, of his Ravenscar: the fishing hut and the granary beside it drawn half over
/// the river, sent at his word, <i>"Yes, send it"</i>). Both stand legally on grass beside the water. The bank is the 0.5 contour of
/// the bake's smoothed water weight (<see cref="ValleyTexture"/>, D342), which curves into a shore tile; and a free-placed building's
/// rectangle can overhang the water tile beside its own. So the roof was painted over water the sim never put under it.
/// <para>
/// Now the valley shader is handed <b>the ground under the buildings</b>: a mask at four points a tile, one where a building whose
/// anchor tile is dry stands over the point (<see cref="SimWorld.WhatStandsUnder"/>, the sim's own list of shapes — a bridge's
/// site is not in it), and <c>terrain_weights</c> gives that point's water to the land. So the fill, the bank's ink, the shallows,
/// the ripples and the echo lines all go round the building together: they read one weight. A building anchored on water (a
/// landing) is left on its water.
/// </para>
/// <para>
/// ⛔ Only the shore is asked: the tiles on either side of a bank — a dry tile beside water, or a water tile beside land — listed when
/// the terrain changes (<see cref="SimWorld.TerrainGeneration"/>). The mask is rebuilt only when a building appears, moves or goes
/// (<see cref="SimWorld.StandingGeneration"/>), never per frame (CLAUDE.md). The view's only: the sim's water is where it was, and
/// the plain (non-watercolour) map is unchanged.
/// </para>
/// </remarks>
public partial class VillageMap
{
    /// <summary>Points of the mask along a tile's side.</summary>
    internal const int DryPerTile = 4;

    private SimWorld? _dryOf;
    private int _dryAtStanding = -1;
    private int _dryAtTerrain = -1;
    private List<int>? _dryShore;
    private byte[]? _dryBytes;
    private Image? _dryImage;
    private ImageTexture? _dryTexture;

    /// <summary>How many times the mask has been rebuilt, and the last rebuild's cost — for the probe.</summary>
    internal (int Rebuilds, double LastMs, int Marked) DryHanded { get; private set; }

    /// <summary>
    /// ⭐ The layer's ground under the buildings (A524): its strength from the look every frame (a uniform), the mask rebuilt only
    /// when the shore or the standing buildings change.
    /// </summary>
    private void HandTheDryBanksOver(ShaderMaterial material, SimConfig config)
    {
        float strength = ValleyWatercolourLook.Current.DryUnderBuildings;
        material.SetShaderParameter("ground_dry_strength", strength);
        if (strength <= 0f)
        {
            return;
        }

        SimWorld world = _world!;
        int wide = config.MapWidth;
        int tall = config.MapHeight;
        bool fresh = !ReferenceEquals(_dryOf, world) || _dryBytes is null || _dryBytes.Length != wide * tall * DryPerTile * DryPerTile;
        if (fresh || _dryAtTerrain != world.TerrainGeneration)
        {
            _dryShore = ShoreTilesOf(wide, tall, (x, y) => world.Map.TerrainAt(new GridPos(config.MapMinX + x, config.MapMinY + y)) == Terrain.Water);
            _dryAtTerrain = world.TerrainGeneration;
            _dryAtStanding = -1;
        }

        if (!fresh && _dryAtStanding == world.StandingGeneration)
        {
            material.SetShaderParameter("ground_dry", _dryTexture!);
            return;
        }

        long started = System.Diagnostics.Stopwatch.GetTimestamp();
        if (fresh)
        {
            _dryBytes = new byte[wide * tall * DryPerTile * DryPerTile];
        }
        else
        {
            Array.Clear(_dryBytes!);
        }

        int marked = DryMaskOf(_dryBytes!, wide, tall, _dryShore!, (x, y, i, j) => UnderADryBuilding(world, config, x, y, i, j));
        int texelsWide = wide * DryPerTile;
        int texelsTall = tall * DryPerTile;
        if (fresh)
        {
            _dryImage = Image.CreateFromData(texelsWide, texelsTall, false, Image.Format.R8, _dryBytes);
            _dryTexture = ImageTexture.CreateFromImage(_dryImage);
        }
        else
        {
            _dryImage!.SetData(texelsWide, texelsTall, false, Image.Format.R8, _dryBytes);
            _dryTexture!.Update(_dryImage);
        }

        _dryOf = world;
        _dryAtStanding = world.StandingGeneration;
        material.SetShaderParameter("ground_dry", _dryTexture);
        DryHanded = (DryHanded.Rebuilds + 1, System.Diagnostics.Stopwatch.GetElapsedTime(started).TotalMilliseconds, marked);
    }

    /// <summary>
    /// Whether point (<paramref name="i"/>, <paramref name="j"/>) of the mask's tile (<paramref name="x"/>, <paramref name="y"/>) —
    /// counted from the map's corner — lies under a building whose anchor tile is dry.
    /// </summary>
    private static bool UnderADryBuilding(SimWorld world, SimConfig config, int x, int y, int i, int j)
    {
        int tx = config.MapMinX + x;
        int ty = config.MapMinY + y;
        // The point's centre, in the sim's space, where tile T covers T up to T + 1 (Point.cs) — the view's tile centres are the
        // sim's T + ½ — so its points lie at T + (2i + 1)/8. ⚠️ Taken as T − ½ + …, as the view counts, the mask lay half a tile
        // up and left of the buildings, and the land came out below and right of every roof (found in the window).
        return KeptDryUnder(world.WhatStandsUnder(DryPointOf(tx, ty, i, j)), t => world.Map.TerrainAt(t) == Terrain.Water);
    }

    /// <summary>Pure (A524): whether the building standing over a point (its anchor, if any) keeps it dry — only one anchored on land.</summary>
    internal static bool KeptDryUnder(GridPos? anchor, Func<GridPos, bool> wet) => anchor is GridPos at && !wet(at);

    /// <summary>Pure (A524): the whole mask — the shore's points under buildings marked, then softened. How many were marked.</summary>
    internal static int DryMaskOf(byte[] mask, int wide, int tall, IReadOnlyList<int> shore, Func<int, int, int, int, bool> underABuilding)
    {
        int marked = MarkTheGroundUnderBuildings(mask, wide, shore, underABuilding);
        SoftenTheMask(mask, wide, tall, shore);
        return marked;
    }

    /// <summary>Pure (A524): point (<paramref name="i"/>, <paramref name="j"/>) of tile (<paramref name="tx"/>, <paramref name="ty"/>) in the sim's space.</summary>
    internal static Point DryPointOf(int tx, int ty, int i, int j) =>
        new(Fixed.FromRatio((2L * DryPerTile * tx) + (2L * i) + 1, 2L * DryPerTile),
            Fixed.FromRatio((2L * DryPerTile * ty) + (2L * j) + 1, 2L * DryPerTile));

    /// <summary>
    /// Pure (A524): the shore — every tile, as an index from the map's corner, with a neighbour (of eight) of the other kind: a dry
    /// tile beside water or a water tile beside land. Only these can have a bank drawn through them.
    /// </summary>
    internal static List<int> ShoreTilesOf(int wide, int tall, Func<int, int, bool> water)
    {
        var shore = new List<int>();
        for (int y = 0; y < tall; y++)
        {
            for (int x = 0; x < wide; x++)
            {
                bool wet = water(x, y);
                bool beside = false;
                for (int dy = -1; dy <= 1 && !beside; dy++)
                {
                    for (int dx = -1; dx <= 1 && !beside; dx++)
                    {
                        int nx = x + dx;
                        int ny = y + dy;
                        beside = (dx != 0 || dy != 0) && nx >= 0 && ny >= 0 && nx < wide && ny < tall && water(nx, ny) != wet;
                    }
                }

                if (beside)
                {
                    shore.Add((y * wide) + x);
                }
            }
        }

        return shore;
    }

    /// <summary>
    /// Pure (A524): the mask, <see cref="DryPerTile"/>² points a tile, rows from the map's corner — 255 at each point of a shore tile
    /// that <paramref name="underABuilding"/> says a building stands over (tile x, y; point i, j), 0 elsewhere. How many were marked.
    /// </summary>
    internal static int MarkTheGroundUnderBuildings(byte[] mask, int wide, IReadOnlyList<int> shore, Func<int, int, int, int, bool> underABuilding)
    {
        int stride = wide * DryPerTile;
        int marked = 0;
        foreach (int tile in shore)
        {
            int x = tile % wide;
            int y = tile / wide;
            for (int j = 0; j < DryPerTile; j++)
            {
                for (int i = 0; i < DryPerTile; i++)
                {
                    if (underABuilding(x, y, i, j))
                    {
                        mask[(((y * DryPerTile) + j) * stride) + (x * DryPerTile) + i] = 255;
                        marked++;
                    }
                }
            }
        }

        return marked;
    }

    /// <summary>
    /// Pure (A524): the mask's points of every shore tile, each the share of its 3 × 3 points that were marked (0–255), so a
    /// building's ground has rounded corners and runs a point past its rectangle — square, the bank went round a roof in straight
    /// lines and sharp corners, which no other bank in the valley has (seen in the window). Only the shore's points change.
    /// </summary>
    internal static void SoftenTheMask(byte[] mask, int wide, int tall, IReadOnlyList<int> shore)
    {
        int stride = wide * DryPerTile;
        int rows = tall * DryPerTile;
        byte[] marks = (byte[])mask.Clone();
        foreach (int tile in shore)
        {
            int x0 = (tile % wide) * DryPerTile;
            int y0 = (tile / wide) * DryPerTile;
            for (int y = y0; y < y0 + DryPerTile; y++)
            {
                for (int x = x0; x < x0 + DryPerTile; x++)
                {
                    int sum = 0;
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            int nx = x + dx;
                            int ny = y + dy;
                            sum += nx >= 0 && ny >= 0 && nx < stride && ny < rows && marks[(ny * stride) + nx] == 255 ? 1 : 0;
                        }
                    }

                    mask[(y * stride) + x] = (byte)((sum * 255) / 9);
                }
            }
        }
    }

    /// <summary>The probe's <c>dry banks:</c> line (A524), on the river's.</summary>
    internal string TheDryBanksHold()
    {
        var faults = new List<string>();
        if (_world is null)
        {
            return "[widths] dry banks: ⛔ no world to draw";
        }

        // (a) Made up: six tiles by four, water from row 2 down. The shore is rows 1 and 2; a "building" over tile (2, 1) whose
        // rectangle overhangs a quarter into (2, 2) marks all of (2, 1)'s points and only the top row of (2, 2)'s.
        static bool Wet(int x, int y) => y >= 2;
        List<int> shore = ShoreTilesOf(6, 4, Wet);
        bool shoreRight = shore.Count == 12 && shore.TrueForAll(t => t / 6 is 1 or 2);
        var mask = new byte[6 * 4 * DryPerTile * DryPerTile];
        static bool Hut(int x, int y, int i, int j) => x == 2 && (y == 1 || (y == 2 && j == 0));
        int marked = MarkTheGroundUnderBuildings(mask, 6, shore, Hut);
        int stride = 6 * DryPerTile;
        bool hutRight = marked == (DryPerTile * DryPerTile) + DryPerTile
            && mask[(1 * DryPerTile * stride) + (2 * DryPerTile)] == 255
            && mask[(2 * DryPerTile * stride) + (2 * DryPerTile)] == 255
            && mask[(((2 * DryPerTile) + 1) * stride) + (2 * DryPerTile)] == 0
            && mask[(1 * DryPerTile * stride) + (3 * DryPerTile)] == 0;
        // Softened, the hut's own tile stays whole inside, its edge points part-marked, a point beyond them a third, two beyond none.
        var soft = new byte[mask.Length];
        DryMaskOf(soft, 6, 4, shore, Hut);
        int Soft(int px, int py) => soft[(py * stride) + px];
        bool softRight = Soft(9, 5) == 255 && Soft(8, 5) == 170 && Soft(7, 5) == 85 && Soft(6, 5) == 0 && Soft(7, 4) == 56;
        hutRight &= softRight;
        // The points are the tile's own in the sim's space (tile T covers T to T + 1): all sixteen fall in it, the first an eighth
        // in from its corner. ⚠️ Counted as the view counts (T − ½ …), half of them fell in the tiles up and left.
        bool pointsRight = true;
        foreach (GridPos t in new[] { new GridPos(-7, 11), new GridPos(0, 0), new GridPos(3, -2) })
        {
            for (int j = 0; j < DryPerTile; j++)
            {
                for (int i = 0; i < DryPerTile; i++)
                {
                    pointsRight &= DryPointOf(t.X, t.Y, i, j).ToTile() == t;
                }
            }

            pointsRight &= DryPointOf(t.X, t.Y, 0, 0) == new Point(Fixed.FromRatio((8L * t.X) + 1, 8), Fixed.FromRatio((8L * t.Y) + 1, 8));
        }

        // Only a building anchored on land keeps its ground dry: none, or one anchored on the water, leaves the water be.
        static bool WetAt(GridPos t) => t.Y >= 2;
        pointsRight &= KeptDryUnder(new GridPos(2, 1), WetAt) && !KeptDryUnder(new GridPos(2, 2), WetAt) && !KeptDryUnder(null, WetAt);

        if (!pointsRight)
        {
            faults.Add("a tile's points are not its own in the sim's space (tile T covers T to T + 1), or a building anchored on the water, or none, kept the ground dry");
        }

        var none = new byte[mask.Length];
        int noneMarked = MarkTheGroundUnderBuildings(none, 6, ShoreTilesOf(6, 4, (_, _) => false), (_, _, _, _) => true);
        if (!shoreRight || !hutRight || noneMarked != 0)
        {
            faults.Add($"made up: the shore {shore.Count} tiles (want 12, rows 1 and 2), the hut marked {marked} points (want {(DryPerTile * DryPerTile) + DryPerTile}, its tile whole and a row of the water's), a valley with no water marked {noneMarked} (want 0)");
        }

        // (b) This world's, on the layer: handed once a standing change, every shore point marked exactly where the sim has a
        // dry-anchored building over it; the look's strength reaches the layer; off at 0.
        ValleyWatercolourLook look = ValleyWatercolourLook.Current;
        if (_watercolourMaterial is ShaderMaterial material)
        {
            SimConfig config = _world.Config;
            _dryOf = null;
            HandTheDryBanksOver(material, config);
            int rebuilds = DryHanded.Rebuilds;
            HandTheDryBanksOver(material, config);
            if (DryHanded.Rebuilds != rebuilds || material.GetShaderParameter("ground_dry").AsGodotObject() is not ImageTexture)
            {
                faults.Add("the mask was rebuilt again with nothing built, or not handed to the layer");
            }

            // Asked afresh of the sim, point by point: every point under a dry-anchored building is land in the mask, and every point
            // with no such building among its eight neighbours or itself is untouched.
            int disagree = 0;
            int row = config.MapWidth * DryPerTile;
            var asked = new byte[_dryBytes?.Length ?? 0];
            List<int> shoreHere = _dryShore ?? new List<int>();
            int under = MarkTheGroundUnderBuildings(asked, config.MapWidth, shoreHere, (x, y, i, j) => UnderADryBuilding(_world, config, x, y, i, j));
            var softened = new byte[asked.Length];
            DryMaskOf(softened, config.MapWidth, config.MapHeight, shoreHere, (x, y, i, j) => UnderADryBuilding(_world, config, x, y, i, j));
            foreach (int tile in shoreHere)
            {
                int x0 = (tile % config.MapWidth) * DryPerTile;
                int y0 = (tile / config.MapWidth) * DryPerTile;
                for (int y = y0; y < y0 + DryPerTile; y++)
                {
                    for (int x = x0; x < x0 + DryPerTile; x++)
                    {
                        bool near = false;
                        for (int dy = -1; dy <= 1; dy++)
                        {
                            for (int dx = -1; dx <= 1; dx++)
                            {
                                int at = ((y + dy) * row) + x + dx;
                                near |= at >= 0 && at < asked.Length && asked[at] == 255;
                            }
                        }

                        byte kept = _dryBytes![(y * row) + x];
                        disagree += (asked[(y * row) + x] == 255 && kept == 0) || (!near && kept != 0) || kept != softened[(y * row) + x] ? 1 : 0;
                    }
                }
            }

            if (disagree != 0 || (_dryShore?.Count ?? 0) == 0)
            {
                faults.Add($"of {_dryShore?.Count ?? 0} shore tiles' points, {disagree} disagree with the buildings standing over them (want 0, and a shore to ask)");
            }

            if (!Mathf.IsEqualApprox(material.GetShaderParameter("ground_dry_strength").AsSingle(), look.DryUnderBuildings))
            {
                faults.Add("the layer does not hold the look file's ground under the buildings");
            }

            var spare = new ShaderMaterial { Shader = material.Shader };
            float strength = look.DryUnderBuildings;
            look.DryUnderBuildings = 0f;
            HandTheDryBanksOver(spare, config);
            look.DryUnderBuildings = strength;
            if (spare.GetShaderParameter("ground_dry_strength").AsSingle() != 0f || spare.GetShaderParameter("ground_dry").AsGodotObject() is not null)
            {
                faults.Add("at a strength of 0 the mask was still handed over");
            }

            if (faults.Count == 0)
            {
                faults.Add($"OK {_dryShore!.Count} shore tiles, {under} points under buildings, rebuilt in {DryHanded.LastMs:0.0} ms");
            }
        }
        else
        {
            faults.Add("no valley layer to hand the mask to");
        }

        if (look.DryUnderBuildings <= 0f || look.DryUnderBuildings > 1f)
        {
            faults.Add($"the look keeps {look.DryUnderBuildings} of the ground under the buildings dry (want above 0, at most 1)");
        }

        string ok = faults.Count == 1 && faults[0].StartsWith("OK ", StringComparison.Ordinal) ? faults[0][3..] : "";
        return ok.Length > 0
            ? $"[widths] dry banks: ✅ a made-up shore marked under its hut and a quarter into the water, nothing where there is no water; this world's {ok}, handed once, the look's strength on the layer, off at 0"
            : "[widths] dry banks: ⛔ " + string.Join("; ", faults);
    }
}
