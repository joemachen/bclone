using Godot;

namespace Kith.Game;

/// <remarks>
/// ⭐ THE FELLED TRUNK AND THE BERRY BUSH PAINTED (A560, <c>specs/larkspur-art.md §2</c>; Joe's Larkspur question, <i>"tree trunks (when
/// they are felled) - are those painted watercolor images? if not, should they be?"</i> and <i>"berries need to be painted w/ watercolor
/// still, right?"</i>; his answer to the plan, <i>"All as recommended"</i>: the trunk and the berries first).
/// <para>
/// Two Photoshop paintings in the medieval watercolour hand (<c>D:/Projects/brushes/larkspur/ps/things.jsx</c>): <b>the trunk</b>, 512 × 64,
/// lying along its length with its sawn foot's pale face at the left, rough bark, two lopped stubs near the top end and a soft shadow
/// (<c>textures/trees/trunk.png</c>); <b>the bush</b>, 256 square, a bramble from above, eight lobed leafy clumps with red berries and a
/// shadow down and to the right (<c>textures/trees/berry_bush.png</c>). Both mipmapped.
/// </para>
/// <para>
/// <b>The trunk</b> replaces A27's two tapered strokes in a fall (<see cref="DrawTheTreeMotion"/>): one quad from the foot to the tip
/// the fall gives, the painting's foot on the foot and its top end on the tip, so it lengthens as the tree tips over and lies under the
/// crown that falls with it; the same alpha. <b>The bush</b> replaces A298's three clumps and six berry discs: one sprite where each
/// patch is, mirrored by the patch's own number, meshed with the chunk on the terrain counter as the discs are (D366), never a frame.
/// With the watercolour off, or a painting missing (said once, loudly), the drawn ones as ever.
/// </para>
/// </remarks>
public partial class VillageMap
{
    /// <summary>Where the paintings are.</summary>
    internal const string TrunkPaintingAt = "res://textures/trees/trunk.png", BushPaintingAt = "res://textures/trees/berry_bush.png";

    /// <summary>Where along the trunk's painting its foot (the sawn face's middle) and its top end sit, as shares of its length.</summary>
    internal const float TrunkFootU = 58f / 1024f, TrunkTopU = 1000f / 1024f;

    /// <summary>The trunk's painting is this wide on the map, in tiles: its foot, 96 of its 128 pixels across, as wide as A27's trunk.</summary>
    internal const float TrunkPaintedWide = TrunkWidth * 128f / 96f;

    /// <summary>A painted bush's half-size on the map, in tiles: the leaves about half a tile across, as A298's clumps were.</summary>
    internal const float BushPaintedHalf = 0.36f;

    private static Texture2D? _trunkPainting, _bushPainting;
    private static bool _trunkAndBushLoaded;

    private readonly MeshBuilder _berrySprites = new();
    private readonly MeshBuilder _paintedTrunks = new();
    private readonly ArrayMesh _paintedTrunksMesh = new();

    /// <summary>The paintings, loaded once; a missing one is said once (METHODOLOGY §4) and leaves the drawn one to draw.</summary>
    private static (Texture2D? Trunk, Texture2D? Bush) TrunkAndBush()
    {
        if (!_trunkAndBushLoaded)
        {
            _trunkAndBushLoaded = true;
            _trunkPainting = LoadIfThere(TrunkPaintingAt);
            _bushPainting = LoadIfThere(BushPaintingAt);
            if (_trunkPainting is null || _bushPainting is null)
            {
                GD.PushError($"[art] the felled trunk or the berry bush is not painted ({TrunkPaintingAt}: {_trunkPainting is not null}, {BushPaintingAt}: {_bushPainting is not null}) — drawn as before");
            }
        }

        return (_trunkPainting, _bushPainting);
    }

    /// <summary>Whether a fall's trunk is painted now: the watercolour on and the painting there.</summary>
    private bool PaintsTheTrunks => _watercolour && TrunkAndBush().Trunk is not null;

    /// <summary>Whether the berry bushes are painted now: the watercolour on and the painting there.</summary>
    private bool PaintsTheBerries => _watercolour && TrunkAndBush().Bush is not null;

    /// <summary>
    /// Pure: the painted trunk's quad for a trunk from <paramref name="foot"/> to <paramref name="tip"/> — its four corners, the foot's
    /// two first — stretched so the painting's foot lands on the foot and its top end on the tip; none for a trunk with no length.
    /// </summary>
    internal static Vector2[]? PaintedTrunkCorners(Vector2 foot, Vector2 tip)
    {
        Vector2 along = tip - foot;
        float length = along.Length();
        if (length < 1e-4f)
        {
            return null;
        }

        Vector2 dir = along / length, side = new Vector2(-dir.Y, dir.X) * (TrunkPaintedWide / 2f);
        float perU = length / (TrunkTopU - TrunkFootU);
        Vector2 start = foot - (dir * (TrunkFootU * perU)), end = tip + (dir * ((1f - TrunkTopU) * perU));
        return new[] { start - side, start + side, end + side, end - side };
    }

    /// <summary>One fall's painted trunk laid into <see cref="_paintedTrunks"/>, at <paramref name="alpha"/>.</summary>
    private void LayThePaintedTrunk(Vector2 foot, Vector2 tip, float alpha)
    {
        if (PaintedTrunkCorners(foot, tip) is not Vector2[] c)
        {
            return;
        }

        _paintedTrunks.TexturedQuad(c[0], c[1], c[2], c[3], new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f), Colors.White with { A = alpha });
    }

    /// <summary>The painted trunks laid this frame, drawn with their painting.</summary>
    private void DrawThePaintedTrunks(Rid canvas, Transform2D toScreen)
    {
        _paintedTrunksMesh.ClearSurfaces();
        _paintedTrunks.AddSurfaceTo(_paintedTrunksMesh);
        if (_paintedTrunksMesh.GetSurfaceCount() > 0 && TrunkAndBush().Trunk is Texture2D trunk)
        {
            RenderingServer.CanvasItemAddMesh(canvas, _paintedTrunksMesh.GetRid(), toScreen, Colors.White, trunk.GetRid());
        }
    }

    /// <summary>One patch's painted bush, a sprite on its tile, mirrored by its own number.</summary>
    private static void PaintedBush(MeshBuilder into, Vector2 home, uint seed) =>
        into.SpriteFrom(home + new Vector2(0.02f, 0.03f), BushPaintedHalf, 0f, 0f, 1f, 1f, mirrored: (seed & 1u) == 1u);

    /// <summary>
    /// The probe's <c>trunk and bush:</c> line (A560): both paintings there, their sizes and mipmaps; a trunk's quad puts the painting's
    /// foot on the foot and its top end on the tip, straight along it and the painting's width across; a trunk of no length lays none;
    /// a bush is one sprite on its tile.
    /// </summary>
    internal static string TheTrunkAndBushHold()
    {
        var faults = new List<string>();
        (Texture2D? trunk, Texture2D? bush) = TrunkAndBush();
        if (trunk is null || trunk.GetWidth() != 512 || trunk.GetHeight() != 64 || trunk.GetImage() is not Image { } t || !t.HasMipmaps())
        {
            faults.Add($"the trunk's painting is {(trunk is null ? "missing" : $"{trunk.GetWidth()} × {trunk.GetHeight()}, mipmaps {trunk.GetImage()?.HasMipmaps()}")}, want 512 × 64 mipmapped");
        }

        if (bush is null || bush.GetWidth() != 256 || bush.GetHeight() != 256 || bush.GetImage() is not Image { } b || !b.HasMipmaps())
        {
            faults.Add($"the bush's painting is {(bush is null ? "missing" : $"{bush.GetWidth()} × {bush.GetHeight()}, mipmaps {bush.GetImage()?.HasMipmaps()}")}, want 256 square mipmapped");
        }

        var foot = new Vector2(3f, 4f);
        var tip = new Vector2(3f, 5.5f);
        if (PaintedTrunkCorners(foot, tip) is not Vector2[] c)
        {
            faults.Add("a trunk with length laid no quad");
        }
        else
        {
            float length = c[0].DistanceTo(c[3]);
            Vector2 footOnIt = c[0].Lerp(c[1], 0.5f).Lerp(c[3].Lerp(c[2], 0.5f), TrunkFootU);
            Vector2 tipOnIt = c[0].Lerp(c[1], 0.5f).Lerp(c[3].Lerp(c[2], 0.5f), TrunkTopU);
            if (footOnIt.DistanceTo(foot) > 1e-4f || tipOnIt.DistanceTo(tip) > 1e-4f)
            {
                faults.Add($"the painting's foot lands at {footOnIt} and its top at {tipOnIt}, not {foot} and {tip}");
            }

            if (Mathf.Abs(c[0].DistanceTo(c[1]) - TrunkPaintedWide) > 1e-4f || Mathf.Abs(c[0].X - c[3].X - (c[1].X - c[2].X)) > 1e-4f || length < 1.5f)
            {
                faults.Add("the trunk's quad is not the painting's width across and straight along the trunk");
            }
        }

        if (PaintedTrunkCorners(foot, foot) is not null)
        {
            faults.Add("a trunk of no length laid a quad");
        }

        var one = new MeshBuilder();
        PaintedBush(one, new Vector2(5f, 5f), 7u);
        if (one.VertexCount != 6)
        {
            faults.Add($"a bush laid {one.VertexCount} vertices, not one sprite's six");
        }

        return faults.Count == 0
            ? "[widths] trunk and bush: ✅ the felled trunk painted, 512 × 64, its sawn foot on the foot and its top end on the tip, as wide as the trunk was; the berry bush painted, 256 square, one sprite a patch"
            : "[widths] trunk and bush: ⛔ " + string.Join("; ", faults);
    }
}
