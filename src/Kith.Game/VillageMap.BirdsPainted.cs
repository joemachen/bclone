using Godot;

namespace Kith.Game;

/// <remarks>
/// ⭐ THE BIRDS, PAINTED (A639, <c>specs/skies.md §2.5</c>; Joe: <i>"are ALL of the birds in the game painted?"</i>, then <i>"A for all"</i> on
/// sheets 31–36). The geese, the small flocks, the crows and the ducks in the air are painted from above, heading up the sheet: three
/// places of the beat across, and under each its own shape, white and softened, for the shadow it throws. The crow on the ground and the
/// chick are painted side-on in three poses and drawn as the other beasts are (<see cref="DrawThePaintedBeast(PaintedKind, Vector2, float, BeastPose, float, float, bool, float)"/>).
/// ⛔ View only: where a bird is, and when it flies, are as they were.
/// </remarks>
public partial class VillageMap
{
    /// <summary>One bird in the air: its sheet's name, and its wingspan — in tiles, and the least and most pixels it is drawn.</summary>
    internal readonly record struct PaintedBird(string Name, float Tiles, float Least, float Most)
    {
        /// <summary>The wingspan on screen at a zoom.</summary>
        internal float Span(float pixelsPerTile) => Mathf.Clamp(Tiles * pixelsPerTile, Least, Most);
    }

    /// <summary>The birds in the air, each a little larger than it was drawn (Joe's pick, sheet 36).</summary>
    internal static readonly PaintedBird GooseAloft = new("goose_aloft", 0.72f, 14f, 36f), SongbirdAloft = new("songbird_aloft", 0.46f, 11f, 23f),
        CrowAloft = new("crow_aloft", 0.5f, 11f, 25f), DrakeAloft = new("drake_aloft", 0.64f, 12f, 31f), DuckAloft = new("duck_aloft", 0.64f, 12f, 31f);

    /// <summary>A sheet's cell, in its pixels, and how much of the cell's width the spread wings fill.</summary>
    internal const int BirdCell = 256;

    /// <summary>See <see cref="BirdCell"/>.</summary>
    internal const float BirdSpanOfCell = 900f / 1024f;

    private readonly Dictionary<string, Texture2D?> _birdSheets = new();

    /// <summary>Pure: which of a sheet's three wing places a beat's phase shows: level, up, level, pressed down.</summary>
    internal static int WingsAt(float beat) => (int)Mathf.PosMod(beat / Mathf.Tau * 4f, 4f) switch
    {
        1 => 1,
        3 => 2,
        _ => 0,
    };

    /// <summary>A bird in the air at <paramref name="at"/> (screen), flying <paramref name="way"/>, <paramref name="shows"/> its share faded in.</summary>
    private void DrawABirdAloft(PaintedBird bird, Vector2 at, Vector2 way, float beat, float shows) =>
        DrawABirdsCell(bird, at, way, WingsAt(beat), 0, new Color(1f, 1f, 1f, shows));

    /// <summary>The shadow it throws, <paramref name="high"/> tiles off along the light: the same wings, in the sky's shadow at <paramref name="strength"/>.</summary>
    private void DrawABirdsShadow(PaintedBird bird, Vector2 at, Vector2 way, float beat, float high, float strength) =>
        DrawABirdsCell(bird, at + (SkyShadowWay * high * _pixelsPerTile), way, WingsAt(beat), 1, AtNight(SkyShadow with { A = strength }));

    private void DrawABirdsCell(PaintedBird bird, Vector2 at, Vector2 way, int across, int down, Color tint)
    {
        if (TheSheetOf(bird) is not Texture2D sheet)
        {
            return;
        }

        PenGivesWay();
        float side = bird.Span(_pixelsPerTile) / BirdSpanOfCell;
        DrawSetTransform(at, way.Angle() + (Mathf.Pi / 2f), Vector2.One);
        DrawTextureRectRegion(sheet, new Rect2(-side / 2f, -side / 2f, side, side), new Rect2(across * BirdCell, down * BirdCell, BirdCell, BirdCell), tint);
        DrawSetTransformMatrix(Transform2D.Identity);
    }

    /// <summary>A bird's sheet, with the small sizes it is drawn at made once and kept; null, and said once, if there is none.</summary>
    private Texture2D? TheSheetOf(PaintedBird bird)
    {
        if (_birdSheets.TryGetValue(bird.Name, out Texture2D? kept))
        {
            return kept;
        }

        string at = $"{BeastSheetsAt}{bird.Name}.png";
        if (!ResourceLoader.Exists(at) || GD.Load<Texture2D>(at)?.GetImage() is not Image sheet)
        {
            GD.PushError($"birds: the painting {at} is missing; the bird is not drawn");
            return _birdSheets[bird.Name] = null;
        }

        if (sheet.IsCompressed())
        {
            sheet.Decompress();
        }

        sheet.GenerateMipmaps();
        return _birdSheets[bird.Name] = new CanvasTexture { DiffuseTexture = ImageTexture.CreateFromImage(sheet), TextureFilter = TextureFilterEnum.LinearWithMipmaps };
    }

    /// <summary>A crow on the ground, its body at <paramref name="at"/>, pecking and shifting its feet on the people's clock.</summary>
    private void DrawACrow(Vector2 at, float facing, float t, float shows)
    {
        BeastPose pose = Mathf.Sin(t * 3f) > 0.35f ? BeastPose.Graze : Mathf.Sin(t * 1.3f) > 0.5f ? BeastPose.OtherStep : BeastPose.Step;
        DrawThePaintedBeast(PaintedCrow, at + new Vector2(0f, 0.045f * _pixelsPerTile), facing, pose, SmallGameLength, shows);
    }
}
