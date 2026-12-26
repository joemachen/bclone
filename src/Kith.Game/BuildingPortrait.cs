using Kith.Sim.Core;
using Kith.Sim.World;
using Godot;

namespace Kith.Game;

/// <summary>
/// A building's own map drawing, scaled up to fill a card's picture (D376, Joe: *"add building's
/// real map drawing scaled up"*): the footprint quad in the map's colour, turned as it is turned,
/// with its badge at the corner when the map would draw one (A640).
/// </summary>
/// <remarks>
/// ⭐⭐ <b>AND NOW THE BUILDING AS THE MAP PAINTS IT</b> (A262, `specs/building-portrait.md`; Joe's play note 5, <i>"on building
/// windows, the building should look like the actual in-game version"</i>, and his pick of the mocks, <i>"Yes, as
/// recommended"</i>: B, 120, S1). With the watercolour tick on, a card's picture is the map's own painted building — the very
/// pieces the map laid (<see cref="VillageMap.PaintedAt"/>), turned as it stands, its yard and stock with it, its wear and
/// a ruin's fallen roof — scaled by its footprint, its yard running off the edges. A site is drawn as the map draws a site:
/// the outline filling as it is built (over the building, when it is a repair). With the tick off, the map draws rectangles
/// and so does this, as it always did. A card that only calls <see cref="Show"/> (a bridge, a posed hall, a new building no
/// one has painted) keeps the rectangle.
/// </remarks>
public sealed partial class BuildingPortrait : Control
{
    /// <summary>Room round a painted building's footprint, each side, in tiles.</summary>
    internal const float PaintedMargin = 0.35f;

    private Color _fill;
    private float _wide = 0.8f;
    private float _tall = 0.8f;
    private ushort _facing;
    private BuildingBadge? _badge;
    private Condition _wear;
    private BuildingKind? _house;

    private VillageMap? _map;
    private SiteLook? _site;

    /// <summary>The map's runs this picture last drew, laid again for the picture's own scale only when they or it change.</summary>
    private VillageMap.RoofCache? _laidFor;
    private float _laidPpt;
    private readonly List<VillageMap.RoofRun> _laid = new();

    /// <summary>The badge at the picture's top right corner: its side and its room from the edges, logical px (A640).</summary>
    private const float BadgeSide = 46f, BadgeIn = 8f, BadgeDown = 6f;

    public BuildingPortrait()
    {
        ClipContents = true;
    }

    /// <summary>
    /// A site as the map draws it: its fill and edge colours, how full it is (<see cref="VillageMap.SiteShown"/>), and whether its edge
    /// says something — orange while its trees still stand, red while it is pulled down.
    /// </summary>
    internal readonly record struct SiteLook(Color Fill, Color Edge, float Shown, bool EdgeSays);

    /// <summary>The building's condition — the portrait weathers as the map does (D556).</summary>
    public Condition Wear
    {
        get => _wear;
        set
        {
            if (_wear != value)
            {
                _wear = value;
                QueueRedraw();
            }
        }
    }

    /// <summary>The map's painted building this picture shows, or null for the rectangle (the probe asks).</summary>
    internal VillageMap.RoofCache? Painted { get; private set; }

    /// <summary>The site this picture shows, or null (the probe asks).</summary>
    internal SiteLook? Site => _site;

    /// <summary>The badge this picture wears, or null (the probe asks).</summary>
    internal BuildingBadge? Badge => _badge;

    /// <remarks><c>house</c> is a house's row, for the marks its tier wears inside its walls (D722) — null for every other building.</remarks>
    internal void Show(Color fill, float wideTiles, float tallTiles, ushort facing, BuildingBadge? badge, BuildingKind? house = null)
    {
        _fill = fill;
        _wide = wideTiles;
        _tall = tallTiles;
        _facing = facing;
        _badge = badge;
        _house = house;
        Painted = null;
        _site = null;
        QueueRedraw();
    }

    /// <summary>After <see cref="Show"/>: the building the map painted where it stands, if the map is painting.</summary>
    internal void Paint(VillageMap map, Point? at)
    {
        _map = map;
        Painted = at is Point p ? map.PaintedAt(VillageMap.TileOf(p)) : null;
        QueueRedraw();
    }

    /// <summary>After <see cref="Show"/>: a workplace — painted as it stands, or a site as the map draws one.</summary>
    internal void Paint(VillageMap map, SimWorld world, Workplace place)
    {
        Paint(map, place.Position);
        if (place.Construction is ConstructionSite site)
        {
            (Vector2 _, float wide, float deep, ushort facing, Color fill, Color edge) = map.SiteShapeOf(world, place);
            _wide = wide;
            _tall = deep;
            _facing = facing;
            _site = new SiteLook(fill, edge, VillageMap.SiteShown(site), site.Demolishing || !world.FootprintIsClear(place));
        }
    }

    public override void _Draw()
    {
        // A picture of a world thing sits on aged paper (A643; a plain parchment square until then), the building inked on it as the map draws it.
        UiLook.DrawMark(this, "picture_ground", new Rect2(Vector2.Zero, Size));
        Vector2 centre = Size / 2f;

        if (Painted is not null || _site is not null)
        {
            float ppt = Mathf.Min(Size.X, Size.Y) / (Mathf.Max(_wide, _tall) + (2f * PaintedMargin));
            if (Painted is VillageMap.RoofCache held)
            {
                DrawThePainting(held, ppt);
            }

            if (_site is SiteLook site)
            {
                DrawTheSite(site, centre, ppt);
            }

            DrawTheBadge();
            return;
        }

        float longest = Mathf.Max(_wide, _tall) + 0.6f;
        float pixelsPerTile = Mathf.Min(Size.X, Size.Y) / longest;

        Vector2[] quad = VillageMap.FootprintQuadAt(centre, _wide, _tall, _facing, pixelsPerTile);
        Color fill = VillageMap.Weathered(_fill, _wear);
        DrawColoredPolygon(quad, fill with { A = 0.85f });
        if (_house is BuildingKind house)
        {
            foreach ((Vector2[] shape, Color colour) in VillageMap.HouseMarksAt(house, centre, _wide, _tall, _facing, pixelsPerTile))
            {
                DrawColoredPolygon(shape, VillageMap.Weathered(colour, _wear));
            }
        }

        for (int i = 0; i < 4; i++)
        {
            if (_wear == Condition.Ruin)
            {
                DrawDashedLine(quad[i], quad[(i + 1) % 4], VillageMap.Ink, 2f, 4f);
            }
            else
            {
                DrawLine(quad[i], quad[(i + 1) % 4], VillageMap.Ink, 2f);
            }
        }

        DrawTheBadge();
    }

    private void DrawTheBadge() =>
        _badge?.Draw(this, new Rect2(Size.X - BadgeSide - BadgeIn, BadgeDown, BadgeSide, BadgeSide), Colors.White);

    /// <summary>
    /// The map's runs through one transform, its centre on the picture's: fills and paintings as the map laid them, the pen
    /// lines laid again for this scale (their width is in pixels). ⚠️ The meshes are held until they are laid again — one laid
    /// and dropped is freed before Godot draws it (A261's trap).
    /// </summary>
    /// <remarks>
    /// ⭐ Each run by the map's own <see cref="VillageMap.AddRun(Rid, VillageMap.RoofRun, Transform2D, float)"/> (A642): this had a copy
    /// of it that knew the shared roof materials and not a version's own sheet, so every roof painted in versions (A608–A612) was
    /// drawn here with no painting, white — Joe's <i>"Yes, fix them"</i>.
    /// </remarks>
    private void DrawThePainting(VillageMap.RoofCache held, float ppt)
    {
        _drawnIn.Clear();
        if (!ReferenceEquals(_laidFor, held) || _laidPpt != ppt)
        {
            _laid.Clear();
            foreach (VillageMap.RoofRun run in held.Runs)
            {
                _laid.Add(run.Lines is { } lines ? VillageMap.RelaidForTheZoom(run, lines, ppt) : run);
            }

            _laidFor = held;
            _laidPpt = ppt;
        }

        var place = new Transform2D(new Vector2(ppt, 0f), new Vector2(0f, ppt), (Size / 2f) - (held.Signature.At * ppt));
        Rid canvas = GetCanvasItem();
        foreach (VillageMap.RoofRun run in _laid)
        {
            if (run.Mesh.GetSurfaceCount() == 0)
            {
                continue;
            }

            // A mill's sails stand where the map's are.
            Transform2D at = run.Turns ? place * VillageMap.SailsTurned(held.Hub, held.SailsAt) : place;
            _drawnIn.Add((run, _map!.AddRun(canvas, run, at)));
        }
    }

    /// <summary>What the picture last drew, and the painting each was drawn in.</summary>
    private readonly List<(VillageMap.RoofRun Run, CanvasTexture? In)> _drawnIn = new();

    /// <summary>The probe's: this building drawn into the picture now, with no frame, and what each run of it was drawn in.</summary>
    internal IReadOnlyList<(VillageMap.RoofRun Run, CanvasTexture? In)> DrawnFor(VillageMap map, VillageMap.RoofCache held)
    {
        _map = map;
        DrawThePainting(held, 40f);
        return _drawnIn;
    }

    /// <summary>
    /// A site: bare ground pegged and strung, its frame rising over that from the front by how far the work is (A643), and the map's
    /// coloured edge where that says something the pegs do not. On a building that stands and is painted (a repair, a taking down) the
    /// map's own wash over it: the band filled from its bottom edge, and the edge.
    /// </summary>
    private void DrawTheSite(SiteLook site, Vector2 centre, float ppt)
    {
        Vector2[] quad = VillageMap.FootprintQuadAt(centre, _wide, _tall, _facing, ppt);
        if (Painted is null)
        {
            Laid("picture_plot", 0f);
            if (site.Shown > 0.02f)
            {
                Laid("picture_frame_up", 1f - site.Shown);
            }

            if (site.EdgeSays)
            {
                Edge();
            }

            return;
        }

        DrawColoredPolygon(quad, site.Fill with { A = 0.18f });
        if (site.Shown > 0f)
        {
            DrawColoredPolygon(VillageMap.FootprintQuadAt(centre, _wide, _tall, _facing, ppt, 1f - site.Shown, 1f), site.Fill with { A = 0.55f });
        }

        Edge();

        void Edge()
        {
            for (int i = 0; i < 4; i++)
            {
                DrawLine(quad[i], quad[(i + 1) % 4], site.Edge, 2f);
            }
        }

        // The painting reaches a tenth past the ground each way: its pegs stand outside the walls.
        void Laid(string painting, float from)
        {
            RenderingServer.CanvasItemSetDefaultTextureFilter(GetCanvasItem(), RenderingServer.CanvasItemTextureFilter.LinearWithMipmaps);
            DrawColoredPolygon(
                VillageMap.FootprintQuadAt(centre, _wide * 1.2f, _tall * 1.2f, _facing, ppt, from, 1f), Colors.White,
                new[] { new Vector2(0f, from), new Vector2(1f, from), Vector2.One, new Vector2(0f, 1f) }, UiLook.Mark(painting));
        }
    }
}
