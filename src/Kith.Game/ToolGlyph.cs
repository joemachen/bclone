using Godot;

namespace Kith.Game;

/// <summary>What a non-building button on the build bar does.</summary>
/// <remarks>
/// ⭐ <b>A view enum, not a <see cref="Kith.Sim.World.BuildingKind"/> and not a
/// <c>VillageMap.MapTool</c>.</b> It is neither: <c>MapTool</c> says what is in the player's
/// hand and <b>has values that are deliberately not on the bar</b> (the work-ground brush),
/// while this says what a <em>mark</em> depicts. Two of these draw one <c>MapTool</c> —
/// <see cref="Unmark"/> and every harvest mode share <c>MapTool.Unmarking</c>'s tool.
/// </remarks>
public enum ToolMark
{
    /// <summary>Paint where the village may live (D42).</summary>
    PaintLand,

    /// <summary>Take that land back — and over a house, an order to pull it down.</summary>
    TakeBack,

    /// <summary>Pull a building down.</summary>
    Demolish,

    /// <summary>Pick a building up and put it down elsewhere (D229).</summary>
    Move,

    /// <summary>Carry a store out into the others (D231).</summary>
    Empty,

    /// <summary>Mark trees to be felled.</summary>
    HarvestTrees,

    /// <summary>Mark stone to be dug.</summary>
    HarvestStone,

    /// <summary>Mark iron to be dug.</summary>
    HarvestIron,

    /// <summary>Mark whatever is there.</summary>
    HarvestAll,

    /// <summary>Rub a marking out.</summary>
    Unmark,

    /// <summary>Destroy what stands, goods and all (D494).</summary>
    Destroy,

    /// <summary>Take a laid road up again (W9, S7) — appended, so no mark before it is renumbered.</summary>
    TakeUpRoad,

    /// <summary>Put down whatever is in hand.</summary>
    Cancel,
}

/// <summary>
/// A small drawn mark for the bar's non-building buttons.
/// </summary>
/// <remarks>
/// <see cref="BuildingGlyph"/>'s rules exactly — two to four shapes, colours borrowed from
/// <see cref="VillageMap"/>, and no emoji; drawn in code as a placeholder, not a rule (D654).
/// These are the buttons that act on ground the village already has rather than putting
/// something new on it.
/// </remarks>
public sealed partial class ToolGlyph : Control
{
    private const float Side = 14f;

    /// <summary>The pale hand of the player, for the tools that are pure instruction.</summary>
    private static readonly Color Hand = new(0.78f, 0.80f, 0.82f);

    /// <summary>Pulling down, and taking back — the map's own demolition orange.</summary>
    private static readonly Color Undo = new("#b5714a");

    private readonly ToolMark _mark;

    public ToolGlyph(ToolMark mark)
    {
        _mark = mark;
        CustomMinimumSize = new Vector2(Side, Side);
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _Draw()
    {
        if (_mark is ToolMark.PaintLand or ToolMark.HarvestTrees or ToolMark.HarvestStone or ToolMark.HarvestIron
            or ToolMark.HarvestAll or ToolMark.Destroy)
        {
            DrawOnAChip(Side);
        }
        else
        {
            DrawShapes();
        }
    }

    // ⭐ A picture of a world thing sits on the world's own ground, inked round as the map inks it (D637): a parchment
    // chip, the glyph's silhouette in ink a pixel out each way, then the glyph — so a pale fill (stone, iron)
    // reads on the paper as it does in the valley, and the bar's own chrome stays slate.
    private static readonly Vector2[] Nudges = { new(-1f, 0f), new(1f, 0f), new(0f, -1f), new(0f, 1f) };

    /// <summary>Ink while the silhouette is drawn, nothing otherwise — every colour a world glyph uses goes through <see cref="Paint"/>.</summary>
    private Color? _stroke;

    private Color Paint(Color colour) => _stroke ?? colour;

    private void DrawOnAChip(float s)
    {
        DrawRect(new Rect2(Vector2.Zero, new Vector2(s, s)), VillageMap.Parchment);
        _stroke = VillageMap.Ink;
        foreach (Vector2 nudge in Nudges)
        {
            DrawSetTransform(nudge);
            DrawShapes();
        }

        DrawSetTransform(Vector2.Zero);
        _stroke = null;
        DrawShapes();
    }

    private void DrawShapes()
    {
        float s = Side;

        switch (_mark)
        {
            // A patch of painted ground: filled, in the colour the map washes it.
            case ToolMark.PaintLand:
                DrawRect(new Rect2(s * 0.12f, s * 0.22f, s * 0.76f, s * 0.56f), Paint(VillageMap.DwellingColour));
                break;

            // The same patch, emptied. ⭐ AN OUTLINE IS THE ONLY HONEST OPPOSITE OF A FILL —
            // a second colour would read as a different kind of ground rather than as none.
            case ToolMark.TakeBack:
                DrawRect(new Rect2(s * 0.12f, s * 0.22f, s * 0.76f, s * 0.56f), Undo, filled: false, width: 1.4f);
                break;

            // A wall coming down: an upright course, and one that has toppled off it.
            case ToolMark.Demolish:
                DrawRect(new Rect2(s * 0.14f, s * 0.44f, s * 0.36f, s * 0.42f), Undo);
                DrawColoredPolygon(
                    new[]
                    {
                        new Vector2(s * 0.54f, s * 0.44f),
                        new Vector2(s * 0.90f, s * 0.58f),
                        new Vector2(s * 0.78f, s * 0.86f),
                        new Vector2(s * 0.54f, s * 0.86f),
                    }, Undo);
                break;

            // ⭐ A road coming up (W9): a run of stones, the last lifted off it.
            case ToolMark.TakeUpRoad:
                for (int i = 0; i < 3; i++)
                {
                    DrawRect(new Rect2(s * (0.08f + (i * 0.22f)), s * 0.62f, s * 0.18f, s * 0.18f), Undo);
                }

                DrawRect(new Rect2(s * 0.74f, s * 0.24f, s * 0.18f, s * 0.18f), Undo, filled: false, width: 1.3f);
                DrawLine(new Vector2(s * 0.83f, s * 0.58f), new Vector2(s * 0.83f, s * 0.46f), Undo, 1.3f);
                break;

            // A building lifted and set down to the right.
            case ToolMark.Move:
                DrawRect(new Rect2(s * 0.08f, s * 0.32f, s * 0.34f, s * 0.36f), Hand, filled: false, width: 1.3f);
                DrawRect(new Rect2(s * 0.58f, s * 0.32f, s * 0.34f, s * 0.36f), Hand);
                DrawLine(new Vector2(s * 0.44f, s * 0.50f), new Vector2(s * 0.56f, s * 0.50f), Hand, 1.3f);
                break;

            // A store tipped out: a vessel leaning, and what came out of it.
            case ToolMark.Empty:
                DrawColoredPolygon(
                    new[]
                    {
                        new Vector2(s * 0.14f, s * 0.20f),
                        new Vector2(s * 0.58f, s * 0.20f),
                        new Vector2(s * 0.48f, s * 0.62f),
                        new Vector2(s * 0.24f, s * 0.62f),
                    }, Hand);
                DrawRect(new Rect2(s * 0.60f, s * 0.70f, s * 0.16f, s * 0.16f), Hand);
                DrawRect(new Rect2(s * 0.80f, s * 0.76f, s * 0.12f, s * 0.12f), Hand);
                break;

            // The three things the ground gives up, each in the colour the valley paints it.
            case ToolMark.HarvestTrees:
                Tree(new Vector2(s * 0.34f, s * 0.82f), s * 0.44f, Paint(VillageMap.TimberTone));
                Tree(new Vector2(s * 0.70f, s * 0.88f), s * 0.36f, Paint(VillageMap.TimberTone));
                break;

            case ToolMark.HarvestStone:
                Lump(Paint(VillageMap.StoneTone));
                break;

            case ToolMark.HarvestIron:
                Lump(Paint(VillageMap.IronTone));
                break;

            // Everything: one of each, small, side by side.
            case ToolMark.HarvestAll:
                DrawRect(new Rect2(s * 0.08f, s * 0.40f, s * 0.24f, s * 0.34f), Paint(VillageMap.TimberTone));
                DrawRect(new Rect2(s * 0.38f, s * 0.40f, s * 0.24f, s * 0.34f), Paint(VillageMap.StoneTone));
                DrawRect(new Rect2(s * 0.68f, s * 0.40f, s * 0.24f, s * 0.34f), Paint(VillageMap.IronTone));
                break;

            // ⭐ What the ground gives up, struck through in red (D494): a tree and a rock, and a cross
            // over both — taken, and not kept.
            case ToolMark.Destroy:
                Tree(new Vector2(s * 0.30f, s * 0.80f), s * 0.40f, Paint(VillageMap.TimberTone));
                DrawRect(new Rect2(s * 0.56f, s * 0.52f, s * 0.32f, s * 0.28f), Paint(VillageMap.StoneTone));
                DrawLine(new Vector2(s * 0.12f, s * 0.18f), new Vector2(s * 0.88f, s * 0.86f), Paint(VillageMap.DestroyTone), 1.8f);
                DrawLine(new Vector2(s * 0.88f, s * 0.18f), new Vector2(s * 0.12f, s * 0.86f), Paint(VillageMap.DestroyTone), 1.8f);
                break;

            // A marking, struck through.
            case ToolMark.Unmark:
                DrawRect(new Rect2(s * 0.16f, s * 0.24f, s * 0.68f, s * 0.52f), Undo, filled: false, width: 1.3f);
                DrawLine(new Vector2(s * 0.16f, s * 0.76f), new Vector2(s * 0.84f, s * 0.24f), Undo, 1.4f);
                break;

            // Two strokes, and nothing else. The one button that is not about the ground at all.
            default:
                DrawLine(new Vector2(s * 0.22f, s * 0.22f), new Vector2(s * 0.78f, s * 0.78f), Hand, 1.6f);
                DrawLine(new Vector2(s * 0.78f, s * 0.22f), new Vector2(s * 0.22f, s * 0.78f), Hand, 1.6f);
                break;
        }
    }

    /// <summary>A lump of ore or rock: a squat, uneven mass.</summary>
    private void Lump(Color ink)
    {
        float s = Side;
        DrawColoredPolygon(
            new[]
            {
                new Vector2(s * 0.30f, s * 0.24f),
                new Vector2(s * 0.72f, s * 0.32f),
                new Vector2(s * 0.86f, s * 0.68f),
                new Vector2(s * 0.56f, s * 0.86f),
                new Vector2(s * 0.16f, s * 0.66f),
            }, ink);
    }

    /// <summary>One conifer — <see cref="TradeGlyph"/>'s tree, so the three agree.</summary>
    private void Tree(Vector2 foot, float height, Color ink)
    {
        float w = height * 0.62f;
        DrawRect(new Rect2(foot.X - (w * 0.10f), foot.Y - (height * 0.10f), w * 0.20f, height * 0.22f), ink);
        DrawColoredPolygon(
            new[]
            {
                new Vector2(foot.X, foot.Y - height),
                new Vector2(foot.X + w, foot.Y - (height * 0.08f)),
                new Vector2(foot.X - w, foot.Y - (height * 0.08f)),
            }, ink);
    }
}
