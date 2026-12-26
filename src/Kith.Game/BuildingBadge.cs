using Godot;
using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

/// <summary>
/// ⭐⭐ A BADGE OVER A BUILDING, IN PLACE OF THE RINGS (A640, `specs/awaiting-paint.md §7`; Joe: <i>"i want to replace the buildings
/// with no room or missing resource markers with above-the-building icons, not unlike villager illness"</i>, and <i>"A for all"</i>
/// on the mocks): a round of paper with a point below, painted (`textures/ui/icons/badges/`). One picture a kind of reason
/// (<see cref="IdleKind"/>, D1396), one for a full store; for a good that is missing or kept back, that good's own icon with a red mark.
/// </summary>
/// <param name="Picture">The painting's name in the <c>badges</c> set.</param>
/// <param name="Good">The good its picture shows, by its name in the data, or null.</param>
/// <param name="Chip">That good's colour, for a modder's good with no icon.</param>
internal readonly record struct BuildingBadge(string Picture, string? Good = null, Color Chip = default)
{
    internal const string Set = "badges", FullPicture = "full", MissingPicture = "missing", RedMark = "red-mark";

    /// <summary>The painting's side; its point's tip, and the middle and side of the room a good's icon has, in its pixels.</summary>
    internal const float Cell = 256f, TipX = 128f, TipY = 249.6f;

    private const float GoodX = 122f, GoodY = 108f, GoodSide = 138f, MarkX = 148f, MarkY = 116f, MarkSide = 104f;

    /// <summary>A store with no room left.</summary>
    internal static readonly BuildingBadge Full = new(FullPicture);

    /// <summary>The painting for each kind of reason.</summary>
    internal static string PictureOf(IdleKind kind) => kind switch
    {
        IdleKind.FallenIn => "fallen-in",
        IdleKind.NobodyWorksHere => "nobody",
        IdleKind.NoGround => "no-ground",
        IdleKind.EnoughAlready => "enough",
        IdleKind.WaitingOutTheWinter => "winter",
        IdleKind.HarvestStanding => "harvest",
        IdleKind.GoodMissing or IdleKind.KeptForTheVillage => MissingPicture,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "a reason with no badge"),
    };

    /// <summary>The badge for why a workplace stopped.</summary>
    internal static BuildingBadge Of(SimWorld world, IdleReason reason) => reason.Good is Goods good
        ? new(PictureOf(reason.Kind), world.GoodsCatalog.NameOf(good), GoodsPalette.ColourOf(good))
        : new(PictureOf(reason.Kind));

    /// <summary>Pure: where a badge this wide goes for its point to touch here.</summary>
    internal static Rect2 WithItsPointAt(Vector2 tip, float wide) =>
        new(tip - (new Vector2(TipX, TipY) * (wide / Cell)), new Vector2(wide, wide));

    private static readonly Dictionary<(string Set, string Name), CanvasTexture?> Paintings = new();

    /// <summary>A painting as it is drawn here: through its mipmaps whatever the canvas does, for 256 px come down to 41.</summary>
    private static CanvasTexture? Painting(string set, string name)
    {
        if (!Paintings.TryGetValue((set, name), out CanvasTexture? held))
        {
            held = UiIcons.Find(set, name) is Texture2D file
                ? new CanvasTexture { DiffuseTexture = file, TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps }
                : null;
            Paintings[(set, name)] = held;
        }

        return held;
    }

    /// <summary>The badge drawn into this rectangle.</summary>
    internal void Draw(CanvasItem on, Rect2 into, Color tint)
    {
        if (Painting(Set, Picture) is { } paper)
        {
            on.DrawTextureRect(paper, into, false, tint);
        }

        if (Good is not string good)
        {
            return;
        }

        float s = into.Size.X / Cell;
        var middle = into.Position + (new Vector2(GoodX, GoodY) * s);
        if (Painting("goods", good) is { } icon)
        {
            on.DrawTextureRect(icon, new Rect2(middle - (Vector2.One * GoodSide * s / 2f), Vector2.One * GoodSide * s), false, tint);
        }
        else
        {
            on.DrawCircle(middle, GoodSide * s * 0.4f, Chip * tint);
        }

        if (Painting(Set, RedMark) is { } mark)
        {
            on.DrawTextureRect(mark, new Rect2(into.Position + (new Vector2(MarkX, MarkY) * s), Vector2.One * MarkSide * s), false, tint);
        }
    }

    /// <summary>The picture a Settings tick wears before its words — the badges that tick turns on — or null for any other tick.</summary>
    internal static string? OnTheTick(string key) => key switch
    {
        "full_markers" => FullPicture,
        "idle_markers" => "cannot-work",
        Main.EnoughMarkersToggle => PictureOf(IdleKind.EnoughAlready),
        _ => null,
    };

    /// <summary>How wide a tick's badge is, logical px.</summary>
    internal const int TickPixels = 26;

    /// <summary>Put a tick's badge on it, if it has one.</summary>
    internal static void Dress(CheckBox box, string key)
    {
        if (OnTheTick(key) is string picture && UiIcons.Find(Set, picture) is Texture2D badge)
        {
            box.Icon = badge;
            box.TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps;
            box.AddThemeConstantOverride("icon_max_width", TickPixels);
        }
    }
}
