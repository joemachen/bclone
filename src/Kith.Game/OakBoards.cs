using Godot;

namespace Kith.Game;

/// <summary>
/// ⭐ The oak look's top boards and the year's dial (<c>alternate-ui.md §2</c> rows 7–8, the build's step 2; Joe's call 2, A576:
/// four boards as pictured): the village's name carved on a signboard with the date on a plate across its foot, and a round dial
/// whose four quarters are washed by the seasons, the game's own painted season icons in them, an iron hand turned by the day.
/// The boards themselves are the theme's <c>board</c> and <c>board_dark</c> on a <see cref="PanelContainer"/>; the strip's own
/// pieces are moved onto them by <c>Main.OakBoards.cs</c>.
/// ⭐ <b>The oak's next pass</b> (A581, Joe: <i>"do 1-4 (top bar)"</i>): the name larger and in capitals, the date on a ribbon tucked
/// into the sign where it had a plate, the dial a medallion in a bronze ring standing proud of its board, its seasons washed soft.
/// </summary>
/// <remarks>
/// Every part is painted in Photoshop (A561): <c>D:\Projects\brushes\altui\altui.jsx</c>, its 2 × masters in
/// <c>textures/ui/oak/</c>. The sign is three parts — its body, nine-sliced across its plain middle so a name of any length fits;
/// its crest; its date's plate — where the mocks' sign was one picture of one name.
/// </remarks>
internal static class OakBoards
{
    /// <summary>Logical px a master px for the boards — the mock's 0.62 screen px on Joe's 2560 × 1440 over his 1.35 a logical px.</summary>
    internal const float BoardScale = 0.46f;

    /// <summary>Logical px a master px for the sign — the mock's 420 screen px for its 800 master px, over 1.35.</summary>
    internal const float SignScale = 0.39f;

    /// <summary>Logical px a master px for the date's ribbon: its band 23 logical px tall, the date's line on it.</summary>
    internal const float RibbonScale = 0.5f;

    /// <summary>The name's size on the sign, in capitals (A581, Joe: <i>"the name bigger and in capitals"</i>; it was 22).</summary>
    internal const int NameSize = 26;

    /// <summary>
    /// The boards' room, logical px: their wood is 19 master px from the canvas's edge (≈ 9), and the paper inside it reads every ink
    /// at 4.5 : 1 from 33, 29, 35 and 35 master px in (the probe's <c>oak look:</c>; the first try, 16, 9, 16, 10, read 1.15 : 1 on
    /// the frame's shadow). ⭐ 14 and 15 at the sides since A581, so the four boards stand on one row at Joe's size — the probe
    /// still reads the inks at the paper's edge there.
    /// </summary>
    internal static readonly Vector4 BoardRoom = new(14, 14, 15, 17);

    /// <summary>The height every board stands at, logical px — the three side by side, the sign taller by its crest and plate.</summary>
    internal const float BoardHeight = 64f;

    /// <summary>A good's icon on its board, logical px (A581: <i>"a big icon"</i>; the strip's are 20).</summary>
    internal const float GoodsIcon = 26f;

    /// <summary>The wax badge on a good's icon, logical px.</summary>
    internal const float BadgeSide = 17f;

    /// <summary>The <i>+</i> that opens the rest of the goods, logical px.</summary>
    internal const float PlusSide = 24f;

    /// <summary>The widest figure a compact cell keeps room for, in its own face: past it the cell grows.</summary>
    internal const string WidestFigure = "88,888";

    /// <summary>The painted nomads' icon on their switch, logical px — the switch's words in its tooltip (A581).</summary>
    internal const float NomadsIcon = 24f;

    /// <summary>The longest date the ribbon holds (the probe's <c>bars:</c> pose), so the sign is one width all game.</summary>
    internal const string LongestDate = "Day 30, Autumn, Year 1234";

    /// <summary>
    /// The medallion as drawn, logical px — larger than the board's room, so its bronze ring stands over the board's frame above and
    /// below (A581, Joe: <i>"Larger, in a bronze ring that stands proud of the board"</i>; the step-2 dial was 74).
    /// </summary>
    internal const float DialSide = 92f;

    /// <summary>Where the medallion's centre stands from its slot's left, logical px — over the board's left end, as the picture lays it.</summary>
    internal const float DialCentreX = 18f;

    /// <summary>
    /// The air between the medallion's ring and the pause, logical px, past the row's own separation of 6 (pass 6, A590, Joe: <i>"add
    /// space between the season clock and the pause button (there is overlap)"</i> — the ring stood 6 over the pause's square; now its
    /// edge ends where the slot does, and the row's 6 is the air — the busy village's boards fit Joe's 1,422 by 20 and no more).
    /// </summary>
    internal const float DialGap = 0f;

    /// <summary>The room the medallion takes in its board's row, logical px: to its ring's right edge and the gap.</summary>
    internal static readonly Vector2 DialSlot = new(DialCentreX + (DialSide / 2f) + DialGap, 44f);

    /// <summary>The season icons' names in the quarters, clockwise from the top: the order of <c>Season</c> (Fall's icon is autumn).</summary>
    internal static readonly string[] SeasonIcons = { "spring", "summer", "autumn", "winter" };

    /// <summary>The hand's angle on the dial, degrees clockwise from the top: the middle of this day of the year.</summary>
    internal static float HandAngle(int dayOfYear, int daysInYear) =>
        daysInYear <= 0 ? 0f : 360f * (Mathf.Clamp(dayOfYear, 0, daysInYear - 1) + 0.5f) / daysInYear;

    /// <summary>A board of the oak (<c>board</c>, paper; <c>board_dark</c>, the speeds' wood) holding <paramref name="content"/>.</summary>
    internal static PanelContainer Board(StyleBox skin, Control content)
    {
        var board = new PanelContainer
        {
            Name = "OakBoard",
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
            CustomMinimumSize = new Vector2(0f, BoardHeight),
            MouseFilter = Control.MouseFilterEnum.Pass,
        };
        board.AddThemeStyleboxOverride("panel", skin);
        content.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        board.AddChild(content);
        return board;
    }
}

/// <summary>
/// ⭐ The people's board's content with the visitors' chips hung under it (A581) — a band coming, the carter, the minstrel: its
/// size is the counts' alone, the chips laid below its board's frame and right-aligned to it, so a visitor never lengthens the row
/// (Joe: <i>"Nothing drops under the sign at his window size"</i>). Drawn and pressed where they hang: nothing clips them.
/// </summary>
internal sealed partial class OakHang : Container
{
    /// <summary>How far under the content's foot the chips hang, logical px: the board's frame below it and a gap.</summary>
    private readonly float _drop;

    public OakHang(Control counts, Control chips, float drop)
    {
        Name = "OakHang";
        _drop = drop;
        Counts = counts;
        Chips = chips;
        MouseFilter = MouseFilterEnum.Pass;
        AddChild(counts);
        AddChild(chips);
    }

    /// <summary>What stands on the board — the counts and the nomads' switch.</summary>
    internal Control Counts { get; }

    /// <summary>The visitors' chips, hung below.</summary>
    internal Control Chips { get; }

    public override Vector2 _GetMinimumSize() => Counts.GetCombinedMinimumSize();

    public override void _Notification(int what)
    {
        if (what == NotificationSortChildren)
        {
            FitChildInRect(Counts, new Rect2(Vector2.Zero, Size));
            Vector2 chips = Chips.GetCombinedMinimumSize();
            FitChildInRect(Chips, new Rect2(Size.X - chips.X, Size.Y + _drop, chips.X, chips.Y));
        }
    }
}

/// <summary>
/// The village's signboard (row 7): the body pointed and carved at its ends, its crest over the middle of its top, the name in
/// cream on the wood in capitals, the date on a paper ribbon across its foot, its ends folded in behind the wood (A581). Laid out by
/// hand, as the ribbon overlaps the body.
/// </summary>
internal sealed partial class OakSign : Container
{
    // The body's canvas is 800 × 212 master px, its hex from y 24 to 180; its points and carving take 110 px at each end, the
    // carving 80 at the middle's height, where the name stands (the foot, where the ribbon is, narrows to the full 110).
    private const float BodyH = 212f, HexTop = 24f, HexBottom = 180f, Ends = 110f, NameEnds = 82f, Moulding = 17f;

    // The crest's canvas is 220 × 60, its (109, 50) on the body's top middle.
    private const float CrestW = 220f, CrestH = 60f, CrestX = 109f, CrestY = 50f;

    // The ribbon's canvas is 420 × 100 master px: its band from y 26 to 72, each fold 26 px wide; the band's top sits 9 logical px
    // above the hex's foot, so it crosses the sign's lower edge.
    private const float BandTop = 26f, Fold = 26f, BandOverlap = 9f;

    private readonly StyleBox _body;
    private readonly Texture2D _crest;

    public OakSign(StyleBox body, Texture2D crest, StyleBox ribbonSkin, Label name, Label date)
    {
        Name = "OakSign";
        _body = body;
        _crest = crest;
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        MouseFilter = MouseFilterEnum.Pass;
        TheName = name;
        Ribbon = new PanelContainer { Name = "OakRibbon", MouseFilter = MouseFilterEnum.Pass };
        Ribbon.AddThemeStyleboxOverride("panel", ribbonSkin);
        TheDate = date;
        date.HorizontalAlignment = HorizontalAlignment.Center;
        date.VerticalAlignment = VerticalAlignment.Center;
        Ribbon.AddChild(date);
        AddChild(name);
        AddChild(Ribbon);
    }

    /// <summary>The name, in cream on the wood.</summary>
    internal Label TheName { get; }

    /// <summary>The date on its ribbon.</summary>
    internal Label TheDate { get; }

    /// <summary>The ribbon across the sign's foot.</summary>
    internal PanelContainer Ribbon { get; }

    private static float S => OakBoards.SignScale;

    /// <summary>Where the body's canvas starts, logical px from the sign's top: under the crest's rise.</summary>
    private static float BodyTop => (CrestY - HexTop) * S;

    /// <summary>The ribbon's size: room for the longest date, so the sign is one width whatever the day; its painted height.</summary>
    private Vector2 RibbonSize()
    {
        Vector2 ribbon = Ribbon.GetCombinedMinimumSize();
        Font font = TheDate.GetThemeFont("font");
        int size = TheDate.GetThemeFontSize("font_size");
        StyleBox skin = Ribbon.GetThemeStylebox("panel");
        float longest = font.GetStringSize(OakBoards.LongestDate, HorizontalAlignment.Left, -1, size).X
            + skin.GetMargin(Side.Left) + skin.GetMargin(Side.Right);
        return new Vector2(Mathf.Max(ribbon.X, longest), Mathf.Max(ribbon.Y, 100f * OakBoards.RibbonScale));
    }

    /// <summary>The ribbon's top, logical px from the sign's: its band crossing the body's foot.</summary>
    private static float RibbonTop => BodyTop + (HexBottom * S) - BandOverlap - (BandTop * OakBoards.RibbonScale);

    public override Vector2 _GetMinimumSize()
    {
        Vector2 name = TheName.GetCombinedMinimumSize();
        Vector2 ribbon = RibbonSize();

        // The ribbon's folds may run past the plain middle onto the sign's pointed ends; its band may not.
        float band = ribbon.X - (2f * Fold * OakBoards.RibbonScale);
        float width = Mathf.Max(Mathf.Max(name.X + (2f * NameEnds * S), band + (2f * Ends * S)), CrestW * S * 1.6f);
        return new Vector2(Mathf.Ceil(width), Mathf.Ceil(Mathf.Max(BodyTop + (BodyH * S), RibbonTop + ribbon.Y)));
    }

    public override void _Notification(int what)
    {
        if (what == NotificationSortChildren)
        {
            Vector2 name = TheName.GetCombinedMinimumSize();
            Vector2 ribbon = RibbonSize();

            // The name in the middle of the wood between the moulding and the ribbon's band.
            float woodTop = BodyTop + ((HexTop + Moulding) * S);
            float middle = (woodTop + RibbonTop + (BandTop * OakBoards.RibbonScale)) / 2f;
            FitChildInRect(TheName, new Rect2((Size.X - name.X) / 2f, middle - (name.Y / 2f), name.X, name.Y));
            FitChildInRect(Ribbon, new Rect2((Size.X - ribbon.X) / 2f, RibbonTop, ribbon.X, ribbon.Y));
        }
        else if (what == NotificationDraw)
        {
            DrawStyleBox(_body, new Rect2(0f, BodyTop, Size.X, BodyH * S));
            DrawTextureRect(_crest, new Rect2((Size.X / 2f) - (CrestX * S), 0f, CrestW * S, CrestH * S), false);
        }
    }
}

/// <summary>
/// The year's dial (row 8): a medallion in a bronze ring (A581; a wooden dial until then), the four seasons washed soft in its
/// quarters with the game's painted season icons over them, clockwise from spring at the top right; an iron hand turned to the
/// day. Drawn larger than its place, so its ring stands over its board's frame, as in Joe's picture.
/// </summary>
internal sealed partial class OakDial : Control
{
    // The face and the hand are 256 master px, their centre at (126, 126).
    private const float Master = 256f, Centre = 126f;

    private readonly Texture2D _face;
    private readonly Texture2D _hand;
    private readonly Texture2D?[] _seasons;
    private readonly System.Func<(int Day, int Days)> _when;

    public OakDial(Texture2D face, Texture2D hand, System.Func<(int Day, int Days)> when)
    {
        Name = "OakDial";
        _face = face;
        _hand = hand;
        _when = when;
        _seasons = System.Array.ConvertAll(OakBoards.SeasonIcons, s => UiIcons.Find("time", s));
        CustomMinimumSize = OakBoards.DialSlot;
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        MouseFilter = MouseFilterEnum.Pass;
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
    }

    /// <summary>The day of the year the hand was last drawn at, and the year's days — the probe reads it.</summary>
    internal (int Day, int Days) Shown { get; private set; } = (-1, 0);

    /// <summary>The angle the hand is drawn at, degrees clockwise from the top.</summary>
    internal float Angle => OakBoards.HandAngle(Shown.Day, Shown.Days);

    /// <summary>How many quarters hold their season's painted icon.</summary>
    internal int SeasonsPainted => System.Array.FindAll(_seasons, t => t is not null).Length;

    /// <summary>The medallion's centre in its own rect — nudged left, over its board's end, as the picture lays it.</summary>
    internal Vector2 Middle => new(OakBoards.DialCentreX, Size.Y / 2f);

    /// <summary>A redraw only when the day has turned — one comparison a frame, never a picture (the clock is the tick's).</summary>
    public override void _Process(double delta)
    {
        (int, int) now = _when();
        if (now != Shown)
        {
            Shown = now;
            QueueRedraw();
        }
    }

    public override void _Draw()
    {
        float k = OakBoards.DialSide / Master;
        Vector2 c = Middle;
        var square = new Rect2(-Centre * k, -Centre * k, Master * k, Master * k);
        DrawTextureRect(_face, new Rect2(c + square.Position, square.Size), false);

        // The face is the inner 96 of the 126 master px to the ring; the icons half way out on it.
        float r = OakBoards.DialSide * 0.2f;
        float side = OakBoards.DialSide * 0.17f;
        for (int q = 0; q < 4; q++)
        {
            if (_seasons[q] is not { } icon)
            {
                continue;
            }

            float a = Mathf.DegToRad((q * 90f) + 45f - 90f);
            Vector2 at = c + new Vector2(r * Mathf.Cos(a), r * Mathf.Sin(a));
            DrawTextureRect(icon, new Rect2(at - new Vector2(side / 2f, side / 2f), side, side), false);
        }

        DrawSetTransform(c, Mathf.DegToRad(Angle), Vector2.One);
        DrawTextureRect(_hand, square, false);
        DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
    }
}
