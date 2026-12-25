using Godot;
using Kith.Sim.World;

namespace Kith.Game;

/// <remarks>
/// ⭐⭐ 7D'S KITCHEN GARDEN (A500, <c>specs/garden-art.md §2</c>; the request is <c>fields-garden.md §8</c>), PAINTED (A620, Joe's
/// <i>"Yes, A for all"</i>; <c>awaiting-paint.md §2</c>): each bed a square of dug earth a little inside its yard tile, a woven edge
/// round it and three drills across; what stands in it is its vegetable's own. Four looks a year (<see cref="GardenBedsOf"/>): bare,
/// sown (seedlings along the drills), growing (the vegetable in leaf) and ready (the crop showing). One Photoshop sheet,
/// <c>textures/buildings/garden_beds.png</c>, four by four: the bed, and over it a painting of what grows. Laid with the yard into the
/// roof cache (never a frame).
/// </remarks>
public partial class VillageMap
{
    internal const string GardenBedsAt = "res://textures/buildings/garden_beds.png";

    /// <summary>The sheet's side and a cell's, in pixels.</summary>
    internal const float GardenSheet = 1024f, GardenCell = 256f;

    /// <summary>Half a cell's side laid, in tiles: a path's width is left between beds that touch (§2).</summary>
    internal const float GardenBedHalf = 0.4f;

    /// <summary>The colour of a vegetable heaped in a basket (§2); its bed is painted.</summary>
    internal static Color GardenCropColour(Goods veg) => veg switch
    {
        Goods.Cabbage => new Color("#c8dca8"),
        Goods.Onions => new Color("#c88c48"),
        Goods.Carrots => new Color("#e07a32"),
        Goods.Turnips => new Color("#ebe0e6"),
        Goods.Beans => new Color("#a8bc62"),
        _ => GoodsPalette.ColourOf(veg),
    };

    /// <summary>
    /// What stands in a bed, its cell on the sheet by <paramref name="stage"/> (<see cref="GardenBed"/>) — null for a bare bed. A
    /// vegetable the sheet does not name (a mod's) grows as cabbages do.
    /// </summary>
    internal static Rect2? GardenPlantsBox(char stage, Goods veg)
    {
        static Rect2 Cell(int column, int row) => new(column * GardenCell, row * GardenCell, GardenCell, GardenCell);
        bool ready = stage == 'R';
        return stage switch
        {
            'S' => Cell(2, 0),
            'G' or 'R' => veg switch
            {
                Goods.Onions => Cell(1, ready ? 2 : 1),
                Goods.Carrots => Cell(2, ready ? 2 : 1),
                Goods.Turnips => Cell(3, ready ? 2 : 1),
                Goods.Beans => Cell(ready ? 1 : 0, 3),
                _ => Cell(0, ready ? 2 : 1),
            },
            _ => null,
        };
    }

    /// <summary>
    /// ⭐ One bed (§2): <paramref name="stage"/> is <c>B</c> bare, <c>S</c> sown, <c>G</c> growing, <c>R</c> ready (<see cref="GardenBedsOf"/>);
    /// every other one turned over, left for right, so a row of beds is not one picture. Pure: pieces into the kit.
    /// </summary>
    private static void GardenBed(YardKit k, Vector2 at, char stage, Goods veg, int seed)
    {
        void Lay(string part, Rect2 cell)
        {
            var uv = new Rect2(cell.Position / GardenSheet, cell.Size / GardenSheet);
            PaintedQuad(k, part, RoofMaterial.GardenBeds, uv, at, GardenBedHalf, GardenBedHalf, 0f, Colors.White, (seed & 1) == 1);
        }

        Lay("garden bed", new Rect2(0f, 0f, GardenCell, GardenCell));
        if (GardenPlantsBox(stage, veg) is Rect2 plants)
        {
            Lay("garden plants", plants);
        }
    }
}
