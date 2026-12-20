using Godot;

namespace Kith.Game;

/// <summary>
/// ⭐ The two who come and go, painted half length in a roundel apiece, a pair (A541, A542; Joe, 2026-12-20: <i>"yes and yes"</i>, then
/// <i>"Yes, both"</i>): the minstrel at the head of the songs' window and by their Lore entry (`specs/minstrels-and-bonfire.md §5.2`),
/// the carter at the head of his wares (`specs/caravan-art.md §11`). Each by who they are: the config may call them anything.
/// </summary>
internal static class VisitorPortrait
{
    internal const string Minstrel = "res://textures/people/minstrel_portrait.png", Carter = "res://textures/people/carter_portrait.png";

    /// <summary>A painting's side, in pixels: over three times the largest it is shown at.</summary>
    internal const int Painted = 384;

    /// <summary>Their size at the head of a window, the same in both, and the gap to the words beside them.</summary>
    internal const float High = 112f, Gap = 12f;

    /// <summary>A place for one in a window, <paramref name="high"/> square, taking no click and no hover; hidden if its picture is missing.</summary>
    internal static TextureRect Slot(string at, float high)
    {
        Texture2D? painted = ResourceLoader.Exists(at) ? ResourceLoader.Load<Texture2D>(at) : null;
        return new TextureRect
        {
            Texture = painted,
            Visible = painted is not null,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            CustomMinimumSize = new Vector2(high, high),
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
            TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
    }

    /// <summary>
    /// The head of a visitor's window: the picture, and <paramref name="words"/> beside it in what is left of
    /// <paramref name="inside"/> — all of it when the picture is missing.
    /// </summary>
    internal static (HBoxContainer Row, TextureRect Picture) Beside(string at, Label words, float inside)
    {
        TextureRect picture = Slot(at, High);
        words.CustomMinimumSize = new Vector2(inside - (picture.Visible ? High + Gap : 0f), 0);
        words.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", (int)Gap);
        row.AddChild(picture);
        row.AddChild(words);
        return (row, picture);
    }
}
