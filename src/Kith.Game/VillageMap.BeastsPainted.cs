using Godot;

namespace Kith.Game;

/// <remarks>
/// ⭐ THE ANIMALS, PAINTED (A550, <c>specs/beasts-painted.md</c>; Joe: <i>"compared to the other animals, those boars look awful haha. can we
/// put all animals through the medieval watercolor treatment process?"</i>). Each kind is one sheet painted in Photoshop: three poses across —
/// a step, the other step, grazing — side-on, facing right, the feet in one place on every kind (<see cref="BeastFeetX"/>, the kind's
/// <see cref="PaintedKind.FeetY"/>). Each pose is cut out of its sheet once, and once more turned to face left, and kept.
/// <para>
/// One length of the beast is <see cref="BeastPaintedUnit"/> of the sheet's pixels, so a painted kind is drawn at the size its look gives
/// (<see cref="BeastLook.Len"/>), × its own <see cref="PaintedKind.Length"/> and <see cref="BeastPaintedSize"/> — the drawn beasts were
/// a thin pen round a bare shape, and a painting the same length reads smaller. A kind with no sheet, or a sheet that will not load, is
/// drawn as before. ⛔ View only.
/// </para>
/// </remarks>
public partial class VillageMap
{
    /// <summary>Where the sheets are: one PNG a kind, named for it.</summary>
    internal const string BeastSheetsAt = "res://textures/animals/";

    /// <summary>The sheet's pixels to one length of the beast, and where the feet stand across a pose's cell.</summary>
    internal const float BeastPaintedUnit = 240f, BeastFeetX = 139.2f;

    /// <summary>How much bigger than its drawn length a painted beast is drawn (A550: matched by eye beside the people and trees).</summary>
    internal const float BeastPaintedSize = 1.15f;

    /// <summary>The poses across a sheet, in its order.</summary>
    internal enum BeastPose
    {
        Step,
        OtherStep,
        Graze,
    }

    /// <summary>
    /// One painted kind: its sheet's name, one pose's cell in the sheet's pixels, the feet's height down the cell, and its length
    /// against the look's.
    /// </summary>
    internal readonly record struct PaintedKind(string Name, int CellWide, int CellTall, float FeetY, float Length);

    /// <summary>The boar: long and low, the bristles up its spine, a pale snout and a tusk.</summary>
    internal static readonly PaintedKind PaintedBoar = new("boar", 288, 150, 134.4f, 1.1f);

    private readonly Dictionary<string, Texture2D[]> _beastPoses = new();

    /// <summary>Pure: the kind a look is painted as; null for a look still drawn.</summary>
    internal static PaintedKind? PaintedKindOf(BeastLook look) => ReferenceEquals(look, Boar) ? PaintedBoar : null;

    /// <summary>Pure: the pose a beast is in — grazing, or walking on the step its legs' phase gives.</summary>
    internal static BeastPose PaintedPoseOf(bool grazing, float step) =>
        grazing ? BeastPose.Graze : Mathf.Sin(step * Mathf.Tau) >= 0f ? BeastPose.Step : BeastPose.OtherStep;

    /// <summary>
    /// A painted beast with its feet at <paramref name="feet"/> (screen), <paramref name="length"/> tiles long, facing −1 left or +1
    /// right; false, having drawn nothing, when its sheet is missing.
    /// </summary>
    private bool DrawThePaintedBeast(PaintedKind kind, Vector2 feet, float facing, bool grazing, float step, float length, float shown = 1f)
    {
        Texture2D[] poses = ThePosesOf(kind);
        if (poses.Length == 0)
        {
            return false;
        }

        // What the pen holds goes down first, so this beast lies over what was drawn before it, as a drawn one would.
        PenGivesWay();
        float u = _pixelsPerTile, len = length * kind.Length * BeastPaintedSize * u;
        DrawColoredPolygon(Ellipse(feet + new Vector2(0f, u * 0.01f), len * 0.36f, u * 0.035f, 12), AtNight(new Color(0.16f, 0.12f, 0.08f, 0.22f * shown)));

        float s = len / BeastPaintedUnit;
        bool left = facing < 0f;
        float fromLeft = left ? kind.CellWide - BeastFeetX : BeastFeetX;
        var rect = new Rect2(feet - (new Vector2(fromLeft, kind.FeetY) * s), new Vector2(kind.CellWide, kind.CellTall) * s);
        DrawTextureRect(poses[((int)PaintedPoseOf(grazing, step) * 2) + (left ? 1 : 0)], rect, tile: false, modulate: new Color(1f, 1f, 1f, shown));
        return true;
    }

    /// <summary>A kind's poses, each facing right and then left, cut out of its sheet the first time it is drawn; none if there is no sheet.</summary>
    private Texture2D[] ThePosesOf(PaintedKind kind)
    {
        if (_beastPoses.TryGetValue(kind.Name, out Texture2D[]? poses))
        {
            return poses;
        }

        string at = $"{BeastSheetsAt}{kind.Name}.png";
        if (!ResourceLoader.Exists(at) || GD.Load<Texture2D>(at)?.GetImage() is not Image sheet)
        {
            GD.PushError($"beasts: the painting {at} is missing; the {kind.Name} is drawn");
            return _beastPoses[kind.Name] = System.Array.Empty<Texture2D>();
        }

        if (sheet.IsCompressed())
        {
            sheet.Decompress();
        }

        sheet.ClearMipmaps();
        poses = new Texture2D[6];
        for (int i = 0; i < poses.Length; i++)
        {
            using Image pose = sheet.GetRegion(new Rect2I(i / 2 * kind.CellWide, 0, kind.CellWide, kind.CellTall));
            if (i % 2 == 1)
            {
                pose.FlipX();
            }

            pose.GenerateMipmaps();
            poses[i] = new CanvasTexture { DiffuseTexture = ImageTexture.CreateFromImage(pose), TextureFilter = TextureFilterEnum.LinearWithMipmaps };
        }

        return _beastPoses[kind.Name] = poses;
    }
}
