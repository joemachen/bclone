using Kith.Sim.World;
using Godot;

namespace Kith.Game;

/// <summary>The two doors a frame sample comes through (D1399, <c>specs/big-village.md §6</c>): the camera, and the player's own brush. Never called in play.</summary>
public sealed partial class VillageMap
{
    /// <summary>The camera at the player's own farthest (<c>out</c>) or closest (<c>in</c>), or at so many pixels a tile, where it is.</summary>
    internal void LookFromTheSample(string zoom)
    {
        SetZoom(zoom switch
        {
            "out" => MinPixelsPerTile(),
            "in" => MaxPixelsPerTile,
            _ => float.Parse(zoom, System.Globalization.CultureInfo.InvariantCulture),
        });
        ClampCentre();
        QueueRedraw();
    }

    /// <summary>
    /// The <paramref name="n"/>th step of one long drag of the harvest brush, a tile a frame in rows over a forty by thirty tile
    /// block round the camera, then back over it taking the paint up again, so the brush never runs out of ground to change.
    /// </summary>
    internal void StrokeForTheSample(int n)
    {
        const int Across = 40;
        const int Rows = 8;
        const int Apart = 4;
        int step = n % (Across * Rows);
        int way = n / (Across * Rows) % 2 == 0 ? 1 : -1;
        if (_brush != way || _harvestMode != HarvestBrush.Everything)
        {
            BeginHarvesting(HarvestBrush.Everything, way);
            _brushRadius = Apart * SubTile.PerTile / 2;
        }

        int row = step / Across;
        int along = row % 2 == 0 ? step % Across : Across - 1 - (step % Across);
        var tile = new Vector2(_centreTile.X - (Across / 2f) + along, _centreTile.Y - (Rows * Apart / 2f) + (row * Apart));
        _hoveredSub = new SubTile(Mathf.FloorToInt(tile.X * SubTile.PerTile), Mathf.FloorToInt(tile.Y * SubTile.PerTile));
        PaintAround(_hoveredSub, way);
        QueueRedraw();
    }
}
