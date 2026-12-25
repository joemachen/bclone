using Godot;

namespace Kith.Game;

/// <summary>
/// ⭐ A good's cell on the top board (<c>hud.md §6.3</c>, D1383): the whole of it answers the pointer — icon, number, word and badge —
/// in both looks, for the oak's compacting moves the cell's children and leaves the cell.
/// </summary>
/// <remarks>⭐ <b>Its words are composed when the pointer asks, never per frame</b> (CLAUDE.md's rule): nobody reads a tooltip nobody is on.</remarks>
public partial class GoodsCell : HBoxContainer
{
    /// <summary>What the good says, a line each.</summary>
    public Func<IReadOnlyList<string>>? Says { get; init; }

    public override string _GetTooltip(Vector2 atPosition) => Says is null ? string.Empty : GoodsWords.Tooltip(Says());

    public override GodotObject _MakeCustomTooltip(string forText) => GoodsWords.Slip(forText, this, GetGlobalTransform().Scale.X);

    /// <summary>A child of the cell: never a stop, and no words of its own, so the pointer on it asks the cell.</summary>
    public static T Quiet<T>(T child)
        where T : Control
    {
        child.MouseFilter = MouseFilterEnum.Pass;
        child.TooltipText = string.Empty;
        return child;
    }
}

/// <summary>⭐ A column of <c>more ▾</c>: a row's whole width answers with its good's words (D1383), asked as <see cref="GoodsCell"/>'s are.</summary>
public partial class GoodsTable : GridContainer
{
    private readonly List<(Control First, Control Last, Func<IReadOnlyList<string>> Says)> _rows = new();

    /// <summary>A good's row, from its icon to its number.</summary>
    public void AddGood(Control first, Control last, Func<IReadOnlyList<string>> says) => _rows.Add((first, last, says));

    public override string _GetTooltip(Vector2 atPosition)
    {
        foreach ((Control first, Control last, Func<IReadOnlyList<string>> says) in _rows)
        {
            if (first.Visible && first.GetRect().Merge(last.GetRect()).Grow(1f).HasPoint(atPosition))
            {
                return GoodsWords.Tooltip(says());
            }
        }

        return string.Empty;
    }

    // The popup is a window that scales its own tooltips.
    public override GodotObject _MakeCustomTooltip(string forText) => GoodsWords.Slip(forText, this, 1f);
}

/// <summary>A good's words as its tooltip shows them: the name in the heading face, a line each under it, a long one wrapped.</summary>
/// <remarks>⚠️ The engine's own tooltip wraps nothing, and the strip's is drawn past the UI size: the first pictures' slip was half the screen.</remarks>
internal static class GoodsWords
{
    /// <summary>The widest a slip's words run, at the strip's own size.</summary>
    internal const float Widest = 340f;

    private const float NameSize = 16f;
    private const float WordsSize = 13f;

    internal static string Tooltip(IReadOnlyList<string> lines) => string.Join("\n", lines);

    /// <summary>The slip, its words as large as the strip's (<paramref name="scale"/> the strip's drawn size).</summary>
    internal static Control Slip(string text, Control asked, float scale)
    {
        var slip = new VBoxContainer();
        slip.AddThemeConstantOverride("separation", Mathf.RoundToInt(4f * scale));
        string[] lines = text.Split('\n');
        Font face = asked.GetThemeFont("font", "Label");
        int size = Mathf.RoundToInt(WordsSize * scale);
        float wide = Mathf.Min(Widest * scale, lines.Max(l => face.GetStringSize(l, HorizontalAlignment.Left, -1f, size).X) + 2f);
        for (int i = 0; i < lines.Length; i++)
        {
            var line = new Label { Text = lines[i], AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(wide, 0f) };
            if (i == 0)
            {
                UiLook.Header(line);
            }

            line.AddThemeFontSizeOverride("font_size", i == 0 ? Mathf.RoundToInt(NameSize * scale) : size);
            line.AddThemeConstantOverride("line_spacing", 0);
            line.Size = new Vector2(wide, 0f); // a wrapped label measures its height from its width (`Main.BuildCards.cs`)
            slip.AddChild(line);
        }

        return slip;
    }
}
