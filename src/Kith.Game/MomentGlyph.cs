using Kith.Sim.World;
using Godot;

namespace Kith.Game;

/// <summary>
/// The mark beside a paragraph of a moment — <b>the shape the map already draws for the thing</b> (D577).
/// </summary>
/// <remarks>
/// <para>
/// <see cref="BuildingGlyph"/>'s rules: a few shapes, colours borrowed from <see cref="VillageMap"/>, and no emoji —
/// drawn in code as a placeholder, not a rule (images are allowed, D654). Larger than the bar's marks, because it sits
/// beside body text rather than in a button.
/// </para>
/// <para>
/// ⭐ <b>The nomads' mark is the one that rides over their heads as they walk in</b> — a villager's dot under the dun
/// chevron (<see cref="VillageMap.ArrivalMark"/>) — so the panel and the walk-in it waited for are one picture.
/// <b>The bridge's is a deck over water</b> in the map's own deck colour. A mark this build does not know draws nothing.
/// </para>
/// </remarks>
public sealed partial class MomentGlyph : Control
{
    /// <summary>Drawn at this size, beside the paragraph's first line.</summary>
    internal const float Side = 26f;

    private readonly MomentMark _mark;

    public MomentGlyph(MomentMark mark)
    {
        _mark = mark;
        CustomMinimumSize = new Vector2(Side, Side);
        SizeFlagsVertical = SizeFlags.ShrinkBegin;
        SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        MouseFilter = MouseFilterEnum.Ignore;
    }

    /// <summary>Which mark this is — for the probe.</summary>
    internal MomentMark Mark => _mark;

    public override void _Draw()
    {
        float s = Side;

        // A picture of a world thing sits on the world's own ground (D637), so the dark villager and chevron read as they do
        // in the valley.
        DrawRect(new Rect2(Vector2.Zero, new Vector2(s, s)), VillageMap.Parchment);

        switch (_mark)
        {
            // A villager's dot, and the chevron over their head on the road in.
            // And the carter and the minstrel (A543), only if their faces are missing: somebody on the road in.
            case MomentMark.Nomads:
            case MomentMark.Carter:
            case MomentMark.Minstrel:
                DrawCircle(new Vector2(s * 0.50f, s * 0.70f), s * 0.17f, VillageMap.AdultColour);
                DrawLine(new Vector2(s * 0.26f, s * 0.18f), new Vector2(s * 0.50f, s * 0.38f), VillageMap.ArrivalMark, 2.4f);
                DrawLine(new Vector2(s * 0.50f, s * 0.38f), new Vector2(s * 0.74f, s * 0.18f), VillageMap.ArrivalMark, 2.4f);
                break;

            // Water, and a timber deck across it on two piers.
            case MomentMark.Bridge:
                DrawRect(new Rect2(s * 0.04f, s * 0.62f, s * 0.92f, s * 0.26f), VillageMap.WaterTone);
                DrawRect(new Rect2(s * 0.24f, s * 0.44f, s * 0.10f, s * 0.36f), VillageMap.BridgeColour.Darkened(0.35f));
                DrawRect(new Rect2(s * 0.66f, s * 0.44f, s * 0.10f, s * 0.36f), VillageMap.BridgeColour.Darkened(0.35f));
                DrawRect(new Rect2(s * 0.04f, s * 0.34f, s * 0.92f, s * 0.14f), VillageMap.BridgeColour);
                break;

            // W8's dry year (D1011): a parched field under a hard sun, cracked — drawn only if `moments/dry-year.png` is missing (painted, A373).
            case MomentMark.DryYear:
                DrawCircle(new Vector2(s * 0.72f, s * 0.26f), s * 0.13f, VillageMap.DrySun);
                DrawRect(new Rect2(s * 0.06f, s * 0.52f, s * 0.88f, s * 0.38f), VillageMap.ParchedField);
                DrawLine(new Vector2(s * 0.20f, s * 0.60f), new Vector2(s * 0.34f, s * 0.74f), VillageMap.WitheredCrop, 2f);
                DrawLine(new Vector2(s * 0.34f, s * 0.74f), new Vector2(s * 0.30f, s * 0.86f), VillageMap.WitheredCrop, 2f);
                DrawLine(new Vector2(s * 0.56f, s * 0.58f), new Vector2(s * 0.62f, s * 0.72f), VillageMap.WitheredCrop, 2f);
                DrawLine(new Vector2(s * 0.62f, s * 0.72f), new Vector2(s * 0.78f, s * 0.80f), VillageMap.WitheredCrop, 2f);
                break;

            // W8's blight (D1017): rusted ground and three blackened stalks — drawn only if `moments/blight.png` is missing (painted, A380).
            case MomentMark.Blight:
                DrawRect(new Rect2(s * 0.06f, s * 0.52f, s * 0.88f, s * 0.38f), VillageMap.BlightedField);
                DrawLine(new Vector2(s * 0.26f, s * 0.86f), new Vector2(s * 0.32f, s * 0.30f), VillageMap.BlightedCrop, 2f);
                DrawLine(new Vector2(s * 0.50f, s * 0.86f), new Vector2(s * 0.54f, s * 0.22f), VillageMap.BlightedCrop, 2f);
                DrawLine(new Vector2(s * 0.74f, s * 0.86f), new Vector2(s * 0.68f, s * 0.32f), VillageMap.BlightedCrop, 2f);
                break;

            // W8's fire (D1021): a charred roof under a flame — drawn only if `moments/fire.png` is missing (painted, A385).
            case MomentMark.Fire:
                DrawRect(new Rect2(s * 0.18f, s * 0.56f, s * 0.64f, s * 0.32f), VillageMap.FireBurnt);
                DrawColoredPolygon(new[] { new Vector2(s * 0.50f, s * 0.10f), new Vector2(s * 0.70f, s * 0.56f), new Vector2(s * 0.30f, s * 0.56f) }, VillageMap.FireRisk);
                break;
        }
    }
}
