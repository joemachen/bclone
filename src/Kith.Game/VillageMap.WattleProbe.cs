using Godot;

namespace Kith.Game;

/// <summary>The probe's <c>wattle:</c> line (A557, <c>specs/building-yards.md §4.3</c>).</summary>
public partial class VillageMap
{
    /// <summary>
    /// Every expectation from the spec, never read back from the code: the wattle painted, 1152 × 96, repeating, with mipmaps; a wall's strip
    /// a quarter of a tile across, centred on the wall and running a little past each end; two walls in a line one weave (the strip's
    /// length read off the valley's axis, the same whichever way a wall was written); the caps' edge up the screen across and to the left
    /// down; the snow on the top rod, inside the strip. ⚠️ Nothing is drawn headless (D340).
    /// </summary>
    internal string ThePaintedWattleHolds()
    {
        var faults = new List<string>();
        if (ThePaintedWattle() is not { DiffuseTexture: Texture2D strip } painting || strip.GetWidth() != 1152 || strip.GetHeight() != 96
            || painting.TextureRepeat != TextureRepeatEnum.Enabled || strip.GetImage() is not Image { } image || !image.HasMipmaps())
        {
            faults.Add("the wattle's painting is missing, not 1152 × 96, does not repeat, or has no mipmaps");
        }

        var first = WattleStrip(new Vector2(3f, 5f), new Vector2(4f, 5f));
        var next = WattleStrip(new Vector2(5f, 5f), new Vector2(4f, 5f));
        float wide = first.Points[3].Y - first.Points[0].Y;
        bool centred = Mathf.Abs(((first.Points[0].Y + first.Points[3].Y) / 2f) - 5f) < 1e-4f && Mathf.Abs(wide - 0.26f) < 0.02f;
        bool past = first.Points[0].X < 3f && first.Points[1].X > 4f;
        bool onAxis = first.Uvs.Zip(first.Points).All(z => Mathf.Abs(z.First.X - (z.Second.X / WattleRepeatTiles)) < 1e-4f)
            && next.Uvs.Zip(next.Points).All(z => Mathf.Abs(z.First.X - (z.Second.X / WattleRepeatTiles)) < 1e-4f);
        if (!centred || !past || !onAxis)
        {
            faults.Add("a wall's strip is not a quarter of a tile across on its wall, past its ends, or two walls in a line are not one weave");
        }

        var down = WattleStrip(new Vector2(2f, 7f), new Vector2(2f, 6f));
        if (first.Uvs[0].Y != 0f || first.Points[0].Y >= first.Points[3].Y || down.Points[0].X >= down.Points[3].X
            || Mathf.Abs(down.Uvs[0].X - (down.Points[0].Y / WattleRepeatTiles)) > 1e-4f)
        {
            faults.Add("the caps' edge is not up the screen across and to the left down, or a wall running down is not read along its own axis");
        }

        if (first.SnowFrom.Y <= first.Points[0].Y || first.SnowFrom.Y >= 5f)
        {
            faults.Add("the snow is not on the top rod, inside the strip's upper half");
        }

        return faults.Count == 0
            ? $"[widths] wattle: ✅ every household fence painted in woven wattle, {WattleWidth} of a tile across, a stake every {WattleRepeatTiles / 12f:F2}; two walls in a line one weave; the caps up and to the left; snow on the top rod"
            : "[widths] wattle: ⛔ " + string.Join("; ", faults);
    }
}
