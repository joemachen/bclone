using Godot;

namespace Kith.Game;

/// <summary>
/// Puts the look on before any window is built (<c>ui-art.md §9.3</c> step 3, A113): an autoload
/// (<c>project.godot [autoload]</c>), so it enters the tree before the main scene does. The theme (<see cref="OakLook"/>) becomes the
/// root window's — what every control and popup inherits — and the look's (<see cref="UiLook.Wear"/>), which is what the
/// game's own panels, cards and text colours ask.
/// </summary>
/// <remarks>
/// ⭐ <b>There is one look, the oak</b> (A628, Joe: <i>"let's remove the parchment UI option from the game and we'll use the oak UI as the
/// only UI"</i>). Its small view-side file, <see cref="File"/>, holds the heights the windows were dragged to — Godot's
/// <see cref="ConfigFile"/>, not the sim's <c>PlayerSettings</c>, so the suite never sees it. Until A628 the file also named the look to
/// wear (<c>[look] worn</c>); a file that still does keeps the line, and nothing reads it. Under the probe the file is never read
/// (<c>settings-persistence.md §7</c>'s rule).
/// </remarks>
public partial class LookLoader : Node
{
    /// <summary>The file the windows' heights are kept in.</summary>
    internal const string File = "user://look.cfg";

    public override void _EnterTree()
    {
        Theme theme = OakLook.Build();
        GetTree().Root.Theme = theme;
        UiLook.Wear(theme);
    }

    /// <summary>The probe is running: Joe's file is neither read nor written (<c>settings-persistence.md §7</c>'s rule).</summary>
    internal static bool Probing => System.Environment.GetEnvironmentVariable("KITH_PROBE_WIDTHS") is not null;

    /// <summary>
    /// People and Professions' height, logical px, as the player last dragged it — none when the file is missing or says none
    /// (A591, Joe, asked whether it is remembered between games: <i>"yes"</i>). In the look's file, not the
    /// sim's <c>PlayerSettings</c>.
    /// </summary>
    internal static int? ReadPeopleHeight(string path) => ReadHeight(path, "people_height");

    /// <summary>A height kept under <paramref name="key"/> in the oak's section at <paramref name="path"/> (A596: the four windows' too); none when 0 or missing.</summary>
    internal static int? ReadHeight(string path, string key)
    {
        var file = new ConfigFile();
        if (file.Load(path) != Error.Ok)
        {
            return null;
        }

        int tall = file.GetValue("oak", key, 0).AsInt32();
        return tall > 0 ? tall : null;
    }

    /// <summary>Remember the height at <paramref name="path"/>, keeping everything else the file holds; false, and said, when it cannot be written.</summary>
    internal static bool WritePeopleHeight(string path, int tall) => WriteHeight(path, "people_height", tall);

    /// <summary>Remember a height under <paramref name="key"/>, keeping everything else the file holds; false, and said, when it cannot be written.</summary>
    internal static bool WriteHeight(string path, string key, int tall)
    {
        var file = new ConfigFile();
        file.Load(path);
        file.SetValue("oak", key, tall);
        Error saved = file.Save(path);
        if (saved != Error.Ok)
        {
            GD.PushError($"[Kith] the height {key} could not be written to {path}: {saved}");
            return false;
        }

        return true;
    }
}
