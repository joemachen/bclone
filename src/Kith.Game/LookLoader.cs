using Godot;

namespace Kith.Game;

/// <summary>
/// Puts the look on before any window is built (<c>ui-art.md §9.3</c> step 3, A113): an autoload
/// (<c>project.godot [autoload]</c>), so it enters the tree before the main scene does. The look's theme becomes the
/// root window's — what every control and popup inherits — and the look's (<see cref="UiLook.Wear"/>), which is what the
/// game's own panels, cards and text colours ask.
/// </summary>
/// <remarks>
/// <para>
/// ⭐ <b>Which look is worn</b> (<c>alternate-ui.md §3</c>, A577): the parchment (A101–A120, the default) or Joe's oak
/// (A573–A577), read from a small view-side file, <see cref="File"/> — Godot's <see cref="ConfigFile"/>, not the sim's
/// <c>PlayerSettings</c>, so the suite never sees it. Missing, unreadable or naming no look this build knows: parchment.
/// The Dev panel's two plaques write it (<c>Main.Strip.cs</c>) and bring the screen back in the other look.
/// </para>
/// <para>
/// Under the probe the file is never read (<c>settings-persistence.md §7</c>'s rule): the probe measures the parchment, the
/// default, whatever Joe last picked. <c>KITH_LOOK=slate</c> starts in today's slate instead — for a before-and-after
/// render, nothing else — and <c>KITH_LOOK=oak</c> in the oak, for a capture.
/// </para>
/// </remarks>
public partial class LookLoader : Node
{
    /// <summary>The file that says which look is worn.</summary>
    internal const string File = "user://look.cfg";

    /// <summary>The parchment look's name, in the file and on the Dev panel's plaque.</summary>
    internal const string Parchment = "parchment";

    /// <summary>The oak look's name (Joe's call 9, A576: "Oak" stays).</summary>
    internal const string Oak = "oak";

    /// <summary>The look worn now: <see cref="Parchment"/> or <see cref="Oak"/>.</summary>
    internal static string Worn { get; private set; } = Parchment;

    public override void _EnterTree()
    {
        string asked = OS.GetEnvironment("KITH_LOOK");
        if (asked == "slate")
        {
            return;
        }

        Put(asked == Oak ? Oak : Probing ? Parchment : Read(File));
    }

    /// <summary>The probe is running: Joe's file is neither read nor written (<c>settings-persistence.md §7</c>'s rule).</summary>
    internal static bool Probing => System.Environment.GetEnvironmentVariable("KITH_PROBE_WIDTHS") is not null;

    /// <summary>Wear this look: the root window's theme and the look's both (a name this build does not know is parchment).</summary>
    internal static void Put(string name)
    {
        Worn = name == Oak ? Oak : Parchment;
        Theme theme = Build(Worn);
        if (Engine.GetMainLoop() is SceneTree tree)
        {
            tree.Root.Theme = theme;
        }

        UiLook.Wear(theme);
    }

    /// <summary>The theme of the look by this name.</summary>
    internal static Theme Build(string name) => name == Oak ? OakLook.Build() : ParchmentLook.Build();

    /// <summary>The look the file at <paramref name="path"/> names — parchment when it is missing, unreadable or names none.</summary>
    internal static string Read(string path)
    {
        var file = new ConfigFile();
        if (file.Load(path) != Error.Ok)
        {
            return Parchment;
        }

        return file.GetValue("look", "worn", Parchment).AsString() == Oak ? Oak : Parchment;
    }

    /// <summary>Write the look to wear at <paramref name="path"/>; false, said in the game's log by the caller, when it cannot be.</summary>
    internal static bool Write(string path, string name)
    {
        var file = new ConfigFile();
        file.Load(path); // what else the file holds stays (the oak's People height, A591); a file not there yet is a new one
        file.SetValue("look", "worn", name == Oak ? Oak : Parchment);
        Error saved = file.Save(path);
        if (saved != Error.Ok)
        {
            GD.PushError($"[Kith] the look could not be written to {path}: {saved}");
            return false;
        }

        return true;
    }

    /// <summary>
    /// The oak's People and Professions height, logical px, as the player last dragged it — none when the file is missing or says none
    /// (A591, Joe, asked whether it is remembered between games: <i>"yes"</i>). The oak's own, so it lives in the oak's file, not the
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

    /// <summary>Remember the height at <paramref name="path"/>, keeping the look it names; false, and said, when it cannot be written.</summary>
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
