using Godot;

namespace Kith.Game;

/// <summary>
/// ⭐ The minstrel's small picture (A541, `specs/minstrels-and-bonfire.md §5.2`; Joe, 2026-12-20: <i>"yes and yes"</i>): the map's
/// traveller, half length, playing and singing in a roundel — at the head of the songs' window, and by their Lore entry.
/// </summary>
internal static class MinstrelPortrait
{
    internal const string At = "res://textures/people/minstrel_portrait.png";

    /// <summary>The painting's side, in pixels: over three times the largest it is shown at.</summary>
    internal const int Painted = 384;

    /// <summary>A place for it in a window, <paramref name="high"/> square; it takes no click and no hover.</summary>
    internal static TextureRect Slot(float high) => new()
    {
        Texture = ResourceLoader.Load<Texture2D>(At),
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        CustomMinimumSize = new Vector2(high, high),
        SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
        TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps,
        MouseFilter = Control.MouseFilterEnum.Ignore,
    };
}
