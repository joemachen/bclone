using Godot;

namespace Kith.Game;

/// <summary>
/// ⭐ The oak look's top boards and the year's dial (<c>alternate-ui.md §2</c> rows 7–8, the build's step 2; Joe's call 2, A576:
/// four boards as pictured): the village's name carved on a signboard with the date on a plate across its foot, and a round dial
/// whose four quarters are washed by the seasons, the game's own painted season icons in them, an iron hand turned by the day.
/// The boards themselves are the theme's <c>board</c> and <c>board_dark</c> on a <see cref="PanelContainer"/>; the strip's own
/// pieces are moved onto them by <c>Main.OakBoards.cs</c>.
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

    /// <summary>
    /// The boards' room, logical px: their wood is 19 master px from the canvas's edge (≈ 9), and the paper inside it reads every ink
    /// at 4.5 : 1 from 33, 29, 35 and 35 master px in (the probe's <c>oak look:</c>; the first try, 16, 9, 16, 10, read 1.15 : 1 on
    /// the frame's shadow).
    /// </summary>
    internal static readonly Vector4 BoardRoom = new(16, 14, 17, 17);

    /// <summary>The height every board stands at, logical px — the three side by side, the sign taller by its crest and plate.</summary>
    internal const float BoardHeight = 64f;

    /// <summary>The longest date the plate holds (the probe's <c>bars:</c> pose), so the sign is one width all game.</summary>
    internal const string LongestDate = "Day 30, Autumn, Year 1234";

    /// <summary>The dial as drawn, logical px (the mock's 112 screen px over 1.35 is 83; a little less, as the boards are).</summary>
    internal const float DialSide = 74f;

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
/// The village's signboard (row 7): the body pointed and carved at its ends, its crest over the middle of its top, the name in
/// cream on the wood, the date on a paper plate across its foot. Laid out by hand, as the plate overlaps the body.
/// </summary>
internal sealed partial class OakSign : Container
{
    // The body's canvas is 800 × 212 master px, its hex from y 24 to 180; its points and scrolls take 110 px at each end.
    private const float BodyH = 212f, HexTop = 24f, HexBottom = 180f, Ends = 110f, Moulding = 17f;

    // The crest's canvas is 220 × 60, its (109, 50) on the body's top middle; the plate's top sits 34 px above the hex's foot.
    private const float CrestW = 220f, CrestH = 60f, CrestX = 109f, CrestY = 50f, PlateIn = 34f;

    private readonly StyleBox _body;
    private readonly Texture2D _crest;

    public OakSign(StyleBox body, Texture2D crest, StyleBox plateSkin, Label name, Label date)
    {
        Name = "OakSign";
        _body = body;
        _crest = crest;
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        MouseFilter = MouseFilterEnum.Pass;
        TheName = name;
        Plate = new PanelContainer { Name = "OakPlate", MouseFilter = MouseFilterEnum.Pass };
        Plate.AddThemeStyleboxOverride("panel", plateSkin);
        TheDate = date;
        date.HorizontalAlignment = HorizontalAlignment.Center;
        Plate.AddChild(date);
        AddChild(name);
        AddChild(Plate);
    }

    /// <summary>The name, in cream on the wood.</summary>
    internal Label TheName { get; }

    /// <summary>The date on its plate.</summary>
    internal Label TheDate { get; }

    /// <summary>The plate across the sign's foot.</summary>
    internal PanelContainer Plate { get; }

    private static float S => OakBoards.SignScale;

    /// <summary>Where the body's canvas starts, logical px from the sign's top: under the crest's rise.</summary>
    private static float BodyTop => (CrestY - HexTop) * S;

    /// <summary>The plate's width: room for the longest date, so the sign is one width whatever the day.</summary>
    private Vector2 PlateSize()
    {
        Vector2 plate = Plate.GetCombinedMinimumSize();
        Font font = TheDate.GetThemeFont("font");
        int size = TheDate.GetThemeFontSize("font_size");
        StyleBox skin = Plate.GetThemeStylebox("panel");
        float longest = font.GetStringSize(OakBoards.LongestDate, HorizontalAlignment.Left, -1, size).X
            + skin.GetMargin(Side.Left) + skin.GetMargin(Side.Right);
        return new Vector2(Mathf.Max(plate.X, longest), plate.Y);
    }

    public override Vector2 _GetMinimumSize()
    {
        Vector2 name = TheName.GetCombinedMinimumSize();
        Vector2 plate = PlateSize();
        float width = Mathf.Max(Mathf.Max(name.X, plate.X) + (2f * Ends * S), CrestW * S * 1.6f);
        float plateTop = BodyTop + ((HexBottom - PlateIn) * S);
        return new Vector2(Mathf.Ceil(width), Mathf.Ceil(Mathf.Max(BodyTop + (BodyH * S), plateTop + plate.Y)));
    }

    public override void _Notification(int what)
    {
        if (what == NotificationSortChildren)
        {
            Vector2 name = TheName.GetCombinedMinimumSize();
            Vector2 plate = PlateSize();
            float plateTop = BodyTop + ((HexBottom - PlateIn) * S);

            // The name in the middle of the wood between the moulding and the plate.
            float woodTop = BodyTop + ((HexTop + Moulding) * S);
            float middle = (woodTop + plateTop) / 2f;
            FitChildInRect(TheName, new Rect2((Size.X - name.X) / 2f, middle - (name.Y / 2f), name.X, name.Y));
            FitChildInRect(Plate, new Rect2((Size.X - plate.X) / 2f, plateTop, plate.X, plate.Y));
        }
        else if (what == NotificationDraw)
        {
            DrawStyleBox(_body, new Rect2(0f, BodyTop, Size.X, BodyH * S));
            DrawTextureRect(_crest, new Rect2((Size.X / 2f) - (CrestX * S), 0f, CrestW * S, CrestH * S), false);
        }
    }
}

/// <summary>
/// The year's dial (row 8): a round wooden dial, the four seasons washed in its quarters with the game's painted season icons
/// over them, clockwise from spring at the top right; an iron hand turned to the day. Drawn a little larger than its place, so it
/// reaches over its board's frame, as in the mocks.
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
        CustomMinimumSize = new Vector2(62f, 44f);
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

    /// <summary>The dial's centre in its own rect — nudged left, onto its board's end, as the mock lays it.</summary>
    internal Vector2 Middle => new((Size.X / 2f) - 4f, Size.Y / 2f);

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

        float r = OakBoards.DialSide * 0.25f;
        float side = OakBoards.DialSide * 0.2f;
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
