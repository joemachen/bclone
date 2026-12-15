using Godot;

namespace Kith.Game;

/// <remarks>
/// ⭐⭐ A PICTURE OF SOMEONE SICK IN BED (A485, <c>specs/sickbed-art.md §12–§13</c>; Joe: <i>"B, picture over roof"</i>, then <i>"yes,
/// build it"</i> to its reading). Over a house somebody lies sick in, in the sick face's place (A321), a small round picture of the bed
/// and the patient in it — the ward's own bed (<see cref="SickBed"/>, A364), fevered, on the ward's floor — with the stool and the
/// remedy jar beside it while a herbalist has tended them (A345's jar, moved into the picture). One bed whoever and however many lie
/// there: at its size two would not read, and the house's card says who. It keeps its size on screen at every zoom and is drawn with
/// the marks over the leaves (A465), as the face was; the roof stays whole, the straw and sprig at the door. The face stays over anyone
/// ill out of doors, and over an infirmary only on the unpainted map (A367). View only; nothing here is kept in the sim or hashed.
/// </remarks>
public partial class VillageMap
{
    /// <summary>The picture's size on screen, in pixels, at every zoom — a size that reads the bed, larger than the face it replaces.</summary>
    internal const float SickPicturePixels = 46f;

    /// <summary>The picture's own scale: a tile of the bed is this many pixels on screen.</summary>
    internal const float SickPicturePpt = 80f;

    private static readonly Color PictureParchment = new("#efe6d0");
    private static readonly Color PictureInk = new("#2a2218");
    private static readonly Color PictureShadow = new(0.16f, 0.12f, 0.08f, 0.3f);
    private static readonly Color FeveredSkin = new("#e8a88a");
    private static readonly Color FeverFlush = new(0.85f, 0.32f, 0.26f, 0.55f);
    private static readonly Color DampCloth = new("#f4f1ea");

    /// <summary>The picture's runs, untended and tended — laid once and kept: nothing in them changes with the village or the zoom.</summary>
    private readonly List<RoofRun>?[] _sickPicture = new List<RoofRun>?[2];

    /// <summary>
    /// ⭐ Pure: the picture, centred on (0, 0) in tiles of <see cref="SickPicturePpt"/> — a shadow, a parchment disc rimmed in the pen,
    /// the ward's floor and its boards, and across it the ward's bed with the patient fevered in it, head to the left; the stool and the
    /// remedy jar below the pillow when <paramref name="tended"/>.
    /// </summary>
    internal static List<RoofPiece> PictureOfTheSickBed(bool tended)
    {
        var pieces = new List<RoofPiece>();
        var k = new YardKit(pieces, new RoofFrame(Vector2.Zero, 0, 1f));
        float r = SickPicturePixels / 2f / SickPicturePpt;
        k.Fill("picture shadow", Oval(new Vector2(r * 0.1f, r * 0.16f), r * 0.98f, r * 0.98f, 0f, 32), PictureShadow);
        k.Fill("picture", Oval(Vector2.Zero, r, r, 0f, 40), PictureParchment);
        float floor = r - (2.5f / SickPicturePpt);
        k.Fill("picture floor", Oval(Vector2.Zero, floor, floor, 0f, 40), WardFloor);
        var boards = new List<Vector2>();
        for (int i = -2; i <= 2; i++)
        {
            float y = i * 0.09f;
            float x = Mathf.Sqrt(Mathf.Max(0f, (floor * floor) - (y * y)));
            boards.Add(new Vector2(-x, y));
            boards.Add(new Vector2(x, y));
        }

        k.Strokes("picture boards", boards, WardBoard with { A = 0.55f }, 0f, 1f);
        SickBed(k, new Vector2(-0.2f, -0.04f), new Vector2(0.2f, -0.04f), 0.4f, 0.24f, WardBlankets[1], taken: true, tended, stoolSide: 1f, fevered: true);
        pieces.Add(new RoofPiece(RoofPieceKind.Line, "picture rim", Oval(Vector2.Zero, r - (1.2f / SickPicturePpt), r - (1.2f / SickPicturePpt), 0f, 40), PictureInk, Width: 1.8f, Closed: true));
        return pieces;
    }

    /// <summary>The picture centred here on screen, <see cref="SickPicturePixels"/> across, from the runs laid once.</summary>
    private void DrawTheSickPicture(Vector2 centre, bool tended)
    {
        List<RoofRun> runs = _sickPicture[tended ? 1 : 0] ??= RoofRuns(PictureOfTheSickBed(tended), SickPicturePpt);
        var place = new Transform2D(0f, new Vector2(SickPicturePpt, SickPicturePpt), 0f, centre);
        Rid canvas = GetCanvasItem();
        foreach (RoofRun run in runs)
        {
            if (run.Mesh.GetSurfaceCount() > 0)
            {
                RenderingServer.CanvasItemAddMesh(canvas, run.Mesh.GetRid(), place, Colors.White);
            }
        }
    }
}
