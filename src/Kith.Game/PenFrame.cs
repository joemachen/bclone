using Godot;

namespace Kith.Game;

/// <summary>
/// A thin pen line <see cref="Gap"/> px inside a control's edge (A242, <c>logo.md §9</c>): the keyboard on the new valley's
/// <i>Found</i>. (It drew the red box under the line too, until that was painted, A643.)
/// </summary>
[GlobalClass]
public partial class PenFrame : StyleBox
{
    /// <summary>The line's colour.</summary>
    [Export]
    public Color Line { get; set; }

    /// <summary>The line's thickness, logical px.</summary>
    [Export]
    public int LineWidth { get; set; } = 1;

    /// <summary>Logical px from the edge to the line.</summary>
    [Export]
    public float Gap { get; set; } = 4f;

    public override void _Draw(Rid toCanvasItem, Rect2 rect)
    {
        using var line = new StyleBoxFlat { DrawCenter = false, BorderColor = Line };
        line.SetBorderWidthAll(LineWidth);
        line.Draw(toCanvasItem, rect.Grow(-Gap));
    }
}
