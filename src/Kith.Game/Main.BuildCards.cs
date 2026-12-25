using Kith.Sim.Core;
using Kith.Sim.World;
using Godot;

namespace Kith.Game;

/// <remarks>
/// ⭐ THE BUILD CARDS (<c>specs/build-cards.md</c>, D971; Joe's version A, <i>"A, docked beside"</i>). Each building in a
/// category's flyout is a card — its name over its painting (<c>textures/ui/cards/&lt;name&gt;.png</c>, A341) — and a text-only
/// info card stands beside the flyout, its foot on the bar: shown while the pointer is on a card, kept while that building is
/// in hand. Held, each hard rule asks the sim whether the spot under the cursor breaks it, and a broken one turns rubric red
/// with the sim's own refusal. ⛔ The card is the strip's own <see cref="Button"/>, laid out as a card: everything that lights,
/// tints, stars, hides or marks a building's button goes on working unchanged.
/// </remarks>
public partial class Main
{
    /// <summary>The info card's width, logical px (A: 236).</summary>
    internal const float InfoCardWidth = 236f;

    /// <summary>The info card floater, docked beside the open flyout.</summary>
    private PanelContainer _infoCard = null!;

    private VBoxContainer _infoBody = null!;

    /// <summary>The building whose card the pointer is on, or null.</summary>
    private BuildingKind? _cardHovered;

    /// <summary>
    /// What the info card was last filled with — the kind, whether it is held, the sim's tick and what broke — so it is
    /// rebuilt only when one of those moves (CLAUDE.md: nothing rebuilt per frame that can be kept).
    /// </summary>
    private (BuildingKind Kind, bool Held, ulong Tick, string Broken)? _infoShows;

    /// <summary>What the info card says now, as one string — it is filled again only when this changes (D1094).</summary>
    private string? _infoSays;

    /// <summary>What the held check last asked — the kind, the point, the facing, the tick — and what it found.</summary>
    private (BuildingKind Kind, Point Where, Angle Facing, ulong Tick)? _heldAsked;

    private Dictionary<CardRule, string> _heldBroken = new();

    /// <summary>A building's card on the bar: the strip's button, dressed as a card.</summary>
    private BuildCardButton CardButton(string label, BuildingKind kind, bool known, System.Action act)
    {
        BuildingsCatalog catalogue = _loop.World.BuildingsCatalog;
        string name = catalogue.NameOf(kind);
        var card = new BuildCardButton(label, BuildCardButton.PaintingOf(name, out bool painted), painted, kind);
        if (!painted && UiIcons.Find("buildings", name) is null)
        {
            // Neither a painting nor an icon — a modder's building: its code glyph on the wash, so it is never blank.
            card.Face.Glyph = new BuildingGlyph(kind, known);
        }

        card.Pressed += act;
        card.MouseEntered += () => _cardHovered = kind;
        card.MouseExited += () =>
        {
            if (_cardHovered == kind)
            {
                _cardHovered = null;
            }
        };
        return card;
    }

    /// <summary>The info card's floater — built once, filled when what it shows changes.</summary>
    private void BuildTheInfoCard()
    {
        VBoxContainer body = Floating(Edge, Edge, 0f, 0f, Corner.TopLeft);
        _infoCard = _panels[^1];
        _infoCard.AddThemeStyleboxOverride("panel", UiLook.PanelWithNoHead());
        _infoCard.MouseFilter = MouseFilterEnum.Ignore;
        _infoCard.Visible = false;
        _infoBody = body;
        _infoBody.CustomMinimumSize = new Vector2(InfoCardWidth - InfoSkinWidth(), 0f);
        _infoBody.AddThemeConstantOverride("separation", 3);
        _infoBody.MouseFilter = MouseFilterEnum.Ignore;
    }

    /// <summary>The panel skin's left and right margins — the card's inside is its width less these.</summary>
    private float InfoSkinWidth()
    {
        StyleBox skin = _infoCard.GetThemeStylebox("panel");
        return skin.GetMargin(Side.Left) + skin.GetMargin(Side.Right);
    }

    /// <summary>Which building the info card shows now: the card under the pointer, else the building in hand.</summary>
    private (BuildingKind Kind, bool Held)? WhatTheInfoCardShows()
    {
        if (_flyoutOpen && _tab == BuildTab.Build && _cardHovered is BuildingKind hovered && CardFor(hovered) is { } card
            && card.IsVisibleInTree())
        {
            return (hovered, _map.Tool == VillageMap.MapTool.Building && _map.PendingBuilding == hovered);
        }

        return _map.Tool == VillageMap.MapTool.Building && _map.PendingBuilding is BuildingKind held ? (held, true) : null;
    }

    /// <summary>
    /// Lay the flyout's wrapping row out now, at its width. A flow container's minimum height is the one its last sort found —
    /// at the last flyout's width — so a flyout placed before the next layout pass stood at the wrong height for a frame and
    /// jumped (D973), and a headless probe asking in the same frame read it 24 px tall (D971).
    /// </summary>
    private void LayOutTheFlyoutRow()
    {
        _stripRow.Size = new Vector2(_stripRow.CustomMinimumSize.X, 0f);
        _stripRow.Notification((int)Container.NotificationSortChildren);
        _stripRow.UpdateMinimumSize();
    }

    /// <summary>The cards the open flyout shows now — for the overlap probe.</summary>
    private IEnumerable<BuildCardButton> CardsShownInTheFlyout()
    {
        foreach (Node child in _stripRow.GetChildren())
        {
            if (child is BuildCardButton { Visible: true } card)
            {
                yield return card;
            }
        }
    }

    /// <summary>The card on the bar for this building — the strip's, or a <i>Build homes as</i> choice.</summary>
    private BuildCardButton? CardFor(BuildingKind kind)
    {
        foreach ((BuildTab _, BuildCategory _, Button button, BuildingKind? of, ToolMark? _) in _strip)
        {
            if (of == kind && button is BuildCardButton card)
            {
                return card;
            }
        }

        foreach ((BuildingKind of, Button button) in _homesAs)
        {
            if (of == kind && button is BuildCardButton card)
            {
                return card;
            }
        }

        return null;
    }

    /// <summary>
    /// Every frame with the bar: show, fill and dock the info card. Filled only when what it shows changes — the kind, held
    /// or not, a tick passing (a gift spent), or what the held check found; the held check asks only when the spot does.
    /// </summary>
    private void PlaceTheInfoCard()
    {
        if (_infoCard is null)
        {
            return;
        }

        (BuildingKind Kind, bool Held)? shows = _furnitureShown ? WhatTheInfoCardShows() : null;
        _infoCard.Visible = shows is not null;
        if (shows is not (BuildingKind kind, bool held))
        {
            _infoShows = null;
            _infoSays = null;
            return;
        }

        SimWorld world = _loop.World;
        string broken = held ? AskTheHeldRules(kind) : string.Empty;
        if (_infoShows != (kind, held, world.Tick, broken))
        {
            // ⭐ ASKED EACH TICK, FILLED ONLY WHEN IT SAYS SOMETHING ELSE (D1094). Every tick rebuilt the card from new labels, and
            // a new card's first frame stood short (below) — at 10× that was nearly every frame, so the words jumped and the
            // last line hung under the parchment (Joe: "the menu panel copy still jumps around"). A tick still asks (a gift spent
            // changes the cost); only a change of words refills.
            _infoShows = (kind, held, world.Tick, broken);
            BuildCard card = world.BuildCardOf(kind);
            string says = WhatTheCardSays(card, held ? _heldBroken : null);
            if (says != _infoSays)
            {
                _infoSays = says;
                FillTheInfoCard(card, held ? _heldBroken : new Dictionary<CardRule, string>());
            }
        }

        Rect2 at = InfoCardRect(Size.X, Size.Y);
        _infoCard.OffsetLeft = at.Position.X;
        _infoCard.OffsetRight = at.Position.X;
        _infoCard.OffsetTop = at.Position.Y;
        _infoCard.OffsetBottom = at.Position.Y;
    }

    /// <summary>
    /// The held building's hard rules against the spot under the cursor — asked again only when the kind, the point, the
    /// facing or the tick moves. Returns a key of what broke, for the card's fill to compare.
    /// </summary>
    private string AskTheHeldRules(BuildingKind kind)
    {
        SimWorld world = _loop.World;
        if (!_map.GhostOnTheMap)
        {
            _heldAsked = null;
            _heldBroken = new Dictionary<CardRule, string>();
            return string.Empty;
        }

        (BuildingKind, Point, Angle, ulong) asking = (kind, _map.GhostPoint, _map.GhostFacing, world.Tick);
        if (_heldAsked != asking)
        {
            _heldAsked = asking;
            _heldBroken = new Dictionary<CardRule, string>();
            foreach (BuildCardRule rule in world.BuildCardOf(kind).Rules)
            {
                if (rule.Hard && world.WhyThisRuleRefuses(kind, rule.Rule, _map.GhostPoint, _map.GhostFacing) is string why)
                {
                    _heldBroken[rule.Rule] = why;
                }
            }
        }

        return string.Join("|", _heldBroken.Values);
    }

    /// <summary>Fill the card: the name and its icon, the cost, the rules (a broken one red, with why), the sentence.</summary>
    private void FillTheInfoCard(BuildCard card, Dictionary<CardRule, string> broken)
    {
        foreach (Node child in _infoBody.GetChildren())
        {
            _infoBody.RemoveChild(child);
            child.QueueFree();
        }

        float inside = InfoCardWidth - InfoSkinWidth();
        SimWorld world = _loop.World;

        // The name and its icon, in the header face.
        var head = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        head.AddThemeConstantOverride("separation", 6);
        TextureRect icon = UiIcons.Slot();
        UiIcons.Show(icon, "buildings", card.Name);
        head.AddChild(icon);
        Label name = Line(Titled(card.Name), inside - 26f);
        UiLook.Header(name);
        head.AddChild(name);
        _infoBody.AddChild(head);

        // The cost: each good's icon and amount, per tile for a bridge; free when nothing, or while a gift covers it.
        var cost = new HFlowContainer { MouseFilter = MouseFilterEnum.Ignore };
        cost.AddThemeConstantOverride("h_separation", 8);
        if (card.Gift)
        {
            Label gift = Line("Free — the village has gathered the timber and stone", inside);
            UiLook.Tint(gift, UiLook.Owed);
            cost.AddChild(gift);
        }
        else if (card.Cost.Count == 0)
        {
            cost.AddChild(Line("Free", inside));
        }
        else
        {
            foreach (MaterialCost material in card.Cost)
            {
                var pair = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
                pair.AddThemeConstantOverride("separation", 3);
                TextureRect good = UiIcons.Slot(16f);
                UiIcons.Show(good, "goods", world.GoodsCatalog.NameOf(material.Goods));
                pair.AddChild(good);
                Label amount = Line($"{material.Amount} {world.GoodsCatalog.NameOf(material.Goods)}", 0f);
                pair.AddChild(amount);
                cost.AddChild(pair);
            }

            if (card.CostEach is string each)
            {
                cost.AddChild(Line(each, 0f));
            }
        }

        _infoBody.AddChild(cost);

        // ⭐ LAID OUT NOW, AT ITS WIDTH (D1094). A flow container's minimum height is the one its last sort found, and a new one
        // has never been sorted: the cost row stood 0 tall until the frame's end, so the card was placed a row too short and
        // its last line hung below the parchment for that frame (screenshot 5, the well's "round it."). The flyout's row, D973.
        cost.Size = new Vector2(inside, 0f);
        cost.Notification((int)Container.NotificationSortChildren);
        cost.UpdateMinimumSize();

        // The rules: ◆ hard, ○ soft; a broken one ✕ in rubric, with the sim's own refusal under it.
        if (card.Rules.Count > 0)
        {
            _infoBody.AddChild(new HSeparator { MouseFilter = MouseFilterEnum.Ignore });
            foreach (BuildCardRule rule in card.Rules)
            {
                bool breaks = broken.TryGetValue(rule.Rule, out string? why);
                Label line = Line($"{(breaks ? "✕" : rule.Hard ? "◆" : "○")} {rule.Text}", inside);
                line.SetMeta(RuleMeta, rule.Rule.ToString());
                _infoBody.AddChild(line);
                if (breaks)
                {
                    UiLook.Tint(line, UiLook.Refused);
                    Label reason = Line(why!, inside);
                    reason.SetMeta(RefusalMeta, rule.Rule.ToString());
                    UiLook.Tint(reason, UiLook.Refused);
                    _infoBody.AddChild(reason);
                }
            }
        }

        // The sentence, written by hand (the row's description).
        if (card.Description.Length > 0)
        {
            _infoBody.AddChild(new HSeparator { MouseFilter = MouseFilterEnum.Ignore });
            _infoBody.AddChild(Line(card.Description, inside));
        }

        _infoCard.ResetSize();

        static Label Line(string text, float width)
        {
            var label = new Label
            {
                Text = text,
                MouseFilter = MouseFilterEnum.Ignore,
                AutowrapMode = width > 0f ? TextServer.AutowrapMode.WordSmart : TextServer.AutowrapMode.Off,
                CustomMinimumSize = new Vector2(width, 0f),
                SizeFlagsHorizontal = SizeFlags.ExpandFill,
            };

            // ⚠️ A wrapped label measures its height from its own width; given it now, the card's size is true before the
            // next layout pass (the probe asks in the same frame).
            label.Size = new Vector2(width, 0f);
            return label;
        }
    }

    /// <summary>Everything the info card shows, as one string — the name, the cost, the rules and what broke, the sentence.</summary>
    private static string WhatTheCardSays(BuildCard card, Dictionary<CardRule, string>? broken) =>
        string.Join('\u001f', card.Name, card.Gift, card.CostEach ?? string.Empty,
            string.Join(',', card.Cost.Select(c => $"{(int)c.Goods}:{c.Amount}")),
            string.Join(',', card.Rules.Select(r => $"{r.Rule}:{r.Hard}:{r.Text}")),
            broken is null ? string.Empty : string.Join(',', broken.OrderBy(b => b.Key).Select(b => $"{b.Key}:{b.Value}")),
            card.Description);

    private const string RuleMeta = "kith_card_rule";
    private const string RefusalMeta = "kith_card_refusal";

    /// <summary>
    /// The info card as drawn on a window this size: beside the open flyout with its foot on the bar's top — right of it, or
    /// left where the right would leave the window; with no flyout (a building in hand), over its category's button.
    /// </summary>
    private Rect2 InfoCardRect(float width, float height)
    {
        Rect2 bar = ToolBarRect(width, height);
        Vector2 drawn = _infoCard.GetCombinedMinimumSize() * _uiScale;
        float left = Edge;
        float right = width - Edge;
        float gap = 4f;
        float x;
        if (_flyoutOpen)
        {
            Rect2 fly = FlyoutRect(width, height, TheFlyoutsButton());
            x = fly.End.X + gap + drawn.X <= right ? fly.End.X + gap : fly.Position.X - gap - drawn.X;
        }
        else
        {
            BuildingKind? held = _map.PendingBuilding;
            Button? over = held is BuildingKind kind
                ? _categoryButtons.Find(c => c.Category == CategoryOf(kind, System.Enum.IsDefined(kind))).Button
                : null;
            float centre = over is null ? width / 2f : bar.Position.X + (over.GetGlobalRect().GetCenter().X - _toolBarPanel.GetGlobalRect().Position.X);
            x = centre - (drawn.X / 2f);
        }

        x = Mathf.Clamp(x, left, Mathf.Max(left, right - drawn.X));
        return new Rect2(x, bar.Position.Y - drawn.Y, drawn);
    }

    // ---------------------------------------------------------------
    //  The probe
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐ <c>build cards:</c> (<c>build-cards.md §5</c>). Every building on the bar is a card 72 × 108 with its painting — or the
    /// wash with its icon — and every painting is 264 × 336, imported with mipmaps; every name fits its card. Posed: the
    /// info card shows on a card's hover, keeps while held, hides with neither; it is 236 wide, on the bar's top, beside the
    /// flyout, inside the window; and a fishing hut held over dry ground turns its rule red in the sim's own words.
    /// </summary>
    private string TheBuildCardsAreWired()
    {
        SimWorld world = _loop.World;
        var faults = new List<string>();
        int painted = 0;
        int washed = 0;
        int smallest = BuildCardButton.NameLargest;
        var cards = new List<BuildCardButton>();
        foreach ((BuildTab _, BuildCategory _, Button button, BuildingKind? kind, ToolMark? _) in _strip)
        {
            if (kind is not null)
            {
                if (button is BuildCardButton card)
                {
                    cards.Add(card);
                }
                else
                {
                    faults.Add($"{button.Text} is not a card");
                }
            }
        }

        foreach ((BuildingKind _, Button button) in _homesAs)
        {
            if (button is BuildCardButton card)
            {
                cards.Add(card);
            }
            else
            {
                faults.Add($"{button.Text} (build homes as) is not a card");
            }
        }

        foreach (BuildCardButton card in cards)
        {
            // ⚠️ The spec's numbers, typed here — not the class's constants, which a check would only agree with (D419; a
            // card made 74 wide passed the first draft of this line).
            Vector2 size = card.GetCombinedMinimumSize();
            if (!Mathf.IsEqualApprox(size.X, 72f) || !Mathf.IsEqualApprox(size.Y, 108f))
            {
                faults.Add($"{card.Text} is {size.X:F0} × {size.Y:F0}, not 72 × 108");
            }

            if (card.Icon is not Texture2D painting)
            {
                faults.Add($"{card.Text} has no painting");
                continue;
            }

            if (card.Painted)
            {
                painted++;
                if (painting.GetWidth() != 264 || painting.GetHeight() != 336)
                {
                    faults.Add($"cards/{UiIcons.Slug(world.BuildingsCatalog.NameOf(card.Kind))} is {painting.GetWidth()} × {painting.GetHeight()}, not 264 × 336");
                }
                else if (painting.GetImage() is not { } image || !image.HasMipmaps())
                {
                    faults.Add($"cards/{UiIcons.Slug(world.BuildingsCatalog.NameOf(card.Kind))} has no mipmaps");
                }
            }
            else
            {
                washed++;
            }

            if (!card.NameFits)
            {
                faults.Add($"{card.Text}'s name does not fit its card at {card.NameSize}");
            }

            smallest = Mathf.Min(smallest, card.NameSize);
            if (card.VerticalIconAlignment != VerticalAlignment.Bottom || !card.ExpandIcon)
            {
                faults.Add($"{card.Text}'s painting is not under its name");
            }
        }

        // A name with no painting falls back to the wash — the herbalist's icon, as a modder's building would.
        // ⚠️ Not kept: a texture made in code and held in a static past the engine's exit is reported leaked.
        Texture2D fallback = BuildCardButton.PaintingOf("a modder's herbalist", out bool fallbackPainted, iconOf: "herbalist's hut", keep: false);
        if (fallbackPainted || fallback.GetWidth() != 264 || fallback.GetHeight() != 336)
        {
            faults.Add("a building with no painting did not fall back to its icon on the wash");
        }

        fallback.Dispose();

        // The owed medallion goes on and off with the gift's own call.
        if (_libraryButton is BuildCardButton library)
        {
            bool was = library.Face.Owed;
            UiIcons.MarkOwed(library, true);
            bool on = library.Face.Owed;
            UiIcons.MarkOwed(library, false);
            bool off = !library.Face.Owed;
            UiIcons.MarkOwed(library, was);
            if (!on || !off)
            {
                faults.Add($"the library's medallion: shown {on}, gone {off}");
            }
        }

        // ---- the info card, posed ----
        string info = TheInfoCardIsPosed(world, faults);

        return faults.Count == 0
            ? $"[widths] build cards: ✅ {cards.Count} cards, {painted} painted, {washed} on the wash, each 72 × 108, the paintings 264 × 336 with mipmaps, every name fits (smallest {smallest}); {info}"
            : $"[widths] build cards: ⛔ {string.Join("; ", faults)}";
    }

    /// <summary>The info card's half of the probe: hover, held, gone, its size and place, and a broken rule in the sim's words.</summary>
    private string TheInfoCardIsPosed(SimWorld world, List<string> faults)
    {
        using PosedEarned posed = PoseEveryCategoryEarned();
        ToggleTheFlyout(BuildTab.Build, BuildCategory.Food);
        PlaceTheToolBar();
        BuildCardButton? fishing = CardFor(BuildingKind.FishingHut);
        if (fishing is null)
        {
            faults.Add("no fishing hut card to pose the info card on");
            return string.Empty;
        }

        // Hovered — through the pointer's own signal, so the card's wiring is what is asked (a hover set by hand passed
        // with it cut): shown, beside the flyout, on the bar, inside the window.
        fishing.EmitSignal(Control.SignalName.MouseEntered);
        PlaceTheToolBar();
        Rect2 card = InfoCardRect(Size.X, Size.Y);
        Rect2 fly = FlyoutRect(Size.X, Size.Y, TheFlyoutsButton());
        Rect2 bar = ToolBarRect(Size.X, Size.Y);
        if (!_infoCard.Visible)
        {
            faults.Add("the info card did not show on a card's hover");
        }

        float wide = _infoCard.GetCombinedMinimumSize().X;
        if (!Mathf.IsEqualApprox(wide, InfoCardWidth))
        {
            faults.Add($"the info card is {wide:F0} wide, not {InfoCardWidth:F0}");
        }

        bool beside = Mathf.IsEqualApprox(card.Position.X, fly.End.X + 4f) || Mathf.IsEqualApprox(card.End.X, fly.Position.X - 4f);
        if (!beside || !Mathf.IsEqualApprox(card.End.Y, bar.Position.Y) || card.Position.X < Edge - 0.5f || card.End.X > Size.X - Edge + 0.5f || card.Position.Y < 0f)
        {
            faults.Add($"the info card at {card} is not beside the flyout {fly} on the bar at {bar.Position.Y:F0}, inside the window");
        }

        string said = _infoBody.FindChildren("*", "Label", owned: false).OfType<Label>().Select(l => l.Text).FirstOrDefault(t => t.Contains("against water", StringComparison.Ordinal)) ?? "";
        if (!said.StartsWith("◆", StringComparison.Ordinal))
        {
            faults.Add($"the fishing hut's card does not say its hard rule: \"{said}\"");
        }

        string whole = EveryCardHoldsItsWords(world, faults);

        // Neither hovered nor held: gone.
        fishing.EmitSignal(Control.SignalName.MouseExited);
        PlaceTheToolBar();
        bool goneWithNeither = !_infoCard.Visible;

        // Held over dry ground: kept with the flyout closed, the rule red in CanBuildAt's words.
        string? redSaid = null;
        GridPos? meadow = DryGroundForAFishingHut(world);
        fishing.EmitSignal(BaseButton.SignalName.Pressed);
        bool heldKeeps = false;
        if (meadow is GridPos dry)
        {
            Point where = world.AnchorOn(BuildingKind.FishingHut, dry);
            _map.PoseTheGhostAt(where);
            PlaceTheToolBar();
            heldKeeps = _infoCard.Visible && !_flyoutOpen;
            string sim = world.CanBuildAt(BuildingKind.FishingHut, where).Reason;
            Label? reason = _infoBody.GetChildren().OfType<Label>().FirstOrDefault(l => l.HasMeta(RefusalMeta));
            Label? rule = _infoBody.GetChildren().OfType<Label>().FirstOrDefault(l => l.HasMeta(RuleMeta) && l.Text.StartsWith("✕", StringComparison.Ordinal));
            redSaid = reason?.Text;
            if (reason is null || rule is null || reason.Text != sim || !UiLook.TintOf(reason).IsEqualApprox(UiLook.Refused) || !UiLook.TintOf(rule).IsEqualApprox(UiLook.Refused))
            {
                faults.Add($"held over dry ground the card said \"{reason?.Text}\" (✕ {rule is not null}) where the sim says \"{sim}\"");
            }
        }
        else
        {
            faults.Add("no dry ground to hold a fishing hut over");
        }

        _map.PutTheToolDown();
        PlaceTheToolBar();
        bool goneWhenPutDown = !_infoCard.Visible;
        if (!goneWithNeither || !heldKeeps || !goneWhenPutDown)
        {
            faults.Add($"the info card: gone with neither {goneWithNeither}, kept while held {heldKeeps}, gone when put down {goneWhenPutDown}");
        }

        return $"the info card {InfoCardWidth:F0} wide ({card.Size.Y / _uiScale:F0} tall for the fishing hut, the flyout {fly.Size.Y / _uiScale:F0}) beside the flyout on the bar, shown on hover, kept while held, gone with neither; held over dry ground: \"{redSaid}\"; {whole}";
    }

    /// <summary>
    /// ⭐ D1094 (Joe: <i>"the menu panel copy still jumps around"</i>, the well's last line under the parchment) — for every card on
    /// the bar, hovered as the pointer does: the card placed in its first frame stands as tall as it does once every container in
    /// it has been laid out (what the frame's end does), and every line of every label fits inside it; then a tick passing with
    /// the same words refills nothing (the labels are the same nodes).
    /// </summary>
    private string EveryCardHoldsItsWords(SimWorld world, List<string> faults)
    {
        int asked = 0, tallest = 0;
        string tallestName = string.Empty;
        foreach (BuildCategory category in System.Enum.GetValues<BuildCategory>())
        {
            ToggleTheFlyout(BuildTab.Build, category);
            PlaceTheToolBar();
            LayOutTheFlyoutRow();
            foreach (BuildCardButton shown in CardsShownInTheFlyout().ToList())
            {
                shown.EmitSignal(Control.SignalName.MouseEntered);
                PlaceTheToolBar();
                float first = InfoCardRect(Size.X, Size.Y).Size.Y / _uiScale;
                SettleTheInfoCard();
                float settled = _infoCard.GetCombinedMinimumSize().Y;
                string name = world.BuildingsCatalog.NameOf(shown.Kind);
                asked++;
                if (settled > tallest)
                {
                    (tallest, tallestName) = ((int)settled, name);
                }

                if (!Mathf.IsEqualApprox(first, settled))
                {
                    faults.Add($"the {name}'s card stands {first:F0} in its first frame and {settled:F0} laid out");
                }

                foreach (Label label in _infoBody.FindChildren("*", "Label", owned: false).OfType<Label>())
                {
                    if (label.GetVisibleLineCount() < label.GetLineCount())
                    {
                        faults.Add($"the {name}'s card shows {label.GetVisibleLineCount()} of {label.GetLineCount()} lines of \"{label.Text}\"");
                    }
                }

                shown.EmitSignal(Control.SignalName.MouseExited);
            }
        }

        // A tick passes with the words the same: the card is not filled again.
        ToggleTheFlyout(BuildTab.Build, BuildCategory.Civic);
        PlaceTheToolBar();
        BuildCardButton? well = CardFor(BuildingKind.Well);
        bool kept = false;
        if (well is not null)
        {
            well.EmitSignal(Control.SignalName.MouseEntered);
            PlaceTheToolBar();
            Node? before = _infoBody.GetChildCount() > 0 ? _infoBody.GetChild(0) : null;
            if (_infoShows is (BuildingKind k, bool h, ulong t, string b))
            {
                _infoShows = (k, h, t + 1, b);
            }

            PlaceTheToolBar();
            kept = before is not null && _infoBody.GetChildCount() > 0 && _infoBody.GetChild(0) == before;
            if (!kept)
            {
                faults.Add("a tick with the same words filled the card again");
            }

            well.EmitSignal(Control.SignalName.MouseExited);
        }

        ToggleTheFlyout(BuildTab.Build, BuildCategory.Food);
        PlaceTheToolBar();
        return $"{asked} cards whole in their first frame (the tallest the {tallestName}'s, {tallest}), a tick with the same words kept the card {kept}";
    }

    /// <summary>Lay the info card out as the frame's end would — every container sorted, deepest first — for the probe to compare.</summary>
    private void SettleTheInfoCard()
    {
        var containers = _infoCard.FindChildren("*", "Container", owned: false).OfType<Container>().Reverse().ToList();
        foreach (Container container in containers)
        {
            container.Notification((int)Container.NotificationSortChildren);
            container.UpdateMinimumSize();
        }

        _infoCard.ResetSize();
    }

    /// <summary>Clear, reachable ground beside the founding where a fishing hut is refused for its water — the probe's pose.</summary>
    private static GridPos? DryGroundForAFishingHut(SimWorld world)
    {
        GridPos site = world.Map.FoundingSite;
        for (int radius = 2; radius < 40; radius++)
        {
            for (int dx = -radius; dx <= radius; dx++)
            {
                foreach (int dy in new[] { -radius, radius })
                {
                    var at = new GridPos(site.X + dx, site.Y + dy);
                    if (world.Map.Contains(at) && world.CanBuildAt(BuildingKind.Granary, at).Allowed
                        && world.CanBuildAt(BuildingKind.FishingHut, at).Reason.Contains("stand against", StringComparison.Ordinal))
                    {
                        return at;
                    }
                }
            }
        }

        return null;
    }
}

/// <summary>
/// A building's card on the build bar (<c>build-cards.md §2.1</c>): its name above its painting, 72 × 108 logical. A
/// <see cref="Button"/>, so the bar's lighting, tints, stars and new marks reach it as they reached the icon buttons; the
/// painting is the button's own icon, expanded into the box under the name. It keeps its margins tight itself (3 px), so the
/// painting is 66 × 84, and puts them back after the new mark's stroke (<see cref="Wear"/>).
/// </summary>
public sealed partial class BuildCardButton : Button
{
    internal const float CardWidth = 72f;
    internal const float CardHeight = 108f;
    internal const float PaintingWidth = 66f;
    internal const float PaintingHeight = 84f;

    /// <summary>The card's margin, every side — (72 − 66) / 2.</summary>
    internal const float Inset = 3f;

    /// <summary>The name's size, logical px: the largest tried, and the floor (<c>build-cards.md §2.1</c>).</summary>
    internal const int NameLargest = 13;

    internal const int NameSmallest = 9;

    internal const string Root = "res://textures/ui/cards/";

    /// <summary>The cards' paper — what A341 flattened the paintings onto, and the fallback's wash.</summary>
    internal static readonly Color Paper = new("#e9d6ae");

    private static readonly string[] States = { "normal", "hover", "pressed", "hover_pressed", "disabled" };

    private static readonly Dictionary<string, (Texture2D Texture, bool Painted)> Loaded = new();

    private readonly Dictionary<string, StyleBox> _own = new();
    private readonly HashSet<string> _stroked = new();

    public BuildCardButton(string label, Texture2D painting, bool painted, BuildingKind kind)
    {
        Kind = kind;
        Painted = painted;
        Text = label;
        Icon = painting;
        ToggleMode = true;
        ExpandIcon = true;
        IconAlignment = HorizontalAlignment.Center;
        VerticalIconAlignment = VerticalAlignment.Bottom;
        Alignment = HorizontalAlignment.Center;
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        CustomMinimumSize = new Vector2(CardWidth, CardHeight);
        Face = new BuildCardFace();
        AddChild(Face);
    }

    /// <summary>The building it is the card of.</summary>
    internal BuildingKind Kind { get; }

    /// <summary>Whether it wears its painting — false: the fallback wash.</summary>
    internal bool Painted { get; }

    /// <summary>The medallion (and a glyph, for a building with neither a painting nor an icon) drawn over the painting.</summary>
    internal BuildCardFace Face { get; }

    /// <summary>The name's size it settled on.</summary>
    internal int NameSize { get; private set; } = NameLargest;

    /// <summary>Whether the name — with room for a ★ — fits the painting's width at that size.</summary>
    internal bool NameFits { get; private set; } = true;

    /// <summary>The painting for this name, or the fallback: its icon (or <paramref name="iconOf"/>'s) on the cards' paper.</summary>
    internal static Texture2D PaintingOf(string name, out bool painted, string? iconOf = null, bool keep = true)
    {
        string path = Root + UiIcons.Slug(name) + ".png";
        if (!Loaded.TryGetValue(path, out (Texture2D Texture, bool Painted) found))
        {
            found = ResourceLoader.Exists(path)
                ? (GD.Load<Texture2D>(path), true)
                : (Wash(UiIcons.Find("buildings", iconOf ?? name)), false);
            if (keep)
            {
                Loaded[path] = found;
            }
        }

        painted = found.Painted;
        return found.Texture;
    }

    /// <summary>The fallback: a plain wash of the cards' paper, the icon at its middle (264 × 336, as a painting is).</summary>
    private static Texture2D Wash(Texture2D? icon)
    {
        Image wash = Image.CreateEmpty(264, 336, false, Image.Format.Rgba8);
        wash.Fill(Paper);
        if (icon?.GetImage() is Image source)
        {
            var mark = (Image)source.Duplicate();
            if (mark.IsCompressed())
            {
                mark.Decompress();
            }

            mark.ClearMipmaps();
            mark.Convert(Image.Format.Rgba8);
            mark.Resize(160, 160, Image.Interpolation.Lanczos);
            wash.BlendRect(mark, new Rect2I(0, 0, 160, 160), new Vector2I((264 - 160) / 2, (336 - 160) / 2));
        }

        wash.GenerateMipmaps();
        return ImageTexture.CreateFromImage(wash);
    }

    public override void _Notification(int what)
    {
        // Dressed once, on entering the tree, from the theme it is drawn in (before any new mark is worn).
        if (what == NotificationEnterTree && _own.Count == 0)
        {
            Dress();
        }
    }

    private void Dress()
    {
        BeginBulkThemeOverride();
        foreach (string state in States)
        {
            _own[state] = Fitted(GetThemeStylebox(state));
            AddThemeStyleboxOverride(state, _own[state]);
        }

        AddThemeConstantOverride("h_separation", 1);
        AddThemeConstantOverride("icon_max_width", (int)PaintingWidth);

        // ⭐ The name fits the painting's width — with room for the gift's ★ — stepped down to the floor.
        Font font = GetThemeFont("font");
        int size = NameLargest;
        while (size > NameSmallest && font.GetStringSize(Text + " ★", HorizontalAlignment.Left, -1, size).X > PaintingWidth)
        {
            size--;
        }

        NameSize = size;
        NameFits = font.GetStringSize(Text + " ★", HorizontalAlignment.Left, -1, size).X <= PaintingWidth;
        AddThemeFontSizeOverride("font_size", size);
        EndBulkThemeOverride();
    }

    /// <summary>A style with the card's own margins — its look kept, its inside the painting's.</summary>
    private static StyleBox Fitted(StyleBox style)
    {
        var box = (StyleBox)style.Duplicate();
        box.ContentMarginLeft = Inset;
        box.ContentMarginRight = Inset;
        box.ContentMarginTop = Inset;
        box.ContentMarginBottom = Inset;
        return box;
    }

    /// <summary>Wear the new mark's stroke (D880) under the pointer and not — fitted to the card, so the painting keeps its size.</summary>
    internal void Wear(StyleBox stroke)
    {
        foreach (string state in new[] { "normal", "hover" })
        {
            AddThemeStyleboxOverride(state, Fitted(stroke));
            _stroked.Add(state);
        }
    }

    /// <summary>The stroke off again: the card's own style back.</summary>
    internal void Unwear()
    {
        foreach (string state in _stroked)
        {
            AddThemeStyleboxOverride(state, _own.TryGetValue(state, out StyleBox? own) ? own : new StyleBoxEmpty());
        }

        _stroked.Clear();
    }

    /// <summary>Whether this state wears the new mark's stroke.</summary>
    internal bool WearsTheStroke(string state) => _stroked.Contains(state);
}

/// <summary>
/// What the game draws over a card's painting: the owed medallion — gold leaf in the painting's bottom-right corner while a
/// gift waits (A106's mark, <c>ui-assets.md §4.2</c>) — and, for a building with no painting and no icon, its glyph.
/// </summary>
public sealed partial class BuildCardFace : Control
{
    /// <summary>The palette's gold leaf (<c>ui-assets.md §1.4</c>).</summary>
    private static readonly Color GoldLeaf = new("#c4983e");

    private static readonly Color Pen = new("#2a2018");

    private bool _owed;

    public BuildCardFace()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsPreset(LayoutPreset.FullRect);
    }

    /// <summary>Whether the medallion is shown.</summary>
    internal bool Owed
    {
        get => _owed;
        set
        {
            if (_owed != value)
            {
                _owed = value;
                QueueRedraw();
            }
        }
    }

    /// <summary>A modder's building's glyph, centred on the wash.</summary>
    internal Control? Glyph
    {
        set
        {
            if (value is null)
            {
                return;
            }

            value.MouseFilter = MouseFilterEnum.Ignore;
            value.AnchorLeft = value.AnchorRight = 0.5f;
            value.AnchorTop = value.AnchorBottom = 1f;
            float middle = BuildCardButton.Inset + (BuildCardButton.PaintingHeight / 2f);
            value.OffsetLeft = -7f;
            value.OffsetRight = 7f;
            value.OffsetTop = -middle - 7f;
            value.OffsetBottom = -middle + 7f;
            AddChild(value);
        }
    }

    public override void _Draw()
    {
        if (!_owed)
        {
            return;
        }

        var centre = new Vector2(
            ((Size.X + BuildCardButton.PaintingWidth) / 2f) - 8f,
            Size.Y - BuildCardButton.Inset - 8f);
        DrawCircle(centre, 6f, GoldLeaf);
        DrawArc(centre, 6f, 0f, Mathf.Tau, 24, Pen, 1f, true);
    }
}
