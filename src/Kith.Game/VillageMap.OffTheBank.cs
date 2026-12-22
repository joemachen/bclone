using Godot;
using Kith.Sim.World;

namespace Kith.Game;

/// <remarks>
/// ⭐ LINES KEPT ON THE LAND AT THE RIVER'S EDGE (A559, <c>specs/painted-crops.md §12</c>; Joe's Larkspur notes, 2026-12-21: <i>"please review
/// how quarry nodes and their area interact with river edges/banks and fix what happened in the attached screenshot"</i> and <i>"farmland
/// on the water's edge has a conflict and looks weird/sloppy - review and correct"</i>).
/// <para>
/// <b>The sim was right both times</b>: Larkspur's quarry holds ten rock tiles and its waterside field ninety-four field tiles, none of
/// them water. The view drew two different banks. The painted river is a smooth level set (<see cref="ValleyTexture"/>), so on a shore
/// that runs diagonally it cuts across the corners of the land tiles beside it; the crop is already kept a margin off that bank (A370,
/// <see cref="BankDistance"/>). But the claim's outline, the field's headland and the quarry's palisade were still laid along the tile
/// staircase — over the painted water, with a strip of grass between them and the crop.
/// </para>
/// <para>
/// So with the watercolour on, those lines are <b>pulled back onto the land along the same bank distance the crop is cut by</b>: a point
/// nearer the bank than its reach is moved straight away from the bank until it is that far. A field's outline and headland go to the
/// margin plus the headland's overlap (<see cref="HeadlandOutside"/>), so the headland's outer edge meets the crop's cut there as it meets
/// the tile edge everywhere else; a face's outline and palisade go to the stakes' lean and a little (<see cref="FaceLineReach"/>), so the
/// stakes stand on the land, and its floor (which the margin does not cut) under them (<see cref="FaceFloorReach"/>). Lines away from
/// the water are untouched, byte for byte. The pull is a function of the point alone, so a seam two claims share is pulled alike from
/// both sides.
/// </para>
/// ⛔ View only: the tiles, the claim and the field are the sim's. Built with the trace, never a frame; a whole trace runs again when the
/// bank arrives or the watercolour is switched (<see cref="TheBankLinesArePulledBy"/>).
/// </remarks>
public partial class VillageMap
{
    /// <summary>What the lines were last traced against: the bank's distance they were pulled along, or null for none.</summary>
    private BankDistance.Field? _outlinesTracedOffTheBank;

    /// <summary>
    /// The bank's distance the lines are pulled along now — the world's, once the fields' layer holds it, with the painted crops on and
    /// a margin — or null, and then nothing is pulled.
    /// </summary>
    private BankDistance.Field? TheBankLinesArePulledBy =>
        _paintedCrops && _world is not null && ValleyWatercolourLook.Current.FieldBankMarginTiles > 0f ? BankDistance.HeldFor(_world) : null;

    /// <summary>How far from the bank a field's outline and headland are kept, in tiles.</summary>
    private static float FieldLineReach => ValleyWatercolourLook.Current.FieldBankMarginTiles + HeadlandOutside;

    /// <summary>
    /// How far from the bank a face's outline and palisade are kept, in tiles: the stakes' lean and a tenth of a tile, so their tips stand
    /// just short of the water. A face's floor is not cut back by the fields' margin (it is drawn with the map, not on the fields' layer),
    /// so it runs to the bank, and the palisade goes round it there.
    /// </summary>
    private const float FaceLineReach = PalisadeOutside + 0.1f;

    /// <summary>How far from the bank a face's floor is kept, in tiles: under its palisade's stakes, so none of it shows past them.</summary>
    private const float FaceFloorReach = FaceLineReach - (PalisadeOutside / 2f);

    /// <summary>Lines in sub-tile space pulled off the bank to <paramref name="reach"/> tiles, or the same list if nothing pulls.</summary>
    private List<Vector2[]> OffTheBank(List<Vector2[]> subTileLines, float reach)
    {
        if (_outlinesTracedOffTheBank is not BankDistance.Field field || _world is null)
        {
            return subTileLines;
        }

        float originX = _world.Config.MapMinX - 0.5f, originY = _world.Config.MapMinY - 0.5f;
        float DistanceAt(Vector2 tile) =>
            BankDistance.At(field, ((tile.X - originX) * field.PerTile) - 0.5f, ((tile.Y - originY) * field.PerTile) - 0.5f);

        var pulled = new List<Vector2[]>(subTileLines.Count);
        foreach (Vector2[] line in subTileLines)
        {
            var moved = new Vector2[line.Length];
            for (int i = 0; i < line.Length; i++)
            {
                Vector2 tile = InTileSpace(line[i], SubTile.PerTile);
                Vector2 off = PulledOffTheBank(tile, DistanceAt, reach);
                moved[i] = off == tile ? line[i] : ((off + new Vector2(0.5f, 0.5f)) * SubTile.PerTile) - new Vector2(0.5f, 0.5f);
            }

            pulled.Add(moved);
        }

        return pulled;
    }

    /// <summary>
    /// Pure: a point in tile space moved straight away from the bank until it is <paramref name="reach"/> tiles from it, along the
    /// bank's distance <paramref name="distanceAt"/> (negative in the water). A point already that far is returned as it is.
    /// </summary>
    internal static Vector2 PulledOffTheBank(Vector2 point, Func<Vector2, float> distanceAt, float reach)
    {
        const float step = 0.125f, near = 0.005f;
        Vector2 p = point;
        for (int k = 0; k < 6; k++)
        {
            float here = distanceAt(p);
            if (here >= reach - near)
            {
                return p;
            }

            var slope = new Vector2(
                distanceAt(p + new Vector2(step, 0f)) - distanceAt(p - new Vector2(step, 0f)),
                distanceAt(p + new Vector2(0f, step)) - distanceAt(p - new Vector2(0f, step))) / (2f * step);
            float steep = slope.Length();
            if (steep < 1e-3f)
            {
                return p;
            }

            // A distance rises a tile a tile; where the blur has flattened it, the step is held to a tile so nothing is flung.
            float by = Mathf.Min((reach - here) / Mathf.Max(steep, 0.5f), 1f);
            p += slope / steep * by;
        }

        return p;
    }

    /// <summary>
    /// The probe's <c>bank lines:</c> line (A559) — every expectation from the spec, never read back from the code: a point on a straight bank,
    /// in the water or inside the reach is moved straight away from the bank to the reach and no further, along it not at all; a point already
    /// past the reach is returned as it was, exactly; a diagonal bank moves a point across it, not along a tile's axis; a flat distance moves
    /// nothing; the texels are read between their centres.
    /// </summary>
    internal static string TheBankLinesHold()
    {
        var faults = new List<string>();
        const float reach = 0.39f;
        static float Straight(Vector2 p) => p.X - 10f;
        foreach (float x in new[] { 10f, 9.4f, 10.2f })
        {
            Vector2 moved = PulledOffTheBank(new Vector2(x, 3f), Straight, reach);
            if (Mathf.Abs(moved.X - (10f + reach)) > 0.01f || moved.Y != 3f)
            {
                faults.Add($"a point {x - 10f:+0.0;-0.0;0} from a straight bank went to {moved}, not ({10f + reach}, 3)");
            }
        }

        var far = new Vector2(10.4f, 3.3f);
        if (PulledOffTheBank(far, Straight, reach) != far)
        {
            faults.Add("a point already past the reach was moved");
        }

        static float Diagonal(Vector2 p) => (p.X + p.Y - 20f) / Mathf.Sqrt2;
        Vector2 across = PulledOffTheBank(new Vector2(10f, 10f), Diagonal, reach);
        if (Mathf.Abs(Diagonal(across) - reach) > 0.01f || Mathf.Abs((across.X - 10f) - (across.Y - 10f)) > 0.01f)
        {
            faults.Add($"a point on a diagonal bank went to {across}, not straight across it");
        }

        if (PulledOffTheBank(new Vector2(4f, 4f), _ => -2f, reach) != new Vector2(4f, 4f))
        {
            faults.Add("a flat distance flung a point");
        }

        var field = new BankDistance.Field(new[] { 0f, 1f, 2f, 3f }, 2, 2, 8);
        if (Mathf.Abs(BankDistance.At(field, 0.5f, 0.5f) - 1.5f) > 1e-4f || BankDistance.At(field, 0f, 0f) != 0f)
        {
            faults.Add("the bank's texels are not read between their centres");
        }

        return faults.Count == 0
            ? $"[widths] bank lines: ✅ a field's outline and headland, a claim's palisade, pulled off the drawn bank to the margin and their overlap — straight across a bank, to the reach and no further, a point past it untouched"
            : "[widths] bank lines: ⛔ " + string.Join("; ", faults);
    }
}
