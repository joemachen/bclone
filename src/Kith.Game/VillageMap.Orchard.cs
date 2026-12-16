using Godot;
using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

/// <remarks>
/// ⭐⭐ 7C'S FRUIT TREES, PAINTED (<c>specs/orchard-art.md</c>; the request <c>orchards-bees.md §8</c>). A fruit tree is a tile — the
/// sim knows <see cref="Terrain.Orchard"/> and <see cref="Terrain.Fruiting"/>, the tile's crop (apples, pears, cherries) and the year
/// it was planted. Each is drawn as one painted tree from <see cref="FruitTreesPath"/>, chosen by its age against its crop's
/// <c>bears_after_years</c> (young, growing, bearing) and the season on screen: a bearing tree in blossom in spring, in leaf in
/// summer, in fruit while the tile is <see cref="Terrain.Fruiting"/>, turning after the picking, bare in winter; the young and the
/// growing in leaf or bare. The season's turn crossfades one picture into the next, the forest's way (A41).
/// ⛔ Drawn over the painted ground's tint (its wash and outline) but under the buildings and the people, so a farmer picking
/// stands on the tree (the forest's canopy is over the village; an orchard's is not). Over the tint is Joe's call 2, picked under
/// his overnight word (A497, `orchard-art.md §3`): under it, the trees came out muted, as crops are.
/// ⛔ The orchard's tiles are kept in a list made again only when the ground changes (<c>TerrainGeneration</c>), never a frame.
/// </remarks>
public partial class VillageMap
{
    /// <summary>The fruit trees' atlas: 9 × 6 cells of 256 px, 128 px a tile (`orchard-art.md §2`).</summary>
    internal const string FruitTreesPath = "res://textures/trees/fruit_trees.png";

    /// <summary>A cell's side in the atlas, and the tiles it covers on the map.</summary>
    internal const int FruitCell = 256;

    internal const float FruitCellTiles = 2f;

    /// <summary>The atlas's columns: what a tree shows.</summary>
    internal enum FruitLook
    {
        Young = 0,
        YoungBare = 1,
        Growing = 2,
        GrowingBare = 3,
        Leaf = 4,
        Blossom = 5,
        Fruit = 6,
        Turned = 7,
        Bare = 8,
    }

    /// <summary>A tree's age, against its crop's wait: a whip on its stake, growing, or bearing.</summary>
    internal enum FruitAge
    {
        Young,
        Growing,
        Bearing,
    }

    private CanvasTexture? _fruitAtlas;
    private bool _fruitAtlasTried;
    private readonly List<GridPos> _fruitTrees = new();
    private int _fruitTreesAt = -1;

    /// <summary>Pure: a tree's age — young for the first third of its wait, growing until it bears, bearing after.</summary>
    internal static FruitAge AgeOf(int yearsStanding, int bearsAfter) =>
        yearsStanding >= bearsAfter ? FruitAge.Bearing : yearsStanding * 3 < bearsAfter ? FruitAge.Young : FruitAge.Growing;

    /// <summary>Pure: what a tree of an age shows in a quarter of the year (0 spring … 3 winter), in fruit or not.</summary>
    internal static FruitLook LookOf(FruitAge age, int quarter, bool fruiting)
    {
        if (fruiting)
        {
            return FruitLook.Fruit;
        }

        bool winter = quarter == 3;
        return age switch
        {
            FruitAge.Young => winter ? FruitLook.YoungBare : FruitLook.Young,
            FruitAge.Growing => winter ? FruitLook.GrowingBare : FruitLook.Growing,
            _ => quarter switch
            {
                0 => FruitLook.Blossom,
                1 => FruitLook.Leaf,
                2 => FruitLook.Turned,
                _ => FruitLook.Bare,
            },
        };
    }

    /// <summary>
    /// Pure: what a tree draws at a point in the year (<c>TheYearAt</c>'s season): the quarter's look, and while the season turns
    /// the next quarter's over it at the turn's share — into winter the leaves fade as the branches come (A41's crossfade).
    /// </summary>
    internal static (FruitLook From, float FromAlpha, FruitLook To, float ToAlpha) FruitTreeAt(FruitAge age, float season, bool fruiting)
    {
        double whole = Math.Floor(season);
        int now = (int)(((whole % 4) + 4) % 4);
        float turn = (float)(season - whole);
        FruitLook from = LookOf(age, now, fruiting);
        FruitLook to = LookOf(age, (now + 1) % 4, fruiting && now != 2);
        if (from == to || turn <= 0f)
        {
            return (from, 1f, from, 0f);
        }

        return (from, (now + 1) % 4 == 3 ? 1f - turn : 1f, to, turn);
    }

    /// <summary>The atlas's row for a crop: two trees a fruit, apples first; a tree crop the atlas has no row for draws as apples.</summary>
    internal static int FruitRowOf(string cropName, int variant) => (cropName switch
    {
        "pears" => 2,
        "cherries" => 4,
        _ => 0,
    }) + (variant & 1);

    /// <summary>The atlas, loaded on first need; missing, said once, and the ground's flat colour stands in.</summary>
    private CanvasTexture? TheFruitAtlas()
    {
        if (_fruitAtlas is null && !_fruitAtlasTried)
        {
            _fruitAtlasTried = true;
            Texture2D? atlas = ResourceLoader.Exists(FruitTreesPath) ? GD.Load<Texture2D>(FruitTreesPath) : null;
            if (atlas is null)
            {
                GD.PushError($"[watercolour] the fruit trees {FruitTreesPath} did not load — an orchard draws its ground only");
                return null;
            }

            _fruitAtlas = new CanvasTexture { DiffuseTexture = atlas, TextureFilter = TextureFilterEnum.LinearWithMipmaps };
        }

        return _fruitAtlas;
    }

    /// <summary>Every fruit tree's tile, made again only when the ground has changed since the last look.</summary>
    private List<GridPos> TheFruitTrees(SimWorld world)
    {
        if (_fruitTreesAt != world.TerrainGeneration)
        {
            _fruitTreesAt = world.TerrainGeneration;
            _fruitTrees.Clear();
            GeneratedMap map = world.Map;
            for (int y = map.MinY; y < map.MinY + map.Height; y++)
            {
                for (int x = map.MinX; x < map.MinX + map.Width; x++)
                {
                    var tile = new GridPos(x, y);
                    if (SimWorld.IsFruitTree(map.TerrainAt(tile)))
                    {
                        _fruitTrees.Add(tile);
                    }
                }
            }
        }

        return _fruitTrees;
    }

    /// <summary>
    /// ⭐ The fruit trees on screen, painted (watercolour on, the trees shown): each its row and the season's look, the next over
    /// it while the season turns.
    /// </summary>
    private void DrawTheFruitTrees(int minX, int maxX, int minY, int maxY)
    {
        if (!_watercolour || !_treesShown || _world is not SimWorld world || TheFruitAtlas() is not CanvasTexture atlas)
        {
            return;
        }

        List<GridPos> trees = TheFruitTrees(world);
        if (trees.Count == 0)
        {
            return;
        }

        (float season, float _) = TheYearAt(SeasonTick(), world.Config.TicksPerSeason);
        int year = world.Clock.Year;
        float half = FruitCellTiles / 2f * _pixelsPerTile;
        foreach (GridPos tile in trees)
        {
            if (tile.X < minX - 1 || tile.X > maxX + 1 || tile.Y < minY - 1 || tile.Y > maxY + 1)
            {
                continue;
            }

            Terrain ground = world.Map.TerrainAt(tile);
            CropRow? crop = world.Crops[world.Map.CropAt(tile)];
            int planted = world.Map.PlantedYearAt(tile);
            FruitAge age = AgeOf(planted == 0 ? 0 : Math.Max(0, year - planted), crop?.BearsAfterYears ?? 20);
            int hash = (int)(((uint)(tile.X * 73856093) ^ (uint)(tile.Y * 19349663)) >> 3);
            int row = FruitRowOf(crop?.Name ?? string.Empty, hash);
            (FruitLook from, float fromAlpha, FruitLook to, float toAlpha) = FruitTreeAt(age, season, ground == Terrain.Fruiting);
            float scale = 1f + (((hash >> 4) % 9) - 4) * 0.012f;
            Vector2 at = ToScreen(tile);
            var rect = new Rect2(at - new Vector2(half, half) * scale, new Vector2(half, half) * 2f * scale);
            if (fromAlpha > 0f)
            {
                DrawTextureRectRegion(atlas, rect, CellRect(row, from), Colors.White with { A = fromAlpha });
            }

            if (toAlpha > 0f && to != from)
            {
                DrawTextureRectRegion(atlas, rect, CellRect(row, to), Colors.White with { A = toAlpha });
            }
        }

        static Rect2 CellRect(int row, FruitLook look) => new((int)look * FruitCell, row * FruitCell, FruitCell, FruitCell);
    }
}
