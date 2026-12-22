using Kith.Sim.World;
using Godot;

namespace Kith.Game;

/// <summary>
/// A small drawn mark for a building — <b>the game's own shapes, not an imported icon</b>.
/// </summary>
/// <remarks>
/// <para>
/// ⭐ <b><see cref="TradeGlyph"/>'s rules, applied to the build bar</b> (`specs/build-bar.md §4`).
/// Drawn in code as a <b>placeholder, not a rule</b>: the game ships image assets (D654), and real
/// icons wait on the art, which is parked (D639). Emoji stay rejected because a glyph <em>"is at
/// the mercy of whatever the default font happens to cover"</em>. Two to four shapes each, read at
/// a centimetre across, so these are silhouettes and not drawings.
/// </para>
/// <para>
/// ⭐⭐ <b>A workplace reads as the colour of the trade that works it</b>, and the stores read as
/// the colour the map paints them. So the icon on the bar, the mark in the professions table and
/// the building in the valley are <em>one fact</em>. The tones come from
/// <see cref="VillageMap"/>'s own constants rather than from a restated hex, which is the one
/// thing <see cref="TradeGlyph"/> did not do.
/// </para>
/// <para>
/// ⚠️ <b>A modder's building gets a plain drab mark rather than a crash</b> — the same answer
/// <see cref="TradeGlyph"/> gives an unrecognised trade and <see cref="GoodsPalette"/> an
/// unrecognised good. <b>The greyness says nobody chose this shape</b>, rather than implying
/// somebody did.
/// </para>
/// </remarks>
public sealed partial class BuildingGlyph : Control
{
    /// <summary>Drawn at this size, whatever the button does around it.</summary>
    private const float Side = 14f;

    /// <summary>Nobody's colour, for a building nobody has drawn.</summary>
    private static readonly Color Unchosen = new(0.70f, 0.70f, 0.70f);

    /// <summary>A forge's or an oven's glow.</summary>
    private static readonly Color Fire = new(0.95f, 0.55f, 0.20f);

    /// <summary>The tailor's thread (D662) — pale, like the oven's glow is warm: a detail on the hut's ink.</summary>
    private static readonly Color Thread = new(0.93f, 0.90f, 0.80f);

    private readonly BuildingKind _kind;
    private readonly bool _known;

    /// <param name="kind">Which building. Ids past the built-ins get the plain mark.</param>
    /// <param name="known">
    /// False for a row this class has no shape for — a modder's building. Kept as a parameter
    /// rather than inferred from an enum range, because <see cref="BuildingKind"/> is appended to
    /// and a range check here would go stale the day a fifteenth built-in lands.
    /// </param>
    public BuildingGlyph(BuildingKind kind, bool known = true)
    {
        _kind = kind;
        _known = known;
        CustomMinimumSize = new Vector2(Side, Side);
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        MouseFilter = MouseFilterEnum.Ignore;
    }

    /// <summary>The colour a building reads as — borrowed, never invented.</summary>
    internal static Color ColourOf(BuildingKind kind) => kind switch
    {
        // The stores, from the map's own palette.
        BuildingKind.Granary => VillageMap.StoreColour,
        BuildingKind.Warehouse => VillageMap.StoreTone,
        BuildingKind.Market => VillageMap.MarketTone,

        // ⭐ The market stall (W14) — the market's own tone: it is the market at a smaller size. Painted since (its bar icon, its owed
        // icon and its card): this tone and the mark below show only where those pictures are missing (A476).
        BuildingKind.MarketStall => VillageMap.MarketTone,
        BuildingKind.Pile => VillageMap.StoneTone,
        // ⭐ Each house its own tier's colour (`house-tiers.md §6`, D722) — the map's walls, one fact.
        BuildingKind.Home or BuildingKind.Cottage or BuildingKind.Manor => VillageMap.DwellingColourOf(kind),
        BuildingKind.Library or BuildingKind.GreatLibrary => VillageMap.LibraryTone,
        BuildingKind.TownHall => VillageMap.CivicTone,
        BuildingKind.Well => VillageMap.WellTone,

        // ⭐ The tier-2 gifts (W12): the fountain a well's water, the Rock its stone.
        BuildingKind.Fountain => VillageMap.WaterTone,
        BuildingKind.ShiningRock => VillageMap.StoneTone,

        // The workplaces, from the trade that works them.
        BuildingKind.BuilderHut => TradeGlyph.ColourOf(JobKind.Builder),
        BuildingKind.GathererHut => TradeGlyph.ColourOf(JobKind.Forager),
        BuildingKind.ForesterHut => TradeGlyph.ColourOf(JobKind.Forester),
        BuildingKind.WoodcutterHut => TradeGlyph.ColourOf(JobKind.Woodcutter),
        BuildingKind.Farmhouse => TradeGlyph.ColourOf(JobKind.Farmer),
        BuildingKind.FishingHut => TradeGlyph.ColourOf(JobKind.Fisher),
        BuildingKind.HunterLodge => TradeGlyph.ColourOf(JobKind.Hunter),
        BuildingKind.Smithy => TradeGlyph.ColourOf(JobKind.Smith),
        BuildingKind.Quarry => TradeGlyph.ColourOf(JobKind.Quarrier),
        BuildingKind.Mine => TradeGlyph.ColourOf(JobKind.Miner),
        BuildingKind.Mill => TradeGlyph.ColourOf(JobKind.Miller),
        BuildingKind.Bakery => TradeGlyph.ColourOf(JobKind.Baker),
        BuildingKind.Barn => TradeGlyph.ColourOf(JobKind.Herdsman),
        BuildingKind.Pen => TradeGlyph.ColourOf(JobKind.Herdsman), // ⭐ the barn's family (`holding-pen.md §5.10`)
        BuildingKind.TradingPost => TradeGlyph.ColourOf(JobKind.Merchant),
        BuildingKind.TailorShop => TradeGlyph.ColourOf(JobKind.Tailor),
        BuildingKind.Workshop => TradeGlyph.ColourOf(JobKind.Carpenter),
        BuildingKind.Brewery => TradeGlyph.ColourOf(JobKind.Brewer),
        BuildingKind.Tavern => TradeGlyph.ColourOf(JobKind.TavernKeeper),
        BuildingKind.HerbalistsHut => TradeGlyph.ColourOf(JobKind.Herbalist),
        BuildingKind.Infirmary => TradeGlyph.ColourOf(JobKind.Herbalist),
        BuildingKind.Chapel or BuildingKind.Church => TradeGlyph.ColourOf(JobKind.Priest),

        // ⭐ 7C: the orchard in a fruit-tree green, the apiary in its beekeeper's colour — STAND-INS until the art lane paints them.
        BuildingKind.Orchard => new Color("#5c8a3a"),
        BuildingKind.Apiary => TradeGlyph.ColourOf(JobKind.Beekeeper),

        // ⭐ 7G: the creamery and the smokehouse in their trades' colours — STAND-INS until the art lane paints them.
        BuildingKind.Creamery => TradeGlyph.ColourOf(JobKind.DairyHand),
        BuildingKind.Smokehouse => TradeGlyph.ColourOf(JobKind.Smoker),

        // ⭐ 7H: the materials' four in their trades' colours — STAND-INS until the art lane paints them.
        BuildingKind.Sawpit => TradeGlyph.ColourOf(JobKind.Sawyer),
        BuildingKind.MasonsYard => TradeGlyph.ColourOf(JobKind.Mason),
        BuildingKind.ClayPit => TradeGlyph.ColourOf(JobKind.ClayDigger),
        BuildingKind.Kiln => TradeGlyph.ColourOf(JobKind.Potter),

        _ => Unchosen,
    };

    public override void _Draw()
    {
        float s = Side;

        if (!_known)
        {
            // Honestly nobody's shape.
            DrawRect(new Rect2(s * 0.22f, s * 0.22f, s * 0.56f, s * 0.56f), Unchosen);
            return;
        }

        DrawOnAChip(s);
    }

    // ⭐ A picture of a world thing sits on the world's own ground, inked round as the map inks it (D637): a parchment
    // chip, the glyph's silhouette in ink a pixel out each way, then the glyph — so a pale fill (the granary, the mill)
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
        Color ink = Paint(ColourOf(_kind));

        switch (_kind)
        {
            // A bin: a tall body under a peak.
            case BuildingKind.Granary:
                Roof(new Rect2(s * 0.22f, s * 0.12f, s * 0.56f, s * 0.26f), ink);
                DrawRect(new Rect2(s * 0.28f, s * 0.38f, s * 0.44f, s * 0.48f), ink);
                break;

            // A shed: wide, low, and long enough to hold everything.
            case BuildingKind.Warehouse:
                Roof(new Rect2(s * 0.06f, s * 0.22f, s * 0.88f, s * 0.22f), ink);
                DrawRect(new Rect2(s * 0.12f, s * 0.44f, s * 0.76f, s * 0.42f), ink);
                break;

            // A stall: an awning over a counter. The marketer's own glyph, one building over.
            case BuildingKind.Market:
                Roof(new Rect2(s * 0.08f, s * 0.16f, s * 0.84f, s * 0.28f), ink);
                DrawRect(new Rect2(s * 0.20f, s * 0.52f, s * 0.60f, s * 0.30f), ink);
                break;

            // The market stall (W14): the market's awning and counter at half the width — drawn only if its painted icon is missing (A476).
            case BuildingKind.MarketStall:
                Roof(new Rect2(s * 0.26f, s * 0.24f, s * 0.48f, s * 0.24f), ink);
                DrawRect(new Rect2(s * 0.32f, s * 0.54f, s * 0.36f, s * 0.26f), ink);
                break;

            // A heap on bare ground: goods stacked, and nothing built over them (D76).
            case BuildingKind.Pile:
                DrawColoredPolygon(
                    new[]
                    {
                        new Vector2(s * 0.50f, s * 0.28f),
                        new Vector2(s * 0.88f, s * 0.72f),
                        new Vector2(s * 0.12f, s * 0.72f),
                    }, ink);
                DrawRect(new Rect2(s * 0.10f, s * 0.72f, s * 0.80f, s * 0.12f), ink);
                break;

            // A house: a roof, a wall and a door.
            case BuildingKind.Home:
                Roof(new Rect2(s * 0.14f, s * 0.14f, s * 0.72f, s * 0.28f), ink);
                DrawRect(new Rect2(s * 0.22f, s * 0.42f, s * 0.56f, s * 0.44f), ink);
                DrawRect(new Rect2(s * 0.44f, s * 0.60f, s * 0.14f, s * 0.26f), Paint(VillageMap.Ink));
                break;

            // ⭐ A stone cottage (D722): the house's shape in grey stone, under a slate roof, with its chimney.
            case BuildingKind.Cottage:
                DrawRect(new Rect2(s * 0.62f, s * 0.10f, s * 0.12f, s * 0.22f), Paint(VillageMap.Ink));
                Roof(new Rect2(s * 0.12f, s * 0.14f, s * 0.76f, s * 0.28f), Paint(VillageMap.SlateColour));
                DrawRect(new Rect2(s * 0.20f, s * 0.42f, s * 0.60f, s * 0.44f), ink);
                DrawRect(new Rect2(s * 0.44f, s * 0.60f, s * 0.14f, s * 0.26f), Paint(VillageMap.Ink));
                break;

            // ⭐ An insulated manor (D722): wider and two storeys high — a window row over the door — under a dark roof
            // with a chimney at each end.
            case BuildingKind.Manor:
                DrawRect(new Rect2(s * 0.12f, s * 0.04f, s * 0.10f, s * 0.20f), Paint(VillageMap.Ink));
                DrawRect(new Rect2(s * 0.78f, s * 0.04f, s * 0.10f, s * 0.20f), Paint(VillageMap.Ink));
                Roof(new Rect2(s * 0.04f, s * 0.08f, s * 0.92f, s * 0.24f), Paint(VillageMap.ManorRoofColour));
                DrawRect(new Rect2(s * 0.10f, s * 0.32f, s * 0.80f, s * 0.58f), ink);
                for (int i = 0; i < 3; i++)
                {
                    DrawRect(new Rect2(s * (0.20f + (i * 0.24f)), s * 0.42f, s * 0.12f, s * 0.12f), Paint(VillageMap.Ink));
                }

                DrawRect(new Rect2(s * 0.44f, s * 0.64f, s * 0.12f, s * 0.26f), Paint(VillageMap.Ink));
                break;

            // A hut with a hammer laid across it.
            case BuildingKind.BuilderHut:
                Hut(ink);
                DrawRect(new Rect2(s * 0.16f, s * 0.52f, s * 0.68f, s * 0.12f), Paint(VillageMap.Ink));
                break;

            // A hut with a basket at the door.
            case BuildingKind.GathererHut:
                Hut(ink);
                DrawArc(new Vector2(s * 0.72f, s * 0.66f), s * 0.18f, 0f, Mathf.Pi, 10, Paint(VillageMap.Ink), 1.8f);
                break;

            // A hut with a conifer standing beside it.
            case BuildingKind.ForesterHut:
                Hut(ink);
                Tree(new Vector2(s * 0.80f, s * 0.86f), s * 0.34f, Paint(VillageMap.TimberTone));
                break;

            // A hut over a split log.
            case BuildingKind.WoodcutterHut:
                Hut(ink);
                DrawLine(
                    new Vector2(s * 0.26f, s * 0.86f),
                    new Vector2(s * 0.74f, s * 0.56f),
                    Paint(VillageMap.Ink),
                    1.6f);
                break;

            // A house over furrows: the farm is the ground, not the building.
            case BuildingKind.Farmhouse:
                Roof(new Rect2(s * 0.18f, s * 0.10f, s * 0.64f, s * 0.22f), ink);
                DrawRect(new Rect2(s * 0.26f, s * 0.32f, s * 0.48f, s * 0.26f), ink);
                for (int i = 0; i < 2; i++)
                {
                    DrawRect(new Rect2(s * 0.10f, s * (0.66f + (i * 0.16f)), s * 0.80f, s * 0.08f), ink);
                }

                break;

            // A hut on stilts, standing in the water.
            case BuildingKind.FishingHut:
                Roof(new Rect2(s * 0.16f, s * 0.10f, s * 0.68f, s * 0.24f), ink);
                DrawRect(new Rect2(s * 0.24f, s * 0.34f, s * 0.52f, s * 0.26f), ink);
                DrawRect(new Rect2(s * 0.28f, s * 0.60f, s * 0.08f, s * 0.18f), ink);
                DrawRect(new Rect2(s * 0.64f, s * 0.60f, s * 0.08f, s * 0.18f), ink);
                DrawRect(new Rect2(s * 0.06f, s * 0.80f, s * 0.88f, s * 0.10f), Paint(VillageMap.WaterTone));
                break;

            // A hut with a chimney and the glow of a forge at its door (D391).
            case BuildingKind.Smithy:
                Hut(ink);
                DrawRect(new Rect2(s * 0.64f, s * 0.12f, s * 0.12f, s * 0.26f), ink);
                DrawRect(new Rect2(s * 0.40f, s * 0.66f, s * 0.20f, s * 0.20f), Paint(Fire));
                break;

            // A crane over a cut block of stone (D434): the jib, its rope, and the dressed face.
            case BuildingKind.Quarry:
                DrawRect(new Rect2(s * 0.16f, s * 0.58f, s * 0.68f, s * 0.28f), ink);
                DrawLine(new Vector2(s * 0.24f, s * 0.58f), new Vector2(s * 0.24f, s * 0.14f), ink, 1.8f);
                DrawLine(new Vector2(s * 0.24f, s * 0.14f), new Vector2(s * 0.74f, s * 0.24f), ink, 1.6f);
                DrawLine(new Vector2(s * 0.70f, s * 0.24f), new Vector2(s * 0.70f, s * 0.46f), ink, 1.0f);
                break;

            // A headframe over the shaft (D449): two legs, the beam, the wheel, and the ore below.
            case BuildingKind.Mine:
                DrawLine(new Vector2(s * 0.24f, s * 0.80f), new Vector2(s * 0.42f, s * 0.20f), ink, 1.8f);
                DrawLine(new Vector2(s * 0.76f, s * 0.80f), new Vector2(s * 0.58f, s * 0.20f), ink, 1.8f);
                DrawLine(new Vector2(s * 0.34f, s * 0.48f), new Vector2(s * 0.66f, s * 0.48f), ink, 1.4f);
                DrawArc(new Vector2(s * 0.50f, s * 0.20f), s * 0.12f, 0f, Mathf.Tau, 12, ink, 1.6f);
                DrawRect(new Rect2(s * 0.16f, s * 0.80f, s * 0.68f, s * 0.08f), ink);
                break;

            // A mill (D522): a tall house under its roof, and the four sails over it.
            case BuildingKind.Mill:
                Roof(new Rect2(s * 0.26f, s * 0.40f, s * 0.48f, s * 0.16f), ink);
                DrawRect(new Rect2(s * 0.30f, s * 0.56f, s * 0.40f, s * 0.32f), ink);
                DrawLine(new Vector2(s * 0.50f, s * 0.36f), new Vector2(s * 0.18f, s * 0.10f), ink, 1.8f);
                DrawLine(new Vector2(s * 0.50f, s * 0.36f), new Vector2(s * 0.82f, s * 0.10f), ink, 1.8f);
                DrawLine(new Vector2(s * 0.50f, s * 0.36f), new Vector2(s * 0.18f, s * 0.58f), ink, 1.8f);
                DrawLine(new Vector2(s * 0.50f, s * 0.36f), new Vector2(s * 0.82f, s * 0.58f), ink, 1.8f);
                break;

            // A bakery (D522): a hut with the oven's dome beside its door, and the fire's glow in it.
            case BuildingKind.Bakery:
                Hut(ink);
                DrawCircle(new Vector2(s * 0.70f, s * 0.70f), s * 0.16f, ink);
                DrawRect(new Rect2(s * 0.64f, s * 0.70f, s * 0.12f, s * 0.08f), Paint(Fire));
                break;

            // A tailor's shop (D662): a hut, and a needle slanted across its wall with the thread's eye.
            case BuildingKind.TailorShop:
                Hut(ink);
                DrawLine(new Vector2(s * 0.26f, s * 0.82f), new Vector2(s * 0.56f, s * 0.50f), Paint(Thread), 2.0f);
                DrawCircle(new Vector2(s * 0.56f, s * 0.50f), s * 0.05f, Paint(Thread));
                break;

            // A workshop (D678): a hut, and a wheel leaning on its wall — the rim and the hub it is trued on.
            case BuildingKind.Workshop:
                Hut(ink);
                DrawArc(new Vector2(s * 0.70f, s * 0.70f), s * 0.15f, 0f, Mathf.Tau, 12, Paint(Thread), 1.6f);
                DrawCircle(new Vector2(s * 0.70f, s * 0.70f), s * 0.04f, Paint(Thread));
                break;

            // A low lodge under a drawn bow.
            case BuildingKind.HunterLodge:
                Roof(new Rect2(s * 0.10f, s * 0.34f, s * 0.80f, s * 0.24f), ink);
                DrawRect(new Rect2(s * 0.18f, s * 0.58f, s * 0.64f, s * 0.28f), ink);
                DrawArc(new Vector2(s * 0.40f, s * 0.22f), s * 0.22f, -Mathf.Pi / 2.2f, Mathf.Pi / 2.2f, 10, ink, 1.6f);
                break;

            // A book, open: two leaves and the spine between them.
            case BuildingKind.Library:
            case BuildingKind.GreatLibrary:
                DrawRect(new Rect2(s * 0.10f, s * 0.26f, s * 0.36f, s * 0.50f), ink);
                DrawRect(new Rect2(s * 0.54f, s * 0.26f, s * 0.36f, s * 0.50f), ink);
                DrawLine(new Vector2(s * 0.50f, s * 0.20f), new Vector2(s * 0.50f, s * 0.82f), ink, 1.6f);
                break;

            // A pediment on columns: the one building the village raises for itself (D251).
            case BuildingKind.TownHall:
                DrawColoredPolygon(
                    new[]
                    {
                        new Vector2(s * 0.50f, s * 0.10f),
                        new Vector2(s * 0.94f, s * 0.40f),
                        new Vector2(s * 0.06f, s * 0.40f),
                    }, ink);
                for (int i = 0; i < 3; i++)
                {
                    DrawRect(new Rect2(s * (0.18f + (i * 0.26f)), s * 0.44f, s * 0.14f, s * 0.34f), ink);
                }

                DrawRect(new Rect2(s * 0.08f, s * 0.80f, s * 0.84f, s * 0.10f), ink);
                break;

            // A well: a little roof on two posts over a ring of stone, water inside (D427).
            case BuildingKind.Well:
                Roof(new Rect2(s * 0.18f, s * 0.08f, s * 0.64f, s * 0.20f), ink);
                DrawRect(new Rect2(s * 0.24f, s * 0.28f, s * 0.07f, s * 0.34f), ink);
                DrawRect(new Rect2(s * 0.69f, s * 0.28f, s * 0.07f, s * 0.34f), ink);
                DrawRect(new Rect2(s * 0.14f, s * 0.60f, s * 0.72f, s * 0.28f), ink);
                DrawRect(new Rect2(s * 0.26f, s * 0.64f, s * 0.48f, s * 0.10f), Paint(VillageMap.WaterTone));
                break;

            // ⭐ The fountain (W12): a stone basin, water in it, and a jet rising from the middle.
            case BuildingKind.Fountain:
                DrawRect(new Rect2(s * 0.10f, s * 0.62f, s * 0.80f, s * 0.26f), ink);
                DrawRect(new Rect2(s * 0.18f, s * 0.66f, s * 0.64f, s * 0.10f), Paint(VillageMap.WaterTone));
                DrawRect(new Rect2(s * 0.44f, s * 0.24f, s * 0.12f, s * 0.40f), ink);
                DrawRect(new Rect2(s * 0.34f, s * 0.12f, s * 0.32f, s * 0.12f), Paint(VillageMap.WaterTone));
                break;

            // ⭐ The Shining Rock (W12): a standing stone with a fleck of ore bright in it.
            case BuildingKind.ShiningRock:
                DrawColoredPolygon(
                    new[]
                    {
                        new Vector2(s * 0.30f, s * 0.90f),
                        new Vector2(s * 0.22f, s * 0.30f),
                        new Vector2(s * 0.48f, s * 0.08f),
                        new Vector2(s * 0.74f, s * 0.26f),
                        new Vector2(s * 0.72f, s * 0.90f),
                    }, ink);
                DrawRect(new Rect2(s * 0.44f, s * 0.40f, s * 0.12f, s * 0.12f), Paint(VillageMap.RockGlint));
                break;

            // A barn (D596): the long roof, the wide doors, and a bale of hay at its side.
            case BuildingKind.Barn:
                Roof(new Rect2(s * 0.10f, s * 0.20f, s * 0.80f, s * 0.24f), ink);
                DrawRect(new Rect2(s * 0.16f, s * 0.44f, s * 0.68f, s * 0.40f), ink);
                DrawRect(new Rect2(s * 0.38f, s * 0.56f, s * 0.24f, s * 0.28f), Paint(VillageMap.Ink));
                break;

            // ⭐ A holding pen (`holding-pen.md §5.10`): a square of hurdles, four stakes and two rails — a stand-in for the art lane's.
            case BuildingKind.Pen:
                DrawRect(new Rect2(s * 0.14f, s * 0.40f, s * 0.72f, s * 0.08f), ink);
                DrawRect(new Rect2(s * 0.14f, s * 0.62f, s * 0.72f, s * 0.08f), ink);
                for (int stake = 0; stake < 4; stake++)
                {
                    DrawRect(new Rect2(s * (0.14f + (stake * 0.21f)), s * 0.30f, s * 0.09f, s * 0.50f), ink);
                }

                break;

            // A trading post (D596): a hut on the bank, a jetty into the water, and a sail tied up at it.
            case BuildingKind.TradingPost:
                Roof(new Rect2(s * 0.08f, s * 0.24f, s * 0.46f, s * 0.20f), ink);
                DrawRect(new Rect2(s * 0.14f, s * 0.44f, s * 0.34f, s * 0.30f), ink);
                DrawRect(new Rect2(s * 0.48f, s * 0.66f, s * 0.42f, s * 0.08f), ink);
                DrawRect(new Rect2(s * 0.06f, s * 0.80f, s * 0.88f, s * 0.10f), Paint(VillageMap.WaterTone));
                DrawColoredPolygon(
                    new[]
                    {
                        new Vector2(s * 0.74f, s * 0.20f),
                        new Vector2(s * 0.90f, s * 0.60f),
                        new Vector2(s * 0.74f, s * 0.60f),
                    }, ink);
                break;

            // A built-in nobody has drawn yet — the same honest mark a modder's building gets.
            default:
                DrawRect(new Rect2(s * 0.22f, s * 0.22f, s * 0.56f, s * 0.56f), ink);
                break;
        }
    }

    /// <summary>A gable over the given span — the shape every building here starts from.</summary>
    private void Roof(Rect2 span, Color ink) =>
        DrawColoredPolygon(
            new[]
            {
                new Vector2(span.Position.X + (span.Size.X * 0.5f), span.Position.Y),
                new Vector2(span.Position.X + span.Size.X, span.Position.Y + span.Size.Y),
                new Vector2(span.Position.X, span.Position.Y + span.Size.Y),
            }, ink);

    /// <summary>The common hut: a roof and a wall, left of centre so a mark fits beside it.</summary>
    private void Hut(Color ink)
    {
        float s = Side;
        Roof(new Rect2(s * 0.08f, s * 0.14f, s * 0.62f, s * 0.26f), ink);
        DrawRect(new Rect2(s * 0.16f, s * 0.40f, s * 0.46f, s * 0.46f), ink);
    }

    /// <summary>One conifer — <see cref="TradeGlyph"/>'s tree, so the two agree.</summary>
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
