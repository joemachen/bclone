using Godot;
using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

/// <remarks>
/// ⭐⭐ NOTHING ON THE GROUND IS DRAWN ON THE WATER (A518; Joe, of his Ravenscar in summer, Y43: <i>"cart and fish on the water ...
/// review and correct"</i>). Both lay on land in the sim — 3,568 fish on the grass tile (−9, 11), the fishing hut's cart at its door
/// tile (−7, 11) — and both were drawn on the river: a heap sits at its tile's lower right corner (D370's chip, A159's piles) and a
/// parked cart a chip below that, so on a shore whose water lies to the south or east the view put them past the bank. Now the place
/// is mirrored about what it lies beside — the tile's centre, or the building at a door — to the first side where neither its middle
/// nor any corner is on a water tile: lower right as always where that is dry, then lower left, upper right, upper left. Where every
/// side is wet the one with the least water. ⛔ The view's only: where the goods lie is the sim's, and the click finds them where they
/// are drawn (<see cref="HeapUnder"/> asks the same boxes). A few terrain lookups a heap a frame — nothing is kept or rebuilt.
/// </remarks>
public partial class VillageMap
{
    /// <summary>The sides a heap or cart may be mirrored to, in the order they are tried: as drawn, then across, then up, then both.</summary>
    private static readonly Vector2[] DrySides = { new(1f, 1f), new(-1f, 1f), new(1f, -1f), new(-1f, -1f) };

    /// <summary>
    /// Pure (A518): where a box of half-size <paramref name="half"/> centred at <paramref name="centre"/>, beside
    /// <paramref name="pivot"/>, is drawn so it is not on the water — all in tiles, a tile's centre at its whole coordinates. The first of
    /// the four mirrored places (<see cref="DrySides"/>) whose middle and four corners are all on dry tiles, else the one with fewest wet.
    /// </summary>
    internal static Vector2 DrySpot(Vector2 centre, Vector2 pivot, Vector2 half, Func<GridPos, bool> wet)
    {
        Vector2 off = centre - pivot;
        Vector2 best = centre;
        int fewest = int.MaxValue;
        foreach (Vector2 side in DrySides)
        {
            Vector2 c = pivot + (off * side);
            int wetPoints = WetPointsOf(c, half, wet);
            if (wetPoints == 0)
            {
                return c;
            }

            if (wetPoints < fewest)
            {
                fewest = wetPoints;
                best = c;
            }
        }

        return best;
    }

    /// <summary>How many of a box's middle and four corners lie on wet tiles.</summary>
    private static int WetPointsOf(Vector2 c, Vector2 half, Func<GridPos, bool> wet)
    {
        int n = 0;
        foreach (Vector2 p in new[] { c, c + half, c - half, c + new Vector2(half.X, -half.Y), c + new Vector2(-half.X, half.Y) })
        {
            if (wet(new GridPos(Mathf.FloorToInt(p.X + 0.5f), Mathf.FloorToInt(p.Y + 0.5f))))
            {
                n++;
            }
        }

        return n;
    }

    /// <summary>A heap's or cart's box (screen pixels) moved to its dry side (<see cref="DrySpot"/>) about <paramref name="pivot"/>.</summary>
    private Rect2 KeptDry(Rect2 box, Vector2 pivot)
    {
        if (_world is null || _pixelsPerTile <= 0f)
        {
            return box;
        }

        Vector2 centre = ToTile(box.GetCenter());
        Vector2 dry = DrySpot(centre, ToTile(pivot), box.Size / (2f * _pixelsPerTile), IsWater);
        box.Position += (dry - centre) * _pixelsPerTile;
        return box;
    }

    /// <summary>Whether a box as drawn (<paramref name="drawn"/>) is on the water though one of its place's four sides is dry.</summary>
    private bool WetWithADrySide(Rect2 drawn, Rect2 place, Vector2 pivot)
    {
        Vector2 half = drawn.Size / (2f * _pixelsPerTile), at = ToTile(place.GetCenter()), about = ToTile(pivot);
        return WetPointsOf(ToTile(drawn.GetCenter()), half, IsWater) > 0 && DrySides.Any(d => WetPointsOf(about + ((at - about) * d), half, IsWater) == 0);
    }

    /// <summary>
    /// The probe's <c>dry heaps:</c> line (A518, <c>specs/heap-tags.md §7</c>): the rule on made-up shores — a heap whose corner place
    /// is on the water to the south and east goes to the upper left, one with water to the south only to the upper right, one in the
    /// open stays where it always was, one with water all round takes the side with least — and on the probe's own valley, every land
    /// tile with water to its south and east has its heap and its cart drawn wholly on dry tiles.
    /// </summary>
    private string TheHeapsKeepDry()
    {
        try
        {
            var faults = new List<string>();
            var half = new Vector2(0.35f, 0.35f);
            var corner = new Vector2(0.77f, 0.69f);
            bool SouthAndEast(GridPos t) => t.X >= 1 || t.Y >= 1;
            bool SouthOnly(GridPos t) => t.Y >= 1;
            bool Nowhere(GridPos t) => false;
            bool AllBut(GridPos t) => t != new GridPos(0, 0);
            Vector2 se = DrySpot(corner, Vector2.Zero, half, SouthAndEast);
            Vector2 s = DrySpot(corner, Vector2.Zero, half, SouthOnly);
            Vector2 open = DrySpot(corner, Vector2.Zero, half, Nowhere);
            Vector2 sea = DrySpot(corner, Vector2.Zero, half, AllBut);
            if (se != -corner)
            {
                faults.Add($"water south and east: drawn at {se} (want the upper left, {-corner})");
            }

            if (s != new Vector2(corner.X, -corner.Y))
            {
                faults.Add($"water south: drawn at {s} (want the upper right, {new Vector2(corner.X, -corner.Y)})");
            }

            if (open != corner)
            {
                faults.Add($"no water: drawn at {open} (want where it always was, {corner})");
            }

            if (!DrySides.Any(d => d * corner == sea))
            {
                faults.Add($"water all round: drawn at {sea} (want one of the four sides)");
            }

            // On the probe's own valley: every land tile whose south and east are water, its heap and cart wholly on dry tiles.
            int shores = 0, wetHeaps = 0, wetCarts = 0;
            if (_world is SimWorld world)
            {
                GeneratedMap map = world.Map;
                for (int y = map.MinY; y < map.MinY + map.Height - 1; y++)
                {
                    for (int x = map.MinX; x < map.MinX + map.Width - 1; x++)
                    {
                        var t = new GridPos(x, y);
                        if (IsWater(t) || !IsWater(new GridPos(x + 1, y)) || !IsWater(new GridPos(x, y + 1)) || BuildingBoxOn(t) is not null)
                        {
                            continue;
                        }

                        shores++;
                        if (WetWithADrySide(HeapRectOf(t), HeapPlaceOf(t, HeapSize, 0f, out Vector2 heapPivot), heapPivot))
                        {
                            wetHeaps++;
                        }

                        if (WetWithADrySide(CartChipRectOf(t), CartPlaceOf(t, out Vector2 cartPivot), cartPivot))
                        {
                            wetCarts++;
                        }
                    }
                }
            }

            if (shores == 0)
            {
                faults.Add("the probe's valley has no land tile with water to its south and east to ask");
            }

            if (wetHeaps > 0 || wetCarts > 0)
            {
                faults.Add($"of {shores} shore tiles, {wetHeaps} heaps and {wetCarts} carts drawn on the water with a dry side to go to");
            }

            return faults.Count == 0
                ? $"[widths] dry heaps: ✅ a heap with water south and east drawn at its upper left, with water south at its upper right, in the open where it always was, with water all round on one of its four sides; on the probe's valley, {shores} shore tiles with water south and east, every heap and cart wholly on dry tiles"
                : $"[widths] dry heaps: ⛔ {string.Join("; ", faults)}";
        }
        catch (Exception e)
        {
            return $"[widths] dry heaps: ⛔ threw {e.GetType().Name}: {e.Message}";
        }
    }
}
