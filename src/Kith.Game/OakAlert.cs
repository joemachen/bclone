using Godot;
using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

/// <summary>
/// ⭐ The oak look's alerts and the log's lines (<c>alternate-ui.md §2</c> rows 12–13, the build's step 4; Joe's calls 5 and 6, A576:
/// <i>"All as recommended"</i> — the picture the place itself, the seal by the answer). An alert is a broader walnut frame capped in
/// bronze with a double rule and leaves inked in its corners; a wax seal at its head, verdigris for tidings, ochre for a warning,
/// rubric for a misfortune (<c>hud.md §10</c>: red is wrong); the title's first letter an illuminated initial; a framed picture of
/// the map; a divider; the answer on a plaque, in the game's own words. The log's lines keep their colours, on a thin rule down the
/// log's left with a bead at each day stamp. <c>Main.OakAlert.cs</c> puts them on.
/// </summary>
/// <remarks>
/// Every part is painted in Photoshop (A561): <c>D:\Projects\brushes\altui\altui.jsx</c>, its 2 × masters in <c>textures/ui/oak/</c> —
/// the frame (the mocks' <c>panel</c>, <c>alert</c> here), the seals, the initial and the divider as mocked (A573–A575); the log's
/// rule and bead, and the picture's frame, new for the build. The picture is the game's own map, drawn by a second
/// <see cref="VillageMap"/> as the title's picture is (A234) — nothing to paint for it.
/// </remarks>
internal static class OakAlert
{
    /// <summary>Logical px a master px for an alert's frame: its 720 master px wide frame at the banner's 460 or so, its corners
    /// (caps and leaves, 140 master px) never stretched.</summary>
    internal const float FrameScale = 0.45f;

    /// <summary>The frame's fixed corners, master px: the bronze caps and the inked leaves inside the double rule.</summary>
    internal static readonly Vector4 FrameCorners = new(140, 140, 140, 140);

    /// <summary>
    /// The alert's room, logical px: inside the double rule (50 master px in, ≈ 23) at the sides; under the leaves at the top
    /// (they reach 140 master px, ≈ 63, and the title starts there); at the foot the plaques are centred between the leaves.
    /// </summary>
    internal static readonly Vector4 Room = new(32, 62, 34, 32);

    /// <summary>Logical px a master px for a seal: 180 master px at ≈ 72.</summary>
    internal const float SealScale = 0.4f;

    /// <summary>Where the seal's centre stands, logical px below the frame's top edge — on the wood, half of it over the top.</summary>
    internal const float SealDrop = 10f;

    /// <summary>
    /// The initial's side, logical px; its letter's size — the letter filling its gilt square, not floating in it (pass 6, A590, Joe:
    /// <i>"fix the spacing on the desinger letter at the beginning of the alert (or maybe make it larger to fill the space?)"</i>; shown
    /// both, the square kept at 34 or grown to 46, he picked the larger, A591: <i>"B, but have the baseline at the same place for the
    /// bottom of the letter and the rest of the sentence so it is all level"</i> — the rest of the title stands on the letter's line,
    /// <see cref="OakTitleFace"/>).
    /// </summary>
    internal const float InitialSide = 46f;

    internal const int InitialLetterSize = 40;

    /// <summary>Between the initial and the rest of the title: none, so the word reads on from its letter, as in his picture (it was 6).</summary>
    internal const int InitialGap = 0;

    /// <summary>
    /// The head row's indent from the room's left, logical px (pass 7, A596, Joe: <i>"the letter size is great now, but there is a conflict
    /// with the flourish behind the letter - can we work on the spacing of all of that so it isnt crowded/overlapping?"</i>): B's square,
    /// at the room's edge, stood on the spiral that ends the corner's vine (master x 60–84, y 135–157); 14 clears it by 18 master px.
    /// </summary>
    internal const float HeadIndent = 14f;

    /// <summary>
    /// The countdown's length, seconds of real time (A597): the banner's own fourteen (<c>PassingMomentMsec</c>, D1223's) — Joe named no
    /// other, and kept it (pass 8, A598). The village's speed does not touch it (his answer); a pause holds it; the pointer on the alert
    /// keeps the line full, and it starts again from full when the pointer leaves (D1393, his <i>"go back to the timer resetting if the
    /// mouse is focused on the alert window"</i>; A598 had turned that off).
    /// </summary>
    internal const float CountdownSeconds = 14f;

    /// <summary>The line's trace where its time has gone: the whole of it, this faint (the mock's).</summary>
    internal const float CountdownTrace = 0.25f;

    /// <summary>The sprig at the line's middle, master px of the 640: never counted away, the alert closes when the line reaches it.</summary>
    internal static readonly (float From, float To) Sprig = (292f, 350f);

    /// <summary>
    /// The line left after a step of <paramref name="seconds"/>: full while the pointer is on the alert or the tick is cleared, held while
    /// the village is paused, else shorter by the step's share of <see cref="CountdownSeconds"/>, to nothing.
    /// </summary>
    internal static float CountDown(float left, double seconds, bool on, bool paused, bool pointerOn) =>
        !on || pointerOn ? 1f : paused ? left : Mathf.Max(0f, left - (float)(seconds / CountdownSeconds));

    /// <summary>What of a line <paramref name="width"/> master px wide stands with <paramref name="left"/> of it left: the middle, both ends
    /// eaten alike, and the sprig always (overlapping spans merged, so nothing is drawn twice).</summary>
    internal static System.Collections.Generic.List<(float From, float To)> Spans(float left, float width)
    {
        float mid = width / 2f, reach = Mathf.Clamp(left, 0f, 1f) * mid;
        float from = mid - reach, to = mid + reach;
        float sFrom = Sprig.From * width / 640f, sTo = Sprig.To * width / 640f;
        return to - from <= 0f || to < sFrom || from > sTo
            ? new() { (sFrom, sTo) }
            : new() { (Mathf.Min(from, sFrom), Mathf.Max(to, sTo)) };
    }

    /// <summary>The divider's size, logical px: its 640 × 40 master at half.</summary>
    internal static readonly Vector2 DividerSize = new(320f, 20f);

    /// <summary>The picture's height, logical px; it runs the alert's text width.</summary>
    internal const float PictureHeight = 150f;

    /// <summary>The picture's frame's scale and its fixed edges, master px (the inked rule and the wash, 40 in).</summary>
    internal const float PictureFrameScale = 0.5f;

    internal static readonly Vector4 PictureFrameEdges = new(40, 40, 40, 40);

    /// <summary>Viewport px a logical px for the picture — drawn at twice its size, so it is crisp at Joe's 75 % and at 150 %.</summary>
    internal const float PictureOversample = 2f;

    /// <summary>The picture's zoom, viewport px a tile: 12 logical px a tile, about 33 tiles across a 400-wide picture.</summary>
    internal const float PicturePixelsPerTile = 24f;

    /// <summary>The most frames the picture is drawn for while its figures are painted (the title's picture's own bound).</summary>
    internal const int PictureMostFrames = 60;

    /// <summary>The most frames the picture waits for the live map to draw the tick, before drawing anyway (D1313).</summary>
    internal const int PictureMostWaited = 30;

    /// <summary>The plaque's least width under an alert, logical px — centred, as mocked, not run across the panel.</summary>
    internal const float PlaqueWidth = 150f;

    /// <summary>The log's extra room at its left, logical px: the rule and its beads stand in it, clear of the words.</summary>
    internal const float LogRoom = 16f;

    /// <summary>The rule's centre in that room, logical px from the log's left; the rule's width; a bead's side.</summary>
    internal const float RuleX = 7f;

    internal const float RuleWidth = 8f;

    internal const float BeadSide = 10f;

    /// <summary>
    /// Where an alert's picture looks, in the map's view tiles (a tile's centre at its own x, y): Joe's call 5, refined — <i>"A: the
    /// village's heart"</i>, worded to him as <i>the town hall, or the founding site before the hall stands</i> (A587). The hall's centre,
    /// where the map draws it; before it stands, the founding site. A moment carries no place of its own (the sim's <c>Moment.cs</c>);
    /// giving it one is a systems slice on HANDOFF's open list, and this is where it would be read.
    /// </summary>
    internal static Vector2 PlaceOf(Point? hall, GridPos founding) =>
        hall is Point at ? VillageMap.TileOf(at) : new Vector2(founding.X, founding.Y);

    /// <summary>The seal's part for a moment's tone (call 6, A576): the answer decides it, not always red.</summary>
    internal static string SealOf(MomentTone tone) => tone switch
    {
        MomentTone.Warning => "seal_warning",
        MomentTone.Misfortune => "seal_misfortune",
        _ => "seal_tidings",
    };

    /// <summary>A title's first letter, for its initial, and the rest of it, which the head draws after it.</summary>
    internal static (string Letter, string After) SplitTheTitle(string title)
    {
        string trimmed = title.TrimStart();
        if (trimmed.Length == 0)
        {
            return (string.Empty, string.Empty);
        }

        int first = char.IsSurrogate(trimmed[0]) && trimmed.Length > 1 ? 2 : 1;
        return (trimmed[..first].ToUpperInvariant(), trimmed[first..].TrimStart());
    }
}

/// <summary>
/// An alert's initial: the painted gilt square, the title's first letter set in it in rubric. ⚠️ <b>The title label is unchanged</b> —
/// its text is the one <c>ShowAnyMoment</c> sets and the probe reads — and drawn unseen; its <see cref="OakTitleFace"/> draws the rest.
/// </summary>
internal sealed partial class OakInitial : Control
{
    private readonly Label _title;
    private readonly Texture2D _gilt;
    private readonly Color _ink;

    internal OakInitial(Label title, Texture2D gilt, Color ink)
    {
        Name = "OakInitial";
        _title = title;
        _gilt = gilt;
        _ink = ink;
        MouseFilter = MouseFilterEnum.Ignore;
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        CustomMinimumSize = new Vector2(OakAlert.InitialSide, OakAlert.InitialSide);
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        title.Draw += QueueRedraw;
    }

    /// <summary>The letter in the square: the title's first.</summary>
    internal string Letter => OakAlert.SplitTheTitle(_title.Text).Letter;

    /// <summary>Where the letter stands, in the square's own px from its top: its line, which the rest of the title stands on too (A591).</summary>
    internal float LetterBaseline
    {
        get
        {
            Font font = _title.GetThemeFont("font");
            return (Size.Y / 2f) + ((font.GetAscent(OakAlert.InitialLetterSize) - font.GetDescent(OakAlert.InitialLetterSize)) / 2f);
        }
    }

    /// <summary>The letter's ink, for the probe.</summary>
    internal Color Ink => _ink;

    public override void _Draw()
    {
        DrawTextureRect(_gilt, new Rect2(Vector2.Zero, Size), false);
        string letter = Letter;
        if (letter.Length == 0)
        {
            return;
        }

        Font font = _title.GetThemeFont("font");
        Vector2 wide = font.GetStringSize(letter, HorizontalAlignment.Left, -1, OakAlert.InitialLetterSize);
        DrawString(font, new Vector2((Size.X - wide.X) / 2f, LetterBaseline), letter, HorizontalAlignment.Left, -1, OakAlert.InitialLetterSize, _ink);
    }
}

/// <summary>
/// The title after its initial: drawn over the unseen title label, in its own face, size and ink — on the initial's line, so the
/// letter's foot and the words' stand level (A591, Joe: <i>"so it is all level"</i>).
/// </summary>
internal sealed partial class OakTitleFace : Control
{
    private readonly Label _title;
    private readonly OakInitial _initial;

    internal OakTitleFace(Label title, OakInitial initial)
    {
        Name = "OakTitleFace";
        _title = title;
        _initial = initial;
        initial.Resized += QueueRedraw;
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        title.Draw += QueueRedraw;
    }

    /// <summary>What it draws: the title less its first letter.</summary>
    internal string Shows => OakAlert.SplitTheTitle(_title.Text).After;

    /// <summary>
    /// The words' line in this face's own px: the initial's, carried across the head they share (the title label and the initial are
    /// both the head's children; this face fills the label).
    /// </summary>
    internal float Baseline => _initial.Position.Y + _initial.LetterBaseline - _title.Position.Y - Position.Y;

    public override void _Draw()
    {
        Font font = _title.GetThemeFont("font");
        int size = _title.GetThemeFontSize("font_size");
        DrawString(font, new Vector2(0f, Baseline), Shows, HorizontalAlignment.Left, Size.X, size, _title.GetThemeColor("font_color"));
    }
}

/// <summary>A painted part drawn at a fixed size, centred in its row: the alert's divider.</summary>
internal sealed partial class OakCentred : Control
{
    private readonly Texture2D _part;
    private readonly Vector2 _size;

    internal OakCentred(string name, Texture2D part, Vector2 size)
    {
        Name = name;
        _part = part;
        _size = size;
        MouseFilter = MouseFilterEnum.Ignore;
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        CustomMinimumSize = new Vector2(0f, size.Y);
    }

    internal Texture2D Part => _part;

    /// <summary>How much of the line is left, 1 to 0 (A597): the countdown's; a divider that counts nothing stays at 1.</summary>
    internal float Left
    {
        get => _left;
        set
        {
            float left = Mathf.Clamp(value, 0f, 1f);
            if (left != _left)
            {
                _left = left;
                QueueRedraw();
            }
        }
    }

    private float _left = 1f;

    public override void _Draw()
    {
        var at = new Rect2((Size.X - _size.X) / 2f, (Size.Y - _size.Y) / 2f, _size);
        if (_left >= 1f)
        {
            DrawTextureRect(_part, at, false);
            return;
        }

        // the whole line a faint trace, so the time gone shows; over it, what is left, and the sprig, which never goes
        DrawTextureRect(_part, at, false, new Color(1f, 1f, 1f, OakAlert.CountdownTrace));
        float w = _part.GetWidth(), h = _part.GetHeight(), k = _size.X / w;
        foreach ((float from, float to) in OakAlert.Spans(_left, w))
        {
            DrawTextureRectRegion(_part, new Rect2(at.Position.X + (from * k), at.Position.Y, (to - from) * k, _size.Y), new Rect2(from, 0f, to - from, h));
        }
    }
}

/// <summary>
/// ⭐ An alert's countdown (A597): a node on the dressed alert, its divider the clock. Each frame the alert is up it steps
/// <see cref="OakAlert.CountDown"/> by the real time gone — never the village's, so 10× runs it no faster — and when the line is gone it
/// answers the alert with its first button, as the player would. Full again each time the alert is shown, and while the pointer is on it (D1393).
/// </summary>
internal sealed partial class OakCountdown : Node
{
    private readonly Control _panel;
    private readonly OakCentred _divider;
    private readonly System.Func<bool> _paused;
    private readonly System.Func<bool> _on;
    private readonly System.Action? _holdTheFade;
    private ulong _lastMsec;

    internal OakCountdown(Control panel, OakCentred divider, Button answer, System.Func<bool> paused, System.Func<bool> on, System.Action? holdTheFade)
    {
        _holdTheFade = holdTheFade;
        Name = "OakCountdown";
        _panel = panel;
        _divider = divider;
        Answer = answer;
        _paused = paused;
        _on = on;
        PointerAt = () => _panel.GetLocalMousePosition();
        panel.VisibilityChanged += Restart;
    }

    /// <summary>The button the countdown presses at its end: the banner's answer, the window's <i>Go on</i>.</summary>
    internal Button Answer { get; }

    /// <summary>The line full again: the alert shown, or shown again with another moment.</summary>
    internal void Restart()
    {
        _divider.Left = 1f;
        _lastMsec = Time.GetTicksMsec();
    }

    /// <summary>The banner's own fade held ahead of now (the banner's countdown alone; the window has none).</summary>
    internal bool HoldTheFade()
    {
        _holdTheFade?.Invoke();
        return _holdTheFade is not null;
    }

    /// <summary>Whether the pointer is on the alert now, its buttons and its picture with it: anywhere in the panel's own rectangle.</summary>
    internal bool PointerIsOn() => new Rect2(Vector2.Zero, _panel.Size).HasPoint(PointerAt());

    /// <summary>Where the pointer is, from the alert's own corner: the mouse's, but for the probe, which has none to move and hands its own.</summary>
    internal System.Func<Vector2> PointerAt { get; set; }

    /// <summary>One step of <paramref name="seconds"/> of real time, the pointer, the village's pause and the tick as they stand; true when it answered.</summary>
    internal bool Step(double seconds) => Step(seconds, _paused(), _on(), PointerIsOn());

    /// <summary>One step, its pause, tick and pointer given (the probe's); true when the line ran out and the alert was answered.</summary>
    internal bool Step(double seconds, bool paused, bool on, bool pointerOn)
    {
        _divider.Left = OakAlert.CountDown(_divider.Left, seconds, on, paused, pointerOn);
        if (_divider.Left > 0f)
        {
            return false;
        }

        _divider.Left = 1f;
        Answer.EmitSignal(BaseButton.SignalName.Pressed);
        return true;
    }

    public override void _Process(double delta)
    {
        ulong now = Time.GetTicksMsec();
        double seconds = (now - _lastMsec) / 1000.0;
        _lastMsec = now;
        if (!_panel.IsVisibleInTree())
        {
            return;
        }

        // the banner's own fade kept off while the line runs: the line is its clock now (its fourteen seconds, held ahead)
        HoldTheFade();
        Step(seconds); // full while the pointer is on the alert, from full when it leaves (D1393)
    }
}

/// <summary>
/// ⭐ The alert's picture of the place (call 5, A576): the village's own map, drawn once by a second <see cref="VillageMap"/> in a
/// viewport of its own — the title's picture's way (A234), borrowing what the live map has baked — warmed and laid in a painted frame
/// whose wash takes its edges into the paper. A picture, not a window: drawn until its figures are painted, then held.
/// </summary>
internal sealed partial class OakAlertPicture : Control
{
    private readonly StyleBox _frame;
    private readonly ShaderMaterial _finish;
    private SubViewport? _view;
    private VillageMap? _map;
    private VillageMap? _live;
    private SimWorld? _world;
    private Vector2 _place;
    private int _frames;
    private int _waited;
    private int _drawnAtPresent;

    internal OakAlertPicture(StyleBox frame)
    {
        Name = "OakAlertPicture";
        _frame = frame;
        MouseFilter = MouseFilterEnum.Ignore;
        CustomMinimumSize = new Vector2(0f, OakAlert.PictureHeight);
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _finish = new ShaderMaterial { Shader = new Shader { Code = FinishCode } };
        Material = _finish;
        SetProcess(false);

        // The frame over the picture, unwarmed: a child of its own, so the finish is the map's alone.
        var over = new OakPictureFrame(frame);
        AddChild(over);
    }

    /// <summary>
    /// The finish: warmed toward the paper and a little faded, as the mocks' A (<i>"softened, warmed and washed at its edges"</i>, A573) —
    /// the wash itself is the painted frame's.
    /// </summary>
    private const string FinishCode = """
        shader_type canvas_item;
        void fragment() {
            vec4 c = texture(TEXTURE, UV);
            float grey = dot(c.rgb, vec3(0.299, 0.587, 0.114));
            vec3 warm = mix(c.rgb, vec3(grey), 0.18) * vec3(1.04, 1.0, 0.9) + vec3(0.03, 0.025, 0.0);
            COLOR = vec4(warm, c.a) * COLOR;
        }
        """;

    /// <summary>The tile at the picture's middle, for the probe; null before it is taken.</summary>
    internal Vector2? Centre => _map?.Camera.Centre;

    /// <summary>The tile the picture was asked to show — null once it is put away, or before it is asked.</summary>
    internal Vector2? Wants => _live is null ? null : _place;

    /// <summary>Whether the picture has been drawn and is held.</summary>
    internal bool Held => _view is { RenderTargetUpdateMode: SubViewport.UpdateMode.Disabled } && _frames > 0;

    /// <summary>The frame part, for the probe.</summary>
    internal StyleBox Frame => _frame;

    /// <summary>Take the picture of <paramref name="place"/> (a tile) from <paramref name="live"/>'s ground, freeing any before it.</summary>
    internal void Take(VillageMap live, SimWorld world, Vector2 place)
    {
        Drop();
        _live = live;
        _world = world;
        _place = place;
        _frames = 0;
        _waited = 0;
        SetProcess(true);
    }

    /// <summary>Free the picture's map and viewport — the alert is put away, or has no place to show.</summary>
    internal void Drop()
    {
        SetProcess(false);
        _view?.QueueFree();
        _view = null;
        _map = null;
        _live = null;
        QueueRedraw();
    }

    public override void _Process(double delta)
    {
        if (_live is null || _world is null)
        {
            SetProcess(false);
            return;
        }

        if (_view is null)
        {
            // Not in the same breath as a tick the live map has yet to draw (D1313), as the title's picture waits.
            if ((_live.DrewAtTick != _world.Tick && ++_waited < OakAlert.PictureMostWaited) || Size.X < 2f)
            {
                return;
            }

            Make();
            return;
        }

        bool drawn = Engine.GetFramesDrawn() > _drawnAtPresent;
        if (++_frames < OakAlert.PictureMostFrames && !(drawn && _map!.EveryoneIsPainted))
        {
            if (drawn)
            {
                Present();
            }

            return;
        }

        _view.RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled;
        SetProcess(false);
        QueueRedraw();
    }

    private void Make()
    {
        var pixels = (Vector2I)(Size * OakAlert.PictureOversample).Round();
        _view = new SubViewport
        {
            Size = pixels,
            Disable3D = true,
            TransparentBg = false,
            RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled,
        };
        AddChild(_view);

        _map = new VillageMap { Paused = true };
        _view.AddChild(_map);
        _map.Position = Vector2.Zero;
        _map.Size = pixels;
        _map.MouseFilter = MouseFilterEnum.Ignore; // after its _Ready, which asks for the mouse
        _map.ShowIdleMarkers(false);
        _map.ShowFullMarkers(false);
        _map.ShowResidentialLand(false);
        _map.ShowWorkGround(false);
        _map.ShowHarvestLand(false);
        _map.ShowWatercolour(true);
        _map.BorrowTheGroundOf(_live!, _world!);
        _map.LookAt(_place, OakAlert.PicturePixelsPerTile);
        Present();
        QueueRedraw();
    }

    private void Present()
    {
        _drawnAtPresent = Engine.GetFramesDrawn();
        _map!.Present(_world!, 0d, -1, null, MapDetail.Off);
        _view!.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
    }

    public override void _Draw()
    {
        if (_view is not null)
        {
            DrawTextureRect(_view.GetTexture(), new Rect2(Vector2.Zero, Size), false);
        }
    }
}

/// <summary>The picture's painted frame, over the map and outside its finish.</summary>
internal sealed partial class OakPictureFrame : Control
{
    private readonly StyleBox _frame;

    internal OakPictureFrame(StyleBox frame)
    {
        Name = "OakPictureFrame";
        _frame = frame;
        MouseFilter = MouseFilterEnum.Ignore;
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        UseParentMaterial = false;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
    }

    public override void _Draw() => DrawStyleBox(_frame, new Rect2(Vector2.Zero, Size));
}

/// <summary>
/// ⭐ The log's lines (row 12): the same coloured words, on a thin painted rule down the log's left, a bead at each entry's
/// day stamp. A child of the log, drawn behind its words in its own room at the left; it reads where each paragraph
/// stands as <see cref="LogWash"/> does, and only the paragraphs in view — found by halving, never by walking the log.
/// </summary>
internal sealed partial class OakLogRule : Control
{
    private readonly RichTextLabel _log;
    private readonly StyleBox _rule;
    private readonly Texture2D _bead;
    private readonly int _size;

    internal OakLogRule(RichTextLabel log, StyleBox rule, Texture2D bead, int size)
    {
        Name = "OakLogRule";
        _log = log;
        _rule = rule;
        _bead = bead;
        _size = size;
        ShowBehindParent = true;
        MouseFilter = MouseFilterEnum.Ignore;
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        log.Draw += QueueRedraw;
        log.GetVScrollBar().ValueChanged += _ => QueueRedraw();
    }

    public override void _Draw()
    {
        (Rect2 rule, List<float> beads) = Measure();
        if (rule.Size.Y > 0f)
        {
            DrawStyleBox(_rule, rule);
        }

        foreach (float y in beads)
        {
            DrawTextureRect(_bead, new Rect2(OakAlert.RuleX - (OakAlert.BeadSide / 2f), y - (OakAlert.BeadSide / 2f), OakAlert.BeadSide, OakAlert.BeadSide), false);
        }
    }

    /// <summary>
    /// Where the rule runs and each bead stands, in the log's px, for what is in view now — the draw's, and the probe's. A bead at each
    /// entry's first line, its day stamp; the rule from the first in view to the last line.
    /// </summary>
    internal (Rect2 Rule, List<float> Beads) Measure()
    {
        var beads = new List<float>();

        // The last paragraph is the empty one after the last entry's line feed: no entry, no bead.
        int entries = _log.GetParagraphCount() - 1;
        if (entries <= 0)
        {
            return (default, beads);
        }

        float top = _log.GetThemeStylebox("normal").GetMargin(Side.Top);
        float scrolled = (float)_log.GetVScrollBar().Value;
        float line = _log.GetThemeFont("normal_font").GetHeight(_size);

        // The first paragraph in view, by halving (the offsets climb); then on to the last in view.
        int lo = 0, hi = entries - 1;
        while (lo < hi)
        {
            int mid = (lo + hi + 1) / 2;
            if (top + _log.GetParagraphOffset(mid) - scrolled <= 0f)
            {
                lo = mid;
            }
            else
            {
                hi = mid - 1;
            }
        }

        float contentEnd = top + _log.GetContentHeight() - scrolled;
        float ruleTop = Mathf.Max(0f, top + _log.GetParagraphOffset(lo) - scrolled + (line / 2f));
        float ruleFoot = Mathf.Min(Size.Y, contentEnd - (line / 2f));
        for (int p = lo; p < entries; p++)
        {
            float y = top + _log.GetParagraphOffset(p) - scrolled + (line / 2f);
            if (y > Size.Y)
            {
                break;
            }

            if (y >= 0f)
            {
                beads.Add(y);
            }
        }

        Rect2 rule = ruleFoot > ruleTop ? new Rect2(OakAlert.RuleX - (OakAlert.RuleWidth / 2f), ruleTop, OakAlert.RuleWidth, ruleFoot - ruleTop) : default;
        return (rule, beads);
    }
}
