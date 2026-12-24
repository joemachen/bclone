using Godot;

namespace Kith.Game;

/// <summary>
/// A painted 9-patch drawn at a fraction of its master's pixels (<c>ui-assets.md §1.5</c>, <c>ui-art.md §9.3</c> step 3):
/// the scroll chrome is painted at 2 × (controls at 4 ×) so it stays sharp up to a 4K window, and Godot's own
/// <see cref="StyleBoxTexture"/> draws a texture's pixels 1 : 1 — its corners would land twice their size.
/// </summary>
/// <remarks>
/// <para>
/// <b>How:</b> the patch is laid out at master size over a rectangle <c>1 / Scale</c> times the control's, under a
/// transform that scales it back down, so the corners keep their master proportions and the edges and centre stretch.
/// Its margins are in master pixels, as the spec's tables give them. Drawn through the texture's mipmaps, so a corner
/// read at a tenth of its master size is filtered, not sampled.
/// </para>
/// <para>
/// ⚠️ <b>Its minimum size is its content margins</b> (a <see cref="StyleBox"/> has no other), so a box squeezed below
/// its painted corners draws them overlapping; the windows and bars it skins are never that small.
/// </para>
/// </remarks>
[GlobalClass]
public partial class PaintedPatch : StyleBox
{
    /// <summary>The painted master.</summary>
    [Export]
    public Texture2D? Texture { get; set; }

    /// <summary>Logical pixels per master pixel: 0.5 for the 2 × chrome, 0.25 for the 4 × controls.</summary>
    [Export]
    public float Scale { get; set; } = 0.5f;

    /// <summary>The fixed corners, master pixels: left, top, right, bottom.</summary>
    [Export]
    public Vector4 Margins { get; set; }

    /// <summary>A tint over the painting (a state's, or a hover's warmth).</summary>
    [Export]
    public Color Modulate { get; set; } = Colors.White;

    /// <summary>
    /// Above zero, the painting is drawn only in a band this many logical px tall along the box's foot — a held button's
    /// rubric swash under its label, not stretched over the whole button.
    /// </summary>
    [Export]
    public float Band { get; set; }

    /// <summary>
    /// Logical px the painting reaches past the box on each side (left, top, right, bottom) — paper outside the control's
    /// own rect, so a box whose room cannot grow (the top bar's, A116) still has clear paper past its outermost words.
    /// </summary>
    [Export]
    public Vector4 Outset { get; set; }

    /// <summary>
    /// ⭐ Drawn taller than its master, the painting is lengthened, not stretched (pass 8, A598, Joe: <i>"window heights work properly except
    /// for the background, which stretches the watercolor texture"</i>): its top half and its bottom half drawn as painted, and between them
    /// a band of its middle laid again and again, every other one turned over, so each meets the next on the same row of paper — no seam,
    /// no blotch drawn long. Set on the windows a player drags taller; never on a rule, which is meant to run.
    /// </summary>
    [Export]
    public bool Lengthens { get; set; }

    /// <summary>The tallest band of the middle laid at once, master px: a blotch repeats no closer than this.</summary>
    internal const float LongestBand = 240f;

    /// <summary>
    /// How a master <paramref name="painted"/> px tall is laid down <paramref name="tall"/> px, master px: each piece's top where drawn, its
    /// height, the master's row it starts at, and whether it is turned over. Empty when it needs no lengthening. Never a piece drawn at
    /// any height but its own — the whole point — and every piece meeting the next on the row it ended on.
    /// </summary>
    internal static List<(float At, float Tall, float From, bool Over)> Lengthened(float painted, float tall, float top, float bottom)
    {
        var pieces = new List<(float At, float Tall, float From, bool Over)>();
        float mid = Mathf.Floor(painted / 2f);
        float band = Mathf.Min(LongestBand, Mathf.Min(mid - top, painted - mid - bottom) - 1f);
        if (tall <= painted + 0.5f || band < 8f)
        {
            return pieces;
        }

        float extra = tall - painted;
        int pairs = Mathf.Max(1, Mathf.CeilToInt(extra / (2f * band)));
        float each = extra / (2f * pairs);
        pieces.Add((0f, mid, 0f, false));
        for (int i = 0; i < 2 * pairs; i++)
        {
            // turned over first, so its top is the row the top half ended on; then as painted, so it ends there again
            pieces.Add((mid + (i * each), each, mid - each, i % 2 == 0));
        }

        pieces.Add((tall - (painted - mid), painted - mid, mid, false));
        return pieces;
    }

    /// <summary>
    /// A patch of this master at this scale; <paramref name="content"/> is the room inside it, logical px (left, top,
    /// right, bottom) — chosen by what is painted where, so text can sit inside a plain corner but never on a roll.
    /// </summary>
    internal static PaintedPatch Make(Texture2D texture, float scale, Vector4 margins, Vector4 content)
    {
        var patch = new PaintedPatch { Texture = texture, Scale = scale, Margins = margins };
        patch.ContentMarginLeft = content.X;
        patch.ContentMarginTop = content.Y;
        patch.ContentMarginRight = content.Z;
        patch.ContentMarginBottom = content.W;
        return patch;
    }

    public override void _Draw(Rid toCanvasItem, Rect2 rect)
    {
        if (Texture is null || Scale <= 0f)
        {
            return;
        }

        if (Band > 0f)
        {
            rect = new Rect2(rect.Position.X, rect.End.Y - Band, rect.Size.X, Band);
        }

        rect = rect.GrowIndividual(Outset.X, Outset.Y, Outset.Z, Outset.W);

        // A box smaller than its fixed corners draws the painting smaller, so the corners just fit and never overlap.
        float scale = Mathf.Min(
            Scale,
            Mathf.Min(rect.Size.Y / Mathf.Max(1f, Margins.Y + Margins.W), rect.Size.X / Mathf.Max(1f, Margins.X + Margins.Z)));

        // ⚠️ A SQUASHED MIDDLE READS NO MIPMAPS (A119, Joe: "what are these blurry looking things?"). A folded window is one
        // title row: its middle squashed the sheet's 782 px into 28, the GPU picked a mipmap that small — blurred every way,
        // not just the squashed one — and the sheet's side columns smeared into a band past both ends. Squashed past 2 : 1,
        // the painting is read at full size, so the squashed axis is sampled sparsely and the other stays sharp. (Tile mode,
        // tried first, crops instead of squashing but leaves 1 px seams where the tiles meet the corners.)
        Vector2 size = rect.Size / scale;
        Vector2 source = Texture.GetSize();
        float squash = Mathf.Max(
            (source.X - Margins.X - Margins.Z) / Mathf.Max(1f, size.X - Margins.X - Margins.Z),
            (source.Y - Margins.Y - Margins.W) / Mathf.Max(1f, size.Y - Margins.Y - Margins.W));

        RenderingServer.CanvasItemSetDefaultTextureFilter(
            toCanvasItem,
            squash > 2f ? RenderingServer.CanvasItemTextureFilter.Linear : RenderingServer.CanvasItemTextureFilter.LinearWithMipmaps);
        var placed = new Transform2D(0f, new Vector2(scale, scale), 0f, rect.Position);
        if (Lengthens && Lengthened(source.Y, size.Y, Margins.Y, Margins.W) is { Count: > 0 } pieces)
        {
            foreach ((float at, float tall, float from, bool over) in pieces)
            {
                // over: drawn from the piece's foot upward, so its first master row lands at its bottom
                var flip = over ? new Transform2D(new Vector2(1f, 0f), new Vector2(0f, -1f), new Vector2(0f, at + tall)) : new Transform2D(new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(0f, at));
                RenderingServer.CanvasItemAddSetTransform(toCanvasItem, placed * flip);
                RenderingServer.CanvasItemAddNinePatch(
                    toCanvasItem,
                    new Rect2(0f, 0f, size.X, tall),
                    new Rect2(0f, from, source.X, tall),
                    Texture.GetRid(),
                    new Vector2(Margins.X, from == 0f ? Margins.Y : 0f),
                    new Vector2(Margins.Z, from + tall >= source.Y ? Margins.W : 0f),
                    RenderingServer.NinePatchAxisMode.Stretch,
                    RenderingServer.NinePatchAxisMode.Stretch,
                    true,
                    Modulate);
            }

            RenderingServer.CanvasItemAddSetTransform(toCanvasItem, Transform2D.Identity);
            return;
        }

        RenderingServer.CanvasItemAddSetTransform(toCanvasItem, placed);
        RenderingServer.CanvasItemAddNinePatch(
            toCanvasItem,
            new Rect2(Vector2.Zero, size),
            new Rect2(Vector2.Zero, source),
            Texture.GetRid(),
            new Vector2(Margins.X, Margins.Y),
            new Vector2(Margins.Z, Margins.W),
            RenderingServer.NinePatchAxisMode.Stretch,
            RenderingServer.NinePatchAxisMode.Stretch,
            true,
            Modulate);
        RenderingServer.CanvasItemAddSetTransform(toCanvasItem, Transform2D.Identity);
    }
}
