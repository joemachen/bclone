using Godot;

namespace Kith.Game;

/// <remarks>
/// ⭐⭐ THE VILLAGERS LAID FROM PAINTED PARTS (A569, <c>specs/villagers-painted.md §5</c>; Joe: <i>"yes to the parts kit, go on"</i>). The
/// kit's watercolour parts read once (<see cref="PeopleKitAt"/>), and every figure the kit covers laid from them instead of drawn
/// (<see cref="PersonPainter.FromTheKit"/>) — through both of the map's doors, so a figure is still painted once per key and kept, off
/// the main thread (A93, D1192). A part missing: said once, and every figure drawn as before. ⛔ View only.
/// </remarks>
public partial class VillageMap
{
    /// <summary>Where the kit's parts are, one picture each, imported as images (never textures: they are read here, not drawn).</summary>
    internal const string PeopleKitAt = "res://textures/people/kit/";

    private PeopleKit? _peopleKit;

    /// <summary>
    /// Whether the figures the kit covers are laid from it — on, always, in the game. Off, the drawn figure (A93), for a before picture
    /// beside an after; a change clears the kept figures so each is made again.
    /// </summary>
    internal bool PeopleFromTheKit
    {
        get => _peopleFromTheKit;
        set
        {
            if (value != _peopleFromTheKit)
            {
                _peopleFromTheKit = value;
                foreach ((FigureKey key, PersonCache held) in _people)
                {
                    LetThePersonGo(key, held); // removing while walking is allowed since .NET Core 3
                }
            }
        }
    }

    private bool _peopleFromTheKit = true;

    /// <summary>The kit, read the first time it is asked for (on the main thread); null if any part is missing.</summary>
    internal PeopleKit? ThePeopleKit()
    {
        if (_peopleKit is null)
        {
            _peopleKit = PeopleKit.Read(ReadKitPart);
            if (!_peopleKit.Whole)
            {
                GD.PushError($"[Kith] the villagers' parts kit is missing {string.Join(", ", _peopleKit.Missing)} in {PeopleKitAt} (or has them at the wrong size): every villager is drawn instead.");
            }
        }

        return _peopleKit.Whole ? _peopleKit : null;
    }

    /// <summary>The kit this key is laid from, or null when it is drawn (not covered, the kit off or not whole).</summary>
    private PeopleKit? KitFor(FigureKey key) => _peopleFromTheKit && PersonPainter.FromTheKitCovers(key) ? ThePeopleKit() : null;

    /// <summary>Pure, and safe off the main thread: the figure from the kit if one is given, else drawn.</summary>
    private static PaintedFigure PaintWith(FigureKey key, PeopleKit? kit) => kit is null ? PersonPainter.Paint(key) : PersonPainter.FromTheKit(key, kit);

    /// <summary>The figure the map shows for a key, now.</summary>
    internal PaintedFigure PaintOf(FigureKey key) => PaintWith(key, KitFor(key));

    private static PartPixels? ReadKitPart(string name)
    {
        string at = $"{PeopleKitAt}{name}.png";
        if (!ResourceLoader.Exists(at) || ResourceLoader.Load<Image>(at, null, ResourceLoader.CacheMode.Ignore) is not Image image)
        {
            return null;
        }

        using (image)
        {
            if (image.GetFormat() != Image.Format.Rgba8)
            {
                image.Convert(Image.Format.Rgba8);
            }

            return new PartPixels(image.GetWidth(), image.GetHeight(), image.GetData());
        }
    }
}
