using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.World;
using Godot;

namespace Kith.Game;

/// <summary>How much explanation the map draws on top of the village.</summary>
/// <remarks>
/// One control for both the home-to-work routes and the gathering rings, because they answer
/// the same question — <em>why is that person walking over there?</em> — and splitting them
/// into two toggles would mean two controls for one thought.
/// <para>
/// It used to draw <em>catchment</em> rings, which were the fence a workplace enforced on how
/// far anybody could come from. That fence is deleted (`forests-and-gathering.md §3`), and a
/// ring here is now a gatherer's hut's <b>gathering</b> radius — the ground its yield is
/// computed from, which is a fact about the building rather than a rule about people.
/// </para>
/// </remarks>
public enum MapDetail
{
    /// <summary>Just the village. For watching rather than auditing.</summary>
    Off = 0,

    /// <summary>The selected villager's route, and their workplace's ring if it has one.</summary>
    Selected = 1,

    /// <summary>Everybody's route and every ring. Busy, and meant to be.</summary>
    All = 2,
}

/// <summary>
/// Draws the village: the valley, the homes, the places people work, and the people
/// walking between them.
/// </summary>
/// <remarks>
/// <para>
/// <b>Villagers are interpolated between ticks.</b> The sim moves them a whole tile at
/// a time, once per tick, and at one tick per second that would be a slideshow. So
/// this keeps each villager's previous tile — <em>view-side only</em>, never in sim
/// state — and lerps toward the current one using
/// <see cref="FixedTimestepDriver.Alpha"/>.
/// </para>
/// <para>
/// <b>⚠️ That bookkeeping rolls forward on the sim's tick and on nothing else</b>
/// (<see cref="AdvanceInterpolation"/>). Alpha says how far through a tick we are; it can
/// never say that a tick ended, and reading it as though it could is what put the jitter
/// Joe watched for months on the screen (D169).
/// </para>
/// <para>
/// <b>People who are standing on the same tile are fanned apart.</b> Four adults
/// resting at one house are four people, and drawing them at one point makes them look
/// like one. This is the whole phase's Success Test in miniature — "watching twelve
/// villagers is still legible" is unanswerable if twelve villagers render as three
/// dots. The offset is view-only; sim positions are untouched.
/// </para>
/// <para>
/// Reads sim state, never writes it (DESIGN.md §3).
/// </para>
/// </remarks>
public partial class VillageMap : Control
{
    // ⭐⭐ THE WORLD IS DRAWN ON PARCHMENT, IN THREE BANDS (D635, D637; `specs/world-legibility.md`). The ground and every
    // kind of ground sit at L* 50 and up; a thing with an area (a building, a heap, a beast, a boat) wears an ink outline
    // and keeps its fill's hue; a line, a mark or a villager's dot is dark, L* 29 or below, hue kept. Measured, not
    // guessed: the grass over parchment spans L* ~55–84 in every season, nothing lighter than it reaches 3:1, and 3:1
    // below its darkest common patch needs L* 29. `tools/legibility/check.py` holds every colour here to its band.
    // ⚠️ The UI stays slate: a UI picture of a world thing sits on a parchment chip (`Parchment`), never on slate.

    /// <summary>The paper the world is drawn on — Joe's pack's own ground (`seasonal-grass.md §6.0`).</summary>
    internal static readonly Color Parchment = new("#e6d6b0");

    /// <summary>The line every thing with an area is drawn round: dark sepia, 5:1 on the darkest common ground (D637).</summary>
    internal static readonly Color Ink = new("#2a2018");

    private static readonly Color Ground = Parchment;
    private static readonly Color Beyond = new("#c4b48f");
    private static readonly Color ValleyEdge = new("#8c7a5c");
    private static readonly Color GridLine = new("#d2c29c");
    internal static readonly Color HomeColour = new("#b98a52");

    // ⭐⭐ EACH HOUSE ITS OWN LOOK (`house-tiers.md §6`, D722; Joe, D717: *"each house state will needs its own look/design
    // changes so the player can see the upgrade"*). Three fills a step apart in hue AND value — timber brown, the stone
    // bridge's own grey, pale dressed stone — so the street reads its tiers in a glance and a colour-blind eye still has
    // the value step; each inked round like every building (D637), so `check.py` judges them by the outline. The roofs
    // are marks inside the walls: slate on the cottage, a darker two-storey slate on the manor (`HouseMarksAt`).

    /// <summary>The insulated manor's walls: pale dressed stone, lighter than the cottage's rubble grey.</summary>
    internal static readonly Color ManorColour = new("#cdc3ac");

    /// <summary>A cottage's slate roof, seen from above inside its stone walls.</summary>
    internal static readonly Color SlateColour = new("#66717a");

    /// <summary>A manor's roof: darker slate, its upper storey a step lighter.</summary>
    internal static readonly Color ManorRoofColour = new("#4a535c");

    /// <summary>A manor's yard wall: low dry stone, grey where a cabin's fence is brown — a line, so dark (D637's band).</summary>
    private static readonly Color StoneWallEdge = new("#3b3936");

    /// <summary>The colour a house of this row is drawn in — the map, the card and the bar read it here.</summary>
    internal static Color DwellingColourOf(BuildingKind kind) => kind switch
    {
        BuildingKind.Cottage => CottageColour,
        BuildingKind.Manor => ManorColour,
        _ => HomeColour,
    };

    /// <summary>
    /// How much of its ground a house is drawn over — the manor is plainly bigger on the same 2×1 (Joe, D718: <i>"I agree
    /// with your manor footprint/bigger drawing idea"</i>); every other building is drawn at 0.8 so neighbours stay apart.
    /// </summary>
    internal static float DrawnShareOf(BuildingKind kind) => kind == BuildingKind.Manor ? 0.92f : 0.8f;

    /// <summary>
    /// ⭐ The marks a house wears inside its walls, in its own turned frame — <b>none on the cabin</b>; on the cottage a slate
    /// roof, its ridge and one chimney; on the manor a darker roof, an upper storey stepped in from it, its ridge and two
    /// chimneys. The map, the card's picture and the probe all draw from this one list, so they cannot disagree.
    /// </summary>
    /// <remarks><c>wide</c> and <c>deep</c> are the drawn size in tiles, already scaled by <see cref="DrawnShareOf"/>.</remarks>
    internal static List<(Vector2[] Shape, Color Colour)> HouseMarksAt(
        BuildingKind kind, Vector2 centre, float wide, float deep, ushort facing, float pixelsPerTile)
    {
        var marks = new List<(Vector2[], Color)>();
        if (kind is not (BuildingKind.Cottage or BuildingKind.Manor))
        {
            return marks;
        }

        bool manor = kind == BuildingKind.Manor;
        float radians = facing * Mathf.Tau / 65536f;
        var along = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
        Vector2 At(float x) => centre + (along * x * pixelsPerTile);
        Vector2[] Quad(Vector2 at, float w, float d) => FootprintQuadAt(at, w, d, facing, pixelsPerTile);

        Color roof = manor ? ManorRoofColour : SlateColour;
        marks.Add((Quad(centre, wide * 0.86f, deep * 0.62f), roof));
        if (manor)
        {
            // The upper storey: a second roof stepped in from the first, a shade lighter, so the house reads two high.
            marks.Add((Quad(centre, wide * 0.60f, deep * 0.36f), roof.Lightened(0.18f)));
        }

        marks.Add((Quad(centre, wide * (manor ? 0.60f : 0.86f), deep * 0.07f), roof.Darkened(0.35f)));

        float chimney = Mathf.Min(wide, deep) * 0.2f;
        foreach (float x in manor ? new[] { -0.36f, 0.36f } : new[] { 0.3f })
        {
            marks.Add((Quad(At(wide * x), chimney, chimney), Ink));
        }

        return marks;
    }

    /// <summary>
    /// ⭐ THE CART COLOUR, ONE ANSWER (Slice H, `handcart.md §8`; chosen at D678 in <see cref="GoodsPalette"/>, moved here
    /// the day it had three drawings): a painted cart's slate blue-green, apart from every brown the valley draws and
    /// from the fish's river blue. The founders' cart quad, the chip parked beside a home, the rectangle behind a
    /// pushing villager and the warehouse's crate all read it from here; the goods palette hands it on.
    /// </summary>
    internal static readonly Color HandcartColour = new(0.42f, 0.54f, 0.58f);

    /// <summary>
    /// How far each condition pulls a building's paint toward grey, then toward black — sound, worn, failing, fallen in
    /// (`building-condition.md §6`, D556). Steps, not a gradient: the state is the fact a player reads, and a fill that
    /// crept darker every season would be a number dressed as a colour.
    /// </summary>
    private static readonly float[] WornDulled = { 0f, 0.3f, 0.5f, 0.7f };

    private static readonly float[] WornDarkened = { 0f, 0.12f, 0.25f, 0.4f };

    /// <summary>A building's paint in its condition — the map's fill and the card's portrait both read it.</summary>
    internal static Color Weathered(Color colour, Condition state)
    {
        int step = Mathf.Clamp((int)state, 0, WornDulled.Length - 1);
        if (step == 0)
        {
            return colour;
        }

        float grey = colour.Luminance;
        return colour.Lerp(new Color(grey, grey, grey, colour.A), WornDulled[step]).Darkened(WornDarkened[step]);
    }

    /// <summary>A household's fence — the outline of its plot's painted ground (D386).</summary>
    private static readonly Color FenceEdge = new("#583b1d");

    /// <summary>The stakes round a claimed seam (D613) — darker than a fence, so a seam being worked reads as its own thing.</summary>
    private static readonly Color PalisadeEdge = new("#3f2d1a");

    /// <summary>The door: a darker notch on the house's front edge, the lane side (D386).</summary>
    internal static readonly Color DoorColour = new("#4a3421");
    private static readonly Color GranaryColour = new("#d8c56a");
    private static readonly Color WarehouseColour = new("#8a7a63");
    private static readonly Color BerryColour = new("#5aa04a");
    private static readonly Color TreeColour = new("#2f6b3a");

    /// <summary>The generated river (D18).</summary>
    /// <remarks>
    /// Deliberately the most distinct colour on the map. Water is about to become the
    /// one thing a villager cannot walk over (D40), so it needs to read as an obstacle
    /// at a glance and long before a bridge exists to argue with it.
    /// </remarks>
    private static readonly Color WaterColour = new("#6f97ad");

    /// <summary>
    /// ⭐ The water where it meets the land — <b>this is the shoreline now</b> (D342).
    /// </summary>
    /// <remarks>
    /// <b>The bank used to be a traced polyline over the water tiles (D337), and it was drawn half
    /// a tile off them (D338) and came out as a chain of scallops.</b> A river is shallow at its
    /// edge; the bake lerps between this and <see cref="WaterColour"/> by how decisively the water
    /// field won at each pixel, which is the same contour as the fill **by construction**. *There
    /// is no second shape to get wrong any more.*
    /// </remarks>
    internal static readonly Color ShallowsColour = new("#9cbccb");

    /// <summary>A fishing hut — the river's colour, lifted so the hut reads against it.</summary>
    private static readonly Color FisheryColour = new(0.42f, 0.68f, 0.78f);

    /// <summary>Generated woodland. Quieter than the tree stand that stands in it.</summary>
    private static readonly Color ForestColour = new("#9aa47a");

    /// <summary>Young trees — <b>between bare ground and woodland, and visibly so</b>.</summary>
    /// <remarks>
    /// ⭐⭐ It had NO COLOUR AT ALL until D221 (Joe, from a screenshot). `ColourOf`'s
    /// <c>_ =&gt;</c> arm handed it <see cref="ForestColour"/>, so a sapling was drawn as a mature
    /// tree and a freshly planted patch looked identical to old woodland.
    /// <para>
    /// <b>That is D125's own argument broken in the one place it was making it:</b> a sapling is
    /// its own ground rather than a hidden countdown *because it is visible* — *"the player can
    /// see their wood coming back, see where it has not"*. Drawn as forest, it could not.
    /// </para>
    /// <para>
    /// Lighter and yellower than <see cref="ForestColour"/>, so young growth reads as thinner
    /// than old wood at a glance, and clearly not <see cref="Ground"/>.
    /// </para>
    /// </remarks>
    private static readonly Color SaplingColour = new("#b3b98d");

    /// <summary>A canopy, a shade below the ground it stands on so the wood has texture (D337) — and still in the ground's
    /// band (D637): trees are scenery, and a dark wood would be the loudest thing on the map. How trees finally look is Joe's
    /// (`world-legibility.md §7`, call 4).</summary>
    internal static readonly Color TreeCanopy = new("#7d8c5c");

    /// <summary>A young tree — smaller, lighter, and obviously not yet timber.</summary>
    private static readonly Color SaplingCanopy = new("#98a56f");

    /// <summary>Keeps the trees' scatter out of step with the animals' (D337).</summary>
    private const int TreeSalt = 5701;

    /// <summary>A boulder on a stone seam — paler than the seam it sits on, so it reads as a lump.</summary>
    private static readonly Color Boulder = new("#cdc6b8");

    /// <summary>A lump of ore on an iron seam — darker and redder than the ground round it.</summary>
    private static readonly Color OreLump = new("#5c3424");

    /// <summary>Salt for the deposit scatter, so a seam and a wood on the same tile never share a layout.</summary>
    private const int DepositSalt = 8329;

    /// <summary>A stone seam — pale and dry against the grass, so it reads as bare ground.</summary>
    private static readonly Color RockColour = new("#b4ab99");

    /// <summary>An iron seam. Rusted, and warmer than the stone so the two never blur.</summary>
    /// <remarks>
    /// <b>Two seams a player must tell apart at a glance</b> (D67: you go after a seam
    /// because you can see it), so they differ in hue rather than only in lightness —
    /// which is also the one difference that survives being colour-blind.
    /// </remarks>
    private static readonly Color IronColour = new("#b9906f");

    // ---------------------------------------------------------------
    //  The field, in its three states (`specs/crops-and-orchards.md`)
    // ---------------------------------------------------------------
    //
    // ⭐⭐ THESE ARE THE MECHANIC, NOT A DECORATION, AND THAT IS THE WHOLE ARGUMENT FOR CROPS.
    // `environment-and-seasons.md §5.1` proposed a seasonal yield CURVE — three multipliers on
    // foraging — and its own account of what the player would see was *"a villager simply comes
    // home with more in autumn"*, offered as a virtue because it needed no UI. That is the
    // objection: it is a number going up where nobody can watch it. A field is bare, then sown,
    // then standing, then bare again, and **the difference on the screen is the feature**.
    //
    // ⚠️ AND THEY HAD TO BE NAMED HERE OR THEY WOULD HAVE SHIPPED AS WOODLAND. `ColourOf`'s
    // default arm is `ForestColour` — a deliberate choice for the sapling, and a trap for
    // anything else appended to `Terrain`. Three new values would have drawn a farm as a wood
    // in every season, which is D108's silent-default finding arriving in the view.

    /// <summary>Ploughed and bare. Winter and early spring — turned earth, warm and dark.</summary>
    private static readonly Color FieldColour = new("#b39874");

    /// <summary>Sown. Young growth: green, but paler and yellower than the woods.</summary>
    private static readonly Color SownColour = new("#a8b07a");

    /// <summary>Standing ripe. The one colour on the map that says "come and take this".</summary>
    /// <remarks>
    /// <b>Differs from <see cref="SownColour"/> in hue as well as lightness</b>, on the rule
    /// D67 set for the two seams: the difference a player has to read at a glance is the one
    /// that must survive being colour-blind.
    /// </remarks>
    private static readonly Color RipeColour = new("#d6b55c");

    /// <summary>A fruit tree's ground (7C) — a STAND-IN, a tended orchard green.</summary>
    private static readonly Color OrchardColour = new("#6f9a46");

    /// <summary>A fruit tree in fruit (7C) — a STAND-IN, russet among the leaves.</summary>
    private static readonly Color FruitingColour = new("#a8743a");

    /// <summary>The woodcutter's hut — a workplace, not a stand of trees.</summary>
    private static readonly Color HutColour = new("#9a6b3f");

    /// <summary>The market (D14), which is both a workplace and a store.</summary>
    private static readonly Color MarketColour = new("#c98f4a");

    // A library reads as ink rather than as grain or timber — deliberately unlike every other
    // building on the map, because it is the only one that produces nothing you can eat, burn or
    // build with. Cool blue against a palette that is otherwise earth and harvest.
    internal static readonly Color LibraryColour = new("#6a7fc9");

    // The town hall is cut stone with the founders' names on it — pale, and the lightest thing on
    // the map. It is next to the library on the wheel because they are the two buildings that
    // produce nothing the village can eat, burn or build with, and far enough from it that
    // *"which of those two blue squares is which?"* is never a question.
    internal static readonly Color TownHallColour = new("#b9b2a6");

    // A well is a ring of stone round dark water (D427) — the rock's grey, a shade lighter so it
    // reads as dressed stone rather than a boulder, with the fishery's water at its heart.
    internal static readonly Color WellColour = new("#8d8577");

    /// <summary>A wooden bridge's planks (D546) — weathered timber, darker than a hut so it reads over the water.</summary>
    internal static readonly Color BridgeColour = new("#8a6a48");

    /// <summary>A stone bridge (D546) — dressed grey, lighter than the rock seams so the two are not confused.</summary>
    internal static readonly Color StoneBridgeColour = new("#a8a49b");

    /// <summary>
    /// The stone cottage's walls (D722): the stone bridge's grey — one stone, one colour on the map. ⚠️ Declared after it:
    /// a static field reads another in the order they are written, and one read before it is set is transparent black.
    /// </summary>
    internal static readonly Color CottageColour = StoneBridgeColour;

    /// <summary>The ring round a store with no room left (D140).</summary>
    /// <remarks>
    /// Warm amber rather than red. A full store is not a disaster — it is usually a village
    /// doing well at something — and §1.1 wants the player to look, not to panic.
    /// </remarks>
    private static readonly Color FullStoreColour = new("#5c3a01");

    /// <summary>The ring a full store wears, for a card's picture (D376).</summary>
    internal static Color FullStoreRing => FullStoreColour;

    /// <summary>The ring an idle workplace wears, for a card's picture (D376).</summary>
    internal static Color IdleWorkplaceRing => IdleWorkplaceColour;

    /// <summary>A store's map colour, for a card's picture (D376).</summary>
    internal static Color ColourOf(StoreKind kind) => kind switch
    {
        StoreKind.Granary => GranaryColour,
        StoreKind.Warehouse => WarehouseColour,

        // The barn and the post draw as their trades (D596): the store IS the building the herdsman and merchant work at.
        StoreKind.Barn => TradeGlyph.ColourOf(JobKind.Herdsman),
        StoreKind.TradingPost => TradeGlyph.ColourOf(JobKind.Merchant),

        // The founders' cart in the cart colour (Slice H, `handcart.md §8`; `art-inventory.md`'s gap) — it borrowed the market's.
        StoreKind.Cart => HandcartColour,
        _ => MarketColour,
    };

    /// <summary>The ring round a workplace that cannot do its job (D147).</summary>
    /// <remarks>
    /// <b>Cool, where the full-store ring is warm</b>, because they are different facts and the
    /// player should be able to tell them apart without reading anything. A full store is
    /// usually a village doing well at something; an idle hut never is. Still not red — the fix
    /// is always a decision rather than an emergency (§0.1).
    /// </remarks>
    private static readonly Color IdleWorkplaceColour = new("#024665");

    /// <summary>A building marked out but not yet raised (D43).</summary>
    private static readonly Color SiteColour = new("#8f9aa8");

    // A building coming down reads as warm rust against the site's cool grey -- the two are the
    // same shape doing opposite things, so colour is what tells them apart at a glance.
    private static readonly Color DemolishColour = new("#b5714a");

    // A site's line is its fill's hue, dark (D637): the fill says which kind of work, the line is what reads on parchment.
    private static readonly Color SiteEdge = new("#38424e");

    private static readonly Color DemolishEdge = new("#6a310d");

    /// <summary>Land the player has painted for housing (D42). Faint on purpose — but seen on parchment (ΔE 5, D637).</summary>
    private static readonly Color ResidentialColour = new("#b98a52", 0.28f);

    /// <summary>Ground the village has been told to clear (D87).</summary>
    /// <remarks>
    /// <b>Warmer and stronger than the residential wash</b>, because the two overlap on the
    /// map and mean opposite things — one says *you may build here*, the other says *this is
    /// coming down*. Still translucent: it is an instruction about the ground, not a new kind
    /// of ground, and a marked wood must still read as a wood.
    /// </remarks>
    private static readonly Color HarvestColour = new("#d8892f", 0.26f);

    /// <summary>
    /// ⭐ Marked ground with nothing left on it — <b>a standing order that is waiting,
    /// not shouting</b> (D343).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Joe, at a felled-out circle under his forager's hut: *"lets solve for this thing that
    /// shouldn't even show up."*</b> ⛔ **It should show up — that is his own D127.**
    /// Un-painting cleared ground was tried and rejected: *"with regrowth, a bare painted tile is
    /// not finished work — it is work that is waiting."* The wood comes back and the village
    /// fells it again, because he asked it to.
    /// </para>
    /// <para>
    /// ⛔ <b>So it cannot be hidden either.</b> An invisible standing instruction that fells
    /// a wood years later is exactly the unexplainable behaviour §1.1 forbids, and it is
    /// what D42 and D123 deleted in another medium. **The outline stays at full strength** —
    /// *this ground is spoken for* — and only the fill drops away, because the fill is what
    /// says *there is work here now*.
    /// </para>
    /// </remarks>
    private static readonly Color HarvestWaitingColour = new("#d8892f", 0.07f);

    /// <summary>The red brush's ink, at full strength — the bar's glyph borrows it, so the button and the map agree.</summary>
    /// <remarks>⚠️ Declared ABOVE the two colours made from it: static fields initialise in source order, and below them it would still be transparent black when they read it.</remarks>
    public static readonly Color DestroyTone = new("#a8202a");

    /// <summary>Ground the village has been told to DESTROY, goods and all (D494).</summary>
    /// <remarks>
    /// <b>Red, darker and stronger than the harvest orange</b> (Joe: *"a red (destructive) brush"*),
    /// because the two mean different losses — orange is *taken and kept*, red is *taken and lost*.
    /// ⚠️ Red against orange is the pair a red-green colour-blind eye separates worst, so the
    /// difference is carried by LIGHTNESS as well as hue (this is far darker) and by the stronger
    /// fill — and it wants Joe's eyes in play (D332's argument for the cool work-ground wash).
    /// </remarks>
    private static readonly Color DestroyColour = DestroyTone with { A = 0.34f };


    /// <summary>Ground a building has been given to work (D86).</summary>
    /// <remarks>
    /// <b>Cool, where the other two zone washes are warm</b>, because it means a different
    /// kind of thing and the three overlap: residential says <em>the village may build
    /// here</em>, harvest says <em>this is coming down</em>, and this says <em>a named
    /// building works this</em>. Two warm washes and a cool one is a distinction that
    /// survives being seen out of the corner of your eye, and being colour-blind.
    /// </remarks>
    private static readonly Color WorkGroundColour = new("#4a9ba8", 0.16f);

    // ⭐ THE BORDERS ARE THE SAME HUES AT FULL STRENGTH (D332). The wash says *this ground is
    // spoken for*; the line says *this far and no further*, and it is the line that has to survive
    // being read at a glance over terrain. **Same colour, so it is obviously the same zone** —
    // a border in a new hue would be a fourth thing to learn.
    //
    // ⚠️ On parchment they are the same hues DARK (D637), and the housing and clearing edges, which darken to nearly one
    // brown, are told apart by the housing edge being DASHED (`DrawTheZoneOutlines`) — a second difference, not a hue.
    private static readonly Color ResidentialEdge = new("#5d3902");

    private static readonly Color HarvestEdge = new("#613700");

    private static readonly Color DestroyEdge = new("#880019");

    private static readonly Color WorkGroundEdge = new("#024851");

    /// <summary>The selected building's own ground, brighter than everybody else's.</summary>
    private static readonly Color WorkGroundMine = new("#5fc8d8", 0.30f);

    /// <summary>Grass worn through to earth where people walk — a footpath (D358).</summary>
    private static readonly Color WornPath = new("#8c7457", 0.60f);

    /// <summary>A packed trail: the earth trodden hard and darker (D358) — still ground, so still in its band (D637).</summary>
    private static readonly Color PackedPath = new("#8a7056", 0.75f);

    /// <summary>The wear overlay's wash — how trodden a tile is, whether or not it reads as a path yet (D358).</summary>
    private static readonly Color WearWash = new("#e0a868", 0.70f);

    // Lines, marks and the villagers' dots: dark, hue kept (D637). The selection is violet, a hue nothing else on the map
    // uses — gold went the full-store ring's brown when darkened (ΔE 8).
    private static readonly Color GhostFine = new("#004c1b");

    /// <summary>The outline round a building picked up to move, where it stands (D947): pale, so the ghost is the thing aimed.</summary>
    private static readonly Color MovingFromEdge = new("#f3e6b0");
    private static readonly Color GhostWarned = new("#523e01");
    private static readonly Color GhostRefused = new("#7e1b1d");
    internal static readonly Color AdultColour = new("#454135");

    internal static readonly Color ChildColour = new("#02465f");
    internal static readonly Color ElderColour = new("#5d3900");
    private static readonly Color SelectedRing = new("#59238e");

    /// <summary>Closest the camera will get, in pixels per tile.</summary>
    private const float MaxPixelsPerTile = 48f;

    /// <summary>
    /// How much of the valley's <b>width</b> is on screen when zoomed fully out.
    /// </summary>
    /// <remarks>
    /// Joe's requirement was "zooming out full should let you see most of the full
    /// map, but not all of it". The map panel is wide and short — roughly 4.6:1 —
    /// against a 1.5:1 valley, so "most but not all" is only meaningful along the
    /// width; vertically you pan. That is the practical reading of the requirement
    /// given the shape of the panel, not a fudge.
    /// </remarks>
    private const float ZoomedOutShowsThisMuchOfTheWidth = 0.8f;

    /// <summary>Tiles per second the camera pans, measured on screen rather than in
    /// the world — so it feels the same however far you are zoomed in.</summary>
    private const float PanPixelsPerSecond = 520f;

    private const float ZoomStep = 1.12f;

    /// <summary>How far apart people on the same tile are drawn, in tiles.</summary>
    private const float FanRadiusTiles = 0.30f;

    /// <summary>
    /// The two ends of this frame's glide for each villager: the tile they were on last
    /// tick, and the tile they are on now.
    /// </summary>
    /// <remarks>
    /// <b>Both ends are kept because only the sim knows when a tick happened.</b> Alpha says
    /// how far through a tick we are; it never says that one ended. Advancing this on a
    /// reading of alpha is what D169 fixed.
    /// </remarks>
    /// <remarks>
    /// ⭐ <b>And the crowd fan's two ends (D525).</b> The fan used to be worked out every frame from
    /// everyone on a tile and added unglided, so a walker crossing a busy tile was shoved off their line
    /// and everyone standing there re-ranked — an instant jump of up to 0.6 of a tile, measured at 108–135
    /// in every 1,000 villager-ticks: <b>the skip Joe kept seeing</b> (`tools/harness/ZzSkip.cs`). Now it
    /// is worked out once a tick, among the people STANDING on a tile, and glides like the position.
    /// </remarks>
    private readonly Dictionary<int, (Vector2 Previous, Vector2 Current, Vector2 FanPrevious, Vector2 FanCurrent)> _tiles = new();

    /// <summary>
    /// The sim tick <see cref="_tiles"/> was last advanced for. <see cref="ulong.MaxValue"/>
    /// until the first frame, which cannot collide with a real tick.
    /// </summary>
    private ulong _interpolatedThroughTick = ulong.MaxValue;

    /// <summary>
    /// ⭐ When each villager's meal mark stops showing, on <see cref="_mealClock"/> (gridless slice 7c, D531) — written
    /// once a tick for whoever ate (<see cref="MarkTheMeals"/>), read by the draw, pruned with the dead.
    /// </summary>
    private readonly Dictionary<int, double> _mealShownUntil = new();

    /// <summary>The map's own clock for the meal mark: real seconds, summed from frame deltas. View only.</summary>
    private double _mealClock;

    /// <summary>
    /// ⭐ WHO CARRIES A PAIL (`water-need.md §5` step 6): <c>false</c> — an empty one — on the way to the well or the river,
    /// <c>true</c> once they have drawn and until they are home. View only, remembered from the states the sim reports a tick
    /// at a time (<see cref="CarryTheWater"/>): the sim holds no "carrying water" fact (water is not a good, call 1A), so a
    /// save loaded mid-walk shows no pail on that one walk — never a wrong one.
    /// </summary>
    private Dictionary<int, bool> _pails = new();

    /// <summary>The world <see cref="_pails"/> was remembered from; a new or loaded one starts with nobody carrying.</summary>
    private SimWorld? _pailsOf;

    /// <summary>How long a meal mark shows — <b>real time</b>, so it reads at every speed (Joe: "a fixed half second").</summary>
    internal const double MealMarkSeconds = 0.5;

    private SimWorld? _world;
    private double _alpha;
    private int _selectedVillagerId;
    private GridPos? _selectedTile;
    private MapDetail _detail = MapDetail.Selected;

    /// <summary>
    /// Raised when the player clicks the map while not placing anything.
    /// </summary>
    /// <remarks>
    /// <b>A tile, not a building id.</b> The three things that can stand on a tile —
    /// a store, a workplace and a home — live in three lists with three independent id
    /// spaces, and the market is deliberately <em>both</em> a store and a workplace at
    /// one position (D36's known seam). Selecting a tile and asking the sim what is
    /// there describes the market correctly without having to pick which of its two
    /// halves the player meant.
    /// </remarks>
    public event System.Action<GridPos>? BuildingClicked;

    /// <summary>
    /// The player right-clicked the ground with nothing in hand (D390, Joe: *"consider having the
    /// 'what's here' window show on right-click by default — its a bit annoying, but its
    /// useful"*). The tile under the point, resolved as a left-click resolves it; the shell opens
    /// <i>What's here</i> for it, or closes it on the same tile twice.
    /// </summary>
    public event System.Action<GridPos>? WhatsHereAsked;

    /// <summary>
    /// The player clicked a heap's chip (D396, Joe: *"piles of resources on the ground should be
    /// clickable"*). The tile the heap lies on — which may be a store's own tile, a heap at a
    /// door (D370) — so the shell shows <i>What's here</i> for the heap rather than the building.
    /// </summary>
    public event System.Action<GridPos>? HeapClicked;

    /// <summary>
    /// The player clicked on a person rather than on the ground (Joe, 2026-08-09).
    /// </summary>
    /// <remarks>
    /// <b>A villager id, and here it can be one</b>, unlike the tile above: a person is a
    /// single thing in a single list, and two of them standing on one tile are still two
    /// people. The tile-not-id argument was about buildings sharing a position, which people
    /// do all day and buildings do only at D36's seam.
    /// </remarks>
    public event System.Action<int>? VillagerClicked;

    private Vector2 _centreTile;

    /// <summary>The tile the view is centred on — <b>for the probe</b> (D900).</summary>
    internal Vector2 CentredOn => _centreTile;

    /// <summary>Never zero, so the very first frame — before layout has given the
    /// panel a size — cannot divide by it.</summary>
    private float _pixelsPerTile = 16f;

    /// <summary>The zoom — the look switch's, to bring the camera back where it was (<c>alternate-ui.md §3</c>, A577).</summary>
    internal float PixelsPerTile => _pixelsPerTile;

    private bool _framed;

    public override void _Ready()
    {
        // Wheel events only reach _GuiInput when the cursor is actually over the map,
        // which is what stops the map zooming while you are scrolling the village log.
        MouseFilter = MouseFilterEnum.Stop;
    }

    /// <summary>Hand the map the state to draw. Called every frame by <see cref="Main"/>.</summary>
    public void Present(
        SimWorld world, double alpha, int selectedVillagerId, GridPos? selectedTile, MapDetail detail)
    {
        _world = world;
        _alpha = alpha;
        _selectedVillagerId = selectedVillagerId;
        _selectedTile = selectedTile;
        _detail = detail;

        if (!_framed && Size.X > 0f)
        {
            CentreOnTheVillage();
        }

        QueueRedraw();
    }

    /// <summary>
    /// ⭐ This map is the new-valley screen's preview (A150, `new-game-screen.md §12.10`; Joe: <em>"Can the preview be
    /// watercolor painted? with trees and ore seams"</em>): the valley, its woods and deposits and the canopy, and nothing a
    /// village puts down or anyone who walks; no keys, no clicks; its camera set by <see cref="LookAt"/>. Off in play.
    /// </summary>
    internal bool IsAPreview { get; set; }

    /// <summary>
    /// The preview's camera (A150): <paramref name="centreTile"/> at the map's centre at <paramref name="pixelsPerTile"/>,
    /// as given — the screen's own camera stops at the valley's edge, so the play camera's clamps are not asked.
    /// </summary>
    internal void LookAt(Vector2 centreTile, float pixelsPerTile)
    {
        _centreTile = centreTile;
        _pixelsPerTile = Mathf.Max(0.01f, pixelsPerTile);
        _framed = true;
        QueueRedraw();
    }

    /// <summary>
    /// Frame the settlement: centred on where people live, zoomed so their homes and
    /// the work around them fill the panel.
    /// </summary>
    /// <remarks>
    /// The map used to do this every frame, fitting every workplace on screen. Once
    /// there were forage sites seven tiles out and a settlement three tiles across,
    /// that meant the village was a permanent smudge in the middle of an empty panel.
    /// Framing is now something that happens when you ask for it.
    /// </remarks>
    public void CentreOnTheVillage()
    {
        if (_world is null || Size.X <= 0f || Size.Y <= 0f)
        {
            return;
        }

        // Frame the HOMES, not every workplace. Fitting the workplaces is what the map
        // used to do, and with forage sites seven tiles out it meant the settlement
        // was a permanent smudge in an empty panel. Homes are where the people are.
        var min = new Vector2(float.MaxValue, float.MaxValue);
        var max = new Vector2(float.MinValue, float.MinValue);
        int homes = 0;

        for (int i = 0; i < _world.Households.Count; i++)
        {
            Household household = _world.Households[i];
            if (_world.LivingMembersOf(household) == 0)
            {
                continue;
            }

            // A family with no house yet (D70) has nothing to frame — they are standing at
            // the cart, which the founding site already accounts for.
            if (household.HomeTile is not GridPos standing)
            {
                continue;
            }

            var home = new Vector2(standing.X, standing.Y);
            min = min.Min(home);
            max = max.Max(home);
            homes++;
        }

        if (homes == 0)
        {
            min = Vector2.Zero;
            max = Vector2.Zero;
        }

        _centreTile = (min + max) / 2f;

        // Margin enough that the nearest work is on screen too, and that a village of
        // two houses is not framed so tightly it fills the window.
        const float marginTiles = 5f;
        Vector2 span = (max - min) + (Vector2.One * marginTiles * 2f);

        // ⭐ THE VILLAGE'S MIDDLE ONCE IT HAS ONE (W12, `gifts.md §5.1`): Home centres on the fountain, zoomed out far enough
        // that every home the box above framed is still on screen.
        if (_world.TheFountain is Well fountain)
        {
            var middle = new Vector2(fountain.Tile.X, fountain.Tile.Y);
            Vector2 reach = homes == 0 ? Vector2.Zero : (max - middle).Max(middle - min);
            _centreTile = middle;
            span = (reach * 2f) + (Vector2.One * marginTiles * 2f);
        }

        // Fit BOTH axes — whichever is tighter wins. The panel is much wider than it
        // is tall, so for anything but the founding village that will be the height.
        SetZoom(Mathf.Min(Size.X / span.X, Size.Y / span.Y));
        ClampCentre();
        _framed = true;
    }

    // ---------------------------------------------------------------
    //  Camera
    // ---------------------------------------------------------------

    public override void _Process(double delta)
    {
        if (_world is null)
        {
            return;
        }

        // The meal mark's clock (D531): real seconds, so half a second is half a second at any speed.
        _mealClock += delta;

        // The people's clock (A130): the game's speed, capped at 1.5×; still while the village is paused.
        TickThePeopleClock(delta);

        // Tobin's turnout (A452): the wagon's roll, his stride and the turn, kept a frame on the people's clock.
        StepTobinsTurnout();

        // The walk-in's clock (D573): real seconds too, but still while the village is paused.
        TickTheWalkClock(delta);

        // The river's clock (A45): real seconds while the village runs and the water may move.
        TickTheFlowClock(delta);

        // The night's fade (A249): real seconds, paused or not — the player's own switch.
        TickTheNight(delta);

        // A preview takes no keys (A150): WASD typed into the new-valley screen's boxes must not pan it.
        if (IsAPreview)
        {
            return;
        }

        // Polled rather than event-driven: held keys have to pan smoothly, and key
        // events only fire on press and repeat.
        // ⛔ AND NOT WHILE SOMEBODY IS TYPING (D379). This used to say polling globally was safe
        // *"because the UI has no text fields for WASD to be typed into"* — true until a card
        // grew a rename box (D376). Joe, naming a building: *"typing wsad as part of a building
        // name moves the game camera too."* A focused LineEdit consumes the key EVENTS, so the
        // bound keys already stay out of it; the poll does not go through events, so it has to
        // ask. A SpinBox's editor is a LineEdit as well, so the stock-limit boxes are covered.
        if (GetViewport().GuiGetFocusOwner() is LineEdit)
        {
            return;
        }

        var direction = Vector2.Zero;
        if (Input.IsPhysicalKeyPressed(Key.W)) { direction.Y -= 1f; }
        if (Input.IsPhysicalKeyPressed(Key.S)) { direction.Y += 1f; }
        if (Input.IsPhysicalKeyPressed(Key.A)) { direction.X -= 1f; }
        if (Input.IsPhysicalKeyPressed(Key.D)) { direction.X += 1f; }

        if (direction == Vector2.Zero)
        {
            return;
        }

        // Divided by the zoom, so a keypress moves the same distance across the SCREEN
        // whether you are looking at one house or the whole valley.
        float tiles = PanPixelsPerSecond * (float)delta / _pixelsPerTile;
        _centreTile += direction.Normalized() * tiles;
        ClampCentre();
        QueueRedraw();
    }

    // ---------------------------------------------------------------
    //  Build mode (D43)
    // ---------------------------------------------------------------

    /// <summary>What the player is about to put down, or null when just looking.</summary>
    private BuildingKind? _building;

    /// <summary>Which way the building in the player's hand is turned (gridless 2b, D320).</summary>
    /// <remarks>
    /// ⭐ <b>View state, not sim state, until the moment it is marked.</b> A ghost being turned is a
    /// decision in progress; only placing it makes it a fact about the village.
    /// ⚠️ <b>A sixteenth of a turn per press is a UI choice, not a limit of the type.</b>
    /// <c>Angle</c> holds 65,536 of them (D318); 22.5° is simply what a keypress can aim. *If a
    /// finer control ever wants it — a drag, a modifier — the type is already there.*
    /// </remarks>
    private Angle _ghostFacing;

    /// <summary>
    /// ⭐ Whether the player has turned the ghost since taking this building from the bar (`doors.md §12.3`, Joe's call 4).
    /// Until they have, it faces the nearest store as the cursor moves; once they have, the turn is kept.
    /// </summary>
    private bool _ghostTurned;

    /// <summary>Which way the ghost in hand is turned — <b>for the probe</b> (D401). Setting it counts as a turn.</summary>
    internal Angle GhostFacing
    {
        get => _ghostFacing;
        set
        {
            _ghostFacing = value;
            _ghostTurned = true;
        }
    }

    /// <summary>Whether the ghost has been turned by hand — <b>for the probe</b> (`doors.md §12.6`).</summary>
    internal bool GhostTurned
    {
        get => _ghostTurned;
        set => _ghostTurned = value;
    }

    /// <summary>True when the next click pulls a building down instead of raising one.</summary>
    private bool _demolishing;

    /// <summary>Painting homes: 0 not, 1 painting, -1 erasing.</summary>
    private int _brush;

    /// <summary>How wide the brush is, in tiles either side. <b>The wheel drives it</b> (D327).</summary>
    /// <remarks>
    /// <para>
    /// A brush rather than a single tile, because a residential area is a
    /// <em>neighbourhood</em> — asking the player to paint it a tile at a time would be
    /// exactly the click-farm zoning exists to avoid (D42). ⭐ <b>And a brush that is always the
    /// same size is that click-farm again</b> the moment the ground the player has in mind is
    /// bigger or smaller than five tiles across.
    /// </para>
    /// <para>
    /// ⛔ <b>DELIBERATELY NOT WRITTEN BY <see cref="SetTool"/>, unlike every other brush field.</b>
    /// The size and the shape are settings that outlive what is in hand: picking up the harvest
    /// brush after sizing the land brush must not silently resize it. <c>SetTool</c> stays the one
    /// writer of the fields that say *what* is held (`specs/build-bar.md §5.1`, three bugs); these
    /// two say *how*, and they are outside that set on purpose.
    /// </para>
    /// </remarks>
    /// <remarks>
    /// ⛔⛔ <b>IN SUB-TILES SINCE D336, AND THE SENTENCE STILL SAYS TILES.</b> The brush lays down
    /// quarter-tiles because that is the only way a small round brush can be round (D335); it is
    /// *described* in tiles because that is what the valley is measured in and what every other
    /// number the player has learned is in. **Two units for one quantity is D322's trap**, so the
    /// conversion lives in exactly one place — <c>BrushStroke.AcrossInTiles</c>, where the words
    /// are made.
    /// </remarks>
    private int _brushRadius = BrushStroke.DefaultSubRadius;

    /// <summary>Whether the brush is a square or a round (D327). Square is what has always shipped.</summary>
    private BrushShape _brushShape = BrushShape.Square;

    /// <summary>
    /// ⭐ How far the square brush is turned (Joe's play note 10, D899) — like its size and its shape, a setting that outlives
    /// what is in hand. A round brush has nothing to turn, and keeps it for when the brush is square again.
    /// </summary>
    private Angle _brushTurn = Angle.Zero;

    /// <summary>How far the square brush is turned — <b>for the probe</b>.</summary>
    internal Angle BrushTurn => _brushTurn;

    /// <summary>Whether what is in the hand turns: a square brush.</summary>
    private bool HoldsABrushThatTurns => _brush != 0 && _brushShape == BrushShape.Square;

    /// <summary>⭐ The quarter-tiles under the brush at this point — what the stroke paints and what the outline is drawn round.</summary>
    private List<SubTile> UnderTheBrush(SubTile centre) => BrushStroke.SubTilesUnder(centre, _brushRadius, _brushShape, _brushTurn);

    /// <summary>What shape the brush is set to, so the bar can say so.</summary>
    public BrushShape BrushShapeInHand => _brushShape;

    /// <summary>Swap the brush between a square and a round — the bar's button and <c>B</c>.</summary>
    /// <remarks>
    /// ⚠️ Redraws and re-announces even when no brush is held, because the sentence and the preview
    /// are the only places the setting is visible and the player may well set it before picking a
    /// brush up.
    /// </remarks>
    public void CycleBrushShape()
    {
        _brushShape = _brushShape == BrushShape.Square ? BrushShape.Round : BrushShape.Square;
        Announce();
        QueueRedraw();
        BrushChanged?.Invoke();
    }

    /// <summary>Raised when the brush's size or shape changes, so the bar can relabel its button.</summary>
    public event System.Action? BrushChanged;

    /// <summary>How the brush reads in a sentence — <em>"5×5 square"</em>.</summary>
    private string TheBrushInWords()
    {
        // ⭐ THE CONVERSION LIVES HERE, WHERE THE WORDS ARE MADE (D336). The sim counts sub-tiles;
        // turning that into "5.25 tiles" is presentation, and `FloatBanTests` said so by reddening
        // when the arithmetic sat in `Kith.Sim` instead.
        float across = BrushStroke.AcrossInSubTiles(_brushRadius) / (float)SubTile.PerTile;

        int degrees = _brushShape == BrushShape.Square ? Angle.FromRaw((ushort)(_brushTurn.Raw % 16384)).ToDegrees() : 0;
        string turned = degrees > 0 ? $", turned {degrees}°" : string.Empty;
        return $"{across:0.##} tiles {(_brushShape == BrushShape.Round ? "round" : "square")}{turned}";
    }

    /// <summary>
    /// Which harvest mode the brush is set to, or null when it is painting homes.
    /// </summary>
    /// <remarks>
    /// <b>Modes of one tool</b> (D92, Joe): the mode decides which tiles take the paint and
    /// is then forgotten. So the view holds the setting and the sim holds one layer — there
    /// is no per-material state anywhere, which is what made the sim side free.
    /// </remarks>
    private HarvestBrush? _harvestMode;

    /// <summary>
    /// The workplace whose ground is being painted, or 0 when the brush is not doing that.
    /// </summary>
    /// <remarks>
    /// <b>The third brush, and the only one that belongs to a BUILDING rather than to the
    /// village</b> (D86). Residential land is the village's and harvest paint is nobody's;
    /// work ground has an owner, so the brush has to carry which one — and it is an id rather
    /// than a reference so that a hut demolished mid-stroke stops the painting instead of
    /// writing to a workplace that no longer exists.
    /// </remarks>
    private int _groundFor;

    /// <summary>
    /// <b>What is in the player's hand</b> — one value, where there used to be eight fields.
    /// </summary>
    /// <remarks>
    /// <para>
    /// ⭐ <b>The bar needs to read this and could not.</b> Seven <c>Begin*</c> methods each set
    /// some subset of <c>_building</c>, <c>_demolishing</c>, <c>_brush</c>, <c>_harvestMode</c>,
    /// <c>_groundFor</c>, <c>_moving</c>, <c>_moveFrom</c> and <c>_emptying</c>, and nothing
    /// could ask what the answer was — <b>so no tab could light up</b>.
    /// </para>
    /// <para>
    /// ⛔⛔ <b>AND EIGHT FIELDS CLEARED IN SEVEN PLACES HAD ALREADY GONE WRONG THREE TIMES</b>
    /// (`specs/build-bar.md §5.1`). Four of the seven never cleared <c>_groundFor</c>, which
    /// <see cref="Announce"/> tests <em>first</em> — so pressing <b>Demolish</b> after painting
    /// work ground announced <em>"Drag to give ground to forester's hut"</em>, and
    /// <b>right-clicking to cancel</b> answered with <em>"Right-click to stop."</em> The third
    /// was worse and is fixed in <see cref="PaintAround"/>. <b>One writer is the fix</b>, and it
    /// is D145's rule: the moment two callers want the same clearing, it stops being private.
    /// </para>
    /// </remarks>
    public enum MapTool
    {
        /// <summary>Just looking. Nothing on the bar is lit.</summary>
        None,

        /// <summary>About to put a building down — <see cref="PendingBuilding"/> says which.</summary>
        Building,

        /// <summary>The next click pulls a building down.</summary>
        Demolishing,

        /// <summary>Painting where the village may live (D42).</summary>
        PaintingHomes,

        /// <summary>Taking that land back — and over a house, an order to pull it down.</summary>
        ErasingHomes,

        /// <summary>Marking what the village means to take — <see cref="PendingHarvest"/> says what.</summary>
        Harvesting,

        /// <summary>Rubbing that marking out.</summary>
        Unmarking,

        /// <summary>Marking what the village is to destroy, goods and all (D494, `destroy-brush.md §3.1`).</summary>
        Destroying,

        /// <summary>Taking those red marks back off.</summary>
        Undestroying,

        /// <summary>Giving ground to one building (D86). <b>Not on the bar</b> — see below.</summary>
        PaintingGround,

        /// <summary>Taking that building's ground back. <b>Not on the bar</b> — see below.</summary>
        ErasingGround,

        /// <summary>Picking a building up to put it down elsewhere (D229).</summary>
        Moving,

        /// <summary>Marking a store to be carried out into the others (D231).</summary>
        Emptying,

        /// <summary>Staking a road out along the worn paths — <see cref="PendingRoad"/> says which (W9, `paving.md §5`).</summary>
        Paving,

        /// <summary>Pulling those stakes up.</summary>
        Unpaving,

        /// <summary>Taking a laid road up again (W9, S7).</summary>
        TakingUpRoad,
    }

    /// <summary>What the player is holding right now.</summary>
    /// <remarks>
    /// ⚠️ <see cref="MapTool.PaintingGround"/> and <see cref="MapTool.ErasingGround"/> are on the
    /// enum but <b>deliberately not on the build bar</b>: that brush belongs to a <em>building</em>
    /// and is reached from that building's panel (D86, D93 — <em>"a control that is always there
    /// but never says WHAT it acts on is the thing you hunt for"</em>). The bar needs the values
    /// only so it can unlight every tab while one is in hand.
    /// </remarks>
    public MapTool Tool { get; private set; } = MapTool.None;

    /// <summary>Which building is about to go down, or null when that is not the tool.</summary>
    /// <remarks>
    /// The strip lights the <em>button</em>, not just the tab, which is why this is public
    /// alongside <see cref="Tool"/>.
    /// </remarks>
    public BuildingKind? PendingBuilding => _building;

    /// <summary>Where the building in hand would stand under the cursor — the build card's held check asks its rules here (D971).</summary>
    public Point GhostPoint => _hoveredPoint;

    /// <summary>Whether the cursor has been over the valley — off it, the card's rules read plain.</summary>
    public bool GhostOnTheMap => _world is not null && _world.Map.Contains(_hovered);

    /// <summary>The cursor posed over this point, as a motion over it would leave it — <b>for the probe</b> (<c>build cards:</c>).</summary>
    internal void PoseTheGhostAt(Point where)
    {
        _hovered = where.ToTile();
        _hoveredPoint = where;
    }

    /// <summary>Which harvest mode the brush is set to, or null when that is not the tool.</summary>
    public HarvestBrush? PendingHarvest => _harvestMode;

    /// <summary>
    /// Raised whenever <b>what is in the player's hand</b> changes, so the bar can relight itself.
    /// </summary>
    /// <remarks>
    /// ⭐ <b><see cref="Announce"/> is the seam and that is not a coincidence</b> — every
    /// <c>Begin*</c> already calls it to say what the tool does, so the one place that already
    /// runs on every tool change is the one place this needs to fire from. <b>No new call
    /// sites.</b>
    /// </remarks>
    public event System.Action? ToolChanged;

    /// <summary>
    /// <b>The only writer of the brush fields.</b> Everything else asks this.
    /// </summary>
    private void SetTool(
        MapTool tool,
        BuildingKind? building = null,
        HarvestBrush? harvest = null,
        int groundFor = 0,
        int brush = 0,
        BuildingKind? road = null)
    {
        // ⚠️ THE WHOLE HAND, NOT JUST THE ENUM. Granary → Warehouse is `Building` → `Building`,
        // and Trees → Stone is `Harvesting` → `Harvesting` — so a `Tool != tool` test would say
        // nothing changed and **leave the bar lighting the button the player just moved off.**
        // *The tool is the enum AND what it is set to.*
        bool changed = Tool != tool
            || _building != building
            || _harvestMode != harvest
            || _groundFor != groundFor
            || _road != road;

        // ⛔ EVERY FIELD, EVERY TIME, IN ONE PLACE. The bug this replaces was never a wrong
        // value — it was a field somebody forgot to clear in one of seven near-identical
        // blocks, three times over.
        // ⭐ A different building starts unturned again, facing the nearest store (`doors.md §12.3`).
        if (_building != building)
        {
            _ghostTurned = false;
        }

        _building = building;
        _ghostClaim = new List<Vector2[]>();
        _harvestMode = harvest;
        _groundFor = groundFor;
        _brush = brush;
        _demolishing = tool == MapTool.Demolishing;
        _moving = tool == MapTool.Moving;
        _emptying = tool == MapTool.Emptying;
        _destroying = tool is MapTool.Destroying or MapTool.Undestroying;
        _road = tool is MapTool.Paving or MapTool.Unpaving ? road : null;
        _takingUp = tool == MapTool.TakingUpRoad;
        _moveFrom = null;
        _bridgeFrom = null;
        if (_moveAsked is not null || _rebuildAsked is not null || _pullDownAsked is not null)
        {
            _moveAsked = null;
            _rebuildAsked = null;
            _pullDownAsked = null;
            MoveQuestionChanged?.Invoke(null);
        }

        Tool = tool;

        Announce();
        QueueRedraw();

        // ⚠️ AFTER Announce, not before: the bar reads `Tool` when this fires, and a listener
        // that ran first would light a tab the message had not caught up with.
        if (changed)
        {
            ToolChanged?.Invoke();
        }
    }

    /// <summary>Start or stop painting where the village may live (D42).</summary>
    public void BeginPainting(int direction) =>
        SetTool(direction < 0 ? MapTool.ErasingHomes : MapTool.PaintingHomes, brush: direction);

    /// <summary>Start or stop marking what the village means to take (D87, D92).</summary>
    public void BeginHarvesting(HarvestBrush mode, int direction) =>
        SetTool(
            direction < 0 ? MapTool.Unmarking : MapTool.Harvesting,
            harvest: mode,
            brush: direction);

    /// <summary>Start or stop marking what the village is to destroy (D494).</summary>
    public void BeginDestroying(int direction) =>
        SetTool(direction < 0 ? MapTool.Undestroying : MapTool.Destroying, brush: direction);

    /// <summary>Whether the red brush is in hand — painting or taking back (D494).</summary>
    private bool _destroying;

    /// <summary>Start or stop giving ground to one building (D86).</summary>
    public void BeginPaintingGround(int workplaceId, int direction) =>
        SetTool(
            direction < 0 ? MapTool.ErasingGround : MapTool.PaintingGround,
            groundFor: workplaceId,
            brush: direction);

    /// <summary>The tile under the cursor, and what the sim says about building on it.</summary>
    private GridPos _hovered;

    /// <summary>Where the cursor actually is, as the sim will believe it (gridless 2c, D330).</summary>
    /// <remarks>
    /// ⭐ <b><see cref="_hovered"/> stays</b> — it is *"which tile is the cursor over?"*, which the
    /// brush, the map bounds and the market's service ring all still ask. This is *"where is the
    /// cursor?"*, and it is what a building is placed at. **Two questions, two fields**, rather
    /// than one field that has to mean both.
    /// </remarks>
    private Point _hoveredPoint;

    /// <summary>Which quarter-tile the cursor is over — the brush's centre (D336).</summary>
    private SubTile _hoveredSub;

    /// <summary>
    /// Whether placement rounds to a tile centre. ⛔ <b>OFF by default (D345, Joe)</b> — it
    /// was on since D330.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Joe: *"i dont want to ever see the grid or even know it exists (unless the user chooses
    /// to turn on the grid and snap to it). By default the game should look and feel and seem to
    /// be gridless."*</b> D330 shipped snapping on as the safe default while free placement was
    /// new; the grid it snaps to has been off by default since D340, and a building that jumps to
    /// centres nobody can see is the grid making itself known through the mouse.
    /// </para>
    /// <para>
    /// ⛔ <b>AN INPUT-LAYER SETTING, NOT A SIM ONE, AND THAT IS WHAT KEEPS IT HONEST.</b> It
    /// rounds the point <em>before</em> <c>Mark</c> ever sees it, so the sim believes exactly what
    /// it is told and there is no facade — the failure `gridless.md §7.2` refuses in as
    /// many words.
    /// </para>
    /// <para>
    /// ⚠️ <b>Two defaults, and the probe checks they agree</b> — this and the
    /// Settings tick (D340's `[widths] map toggles`). Nothing persists settings, so both come
    /// back to this at every launch.
    /// </para>
    /// </remarks>
    private bool _snapToGrid;

    /// <summary>Whether placement is snapping to tile centres, so the bar can say so.</summary>
    public bool SnapsToGrid => _snapToGrid;

    /// <summary>Turn snapping on or off.</summary>
    public void SnapToGrid(bool on)
    {
        _snapToGrid = on;
        Announce();
        QueueRedraw();
    }

    /// <summary>
    /// ⛔⛔ The cursor as a <see cref="Point"/> — <b>and the float stops here</b> (D330).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>A float must never become sim state</b> (D2): determinism is *same seed ⇒ byte-identical*,
    /// and float rounding breaks it. The cursor is unavoidably a float, so it is turned into an
    /// <em>exact rational</em> at this boundary — <c>Fixed.FromRatio(round(tiles × 4096), 4096)</c>
    /// — rather than converted bit-for-bit. **The sim receives a number it could have written
    /// itself.**
    /// </para>
    /// <para>
    /// ⭐ <b>1/4096 of a tile is far finer than a pixel at any zoom this game offers</b> — the map
    /// draws at most a few dozen pixels per tile — so the quantisation is invisible, and it is
    /// stated rather than hidden because it is the one place the two number systems touch.
    /// </para>
    /// </remarks>
    private const int CursorSteps = 4096;

    /// <summary>Which quarter-tile the cursor is over — <b>where the brush lands</b> (D336).</summary>
    /// <remarks>
    /// ⚠️ <b>A floor, not a round.</b> The sub-tile grid is an index like the tile grid is, and
    /// `SubTile`'s own doc records why: truncation would fold the quarter at zero to twice the
    /// width of every other, in a valley that straddles its own origin.
    /// </remarks>
    private SubTile SubTileUnderTheCursor(Vector2 screen)
    {
        Vector2 tile = ToTile(screen) + new Vector2(0.5f, 0.5f);

        return new SubTile(
            Mathf.FloorToInt(tile.X * SubTile.PerTile),
            Mathf.FloorToInt(tile.Y * SubTile.PerTile));
    }

    private Point PointUnderTheCursor(Vector2 screen)
    {
        Vector2 tile = ToTile(screen);

        // ⭐ Plus half a tile on the way IN, because the view's integer tile coordinate is that
        // tile's centre and the sim's is its corner — the same seam `ToScreen(Point)` crosses, in
        // the other direction. *One conversion each way, and they are inverses.*
        return new Point(
            Fixed.FromRatio(Mathf.RoundToInt((tile.X + 0.5f) * CursorSteps), CursorSteps),
            Fixed.FromRatio(Mathf.RoundToInt((tile.Y + 0.5f) * CursorSteps), CursorSteps));
    }

    /// <summary>Where a building put down right now would stand — snapped, or exactly here.</summary>
    /// <remarks>
    /// ⭐ Snapped means <see cref="SimWorld.AnchorOn"/> (D382): the tile under the cursor, and for
    /// an even extent half a tile east or south of its centre — so a 2×2 granary lands on four
    /// tiles, not a 3×3 (the centre rule's inclusive edge). The kind is the one in hand, or the one
    /// being moved; with nothing in hand the snap is the tile's centre as it always was.
    /// </remarks>
    private Point WhereItWouldStand(Vector2 screen)
    {
        if (!_snapToGrid)
        {
            return PointUnderTheCursor(screen);
        }

        var tile = new GridPos(Mathf.RoundToInt(ToTile(screen).X), Mathf.RoundToInt(ToTile(screen).Y));
        BuildingKind? kind = _building ?? (_moveFrom is GridPos from ? _world?.WhatStandsAt(from) : null);
        return kind is BuildingKind inHand && _world is not null
            ? _world.AnchorOn(inHand, tile)
            : Point.CentreOf(tile);
    }
    private PlacementVerdict _verdict = PlacementVerdict.Fine;

    /// <summary>Raised whenever the ghost's verdict changes, so the shell can say it.</summary>
    public event System.Action<string>? PlacementMessageChanged;

    /// <summary>Start marking out a building. Null stops.</summary>
    public void BeginBuilding(BuildingKind? kind) =>
        SetTool(kind is null ? MapTool.None : MapTool.Building, building: kind);

    /// <summary>Turn the building in the player's hand a sixteenth of a turn.</summary>
    /// <remarks>
    /// ⭐ <b>Bound to R</b>, because a facing the player cannot reach is a sim capability that does
    /// not exist as far as the game is concerned — D227's rule, and this project has shipped four
    /// features that way already.
    /// ⚠️ It deliberately does nothing when no building is held: R while holding a harvest brush
    /// should not silently turn something the player cannot see.
    /// </remarks>
    /// <summary>Whether a middle-button drag is currently turning the held building.</summary>
    private bool _turningTheGhost;

    /// <summary>
    /// ⭐⭐ Turn the held building by a mouse drag — the finest control the type can offer (D325).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Joe asked whether full freedom means 1/360, and the honest answer is that it depends on
    /// the DRAG, not on the type.</b> <c>Angle</c> holds 65,536 poses (D318). A drag can only reach
    /// as many of them as it has pixels to spend, so the pixels-per-turn ratio <em>is</em> the
    /// granularity.
    /// </para>
    /// <para>
    /// ⭐ <b>At <c>DegreesPerPixel</c> = 1 a full turn is a 360px drag and you can reach 360
    /// positions — so yes, plain dragging is effectively 1/360.</b> ⚠️ <b>Holding shift makes it a
    /// tenth of that</b>, which reaches 3,600 — and at that point the limit is the hand rather than
    /// the arithmetic. *The remainder is carried between events rather than thrown away, so a slow
    /// drag accumulates the fine steps a fast one skips.*
    /// </para>
    /// </remarks>
    private void TurnTheGhostBy(float pixels, bool fine)
    {
        // ⭐ Or a square brush (Joe's play note 10, D899), the same way: a degree a pixel, a tenth of it with shift.
        bool brush = HoldsABrushThatTurns;
        if (!brush && (_building is null || HoldsABridge))
        {
            return;
        }

        if (_moveAsked is not null)
        {
            return;
        }

        // Raw steps per pixel: a full turn is 65,536, and a degree is 65,536/360.
        float perPixel = 65536f / 360f * (fine ? 0.1f : 1f);

        // ⚠️ CARRIED, NOT TRUNCATED. Rounding each event to whole steps would silently drop the
        // fraction on every motion, so a slow careful drag would turn LESS than a fast one over
        // the same distance — the opposite of what a fine control should do.
        _turnRemainder += pixels * perPixel;

        int steps = (int)_turnRemainder;
        _turnRemainder -= steps;

        if (steps == 0)
        {
            return;
        }

        if (brush)
        {
            _brushTurn += Angle.FromRaw(unchecked((ushort)steps));
        }
        else
        {
            _ghostFacing += Angle.FromRaw(unchecked((ushort)steps));
            _ghostTurned = true;
            JudgeTheGhostAfterATurn();
        }

        QueueRedraw();
    }

    private float _turnRemainder;

    public void TurnTheGhost(bool toTheQuarter = false)
    {
        // ⭐ A square brush turns as a building does (D899): R a sixty-fourth, shift+R to the next quarter — which is square.
        if (HoldsABrushThatTurns)
        {
            _brushTurn = toTheQuarter ? ToTheNextQuarter(_brushTurn) : _brushTurn + Angle.FromTurnFraction(1, 64);
            Announce();
            QueueRedraw();
            return;
        }

        if (_building is null || _moveAsked is not null)
        {
            return;
        }

        // ⭐ A SIXTY-FOURTH — 5.6° — BECAUSE A SIXTEENTH WAS TOO COARSE (Joe, 2026-09-07:
        // *"i want finer control than a sixteenth for the turn increment"*). ⚠️ Still a UI choice
        // rather than a limit of the type: `Angle` holds 65,536 poses (D318), and this number is
        // one line to change again.
        // ⭐⭐ AND SHIFT SQUARES IT, which is what makes a fine step usable rather than tedious:
        // sixteen taps to get back to square would be a worse control than the coarse one it
        // replaced. *Fine by default, square on demand — the opposite way round would make the
        // common case the awkward one.*
        //
        // ⛔⛔ IT SNAPS TO THE NEXT QUARTER RATHER THAN ADDING ONE (D401, Joe: *"what is a good
        // method to get it back to 'square'? is there a hotkey — rather than trying to slowly
        // rotate it to what looks like square?"*). **Adding a quarter carries the offset with it
        // for ever**: a ghost free-dragged to 37° went 37 → 127 → 217 and never once stood square,
        // so a middle-drag was a decision the player could not take back. Rounding UP to the next
        // multiple of a quarter is the same control when the ghost is already square — it steps
        // 90°, as it always did — and is **one tap back to square when it is not.**
        // ⭐ A BRIDGE HAS NO FACING TO TURN (Joe, D549): it lies where it is dragged.
        if (HoldsABridge)
        {
            return;
        }

        if (toTheQuarter)
        {
            _ghostFacing = ToTheNextQuarter(_ghostFacing);
        }
        else
        {
            _ghostFacing += Angle.FromTurnFraction(1, 64);
        }

        _ghostTurned = true;
        JudgeTheGhostAfterATurn();
        QueueRedraw();
    }

    /// <summary>The next quarter turn on from this one (D401): one press back to square, never a quarter added to a lean.</summary>
    private static Angle ToTheNextQuarter(Angle from)
    {
        const int Quarter = 65536 / 4;
        return Angle.FromRaw(unchecked((ushort)(((from.Raw / Quarter) + 1) * Quarter)));
    }

    /// <summary>Whether the building in hand is a bridge — pressed on one bank and dragged to the other (D549).</summary>
    private bool HoldsABridge =>
        _building is BuildingKind held && _world?.BuildingsCatalog[held]?.SpansWater == true;

    /// <summary>Where the bridge being dragged began, or null while nothing is pressed (D549).</summary>
    private Point? _bridgeFrom;

    /// <summary>Where the bridge being dragged would end — the cursor, snapped as the setting says.</summary>
    private Point _bridgeTo;

    /// <summary>
    /// ⭐ Press: the bridge begins here (Joe, D549: <i>"click and hold on one tile where they want the bridge to
    /// begin"</i>). Public so the probe can pose a drag the way a hand makes one.
    /// </summary>
    public void PressABridgeAt(Point at)
    {
        if (!HoldsABridge || _world is null)
        {
            return;
        }

        _bridgeFrom = at;
        DragABridgeTo(at);
    }

    /// <summary>Drag: the bridge would end here, and the ghost and its sentence follow (D549).</summary>
    public void DragABridgeTo(Point at)
    {
        if (_bridgeFrom is not Point from || _building is not BuildingKind kind || _world is null)
        {
            return;
        }

        _bridgeTo = at;
        _verdict = _world.CanBridge(kind, from, at);
        Announce();
        QueueRedraw();
    }

    /// <summary>Release: the bridge is marked from the press to here — or the sim says why not (D549).</summary>
    public PlacementVerdict ReleaseABridgeAt(Point at)
    {
        if (_bridgeFrom is not Point from || _building is not BuildingKind kind || _world is null)
        {
            return PlacementVerdict.No("Nothing is being dragged.");
        }

        _bridgeFrom = null;

        // ⭐ A CLICK THAT WOULD REBUILD A STANDING BRIDGE ASKS FIRST (Joe, D1197: *"add an 'are you sure yo uwant to upgrade'
        // window/prompt that the player has to accept"*) — the card's button's question, one way in of two. A drag over open
        // water is a new bridge and is marked at once (his call 3).
        if (_world.CanBridge(kind, from, at).Allowed && _world.BridgeLineFrom(kind, from, at).Rebuilding is not null)
        {
            _verdict = PlacementVerdict.Fine;
            return AskToRebuild(kind, from);
        }

        PlacementVerdict verdict = _world.MarkBridge(kind, from, at);
        PlacementMessageChanged?.Invoke(!verdict.Allowed
            ? verdict.Reason
            : verdict.HasWarning
                ? $"Marked out. {verdict.Warning}"
                : "Marked out. The village will raise it when it can spare the hands.");
        _verdict = PlacementVerdict.Fine;
        Announce();
        QueueRedraw();
        return verdict;
    }

    /// <summary>The verdict the ghost is showing — for the probe.</summary>
    public PlacementVerdict Verdict => _verdict;

    /// <summary>The two ends of the bridge being dragged, or null — for the probe.</summary>
    public (Point From, Point To)? BridgeBeingDragged => _bridgeFrom is Point from ? (from, _bridgeTo) : null;

    /// <summary>Next click pulls a building down.</summary>
    public void BeginDemolishing() => SetTool(MapTool.Demolishing);

    /// <summary>The tile a move has picked up, waiting for somewhere to put it down.</summary>
    /// <remarks>
    /// <b>Two clicks, like every other two-part act in this game</b> — pick the building, then the
    /// destination. The first click says what is being moved and the second says where, so a
    /// misclick costs a click rather than a building.
    /// </remarks>
    private GridPos? _moveFrom;
    private bool _moving;
    private bool _emptying;

    /// <summary>
    /// ⭐ Where a move was clicked, and turned, while its question is up (`move-revamp.md §2.2`, D947) — null when no
    /// question is open. The outline stays here, frozen, until <see cref="ConfirmTheMove"/> or <see cref="LetGoFirst"/>.
    /// </summary>
    private (Point At, Angle Facing)? _moveAsked;

    /// <summary>The move's question (call 1): its title, its words, and the screen point it is asked beside.</summary>
    /// <remarks>Its answers' words are the move's unless said (the rebuild's question, D1197, says its own).</remarks>
    public sealed record MoveQuestion(
        string Title, string Body, Vector2 Near, string Yes = "Move it",
        string No = "Not here", string NoTip = "Esc or right-click — the building stays in your hand");

    /// <summary>Raised with the question when a move is clicked onto good ground, and with null when it goes.</summary>
    public event System.Action<MoveQuestion?>? MoveQuestionChanged;

    /// <summary>Whether a move's question is up — for the shell's Enter key and the probe.</summary>
    public bool AMoveIsAsked => _moveAsked is not null;

    /// <summary>
    /// ⭐ Step back one thing (call 6, D947): an open question closes and the building stays in hand; a building in hand
    /// is let go, back to <i>"click a building to move"</i>. False when there was nothing to step back from, so the
    /// caller puts the tool down — the bridge's rule (D549's <c>_bridgeFrom</c>).
    /// </summary>
    public bool LetGoFirst()
    {
        // ⭐ The rebuild's question goes first (D1197): the Stone bridge stays in hand.
        if (DeclineTheRebuild())
        {
            return true;
        }

        if (_moveAsked is not null)
        {
            _moveAsked = null;
            MoveQuestionChanged?.Invoke(null);
            Announce();
            QueueRedraw();
            return true;
        }

        if (_moveFrom is not null)
        {
            _moveFrom = null;
            _building = null;
            _ghostClaim = new List<Vector2[]>();
            _verdict = PlacementVerdict.Fine;
            PlacementMessageChanged?.Invoke("Click a building to move it.");
            Announce();
            QueueRedraw();
            return true;
        }

        return false;
    }

    /// <summary>
    /// ⭐ <i>Move it</i> (or Enter): mark the move the question was about, turned as it was asked. Refused — the ground
    /// changed under the question — it says why and the building stays in hand.
    /// </summary>
    public void ConfirmTheMove()
    {
        if (_moveFrom is not GridPos from || _moveAsked is not (Point to, Angle facing))
        {
            return;
        }

        string name = _world!.NameOnTheTile(from);
        PlacementVerdict moved = _world.MarkRelocation(from, to, facing);
        _moveAsked = null;
        MoveQuestionChanged?.Invoke(null);
        PlacementMessageChanged?.Invoke(moved.Allowed ? $"{Capitalised(name)} is being moved." : moved.Reason);

        // ⭐ AND THE TOOL GOES DOWN ONCE THE MOVE IS UNDER WAY (D948, Joe: *"Yes, put it down"*): with Move still in hand, a
        // left-click on the building tried to pick it up again rather than open its card, and the card is where the move
        // is called off. A refusal leaves them still holding it.
        if (moved.Allowed)
        {
            PutTheToolDown();
            return;
        }

        Announce();
        QueueRedraw();
    }

    /// <summary>The question's words (call 2): what it costs, what goes with it, and anything the ground warns of.</summary>
    private MoveQuestion AskAboutTheMove(GridPos from, Point to, PlacementVerdict verdict)
    {
        string name = _world!.NameOnTheTile(from);
        var body = new List<string>
        {
            "The builders will take it down and put it up again — the same work as building it, and no materials.",
            "It keeps working where it stands until they finish; then its workers, its name and what it holds go with it.",
        };

        // ⭐ A building with painted ground leaves it where it was painted (D86): the ground is the building's by id.
        if (_world.StandingWorkplaceCovering(from) is Workplace works && _world.Zones.WorkGroundOf(works.Id).Count > 0)
        {
            body.Add("Its ground stays where it is painted.");
        }

        if (verdict.HasWarning)
        {
            body.Add(verdict.Warning);
        }

        return new MoveQuestion($"Move {name} here?", string.Join("\n", body), GetGlobalTransformWithCanvas() * ToScreen(to));
    }

    private static string Capitalised(string name) => name.Length == 0 ? name : char.ToUpperInvariant(name[0]) + name[1..];

    /// <summary>The ghost's verdict: a move asks <see cref="SimWorld.CanMoveTo"/>, a fresh building <c>CanBuildAt</c> (D947).</summary>
    private PlacementVerdict JudgeTheGhost() => _moveFrom is GridPos from
        ? _world!.CanMoveTo(from, _hoveredPoint, _ghostFacing)
        : _world!.CanBuildAt(_building!.Value, _hoveredPoint, facing: _ghostFacing);

    /// <summary>
    /// ⭐ Judged again after a turn (D947): the verdict waited for the next mouse motion, so a ghost turned into the river by R
    /// stayed green until the cursor moved. A move's outline is drawn from it now, which made the lag a lie worth fixing for
    /// both.
    /// </summary>
    private void JudgeTheGhostAfterATurn()
    {
        if (_building is null || HoldsABridge || _world is null || !_world.Map.Contains(_hovered))
        {
            return;
        }

        _verdict = JudgeTheGhost();
        Announce();
    }

    /// <summary>Pick a building up and put it down somewhere else (D229).</summary>
    public void BeginMoving() => SetTool(MapTool.Moving);

    /// <summary>Mark a store to be carried out into the others, or stop (D231).</summary>
    public void BeginEmptying() => SetTool(MapTool.Emptying);

    /// <summary>Put down whatever is in hand and go back to just looking.</summary>
    /// <remarks>
    /// ⭐ <b>The cancel path used to be <c>BeginBuilding(null)</c> followed by four hand-written
    /// clears</b>, and it still left <c>_groundFor</c> and <c>_harvestMode</c> standing — so
    /// right-clicking out of the work-ground brush answered the cancel with
    /// <em>"Right-click to stop."</em>
    /// ⭐ <b>Three ways in now (D327): <c>Escape</c>, the Cancel button, and right-click for
    /// everything that is not a brush.</b> Right-click stopped being universal the day it started
    /// taking paint back, so the cancel needed a gesture that works for every tool — and
    /// <c>Escape</c> was free.
    /// </remarks>
    public void PutTheToolDown() => SetTool(MapTool.None);

    /// <summary>Whether the player is in the middle of placing, demolishing or painting.</summary>
    public bool IsPlacing => Tool != MapTool.None;

    public override void _GuiInput(InputEvent @event)
    {
        // A preview takes no clicks (A150).
        if (_world is null || IsAPreview)
        {
            return;
        }

        // ⭐ A click on the map while the rebuild's question is up is "Not now" (D1197, Move's rule, D947): the question goes,
        // nothing is marked, and the Stone bridge — if that is how it was asked — stays in hand. A pull-down's is "Keep it" (D1240).
        if ((_rebuildAsked is not null || _pullDownAsked is not null)
            && @event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left or MouseButton.Right })
        {
            if (!DeclineTheRebuild())
            {
                DeclineThePullDown();
            }

            AcceptEvent();
            return;
        }

        // The ghost follows the cursor, and the verdict is recomputed as it moves.
        // CanBuildAt is pure, so asking it every frame costs nothing and changes
        // nothing — which is what lets the answer be shown BEFORE anybody commits.
        // ⭐⭐ MIDDLE-DRAG TURNS THE BUILDING IN YOUR HAND (D325, Joe: *"holding down the middle
        // mouse button and drag the mouse left or right to rotate. full freedom."*). Handled
        // BEFORE the `Pressed: true` guard below, because a drag needs the RELEASE as much as the
        // press and that guard throws every release away.
        if (@event is InputEventMouseButton { ButtonIndex: MouseButton.Middle } wheelClick)
        {
            bool wasTurningTheBrush = _turningTheGhost && HoldsABrushThatTurns;
            _turningTheGhost = wheelClick.Pressed && (_building is not null || HoldsABrushThatTurns);
            if (wasTurningTheBrush && !_turningTheGhost)
            {
                Announce(); // the sentence names the turn — once, at the release, never per motion
            }

            return;
        }

        // ⭐⭐ A BRIDGE IS PRESSED, DRAGGED AND RELEASED (Joe, D549: *"click and hold on one tile where they
        // want the bridge to begin - then drag where they want the bridge to end, and release. it should
        // work as a straight line in ANY direction"*). Above the `Pressed: true` guard below, because the
        // release is the half that marks it. A right-click while dragging lets go of the drag only.
        if (HoldsABridge && @event is InputEventMouseButton { ButtonIndex: MouseButton.Left } bridgeClick)
        {
            if (bridgeClick.Pressed)
            {
                PressABridgeAt(WhereItWouldStand(bridgeClick.Position));
            }
            else if (_bridgeFrom is not null)
            {
                ReleaseABridgeAt(WhereItWouldStand(bridgeClick.Position));
            }

            AcceptEvent();
            return;
        }

        if (_bridgeFrom is not null && @event is InputEventMouseButton { ButtonIndex: MouseButton.Right, Pressed: true })
        {
            _bridgeFrom = null;
            _verdict = PlacementVerdict.Fine;
            Announce();
            QueueRedraw();
            AcceptEvent();
            return;
        }

        if (_turningTheGhost && @event is InputEventMouseMotion turn)
        {
            TurnTheGhostBy(turn.Relative.X, turn.ShiftPressed);
            return;
        }

        if (@event is InputEventMouseMotion motion && IsPlacing)
        {
            // ⭐ The outline stays where it was clicked while its question is up (D947).
            if (_moveAsked is not null)
            {
                return;
            }

            Vector2 tile = ToTile(motion.Position);
            var over = new GridPos(Mathf.RoundToInt(tile.X), Mathf.RoundToInt(tile.Y));

            // ⚠️ THE TILE GATE STAYS, AND A SECOND TEST RIDES BESIDE IT (D330). `over != _hovered`
            // is a recompute throttle: it exists so `CanBuildAt` and a redraw do not run on every
            // motion event. With snapping off the ghost moves *within* a tile, so it has to follow
            // the cursor — but only then, and only while a building is in hand. **The throttle is
            // kept where it still works rather than deleted because one case outgrew it.**
            SubTile overSub = SubTileUnderTheCursor(motion.Position);
            bool brushMoved = _brush != 0 && overSub != _hoveredSub;
            _hoveredSub = overSub;

            Point wouldStand = WhereItWouldStand(motion.Position);
            bool freelyMoved = !_snapToGrid && _building is not null && wouldStand != _hoveredPoint;

            // ⚠️ AND THE BRUSH MOVES A QUARTER-TILE AT A TIME NOW (D336), so the tile gate alone
            // would leave the preview four steps behind the cursor. *A throttle keyed on a coarser
            // grid than the thing it is throttling stops being a throttle and becomes a lag.*
            if (over != _hovered || freelyMoved || brushMoved)
            {
                _hovered = over;
                _hoveredPoint = wouldStand;
                if (HoldsABridge)
                {
                    // ⭐ A BRIDGE IS JUDGED END TO END WHILE IT IS DRAGGED (D549); before the press there is
                    // nothing to judge but a click — which rebuilds a wooden bridge with stone in hand.
                    if (_bridgeFrom is not null)
                    {
                        DragABridgeTo(wouldStand);
                    }
                    else
                    {
                        _verdict = _world.BridgeAt(over) is not null
                            ? _world.CanBridge(_building!.Value, wouldStand, wouldStand)
                            : PlacementVerdict.Fine;
                    }
                }
                else if (_building is not null)
                {
                    // ⭐ UNTURNED, IT FACES THE NEAREST STORE (`doors.md §12.3`, Joe's call 4) — the sim's own answer, asked as
                    // the cursor moves, so the door starts toward where its goods will go.
                    if (!_ghostTurned)
                    {
                        _ghostFacing = _world.FacingTheNearestStore(_building.Value, _hoveredPoint);
                    }

                    // ⭐ AT THE ANGLE IN YOUR HAND (D328). The ghost has been drawn with
                    // `_ghostFacing` since D320 and the verdict was computed without it, so a
                    // turned longhouse could be shown green over ground the sim had never checked.
                    // ⭐ And a move's outline asks the move (D947, `move-revamp.md §2.1`).
                    _verdict = JudgeTheGhost();

                    // ⭐ AND THE SEAM IT WOULD CLAIM, BEFORE THE CLICK (D613) — the sim's own preview, asked here as the ghost
                    // moves, so the drawing is what completion will take.
                    _ghostClaim = _verdict.Allowed
                        ? PastureFenceLines(new List<GridPos>(_world.SeamToClaim(_building.Value, _world.FootprintOf(_building.Value, _hoveredPoint, _ghostFacing).CoveredTiles())), null)
                        : new List<Vector2[]>();
                }

                // Drag to paint. A neighbourhood is a shape you draw, not a sequence of
                // clicks — the brush exists so that deciding where people live costs one
                // gesture rather than forty (D42).
                //
                // ⭐⭐ RIGHT-DRAG TAKES BACK (D327), and it is read from the mask rather than
                // held in a field: the `Pressed: true` guard below throws every RELEASE away, so
                // a field set on the press would never be cleared. *The event already knows.*
                if (_brush != 0 && motion.ButtonMask.HasFlag(MouseButtonMask.Right))
                {
                    PaintAround(_hoveredSub, -1);
                }
                else if (_brush != 0 && motion.ButtonMask.HasFlag(MouseButtonMask.Left))
                {
                    PaintAround(_hoveredSub, _brush);
                }

                Announce();
                QueueRedraw();
            }

            return;
        }

        if (@event is not InputEventMouseButton { Pressed: true } click)
        {
            return;
        }

        // ⭐⭐ RIGHT TAKES BACK WHILE A BRUSH IS HELD, AND STILL CANCELS OTHERWISE (D327, Joe's
        // call). **One sentence a player can be told: left paints, right takes back** — and it
        // does not depend on which brush button was last pressed. With an erase brush already in
        // hand both buttons erase, which is harmless; the alternative (*right does the opposite of
        // what is held*) makes the right button mean a different thing depending on state.
        //
        // ⛔ The cancel it displaces is `Escape`, bound in `Main._UnhandledKeyInput`, and the
        // brush's own announce sentence says so. **A gesture removed without a replacement named
        // in the same breath is a tool the player cannot put down.**
        if (_brush != 0 && click.ButtonIndex == MouseButton.Right)
        {
            PaintAround(SubTileUnderTheCursor(click.Position), -1);
            QueueRedraw();
            AcceptEvent();
            return;
        }

        if (IsPlacing && click.ButtonIndex == MouseButton.Right)
        {
            // ⭐ A building picked up to move is let go first (call 6, D947); a second right-click puts the tool down.
            if (!LetGoFirst())
            {
                PutTheToolDown();
            }

            AcceptEvent();
            return;
        }

        // ⭐ A BARE RIGHT-CLICK ASKS WHAT IS HERE (D390). The brush's take-back and the tool's
        // cancel keep the button while they are in hand (above); with nothing in hand it was
        // unbound, and Joe wanted the window on it. Resolved as a left-click on the ground is
        // (the building under the point first, the tile second — D338), so a store or a house
        // opens its card and bare ground, a library, a heap, the hall read in the window.
        if (click.ButtonIndex == MouseButton.Right)
        {
            if ((HeapTagUnder(click.Position) ?? HeapUnder(click.Position)) is GridPos heapAsked)
            {
                HeapClicked?.Invoke(heapAsked);
                AcceptEvent();
                return;
            }

            WhatsHereAsked?.Invoke(TileUnderTheCursor(click.Position));
            AcceptEvent();
            return;
        }

        if (IsPlacing && click.ButtonIndex == MouseButton.Left)
        {
            PlaceOrPullDown(click.Position);
            AcceptEvent();
            return;
        }

        // Not placing anything, so a click is a question rather than an instruction:
        // "what is that?". The shell answers it in the same panel the villagers use,
        // because the player has one place they look to find out about a thing.
        if (click.ButtonIndex == MouseButton.Left)
        {
            // ⭐ A resources-on-the-ground tag first, over everything (Joe's Larkspur, 2026-12-21: <i>"clicking on a 'resource on the
            // ground' alert shouldn't click through the ground or other elements, it should be the top layer"</i>): it is drawn over the
            // leaves, the people and the buildings, so it takes the click, and opens What's here for the piles it is tied to.
            if (HeapTagUnder(click.Position) is GridPos tagged)
            {
                HeapClicked?.Invoke(tagged);
                AcceptEvent();
                return;
            }

            // ⭐ One of the band waiting to be greeted (D1101, call N1): a click on any of them greets them all.
            if (BandMemberAt(click.Position))
            {
                BandClicked?.Invoke();
                AcceptEvent();
                return;
            }

            // ⭐ The wandering carter (W11, D1106): a click on him or his wagon greets him and opens his wares.
            if (CarterAt(click.Position))
            {
                CarterClicked?.Invoke();
                AcceptEvent();
                return;
            }

            // ⭐ The minstrel at the tavern with songs to choose from (D1324): a click on them or their bubble opens the songs.
            if (MinstrelAt(click.Position))
            {
                MinstrelClicked?.Invoke();
                AcceptEvent();
                return;
            }

            // Somebody standing there is what you meant; the ground is the fallback.
            if (VillagerAt(click.Position) is Villager person)
            {
                VillagerClicked?.Invoke(person.Id);
                AcceptEvent();
                return;
            }

            // ⭐ A waiting body's cloth says who lies under it (D1270, Joe's Ravenscar): their page, as a grave's stone opens — the
            // living first, since a groundskeeper stooping to lift them is who you meant; before the heaps and the ground.
            if (WaitingDeadUnder(click.Position) is int waiting)
            {
                WaitingDeadClicked?.Invoke(waiting);
                AcceptEvent();
                return;
            }

            // ⭐ A HEAP'S CHIP BEFORE THE BUILDING UNDER IT (D396). The chip is drawn just past
            // the building's square, so it is over ground the building's rectangle may also
            // claim — the tile-first resolve (D390) opened the store's card for a click on its
            // door-heap, and Joe wanted the pile.
            if (HeapUnder(click.Position) is GridPos heap)
            {
                HeapClicked?.Invoke(heap);
                AcceptEvent();
                return;
            }

            // ⭐⭐ THE BUILDING UNDER THE POINT FIRST, THE TILE UNDER THE POINT SECOND
            // (D338, Joe: *"i should be able to click anywhere on the building to select it, but
            // there are areas of a building in which clicking selects a non-building tile even
            // though part of the building looks like it is in that spot."*).
            //
            // **He was describing the centre rule seen from the mouse.** D319 says a building
            // covers the tiles whose CENTRES it stands on — which is the right thing for
            // ownership and legibility — but a turned building is DRAWN over ground it does
            // not claim, and this line rounded the click to a tile before anything was asked
            // about buildings. *You could see the wall and click straight through it.*
            //
            // ⛔ **The fallback is load-bearing and this must not become an if/else on the
            // rectangle alone.** A 1×1 turned 45° between tile centres is drawn away from
            // the middle of its own anchor tile, and D331 deliberately lets that anchor be clicked
            // anyway. Asking the rectangle first and the tile second can only ADD a hit.
            //
            // ⭐ A stone first, though (D1146, `chronicle.md §3.3`): a click on a grave opens that person's page; the rest of
            // the yard is still the cemetery's card.
            if (StoneUnder(click.Position) is int buried)
            {
                StoneClicked?.Invoke(buried);
                AcceptEvent();
                return;
            }

            BuildingClicked?.Invoke(TileUnderTheCursor(click.Position));
            AcceptEvent();
            return;
        }

        // ⚠️ Middle mouse turns the building in your hand (D325) and is handled at the top of
        // this method, above the `Pressed: true` guard, because a drag needs the release too.
        // *This comment said it was "deliberately unbound" for a stretch after it was bound.*
        if (click.ButtonIndex is not (MouseButton.WheelUp or MouseButton.WheelDown))
        {
            return;
        }

        // ⭐⭐ ALT+WHEEL SIZES THE BRUSH; THE PLAIN WHEEL ALWAYS ZOOMS (D327, Joe: *"i dont want the
        // brush sizing action to compete with zoom function. i find it confusing."*).
        // ⛔⛔ **IT WAS THE BARE WHEEL FOR ONE COMMIT AND THAT WAS THE WRONG CALL.** Overloading the
        // wheel on whether a brush happens to be in hand makes the *same gesture* do two things
        // depending on invisible state — and the player is holding a brush precisely when they are
        // most likely to want to zoom in and look. **A modifier is a promise that the plain gesture
        // never changes meaning**, which is what the zoom needs to be.
        // ⚠️ Still guarded on `_brush != 0` rather than `IsPlacing`: a building ghost has no size to
        // change, so alt+wheel over one falls through and zooms rather than doing nothing.
        if (_brush != 0 && click.AltPressed)
        {
            int wanted = _brushRadius + (click.ButtonIndex == MouseButton.WheelUp ? 1 : -1);
            _brushRadius = BrushStroke.ClampSub(wanted);

            Announce();
            QueueRedraw();
            BrushChanged?.Invoke();
            AcceptEvent();
            return;
        }

        // Zoom about the cursor: the tile under the pointer stays under the pointer,
        // so you zoom toward what you are looking at rather than toward the middle.
        Vector2 anchorTile = ToTile(click.Position);
        SetZoom(_pixelsPerTile * (click.ButtonIndex == MouseButton.WheelUp ? ZoomStep : 1f / ZoomStep));
        _centreTile += anchorTile - ToTile(click.Position);

        ClampCentre();
        QueueRedraw();
        AcceptEvent();
    }

    /// <summary>Act on a click while in build or demolish mode.</summary>
    /// <remarks>
    /// <b>The game does not pause for this</b> (D43, Joe's call). The village carries on
    /// while you decide, because pausing would make placement a modal act — the world
    /// stopping to wait on you — and nothing here is urgent enough to stop the clock
    /// for. That is a claim about what kind of decision building is.
    /// </remarks>
    /// <summary>Paint or erase a brushful of ground.</summary>
    /// <remarks>
    /// <para>
    /// ⭐⭐ <b><paramref name="direction"/> COMES FROM THE GESTURE, NOT FROM THE TOOL</b> (D327).
    /// <b>Left paints, right takes back</b> — one sentence a player can be told, and it does not
    /// depend on which button they last pressed. <c>_brush</c> keeps its other job, *"is a brush in
    /// hand"*; it no longer decides which way this stroke goes.
    /// </para>
    /// <para>
    /// ⛔ <b>The shape is <see cref="BrushStroke"/>'s and this method does not own a loop any
    /// more.</b> It and <see cref="DrawTheBrushful"/> were a copy-paste of each other, comment
    /// block included — and the comment said *"a preview that disagrees with the paint is worse
    /// than no preview"* while nothing but discipline held them together.
    /// </para>
    /// </remarks>
    private void PaintAround(SubTile centre, int direction)
    {
        // ⭐ The paving brush and Take up road (W9) — their own stroke, tile by tile, before any arm that claims a brush.
        if (_road is not null || _takingUp)
        {
            PaveAround(centre, direction);
            return;
        }

        string? warning = null;
        int homesUnderTheBrush = 0;
        int cropGivenUp = 0;
        (Workplace? Orchard, int Trees, int Crop, int Earliest) grubbed = (null, 0, 0, int.MaxValue);
        string? refused = null;

        // ⭐ THE STROKE IS SUB-TILES; THE VERDICTS ARE STILL TILES (D336). Whether ground may be
        // painted is a question about terrain, and terrain is tiled — *a quarter of a tile is not
        // under water on its own.* Only where the player chose to paint got finer.
        foreach (SubTile at in UnderTheBrush(centre))
        {
            GridPos tile = at.Tile;

            // Ground given to one building (D86). Same stroke shape as the others — one
            // sentence for the drag, never one per tile — and it stops rather than
            // half-painting if the hut went away mid-stroke.
            if (_groundFor != 0)
            {
                Workplace? owner = _world!.FindWorkplace(_groundFor);
                if (owner is null)
                {
                    // ⛔⛔ IT PUTS THE TOOL DOWN AND LEAVES THE STROKE, WHICH IS WHAT THE
                    // COMMENT ABOVE HAS ALWAYS CLAIMED IT DID. It used to clear `_groundFor`
                    // and `continue` — so every remaining tile of that stroke fell through
                    // to the residential arm below and **painted housing land the player
                    // never asked for**. It abandoned the tool and kept the brush.
                    PlacementMessageChanged?.Invoke(
                        "That building is gone, so there is nothing to give ground to.");
                    SetTool(MapTool.None);
                    return;
                }

                if (direction < 0)
                {
                    // ⭐ A STANDING CROP GIVEN UP IS COUNTED AND SAID ONCE (D350). Taking a farm's
                    // ground back un-ploughs it, sown or ripe included — food leaving the world by
                    // the player's own hand, which is still food leaving the world (D96, D144: the
                    // silent cases). Counted on the tile turning, so a stroke over bare field says
                    // nothing.
                    bool stood = SimWorld.IsStandingCrop(_world.Map.TerrainAt(tile));
                    bool tree = SimWorld.IsFruitTree(_world.Map.TerrainAt(tile));
                    (int crop, int planted) = (_world.Map.CropAt(tile), _world.Map.PlantedYearAt(tile));
                    _world.EraseWorkGround(owner, at);
                    if (stood && _world.Map.TerrainAt(tile) == Terrain.Grass)
                    {
                        cropGivenUp++;
                    }

                    // ⭐ A fruit tree grubbed up is said once a stroke (7C, `orchards-bees.md §9`): how many, and the earliest planted.
                    if (tree && _world.Map.TerrainAt(tile) == Terrain.Grass)
                    {
                        grubbed = (owner, grubbed.Trees + 1, crop, Math.Min(grubbed.Earliest, planted));
                    }

                    continue;
                }

                PlacementVerdict given = _world.PaintWorkGround(owner, at);
                if (!given.Allowed)
                {
                    refused = given.Reason;
                }
                else if (given.HasWarning)
                {
                    warning = given.Warning;
                }

                continue;
            }

            // ⭐ THE RED BRUSH (D494, `destroy-brush.md §3.1`): it marks, the village does the work —
            // and like the harvest brush, a drag over mixed ground skips what it cannot take, with one
            // sentence for the stroke. Tested before the harvest and residential arms, which claim
            // anything that reaches them.
            if (_destroying)
            {
                if (direction < 0)
                {
                    _world!.EraseDestroy(at);
                    continue;
                }

                PlacementVerdict red = _world!.PaintDestroy(at);
                if (!red.Allowed)
                {
                    refused = red.Reason;
                }
                else if (red.HasWarning)
                {
                    warning = red.Warning;
                }

                continue;
            }

            if (_harvestMode is not null)
            {
                if (direction < 0)
                {
                    _world!.EraseHarvest(at);
                    continue;
                }

                // Refusals are silent per tile and counted for the stroke: a drag
                // across mixed ground is MEANT to skip what the mode does not take,
                // and forty sentences would bury the one that matters (D42, D92).
                PlacementVerdict marked = _world!.PaintHarvest(at, _harvestMode.Value);
                if (!marked.Allowed)
                {
                    refused = marked.Reason;
                }
                else if (marked.HasWarning)
                {
                    warning = marked.Warning;
                }

                continue;
            }

            if (direction < 0)
            {
                // ⭐⭐ ERASING OVER HOUSES IS A DEMOLITION ORDER NOW (Joe, 2026-08-26), and the
                // objection the sim used to make is answered here rather than argued away:
                // *"pulling houses down because somebody adjusted a brush would be a cruel
                // reading of an undo."* **True of an accident, false of an intent** — so the
                // stroke is counted, warned about, and takes a SECOND deliberate stroke.
                //
                // ⚠️ Armed per stroke rather than per tile, because a neighbourhood is erased
                // with one drag: warning once and requiring one confirmation is the shape D42
                // chose for painting and D221 for destroying a full store.
                if (_world!.HouseholdAt(tile) is not null)
                {
                    homesUnderTheBrush++;
                }

                _world.EraseResidential(tile);
                continue;
            }

            PlacementVerdict verdict = _world!.PaintResidential(at);
            if (verdict.HasWarning)
            {
                warning = verdict.Warning;
            }
        }

        // ⛔ THE SECOND STROKE IS THE CONSENT, AND THE WARNING HAS TO SAY WHERE THEY WOULD GO.
        // A family turned out in autumn with no painted ground left is a winter death caused by a
        // brush stroke — the unforeseeable punishment §2.1 and §0.1 both refuse. The village
        // already computes *"nowhere to build"*, so the sentence can be specific rather than
        // ominous.
        // ⛔⛔ THE CONFIRMATION IS GONE, AND DELETING IT IS THE FIX (Joe, playing: *"I tried to
        // 'take back' residential land that a house existed on and it wouldn't let me unpaint the
        // land."*). **It was written when unpainting LEVELLED a house on the spot** — the guard
        // against *"pulling houses down because somebody adjusted a brush would be a cruel reading
        // of an undo"*.
        //
        // ⭐ D230 MADE THAT IMPOSSIBLE ONE COMMIT LATER AND NOBODY NOTICED THE GATE HAD BECOME
        // REDUNDANT. Unpainting now only **marks**, and repainting **cancels** right up until the
        // first hammer swings — so a brush wobble already costs nothing, and the second stroke was
        // guarding against a thing that can no longer happen. *A safety built into the mechanism
        // does not also need a click.*
        //
        // ⚠️ The SENTENCE stays, because it is information the player wants — how many homes this
        // touches, and whether there is anywhere for those families to go. **It just is not a gate
        // any more.**
        if (homesUnderTheBrush > 0)
        {
            string homes = homesUnderTheBrush == 1 ? "1 household" : $"{homesUnderTheBrush} households";

            PlacementMessageChanged?.Invoke(_world!.NeedsMoreResidentialLand
                ? $"{homes} marked to come down, and there is no other painted ground for them to "
                    + "move to — paint somewhere else, or paint this back."
                : $"{homes} marked to come down; they will rebuild on ground you have painted "
                    + "elsewhere. Paint it back to call it off.");
        }

        if (grubbed.Orchard is Workplace orchard)
        {
            PlacementMessageChanged?.Invoke(_world!.SayGrubbedUp(orchard, grubbed.Trees, grubbed.Crop, grubbed.Earliest));
        }

        if (cropGivenUp > 0)
        {
            PlacementMessageChanged?.Invoke(cropGivenUp == 1
                ? "1 tile of standing crop was given up with the ground — it is grass again."
                : $"{cropGivenUp} tiles of standing crop were given up with the ground — they are "
                    + "grass again.");
        }

        // One warning for the stroke, not one per tile — which is the entire reason
        // zoning was a better answer than placing houses one at a time (D42).
        // A warning outranks a refusal: "you painted more than your hands can keep" is
        // something to act on, where "some of that was the wrong kind of ground" is the
        // brush doing exactly what the mode asked of it.
        if (warning is not null)
        {
            PlacementMessageChanged?.Invoke(warning);
        }
        else if (refused is not null)
        {
            PlacementMessageChanged?.Invoke(refused);
        }
    }

    /// <summary>
    /// ⭐ The tile a click means: the anchor of the building drawn under the point, else the tile under it (D338) — <b>one
    /// resolver for every click</b> (D782). The card's click asked the building first since D338, but Demolish, Empty and Move
    /// rounded to the tile, so a pile placed off a tile's centre opened its card and then said <i>"There is nothing there to
    /// pull down"</i> over most of its own drawing (Joe, 2026-11-16). The fallback can only add a hit (D331's anchor).
    /// </summary>
    /// <remarks>
    /// ⭐ <b>And between two drawings, the nearer</b> (D1022, Joe: <i>"it chose the smithy when i clicked on the well"</i>): a
    /// click on no drawing that rounds to a building's tile goes to the building drawn nearest it — the gap between a turned
    /// smithy and the well beside it rounded to the smithy's tile. Bare ground is still bare ground.
    /// </remarks>
    private GridPos TileUnderTheCursor(Vector2 screen)
    {
        Vector2 tile = ToTile(screen);
        Point at = PointUnderTheCursor(screen);
        var rounded = new GridPos(Mathf.RoundToInt(tile.X), Mathf.RoundToInt(tile.Y));
        return _world!.WhatStandsUnder(at) ?? _world.WhatStandsNearest(at, rounded) ?? rounded;
    }

    private void PlaceOrPullDown(Vector2 at)
    {
        GridPos where = TileUnderTheCursor(at);

        if (_brush != 0)
        {
            PaintAround(SubTileUnderTheCursor(at), _brush);
            QueueRedraw();
            return;
        }

        // ⭐ EMPTYING IS A TOGGLE, because the player may change their mind and a store that is
        // being cleared and one that is not are the same building in two moods.
        if (_emptying)
        {
            if (_world!.StoreAt(where) is not StoreBuilding store)
            {
                PlacementMessageChanged?.Invoke("That is not a store.");
                return;
            }

            // The same control as the card's (D389): Emptying, or Open again on a second click.
            // ⚠️ An emptied store is Closed (D413), so a second click on one opens it — the
            // player's word, which is the only thing that opens an emptied store now.
            // ⭐ D1258 (Joe: *"clicking "empty" doesnt have any effect"*): a store with nothing to carry out answers with the sim's
            // own sentence — before, this said *"… is back in use"* of a store that had just been closed.
            PlacementVerdict said = _world.SetStocking(store, store.Emptying ? Stocking.Open : Stocking.Emptying);
            PlacementMessageChanged?.Invoke(said.HasWarning ? said.Warning
                : store.Emptying
                    ? $"{store.Name} is being cleared out — its {store.Cargo} goods will be carried to the other stores."
                    : $"{store.Name} is back in use.");

            QueueRedraw();
            return;
        }

        // ⭐ TWO CLICKS: what to move, then where to. The sim refuses anything it should refuse —
        // a house, a full store, an illegal tile — and says why, so this only has to carry the
        // question rather than duplicate the rules.
        if (_moving)
        {
            // ⭐⭐ PICKED UP, IT IS THE BUILDING IN YOUR HAND (D947, `move-revamp.md §2.1`): `_building` is its kind, so the
            // fresh build's ghost, R, shift+R and the middle-drag all apply with no second placement system. It starts at
            // the way it faces now (call 4), counted as turned so it does not swing round to the nearest store.
            if (_moveFrom is not GridPos from)
            {
                // Refused at the pick-up for what no spot could change (a house, graves, a full store, a site, already
                // moving), so the player is not handed a building only to be told on the second click.
                if (_world!.WhyItStaysPut(where) is string stays)
                {
                    PlacementMessageChanged?.Invoke(stays);
                    return;
                }

                _moveFrom = where;
                _building = _world.WhatStandsAt(where);
                _ghostFacing = _world.FootprintOn(where)?.Facing ?? Angle.Zero;
                _ghostTurned = true;
                _ghostClaim = new List<Vector2[]>();
                _hovered = where;
                _hoveredPoint = WhereItWouldStand(at);
                _verdict = JudgeTheGhost();
                PlacementMessageChanged?.Invoke(
                    $"Moving {_world.NameOnTheTile(where)} — click where it should stand. R turns it.");
                Announce();
                QueueRedraw();
                return;
            }

            // A click while the question is up is "Not here": the question goes, the building stays in hand.
            if (_moveAsked is not null)
            {
                LetGoFirst();
                return;
            }

            // ⭐ Where the cursor is, not the middle of the square under it (D330) — the same
            // freedom placing a building has, because putting one down and moving one are the
            // same act with a different starting point.
            // ⭐⭐ AND ASKED BEFORE IT IS MARKED (call 1, D947): a refused spot says why and opens nothing; a good one opens
            // the question beside the outline, which stays put until Move it or Not here.
            Point to = WhereItWouldStand(at);
            PlacementVerdict could = _world!.CanMoveTo(from, to, _ghostFacing);
            if (!could.Allowed)
            {
                PlacementMessageChanged?.Invoke(could.Reason);
                QueueRedraw();
                return;
            }

            _hoveredPoint = to;
            _verdict = could;
            _moveAsked = (to, _ghostFacing);
            MoveQuestionChanged?.Invoke(AskAboutTheMove(from, to, could));
            Announce();
            QueueRedraw();
            return;
        }

        if (_demolishing)
        {
            // ⭐ SITES AND HUTS TOO, WHICH THIS COULD NOT TOUCH BEFORE (Joe: *"I can't
            // cancel/demolish a building that is under construction — demolish says nothing
            // there to pull down"*). It only ever searched the stores, so a construction site
            // and every hut in the game were permanent once marked. **A misplaced building
            // the player cannot take back is the opposite of the brush's whole promise.**
            //
            // A CONSTRUCTION SITE IS CANCELLED, A STANDING BUILDING IS MARKED, and the two are
            // different acts. Calling off something nobody has finished is an undo and stays
            // instant; taking down something that stands is work, and since 2026-08-26 it is a
            // builder's job with a site of its own (Joe: "reverse-construction, essentially").
            // ⭐ One finder, then the question (D328). A standing building and a site cannot both
            // cover a tile — nothing may be raised on ground something already stands on — so the
            // first thing covering it is the thing this branch means.
            // ⭐ A bridge's site is found across its whole span, not only on the bank it stands on (D546).
            if ((_world!.WorkplaceCovering(where) ?? _world.BridgeSiteAt(where)) is { IsSite: true } workplace)
            {
                string name = workplace.Construction!.Name;

                // A demolition already under way is not cancellable once begun -- the sim
                // decides that, not this brush, so ask it rather than duplicating the rule.
                if (workplace.Construction.Demolishing)
                {
                    PlacementMessageChanged?.Invoke(_world.CancelDemolition(where)
                        ? $"{name} is to stand after all."
                        : $"{name} is already coming down; it is too late to stop it.");
                    QueueRedraw();
                    return;
                }

                _world.Demolish(workplace);
                PlacementMessageChanged?.Invoke($"{name} is gone.");
                QueueRedraw();
                return;
            }

            // ⭐ A BRIDGE COMES DOWN AT ONCE, LIKE A WELL (D546, `bridges.md §5.4`) — or is refused in words:
            // somebody on it, or something across the water that would be cut off.
            if (_world.BridgeAt(where) is Bridge bridge)
            {
                string bridgeName = bridge.Name;
                PlacementVerdict down = _world.Demolish(bridge);
                PlacementMessageChanged?.Invoke(down.Allowed
                    ? $"{char.ToUpperInvariant(bridgeName[0])}{bridgeName[1..]} was pulled down."
                    : down.Reason);
                QueueRedraw();
                return;
            }

            // ⭐ A FARM OR AN ORCHARD WHOSE GROUND WOULD LOSE SOMETHING ASKS FIRST (D1240, `pull-down-word.md`; Joe: *"pulling
            // down an orchard: needs a warning - so do fields."*) — its trees, its standing crop or its furrows go back to grass
            // when the builder finishes (D350). Nothing is marked until the answer; a bare one comes down unasked (his call 2).
            if (AskBeforePullingDown(where))
            {
                return;
            }

            // Anything that STANDS -- a hut, a store, a library, a house -- is marked, and a
            // builder comes to it. One call for all four kinds, because the sim knows what is on
            // a tile and this brush should not have to.
            PlacementVerdict marked = _world.MarkDemolition(where);
            PlacementMessageChanged?.Invoke(marked.Allowed
                ? $"{_world.NameOnTheTile(where)} is marked to come down."
                : marked.Reason);

            QueueRedraw();
            return;
        }

        // ⭐ THE FACING GOES WITH IT (gridless 2b, D320). Turning the ghost and then placing a
        // building that faces north would be the feature existing everywhere except where the
        // player looked for it.
        // ⭐⭐ WHERE THE PLAYER PUT IT (gridless 2c, D330). `WhereItWouldStand` has already applied
        // the snap setting, so the sim is told a position it could have written itself and believes
        // exactly what is drawn. **The ghost and the building are the same geometry.**
        // ⭐ Its door, asked before the mark changes what stands round it (`doors.md §12.3`).
        Door? door = _world!.DoorOfAProposal(_building!.Value, _world.FootprintOf(_building.Value, WhereItWouldStand(at), _ghostFacing));
        PlacementVerdict verdict = _world.Mark(_building.Value, WhereItWouldStand(at), _ghostFacing);
        if (!verdict.Allowed)
        {
            // Stay in build mode: a refusal is information, not a dismissal, and
            // making the player reopen the menu to try one tile over would be a
            // punishment for exploring.
            PlacementMessageChanged?.Invoke(verdict.Reason);
            return;
        }

        // A warning outranks the door: the door is on the ghost and the card, the warning is only said here.
        PlacementMessageChanged?.Invoke(verdict.HasWarning
            ? $"Marked out. {verdict.Warning}"
            : _world.SayWhereTheDoorIs(door) is string doorMoved
                ? $"Marked out. {doorMoved}"
                : "Marked out. The village will raise it when it can spare the hands.");

        QueueRedraw();
    }

    /// <summary>Tell the shell what the cursor is currently over.</summary>
    private void Announce() => ToolAnnounced?.Invoke(TheSentenceForWhatIsHeld());

    /// <summary>
    /// The sentence for what is now in hand — <b>a hint, never a log line</b> (D397).
    /// </summary>
    /// <remarks>
    /// D396 sent the placement label's every message to the village log, and the announce rode
    /// the same event: Joe's log filled with *"Free — click to mark it out. Middle-drag turns
    /// it…"* between every refusal. The announce is what the bar's tooltip says
    /// (<c>Main.RelightTheStrip</c>); <see cref="PlacementMessageChanged"/> is for what the
    /// village refused or warned, which is worth keeping.
    /// </remarks>
    public event System.Action<string>? ToolAnnounced;

    /// <summary>
    /// <b>The sentence for whatever is in hand</b> — separated from saying it (D327).
    /// </summary>
    /// <remarks>
    /// ⭐ <b>So the width probe can pose every one of them.</b> `PinTheBarHeight` reserves the
    /// placement label at a bare newline rather than a real sentence, so a message that wraps at
    /// runtime grows the bar past its own pin and nothing catches it. **A list nobody can enumerate
    /// cannot be measured**, and these are a list — the sim's own refusals, which share the label,
    /// are not. *One condition, two callers, applied to a string.*
    /// </remarks>
    internal string TheSentenceForWhatIsHeld()
    {
        // ⚠️ THE GROUND BRUSH FIRST, because it is a positive brush and the residential
        // wording below would otherwise claim it. Joe saw exactly that: pressing "Give ground"
        // announced *"drag to paint where the village may build homes"*, which is a sentence
        // about the wrong tool and made a working brush look broken.
        if (_groundFor != 0)
        {
            Workplace? owner = _world?.FindWorkplace(_groundFor);
            string whose = owner?.Name ?? "this building";

            return _brush < 0
                ? $"Drag to take ground back from {whose}{TheBrushKeys(erasing: true)}"
                : $"Drag to give ground to {whose}{TheBrushKeys(erasing: false)}";
        }

        if (_moving)
        {
            // ⭐ Holding one (D947): what the sim says of the spot, or how to put it down and turn it.
            if (_moveAsked is not null)
            {
                return "Move it, or Not here — Esc or right-click keeps it in your hand.";
            }

            if (_moveFrom is not null)
            {
                return _verdict switch
                {
                    { Allowed: false } => _verdict.Reason,
                    { HasWarning: true } => _verdict.Warning,
                    _ => "Click where it should stand. R turns it (shift: square), middle-drag: fine. Right-click lets go.",
                };
            }

            return "Click a building to move, then click where it should stand. A store must be "
                + "empty first, and houses move by the land brush. Right-click or Esc to stop.";
        }

        if (_emptying)
        {
            return "Click a store to have its goods carried out to the others, or click it again "
                + "to stop. Right-click or Esc to put the tool down.";
        }

        // ⛔⛔ THE HARVEST BRUSH HAD NO SENTENCE OF ITS OWN AND FELL THROUGH TO THE RESIDENTIAL
        // ONE (found while rewriting these, D327). Marking a wood for felling announced
        // *"Drag to paint where the village may build homes."* — **a sentence about the wrong
        // tool, over a tool that is not that one**, which is `build-bar.md §5.1` bug 1 arriving
        // from a third direction. It has to be tested BEFORE the `_brush` arms, for the same
        // reason the ground brush is: those arms are written as if residential were the only
        // brush, and they claim anything that reaches them.
        // The paving brush's own (W9), for the same reason.
        if (ThePavingSentence() is string paving)
        {
            return paving;
        }

        // The red brush's own sentence (D494) — tested before the residential arms for the reason
        // the harvest brush's is: they claim any brush that reaches them.
        if (_destroying)
        {
            return _brush < 0
                ? $"Drag to take the red marks back{TheBrushKeys(erasing: true)}"
                : "Drag to mark trees, stone and iron for the village to destroy — the goods are lost, "
                    + $"and the ground stays bare until a forester plants it{TheBrushKeys(erasing: false)}";
        }

        if (_harvestMode is not null)
        {
            return _brush < 0
                ? $"Drag to rub the marking out{TheBrushKeys(erasing: true)}"
                : $"Drag to mark {WhatTheHarvestBrushTakes()} to take"
                    + TheBrushKeys(erasing: false);
        }

        if (_brush > 0)
        {
            return $"Drag to paint where homes may stand{TheBrushKeys(erasing: false)}";
        }

        if (_brush < 0)
        {
            return $"Drag to take land back{TheBrushKeys(erasing: true)}";
        }

        if (_demolishing)
        {
            return _pullDownAsked is not null
                ? "Pull it down, or Keep it — Esc or right-click keeps it standing."
                : "Click a building to pull it down. Right-click or Esc to stop.";
        }

        if (_building is null)
        {
            return string.Empty;
        }

        // ⭐ A BRIDGE IN HAND (D549): before the press, how to lay one; while dragging, what the sim says.
        if (HoldsABridge)
        {
            if (_rebuildAsked is not null)
            {
                return "Rebuild it, or Not now — Esc or right-click keeps the bridge as it is.";
            }

            if (!_verdict.Allowed)
            {
                return _verdict.Reason;
            }

            return _bridgeFrom is null
                ? "Press on the bank where the bridge begins and drag to where it ends. Esc to stop."
                : _verdict.HasWarning ? _verdict.Warning : "Release to mark it out. Right-click lets go.";
        }

        return _verdict switch
        {
            { Allowed: false } => _verdict.Reason,
            { HasWarning: true } => _verdict.Warning + TheMarketsServiceArea(),
            // ⭐ THE TURN KEYS LIVE HERE, NOT IN THE PERMANENT HINT LINE (D323). Adding
            // "(shift: quarter)" to the bar's footer wrapped it to another row — **measured at 181
            // tall against 161** — which would have spent map room Joe had twice asked to get back,
            // to explain a key that only matters while a building is in your hand. *A contextual
            // hint costs nothing when it is not needed.*
            // ⚠️ TRIMMED TO PAY FOR "or Esc" (D327). This is the longest sentence the label can be
            // given — it carries the market's service area on top — and the width probe measured it
            // at **1274px of the 1280 the window has**. Adding the new cancel to it without taking
            // something out would have wrapped it, which grows the bar past the single line
            // `PinTheBarHeight` reserves. *"shift for fine" → "shift: fine" is the cheapest three
            // words in the sentence.*
            // ⭐ AND WHICH WAY IT WILL LAND (D330). A player who has turned snapping off needs to
            // know it is off at the moment they are aiming, not by noticing later that a granary
            // sits half a tile out. *The contextual line again, for the same reason as the turn
            // keys: it costs nothing when it is not needed.*
            // ⚠️ AND THIS IS THE ONE SENTENCE WITH NO ROOM, WHICH IS WHY IT DROPS "Right-click or".
            // It is the only message that carries the market's service area on top of itself, so
            // it starts 47px from the edge where every other line has hundreds. **The probe posed
            // both modes and measured the free one at 1348 of 1280 — it would have wrapped, and
            // wrapping grows the bar past the single line `PinTheBarHeight` reserves.** Right-click
            // still cancels a held building; the sentence names the gesture that works for every
            // tool instead of both.
            _ => (_snapToGrid ? "Click to mark it out. " : "Free — click to mark it out. ")
                + "Middle-drag turns it (shift: fine), R nudges, shift+R squares. Esc to stop."
                + TheMarketsServiceArea(),
        };
    }

    /// <summary>
    /// ⭐ What every brush can do, in one clause — <b>written once because it is true of all four</b>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The size, the wheel and the right button are the same facts for the land brush, the harvest
    /// brush and the ground brush. Four copies of one clause is four places for it to go stale —
    /// which is exactly what happened to the shape comment this slice deleted.
    /// </para>
    /// <para>
    /// ⛔ <b>It lives here rather than in the bar's permanent hint line</b> (D323): adding one
    /// clause to that footer wrapped the bar to another row, **measured at 181 against 161**. *A
    /// contextual hint costs nothing when it is not needed.*
    /// </para>
    /// <para>
    /// ⭐ Since D396 these sentences go to the village log rather than a label on the bar, so
    /// their length no longer moves anything — the log wraps.
    /// </para>
    /// </remarks>
    private string TheBrushKeys(bool erasing) => erasing
        ? $" — {TheBrushInWords()}, alt+wheel resizes{TheTurnKey()}. Esc to stop."
        : $" — {TheBrushInWords()}, alt+wheel resizes{TheTurnKey()}, right-drag takes back. Esc to stop.";

    /// <summary>How the brush in hand turns, or nothing for a round one (D899).</summary>
    private string TheTurnKey() => _brushShape == BrushShape.Square ? ", middle-drag or R turns it" : string.Empty;

    /// <summary>What the harvest brush is set to take, in the words the player chose it by.</summary>
    private string WhatTheHarvestBrushTakes() => _harvestMode switch
    {
        HarvestBrush.Trees => "trees",
        HarvestBrush.Stone => "stone",
        HarvestBrush.Iron => "iron",
        _ => "everything standing",
    };

    /// <summary>
    /// ⭐⭐ What a market here would actually serve (D201, Joe) — <b>a count, not a ring</b>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Joe asked to see the market's service area before placing it.</b> ⛔ <b>There is no
    /// radius to draw</b> — a marketer picks the cheapest errand from where they stand and
    /// households fetch from whatever store is nearest, so nothing in the model refuses a
    /// distance, and inventing a ring would rebuild the catchment fence D120 deleted.
    /// </para>
    /// <para>
    /// <b>⭐ The truthful answer is the homes this would be the CLOSEST food store for</b>, which
    /// is exactly the set whose walk it shortens — and it is not circular, because it depends on
    /// where the granary already is. **That is Joe's own point about positioning, made visible:**
    /// a market beside the granary reads *"0 homes"*, because the granary was already nearer.
    /// </para>
    /// <para>
    /// Empty for every other building, so it is information where it means something rather than
    /// a line the player learns to skip (D42).
    /// </para>
    /// </remarks>
    private string TheMarketsServiceArea()
    {
        // ⭐ And the market stall (W14): the homes it would serve are what it is for — the placement aid is the card's sentence.
        if (_building is not (BuildingKind.Market or BuildingKind.MarketStall) || _world is null || !_world.Map.Contains(_hovered))
        {
            return string.Empty;
        }

        int homes = _world.HomesAMarketHereWouldBeNearestFor(_hovered);

        return homes == 0
            ? "  ⚠ No home would be closer to this than to a store they already use — "
                + "a market here shortens nobody's walk."
            : $"  {homes} {(homes == 1 ? "home is" : "homes are")} closer to this than to any "
                + "other food store.";
    }

    private void SetZoom(float pixelsPerTile)
    {
        _pixelsPerTile = Mathf.Clamp(pixelsPerTile, MinPixelsPerTile(), MaxPixelsPerTile);
    }

    /// <summary>The furthest out the camera will go.</summary>
    private float MinPixelsPerTile()
    {
        if (_world is null || Size.X <= 0f)
        {
            return 1f;
        }

        return Size.X / (_world.Config.MapWidth * ZoomedOutShowsThisMuchOfTheWidth);
    }

    /// <summary>
    /// Keep the valley filling the view.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Clamps the <em>visible rectangle</em> to the valley rather than the camera
    /// centre. Clamping the centre is one line shorter and lets you push an edge to
    /// the middle of the panel, which at full zoom-out leaves half the screen blank
    /// and no clue which way the village is. This way you can reach every edge and
    /// never sail past one.
    /// </para>
    /// <para>
    /// When the view is wider than the valley on an axis — which it is horizontally
    /// at some zoom levels, the panel being much wider than it is tall — the valley is
    /// simply centred on that axis, because there is nothing to pan toward.
    /// </para>
    /// </remarks>
    private void ClampCentre()
    {
        if (_world is null || _pixelsPerTile <= 0f)
        {
            return;
        }

        SimConfig config = _world.Config;

        // A little slack so the valley's edge is visible as an edge rather than only
        // ever sitting exactly at the frame.
        const float edgeSlackTiles = 2f;

        Vector2 halfView = Size / 2f / _pixelsPerTile;
        _centreTile = new Vector2(
            ClampAxis(_centreTile.X, config.MapMinX, config.MapMaxX, halfView.X - edgeSlackTiles),
            ClampAxis(_centreTile.Y, config.MapMinY, config.MapMaxY, halfView.Y - edgeSlackTiles));
    }

    private static float ClampAxis(float centre, float min, float max, float halfView)
    {
        // View covers more than the valley does: nothing to pan toward, so centre it.
        if (halfView * 2f >= max - min)
        {
            return (min + max) / 2f;
        }

        return Mathf.Clamp(centre, min + halfView, max - halfView);
    }

    /// <summary>Put the camera over a tile — a card's, a building's or a site's <i>Find</i>.</summary>
    public void CentreOn(Vector2 tile)
    {
        _centreTile = tile;
        ClampCentre();
        QueueRedraw();
    }

    /// <summary>
    /// Draw a building as the ground it actually stands on — turned (gridless 2b, D320).
    /// </summary>
    /// <remarks>
    /// ⛔ <b><c>DrawRect</c> cannot rotate</b>, which is why every building on this map was an
    /// axis-aligned square until now and a finished workplace was a bare circle — a shape with no
    /// direction to show. A quad over four turned corners can, and it is the same four corners the
    /// sim uses in <c>Footprint</c>.
    /// ⭐ <b>Floats and trigonometry are fine here.</b> This is presentation: it never feeds back
    /// into sim state, so <c>Mathf.Cos</c> is exactly the right tool where <c>Angle.Cos()</c> is the
    /// right one a layer down. *The boundary is the point, not the arithmetic.*
    /// </remarks>
    private void DrawFootprint(
        Vector2 centre, float widthTiles, float heightTiles, ushort facing, Color fill, Color edge, bool fallenIn = false)
    {
        Vector2[] quad = FootprintQuad(centre, widthTiles, heightTiles, facing);

        DrawColoredPolygon(quad, fill);
        DrawEdges(quad, edge, fallenIn);
    }

    /// <summary>How deep a door's notch is, in tiles — the house's notch since D386 (0.22 of its 0.8-tile depth).</summary>
    private const float DoorDeep = 0.176f;

    /// <summary>How wide a door's notch is, in tiles.</summary>
    private const float DoorWide = 0.28f;

    /// <summary>
    /// ⭐ A building's door, drawn on the wall it opens through (`doors.md §12.2`) — the front, or the side a blocked front
    /// moved it to; a shut door on the front, faint. Nothing for a building with no door.
    /// </summary>
    private void DrawDoor(Vector2 centre, float widthTiles, float heightTiles, ushort facing, Door? door, Color colour)
    {
        if (door is not Door d)
        {
            return;
        }

        DrawColoredPolygon(
            DoorQuadAt(centre, widthTiles, heightTiles, facing, d, ToScreen(d.Tile), _pixelsPerTile),
            d.Shut ? colour with { A = colour.A * 0.25f } : colour);
    }

    /// <summary>
    /// The notch of a door — <b>the building's own frame turned a quarter for each step the door is round from its front</b>
    /// (`Faces − Front`, clockwise as the compass runs), so the notch sits on the turned wall the sim's door opens through.
    /// The sizes are the drawn building's (already scaled), in tiles; <paramref name="doorTileAt"/> is the door tile's centre
    /// on screen.
    /// </summary>
    /// <remarks>
    /// ⭐ <b>On the wall's middle, unless the door slid along it</b> (`doors.md §4.3`: a wide front slides before it turns).
    /// A door tile half a tile off the middle is an even wall's ordinary door — a house's, which has always drawn centred —
    /// so the notch moves along the wall only when its tile is further off than that, and then to the tile.
    /// </remarks>
    internal static Vector2[] DoorQuadAt(
        Vector2 centre, float widthTiles, float heightTiles, ushort facing, Door door, Vector2 doorTileAt, float pixelsPerTile)
    {
        int round = ((int)door.Faces - (int)door.Front) & 3;
        ushort turned = unchecked((ushort)(facing + (round * 16384)));
        float depth = (round & 1) == 0 ? heightTiles : widthTiles;
        float along = (round & 1) == 0 ? widthTiles : heightTiles;

        float radians = turned * Mathf.Tau / 65536f;
        var tangent = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
        float off = (doorTileAt - centre).Dot(tangent) / pixelsPerTile;
        float room = Mathf.Max(0f, (along - DoorWide) / 2f);
        float slide = Mathf.Abs(off) <= 0.51f ? 0f : Mathf.Clamp(off, -room, room);

        return FootprintQuadAt(
            centre + (tangent * slide * pixelsPerTile), DoorWide, depth, turned, pixelsPerTile, 0f, Mathf.Min(1f, DoorDeep / Mathf.Max(0.01f, depth)));
    }

    /// <summary>
    /// A building's four edges — broken, if it has fallen in (`building-condition.md §6`, D556): the one shape on the map
    /// that says <i>closed</i> without a ring or a word.
    /// </summary>
    private void DrawEdges(Vector2[] quad, Color edge, bool fallenIn)
    {
        for (int i = 0; i < 4; i++)
        {
            if (fallenIn)
            {
                DrawDashedLine(quad[i], quad[(i + 1) % 4], edge, 2f, Mathf.Max(3f, _pixelsPerTile * 0.15f));
            }
            else
            {
                DrawLine(quad[i], quad[(i + 1) % 4], edge, 2f);
            }
        }
    }

    /// <summary>The dashes along a polyline: on for <paramref name="dash"/> pixels, off for as many, across its corners.</summary>
    /// <remarks>
    /// ⛔⛔ <b>D637's first version locked Joe's PC, twice, the moment he painted homes</b> (D638). It stepped by
    /// <c>dash - (along % dash)</c> — the distance to the next turn — and in floats that can come out smaller than
    /// <c>along</c> can add, so <c>along</c> never moved, the loop never ended, and every pass queued another line until
    /// the machine ran out of memory. In a float32 replay at the game's zooms (×1.12 steps) 241 of 300 zone outlines never
    /// finished. ⭐ <b>So every pass here moves forward by at least a hundredth of a dash, and a segment's last step ends
    /// the segment rather than adding up to it.</b> The probe's <c>dashes:</c> line replays the inputs that hung.
    /// </remarks>
    internal static List<(Vector2 From, Vector2 To)> DashesAlong(Vector2[] points, float dash)
    {
        var dashes = new List<(Vector2 From, Vector2 To)>();
        if (!(dash > 0f))
        {
            return dashes;
        }

        float phase = 0f; // how far into the current dash-and-gap, [0, 2 × dash)
        for (int i = 1; i < points.Length; i++)
        {
            Vector2 from = points[i - 1];
            Vector2 to = points[i];
            float length = from.DistanceTo(to);
            float at = 0f;
            while (at < length)
            {
                bool on = phase < dash;
                float want = Mathf.Max((on ? dash : 2f * dash) - phase, dash * 0.01f);
                bool last = want >= length - at;
                float step = last ? length - at : want;
                if (on)
                {
                    dashes.Add((from.Lerp(to, at / length), last ? to : from.Lerp(to, (at + step) / length)));
                }

                phase += step;
                if (phase >= 2f * dash)
                {
                    phase = 0f;
                }

                if (last)
                {
                    break;
                }

                at += step;
            }
        }

        return dashes;
    }

    /// <summary>
    /// The probe's <c>dashes:</c> line — <see cref="DashesAlong"/> fed the zone outlines that hung D637's version: traced
    /// loops of quarter-tile steps at every zoom the game steps through, where the dash is never a whole number of pixels.
    /// </summary>
    internal static string DashesEnd()
    {
        var faults = new List<string>();
        var random = new System.Random(637);
        int loops = 0;
        long worst = 0;
        for (int zoom = 0; zoom < 14 && faults.Count == 0; zoom++)
        {
            float pixelsPerTile = 13f * Mathf.Pow(1.12f, zoom);
            float dash = Mathf.Max(4f, pixelsPerTile * 0.25f);
            for (int trial = 0; trial < 25; trial++)
            {
                var points = new Vector2[601];
                points[0] = new Vector2((float)(random.NextDouble() * 1280.0), (float)(random.NextDouble() * 800.0));
                float total = 0f;
                for (int k = 1; k < points.Length; k++)
                {
                    Vector2 way = (random.Next(4)) switch { 0 => Vector2.Right, 1 => Vector2.Down, 2 => Vector2.Left, _ => Vector2.Up };
                    points[k] = points[k - 1] + (way * pixelsPerTile / 4f);
                    total += pixelsPerTile / 4f;
                }

                List<(Vector2 From, Vector2 To)> dashes = DashesAlong(points, dash);
                float drawn = dashes.Sum(d => d.From.DistanceTo(d.To));
                long bound = points.Length + (long)(total / dash) + 1;
                worst = System.Math.Max(worst, dashes.Count * 100 / System.Math.Max(1, bound));
                loops++;
                if (dashes.Count > bound || drawn < total * 0.4f || drawn > total * 0.6f)
                {
                    faults.Add($"at {pixelsPerTile:F1} px a tile a loop of {total:F0} px drew {dashes.Count} dashes ({drawn:F0} px), bound {bound}");
                    break;
                }
            }
        }

        return faults.Count == 0
            ? $"[widths] dashes: ✅ {loops} traced outlines at 14 zooms end, each in at most its segments plus its dashes ({worst}% of that at worst), half drawn"
            : $"[widths] dashes: ⛔ {string.Join("; ", faults)}";
    }

    /// <summary>
    /// ⭐ Every doored building draws its door on the wall the sim's door opens through — <b>a probe line</b>
    /// (`doors.md §12.6`). Asked twelve years in, of every kind, and of a hut posed facing the water, whose door is moved.
    /// </summary>
    /// <remarks>
    /// ⚠️ It reads the notch each building <i>would</i> draw from the footprint the draw uses — a draw site that forgets to
    /// call the door is invisible to it (the zero §12.6 writes down).
    /// </remarks>
    public string EveryDoorIsDrawnOnItsWall()
    {
        SimWorld world = _world!;
        var faults = new List<string>();
        int drawn = 0, moved = 0;
        float worst = 0f;

        void Check(string name, Point at, float wide, float deep, ushort facing, Door? door)
        {
            if (door is not Door d)
            {
                return;
            }

            drawn++;
            moved += d.Faces != d.Front ? 1 : 0;
            Vector2 centre = ToScreen(at);
            Vector2[] q = DoorQuadAt(centre, wide, deep, facing, d, ToScreen(d.Tile), _pixelsPerTile);
            Vector2 middle = (q[0] + q[1] + q[2] + q[3]) / 4f;
            float off = middle.DistanceTo(ToScreen(d.Tile)) / _pixelsPerTile;
            worst = Mathf.Max(worst, off);
            Vector2 outward = (((q[0] + q[1]) / 2f) - ((q[2] + q[3]) / 2f)).Normalized();
            Vector2 way = d.Faces switch
            {
                Compass.North => new Vector2(0f, -1f),
                Compass.East => new Vector2(1f, 0f),
                Compass.South => new Vector2(0f, 1f),
                _ => new Vector2(-1f, 0f),
            };
            if (off > 0.8f || outward.Dot(way) < 0.69f)
            {
                faults.Add($"{name}'s door is drawn {off:F2} of a tile from its door tile {d.Tile}, opening {outward} where the sim's opens {d.Faces}");
            }
        }

        foreach (Workplace w in world.Workplaces)
        {
            Check(w.Name, w.Position, w.ExtentWidth * 0.8f, w.ExtentHeight * 0.8f, w.Facing.Raw, world.DoorOf(w));
        }

        foreach (StoreBuilding s in world.StoreBuildings)
        {
            Check(s.Name, s.Position, s.ExtentWidth * 0.8f, s.ExtentHeight * 0.8f, s.Facing.Raw, world.DoorOf(s));
        }

        foreach (Household h in world.Households)
        {
            if (h.HomePosition is Point home)
            {
                // Each house at its own row's ground and drawn share — the manor is drawn bigger (D722).
                BuildingRow row = world.HomeRowOf(h);
                float share = DrawnShareOf(h.HomeKind);
                Check($"the {h.Name} house", home, row.ExtentWidth * share, row.ExtentHeight * share, h.HomeFacing.Raw, world.DoorOf(h));
            }
        }

        foreach (Library l in world.Libraries)
        {
            Check("the library", l.Position, l.ExtentWidth * 0.8f, l.ExtentHeight * 0.8f, l.Facing.Raw, world.DoorOf(l));
        }

        if (world.TownHall is { } hall)
        {
            Check("the town hall", hall.Position, hall.ExtentWidth * 0.95f, hall.ExtentHeight * 0.95f, hall.Facing.Raw, world.DoorOf(hall));
        }

        // A hut posed facing the water: its front cannot open, so its door is drawn on the side the sim moved it to.
        string posed = "no shore found to pose a hut on";
        GridPos site = world.Map.FoundingSite;
        for (int r = 1; r < 40 && posed.StartsWith("no", StringComparison.Ordinal); r++)
        {
            for (int dy = -r; dy <= r && posed.StartsWith("no", StringComparison.Ordinal); dy++)
            {
                for (int dx = -r; dx <= r; dx++)
                {
                    var tile = new GridPos(site.X + dx, site.Y + dy);
                    var north = new GridPos(tile.X, tile.Y - 1);
                    if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != r || !world.Map.Contains(north) || world.IsWalkable(north)
                        || !world.IsWalkable(tile) || world.StandsOn(tile))
                    {
                        continue;
                    }

                    Footprint hut = world.FootprintOf(BuildingKind.GathererHut, Point.CentreOf(tile), Angle.Zero);
                    if (world.DoorOfAProposal(BuildingKind.GathererHut, hut) is Door door && door.Faces != door.Front && !door.Shut)
                    {
                        int before = faults.Count;
                        Check($"a hut posed at {tile} facing the water", hut.Origin, 0.8f, 0.8f, 0, door);
                        posed = faults.Count == before
                            ? $"a hut posed facing the water at {tile} draws its door {door.Faces.ToString().ToLowerInvariant()}"
                            : "a hut posed facing the water draws its door on the wrong wall";
                        break;
                    }
                }
            }
        }

        if (posed.StartsWith("no", StringComparison.Ordinal))
        {
            faults.Add(posed);
        }

        return faults.Count == 0
            ? $"[widths] doors: ✅ {drawn} doors drawn on their walls ({moved} moved off a blocked front), the farthest "
                + $"{worst:F2} of a tile from the sim's door tile; {posed}"
            : $"[widths] doors: ⛔ {string.Join("; ", faults.Take(4))}";
    }

    /// <summary>
    /// ⭐ An unturned ghost faces the nearest store, and a turned one keeps its turn — <b>a probe line</b> (`doors.md §12.6`,
    /// Joe's call 4). Posed through the map's own cursor and put back; nothing is marked.
    /// </summary>
    public string TheGhostStartsTowardTheStore()
    {
        SimWorld world = _world!;
        if (world.StoreBuildings.Count == 0)
        {
            return "[widths] ghost door: ⛔ no store to face";
        }

        BuildingKind? was = _building;
        Angle facingWas = _ghostFacing;
        bool turnedWas = _ghostTurned;
        var faults = new List<string>();
        const BuildingKind Kind = BuildingKind.GathererHut;

        // Two tiles round the first store where the sim's answer is not north, so a facing never set cannot pass.
        GridPos store = world.StoreBuildings[0].Tile;
        var tiles = new List<GridPos>();
        foreach ((int dx, int dy) in new[] { (-5, 0), (5, 0), (0, 5), (0, -5), (-5, 5), (5, -5) })
        {
            var tile = new GridPos(store.X + dx, store.Y + dy);
            if (world.Map.Contains(tile) && world.FacingTheNearestStore(Kind, Point.CentreOf(tile)) != Angle.Zero)
            {
                tiles.Add(tile);
            }
        }

        if (tiles.Count < 2)
        {
            return "[widths] ghost door: ⛔ no two tiles round the first store that face anything but north";
        }

        PutTheToolDown();
        BeginBuilding(Kind);
        void HoverOver(GridPos tile) => _GuiInput(new InputEventMouseMotion { Position = ToScreen(Point.CentreOf(tile)) });

        HoverOver(tiles[0]);
        Angle first = world.FacingTheNearestStore(Kind, _hoveredPoint);
        if (_ghostTurned || _ghostFacing != first)
        {
            faults.Add($"an unturned ghost at {tiles[0]} faces {_ghostFacing.Raw}, where the nearest store is at {first.Raw}");
        }

        HoverOver(tiles[1]);
        Angle second = world.FacingTheNearestStore(Kind, _hoveredPoint);
        if (_ghostFacing != second)
        {
            faults.Add($"moved to {tiles[1]}, it faces {_ghostFacing.Raw}, where the nearest store is at {second.Raw}");
        }

        bool doorShown = world.DoorOfAProposal(Kind, world.FootprintOf(Kind, _hoveredPoint, _ghostFacing)) is not null;
        if (!doorShown)
        {
            faults.Add("the ghost of a hut has no door to draw");
        }

        TurnTheGhost();
        Angle turned = _ghostFacing;
        HoverOver(tiles[0]);
        if (_ghostFacing != turned)
        {
            faults.Add($"a turned ghost moved back to {tiles[0]} faces {_ghostFacing.Raw}, not the {turned.Raw} it was turned to");
        }

        PutTheToolDown();
        if (was is BuildingKind holding)
        {
            BeginBuilding(holding);
        }

        _ghostFacing = facingWas;
        _ghostTurned = turnedWas;

        return faults.Count == 0
            ? $"[widths] ghost door: ✅ an unturned ghost faces the nearest store ({first.Raw}, then {second.Raw} as it moves) and "
                + $"draws its door; turned, it keeps its turn ({turned.Raw}) as it moves"
            : $"[widths] ghost door: ⛔ {string.Join("; ", faults)}";
    }

    /// <summary>
    /// The four turned corners of a building — or of a BAND across it (D324).
    /// </summary>
    /// <remarks>
    /// ⭐ <b>The band is what lets a construction site fill as it is built.</b> <c>from</c> and
    /// <c>to</c> run 0 at the building's own top edge to 1 at its own bottom — <em>its</em> frame,
    /// not the screen's — so a turned building fills along itself instead of being sliced
    /// horizontally by a fill that does not know it has been turned.
    /// </remarks>
    private Vector2[] FootprintQuad(
        Vector2 centre,
        float widthTiles,
        float heightTiles,
        ushort facing,
        float from = 0f,
        float to = 1f) => FootprintQuadAt(centre, widthTiles, heightTiles, facing, _pixelsPerTile, from, to);

    /// <summary>The same quad at any scale — a card's picture draws the building with it (D376).</summary>
    internal static Vector2[] FootprintQuadAt(
        Vector2 centre,
        float widthTiles,
        float heightTiles,
        ushort facing,
        float pixelsPerTile,
        float from = 0f,
        float to = 1f)
    {
        float radians = facing * Mathf.Tau / 65536f;
        float cos = Mathf.Cos(radians);
        float sin = Mathf.Sin(radians);
        float halfWidth = widthTiles * pixelsPerTile / 2f;
        float halfHeight = heightTiles * pixelsPerTile / 2f;

        float top = Mathf.Lerp(-halfHeight, halfHeight, from);
        float bottom = Mathf.Lerp(-halfHeight, halfHeight, to);

        Vector2 Corner(float x, float y) =>
            centre + new Vector2((x * cos) - (y * sin), (x * sin) + (y * cos));

        return new[]
        {
            Corner(-halfWidth, top),
            Corner(halfWidth, top),
            Corner(halfWidth, bottom),
            Corner(-halfWidth, bottom),
        };
    }

    private Vector2 ToScreen(Vector2 tile) => ((tile - _centreTile) * _pixelsPerTile) + (Size / 2f);

    private Vector2 ToScreen(GridPos tile) => ToScreen(new Vector2(tile.X, tile.Y));

    /// <summary>
    /// The square a tile covers on screen, in this control's pixels — for a window that opens
    /// beside what it describes (B3). The map fills the window from its corner, so these are the
    /// shell's pixels too.
    /// </summary>
    public Rect2 OnScreen(GridPos tile)
    {
        var half = new Vector2(_pixelsPerTile, _pixelsPerTile) / 2f;
        return new Rect2(ToScreen(tile) - half, half * 2f);
    }

    /// <summary>
    /// ⛔⛔ Where a building actually is, on screen — <b>and the half-tile seam lives here and
    /// nowhere else</b> (gridless 2c, D329).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>THE VIEW AND THE SIM DISAGREE ABOUT WHAT AN INTEGER TILE COORDINATE MEANS, AND BOTH ARE
    /// INTERNALLY CONSISTENT.</b> This view has always drawn tile <c>(x, y)</c> <em>centred</em> on
    /// <c>ToScreen(x, y)</c> — which is why the valley border and the grid lines are drawn at
    /// <c>−0.5</c>. The sim says tile <c>(x, y)</c> covers <c>[x, x+1)</c> and its centre is
    /// <c>(x+½, y+½)</c> (`Point.cs`), which is what makes <c>ToTile</c> a floor.
    /// </para>
    /// <para>
    /// ⛔ <b>So a <see cref="Point"/> must lose half a tile on each axis to land where the tile
    /// grid draws it.</b> Get this wrong and **every building on the map shifts by half a tile**,
    /// which reads as a drawing bug rather than as a units bug. *One conversion, one place, one
    /// comment — the alternative was moving the view's convention, which would have touched
    /// terrain, the grid lines and the minimap to save this subtraction.*
    /// </para>
    /// <para>
    /// ⚠️ <b>The float appears HERE and never travels the other way.</b> Fixed-point to float is
    /// safe — this is drawing — but float into sim state is D2's ban, so the input path builds its
    /// <see cref="Point"/> from an exact rational instead (see <c>PointUnderTheCursor</c>).
    /// </para>
    /// </remarks>
    private Vector2 ToScreen(Point at) => ToScreen(InViewTiles(at));

    /// <summary>
    /// A <see cref="Point"/> in the VIEW's tile space — where tile <c>(x, y)</c> is centred on
    /// <c>(x, y)</c> — so a villager's <see cref="Point"/> can be lerped and fanned in the same
    /// space the tile grid is drawn in (gridless slice 3, D354). The half-tile is carried here,
    /// once; see <see cref="ToScreen(Point)"/> for why it exists at all.
    /// </summary>
    internal static Vector2 InViewTiles(Point at) =>
        new(InTiles(at.X) - 0.5f, InTiles(at.Y) - 0.5f);

    /// <summary>
    /// ⛔⛔ A corner the tracer produced, brought back to tile space — <b>and every one
    /// of the three call sites had it wrong, which is why the riverbank wandered</b> (D338).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Joe, from play: *"the riverbank looks pretty questionable."*</b> It was, and so were the
    /// zone borders and the brush outline beside it, for one reason spelled three times.
    /// </para>
    /// <para>
    /// ⭐⭐ <b>WHAT THE TRACER ACTUALLY EMITS.</b> <see cref="ZoneOutline"/> works in
    /// doubled coordinates — a cell's left edge is <c>(x * 2) - 1</c> — and halves them on
    /// the way out, so <b>a corner comes back in CELL units, where cell <c>c</c> spans
    /// <c>[c - 0.5, c + 0.5]</c></b>. **The half-tile is already in it.** All three call sites
    /// subtracted another one: the shore came out half a tile up and to the left of its own water,
    /// and the zone and brush borders an eighth of a tile inside their own wash.
    /// </para>
    /// <para>
    /// ⭐ <b>One formula for all three, and it is the identity when a cell IS a tile.</b> Cell
    /// <c>c</c>'s left edge must land where the rectangle drawn for it starts —
    /// <c>c / cellsPerTile - 0.5</c>, which is what <see cref="SubTileRect"/> and
    /// <see cref="TileRect"/> use — so the traced value is shifted by half a cell before
    /// scaling and the view's half-tile comes off after. *At <paramref name="cellsPerTile"/> 1 the
    /// two halves cancel exactly, which is why the shoreline's extra subtraction was a whole half
    /// tile and visible from across the valley while the zones' was an eighth and merely wrong.*
    /// </para>
    /// <para>
    /// ⚠️ <b>The tracer does not know which grid it was handed and should not.</b> It is
    /// fed tiles by the shoreline and sub-tiles by the zones and the brush; the caller says which,
    /// here, once. **The probe checks this against the rectangles rather than trusting the
    /// arithmetic** — <c>ZoneOutline.SelfCheck</c> passed throughout all three bugs, because
    /// it only ever tested the tracer.
    /// </para>
    /// </remarks>
    internal static Vector2 InTileSpace(Vector2 traced, int cellsPerTile) =>
        ((traced + new Vector2(0.5f, 0.5f)) / cellsPerTile) - new Vector2(0.5f, 0.5f);

    /// <summary>One sub-tile's rectangle, snapped to whole pixels for the same reason (D336).</summary>
    private Rect2 SubTileRect(SubTile at)
    {
        float size = 1f / SubTile.PerTile;
        float left = (at.X * size) - 0.5f;
        float top = (at.Y * size) - 0.5f;

        Vector2 topLeft = ToScreen(new Vector2(left, top)).Round();
        Vector2 bottomRight = ToScreen(new Vector2(left + size, top + size)).Round();

        return new Rect2(topLeft, bottomRight - topLeft);
    }

    /// <summary>
    /// ⛔⛔ One tile's rectangle, snapped to whole pixels — <b>and this is what stopped the painted
    /// ground drawing its own grid</b> (D333).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Joe, with the grid lines switched OFF:</b> *"even with the grid settings toggled off, the
    /// painted home area shows a grid."* **It was not the grid lines.** Every per-tile wash drew its
    /// rect **2% oversized** — a trick that exists to hide sub-pixel seams between *opaque* terrain
    /// squares at fractional zoom, and which is exactly wrong for a translucent one: **the 2% band
    /// where two rects overlap gets the colour blended TWICE.** Residential land is alpha 0.14, so
    /// every tile boundary came out at 0.26 — nearly double — in a thin line. *The overdraw that
    /// hides a grid in opaque paint draws one in translucent paint.*
    /// </para>
    /// <para>
    /// ⭐ <b>Snapping to whole pixels is the fix for both failures at once.</b> A tile's right edge
    /// and its neighbour's left edge are the same coordinate, so rounding them lands them on the
    /// same pixel: **no overlap to blend twice, and no gap to show through.** *Exact tiling beats
    /// a fudge in either direction.*
    /// </para>
    /// <para>
    /// ⚠️ <b>Terrain keeps its overdraw and should.</b> It is opaque, so drawing a band of it twice
    /// is invisible — and the comment there records that it was written for the river, where a
    /// one-pixel gap *"reads as a bug rather than as a river"*.
    /// </para>
    /// </remarks>
    private Rect2 TileRect(GridPos tile)
    {
        Vector2 topLeft = ToScreen(new Vector2(tile.X - 0.5f, tile.Y - 0.5f)).Round();
        Vector2 bottomRight = ToScreen(new Vector2(tile.X + 0.5f, tile.Y + 0.5f)).Round();

        return new Rect2(topLeft, bottomRight - topLeft);
    }

    /// <summary>A fixed-point value as a float number of tiles. Drawing only.</summary>
    private static float InTiles(Fixed value) =>
        (float)(value.RawBits / 4294967296.0);

    /// <summary>
    /// ⛔⛔ Does a tile's CENTRE draw where the tile draws? — for the width probe (D329).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>The half-tile seam is the one thing in this slice that no test can reach and that fails
    /// silently.</b> If <see cref="ToScreen(Point)"/> loses its offset, every building on the map
    /// moves half a tile down and right — a change that looks like a drawing bug, months after
    /// anybody remembers there were two conventions. The view has no automated verification at all
    /// (D11, D160), so the probe is the only instrument there is, and this is the question to ask
    /// it: <c>ToScreen(Point.CentreOf(t))</c> must land exactly where <c>ToScreen(t)</c> lands.
    /// </para>
    /// <para>
    /// ⚠️ <b>Several tiles, spread out and including negatives</b>, because the valley straddles
    /// its own founding site — an offset that is right at the origin and wrong elsewhere is a
    /// scaling bug rather than a translation bug, and one sample cannot tell them apart.
    /// </para>
    /// </remarks>
    public string TheCentreOfATileDrawsWhereTheTileDoes()
    {
        float worst = 0f;
        GridPos where = default;

        foreach (GridPos tile in new[]
        {
            new GridPos(0, 0), new GridPos(1, 0), new GridPos(0, 1),
            new GridPos(-7, -3), new GridPos(40, 31), new GridPos(-40, 62),
        })
        {
            float off = ToScreen(Point.CentreOf(tile)).DistanceTo(ToScreen(tile));
            if (off > worst)
            {
                worst = off;
                where = tile;
            }
        }

        return worst <= 0.001f
            ? $"[widths] tile centres: ✅ a point at a tile's centre draws on the tile, "
                + $"worst {worst:F4}px"
            : $"[widths] tile centres: ⛔ {worst:F2}px adrift at {where} — every building on the "
                + $"map is off by {worst / Mathf.Max(1f, _pixelsPerTile):F2} of a tile";
    }

    /// <summary>
    /// ⭐ The crowd fan cannot skip (D525) — <b>a probe line</b>: a walker crossing a crowded tile is not
    /// fanned and moves nobody standing there, and a reshuffle drawn half way through a tick sits half way.
    /// </summary>
    public static string TheCrowdDoesNotSkip()
    {
        var faults = new List<string>();
        var tile = new GridPos(4, 4);

        // Three people standing at a door; then a fourth walks across the tile.
        var standing = new List<(int Id, GridPos Tile, bool Standing)> { (1, tile, true), (2, tile, true), (3, tile, true) };
        Dictionary<int, Vector2> before = FanTargets(standing);
        var crossed = new List<(int Id, GridPos Tile, bool Standing)>(standing) { (9, tile, false) };
        Dictionary<int, Vector2> during = FanTargets(crossed);

        if (during[9] != Vector2.Zero)
        {
            faults.Add($"a walker crossing a crowded tile is shoved {during[9].Length():F2} of a tile off their line");
        }

        foreach (int id in new[] { 1, 2, 3 })
        {
            if (before[id] != during[id])
            {
                faults.Add($"villager {id}, standing, jumps {before[id].DistanceTo(during[id]):F2} of a tile when someone walks past");
            }
        }

        // A fourth stops: the three re-rank, and half way through the tick they are half way.
        var stopped = new List<(int Id, GridPos Tile, bool Standing)>(standing) { (9, tile, true) };
        Dictionary<int, Vector2> after = FanTargets(stopped);
        Vector2 half = FanDrawn(before[2], after[2], 0.5f);
        if (half.DistanceTo((before[2] + after[2]) / 2f) > 0.0001f)
        {
            faults.Add("a re-rank does not glide — half way through the tick the fan is not half way");
        }

        return faults.Count == 0
            ? "[widths] crowd: ✅ a walker crossing a crowded tile keeps their line and moves nobody standing there; a re-rank glides"
            : $"[widths] crowd: ⛔ {string.Join("; ", faults)}";
    }

    /// <summary>
    /// ⭐ A meal on the road is seen (D531) — <b>a probe line</b>: a posed meal is marked and a posed non-meal is not,
    /// a quarter second on the mark is half faded, at the half second it is gone, and the dead lose theirs.
    /// </summary>
    public static string AMealIsSeen()
    {
        var faults = new List<string>();
        var shownUntil = new Dictionary<int, double>();
        const double Now = 100d;

        MarkTheMeals(shownUntil, new[] { 1, 3 }, Now);
        if (!shownUntil.ContainsKey(1) || !shownUntil.ContainsKey(3) || shownUntil.ContainsKey(2))
        {
            faults.Add($"marked {string.Join(", ", shownUntil.Keys)} for meals by 1 and 3");
        }

        float atOnce = MealMarkLeft(shownUntil[1], Now);
        float quarter = MealMarkLeft(shownUntil[1], Now + (MealMarkSeconds / 2d));
        float done = MealMarkLeft(shownUntil[1], Now + MealMarkSeconds);
        if (atOnce < 0.999f || Mathf.Abs(quarter - 0.5f) > 0.001f || done > 0f)
        {
            faults.Add($"the mark reads {atOnce:F2} at once, {quarter:F2} half way, {done:F2} at {MealMarkSeconds} s (want 1, 0.5, 0)");
        }

        ForgetTheMealsOfTheGone(shownUntil, new HashSet<int> { 1 });
        if (shownUntil.ContainsKey(3) || !shownUntil.ContainsKey(1))
        {
            faults.Add("a dead villager kept their meal mark, or a living one lost theirs");
        }

        return faults.Count == 0
            ? $"[widths] meal: ✅ who ate is marked and nobody else, the mark fades over {MealMarkSeconds} s of real time, the dead lose theirs"
            : $"[widths] meal: ⛔ {string.Join("; ", faults)}";
    }

    /// <summary>
    /// ⭐ A villager standing at a free-placed building's <see cref="Point"/> is drawn ON the
    /// building, not beside it — <b>the picture gridless slice 3 buys</b> (D354). For the probe.
    /// </summary>
    /// <remarks>
    /// Asks <see cref="DrawnCentre"/> — the real path, lerp and fan included — of a posed villager
    /// nobody else knows about (no interpolation history, alone on their tile), against
    /// <see cref="ToScreen(Point)"/> of the same point. A half-tile error here would be D338's seam
    /// arriving for people; a whole-tile one would be the interpolation lerping in sim tile space.
    /// </remarks>
    public string AVillagerDrawsWhereTheyStand()
    {
        float worst = 0f;
        Point where = Point.Origin;
        int posedId = int.MaxValue - 7;

        foreach (Point at in new[]
        {
            Point.CentreOf(new GridPos(3, 7)) + new Point(Fixed.FromRatio(-1, 3), Fixed.FromRatio(1, 4)),
            Point.CentreOf(new GridPos(-6, 2)) + new Point(Fixed.FromRatio(2, 5), Fixed.FromRatio(-3, 8)),
            Point.CentreOf(new GridPos(0, 0)),
        })
        {
            var posed = new Villager
            {
                Id = posedId--,
                Name = "posed",
                LifespanYears = 1,
                Carried = new Stockpile(_world!.GoodsCatalog.Count),
                Position = at,
                // Posed on purpose (Slice H): the cart behind a pusher is drawn from the leg, never from the dot's place.
                PushingACart = false,
            };

            float off = DrawnCentre(posed).DistanceTo(ToScreen(at));
            if (off > worst)
            {
                worst = off;
                where = at;
            }
        }

        return worst <= 0.001f
            ? $"[widths] villagers: ✅ a villager at a free point is drawn on it, worst {worst:F4}px"
            : $"[widths] villagers: ⛔ {worst:F2}px adrift at {where} — people stand beside the "
                + "buildings they walked to";
    }

    /// <summary>
    /// ⛔⛔ A traced outline lands on the rectangle it was traced from — <b>the guard
    /// that was missing while the riverbank was half a tile out</b> (D338).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Joe: *"the riverbank looks pretty questionable."*</b> It was drawn half a tile up and to
    /// the left of its own water, the zone borders an eighth of a tile inside their own wash, and
    /// **<c>ZoneOutline.SelfCheck</c> was green through all of it** — because it checks that
    /// the tracer closes its loops and keeps their area, which it always did. *The bug was not in
    /// the tracer. It was in what three call sites believed the tracer's units were.*
    /// </para>
    /// <para>
    /// ⭐ <b>So this checks the seam rather than either side of it.</b> Trace one lone cell,
    /// convert its corners the way the drawing code does, and require them to land on the corners
    /// of the rectangle the fill draws for that same cell — <see cref="TileRect"/> at one cell
    /// per tile, <see cref="SubTileRect"/> at four. **If the outline and the fill disagree about
    /// where a cell is, one of them is lying and the player can see it.**
    /// </para>
    /// <para>
    /// ⚠️ <b>Both grids, because the two bugs were different sizes.</b> At one cell per
    /// tile the error was a whole half tile and obvious; at four it was an eighth and merely wrong.
    /// A guard posed at only one of them would have found only one of them — *the
    /// pose-the-wrong-state family again (D242, D326, D332, D336).*
    /// </para>
    /// <para>
    /// ⛔ <b>IT IS THE BOUNDING BOX, NOT THE CORNERS, AND THE FIRST VERSION GOT THAT WRONG.</b>
    /// It required every traced point to be a corner of the rectangle and **scored 24px on correct
    /// code** — because <see cref="ZoneOutline"/> cuts corners, so a lone cell comes back as a
    /// rounded octagon whose points sit along the edges rather than at their ends. *Measure the
    /// thing that is actually invariant.* **The extremes survive the smoothing** — the midpoint
    /// of each side is never moved off it — so the box the outline occupies is exactly the box
    /// the fill draws, and a translation error of any size breaks that.
    /// </para>
    /// </remarks>
    public string ATracedOutlineLandsOnItsOwnRectangle()
    {
        float worst = 0f;
        string where = "nowhere";

        // Away from the origin on purpose: an error that is right at (0,0) and wrong elsewhere is
        // a scaling bug rather than a translation bug, and the origin cannot tell them apart.
        Check("tiles", 1, TileRect(new GridPos(6, -4)), new Vector2I(6, -4));
        Check("sub-tiles", SubTile.PerTile, SubTileRect(new SubTile(25, -15)), new Vector2I(25, -15));

        return worst <= 1f
            ? $"[widths] outline seam: ✅ outline meets fill, worst {worst:F2}px at {where}"
            : $"[widths] outline seam: ⛔ {worst:F2}px adrift at {where} — that is "
                + $"{worst / Mathf.Max(1f, _pixelsPerTile):F2} of a tile between a border and the "
                + "ground it is supposed to be the border of";

        void Check(string grid, int cellsPerTile, Rect2 fill, Vector2I cell)
        {
            var one = new HashSet<Vector2I> { cell };
            var box = new Rect2();
            bool started = false;

            foreach (Vector2[] loop in ZoneOutline.Trace(one))
            {
                for (int p = 0; p < loop.Length; p++)
                {
                    Vector2 drawn = ToScreen(InTileSpace(loop[p], cellsPerTile));

                    box = started ? box.Expand(drawn) : new Rect2(drawn, Vector2.Zero);
                    started = true;
                }
            }

            if (!started)
            {
                worst = float.PositiveInfinity;
                where = grid + " (traced nothing at all)";
                return;
            }

            // ⚠️ THE CENTRES, NOT THE CORNERS, SINCE D345. Rounding a lone cell to a curve
            // pulls its extremes a few per cent inward on every side at once — which moved
            // the box's edges 2px and reddened this on correct code. **What this guard exists to
            // catch is a TRANSLATION** (D338's half-tile, D343's eighth), and a translation moves
            // the centre; a symmetric shrink does not. The size is checked separately and loosely.
            Vector2 centreOff = (box.GetCenter() - fill.GetCenter()).Abs();
            Vector2 shrink = (fill.Size - box.Size).Abs();

            float off = Mathf.Max(centreOff.X, centreOff.Y);
            if (shrink.X > fill.Size.X * 0.15f || shrink.Y > fill.Size.Y * 0.15f)
            {
                off = Mathf.Max(off, Mathf.Max(shrink.X, shrink.Y));
            }

            if (off > worst)
            {
                worst = off;
                where = grid;
            }
        }
    }

    private Vector2 ToTile(Vector2 screen) => ((screen - (Size / 2f)) / _pixelsPerTile) + _centreTile;

    // ---------------------------------------------------------------
    //  Drawing
    // ---------------------------------------------------------------

    public override void _Draw()
    {
        if (_world is null)
        {
            return;
        }

        DrewAtTick = _world.Tick;
        _heapTagsDrawn.Clear(); // ⭐ the tags a click can land on are this frame's (Joe's Larkspur), redrawn below if they show

        if (!_framed)
        {
            CentreOnTheVillage();
        }

        // ⭐ INSTRUMENTED (D366): each pass below is timed and the readout beside the fps says
        // where a frame goes, so the next per-frame circle is a number and not a feeling.
        long frameStarted = System.Diagnostics.Stopwatch.GetTimestamp();

        // Everything outside the valley reads as off-the-map rather than as more of
        // the same ground, so an empty corner is legibly an edge and not a bug.
        // ⭐ With the valley in watercolour, its layer behind the map paints the Beyond too (A25).
        if (!_watercolour)
        {
            DrawRect(new Rect2(Vector2.Zero, Size), Beyond);
        }

        DrawValley();

        // ⭐ A preview is the land alone (A150): the valley with its deposits, and the painted canopy — no herds, boat,
        // bridge, route, building, heap, cart, villager, selection or tool. The founders' place is the screen's ring.
        if (IsAPreview)
        {
            if (_paintedTrees && _treesShown)
            {
                DrawThePaintedCanopy();
            }

            RecordTheFrame(frameStarted);
            return;
        }

        // ⭐ WHAT LIVES AND GROWS SITS ON THE GROUND, UNDER EVERYTHING THE PLAYER ACTS ON. Animals
        // move, so the rule below would argue for drawing them late — but that rule is about
        // things the player needs to find, and these are scenery. A deer must never be
        // mistaken for a villager or hide a building, so it goes down with the terrain.
        DrawTheWoods();

        // ⭐ The crows on the fields at harvest and the fish jumping (A520, `skies.md`): scenery on the ground, with the game.
        DrawTheSkyOnTheGround();

        // ⭐ The herds graze their pastures with the woods' game, under the buildings (D596).
        DrawTheHerds();

        // ⭐ The trading boat sails the river under the bridges (D606).
        DrawTheBoat();

        // ⭐ The bridges lie on the water, under everything that stands and everyone who walks (D546).
        DrawBridges();

        // Routes under everything, then workplaces, then homes, then people on top —
        // the things that move must never be hidden behind the things that do not.
        DrawRoutes();
        DrawTheBonfiresRing(); // ⭐ the ring a midwinter fire leaves (D1324, A537): with the ground, so a building put there covers it
        DrawWorkplaces();
        DrawStores();
        DrawLibraries();
        DrawTheTownHall();
        DrawWells();
        DrawMonuments();
        DrawPens(); // ⭐ `holding-pen.md §5.10`: the hurdles and the beasts in them, stand-ins
        DrawDroves(); // ⭐ `holding-pen.md §5.8`: beasts walking on their own, a loose file along their road
        DrawHomes();

        // ⚠️ Over the buildings, because a heap beside a full warehouse is the whole point:
        // the overview says *"Stone 0 (+12 on the ground — no room in store)"* and until now
        // there was nowhere on screen to find the twelve.
        // ⭐ Under the painted canopy everything waits, but a heap waits until after it (A159, Joe's call 4: goods on the ground
        // mean a store is full — the one thing the player must find, D134, D371). With the trees off, or the tick, as before.
        // ⭐⭐ A516 (Joe's Ravenscar note, his "B"): the piles themselves now lie under the leaves, drawn here with the buildings;
        // the marks drawn with them (a carcass, the well's reach, the fire's seals) still wait for the canopy, and a tag over the
        // leaves says what lies hidden (`VillageMap.HeapTags.cs`). With no canopy, both here, as before.
        bool heapsUnderACanopy = _paintedTrees && _treesShown;
        (bool pilesFirst, bool marksFirst) = HeapsBeforeTheCanopy(heapsUnderACanopy);
        DrawHeaps(pilesFirst, marksFirst);

        // The households' handcarts, parked beside their doors (Slice H) — a chip in the heaps' geometry, over the
        // houses and under the people, as the heaps are.
        DrawParkedCarts();

        // ⭐ The wandering carter's wagon (W11, D1106): over the houses, under the people, as the parked carts are.
        DrawTheCarter();

        // ⭐ The midwinter fire's light (D1324, A537), under whoever stands in it; the fire itself stands among them (`DrawThePeople`).
        DrawTheBonfiresLight();

        // Over the buildings so it is not hidden by one, under the people so it never
        // hides them — the same rule the rest of this method follows.
        // ⭐ With Joe's painted trees (A36) the selection waits until after the canopy, which covers the rest.
        bool canopyOver = _paintedTrees && _treesShown;
        if (!canopyOver)
        {
            DrawSelectedTile();
        }

        DrawVillagers();
        if (!canopyOver)
        {
            DrawTheSkyAloft(); // A520: the birds in the air over everything on the ground
        }

        // ⭐⭐ THE PAINTED CANOPY OVER THE WHOLE VILLAGE (A36, Joe: *"buildings should be covered by trees"*, and asked
        // what should stay above the canopy, *"Everything under"*). With the watercolour tick on, the trees are drawn
        // after every building, heap, cart and villager, so a branch overhanging a house or a path hides it as a real one
        // would. ⚠️ A villager in the woods is hidden too — his call, made knowing it (A36); the *draw the trees* tick that
        // was the way to see under went at D995, Joe's. Only what is in the player's hand stays above: the selection, the
        // ghost and the brushful — and, dashed, every building site's outline (A53). With the tick off the order above
        // is the order it always was, to the byte.
        if (canopyOver)
        {
            DrawThePaintedCanopy();
            DrawHeaps(!pilesFirst, !marksFirst);

            // ⭐ The birds in the air, over the leaves they lift from (A520); under the tags, the marks and the selection.
            DrawTheSkyAloft();
            DrawTheHeapTags();

            // ⭐ A building site shows through the leaves as a dashed outline (A53): placement must never be lost under a tree.
            DrawTheSitesThroughTheCanopy();

            // ⭐ The marks you click — the greeting bubbles, the sick faces — over the leaves (A464, Joe: *"bubbles should show above
            // tree crowns because they are a UI element"*); Tobin and the people stay under them.
            if (MarksAfterTheCanopy)
            {
                DrawTheMarksOverTheLeaves(_world!);
            }

            DrawSelectedTile();
        }

        // The ghost last, over everything, because it is the thing being decided.
        DrawTheGhost();
        DrawTheBrushful();

        RecordTheFrame(frameStarted);
    }

    /// <summary>
    /// ⭐⭐ The brushful about to be laid down, under the cursor (D198, Joe).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Joe, playing:</b> *"when I'm painting I don't see an outline of the area I'm about to
    /// paint. I just have to point and click and hope it's covering the right area."* A building
    /// has had a ghost since D43; **the brush — which puts down twelve tiles at a time — had
    /// nothing at all.**
    /// </para>
    /// <para>
    /// <b>⭐ IT SHOWS WHAT WOULD HAPPEN, NOT WHERE THE BRUSH IS.</b> A plain outline would be a
    /// rectangle; this asks the sim tile by tile and colours each one by the answer, so the
    /// harvest brush's filter (D90) — *"the brush is set to fell trees and that is a stone
    /// seam"* — is visible **before** the click rather than discovered by it. That is §1.1
    /// applied to the one tool that had escaped it.
    /// </para>
    /// <para>
    /// <b>Asked through the same doors the paint uses</b> — <c>CanPaintResidential</c>,
    /// <c>CanPaintHarvest</c>, <c>CanPaintWorkGround</c> — which is why those were split out of
    /// the paint methods (D142's rule): a preview computed from a second copy of the condition is
    /// a preview that can lie.
    /// </para>
    /// <para>
    /// ⛔⛔ <b>THE SHAPE IS <see cref="BrushStroke"/>'S, AND NEITHER THIS METHOD NOR
    /// <see cref="PaintAround"/> OWNS A LOOP ANY MORE (D327).</b> This doc-comment used to say
    /// *"The diamond, not a square"* — three lines above an inline comment reading
    /// <b>SQUARE, NOT A DIAMOND</b>, which is what the code actually did. **Both loops carried the
    /// same pasted comment block warning that they had to change together, and one of the two
    /// copies had already gone stale.** *That is the argument for one function, made by the code
    /// itself.*
    /// </para>
    /// <para>
    /// ⭐ <b>And it follows the GESTURE, not the tool</b> — during a right-drag the preview shows
    /// the erase colour, because the promise is being tested in exactly that moment.
    /// </para>
    /// </remarks>
    private void DrawTheBrushful()
    {
        if (_brush == 0 || _world is null || !_world.Map.Contains(_hovered))
        {
            return;
        }

        int direction = TheStrokeInProgress();

        // ⭐ THE FILL IS THE STROKE'S SHAPE, AND SO IS THE REFUSED PART OF IT (D345, D346). It
        // used to be one rectangle per quarter-tile, each coloured by what the sim said about its
        // tile (D198) — and a staircase showed through the smooth border. **The stroke fills
        // as one curve in the colour of what the stroke as a whole would do, and the ground the
        // sim refuses fills as a second curve over it, in red.**
        // ⛔ **THE REFUSED REGION IS BUILT FROM THE QUARTER-TILES UNDER THE BRUSH, NOT FROM
        // WHOLE TILES.** D345 overdrew each refused TILE as a rectangle, on the argument that a
        // refusal is a fact about a tile — true, but a tile half under the brush then drew its
        // other half OUTSIDE the ring, as a staircase, in red. Joe: *"it should not show areas
        // outside of the ring."* The verdict is still asked of the tile (D336: terrain is tiled);
        // only the cells the brush actually covers are painted with it.
        (HashSet<Vector2I> under, HashSet<Vector2I> refusedCells) = TheBrushfulUnderTheCursor(direction);

        List<Vector2[]> outline = ZoneOutline.Trace(under, SubTile.PerTile);
        Vector2[] fill = ZoneOutline.Fill(outline);
        for (int p = 0; p < fill.Length; p++)
        {
            fill[p] = ToScreen(InTileSpace(fill[p], SubTile.PerTile));
        }

        DrawTriangles(fill, AtNight(BrushEdgeFor(direction)) with { A = 0.26f });

        if (refusedCells.Count > 0)
        {
            Vector2[] no = ZoneOutline.Fill(ZoneOutline.Trace(refusedCells, SubTile.PerTile));
            for (int p = 0; p < no.Length; p++)
            {
                no[p] = ToScreen(InTileSpace(no[p], SubTile.PerTile));
            }

            DrawTriangles(no, AtNight(GhostRefused) with { A = 0.35f });
        }

        // ⭐⭐ AND ONE OUTLINE ROUND THE LOT (D332, Joe: *"why isnt the paint brush a smooth
        // circle?"*). It was twenty-five separately outlined boxes, which drew the GRID rather than
        // the brush — every internal edge was a line saying nothing, because the tile boundaries
        // inside a brushful are not a thing the player is choosing. **The shape they are aiming is
        // its border.**
        // ⚠️ Traced from `BrushStroke.TilesUnder`, so the outline is the paint: one shape function
        // decides what lands (D327) and this draws a picture of that answer rather than a second
        // opinion about it. *A round brush now looks round.*
        float thickness = Mathf.Max(1.5f, _pixelsPerTile * 0.06f);
        foreach (Vector2[] loop in outline)
        {
            var onScreen = new Vector2[loop.Length];
            for (int p = 0; p < loop.Length; p++)
            {
                onScreen[p] = ToScreen(InTileSpace(loop[p], SubTile.PerTile));
            }

            DrawPolyline(onScreen, AtNight(BrushEdgeFor(direction)), thickness, antialiased: true);
        }
    }

    /// <summary>The quarter-tiles under the brush that are on the map, and those of them the sim would refuse.</summary>
    private (HashSet<Vector2I> Under, HashSet<Vector2I> Refused) TheBrushfulUnderTheCursor(int direction)
    {
        var under = new HashSet<Vector2I>();
        var refusedCells = new HashSet<Vector2I>();
        var refused = new Dictionary<GridPos, bool>();
        foreach (SubTile at in UnderTheBrush(_hoveredSub))
        {
            if (!_world!.Map.Contains(at.Tile))
            {
                continue;
            }

            var cell = new Vector2I(at.X, at.Y);
            under.Add(cell);

            if (!refused.TryGetValue(at.Tile, out bool no))
            {
                no = ColourForTheBrushOn(at.Tile, direction) == GhostRefused;
                refused[at.Tile] = no;
            }

            if (no)
            {
                refusedCells.Add(cell);
            }
        }

        return (under, refusedCells);
    }

    /// <summary>The colour of the brush's own border — what the stroke as a whole would do.</summary>
    /// <remarks>
    /// ⚠️ <b>The border is about the GESTURE, the fill is about each TILE.</b> They are allowed to
    /// disagree, and that is the useful part: an amber outline over a mix of green and red tiles
    /// says *"this takes back"* while the tiles still say which of them have anything to take.
    /// </remarks>
    private Color BrushEdgeFor(int direction) =>
        direction < 0 ? GhostWarned : GhostFine;

    /// <summary>
    /// ⭐ <c>brush turn:</c> (Joe's play note 10, D899) — the middle button dragged with the square brush in hand turns it a degree a
    /// pixel, a tenth with shift; R a sixty-fourth, shift+R square; the paint is the turned shape to the quarter-tile; a round brush
    /// does not turn; a building in hand still turns itself and not the brush; the sentence says the turn, and only when there is one.
    /// </summary>
    public string TheSquareBrushTurns()
    {
        SimWorld world = _world!;
        var faults = new List<string>();
        (int radiusWas, BrushShape shapeWas, Angle turnWas, SubTile hoveredWas) = (_brushRadius, _brushShape, _brushTurn, _hoveredSub);
        (Angle facingWas, bool ghostTurnedWas) = (_ghostFacing, _ghostTurned);
        GridPos tile = world.StoreBuildings[0].Tile;
        SubTile centre = SubTile.Of(tile, 2, 2);
        void Middle(bool pressed) => _GuiInput(new InputEventMouseButton { ButtonIndex = MouseButton.Middle, Pressed = pressed });
        void Drag(float by, bool shift) => _GuiInput(new InputEventMouseMotion { Relative = new Vector2(by, 0f), ShiftPressed = shift });
        try
        {
            _brushShape = BrushShape.Square;
            _brushRadius = 10;
            _brushTurn = Angle.Zero;
            BeginPainting(1);
            string straight = TheBrushInWords();
            Middle(true);
            Drag(30f, shift: false);
            int dragged = _brushTurn.ToDegrees();
            Drag(50f, shift: true);
            int fine = _brushTurn.ToDegrees();
            Middle(false);
            Drag(40f, shift: false);
            if (dragged is not (29 or 30) || fine is not (34 or 35) || _brushTurn.ToDegrees() != fine)
            {
                faults.Add($"dragged 30 px it stands at {dragged}°, 50 more with shift {fine}°, and after the release {_brushTurn.ToDegrees()}°");
            }

            string leaning = TheBrushInWords();
            if (straight.Contains("turned", StringComparison.Ordinal) || !leaning.EndsWith($"turned {fine}°", StringComparison.Ordinal))
            {
                faults.Add($"its words are \"{straight}\" and turned \"{leaning}\"");
            }

            TurnTheGhost(toTheQuarter: true);
            int squared = _brushTurn.Raw;
            TurnTheGhost();
            if (squared != 16384 || _brushTurn.Raw != 16384 + 1024)
            {
                faults.Add($"shift+R leaves {squared} and R {_brushTurn.Raw} (want 16384, then 17408)");
            }

            // ⭐ The paint is the turned shape: an eighth of a turn, the corner of the straight square left out and the new corner in.
            _brushTurn = Angle.FromTurnFraction(1, 8);
            var offsets = UnderTheBrush(centre).Select(s => (X: s.X - centre.X, Y: s.Y - centre.Y)).ToHashSet();
            if (!offsets.Contains((14, 0)) || !offsets.Contains((0, -14)) || offsets.Contains((10, 10)) || offsets.Contains((15, 0)))
            {
                faults.Add($"turned an eighth, (14,0) {offsets.Contains((14, 0))}, (0,-14) {offsets.Contains((0, -14))}, (10,10) {offsets.Contains((10, 10))}, (15,0) {offsets.Contains((15, 0))}");
            }

            // And the two hands of it read one answer: the preview's cells are the stroke's, on the map.
            _hoveredSub = centre;
            (HashSet<Vector2I> under, _) = TheBrushfulUnderTheCursor(1);
            if (!under.SetEquals(UnderTheBrush(centre).Where(s => world.Map.Contains(s.Tile)).Select(s => new Vector2I(s.X, s.Y))) || under.Count < 300)
            {
                faults.Add($"the outline is drawn round {under.Count} quarter-tiles, not the stroke's {UnderTheBrush(centre).Count}");
            }

            // A stroke, red so nothing else answers: every tree-tile quarter it marks is under the turned brush.
            faults.AddRange(TheTurnedStrokeMarksItsShape());

            BeginPainting(1);
            _brushShape = BrushShape.Round;
            Angle roundWas = _brushTurn;
            Middle(true);
            Drag(60f, shift: false);
            Middle(false);
            TurnTheGhost();
            if (_brushTurn != roundWas || TheBrushInWords().Contains("turned", StringComparison.Ordinal)
                || TheBrushKeys(erasing: false).Contains("turns it", StringComparison.Ordinal))
            {
                faults.Add($"a round brush turned from {roundWas} to {_brushTurn}, or says it turns");
            }

            _brushShape = BrushShape.Square;
            BeginBuilding(BuildingKind.Granary);
            Angle ghost = _ghostFacing;
            Middle(true);
            Drag(60f, shift: false);
            Middle(false);
            if (_brushTurn != roundWas || _ghostFacing == ghost)
            {
                faults.Add($"a building in hand: the brush went {roundWas} → {_brushTurn}, the building {ghost} → {_ghostFacing}");
            }
        }
        finally
        {
            PutTheToolDown();
            (_brushRadius, _brushShape, _brushTurn, _hoveredSub) = (radiusWas, shapeWas, turnWas, hoveredWas);
            (_ghostFacing, _ghostTurned) = (facingWas, ghostTurnedWas);
            _turningTheGhost = false;
            BrushChanged?.Invoke();
        }

        return faults.Count == 0
            ? "[widths] brush turn: ✅ the square brush turns a degree a pixel under the middle button, a tenth with shift, a sixty-fourth with R and square with shift+R; the paint and the outline are the turned shape; a round brush and a held building are as they were"
            : $"[widths] brush turn: ⛔ {string.Join("; ", faults)}";
    }

    /// <summary>A real red stroke with the turned brush over a wood: the quarter-tiles it marks are all under it, and it marks some the straight square would miss.</summary>
    private List<string> TheTurnedStrokeMarksItsShape()
    {
        SimWorld world = _world!;
        var faults = new List<string>();
        for (int i = 0; i < world.Map.Tiles.Count; i++)
        {
            // A tree far enough from the pose's middle that only the turned corner covers it: 4 tiles right begins 14 quarters off: the turned corner, past the straight 10.
            GridPos tree = world.Zones.PositionOf(i);
            var middle = new GridPos(tree.X - 4, tree.Y);
            if (world.Map.Tiles[i] != Terrain.Forest || !world.Map.Contains(middle) || !world.CanPaintDestroy(tree).Allowed || world.Zones.AnyDestroyOn(tree))
            {
                continue;
            }

            SubTile centre = SubTile.Of(middle, 2, 2);
            int before = world.Zones.DestroyTiles;
            BeginDestroying(1);
            _brushTurn = Angle.FromTurnFraction(1, 8);
            PaintAround(centre, 1);
            bool turnedMarksIt = world.Zones.AnyDestroyOn(tree);
            PaintAround(centre, -1);
            _brushTurn = Angle.Zero;
            PaintAround(centre, 1);
            bool straightMarksIt = world.Zones.AnyDestroyOn(tree);
            PaintAround(centre, -1);
            _brushTurn = Angle.FromTurnFraction(1, 8);
            if (!turnedMarksIt || straightMarksIt || world.Zones.DestroyTiles != before)
            {
                faults.Add($"over the tree at {tree}, 14 quarters from the brush's middle: turned an eighth it marks it {turnedMarksIt}, straight {straightMarksIt}; {world.Zones.DestroyTiles - before} left marked");
            }

            return faults;
        }

        faults.Add("no tree the stroke could be posed on");
        return faults;
    }

    /// <summary>Which way the stroke under the cursor would go, right now (D327).</summary>
    /// <remarks>
    /// ⭐ <b>The right button outranks the tool</b>, because right always takes back. With no
    /// button down this is simply the held brush, which is what the preview shows while the player
    /// is only hovering.
    /// </remarks>
    private int TheStrokeInProgress() =>
        Input.IsMouseButtonPressed(MouseButton.Right) ? -1 : _brush;

    /// <summary>What the brush would do to this tile, as a colour.</summary>
    /// <remarks>
    /// <b>Erasing is never refused</b>, so it is drawn plain: a rubber that showed red over a
    /// tile with no paint on it would be telling the player they had done something wrong when
    /// they had not.
    /// </remarks>
    private Color ColourForTheBrushOn(GridPos tile, int direction)
    {
        SimWorld world = _world!;

        // ⛔ Except a fenced pasture's (D599): its ground is locked, and the rubber says so before the stroke does nothing.
        if (direction < 0 && _groundFor != 0 && world.FindWorkplace(_groundFor) is Workplace eraser
            && world.Zones.WorkGroundOwner(tile) == eraser.Id && !world.CanEraseWorkGround(eraser, tile).Allowed)
        {
            return GhostRefused;
        }

        if (direction < 0)
        {
            return GhostWarned;
        }

        PlacementVerdict verdict;

        if (_groundFor != 0)
        {
            Workplace? owner = world.FindWorkplace(_groundFor);
            verdict = owner is null
                ? PlacementVerdict.No("That building is gone.")
                : world.CanPaintWorkGround(owner, tile);
        }
        else if (_road is not null || _takingUp)
        {
            verdict = ThePavingVerdictOn(tile);
        }
        else if (_destroying)
        {
            verdict = world.CanPaintDestroy(tile);
        }
        else if (_harvestMode is not null)
        {
            verdict = world.CanPaintHarvest(tile, _harvestMode.Value);
        }
        else
        {
            verdict = world.CanPaintResidential(tile);
        }

        return verdict switch
        {
            { Allowed: false } => GhostRefused,
            { HasWarning: true } => GhostWarned,
            _ => GhostFine,
        };
    }

    /// <summary>
    /// The building about to be placed, under the cursor, coloured by what the sim says.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Three colours for three answers, and the middle one is the point (D43): green is
    /// fine, <b>amber is allowed but unwise</b>, red is impossible. The player may build
    /// on amber. The words alongside say why it is amber, because a colour on its own
    /// is the shrug this project keeps refusing.
    /// </para>
    /// <para>
    /// ⚠️ <b>This comment spent a stretch stranded above <see cref="DrawTheBrushful"/></b>, whose
    /// own summary followed it immediately — so the compiler bound the second one and this said
    /// nothing about anything. Restored to the method it describes (D327).
    /// </para>
    /// </remarks>
    private void DrawTheGhost()
    {
        if (_building is null)
        {
            return;
        }

        // ⛔ THE COMFORTABLE-WALK RING IS GONE (Joe, 2026-08-25): *"remove the circle from the
        // UI. If there can't be a radius for the market service area, then why does this exist?
        // It means nothing helpful to the user."*
        //
        // ⭐ THAT IS D201'S ARGUMENT, APPLIED WHERE IT WAS FIRST WRITTEN. The market's service
        // area was refused a ring because a ring would have LIED -- it is a count of households
        // reached by travel cost, not a distance, and water or a hill makes the same radius mean
        // different things in different directions. **`MaxHomeToVillageTiles` is the same kind of
        // number**: the warning it feeds is measured in TRAVEL COST round a river, and a perfect
        // circle drawn on the map claims a straight-line distance the sim never uses.
        //
        // It was added so a hidden constant would stop being undiscoverable, and that problem is
        // real -- but the sentence under the build menu already says it in the units the sim
        // actually measures: *"That is 9 tiles from the village; it budgets 8."* One true sentence
        // beats one approximate picture.
        SimWorld world = _world!;

        if (!world.Map.Contains(_hovered))
        {
            return;
        }

        // ⭐ A well's reach while it is placed in a dry year (A373, `drought-art.md` pick 4), under the ghost.
        DrawTheWellsReach();

        // ⭐ And the bees' while an apiary is placed (7C, `orchards-bees.md §5.7`): the same ring of dots in honey's colour.
        DrawTheBeesReach();

        Color colour = AtNight(_verdict switch
        {
            { Allowed: false } => GhostRefused,
            { HasWarning: true } => GhostWarned,
            _ => GhostFine,
        });

        // ⭐⭐ THE GHOST SHOWS THE GROUND, WHICH IS THE WHOLE POINT OF A PREVIEW (gridless 2b, D320).
        // It drew a fixed 0.9-tile square for every building, which was honest while every building
        // was one tile and becomes a lie the moment one is three. **This is the only place the
        // player ever sees a footprint before committing to it**, so it is the one that had to
        // learn the extent first.
        // ⭐ Through the sim's own helper, so the ghost cannot disagree with what placement will
        // actually refuse (D321). Two ways of asking "how big is this building?" is how a preview
        // starts lying.
        // ⭐ A BRIDGE'S GHOST IS THE LINE BEING DRAGGED (D549) — from the press to the cursor, at whatever angle
        // the hand makes; before the press, a mark on the tile it would begin from.
        if (HoldsABridge)
        {
            Color bridgeColour = AtNight(_verdict switch
            {
                { Allowed: false } => GhostRefused,
                { HasWarning: true } => GhostWarned,
                _ => GhostFine,
            });

            if (_bridgeFrom is Point from)
            {
                DrawALine(from, _bridgeTo, BridgeWidth, bridgeColour with { A = 0.35f }, bridgeColour);
            }
            else
            {
                DrawFootprint(ToScreen(_hoveredPoint), 0.5f, 0.5f, 0, bridgeColour with { A = 0.35f }, bridgeColour);
            }

            return;
        }

        // The seam this one would claim, faint under it (D613).
        foreach (Vector2[] line in _ghostClaim)
        {
            var onScreen = new Vector2[line.Length];
            for (int p = 0; p < line.Length; p++)
            {
                onScreen[p] = ToScreen(InTileSpace(line[p], SubTile.PerTile));
            }

            DrawPolyline(onScreen, AtNight(PalisadeEdge with { A = 0.45f }, GhostClaimAtNight), Mathf.Max(1.5f, _pixelsPerTile * 0.07f), antialiased: true);
        }

        // ⭐ What is picked up, outlined where it stands (D947, `move-revamp.md §2.1`) — the ghost is where it is going.
        if (_moveFrom is GridPos movingFrom && world.FootprintOn(movingFrom) is Footprint was)
        {
            DrawFootprint(ToScreen(was.Origin), was.Width * 1.04f, was.Height * 1.04f, was.Facing.Raw, Colors.Transparent, AtNight(MovingFromEdge));
        }

        Footprint shape = world.FootprintOf(_building.Value, _hoveredPoint, _ghostFacing);
        float wide = shape.Width * 0.9f;
        float deep = shape.Height * 0.9f;

        // ⭐ WHERE THE SIM SAYS IT STANDS, TURNED AS THE SIM SAYS (D546): the same point and facing for
        // every building — and for a bridge the span bank to bank, centred on the water and squared.
        Vector2 centre = ToScreen(shape.Origin);

        // ⭐⭐ AND THE TILES IT WILL CLAIM, UNDER IT (D330, Joe's call). **D319's rule is that a
        // building covers the tiles whose CENTRES it stands on** — which was invisible while every
        // building was 1×1 on a grid, because a 1×1 always covered its own tile at every one of
        // 65,536 angles. **Free placement is exactly when it stops being obvious**: a nudge of half
        // a tile changes which ground the building takes, and without this the player would have no
        // way to see why. *§1.1 is the game explaining itself, and this is the moment it has to.*
        // ⚠️ Drawn UNDER the rectangle and fainter, so the building is still the thing you are
        // aiming and the coverage is the consequence you are being shown.
        // ⛔ **ONLY WHILE THE GRID IS ON (D345, Joe: *"please remove the 'shadow' of the square
        // underneath a building that is being placed — i dont want to ever see the grid or even
        // know it exists"*).** The argument above is still true — coverage is a real
        // consequence — but it is a consequence stated in TILES, and the player who has not
        // asked to see tiles is being shown a grid through the back door. *The one who turns the
        // grid on is the one asking the question this answers.*
        if (_showGrid)
        {
            foreach (GridPos claimed in shape.CoveredTiles())
            {
                if (!world.Map.Contains(claimed))
                {
                    continue;
                }

                float size = _pixelsPerTile * 0.94f;
                Vector2 at = ToScreen(claimed);
                DrawRect(
                    new Rect2(at - (Vector2.One * size / 2f), Vector2.One * size),
                    colour with { A = 0.16f });
            }
        }

        DrawFootprint(centre, wide, deep, shape.Facing.Raw, colour with { A = 0.35f }, colour);

        // ⭐ AND ITS DOOR, AND THE DOORSTEP IT WILL KEEP CLEAR (`doors.md §12.3`) — where the sim will put it, moved if the
        // front cannot open. A dot on the doorstep, never a square: no tile is drawn (D345).
        if (world.DoorOfAProposal(_building.Value, shape) is Door door)
        {
            DrawDoor(centre, wide, deep, shape.Facing.Raw, door, colour);
            DrawCircle(ToScreen(door.Doorstep), Mathf.Max(2f, _pixelsPerTile * 0.12f), colour);
        }

        DrawTheHomesThisMarketWouldServe();
    }

    /// <summary>
    /// ⭐ Ring the homes a market here would be the nearest food store for (D201).
    /// </summary>
    /// <remarks>
    /// <b>The count in the placement line says how many; this says which.</b> A number tells the
    /// player whether to move the building, and the rings tell them <em>which way</em> — which is
    /// the difference between a stat and a decision (§1.1). Drawn only while a market is on the
    /// cursor, because it is a placement aid rather than furniture.
    /// </remarks>
    private void DrawTheHomesThisMarketWouldServe()
    {
        if (_building is not (BuildingKind.Market or BuildingKind.MarketStall) || _world is null)
        {
            return;
        }

        SimWorld world = _world;
        float radius = Mathf.Max(4f, _pixelsPerTile * 0.55f);

        foreach (Household household in world.Households)
        {
            if (household.HomeTile is not GridPos home
                || world.LivingMembersOf(household) == 0)
            {
                continue;
            }

            // Asked one home at a time, off the same method the placement line counts with, so
            // the rings and the number can never disagree (D142, D147's rule for `IdleNote`).
            if (world.HomesAMarketHereWouldBeNearestFor(_hovered) == 0)
            {
                return;
            }

            int here = world.TravelCost.Cost(home, _hovered);
            if (here == TravelCostField.Unreachable || !IsNearestFoodStore(world, home, here))
            {
                continue;
            }

            DrawArc(ToScreen(home), radius, 0f, Mathf.Tau, 24, AtNight(GhostFine), 2f);
        }
    }

    /// <summary>Whether a store at the cursor would beat every food store this home can reach.</summary>
    private static bool IsNearestFoodStore(SimWorld world, GridPos home, int here)
    {
        foreach (StoreBuilding store in world.StoreBuildings)
        {
            // The capability, not the good — `SimWorld.CanEverHoldFood` exists for exactly
            // this and its own remarks claimed all three sites had been converted. This was
            // the third.
            if (!world.CanEverHoldFood(store))
            {
                continue;
            }

            int theirs = world.TravelCost.Cost(home, store.Tile);
            if (theirs != TravelCostField.Unreachable && theirs <= here)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// The granary and the materials warehouse.
    /// </summary>
    /// <remarks>
    /// Drawn as squares like homes, because they are the same sort of thing — a place
    /// that holds goods — and a different shape would imply a distinction that is not
    /// there. Distinguished by colour, and outlined so a store never reads as just
    /// another house: "why is nobody fetching food?" has to be answerable by looking.
    /// </remarks>
    /// <summary>
    /// ⭐⭐ An outline around whatever the player last clicked — <b>the BUILDING's
    /// shape when there is one, the tile's when there is not</b> (D341).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Joe, from play: *"clicking a rotated building selects it as expected, but it looks off
    /// visually, because the building's square is outlined, which doesn't align with the building
    /// itself."*</b> D339 taught the CLICK about rectangles and left the HIGHLIGHT drawing a
    /// one-tile axis-aligned square at the tile's centre — so selecting a turned building
    /// drew a box at the wrong angle, the wrong size, and the wrong place, all three at once.
    /// *Half a fix reads worse than none, because it puts the mismatch on screen.*
    /// </para>
    /// <para>
    /// ⭐ <b>The same <see cref="FootprintQuad"/> the building itself is drawn from</b>, so
    /// the outline cannot disagree with the thing it is outlining — it is not a second
    /// opinion about where the building is, it is the same answer.
    /// </para>
    /// <para>
    /// ⛔ <b>Bare ground draws nothing</b> (Joe's Larkspur, 2026-12-21: <i>"when the player clicks on the ground, it should not show
    /// which grid square is selected - remove the purple box from the ground. that outline should only show on villager-select or
    /// building-select"</i>). Until then a click on grass, a heap or a resources tag drew a one-tile square there — <i>"Bare ground
    /// keeps the square, and that is not a leftover"</i> was this note's argument, and he overruled it. The tile is still selected:
    /// <i>What's here</i> still reads it.
    /// </para>
    /// <para>
    /// A square rather than the ring villagers get, so the two selections never read as the same
    /// thing: people are round on this map and buildings are not.
    /// </para>
    /// </remarks>
    private void DrawSelectedTile()
    {
        if (_selectedTile is not GridPos tile)
        {
            return;
        }

        if (_world!.FootprintOn(tile) is Footprint standing)
        {
            // A hair proud of the building, so the outline reads as around it rather than as part
            // of it — the same 0.92-of-a-tile inset the plain square has always had, applied
            // the other way because a building is drawn at 0.8 of its extent.
            Vector2[] quad = FootprintQuad(
                ToScreen(standing.Origin),
                standing.Width * 0.92f,
                standing.Height * 0.92f,
                standing.Facing.Raw);

            for (int i = 0; i < 4; i++)
            {
                DrawLine(quad[i], quad[(i + 1) % 4], AtNight(SelectedRing), 2f);
            }
        }
    }

    /// <summary>Draw the libraries, which are neither stores nor workplaces.</summary>
    /// <remarks>
    /// <b>⛔ ITS ABSENCE IS WHAT JOE HIT:</b> *"it was constructed as buildings usually are, but no
    /// final building showed up upon completion. Just an open ground tile."* The sim had the
    /// building the whole time — it is in <c>SimWorld.Libraries</c>, and **this view knew about
    /// exactly two lists.**
    /// </remarks>
    private void DrawLibraries()
    {
        SimWorld world = _world!;

        for (int i = 0; i < world.Libraries.Count; i++)
        {
            Library library = world.Libraries[i];

            Vector2 centre = ToScreen(library.Position);
            float size = Mathf.Max(8f, _pixelsPerTile * 0.8f);
            // ⭐ Through the footprint like every other building (D325), so a multi-tile library
            // works the day a modder types one rather than being the class that ignores its own
            // `extent` column. One tile today, so this draws exactly what the rect did.
            Condition worn = world.ConditionOf(library);
            // ⭐ A511: a re-roofed library in its new roof's own colour (`materials-art.md §2.5`).
            Color paint = Weathered(RoofedColour(world, LibraryColour, RoofOf(library.Kind), library.Position.ToTile(), library.Kind), worn);
            // ⭐ Painted with the watercolour tick (A85, `building-roofs.md`); the rectangle otherwise, as it always was.
            if (!DrawPaintedBuilding(RoofedAs(world, RoofOf(library.Kind), library.Position.ToTile(), library.Kind), centre, library.ExtentWidth * 0.8f, library.ExtentHeight * 0.8f, library.Facing.Raw, paint, worn, world.DoorOf(library), i, RaisedFadeIn(library, library.RaisedAtTick), ground: library.Position.ToTile()))
            {
                DrawFootprint(
                    centre,
                    library.ExtentWidth * 0.8f,
                    library.ExtentHeight * 0.8f,
                    library.Facing.Raw,
                    paint with { A = 0.85f },
                    Ink,
                    worn == Condition.Ruin);
                DrawDoor(centre, library.ExtentWidth * 0.8f, library.ExtentHeight * 0.8f, library.Facing.Raw, world.DoorOf(library), DoorColour);
            }

            // ⭐ A FULL LIBRARY SAYS SO ON THE MAP, for the same reason a full store does (D140):
            // the consequence of a full shelf is a technique dying with somebody years from now,
            // and the player should not have to click to find that out. Same ring, same reason —
            // *this building is the cause of the thing you are about to be annoyed by.*
            if (!library.HasRoom)
            {
                DrawArc(centre, size * 0.85f, 0f, Mathf.Tau, 24, LibraryColour, width: 2f);
            }
        }
    }

    /// <summary>The founders' hall, if one stands (D252).</summary>
    /// <remarks>
    /// <b>⛔ DRAWN IN THE SAME COMMIT AS THE FEATURE</b>, which is the rule seven features in this
    /// repo have broken — the library itself shipped built, tested and <em>invisible</em>. **A sim
    /// feature is not done until something in the view calls it, and no test in this suite can tell
    /// you that.**
    /// ⭐ <b>Slightly larger than everything else</b>, deliberately: it is the one building the
    /// village raised for a reason other than living, and it should read as the middle of the town
    /// from across the map.
    /// </remarks>
    private void DrawTheTownHall()
    {
        if (_world!.TownHall is not { } hall)
        {
            return;
        }

        Vector2 centre = ToScreen(hall.Position);
        float size = Mathf.Max(9f, _pixelsPerTile * 0.95f);
        // ⭐ Through the footprint like every other building (D325).
        // ⭐ Painted with the watercolour tick (A85, `building-roofs.md`); the rectangle otherwise, as it always was.
        if (!DrawPaintedBuilding(RoofOf(BuildingKind.TownHall), centre, hall.ExtentWidth * 0.95f, hall.ExtentHeight * 0.95f, hall.Facing.Raw, TownHallColour, Condition.Sound, _world.DoorOf(hall), 0, RaisedFadeIn(hall, hall.RaisedAtTick)))
        {
            DrawFootprint(
                centre,
                hall.ExtentWidth * 0.95f,
                hall.ExtentHeight * 0.95f,
                hall.Facing.Raw,
                TownHallColour with { A = 0.9f },
                Ink);
            DrawDoor(centre, hall.ExtentWidth * 0.95f, hall.ExtentHeight * 0.95f, hall.Facing.Raw, _world.DoorOf(hall), DoorColour);
        }
    }

    /// <summary>The wells (D427): a ring of stone with water at its heart.</summary>
    /// <remarks>
    /// ⛔ <b>Drawn in the same commit as the feature</b> — the library shipped built, tested and
    /// invisible, because this view knew about two lists. Through the footprint like every other
    /// building (D325), so a modder's wider well draws the day it is typed.
    /// </remarks>
    private void DrawWells()
    {
        SimWorld world = _world!;
        for (int i = 0; i < world.Wells.Count; i++)
        {
            Well well = world.Wells[i];
            Vector2 centre = ToScreen(well.Position);
            Condition worn = world.ConditionOf(well);
            // ⭐ The fountain on its square (D1116) — painted with the watercolour on (A436, `VillageMap.FountainPainted.cs`); the
            // stand-in's drawing otherwise.
            if (well.Border > 0)
            {
                if (!DrawPaintedFountain(well, centre, worn))
                {
                    DrawFountain(well, centre, worn);
                }

                continue;
            }

            Color paint = Weathered(WellColour, worn);
            // ⭐ Painted with the watercolour tick (A85, `building-roofs.md`); the rectangle otherwise, as it always was.
            if (!DrawPaintedBuilding(RoofOf(well.Kind), centre, well.ExtentWidth * 0.7f, well.ExtentHeight * 0.7f, well.Facing.Raw, paint, worn, null, i, RaisedFadeIn(well, well.RaisedAtTick), ground: well.Position.ToTile()))
            {
                DrawFootprint(
                    centre,
                    well.ExtentWidth * 0.7f,
                    well.ExtentHeight * 0.7f,
                    well.Facing.Raw,
                    paint with { A = 0.9f },
                    Ink,
                    worn == Condition.Ruin);
                DrawCircle(centre, Mathf.Max(2f, _pixelsPerTile * 0.2f), FisheryColour);
            }
        }
    }

    /// <summary>
    /// ⭐ The Shining Rock (W12) — painted with the watercolour on (A439, <see cref="DrawPaintedRock"/>); off, the stand-in: a grey
    /// stone, its footprint, with a bright fleck of the ore in it. It never wears, so it is drawn sound.
    /// </summary>
    private void DrawMonuments()
    {
        SimWorld world = _world!;
        for (int i = 0; i < world.Monuments.Count; i++)
        {
            Monument monument = world.Monuments[i];
            Vector2 centre = ToScreen(monument.Position);
            if (DrawPaintedRock(monument, centre))
            {
                continue;
            }

            DrawFootprint(centre, monument.ExtentWidth * 0.75f, monument.ExtentHeight * 0.75f, monument.Facing.Raw, StoneTone with { A = 0.95f }, Ink);
            DrawCircle(centre, Mathf.Max(2f, _pixelsPerTile * 0.14f), RockGlint);
        }
    }

    /// <summary>The Shining Rock's fleck of ore (W12) — a stand-in's colour, the art lane's to replace.</summary>
    internal static readonly Color RockGlint = new("#e8d27a");

    /// <summary>How wide a bridge's deck is drawn, in tiles — a lane, not a road.</summary>
    internal const float BridgeWidth = 0.7f;

    /// <summary>
    /// A straight line between two sim points as the turned quad <see cref="FootprintQuad"/> draws — its centre on
    /// screen, its length in tiles, and the facing that lays its own bottom on <paramref name="to"/> (D549). View
    /// arithmetic only: floats never reach the sim.
    /// </summary>
    private (Vector2 Centre, float LengthTiles, ushort Facing) LineAsAQuad(Point from, Point to)
    {
        Vector2 a = ToScreen(from);
        Vector2 b = ToScreen(to);
        Vector2 along = b - a;
        float length = along.Length() / Mathf.Max(1f, _pixelsPerTile);

        // `FootprintQuadAt` turns local +Y to (−sin θ, cos θ); that is the direction from `from` to `to`.
        float radians = along.LengthSquared() < 0.0001f ? 0f : Mathf.Atan2(-along.X, along.Y);
        float turns = radians / Mathf.Tau;
        ushort facing = unchecked((ushort)Mathf.RoundToInt((turns - Mathf.Floor(turns)) * 65536f));
        return ((a + b) / 2f, length, facing);
    }

    /// <summary>A bridge's quad from one end to the other — the ghost, the site and the deck all draw through this.</summary>
    private void DrawALine(Point from, Point to, float widthTiles, Color fill, Color edge, bool fallenIn = false)
    {
        (Vector2 centre, float length, ushort facing) = LineAsAQuad(from, to);
        DrawFootprint(centre, widthTiles, Mathf.Max(length, widthTiles), facing, fill, edge, fallenIn);
    }

    /// <summary>
    /// ⭐ The bridges (D546): a deck over the baked river — planks across for wood, a stone arch's grey for
    /// stone — from one bank to the other, drawn from the sim's own span so the picture is the crossing.
    /// </summary>
    private void DrawBridges()
    {
        SimWorld world = _world!;
        for (int i = 0; i < world.Bridges.Count; i++)
        {
            Bridge bridge = world.Bridges[i];
            bool stone = bridge.Kind == BuildingKind.StoneBridge;
            Condition worn = world.ConditionOf(bridge);

            // ⭐ Painted with the watercolour tick (A175, `painted-bridges.md`); the deck below otherwise, as it always was.
            if (DrawPaintedBridge(world, bridge, worn))
            {
                continue;
            }

            Color deck = Weathered(stone ? StoneBridgeColour : BridgeColour, worn);
            DrawALine(bridge.Near, bridge.Far, BridgeWidth, deck, Ink, bridge.Closed);

            // Planks across the deck, three a tile; a stone deck shows its joints a tile apart.
            // ⭐ A failing or fallen-in deck has lost planks (`building-condition.md §6`, D556): every other one is gone,
            // the same gaps every frame — nothing random, nothing moving.
            (Vector2 centre, float length, ushort facing) = LineAsAQuad(bridge.Near, bridge.Far);
            int across = Mathf.Max(1, Mathf.RoundToInt(length * (stone ? 1f : 3f)));
            bool losingPlanks = !stone && worn >= Condition.Failing;
            for (int k = 1; k < across; k++)
            {
                if (losingPlanks && k % 2 == 0)
                {
                    continue;
                }

                float at = k / (float)across;
                Vector2[] band = FootprintQuad(centre, BridgeWidth, length, facing, at, at);
                DrawLine(band[0], band[1], deck.Darkened(stone ? 0.25f : 0.4f), 1f);
            }
        }

        DrawBridgeWorks(world); // ⭐ A627: the new bridges going up (`painted-bridges.md §10`)
    }

    private void DrawStores()
    {
        SimWorld world = _world!;

        for (int i = 0; i < world.StoreBuildings.Count; i++)
        {
            StoreBuilding building = world.StoreBuildings[i];

            Vector2 centre = ToScreen(building.Position);
            float size = Mathf.Max(8f, _pixelsPerTile * 0.8f);
            // One table (D596): the card's picture and the map asked two copies of it, and the barn was missing from one.
            Color colour = ColourOf(building.Kind);

            // ⛔⛔ THE LONGHOUSE DREW AS ONE SQUARE, AND THIS IS WHERE (D321, Joe: *"that's what a
            // built longhouse looks like. 1 square."*). A `Rect2` through `DrawRect` can neither
            // rotate nor stretch, so a three-tile storehouse and a one-tile granary drew
            // identically — while the GHOST of the same building drew correctly at 3×1, because
            // the ghost path already went through `DrawFootprint`.
            // ⚠️ THE DATA WAS RIGHT THE WHOLE TIME — the inspector read "24 of 7,500 used", three
            // warehouses' worth — so the extent reached the building and only the drawing never
            // learned it. *A feature can be correct in the sim and absent from the game.*
            Condition worn = world.ConditionOf(building);
            // ⭐ A511: a re-roofed store in its new roof's own colour (`materials-art.md §2.5`).
            colour = Weathered(RoofedColour(world, colour, StoreLookOf(building.Kind, world.BuildingKindOf(building)), building.Position.ToTile(), world.BuildingKindOf(building)), worn);
            // ⭐ Painted with the watercolour tick (A85, `building-roofs.md`); the rectangle otherwise, as it always was.
            // ⭐ With its yard (A86, `building-yards.md`): its stock read from its own store, in levels.
            RoofLook? storeLook = StoreLookOf(building.Kind, world.BuildingKindOf(building)) is RoofLook plainStore
                ? RoofedAs(world, plainStore, building.Position.ToTile(), world.BuildingKindOf(building)) // 7H: re-roofed
                : null;
            YardState storeYard = PaintsBuildings && storeLook is RoofLook sl ? YardStateOf(building, sl.Yard) : default;
            if (PaintsBuildings && YardHoldsItsGoods(building.Kind))
            {
                // ⭐ A442: its goods as themselves in its yard, laid again only when a size moves (`VillageMap.StoreGoods.cs`).
                storeYard = storeYard with { Piles = PileSizesOf(building.Store, world.GoodsCatalog.Count) ?? string.Empty };
            }
            // ⭐ A stockpile's goods are piles on its yard (A159, `stock-piles.md §6`), laid again only when a size moves.
            bool piled = PaintsBuildings && building.Kind == StoreKind.Pile;
            if (piled)
            {
                storeYard = storeYard with { Piles = PileSizesOf(building.Store, world.GoodsCatalog.Count) };
            }
            if (!DrawPaintedBuilding(storeLook, centre, building.ExtentWidth * 0.8f, building.ExtentHeight * 0.8f, building.Facing.Raw, colour, worn, world.DoorOf(building), LaidOutBy(building, building.Id, building.RaisedAtTick, building.Position.ToTile()), RaisedFadeIn(building, building.RaisedAtTick), yard: storeYard, ground: building.Position.ToTile()))
            {
                DrawFootprint(
                    centre,
                    building.ExtentWidth * 0.8f,
                    building.ExtentHeight * 0.8f,
                    building.Facing.Raw,
                    colour with { A = 0.85f },
                    Ink,
                    worn == Condition.Ruin);
                DrawDoor(centre, building.ExtentWidth * 0.8f, building.ExtentHeight * 0.8f, building.Facing.Raw, world.DoorOf(building), DoorColour);
            }

            // Its bars, then, only for every other store (Joe: *"the bars stay on other buildings for now"*).
            if (ShowsItsStock(building) && !piled && !(PaintsBuildings && PaintsItsGoods(building.Kind)))
            {
                foreach ((Goods goods, Vector2[] crate) in CratesIn(building, ShelfOf(world, building)))
                {
                    DrawColoredPolygon(crate, GoodsPalette.ColourOf(goods));
                    for (int c = 0; c < 4; c++)
                    {
                        DrawLine(crate[c], crate[(c + 1) % 4], HeapEdge, 1f);
                    }
                }
            }

            // ⭐ A FULL STORE SAYS SO ON THE MAP (Joe, D140). D134 is the reason it has to:
            // a village can sit at "Logs 15" with 1,968 stranded outside a warehouse that filled
            // in year five, and every symptom of that reads as a shortage. The Overview line
            // says it in words now; this is the same fact where the player is actually
            // looking, on the building that is causing it.
            //
            // A ring rather than a badge, because it has to read at any zoom — the tile is
            // eight pixels across when the valley is fitted to the window.
            if (ShowsFullMarker(building) && building.Store.IsFull)
            {
                float halo = size * 0.85f;
                DrawArc(
                    centre,
                    halo,
                    0f,
                    Mathf.Tau,
                    24,
                    AtNight(FullStoreColour),
                    width: Mathf.Max(2f, _pixelsPerTile * 0.12f));
            }
        }
    }

    /// <summary>Closer than this and a store shows its crates; further out it is the footprint alone.</summary>
    private const float StockDetailFrom = 8f;

    /// <summary>How many crates stand side by side in a store before a second row starts.</summary>
    private const int CratesPerRow = 5;

    /// <summary>Narrower than this a crate is not drawn — the footprint alone says more than a smear.</summary>
    private const float NarrowestCrate = 2f;

    /// <summary>
    /// ⭐ Whether a store draws its goods — <b>every store, not only the market</b> (D419, Joe:
    /// *"granaries, stockpiles, and warehouses should have the same 'market stock' visibility — all
    /// storage buildings should"*). One predicate, so the probe asks the rule the draw obeys.
    /// </summary>
    private bool ShowsItsStock(StoreBuilding store) => store.Store.Capacity > 0 && _pixelsPerTile >= StockDetailFrom;

    /// <summary>
    /// What a store holds, good by good, against the number its crate is measured by (D417, D419).
    /// </summary>
    /// <remarks>
    /// <para>
    /// ⭐ <b>Every good the catalogue lets this kind of store hold gets a slot, whether or not any is
    /// there</b> — <c>GoodsCatalog.StoredBy(goods, store.Kind)</c> — so a good added to the catalogue
    /// appears on the shelf with no edit here (Joe: *"eventually there will be a greater variety of
    /// items in there"*). Catalogue order, so a crate never jumps sideways because the one beside it
    /// ran out.
    /// </para>
    /// <para>
    /// ⚠️ <b>Two measures, because the two kinds of building answer different questions.</b> A
    /// market's counter is kept to a number per good (<c>MarketStockLimit</c>), so its crate reads
    /// <i>how near the marketer's number</i>. Storage has no number per good — one capacity shared by
    /// everything in it — so a granary's or a warehouse's crate reads <i>this good's share of the
    /// building</i>: a granary full of forage is one tall crate, logs a twentieth of a warehouse a
    /// sliver.
    /// </para>
    /// </remarks>
    private static List<(Goods Goods, int Held, int Measure)> ShelfOf(SimWorld world, StoreBuilding store)
    {
        var shelf = new List<(Goods, int, int)>();
        for (int id = 0; id < world.GoodsCatalog.Count; id++)
        {
            var goods = (Goods)id;

            // ⭐ The post holds whatever is carried to it or a boat leaves — no good's `stored_by` names it (D594) — so its
            // shelf is what it holds, in catalogue order (D596).
            // ⭐ And the founders' cart carries their remedy chest (W6, D990) — no good's `stored_by` names the cart for it, so it
            // draws what it holds as well as its own goods: a crate in the remedy's plum.
            bool shelved = store.Kind == StoreKind.TradingPost
                ? store.Store[goods] > 0
                : world.GoodsCatalog.StoredBy(goods, store.Kind) || (store.Kind == StoreKind.Cart && store.Store[goods] > 0);
            if (shelved)
            {
                int measure = store.Kind == StoreKind.Market
                    ? world.MarketStockLimit(store, goods)
                    : store.Store.Capacity;
                shelf.Add((goods, store.Store[goods], measure));
            }
        }

        return shelf;
    }

    /// <summary>
    /// ⭐ The crates in a store — <b>the one place a crate's corners are decided</b>, shared by the
    /// draw and the probe (D417 on the market; every store since D419).
    /// </summary>
    /// <remarks>
    /// <para>
    /// A crate per good the store holds, in the good's own colour (<see cref="GoodsPalette"/>, the
    /// chip in the overview and the heap in the valley), standing on the floor and <b>as tall as its
    /// measure is full</b> (<see cref="ShelfOf"/>). An empty good draws nothing and keeps its slot.
    /// Five a row; a crate narrower than <see cref="NarrowestCrate"/> is not drawn — the stockpile and
    /// the cart are small and hold many goods, and show their crates as the player zooms in.
    /// </para>
    /// <para>
    /// ⚠️ <b>Inside the footprint and turned with it</b>, like <see cref="FootprintQuadAt"/> — so a
    /// crate cannot be mistaken for a heap, which lies OUTSIDE a building at its door (D371).
    /// </para>
    /// <para>
    /// ⭐ <b>AND UPRIGHT ON SCREEN (D422, Joe's D421 note: crates lay on their side in a store sited
    /// at a quarter turn, D412).</b> The floor is the footprint edge lowest on screen: the facing is
    /// snapped to the nearest quarter and what is left (never more than an eighth) turns the crates,
    /// with the width and height swapped when the quarter is odd — the same rectangle, described from
    /// the side that faces down. ⏳ When the camera turns (a design thread), its turn joins the facing
    /// here.
    /// </para>
    /// <para>
    /// ✅ <b>Painted with the watercolour on (A442, Joe's S1)</b> — his D419 wish, *"when we get to visuals, i would like
    /// this to manifest as visual goods being added to / removed from each building"*: a painted store shows its goods as
    /// themselves in its yard (<c>VillageMap.StoreGoods.cs</c>) and these bars draw only with the watercolour off.
    /// </para>
    /// </remarks>
    private List<(Goods Goods, Vector2[] Quad)> CratesIn(
        StoreBuilding store, IReadOnlyList<(Goods Goods, int Held, int Measure)> shelf) =>
        CratesAt(ToScreen(store.Position), store.ExtentWidth, store.ExtentHeight, store.Facing.Raw, shelf);

    /// <summary>A quarter turn in a facing's units (a full turn is 65,536).</summary>
    private const int QuarterTurn = 16384;

    /// <summary>The crates of a footprint anywhere, at any facing — the probe poses a turned store with it.</summary>
    private List<(Goods Goods, Vector2[] Quad)> CratesAt(
        Vector2 centre,
        float extentWidth,
        float extentHeight,
        ushort facing,
        IReadOnlyList<(Goods Goods, int Held, int Measure)> shelf)
    {
        var crates = new List<(Goods, Vector2[])>();
        if (shelf.Count == 0)
        {
            return crates;
        }

        // Snapped to the nearest quarter; the rest, within an eighth either way, turns the crates.
        int quarters = (facing + (QuarterTurn / 2)) / QuarterTurn;
        int rest = facing - (quarters * QuarterTurn);
        bool sideways = (quarters & 1) == 1;

        // The footprint's drawn size (0.8 of the extent, as `DrawStores` draws it), in pixels —
        // seen from the side that faces down the screen.
        float width = (sideways ? extentHeight : extentWidth) * 0.8f * _pixelsPerTile;
        float height = (sideways ? extentWidth : extentHeight) * 0.8f * _pixelsPerTile;
        float radians = rest * Mathf.Tau / 65536f;
        float cos = Mathf.Cos(radians);
        float sin = Mathf.Sin(radians);

        Vector2 Corner(float x, float y) =>
            centre + new Vector2((x * cos) - (y * sin), (x * sin) + (y * cos));

        int perRow = Mathf.Min(shelf.Count, CratesPerRow);
        int rows = (shelf.Count + CratesPerRow - 1) / CratesPerRow;

        // A margin inside the building's edge, then slots across and bands down; each crate is a
        // share of its slot so neighbours never touch.
        float left = -width * 0.4f;
        float slot = width * 0.8f / perRow;
        float top = -height * 0.35f;
        float band = height * 0.75f / rows;
        if (slot * 0.7f < NarrowestCrate)
        {
            return crates;
        }

        for (int i = 0; i < shelf.Count; i++)
        {
            (Goods goods, int held, int measure) = shelf[i];
            if (held <= 0)
            {
                continue;
            }

            float full = Mathf.Clamp(held / (float)Mathf.Max(1, measure), 0f, 1f);
            float tall = band * 0.85f * Mathf.Max(0.15f, full);

            int row = i / CratesPerRow;
            int column = i % CratesPerRow;
            float x0 = left + (slot * column) + (slot * 0.15f);
            float x1 = x0 + (slot * 0.7f);
            float floor = top + (band * (row + 1));

            crates.Add((goods, new[]
            {
                Corner(x0, floor - tall),
                Corner(x1, floor - tall),
                Corner(x1, floor),
                Corner(x0, floor),
            }));
        }

        return crates;
    }

    /// <summary>
    /// ⭐ Every store shows its stock — for the width probe (D417, D419).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Posed:</b> <see cref="CratesIn"/> is handed a shelf of three goods — one at its measure, one
    /// at a tenth, one empty — on the first store's footprint, and must stand two crates, the full one
    /// taller, every corner inside. <b>Read:</b> every store in the village is asked the rule the draw
    /// obeys (<see cref="ShowsItsStock"/>) at a working zoom, and every good a store holds must draw a
    /// crate — so a store the rule forgets, or a shelf that drops a good, is red.
    /// </para>
    /// <para>Nothing in the sim is touched; the zoom is put back.</para>
    /// </remarks>
    public string EveryStoreShowsItsStock()
    {
        SimWorld world = _world!;
        if (world.StoreBuildings.Count == 0)
        {
            return "[widths] store stock: ⛔ no store in the village to pose a shelf on";
        }

        StoreBuilding posedOn = world.StoreBuildings[0];
        float zoomWas = _pixelsPerTile;
        _pixelsPerTile = MaxPixelsPerTile;
        try
        {
            var posed = new List<(Goods, int, int)>
            {
                (Goods.Produce, 400, 400),
                (Goods.Fish, 40, 400),
                (Goods.Firewood, 0, 400),
            };

            List<(Goods Goods, Vector2[] Quad)> crates = CratesIn(posedOn, posed);
            Vector2[] footprint = FootprintQuad(
                ToScreen(posedOn.Position),
                posedOn.ExtentWidth * 0.8f,
                posedOn.ExtentHeight * 0.8f,
                posedOn.Facing.Raw);

            int outside = 0;
            foreach ((Goods _, Vector2[] quad) in crates)
            {
                foreach (Vector2 corner in quad)
                {
                    if (!Geometry2D.IsPointInPolygon(corner, footprint))
                    {
                        outside++;
                    }
                }
            }

            float Tall(Vector2[] quad) => quad[0].DistanceTo(quad[3]);

            if (crates.Count != 2)
            {
                return $"[widths] store stock: ⛔ a shelf of two stocked goods and one empty draws {crates.Count} crates";
            }

            if (Tall(crates[0].Quad) <= Tall(crates[1].Quad) * 2f)
            {
                return $"[widths] store stock: ⛔ a full good draws {Tall(crates[0].Quad):F1}px against "
                    + $"{Tall(crates[1].Quad):F1}px at a tenth — the shelf cannot say which is full";
            }

            if (outside > 0)
            {
                return $"[widths] store stock: ⛔ {outside} crate corners lie outside the building — stock reads as a heap";
            }

            // ⭐ TURNED, THE CRATES STILL STAND UP (D422): the same shelf on this footprint at a quarter,
            // three quarters, and a quarter and a bit — every crate's floor-to-lid within an eighth of
            // straight up the screen, and every corner inside the turned footprint. ⚠️ On a LONGHOUSE's
            // 3×1, not the posed store's own extent: the probe's store is the square cart, where a
            // missing width/height swap cannot show (that red check first scored zero).
            const float longWidth = 3f;
            const float longHeight = 1f;
            int lying = 0;
            int outsideTurned = 0;
            foreach (int turn in new[] { QuarterTurn, 3 * QuarterTurn, QuarterTurn + 4000 })
            {
                ushort facing = (ushort)(posedOn.Facing.Raw + turn);
                Vector2 at = ToScreen(posedOn.Position);
                Vector2[] turnedFootprint = FootprintQuad(at, longWidth * 0.8f, longHeight * 0.8f, facing);
                foreach ((Goods _, Vector2[] quad) in CratesAt(at, longWidth, longHeight, facing, posed))
                {
                    Vector2 up = quad[0] - quad[3];
                    if (up.Y >= 0f || Mathf.Abs(up.X) > -up.Y)
                    {
                        lying++;
                    }

                    foreach (Vector2 corner in quad)
                    {
                        if (!Geometry2D.IsPointInPolygon(corner, turnedFootprint))
                        {
                            outsideTurned++;
                        }
                    }
                }
            }

            if (lying > 0 || outsideTurned > 0)
            {
                return $"[widths] store stock: ⛔ turned a quarter, {lying} crates lie on their side and {outsideTurned} corners fall outside the building";
            }

            // Every store, read: the rule the draw obeys, and a crate for every good it holds.
            var kinds = new SortedSet<string>();
            int held = 0;
            int drawn = 0;
            for (int i = 0; i < world.StoreBuildings.Count; i++)
            {
                StoreBuilding store = world.StoreBuildings[i];
                if (!ShowsItsStock(store))
                {
                    return $"[widths] store stock: ⛔ {store.Name} ({store.Kind}) does not draw its stock at {_pixelsPerTile:F0}px a tile";
                }

                kinds.Add(store.Kind.ToString());
                List<(Goods Goods, int Held, int Measure)> shelf = ShelfOf(world, store);
                // Held counted from the store itself, never from the shelf — a shelf that drops a good
                // would otherwise agree with its own crates (the first draft's red check scored zero).
                for (int id = 0; id < world.GoodsCatalog.Count; id++)
                {
                    if (store.Store[(Goods)id] > 0)
                    {
                        held++;
                    }
                }

                drawn += CratesIn(store, shelf).Count;
            }

            // And what each kind's shelf will hold, from the catalogue, since the probe's village may not
            // have built one of each: a new good shows up here before it shows up on the map.
            var slots = new List<string>();
            foreach (StoreKind kind in System.Enum.GetValues<StoreKind>())
            {
                int count = 0;
                for (int id = 0; id < world.GoodsCatalog.Count; id++)
                {
                    if (world.GoodsCatalog.StoredBy((Goods)id, kind))
                    {
                        count++;
                    }
                }

                if (count > 0)
                {
                    slots.Add($"{kind} {count}");
                }
            }

            return held == drawn && held > 0
                ? $"[widths] store stock: ✅ posed, a full good stands {Tall(crates[0].Quad):F1}px, a tenth "
                    + $"{Tall(crates[1].Quad):F1}px, an empty one draws nothing, all inside, upright at every quarter; every store draws its "
                    + $"stock ({string.Join(", ", kinds)}): {drawn} crates for {held} goods held; slots {string.Join(", ", slots)}"
                : $"[widths] store stock: ⛔ the village's stores hold {held} goods and draw {drawn} crates";
        }
        finally
        {
            _pixelsPerTile = zoomWas;
        }
    }

    /// <summary>
    /// Whether this building's full-marker is switched on — globally, and for itself.
    /// </summary>
    /// <remarks>
    /// <b>⚠️ VIEW STATE, DELIBERATELY, AND IT MUST STAY THAT WAY.</b> Joe asked for the marker
    /// to be dismissable *"by building or globally"*, which is a per-building fact and therefore
    /// looks like it belongs on <see cref="StoreBuilding"/>. It does not: the sim is hashed and
    /// replayed from a seed (D2), so putting a display preference in it would make two players
    /// who merely disagree about what to look at diverge into different worlds. A marker nobody
    /// can see must not change what anybody does.
    /// </remarks>
    private bool ShowsFullMarker(StoreBuilding building) =>
        _showFullMarkers && !_fullMarkerMuted.Contains(building.Id);

    private bool _showFullMarkers = true;
    private readonly HashSet<int> _fullMarkerMuted = new();

    /// <summary>Switch every full-store marker on or off at once.</summary>
    public void ShowFullMarkers(bool shown)
    {
        _showFullMarkers = shown;
        QueueRedraw();
    }

    /// <summary>Switch one building's marker on or off, and report where it landed.</summary>
    public bool ToggleFullMarker(int buildingId)
    {
        bool nowShown = _fullMarkerMuted.Remove(buildingId);
        if (!nowShown)
        {
            _fullMarkerMuted.Add(buildingId);
        }

        QueueRedraw();
        return nowShown;
    }

    /// <summary>Whether one building's marker is switched on, ignoring the global switch.</summary>
    public bool FullMarkerShownFor(int buildingId) => !_fullMarkerMuted.Contains(buildingId);

    private void DrawValley()
    {
        SimConfig config = _world!.Config;

        // Half a tile out on each side, so the edge sits at the outside of the last
        // tile rather than through the middle of it.
        Vector2 topLeft = ToScreen(new Vector2(config.MapMinX - 0.5f, config.MapMinY - 0.5f));
        Vector2 bottomRight = ToScreen(new Vector2(config.MapMaxX + 0.5f, config.MapMaxY + 0.5f));
        var valley = new Rect2(topLeft, bottomRight - topLeft);

        if (!_watercolour)
        {
            DrawRect(valley, Ground);
        }

        // Clipped to what is actually on screen: at full zoom-in a loop over 120
        // columns is mostly wasted, and at full zoom-out it is 120 lines a pixel apart.
        Vector2 first = ToTile(Vector2.Zero);
        Vector2 last = ToTile(Size);

        int minX = Mathf.Max(config.MapMinX, Mathf.FloorToInt(first.X));
        int maxX = Mathf.Min(config.MapMaxX + 1, Mathf.CeilToInt(last.X));
        int minY = Mathf.Max(config.MapMinY, Mathf.FloorToInt(first.Y));
        int maxY = Mathf.Min(config.MapMaxY + 1, Mathf.CeilToInt(last.Y));

        // THE GENERATED TERRAIN (D18). Drawn under everything else, because it is the
        // ground the rest of the village stands on — and because without it a
        // generated valley is invisible, which makes "is this seed worth playing?"
        // a question nobody can answer by looking.
        // ⭐ Or, with the tick on, the same ground through the terrain shader, on the layer behind the map (A25).
        if (_watercolour)
        {
            PaintTheWatercolour(valley);
        }
        else
        {
            DrawTheBakedValley(valley);
        }

        // ⭐ The hills, shaded (D735, `heights.md §6`): over the ground, under everything that stands or is worn on it.
        // With the valley in watercolour the shader draws them instead, with a drawn edge (A66, `hill-edges.md`): this
        // wash is the flat map's.
        if (!_watercolour)
        {
            DrawTheRelief(valley);
        }

        // ⭐ The trails go straight onto the ground, under every field, tree and wash — they ARE
        // ground, worn through (D358).
        long started = System.Diagnostics.Stopwatch.GetTimestamp();
        DrawTrails();

        // ⭐ And the roads over them (W9) — stone laid on the worn ground, and the stakes still waiting for it.
        DrawPaving();
        _trailsNow = Since(started);

        // ⚠️ The field is cached by the zone trace, so the trace runs before the field draws (D352).
        started = System.Diagnostics.Stopwatch.GetTimestamp();
        TraceTheZonesIfTheyMoved(_world!.Zones);
        _zonesNow = Since(started);

        started = System.Diagnostics.Stopwatch.GetTimestamp();
        DrawWorkedGround(minX, maxX, minY, maxY);
        _fieldsNow = Since(started);

        started = System.Diagnostics.Stopwatch.GetTimestamp();
        DrawTheTrees(minX, maxX, minY, maxY);
        _treesNow = Since(started);

        // Under the zone washes, because wear is a property of the ground while the zones are
        // instructions about it.
        started = System.Diagnostics.Stopwatch.GetTimestamp();
        DrawWear(minX, maxX, minY, maxY);
        DrawResidentialLand();
        DrawTheFruitTrees(minX, maxX, minY, maxY);
        _zonesNow += Since(started);

        DrawRect(valley, AtNight(ValleyEdge), filled: false, width: 2f);

        // ⭐⭐ THE GRID LINES ARE THE LITERAL GRAPH PAPER, AND THEY HAD NO SWITCH (D332). Joe,
        // playing the free-placement build: *"if the game is gridless, then why is everything still
        // in a grid?"* **Two of the three things he was looking at are drawing, not simulation** —
        // the sim being tile-indexed is his own settled call (`gridless.md §10.2`), and nothing had
        // ever revisited whether the tiles should be *visible*.
        // ⛔ OFF BY DEFAULT NOW (D340, Joe: *"the default setting for showing the grid should
        // be off. it is presently on."*). D332 shipped them on, arguing they are useful while
        // aiming — **and that argument was already stale when it was written**, because D330
        // had made placement continuous a commit earlier. *A grid is a readout of a constraint
        // that no longer exists; it is a ruler you can pick up, not the shape of the world.*
        // Only worth drawing at all while tiles are big enough to read.
        if (!_showGrid || _pixelsPerTile < 6f)
        {
            return;
        }

        for (int x = minX; x <= maxX; x++)
        {
            DrawLine(
                ToScreen(new Vector2(x - 0.5f, minY - 0.5f)),
                ToScreen(new Vector2(x - 0.5f, maxY - 0.5f)),
                GridLine,
                1f);
        }

        for (int y = minY; y <= maxY; y++)
        {
            DrawLine(
                ToScreen(new Vector2(minX - 0.5f, y - 0.5f)),
                ToScreen(new Vector2(maxX - 0.5f, y - 0.5f)),
                GridLine,
                1f);
        }
    }

    /// <summary>
    /// Where the player has said the village may live (D42).
    /// </summary>
    /// <remarks>
    /// <para>
    /// Drawn always, not only while painting. A residential zone is a standing decision
    /// — it is the answer to "why did that house go there?" and to "why has nobody
    /// moved out in twenty years?" — so it has to be visible when you are not thinking
    /// about it, which is exactly when those questions occur to you.
    /// </para>
    /// <para>
    /// Faint, though. It is ground the village <em>may</em> use, not something built,
    /// and it should never compete with the people standing on it.
    /// </para>
    /// </remarks>
    /// <summary>
    /// ⭐⭐ Re-trace the painted borders, but only when the paint has actually moved (D332).
    /// </summary>
    /// <remarks>
    /// <para>
    /// ⚠️ <b>This walks the WHOLE map, not the visible window</b>, and that is deliberate: a region
    /// half off screen has a border that runs off the edge, and tracing only what is visible would
    /// draw a fence across the middle of it where the viewport happens to end. **The cost is paid
    /// once per brush stroke rather than once per frame**, which is the trade the counter buys.
    /// </para>
    /// <para>
    /// ⭐ Cheaper than what it sits beside: the visible window was walked **six times a
    /// frame** by the terrain, soil (gone since D470), zone and woods passes with no caching at all.
    /// </para>
    /// </remarks>
    private void TraceTheZonesIfTheyMoved(ZoneMap zones)
    {
        // ⚠️ Keyed on the ground as well as the paint since D345, because the harvest fill
        // is split into "work here now" and "waiting" at trace time — and that split moves
        // when a tree is felled. A felling re-traces everything; felling is rare and the trace is
        // milliseconds.
        // ⚠️ And on the buildings since D350, because a site's own clearing mark is left undrawn
        // (see `underASite` below) and a site can arrive on, or leave, ground the paint counter
        // never saw change.
        // ⚠️ And on the walls and the standing since D599 (as it settles, D1313: a family pricing plots stands a trial house on each): a pasture's fence goes up at its finishing and comes down at a
        // take-down — neither moves the paint counter at the moment the fence changes.
        bool paintSame = _outlinesTracedAt == zones.Edits
            && _outlinesTracedAtBuildings == _world!.BuildingGeneration
            && _outlinesTracedAtWalls == zones.WallGeneration
            && _outlinesTracedAtStanding == _world.SettledStandingGeneration
            && _outlinesTracedAtDry == DryState
            && ReferenceEquals(_outlinesTracedOffTheBank, TheBankLinesArePulledBy); // ⭐ A559: the bank arrived, or the watercolour switched
        bool groundSame = _outlinesTracedAtTerrain == _world!.TerrainGeneration;
        if (paintSame && groundSame)
        {
            return;
        }

        // ⭐⭐ ONLY THE GROUND MOVED: ONLY WHAT THE GROUND DECIDES IS DONE AGAIN (D1192). D345's *"felling is rare"* is not true of
        // a village of 140: every felling, sowing, ripening and dig moves `TerrainGeneration`, about once every four ticks at
        // 20× on Joe's Year 65 Willowdale, and each re-traced every zone — the whole map's quarter-tiles, every border — 23 ms
        // in the Debug build he plays, 65 of 77 re-traces. The ground decides four things here and nothing else: the harvest
        // wash's split into work and waiting (the spent marks), a site's palisade (the seam it will claim), and the farms'
        // stages and the faces' floors. Those are re-made and put back where they were in their lists; the rest stands.
        if (paintSame && _groundTraceReady && ReferenceEquals(_groundTraceOf, _world))
        {
            RetraceTheGround(zones);
            return;
        }

        FindTheSpentMarksIfTheyMoved(zones);

        _outlinesTracedAt = zones.Edits;
        _outlinesTracedAtTerrain = _world!.TerrainGeneration;
        _outlinesTracedAtBuildings = _world.BuildingGeneration;
        _outlinesTracedAtWalls = zones.WallGeneration;
        _outlinesTracedAtStanding = _world.SettledStandingGeneration;
        _outlinesTracedAtDry = DryState;
        _outlinesTracedOffTheBank = TheBankLinesArePulledBy;
        // ⭐ A387: the fields' looks begin again — the old dry edges kept, to fade out (`VillageMap.FieldFade.cs`).
        var witheredWas = new List<Vector2[]>(_witheredEdges);
        var blightedWas = new List<Vector2[]>(_blightedEdges);
        BeginTheFieldsLooks();
        _zoneOutlines.Clear();
        _householdFences.Clear();
        _householdFenceLoops.Clear();
        _pastureFenceLoops.Clear();
        _pastureRails.Clear();
        var plotsWere = new Dictionary<int, List<GridPos>>(_plotTilesByOwner);
        _plotTilesByOwner.Clear();
        _fenceRuns = null;
        _wattleStrips = null;
        _zoneFills.Clear();
        _fieldFills.Clear();
        _fieldEdges.Clear();
        _fieldHeadlands.Clear();
        _dryFills.Clear();
        _witheredEdges.Clear();
        _blightedEdges.Clear();
        _palisadePosts.Clear();
        _palisadeLoops.Clear();
        _palisadeStrips.Clear();

        var residential = new HashSet<Vector2I>();
        var harvest = new HashSet<Vector2I>();
        var destroy = new HashSet<Vector2I>();
        var byOwner = new Dictionary<int, HashSet<Vector2I>>();
        var owners = new List<int>();

        // ⭐ THE FENCE IS WHAT WAS BUILT (D388, `organic-housing.md §3.5`): the tiles the
        // household's fence encloses, whole — straight timber along tile edges, not the brush's
        // curve, and not moved by the brush afterwards (D386 drew it as owner ∩ paint, and Joe
        // called it *"too malleable"*). Per household, as work ground is per building; collected
        // in a list, never drawn from the dictionary. Cached on `ZoneMap.Edits`, which the plot
        // layer bumps when a fence goes up or comes down.
        var plotsByOwner = new Dictionary<int, HashSet<GridPos>>();
        var plotOwners = new List<int>();

        SimConfig config = _world!.Config;

        // ⛔⛔ A SITE'S OWN CLEARING MARK IS NOT DRAWN AS A MARK (D350). D100 paints the tile
        // under a newly marked building for harvest so the laborers clear it, and the tracer turned
        // that lone tile into a circle (D334 rounds one-tile runs) drawn at the TILE — while the
        // building stands at its free-placed POINT (D330). Joe: *"the 'clearing' circle for the
        // gatherers hut is not aligned with the building location and looks like an error or
        // mistake."* The mark is real and the laborers still read it; the picture of it is the
        // site itself, drawn orange while its ground is busy (`DrawWorkplaces`). Collected once
        // here rather than asked per cell: `SiteAt` walks every workplace doing `Footprint.Covers`.
        var underASite = new HashSet<GridPos>();
        for (int i = 0; i < _world.Workplaces.Count; i++)
        {
            if (_world.Workplaces[i].Construction is { IsFinished: false })
            {
                foreach (GridPos covered in _world.Workplaces[i].Footprint.CoveredTiles())
                {
                    underASite.Add(covered);
                }
            }
        }

        // ⭐⭐ TRACED FROM THE SUB-TILES (D336), so the border is the shape the player drew rather
        // than the shape the tile summary rounded it to. **The outline and the wash come from one
        // set of quarter-tiles**, which is what stops them disagreeing at the edge.
        // ⚠️ Sixteen times the cells, and it is affordable for exactly one reason: it runs on a
        // brush stroke, never on a frame. *`ZoneMap.Edits` is what buys that.*
        // ⭐ The layers taken once and the index counted along the row, and a plot — whole tiles — asked once a tile (D1313).
        IReadOnlyList<bool> homes = zones.ResidentialSub, marked = zones.HarvestSub, doomed = zones.DestroySub;
        IReadOnlyList<int> worked = zones.WorkGroundSub;
        int firstX = config.MapMinX * SubTile.PerTile, firstY = config.MapMinY * SubTile.PerTile;
        int subTall = homes.Count / zones.SubWidth;
        for (int row = 0; row < subTall; row++)
        {
            for (int column = 0; column < zones.SubWidth; column++)
            {
                int index = (row * zones.SubWidth) + column;
                int x = firstX + column, y = firstY + row;
                var at = new Vector2I(x, y);

                if (homes[index])
                {
                    residential.Add(at);
                }

                GridPos tile = new SubTile(x, y).Tile;
                int plot = row % SubTile.PerTile == 0 && column % SubTile.PerTile == 0 ? zones.PlotOwner(tile) : 0;
                if (plot != 0)
                {
                    if (!plotsByOwner.TryGetValue(plot, out HashSet<GridPos>? fenced))
                    {
                        fenced = new HashSet<GridPos>();
                        plotsByOwner[plot] = fenced;
                        plotOwners.Add(plot);
                    }

                    fenced.Add(tile);
                }

                if (marked[index] && !underASite.Contains(tile))
                {
                    harvest.Add(at);
                }

                if (doomed[index])
                {
                    destroy.Add(at);
                }

                int owner = worked[index];
                if (owner == 0)
                {
                    continue;
                }

                if (!byOwner.TryGetValue(owner, out HashSet<Vector2I>? theirs))
                {
                    theirs = new HashSet<Vector2I>();
                    byOwner[owner] = theirs;

                    // ⚠️ The owners are collected in a LIST as they are met, and the drawing walks
                    // that — never the dictionary. *Hash-table order is not a thing to draw from.*
                    owners.Add(owner);
                }

                theirs.Add(at);
            }
        }

        Keep(residential, Layer.Residential, ResidentialEdge, owner: 0, waiting: false);

        // The fences: no wash of its own — the wash is the neighbourhood's. Drawn with the
        // residential layer, hidden with it; faint while the house is still a site, because the
        // fence is on the recipe and not yet up.
        //
        // ⭐⭐ DRAWN FROM THE WALLS, NOT TRACED ROUND THE PLOT (D404, `fences-as-walls.md §3.4`). A
        // fence is a wall the villagers route round now, so the line on the screen IS the rule:
        // every edge of this household's ground that has a wall on it, and nothing else — which
        // leaves **the gate as a gap** in the outline and the house's own sides open (they are never
        // walled, §3.1). The trace drew a closed loop round both, a fence the player could see and
        // the villagers could not feel, which is the invisible-rule failure §1.1 forbids.
        for (int i = 0; i < plotOwners.Count; i++)
        {
            Household? owner = _world.FindHousehold(plotOwners[i]);
            bool standing = owner?.HasHome == true;

            // ⭐ A manor's yard is walled in low dry stone (`house-tiers.md §6`, D722) — grey where a fence is brown. The
            // outlines are re-traced when anything standing changes, and a rebuild's finish is such a change.
            Color fence = owner?.HomeKind == BuildingKind.Manor ? StoneWallEdge : FenceEdge;
            Color edge = standing ? fence : fence with { A = 0.35f };
            HashSet<GridPos> ground = plotsByOwner[plotOwners[i]];

            // ⭐ A86: the plot's tiles, in order, for its yard (`building-yards.md §4.1`) — a list, never the set's order.
            var plotTiles = ground.OrderBy(g => g.Y).ThenBy(g => g.X).ToList();
            _plotTilesByOwner[plotOwners[i]] = plotTiles;
            BuildingKindTier tier = TierOf(owner?.HomeKind ?? BuildingKind.Home);
            foreach (GridPos tile in plotTiles)
            {
                byte walls = zones.WallsOn(tile);
                if (walls == 0)
                {
                    continue;
                }

                AddFenceSide(tile, 0, -1, 1, ground, walls, edge, tier, standing);
                AddFenceSide(tile, 1, 0, 2, ground, walls, edge, tier, standing);
                AddFenceSide(tile, 0, 1, 4, ground, walls, edge, tier, standing);
                AddFenceSide(tile, -1, 0, 8, ground, walls, edge, tier, standing);
            }
        }

        TakeThePlots(plotsWere);

        // ⭐ THE PASTURES' FENCES (D599, `livestock.md §0.2`) — faint while the site is being built, as a yard's fence is
        // while its house is a site. With the work-ground layer: a barn's ground is work ground.
        //
        // ⭐⭐ ROUND, NOT STAIR-STEPPED (D610). Joe: *"barns that have round fences should be round, not stairstep."* The
        // fence was one straight segment per wall, so a pasture painted with the round brush stood behind a staircase. It
        // is now the fenced tiles traced and rounded as a yard's outline is, **with the gate cut out of it** — the same
        // walls, the same tiles and the same one way in, drawn as a curve that stays within a third of a tile of where a
        // beast or a walker is actually stopped (the probe measures it). The walls themselves are the sim's and unmoved.
        for (int i = 0; i < _world.Workplaces.Count; i++)
        {
            Workplace barn = _world.Workplaces[i];
            if (barn.FencedTiles.Count == 0 || barn.FenceGate is not GridPos gate)
            {
                continue;
            }

            var tiles = new List<GridPos>(barn.FencedTiles.Count);
            for (int t = 0; t < barn.FencedTiles.Count; t++)
            {
                tiles.Add(zones.PositionOf(barn.FencedTiles[t]));
            }

            // The gate edge the walls left open — asked of the walls' own rule, so the gap is drawn where they have none.
            ZoneMap.FenceEdges(tiles, new[] { gate }, Array.Empty<GridPos>(), out (GridPos Yard, GridPos Lane)? opening);
            Color colour = barn.FenceStands ? FenceEdge : FenceEdge with { A = 0.35f };
            foreach (Vector2[] line in PastureFenceLines(tiles, opening))
            {
                _zoneOutlines.Add((Layer.Built, colour, line));
                _pastureFenceLoops.Add(line);
            }

            // ⭐ A555: and painted, post and rail smoothed through the tile steps, drawn instead of the line with the watercolour on.
            KeepThePastureRails(tiles, opening, barn.FenceStands);
        }

        // ⭐ THE PALISADE ROUND A CLAIMED SEAM (D613, Joe: "the building 'smart draws' a type of mining/fence structure
        // around the nearest node … marking it visually as 'this node is being mined/quarried'"). A finished quarry's or
        // mine's claimed tiles, traced and rounded as a pasture's fence is, with a post at each tile's length; faint for a site,
        // from the sim's own preview of what it will claim. ⚠️ A drawing, not walls: the face is worked from anywhere.
        // ⭐ Its own method since D1192: a site's claim is read from the ground, so a change of ground re-makes it alone.
        _palisadeOutlinesAt = _zoneOutlines.Count;
        _palisadeOutlinesCount = KeepThePalisades(zones, _zoneOutlines);

        // ⭐ THE HARVEST FILL IS TWO FILLS UNDER ONE BORDER (D345). A marked tile with nothing
        // left to take draws fainter (D343) — and a fill that follows the curve cannot change
        // colour per tile, so the split is made HERE, where the sets are, into a "work" region
        // and a "waiting" region. The border is traced from the union, so it does not draw a
        // line down the middle of a half-felled wood.
        List<Vector2[]> harvestLoops = ZoneOutline.Trace(harvest, SubTile.PerTile);
        foreach (Vector2[] loop in harvestLoops)
        {
            _zoneOutlines.Add((Layer.Harvest, HarvestEdge, loop));
        }

        // ⭐ The split is the ground's (the spent marks), so it is kept apart and its place in the fills noted (D1192).
        _tracedHarvest = harvest;
        _harvestFillsAt = _zoneFills.Count;
        _harvestFillsCount = KeepTheHarvestSplit(harvest, _zoneFills);

        // The red marks (D494): traced and filled like the harvest wash, after it, so a red mark
        // beside an orange one draws on top — the later instruction is the one that stands.
        Keep(destroy, Layer.Destroy, DestroyEdge, owner: 0, waiting: false);

        // ⭐ WHOSE EACH CELL IS, so every building's ground is drawn kept clear of every other's (D857, Joe's Millbrook: a field
        // in a quarry's notch, apart in the sim and overlapping on the screen). Built once a rebuild, never per frame.
        var ownerOfCell = new Dictionary<Vector2I, int>();
        for (int i = 0; i < owners.Count; i++)
        {
            foreach (Vector2I cell in byOwner[owners[i]])
            {
                ownerOfCell[cell] = owners[i];
            }
        }

        for (int i = 0; i < owners.Count; i++)
        {
            int ownerHere = owners[i];
            bool SomebodyElses(Vector2I cell) => ownerOfCell.TryGetValue(cell, out int other) && other != ownerHere;

            // ⭐ A454 (Joe's note 5): who that somebody is — an edge shared with one neighbour is one seam both trace alike.
            int WhoElse(Vector2I cell) => ownerOfCell.TryGetValue(cell, out int other) && other != ownerHere ? other : -1;

            // ⭐ A559: a field's or a face's outline kept on the land at the river's edge, with its headland or its palisade.
            float offTheBank = _world!.FindWorkplace(ownerHere) is not Workplace held ? 0f
                : held is { Kind: JobKind.Farmer } && !SimWorld.IsOrchard(held) ? FieldLineReach
                : !held.IsSite && _world.FaceOf(held) is not null ? FaceLineReach
                : 0f;
            Keep(byOwner[owners[i]], Layer.WorkGround, WorkGroundEdge, owners[i], waiting: false, keepClearOf: SomebodyElses, seamWith: WhoElse, offTheBank: offTheBank);
        }

        // ⭐ The farms' fields and the faces' floors are the ground's: made by their own method, which a change of ground
        // alone calls again (D1192). The owners, their cells and whose each cell is are kept for it.
        _tracedOwners = owners;
        _tracedByOwner = byOwner;
        _tracedOwnerOfCell = ownerOfCell;
        KeepTheGroundsFields(owners, byOwner, ownerOfCell);
        _groundTraceReady = true;
        _groundTraceOf = _world;
        _zoneTraceVersion++;

        FinishTheFieldsLooks(witheredWas, blightedWas);

        // ⚠️ The LAYER is stored, not inferred from the colour (D340). The three
        // toggles have to hide a border and its wash together, and *"whichever loops came out
        // `HarvestEdge`"* is a coincidence of palette rather than a fact about the layer.
        void Keep(HashSet<Vector2I> tiles, Layer layer, Color edge, int owner, bool waiting, Func<Vector2I, bool>? keepClearOf = null, Func<Vector2I, int>? seamWith = null, float offTheBank = 0f)
        {
            List<Vector2[]> loops = ZoneOutline.Trace(tiles, SubTile.PerTile, keepClearOf: keepClearOf, seamWith: seamWith);
            if (offTheBank > 0f)
            {
                loops = OffTheBank(loops, offTheBank);
            }

            foreach (Vector2[] loop in loops)
            {
                _zoneOutlines.Add((layer, edge, loop));
            }

            Vector2[] triangles = ZoneOutline.Fill(loops);
            for (int i = 0; i < triangles.Length; i++)
            {
                triangles[i] = InTileSpace(triangles[i], SubTile.PerTile);
            }

            _zoneFills.Add((layer, owner, waiting, triangles));
        }
    }

    /// <summary>
    /// ⭐⭐ A change of ground alone (D1192): the four things the ground decides in the zone layer re-made, each put back in its
    /// place — the harvest wash's work and waiting fills, the palisades and their posts, the farms' fields and the faces'
    /// floors with the dry year's lists. Everything else <see cref="TraceTheZonesIfTheyMoved"/> keeps is the paint's, the
    /// buildings', the walls' or the standing's, none of which moved, so it stands as traced.
    /// </summary>
    /// <remarks>
    /// ⚠️ <b>The same pieces, in the same order, as a whole trace would make</b> — each made by the very method the whole trace
    /// calls, from the owners and cells it kept. A whole trace, not this, runs whenever anything but the ground has moved.
    /// </remarks>
    private void RetraceTheGround(ZoneMap zones)
    {
        GroundRetraces++;
        _outlinesTracedAtTerrain = _world!.TerrainGeneration;
        FindTheSpentMarksIfTheyMoved(zones);

        var harvestFills = new List<(Layer Layer, int Owner, bool Waiting, Vector2[] Triangles)>();
        KeepTheHarvestSplit(_tracedHarvest, harvestFills);
        _zoneFills.RemoveRange(_harvestFillsAt, _harvestFillsCount);
        _zoneFills.InsertRange(_harvestFillsAt, harvestFills);
        _harvestFillsCount = harvestFills.Count;

        var palisades = new List<(Layer Layer, Color Edge, Vector2[] Loop)>();
        _palisadePosts.Clear();
        _palisadeLoops.Clear();
        _palisadeStrips.Clear();
        KeepThePalisades(zones, palisades);
        _zoneOutlines.RemoveRange(_palisadeOutlinesAt, _palisadeOutlinesCount);
        _zoneOutlines.InsertRange(_palisadeOutlinesAt, palisades);
        _palisadeOutlinesCount = palisades.Count;

        var witheredWas = new List<Vector2[]>(_witheredEdges);
        var blightedWas = new List<Vector2[]>(_blightedEdges);
        BeginTheFieldsLooks();
        _fieldFills.Clear();
        _fieldEdges.Clear();
        _fieldHeadlands.Clear();
        _dryFills.Clear();
        _witheredEdges.Clear();
        _blightedEdges.Clear();
        KeepTheGroundsFields(_tracedOwners, _tracedByOwner, _tracedOwnerOfCell);
        FinishTheFieldsLooks(witheredWas, blightedWas);
        _zoneTraceVersion++;
    }

    /// <summary>
    /// ⭐ THE PALISADE ROUND A CLAIMED SEAM (D613): every finished quarry's or mine's claimed tiles, and every face site's preview
    /// of what it will claim (faint), as fence lines appended to <paramref name="outlines"/>, their posts to
    /// <see cref="_palisadePosts"/>. How many lines were added is returned. Its own method since D1192, because a site's claim is
    /// read from the ground.
    /// </summary>
    private int KeepThePalisades(ZoneMap zones, List<(Layer Layer, Color Edge, Vector2[] Loop)> outlines)
    {
        SimWorld world = _world!;
        int before = outlines.Count;
        for (int i = 0; i < world.Workplaces.Count; i++)
        {
            Workplace w = world.Workplaces[i];
            List<GridPos> claimed;
            Color stakes;
            if (!w.IsSite && world.FaceOf(w) is not null)
            {
                IReadOnlyList<int> held = zones.WorkGroundOf(w.Id);
                claimed = new List<GridPos>(held.Count);
                for (int t = 0; t < held.Count; t++)
                {
                    claimed.Add(zones.PositionOf(held[t]));
                }

                stakes = PalisadeEdge;
            }
            else if (w.Construction is { Demolishing: false, Repairing: false, Kind: BuildingKind kind }
                && world.BuildingsCatalog.EmployedBy(kind) is JobKind trade && world.JobsCatalog.FaceOf(trade) is not null)
            {
                claimed = new List<GridPos>(world.SeamToClaim(kind, w.Footprint.CoveredTiles()));
                stakes = PalisadeEdge with { A = 0.35f };
            }
            else
            {
                continue;
            }

            // ⭐ A559: kept on the land at the river's edge, the stakes on the bank rather than out over the water.
            List<Vector2[]> lines = OffTheBank(PastureFenceLines(claimed, null), FaceLineReach);
            foreach (Vector2[] line in lines)
            {
                outlines.Add((Layer.Built, stakes, line));
                _palisadeLoops.Add(line);
                foreach (Vector2 post in PalisadePosts(line))
                {
                    _palisadePosts.Add((Layer.Built, stakes, post));
                }
            }

            // ⭐ A556: and painted, a strip of stakes along the same line, drawn instead of it and its posts with the watercolour on.
            KeepThePalisadeStrips(lines, stakes.A);
        }

        return outlines.Count - before;
    }

    /// <summary>
    /// ⭐ The harvest wash's two fills under its one border (D345): the cells with something left to take, and those waiting —
    /// the split the spent marks make. Appended to <paramref name="fills"/>; how many were added is returned (D1192).
    /// </summary>
    private int KeepTheHarvestSplit(HashSet<Vector2I> harvest, List<(Layer Layer, int Owner, bool Waiting, Vector2[] Triangles)> fills)
    {
        var working = new HashSet<Vector2I>();
        var spent = new HashSet<Vector2I>();
        foreach (Vector2I cell in harvest)
        {
            GridPos tile = new SubTile(cell.X, cell.Y).Tile;
            (_spentMarks.Contains(tile) ? spent : working).Add(cell);
        }

        int before = fills.Count;
        FillFrom(working, Layer.Harvest, owner: 0, waiting: false);
        FillFrom(spent, Layer.Harvest, owner: 0, waiting: true);
        return fills.Count - before;

        void FillFrom(HashSet<Vector2I> cells, Layer layer, int owner, bool waiting)
        {
            if (cells.Count == 0)
            {
                return;
            }

            Vector2[] triangles = ZoneOutline.Fill(ZoneOutline.Trace(cells, SubTile.PerTile));
            for (int i = 0; i < triangles.Length; i++)
            {
                triangles[i] = InTileSpace(triangles[i], SubTile.PerTile);
            }

            fills.Add((layer, owner, waiting, triangles));
        }
    }

    /// <summary>
    /// ⭐ The farms' fields, by stage and crop, and the worked faces' floors (D352, D461) — what the ground decides in the work
    /// ground, appended to <see cref="_fieldFills"/>, <see cref="_fieldEdges"/> and the dry year's lists in the owners' order.
    /// Split out of <see cref="TraceTheZonesIfTheyMoved"/> unchanged (D1192), so a change of ground alone re-makes these and
    /// nothing else.
    /// </summary>
    private void KeepTheGroundsFields(List<int> owners, Dictionary<int, HashSet<Vector2I>> byOwner, Dictionary<Vector2I, int> ownerOfCell)
    {
        for (int i = 0; i < owners.Count; i++)
        {
            int ownerHere = owners[i];
            bool SomebodyElses(Vector2I cell) => ownerOfCell.TryGetValue(cell, out int other) && other != ownerHere;

            // ⭐ A454 (Joe's note 5): who that somebody is — an edge shared with one neighbour is one seam both trace alike.
            int WhoElse(Vector2I cell) => ownerOfCell.TryGetValue(cell, out int other) && other != ownerHere ? other : -1;


            // ⭐⭐ A FARM'S FIELD IS ITS PAINT, FILLED ALONG THE SAME CURVE (D352). Joe: *"when the
            // farm land is painted with the round brush, the brush itself is round, but it still
            // paints in 'staircase' — I want a fully round plot the same radius as the paintbrush."*
            // The field used to be one rectangle per ploughed tile under the curved wash, so a
            // round field was a staircase with a curve drawn round it. Now the farm's cells are
            // split by the tile's stage — bare, sown, ripe — and each set is traced and filled
            // exactly the way the wash is, so the field IS the painted shape, in three colours
            // that meet along tile edges inside it. The split is D345's harvest working/waiting
            // split, one set further. Cached on the terrain counter too: a sown tile moves a cell
            // from one set to another.
            // ⛔ Not an orchard (A497): it is a farmer's seat too (D1236), but its ground is grass and trees, never a field stage — its
            // field set came out empty, and the empty fill handed Godot a mesh of no vertices every time the fields were laid
            // (`vertex_count == 0`, 2,601 times in one evening of Joe's play). Its trees are drawn on their own (`VillageMap.Orchard.cs`).
            if (_world!.FindWorkplace(owners[i]) is { Kind: JobKind.Farmer } farm && !SimWorld.IsOrchard(farm))
            {
                // ⚠️ The whole field in bare earth FIRST, and the sown and ripe parts over it.
                // ⛔ A stage that covers the WHOLE field is smoothed like the field; a stage that
                // covers PART of it is drawn as its painted quarters, square (D359). The first draft
                // smoothed every subset on its own, and a farmer three tiles into the spring sowing
                // showed as a green worm with tapered ends along the fence — Joe: *"farming is
                // looking really weird … these are the planted crops of wheat along the border?"*
                // Chaikin rounds every corner of a one-tile-wide strip, and a strip of sown tiles is
                // not a painted shape; it is progress. D352's sentence stands as written: three
                // colours that meet along tile edges INSIDE the field.
                // ⭐ Sown and ripe ground split by CROP too (A61, `painted-crops.md §4`): a crop is a folder of paintings,
                // so a field of two crops is two sets. With one crop the sets are the stage's, cell for cell.
                var field = new HashSet<Vector2I>();
                var sown = new SortedDictionary<byte, HashSet<Vector2I>>();
                var ripe = new SortedDictionary<byte, HashSet<Vector2I>>();
                foreach (Vector2I cell in byOwner[owners[i]])
                {
                    GridPos tile = new SubTile(cell.X, cell.Y).Tile;
                    switch (FieldStageDrawn(_world.Map.TerrainAt(tile), _world.StandsOn(tile)))
                    {
                        case Terrain.Field: field.Add(cell); break;
                        case Terrain.Sown: field.Add(cell); CropCells(sown, _world.Map.CropAt(tile)).Add(cell); break;
                        case Terrain.Ripe: field.Add(cell); CropCells(ripe, _world.Map.CropAt(tile)).Add(cell); break;
                        default: break;
                    }
                }

                List<Vector2[]> loops = ZoneOutline.Trace(field, SubTile.PerTile, keepClearOf: SomebodyElses, seamWith: WhoElse);
                Vector2[] traced = ZoneOutline.Fill(loops);
                KeepTraced(traced, Terrain.Field, 0);
                foreach ((byte crop, HashSet<Vector2I> cells) in sown)
                {
                    KeepStage(traced, field, cells, Terrain.Sown, crop, field.Count);
                }

                foreach ((byte crop, HashSet<Vector2I> cells) in ripe)
                {
                    KeepStage(traced, field, cells, Terrain.Ripe, crop, field.Count);
                }

                // ⭐ W8's dry year, cut from this same fill (A373, `drought-art.md §3`).
                var dryOf = new Dictionary<Vector2I, string>();
                KeepTheDryYear(field, traced, dryOf);

                // ⭐ A387: each cell's look noted, and the cells whose look changed cut as they were, to fade out.
                NoteTheFieldsLooks(field, traced, dryOf);

                // The field's own edge, for the painted crops' soft wash along it (A61, Joe's call 4), and its headland (A554) — kept on the
                // land at the river's edge with the outline (A559), so the headland meets the crop's cut there.
                var edges = new List<Vector2[]>(loops.Count);
                foreach (Vector2[] loop in OffTheBank(loops, FieldLineReach))
                {
                    var edge = new Vector2[loop.Length];
                    for (int p = 0; p < loop.Length; p++)
                    {
                        edge[p] = InTileSpace(loop[p], SubTile.PerTile);
                    }

                    _fieldEdges.Add(edge);
                    edges.Add(edge);
                }

                KeepTheHeadlands(edges);
            }

            // ⭐⭐ A WORKED FACE'S FLOOR IS ITS PAINT, FILLED ALONG THE SAME CURVE (D461) — the farm's
            // answer, one trade over. Joe, after D459 drew the floor one square per face: *"zoomed in
            // quarry given ground looks like steps. the issue doesn't occur when painting stone for
            // regular harvesting."* D352's complaint about fields, word for word. The floor is the
            // workplace's cells on its own seam, traced and filled like the wash, drawn under the
            // lumps — so it meets the work-ground outline exactly, near and far.
            if (_world.FindWorkplace(owners[i]) is { IsSite: false } face && _world.FaceOf(face) is Terrain seam)
            {
                var worked = new HashSet<Vector2I>();
                foreach (Vector2I cell in byOwner[owners[i]])
                {
                    if (_world.Map.TerrainAt(new SubTile(cell.X, cell.Y).Tile) == seam)
                    {
                        worked.Add(cell);
                    }
                }

                if (worked.Count > 0)
                {
                    // ⭐ A559: kept on the land at the river's edge, ending under its palisade's stakes.
                    KeepTraced(ZoneOutline.Fill(OffTheBank(ZoneOutline.Trace(worked, SubTile.PerTile, keepClearOf: SomebodyElses, seamWith: WhoElse), FaceFloorReach)), seam, 0);
                }
            }
        }

        void KeepTraced(Vector2[] traced, Terrain stage, byte crop)
        {
            var triangles = new Vector2[traced.Length];
            var uvs = new Vector2[traced.Length];
            var indices = new int[traced.Length];
            for (int i = 0; i < traced.Length; i++)
            {
                triangles[i] = InTileSpace(traced[i], SubTile.PerTile);
                uvs[i] = CropUvOf(triangles[i]);
                indices[i] = i;
            }

            _fieldFills.Add((stage, crop, triangles, uvs, indices));
        }

        static HashSet<Vector2I> CropCells(SortedDictionary<byte, HashSet<Vector2I>> byCrop, byte crop)
        {
            if (!byCrop.TryGetValue(crop, out HashSet<Vector2I>? cells))
            {
                cells = new HashSet<Vector2I>();
                byCrop[crop] = cells;
            }

            return cells;
        }

        void KeepStage(Vector2[] fieldTraced, HashSet<Vector2I> field, HashSet<Vector2I> cells, Terrain stage, byte crop, int wholeField)
        {
            if (cells.Count == 0)
            {
                return;
            }

            // ⭐ The stage is the FIELD's own smooth fill, cut down to the stage's cells (D362): along
            // the fence it is the field's curve, exactly; inside, the cell squares. D360 drew a partial
            // stage as its squares alone, and Joe saw them stair-step where sown met the circle.
            KeepTraced(
                cells.Count == wholeField ? fieldTraced : ZoneOutline.ClipToCells(fieldTraced, cells, field, SubTile.PerTile),
                stage,
                crop);
        }
    }

    /// <summary>
    /// A pasture's fence as drawn (D610): its tiles traced and rounded as a yard's outline is, the gate's span cut out —
    /// in sub-tile space, like every other outline. Pure, so the probe poses a round pasture and measures it.
    /// </summary>
    /// <param name="tiles">The fenced tiles.</param>
    /// <param name="gate">The edge the walls leave open, inside tile then outside; none, and every loop stays closed.</param>
    internal static List<Vector2[]> PastureFenceLines(IReadOnlyList<GridPos> tiles, (GridPos Inside, GridPos Outside)? gate)
    {
        var set = new HashSet<Vector2I>(tiles.Count);
        for (int t = 0; t < tiles.Count; t++)
        {
            set.Add(new Vector2I(tiles[t].X, tiles[t].Y));
        }

        // In tile space: a tile's centre is its whole coordinate, so the gate's middle is the two tiles' midpoint.
        Vector2? gap = gate is { } g
            ? new Vector2((g.Inside.X + g.Outside.X) / 2f, (g.Inside.Y + g.Outside.Y) / 2f)
            : null;

        var lines = new List<Vector2[]>();
        foreach (Vector2[] loop in ZoneOutline.Trace(set, 1, float.PositiveInfinity))
        {
            foreach (List<Vector2> line in CutAtTheGate(loop, gap))
            {
                // Tile space to sub-tile space, the inverse of `InTileSpace(…, SubTile.PerTile)`.
                var stored = new Vector2[line.Count];
                for (int k = 0; k < line.Count; k++)
                {
                    stored[k] = (line[k] * SubTile.PerTile) + (Vector2.One * ((SubTile.PerTile - 1) / 2f));
                }

                lines.Add(stored);
            }
        }

        return lines;
    }

    /// <summary>Half a tile either side of the gate's middle — the gate is one tile wide.</summary>
    private const float GateHalfWidth = 0.5f;

    /// <summary>
    /// A closed loop (first point repeated) with everything within half a tile of the gate's middle taken out: the
    /// loop whole if the gate is not on it, otherwise the open runs either side, each ending exactly at the gatepost.
    /// </summary>
    private static List<List<Vector2>> CutAtTheGate(Vector2[] traced, Vector2? gap)
    {
        if (gap is not Vector2 middle || traced.Length < 4)
        {
            return new List<List<Vector2>> { new(traced) };
        }

        // ⛔ A rounded loop has points at its corners and none along a straight run, so a gate in the middle of a long
        // side had no point within its half-width and was drawn shut (found red-checking D610). Every side that passes
        // near the gate is cut into steps a tenth of a tile long first, so the gap is always found and always one wide.
        Vector2[] loop = FineNear(traced, middle);
        int n = loop.Length - 1;

        int firstIn = -1;
        for (int k = 0; k < n; k++)
        {
            if (loop[k].DistanceTo(middle) < GateHalfWidth)
            {
                firstIn = k;
                break;
            }
        }

        if (firstIn < 0)
        {
            return new List<List<Vector2>> { new(loop) };
        }

        // Walk once round from a point inside the gap, so every run of kept points is met whole.
        var runs = new List<List<Vector2>>();
        List<Vector2>? run = null;
        for (int step = 1; step <= n; step++)
        {
            Vector2 previous = loop[(firstIn + step - 1) % n];
            Vector2 here = loop[(firstIn + step) % n];
            bool previousIn = previous.DistanceTo(middle) < GateHalfWidth;
            bool hereIn = here.DistanceTo(middle) < GateHalfWidth;
            if (previousIn && !hereIn)
            {
                run = new List<Vector2> { Gatepost(here, previous, middle) };
                runs.Add(run);
            }

            if (!hereIn)
            {
                run!.Add(here);
            }
            else if (!previousIn)
            {
                run!.Add(Gatepost(previous, here, middle));
            }
        }

        return runs;
    }

    /// <summary>The closed loop with every side that comes within a tile of the gate's middle cut into tenth-of-a-tile steps.</summary>
    private static Vector2[] FineNear(Vector2[] loop, Vector2 middle)
    {
        var fine = new List<Vector2>(loop.Length) { loop[0] };
        for (int k = 1; k < loop.Length; k++)
        {
            Vector2 a = loop[k - 1];
            Vector2 b = loop[k];
            if (Geometry2D.GetClosestPointToSegment(middle, a, b).DistanceTo(middle) < 1f)
            {
                int steps = Mathf.CeilToInt(a.DistanceTo(b) / 0.1f);
                for (int s = 1; s < steps; s++)
                {
                    fine.Add(a.Lerp(b, s / (float)steps));
                }
            }

            fine.Add(b);
        }

        return fine.ToArray();
    }

    /// <summary>Where the side from <paramref name="outside"/> to <paramref name="inside"/> crosses the gate's half-width.</summary>
    private static Vector2 Gatepost(Vector2 outside, Vector2 inside, Vector2 middle)
    {
        float from = outside.DistanceTo(middle);
        float to = inside.DistanceTo(middle);
        return outside.Lerp(inside, (from - GateHalfWidth) / (from - to));
    }

    /// <summary>
    /// One side of a fenced tile as a line, if a wall stands on it and the ground beyond is not
    /// this household's own (D404) — in sub-tile space, like every other outline.
    /// </summary>
    private void AddFenceSide(GridPos tile, int dx, int dy, byte bit, HashSet<GridPos> ground, byte walls, Color edge, BuildingKindTier tier, bool standing)
    {
        if ((walls & bit) == 0 || ground.Contains(new GridPos(tile.X + dx, tile.Y + dy)))
        {
            return;
        }

        (Vector2 from, Vector2 to) = FenceSide(tile, dx, dy);
        var side = new[] { from, to };
        _zoneOutlines.Add((Layer.Built, edge, side));

        // ⭐ A86 §4.3: the same side, kept for the painted fence by tier, in tile space.
        _householdFenceLoops.Add(side);
        _householdFences.Add((InTileSpace(from, SubTile.PerTile), InTileSpace(to, SubTile.PerTile), tier, standing));
    }

    /// <summary>The household fences' sides in <see cref="_zoneOutlines"/>, so the painted map draws them by tier instead.</summary>
    private readonly HashSet<Vector2[]> _householdFenceLoops = new(ReferenceEqualityComparer.Instance);

    /// <summary>
    /// The side of <paramref name="tile"/> toward (dx, dy), in sub-tile space.
    /// </summary>
    /// <remarks>
    /// ⛔ <b>A tile's left edge is cell <c>x·4 − ½</c> in sub-tile space, not <c>x·4</c></b> — D338's eighth of a tile,
    /// found again (D610): <see cref="InTileSpace"/> reads a traced value whose cell <c>c</c> spans <c>[c − ½, c + ½]</c>,
    /// and this wrote the tile's first cell's CENTRE, so every yard and pasture fence since D404 stood an eighth of a
    /// tile right of and below its own wall. The probe's <c>fence:</c> line reads the side back onto the tile's corners.
    /// </remarks>
    internal static (Vector2 From, Vector2 To) FenceSide(GridPos tile, int dx, int dy)
    {
        int p = SubTile.PerTile;
        float left = (tile.X * p) - 0.5f;
        float top = (tile.Y * p) - 0.5f;
        return (dx, dy) switch
        {
            (0, -1) => (new Vector2(left, top), new Vector2(left + p, top)),
            (1, 0) => (new Vector2(left + p, top), new Vector2(left + p, top + p)),
            (0, 1) => (new Vector2(left, top + p), new Vector2(left + p, top + p)),
            _ => (new Vector2(left, top), new Vector2(left, top + p)),
        };
    }

    /// <summary>
    /// ⭐ The painted borders, drawn as one smooth line each instead of a staircase of rects.
    /// </summary>
    private void DrawTheZoneOutlines()
    {
        // ⭐ Cut once for a trace, a zoom and the layers shown, and laid again as they are (D1313): the housing edge alone is
        // 2,743 dashes on Joe's Year 74 valley, each sent one by one, every frame. A pan moves them, the night colours them.
        (int, int, float, (bool, bool, bool, bool, bool)) now = (
            _zoneTraceVersion, _zoneOutlines.Count, _pixelsPerTile,
            (Showing(Layer.Residential), Showing(Layer.WorkGround), Showing(Layer.Harvest), Showing(Layer.Destroy), PaintsBuildings));
        if (_outlinesCutAt != now)
        {
            _outlinesCutAt = now;
            LetGo(_outlinesCut);
            _outlinesCut = TheZoneOutlinesCut();
        }

        var place = new Transform2D(0f, TileToScreen().Origin);
        foreach ((ArrayMesh run, Color edge) in _outlinesCut)
        {
            RenderingServer.CanvasItemAddMesh(GetCanvasItem(), run.GetRid(), place, AtNight(edge));
        }

        // ⭐ A86 §4.3: with the watercolour, the household fences by tier — wattle, post and rail, dry stone.
        if (PaintsBuildings && Showing(Layer.Built))
        {
            DrawPaintedFences();
            DrawThePastureRails(); // ⭐ A555: the barns' post and rail, under the leaves
            DrawThePalisades(); // ⭐ A556: the claims' stakes
        }

        int posts = PalisadesPainted ? 0 : _palisadePosts.Count; // A556: the painted stakes stand for the posts
        for (int i = 0; i < posts; i++)
        {
            (Layer layer, Color edge, Vector2 at) = _palisadePosts[i];
            if (Showing(layer))
            {
                DrawCircle(ToScreen(InTileSpace(at, SubTile.PerTile)), Mathf.Max(1.5f, _pixelsPerTile * 0.09f), edge);
            }
        }
    }

    /// <summary>
    /// The borders at this zoom, in their order, from the valley's own corner: one mesh a run of one colour, white, its colour
    /// given as it is laid.
    /// </summary>
    private List<(ArrayMesh Run, Color Edge)> TheZoneOutlinesCut()
    {
        var runs = new List<(ArrayMesh, Color)>();
        float width = Mathf.Max(1.5f, _pixelsPerTile * 0.07f);
        Vector2 from = TileToScreen().Origin;
        Color? last = null;
        _penDepth++;
        for (int i = 0; i < _zoneOutlines.Count; i++)
        {
            (Layer layer, Color edge, Vector2[] loop) = _zoneOutlines[i];
            if (!Showing(layer) || (PaintsBuildings && _householdFenceLoops.Contains(loop))
                || (PaintsBuildings && _pastureFenceLoops.Contains(loop) && ThePastureRailPainting() is not null)
                || (_palisadeLoops.Contains(loop) && PalisadesPainted))
            {
                continue;
            }

            if (last is Color was && was != edge)
            {
                Finish(was);
            }

            last = edge;
            var onScreen = new Vector2[loop.Length];
            for (int p = 0; p < loop.Length; p++)
            {
                onScreen[p] = ToScreen(InTileSpace(loop[p], SubTile.PerTile)) - from;
            }

            if (edge == ResidentialEdge)
            {
                // Dashed: on parchment the housing and clearing edges darken to nearly one brown (D637).
                foreach ((Vector2 a, Vector2 b) in DashesAlong(onScreen, Mathf.Max(4f, _pixelsPerTile * 0.25f)))
                {
                    PenLine(a, b, Colors.White, width);
                }
            }
            else
            {
                PenStroke(onScreen, Colors.White, width);
            }
        }

        if (last is Color end)
        {
            Finish(end);
        }

        _penDepth--;
        return runs;

        void Finish(Color edge)
        {
            (int[] corners, Vector2[] points, Color[] colours) = LiftThePen();
            if (corners.Length == 0)
            {
                return;
            }

            var arrays = new Godot.Collections.Array();
            arrays.Resize((int)Mesh.ArrayType.Max);
            arrays[(int)Mesh.ArrayType.Vertex] = points;
            arrays[(int)Mesh.ArrayType.Color] = colours;
            arrays[(int)Mesh.ArrayType.Index] = corners;
            var mesh = new ArrayMesh();
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
            runs.Add((mesh, edge));
        }
    }

    /// <summary>
    /// A palisade's posts along a traced line (D613), a tile apart and one at its start — in the line's own sub-tile space.
    /// Pure, so the probe counts them.
    /// </summary>
    internal static List<Vector2> PalisadePosts(Vector2[] line)
    {
        var posts = new List<Vector2>();
        if (line.Length == 0)
        {
            return posts;
        }

        posts.Add(line[0]);
        float since = 0f;
        for (int k = 1; k < line.Length; k++)
        {
            Vector2 a = line[k - 1];
            Vector2 b = line[k];
            float length = a.DistanceTo(b);
            float along = 0f;
            while (since + (length - along) >= SubTile.PerTile)
            {
                along += SubTile.PerTile - since;
                since = 0f;
                if (along < length - 0.01f || k < line.Length - 1)
                {
                    posts.Add(a.Lerp(b, along / length));
                }
            }

            since += length - along;
        }

        return posts;
    }

    /// <summary>
    /// ⛔⛔ The painted ground — <b>and the pass that was eighty per cent of the
    /// frame</b> (D338).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Joe, from play: *"the framerate feels A LOT more sluggish."*</b> D336 was right to draw
    /// the wash from the sub-tiles — the paint is quarter-tiles, and a picture drawn from the
    /// tile summary would show a blockier shape than the player laid down — but it stepped
    /// **every** visible quarter-tile: sixteen cells per tile, ~88,000 iterations a frame, for a
    /// valley that is almost entirely unpainted. *The cost was paid on the empty ground.*
    /// </para>
    /// <para>
    /// ⭐⭐ <b>THE ANSWER WAS ALREADY IN <c>ZoneMap</c>, PRIVATE.</b> It has kept a byte per
    /// tile per layer since D335 — how many of the sixteen are painted. Asked first, the pass
    /// becomes three cases: <b>an empty tile costs one comparison, a full tile costs one
    /// rectangle, and only the ragged edge pays sixteen.</b> A ragged edge is a thin ring round a
    /// region, so the sixteens are a rounding error on a real village.
    /// </para>
    /// <para>
    /// ⛔ <b>NOT <c>IsResidential</c> / <c>IsHarvest</c>, and that is the trap this had to
    /// avoid.</b> Those mean *"at least half"* — the threshold the economy asks in — so a
    /// tile with one quarter painted answers <c>false</c> **and still has paint to draw.** Skipping
    /// on them would have erased exactly the ragged edge the sub-tiles were built for, and it would
    /// have looked like the feature rather than like a bug.
    /// </para>
    /// <para>
    /// ⭐ <b>A full work-ground tile is one owner</b>, so it collapses like the other two: a
    /// sub-tile may only be given to the owner its tile already has
    /// (<c>ZoneMap.SetWorkGround</c>), so sixteen owned quarters are sixteen quarters owned by
    /// <c>WorkGroundOwner</c>.
    /// </para>
    /// <para>
    /// ⚠️ <b>And the selected owner is asked ONCE.</b> It used to be asked inside the
    /// inner loop, and <c>SelectedGroundOwner</c> walks every workplace doing
    /// <c>Footprint.Covers</c> — *the sim's hottest call, in fixed-point, with a rotation in
    /// it* — which came to roughly nineteen thousand rotated-rectangle tests a frame to answer
    /// a question whose answer cannot change during the pass.
    /// </para>
    /// </remarks>
    /// <summary>Re-find the spent marks, but only when the paint or the ground has moved.</summary>
    private void FindTheSpentMarksIfTheyMoved(ZoneMap zones)
    {
        SimWorld world = _world!;

        if (_spentAtEdits == zones.Edits && _spentAtTerrain == world.TerrainGeneration)
        {
            return;
        }

        _spentAtEdits = zones.Edits;
        _spentAtTerrain = world.TerrainGeneration;
        _spentMarks.Clear();

        SimConfig config = world.Config;

        for (int y = config.MapMinY; y <= config.MapMaxY; y++)
        {
            for (int x = config.MapMinX; x <= config.MapMaxX; x++)
            {
                var tile = new GridPos(x, y);

                if (zones.HarvestSubTilesOn(tile) > 0 && !world.HasSomethingToHarvest(tile))
                {
                    _spentMarks.Add(tile);
                }
            }
        }
    }

    /// <summary>
    /// ⭐⭐ The painted ground — <b>filled along its own smoothed border</b> (D345).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Joe: *"look at how jagged/square the brush is and the painted housing area is…
    /// why am i seeing that instead of smooth contoured lines?"*</b> The border was a curve since
    /// D332; the fill under it was still one rectangle per quarter-tile, and a staircase showed
    /// through its own smooth edge. **The fill is now the triangles of the traced region**, cached
    /// beside the loops on <c>ZoneMap.Edits</c>, so per frame this is a transform and one draw
    /// per region rather than sixteen rectangles per tile.
    /// </para>
    /// <para>
    /// ⚠️ <b>The visible-window arguments are gone with the rects.</b> A region is drawn
    /// whole or not at all; Godot clips what is off screen, and a region's triangle list is a few
    /// hundred vertices where the rects were tens of thousands.
    /// </para>
    /// </remarks>
    private void DrawResidentialLand()
    {
        ZoneMap zones = _world!.Zones;

        TraceTheZonesIfTheyMoved(zones);

        int mine = SelectedGroundOwner();
        _zoneTrianglesLastFrame = 0;
        if (_zoneFillMeshesAt != _zoneTraceVersion)
        {
            LayTheZoneFills();
        }

        Rid canvas = GetCanvasItem();
        Transform2D toScreen = TileToScreen();
        for (int i = 0; i < _zoneFills.Count; i++)
        {
            (Layer layer, int owner, bool waiting, Vector2[] triangles) = _zoneFills[i];
            if (!Showing(layer) || triangles.Length == 0 || _zoneFillMeshes[i] is not ArrayMesh mesh)
            {
                continue;
            }

            Color colour = layer switch
            {
                Layer.Residential => ResidentialColour,
                Layer.WorkGround => owner == mine ? WorkGroundMine : WorkGroundColour,
                Layer.Destroy => DestroyColour,
                _ => waiting ? HarvestWaitingColour : HarvestColour,
            };

            // ⭐ The colour is the mesh's modulate on white vertices — what the triangle array's vertex colours were (D1192).
            RenderingServer.CanvasItemAddMesh(canvas, mesh.GetRid(), toScreen, Lifted(colour, WashLift));
            _zoneTrianglesLastFrame += triangles.Length / 3;
        }

        DrawTheZoneOutlines();
    }

    /// <summary>
    /// ⭐⭐ The painted ground's fills as meshes in tile space, <b>laid when the trace moves, never a frame</b> (D1192, CLAUDE.md's
    /// rule): each frame was a <c>ToScreen</c> of every vertex of every region and a fresh triangle array, 3 ms of Joe's Year 65
    /// frame for a picture that had not changed. Now a frame is one <c>CanvasItemAddMesh</c> a region with the camera's
    /// transform (<see cref="TileToScreen"/> is <c>ToScreen</c> as a matrix) and the region's colour as its modulate.
    /// </summary>
    /// <remarks>⚠️ The meshes replaced are held through the next draw (<see cref="LetGo"/>; HANDOFF trap, A261).</remarks>
    private void LayTheZoneFills()
    {
        _zoneFillMeshesAt = _zoneTraceVersion;
        foreach (ArrayMesh? old in _zoneFillMeshes)
        {
            if (old is not null)
            {
                LetGo(old);
            }
        }

        _zoneFillMeshes.Clear();
        foreach ((Layer _, int _, bool _, Vector2[] triangles) in _zoneFills)
        {
            if (triangles.Length == 0)
            {
                _zoneFillMeshes.Add(null);
                continue;
            }

            var white = new Color[triangles.Length];
            System.Array.Fill(white, Colors.White);
            var arrays = new Godot.Collections.Array();
            arrays.Resize((int)Mesh.ArrayType.Max);
            arrays[(int)Mesh.ArrayType.Vertex] = triangles;
            arrays[(int)Mesh.ArrayType.Color] = white;
            var mesh = new ArrayMesh();
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
            _zoneFillMeshes.Add(mesh);
        }
    }

    /// <summary>Bumped at every whole trace and every ground re-trace (D1192): the fills' meshes and the outlines' points key on it.</summary>
    private int _zoneTraceVersion;

    /// <summary>One mesh per entry of <see cref="_zoneFills"/>, in its order; null for an empty fill.</summary>
    private readonly List<ArrayMesh?> _zoneFillMeshes = new();

    private int _zoneFillMeshesAt = -1;

    /// <summary>
    /// ⭐ The borders as last cut, and what they were cut at — <b>kept while neither the trace, the zoom nor the layers shown
    /// move</b> (D1192, D1313).
    /// </summary>
    private List<(ArrayMesh Run, Color Edge)> _outlinesCut = new();

    private (int Version, int Count, float Zoom, (bool, bool, bool, bool, bool) Shown) _outlinesCutAt;

    /// <summary>
    /// Draw triangles that are ALREADY triangles — three points each, no triangulation.
    /// </summary>
    /// <remarks>
    /// ⚠️ <c>DrawPolygon</c> and <c>DrawColoredPolygon</c> triangulate what they are
    /// given, every frame, by ear clipping — O(n²) on a region of a thousand points,
    /// and they would refuse a concave region with a hole anyway. The rendering server takes an
    /// index list, and the indices of a flat triangle list are just <c>0, 1, 2, 3, …</c>.
    /// </remarks>
    private void DrawTriangles(Vector2[] triangles, Color colour)
    {
        if (_triangleIndices.Length < triangles.Length)
        {
            _triangleIndices = new int[triangles.Length];
            for (int i = 0; i < _triangleIndices.Length; i++)
            {
                _triangleIndices[i] = i;
            }
        }

        var colours = new Color[triangles.Length];
        System.Array.Fill(colours, colour);

        RenderingServer.CanvasItemAddTriangleArray(
            GetCanvasItem(),
            _triangleIndices.AsSpan(0, triangles.Length).ToArray(),
            triangles,
            colours);
    }

    private int[] _triangleIndices = System.Array.Empty<int>();

    /// <summary>
    /// How many triangles the painted-ground pass drew last frame — <b>for the debug readout,
    /// because *"it feels sluggish"* needs a number</b> (D338; rectangles until D345).
    /// </summary>
    public int ZoneTrianglesLastFrame => _zoneTrianglesLastFrame;

    private int _zoneTrianglesLastFrame;

    /// <summary>Where a sub-tile lives in the zone arrays, or −1 if it is off the map.</summary>
    private int IndexOfSub(ZoneMap zones, SubTile at)
    {
        SimConfig config = _world!.Config;

        int x = at.X - (config.MapMinX * SubTile.PerTile);
        int y = at.Y - (config.MapMinY * SubTile.PerTile);
        int width = zones.SubWidth;

        return x < 0 || x >= width || y < 0 || y >= (zones.ResidentialSub.Count / width)
            ? -1
            : (y * width) + x;
    }


    /// <summary>
    /// Which building's ground the player is looking at, or zero if none is selected.
    /// </summary>
    /// <remarks>
    /// Asked of the selected <em>tile</em> rather than kept as state, for D49's reason: the
    /// selection already lives in one place and a second copy of it is a second thing to keep
    /// in step. A workplace that owns no ground answers the question harmlessly.
    /// </remarks>
    private int SelectedGroundOwner()
    {
        if (_selectedTile is not GridPos tile)
        {
            return 0;
        }

        // ⭐ THE WHOLE FOOTPRINT, NOT THE ANCHOR (D321). Clicking the second or third tile of a
        // longhouse selected nothing, which reads as the building being unclickable rather than as
        // the anchor being special — the player has no way to know which tile is the anchor.
        return _world!.StandingWorkplaceCovering(tile)?.Id ?? 0;
    }

    /// <summary>
    /// ⛔⛔ How big a tile must be before individual canopies are drawn — <b>and the
    /// old value could never once have fired</b> (D342).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>It was 10, and its comment claimed that was what stopped *"the per-frame full-map walk
    /// `Minimap`'s comment records this project being bitten by twice."* It stopped nothing.</b>
    /// Minimum zoom is <em>derived from the window</em> — <c>Size.X / (MapWidth * 0.8)</c>
    /// — which is **13.3 px/tile at 1280 wide and more on any larger screen**, so the floor
    /// was unreachable at every playable window size. *The tree pass ran at every zoom the game
    /// has, including the one where 1,640 woodland tiles are on screen at once.*
    /// </para>
    /// <para>
    /// ⛔ <b>Measured cost: ~5,740 <c>DrawCircle</c> a frame — and a circle becomes a
    /// `CommandPolygon`, which BREAKS Godot's 2D batching</b> where a rect batches. That is why
    /// 1,830 terrain rects were nearly free and the trees were ~85 ms. Joe: *"11 fps zoomed
    /// out."*
    /// </para>
    /// <para>
    /// ⭐ <b>The gate now admits the near view instead of pretending to exclude the far
    /// one</b>, and the far view gets its foliage from <see cref="ValleyTexture"/> — baked
    /// once, one draw call, and *ragged at the treeline for the same reason the riverbank is*.
    /// Set above <c>ValleyTexture.PixelsPerTile</c> so live canopies take over at the zoom where
    /// the bake would start to soften. **A gate stated in units the system cannot produce is not
    /// a gate** — D242, D326, D332, D336, D338, and now this.
    /// </para>
    /// </remarks>
    private const float TreeZoomFloor = ValleyTexture.PixelsPerTile * 1.5f;

    /// <summary>How far a canopy may sit from its tile's centre, in tiles.</summary>
    /// <remarks>
    /// ⭐⭐ <b>MORE THAN HALF A TILE, DELIBERATELY — THE OVERHANG IS THE WHOLE TRICK (D337).</b>
    /// Joe: *"why are forests grid-shaped?"* A canopy near the edge of a woodland tile spills onto
    /// the grass beside it, so **the treeline becomes ragged for the reason real treelines are
    /// ragged.** *A smoothed outline would have made the forest edge a different wrong shape; this
    /// makes it not a shape at all.*
    /// </remarks>
    private const float CanopySpread = 0.55f;

    /// <summary>How close to its tile's centre the nearest canopy sits.</summary>
    /// <remarks>
    /// ⚠️ <b>Not zero, and the probe is why.</b> Spread drawn uniformly from nothing to the full
    /// reach put most canopies well inside the tile, and across three sampled tiles not one crossed
    /// the boundary — *"nothing overhangs, so every treeline is still square"*. **A wood needs its
    /// trees pushed outward to have an edge at all.**
    /// </remarks>
    private const float CanopyHuddle = 0.16f;

    /// <summary>A canopy's own radius in tiles — <b>it is what actually crosses the line</b>.</summary>
    /// <remarks>
    /// ⭐ The guard first measured the CENTRE of each canopy and reported failure while the wood
    /// was in fact spilling over. *A tree overhangs by its branches, not by its trunk* — so the
    /// reach that matters is the centre plus this.
    /// </remarks>
    internal const float CanopyRadius = 0.20f;

    /// <summary>
    /// ⭐⭐ The trees — <b>and until D337 there were none at all</b>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>A wood was a flat rectangle of <see cref="ForestColour"/>.</b> `DrawTheWoods` draws
    /// animals and berry patches and has never drawn a tree, which the audit answering Joe's
    /// question turned up and which is most of why a forest read as a block.
    /// </para>
    /// <para>
    /// ⛔ <b>Nothing is stored.</b> Every canopy is derived from <see cref="Scramble"/> over the
    /// tile's own coordinates, so it cannot drift out of step with the terrain the way a cached
    /// scatter would — and a tile that is felled simply stops having trees, with no invalidation
    /// to remember. *The same statelessness the animals and the berries already rely on.*
    /// </para>
    /// <para>
    /// ⚠️ <b>Its own salt.</b> Sharing <c>Scramble(x, y)</c> with the animals would put a beast in
    /// the same place as a particular tree pattern for ever, which is the kind of correlation that
    /// reads as a pattern once somebody stares at it.
    /// </para>
    /// <para>
    /// ⛔⛔ <b>AND THE DEPOSITS WITH THEM, AS MESHES, NOT AS CIRCLES (D366).</b> This method walked
    /// the visible tiles and issued a <c>DrawCircle</c> per canopy every frame — the ~5,740
    /// unbatchable polygons D338 measured and fixed for the far view only. Joe: *"not sure whats
    /// happening with the FPS. its really dropping"* — 22 fps near in. The canopies, saplings,
    /// boulders and ore are now fans in tile space, a mesh per <c>ChunkTiles</c>-square chunk, rebuilt only for the
    /// chunks whose terrain changed (`VillageMap.Meshes.cs`); this draws the chunks on screen with
    /// one transform. A young wood is still fewer and smaller marks, so replanting is something the
    /// player can SEE (D221 gave saplings a colour; D337 gave them texture).
    /// </para>
    /// </remarks>
    private void DrawTheTrees(int minX, int maxX, int minY, int maxY)
    {
        // ⭐ The painted deposits (A60) at every zoom, as the painted trees: a mesh a chunk, mipmapped. With the tick off this
        // draws nothing and the discs below are drawn as ever.
        if (_paintedNodes)
        {
            RefreshTheScenery(_world!);
            DrawThePaintedNodes(minX, maxX, minY, maxY);
        }

        if (_pixelsPerTile < TreeZoomFloor)
        {
            return;
        }

        RefreshTheScenery(_world!);
        DrawTheSceneryChunks(minX, maxX, minY, maxY, berries: false);
    }

    /// <summary>
    /// ⭐⭐ The boulders and ore on a seam — <b>the tree treatment for deposits</b> (D347,
    /// Joe: *"give the stone and iron deposits the same treatment we just gave forests and trees,
    /// including showing depletion over time"*).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Nothing drew a deposit</b> — the same hole D337 found for woods. A seam was the
    /// field texture's flat colour with a little grain, so it read as a stain on the ground rather
    /// than as rock standing on it. **Now each seam tile carries a few lumps scattered from a
    /// hash, overhanging the tile the way canopies do**, so an outcrop has a ragged edge and a seam
    /// of five tiles reads as one lumpy body rather than a plus sign.
    /// </para>
    /// <para>
    /// ⭐ <b>Depletion is the seam eroding tile by tile, and it is stateless</b> (Joe's call,
    /// keeping D84: *a spent deposit leaves no scar*). A dug tile is grass, so it simply stops having
    /// lumps, and the heap the digger could not carry sits on it until it is hauled. The player
    /// watches a seam get smaller by watching laborers work it. **Nothing is stored** — the
    /// marks are a function of the tile's coordinates and its terrain, exactly as the trees are.
    /// </para>
    /// <para>
    /// ⚠️ <b>The seam's generated SHAPE is left alone, deliberately.</b> `PaintSeams`
    /// still paints Manhattan diamonds of radius 1 and 2. `InsideTheClump` would not change a
    /// radius-1 seam at all (its integer wobble truncates to zero) and would change a radius-2
    /// seam's tile count by up to a third — which is ore, which is the economy. *The lumps
    /// overhanging by half a tile are what make a five-tile diamond read as a body; the diamond
    /// itself is invisible under them.*
    /// </para>
    /// <para>
    /// ⚠️ Zoom-gated on the same floor as the trees, for the same reason — and since D366 drawn
    /// WITH the trees, in the same chunked mesh (<see cref="DrawTheTrees"/>); this remark is the
    /// design, and <c>LumpsOn</c>/<c>LumpOn</c> below are the scatter the mesh is built from.
    /// </para>
    /// </remarks>
    private static int LumpsOn(GridPos tile, bool stone) =>
        (stone ? 3 : 2) + (int)(Scramble(tile.X + DepositSalt, tile.Y - DepositSalt) % 2);

    /// <summary>
    /// ⭐⭐ Where one lump sits, how big, and how dark — <b>a `static` that knows only
    /// the tile</b>, for D337's reason: determinism is impossible to break rather than asserted.
    /// </summary>
    private static (Vector2 Where, float Size, float Shade) LumpOn(GridPos tile, int which)
    {
        uint spin = Scramble(tile.X + DepositSalt, tile.Y - DepositSalt) >> (which * 6);

        double angle = ((spin % 628) / 100.0) + (which * 2.1);

        // Pushed a little further out than a canopy, because rock does not grow toward the middle
        // of its tile the way a tree does — an outcrop is lumpiest at its edge.
        float spread = CanopyHuddle + ((CanopySpread - CanopyHuddle) * (((spin >> 9) % 100) / 100f));

        var where = new Vector2(
            tile.X + ((float)Math.Cos(angle) * spread),
            tile.Y + ((float)Math.Sin(angle) * spread));

        // Boulders vary more in size than canopies do: a big one and two small ones is a seam.
        float size = 0.12f + (((spin >> 15) % 100) / 100f * 0.14f);

        return (where, size, 0.85f + (((spin >> 21) % 30) / 100f));
    }

    /// <summary>
    /// The deposits overhang their tiles — <b>the same guard the trees have, for the same
    /// property</b> (D347). Measured at the lump's edge, not its centre (D337's lesson).
    /// </summary>
    public string TheDepositsAreScatteredAndOverhang()
    {
        float furthest = 0f;
        int counted = 0;
        int overhanging = 0;

        foreach (GridPos tile in new[]
        {
            new GridPos(0, 0), new GridPos(7, -4), new GridPos(-9, 12),
            new GridPos(31, 24), new GridPos(-3, -17),
        })
        {
            for (int i = 0; i < LumpsOn(tile, stone: true); i++)
            {
                (Vector2 where, float size, float _) = LumpOn(tile, i);

                float reach = new Vector2(where.X - tile.X, where.Y - tile.Y).Length() + size;

                furthest = Mathf.Max(furthest, reach);
                counted++;
                if (reach > 0.5f)
                {
                    overhanging++;
                }
            }
        }

        return overhanging > 0
            ? $"[widths] deposits: ✅ {counted} lumps, {overhanging} overhanging, furthest "
                + $"{furthest:F2} tiles from centre"
            : $"[widths] deposits: ⛔ nothing overhangs — furthest lump is "
                + $"{furthest:F2} tiles, so every seam is still a diamond";
    }

    /// <summary>How many trees stand on one tile.</summary>
    internal static int TreesOn(GridPos tile, bool grown) =>
        grown ? 3 + (int)(Scramble(tile.X + TreeSalt, tile.Y - TreeSalt) % 2) : 2;

    /// <summary>
    /// ⭐⭐ Where one canopy sits and how dark it is — <b>a `static` that knows only
    /// the tile</b>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// ⛔⛔ <b>THE `static` IS THE GUARD, AND IT REPLACED ONE THAT SCORED ZERO (D337).</b>
    /// The probe asserted the scatter was deterministic by computing it twice and comparing —
    /// and **that check could never have failed**, because both passes ran in one call with one
    /// tick. A seed that drifted frame to frame, making a wood shimmer as the camera moved, would
    /// have sailed straight through it.
    /// </para>
    /// <para>
    /// ⭐ <b>So determinism stopped being asserted and became impossible.</b> A static method
    /// taking a tile and an index cannot reach <c>_world.Tick</c>, <c>_alpha</c> or anything else
    /// that moves — *the compiler refuses the bug instead of a test looking for it.* The
    /// probe's job is now the half it can actually check: that the canopies reach past their tile.
    /// </para>
    /// </remarks>
    internal static (Vector2 Where, float Shade) CanopyOn(GridPos tile, int which)
    {
        uint spin = Scramble(tile.X + TreeSalt, tile.Y - TreeSalt) >> (which * 7);

        double angle = ((spin % 628) / 100.0) + (which * 2.4);
        float spread = CanopyHuddle
            + ((CanopySpread - CanopyHuddle) * (((spin >> 9) % 100) / 100f));

        var where = new Vector2(
            tile.X + ((float)Math.Cos(angle) * spread),
            tile.Y + ((float)Math.Sin(angle) * spread));

        // A hair of variation per tree, so a wood is not a field of identical dots.
        return (where, 0.88f + (((spin >> 17) % 24) / 100f));
    }

    /// <summary>
    /// ⭐⭐ Are the trees where they should be? — <b>for the probe</b> (D337).
    /// </summary>
    /// <remarks>
    /// The view has no test project (D11, D160), so the two properties that make the scatter work
    /// are asserted here: it is **deterministic** (the same tile gives the same wood twice, or a
    /// forest would shimmer as the camera moved), and it **overhangs** (a canopy reaches past its
    /// own tile, which is the entire reason a treeline stops looking square).
    /// </remarks>
    public string TheTreesAreScatteredAndOverhang()
    {
        float furthest = 0f;
        int counted = 0;
        int overhanging = 0;

        // A spread of tiles, including negatives, because the valley straddles its own origin.
        foreach (GridPos tile in new[]
        {
            new GridPos(0, 0), new GridPos(7, -4), new GridPos(-9, 12),
            new GridPos(31, 24), new GridPos(-3, -17),
        })
        {
            for (int i = 0; i < TreesOn(tile, grown: true); i++)
            {
                (Vector2 where, float _) = CanopyOn(tile, i);

                // ⭐ THE BRANCHES, NOT THE TRUNK. A canopy centred at 0.45 with a radius of
                // 0.20 has already crossed its tile's edge at 0.5. **The first version of this
                // measured the centre and reported failure while the wood was in fact spilling
                // over.** *Measure the thing that is actually over the line.*
                float reach =
                    new Vector2(where.X - tile.X, where.Y - tile.Y).Length() + CanopyRadius;

                furthest = Mathf.Max(furthest, reach);
                counted++;
                if (reach > 0.5f)
                {
                    overhanging++;
                }
            }
        }

        return overhanging > 0
            ? $"[widths] trees: ✅ {counted} canopies, {overhanging} overhanging, furthest "
                + $"{furthest:F2} tiles from centre"
            : $"[widths] trees: ⛔ nothing overhangs — furthest canopy is "
                + $"{furthest:F2} tiles, so every treeline is still square";
    }

    /// <summary>
    /// ⭐⭐ The whole valley in ONE draw call — <b>and the end of the grid showing
    /// through</b> (D342).
    /// </summary>
    /// <remarks>
    /// <para>
    /// This replaced a loop that issued <b>one <c>DrawRect</c> per non-grass tile</b> — about
    /// 1,830 a frame at full zoom-out — and, far more importantly, it replaced what those
    /// rects <em>looked like</em>: hard axis-aligned squares, which is the *"underlying grid
    /// structure"* Joe could see under the smoothed riverbank.
    /// </para>
    /// <para>
    /// ⚠️ <b>Drawn over the valley's own rect</b>, which spans half a tile beyond the
    /// outermost tile centres on every side — exactly the extent
    /// <see cref="ValleyTexture"/> bakes, so the texture lands on the ground it describes and no
    /// half-tile is owed in either direction. *That seam has now been got wrong once (D338); it
    /// is stated in one place here.*
    /// </para>
    /// </remarks>
    private void DrawTheBakedValley(Rect2 valley)
    {
        _valley.Refresh(_world!);

        if (_valley.Texture is ImageTexture baked)
        {
            DrawTextureRect(baked, valley, tile: false);
        }
    }

    /// <summary>The bake. ⚠️ Not readonly: the watercolour tick swaps it, once, for one that keeps the ground's mix (A25).</summary>
    private ValleyTexture _valley = new();

    // ---------------------------------------------------------------
    //  Desire paths (§2.6, D358, `specs/desire-paths.md §8` slice 2)
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐⭐ The trails — <b>where the village walks, drawn on the ground it has worn</b>
    /// (`DESIGN.md §2.6`, D358).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Without this the whole mechanic is an invisible multiplier</b> — routes bend onto ground
    /// the player cannot see is worn, and walks quicken for a reason nobody can point at. §1.1's
    /// rule is that a mechanic the player cannot see does not exist, and this is the seeing half;
    /// the sim half shipped first only because the suite measures it and a screenshot does not.
    /// </para>
    /// <para>
    /// <b>Gridless in look, on purpose — and the ground is per tile, so the look has to be earned.</b>
    /// A straight diagonal walk treads a STAIRCASE of tiles (the tiles the line crosses), and the
    /// first draft joined each worn tile to its four neighbours and drew that staircase faithfully
    /// — Joe: *"the pathing seems to draw staircase style."* So (D359): a worn tile that is the
    /// corner of an L — two worn arms at right angles and the fourth tile of the square unworn — is
    /// a tile the line only <em>clipped</em>, and it is drawn where the line clipped it: at the
    /// square's shared corner, with the trail running straight through it diagonally. A run of
    /// worn tiles along a row is a straight band; a block of them is a block; a pure diagonal step
    /// with neither off-corner worn is joined diagonally. A third of a tile wide, since a path is a
    /// thing you walk along rather than a thing that covers the ground (Joe: *"-50% line
    /// thickness"*), and **bent round every tile it turns at** (D360, *"more rounded"*): the trail
    /// through a tile is a curve from the midpoint to each joined neighbour with the tile's point as
    /// its control, so a turn is a bend and a run is a line.
    /// </para>
    /// <para>
    /// ⛔ <b>Cached on <see cref="PathWear.Generation"/>, which moves once a season</b>, never
    /// scanned per frame: 9,600 tiles a frame for a handful of paths is exactly the D338 mistake.
    /// The trails therefore update when the season turns — which is also when the ROUTES learn
    /// about them (`specs/desire-paths.md §3.4`), so what the player sees and what the villagers
    /// walk agree.
    /// </para>
    /// <para>
    /// ⛔⛔ <b>AND THE PICTURE IS A MESH BUILT WITH THE COLLECTION, NOT COMMANDS ISSUED A FRAME
    /// (D366).</b> The first three drafts (D358–D360) collected once a season and then drew a
    /// <c>DrawCircle</c> per worn tile and a <c>DrawPolyline</c> per joined pair every frame, with
    /// the L-corner and joining rules recomputed per tile per frame — the D338 mistake by another
    /// door, and Joe's 22 fps over a dense network. <c>BuildTheTrailMesh</c>
    /// (`VillageMap.Meshes.cs`) lays the same discs and bends down once in tile space, a surface
    /// per grade; this method is one <c>CanvasItemAddMesh</c> with the tile→screen transform.
    /// </para>
    /// </remarks>
    private void DrawTrails()
    {
        CollectTheTrailsIfTheyMoved(_world!);

        // ⭐ With the watercolour on, the tracks are painted into the ground instead (A72, `painted-paths.md`).
        if (PathsArePainted)
        {
            HandThePathsOver();
            return;
        }

        if (_trailMesh.GetSurfaceCount() == 0)
        {
            return;
        }

        RenderingServer.CanvasItemAddMesh(GetCanvasItem(), _trailMesh.GetRid(), TileToScreen());
    }

    /// <summary>Half a trail's width, in tiles. A quarter of a tile: a path, not a road.</summary>
    private const float TrailHalfWidth = 0.17f;

    /// <summary>The most a lane's drawn point wanders on each axis, in tiles (D580; on the network's points since D581).</summary>
    /// <remarks>
    /// A point at the middle of its worn ground ± 0.18 on both axes is at most 0.25 out, and with the packed half-width
    /// of 0.17 the ribbon's edge stays on the worn tiles round it. The probe's <c>paths:</c> line holds every point to them.
    /// </remarks>
    internal const float TrailWobble = 0.18f;

    /// <summary>Tiles across one swell of the wander: long enough to read as a curve, short enough to show in a village.</summary>
    private const float TrailWobbleWavelength = 4f;

    /// <summary>Half a lightly worn lane's width — thinner than a packed one (D580).</summary>
    private const float WornTrailHalfWidth = 0.14f;

    /// <summary>How much of its width a dead end keeps at its tip (D580).</summary>
    private const float TrailEndWidthShare = 0.35f;

    /// <summary>Smooth value noise of a point, each axis in [−1, 1], seeded from the valley — the lanes' wander.</summary>
    private Vector2 TrailWander(Vector2 point)
    {
        float u = point.X / TrailWobbleWavelength;
        float v = point.Y / TrailWobbleWavelength;
        return new Vector2(SmoothNoise(u, v, 0UL), SmoothNoise(u, v, 1UL));
    }

    private float SmoothNoise(float u, float v, ulong channel)
    {
        int i = Mathf.FloorToInt(u);
        int j = Mathf.FloorToInt(v);
        float fu = u - i;
        float fv = v - j;
        float su = fu * fu * (3f - (2f * fu));
        float sv = fv * fv * (3f - (2f * fv));
        float top = Mathf.Lerp(LatticeNoise(i, j, channel), LatticeNoise(i + 1, j, channel), su);
        float bottom = Mathf.Lerp(LatticeNoise(i, j + 1, channel), LatticeNoise(i + 1, j + 1, channel), su);
        return Mathf.Lerp(top, bottom, sv);
    }

    /// <summary>A lattice corner's value in [−1, 1]: a splitmix finish over the valley's seed, the corner and the axis.</summary>
    private float LatticeNoise(int i, int j, ulong channel)
    {
        ulong h = _world!.Seed
            ^ unchecked((ulong)(uint)i * 0x9E3779B97F4A7C15UL)
            ^ unchecked((ulong)(uint)j * 0xC2B2AE3D27D4EB4FUL)
            ^ unchecked(channel * 0x165667B19E3779F9UL);
        h ^= h >> 30;
        h = unchecked(h * 0xBF58476D1CE4E5B9UL);
        h ^= h >> 27;
        h = unchecked(h * 0x94D049BB133111EBUL);
        h ^= h >> 31;
        return ((h >> 40) / (float)(1UL << 24) * 2f) - 1f;
    }

    /// <summary>
    /// A tile's trail grade from what the sim says of it: a laid road (W9) or ground the carter's wheels have marked (W11, D1108) is
    /// a packed lane, else the class the routes price. ⭐ His track is drawn as the village's own paths are, from the day his wheels
    /// pass — Joe, of D1107's dark rut lines: <i>"it looks so... ugly"</i>; his pick, the painted path, until the art lane's R2.
    /// Pure, so the probe can pose it.
    /// </summary>
    internal static byte TrailGradeOf(byte paved, byte priceClass, bool wheeled) => paved != 0 || wheeled ? (byte)2 : priceClass;

    /// <summary>The trail grade the last collection gave a tile: 0 grass, 1 worn, 2 packed.</summary>
    private byte TrailGradeAt(GridPos tile)
    {
        SimWorld world = _world!;
        int x = tile.X - world.Map.MinX;
        int y = tile.Y - world.Map.MinY;
        if (x < 0 || x >= world.Map.Width || y < 0 || y >= world.Map.Height)
        {
            return 0;
        }

        return _trailGrade[(y * world.Map.Width) + x];
    }

    /// <summary>
    /// Re-read the paths when the season has turned — and only then (D358; the D338 rule).
    /// </summary>
    private void CollectTheTrailsIfTheyMoved(SimWorld world)
    {
        // ⭐ And when a fence goes up or comes down (D605): the network reads the walls now.
        PathWear paths = world.Paths;
        // ⭐ And when the carter's wheels have marked new ground (W11, D1108) — at most once an in-game day while he drives, so
        // his track fades in behind him rather than waiting for the season's turn, and the network is never rebuilt a tile a tick.
        int day = (int)(world.Tick / (ulong)Math.Max(1, world.Config.TicksPerDay));
        bool wheelsMoved = paths.WheeledTiles != _trailsWheeledAt && day != _trailsWheeledDay;
        bool sameGround = ReferenceEquals(paths, _trailsOf) && paths.Generation == _trailsCollectedAt && world.Zones.WallGeneration == _trailsWallsAt;
        if (sameGround && !wheelsMoved)
        {
            return;
        }

        // ⭐ Only his wheels moved: the painted paths fade the new stretch in over a day, not the season's fade (D1109).
        _pathFadeByWheels = sameGround;

        _trailsWheeledAt = paths.WheeledTiles;
        _trailsWheeledDay = day;

        _trailsOf = paths;
        _trailsCollectedAt = paths.Generation;
        _trailsWallsAt = world.Zones.WallGeneration;
        _trailCollections++;
        _trail.Clear();

        IReadOnlyList<ushort> wear = paths.Tiles;
        if (_trailGrade.Length != wear.Count)
        {
            _trailGrade = new byte[wear.Count];
        }

        // ⭐ THE CLASS THE ROUTES PRICE, NOT THE RAW WEAR (D362). The first draft compared wear to
        // the thresholds, so a lane hovering at the line flickered tile by tile and vanished a
        // season after it was abandoned while the routes still priced it as a path — Joe's dots.
        // The class carries `path_holds_for`: the picture and the walking are the same paths.
        // ⭐ A laid road is a packed lane to the network (W9): the lanes run on through it however its wear has faded beneath.
        for (int i = 0; i < wear.Count; i++)
        {
            byte grade = TrailGradeOf(paths.PavedGradeAt(i), paths.PriceClassAt(i), paths.WheeledAt(i));
            _trailGrade[i] = grade;
            if (grade > 0)
            {
                _trail.Add((paths.PositionOf(i), grade));
            }
        }

        // ⭐ AND THE NETWORK (D581): the worn ground read as its lanes, once a collection — never a frame.
        BuildTheNetwork(world);

        // ⭐ And the picture is built here too, once a season, not once a tile a frame (D366).
        BuildTheTrailMesh();
    }

    /// <summary>
    /// ⭐ The worn ground as a network of lanes (D581, Joe's note 1 — option E): a window round every worn tile, the
    /// buildings and the water nobody walks marked blocked and their grades zeroed, handed to <see cref="TrailNetwork"/>
    /// with the valley's wander.
    /// </summary>
    private void BuildTheNetwork(SimWorld world)
    {
        long started = System.Diagnostics.Stopwatch.GetTimestamp();
        if (_trail.Count == 0)
        {
            _network = TrailNetwork.Empty;
            _networkWindow = (0, 0, 0, 0, System.Array.Empty<byte>(), System.Array.Empty<bool>());
            LastNetworkBuildMs = 0;
            return;
        }

        int minX = int.MaxValue, minY = int.MaxValue, maxX = int.MinValue, maxY = int.MinValue;
        foreach ((GridPos tile, byte _) in _trail)
        {
            minX = Math.Min(minX, tile.X);
            minY = Math.Min(minY, tile.Y);
            maxX = Math.Max(maxX, tile.X);
            maxY = Math.Max(maxY, tile.Y);
        }

        minX -= 2;
        minY -= 2;
        int width = maxX - minX + 5;
        int height = maxY - minY + 5;
        var grade = new byte[width * height];
        var blocked = new bool[width * height];
        var trodden = new bool[width * height];

        // ⭐ AND THE FENCES AND WHICH BUILDING STANDS WHERE (D605): a fence separates two tiles everywhere the network
        // looks, and a building with worn ground beside it gets its doorstep drawn. A building is told apart by the anchor
        // its footprint is known by, numbered in the order the window meets it.
        var walls = new byte[width * height];
        var buildingOf = new int[width * height];
        var numbered = new Dictionary<GridPos, int>();
        var doors = new Dictionary<int, (int Door, int Step)>();
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                var tile = new GridPos(minX + x, minY + y);
                int i = (y * width) + x;
                IReadOnlyList<GridPos> standing = world.FootprintCovering(tile);
                blocked[i] = !world.IsWalkable(tile) || standing.Count > 0;
                grade[i] = blocked[i] ? (byte)0 : TrailGradeAt(tile);
                // ⭐ And whether anyone has stepped there at all (D680): the network bridges a gap only where someone has.
                trodden[i] = !blocked[i] && world.Paths.At(tile) > 0;
                walls[i] = world.Zones.WallsOn(tile);
                if (standing.Count > 0)
                {
                    if (!numbered.TryGetValue(standing[0], out int id))
                    {
                        numbered[standing[0]] = id = numbered.Count + 1;

                        // ⭐ And its door, if it has one in use and both its tiles are in the window (`doors.md §12.5`).
                        if (world.DoorCovering(tile) is Door door
                            && door.Tile.X >= minX && door.Tile.Y >= minY && door.Tile.X < minX + width && door.Tile.Y < minY + height
                            && door.Doorstep.X >= minX && door.Doorstep.Y >= minY && door.Doorstep.X < minX + width && door.Doorstep.Y < minY + height)
                        {
                            doors[id] = (((door.Tile.Y - minY) * width) + door.Tile.X - minX, ((door.Doorstep.Y - minY) * width) + door.Doorstep.X - minX);
                        }
                    }

                    buildingOf[i] = id;
                }
            }
        }

        _network = TrailNetwork.Build(minX, minY, width, height, grade, blocked, trodden, point => TrailWander(point) * TrailWobble, walls, buildingOf, doors);
        _networkWindow = (minX, minY, width, height, grade, blocked);
        LastNetworkBuildMs = (System.Diagnostics.Stopwatch.GetTimestamp() - started) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
    }

    private readonly List<(GridPos Tile, byte Grade)> _trail = new();

    /// <summary>The worn ground as lanes — rebuilt with the collection, drawn by <c>LayTrails</c> (D581).</summary>
    private TrailNetwork _network = TrailNetwork.Empty;

    /// <summary>Where the network's window lay, and its grades — for the probe's <c>paths:</c> line.</summary>
    private (int MinX, int MinY, int Width, int Height, byte[] Shape, bool[] Blocked) _networkWindow =
        (0, 0, 0, 0, System.Array.Empty<byte>(), System.Array.Empty<bool>());

    /// <summary>How long the last network build took, ms (D581).</summary>
    public double LastNetworkBuildMs { get; private set; }
    private byte[] _trailGrade = System.Array.Empty<byte>();
    private PathWear? _trailsOf;

    /// <summary>How many times the trails have been collected — the field overlay's cache key (D512).</summary>
    private int _trailCollections;

    /// <summary>The collection and the ground the field overlay was last built from (D512).</summary>
    private int _fieldTrailsAtCollection = -1;

    private int _fieldTrailsAtTerrain = -1;
    private int _trailsCollectedAt = -1;

    /// <summary>The walls' generation the trails were last read at (D605) — a fence going up redraws the lanes.</summary>
    private int _trailsWallsAt = -1;

    /// <summary>How many tiles were wheeled at the last collection, and the in-game day it was made (W11, D1108).</summary>
    private int _trailsWheeledAt = -1;

    private int _trailsWheeledDay = -1;

    /// <summary>
    /// How trodden every tile is — <b>the wear overlay</b> (D358).
    /// </summary>
    /// <remarks>
    /// <para>
    /// The trails show what has become a path; this shows what is on the way to becoming one — a
    /// wash on every trodden tile, brighter the more it is walked, live rather than cached because
    /// it is off by default and answers an occasional question (*where does everybody go?*). It draws sim state and only sim state: a tile's wear
    /// count is hashed, so a wash here is a fact about the village, never a heatmap of a number
    /// the sim does not hold (D357's rule for overlays).
    /// </para>
    /// <para>
    /// Alpha scales to `path_packed_at`, so a tile at the packed threshold is the full wash and a
    /// lone forager's once-a-season footprint is a whisper. Over the trails and under the zone
    /// washes.
    /// </para>
    /// </remarks>
    private void DrawWear(int minX, int maxX, int minY, int maxY)
    {
        if (!_showWear)
        {
            return;
        }

        SimWorld world = _world!;
        int packedAt = world.Config.PathPackedAt;
        if (packedAt <= 0)
        {
            return;
        }

        for (int y = minY; y <= maxY; y++)
        {
            for (int x = minX; x <= maxX; x++)
            {
                var tile = new GridPos(x, y);
                int wear = world.Paths.At(tile);
                if (wear <= 0)
                {
                    continue;
                }

                float share = Mathf.Clamp(wear / (float)packedAt, 0.08f, 1f);
                DrawRect(TileRect(tile), Lifted(WearWash with { A = WearWash.A * share }, 1f));
            }
        }
    }

    /// <summary>Whether the wear overlay is being drawn (D358).</summary>
    public bool WearShown => _showWear;

    /// <summary>Show or hide the wear overlay — off by default.</summary>
    public void ShowWear(bool shown)
    {
        _showWear = shown;
        QueueRedraw();
    }

    private bool _showWear;

    /// <summary>
    /// ⭐ A lane worn through a field is drawn over it (D512) — <b>a probe line</b>, posed, because the
    /// probe's valley has no farm: three worn tiles are sown for a moment, the overlay must draw all
    /// three, and once the ground is put back it must draw none of them.
    /// </summary>
    public string ALaneThroughAFieldIsDrawn()
    {
        SimWorld world = _world!;
        CollectTheTrailsIfTheyMoved(world);

        // Pose it: three worn tiles of the lanes `TheTrailsLieOnTheGround` laid, sown for a moment.
        var posed = new List<(GridPos Tile, Terrain Was)>();
        for (int i = 0; i < _trail.Count && posed.Count < 3; i++)
        {
            GridPos tile = _trail[i].Tile;
            Terrain was = world.Map.TerrainAt(tile);
            if (was == Terrain.Grass && world.SetTerrain(tile, Terrain.Sown))
            {
                posed.Add((tile, was));
            }
        }

        BuildTheFieldTrailMesh();
        int drawn = 0;
        foreach ((GridPos tile, _) in posed)
        {
            drawn += _fieldTrailTiles.Contains(new Vector2I(tile.X, tile.Y)) ? 1 : 0;
        }

        int vertices = FieldTrailVertices;

        // And back as it was — the field goes, and so does its overlay.
        foreach ((GridPos tile, Terrain was) in posed)
        {
            world.SetTerrain(tile, was);
        }

        BuildTheFieldTrailMesh();
        int left = 0;
        foreach ((GridPos tile, _) in posed)
        {
            left += _fieldTrailTiles.Contains(new Vector2I(tile.X, tile.Y)) ? 1 : 0;
        }

        if (posed.Count == 0)
        {
            return "[widths] field lanes: ⛔ no worn grass to pose a field on — this proves nothing";
        }

        return drawn == posed.Count && vertices > 0 && left == 0
            ? $"[widths] field lanes: ✅ a lane worn through {posed.Count} sown tiles is drawn over the field ({vertices} vertices), and goes with it"
            : $"[widths] field lanes: ⛔ {drawn} of {posed.Count} sown tiles under a worn lane drew over the field ({vertices} vertices; {left} still drawn after the field went)";
    }

    /// <summary>
    /// ⭐ The network reads the shapes the village wears as lanes (D581) — <b>a probe line on shapes drawn by hand</b>,
    /// handed straight to <see cref="TrailNetwork"/>: no valley, no posing, every rule asked of the shape it is for.
    /// </summary>
    /// <remarks>
    /// <c>w</c> worn, <c>p</c> packed, <c>B</c> blocked (a building or water), anything else bare ground. No wander, so a
    /// lane's place is the rule's alone; one shape is built twice with the wander, to show the same input draws the same.
    /// </remarks>
    public string TheTrailNetworkReadsTheShapes()
    {
        var faults = new List<string>();

        // A row: one lane, on its row, ending in two dead ends.
        TrailNetwork row = Shape("wwwwwwwww");
        if (row.Lanes.Count != 1 || !row.Lanes[0].StartsAtADeadEnd || !row.Lanes[0].EndsAtADeadEnd || Furthest(row, p => Mathf.Abs(p.Y)) > 0.01f)
        {
            faults.Add($"a row is {row.Lanes.Count} lanes, not one on its row");
        }

        // A long staircase — what a diagonal walk treads: one lane, near its diagonal.
        TrailNetwork stair = Shape(
            "ww.....",
            ".ww....",
            "..ww...",
            "...ww..",
            "....ww.",
            ".....ww");
        if (stair.Lanes.Count != 1 || Furthest(stair, p => Mathf.Abs(p.Y - (p.X - 0.5f)) / Mathf.Sqrt2) > 0.5f)
        {
            faults.Add($"a staircase is {stair.Lanes.Count} lanes, or strays from its diagonal by {Furthest(stair, p => Mathf.Abs(p.Y - (p.X - 0.5f)) / Mathf.Sqrt2):F2}");
        }

        // ⭐⭐ DRAWN TO ITS ENDS, AND STRAIGHT (A529; Joe: "looks like theres some staircasing happening with paths occasionally").
        // The stair above passed while nine tenths of it were gone: the thinning ate its free end back, and a lane that is not
        // there strays from nothing. Asked of it both ways up: every worn tile has a lane by it, and the lane hardly turns.
        string[] down = { "ww.....", ".ww....", "..ww...", "...ww..", "....ww.", ".....ww" };
        foreach ((string way, string[] rows) in new[] { ("down", down), ("up", down.Reverse().ToArray()), ("leftward", down.Select(r => new string(r.Reverse().ToArray())).ToArray()) })
        {
            TrailNetwork slant = Shape(rows);
            (int unlaned, float turned) = (BareOfALane(slant, rows, 0, 99), TurnedOn(slant, _ => true));
            if (unlaned > 0 || turned > 45f || slant.Lanes.Count != 1)
            {
                faults.Add($"a staircase {way} draws {slant.Lanes.Count} lanes, leaves {unlaned} of its worn tiles with none by them and turns {turned:F0}° in all");
            }
        }

        // A shallower slant, three steps along to one down: the line its tiles' middles make is a ripple, and is drawn out of it.
        string[] shallow = { "www............", "..wwww.........", ".....wwww......", "........wwww...", "...........wwww" };
        TrailNetwork gentle = Shape(shallow);
        (int bareOfGentle, float turnedOnGentle) = (BareOfALane(gentle, shallow, 0, 99), TurnedOn(gentle, _ => true));
        if (bareOfGentle > 0 || turnedOnGentle > 9f)
        {
            faults.Add($"a slant of three along to one down turns {turnedOnGentle:F0}° in all and leaves {bareOfGentle} of its worn tiles with no lane by them");
        }

        // ⭐⭐ JOE'S OWN PATH (A529, `elderwood-oak-ash-50`, Fall Year 7 — worn ground, huts and river as the game read them): an
        // even slant two tiles wide from his houses down to the fishing hut was drawn as two S-bends and a square corner.
        string[] elderwood =
        {
            "...........B222B.2...",
            "............2BwB.2...",
            "...........22.w..2...",
            "..........22..www2...",
            ".........22B....t2...",
            "........22......BB...",
            ".......t2.......BB...",
            ".......22............",
            "......22.............",
            ".....22........B.....",
            "B..BB22.......BBB....",
            "B..BBBB..B...BBBBB.B.",
            "BB.BBBBBBBBBBBBBBBBBB",
        };
        string[] hisSlant = elderwood.Select(r => r.Replace('2', 'p')).ToArray();
        TrailNetwork toTheHut = Shape(hisSlant);
        int bareOfIt = BareOfALane(toTheHut, hisSlant, 0, 12);
        float turnedOnIt = TurnedOn(toTheHut, point => point.X < 11.5f && point.Y is > 2f and < 8.2f);
        if (bareOfIt > 0 || turnedOnIt > 70f || OnTheBuildings(toTheHut, hisSlant) > 0)
        {
            faults.Add($"Joe's own path to the fishing hut turns {turnedOnIt:F0}° on its way down a straight slant, leaves {bareOfIt} worn tiles with no lane by them, or is drawn on a building ({OnTheBuildings(toTheHut, hisSlant)})");
        }

        // A two-wide corridor: one lane down its middle (D415's rule, kept).
        TrailNetwork corridor = Shape("wwwww", "wwwww");
        if (corridor.Lanes.Count != 1 || Furthest(corridor, p => Mathf.Abs(p.Y - 0.5f)) > 0.26f)
        {
            faults.Add($"a 2×5 corridor is {corridor.Lanes.Count} lanes, or off its midline by {Furthest(corridor, p => Mathf.Abs(p.Y - 0.5f)):F2}");
        }

        // ⭐ A LADDER — two lanes a tile apart, walks crossing between them (Joe's screenshots): one lane down the middle.
        // Its gap is trodden ('t') by the walks across it, which is what makes it a ladder (D680).
        TrailNetwork ladder = Shape(
            "wwwwwwwwww",
            "wtttwttttw",
            "wwwwwwwwww");
        if (ladder.Lanes.Count > 3 || Furthest(ladder, p => Mathf.Abs(p.Y - 1f)) > 0.6f || ladder.BridgedTiles == 0)
        {
            faults.Add($"a ladder draws as {ladder.Lanes.Count} lanes up to {Furthest(ladder, p => Mathf.Abs(p.Y - 1f)):F2} off its middle — rails and rungs, not one lane");
        }

        // ⭐ A RING ROUND A HUT (Joe's # knots): one closed loop, never on the hut.
        TrailNetwork ring = Shape(
            "wwww",
            "wBBw",
            "wBBw",
            "wwww");
        int onTheHut = OnTheBuildings(ring, "wwww", "wBBw", "wBBw", "wwww");
        // ⚠️ One closed loop, and since D607 a spur from it to the hut's wall besides — the loop is drawn on its own
        // tiles' middles, a tile off the wall, so it goes round the hut without touching it.
        if (ring.Lanes.Count(lane => lane.Closed) != 1 || ring.Lanes.Count > 2 || onTheHut > 0)
        {
            faults.Add($"a ring round a hut is {ring.Lanes.Count} lanes ({ring.Lanes.Count(lane => lane.Closed)} closed), {onTheHut} samples on the hut");
        }

        // ⛔ AND ROUND A ONE-TILE BUILDING (D582, Joe's screenshot: a lane drawn straight across a small store). A ring
        // round one tile is where tidying the line's corners and smoothing it pulled the loop onto the building; and a
        // lane passing one with worn ground on three sides of it must go round, not through.
        string[] small = { "www", "wBw", "www" };
        TrailNetwork smallRing = Shape(small);
        int onTheStore = OnTheBuildings(smallRing, small);
        if (smallRing.Lanes.Count != 1 || !smallRing.Lanes[0].Closed || onTheStore > 0)
        {
            faults.Add($"a ring round a one-tile building is {smallRing.Lanes.Count} lanes with {onTheStore} samples on the building");
        }

        string[] past = { "wwwwwww", "..wBw..", "..www.." };
        TrailNetwork passing = Shape(past);
        int acrossIt = OnTheBuildings(passing, past);
        if (acrossIt > 0 || passing.CutSteps > 0)
        {
            faults.Add($"a lane past a one-tile building is drawn across it ({acrossIt} samples on it) or cut at its walls ({passing.CutSteps})");
        }

        // ⭐⭐ JOE'S OWN VILLAGE (D583, `thornfield-crow-birch-49`, Spring Year 9 — worn ground and footprints as the game
        // read them): the lane from the south-west passes a one-tile store inside a ring of worn ground. D582 cut it at the
        // store's walls (Joe: "the path should go around the building"); it goes round now, on the worn ground, uncut.
        string[] thornfield =
        {
            "...BBBBBBBBBBB......B",
            ".....BBBBBBB.........",
            "......BBBBpp.........",
            "..BB....BB.p.........",
            ".........p.p...BB..B.",
            "..BB..BBwppppppppppB.",
            "......BBBpppp........",
            "......BwBwwBpB.......",
            "....pppppppppB.......",
            "..wpppp..............",
            ".wwwBB...............",
            ".wwwBB...............",
            ".....................",
        };
        TrailNetwork village = Shape(thornfield);
        int onHisStores = OnTheBuildings(village, thornfield);
        if (onHisStores > 0 || village.CutSteps > 0)
        {
            faults.Add($"Joe's village draws {onHisStores} samples across a building and cuts {village.CutSteps} steps at a wall");
        }

        // And where the only way round is ground nobody wore, the lane still goes round — not across, not cut.
        string[] bare = { "...w...", "wwwBwww", "......." };
        TrailNetwork unworn = Shape(bare);
        if (OnTheBuildings(unworn, bare) > 0 || unworn.CutSteps > 0)
        {
            faults.Add($"a lane whose only way round a building is bare ground crosses it ({OnTheBuildings(unworn, bare)} samples) or is cut ({unworn.CutSteps} cuts)");
        }

        // A packed hub with four lanes out: a junction and its spokes — lines, never a fill.
        TrailNetwork hub = Shape(
            "....w....",
            "....w....",
            "..ppppp..",
            "..ppppp..",
            "wwppppppw",
            "..ppppp..",
            "..ppppp..",
            "....w....",
            "....w....");
        if (hub.Junctions.Count == 0 || hub.Lanes.Count < 4 || hub.Lanes.Count > 8)
        {
            faults.Add($"a packed hub with four lanes out reads as {hub.Lanes.Count} lanes and {hub.Junctions.Count} junctions");
        }

        // A lane with a bulge of wear beside it — feet straying round a doorstep — is one lane: the bulge thins to a stub,
        // and a stub off a junction is the thinning's, not a lane anybody walked.
        TrailNetwork bulge = Shape(
            "wwwwwwwwwww",
            "....www....",
            "....www....");
        if (bulge.Lanes.Count != 1 || bulge.Junctions.Count != 0)
        {
            faults.Add($"a lane with a bulge beside it reads as {bulge.Lanes.Count} lanes and {bulge.Junctions.Count} junctions, not one lane");
        }

        // ⛔ A short lane up to a door, off a lane, is a lane — not a stub to prune (Joe's own village, D581: the lane to a
        // store's door was cut by the first draft). Three lanes meet at the junction, and one of them reaches the door.
        TrailNetwork door = Shape(
            "....B....",
            "....w....",
            "....w....",
            "wwwwwwwww");
        // ⚠️ At least three since D605: the lane's end is placed on the middle of its two worn tiles, half a tile back from
        // the doorstep, so a doorstep is drawn on from it to the wall — the door reached at 0.6 where it stopped at 1.5.
        float reaches = door.Lanes.SelectMany(lane => lane.Points).Select(point => point.Y).DefaultIfEmpty(9f).Min();
        if (door.Lanes.Count < 3 || door.Junctions.Count != 1 || reaches > 1.75f)
        {
            faults.Add($"a short lane up to a door reads as {door.Lanes.Count} lanes and {door.Junctions.Count} junctions, reaching row {reaches:F2} (the door is row 0)");
        }

        // Two lanes two tiles apart stay two; and lanes a tile apart with a building between are not joined across it.
        TrailNetwork apart = Shape("wwwwwwww", "........", "........", "wwwwwwww");
        TrailNetwork walled = Shape("wwwwwwww", "BBBBBBBB", "wwwwwwww");
        if (apart.Lanes.Count != 2 || apart.BridgedTiles != 0)
        {
            faults.Add($"two lanes two tiles apart drew as {apart.Lanes.Count} ({apart.BridgedTiles} gap tiles bridged)");
        }

        // ⭐ TWO LANES A TILE APART THAT NOBODY CROSSES BETWEEN STAY TWO (D680, Joe's Fernhollow): two packed lanes either side
        // of a column nobody had ever stepped on were bridged, thinned and drawn as one lane down that column — a tile from
        // where anyone walked. The gap is bridged only where it is trodden; this shape, with its gap 't', is the ladder above.
        TrailNetwork uncrossed = Shape("wwwwwwww", "........", "wwwwwwww");
        if (uncrossed.Lanes.Count != 2 || uncrossed.BridgedTiles != 0 || Nearest(uncrossed, p => Mathf.Abs(p.Y - 1f)) < 0.6f)
        {
            faults.Add($"two lanes a tile apart that nobody crosses between drew as {uncrossed.Lanes.Count} ({uncrossed.BridgedTiles} gap tiles bridged, a point {Nearest(uncrossed, p => Mathf.Abs(p.Y - 1f)):F2} from the untrodden middle)");
        }

        // ⚠️ Two lanes and, since D607, one spur to the building's wall — never a lane across it or a bridge over it.
        if (walled.Lanes.Count < 2 || walled.Lanes.Count > 3 || walled.BridgedTiles != 0 || OnTheBuildings(walled, "wwwwwwww", "BBBBBBBB", "wwwwwwww") > 0)
        {
            faults.Add($"two lanes with a building between drew as {walled.Lanes.Count} ({walled.BridgedTiles} bridged across it)");
        }

        // A lone 2×2 of wear — which thinning erases whole — still draws.
        TrailNetwork patch = Shape("ww", "ww");
        if (patch.Lanes.Count == 0)
        {
            faults.Add("a lone 2×2 of wear drew nothing — the thinning erased it");
        }

        // ⛔ A FENCE IS A WALL TO THE DRAWING TOO (D605, Joe: a path "going through a house fence"). Two lanes worn either side
        // of a fence — a yard's edge against a lane — stay two, and nothing is drawn across it; with a gate in the fence
        // the two may join, only through the gate.
        var fence = Enumerable.Range(0, 9).Select(x => (x, 0, 0, 1)).ToArray();
        TrailNetwork fenced = ShapeWith(false, new[] { "wwwwwwwww", "wwwwwwwww" }, fence);
        int throughTheFence = AcrossTheFences(fenced, fence);
        if (fenced.Lanes.Count < 2 || throughTheFence > 0)
        {
            faults.Add($"two lanes either side of a fence draw as {fenced.Lanes.Count} with {throughTheFence} steps through the fence");
        }

        var gated = fence.Where(f => f.Item1 != 4).ToArray();
        TrailNetwork withAGate = ShapeWith(false, new[] { "wwwwwwwww", "wwwwwwwww" }, gated);
        if (AcrossTheFences(withAGate, gated) > 0)
        {
            faults.Add($"lanes either side of a fence with a gate cross it {AcrossTheFences(withAGate, gated)} times away from the gate");
        }

        // ⛔ A PLAZA IS NOT A STAR (D605, Joe: "doesn't look organic"): a packed square with six lanes into it was one junction
        // where all six met. Each lane stops where it arrives and the arrivals are joined by a tree on the square's worn
        // ground — no junction of five or more, and still one network.
        string[] square =
        {
            "..w...w..",
            "..w...w..",
            "..ppppp..",
            "wwppppp..",
            "..pppppww",
            "..ppppp..",
            "..ppppp..",
            "...w.w...",
            "...w.w...",
        };
        TrailNetwork plazaNetwork = Shape(square);
        int mostMeeting = MostLanesAtOneJunction(plazaNetwork);
        int pieces = Pieces(plazaNetwork);
        if (mostMeeting >= 5 || pieces != 1)
        {
            faults.Add($"a packed square with six lanes in draws {mostMeeting} lanes meeting at one junction in {pieces} pieces");
        }

        // ⭐⭐ AND JOE'S OWN SQUARE (D605, `willowdale-dove-flint-67`, Spring Year 71 — worn ground, footprints and fences as
        // the game read them): seventeen lanes met at one point here. The hand-drawn square above thins to a small cross and
        // could not tell (its red check scored zero); this one is the star he saw.
        string[] willow =
        {
            "BBpBBp..........",
            "ppppBpB......B..",
            "p.pppp.......w.w",
            "p.pppp.......pBp",
            "pppppppppppppppp",
            "p.BBppppBBBBppBB",
            "p....pppwppppp..",
            "p....BppBpBBpppp",
            "p....BppBppppppp",
            "pww...pppp.BBppB",
            "B.wwwwppBB.BBpp.",
            ".......pBBppppp.",
        };
        (int, int, int, int)[] willowFences =
        {
            (0, 5, 1, 0), (0, 6, 1, 0), (1, 6, 0, 1), (1, 7, 1, 0), (1, 10, 1, 0), (1, 11, 1, 0), (2, 6, 0, 1), (2, 7, 0, 1),
            (2, 8, 1, 0), (2, 9, 1, 0), (3, 6, 0, 1), (3, 6, 1, 0), (3, 9, 0, 1), (4, 5, 0, 1), (4, 9, 0, 1), (5, 6, 1, 0),
            (5, 9, 0, 1), (5, 9, 1, 0), (14, 10, 1, 0), (14, 11, 1, 0),
        };
        TrailNetwork hisSquare = ShapeWith(false, willow, willowFences);
        int mostOnHisSquare = MostLanesAtOneJunction(hisSquare);
        if (mostOnHisSquare >= 5 || OnTheBuildings(hisSquare, willow) > 0 || AcrossTheFences(hisSquare, willowFences) > 0)
        {
            faults.Add($"Joe's own square draws {mostOnHisSquare} lanes meeting at one junction, {OnTheBuildings(hisSquare, willow)} samples on a building and {AcrossTheFences(hisSquare, willowFences)} steps through a fence");
        }

        // ⭐ A DOORSTEP IS DRAWN (D605, Joe: "we're missing some of the shorter sections of pathways to-and-from entrances").
        // A lane passing a tile off a building, its doorstep worn wide: the thinning folds the doorstep into the lane, and
        // the lane must still reach the building's wall.
        string[] doorway = { "....B....", "...www...", "wwwwwwwww" };
        TrailNetwork toTheDoor = Shape(doorway);
        float nearestToTheDoor = toTheDoor.Lanes.SelectMany(lane => lane.Points).Select(point => point.DistanceTo(new Vector2(4f, 0f))).DefaultIfEmpty(9f).Min();
        if (nearestToTheDoor > 0.7f)
        {
            faults.Add($"a lane a tile off a building comes no nearer its wall than {nearestToTheDoor:F2} of its centre");
        }

        // ⭐ A SPUR TO A WALL THE LANE ONLY PASSES (D607, Joe: "paths not connecting to building entrances"): a lane down
        // the next row, its own tile's middle a tile from the building — it goes by, so a spur is drawn up to the wall.
        string[] byTheWall = { "....B....", "wwwwwwwww" };
        TrailNetwork passingBy = Shape(byTheWall);
        float spurReaches = passingBy.Lanes.SelectMany(lane => lane.Points).Select(point => point.DistanceTo(new Vector2(4f, 0f))).DefaultIfEmpty(9f).Min();
        if (spurReaches > 0.6f || OnTheBuildings(passingBy, byTheWall) > 0)
        {
            faults.Add($"a lane passing a building comes no nearer its wall than {spurReaches:F2} of its centre, or is drawn on it");
        }

        // ⭐ THE SPUR LANDS ON THE DOOR (`doors.md §12.5`): lanes passing a tile off on both sides of a building a row long
        // (a whole row, so the ground either side is not bridged into one), its door opening south from its middle. With no
        // door the spur goes to the first wall found, at its north-west end; with one it goes to the doorstep.
        string[] eitherSide = { "wwwwwwwww", "BBBBBBBBB", "wwwwwwwww" };
        TrailNetwork throughTheDoor = ShapeWith(false, eitherSide, null, (4, 1, 0, 1));
        int atTheDoor = throughTheDoor.Lanes.SelectMany(lane => lane.Points).Count(point => point.DistanceTo(new Vector2(4f, 1.55f)) <= 0.3f);
        int atTheBack = throughTheDoor.Lanes.SelectMany(lane => lane.Points).Count(point => point.DistanceTo(new Vector2(4f, 0.45f)) <= 0.3f);
        if (atTheDoor == 0 || atTheBack > 0 || OnTheBuildings(throughTheDoor, eitherSide) > 0)
        {
            faults.Add($"a building whose door opens south is spurred {atTheDoor} times at its door and {atTheBack} at its back");
        }

        // ⭐ A RING ROUND ONE BUILDING KEEPS ITS BUSIER SIDE (D607, Joe's call). JOE'S OWN RING (`oakhaven-ash-otter-53`, Y60:
        // worn ground, footprints and fences round the smithy's corner as the game read them), its left side posed only
        // worn so the busier side is the right: the right is drawn beside the building, the left is not. ⚠️ A ring drawn
        // by hand thinned to one arc and never formed (D607's first two red checks scored zero) — this one is his.
        string[] hisRing =
        {
            "pppppBBp..",
            "pppppppppp",
            "pppppppppp",
            "BB.w.BpBB.",
            "...w.BpBBp",
            "...w..p...",
            "ppppppp...",
            "Bp.BBBpp..",
            "B.BBBBBpBB",
        };
        (int, int, int, int)[] hisRingFences = { (0, 5, 0, 1), (1, 5, 0, 1), (2, 2, 0, 1), (2, 3, 1, 0), (2, 4, 1, 0), (2, 5, 0, 1), (2, 5, 1, 0) };
        TrailNetwork aroundIt = ShapeWith(false, hisRing, hisRingFences);
        bool quieterDrawn = aroundIt.Lanes.SelectMany(lane => lane.Points).Any(point => Mathf.Abs(point.X - 3f) < 0.35f && point.Y > 3.2f && point.Y < 4.8f);
        bool busierDrawn = aroundIt.Lanes.SelectMany(lane => lane.Points).Any(point => Mathf.Abs(point.X - 6f) < 0.35f && point.Y > 3.2f && point.Y < 4.8f);
        if (quieterDrawn || !busierDrawn || aroundIt.RingsOpened == 0)
        {
            faults.Add($"Joe's ring round the smithy's corner draws its quieter side ({quieterDrawn}), loses its busier one ({!busierDrawn}), or opened none ({aroundIt.RingsOpened})");
        }

        // The same shape twice, with the valley's wander, draws the same.
        TrailNetwork once = Wandering("wwwwwwwwwwww", "w.........w.", "wwwwwwwwwwww");
        TrailNetwork twice = Wandering("wwwwwwwwwwww", "w.........w.", "wwwwwwwwwwww");
        bool same = once.Lanes.Count == twice.Lanes.Count;
        for (int l = 0; same && l < once.Lanes.Count; l++)
        {
            same = once.Lanes[l].Points.AsSpan().SequenceEqual(twice.Lanes[l].Points);
        }

        if (!same)
        {
            faults.Add("the same shape drew two different ways");
        }

        return faults.Count == 0
            ? "[widths] trails: ✅ the network reads a row, a staircase and a corridor as one lane each, a ladder as one lane, two lanes nobody crosses between as two, "
                + $"a ring round a hut as one loop off the hut, a packed hub as {hub.Lanes.Count} spokes and {hub.Junctions.Count} junction; two lanes apart or walled "
                + "stay two; a short lane up to a door stays; a lane past a one-tile store, and Joe's own village, go round it uncut; "
                + $"lanes either side of a fence stay {fenced.Lanes.Count} and cross it only at its gate; a packed square with six lanes in "
                + $"meets at most {mostMeeting} at a junction, in one piece, and Joe's own square (seventeen once) at most {mostOnHisSquare}; "
                + $"a doorstep is drawn to {nearestToTheDoor:F2} of the wall's tile, and a spur from a lane only passing to {spurReaches:F2}; "
                + "a ring round one store keeps its busier side; a spur lands on the door, not the first wall found; "
                + $"a staircase every way up, and Joe's own path to the fishing hut ({turnedOnIt:F0}° of turning down it), drawn to their ends and straight; "
                + "a lone 2×2 draws; the same shape draws the same"
            : $"[widths] trails: ⛔ {string.Join("; ", faults)}";

        // How many worn tiles of the given columns have no drawn lane within three quarters of a tile of their middle (A529).
        static int BareOfALane(TrailNetwork network, string[] rows, int fromColumn, int toColumn)
        {
            int bare = 0;
            for (int y = 0; y < rows.Length; y++)
            {
                for (int x = fromColumn; x <= Math.Min(toColumn, rows[y].Length - 1); x++)
                {
                    var middle = new Vector2(x, y);
                    bare += rows[y][x] is 'w' or 'p'
                        && !network.Lanes.Any(lane => Enumerable.Range(1, lane.Points.Length - 1).Any(k =>
                            Geometry2D.GetClosestPointToSegment(middle, lane.Points[k - 1], lane.Points[k]).DistanceTo(middle) <= 0.75f)) ? 1 : 0;
                }
            }

            return bare;
        }

        // How far the drawn lanes turn in all, in degrees, at the points asked about: a straight lane hardly does, a drawn
        // staircase turns ninety at every step (A529).
        static float TurnedOn(TrailNetwork network, Func<Vector2, bool> at)
        {
            float turned = 0f;
            foreach (TrailNetwork.Lane lane in network.Lanes)
            {
                for (int k = 1; k + 1 < lane.Points.Length; k++)
                {
                    Vector2 here = lane.Points[k] - lane.Points[k - 1], next = lane.Points[k + 1] - lane.Points[k];
                    turned += at(lane.Points[k]) && here.LengthSquared() > 1e-6f && next.LengthSquared() > 1e-6f ? Mathf.RadToDeg(Mathf.Abs(here.AngleTo(next))) : 0f;
                }
            }

            return turned;
        }

        TrailNetwork Shape(params string[] rows) => ShapeWith(false, rows, null);

        TrailNetwork Wandering(params string[] rows) => ShapeWith(true, rows, null);

        // ⭐ Every shape is built as the game builds it (D605): its buildings told apart (each block of B one building, for
        // the doorsteps), and — where a case gives them — walls between tiles, as (x, y) and the step across the wall.
        TrailNetwork ShapeWith(bool wander, string[] rows, (int X, int Y, int DX, int DY)[]? fences, (int X, int Y, int DX, int DY)? door = null)
        {
            int width = rows[0].Length + 2;
            int height = rows.Length + 2;
            var grade = new byte[width * height];
            var blocked = new bool[width * height];
            var trodden = new bool[width * height];
            var buildingOf = new int[width * height];
            for (int y = 0; y < rows.Length; y++)
            {
                for (int x = 0; x < rows[y].Length; x++)
                {
                    int i = ((y + 1) * width) + x + 1;
                    grade[i] = rows[y][x] switch { 'w' => (byte)1, 'p' => (byte)2, _ => (byte)0 };
                    blocked[i] = rows[y][x] == 'B';
                    // ⭐ 't' is grass someone has stepped on (D680): worn ground is trodden too; '.' is ground nobody has crossed.
                    trodden[i] = rows[y][x] is 'w' or 'p' or 't';
                }
            }

            int buildings = 0;
            for (int s = 0; s < width * height; s++)
            {
                if (!blocked[s] || buildingOf[s] != 0)
                {
                    continue;
                }

                buildingOf[s] = ++buildings;
                var queue = new Queue<int>();
                queue.Enqueue(s);
                while (queue.Count > 0)
                {
                    int i = queue.Dequeue();
                    foreach (int next in new[] { i - 1, i + 1, i - width, i + width })
                    {
                        if (next >= 0 && next < width * height && blocked[next] && buildingOf[next] == 0)
                        {
                            buildingOf[next] = buildings;
                            queue.Enqueue(next);
                        }
                    }
                }
            }

            byte[]? walls = null;
            if (fences is not null)
            {
                walls = new byte[width * height];
                foreach ((int fx, int fy, int dx, int dy) in fences)
                {
                    int from = ((fy + 1) * width) + fx + 1, to = ((fy + dy + 1) * width) + fx + dx + 1;
                    walls[from] |= WallBit(dx, dy);
                    walls[to] |= WallBit(-dx, -dy);
                }
            }

            // ⭐ A door, where a case gives one (`doors.md §12.5`): the building on (x, y), opening one step (dx, dy).
            Dictionary<int, (int Door, int Step)>? doors = null;
            if (door is { } d)
            {
                int on = ((d.Y + 1) * width) + d.X + 1, step = ((d.Y + d.DY + 1) * width) + d.X + d.DX + 1;
                doors = new Dictionary<int, (int Door, int Step)> { [buildingOf[on]] = (on, step) };
            }

            return TrailNetwork.Build(-1, -1, width, height, grade, blocked, trodden, wander ? point => TrailWander(point) * TrailWobble : null, walls, buildingOf, doors);

            static byte WallBit(int dx, int dy) => (dx, dy) switch { (0, -1) => 1, (1, 0) => 2, (0, 1) => 4, (-1, 0) => 8, _ => 0 };
        }

        // How many drawn steps cross one of the given walls — every quarter-tile along each step, a tile change across a
        // walled edge (D605).
        static int AcrossTheFences(TrailNetwork network, (int X, int Y, int DX, int DY)[] fences)
        {
            var walled = new HashSet<(int, int, int, int)>();
            foreach ((int x, int y, int dx, int dy) in fences)
            {
                walled.Add((x, y, x + dx, y + dy));
                walled.Add((x + dx, y + dy, x, y));
            }

            int across = 0;
            foreach (TrailNetwork.Lane lane in network.Lanes)
            {
                int segments = lane.Closed ? lane.Points.Length : lane.Points.Length - 1;
                for (int k = 0; k < segments; k++)
                {
                    Vector2 a = lane.Points[k], b = lane.Points[(k + 1) % lane.Points.Length];
                    int px = Mathf.RoundToInt(a.X), py = Mathf.RoundToInt(a.Y);
                    for (int q = 1; q <= 8; q++)
                    {
                        Vector2 at = a.Lerp(b, q / 8f);
                        int x = Mathf.RoundToInt(at.X), y = Mathf.RoundToInt(at.Y);
                        bool firstAcross = walled.Contains((px, py, x, py)) || walled.Contains((x, py, x, y));
                        bool firstDown = walled.Contains((px, py, px, y)) || walled.Contains((px, y, x, y));
                        if ((x != px || y != py) && firstAcross && firstDown)
                        {
                            across++;
                        }

                        px = x;
                        py = y;
                    }
                }
            }

            return across;
        }

        // Every point of every lane, and every quarter-step along the line between two — on a building's tile (D582: a
        // probe that asked the points could not see the line between them).
        static int OnTheBuildings(TrailNetwork network, params string[] rows)
        {
            int on = 0;
            foreach (TrailNetwork.Lane lane in network.Lanes)
            {
                int segments = lane.Closed ? lane.Points.Length : lane.Points.Length - 1;
                for (int k = 0; k < Math.Max(1, segments); k++)
                {
                    Vector2 a = lane.Points[k];
                    Vector2 b = lane.Points[Math.Min(lane.Points.Length - 1, k + 1) % lane.Points.Length];
                    if (lane.Closed)
                    {
                        b = lane.Points[(k + 1) % lane.Points.Length];
                    }

                    for (int q = 0; q < 4; q++)
                    {
                        Vector2 at = a.Lerp(b, q / 4f);
                        int x = Mathf.RoundToInt(at.X), y = Mathf.RoundToInt(at.Y);
                        on += y >= 0 && y < rows.Length && x >= 0 && x < rows[y].Length && rows[y][x] == 'B' ? 1 : 0;
                    }
                }
            }

            return on;
        }

        // The most lane ends at any one junction (D605).
        static int MostLanesAtOneJunction(TrailNetwork network)
        {
            int most = 0;
            foreach ((Vector2 at, byte _) in network.Junctions)
            {
                int meeting = 0;
                foreach (TrailNetwork.Lane lane in network.Lanes)
                {
                    meeting += lane.Points[0].DistanceTo(at) < 0.01f ? 1 : 0;
                    meeting += !lane.Closed && lane.Points[^1].DistanceTo(at) < 0.01f ? 1 : 0;
                }

                most = Math.Max(most, meeting);
            }

            return most;
        }

        // How many separate pieces the lanes make, joined where one's end is another's end (D605).
        static int Pieces(TrailNetwork network)
        {
            int count = network.Lanes.Count;
            var root = Enumerable.Range(0, count).ToArray();
            for (int a = 0; a < count; a++)
            {
                for (int b = a + 1; b < count; b++)
                {
                    Vector2[] p = network.Lanes[a].Points, q = network.Lanes[b].Points;
                    if (new[] { p[0], p[^1] }.Any(e => e.DistanceTo(q[0]) < 0.05f || e.DistanceTo(q[^1]) < 0.05f))
                    {
                        root[Find(a)] = Find(b);
                    }
                }
            }

            return Enumerable.Range(0, count).Select(Find).Distinct().Count();

            int Find(int i) => root[i] == i ? i : root[i] = Find(root[i]);
        }

        static float Nearest(TrailNetwork network, Func<Vector2, float> off)
        {
            float best = float.MaxValue;
            foreach (TrailNetwork.Lane lane in network.Lanes)
            {
                foreach (Vector2 point in lane.Points)
                {
                    best = Mathf.Min(best, off(point));
                }
            }

            return best;
        }

        static float Furthest(TrailNetwork network, Func<Vector2, float> off)
        {
            float worst = 0f;
            foreach (TrailNetwork.Lane lane in network.Lanes)
            {
                foreach (Vector2 point in lane.Points)
                {
                    worst = Mathf.Max(worst, off(point));
                }
            }

            return worst;
        }
    }

    /// <summary>
    /// ⭐ The valley's own network draws on its own worn ground (D581) — <b>a probe line on the collected trails</b>. The
    /// probe's valley is the unattended cold start and has nobody walking (D143), so a few lanes are trodden by hand first
    /// if nothing is worn: a row, a staircase, a packed 3×3 and a corridor, handed over as a season would.
    /// </summary>
    public string TheTrailsLieOnTheGround()
    {
        SimWorld world = _world!;

        // ⚠️ NOT "NOTHING TRODDEN" (D1216): asked that way, a valley with a few lightly trodden tiles and none worn laid nothing,
        // passed this line on "0 worn tiles" and left the field-lanes line nothing to pose — the laborers' claim took the probe
        // valley's last 4 worn tiles. What is asked is whether any lane would be drawn.
        CollectTheTrailsIfTheyMoved(world);
        if (_trail.Count == 0)
        {
            GridPos from = world.Map.FoundingSite;
            for (int i = 0; i < 9; i++)
            {
                world.Paths.Tread(new GridPos(from.X + i, from.Y), i < 3 ? world.Config.PathPackedAt : world.Config.PathWornAt);
            }

            for (int k = 0; k < 6; k++)
            {
                world.Paths.Tread(new GridPos(from.X + 12 + k, from.Y + k), world.Config.PathWornAt);
                world.Paths.Tread(new GridPos(from.X + 13 + k, from.Y + k), world.Config.PathWornAt);
            }

            for (int dy = 0; dy < 3; dy++)
            {
                for (int dx = 0; dx < 3; dx++)
                {
                    world.Paths.Tread(new GridPos(from.X + 5 + dx, from.Y + 6 + dy), world.Config.PathPackedAt);
                }
            }

            for (int dy = 0; dy < 2; dy++)
            {
                for (int dx = 0; dx < 5; dx++)
                {
                    world.Paths.Tread(new GridPos(from.X + dx, from.Y + 11 + dy), world.Config.PathWornAt);
                }
            }

            // And a lane worn INTO a building — feet cross the footprint they leave (D383) — which the network must stop
            // at the wall: a building is never drawn on.
            GridPos? inside = null;
            for (int r = 0; r < 30 && inside is null; r++)
            {
                for (int dy = -r; dy <= r && inside is null; dy++)
                {
                    for (int dx = -r; dx <= r && inside is null; dx++)
                    {
                        var tile = new GridPos(from.X + dx, from.Y + dy);
                        if (world.FootprintCovering(tile).Count > 0)
                        {
                            inside = tile;
                        }
                    }
                }
            }

            if (inside is GridPos door)
            {
                for (int k = 0; k < 4; k++)
                {
                    world.Paths.Tread(new GridPos(door.X - k, door.Y), world.Config.PathWornAt);
                }
            }

            world.Paths.Decay(0);
        }

        CollectTheTrailsIfTheyMoved(world);
        var faults = new List<string>();

        // The collected grades are the sim's.
        int adrift = 0;
        int packed = 0;
        foreach ((GridPos tile, byte grade) in _trail)
        {
            packed += grade == 2 ? 1 : 0;
            int wear = world.Paths.At(tile);
            byte truth = wear >= world.Config.PathPackedAt ? (byte)2 : wear >= world.Config.PathWornAt ? (byte)1 : (byte)0;
            adrift += truth == grade ? 0 : 1;
        }

        if (adrift > 0)
        {
            faults.Add($"{adrift} collected trail tiles disagree with the sim's wear");
        }

        // Every point the network draws stands on its shape — worn ground or a bridged gap — never on a building or water.
        (int minX, int minY, int width, int height, byte[] shape, bool[] blocked) = _networkWindow;
        int offTheGround = 0;
        int onABuilding = 0;
        int points = 0;
        foreach (TrailNetwork.Lane lane in _network.Lanes)
        {
            foreach (Vector2 point in lane.Points)
            {
                points++;
                int x = Mathf.RoundToInt(point.X) - minX;
                int y = Mathf.RoundToInt(point.Y) - minY;
                if (x < 0 || y < 0 || x >= width || y >= height)
                {
                    offTheGround++;
                    continue;
                }

                bool nearWorn = false;
                for (int dy = -1; dy <= 1 && !nearWorn; dy++)
                {
                    for (int dx = -1; dx <= 1 && !nearWorn; dx++)
                    {
                        int nx = x + dx, ny = y + dy;
                        nearWorn = nx >= 0 && ny >= 0 && nx < width && ny < height && shape[(ny * width) + nx] > 0;
                    }
                }

                offTheGround += nearWorn ? 0 : 1;
            }

            // ⛔ And the line between the points (D582): a probe that asked the points could not see a lane drawn across a
            // one-tile store. Every quarter-step of every step.
            int steps = lane.Closed ? lane.Points.Length : lane.Points.Length - 1;
            for (int k = 0; k < steps; k++)
            {
                for (int q = 0; q < 4; q++)
                {
                    Vector2 at = lane.Points[k].Lerp(lane.Points[(k + 1) % lane.Points.Length], q / 4f);
                    int x = Mathf.RoundToInt(at.X) - minX;
                    int y = Mathf.RoundToInt(at.Y) - minY;
                    onABuilding += x >= 0 && y >= 0 && x < width && y < height && blocked[(y * width) + x] ? 1 : 0;
                }
            }
        }

        if (onABuilding > 0 || offTheGround > 0)
        {
            faults.Add($"{onABuilding} samples of the lanes on a building or water, {offTheGround} of {points} points away from any worn ground");
        }

        // And the mesh is laid from the network: a lone-point lane or a junction lays a disc centred on its point, and
        // every lane lays vertices; an empty mesh over a non-empty network draws nothing.
        if (_network.Lanes.Count > 0 && (_trailMesh.GetSurfaceCount() == 0 || TrailVerticesWorn == 0))
        {
            faults.Add($"{_network.Lanes.Count} lanes in the network and nothing meshed");
        }

        return faults.Count == 0
            ? $"[widths] paths: ✅ {_trail.Count} worn tiles ({packed} packed) read as {_network.Lanes.Count} lanes and "
                + $"{_network.Junctions.Count} junctions ({_network.BridgedTiles} gaps bridged), every point on worn ground and no line across "
                + $"a building; built in {LastNetworkBuildMs:F2}ms, meshed as {TrailVerticesWorn} worn and {TrailVerticesPacked} "
                + $"packed vertices in {LastTrailBuildMs:F2}ms"
            : $"[widths] paths: ⛔ {string.Join("; ", faults)}";
    }

    /// <summary>
    /// ⭐⭐ Ground the village has WORKED — <b>a farm's field is its paint, filled along the
    /// paint's own curve</b> (D342, D352).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>The valley is a field; the fields are not.</b> Everything natural comes out of
    /// <see cref="ValleyTexture"/> as the level set of a continuous field; a farm's field is
    /// man-made and is drawn as what the player painted. D342 drew it as one square per ploughed
    /// tile and argued a field's edges are straight; then the paint went to quarter-tiles and a
    /// smooth curve (D336, D345) and a round field became a staircase with a curve drawn round
    /// it. Joe: *"the brush itself is round, but it still paints in 'staircase' — I want a fully
    /// round plot the same radius as the paintbrush."*
    /// </para>
    /// <para>
    /// ⭐ So the field is the cached fill of the farm's cells, split by stage
    /// (<c>TraceTheZonesIfTheyMoved</c>): bare earth, sown, ripe, each traced and filled exactly the
    /// way the wash is, so the field and the paint cannot disagree at the edge. The furrows and
    /// the stalks are still per tile, and land only on a painted quarter, so nothing sticks out.
    /// A whole-tile field is exactly the squares it was.
    /// </para>
    /// </remarks>
    private void DrawWorkedGround(int minX, int maxX, int minY, int maxY)
    {
        // ⭐ With the painted crops the fields are drawn on their own layer behind the map, the worn tracks cut out of the
        // crop so the valley's painted track shows through (A126, Joe: "the paths on/in crop fields need to be given the
        // proper styling like the rest of the paths in the game"). Laid when the map draws, from the same cached fills.
        bool onTheirLayer = FieldsOnTheirLayer;
        if (onTheirLayer)
        {
            _fieldsLayer!.QueueRedraw();
        }

        for (int i = 0; i < _fieldFills.Count && !onTheirLayer; i++)
        {
            (Terrain stage, byte crop, Vector2[] triangles, Vector2[] uvs, int[] indices) = _fieldFills[i];
            var onScreen = new Vector2[triangles.Length];
            for (int p = 0; p < triangles.Length; p++)
            {
                onScreen[p] = ToScreen(triangles[p]);
            }

            // ⭐ The painted crops with the watercolour on (A61): the stage's painting, world-anchored; a crop or stage
            // with no painting, and the tick off, the flat fill as ever.
            if (_paintedCrops && (LayThePaintedCrop(GetCanvasItem(), stage, crop, onScreen, uvs, indices) || LayThePaintedFloor(GetCanvasItem(), stage, onScreen, uvs, indices)))
            {
                continue;
            }

            DrawTriangles(onScreen, FillColourOf(stage));
        }

        if (_paintedCrops && !onTheirLayer)
        {
            LayTheDryYear(GetCanvasItem());
            DrawTheFieldsEdgesAndSnow(GetCanvasItem());
        }

        // ⭐ A LANE WORN THROUGH THE WHEAT IS SEEN (D512, Joe: "so should villagers walking through
        // fields") — over the fill and under the stalks. Rebuilt only when the trails were
        // re-collected or the ground changed, never a frame (D338).
        int terrainNow = _world!.TerrainGeneration;
        // ⭐ And laid in the painted track's sand with the watercolour on (A72), so a lane is one colour across a field's edge.
        if (_fieldTrailsAtCollection != _trailCollections || _fieldTrailsAtTerrain != terrainNow || _fieldTrailsPainted != PathsArePainted)
        {
            _fieldTrailsAtCollection = _trailCollections;
            _fieldTrailsAtTerrain = terrainNow;
            _fieldTrailsPainted = PathsArePainted;
            BuildTheFieldTrailMesh();
        }

        // ⛔ Not over the fields' layer when the tracks are painted (A126): the crop is cut there and the painted track shows;
        // this flat lane over it was the pale band Joe saw.
        if (_fieldTrailMesh.GetSurfaceCount() > 0 && !(onTheirLayer && PathsArePainted))
        {
            RenderingServer.CanvasItemAddMesh(GetCanvasItem(), _fieldTrailMesh.GetRid(), TileToScreen());
        }

        // The painted crops carry their own shoots, stalks and furrows (A61): the per-tile marks are the flat look's.
        if (_paintedCrops || _pixelsPerTile < TreeZoomFloor)
        {
            return;
        }

        GeneratedMap map = _world!.Map;
        ZoneMap zones = _world.Zones;

        for (int y = minY; y <= maxY; y++)
        {
            for (int x = minX; x <= maxX; x++)
            {
                var tile = new GridPos(x, y);
                Terrain terrain = map.TerrainAt(tile);

                if (terrain is not (Terrain.Field or Terrain.Sown or Terrain.Ripe))
                {
                    continue;
                }

                // One byte answers "whole, edge, or unpainted" before any quarter is asked about
                // (D338's lesson: the counts were already there).
                int painted = zones.WorkGroundSubTilesOn(tile);
                ushort quarters = painted == 0 || painted == SubTile.PerWholeTile
                    ? AllQuarters
                    : PaintedQuartersOf(zones, tile);

                Stalks(tile, terrain, quarters);
            }
        }
    }

    /// <summary>A worked-ground fill's colour — a field by its stage, a worked face by its spoil (D461).</summary>
    private static Color FillColourOf(Terrain stage) => stage switch
    {
        Terrain.Rock => QuarryFloor,
        Terrain.IronDeposit => MineFloor,
        _ => ColourOf(stage),
    };

    /// <summary>Every one of a tile's sixteen quarters, as the mask <see cref="PaintedQuartersOf"/> returns.</summary>
    private const ushort AllQuarters = 0xFFFF;

    /// <summary>Which of a tile's sixteen quarters carry work-ground paint — bit <c>qy * 4 + qx</c>.</summary>
    private ushort PaintedQuartersOf(ZoneMap zones, GridPos tile)
    {
        ushort mask = 0;
        for (int qy = 0; qy < SubTile.PerTile; qy++)
        {
            for (int qx = 0; qx < SubTile.PerTile; qx++)
            {
                int index = IndexOfSub(zones, SubTile.Of(tile, qx, qy));
                if (index >= 0 && zones.WorkGroundSub[index] != 0)
                {
                    mask |= (ushort)(1 << ((qy * SubTile.PerTile) + qx));
                }
            }
        }

        return mask;
    }

    /// <summary>Which quarter of its tile a point at offset (<paramref name="dx"/>, <paramref name="dy"/>) from the centre falls in — bit index into the mask.</summary>
    private static int QuarterOf(float dx, float dy)
    {
        int qx = Mathf.Clamp(Mathf.FloorToInt((dx + 0.5f) * SubTile.PerTile), 0, SubTile.PerTile - 1);
        int qy = Mathf.Clamp(Mathf.FloorToInt((dy + 0.5f) * SubTile.PerTile), 0, SubTile.PerTile - 1);
        return (qy * SubTile.PerTile) + qx;
    }

    /// <summary>Salt for the field scatter, so a field and a wood on one tile never share a layout.</summary>
    private const int FieldSalt = 3271;

    /// <summary>
    /// ⭐⭐ What a field is doing, drawn on it — <b>the tree treatment for the farm</b>
    /// (D349, Joe: *"same with farming"*).
    /// </summary>
    /// <remarks>
    /// <para>
    /// A field was a flat rectangle in one of three colours. Now a bare field carries furrows, a
    /// sown one sparse green shoots, and a ripe one dense stalks **in the wheat chip's colour**, so
    /// the map and the Overview agree about what wheat looks like and a player reads the season off
    /// the ground.
    /// </para>
    /// <para>
    /// ⛔ <b>NOTHING OVERHANGS, AND THAT IS THE OPPOSITE OF THE TREES ON PURPOSE.</b> A
    /// canopy spills over its tile because a treeline is ragged; a field's edge is a fence line and
    /// the bake already keeps worked ground square by intent. Every mark stays inside its tile, and
    /// the probe asserts that rather than its opposite.
    /// </para>
    /// <para>
    /// ⭐ Stateless, from the tile's coordinates and its terrain — the same statelessness
    /// as the canopies and the boulders. `StalkOn` is a `static` for D337's reason.
    /// </para>
    /// </remarks>
    private void Stalks(GridPos tile, Terrain terrain, ushort quarters)
    {
        if (terrain == Terrain.Field)
        {
            // Three furrows across the tile, a shade darker than the earth — ⭐ and on an edge tile
            // only across the painted quarters (D351), each run of them as one line.
            Color furrow = FieldColour with { R = FieldColour.R * 0.8f, G = FieldColour.G * 0.8f, B = FieldColour.B * 0.8f };
            float width = Mathf.Max(1f, _pixelsPerTile * 0.04f);
            const float Quarter = 1f / SubTile.PerTile;

            for (int row = 0; row < 3; row++)
            {
                float dy = -0.3f + (row * 0.3f);
                float y = tile.Y + dy;
                int qy = QuarterOf(0f, dy) / SubTile.PerTile;

                int qx = 0;
                while (qx < SubTile.PerTile)
                {
                    if ((quarters & (1 << ((qy * SubTile.PerTile) + qx))) == 0)
                    {
                        qx++;
                        continue;
                    }

                    int from = qx;
                    while (qx < SubTile.PerTile && (quarters & (1 << ((qy * SubTile.PerTile) + qx))) != 0)
                    {
                        qx++;
                    }

                    // Inset 0.08 from the tile's own edge, as before; a cut at a painted quarter's
                    // edge runs right to it, because the paint does.
                    float left = from == 0 ? -0.42f : -0.5f + (from * Quarter);
                    float right = qx == SubTile.PerTile ? 0.42f : -0.5f + (qx * Quarter);
                    DrawLine(
                        ToScreen(new Vector2(tile.X + left, y)),
                        ToScreen(new Vector2(tile.X + right, y)),
                        furrow,
                        width);
                }
            }

            return;
        }

        bool ripe = terrain == Terrain.Ripe;
        // ⭐ The ripe stalks in the crop's own good's colour (W7): wheat gold, barley a paler straw — the flat look every crop
        // keeps until it has paintings (`painted-crops.md §4`), so a barley field is never drawn as wheat.
        Color stalk = ripe
            ? GoodsPalette.ColourOf(_world?.Crops[_world.Map.CropAt(tile)]?.Yields ?? Goods.Wheat)
            : SownColour with { G = SownColour.G * 1.35f };
        float tall = ripe ? 0.16f : 0.08f;

        for (int i = 0; i < StalksOn(tile, ripe); i++)
        {
            Vector2 foot = StalkOn(tile, i);

            // ⛔ The TIP as well as the foot (D360). A tile painted only in its bottom quarter-row has
            // the fence a quarter above the foot, and a stalk 0.16 tall with only its foot checked
            // stood up through it — Joe's *"sowing on the edge of the boundary"* screenshot.
            if (!StalkStands(tile, foot, tall, quarters))
            {
                continue;
            }

            DrawLine(
                ToScreen(foot),
                ToScreen(new Vector2(foot.X, foot.Y - tall)),
                stalk,
                Mathf.Max(1f, _pixelsPerTile * (ripe ? 0.05f : 0.035f)));
        }
    }

    /// <summary>Whether a stalk's foot AND tip both land on painted quarters of its tile (D360).</summary>
    private static bool StalkStands(GridPos tile, Vector2 foot, float tall, ushort quarters) =>
        (quarters & (1 << QuarterOf(foot.X - tile.X, foot.Y - tile.Y))) != 0
        && (quarters & (1 << QuarterOf(foot.X - tile.X, foot.Y - tall - tile.Y))) != 0;

    /// <summary>How many stalks stand on one tile: sparse shoots, dense grain.</summary>
    private static int StalksOn(GridPos tile, bool ripe) =>
        (ripe ? 10 : 5) + (int)(Scramble(tile.X + FieldSalt, tile.Y - FieldSalt) % 3);

    /// <summary>
    /// Where one stalk's foot is — <b>inside the tile, always</b>. A `static` of the tile alone.
    /// </summary>
    private static Vector2 StalkOn(GridPos tile, int which)
    {
        uint spin = Scramble(tile.X + FieldSalt + (which * 131), tile.Y - FieldSalt - (which * 173));

        // Within ±0.38 of the centre on both axes, so a stalk 0.16 tall stays under the top
        // edge and the widest foot stays inside the side.
        float dx = (((spin % 1000) / 1000f) - 0.5f) * 0.76f;
        float dy = ((((spin >> 10) % 1000) / 1000f) - 0.5f) * 0.6f + 0.08f;

        return new Vector2(tile.X + dx, tile.Y + dy);
    }

    /// <summary>
    /// The fields' marks stay inside their tiles — <b>the guard the trees have, inverted</b>
    /// (D349). A stalk measured at its tip, not its foot (D337's lesson).
    /// </summary>
    public string TheFieldsStayInsideTheirFences()
    {
        float furthest = 0f;
        int counted = 0;

        foreach (GridPos tile in new[]
        {
            new GridPos(0, 0), new GridPos(7, -4), new GridPos(-9, 12),
            new GridPos(31, 24), new GridPos(-3, -17),
        })
        {
            for (int i = 0; i < StalksOn(tile, ripe: true); i++)
            {
                Vector2 foot = StalkOn(tile, i);
                Vector2 tip = new(foot.X, foot.Y - 0.16f);

                float reach = Mathf.Max(
                    Mathf.Max(Mathf.Abs(foot.X - tile.X), Mathf.Abs(foot.Y - tile.Y)),
                    Mathf.Max(Mathf.Abs(tip.X - tile.X), Mathf.Abs(tip.Y - tile.Y)));

                furthest = Mathf.Max(furthest, reach);
                counted++;
            }
        }

        // ⭐ And on a tile painted only in its bottom quarter-row, no stalk that stands has a tip
        // above that row (D360) — the fence runs a quarter above the foot there.
        const ushort bottomRow = 0xF000;
        int standing = 0;
        int through = 0;
        foreach (GridPos tile in new[] { new GridPos(0, 0), new GridPos(7, -4), new GridPos(-9, 12) })
        {
            // Ripe grain (0.16) and sown shoots (0.08): a quarter-row tile carries no grain tall
            // enough to stand inside it, and a few shoots — both are the honest picture.
            foreach (float tall in new[] { 0.16f, 0.08f })
            {
                for (int i = 0; i < StalksOn(tile, ripe: tall > 0.1f); i++)
                {
                    Vector2 foot = StalkOn(tile, i);
                    if (!StalkStands(tile, foot, tall, bottomRow))
                    {
                        continue;
                    }

                    standing++;
                    if (foot.Y - tall - tile.Y < 0.25f)
                    {
                        through++;
                    }
                }
            }
        }

        if (through > 0)
        {
            return $"[widths] fields: ⛔ {through} of {standing} stalks on a quarter-row tile stand up through the fence";
        }

        return furthest < 0.5f
            ? $"[widths] fields: ✅ {counted} stalks, all inside their tile, furthest "
                + $"{furthest:F2} from centre; on a quarter-row tile {standing} stand and none through the fence"
            : $"[widths] fields: ⛔ a stalk reaches {furthest:F2} from its tile's centre — "
                + "past the fence, and a field's edge is a fence";
    }

    /// <summary>What a kind of ground is drawn as.</summary>
    /// <remarks>
    /// <b>Every arm is reached now, and the one that used to be dead is the busiest</b> (D342).
    /// <c>DrawTerrain</c> skipped grass because grass was the background it drew over;
    /// <see cref="ValleyTexture"/> paints every pixel of the valley, so <c>Terrain.Grass</c> is
    /// asked for more often than anything else. *The arm existed anyway — for the minimap,
    /// which bakes every tile for the same reason — and a <c>_ =></c> falling through to
    /// woodland would have painted the whole valley as forest.*
    /// </remarks>
    internal static Color ColourOf(Terrain terrain) => terrain switch
    {
        Terrain.Water => WaterColour,
        Terrain.Rock => RockColour,
        Terrain.IronDeposit => IronColour,
        Terrain.Sapling => SaplingColour,
        Terrain.Grass => Ground,
        Terrain.Field => FieldColour,
        Terrain.Sown => SownColour,
        Terrain.Ripe => RipeColour,

        // ⭐ 7C's fruit trees — STAND-INS until the art lane draws the orchard (`orchards-bees.md §8`): a tended green, and in fruit a
        // russet one, each apart from the wood's in hue as the field's stages are.
        Terrain.Orchard => OrchardColour,
        Terrain.Fruiting => FruitingColour,
        _ => ForestColour,
    };

    // `GroundColour` was deleted (D159); `BeyondColour` and `BuildingColour` went with the minimap that borrowed them (D1379).
    internal static Color DwellingColour => HomeColour;

    internal static Color StoreColour => GranaryColour;

    // ⭐ FOUR MORE, FOR THE BUILD BAR'S DRAWN ICONS (`specs/build-bar.md §4`). Same reason as
    // the four above and as `GoodsPalette`: a mark on the bar and a building in the valley
    // meaning different colours would be two facts rather than one. `BuildingGlyph` is the only
    // caller, and it borrows from here rather than restating a hex — which is the one thing
    // `TradeGlyph` did not do, and the reason its colours can drift from the map's.
    internal static Color StoreTone => WarehouseColour;

    internal static Color MarketTone => MarketColour;

    internal static Color LibraryTone => LibraryColour;

    internal static Color CivicTone => TownHallColour;

    internal static Color TimberTone => TreeColour;

    internal static Color FieldTone => FieldColour;

    internal static Color WaterTone => FisheryColour;

    internal static Color StoneTone => RockColour;

    internal static Color WellTone => WellColour;

    internal static Color IronTone => IronColour;

    /// <summary>
    /// A line from where somebody lives to where they work.
    /// </summary>
    /// <remarks>
    /// The visual counterpart of <see cref="Villager.JobReason"/>. The sentence says
    /// <em>"took work at the western thicket — 6 tiles from home; the tree stand was
    /// nearer at 2, but the village has all the woodcutters it needs"</em>; the line
    /// says the same thing at a glance, and makes a bad allocation visible as a route
    /// crossing straight past a nearer site.
    /// </remarks>
    private void DrawRoutes()
    {
        if (_detail == MapDetail.Off)
        {
            return;
        }

        SimWorld world = _world!;

        for (int i = 0; i < world.Villagers.Count; i++)
        {
            Villager villager = world.Villagers[i];
            if (!villager.Alive || !villager.HasJob || !InScope(villager.Id))
            {
                continue;
            }

            Workplace? workplace = world.FindWorkplace(villager.WorkplaceId);
            if (workplace is null)
            {
                continue;
            }

            Color colour = ColourOf(workplace.Kind);
            bool selected = villager.Id == _selectedVillagerId;

            // From where they LIVE (D511): a farmhand resting at the steading still commutes from home.
            DrawLine(
                ToScreen(world.HomePlaceOf(villager)),
                ToScreen(workplace.Position),
                Lifted(colour with { A = selected ? 0.75f : 0.3f }, 1f),
                selected ? 2f : 1f);
        }
    }

    /// <summary>
    /// A construction site's shape on screen and its colours — the one place they are worked out, for its solid draw in
    /// <see cref="DrawWorkplaces"/> and its dashes over the painted canopy (A53, <see cref="DrawTheSitesThroughTheCanopy"/>).
    /// </summary>
    internal (Vector2 Centre, float Wide, float Deep, ushort Facing, Color Fill, Color Edge) SiteShapeOf(SimWorld world, Workplace workplace)
    {
        ConstructionSite site = workplace.Construction!;
        Vector2 centre = ToScreen(workplace.Position);

        // ⛔⛔ THE SITE SHOWS THE GROUND IT WILL TAKE, TURNED THE WAY IT WAS PLACED (D324,
        // Joe: *"presently it only shows 1 square during the construction phase (and it is
        // the default orientation, not the rotated/placed orientation)"*). D321 gave a site
        // its extent and facing in the SIM and D320 taught only the FINISHED branch to draw
        // them — so a longhouse was a three-tile ghost, a one-tile square for the years it
        // took to build, and a three-tile building at the end.
        // ⭐ **The site is the moment the footprint matters MOST**, because it is the last
        // point at which there is still time to move it.
        float wide = workplace.ExtentWidth * 0.8f;
        float deep = workplace.ExtentHeight * 0.8f;
        ushort facing = workplace.Facing.Raw;

        // ⭐ A BRIDGE'S SITE SHOWS THE WHOLE SPAN IT WILL LAY, bank to bank, filling from the near
        // bank as it is built (D546) — not the one tile of bank its builders stand on.
        if (site.BridgeTo is Point far)
        {
            // The quad's own bottom is its second end, so it is laid far → near: the band fills from
            // the bottom, and the deck grows out from where its builders stand.
            (centre, deep, facing) = LineAsAQuad(far, workplace.Position);
            wide = BridgeWidth;
        }

        // ⭐⭐ A DEMOLITION DRAINS WHERE A CONSTRUCTION FILLS, which is *"reverse
        // construction"* said in the one place the player is actually looking (Joe,
        // 2026-08-26). A building marked to come down starts full and empties as the crew
        // work — so **"how far along is it?" reads the same way in both directions**, and a
        // marked house is obvious the moment you unpaint the ground under it.
        bool pullingDown = site.Demolishing;

        // ⭐ A SITE WAITING FOR ITS GROUND TO BE CLEARED IS DRAWN IN THE CLEARING'S COLOUR
        // (D350). Its own harvest mark (D100) is deliberately not traced as a zone — a lone
        // marked tile rounded into a circle beside a free-placed hut read as a mistake (Joe)
        // — so the building carries the message instead: orange until the trees are gone,
        // then the site's own grey. Asked of every tile it covers (B5, D497): the far half
        // of a house is marked and waited on too, so it stays orange until that tree is down.
        bool groundIsBusy = !pullingDown && !world.FootprintIsClear(workplace);
        Color fill = pullingDown
            ? DemolishColour
            : groundIsBusy ? HarvestColour with { A = 1f } : SiteColour;
        Color edge = pullingDown ? DemolishEdge : groundIsBusy ? HarvestEdge : SiteEdge;
        return (centre, wide, deep, facing, fill, edge);
    }

    /// <summary>
    /// ⭐ <b>Every building site's outline, dashed, over the painted canopy</b> (A53, Joe: <i>"can we still show a 'dashed
    /// lined' version of construction placements 'under' the canopies so the user can see building placement?"</i>) —
    /// the sites the trees would hide, as <see cref="SiteShapeOf"/> gives them: the turned footprint and the site's own
    /// edge colour. Empty unless the canopy is over the village (the watercolour and the trees both on).
    /// </summary>
    /// <remarks>
    /// A house's rebuild (D722) is a site on the house's ground and comes through too. ⚠️ Dashed edges are also a fallen-in
    /// building (D556), in the building's colour; these are in the site colours no finished building uses
    /// (<c>tree-sprites.md §2</c>).
    /// </remarks>
    internal System.Collections.Generic.List<(Vector2[] Outline, Color Edge)> SitesThroughTheCanopy() =>
        _world is SimWorld world ? SitesThroughTheCanopy(world) : new();

    /// <summary><see cref="SitesThroughTheCanopy()"/> of a given world — the probe asks it of a spare valley (D726).</summary>
    internal System.Collections.Generic.List<(Vector2[] Outline, Color Edge)> SitesThroughTheCanopy(SimWorld world)
    {
        var sites = new System.Collections.Generic.List<(Vector2[] Outline, Color Edge)>();
        if (!(_paintedTrees && _treesShown))
        {
            return sites;
        }

        foreach (Workplace workplace in world.Workplaces)
        {
            // A385: nor a rebuild while the fire still burns on it — faded in as it goes out (A386).
            // A627: nor a bridge's with no tree near it.
            float left = workplace.Construction is null || IsAPaintedRoadSite(workplace) || IsABridgeSiteInTheOpen(world, workplace) ? 0f : TheFireLeavesTheSite(workplace);
            if (left > 0f)
            {
                (Vector2 centre, float wide, float deep, ushort facing, Color _, Color edge) = SiteShapeOf(world, workplace);
                sites.Add((FootprintQuad(centre, wide, deep, facing), edge with { A = edge.A * left }));
            }
        }

        // ⭐ A free building waiting on its ground comes through too (D726): it is exactly the building marked in the woods.
        foreach ((Vector2 centre, float wide, float deep, ushort facing) in FreeBuildingsWaitingOf(world))
        {
            sites.Add((FootprintQuad(centre, wide, deep, facing), HarvestEdge));
        }

        return sites;
    }

    /// <summary>
    /// ⭐ <b>Every free building waiting on its ground, as the map draws it</b> (D726, the 🐞 Joe found playing the art,
    /// A36: <i>"i placed a builder's hut (at an angle) and the construction outline isn't showing"</i>) — its turned
    /// footprint, 0.8 of its extent each way like every site, centred on the point it was marked at.
    /// </summary>
    /// <remarks>
    /// A builder's hut or a stockpile costs nothing, so it is never a <see cref="ConstructionSite"/> (D96, D108): marked on
    /// wooded ground it waits in <see cref="SimWorld.BuildingsWaiting"/> until the last of its tiles is cleared, and the
    /// map drew only the felling mark. It is drawn as a costed site whose ground is busy is drawn (D350): the clearing's orange,
    /// with nothing filled in, since there is no work to show. By definition its ground is busy — the moment it is clear
    /// it stands. No door: a door is the building's, and there is no building yet.
    /// </remarks>
    internal System.Collections.Generic.List<(Vector2 Centre, float Wide, float Deep, ushort Facing)> FreeBuildingsWaitingOf(SimWorld world)
    {
        var shapes = new System.Collections.Generic.List<(Vector2 Centre, float Wide, float Deep, ushort Facing)>(world.BuildingsWaiting.Count);
        foreach ((Point position, BuildingKind kind, Angle facing) in world.BuildingsWaiting)
        {
            (int width, int height) = world.ExtentOf(kind);
            shapes.Add((ToScreen(position), width * 0.8f, height * 0.8f, facing.Raw));
        }

        return shapes;
    }

    /// <summary>The dashes of <see cref="SitesThroughTheCanopy()"/>, drawn straight after the canopy (A53).</summary>
    private void DrawTheSitesThroughTheCanopy()
    {
        foreach ((Vector2[] outline, Color edge) in SitesThroughTheCanopy())
        {
            for (int i = 0; i < 4; i++)
            {
                DrawDashedLine(outline[i], outline[(i + 1) % 4], AtNight(edge), 2f, Mathf.Max(3f, _pixelsPerTile * 0.15f));
            }
        }
    }

    private void DrawWorkplaces()
    {
        SimWorld world = _world!;
        int selectedWorkplace = world.FindVillager(_selectedVillagerId)?.WorkplaceId ?? 0;
        _rebuildDrawn = null;

        for (int i = 0; i < world.Workplaces.Count; i++)
        {
            Workplace workplace = world.Workplaces[i];
            Vector2 centre = ToScreen(workplace.Position);
            Color colour = ColourOf(workplace.Kind);

            // ⭐ A HOUSE'S REBUILD IS DRAWN BY THE HOUSE (D722): it stands on the house's own ground, and the house is drawn
            // after the sites — so the new walls rise over the old in `DrawHomes`, never hidden under them. Picked up from
            // this walk, which is made anyway, rather than looked for again.
            if (workplace.Construction is { RebuildsHome: true })
            {
                _rebuildDrawn = workplace;
                continue;
            }

            // ⛔ THE CATCHMENT RING IS GONE WITH THE CATCHMENT. It drew *"how far it is
            // reasonable to come from"* as a faint circle — the fence made visible rather
            // than merely enforced — and there is no fence to draw
            // (`forests-and-gathering.md §3`).
            //
            // **Nothing replaces it, deliberately.** The thing that decides who works where
            // is a cost-first sort over every hand in the village, and there is no circle
            // that says that: the honest picture of it is the route lines this map already
            // draws, one per villager, which show the actual walk rather than a boundary
            // nobody is subject to. Drawing a ring that no longer means anything would be
            // worse than drawing nothing — it would still look like a rule.
            //
            // A gatherer's hut DOES still have a ring, and it is a different thing entirely:
            // the ground its yield is computed from. That is `GatheringRadius`, and it is
            // drawn below on the huts that have one.
            bool ringWanted = _detail == MapDetail.All
                || (_detail == MapDetail.Selected && workplace.Id == selectedWorkplace);

            if (ringWanted && workplace.GatheringRadius > 0)
            {
                float radius = workplace.GatheringRadius * _pixelsPerTile;
                if (radius <= Mathf.Max(Size.X, Size.Y) * 2f)
                {
                    DrawArc(centre, radius, 0f, Mathf.Tau, 64, Lifted(colour with { A = 0.22f }, 1f), 1f);
                }
            }

            // A construction site is drawn as an outline that fills in as it is built,
            // rather than as a dot like the workplaces. A half-raised granary should be
            // legible on the map — that is one of the three things D43 says paying for
            // buildings with labour buys, and it is the one you can actually see.
            if (workplace.Construction is { } site)
            {
                // ⭐ A stretch of road being laid is its stakes and its heap, painted into the ground (A391) — no site's box.
                // ⭐ Nor a bridge's (A627): its works lie on the water with the bridges.
                if (IsAPaintedRoadSite(workplace) || IsAPaintedBridgeSite(workplace))
                {
                    continue;
                }

                // ⭐ A385: a rebuild after a fire is not drawn while the fire burns on it — there is only the fire to see — and
                // fades in as it goes out (A386).
                float left = TheFireLeavesTheSite(workplace);
                if (left <= 0f)
                {
                    continue;
                }

                (centre, float wide, float deep, ushort facing, Color colourOfWork, Color edgeOfWork) = SiteShapeOf(world, workplace);
                bool clearing = edgeOfWork == HarvestEdge;
                colourOfWork.A *= left;
                edgeOfWork.A *= left;

                // Every material plus the work (D213); a demolition drains — one rule, the card's picture asks it too (A262).
                float shown = SiteShown(site);

                // ⭐⭐ A565: with the watercolour on, a site on cleared ground is its frame going up (`larkspur-art.md §6`).
                if (DrawTheSiteFrame(world, workplace, site, wide, deep, facing, clearing, left))
                {
                    if (!(site.AfterAFire && PaintsBuildings))
                    {
                        DrawDoor(centre, wide, deep, facing, world.DoorOf(workplace), AtNight(edgeOfWork));
                    }

                    continue;
                }

                DrawColoredPolygon(
                    FootprintQuad(centre, wide, deep, facing), colourOfWork with { A = 0.18f * left });

                // ⭐ Filled from the building's own bottom edge rather than the screen's, so a
                // turned site fills ALONG itself instead of being sliced by a horizontal band that
                // does not know it has been turned.
                if (shown > 0f)
                {
                    DrawColoredPolygon(
                        FootprintQuad(centre, wide, deep, facing, 1f - shown, 1f),
                        colourOfWork with { A = 0.55f * left });
                }

                Vector2[] outline = FootprintQuad(centre, wide, deep, facing);
                for (int edge = 0; edge < 4; edge++)
                {
                    DrawLine(outline[edge], outline[(edge + 1) % 4], AtNight(edgeOfWork), 2f);
                }

                // ⭐ A site takes the door of what it raises (`doors.md §4.1`), drawn in the site's own edge (§12.2) — but not over
                // a burnt building's char (A385): its walls' own break is its doorway until the walls are raised again.
                if (!(site.AfterAFire && PaintsBuildings))
                {
                    DrawDoor(centre, wide, deep, facing, world.DoorOf(workplace), AtNight(edgeOfWork));
                }

                continue;
            }

            // ⭐⭐ A FINISHED WORKPLACE WAS A BARE CIRCLE, WHICH IS A SHAPE WITH NO DIRECTION
            // (gridless 2b, D320). It could not show a facing however hard it tried, and it could
            // not show an extent either — so a three-tile longhouse and a one-tile hut drew
            // identically. It is the ground it stands on now, turned the way it is turned.
            // ⚠️ 0.8 of a tile rather than the full tile, so neighbouring buildings still read as
            // separate things rather than one continuous slab.
            Condition worn = world.ConditionOf(workplace);
            // ⭐ The orchard's shed its own oak shingle, not the farmer's orange (A497, `orchard-art.md §2`).
            // ⭐ A511: a re-roofed workplace in its new roof's own colour (`materials-art.md §2.5`).
            Color paint = Weathered(RoofedColour(world, SimWorld.IsOrchard(workplace) ? OrchardRoof : colour, WorkplaceLookOf(workplace), workplace.Tile, world.BuildingKindOf(workplace)), worn);
            // ⭐ Painted with the watercolour tick (A85, `building-roofs.md`); the rectangle otherwise, as it always was.
            // ⭐ With its yard (A86, `building-yards.md`): stock from its own store where it keeps one, else whether it is working.
            // ⭐ A367: an infirmary in its own look, its yard its beds and remedies (`infirmary-art.md §3`).
            RoofLook workLook = RoofedAs(world, WorkplaceLookOf(workplace), workplace.Tile, world.BuildingKindOf(workplace)); // 7H: re-roofed
            YardState workYard = !PaintsBuildings ? default : workLook.Yard == YardKind.Infirmary ? WardStateOf(workplace) : YardStateOf(world, workplace, workLook.Yard);
            // A cemetery is its ground, edge to edge (W4, D912); a building stands back from its neighbours at 0.8.
            float share = workplace.Kind == JobKind.Groundskeeper ? 0.96f : 0.8f;
            if (!DrawPaintedBuilding(workLook, centre, workplace.ExtentWidth * share, workplace.ExtentHeight * share, workplace.Facing.Raw, paint, worn, world.DoorOf(workplace), LaidOutBy(workplace, workplace.Id, workplace.RaisedAtTick, workplace.Tile), RaisedFadeIn(workplace, workplace.RaisedAtTick), yard: workYard, burning: FireLitAt(world, workplace), ground: workplace.Tile))
            {
                DrawFootprint(
                    centre,
                    workplace.ExtentWidth * 0.8f,
                    workplace.ExtentHeight * 0.8f,
                    workplace.Facing.Raw,
                    paint,
                    Ink,
                    worn == Condition.Ruin);
                DrawDoor(centre, workplace.ExtentWidth * 0.8f, workplace.ExtentHeight * 0.8f, workplace.Facing.Raw, world.DoorOf(workplace), DoorColour);
            }

            // ⭐ A building where a technique was first worked out has its golden touch (`building-history.md §4`).
            DrawTheHistoricTouch(world, workplace, centre, workplace.ExtentWidth * share, workplace.ExtentHeight * share);

            // ⭐ AND A BUILDING THAT CANNOT DO ITS JOB SAYS SO (Joe, D147). The same shape as
            // D140's full-store ring, for the same reason and with the same switches — and it
            // earns its place because three times in one session a hut looked idle because of a
            // number set on a different panel. `SimWorld.IdleNote` is the one place that decides
            // what counts, so the ring and the sentence in the inspector cannot drift apart.
            //
            // A COOLER RING THAN THE FULL-STORE ONE, because they are different facts and a
            // player should be able to tell them apart at a glance without reading anything: a
            // full store is usually a village doing well at something, an idle hut never is.
            if (ShowsIdleMarker(workplace) && world.IdleNote(workplace) is not null)
            {
                DrawArc(
                    centre,
                    Mathf.Max(7f, _pixelsPerTile * 0.7f),
                    0f,
                    Mathf.Tau,
                    24,
                    AtNight(IdleWorkplaceColour),
                    width: Mathf.Max(2f, _pixelsPerTile * 0.12f));
            }
        }

        // ⭐ AND THE FREE BUILDINGS WAITING ON THEIR GROUND (D726), which are not sites and drew nothing at all (A36):
        // drawn as a site whose trees still stand, in the clearing's orange.
        foreach ((Vector2 centre, float wide, float deep, ushort facing) in FreeBuildingsWaitingOf(world))
        {
            Vector2[] outline = FootprintQuad(centre, wide, deep, facing);
            DrawColoredPolygon(outline, HarvestColour with { A = 0.18f });
            for (int edge = 0; edge < 4; edge++)
            {
                DrawLine(outline[edge], outline[(edge + 1) % 4], AtNight(HarvestEdge), 2f);
            }
        }
    }

    /// <summary>
    /// ⭐ The probe's <c>free buildings waiting:</c> line (D726, <c>footprints.md §7.5</c>): a builder's hut marked at an
    /// eighth of a turn on wooded ground is drawn — its own turned 2 × 1 footprint at 0.8 a tile, centred where it was
    /// marked — and comes through the painted canopy in the clearing's orange; once its ground is cleared it is a building,
    /// and nothing is drawn as waiting.
    /// </summary>
    /// <remarks>
    /// ⚠️ <b>Asked of a spare valley from the same config, never the probe's own</b>: a waiting free building cannot be taken
    /// back, and the probe runs its village twelve years further on, where a hut raised by the clearing would move every
    /// later line. ⚠️ The 2 × 1 is the spec's table, not <see cref="SimWorld.ExtentOf"/> (art trap 17). It checks what is
    /// drawn, not that <c>_Draw</c> draws it — that is the render's to show.
    /// </remarks>
    internal string TheFreeBuildingsWaitingAreDrawn()
    {
        if (_world is not SimWorld world)
        {
            return "[widths] free buildings waiting: ⛔ no world";
        }

        var faults = new System.Collections.Generic.List<string>();
        SimWorld spare = SimFactory.CreatePhase0(world.Config).World;
        if (FreeBuildingsWaitingOf(spare).Count != 0)
        {
            faults.Add($"{FreeBuildingsWaitingOf(spare).Count} drawn as waiting at the founding (want none)");
        }

        // A builder's hut marked at an eighth of a turn on the first wooded tile out from the founding where it waits.
        Angle turned = Angle.FromTurnFraction(1, 8);
        GridPos founding = spare.Map.FoundingSite;
        Point? marked = null;
        for (int r = 3; r < 30 && marked is null; r++)
        {
            for (int dx = -r; dx <= r && marked is null; dx++)
            {
                var tile = new GridPos(founding.X + dx, founding.Y + r);
                Point at = spare.AnchorOn(BuildingKind.BuilderHut, tile);
                if (spare.Map.TerrainAt(tile) == Terrain.Forest
                    && spare.Mark(BuildingKind.BuilderHut, at, turned).Allowed
                    && spare.BuildingsWaiting.Count == 1)
                {
                    marked = at;
                }
            }
        }

        if (marked is not Point hut)
        {
            return "[widths] free buildings waiting: ⛔ nowhere in the woods to mark a builder's hut";
        }

        var drawn = FreeBuildingsWaitingOf(spare);
        Vector2 centre = ToScreen(hut);
        if (drawn.Count != 1)
        {
            faults.Add($"{drawn.Count} drawn as waiting for the one hut marked (want 1)");
        }
        else
        {
            (Vector2 c, float wide, float deep, ushort facing) = drawn[0];
            if (c.DistanceTo(centre) > 0.5f || Mathf.Abs(wide - 1.6f) > 0.001f || Mathf.Abs(deep - 0.8f) > 0.001f || facing != turned.Raw)
            {
                faults.Add($"drawn {wide:F2} × {deep:F2} tiles facing {facing} at {c} (want 1.60 × 0.80 facing {turned.Raw} at {centre})");
            }
        }

        // Through the painted canopy, with the watercolour and the trees on; and not without them.
        bool wasOn = _watercolour, wasTrees = _treesShown;
        ShowWatercolour(true);
        ShowTrees(true);
        int through = 0;
        foreach ((Vector2[] outline, Color edge) in SitesThroughTheCanopy(spare))
        {
            Vector2 middle = (outline[0] + outline[1] + outline[2] + outline[3]) / 4f;
            if (middle.DistanceTo(centre) <= 0.5f && edge == HarvestEdge)
            {
                through++;
            }
        }

        ShowTrees(false);
        int hidden = SitesThroughTheCanopy(spare).Count;
        ShowTrees(wasTrees);
        ShowWatercolour(wasOn);
        if (through != 1 || hidden != 0)
        {
            faults.Add($"{through} outlines through the canopy in the clearing's orange (want 1), {hidden} with the trees hidden (want 0)");
        }

        // Cleared: it stands, and nothing is drawn as waiting.
        foreach (GridPos tile in spare.FootprintOf(BuildingKind.BuilderHut, hut, turned).CoveredTiles())
        {
            spare.Harvest(tile);
        }

        if (spare.BuildingsWaiting.Count != 0 || FreeBuildingsWaitingOf(spare).Count != 0)
        {
            faults.Add($"{FreeBuildingsWaitingOf(spare).Count} still drawn as waiting once the ground is cleared (want 0)");
        }

        return faults.Count == 0
            ? $"[widths] free buildings waiting: ✅ a builder's hut marked at 1/8 turn in the woods is drawn as its own 2 × 1 footprint in the clearing's orange and comes through the canopy; none with the trees hidden; none once its ground is cleared"
            : $"[widths] free buildings waiting: ⛔ {string.Join("; ", faults)}";
    }

    /// <summary>
    /// Whether this workplace's idle marker is switched on — globally, and for itself.
    /// </summary>
    /// <remarks>
    /// <b>⚠️ VIEW STATE, for the reason D140 spells out on its own marker:</b> the sim is
    /// hashed and replayed from a seed (D2), so a display preference living there would make
    /// two players who merely disagree about what to look at diverge into different worlds.
    /// </remarks>
    private bool ShowsIdleMarker(Workplace workplace) =>
        _showIdleMarkers && !_idleMarkerMuted.Contains(workplace.Id);

    private bool _showIdleMarkers = true;
    private readonly HashSet<int> _idleMarkerMuted = new();

    /// <summary>Switch every idle-workplace marker on or off at once.</summary>
    public void ShowIdleMarkers(bool shown)
    {
        _showIdleMarkers = shown;
        QueueRedraw();
    }

    /// <summary>Switch one workplace's marker on or off, and report where it landed.</summary>
    public bool ToggleIdleMarker(int workplaceId)
    {
        bool nowShown = _idleMarkerMuted.Remove(workplaceId);
        if (!nowShown)
        {
            _idleMarkerMuted.Add(workplaceId);
        }

        QueueRedraw();
        return nowShown;
    }

    /// <summary>Whether one workplace's marker is switched on, ignoring the global switch.</summary>
    public bool IdleMarkerShownFor(int workplaceId) => !_idleMarkerMuted.Contains(workplaceId);

    /// <summary>
    /// The three things the player can paint on the ground — <b>named, because two passes now
    /// have to agree about which is which</b> (D338).
    /// </summary>
    /// <remarks>
    /// ⚠️ The wash and the outline are drawn by different code from the same sub-tiles, so
    /// the layer had to stop being *"whichever colour it came out"*.
    /// <para>
    /// ⭐ <b><see cref="Built"/> is not paint, and no switch hides it</b> (D712). A yard's fence, a pasture's fence and a
    /// quarry's palisade are walls a villager walks round (D404, D599, D613). Filed under the shading they stand on, they
    /// vanished with it: Joe's Elderwood barn, *"Fenced — 64 tiles and one gate"* on its card and no fence on the map,
    /// because his work-ground shading was off.
    /// </para>
    /// </remarks>
    private enum Layer { Residential, WorkGround, Harvest, Destroy, Built }

    /// <summary>The smoothed borders of every painted region, and what they were traced from.</summary>
    /// <remarks>
    /// <para>
    /// ⭐⭐ <b>CACHED IN TILE SPACE AND TRANSFORMED EACH FRAME</b>, which is what makes this
    /// affordable at all: tracing is O(painted tiles) and panning or zooming does not change the
    /// shape, only where it lands. **Keyed on <c>ZoneMap.Edits</c>**, a monotonic counter that rises
    /// only when a tile actually changes hands — the same shape <see cref="ValleyTexture"/> uses against
    /// <c>SimWorld.TerrainGeneration</c> to decide when to re-bake.
    /// </para>
    /// <para>
    /// ⚠️ <b>Work ground is traced PER OWNER</b>, or two farms whose fields touch would come out as
    /// one shape and the border would stop answering *"whose is this?"* — which is the question
    /// D86's brighter wash exists for.
    /// </para>
    /// </remarks>
    private readonly List<(Layer Layer, Color Edge, Vector2[] Loop)> _zoneOutlines = new();

    /// <summary>The palisades' posts (D613), in sub-tile space beside the outlines they stand on; traced with them, never per frame.</summary>
    private readonly List<(Layer Layer, Color Edge, Vector2 At)> _palisadePosts = new();

    /// <summary>The ghost's preview of the seam it would claim (D613), asked when the ghost moves, never per frame.</summary>
    private List<Vector2[]> _ghostClaim = new();

    private int _outlinesTracedAt = -1;

    private int _outlinesTracedAtTerrain = -1;

    private int _outlinesTracedAtBuildings = -1;

    private int _outlinesTracedAtWalls = -1;

    private int _outlinesTracedAtStanding = -1;

    // ⭐ What a change of ground alone needs to re-make its part of the trace (D1192): the harvest cells, the owners in the
    // order met with their cells and whose each cell is, and where in the lists the ground's pieces were put. Derived, kept
    // from the last whole trace; never a fact of its own.
    private bool _groundTraceReady;

    private SimWorld? _groundTraceOf;

    private HashSet<Vector2I> _tracedHarvest = new();

    private List<int> _tracedOwners = new();

    private Dictionary<int, HashSet<Vector2I>> _tracedByOwner = new();

    private Dictionary<Vector2I, int> _tracedOwnerOfCell = new();

    private int _harvestFillsAt;

    private int _harvestFillsCount;

    private int _palisadeOutlinesAt;

    private int _palisadeOutlinesCount;

    /// <summary>
    /// The fill of every painted region as triangles in tile space — <b>cached beside the
    /// loops, on the same counters</b> (D345).
    /// </summary>
    /// <remarks>
    /// One entry per region rather than per loop, because a ring is one region with two loops and
    /// its fill is one triangle list. The owner is kept for work ground so the selected owner's
    /// brighter colour can still be chosen per frame; <c>Waiting</c> is the harvest split.
    /// </remarks>
    private readonly List<(Layer Layer, int Owner, bool Waiting, Vector2[] Triangles)> _zoneFills = new();

    /// <summary>
    /// A farm's field as triangles in tile space, one list per stage — <b>the paint's own
    /// shape, cached beside the wash</b> (D352).
    /// </summary>
    private readonly List<(Terrain Stage, byte Crop, Vector2[] Triangles, Vector2[] Uvs, int[] Indices)> _fieldFills = new();

    /// <summary>Each farm field's outline in tile space, for the painted crops' edge wash (A61) — traced with the fills.</summary>
    private readonly List<Vector2[]> _fieldEdges = new();

    /// <summary>
    /// Marked tiles with nothing left to take — <b>kept, not asked per frame</b> (D343).
    /// </summary>
    /// <remarks>
    /// ⚠️ <b>Two counters, because it depends on two things.</b> A tile stops being
    /// worth harvesting when the ground changes (<c>TerrainGeneration</c>) *or* when the paint
    /// moves (<c>ZoneMap.Edits</c>), and keying on one would leave the map lying after the other.
    /// ⭐ Kept rather than recomputed, per <c>CLAUDE.md</c>: *nothing derivable incrementally
    /// may be rebuilt per tick or per frame.*
    /// </remarks>
    private readonly HashSet<GridPos> _spentMarks = new();

    private int _spentAtEdits = -1;

    private int _spentAtTerrain = -1;

    /// <summary>Whether the tile grid is drawn (D332). ⛔ <b>OFF by default (D340).</b></summary>
    /// <remarks>
    /// ⚠️ <b>View-only, like the other map toggles</b> — nothing about the village changes, so the
    /// hash cannot diverge on it. It is here rather than in the sim for the same reason the marker
    /// toggles are.
    /// </remarks>
    private bool _showGrid;

    /// <summary>Draw the tile grid, or stop.</summary>
    public void ShowGrid(bool on)
    {
        _showGrid = on;
        QueueRedraw();
    }

    /// <summary>
    /// ⭐ Whether each painted layer is drawn at all — <b>one switch each, and each hides
    /// the wash AND the border</b> (D340, Joe's call).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Joe: *"i would like to be able to toggle these overlays of the painted areas for trees,
    /// houses, and farms off in the settings."*</b> He chose one toggle per layer over a single
    /// *"painted ground"* switch, and it is the right call: the three answer different questions
    /// and a player tidying the map may well want to keep one.
    /// </para>
    /// <para>
    /// ⛔ <b>The wash and the border go together.</b> Half a layer showing would read as a
    /// bug rather than as a setting — and the border is the louder half, so hiding only the
    /// fill would barely quieten the map at all.
    /// </para>
    /// <para>
    /// ⚠️ <b>View-only, like every other map toggle</b>, so nothing about the village
    /// changes and the hash cannot diverge on it.
    /// </para>
    /// <para>
    /// ⛔ <b>AND A BRUSH IN HAND ALWAYS SHOWS WHAT IT PAINTS</b> (D559). Joe, with both shadings switched off in an
    /// earlier session and saved: <i>"painting doesnt seem to work at all ... it just doesnt paint."</i> It did — his
    /// autosave held 660 sub-tiles of housing and 305 of harvest — and none of it was drawn. His toggle still decides
    /// what shows when the brush is put down; it is never changed for him.
    /// </para>
    /// </remarks>
    private bool Showing(Layer layer) => HeldLayer == layer || layer switch
    {
        Layer.Built => true,
        Layer.Residential => _showResidential,
        Layer.WorkGround => _showWorkGround,
        _ => _showHarvest,
    };

    /// <summary>The layer the brush in hand paints, or null with no brush — read off the fields <c>SetTool</c> writes.</summary>
    private Layer? HeldLayer =>
        _brush == 0 || _road is not null || _takingUp ? null
        : _groundFor != 0 ? Layer.WorkGround
        : _destroying ? Layer.Destroy
        : _harvestMode is not null ? Layer.Harvest
        : Layer.Residential;

    /// <summary>Whether the brush in hand is drawing what it paints — the probe's <c>brushes:</c> line (D559). True with no brush.</summary>
    internal bool ShowsWhatItPaints => HeldLayer is not Layer held || Showing(held);

    /// <summary>What the map believes, so the probe can check the ticks against it (D340).</summary>
    public bool GridShown => _showGrid;

    /// <inheritdoc cref="GridShown"/>
    public bool ResidentialLandShown => _showResidential;

    /// <inheritdoc cref="GridShown"/>
    public bool WorkGroundShown => _showWorkGround;

    /// <inheritdoc cref="GridShown"/>
    public bool HarvestLandShown => _showHarvest;

    private bool _showResidential = true;

    private bool _showWorkGround = true;

    private bool _showHarvest = true;

    /// <summary>Show or hide the ground painted for housing.</summary>
    public void ShowResidentialLand(bool on)
    {
        _showResidential = on;
        QueueRedraw();
    }

    /// <summary>Show or hide the ground a workplace has claimed.</summary>
    public void ShowWorkGround(bool on)
    {
        _showWorkGround = on;
        QueueRedraw();
    }

    /// <summary>Show or hide the ground marked for harvest.</summary>
    public void ShowHarvestLand(bool on)
    {
        _showHarvest = on;
        QueueRedraw();
    }

    /// <inheritdoc cref="GridShown"/>
    public bool WellCoverageShown => _showWellCoverage;

    /// <summary>Off until the player ticks it (D1022) — never switched on by the game, a dry year included.</summary>
    private bool _showWellCoverage;

    /// <summary>Show or hide every standing well's reach (D1022).</summary>
    public void ShowWellCoverage(bool on)
    {
        _showWellCoverage = on;
        QueueRedraw();
    }

    /// <summary>
    /// ⭐ The rings the well-coverage tick draws (D1022): one at every standing well, its reach drought's
    /// (<c>drought_well_reach_tiles</c>, the same 12 tiles a fire asks about, 6 until D1099) — <b>and none while the tick is off</b>, in a dry
    /// year as in any other. A list, so the probe counts what the drawing draws.
    /// </summary>
    internal List<(Vector2 Centre, float Radius)> WellRings()
    {
        var rings = new List<(Vector2 Centre, float Radius)>();
        if (!_showWellCoverage || _world is null)
        {
            return rings;
        }

        float reach = _world.Config.DroughtWellReachTiles;
        foreach (Well well in _world.Wells)
        {
            if (!well.Closed)
            {
                Rect2 at = TileRect(well.Tile);
                rings.Add((at.GetCenter(), at.Size.X * (reach + 0.5f)));
            }
        }

        return rings;
    }

    private void DrawWellCoverage()
    {
        foreach ((Vector2 centre, float radius) in WellRings())
        {
            DrawArc(centre, radius, 0f, Mathf.Tau, 48, WateredRing, 2f);
        }
    }

    /// <summary>
    /// The well-coverage ring's stand-in colour (D1011's green, kept by D1022 when the art lane's A373 took the dry year's own ring
    /// away): the art lane's to paint — its drops (<c>DrawTheWellsReach</c>, shown only while a well is placed) are one way.
    /// </summary>
    internal static readonly Color WateredRing = new("#4f7a3a", 0.85f);

    /// <summary>
    /// The probe's <c>fences:</c> line (D712): with every shading switched off, every fence and palisade line the trace holds is
    /// still drawn — the same count as with every shading on, and more than none — and the player's switches are left as they were.
    /// </summary>
    /// <remarks>Counted by colour, so a fence filed back under a shading layer is caught whichever layer it went to.</remarks>
    internal string FencesShowWhateverTheShading()
    {
        if (_world is null)
        {
            return "[widths] fences: ⛔ no village to look at";
        }

        (bool homes, bool ground, bool harvest) = (_showResidential, _showWorkGround, _showHarvest);
        TraceTheZonesIfTheyMoved(_world.Zones);

        SetShadings(true);
        int withAll = FenceLinesDrawn();
        SetShadings(false);
        int withNone = FenceLinesDrawn();

        ShowResidentialLand(homes);
        ShowWorkGround(ground);
        ShowHarvestLand(harvest);

        // ⚠️ A ZERO, WRITTEN DOWN (D712): the probe's unattended village paints no housing and raises no barn or quarry, so it
        // holds no fence to count, and neither a plot nor a quarry's unlock can be posed from the view (both are the sim's
        // internals). The line says so rather than passing; Joe's Elderwood barn is the measurement until a pose exists.
        if (withAll == 0)
        {
            return "[widths] fences: ⚠️ not measured — the probe's village holds no yard fence, pasture fence or palisade to count (D712's zero)";
        }

        return withNone == withAll
            ? $"[widths] fences: ✅ {withNone} fence and palisade lines drawn with every shading off, as with every shading on"
            : $"[widths] fences: ⛔ {withNone} fence and palisade lines drawn with every shading off against {withAll} with every shading on";

        void SetShadings(bool on)
        {
            ShowResidentialLand(on);
            ShowWorkGround(on);
            ShowHarvestLand(on);
        }

        int FenceLinesDrawn()
        {
            int drawn = 0;
            foreach ((Layer layer, Color edge, _) in _zoneOutlines)
            {
                bool fence = (edge.R, edge.G, edge.B) == (FenceEdge.R, FenceEdge.G, FenceEdge.B)
                    || (edge.R, edge.G, edge.B) == (StoneWallEdge.R, StoneWallEdge.G, StoneWallEdge.B)
                    || (edge.R, edge.G, edge.B) == (PalisadeEdge.R, PalisadeEdge.G, PalisadeEdge.B);
                if (fence && Showing(layer))
                {
                    drawn++;
                }
            }

            return drawn;
        }
    }

    /// <summary>
    /// The probe's <c>brushes:</c> line (D559): with every shading switched off, each brush in hand still shows what it
    /// paints — and putting it down leaves the player's switches as they were.
    /// </summary>
    internal string ABrushShowsWhatItPaints()
    {
        var faults = new List<string>();
        (bool homes, bool ground, bool harvest) = (_showResidential, _showWorkGround, _showHarvest);
        ShowResidentialLand(false);
        ShowWorkGround(false);
        ShowHarvestLand(false);

        var brushes = new List<(string Name, System.Action PickUp)>
        {
            ("the houses brush", () => BeginPainting(1)),
            ("the harvest brush", () => BeginHarvesting(HarvestBrush.Everything, 1)),
            ("the red brush", () => BeginDestroying(1)),
            ("the take-back brush", () => BeginPainting(-1)),
        };
        if (_world?.Workplaces.Find(w => !w.IsSite) is Workplace hut)
        {
            brushes.Add(("a hut's ground brush", () => BeginPaintingGround(hut.Id, 1)));
        }

        foreach ((string name, System.Action pickUp) in brushes)
        {
            pickUp();
            if (!ShowsWhatItPaints)
            {
                faults.Add($"{name} paints a layer the map is not drawing");
            }

            PutTheToolDown();
        }

        if (_showResidential || _showWorkGround || _showHarvest)
        {
            faults.Add("putting a brush down switched a shading back on");
        }

        ShowResidentialLand(homes);
        ShowWorkGround(ground);
        ShowHarvestLand(harvest);

        return faults.Count == 0
            ? $"[widths] brushes: ✅ with every shading off, each of {brushes.Count} brushes in hand shows what it paints, and putting it down leaves the switches off"
            : $"[widths] brushes: ⛔ {string.Join("; ", faults)}";
    }

    /// <summary>The house rebuild met in this frame's walk of the workplaces — drawn over its house by <see cref="DrawHomes"/>.</summary>
    private Workplace? _rebuildDrawn;

    private void DrawHomes()
    {
        SimWorld world = _world!;
        Household? rebuilding = _rebuildDrawn is Workplace rebuild ? world.HouseholdAt(rebuild.Tile) : null;

        for (int i = 0; i < world.Households.Count; i++)
        {
            Household household = world.Households[i];
            bool occupied = world.LivingMembersOf(household) > 0;

            // Nothing to draw for a family that has not built yet (D70).
            // ⭐ THE TRUE POSITION, LIKE EVERY OTHER BUILDING (D329) — not the tile it is filed
            // under. Homes always sit on a tile centre today and always will (the land brush
            // places them, D42), so this draws identically; it is written this way so a home that
            // ever does move off centre is drawn where it is rather than where it is indexed.
            if (household.HomePosition is not Point site)
            {
                continue;
            }

            // ⭐ TWO TILES WIDE, TURNED TO FACE ITS LANE, WITH A DOOR ON THE FRONT (D386). The
            // footprint quad every other building is drawn as, at the house's own facing; the door
            // is a darker notch on the local north edge, which the facing turns toward the lane
            // (`PlotShape.LaneDirection` and this rotation agree — guarded).
            Vector2 centre = ToScreen(site);
            BuildingKind kind = household.HomeKind;
            BuildingRow row = world.HomeRowOf(household);
            float share = DrawnShareOf(kind);
            float wide = row.ExtentWidth * share;
            float deep = row.ExtentHeight * share;
            ushort facing = household.HomeFacing.Raw;
            Condition worn = world.ConditionOf(household);
            // ⭐ A388: an emptied house fades to its quarter, and a house finished fades in (`VillageMap.BuildingFade.cs`).
            float alpha = HomeShown(household.Id, occupied ? 1f : 0.25f) * RaisedFadeIn(household, household.HomeRaisedAtTick);
            Color weathered = Weathered(DwellingColourOf(kind), worn);

            // A house whose family has died still stands, and reads as abandoned. One that has fallen in has a broken
            // edge, as every building does (D556).
            Vector2[] house = FootprintQuad(centre, wide, deep, facing);
            // ⭐ Painted with the watercolour tick (A85, `building-roofs.md`); the rectangle otherwise, as it always was.
            // ⭐ With its yard on its own plot (A86, `building-yards.md §4`): its firewood and its food in levels.
            bool roofed = DrawPaintedBuilding(
                world.RoofsLaid.Count == 0 ? RoofOf(kind) : RoofedAs(world, RoofOf(kind), world.FireSiteOf(household), BuildingKind.Home), // 7H
                centre, wide, deep, facing,
                Weathered(world.RoofsLaid.Count == 0 ? DwellingRoofColourOf(kind) : RoofedColour(world, DwellingRoofColourOf(kind), RoofOf(kind), world.FireSiteOf(household), BuildingKind.Home), worn), // A511
                worn, world.DoorOf(household), household.Id, alpha,
                PaintsBuildings ? YardStateOf(household) : default, at => HomeYardTiles(household, at, facing, wide, deep),
                burning: HearthBurns(SeasonOnScreen(world), occupied, household.Stockpile.Firewood), ground: household.HomePosition?.ToTile());
            if (!roofed)
            {
                DrawColoredPolygon(house, weathered with { A = alpha });
            }

            // ⭐ Each tier its own look (§6, D722): the cottage's slate and chimney, the manor's two storeys — weathered as
            // the walls are, faint as they are when nobody lives there.
            foreach ((Vector2[] shape, Color colour) in roofed ? new List<(Vector2[], Color)>() : HouseMarksAt(kind, centre, wide, deep, facing, _pixelsPerTile))
            {
                DrawColoredPolygon(shape, Weathered(colour, worn) with { A = alpha });
            }

            // ⭐ THE NEW WALLS RISING OVER THE OLD (§6, D722) — the stone bridge's band (D704): the new row's colour fills the
            // house from its own back wall as stone and work arrive, by the same fraction the card says, the old house
            // under it until the finish. The rebuild's site is not drawn again by the workplaces (above).
            if (rebuilding?.Id == household.Id && _rebuildDrawn!.Construction is { } plan)
            {
                int total = System.Math.Max(1, plan.Recipe.TotalMaterials + plan.Recipe.WorkTicks);
                float done = Mathf.Clamp((plan.TotalDelivered + plan.WorkDone) / (float)total, 0f, 1f);
                float rising = DrawnShareOf(plan.Kind) / share;
                // ⭐ A609: the new roof climbing over the old in its own painting, where the kind is painted in versions.
                if (DrawTheNewRoofRising(_rebuildDrawn!, plan.Kind, world.DoorOf(household), centre, wide * rising, deep * rising, facing, done))
                {
                    continue;
                }

                if (done > 0f)
                {
                    DrawColoredPolygon(
                        FootprintQuad(centre, wide * rising, deep * rising, facing, 1f - done, 1f),
                        DwellingColourOf(plan.Kind) with { A = 0.8f });
                }

                Vector2[] outline = FootprintQuad(centre, wide * rising, deep * rising, facing);
                for (int edge = 0; edge < 4; edge++)
                {
                    DrawLine(outline[edge], outline[(edge + 1) % 4], AtNight(SiteEdge), 2f);
                }
            }

            if (roofed)
            {
                continue;
            }

            DrawEdges(house, occupied ? Ink : Ink with { A = 0.35f }, fallenIn: worn == Condition.Ruin);

            // ⭐ ON THE WALL THE SIM'S DOOR OPENS THROUGH (`doors.md §12.2`): the front, as it always drew, unless the front
            // is blocked.
            DrawDoor(centre, wide, deep, facing, world.DoorOf(household), occupied ? DoorColour : DoorColour with { A = 0.25f });
        }
    }

    // ---------------------------------------------------------------
    //  Wildlife and heaps — Joe, 2026-09-05
    // ---------------------------------------------------------------

    /// <summary>
    /// One animal for every this much woodland — <b>24 tiles' worth</b>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// ⭐ <b>Conservative on purpose</b> (Joe: *"alive rather than infested"*, and after playing it:
    /// *"density looks good for now"*). A hunter's lodge reaches about eighty forest tiles, so this
    /// puts three or four animals in its range — enough that the woods are moving, few enough that
    /// felling one wood is a visible loss rather than a rounding error.
    /// </para>
    /// <para>
    /// ⚠️ <b>Read it as "per 24 tiles' WORTH of wood", not "per 24 tiles".</b> The game is going
    /// gridless eventually (`DESIGN.md §4.1`) and a density per unit of woodland survives that
    /// change; a density per tile has to be rediscovered.
    /// </para>
    /// </remarks>
    private const int TilesPerAnimal = 24;

    /// <summary>One berry patch for every 16 tiles' worth of wood — commoner than game.</summary>
    /// <remarks>
    /// Food in a wood should be commoner than deer in it. Same "per unit of woodland" reading as
    /// <see cref="TilesPerAnimal"/>.
    /// </remarks>
    private const int TilesPerBerryPatch = 16;

    /// <summary>A grazing beast — pale against the pasture's green, outlined so it never reads as the woods' game (D596).</summary>
    private static readonly Color CattleColour = new("#e6dcc4");

    /// <summary>Its outline — the barn's own red-brown.</summary>
    private static readonly Color CattleEdge = new("#5a3424");

    /// <summary>How far a beast strays from the pasture tile it belongs to, in tiles — less than the woods' game.</summary>
    private const float GrazeTiles = 0.9f;

    /// <summary>
    /// ⭐⭐ Where each head of a barn's herd stands now — <b>a picture of a number, as the woods' game is</b> (D596).
    /// </summary>
    /// <remarks>
    /// <para>
    /// ⛔ <b>The sim tracks no beast.</b> A herd is a head count on its barn (D592); each head is drawn on one of the barn's
    /// pasture tiles picked by a scramble of the barn and the head's number, and wanders on the SIM's clock — so a paused
    /// game is a still herd, and one more calf is one more circle, with nothing to desync.
    /// </para>
    /// <para>
    /// ⛔ <b>Never off its pasture</b>: the wander tries its full offset, then half, then the tile itself, and keeps the
    /// first that is still this barn's ground — the woods' step-back (<see cref="Roam"/>), asked of the zone map.
    /// </para>
    /// <para>
    /// Few enough to draw live — a barn's pasture holds eight head a herdsman (D593) — so the list it reads, the barn's
    /// own tiles, is the sim's index (<c>ZoneMap.WorkGroundOf</c>), never a walk of the valley.
    /// </para>
    /// </remarks>
    /// <remarks>
    /// ⭐ <b>And clear of its fence</b> (Joe's Larkspur, 2026-12-21: <i>"animals need to respect the fence of a barn - one sheep is on the
    /// fence"</i>). A spot on a pasture tile could be anywhere in it, right up to its edge — and the painted rail (A555) is laid along
    /// that edge smoothed, which cuts a corner a quarter of a tile in — so a sheep stood on the rail, or past it. With
    /// <paramref name="clearOfTheFence"/> a spot counts as on the pasture only if every point that far from it, the four ways and the
    /// four diagonals, is too: at <see cref="HerdClearOfTheFence"/> a head stands 0.6 of a tile inside the pasture's edge. The caller
    /// keeps its home tile — the sim's (<c>SimWorld.HerdHomeTile</c>), where the herdsman tends and shears it — and where neither wander
    /// is clear, it stands at the tile's middle drawn 0.4 of a tile toward the pasture's inside (the mean way to its neighbours on the
    /// pasture), still on its own tile. A pen (2 × 2) asks no margin: it has no tile inside another.
    /// </remarks>
    internal static List<Vector2> HerdSpots(
        int barnId, int head, Func<int, GridPos> pastureTile, int pastureTiles, Func<GridPos, bool> onPasture, double season, float clearOfTheFence = 0f)
    {
        bool Clear(Vector2 spot)
        {
            if (!onPasture(new GridPos(Mathf.RoundToInt(spot.X), Mathf.RoundToInt(spot.Y))))
            {
                return false;
            }

            if (clearOfTheFence <= 0f)
            {
                return true;
            }

            float d = clearOfTheFence * 0.7071f;
            foreach (Vector2 by in new[]
            {
                new Vector2(clearOfTheFence, 0f), new Vector2(-clearOfTheFence, 0f), new Vector2(0f, clearOfTheFence), new Vector2(0f, -clearOfTheFence),
                new Vector2(d, d), new Vector2(-d, d), new Vector2(d, -d), new Vector2(-d, -d),
            })
            {
                Vector2 near = spot + by;
                if (!onPasture(new GridPos(Mathf.RoundToInt(near.X), Mathf.RoundToInt(near.Y))))
                {
                    return false;
                }
            }

            return true;
        }

        var spots = new List<Vector2>();
        if (pastureTiles == 0)
        {
            return spots;
        }

        for (int beast = 0; beast < head; beast++)
        {
            uint seed = SimWorld.HerdScatter(barnId, beast); // ⭐ the sim's one copy since D1059: the herdsman shears it here
            GridPos tile = pastureTile((int)(seed % (uint)pastureTiles));
            var home = new Vector2(tile.X, tile.Y);
            double drift = (season * 0.009) + ((seed % 628) / 100.0);
            var offset = new Vector2((float)Math.Cos(drift) * GrazeTiles, (float)Math.Sin(drift * 0.7) * GrazeTiles);
            Vector2 at = home;
            bool found = false;
            for (float reach = 1f; reach > 0.4f; reach -= 0.5f)
            {
                Vector2 spot = home + (offset * reach);
                if (Clear(spot))
                {
                    at = spot;
                    found = true;
                    break;
                }
            }

            // On a tile by the fence with no clear wander: drawn in from the fence, toward the pasture's neighbours, on its own tile.
            if (!found && clearOfTheFence > 0f)
            {
                Vector2 inward = Vector2.Zero;
                for (int dy = -1; dy <= 1; dy++)
                {
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if ((dx != 0 || dy != 0) && onPasture(new GridPos(tile.X + dx, tile.Y + dy)))
                        {
                            inward += new Vector2(dx, dy).Normalized();
                        }
                    }
                }

                if (inward.LengthSquared() > 0.0001f)
                {
                    at = home + (inward.Normalized() * 0.4f);
                }
            }

            spots.Add(at);
        }

        return spots;
    }

    /// <summary>
    /// ⭐ Pure: how many of a barn's <paramref name="head"/> are drawn on its pasture — never more than it holds (D1066, Joe's play
    /// note: <i>"sheep are randomly blinking out of and back into the game"</i>). A full pasture's lamb is born to be culled (D593)
    /// and the herdsman takes it within a day or few; drawn, it popped onto the grass and off again at one spot — six times in nine
    /// days of his Ashbourne's summer. It waits in the barn for the cull instead, and the last head is always the one that goes, so
    /// the drawn flock stands still.
    /// </summary>
    internal static int HeadOnThePasture(int head, int pasture) => Math.Max(0, Math.Min(head, pasture));

    /// <summary>How far inside its pasture's edge a barn's beast stands, in tiles (Joe's Larkspur: clear of the painted rail).</summary>
    internal const float HerdClearOfTheFence = 0.6f;

    /// <summary>A real barn's herd, asked of the sim's index of its tiles — as many as its pasture holds (D1066), clear of its fence.</summary>
    private List<Vector2> HerdSpots(Workplace barn, double season)
    {
        IReadOnlyList<int> owned = _world!.Zones.WorkGroundOf(barn.Id);
        ZoneMap zones = _world.Zones;
        int drawn = HeadOnThePasture(barn.HerdHead, _world.PastureFor(barn));
        return HerdSpots(barn.Id, drawn, i => zones.PositionOf(owned[i]), owned.Count, tile => zones.WorkGroundOwner(tile) == barn.Id, season, HerdClearOfTheFence);
    }

    /// <summary>The herds on their pastures — a circle a head, live (they move every frame, and there are a few dozen).</summary>
    private void DrawTheHerds()
    {
        if (_world is null || _pixelsPerTile < WoodsZoomFloor)
        {
            return;
        }

        // ⭐ A beast at a herdsman goes where he is drawn (A410), so the glide's tick bookkeeping is done before the herds, not only
        // before the people — or on a tick's first frame the beast reads last tick's and jumps. Done once a tick wherever it is asked.
        AdvanceInterpolation(_world);

        float radius = Mathf.Max(2.5f, _pixelsPerTile * 0.17f);
        double season = _world.Tick + _alpha;
        for (int i = 0; i < _world.Workplaces.Count; i++)
        {
            if (_world.Workplaces[i] is not { Kind: JobKind.Herdsman, IsSite: false, HerdHead: > 0 } barn)
            {
                continue;
            }

            List<Vector2> spots = HerdSpots(barn, season);
            bool sheep = _world.AnimalOf(barn) is { FleecePerHead: > 0 };
            // ⭐ 7F (A505): the farmyard's kinds by their row, and the head kept through winter — every head above it is this year's young.
            FarmBeast farmBeast = FarmBeastOf(_world.AnimalOf(barn));
            int keptStock = _world.AnimalOf(barn) is { SlaughteredInAutumn: true } ? _world.WinterStock(barn) : int.MaxValue;
            bool summer = _world.Clock.Season == Season.Summer;
            List<Vector2>? next = PaintsPeople ? HerdSpots(barn, season + 1.0) : null;

            // ⭐ Shearing at the fold (A413, `warm-clothing.md §13.4`): while a fleeced flock is owed its shearing, the hurdles, the
            // queue, the walk out to the herdsman's hand and back to the grass — and the sheep let go walking back after.
            if (sheep && next is not null && DrawTheFold(barn, spots, next, season))
            {
                continue;
            }

            // H1: a beast being tended turns to the herdsman (A413; A410's pull to his hand is gone — Joe's "magnet").
            var held = next is not null ? AtTheHands(_world, barn) : null;
            for (int b = 0; b < spots.Count; b++)
            {
                Vector2 at = ToScreen(spots[b]);
                float? turned = held is not null && held.TryGetValue(b, out var tender) && !tender.Shearing
                    ? (DrawnTile(tender.Herdsman).X >= spots[b].X ? 1f : -1f)
                    : null;
                // ⭐ 7F's farmyard (A505, `farmyard-art.md §2`): pigs, hens and goats side-on as the cows and sheep are, the year's young
                // drawn young. With the watercolour tick off, 7F's discs, each its colour and size.
                if (farmBeast != FarmBeast.None && next is not null && b < next.Count)
                {
                    uint farmSeed = SimWorld.HerdScatter(barn.Id, b);
                    float pace = spots[b].DistanceTo(next[b]);
                    DrawAFarmyardBeast(at, farmBeast, turned ?? FacingOf(spots[b], next[b], farmSeed), Grazes(pace),
                        (float)(season * 0.35) + ((farmSeed % 100) / 100f), farmSeed, GrownShare(b, keptStock, _world.Clock.Season));
                    continue;
                }

                if (FarmyardStandIn(_world.AnimalOf(barn)) is (Color beast, float size))
                {
                    DrawCircle(at, radius * size, AtNight(beast));
                    DrawArc(at, radius * size, 0f, Mathf.Tau, 12, AtNight(CattleEdge), 1f);
                    continue;
                }

                if (sheep)
                {
                    // ⭐ W10 (A400, `warm-clothing.md §8` items 1, 2): Joe's sheep, side-on as the cows are — in summer the shorn ones as
                    // the sim says (`IsShorn`; shorn at the fold since D1064, drawn there by `DrawTheFold` while it is up, A413). With the
                    // watercolour tick off, the round fleece the discs' view draws.
                    bool shorn = summer && _world.IsShorn(barn, b);
                    if (next is not null && b < next.Count)
                    {
                        uint fleeceSeed = SimWorld.HerdScatter(barn.Id, b);
                        float walk = spots[b].DistanceTo(next[b]);
                        DrawTheLook(at, LookOf(fleeced: true, shorn)!, turned ?? FacingOf(spots[b], next[b], fleeceSeed), Grazes(walk),
                            (float)(season * 0.35) + ((fleeceSeed % 100) / 100f), fleeceSeed);
                        continue;
                    }

                    DrawASheep(at, radius, shorn);
                    continue;
                }

                if (next is not null && b < next.Count)
                {
                    // ⭐ A cow, side-on (A298, the art lane's `VillageMap.Beasts.cs`): where it stands is unchanged.
                    uint seed = SimWorld.HerdScatter(barn.Id, b);
                    float pace = spots[b].DistanceTo(next[b]);
                    DrawTheBeast(at, false, turned ?? FacingOf(spots[b], next[b], seed), Grazes(pace), (float)(season * 0.35) + ((seed % 100) / 100f), seed);
                    continue;
                }

                DrawCircle(at, radius, CattleColour);
                DrawArc(at, radius, 0f, Mathf.Tau, 12, CattleEdge, 1f);
            }
        }
    }

    private static readonly Color Fleece = new("#ece6d6"), ShornFleece = new("#d8c4b0"), SheepFace = new("#2e2620");

    /// <summary>
    /// ⭐ A farmyard beast's disc with the watercolour tick off (7F, `farmyard.md §8`; side-on with it on since A505, <see cref="DrawAFarmyardBeast"/>)
    /// — by its row's columns, not its id: a pig (culled for pork, A551) pink and round, a hen (lays) small and pale, a goat (grazes the
    /// steep) brown-grey; null for cattle and sheep, drawn as they always were.
    /// </summary>
    internal static (Color Colour, float Size)? FarmyardStandIn(AnimalRow? animal) => animal switch
    {
        { MeatGood: Goods.Pork } => (new Color("#d69a90"), 1.0f),
        { GrazesSteep: true } => (new Color("#8a7a66"), 0.9f),
        { Lays: not null, LaidWork: "" } => (new Color("#f2ede0"), 0.55f), // 7G: a milk beast lays too — a hen's is gathered
        _ => null,
    };

    /// <summary>
    /// A sheep with the watercolour tick off (W10, the systems lane's D1043; the side-on sheep is <see cref="DrawTheLook"/>, A400): a
    /// round fleece wider than a cow's circle, a dark face to one side — and shorn, a smaller, pinker body. Beside the cattle's discs.
    /// </summary>
    private void DrawASheep(Vector2 at, float radius, bool shorn)
    {
        float r = radius * (shorn ? 0.85f : 1.15f);
        Color wool = AtNight(shorn ? ShornFleece : Fleece);
        foreach ((float x, float y) in new[] { (-0.45f, -0.1f), (0.35f, -0.2f), (0f, 0.25f), (0f, -0.35f) })
        {
            DrawCircle(at + new Vector2(x * r, y * r), r * (shorn ? 0.55f : 0.7f), wool);
        }

        DrawCircle(at, r * 0.8f, wool);
        DrawCircle(at + new Vector2(r * 0.95f, -r * 0.2f), r * 0.38f, AtNight(SheepFace));
        DrawArc(at, r * 1.05f, 0f, Mathf.Tau, 14, AtNight(CattleEdge with { A = 0.6f }), 1f);
    }

    /// <summary>Salts the second selection so berries do not land where animals do by accident.</summary>
    /// <remarks>
    /// ⛔ <b>They ARE allowed to share a tile</b> — Joe: *"animals and berries can be in the same
    /// area, and they might be sometimes, especially since animals move over time."* An earlier
    /// draft skipped any tile holding an animal, which was over-engineering: once the animals roam
    /// a tile's width the two overlap constantly anyway, so the rule only held while nothing moved.
    /// The salt is here to make the two selections <b>independent</b>, not exclusive.
    /// </remarks>
    private const int ForageSalt = 0x5BF0;

    /// <summary>Below this zoom the woods are drawn bare, because a speck is noise.</summary>
    /// <remarks>The same floor the grid lines use.</remarks>
    private const float WoodsZoomFloor = 7f;

    /// <summary>How far an animal strays from the wood it belongs to, in tiles.</summary>
    /// <remarks>
    /// ⭐ <b>Joe: *"I want animals to roam a bit more."*</b> This was <b>0.22</b>, which pinned an
    /// animal inside its own tile — it jiggled rather than went anywhere.
    /// </remarks>
    private const float RoamTiles = 1.4f;

    private static readonly Color GameColour = new("#573c13");

    /// <summary>What the map believes, so the probe can check the ticks against it (D345).</summary>
    public bool GameShown => _showGame;

    /// <inheritdoc cref="GameShown"/>
    public bool ForageShown => _showForage;

    /// <inheritdoc cref="GameShown"/>
    public bool IdleMarkersShown => _showIdleMarkers;

    /// <inheritdoc cref="GameShown"/>
    public bool FullMarkersShown => _showFullMarkers;

    /// <summary>Whether the woods are drawn with anything living in them.</summary>
    private bool _showGame = true;

    /// <summary>Whether the woods are drawn with anything growing in them.</summary>
    private bool _showForage = true;

    /// <summary>Turn the wildlife on or off (Settings).</summary>
    internal void ShowGame(bool shown)
    {
        _showGame = shown;
        QueueRedraw();
    }

    /// <summary>Turn the berry patches on or off (Settings).</summary>
    internal void ShowForage(bool shown)
    {
        _showForage = shown;
        QueueRedraw();
    }

    /// <summary>
    /// Whether this ground is woodland — <b>the one seam the gridless change has to move</b>.
    /// </summary>
    /// <remarks>
    /// ⚠️ Every *"is this woodland?"* in the drawing below goes through here rather than testing
    /// the terrain in four places, so when tiles stop being the unit (`DESIGN.md §4.1`) there is
    /// one call site to rewrite instead of a scatter.
    /// </remarks>
    private bool IsWoodland(GridPos tile) =>
        _world is not null && _world.Map.Contains(tile)
        && _world.Map.TerrainAt(tile) == Terrain.Forest;

    /// <summary>
    /// ⭐⭐ What lives and grows in the woods — <b>a picture of a number, not a herd of entities</b>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Joe:</b> *"I want the user to see animals/game roaming the forest"*, and *"fewer animals
    /// in a smaller area of trees and more in a larger tree zone"* — then berries beside them,
    /// because the forest is where <b>produce</b> comes from too and that half had no picture.
    /// </para>
    /// <para>
    /// ⛔⛔ <b>THE SIM GROWS NOTHING FOR THIS.</b> Available game and gatherable food are both
    /// already functions of standing woodland (D297), so both are drawn FROM the forest tiles
    /// rather than tracked beside them. **No sim state, no state-hash surface, no pathfinding,
    /// nothing to desync** — and felling a wood empties it of animals AND berries for free, which
    /// is the only feedback the player gets that both yields have fallen.
    /// </para>
    /// <para>
    /// ⚠️ <b>DERIVED, NOT RANDOM.</b> Every other mark on this map is backed by sim state, and even
    /// the crowd fan (<c>FanTargets</c>) takes its angle from a villager's RANK rather than a roll, precisely so the
    /// arrangement does not jitter. A per-frame <c>GD.Randi</c> here would make the woods boil. The
    /// tile's own coordinates are the seed, so a given tile either has an animal or a patch or
    /// both, for ever.
    /// </para>
    /// <para>
    /// ⭐ <b>The animals move on the SIM's clock</b>, so a paused game looks paused and 10× speed
    /// looks like 10×. The berries do not move at all, which is the cheapest way to tell the two
    /// apart at a glance: <em>what moves is alive, what stays is growing.</em>
    /// </para>
    /// <para>
    /// ⚠️ <b>One walk, both decorations, culled to the visible tiles.</b> `Minimap` carried the
    /// warning this obeys (deleted with it, D1379): a full-map per-frame pass is *"exactly the trap this project has been
    /// bitten by twice in the sim"*. The per-entity passes elsewhere get away with walking whole
    /// lists only because those are tens of items; forest tiles are thousands.
    /// </para>
    /// </remarks>
    private void DrawTheWoods()
    {
        if (_world is null || _pixelsPerTile < WoodsZoomFloor || (!_showGame && !_showForage))
        {
            return;
        }

        Vector2 first = ToTile(Vector2.Zero);
        Vector2 last = ToTile(Size);
        int minX = Mathf.FloorToInt(first.X);
        int maxX = Mathf.CeilToInt(last.X);
        int minY = Mathf.FloorToInt(first.Y);
        int maxY = Mathf.CeilToInt(last.Y);

        // ⭐ THE BERRIES ARE A MESH, THE ANIMALS ARE NOT (D366). A patch never moves, so it is
        // built once a chunk on the terrain counter with the canopies; a beast roams every frame
        // and there are a few dozen of them, which is a live circle each and no more.
        if (_showForage)
        {
            RefreshTheScenery(_world);
            DrawTheSceneryChunks(minX, maxX, minY, maxY, berries: true);
            DrawTheDepartingBushes(); // ⭐ a bush whose wood is felled fades (A433)
        }

        if (!_showGame)
        {
            return;
        }

        float beastRadius = Mathf.Max(2f, _pixelsPerTile * 0.13f);
        double season = _world.Tick + _alpha;

        using Picture animals = APicture();
        for (int y = minY; y <= maxY; y++)
        {
            for (int x = minX; x <= maxX; x++)
            {
                var tile = new GridPos(x, y);
                if (!IsWoodland(tile))
                {
                    // ⭐ 7E (A503): the open ground's game — fowl on the water by the bank, a rabbit by the fields — painted only.
                    if (PaintsPeople && OpenTileHasOne(x, y) && BeastOn(_world.WildGroundAt(tile)) is WildBeast open)
                    {
                        DrawTheWildOn(tile, open, Scramble(x, y), season);
                    }

                    continue;
                }

                uint seed = Scramble(x, y);
                var home = new Vector2(x, y);

                // ⛔ No wild beast lives inside a fenced pasture (Joe's Larkspur, 2026-12-21: "some boars have walked through the fence"):
                // the wood a barn's fence takes in is the herd's, and the deer and boar keep to the wood outside it (`Roam`).
                if (_world.FencedPastureAt(tile) is not null)
                {
                    continue;
                }

                // ⚠️ A display setting must never move what is where — the berries' own test
                // (`BuildChunk`) is salted apart from this one, so switching either off relocates
                // nothing.
                if (seed % TilesPerAnimal == 0)
                {
                    if (PaintsPeople)
                    {
                        // ⭐ A deer, side-on (A298, the art lane's `VillageMap.Beasts.cs`): where it roams is unchanged. ⭐ 7E (A503,
                        // `VillageMap.Wild.cs`): the kind is the ground's — a deer in the deep wood, a boar at its edge, fowl by the water.
                        if (BeastOn(_world.WildGroundAt(tile)) is WildBeast beast)
                        {
                            DrawTheWildOn(tile, beast, seed, season);
                        }
                    }
                    else
                    {
                        PenDisc(ToScreen(Roam(home, seed, season)), beastRadius, GameColour);
                    }
                }
            }
        }
    }

    /// <summary>
    /// Where an animal has wandered to — <b>and never out of the woods</b>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// ⭐ The path is a Lissajous figure — <c>cos(drift)</c> against <c>sin(drift × 0.7)</c> — so
    /// the two axes never come back into step and the route reads as wandered rather than orbited.
    /// **It only ever looked mechanical because it was tiny**; the shape did not need replacing,
    /// the amplitude did.
    /// </para>
    /// <para>
    /// ⛔ <b>THE STEP-BACK IS WHAT MAKES ROAMING SAFE.</b> At the old ±0.22 an animal could not
    /// leave its own tile, so nothing had to check where it went. At ±1.4 it will walk into the
    /// river, onto a farm and through a roof — and *"the animal is that tile's worth of game"*
    /// stops being true the moment one is standing in the water. So the full offset is tried, then
    /// half, then home: **three terrain lookups at worst**, against a terrain pass that already
    /// does thousands. ⚠️ It holds in the other direction too — an animal cannot wander out of a
    /// felled wood and go on being drawn there.
    /// </para>
    /// </remarks>
    private Vector2 Roam(Vector2 home, uint seed, double season)
    {
        double phase = (seed % 628) / 100.0;
        double drift = (season * 0.012) + phase;

        var offset = new Vector2(
            (float)Math.Cos(drift) * RoamTiles,
            (float)Math.Sin(drift * 0.7) * RoamTiles);

        for (float reach = 1f; reach > 0.4f; reach -= 0.5f)
        {
            Vector2 spot = home + (offset * reach);
            var on = new GridPos(Mathf.RoundToInt(spot.X), Mathf.RoundToInt(spot.Y));
            if (IsWoodland(on) && ClearOfTheFences(spot))
            {
                return spot;
            }
        }

        return home;
    }

    /// <summary>How far a wild beast keeps from a barn's fence, in tiles — clear of the painted rail laid along it (A555).</summary>
    private const float WildClearOfTheFences = 0.5f;

    /// <summary>
    /// ⭐ Whether a wild beast at <paramref name="spot"/> is clear of every fenced pasture (Joe's Larkspur, 2026-12-21: <i>"some boars have
    /// walked through the fence"</i>): its own tile and every point <see cref="WildClearOfTheFences"/> from it, the four ways and the four
    /// diagonals, outside every fence. The sim's index of fenced tiles (<c>SimWorld.FencedPastureAt</c>), never a walk.
    /// </summary>
    private bool ClearOfTheFences(Vector2 spot)
    {
        const float d = WildClearOfTheFences * 0.7071f;
        for (int k = 0; k < 9; k++)
        {
            Vector2 by = k switch
            {
                0 => Vector2.Zero,
                1 => new Vector2(WildClearOfTheFences, 0f),
                2 => new Vector2(-WildClearOfTheFences, 0f),
                3 => new Vector2(0f, WildClearOfTheFences),
                4 => new Vector2(0f, -WildClearOfTheFences),
                5 => new Vector2(d, d),
                6 => new Vector2(-d, d),
                7 => new Vector2(d, -d),
                _ => new Vector2(-d, -d),
            };
            Vector2 at = spot + by;
            if (_world!.FencedPastureAt(new GridPos(Mathf.RoundToInt(at.X), Mathf.RoundToInt(at.Y))) is not null)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// A stable value for a tile — <b>derived from where it is, never rolled</b>.
    /// </summary>
    /// <remarks>
    /// ⛔ <b>Not an RNG, and not the sim's.</b> The sim's seeded RNG must never be advanced by
    /// drawing (D2), and a view-local RNG would give a tile a different answer every frame. This
    /// is a plain integer scramble of the coordinates: same tile, same answer, for ever, and no
    /// state anywhere.
    /// </remarks>
    /// <remarks>
    /// ⭐ <b>MEASURED RATHER THAN ASSUMED</b>, because a hash with a pattern in it would draw
    /// the animals in stripes and the fix would be invisible from the code. Over a
    /// 121×121 block: <b>1 tile in 22.4 selected against a target of 1 in 24</b>, and both
    /// per-row and per-column counts ran 1–11 around a mean of 5.4 — no dead axis, no banding.
    /// </remarks>
    private static uint Scramble(int x, int y)
    {
        unchecked
        {
            uint h = (uint)((x * 73856093) ^ (y * 19349663));
            h ^= h >> 13;
            h *= 0x85EBCA6Bu;
            h ^= h >> 16;
            return h;
        }
    }

    /// <summary>
    /// ⭐⭐ Goods lying where somebody set them down — <b>state that had no picture until now</b>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Joe asked whether this was possible and a good idea. It is both, and it closes a
    /// legibility gap rather than adding decoration.</b> `GroundStacks` have been real, hashed sim
    /// state since D134 — position, good and amount — and the overview has been reporting them as
    /// *"Stone 0 (+12 on the ground — no room in store)"* with **nowhere on screen to find the
    /// twelve**. The player was told a number and denied the place.
    /// </para>
    /// <para>
    /// ⚠️ <b>A heap must not read as a building.</b> It is drawn small and offset low so a stack on
    /// a workplace tile does not swallow the workplace, and it is not clickable — selection stays
    /// the buildings' and the villagers', which are the things the player acts on.
    /// </para>
    /// <para>
    /// ⭐ Coloured from <see cref="GoodsPalette"/>, which is why that table left <c>Main</c>: the
    /// chip in the overview and the heap in the valley are one fact.
    /// </para>
    /// </remarks>
    /// <remarks>⭐ A516: in two passes with the painted canopy — the piles under it, the marks after it (<see cref="HeapsBeforeTheCanopy"/>).</remarks>
    private void DrawHeaps(bool piles = true, bool marks = true)
    {
        if (_world is null)
        {
            return;
        }

        if (marks)
        {
            DrawCarcasses();
            DrawWellCoverage();
            DrawTheFire();
        }

        if (!piles)
        {
            return;
        }

        _pilesDrawn.Clear();

        // ⭐ With the watercolour on, each heap is its good's pile (A159, `stock-piles.md §7`).
        if (PaintsBuildings)
        {
            DrawPiledHeaps();
            return;
        }

        foreach ((GroundStack heap, Rect2 box) in EveryHeapChip())
        {
            _pilesDrawn.Add((heap, box));
            DrawRect(box, GoodsPalette.ColourOf(heap.Goods));
            DrawRect(box, HeapEdge, filled: false, width: 2f);
        }
    }

    /// <summary>
    /// ⭐ What a hunt for the hide left in the woods (D1004, `store-limits-by-trade.md §4.2`): a dark mark in its tile's corner,
    /// drawn with the heaps — over the painted canopy, because the waste is the point and the woods would hide it. With the
    /// watercolour on it is painted (A442, Joe's K1: the deer where it fell, rotting — <c>VillageMap.Carcass.cs</c>); this disc is
    /// the watercolour-off look.
    /// </summary>
    private void DrawCarcasses()
    {
        // ⭐ A442: painted with the watercolour on — the deer where it fell, rotting (`VillageMap.Carcass.cs`).
        if (PaintsBuildings)
        {
            DrawPaintedCarcasses();
            return;
        }

        foreach (Carcass carcass in _world!.Carcasses)
        {
            Rect2 tile = TileRect(carcass.Position);
            Vector2 at = tile.Position + (tile.Size * new Vector2(0.7f, 0.72f));
            float r = tile.Size.X * 0.16f;
            DrawCircle(at, r, CarcassFill);
            DrawArc(at, r, 0f, Mathf.Tau, 16, HeapEdge, 1.5f);
        }
    }

    /// <summary>The carcass's colour with the watercolour off — old blood, not a good's colour (D1004).</summary>
    internal static readonly Color CarcassFill = new("#5a2a22");

    /// <summary>
    /// ⭐ W8's fire (D1021, `fire-and-blight.md §5.3`) on the heaps' layer, over the canopy: the seal on every hearth at risk in a
    /// dry spring and summer (A385, `fire-art.md` call 4). The fire itself — burning, burnt, scorched — is painted in the roof
    /// pass, in each building's own place (`VillageMap.Fire.cs`); with the watercolour off, D1021's tile stand-ins draw it here as
    /// they always did. Walks the risk index and the year's marks only — nothing while there are none.
    /// </summary>
    private void DrawTheFire()
    {
        SimWorld world = _world!;
        DrawTheFireSeals(world.HearthsAtRisk);
        if (PaintsBuildings)
        {
            return;
        }

        foreach (FireMark mark in world.FireMarks)
        {
            if (world.RepairSiteAt(mark.Site) is not Workplace site)
            {
                continue;
            }

            bool burning = world.Tick < mark.AtTick + (ulong)world.Config.TicksPerDay;
            foreach (GridPos tile in site.Footprint.CoveredTiles())
            {
                Rect2 r = TileRect(tile);
                if (burning)
                {
                    DrawRect(r, FireBurning);
                    DrawLine(r.Position + (r.Size * new Vector2(0.30f, 0.90f)), r.Position + (r.Size * new Vector2(0.38f, 0.20f)), FireRisk, 2f);
                    DrawLine(r.Position + (r.Size * new Vector2(0.66f, 0.90f)), r.Position + (r.Size * new Vector2(0.60f, 0.32f)), FireRisk, 2f);
                }
                else if (mark.Scorched)
                {
                    DrawRect(r, FireScorched);
                }
                else
                {
                    DrawRect(r, FireBurnt);
                    DrawLine(r.Position + (r.Size * new Vector2(0.15f, 0.25f)), r.Position + (r.Size * new Vector2(0.85f, 0.75f)), BlightedCrop, 2f);
                    DrawLine(r.Position + (r.Size * new Vector2(0.15f, 0.75f)), r.Position + (r.Size * new Vector2(0.85f, 0.25f)), BlightedCrop, 2f);
                }
            }
        }
    }

    /// <summary>W8's fire stand-in colours (D1021): the flame, a building burning, a burnt one's charcoal, a scorched one's soot.</summary>
    internal static readonly Color FireRisk = new("#e8742a");

    internal static readonly Color FireBurning = new(0.86f, 0.36f, 0.12f, 0.75f);

    internal static readonly Color FireBurnt = new("#2a2420");

    internal static readonly Color FireScorched = new(0.12f, 0.10f, 0.09f, 0.45f);

    /// <summary>
    /// W8's blight colours (D1017), kept for <see cref="MomentGlyph"/>'s face, drawn only if `moments/blight.png` is missing:
    /// rusted ground, and its blackened stalks. The map paints the blight since A380 (`VillageMap.DryYear.cs`), on the fields' layer.
    /// </summary>
    internal static readonly Color BlightedField = new("#5a3a2a");

    internal static readonly Color BlightedCrop = new("#1c1410");

    /// <summary>
    /// W8's dry-year colours (D1011), kept for <see cref="MomentGlyph"/>'s face, drawn only if `moments/dry-year.png` is missing:
    /// the field, its withered stalks, the sun. The map paints the dry year since A373 (`VillageMap.DryYear.cs`).
    /// </summary>
    internal static readonly Color ParchedField = new("#a8864e");

    internal static readonly Color WitheredCrop = new("#5b4022");

    internal static readonly Color DrySun = new("#d8a23a");

    private readonly Dictionary<GridPos, int> _heapsOnTile = new();

    /// <summary>How far along its tile the next painted heap lies, in pixels (A159): the widths of the heaps before it.</summary>
    private readonly Dictionary<GridPos, float> _heapAlongOnTile = new();

    /// <summary>The painted heaps placed so far in this pass, and their tiles (A159).</summary>
    private readonly List<(GridPos Tile, Rect2 Box)> _heapsLaidOut = new();

    /// <summary>Whether a painted heap's box lies on one placed before it on the same tile.</summary>
    private bool LiesOnAnEarlierHeap(GridPos tile, Rect2 box)
    {
        foreach ((GridPos t, Rect2 b) in _heapsLaidOut)
        {
            if (t == tile && b.Intersects(box))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// ⭐ A household's handcart stands at its door when nobody is pushing it (Slice H, `handcart.md §8`; Joe: <i>"i would
    /// like to see the house tile to show when a house has a cart"</i>) — a chip beside the home in the heap chips'
    /// geometry, so a street of homes with carts reads as one at a glance.
    /// </summary>
    /// <remarks>
    /// Which households have a member out with the cart is read off the villagers once a frame — a derived set, never
    /// kept; a cart in somebody's hands is drawn behind them instead (<see cref="DrawTheCartBehind"/>).
    /// </remarks>
    private void DrawParkedCarts()
    {
        SimWorld world = _world!;
        _pushing.Clear();
        _worksPushing.Clear();
        _worksAtADoor.Clear();
        for (int i = 0; i < world.Villagers.Count; i++)
        {
            Villager villager = world.Villagers[i];
            if (!villager.Alive || !villager.PushingACart)
            {
                continue;
            }

            // Whose cart is out (`handcart.md §13.5`): the works' cart in a marketer's hands leaves the home's chip standing.
            if (villager.CartForTheWorks)
            {
                _worksPushing.Add(villager.WorkplaceId);

                // ⭐ A works' cart sleeping at its holder's door (§13.2b) is drawn there, under the household's own chip.
                if (world.TheWorksCartSleepsWith(villager))
                {
                    _worksAtADoor.Add(villager);
                }
            }
            else
            {
                _pushing.Add(villager.HouseholdId);
            }
        }

        for (int i = 0; i < world.Households.Count; i++)
        {
            Household household = world.Households[i];
            if (household.HandcartUses <= 0 || household.HomeTile is not GridPos door || _pushing.Contains(household.Id))
            {
                continue;
            }

            if (HomeCartRectOf(household, door, second: false) is Rect2 clear) // ⭐ A624: clear of its yard, or left off
            {
                DrawTheCartChip(clear);
            }
        }

        // ⭐ And the trades' carts beside the market and the post (`handcart.md §13.5`; Joe, 2026-11-05: one more owner of the
        // same good) — the same chip in the same place on the building's tile, when nobody of the building has it out.
        for (int i = 0; i < world.Workplaces.Count; i++)
        {
            Workplace workplace = world.Workplaces[i];
            if (workplace.HandcartUses <= 0 || _worksPushing.Contains(workplace.Id))
            {
                continue;
            }

            DrawTheCartChip(CartChipRectOf(workplace.Tile));
        }

        // ⭐ The trades' carts sleeping at a worker's door (`handcart.md §13.2b`): the chip beside the home, a chip's height below
        // the household's own when that one stands there too, so the two never sit on each other. A holder with no home rests
        // at the founders' cart or the founding and draws no chip there.
        for (int i = 0; i < _worksAtADoor.Count; i++)
        {
            Villager holder = _worksAtADoor[i];
            Household household = world.HouseholdOf(holder);
            if (household.HomeTile is not GridPos door)
            {
                continue;
            }

            if (HomeCartRectOf(household, door, second: household.HandcartUses > 0 && !_pushing.Contains(household.Id)) is Rect2 clear)
            {
                DrawTheCartChip(clear);
            }
        }
    }

    private readonly HashSet<int> _pushing = new();
    private readonly HashSet<int> _worksPushing = new();
    private readonly List<Villager> _worksAtADoor = new();

    /// <summary>Where a works' cart sleeping at a home is drawn (`handcart.md §13.2b`): the household's chip's place, or one chip lower when the household's own cart stands there.</summary>
    private Rect2 OvernightCartChipRectOf(GridPos door, bool belowTheHouseholds)
    {
        Rect2 box = CartPlaceOf(door, out Vector2 pivot);
        if (belowTheHouseholds)
        {
            box.Position += new Vector2(0f, box.Size.Y * 1.15f);
        }

        return KeptDry(box, pivot); // ⭐ A518: never on the water.
    }

    /// <summary>
    /// Where a household's parked cart is drawn: the heap chip's place beside the home (<see cref="HeapRectOf"/>), a
    /// chip's width further down — so a heap at the same door and the cart never sit on each other.
    /// </summary>
    /// <remarks>⭐ A518 (Joe's Ravenscar note, <i>"cart and fish on the water"</i>): kept off the water (<see cref="KeptDry"/>) — the fishing
    /// hut's cart was drawn a chip below its door, on the river.</remarks>
    private Rect2 CartChipRectOf(GridPos door) => KeptDry(CartPlaceOf(door, out Vector2 pivot), pivot);

    /// <summary>The cart's place before it is kept dry: the heap's, a chip lower; <paramref name="pivot"/> what it lies beside.</summary>
    private Rect2 CartPlaceOf(GridPos door, out Vector2 pivot)
    {
        Rect2 box = HeapPlaceOf(door, HeapSize, 0f, out pivot);
        box.Position += new Vector2(0f, box.Size.Y * 1.15f);
        return box;
    }

    /// <summary>A cart seen from above: a bed in the cart colour, inked round like a heap, with its axle across it.</summary>
    private void DrawTheCartChip(Rect2 box)
    {
        // ⭐ A86 §4.2: with the watercolour, the cart itself where its chip stood — laid once, kept (A85's cache).
        if (DrawPaintedBuilding(new RoofLook(RoofForm.Cart, RoofMaterial.Boards), box.GetCenter(), 0.34f, 0.22f, 0, HandcartColour, Condition.Sound, null, 0))
        {
            return;
        }

        DrawRect(box, HandcartColour);
        DrawRect(box, HeapEdge, filled: false, width: 2f);
        float y = box.Position.Y + (box.Size.Y / 2f);
        DrawLine(new Vector2(box.Position.X, y), new Vector2(box.End.X, y), HeapEdge, 1f);
    }

    /// <summary>
    /// The cart behind a pushing villager (Slice H, `handcart.md §8`): a small rectangle trailing the dot, against the
    /// way they are walking, in the cart colour.
    /// </summary>
    private void DrawTheCartBehind(Villager villager, Vector2 centre, float radius)
    {
        Vector2 heading = ToScreen(villager.LegTo) - ToScreen(villager.LegFrom);
        Vector2[] quad = CartQuad(centre, radius, heading);
        DrawColoredPolygon(quad, HandcartColour);
        for (int c = 0; c < 4; c++)
        {
            DrawLine(quad[c], quad[(c + 1) % 4], HeapEdge, 1f);
        }
    }

    /// <summary>
    /// The pushed cart's four corners — behind the dot along <paramref name="heading"/> (below it when they stand still),
    /// clear of the dot by a couple of pixels, as long as the dot is wide and a little narrower. Pure, for the probe.
    /// </summary>
    internal static Vector2[] CartQuad(Vector2 centre, float radius, Vector2 heading)
    {
        Vector2 forward = heading.LengthSquared() < 1e-6f ? new Vector2(0f, -1f) : heading.Normalized();
        Vector2 side = new(-forward.Y, forward.X);
        float length = Mathf.Max(3f, radius * 1.8f);
        float width = Mathf.Max(2f, radius * 1.2f);
        Vector2 cartCentre = centre - (forward * (radius + 2f + (length / 2f)));
        Vector2 along = forward * (length / 2f);
        Vector2 across = side * (width / 2f);
        return new[]
        {
            cartCentre - along - across,
            cartCentre + along - across,
            cartCentre + along + across,
            cartCentre - along + across,
        };
    }

    /// <summary>
    /// ⭐ A cart is seen (Slice H, `handcart.md §8`) — <b>a probe line</b>: the pushed cart's rectangle trails the dot
    /// against its heading and never covers it, a standing pusher's cart hangs below; the parked chip sits beside a
    /// building's door, outside its square, within a tile, and never on the heap chip of the same door — beside a store's
    /// and beside a workplace's (the market's and the post's chip, `handcart.md §13.5`); and the three drawings and the
    /// goods palette are one colour.
    /// </summary>
    public string ACartIsSeen()
    {
        var faults = new List<string>();
        var dot = new Vector2(100f, 100f);
        const float Radius = 5f;
        foreach ((Vector2 heading, string name) in new[] { (new Vector2(1f, 0f), "east"), (new Vector2(0f, 1f), "south"), (new Vector2(-3f, 4f), "south-west") })
        {
            Vector2[] quad = CartQuad(dot, Radius, heading);
            Vector2 cartCentre = (quad[0] + quad[2]) / 2f;
            Vector2 away = cartCentre - dot;
            float behind = away.Normalized().Dot(heading.Normalized());
            float nearest = quad.Min(c => c.DistanceTo(dot));
            if (behind > -0.999f || nearest <= Radius || away.Length() > Radius * 4f)
            {
                faults.Add($"walking {name} the cart sits {away.Length():F1}px off at cos {behind:F2}, nearest corner {nearest:F1}px from a {Radius}px dot");
            }
        }

        Vector2[] still = CartQuad(dot, Radius, Vector2.Zero);
        if (((still[0] + still[2]) / 2f).Y <= dot.Y)
        {
            faults.Add("a standing pusher's cart is not drawn below the dot");
        }

        SimWorld world = _world!;
        if (world.StoreBuildings.Count == 0)
        {
            faults.Add("no building to pose a parked cart beside");
        }
        else
        {
            GridPos door = world.StoreBuildings[0].Tile;
            Rect2 chip = CartChipRectOf(door);
            Rect2 heap = HeapRectOf(door);
            (Vector2 _, Rect2 building) = BuildingBoxOn(door)!.Value;
            if (chip.Intersects(building))
            {
                faults.Add("the parked cart is drawn under the building");
            }

            if (chip.GetCenter().DistanceTo(building.GetCenter()) > _pixelsPerTile * 1.6f)
            {
                faults.Add($"the parked cart is {chip.GetCenter().DistanceTo(building.GetCenter()) / _pixelsPerTile:F2} tiles from its door");
            }

            if (chip.Intersects(heap))
            {
                faults.Add("the parked cart sits on the heap chip of the same door");
            }

            // A works' cart sleeping at the same door (`handcart.md §13.2b`): under the household's chip, off the building, within reach.
            Rect2 night = OvernightCartChipRectOf(door, belowTheHouseholds: true);
            if (night.Intersects(chip) || night.Intersects(heap) || night.Intersects(building))
            {
                faults.Add("the works' cart sleeping at a door sits on the household's chip, the heap or the building");
            }

            if (night.GetCenter().DistanceTo(building.GetCenter()) > _pixelsPerTile * 2.2f)
            {
                faults.Add($"the works' cart sleeping at a door is {night.GetCenter().DistanceTo(building.GetCenter()) / _pixelsPerTile:F2} tiles from it");
            }

            if (OvernightCartChipRectOf(door, belowTheHouseholds: false) != chip)
            {
                faults.Add("a works' cart sleeping at a door with no household cart is not drawn in the household chip's place");
            }
        }

        // The trades' chip (`handcart.md §13.5`): the same geometry on a workplace's tile — the `workshop:` probe has marked a
        // builder's hut by now when the founding has no workplace, and a site's square is a building's square for this.
        if (world.Workplaces.Count == 0)
        {
            faults.Add("no workplace to pose a trade's parked cart beside");
        }
        else
        {
            GridPos works = world.Workplaces[0].Tile;
            Rect2 chip = CartChipRectOf(works);
            if (BuildingBoxOn(works) is not (Vector2 _, Rect2 building))
            {
                faults.Add("the workplace draws no square to keep the trade's parked cart out of");
            }
            else
            {
                if (chip.Intersects(building))
                {
                    faults.Add("the trade's parked cart is drawn under its building");
                }

                if (chip.GetCenter().DistanceTo(building.GetCenter()) > _pixelsPerTile * 1.6f)
                {
                    faults.Add($"the trade's parked cart is {chip.GetCenter().DistanceTo(building.GetCenter()) / _pixelsPerTile:F2} tiles from its door");
                }

                if (chip.Intersects(HeapRectOf(works)))
                {
                    faults.Add("the trade's parked cart sits on the heap chip of the same door");
                }
            }
        }

        if (ColourOf(StoreKind.Cart) != HandcartColour || GoodsPalette.ColourOf(Goods.Handcart) != HandcartColour)
        {
            faults.Add("the founders' cart, the handcart good and the cart colour are not one colour");
        }

        return faults.Count == 0
            ? "[widths] cart: ✅ the pushed cart trails the dot and never covers it, the parked chip sits beside a store's door and a workplace's clear of the heap, the founders' cart and the good share its colour"
            : $"[widths] cart: ⛔ {string.Join("; ", faults)}";
    }

    /// <summary>Every drawn heap chip and where it is — <b>the one place a chip's rectangle is decided</b>.</summary>
    /// <remarks>
    /// Two goods on one tile are two chips side by side, not one over the other. Shared by the
    /// draw and the click (D396), so what the player sees is what the player can hit — a
    /// second copy of the offset arithmetic would be the two-truths bug at the pointer.
    /// </remarks>
    private IEnumerable<(GroundStack Heap, Rect2 Box)> EveryHeapChip()
    {
        _heapsOnTile.Clear();
        _heapAlongOnTile.Clear();
        _heapsLaidOut.Clear();
        for (int i = 0; i < _world!.GroundStacks.Count; i++)
        {
            GroundStack heap = _world.GroundStacks[i];
            if (heap.Amount <= 0)
            {
                continue;
            }

            int nth = _heapsOnTile.GetValueOrDefault(heap.Position);
            _heapsOnTile[heap.Position] = nth + 1;

            if (PaintsBuildings)
            {
                // ⭐ A pile is as wide as its size, and pushed past its building by it (A159, `stock-piles.md §7`); a second
                // good on the tile lies beside the first by the first's width, not a chip's.
                // Stepped on from where the last heap on this tile lay until it is clear of every heap before it.
                float width = HeapWidthOf(PileLevel(heap.Amount));
                float along = _heapAlongOnTile.GetValueOrDefault(heap.Position);
                Rect2 piled = HeapRectOf(heap.Position, width, along);
                for (int step = 0; step < 80 && LiesOnAnEarlierHeap(heap.Position, piled); step++)
                {
                    along += piled.Size.X * 0.1f;
                    piled = HeapRectOf(heap.Position, width, along);
                }

                _heapAlongOnTile[heap.Position] = along;
                _heapsLaidOut.Add((heap.Position, piled));
                yield return (heap, piled);
                continue;
            }

            Rect2 box = HeapRectOf(heap.Position);
            box.Position += new Vector2(box.Size.X * 1.15f * nth, 0f);
            yield return (heap, box);
        }
    }

    /// <summary>The tile of the heap whose chip is under the point, if any (D396).</summary>
    /// <remarks>
    /// Asked before the building and the tile (the chip is drawn over both), and answered from
    /// the same rectangles the chips are drawn with. A chip is at least 3 px, which is a hard
    /// target far out; the pile is also listed on its tile's <i>What's here</i>, so the chip is
    /// a shortcut rather than the only way in.
    /// </remarks>
    private GridPos? HeapUnder(Vector2 screen)
    {
        if (_world is null)
        {
            return null;
        }

        foreach ((GroundStack heap, Rect2 box) in EveryHeapChip())
        {
            if (box.HasPoint(screen))
            {
                return heap.Position;
            }
        }

        return null;
    }

    /// <summary>Where a heap on a tile is drawn — <b>at the tile's lower-right corner, clear of any building on it</b> (D371).</summary>
    /// <remarks>
    /// <para>
    /// Joe, with a full granary and *"+420 on the ground"* on the panel: *"not seeing the visible
    /// heap at the door of a full granary — unless im missing it?"* He was not missing it; it was
    /// a 0.28-tile chip drawn 0.22 tile below the tile's centre — entirely INSIDE the building's
    /// 0.8-tile square, in a colour a shade off the granary's — and not drawn at all below seven
    /// pixels a tile. A heap at a door is the one heap the player most needs to see (D370 leaves
    /// it there on purpose), so it sits at the corner of the tile, past the building's edge, with
    /// a dark outline that reads on any fill, at every zoom.
    /// </para>
    /// </remarks>
    /// <remarks>
    /// <paramref name="further"/> (pixels, A159): how far past the heaps before it on the same tile a painted heap lies —
    /// beside them on open ground, further out from the building at a door, so a second pile never steps back over the roof.
    /// </remarks>
    /// <remarks>⭐ A518 (Joe's Ravenscar note, <i>"cart and fish on the water"</i>): kept off the water (<see cref="KeptDry"/>) — his 3,568
    /// fish lay on a land tile by the river, drawn at its lower right corner, on the water.</remarks>
    private Rect2 HeapRectOf(GridPos tile, float sizeInTiles = HeapSize, float further = 0f) =>
        KeptDry(HeapPlaceOf(tile, sizeInTiles, further, out Vector2 pivot), pivot);

    /// <summary>A heap's place before it is kept dry (<see cref="HeapRectOf"/>); <paramref name="pivot"/> is what it lies beside — the
    /// tile's centre on open ground, the building's at a door.</summary>
    private Rect2 HeapPlaceOf(GridPos tile, float sizeInTiles, float further, out Vector2 pivot)
    {
        float size = Mathf.Max(3f, _pixelsPerTile * sizeInTiles);
        Vector2 tileCentre = ToScreen(tile);
        Vector2 centre = tileCentre + (Vector2.One * (_pixelsPerTile * HeapOffset));
        pivot = tileCentre;

        // ⚠️ A FREE-PLACED BUILDING STRADDLES ITS TILE (D329), so a fixed corner of the tile can
        // still be under it — the cart at (−0.5, −0.5) covers the lower-right corner of (−1, −1).
        // With a building on the tile the heap goes just past the building's square, on the
        // side of the building the tile's centre is on (or to the lower right when they coincide).
        if (BuildingBoxOn(tile) is (Vector2 buildingCentre, Rect2 box))
        {
            Vector2 away = tileCentre - buildingCentre;
            if (away.LengthSquared() < 1e-6f)
            {
                away = Vector2.One;
            }

            away = away.Normalized();
            float toEdgeX = Mathf.Abs(away.X) < 1e-6f ? float.MaxValue : (box.Size.X / 2f) / Mathf.Abs(away.X);
            float toEdgeY = Mathf.Abs(away.Y) < 1e-6f ? float.MaxValue : (box.Size.Y / 2f) / Mathf.Abs(away.Y);
            float toEdge = Mathf.Min(toEdgeX, toEdgeY);
            centre = buildingCentre + (away * (toEdge + (size * 0.75f) + further));
            pivot = buildingCentre;
        }
        else
        {
            centre += new Vector2(further, 0f);
        }

        return new Rect2(centre - (Vector2.One * size / 2f), new Vector2(size, size));
    }

    /// <summary>The screen centre and bounding box of the building drawn over a tile, if any — a store, a workplace, a home or a library.</summary>
    private (Vector2, Rect2)? BuildingBoxOn(GridPos tile)
    {
        SimWorld world = _world!;
        object? here = WhatIsDrawnOver(tile);
        if (here is StoreBuilding store)
        {
            return BoxOf(ToScreen(store.Position), store.ExtentWidth * 0.8f, store.ExtentHeight * 0.8f, store.Facing.Raw);
        }

        if (here is Workplace workplace)
        {
            return BoxOf(ToScreen(workplace.Position), workplace.ExtentWidth * 0.8f, workplace.ExtentHeight * 0.8f, workplace.Facing.Raw);
        }

        if (here is Household household && household.HomePosition is Point home)
        {
            BuildingRow row = world.HomeRowOf(household);
            float share = DrawnShareOf(household.HomeKind);
            return BoxOf(ToScreen(home), row.ExtentWidth * share, row.ExtentHeight * share, household.HomeFacing.Raw);
        }

        if (here is Library library)
        {
            return BoxOf(ToScreen(library.Position), 0.8f, 0.8f, 0);
        }

        if (here is Well well)
        {
            return BoxOf(ToScreen(well.Position), well.ExtentWidth * 0.7f, well.ExtentHeight * 0.7f, well.Facing.Raw);
        }

        if (here is Monument monument)
        {
            return BoxOf(ToScreen(monument.Position), monument.ExtentWidth * 0.75f, monument.ExtentHeight * 0.75f, monument.Facing.Raw);
        }

        return null;

        (Vector2, Rect2) BoxOf(Vector2 centre, float wide, float tall, ushort facing)
        {
            Vector2[] quad = FootprintQuad(centre, wide, tall, facing);
            float left = float.MaxValue, right = float.MinValue, top = float.MaxValue, bottom = float.MinValue;
            foreach (Vector2 corner in quad)
            {
                left = Mathf.Min(left, corner.X);
                right = Mathf.Max(right, corner.X);
                top = Mathf.Min(top, corner.Y);
                bottom = Mathf.Max(bottom, corner.Y);
            }

            return (centre, new Rect2(left, top, right - left, bottom - top));
        }
    }

    /// <summary>
    /// What <see cref="BuildingBoxOn"/> draws its box round, by tile — kept until anything stands, moves or goes (D1313): every
    /// parked cart and heap asked it of every building in the village, every frame.
    /// </summary>
    private readonly Dictionary<GridPos, object?> _drawnOver = new();
    private (SimWorld? World, int Standing, int Building) _drawnOverAt;

    private object? WhatIsDrawnOver(GridPos tile)
    {
        SimWorld world = _world!;
        (SimWorld?, int, int) now = (world, world.SettledStandingGeneration, world.BuildingGeneration);
        if (_drawnOverAt != now)
        {
            _drawnOver.Clear();
            _drawnOverAt = now;
        }

        // ⚠️ A family moving into a standing house takes it over with nothing raised (`HouseholdSystem`): the old holder kept here has
        // no house any more, and is looked up again.
        if (!_drawnOver.TryGetValue(tile, out object? here) || here is Household { HomePosition: null })
        {
            _drawnOver[tile] = here = LookUpWhatIsDrawnOver(world, tile);
        }

        return here;
    }

    /// <summary>The building a box is drawn round on a tile, asked of every building.</summary>
    internal static object? LookUpWhatIsDrawnOver(SimWorld world, GridPos tile) =>
        (object?)world.StoreAt(tile) ?? (object?)world.WorkplaceCovering(tile) ?? (object?)world.HouseholdAt(tile)
        ?? (object?)world.LibraryCovering(tile) ?? (object?)world.WellCovering(tile) ?? world.MonumentCovering(tile);

    /// <summary>A heap's side, in tiles.</summary>
    private const float HeapSize = 0.28f;

    /// <summary>How far from the tile's centre a heap sits on a bare tile, on both axes.</summary>
    private const float HeapOffset = 0.36f;

    /// <summary>
    /// A heap on a store's tile is drawn beside the store, not under it — <b>a probe line</b> (D371).
    /// </summary>
    public string AHeapAtADoorIsSeen()
    {
        SimWorld world = _world!;
        if (world.StoreBuildings.Count == 0)
        {
            return "[widths] heaps: ⛔ no store to pose a heap beside";
        }

        StoreBuilding store = world.StoreBuildings[0];
        Rect2 heap = HeapRectOf(store.Tile);
        (Vector2 _, Rect2 building) = BuildingBoxOn(store.Tile)!.Value;

        // The heap must lie wholly outside the building's square and within a tile of it — beside
        // the door, not under the roof and not across the yard.
        bool clear = !heap.Intersects(building);
        bool beside = heap.GetCenter().DistanceTo(building.GetCenter()) < _pixelsPerTile * 1.2f;

        // ⭐ AND THE CHIP IS WHAT THE CLICK HITS (D396): pose a heap on the store's tile, ask what
        // is under the chip's centre, and expect the heap's tile back — not the store's card.
        // Posed and put back: the stack is added straight to the list and removed after.
        var posedHeap = new GroundStack { Position = store.Tile, Goods = Goods.Logs, Amount = 1 };
        world.GroundStacks.Add(posedHeap);
        GridPos? hit;
        try
        {
            hit = HeapUnder(heap.GetCenter());
        }
        finally
        {
            world.GroundStacks.Remove(posedHeap);
        }

        bool clickable = hit == store.Tile;

        return clear && beside && clickable
            ? $"[widths] heaps: ✅ a heap on {store.Name}'s tile draws {heap.Size.X:F0}px wide beside the building, "
                + $"{heap.GetCenter().DistanceTo(building.GetCenter()) / _pixelsPerTile:F2} tiles from its centre, and a click on the chip is the heap"
            : !clickable
                ? $"[widths] heaps: ⛔ a click on the chip at {heap.GetCenter()} resolves to {(hit is null ? "no heap" : hit.ToString())}, not the heap on {store.Tile}"
                : $"[widths] heaps: ⛔ a heap on {store.Name}'s tile draws {(clear ? "too far from" : "under")} the building — the door-heap is invisible";
    }

    /// <summary>
    /// ⭐ The red brush, end to end in the view — <b>a probe clause</b> (D494): with the tool in hand,
    /// the ghost over a tree says fine; a real stroke marks it; the zone trace makes a red fill of
    /// it; the fill's colour is a colour; and the take-back stroke leaves the village as it was.
    /// </summary>
    /// <remarks>
    /// ⛔ The probe cannot see drawing (D340): this checks the TRACE the draw reads, and that the
    /// colour it reads is not transparent — which is what a static field initialised before the tone
    /// it is made from would be. Posed on the first tree the brush will take, and put back.
    /// </remarks>
    public string ARedStrokeMarksAndTraces()
    {
        SimWorld world = _world!;
        GridPos? tree = null;
        for (int i = 0; i < world.Map.Tiles.Count && tree is null; i++)
        {
            GridPos at = world.Zones.PositionOf(i);
            if (world.Map.Tiles[i] == Terrain.Forest && world.CanPaintDestroy(at).Allowed && !world.Zones.AnyDestroyOn(at))
            {
                tree = at;
            }
        }

        if (tree is not GridPos tile)
        {
            return "no tree the red brush could take";
        }

        var faults = new System.Collections.Generic.List<string>();
        int before = world.Zones.DestroyTiles;
        SubTile centre = SubTile.Of(tile, SubTile.PerTile / 2, SubTile.PerTile / 2);
        try
        {
            BeginDestroying(1);
            if (ColourForTheBrushOn(tile, 1) != GhostFine)
            {
                faults.Add("the ghost over a tree is not the fine colour");
            }

            // ⚠️ And over bare grass it is REFUSED — the pose that tells the red verdict from the
            // homes brush's, which takes grass and trees alike (the tree alone scored zero).
            for (int i = 0; i < world.Map.Tiles.Count; i++)
            {
                GridPos open = world.Zones.PositionOf(i);
                if (world.Map.Tiles[i] == Terrain.Grass && world.CanPaintResidential(open).Allowed)
                {
                    if (ColourForTheBrushOn(open, 1) != GhostRefused)
                    {
                        faults.Add($"the ghost over bare grass at {open} is not refused");
                    }

                    break;
                }
            }

            PaintAround(centre, 1);
            if (!world.Zones.IsDestroy(tile))
            {
                faults.Add("a red stroke over a tree did not mark it");
            }

            TraceTheZonesIfTheyMoved(world.Zones);
            bool traced = _zoneFills.Exists(f => f.Layer == Layer.Destroy && f.Triangles.Length > 0);
            if (!traced)
            {
                faults.Add("the zone trace made no red fill of the mark");
            }

            if (DestroyColour.A < 0.2f || DestroyColour.R <= DestroyColour.G)
            {
                faults.Add($"the red fill's colour is {DestroyColour}");
            }

            PaintAround(centre, -1);
            if (world.Zones.DestroyTiles != before)
            {
                faults.Add($"the take-back stroke left {world.Zones.DestroyTiles - before} tiles marked");
            }
        }
        finally
        {
            SetTool(MapTool.None);
        }

        return faults.Count == 0 ? string.Empty : string.Join("; ", faults);
    }

    private static readonly Color HeapEdge = Ink;

    private void DrawVillagers()
    {
        SimWorld world = _world!;
        var stillAlive = new HashSet<int>();

        // Before anybody is drawn, because DrawnCentre reads what this writes and the click
        // test asks DrawnCentre too — one answer per frame, or the dot and the hit test
        // would disagree by a tile.
        AdvanceInterpolation(world);

        // ⭐ The band walking in or waiting to be greeted (D1101): placed once a frame, before anybody is drawn or clicked.
        PlaceTheBand(world);

        // ⭐ W4 (D912): the dead who wait for a grave, under a cloth, beneath the living who walk past.
        DrawTheWaitingDead(world);

        // ⭐ With the tick on, people standing up instead of dots (A93, `villager-art.md §3b`); off, the dots below, to the byte.
        if (PaintsPeople)
        {
            DrawThePeople(world, stillAlive);
            DrawTheBees(world);
            PruneTheDead(stillAlive);
            return;
        }

        for (int i = 0; i < world.Villagers.Count; i++)
        {
            Villager villager = world.Villagers[i];
            if (!villager.Alive)
            {
                continue;
            }

            stillAlive.Add(villager.Id);

            // Where they are drawn this frame — and the click test asks the same method,
            // so what the player aims at is what they hit (see DrawnCentre).
            Vector2 centre = DrawnCentre(villager);
            float radius = VillagerRadius;

            Color colour = villager.LifeStage switch
            {
                LifeStage.Child => ChildColour,
                LifeStage.Elder => ElderColour,
                _ => AdultColour,
            };

            // ⭐ The household's handcart behind whoever is pushing it (Slice H) — under the dot, so the person is never hidden.
            // A works' cart sleeping at the door (`handcart.md §13.2b`) is the chip beside the home, not a cart behind a sleeper.
            if (villager.PushingACart && !world.TheWorksCartSleepsWith(villager))
            {
                DrawTheCartBehind(villager, centre, radius);
            }

            DrawCircle(centre, radius, AtNight(colour));

            if (villager.Id == _selectedVillagerId)
            {
                DrawArc(centre, radius + 4f, 0f, Mathf.Tau, 24, AtNight(SelectedRing), 2f);
            }

            // ⭐ A nomad walking in carries the chevron (D573, Joe's note 4) until they are in.
            if (WalkInProgressOf(villager.Id) is float walking)
            {
                DrawTheArrivalMark(centre, radius, walking);
            }

            if (_mealShownUntil.TryGetValue(villager.Id, out double until))
            {
                float left = MealMarkLeft(until, _mealClock);
                if (left > 0f)
                {
                    DrawTheMealMark(centre, radius, left);
                }
                else
                {
                    _mealShownUntil.Remove(villager.Id);
                }
            }

            if (_pails.TryGetValue(villager.Id, out bool full))
            {
                DrawThePail(centre, radius, full);
            }
        }

        // ⭐ The band walking in or waiting to be greeted (D1101): a dot each, the chevron over it.
        foreach (Villager member in BandFigures)
        {
            Vector2 centre = ToScreen(_bandTiles[member.Id]);
            DrawCircle(centre, VillagerRadius, AtNight(member.LifeStage == LifeStage.Child ? ChildColour : AdultColour));
            DrawTheBandsMark(world, centre, VillagerRadius);
        }

        // ⭐ The minstrel on the road or at the tavern (D1324): a dot as anybody is.
        if (WhereTheMinstrelIs(world) is Vector2 minstrel)
        {
            DrawCircle(ToScreen(minstrel), VillagerRadius, AtNight(AdultColour));
        }

        // ⭐ A453: the greeting bubble over Tobin or the band while they wait, as with the people painted — over the leaves
        // after the canopy when it is drawn (A464).
        if (!MarksAfterTheCanopy)
        {
            DrawTheMarksOverTheLeaves(world);
        }

        // ⭐ And whoever is walking out (5b): gone from the sim, on the road to the edge, fading there, the chevron above.
        if (_walkOuts.Count > 0)
        {
            var leavers = new List<(Villager Who, Vector2 Tile, float Shown)>();
            AddTheLeavers(world, stillAlive, leavers);
            foreach ((Villager who, Vector2 tile, float shown) in leavers)
            {
                Vector2 centre = ToScreen(tile);
                Color colour = who.LifeStage switch
                {
                    LifeStage.Child => ChildColour,
                    LifeStage.Elder => ElderColour,
                    _ => AdultColour,
                };
                DrawCircle(centre, VillagerRadius, AtNight(new Color(colour, colour.A * shown)));
                DrawTheChevron(centre, VillagerRadius, shown);
            }
        }

        PruneTheDead(stillAlive);
    }

    /// <summary>
    /// ⭐ A pail at a villager's side (`water-need.md §5` step 6) — empty on the way to the well or the river, full of water on
    /// the way home. The art lane's to draw properly (`water-need.md §4`); this is the stand-in, in the map's own ink and water —
    /// painted and in the hand since A473 (<c>VillageMap.Pail.cs</c>): this draws only if those paintings are missing, and in the dots' look.
    /// </summary>
    private void DrawThePail(Vector2 centre, float radius, bool full)
    {
        float size = Mathf.Max(3f, radius * 0.8f);
        Vector2 at = centre + new Vector2(radius + (size * 0.7f), radius * 0.3f);
        Vector2 rimLeft = at + new Vector2(-size * 0.6f, -size * 0.5f);
        Vector2 rimRight = at + new Vector2(size * 0.6f, -size * 0.5f);
        Vector2 baseRight = at + new Vector2(size * 0.42f, size * 0.5f);
        Vector2 baseLeft = at + new Vector2(-size * 0.42f, size * 0.5f);
        if (full)
        {
            DrawColoredPolygon(new[] { rimLeft, rimRight, baseRight, baseLeft }, WaterTone);
        }

        DrawPolyline(new[] { rimLeft, baseLeft, baseRight, rimRight }, Ink, 1.5f);

        // The handle, over the rim (screen y runs down, so π → 2π sweeps above).
        DrawArc(at + new Vector2(0f, -size * 0.5f), size * 0.6f, Mathf.Pi, Mathf.Tau, 8, Ink, 1.2f);
    }

    /// <summary>
    /// Who carries a pail after this tick, from who carried one before it and everybody's state now (`water-need.md §5` step 6)
    /// — pure, so the probe can pose it. Walking to the well or the river: an empty pail. Drawing at either: a full one. Walking
    /// home with a full one: still full. <b>Anything else drops it</b> — home, or given up on the way (a well pulled down, a bank
    /// gone under) with nothing drawn, or dead.
    /// </summary>
    internal static Dictionary<int, bool> CarryTheWater(IReadOnlyDictionary<int, bool> before, IReadOnlyList<(int Id, VillagerState State)> living)
    {
        var after = new Dictionary<int, bool>();
        foreach ((int id, VillagerState state) in living)
        {
            switch (state)
            {
                case VillagerState.WalkingToTheWell or VillagerState.WalkingToTheRiver:
                    after[id] = false;
                    break;
                case VillagerState.DrawingWater or VillagerState.DrawingAtTheRiver:
                    after[id] = true;
                    break;
                case VillagerState.TravelingHome when before.TryGetValue(id, out bool full) && full:
                    after[id] = true;
                    break;
            }
        }

        return after;
    }

    /// <summary>
    /// ⭐ A small bowl just above a villager who is eating (gridless slice 7c, D531) — the dot's pause has a reason on
    /// screen. Fades as <paramref name="left"/> runs from 1 to 0 over <see cref="MealMarkSeconds"/>.
    /// </summary>
    private void DrawTheMealMark(Vector2 centre, float radius, float left)
    {
        float size = Mathf.Max(3f, radius * 0.9f);
        Vector2 at = centre + new Vector2(0f, -(radius + size + 2f));
        Color bowl = AtNight(new Color(MealMark, MealMark.A * left));

        // The bowl: the lower half of a circle (screen y runs down, so 0 → π sweeps below the rim), and its rim.
        DrawArc(at, size, 0f, Mathf.Pi, 10, bowl, 2f);
        DrawLine(at - new Vector2(size + 1f, 0f), at + new Vector2(size + 1f, 0f), bowl, 2f);
    }

    /// <summary>The meal mark's colour: a warm bread-crust, apart from the life-stage colours of the dots.</summary>
    private static readonly Color MealMark = new("#543d01");

    /// <summary>
    /// Roll each villager's glide forward when — and only when — the sim has actually
    /// taken a tick.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⛔⭐⭐ THIS IS THE JITTER (D169), and it was never in the sim.</b> The glide used to
    /// advance on <c>_alpha &gt;= 0.999</c>. <see cref="FixedTimestepDriver.Alpha"/> is the
    /// accumulator remainder in <c>[0,1)</c>, sampled once a frame, so that condition asks a
    /// frame to land in the last thousandth of a tick — which at any speed the game is
    /// actually watched at is a coin flip nobody wins for tens of seconds at a time. So
    /// <c>Previous</c> froze on a tile from some while ago.
    /// </para>
    /// <para>
    /// <b>What a frozen <c>Previous</c> looks like on screen is exactly what Joe described.</b>
    /// While the villager is more than a tile away from it, <see cref="DrawnCentre"/> snaps and
    /// nothing is wrong. The moment they are standing within one tile of it — which is most of
    /// the time for <em>a farmer working a small field or a forester working painted ground</em>
    /// — the lerp runs from the stale tile instead, so the dot jumps back to it as alpha resets
    /// at each tick and glides forward again: <b>a bounce between two tiles, once a tick, for as
    /// long as they stay put</b>. Nothing in the audit trail shows it, because nothing in the sim
    /// did it: a sweep of the whole of <c>Kith-20260822-000011.log</c> for a villager returning
    /// to a tile they had just left finds <b>15 in 10,476 ticks</b>, none of them a farmer at
    /// work.
    /// </para>
    /// <para>
    /// <b>The tick is the thing to watch, so watch the tick.</b> Alpha says how far through a
    /// tick we are and can never say that one ended.
    /// </para>
    /// </remarks>
    private void AdvanceInterpolation(SimWorld world)
    {
        bool tickAdvanced = world.Tick != _interpolatedThroughTick;
        _interpolatedThroughTick = world.Tick;

        for (int i = 0; i < world.Villagers.Count; i++)
        {
            Villager villager = world.Villagers[i];
            if (!villager.Alive)
            {
                continue;
            }

            Vector2 current = InViewTiles(villager.Position);

            // First sight of somebody — born, or the first frame of the run. They start
            // standing still rather than gliding in from nowhere.
            if (!_tiles.TryGetValue(villager.Id, out var known))
            {
                _tiles[villager.Id] = (current, current, Vector2.Zero, Vector2.Zero);
                continue;
            }

            if (!tickAdvanced)
            {
                continue;
            }

            // `known.Current` is where they were on the previous frame, and a sim position
            // only changes on a tick boundary — so it is where they stood last tick.
            _tiles[villager.Id] = (known.Current, current, known.FanCurrent, known.FanCurrent);
        }

        if (!tickAdvanced)
        {
            return;
        }

        NoteTheShepherds(world);
        NoteTheWork(world);
        NoteTheFolds(world);

        // A walk whose last nomad is in is forgotten here, once a tick, with the rest of the bookkeeping (D573) — and a
        // leaver who has reached the edge (5b).
        PruneTheFinishedWalkIns();
        PruneTheFinishedWalkOuts();

        // ⭐ And whose forge or oven is lit (A139) — once a tick, where the states change.
        NoteTheFires(world);

        // ⭐ AND WHOEVER ATE THIS TICK IS MARKED (D531) — once a tick, where the sim's fact changes.
        var ate = new List<int>();
        for (int i = 0; i < world.Villagers.Count; i++)
        {
            if (world.Villagers[i].Alive && world.Villagers[i].JustAte)
            {
                ate.Add(world.Villagers[i].Id);
            }
        }

        MarkTheMeals(_mealShownUntil, ate, _mealClock);

        // ⭐ AND WHO CARRIES WATER (`water-need.md §5` step 6) — once a tick, from the states, where the sim's fact changes.
        if (!ReferenceEquals(_pailsOf, world))
        {
            _pails = new Dictionary<int, bool>();
            _pailsOf = world;
        }

        var states = new List<(int Id, VillagerState State)>(world.Villagers.Count);
        for (int i = 0; i < world.Villagers.Count; i++)
        {
            if (world.Villagers[i].Alive)
            {
                states.Add((world.Villagers[i].Id, world.Villagers[i].State));
            }
        }

        _pails = CarryTheWater(_pails, states);

        // ⭐ THE CROWD FAN, ONCE A TICK, AMONG THE STANDING (D525). A villager who moved this tick is on their
        // way somewhere and keeps to their line; the people standing on a tile share its ring, ranked by id.
        // The new offset becomes the glide's far end — it slides there over the tick, as the position does.
        var everyone = new List<(int Id, GridPos Tile, bool Standing)>(world.Villagers.Count);
        for (int i = 0; i < world.Villagers.Count; i++)
        {
            Villager villager = world.Villagers[i];
            if (villager.Alive && _tiles.TryGetValue(villager.Id, out var known))
            {
                everyone.Add((villager.Id, villager.Tile, known.Previous == known.Current));
            }
        }

        foreach ((int id, Vector2 fan) in FanTargets(everyone))
        {
            var known = _tiles[id];
            _tiles[id] = (known.Previous, known.Current, known.FanPrevious, fan);
        }
    }

    /// <summary>
    /// Where each villager sits on their tile's crowd ring this tick (D525) — pure, so the probe can pose it.
    /// </summary>
    /// <remarks>
    /// <b>Only the standing are fanned</b>: a walker gets no offset, and does not count toward the ring of
    /// the people they pass. Rank is by id among the standing on a tile, so the arrangement is stable while
    /// nobody comes or goes, and nobody jitters.
    /// </remarks>
    internal static Dictionary<int, Vector2> FanTargets(IReadOnlyList<(int Id, GridPos Tile, bool Standing)> everyone)
    {
        var byTile = new Dictionary<GridPos, List<int>>();
        var fans = new Dictionary<int, Vector2>(everyone.Count);
        foreach ((int id, GridPos tile, bool standing) in everyone)
        {
            fans[id] = Vector2.Zero;
            if (!standing)
            {
                continue;
            }

            if (!byTile.TryGetValue(tile, out List<int>? here))
            {
                here = new List<int>();
                byTile[tile] = here;
            }

            here.Add(id);
        }

        foreach (List<int> here in byTile.Values)
        {
            if (here.Count <= 1)
            {
                continue;
            }

            here.Sort();
            for (int rank = 0; rank < here.Count; rank++)
            {
                float angle = Mathf.Tau * rank / here.Count;
                fans[here[rank]] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * FanRadiusTiles;
            }
        }

        return fans;
    }

    /// <summary>The fan drawn this frame: from last tick's place on the ring to this tick's, as alpha runs.</summary>
    internal static Vector2 FanDrawn(Vector2 previous, Vector2 current, float alpha) => previous.Lerp(current, alpha);

    /// <summary>
    /// Mark everybody in <paramref name="ate"/> as eating until <see cref="MealMarkSeconds"/> past <paramref name="now"/>
    /// (gridless slice 7c, D531) — pure, so the probe can pose it.
    /// </summary>
    internal static void MarkTheMeals(Dictionary<int, double> shownUntil, IReadOnlyList<int> ate, double now)
    {
        for (int i = 0; i < ate.Count; i++)
        {
            shownUntil[ate[i]] = now + MealMarkSeconds;
        }
    }

    /// <summary>A meal mark on somebody who died the tick they ate is dropped with them (D531). Pure, for the probe.</summary>
    internal static void ForgetTheMealsOfTheGone(Dictionary<int, double> shownUntil, ISet<int> stillAlive)
    {
        if (shownUntil.Count == 0)
        {
            return;
        }

        var gone = new List<int>();
        foreach (int id in shownUntil.Keys)
        {
            if (!stillAlive.Contains(id))
            {
                gone.Add(id);
            }
        }

        foreach (int id in gone)
        {
            shownUntil.Remove(id);
        }
    }

    /// <summary>How much of a meal mark is left at <paramref name="now"/>: 1 as it appears, 0 when it is gone.</summary>
    internal static float MealMarkLeft(double shownUntil, double now) =>
        (float)Math.Clamp((shownUntil - now) / MealMarkSeconds, 0d, 1d);

    /// <summary>How big a person is drawn, in pixels. Never smaller than a clickable dot.</summary>
    private float VillagerRadius => Mathf.Max(3f, _pixelsPerTile * 0.2f);

    /// <summary>
    /// Exactly where a villager is drawn on screen this frame.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>One method, because drawing and clicking must agree.</b> A person is not drawn at
    /// their sim tile: they glide between tiles as the tick plays out (<c>_alpha</c>) and they
    /// are fanned off a crowded tile so a household reads as a household. A hit test written
    /// against <c>villager.Position</c> would therefore miss by most of a tile for anybody
    /// walking, and by the fan radius for anybody standing at home — which is to say, it would
    /// miss whenever it mattered.
    /// </para>
    /// <para>
    /// Pure: it reads the interpolation bookkeeping and never writes it, so asking where
    /// somebody is drawn cannot move them.
    /// </para>
    /// </remarks>
    private Vector2 DrawnCentre(Villager villager)
    {
        Vector2 live = DrawnTile(villager);

        // ⭐ A nomad walking in is on the road, not at the camp (D573) — asked here, so the click lands on the dot.
        Vector2 tile = WalkInPlaceOf(villager.Id, live, out _) ?? live;
        return ToScreen(tile);
    }

    /// <summary>The ordinary glide, in the view's tile space: from last tick's place toward this one, fanned off a crowded tile.</summary>
    private Vector2 DrawnTile(Villager villager)
    {
        // ⭐ In and out by the door (A139): a place inside a building with one is drawn at its step.
        Vector2 current = AtTheDoor(InViewTiles(villager.Position), villager.State);
        bool seen = _tiles.TryGetValue(villager.Id, out var known);
        Vector2 previous = seen ? AtTheDoor(known.Previous, villager.State) : current;

        // Lerp from where they were to where they are. If they moved further than a
        // tick's walk — being born, moving house, or several ticks passing inside one frame
        // at 10× — snap instead, or they would glide across the map.
        bool snapped = Snaps(previous, current, SnapLine(_world!.LongestStride));
        // ⭐ A springy stride goes the way they walked, round the corners it passed (D1331), never straight through a wall.
        Vector2 drawTile = snapped ? current
            : _world.TurnsOnTheTickJustTaken(villager) is { Count: > 0 } turns ? AlongTheWay(previous, turns.Select(turn => AtTheDoor(InViewTiles(turn), villager.State)), current, (float)_alpha)
            : previous.Lerp(current, (float)_alpha);

        // ⭐ And the crowd fan glides with them (D525) — snapped with them too, so a teleport does not trail
        // its old place on a ring behind it.
        Vector2 fan = !seen ? Vector2.Zero
            : snapped ? known.FanCurrent
            : FanDrawn(known.FanPrevious, known.FanCurrent, (float)_alpha);

        // ⭐ A herdsman at a beast (A410) slows to a stop on his stride, stands, and walks on — from where the glide starts to where it ends.
        if (seen && ShepherdAt(villager, snapped ? current + known.FanCurrent : previous + known.FanPrevious, current + known.FanCurrent)
            is (Vector2 at, _))
        {
            return at;
        }

        return RoundTheFire(drawTile + fan);
    }

    /// <summary>
    /// ⭐ How far a villager may move in a tick and still be drawn gliding (D1029): the longest walking stride the ground
    /// allows (<see cref="SimWorld.LongestStride"/>) and an eighth of a tile — past it, a move is not a walk.
    /// </summary>
    /// <remarks>
    /// ⛔ It was √2 from the start, which held while packed earth's 1.25 was the longest stride (D463). W9's cobbles stride
    /// 1.67 and gravel 1.43, so every walking tick on a road snapped: a hop, then a freeze for the rest of the tick — D463's
    /// stutter back, 719 of 10,997 walking ticks in a year of Joe's <c>paving-hollowmere</c>. Read from the sim, so a cheaper
    /// road or deck moves the line with it.
    /// </remarks>
    internal static float SnapLine(Fixed longestStride) => InTiles(longestStride) + 0.125f;

    /// <summary>Pure (D1331): how far along the way by these turns somebody is, at one pace from end to end.</summary>
    internal static Vector2 AlongTheWay(Vector2 from, IEnumerable<Vector2> turns, Vector2 to, float alpha)
    {
        Vector2[] way = turns.Prepend(from).Append(to).ToArray();
        float left = Mathf.Clamp(alpha, 0f, 1f) * Enumerable.Range(1, way.Length - 1).Sum(i => way[i - 1].DistanceTo(way[i]));
        for (int i = 1; i < way.Length; i++)
        {
            float leg = way[i - 1].DistanceTo(way[i]);
            if (left <= leg && leg > 0f)
            {
                return way[i - 1].Lerp(way[i], left / leg);
            }

            left -= leg;
        }

        return to;
    }

    /// <summary>Whether a move from <paramref name="previous"/> to <paramref name="current"/> is drawn as a jump, not a glide.</summary>
    internal static bool Snaps(Vector2 previous, Vector2 current, float line) =>
        previous.DistanceSquaredTo(current) > line * line;

    /// <summary>
    /// ⭐ Paving glides (D1029) — <b>a probe line</b>: a walking tick at the longest stride this village's ground allows, along
    /// a row and on the diagonal, is drawn gliding, and a jump of two strides still snaps.
    /// </summary>
    internal string PavingGlides()
    {
        Fixed longest = _world!.LongestStride;
        float stride = InTiles(longest);
        float line = SnapLine(longest);
        var faults = new List<string>();
        var from = new Vector2(3f, 3f);
        if (Snaps(from, from + new Vector2(stride, 0f), line))
        {
            faults.Add($"a stride of {stride:F2} along a row snaps (the line is {line:F2})");
        }

        if (Snaps(from, from + (new Vector2(1f, 1f).Normalized() * stride), line))
        {
            faults.Add($"a stride of {stride:F2} on the diagonal snaps");
        }

        if (!Snaps(from, from + new Vector2(2f * stride, 0f), line))
        {
            faults.Add($"a jump of {2f * stride:F2} glides — a birth or a move would be drawn sliding across the map");
        }

        if (stride <= Mathf.Sqrt2)
        {
            faults.Add($"the longest stride is {stride:F2}, under √2 — no road was asked of, so the line was never tested");
        }

        return faults.Count == 0
            ? $"[widths] paving glides: ✅ a stride of {stride:F2} (the cobbles') glides along a row and on the diagonal; "
                + $"two snap (the line {line:F2})"
            : $"[widths] paving glides: ⛔ {string.Join("; ", faults)}";
    }

    /// <summary>
    /// Whoever the player just clicked on, or null if they clicked past everybody.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐ Clicking a villager on the map has never worked</b> — the map has only ever
    /// hit-tested buildings, so the roster was the sole way to select a person. Joe asked for
    /// it directly, and it is the obvious gesture: the people are the thing you are watching.
    /// </para>
    /// <para>
    /// <b>A person beats the ground they stand on.</b> Villagers are small and drawn on top of
    /// everything, and they stand on their own doorsteps constantly — so if the pointer is on
    /// somebody, they are what was meant, and the tile underneath is a click away by aiming
    /// anywhere else in it. The nearest of a crowd wins, which is what the fan is for.
    /// </para>
    /// <para>
    /// A little forgiveness on the radius, because a person is a four-pixel dot when the
    /// camera is out and a target you cannot hit is the same bug as a button behind a panel
    /// (D113). Not so much that the slack itself swallows a tile.
    /// </para>
    /// </remarks>
    private Villager? VillagerAt(Vector2 screen)
    {
        SimWorld world = _world!;
        // ⭐ A painted person is clicked by their body, not a dot's radius (A93) — and one indoors is not there to click.
        float reach = PersonReach + 4f;
        float nearest = reach * reach;
        Villager? hit = null;

        for (int i = 0; i < world.Villagers.Count; i++)
        {
            Villager villager = world.Villagers[i];
            if (!villager.Alive || (PaintsPeople && !ShownOnTheMap(world, villager)))
            {
                continue;
            }

            // Strictly nearer, so a tie goes to the lower id and the selection does not
            // flicker between two people standing on the same spot.
            float distance = DrawnCentre(villager).DistanceSquaredTo(screen);
            if (distance < nearest)
            {
                nearest = distance;
                hit = villager;
            }
        }

        return hit;
    }

    private bool InScope(int villagerId) =>
        _detail == MapDetail.All || (_detail == MapDetail.Selected && villagerId == _selectedVillagerId);

    /// <remarks>
    /// A switch rather than "forager, else assume trees". That shortcut was correct
    /// while there were two kinds of work; with four it drew the woodcutter's hut and
    /// the market as tree stands, so the map claimed the village had woodland it did
    /// not have.
    /// </remarks>
    internal static Color ColourOf(JobKind kind) => kind switch
    {
        JobKind.Forager => BerryColour,
        JobKind.Forester => TreeColour,
        JobKind.Woodcutter => HutColour,

        // ⭐ The river's own colour, lightened — a fishing hut should read as belonging to the
        // water it has to stand against, which is the one thing that decides where it can go.
        JobKind.Fisher => FisheryColour,

        // ⭐ The smith, the quarrier and the miner take their trade's own colour (D449) — they fell
        // to the market's until the mine, so a quarry drew as a stall.
        JobKind.Smith or JobKind.Quarrier or JobKind.Miner
            or JobKind.Miller or JobKind.Baker or JobKind.Herdsman or JobKind.Merchant or JobKind.Tailor or JobKind.Carpenter
            // ⭐ W3's brewery and tavern in their trades' own colours (A199, call 4) — they drew in the market's orange.
            or JobKind.Brewer or JobKind.TavernKeeper or JobKind.Herbalist
            // ⭐ And the chapel (7B), in its priest's colour.
            or JobKind.Priest
            // ⭐ And the apiary (7C), in its beekeeper's colour; and the creamery and the smokehouse (7G), in their trades'.
            or JobKind.Beekeeper or JobKind.DairyHand or JobKind.Smoker
            or JobKind.Sawyer or JobKind.Mason => TradeGlyph.ColourOf(kind), // 7H's two

        // ⭐ The clay pit's shelter in its turf's own green-brown (A511, `materials-art.md §2.3`): the digger's clay brown on turf read as boards.
        JobKind.ClayDigger => ClayPitTurfColour,

        // ⭐ The kiln's shed in weathered boards (A511, `materials-art.md §2.4`), not the potter's brick red: a shingle washed red reads
        // as a tile roof, and the kiln burns — the very lie 7H's seven slate-and-tile buildings tell (D1255).
        JobKind.Potter => KilnShedColour,
        _ => MarketColour,
    };

    /// <summary>Forget interpolation state for the dead, so ids can never be confused
    /// and the dictionary does not grow for the whole run.</summary>
    private void PruneTheDead(HashSet<int> stillAlive)
    {
        ForgetTheMealsOfTheGone(_mealShownUntil, stillAlive);

        if (_tiles.Count <= stillAlive.Count)
        {
            return;
        }

        var gone = new List<int>();
        foreach (KeyValuePair<int, (Vector2 Previous, Vector2 Current, Vector2 FanPrevious, Vector2 FanCurrent)> entry in _tiles)
        {
            if (!stillAlive.Contains(entry.Key))
            {
                gone.Add(entry.Key);
            }
        }

        foreach (int id in gone)
        {
            _tiles.Remove(id);
            _shepherdStops.Remove(id);
            _lastWork.Remove(id);
        }
    }
}
