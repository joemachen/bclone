using Godot;
using Kith.Sim.World;

namespace Kith.Game;

/// <remarks>
/// ⭐ THE QUARRY AND THE MINE PAINTED (A556, <c>specs/pits-painted.md</c>; Joe's Stonebridge notes, 2026-12-20: <i>"what about the mining and quarry
/// pits?"</i>, and the mock of worked stone, rust-red spoil and a stake palisade, at his <i>"All but the cemetery"</i>). With the watercolour on:
/// <list type="bullet">
/// <item>a worked face's floor (D461's fill, traced along the paint) is a painting, not a flat colour — the quarry's worked stone
/// (<see cref="QuarryFloorAt"/>), the mine's rust-red spoil (<see cref="MineFloorAt"/>) — anchored to the valley as the crops are, so a pan
/// never slides it;</item>
/// <item>D613's palisade round a claimed seam is a painted strip of stakes (<see cref="PalisadeAt"/>) along its line instead of the pen's
/// line and its dots, the stakes leaning out a little past the line; a site's, faint, as before.</item>
/// </list>
/// Built with the trace, never a frame. With the watercolour off, the floor's flat colour and the pen's line and posts as ever.
/// ⛔ View only: the claim and the face are the sim's.
/// </remarks>
public partial class VillageMap
{
    /// <summary>The floors: 512 square, repeating both ways.</summary>
    internal const string QuarryFloorAt = "res://textures/ground/floor_quarry.png", MineFloorAt = "res://textures/ground/floor_mine.png";

    /// <summary>How many tiles one repeat of a floor painting covers (the mock's 288 pixels a tile).</summary>
    internal const float FloorTilesPerRepeat = 512f / 288f;

    /// <summary>The palisade: 1024 × 112, the stakes' heads to the top (the claim's side).</summary>
    internal const string PalisadeAt = "res://textures/ground/palisade.png";

    /// <summary>How far the palisade strip reaches inside its line and outside it, in tiles (the mock's 0.26 wide, 0.08 out).</summary>
    internal const float PalisadeInside = 0.05f, PalisadeOutside = 0.21f;

    /// <summary>How long one repeat of the palisade is along its line, in tiles, before it is fitted a whole number of times round.</summary>
    internal const float PalisadeRepeatTiles = 1024f * 0.26f / 112f;

    /// <summary>Each palisade's painted strip in tile space, and how much of it shows (a site's, faint).</summary>
    private readonly List<(Vector2[] Points, Vector2[] Uvs, int[] Indices, float Shows)> _palisadeStrips = new();

    /// <summary>The palisades' lines in <see cref="_zoneOutlines"/>, so the painted map draws the stakes instead.</summary>
    private readonly HashSet<Vector2[]> _palisadeLoops = new(ReferenceEqualityComparer.Instance);

    private CanvasTexture? _quarryFloor, _mineFloor, _palisadePainting;
    private bool _floorsLooked, _palisadeLooked;

    /// <summary>The painted strips round one claim, from its traced lines (sub-tile space, closed), kept beside its outlines.</summary>
    private void KeepThePalisadeStrips(List<Vector2[]> lines, float shows)
    {
        foreach ((Vector2[] points, Vector2[] uvs, int[] indices) in PalisadeStrips(lines))
        {
            _palisadeStrips.Add((points, uvs, indices, shows));
        }
    }

    /// <summary>Pure: a claim's palisade strips in tile space, from its traced lines (sub-tile space, closed), the stakes' heads to the claim's side.</summary>
    internal static List<(Vector2[] Points, Vector2[] Uvs, int[] Indices)> PalisadeStrips(List<Vector2[]> lines)
    {
        List<Vector2[]> inTiles = lines.Select(l => l.Select(p => InTileSpace(p, SubTile.PerTile)).ToArray()).ToList();
        float side = FieldSideOf(inTiles);
        var strips = new List<(Vector2[], Vector2[], int[])>();
        foreach (Vector2[] line in inTiles)
        {
            if (StripAlong(line, closed: true, side, PalisadeInside, PalisadeOutside, PalisadeRepeatTiles) is (Vector2[] points, Vector2[] uvs, int[] indices))
            {
                strips.Add((points, uvs, indices));
            }
        }

        return strips;
    }

    /// <summary>Whether the painted map draws the palisades as stakes: the watercolour on and the painting there.</summary>
    private bool PalisadesPainted => PaintsBuildings && ThePalisadePainting() is not null;

    /// <summary>The palisades painted, with the ground and under the leaves (in <see cref="DrawTheZoneOutlines"/>).</summary>
    private void DrawThePalisades()
    {
        if (_palisadeStrips.Count == 0 || ThePalisadePainting() is not CanvasTexture painting)
        {
            return;
        }

        PenGivesWay();
        foreach ((Vector2[] points, Vector2[] uvs, int[] indices, float shows) in _palisadeStrips)
        {
            RenderingServer.CanvasItemAddTriangleArray(
                GetCanvasItem(), indices, OnScreen(points), new[] { AtNight(Colors.White with { A = shows }) }, uvs, texture: painting.GetRid());
        }
    }

    /// <summary>
    /// A worked face's floor as its painting, at <paramref name="alpha"/>; false if the stage is no face's or the painting is missing (the flat
    /// colour is drawn). The crops' world-anchored UVs (<see cref="CropUvOf"/>), rescaled to the floor's repeat.
    /// </summary>
    private bool LayThePaintedFloor(Rid canvas, Terrain stage, Vector2[] onScreen, Vector2[] cropUvs, int[] indices, float alpha = 1f)
    {
        if (TheFloorPainting(stage) is not CanvasTexture floor)
        {
            return false;
        }

        float rescale = CropTilesPerRepeat / FloorTilesPerRepeat;
        var uvs = new Vector2[cropUvs.Length];
        for (int i = 0; i < uvs.Length; i++)
        {
            uvs[i] = cropUvs[i] * rescale;
        }

        LayTheCrop(canvas, onScreen, uvs, indices, floor, alpha);
        return true;
    }

    /// <summary>The floor painting a face's seam shows — the quarry's stone, the mine's spoil — or null.</summary>
    internal CanvasTexture? TheFloorPainting(Terrain stage)
    {
        if (!_floorsLooked)
        {
            _floorsLooked = true;
            _quarryFloor = ATilePainting(QuarryFloorAt);
            _mineFloor = ATilePainting(MineFloorAt);
        }

        return stage switch
        {
            Terrain.Rock => _quarryFloor,
            Terrain.IronDeposit => _mineFloor,
            _ => null,
        };
    }

    /// <summary>The palisade's stakes, repeating along their line; null (and said once) if missing — the pen's line and posts instead.</summary>
    internal CanvasTexture? ThePalisadePainting()
    {
        if (!_palisadeLooked)
        {
            _palisadeLooked = true;
            _palisadePainting = AStripPainting(PalisadeAt, "pits: the palisade");
        }

        return _palisadePainting;
    }

    private static CanvasTexture? ATilePainting(string at)
    {
        if (!ResourceLoader.Exists(at) || GD.Load<Texture2D>(at) is not Texture2D tile)
        {
            GD.PushError($"pits: the floor {at} is missing; the floor is drawn flat");
            return null;
        }

        return new CanvasTexture { DiffuseTexture = tile, TextureFilter = TextureFilterEnum.LinearWithMipmaps, TextureRepeat = TextureRepeatEnum.Enabled };
    }
}
