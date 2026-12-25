using Godot;
using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

/// <remarks>
/// ⭐ THE OAK'S ALERTS AND THE LOG'S LINES (<c>alternate-ui.md §2</c> rows 12–13, the build's step 4; Joe's calls 5 and 6, A576; his go,
/// 2026-12-22: <i>"start step 4 in a new session"</i>). In the oak look both alerts — the banner that passes and the panel that waits —
/// wear the broader frame, the seal by the answer, the initial, the picture of the place and the divider, their buttons plaques
/// centred under it; the village log's lines stand on a thin rule with a bead at each day stamp.
/// ⚠️ <b>The same panels, dressed, never rebuilt:</b> the title label keeps its words (drawn unseen, its face drawing them after the
/// initial), the body, the marks, the answer's word and the <i>Tell me no more of this</i> box are the ones <c>ShowAnyMoment</c> sets;
/// the log's markup is unchanged. Nothing here runs in a look without <c>alert_picture</c> or <c>log_rule</c>.
/// </remarks>
public partial class Main
{
    /// <summary>One alert as dressed: its panel, its initial, its picture, the seal it wears now.</summary>
    private sealed class OakAlertDress
    {
        public required PanelContainer Panel { get; init; }

        public required OakInitial Initial { get; init; }

        public required OakTitleFace TitleFace { get; init; }

        public required OakAlertPicture Picture { get; init; }

        public required OakCentred Divider { get; init; }

        /// <summary>The divider as a countdown (A597): it answers the alert with its first button when the line runs out.</summary>
        public required OakCountdown Countdown { get; init; }

        /// <summary>The seal's part, by the tone of the moment it shows (call 6).</summary>
        public string Seal { get; set; } = "seal_tidings";
    }

    /// <summary>The alerts as dressed — empty in the parchment, for the probe.</summary>
    private readonly List<OakAlertDress> _oakAlerts = new();

    /// <summary>The log's rule as dressed — null in the parchment.</summary>
    private OakLogRule? _oakLogRule;

    /// <summary>
    /// The oak's alerts and the log's rule — nothing in a look without <c>alert_picture</c> (the alerts) or <c>log_rule</c> (the log).
    /// Called once, after both alerts are built (<c>BuildThePassingPanel</c>), the log long before.
    /// </summary>
    private void DressTheAlertsAndTheLog()
    {
        if (UiLook.AlertPicture && UiLook.BoardPart("alert") is { } frame && UiLook.BoardPart("picture_frame") is { } pictureFrame
            && UiLook.NamedIcon("initial") is { } gilt && UiLook.NamedIcon("divider") is { } divider
            && new[] { "seal_tidings", "seal_warning", "seal_misfortune" }.All(s => UiLook.NamedIcon(s) is not null))
        {
            Color letter = UiLook.BoardColour("initial_ink", ParchmentLook.RubricInk);
            if (_passingPanel is not null)
            {
                Button answer = _passingGood;
                DressTheAlertPanel(_passingPanel, _passingTitle, frame, pictureFrame, gilt, divider, letter, answer.GetParent<Control>(), new[] { answer });
            }

            if (_momentPanel is not null && _seeTheTree is not null)
            {
                Button go = _momentPanel.FindChildren("*", nameof(Button), true, false).OfType<Button>().First(b => b != _seeTheTree);
                DressTheAlertPanel(_momentPanel, _momentTitle, frame, pictureFrame, gilt, divider, letter, go, new[] { go, _seeTheTree });
            }
        }

        if (UiLook.LogRule && UiLook.BoardPart("log_rule") is { } rule && UiLook.NamedIcon("log_bead") is { } bead)
        {
            // The rule's room at the log's left: the words stand clear of it, as wide as they were less that room.
            StyleBox inside = _villageLog.GetThemeStylebox("normal");
            var roomier = (StyleBox)inside.Duplicate();
            roomier.ContentMarginLeft = inside.GetMargin(Side.Left) + OakAlert.LogRoom;
            _villageLog.AddThemeStyleboxOverride("normal", roomier);
            _oakLogRule = new OakLogRule(_villageLog, rule, bead, LogSize);
            _villageLog.AddChild(_oakLogRule);
            AlignTheFilters();
        }

        LetTheListsSize(); // the log, the queue, the stores and the buildings dragged to a height (A596)
    }

    /// <summary>
    /// The log's filters moved in to the feed's line of beads (A622, Joe: <i>"please move the buttons in a bit so their are aligned with the
    /// log feed line"</i>): a margin round their row, so every line they wrap to starts there.
    /// </summary>
    private void AlignTheFilters()
    {
        HFlowContainer filters = _villageLogPanel.FindChildren("*", nameof(HFlowContainer), true, false).OfType<HFlowContainer>().First();
        Node column = filters.GetParent();
        int at = filters.GetIndex();
        var indent = new MarginContainer { Name = "OakFilterIndent", MouseFilter = MouseFilterEnum.Ignore };
        indent.AddThemeConstantOverride("margin_left", (int)OakAlert.RuleX);
        column.RemoveChild(filters);
        indent.AddChild(filters);
        column.AddChild(indent);
        column.MoveChild(indent, at);
    }

    /// <summary>
    /// One alert dressed: the frame its skin; its title after an initial; the picture first below the head; the divider over the
    /// buttons, which stand centred; the seal drawn on the frame's top.
    /// </summary>
    private void DressTheAlertPanel(
        PanelContainer panel, Label title, StyleBox frame, StyleBox pictureFrame, Texture2D gilt, Texture2D dividerPart, Color letter,
        Control beforeTheDivider, Button[] plaques)
    {
        panel.AddThemeStyleboxOverride("panel", frame);

        // ---- the head: the initial, then the title's face over the unseen title (its words its own) ----
        var column = (VBoxContainer)title.GetParent();
        int at = title.GetIndex();
        var head = new HBoxContainer { Name = "OakAlertHead", MouseFilter = MouseFilterEnum.Ignore };
        head.AddThemeConstantOverride("separation", OakAlert.InitialGap);
        column.RemoveChild(title);
        var initial = new OakInitial(title, gilt, letter);
        head.AddChild(initial);
        head.AddChild(title);
        // the row indented clear of the corner's vine (A596): a margin round it, so the initial stays the row's first
        var indent = new MarginContainer { Name = "OakAlertIndent", MouseFilter = MouseFilterEnum.Ignore };
        indent.AddThemeConstantOverride("margin_left", (int)OakAlert.HeadIndent);
        indent.AddChild(head);
        column.AddChild(indent);
        column.MoveChild(indent, at);
        title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        title.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        title.SelfModulate = Colors.Transparent;
        var face = new OakTitleFace(title, initial);
        title.AddChild(face);

        // ---- the head is its grip (pass 6, A590, Joe: "the player should be able to drag those alerts"): the windows' own drag, so it
        // moves in screen space and keeps its head on screen; left where it is dropped for the session, as a card is ----
        head.MouseFilter = MouseFilterEnum.Stop;
        head.MouseDefaultCursorShape = CursorShape.Move;
        head.TooltipText = "Drag to move";
        MakeDraggable(head, panel);

        // ---- below the head (D1262's scroll holds the rest): the picture first, the divider over the buttons ----
        var below = (VBoxContainer)beforeTheDivider.GetParent();
        var picture = new OakAlertPicture(pictureFrame) { Visible = false };
        below.AddChild(picture);
        below.MoveChild(picture, 0);
        var divider = new OakCentred("OakDivider", dividerPart, OakAlert.DividerSize);
        below.AddChild(divider);
        below.MoveChild(divider, beforeTheDivider.GetIndex());

        if (beforeTheDivider is HBoxContainer row)
        {
            row.Alignment = BoxContainer.AlignmentMode.Center;
        }

        foreach (Button plaque in plaques)
        {
            if (plaque.GetParent() == below)
            {
                plaque.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
            }

            plaque.CustomMinimumSize = new Vector2(OakAlert.PlaqueWidth, plaque.CustomMinimumSize.Y);
        }

        var dress = new OakAlertDress
        {
            Panel = panel, Initial = initial, TitleFace = face, Picture = picture, Divider = divider,
            Countdown = CountdownFor(panel, divider, plaques[0]), // the line a countdown, its end the first answer (A597)
        };

        // ---- the seal on the frame's top, at its middle, half over it (the panel's own draw, after its skin) ----
        panel.Draw += () =>
        {
            if (UiLook.NamedIcon(dress.Seal) is not { } seal)
            {
                return;
            }

            Vector2 size = seal.GetSize() * OakAlert.SealScale;
            panel.DrawTextureRect(seal, new Rect2((panel.Size.X - size.X) / 2f, OakAlert.SealDrop - (size.Y / 2f), size), false);
        };

        // Put away, its picture's map and viewport go with it.
        panel.VisibilityChanged += () =>
        {
            if (!panel.Visible)
            {
                picture.Drop();
            }
        };

        _oakAlerts.Add(dress);
    }

    /// <summary>
    /// An alert shown in the oak: the seal by its moment's tone, the picture of its place. Called by <c>ShowAnyMoment</c> as each moment
    /// is put on its panel; nothing in the parchment.
    /// </summary>
    private void DressTheAlert(PanelContainer? panel, Moment moment)
    {
        if (_oakAlerts.Find(d => d.Panel == panel) is not { } dress)
        {
            return;
        }

        dress.Seal = OakAlert.SealOf(moment.Tone);
        dress.Panel.QueueRedraw();
        dress.Countdown.Restart(); // a new moment, the line full (A597)

        Vector2 place = PlaceOfTheAlert();
        dress.Picture.Visible = true;
        dress.Picture.Take(_map, _loop.World, place);
    }

    /// <summary>Where an alert's picture looks: the town hall, or the founding site before the hall stands (<see cref="OakAlert.PlaceOf"/>).</summary>
    private Vector2 PlaceOfTheAlert() => OakAlert.PlaceOf(_loop.World.TownHall?.Position, _loop.World.Map.FoundingSite);

    /// <summary>
    /// ⭐ The <c>oak look:</c> line's step 4 (rows 12–13): the alert's and the log's parts are the oak's and the parchment has none, so
    /// its alerts and log are today's; the parchment's inks read on the alert's paper where its words stand, the initial's rubric on
    /// its gilt; the seals by the answer, verdigris, ochre and red, each its own; the title split at its first letter. Then as built:
    /// in the parchment nothing dressed; worn in the oak (<c>KITH_LOOK=oak</c>), both alerts framed, each title after its initial
    /// (its words its own, drawn by its face), the picture first under the head and the divider over the plaques, centred; a moment
    /// of each tone wearing its seal, its initial and the picture of the town hall, or the founding site before it stands; and the log's rule in its room, a bead at
    /// each entry in view.
    /// </summary>
    private string TheOakAlertStands(Theme parchment, Theme oak, List<string> faults)
    {
        string t = UiLook.Type;
        static string FileOf(Resource? r) => (r is PaintedPatch p ? p.Texture : r as Texture2D)?.ResourcePath.GetFile() ?? "nothing";

        // ---- the parts: the oak's; none in the parchment ----
        foreach (string constant in new[] { "alert_picture", "log_rule" })
        {
            if (parchment.HasConstant(constant, t) || oak.GetConstant(constant, t) != 1)
            {
                faults.Add($"{constant} is not 1 in the oak alone");
            }
        }

        foreach (string role in new[] { "alert", "picture_frame", "log_rule" })
        {
            string o = oak.HasStylebox(role, t) ? FileOf(oak.GetStylebox(role, t)) : "nothing";
            if (parchment.HasStylebox(role, t) || o != role + ".png")
            {
                faults.Add($"{role} is {o} in the oak, or the parchment has one");
            }
        }

        foreach (string icon in new[] { "seal_tidings", "seal_warning", "seal_misfortune", "initial", "divider", "log_bead" })
        {
            string o = oak.HasIcon(icon, t) ? FileOf(oak.GetIcon(icon, t)) : "nothing";
            if (parchment.HasIcon(icon, t) || o != icon + ".png")
            {
                faults.Add($"{icon} is {o} in the oak, or the parchment has one");
            }
        }

        // ---- the words on the alert's paper where they stand, the rubric on the initial's gilt (Non-Negotiable §1.1) ----
        double paperWorst = double.MaxValue;
        if (oak.GetStylebox("alert", t) is PaintedPatch alertPatch && OakPixels(alertPatch.Texture) is { } alert)
        {
            int w = alert.GetWidth(), h = alert.GetHeight();
            float s = 1f / alertPatch.Scale;
            int l = (int)(alertPatch.ContentMarginLeft * s), top = (int)(alertPatch.ContentMarginTop * s);
            int r = w - 1 - (int)(alertPatch.ContentMarginRight * s), b = h - 1 - (int)(alertPatch.ContentMarginBottom * s);
            // ⚠️ At the foot the leaves fill the corners, and no word stands there: the plaques are centred between them (the worn part
            // below holds the widest foot row to that) — so the foot is read from the corners' inner edge, not the room's.
            int inL = (int)OakAlert.FrameCorners.X, inR = w - 1 - (int)OakAlert.FrameCorners.Z;
            foreach ((int x, int y) in new[] { (l, top), (w / 2, top), (r, top), (l, h / 2), (r, h / 2), (inL, b), (w / 2, b), (inR, b), (w / 3, h / 3), (2 * w / 3, 2 * h / 3) })
            {
                Color paper = alert.GetPixel(Mathf.Clamp(x, 0, w - 1), Mathf.Clamp(y, 0, h - 1)) with { A = 1f };
                foreach ((string _, Color colour) in ParchmentLook.Words)
                {
                    paperWorst = System.Math.Min(paperWorst, OakRatio(colour, paper));
                }
            }

            // the head row (the initial and the title) under the leaves in the top corners, not among them: ink in the corners
            // where the row stands, an initial's height from the room's top, is the leaves' (a room of 30 put it on 13 % of them)
            int inked = 0, read = 0, headFoot = Mathf.Min((int)OakAlert.FrameCorners.Y, top + (int)(OakAlert.InitialSide * s));
            for (int y = top; y < headFoot; y++)
            {
                for (int x = l; x <= r; x++)
                {
                    if (x >= inL && x <= inR)
                    {
                        continue;
                    }

                    read++;
                    inked += alert.GetPixel(x, y).Luminance < 0.667f ? 1 : 0;
                }
            }

            if (inked > read / 100)
            {
                faults.Add($"the title's row stands among the leaves: {inked} of {read} pixels inked where it starts");
            }

            // ⭐ the initial's own square, indented (A596): no leaf under it — the row's read above stops at the corners' 140 master px,
            // and the vine's spiral, at 135–157, stood under B's square unseen by it
            int x0 = l + (int)(OakAlert.HeadIndent * s), side = (int)(OakAlert.InitialSide * s), underLetter = 0;
            for (int y = top; y < Mathf.Min(h, top + side); y++)
            {
                for (int x = x0; x < Mathf.Min(w, x0 + side); x++)
                {
                    underLetter += alert.GetPixel(x, y).Luminance < 0.667f ? 1 : 0;
                }
            }

            if (underLetter > 0)
            {
                faults.Add($"the initial stands on the corner's flourish: {underLetter} inked pixels under its square (indent {OakAlert.HeadIndent})");
            }
        }
        else
        {
            faults.Add("no painted alert to read");
        }

        double giltWorst = double.MaxValue;
        Color letterInk = oak.HasColor("initial_ink", t) ? oak.GetColor("initial_ink", t) : Colors.Transparent;
        if (oak.HasIcon("initial", t) && OakPixels(oak.GetIcon("initial", t)) is { } gilt)
        {
            // the letter's ground: where the letter stands, its middle, clear of the lapis vines in two corners (they reach 36 master px in)
            for (int y = 38; y <= 90; y += 4)
            {
                for (int x = 38; x <= 90; x += 4)
                {
                    giltWorst = System.Math.Min(giltWorst, OakRatio(letterInk, gilt.GetPixel(x, y) with { A = 1f }));
                }
            }
        }

        if (paperWorst < 4.5 || giltWorst < 4.5)
        {
            faults.Add($"on the alert's paper the inks read {paperWorst:F2}:1, the initial's letter {giltWorst:F2}:1 on its gilt");
        }

        // ---- the seals by the answer (call 6): verdigris, ochre, red — each its own; red for a misfortune alone ----
        string Hue(MomentTone tone)
        {
            string part = OakAlert.SealOf(tone);
            if (!oak.HasIcon(part, t) || OakPixels(oak.GetIcon(part, t)) is not { } wax)
            {
                return "none";
            }

            Color c = wax.GetPixel(70, 88); // the wax, inside the pressed ring and off its sprig
            return c.G > c.R ? "verdigris" : c.R > 1.6f * c.G ? "red" : c.G > 0.45f * c.R ? "ochre" : "brown";
        }

        string hues = $"{Hue(MomentTone.Tidings)}, {Hue(MomentTone.Warning)}, {Hue(MomentTone.Misfortune)}";
        if (hues != "verdigris, ochre, red")
        {
            faults.Add($"the seals for tidings, a warning and a misfortune are {hues}, not verdigris, ochre and red");
        }

        if (OakAlert.SplitTheTitle("A boat from Ashford") != ("A", "boat from Ashford") || OakAlert.SplitTheTitle("Fire") != ("F", "ire")
            || OakAlert.SplitTheTitle(string.Empty) != (string.Empty, string.Empty))
        {
            faults.Add("a title is not split at its first letter");
        }

        string inks = $"on the alert's paper the inks {paperWorst:F2}:1, the initial's rubric {giltWorst:F2}:1 on its gilt; the seals {hues}";

        // ---- as built: nothing dressed in the parchment ----
        bool Dressed(PanelContainer? panel, Label title) => panel is not null
            && (panel.HasThemeStyleboxOverride("panel") || title.GetParent()?.Name == "OakAlertHead" || title.SelfModulate.A < 1f
                || panel.FindChildren("Oak*", nameof(Control), true, false).Count != 0);

        StyleBox logInside = _villageLog.GetThemeStylebox("normal");
        float parchmentLog = parchment.HasStylebox("normal", "RichTextLabel") ? parchment.GetStylebox("normal", "RichTextLabel").GetMargin(Side.Left) : 0f;
        if (!UiLook.IsOak)
        {
            if (_oakAlerts.Count != 0 || Dressed(_passingPanel, _passingTitle) || Dressed(_momentPanel, _momentTitle) || _oakLogRule is not null
                || _villageLog.GetChildren().OfType<OakLogRule>().Any() || !Mathf.IsEqualApprox(logInside.GetMargin(Side.Left), parchmentLog))
            {
                faults.Add($"in the parchment an alert or the log is dressed ({_oakAlerts.Count} alerts, the log's room {logInside.GetMargin(Side.Left):F0})");
            }

            return $"{inks}; no alert or log dressed in the parchment";
        }

        // ---- worn in the oak: both alerts framed, each title after its initial, the picture first, the divider over the plaques ----
        if (_oakAlerts.Count != 2)
        {
            faults.Add($"{_oakAlerts.Count} alerts dressed, not 2");
        }

        foreach (OakAlertDress dress in _oakAlerts)
        {
            Label title = dress.Panel == _passingPanel ? _passingTitle : _momentTitle;
            var below = dress.Picture.GetParent<Control>();
            int dividerAt = dress.Divider.GetIndex();
            Control? next = dividerAt + 1 < below.GetChildCount() ? below.GetChild<Control>(dividerAt + 1) : null;
            bool plaquesCentred = next is HBoxContainer row ? row.Alignment == BoxContainer.AlignmentMode.Center
                : next is Button go && go.SizeFlagsHorizontal == SizeFlags.ShrinkCenter;
            if (FileOf(dress.Panel.GetThemeStylebox("panel")) != "alert.png" || title.GetParent() != dress.Initial.GetParent()
                || dress.Initial.GetIndex() != 0 || title.SelfModulate.A != 0f || dress.TitleFace.GetParent() != title
                || dress.Picture.GetIndex() != 0 || below.GetParent() is not ScrollContainer || next is null || !plaquesCentred
                || dress.Panel.GetCombinedMinimumSize().X > JoesWidth - (2f * Edge))
            {
                faults.Add($"an alert is dressed wrong: its skin {FileOf(dress.Panel.GetThemeStylebox("panel"))}, its picture at {dress.Picture.GetIndex()}, its divider over {next?.GetType().Name ?? "nothing"} (centred {plaquesCentred}), {dress.Panel.GetCombinedMinimumSize().X:F0} wide");
            }
        }

        // ---- the widest foot, a warning's (Heeded and its tick box), between the leaves in the corners ----
        float footRoom = 0f, footWide = 0f;
        if (_passingPanel is not null && _passingGood.GetParent() is HBoxContainer foot)
        {
            bool silence = _passingSilence.Visible;
            _passingSilence.Visible = true;
            footWide = foot.GetCombinedMinimumSize().X;
            footRoom = _passingPanel.GetCombinedMinimumSize().X - ((OakAlert.FrameCorners.X + OakAlert.FrameCorners.Z) * OakAlert.FrameScale);
            _passingSilence.Visible = silence;
            if (footWide > footRoom)
            {
                faults.Add($"a warning's foot is {footWide:F0} wide and runs over the leaves: {footRoom:F0} between them");
            }
        }

        // ---- a moment of each tone: its seal, its initial and the rest of its title, the picture of the hall, or the founding site ----
        var shown = new List<string>();
        OakAlertDress? passing = _oakAlerts.Find(d => d.Panel == _passingPanel);

        // the place, against places typed by hand: a hall standing at (10.5, 7.5) in the sim's points is drawn on view tile (10, 7); none
        // standing, the founding site's own tile
        SimWorld world = _loop.World;
        Vector2 hallAt = OakAlert.PlaceOf(new Point(Fixed.FromRatio(21, 2), Fixed.FromRatio(15, 2)), new GridPos(3, 4));
        Vector2 noHall = OakAlert.PlaceOf(null, new GridPos(3, 4));
        if (hallAt != new Vector2(10, 7) || noHall != new Vector2(3, 4))
        {
            faults.Add($"the picture's place reads {hallAt} for a hall at (10.5, 7.5) and {noHall} with none, not (10, 7) and (3, 4)");
        }

        // and wired: this world's hall, or its founding site (the founding probe world has no hall)
        Vector2 heart = world.TownHall is TownHall standing ? VillageMap.TileOf(standing.Position) : new Vector2(world.Map.FoundingSite.X, world.Map.FoundingSite.Y);
        string wasTitle = _passingTitle.Text;
        foreach ((MomentTone tone, string title) in new[] { (MomentTone.Tidings, "A boat from Ashford"), (MomentTone.Warning, "A dry year coming"), (MomentTone.Misfortune, "Fire") })
        {
            if (passing is null)
            {
                break;
            }

            _passingTitle.Text = title;
            DressTheAlert(_passingPanel, new Moment { Title = title, Body = "posed by the probe", WaitsToBeDismissed = false, Tone = tone });
            (string letter, string after) = OakAlert.SplitTheTitle(title);
            bool pictured = passing.Picture.Visible && passing.Picture.Wants == heart;
            if (passing.Seal != OakAlert.SealOf(tone) || passing.Initial.Letter != letter || passing.TitleFace.Shows != after || !pictured)
            {
                faults.Add($"{tone}: the seal {passing.Seal}, the initial {passing.Initial.Letter} and \"{passing.TitleFace.Shows}\", the picture {(passing.Picture.Visible ? passing.Picture.Wants?.ToString() ?? "of nowhere" : "hidden")} (the place {heart})");
            }

            shown.Add($"{tone} {passing.Seal}");
            passing.Picture.Drop();
        }

        _passingTitle.Text = wasTitle;
        shown.Add(world.TownHall is null ? "no hall standing, so the founding site" : "the hall");

        // ---- the log's rule in its room at the left, a bead at each entry in view ----
        string log = "no log rule";
        if (_oakLogRule is null || !Mathf.IsEqualApprox(logInside.GetMargin(Side.Left), parchmentLog + OakAlert.LogRoom)
            || OakAlert.RuleX + (Mathf.Max(OakAlert.RuleWidth, OakAlert.BeadSide) / 2f) > OakAlert.LogRoom || OakAlert.RuleX - (OakAlert.BeadSide / 2f) < 0f)
        {
            faults.Add($"the log's rule is {(_oakLogRule is null ? "missing" : "there")}, its room {logInside.GetMargin(Side.Left) - parchmentLog:F0} more than the parchment's, the rule and beads {OakAlert.RuleX - (OakAlert.BeadSide / 2f):F0} to {OakAlert.RuleX + (Mathf.Max(OakAlert.RuleWidth, OakAlert.BeadSide) / 2f):F0} in it");
        }
        else
        {
            (Rect2 rule, List<float> beads) = _oakLogRule.Measure();
            float line = _villageLog.GetThemeFont("normal_font").GetHeight(LogSize);
            bool apart = beads.Zip(beads.Skip(1)).All(p => p.Second - p.First >= line - 0.5f);
            bool any = _villageLog.GetParagraphCount() <= 1 || _villageLog.Size.Y < line || beads.Count > 0;
            if (!apart || !any || (beads.Count > 0 && (rule.Size.Y <= 0f || rule.Position.Y > beads[0] + 0.5f)))
            {
                faults.Add($"the log's beads {string.Join(", ", beads.Select(b => b.ToString("F0")))} are not one an entry, a line apart, on the rule {rule}");
            }

            log = $"the log's rule in its {OakAlert.LogRoom:F0} px, {beads.Count} beads in view";
        }

        return $"{inks}; worn: both alerts framed, the title after its initial, the picture first and the divider over centred plaques, a warning's foot {footWide:F0} of the {footRoom:F0} between the leaves; {string.Join(", ", shown)}, each pictured at {heart}; a hall at (10.5, 7.5) pictured on (10, 7), none on the founding site; {log}";
    }
}
