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

    /// <summary>The sheet's pixels to one length of the beast, and where the feet stand across a pose's cell on most kinds.</summary>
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
    /// One painted kind: its sheet's name, one pose's cell in the sheet's pixels, the feet's height down the cell, its length against
    /// the drawn one's (matched by height and length to the drawn kind beside the boar, A552), and the feet's place across the cell.
    /// </summary>
    internal readonly record struct PaintedKind(string Name, int CellWide, int CellTall, float FeetY, float Length, float FeetX = BeastFeetX);

    /// <summary>The boar: long and low, the bristles up its spine, a pale snout and a tusk.</summary>
    internal static readonly PaintedKind PaintedBoar = new("boar", 288, 150, 134.4f, 1.1f);

    /// <summary>The cow: cream with brown patches, short horns.</summary>
    internal static readonly PaintedKind PaintedCow = new("cow", 320, 195, 177.6f, 1.04f);

    /// <summary>The deer, and the hart with his antlers (one in three, by its seed, as the drawn ones).</summary>
    internal static readonly PaintedKind PaintedDeer = new("deer", 360, 300, 288f, 0.9f), PaintedHart = new("hart", 384, 350, 336f, 0.9f);

    /// <summary>The sheep in its fleece, and shorn.</summary>
    internal static readonly PaintedKind PaintedSheep = new("sheep", 288, 160, 148.8f, 1.1f), PaintedShorn = new("shorn", 288, 160, 148.8f, 1.1f);

    /// <summary>The pig, pink, and one in three spotted.</summary>
    internal static readonly PaintedKind PaintedPig = new("pig", 288, 150, 134.4f, 1.12f), PaintedSpotted = new("spotted", 288, 150, 134.4f, 1.12f);

    /// <summary>The goat in its three coats, as <see cref="GoatOf"/> gives them: tan, white, dark.</summary>
    internal static readonly PaintedKind[] PaintedGoats =
    {
        new("goat", 288, 200, 192f, 1.12f), new("goat_white", 288, 200, 192f, 1.12f), new("goat_dark", 288, 200, 192f, 1.12f),
    };

    /// <summary>The hen in her three plumages, as <see cref="HenPlumageOf"/> gives them: russet, white, speckled grey.</summary>
    internal static readonly PaintedKind[] PaintedHens =
    {
        new("hen", 288, 250, 244.8f, 0.93f), new("hen_white", 288, 250, 244.8f, 0.93f), new("hen_grey", 288, 250, 244.8f, 0.93f),
    };

    /// <summary>The rabbit: sitting is the first pose, mid-hop the second.</summary>
    internal static readonly PaintedKind PaintedRabbit = new("rabbit", 352, 235, 228f, 1.14f, 168f);

    /// <summary>The mallards: the feet line is the waterline under the body.</summary>
    internal static readonly PaintedKind PaintedDrake = new("drake", 352, 190, 148.8f, 1.03f, 168f), PaintedDuck = new("duck", 352, 190, 148.8f, 1.03f, 168f);

    /// <summary>The crow on the ground and at a carcass, 0.42 of a tile to its cell; and the chick, half that (A639). Both stand, step and peck.</summary>
    internal static readonly PaintedKind PaintedCrow = new("crow", 256, 256, 225f, 1.427f, 128f), PaintedChick = new("chick", 256, 256, 225f, 0.713f, 128f);

    /// <summary>How far off the ground a rabbit is drawn mid-hop (its lift, 0 to 1) before it is painted stretched out.</summary>
    internal const float RabbitHopsAbove = 0.15f;

    /// <summary>The drawn lengths, in tiles, of the kinds with no look row: the cow, the deer, the hen, the rabbit and the mallards.</summary>
    internal const float CowLength = 0.52f, DeerLength = 0.46f, SmallGameLength = 0.24f;

    private readonly Dictionary<string, Texture2D[]> _beastPoses = new();

    /// <summary>
    /// Pure: the kind a look is painted as, by the parts only it has — the young as the grown (<see cref="Young"/> keeps them); null for
    /// a look still drawn (Tobin's draught oxen, A552: the yoke, the pole and the horns are drawn on the drawn ox's head).
    /// </summary>
    internal static PaintedKind? PaintedKindOf(BeastLook look) => look switch
    {
        { Crest: not null } => PaintedBoar,
        { CurlTail: not null } => look.Spot is null ? PaintedPig : PaintedSpotted,
        { Horns: not null } => GoatCoatOf(look.Hide) is int coat ? PaintedGoats[coat] : null,
        _ when ReferenceEquals(look, Sheep) => PaintedSheep,
        _ when ReferenceEquals(look, ShornSheep) => PaintedShorn,
        _ => null,
    };

    /// <summary>Pure: which of <see cref="GoatOf"/>'s coats a hide is; null for none.</summary>
    private static int? GoatCoatOf(Color hide)
    {
        int at = System.Array.IndexOf(GoatCoats, hide);
        return at < 0 ? null : at;
    }

    /// <summary>Pure: the hen painted for a plumage <see cref="HenPlumageOf"/> gives; null for none.</summary>
    internal static PaintedKind? PaintedHenOf(Color plumage)
    {
        int at = System.Array.IndexOf(HenPlumage, plumage);
        return at < 0 ? null : PaintedHens[at];
    }

    /// <summary>Pure: the deer painted for a seed — a hart one in three, as the drawn deer's antlers.</summary>
    internal static PaintedKind PaintedDeerOf(uint seed) => seed % 3 == 0 ? PaintedHart : PaintedDeer;

    /// <summary>Pure: the pose a beast is in — grazing, or walking on the step its legs' phase gives.</summary>
    internal static BeastPose PaintedPoseOf(bool grazing, float step) =>
        grazing ? BeastPose.Graze : Mathf.Sin(step * Mathf.Tau) >= 0f ? BeastPose.Step : BeastPose.OtherStep;

    /// <summary>Pure: a hen's pose — pecking while she grazes, her head down three dips a stride as the drawn hen's; walking, by the gait.</summary>
    internal static BeastPose PaintedHenPoseOf(bool grazing, float step) =>
        grazing ? (Mathf.Sin(step * Mathf.Tau * 3f) > 0f ? BeastPose.Graze : BeastPose.Step) : PaintedPoseOf(false, step);

    /// <summary>
    /// A painted beast with its feet at <paramref name="feet"/> (screen), <paramref name="length"/> tiles long, facing −1 left or +1
    /// right; false, having drawn nothing, when its sheet is missing.
    /// </summary>
    private bool DrawThePaintedBeast(PaintedKind kind, Vector2 feet, float facing, bool grazing, float step, float length) =>
        DrawThePaintedBeast(kind, feet, facing, PaintedPoseOf(grazing, step), length);

    /// <summary>
    /// A painted beast in a pose: <paramref name="shown"/> its share faded in, <paramref name="shadow"/> false for one that draws its own
    /// (the rabbit's shrinks as it hops, the fowl's is its reflection), <paramref name="lift"/> the screen pixels it is off the ground.
    /// </summary>
    private bool DrawThePaintedBeast(PaintedKind kind, Vector2 feet, float facing, BeastPose pose, float length, float shown = 1f, bool shadow = true, float lift = 0f)
    {
        Texture2D[] poses = ThePosesOf(kind);
        if (poses.Length == 0)
        {
            return false;
        }

        float u = _pixelsPerTile, len = length * kind.Length * BeastPaintedSize * u;
        if (shadow)
        {
            PenFill(Ellipse(feet + new Vector2(0f, u * 0.01f), len * 0.36f, u * 0.035f, 12), AtNight(new Color(0.16f, 0.12f, 0.08f, 0.22f * shown)));
        }

        // What the pen holds goes down first, so this beast lies over what was drawn before it, as a drawn one would.
        PenGivesWay();
        float s = len / BeastPaintedUnit;
        bool left = facing < 0f;
        float fromLeft = left ? kind.CellWide - kind.FeetX : kind.FeetX;
        var rect = new Rect2(feet + new Vector2(0f, -lift) - (new Vector2(fromLeft, kind.FeetY) * s), new Vector2(kind.CellWide, kind.CellTall) * s);
        DrawTextureRect(poses[((int)pose * 2) + (left ? 1 : 0)], rect, tile: false, modulate: new Color(1f, 1f, 1f, shown));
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
