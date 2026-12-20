using Godot;
using Kith.Sim.World;

namespace Kith.Game;

/// <remarks>
/// ⭐ THE MINSTREL, PAINTED (A537, `specs/minstrels-and-bonfire.md §5.1`; Joe: <i>"paint in photoshop and use the watercolor
/// style"</i>, <i>"the medieval watercolor style"</i>). One traveller, always the same, so one sheet painted by hand and not a figure made up from an id: a tunic in two halves of
/// teal and saffron with a cut hem, hose the other way about, a broad hat with a long pale plume, and a lute — on the back while they walk,
/// across the body at the tavern's door. Nobody in the village wears two colours, a plume or a lute.
/// <para>
/// On the villagers' own proportions (<see cref="PersonPainter"/>'s canvas, the feet in the same place), so they stand, step, take the
/// night and lie down their shadow exactly as everybody else does. ⛔ View only; each pose cut out of the sheet once and kept.
/// </para>
/// </remarks>
public partial class VillageMap
{
    /// <summary>The sheet: five poses across, two down — two steps toward us, two away, two from the side; then four of the playing.</summary>
    internal const string MinstrelSheetAt = "res://textures/people/minstrel.png";

    /// <summary>How tall the minstrel is painted, in pixels, and one pose's cell.</summary>
    internal const int MinstrelPaintedTall = 128, MinstrelCellWide = 218, MinstrelCellTall = 200, MinstrelAcross = 5, MinstrelPoses = 10;

    /// <summary>One strum down and up with the hand low on the neck, and one with it high.</summary>
    internal const float StrumsSeconds = 2.4f;

    /// <summary>A song, and the breath after it, when the minstrel stands with the lute held and the hands still.</summary>
    internal const float SongSeconds = 24f, BreathSeconds = 4f;

    private PersonCache?[]? _minstrelPoses;

    /// <summary>
    /// Pure: which of the sheet's poses a key is drawn in. Walking, the two steps by the beat; standing at the door, the playing's four;
    /// standing anywhere else, the second step toward us (both feet all but down).
    /// </summary>
    internal static int MinstrelPoseOf(FigureKey key) => key switch
    {
        { Walking: false, Hold: FigureHold.Play } => 6 + (key.Beat & 3),
        { Walking: false } => 1,
        { Pose: FigurePose.Front } => key.Beat & 1,
        { Pose: FigurePose.Back } => 2 + (key.Beat & 1),
        _ => 4 + (key.Beat & 1),
    };

    /// <summary>Pure: the lute is played standing at the tavern's door, between coming and going; on the road it is on their back.</summary>
    internal static FigureHold TheMinstrelsHold(MinstrelVisit? visit, bool walking) =>
        !walking && visit is { Arrived: true, Leaving: false } ? FigureHold.Play : FigureHold.None;

    /// <summary>Pure: the beat of the playing at a moment — down, up, down, up, the hand moved on the neck half way; still between songs.</summary>
    internal static int MinstrelBeatAt(double clock)
    {
        double at = clock % (SongSeconds + BreathSeconds);
        return at >= SongSeconds ? 0 : (int)(at / StrumsSeconds * 4.0) & 3;
    }

    /// <summary>The minstrel's painted pose, or null when the sheet is missing (an ordinary painted person is drawn instead).</summary>
    private PersonCache? TheMinstrelPainted(FigureKey key)
    {
        _minstrelPoses ??= CutOutTheMinstrel();
        int at = MinstrelPoseOf(key);
        return _minstrelPoses.Length == 0 ? null : _minstrelPoses[key.Flip && (at is 4 or 5) ? at + MinstrelPoses - 4 : at];
    }

    /// <summary>Every pose as a texture of its own, the side's two again walking left; none if there is no sheet.</summary>
    private static PersonCache?[] CutOutTheMinstrel()
    {
        if (!ResourceLoader.Exists(MinstrelSheetAt) || GD.Load<Texture2D>(MinstrelSheetAt)?.GetImage() is not Image sheet)
        {
            GD.PushError($"minstrel: the painting {MinstrelSheetAt} is missing");
            return System.Array.Empty<PersonCache?>();
        }

        if (sheet.IsCompressed())
        {
            sheet.Decompress();
        }

        sheet.ClearMipmaps();
        var poses = new PersonCache?[MinstrelPoses + 2];
        for (int i = 0; i < poses.Length; i++)
        {
            bool flip = i >= MinstrelPoses;
            int cell = flip ? i - MinstrelPoses + 4 : i;
            using Image pose = sheet.GetRegion(new Rect2I(
                cell % MinstrelAcross * MinstrelCellWide, cell / MinstrelAcross * MinstrelCellTall, MinstrelCellWide, MinstrelCellTall));
            if (flip)
            {
                pose.FlipX();
            }

            pose.GenerateMipmaps();

            // The figure's measures in the villagers' own painted pixels, so the one scale serves everybody.
            const float k = (float)PersonPainter.BakeHeight / MinstrelPaintedTall;
            float feetX = PersonPainter.FeetFromLeft * MinstrelPaintedTall;
            poses[i] = new PersonCache
            {
                Texture = new CanvasTexture { DiffuseTexture = ImageTexture.CreateFromImage(pose), TextureFilter = TextureFilterEnum.LinearWithMipmaps },
                Figure = new PaintedFigure((int)(MinstrelCellWide * k), (int)(MinstrelCellTall * k), System.Array.Empty<byte>(),
                    (flip ? MinstrelCellWide - feetX : feetX) * k, PersonPainter.FeetFromTop * PersonPainter.BakeHeight),
            };
        }

        return poses;
    }
}
