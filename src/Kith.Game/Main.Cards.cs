using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.World;
using Godot;

namespace Kith.Game;

/// <summary>
/// The inspector CARDS — <c>specs/the-cards.md</c> (D376, Joe: *"presently our inspector
/// windows/details windows are such a mess of stacked sentences i dont even know what to read"*).
/// </summary>
/// <remarks>
/// <para>
/// <b>One building or person, five parts, fixed order, and every extra line is a bug:</b> a title
/// (editable — the player names their buildings); one status line, green light for <i>working</i>
/// and amber for the one reason it is not; a workers row with − and +; two or three numbers; a
/// picture — the building's own map drawing, scaled up. A home's card lists its people and
/// scrolls past four. Several cards can be open at once; the ⌖ pin keeps one when the player
/// clicks elsewhere, an unpinned card is replaced by the next click, and any card drags by its
/// head. The docked *Settings* panel carries the per-building controls for the SELECTED card
/// (yellow edge) — the card is what you read, the panel is what you set.
/// </para>
/// <para>
/// Cards are built from what the inspector already knew how to say — <see cref="SimWorld.IdleNote"/>,
/// <see cref="Villager.DescribeState"/>, the same staffing call — and hold no state of their own
/// beyond which subject they show and where the player left them.
/// </para>
/// </remarks>
public partial class Main
{
    private enum CardKind
    {
        Store,
        Workplace,
        Household,
        Villager,

        /// <summary>A library (D396) — its Id is its index in <see cref="SimWorld.Libraries"/>; a library has no id of its own.</summary>
        Library,

        /// <summary>The town hall (D396) — a singleton, Id 0.</summary>
        TownHall,

        /// <summary>A well (D427) — its Id is its index in <see cref="SimWorld.Wells"/>, as a library's is.</summary>
        Well,

        /// <summary>A bridge (D546) — its Id is its index in <see cref="SimWorld.Bridges"/>, as a well's is.</summary>
        Bridge,

        /// <summary>A monument (W12) — the Shining Rock; its Id is its index in <see cref="SimWorld.Monuments"/>.</summary>
        Monument,

        /// <summary>A holding pen (`holding-pen.md §5.9`) — its Id is the pen's own <see cref="Pen.Id"/>, never an index.</summary>
        Pen,
    }

    private readonly record struct CardSubject(CardKind Kind, int Id);

    /// <summary>One card: its panel and the labels the refresh writes into.</summary>
    private sealed class Card
    {
        public required PanelContainer Panel { get; init; }
        public required CardSubject Subject { get; set; }

        /// <summary>
        /// ⭐ The tallest this card has needed for <see cref="HeldFor"/> (Joe's play note, D998: <i>"the building description box
        /// size and text seem to jump up and down … almost nonstop"</i>) — a sentence that changes length tick by tick no
        /// longer moves the card's foot.
        /// </summary>
        public float Tallest { get; set; }

        /// <summary>The subject and which rows were shown when <see cref="Tallest"/> was taken; a change lets the card shrink.</summary>
        public string HeldFor { get; set; } = string.Empty;

        /// <summary>
        /// The player has dragged it: from then on it stays where it was put, over the tool bar too, and only the screen's own
        /// edge moves it (D1312). Until then it is kept above the bar.
        /// </summary>
        public bool PlacedByHand { get; set; }

        /// <summary>A person's line under the name — trade · age · household (D431). Hidden on buildings.</summary>
        public required Label Subtitle { get; init; }

        /// <summary>A person's sections — work, tool, needs, skills, the jumps (D431). Hidden on buildings.</summary>
        public required VillagerParts Person { get; init; }
        public bool Pinned { get; set; }

        /// <summary>⭐ The family's shield at the head of a household's card (`family-sigils.md §6`). Hidden on the rest.</summary>
        public required TextureRect HouseShield { get; init; }

        /// <summary>The family's shield on a person's card, by the line that names their household: the head has no room beside the longest name.</summary>
        public required TextureRect PersonShield { get; init; }

        /// <summary>The person's portrait (A548), the family's shield on its rim; and whose, at what age and in what trade, it is.</summary>
        public required TextureRect Likeness { get; init; }

        public PortraitKey? LikenessOf { get; set; }

        /// <summary>The surname the shields were last set for, and whether it is drawn faded: set again only when these change.</summary>
        public (string? OfPerson, string? OfHouse, bool Gone) ShieldFor { get; set; }
        public required Label Title { get; init; }

        /// <summary>The subject's name as the village holds it — the rename field's start, the title shown capitalised (D1290).</summary>
        public string Named { get; set; } = string.Empty;
        public required LineEdit Rename { get; init; }
        public required Button Edit { get; init; }
        public required Button Pin { get; init; }
        public required TextureRect Light { get; init; }
        public required Label Status { get; init; }

        /// <summary>The building's condition, under its status (D556, Joe: <i>"described state + % wear"</i>). Hidden on a person.</summary>
        public required Label Wear { get; init; }

        /// <summary>The day the building now standing was finished (`the-cards.md §6`, D784). Hidden on a person and a site.</summary>
        public required Label Established { get; init; }

        /// <summary>
        /// Who first worked what out here, and when (`building-history.md §8.4`, D1179) — one line a technique, under the day it
        /// was established. Hidden on a building that carries no mark, a site and a person.
        /// </summary>
        public required Label FirstWorkedOut { get; init; }

        /// <summary>The painted plaque beside <see cref="FirstWorkedOut"/>, shown with it (`building-history.md §8.4`).</summary>
        public required TextureRect FirstWorkedOutPlaque { get; init; }

        /// <summary>Where a building's door is when it is not on its front (`doors.md §12.4`). Hidden otherwise, and on a person.</summary>
        public required Label Door { get; init; }

        /// <summary>⭐ <i>Being moved</i> and <i>Call off the move</i> (D947, call 11). Hidden unless the building is on the move.</summary>
        public required HBoxContainer MoveRow { get; init; }

        public required Label MoveNote { get; init; }

        /// <summary>The tile of the building whose move the row would call off, while it shows.</summary>
        public GridPos? MovingFrom { get; set; }

        /// <summary>A household's house — its tier, the firewood it burns and the days it keeps them without a fire (D722). Hidden on every other kind.</summary>
        public required Label House { get; init; }

        /// <summary>A household's handcart and the trips left in it (Slice H, `handcart.md §8`) — or a market's or a post's (`handcart.md §13.5`). Hidden on every other kind, and with no cart.</summary>
        public required Label Cart { get; init; }

        /// <summary>
        /// A household's water jar (`water-need.md §5` step 6): how much is in it and how long it lasts, or the sim's sentence
        /// once it has run dry (D780), in amber. Hidden on every other kind, and for a household nobody lives in.
        /// </summary>
        public required Label Water { get; init; }

        /// <summary>
        /// Letters to kin (`library-borrowing.md §5.4`, D868): a household's — writing, an answer waiting, who came — and a
        /// library's borrowing sentence (D843's lesson). The sim's sentences; hidden on every other kind and when there is none.
        /// </summary>
        public required Label Letters { get; init; }
        public required HBoxContainer WorkersRow { get; init; }
        public required Label Workers { get; init; }
        public required Label WorkersLabel { get; init; }

        /// <summary>The row's +: a market's and a stall's stops at its seats (D895).</summary>
        public required Button More { get; init; }

        /// <summary>The row's −.</summary>
        public required Button Fewer { get; init; }
        public required Label[] Values { get; init; }
        public required Label[] Keys { get; init; }
        public required HBoxContainer Numbers { get; init; }

        /// <summary>
        /// A store's storage list (D393): one row per good the store can hold — chip, name,
        /// amount, take/refuse — in place of the three numbers. Hidden on every other kind.
        /// </summary>
        public required VBoxContainer Storage { get; init; }
        public required ScrollContainer PeopleScroll { get; init; }
        public required VBoxContainer People { get; init; }
        public required BuildingPortrait Portrait { get; init; }
        public required Label Caption { get; init; }

        /// <summary>The hall's <i>View records</i> (D397) and the post's window (D597) — hidden on every other kind.</summary>
        public required Button Records { get; init; }

        /// <summary>Whether this refresh's writer offers <see cref="Records"/> — set by the writer, shown by <see cref="SettleTheCardsButton"/>.</summary>
        public bool OffersRecords { get; set; }

        /// <summary>The offered button's tooltip — set by the writer, put on the button only when it changes (D1197: the bridge's cost).</summary>
        public string RecordsTip { get; set; } = string.Empty;

        /// <summary>
        /// ⭐ The wooden bridge the card's <i>Rebuild in stone</i> asks about (`bridges.md §5.3a`, D1197) — a point on it, the click
        /// the sim reads — while the bridge's writer offers the button; null otherwise.
        /// </summary>
        public Point? RebuildsAt { get; set; }

        /// <summary>
        /// ⭐ A workplace's <i>History</i> fold (`building-history.md §4`, D1172): its toggle carries the one-line summary, the fold
        /// what it made and its roll, longest first, each name opening the person's page.
        /// </summary>
        public required Button HistoryToggle { get; init; }
        public required VBoxContainer History { get; init; }
        public required Label HistoryMade { get; init; }
        public required ScrollContainer HistoryScroll { get; init; }
        public required VBoxContainer HistoryRoll { get; init; }

        /// <summary>Whether this refresh's writer shows the History fold — set by the writer, shown once after (D947's rule).</summary>
        public bool ShowsHistory { get; set; }

        /// <summary>What the roll's rows were built from — rebuilt only when it changes, so a name's click is never lost to a refresh.</summary>
        public string HistoryRollFor { get; set; } = string.Empty;
        public required Button SettingsToggle { get; init; }
        public required VBoxContainer Settings { get; init; }
        public CardKind? SettingsBuiltFor { get; set; }
        public CardControls Controls { get; set; } = new();
    }

    /// <summary>The controls a card's Settings fold holds — which ones exist depends on the kind.</summary>
    private sealed class CardControls
    {
        public VBoxContainer? FullRow { get; set; }

        /// <summary><i>Keep this house as it is</i> (D723) — a household's one setting.</summary>
        public CheckBox? KeepHouse { get; set; }
        public Button? FullMarker { get; set; }
        public List<(Goods Goods, HBoxContainer Row, Label Name, Label Amount, Button Take)> Storage { get; } = new();

        /// <summary>
        /// ⭐ The storage list's groups (D1272): each heading's row and its toggle, and the goods under it; the first is the card's
        /// <i>All</i>, over every good.
        /// </summary>
        public List<(HBoxContainer Row, Button Take, IReadOnlyList<Goods> Goods)> StorageGroups { get; } = new();

        /// <summary>The one stocking control (D389): Open / Closed / Emptying.</summary>
        public VBoxContainer? StockingRow { get; set; }

        public List<(Stocking State, Button Button)> StockingButtons { get; } = new();
        public VBoxContainer? LimitRow { get; set; }

        /// <summary>The market's limits caption — how much of the room its goods keep (D612).</summary>
        public Label? LimitCaption { get; set; }
        public List<(Goods Goods, Control Cell, SpinBox Amount, Button Clear)> Limits { get; } = new();
        public VBoxContainer? IdleRow { get; set; }
        public Label? IdleLabel { get; set; }
        public Button? IdleMarker { get; set; }

        /// <summary>The library's <i>Letters to kin</i> switch (Joe's addition 2, D865) — the village's, on every library's card.</summary>
        public Button? Letters { get; set; }

        /// <summary>
        /// Its row. ⛔ An inspector row is built hidden (`InspectorRow`) and shown by <c>ShowSettings</c> — D868 dropped this and
        /// the switch was never on screen (Joe, playing D868: <i>"i dont see the letters to kin switch"</i>, D870).
        /// </summary>
        public VBoxContainer? LettersRow { get; set; }
        public VBoxContainer? GroundRow { get; set; }
        public Label? GroundLabel { get; set; }

        /// <summary><i>Give ground</i> and <i>Take back</i> — hidden for a quarry or a mine, which claims its seam (D613).</summary>
        public Button? GiveGround { get; set; }

        public Button? TakeBack { get; set; }
        public Label? GroundNote { get; set; }
        public Button? Mode { get; set; }
        public VBoxContainer? ForgeRow { get; set; }
        public Label? ForgeLabel { get; set; }
        public OptionButton? Forge { get; set; }

        /// <summary>The dropdown's items, in order — every tool a forge makes (D446).</summary>
        public List<Goods> ForgeGoods { get; } = new();
        public VBoxContainer? MakeRow { get; set; }
        public Label? MakeLabel { get; set; }
        public OptionButton? Make { get; set; }

        /// <summary>The Makes: dropdown's items, in order — every good with a `made_from` (D678); one today, the handcart.</summary>
        public List<Goods> MakeGoods { get; } = new();

        /// <summary>A tailor's <i>Sews:</i> row (D1057, `warm-clothing.md §12.2`): leather coats · wool coats, once wool is learned.</summary>
        public VBoxContainer? SewsRow { get; set; }
        public Label? SewsLabel { get; set; }
        public OptionButton? Sews { get; set; }

        /// <summary>The Sews: dropdown's items, in order — the tailor's own coat, then every coat sewn from a cloth.</summary>
        public List<Goods> SewsGoods { get; } = new();

        /// <summary>A brewery's <i>Brews:</i> row (7C, `orchards-bees.md §5.5`): ale · cider · perry · mead, once the orchard is learned.</summary>
        public VBoxContainer? BrewsRow { get; set; }
        public Label? BrewsLabel { get; set; }
        public OptionButton? Brews { get; set; }

        /// <summary>The Brews: dropdown's items, in order — the drinks the brewery can be set to, ale first.</summary>
        public List<Goods> BrewsGoods { get; } = new();

        /// <summary>A smokehouse's <i>Smokes:</i> row (7G, `kitchen.md §5.3`): fish · meat · pork · venison · boar · rabbit, as known.</summary>
        public VBoxContainer? SmokesRow { get; set; }
        public Label? SmokesLabel { get; set; }
        public OptionButton? Smokes { get; set; }

        /// <summary>The Smokes: dropdown's items, in order — fish first, then every other good the smokehouse can be set to.</summary>
        public List<Goods> SmokesGoods { get; } = new();

        /// <summary>
        /// ⭐ The <i>Roof:</i> row (7H, `materials.md §5.5`) on every card whose building may burn — a store's, a workplace's, a home's, a
        /// library's: what it is roofed in, and a button for each roof good the village makes. Shown once the village knows one.
        /// </summary>
        public VBoxContainer? RoofRow { get; set; }
        public Label? RoofLine { get; set; }
        public List<(Goods Roof, Button Button)> RoofButtons { get; } = new();

        /// <summary>
        /// ⭐ The <i>Hearth:</i> row (`materials.md §13.2`) on a house's card: an open fire or a brick hearth, what it burns a winter, and
        /// the button to build one. Shown while there is a hearth to have — a house not built of bricks, once a kiln stands.
        /// </summary>
        public VBoxContainer? HearthRow { get; set; }
        public Label? HearthLine { get; set; }
        public Button? HearthButton { get; set; }

        /// <summary>A farm's <i>Grows:</i> row (W7, `barley.md §4`): the crop dropdown and the line saying when a change lands.</summary>
        public VBoxContainer? GrowsRow { get; set; }
        public Label? GrowsLabel { get; set; }
        public OptionButton? Grows { get; set; }
        public Label? GrowsNote { get; set; }

        /// <summary>The Grows: dropdown's items, in order — every field crop's id at a farm, every tree crop's at an orchard (W7, 7C).</summary>
        public List<int> GrowsCrops { get; } = new();

        /// <summary>Whether the Grows: items are an orchard's (its tree crops) rather than a farm's — refilled when it changes (7C).</summary>
        public bool GrowsOrchard { get; set; }

        /// <summary>What each dropdown last showed as learned (D1300, `hud.md §8.3a`) — seen, for its kind, when it is opened.</summary>
        public Dictionary<OptionButton, string[]> OptionsOffered { get; } = new();
        public VBoxContainer? QueueRow { get; set; }
        public Label? QueueLabel { get; set; }

        /// <summary>What the post's orders will do (D596) — the orders themselves are the post's window (D597).</summary>
        public VBoxContainer? PostRow { get; set; }
        public Label? PostNote { get; set; }

        /// <summary>The barn's fence (D599): what fencing would do or why it cannot, the one button, and its last refusal.</summary>
        public VBoxContainer? FenceRow { get; set; }
        public Label? FenceLabel { get; set; }
        public Button? FenceButton { get; set; }
        public Label? FenceNote { get; set; }

        /// <summary>The barn's kind (W10, call 3): <i>Keep: cattle · sheep</i>, a button an animal row, and its last refusal.</summary>
        public VBoxContainer? HerdKindRow { get; set; }
        public List<Button> HerdKindButtons { get; } = new();
        public Label? HerdKindNote { get; set; }
    }

    /// <summary>
    /// A person's card, in sections (D431, Joe with Foundation's villager panel: <i>"a UX
    /// nightmare. copy off screen, no real hierarchy of information. nothing about tools"</i>).
    /// </summary>
    /// <remarks>
    /// Built once with the card and shown only while the card is about a villager. Every sentence
    /// wraps — nothing on a person's card ends in an ellipsis, which is the complaint this answers.
    /// </remarks>
    private sealed class VillagerParts
    {
        public required VBoxContainer Box { get; init; }
        public required OptionButton Keep { get; init; }
        public required Label Job { get; init; }
        public required TextureRect JobIcon { get; init; }
        public required VBoxContainer ToolSection { get; init; }
        public required ProgressBar ToolBar { get; init; }
        public required Label ToolUses { get; init; }
        public required VBoxContainer CoatSection { get; init; }
        public required ProgressBar CoatBar { get; init; }
        public required Label CoatText { get; init; }
        public required VBoxContainer SchoolSection { get; init; }
        public required Label SchoolText { get; init; }
        public required (PanelContainer Pill, Label Text)[] Needs { get; init; }

        /// <summary>W6's face beside the health pill (A314): fed up, queasy or fevered; hidden while they are well.</summary>
        public required TextureRect HealthFace { get; init; }
        public required VBoxContainer SkillsSection { get; init; }
        public required List<(VBoxContainer Row, Label Name, Label Years, ProgressBar Bar)> Skills { get; init; }
        public required Button Find { get; init; }

        public required Button Life { get; init; }
        public required Button Home { get; init; }
        public required Button Work { get; init; }

        /// <summary>The dropdown's trades, by item index — item 0 is <i>the village decides</i>.</summary>
        public List<JobKind> KeepTrades { get; } = new();

        /// <summary>The <c>Main._knownGeneration</c> the dropdown was filled at, and the pin it was filled for (D502).</summary>
        public (int Generation, JobKind? Pin)? KeepFilledFor { get; set; }
    }

    private readonly List<Card> _cards = new();
    private Card? _selectedCard;

    /// <summary>A card's width in logical pixels — fixed, like every panel since D367.</summary>
    private static float CardWidth => 268f + UiLook.FrameWidth(card: true);

    /// <summary>The room between a person's card's border and what it says (D432) — twice a panel's.</summary>
    private const int PersonCardMargin = 12;

    /// <summary>How many people a home's list shows before it scrolls (Joe: *"a vertical scrollbar"*).</summary>
    private const int PeopleRowsShown = 4;

    /// <summary>Whether the last History fold touched was left open — a new card opens its fold the same way (D1172).</summary>
    private bool _historyOpen;

    private static Color LightWorking => UiLook.Working;
    private static Color LightStopped => UiLook.Stopped;

    // ---------------------------------------------------------------
    //  Opening, pinning, closing
    // ---------------------------------------------------------------

    /// <summary>The player clicked a thing: show its card, in the unpinned slot.</summary>
    private void OpenCard(CardSubject subject)
    {
        Card? existing = _cards.Find(c => c.Subject == subject);
        if (existing is not null)
        {
            SelectCard(existing);
            return;
        }

        Card? free = _cards.Find(c => !c.Pinned);
        if (free is null)
        {
            free = BuildCard(subject);
            _cards.Add(free);
            PlaceNewCard(free);
        }
        else
        {
            free.Subject = subject;
            free.Rename.Visible = false;
            free.Title.Visible = true;
        }

        SelectCard(free);
        RefreshCards(_loop.World);
    }

    private void PlaceNewCard(Card card)
    {
        // Beside the left column and under the top bars (D378), stepping down a little for
        // each card already open, so a second card never lands exactly on the first.
        float x = Edge + DefaultPanelWidth + 16f;
        float y = TopOfTheLeftColumn() + 26f + (24f * (_cards.Count - 1));
        card.Panel.Position = new Vector2(x, y);
    }

    private void SelectCard(Card card)
    {
        _selectedCard = card;
        for (int i = 0; i < _cards.Count; i++)
        {
            _cards[i].Panel.AddThemeStyleboxOverride("panel", CardSkin(ReferenceEquals(_cards[i], card), _cards[i].Subject.Kind == CardKind.Villager));
        }

        card.Panel.MoveToFront();
        SelectSubject(card.Subject);
    }

    /// <summary>The docked Settings rows follow the selected card: point the old selection at its subject.</summary>
    private void SelectSubject(CardSubject subject)
    {
        SimWorld world = _loop.World;
        switch (subject.Kind)
        {
            case CardKind.Villager:
                _selectedVillagerId = subject.Id;
                _selectedTile = null;
                break;
            case CardKind.Store:
                _selectedTile = world.StoreBuildings.Find(s => s.Id == subject.Id)?.Tile;
                _selectedVillagerId = 0;
                break;
            case CardKind.Workplace:
                _selectedTile = world.FindWorkplace(subject.Id)?.Tile;
                _selectedVillagerId = 0;
                break;
            case CardKind.Household:
                _selectedTile = world.FindHousehold(subject.Id)?.HomeTile;
                _selectedVillagerId = 0;
                break;
            case CardKind.Library:
                _selectedTile = LibraryOf(card: subject)?.Tile;
                _selectedVillagerId = 0;
                break;
            case CardKind.TownHall:
                _selectedTile = world.TownHall?.Tile;
                _selectedVillagerId = 0;
                break;
            case CardKind.Well:
                _selectedTile = WellOf(subject)?.Tile;
                _selectedVillagerId = 0;
                break;
            case CardKind.Bridge:
                _selectedTile = BridgeOf(_loop.World, subject)?.Near.ToTile();
                _selectedVillagerId = 0;
                break;
            case CardKind.Monument:
                _selectedTile = MonumentOf(subject)?.Tile;
                _selectedVillagerId = 0;
                break;
            case CardKind.Pen:
                _selectedTile = world.FindPen(subject.Id)?.Tile;
                _selectedVillagerId = 0;
                break;
        }
    }

    /// <summary>The bridge a card is about — by index, the well's rule and its caveat (D546).</summary>
    private static Bridge? BridgeOf(SimWorld world, CardSubject card) =>
        card.Id >= 0 && card.Id < world.Bridges.Count ? world.Bridges[card.Id] : null;

    /// <summary>The monument a card is about — by index, the well's rule (W12).</summary>
    private Monument? MonumentOf(CardSubject card) =>
        card.Id >= 0 && card.Id < _loop.World.Monuments.Count ? _loop.World.Monuments[card.Id] : null;

    /// <summary>The well a card is about — by index, the library's rule (D396) and its caveat.</summary>
    private Well? WellOf(CardSubject card) =>
        card.Id >= 0 && card.Id < _loop.World.Wells.Count ? _loop.World.Wells[card.Id] : null;

    /// <summary>The library a card is about — by index, which is all a library has (D396).</summary>
    /// <remarks>
    /// ⚠️ An index is not an id: demolish the first of two libraries and this card is about the
    /// second. The card refreshes every frame, so it says so at once, and a library that is not
    /// there closes the card like a demolished store. Cheaper than giving the sim an id nothing
    /// else asks for.
    /// </remarks>
    private Library? LibraryOf(CardSubject card) =>
        card.Id >= 0 && card.Id < _loop.World.Libraries.Count ? _loop.World.Libraries[card.Id] : null;

    private void CloseCard(Card card)
    {
        _cards.Remove(card);
        card.Panel.QueueFree();
        if (ReferenceEquals(_selectedCard, card))
        {
            _selectedCard = null;
        }
    }

    /// <summary>
    /// The card's frame, selected or not — and a person's with more room (D432, Joe: <i>"add
    /// breathing room between elements and borders"</i>). ⚠️ A person's only: a building card's
    /// three number cells are a third of what is inside the margin, and at twelve the lodge's
    /// <i>"meat · leather"</i> (D423) no longer fit and read <i>"meat · others"</i>.
    /// </summary>
    /// <remarks>Made once and kept by the look (<see cref="UiLook.Card"/>) — a card is re-skinned on every refresh.</remarks>
    private static StyleBox CardSkin(bool selected, bool roomy = false) =>
        UiLook.Card(selected, roomy ? PersonCardMargin : 0);

    // ---------------------------------------------------------------
    //  Building one
    // ---------------------------------------------------------------

    private Card BuildCard(CardSubject subject)
    {
        var panel = new PanelContainer { MouseFilter = MouseFilterEnum.Stop };
        panel.CustomMinimumSize = new Vector2(CardWidth, 0f);
        panel.Size = new Vector2(CardWidth, 0f);
        panel.AddThemeStyleboxOverride("panel", CardSkin(false));

        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 6);
        panel.AddChild(column);

        // ---- head: grip · title / rename · ✎ · ⌖ · ✕ ----
        var head = new HBoxContainer { MouseFilter = MouseFilterEnum.Stop };
        head.AddThemeConstantOverride("separation", 6);
        column.AddChild(head);

        // The same cursor the panels' grip shows (`Dress`), so the handle says what it does
        // before it is tried (D379, Joe: *"it does for the static panels"*).
        Label grip = Muted("⋮⋮");
        grip.TooltipText = "Drag to move this window"; // the Menu's grips' words (D1290)
        grip.MouseFilter = MouseFilterEnum.Stop;
        grip.MouseDefaultCursorShape = CursorShape.Move;
        head.AddChild(grip);

        TextureRect houseShield = FamilyShields.Slot(24f);
        head.AddChild(houseShield);

        Label title = Body(string.Empty);
        UiLook.Header(title);
        title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        title.ClipText = true;
        title.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        title.MouseFilter = MouseFilterEnum.Stop;
        head.AddChild(title);

        var rename = new LineEdit
        {
            Visible = false,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            MaxLength = SimWorld.NameLengthLimit,
            PlaceholderText = "a name — blank for the old one",
        };
        head.AddChild(rename);

        var edit = new Button { Text = "✎", Flat = true, TooltipText = "Rename" };
        head.AddChild(edit);

        var pin = new Button { Text = "⌖", ToggleMode = true, TooltipText = "Pin: keep this card when you click elsewhere" };
        head.AddChild(pin);
        WearThePaintedPin(pin);

        var close = new Button { Text = "✕", Flat = true, TooltipText = "Close this window" }; // the Menu's windows' words (D1290)
        head.AddChild(close);
        PenMarks.On(grip, wood: false);
        PenMarks.On(edit, wood: false);
        PenMarks.On(close, wood: false);

        // ---- a person's subtitle (D431) ----
        Label subtitle = Wrapped(Muted(string.Empty));
        subtitle.Visible = false;
        subtitle.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var subtitleRow = new HBoxContainer();
        subtitleRow.AddThemeConstantOverride("separation", (int)VillagerPortraits.Gap);
        TextureRect likeness = VillagerPortraits.Slot(VillagerPortraits.OnACard);
        subtitleRow.AddChild(likeness);
        TextureRect personShield = FamilyShields.Slot(36f);
        personShield.Position = new Vector2(-1f, VillagerPortraits.OnACard - 35f); // on the portrait's rim, at its lower left
        personShield.Size = personShield.CustomMinimumSize;
        likeness.AddChild(personShield);
        subtitleRow.AddChild(subtitle);
        column.AddChild(subtitleRow);

        // ---- status ----
        var statusRow = new HBoxContainer();
        statusRow.AddThemeConstantOverride("separation", 4); // the bead is 12 where the square was 8: the words start where they did
        column.AddChild(statusRow);
        TextureRect light = UiLook.Picture("light_working", 12, 12);
        light.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        var lightBox = new MarginContainer();
        lightBox.AddThemeConstantOverride("margin_top", 3);
        lightBox.AddChild(light);
        statusRow.AddChild(lightBox);
        Label status = Wrapped(Body(string.Empty));
        status.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        status.MouseFilter = MouseFilterEnum.Stop;
        statusRow.AddChild(status);

        // ---- the building's condition (D556) ----
        // Wrapped, never clipped: the sentence carries the years to the next state and must not cost the card its 268.
        Label wear = Wrapped(Muted(string.Empty));
        wear.Visible = false;
        column.AddChild(wear);
        Label established = Wrapped(Muted(string.Empty));
        established.Visible = false;
        column.AddChild(established);
        // ⭐ Its painted plaque beside the line (`building-history.md §8.4`, Joe: *"A small painted plaque beside that line"*).
        var firstWorkedOutRow = new HBoxContainer();
        firstWorkedOutRow.AddThemeConstantOverride("separation", 6);
        TextureRect plaque = UiIcons.Slot(UiIcons.MomentSide);
        plaque.Texture = UiIcons.Find(PlaqueSet, PlaqueName);
        firstWorkedOutRow.AddChild(plaque);
        Label firstWorkedOut = Wrapped(Body(string.Empty));
        firstWorkedOut.Visible = false;
        firstWorkedOut.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        firstWorkedOutRow.AddChild(firstWorkedOut);
        column.AddChild(firstWorkedOutRow);

        // ---- where its door is, when not on its front (`doors.md §12.4`) ----
        Label door = Wrapped(Muted(string.Empty));
        door.Visible = false;
        column.AddChild(door);

        // ---- a building on the move, and the button that calls it off (D947, `move-revamp.md` call 11) ----
        var moveRow = new HBoxContainer { Visible = false };
        moveRow.AddThemeConstantOverride("separation", 8);
        Label moveNote = Wrapped(Muted(string.Empty));
        moveNote.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        moveRow.AddChild(moveNote);
        var callOff = new Button { Text = "Call off the move", TooltipText = "It stays where it stands; nothing is lost." };
        moveRow.AddChild(callOff);
        column.AddChild(moveRow);

        // ---- a household's house: what it burns and how long it keeps them (`house-tiers.md §6`, D722) ----
        Label house = Wrapped(Muted(string.Empty));
        house.Visible = false;
        column.AddChild(house);

        // ---- a household's handcart (Slice H, `handcart.md §8`) ----
        Label cart = Wrapped(Muted(string.Empty));
        cart.Visible = false;
        column.AddChild(cart);

        // ---- a household's water jar (`water-need.md §5` step 6) ----
        Label water = Wrapped(Muted(string.Empty));
        water.Visible = false;
        column.AddChild(water);

        // ---- letters to kin: a household's, a library's (`library-borrowing.md §5.4`, D868) ----
        Label letters = Wrapped(Muted(string.Empty));
        letters.Visible = false;
        column.AddChild(letters);

        // ---- a person's sections (D431) ----
        VillagerParts person = BuildPersonParts();
        column.AddChild(person.Box);

        // ---- workers ----
        var workersRow = new HBoxContainer();
        workersRow.AddThemeConstantOverride("separation", 6);
        column.AddChild(workersRow);
        Label workersLabel = Muted("Workers");
        workersLabel.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        workersRow.AddChild(workersLabel);
        var fewer = new Button { Text = "−" };
        var count = Body("0");
        count.HorizontalAlignment = HorizontalAlignment.Center;
        count.CustomMinimumSize = new Vector2(22, 0);
        var more = new Button { Text = "+" };
        PenMarks.On(fewer, wood: false);
        PenMarks.On(more, wood: false);
        workersRow.AddChild(fewer);
        workersRow.AddChild(count);
        workersRow.AddChild(more);

        // ---- three numbers ----
        var numbers = new HBoxContainer();
        numbers.AddThemeConstantOverride("separation", 6);
        column.AddChild(numbers);
        var values = new Label[3];
        var keys = new Label[3];
        for (int i = 0; i < 3; i++)
        {
            var cell = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
            cell.AddThemeConstantOverride("separation", 0);
            values[i] = Body(string.Empty);
            values[i].ClipText = true;
            values[i].TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            keys[i] = Muted(string.Empty);
            keys[i].ClipText = true;
            keys[i].TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            cell.AddChild(values[i]);
            cell.AddChild(keys[i]);
            numbers.AddChild(cell);
        }

        // ---- the storage list (stores, D393) ----
        // Foundation's warehouse card, by Joe's call: a line per good the store can hold, with
        // the amount and that good's own take/refuse on the line. Rows are built per kind with
        // the settings (`BuildSettings`), because a retargeted card changes kind.
        var storage = new VBoxContainer { Visible = false };
        storage.AddThemeConstantOverride("separation", 2);
        column.AddChild(storage);

        // ---- the people (homes) ----
        var peopleScroll = new ScrollContainer
        {
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            VerticalScrollMode = ScrollContainer.ScrollMode.Auto,
            CustomMinimumSize = new Vector2(0, RowSize * 1.45f * PeopleRowsShown),
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
        };
        var people = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        people.AddThemeConstantOverride("separation", 2);
        peopleScroll.AddChild(people);
        column.AddChild(peopleScroll);

        // ---- the picture ----
        // ⭐ 120 tall since the picture is the map's painted building (A262, Joe: *"Yes, as recommended"*) — 64 left its yard crumbs.
        var portrait = new BuildingPortrait { CustomMinimumSize = new Vector2(0, 120) };
        column.AddChild(portrait);
        Label caption = Muted(string.Empty);
        caption.HorizontalAlignment = HorizontalAlignment.Center;
        caption.ClipText = true;
        caption.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        column.AddChild(caption);

        // ---- View records (the hall, D397) ----
        // One click away from the card, and from the control bar beside it (`_recordsButton`),
        // because the window it will open — collections, charts, the knowledge roster
        // (`town-hall.md` slices 2–4) — is where a lot of what the player wants to know will be.
        // ⛔ Not wired yet, and it says so rather than doing nothing (D103: a button that does
        // nothing silently is a feature the player cannot reach).
        var records = new Button { Text = "View records", Visible = false };
        column.AddChild(records);

        // ---- a workplace's History fold (`building-history.md §4`, D1172) ----
        // Folded unless the player opens one: its toggle says the gist (*1,080 bread · 6 have worked here*), the fold the rest.
        var historyToggle = new Button
        {
            Flat = true,
            ToggleMode = true,
            ButtonPressed = _historyOpen,
            Visible = false,
            Alignment = HorizontalAlignment.Left,
            ClipText = true,
            TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
        };
        column.AddChild(historyToggle);
        var history = new VBoxContainer { Visible = false };
        history.AddThemeConstantOverride("separation", 4);
        column.AddChild(history);
        Label historyMade = Wrapped(Muted(string.Empty));
        history.AddChild(historyMade);
        var historyScroll = new ScrollContainer
        {
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            VerticalScrollMode = ScrollContainer.ScrollMode.Auto,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
        };
        var historyRoll = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        historyRoll.AddThemeConstantOverride("separation", 2);
        historyScroll.AddChild(historyRoll);
        history.AddChild(historyScroll);

        // ---- the Settings fold (D377, Joe: "why 2 panels for one structure?") ----
        // ⭐ OPEN by default since D396 (Joe's QA pass: *"card Settings open by default"*) — it was
        // folded so the five parts stayed what you read, and in play the fold was one more click
        // on every card. It is every control the docked panel used to hold for this thing, and it
        // acts on THIS card's subject.
        var settingsToggle = new Button { Text = "Settings ▾", Flat = true, ToggleMode = true, ButtonPressed = true };
        settingsToggle.Alignment = HorizontalAlignment.Left;
        column.AddChild(settingsToggle);
        var settings = new VBoxContainer { Visible = true };
        settings.AddThemeConstantOverride("separation", 6);
        column.AddChild(settings);

        var card = new Card
        {
            Panel = panel,
            Subject = subject,
            Subtitle = subtitle,
            Person = person,
            HouseShield = houseShield,
            PersonShield = personShield,
            Likeness = likeness,
            Title = title,
            Rename = rename,
            Edit = edit,
            Pin = pin,
            Light = light,
            Status = status,
            Wear = wear,
            Established = established,
            FirstWorkedOut = firstWorkedOut,
            FirstWorkedOutPlaque = plaque,
            Door = door,
            MoveRow = moveRow,
            MoveNote = moveNote,
            House = house,
            Cart = cart,
            Water = water,
            Letters = letters,
            WorkersRow = workersRow,
            Workers = count,
            WorkersLabel = workersLabel,
            More = more,
            Fewer = fewer,
            Values = values,
            Keys = keys,
            Numbers = numbers,
            Storage = storage,
            PeopleScroll = peopleScroll,
            People = people,
            Portrait = portrait,
            Caption = caption,
            Records = records,
            HistoryToggle = historyToggle,
            History = history,
            HistoryMade = historyMade,
            HistoryScroll = historyScroll,
            HistoryRoll = historyRoll,
            SettingsToggle = settingsToggle,
            Settings = settings,
        };

        // ---- wiring ----
        MakeDraggable(grip, panel);
        MakeDraggable(title, panel);
        grip.GuiInput += _ => SelectCard(card);
        pin.Toggled += on =>
        {
            card.Pinned = on;
            pin.TooltipText = on ? "Pinned — stays when you click elsewhere" : "Pin: keep this card when you click elsewhere";
            ShowThePin(pin, hovered: pin.IsHovered());
        };
        close.Pressed += () => CloseCard(card);
        records.Pressed += () =>
        {
            // ⭐ A wooden bridge's Rebuild in stone asks first (D1197): the question opens beside the bridge; nothing is marked yet.
            if (card.Subject.Kind == CardKind.Bridge)
            {
                if (card.RebuildsAt is Point at)
                {
                    // ⚠️ Let go of the keyboard first (D1198, seen in the window): a clicked button keeps the focus, and the
                    // Enter that answers the question would press it again on its release — asking about a rebuild just
                    // marked, the sim's refusal in the log under the yes.
                    card.Records.ReleaseFocus();
                    _map.AskToRebuild(BuildingKind.StoneBridge, at);
                }

                return;
            }

            // ⭐ A chapel's Rebuild as a church (7B, `faith-chapel.md §5.6`): marked at the click, the sim refusing what it may not.
            if (card.Subject.Kind == CardKind.Workplace && _loop.World.FindWorkplace(card.Subject.Id) is { Kind: JobKind.Priest } chapel)
            {
                card.Records.ReleaseFocus();
                Act(card, () => _loop.World.RebuildAsAChurch(chapel));
                return;
            }

            if (card.Subject.Kind == CardKind.Workplace)
            {
                OpenThePostsWindow(card.Subject.Id);
            }
            else
            {
                OpenTheRecords();
            }
        };
        edit.Pressed += () =>
        {
            rename.Text = card.Named; // as named, never the capitalised title (D1290): clicking away commits the field
            title.Visible = false;
            rename.Visible = true;
            rename.GrabFocus();
            rename.SelectAll();
        };
        rename.TextSubmitted += _ => CommitRename(card);
        rename.FocusExited += () => CommitRename(card);
        callOff.Pressed += () => Act(card, () =>
        {
            if (card.MovingFrom is GridPos movingFrom)
            {
                _loop.World.CallOffTheMove(movingFrom);
            }
        });
        person.Keep.ItemSelected += index => KeepFromTheCard(card, (int)index);
        person.Find.Pressed += () => JumpFromThePerson(card, PersonJump.Find);
        person.Life.Pressed += () => OpenThePersonPage(card.Subject.Id);
        person.Home.Pressed += () => JumpFromThePerson(card, PersonJump.Home);
        person.Work.Pressed += () => JumpFromThePerson(card, PersonJump.Work);
        fewer.Pressed += () => ChangeStaffingOf(card, -1);
        more.Pressed += () => ChangeStaffingOf(card, +1);
        historyToggle.Toggled += open =>
        {
            _historyOpen = open;
            RefreshCards(_loop.World);
        };
        settingsToggle.Toggled += open =>
        {
            settings.Visible = open;
            settingsToggle.Text = open ? "Settings ▾" : "Settings ▸";
            RefreshCards(_loop.World);
        };

        AddChild(panel);
        FitBelowTheHead(panel, column, "a card", dialed: true); // D1262, and above the tool bar (D1288)
        return card;
    }

    private void CommitRename(Card card)
    {
        if (!card.Rename.Visible)
        {
            return;
        }

        card.Rename.Visible = false;
        card.Title.Visible = true;

        SimWorld world = _loop.World;
        string typed = card.Rename.Text;
        PlacementVerdict verdict = card.Subject.Kind switch
        {
            CardKind.Store when StoreOf(card) is StoreBuilding store => world.Rename(store, typed),
            CardKind.Workplace when world.FindWorkplace(card.Subject.Id) is Workplace place => world.Rename(place, typed),
            _ => PlacementVerdict.No("Only a building can be renamed."),
        };

        if (!verdict.Allowed)
        {
            Warn(PlacementVerdict.Yes(verdict.Reason));
        }

        _buildQueueAsked++;
        RefreshCards(world);
        RefreshInspector(world);
    }

    /// <summary>Nudge a workplace's staffing from its card's − and +.</summary>
    /// <remarks>
    /// Buttons rather than a spinner, because the numbers are small and a click is
    /// cheaper to reach for than a text field.
    /// <para>
    /// <b>⛔ There is no way back to "untouched" and that is deliberate</b> (Joe, 2026-08-16).
    /// The row briefly carried a "Village decides" button and then a "Clear" one; both are
    /// gone, because the whole idea is. An untouched building is staffed by everyone who fits
    /// — a fact about the building — and the moment the player states a number, that number is
    /// the answer from then on.
    /// </para>
    /// </remarks>
    private void ChangeStaffingOf(Card card, int delta)
    {
        if (StaffedFrom(card) is not { IsSite: false } workplace)
        {
            return;
        }

        int wanted = Mathf.Max(0, (workplace.StaffingOverride ?? workplace.Places) + delta);

        // ⭐ A counter's row stops at its seats (D895; Joe's "d", and a stall has one, D860). A workplace's own card is not
        // bounded and never was (`Workplace.Places`): this does not change it.
        if (card.Subject.Kind == CardKind.Store && delta > 0 && wanted > workplace.Capacity)
        {
            return;
        }

        _loop.World.SetStaffing(workplace, wanted);
        RefreshCards(_loop.World);
        RefreshInspector(_loop.World);
    }

    /// <summary>
    /// Whose hands the card's − n / n + row sets: the workplace the card is of — or, for a market's card and a stall's, which are
    /// store cards, the marketers' workplace standing on the same tile (Joe's play note 12, D895).
    /// </summary>
    private Workplace? StaffedFrom(Card card) => card.Subject.Kind switch
    {
        CardKind.Workplace => _loop.World.FindWorkplace(card.Subject.Id),
        CardKind.Store when StoreOf(card) is StoreBuilding store => StaffedBy(_loop.World, store),
        _ => null,
    };

    /// <summary>The marketers' workplace a market or a stall is — one building, two lists (the doors spec's trap) — or null.</summary>
    private static Workplace? StaffedBy(SimWorld world, StoreBuilding store) => store.Kind == StoreKind.Market
        ? world.Workplaces.Find(w => !w.IsSite && w.Kind == JobKind.Marketer && w.Tile == store.Tile)
        : null;

    /// <summary>The row as the school's card has it: the trade's plural, who works it of its seats, − and +.</summary>
    private static void ShowTheWorkersRow(SimWorld world, Card card, Workplace place, bool boundedBySeats)
    {
        card.WorkersRow.Visible = true;

        // The catalogue's plural (D597 — the barn's card read "Herdsmans"); a counter's row says the Professions word instead,
        // *Marketers*, because the catalogue's is *traders* (D188, D591) and the panel beside this card says Marketer.
        card.WorkersLabel.Text = boundedBySeats ? ProfessionName(world, place.Kind) + "s" : Titled(world.JobsCatalog.PluralOf(place.Kind));
        card.Workers.Text = $"{place.WorkerIds.Count} / {place.Places}";
        bool full = boundedBySeats && place.Places >= place.Capacity;
        card.More.Disabled = full;
        card.More.TooltipText = full ? $"It has {place.Capacity} {(place.Capacity == 1 ? "seat" : "seats")}" : string.Empty;
        card.Fewer.Disabled = boundedBySeats && place.Places == 0;
    }

    /// <summary>One good's row on a market's card, as the sim says it (D612).</summary>
    /// <param name="Shown">The market holds it and the village knows it.</param>
    /// <param name="Keeps">What the counter keeps of it — set, or the starting limit out of what is left.</param>
    /// <param name="Most">The most it may be told to keep: the room less what the other goods keep.</param>
    /// <param name="Set">The player has set it; <i>clear</i> goes back to the starting limit.</param>
    private readonly record struct MarketLimitFacts(bool Shown, int Keeps, int Most, bool Set);

    /// <summary>
    /// ⭐ A market's <i>Keeps up to</i> rows from the sim's facts (D612) — the caption says how much of the room the goods keep,
    /// and each box stops at what the others leave, so the player sees why a number will not go higher. Pure on the facts,
    /// so the probe poses a market the view cannot raise (D596's shape).
    /// </summary>
    private static void WriteTheMarketLimits(
        CardControls c, int kept, int capacity, int starting, System.Func<Goods, MarketLimitFacts> fact)
    {
        c.LimitCaption!.Text = $"Keeps up to — {kept:N0} of its {capacity:N0} kept:";
        foreach ((Goods goods, Control cell, SpinBox amount, Button clear) in c.Limits)
        {
            MarketLimitFacts f = fact(goods);
            cell.Visible = f.Shown;

            // ⚠️ Value down first, then the ceiling, then the value: a ceiling set under the shown value clamps it, and a
            // clamp can fire `ValueChanged` — which would set a limit the player never typed. The probe counts it.
            amount.SetValueNoSignal(Math.Min(f.Keeps, amount.Value));
            amount.MaxValue = Math.Max(f.Most, f.Keeps);
            amount.SetValueNoSignal(f.Keeps);
            clear.Disabled = !f.Set;
            clear.TooltipText = $"back to the starting {starting:N0}";
        }
    }

    /// <summary>Whether a trade's ground is given with the brush — every one that keeps ground but a face's (D613).</summary>
    private static bool GroundIsPaintedFor(JobKind kind, SimWorld world) =>
        SimWorld.KeepsWorkGround(kind) && world.JobsCatalog.FaceOf(kind) is null;

    private StoreBuilding? StoreOf(Card card) =>
        _loop.World.StoreBuildings.Find(s => s.Id == card.Subject.Id);

    // ---------------------------------------------------------------
    //  Refreshing — what each kind of card says
    // ---------------------------------------------------------------

    private void RefreshCards(SimWorld world)
    {
        RefreshThePostsWindow(world);
        RefreshTheRegionWindow(world);
        RefreshTheRecordsWindow(world);
        RefreshThePersonPage(world);
        RefreshTheChronicle(world);
        for (int i = _cards.Count - 1; i >= 0; i--)
        {
            Card card = _cards[i];
            if (!ShowCard(world, card))
            {
                // The subject is gone — a demolished building, a villager who died.
                CloseCard(card);
                continue;
            }

            // ⚠️ A top-level Control grows to its minimum and never shrinks back; a card whose
            // people list just hid would keep the room. ⭐ But a card that found its height afresh every
            // refresh jumped with every sentence that changed length (D998) — so it keeps its tallest
            // while its subject and its rows are the same, and finds its height again when they change.
            FitTheCardsHeight(card);

            // At the UI scale, like every panel (D379, Joe: *"the scale is larger than the rest
            // of the UI panels"*). A card is added straight to the scene and was never in the
            // floaters `FitFloaters` scales, so it drew at full size beside panels at three
            // quarters. Set here rather than by registering it: cards close, and a freed node in
            // a persistent list is a crash waiting for the next frame. About its own corner, so
            // it stays where it was put and where it was dragged.
            card.Panel.PivotOffset = Vector2.Zero;
            card.Panel.Scale = new Vector2(_uiScale, _uiScale);
        }
    }

    /// <summary>
    /// ⭐ D998 — the card as tall as the tallest it has needed while its subject and its shown rows stay the same; a row
    /// shown or hidden, or a new subject, and it finds its height again. Never shorter than what it holds now.
    /// </summary>
    private void FitTheCardsHeight(Card card)
    {
        string shape = TheCardsShape(card);
        if (!card.PlacedByHand)
        {
            // Under the top boards it stands beneath (A636), fitted again before it is measured when that is another top.
            float left = card.Panel.Position.X;
            StandUnder(card.Panel, left, left + (CardWidth * _uiScale), card.Tallest * _uiScale);
        }

        float needed = card.Panel.GetCombinedMinimumSize().Y;
        card.Tallest = shape == card.HeldFor ? Mathf.Max(card.Tallest, needed) : needed;
        card.HeldFor = shape;

        // ⭐ Never taller than the game's window (D1262, Joe: *"all windows should never be taller than the game's window"*):
        // what is below the head scrolls (`FitBelowTheHead`), so the height it holds is held no taller than the room either —
        // and a card whose foot would be below the screen goes up until it is on it, as a window of its own opens wholly on it.
        // ⭐ AND ABOVE THE TOOL BAR (the screens review, finding 22, D1288): a store card 772 tall ran its foot over the bar —
        // Stores and Lore fit the room above it (D1260); a card now does too.
        float bar = _toolBarPanel is null ? 0f : _toolBarPanel.Size.Y * _uiScale;
        float room = Mathf.Max(needed, Mathf.Floor(RoomUnderItsTop(card.Panel) / _uiScale));
        card.Tallest = Mathf.Min(card.Tallest, room);
        card.Panel.Size = new Vector2(CardWidth, card.Tallest);

        // ⛔ ONLY A CARD NOBODY HAS DRAGGED (D1312, Joe: *"the cart window is locked from being dragged below the bottom red line"*):
        // this runs every frame, so the rule above put a dragged card back over the bar on the frame after each step of the drag.
        if (card.PlacedByHand)
        {
            card.Panel.Position = ClampToWindow(card.Panel, card.Panel.Position);
            return;
        }

        if (Size.Y > 0f)
        {
            float lowest = Mathf.Max(Edge, Size.Y - bar - Edge - (card.Tallest * _uiScale));
            card.Panel.Position = card.Panel.Position with { Y = Mathf.Min(Mathf.Max(card.Panel.Position.Y, OverheadOf(card.Panel).Top), lowest) };
        }
    }

    /// <summary>The card's subject and which of its controls are shown — what may change its height for a reason.</summary>
    private static string TheCardsShape(Card card)
    {
        var shape = new System.Text.StringBuilder($"{card.Subject.Kind}:{card.Subject.Id}:");
        foreach (Node node in card.Panel.FindChildren("*", nameof(Control), owned: false))
        {
            shape.Append(node is Control { Visible: true } ? '1' : '0');
        }

        return shape.ToString();
    }

    /// <summary>Write the card; false if its subject no longer exists.</summary>
    private bool ShowCard(SimWorld world, Card card)
    {
        if (card.SettingsBuiltFor != card.Subject.Kind)
        {
            BuildSettings(card, world);
        }

        // ⛔ NOT HIDDEN HERE, ONLY FORGOTTEN — as the move's row below (D947). Hidden and shown again on every refresh, View
        // records lost every click: the refresh fell between the press and the release (Joe, playing W13: *"clicking 'view
        // records' doesnt do anything"*).
        ForgetTheCardsButton(card);

        // A person's card is sections, not the five parts (D431): per refresh, because a card is
        // retargeted from a building to a person and back.
        bool person = card.Subject.Kind == CardKind.Villager;
        card.Status.TooltipText = string.Empty;
        card.Panel.AddThemeStyleboxOverride("panel", CardSkin(ReferenceEquals(_selectedCard, card), person));
        card.Subtitle.Visible = person;
        card.Subtitle.GetParent<Control>().Visible = person; // its row with the shield: shown empty it would cost a building's card a gap
        card.Person.Box.Visible = person;
        card.Portrait.Visible = !person;
        card.Caption.Visible = !person;

        // Each building's writer says its condition; a person, a site and anything without a row says none.
        card.Wear.Visible = false;
        card.Established.Visible = false;
        card.FirstWorkedOut.Visible = false;
        card.FirstWorkedOutPlaque.Visible = false;
        card.Door.Visible = false;

        // ⛔ NOT HIDDEN HERE, ONLY FORGOTTEN (Joe, playing D947: *"calling off the move eventually worked, but it needed a lot
        // of click attempts"*). This reset runs on every refresh, and a button hidden and shown again between the press and
        // the release loses the click — so the row's visibility is set once, after the writers, and only when it changes.
        card.MovingFrom = null;
        card.ShowsHistory = false;
        card.House.Visible = false;
        card.Cart.Visible = false;
        card.Water.Visible = false;
        card.Letters.Visible = false;
        card.Portrait.Wear = Condition.Sound;
        TheFamilysShield(world, card);
        ThePersonsPortrait(world, card);

        bool shown = card.Subject.Kind switch
        {
            CardKind.Store => StoreOf(card) is StoreBuilding store && ShowStore(world, card, store),
            CardKind.Workplace => world.FindWorkplace(card.Subject.Id) is Workplace place && ShowWorkplace(world, card, place),
            CardKind.Household => world.FindHousehold(card.Subject.Id) is Household home && ShowHousehold(world, card, home),
            CardKind.Villager => world.FindVillager(card.Subject.Id) is Villager villager && ShowVillager(world, card, villager),
            CardKind.Library => LibraryOf(card.Subject) is Library library && ShowLibrary(world, card, library),
            CardKind.TownHall => world.TownHall is TownHall hall && ShowTownHall(world, card, hall),
            CardKind.Well => WellOf(card.Subject) is Well well && ShowWell(world, card, well),
            CardKind.Bridge => BridgeOf(world, card.Subject) is Bridge bridge && ShowBridge(world, card, bridge),
            CardKind.Monument => MonumentOf(card.Subject) is Monument monument && ShowMonument(world, card, monument),
            CardKind.Pen => world.FindPen(card.Subject.Id) is Pen pen && ShowPen(world, card, pen),
            _ => false,
        };

        if (shown)
        {
            // ⛔ ONLY A BUILDING CAN BE RENAMED (D380, Joe: *"villager names have the edit function
            // (it doesn't save) — let's remove that. only buildings should be renamable (excluding
            // homes)"*). Per refresh, because a retargeted card changes kind.
            card.Edit.Visible = card.Subject.Kind is CardKind.Store or CardKind.Workplace;
            ShowSettings(world, card);
        }

        SettleTheCardsButton(card, shown);

        SettleTheHistory(card, shown && card.ShowsHistory);

        // The move's row, set once per refresh and only when it changes (D947) — see the reset above.
        bool moving = shown && card.MovingFrom is not null;
        if (card.MoveRow.Visible != moving)
        {
            card.MoveRow.Visible = moving;
        }

        return shown;
    }

    /// <summary>A refresh's first step for the card's one button: forget the last writer's offer — never hide it (D947, W13).</summary>
    private static void ForgetTheCardsButton(Card card)
    {
        card.OffersRecords = false;
        card.RecordsTip = string.Empty;
    }

    /// <summary>The card's one button, shown when this refresh's writer offered it — set only when it changes (D947, W13).</summary>
    private static void SettleTheCardsButton(Card card, bool shown)
    {
        bool offered = shown && card.OffersRecords;
        if (card.Records.Visible != offered)
        {
            card.Records.Visible = offered;
        }

        if (card.Records.TooltipText != card.RecordsTip)
        {
            card.Records.TooltipText = card.RecordsTip;
        }
    }

    // ---------------------------------------------------------------
    //  The Settings fold — every control the docked panel held, on the card (D377)
    // ---------------------------------------------------------------

    /// <summary>
    /// Build the rows this kind of card can set. Each handler selects the card first, so the
    /// existing "selected" methods act on this card's subject — one rule, not two.
    /// </summary>
    private void BuildSettings(Card card, SimWorld world)
    {
        while (card.Settings.GetChildCount() > 0)
        {
            Node child = card.Settings.GetChild(0);
            card.Settings.RemoveChild(child);
            child.QueueFree();
        }

        while (card.Storage.GetChildCount() > 0)
        {
            Node child = card.Storage.GetChild(0);
            card.Storage.RemoveChild(child);
            child.QueueFree();
        }

        var c = new CardControls();
        card.Controls = c;
        card.SettingsBuiltFor = card.Subject.Kind;
        VBoxContainer body = card.Settings;

        switch (card.Subject.Kind)
        {
            case CardKind.Store:
            {
                // The full-store badge, per building (Joe, D140; a ring until A640).
                (c.FullRow, HFlowContainer fullControls) = InspectorRow(body, Muted("When full:"));
                c.FullMarker = new Button { Text = "Marker: ON" };
                c.FullMarker.Pressed += () => Act(card, ToggleSelectedFullMarker);
                fullControls.AddChild(c.FullMarker);

                // ⭐ ONE CONTROL FOR WHETHER IT TAKES DELIVERIES (Joe, D389): Open takes what the
                // Takes row allows; Closed takes nothing and keeps what it has; Emptying is closed
                // and carried out, and stays Closed when the last armful leaves (D413) until the
                // player opens it. Three
                // exclusive states rather than a switch beside Empty — two switches whose meanings
                // overlap (closed-and-emptying?) is the D139 shape.
                (c.StockingRow, HFlowContainer stockingControls) = InspectorRow(body, Muted("Stocking:"));
                foreach (Stocking state in new[] { Stocking.Open, Stocking.Closed, Stocking.Emptying })
                {
                    Stocking chosen = state;
                    var button = new Button { Text = chosen.ToString(), ToggleMode = true };
                    button.Pressed += () => Act(card, () => SetSelectedStocking(chosen));
                    stockingControls.AddChild(button);
                    c.StockingButtons.Add((chosen, button));
                }

                // ⭐ THE STORAGE LIST (D393, Joe with Foundation's warehouse card: *"add a new
                // line for each item that can go in a warehouse/granary/etc."*). One row per good
                // the kind can hold — chip · name · amount · take/refuse — and the take toggle
                // (Joe, D141) lives ON the row rather than in a Takes: row here, so a good is
                // described in one place (D139: two rows for one good is two ways to say one thing).
                // Every row is the same width whatever it holds: the amount is an `Amount()` cell
                // (D367), so `+12,345` and `—` measure alike.
                // ⭐ IN GROUPS, WITH AN ALL AND A TOGGLE A GROUP (D1272, Joe's Ravenscar: *"the granary window needs an all on/off
                // toggle and logical category grouping with its own on/off toggle for each category"*): the goods' groups, the data
                // file's, the same on every list; a heading's toggle takes or refuses every good of its group this store keeps.
                IReadOnlyList<(string Group, IReadOnlyList<Goods> Goods)> groups = GoodsInGroups(world);
                AddAStorageHead(card, c, "All", groups.SelectMany(g => g.Goods).ToList());
                foreach ((string group, IReadOnlyList<Goods> members) in groups)
                {
                    AddAStorageHead(card, c, group, members);
                    foreach (Goods goods in members)
                    {
                        AddAStorageRow(world, card, c, goods);
                    }
                }

                // How much this counter keeps, per good (Joe, D372) — markets only.
                c.LimitCaption = Muted("Keeps up to:");
                (c.LimitRow, HFlowContainer limitControls) = InspectorRow(body, c.LimitCaption);
                foreach (Goods goods in groups.SelectMany(g => g.Goods)) // D1272: in the groups' order
                {
                    if (!world.GoodsCatalog.StoredBy(goods, StoreKind.Market))
                    {
                        continue;
                    }

                    var cell = new HBoxContainer();
                    cell.AddChild(Body(GoodsName(world, goods)));
                    var amount = new SpinBox
                    {
                        MinValue = 0,
                        MaxValue = 100_000,
                        Step = 10,
                        Editable = true,
                        CustomMinimumSize = new Vector2(74, 0),
                    };
                    var clear = new Button { Text = "clear", Flat = true, Disabled = true };
                    amount.ValueChanged += value => Act(card, () => SetSelectedMarketLimit(goods, (int)value));
                    clear.Pressed += () => Act(card, () => SetSelectedMarketLimit(goods, null));
                    cell.AddChild(amount);
                    cell.AddChild(clear);
                    limitControls.AddChild(cell);
                    c.Limits.Add((goods, cell, amount, clear));
                }

                break;
            }

            case CardKind.Workplace:
            {
                // The stopped badge, per building (D270/D271; a ring until A640).
                c.IdleLabel = Muted(string.Empty);
                (c.IdleRow, HFlowContainer idleControls) = InspectorRow(body, c.IdleLabel);
                c.IdleMarker = new Button { Text = "Marker: ON" };
                c.IdleMarker.Pressed += () => Act(card, ToggleSelectedIdleMarker);
                idleControls.AddChild(c.IdleMarker);

                // The ground brush (D86) and the forester's mode.
                c.GroundLabel = Muted(string.Empty);
                (c.GroundRow, HFlowContainer groundControls) = InspectorRow(body, c.GroundLabel);
                c.GiveGround = new Button { Text = "Give ground" };
                c.GiveGround.Pressed += () => Act(card, () => PaintGroundForSelection(1));
                groundControls.AddChild(c.GiveGround);
                c.TakeBack = new Button { Text = "Take back" };
                c.TakeBack.Pressed += () => Act(card, () => PaintGroundForSelection(-1));
                groundControls.AddChild(c.TakeBack);
                c.Mode = new Button { Text = "Planting: off" };
                c.Mode.Pressed += () => Act(card, ToggleSelectedMode);
                groundControls.AddChild(c.Mode);
                c.GroundNote = Wrapped(Muted(string.Empty));
                c.GroundNote.Visible = false;
                c.GroundRow.AddChild(c.GroundNote);

                // ⭐ What a smithy forges (Joe, D434: "stone as default and a dropdown with the other
                // option(s)"; `tools-and-the-smith.md §9.3`) — the Kept-on dropdown's shape, every
                // tool row a forge makes, best last so stone (the default) reads first.
                c.ForgeLabel = Muted("Forges:");
                (c.ForgeRow, HFlowContainer forgeControls) = InspectorRow(body, c.ForgeLabel);
                c.Forge = new OptionButton { FitToLongestItem = false, SizeFlagsHorizontal = SizeFlags.ExpandFill };
                c.Forge.ItemSelected += index => Act(card, () => SetSelectedForgeGood((int)index));
                OptionButton forgeBox = c.Forge;
                c.Forge.Pressed += () => SeeTheOptions(card, forgeBox); // the new mark on iron tools, until opened (D1306)
                forgeControls.AddChild(c.Forge);

                // ⭐ What a workshop makes (D678, `workshop-and-the-carpenter.md §4.3`) — the Forges: dropdown's twin, every
                // good row with a `made_from`; one item today (handcarts), and the point of building it now is that planks
                // arrive as a row and nothing else.
                c.MakeLabel = Muted("Makes:");
                (c.MakeRow, HFlowContainer makeControls) = InspectorRow(body, c.MakeLabel);
                c.Make = new OptionButton { FitToLongestItem = false, SizeFlagsHorizontal = SizeFlags.ExpandFill };
                c.Make.ItemSelected += index => Act(card, () => SetSelectedMakeGood((int)index));
                makeControls.AddChild(c.Make);

                // ⭐ Which coat a tailor's shop sews (Joe, D1057: *"no auto."*, leather by default; `warm-clothing.md §12.2`) — the
                // Forges: dropdown's shape again, shown only once the village has learned the wool coat (call 8).
                c.SewsLabel = Muted("Sews:");
                (c.SewsRow, HFlowContainer sewsControls) = InspectorRow(body, c.SewsLabel);
                c.Sews = new OptionButton { FitToLongestItem = false, SizeFlagsHorizontal = SizeFlags.ExpandFill };
                c.Sews.ItemSelected += index => Act(card, () => SetSelectedSewsCoat((int)index));
                OptionButton sewsBox = c.Sews;
                c.Sews.Pressed += () => SeeTheOptions(card, sewsBox); // the new mark, until opened (D1300)
                sewsControls.AddChild(c.Sews);

                // ⭐ Which drink a brewery brews (7C, `orchards-bees.md §5.5`) — the Sews: dropdown's shape, shown once there is more
                // than ale to brew (the orchard learned).
                c.BrewsLabel = Muted("Brews:");
                (c.BrewsRow, HFlowContainer brewsControls) = InspectorRow(body, c.BrewsLabel);
                c.Brews = new OptionButton { FitToLongestItem = false, SizeFlagsHorizontal = SizeFlags.ExpandFill };
                c.Brews.ItemSelected += index => Act(card, () => SetSelectedBrews((int)index));
                OptionButton brewsBox = c.Brews;
                c.Brews.Pressed += () => SeeTheOptions(card, brewsBox); // the new mark, until opened (D1300)
                brewsControls.AddChild(c.Brews);

                // ⭐ What a smokehouse smokes (7G, `kitchen.md §5.3`) — the Brews: dropdown's shape, shown once there is more than fish.
                c.SmokesLabel = Muted("Smokes:");
                (c.SmokesRow, HFlowContainer smokesControls) = InspectorRow(body, c.SmokesLabel);
                c.Smokes = new OptionButton { FitToLongestItem = false, SizeFlagsHorizontal = SizeFlags.ExpandFill };
                c.Smokes.ItemSelected += index => Act(card, () => SetSelectedSmokes((int)index));
                OptionButton smokesBox = c.Smokes;
                c.Smokes.Pressed += () => SeeTheOptions(card, smokesBox); // the new mark, until opened (D1300)
                smokesControls.AddChild(c.Smokes);

                // ⭐ What a farm sows (W7, `barley.md §4`; Joe, call 3, D823) — the Makes: dropdown's shape a third time,
                // every crop row, a crop not yet learned greyed with its sentence; the note under it says when a change lands.
                c.GrowsLabel = Muted("Grows:");
                (c.GrowsRow, HFlowContainer growsControls) = InspectorRow(body, c.GrowsLabel);
                c.Grows = new OptionButton { FitToLongestItem = false, SizeFlagsHorizontal = SizeFlags.ExpandFill };
                c.Grows.ItemSelected += index => Act(card, () => SetSelectedGrows((int)index));
                OptionButton growsBox = c.Grows;
                c.Grows.Pressed += () => SeeTheOptions(card, growsBox); // the new mark, until opened (D1300)
                growsControls.AddChild(c.Grows);
                c.GrowsNote = Wrapped(Muted(string.Empty));
                c.GrowsNote.Visible = false;
                c.GrowsRow.AddChild(c.GrowsNote);

                // The build queue, for a site.
                c.QueueLabel = Muted("Build queue:");
                (c.QueueRow, HFlowContainer queueControls) = InspectorRow(body, c.QueueLabel);
                var sooner = new Button { Text = "▲ Sooner" };
                sooner.Pressed += () => Act(card, () => MoveSelectedInQueue(-1));
                queueControls.AddChild(sooner);
                var later = new Button { Text = "▼ Later" };
                later.Pressed += () => Act(card, () => MoveSelectedInQueue(+1));
                queueControls.AddChild(later);
                // What the post's orders will do (D596); the orders are its window, opened from the card (D597).
                c.PostNote = Muted(string.Empty);
                (c.PostRow, _) = InspectorRow(body, c.PostNote);

                // ⭐ The barn's fence (D599, `livestock.md §0.2`): one button, its words the fence's state.
                c.FenceLabel = Muted(string.Empty);
                (c.FenceRow, HFlowContainer fenceControls) = InspectorRow(body, c.FenceLabel);
                c.FenceButton = new Button { Text = "Fence the pasture" };
                c.FenceButton.Pressed += () => Act(card, () => FenceOrTakeDown(card));
                fenceControls.AddChild(c.FenceButton);
                c.FenceNote = Wrapped(Muted(string.Empty));
                c.FenceNote.Visible = false;
                c.FenceRow.AddChild(c.FenceNote);

                // ⭐ W10 (`warm-clothing.md §5.1`; call 3): what the barn keeps — picked while it holds no head. A button an animal
                // row, so a third kind is a third button. (Its ask of the boats went in D1046: beasts are ordered at the post.)
                (c.HerdKindRow, HFlowContainer kindControls) = InspectorRow(body, Muted("Keep:"));
                for (int kind = 0; kind < _loop.World.Config.Animals.Count; kind++)
                {
                    int picked = kind;
                    var keep = new Button { Text = _loop.World.Config.Animals[kind].Plural, ToggleMode = true };
                    keep.Pressed += () => Act(card, () => PickTheHerd(card, picked));
                    kindControls.AddChild(keep);
                    c.HerdKindButtons.Add(keep);
                }

                c.HerdKindNote = Wrapped(Muted(string.Empty));
                c.HerdKindNote.Visible = false;
                c.HerdKindRow.AddChild(c.HerdKindNote);
                break;
            }

            // ⭐ KEEP THIS HOUSE AS IT IS (`house-tiers.md §4.5`, D723; Joe: *"'auto upgrade tier' tickbox on each home's
            // card?"*): the rebuilds pass it over, and the builders still mend it.
            case CardKind.Household:
            {
                c.KeepHouse = new CheckBox
                {
                    Text = "Keep this house as it is",
                    TooltipText = "Ticked, the builders pass this house over when they rebuild the older homes, and mend it as "
                        + "it is. It stays with the house if another family moves in.",
                };
                c.KeepHouse.Toggled += on => Act(card, () =>
                {
                    if (_loop.World.FindHousehold(card.Subject.Id) is Household home)
                    {
                        _loop.World.SetKeepsItsHouse(home, on);
                    }
                });
                body.AddChild(c.KeepHouse);
                break;
            }

            // ⭐ LETTERS TO KIN, ON AND OFF (Joe's addition 2, D865; `library-borrowing.md §5.4a`) — the village's switch, on
            // every library's card, in the full-store marker's shape. Off: nobody fetches paper and no kin come.
            case CardKind.Library:
            {
                (c.LettersRow, HFlowContainer lettersControls) = InspectorRow(body, Muted("Kin up the valley:"));
                c.Letters = new Button
                {
                    Text = "Letters to kin: ON",
                    TooltipText = "On, a home within the library's walk writes to kin in the lowlands while it has a spare bed, "
                        + "and a relative comes when the village has food to spare. Off, nobody writes and nobody comes — for "
                        + "every library: a family writes to its kin, not to a building.",
                };
                c.Letters.Pressed += () => Act(card, () => _loop.World.LettersEnabled = !_loop.World.LettersEnabled);
                lettersControls.AddChild(c.Letters);
                break;
            }

            default:
                break;
        }

        // ⭐ THE ROOF (7H, `materials.md §5.5`, call 7) — on every card whose building may burn, one button a roof good, each re-roofing it
        // in that good. Hidden until the village makes one (`ShowTheRoof`).
        if (card.Subject.Kind is CardKind.Store or CardKind.Workplace or CardKind.Household or CardKind.Library)
        {
            c.RoofLine = Wrapped(Muted(string.Empty));
            (c.RoofRow, HFlowContainer roofControls) = InspectorRow(body, Muted("Roof:"));
            c.RoofRow.AddChild(c.RoofLine);
            c.RoofRow.MoveChild(c.RoofLine, 1);
            for (int id = 0; id < world.GoodsCatalog.Count; id++)
            {
                if (world.GoodsCatalog[id] is not { Roof: true })
                {
                    continue;
                }

                Goods roof = (Goods)id;
                var button = new Button
                {
                    TooltipText = $"The builders roof it in {world.GoodsCatalog.NameOf(roof)}, carried from the stores — and then "
                        + $"{world.WhatTheRoofDoes(roof)}.",
                };
                button.Pressed += () => Act(card, () => Warn(RoofTheSubject(card, roof)));
                roofControls.AddChild(button);
                c.RoofButtons.Add((roof, button));
            }
        }

        // ⭐ THE HEARTH (`materials.md §13.2`) — on a house's card, one button: a brick hearth built, and a third less firewood a winter.
        if (card.Subject.Kind == CardKind.Household)
        {
            c.HearthLine = Wrapped(Muted(string.Empty));
            (c.HearthRow, HFlowContainer hearthControls) = InspectorRow(body, Muted("Hearth:"));
            c.HearthRow.AddChild(c.HearthLine);
            c.HearthRow.MoveChild(c.HearthLine, 1);
            c.HearthButton = new Button
            {
                Text = $"Build a brick hearth ({world.Config.HearthBricks} bricks)",
                TooltipText = $"The builders build a brick hearth, of {world.Config.HearthBricks} bricks carried from the stores — and then "
                    + $"the house burns {world.Config.HearthSavesPercent}% less firewood a winter.",
            };
            c.HearthButton.Pressed += () => Act(card, () => Warn(_loop.World.FindHousehold(card.Subject.Id) is Household home
                ? _loop.World.BuildAHearth(home)
                : PlacementVerdict.No("There is no house here.")));
            hearthControls.AddChild(c.HearthButton);
        }

        card.SettingsToggle.Visible = card.Settings.GetChildCount() > 0;
    }

    /// <summary>The site and the kind fire knows a card's building by (7H) — null for a card whose subject is no building that may burn.</summary>
    private (GridPos Site, BuildingKind Kind)? RoofSiteOf(SimWorld world, Card card) => card.Subject.Kind switch
    {
        CardKind.Store when StoreOf(card) is StoreBuilding store && world.BuildingKindOf(store) is BuildingKind kind => (store.Tile, kind),
        CardKind.Workplace when world.FindWorkplace(card.Subject.Id) is { IsSite: false } place && world.BuildingKindOf(place) is BuildingKind kind
            => (place.Tile, kind),
        CardKind.Household when world.FindHousehold(card.Subject.Id) is Household home && world.FireSiteOf(home) is GridPos at
            => (at, BuildingKind.Home),
        CardKind.Library when LibraryOf(card.Subject) is Library library => (library.Tile, library.Kind),
        _ => null,
    };

    /// <summary>A roof button pressed (7H): the card's building re-roofed in that good — the sim's verdict, said if it refuses.</summary>
    private PlacementVerdict RoofTheSubject(Card card, Goods roof) =>
        RoofSiteOf(_loop.World, card) is (GridPos site, BuildingKind kind)
            ? _loop.World.Reroof(site, kind, roof)
            : PlacementVerdict.No("There is nothing here to roof.");

    /// <summary>
    /// The <i>Roof:</i> row as the building stands (7H): its line — thatched and would burn, being roofed, roofed and never burns — and a
    /// button for each roof good it may be roofed in now. Hidden until the village makes a roof good, so a village before the mason's yard
    /// or the kiln reads its cards as it always did.
    /// </summary>
    private static void ShowTheRoof(SimWorld world, Card card, (GridPos Site, BuildingKind Kind)? at)
    {
        CardControls c = card.Controls;
        if (c.RoofRow is null || c.RoofLine is null)
        {
            return;
        }

        string? line = at is (GridPos site, BuildingKind kind) && (world.KnowsOfARoof() || world.RoofAt(site, kind) is not null)
            ? world.RoofLineAt(site, kind)
            : null;
        c.RoofRow.Visible = line is not null;
        if (line is null)
        {
            return;
        }

        c.RoofLine.Text = line;
        (GridPos where, BuildingKind what) = at!.Value;
        IReadOnlyList<Goods> offered = world.RoofingFor(where, what);
        foreach ((Goods roof, Button button) in c.RoofButtons)
        {
            button.Visible = offered.Contains(roof);
            int cost = world.ReroofCostAt(where, what);
            button.Text = $"Roof in {world.GoodsCatalog.NameOf(roof)} ({cost})";
        }

        // A house's fold is shown for the roof alone, before the cottage (D723's row).
        if (card.Subject.Kind == CardKind.Household)
        {
            card.SettingsToggle.Visible = true;
            card.Settings.Visible = card.SettingsToggle.ButtonPressed;
        }
    }

    /// <summary>Select the card so the "selected" handlers act on its subject, then act.</summary>
    private void Act(Card card, System.Action action)
    {
        SelectCard(card);
        action();
        RefreshCards(_loop.World);
    }

    /// <summary>Write the fold's rows for the subject as it stands — the docked panel's refresh, per card.</summary>
    private void ShowSettings(SimWorld world, Card card)
    {
        CardControls c = card.Controls;
        switch (card.Subject.Kind)
        {
            case CardKind.Store when StoreOf(card) is StoreBuilding store:
                c.FullRow!.Visible = true;
                c.FullMarker!.Text = _map.FullMarkerShownFor(store.Id) ? "Marker: ON" : "Marker: off";
                c.StockingRow!.Visible = true;
                foreach ((Stocking state, Button button) in c.StockingButtons)
                {
                    button.ButtonPressed = store.Stocking == state;
                }

                // ⚠️ `PlayerAllows`, not `Accepts` (D389): the take toggle is WHAT KINDS, and it read
                // as all-off while the store was emptying because `Accepts` folds the stocking in.
                // A refused good is dimmed and its amount still shown — a store holding what it no
                // longer takes is exactly the state the player wants to see.
                foreach ((Goods goods, HBoxContainer row, Label name, Label amount, Button take) in c.Storage)
                {
                    // ⭐ Not a good the village has not learned (D502) — unless this store holds some:
                    // what is in a store is always shown (legibility over surprise). ⚠️ Even a good its kind cannot keep
                    // (D1256): the cart's founders' chest is remedies, and Joe's card read *"9 left to carry out"* over a
                    // list of dashes because the row asked `CanEverHold` first. Such a row has no take toggle to offer.
                    int held = store.Store[goods];
                    bool keeps = store.CanEverHold(goods);
                    bool holdable = StorageRowShows(store, goods);
                    row.Visible = holdable;
                    if (!holdable)
                    {
                        continue;
                    }

                    take.Disabled = !keeps;
                    if (!keeps)
                    {
                        amount.Text = held.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
                        take.ButtonPressed = false;
                        take.Text = "·";
                        take.TooltipText = $"{GoodsName(world, goods)} is not kept here — nothing more comes in";
                        UiLook.Tint(name, UiLook.Text);
                        UiLook.Tint(amount, UiLook.Text);
                        continue;
                    }

                    bool allowed = store.PlayerAllows(goods);
                    amount.Text = held.ToString("N0", System.Globalization.CultureInfo.InvariantCulture); // none reads a dimmed 0, so a dash means only "some" (finding 9, D1290)
                    take.ButtonPressed = allowed;
                    take.Text = allowed ? "✓" : "✕";
                    take.TooltipText = allowed ? $"takes {GoodsName(world, goods)} — click to refuse" : $"refuses {GoodsName(world, goods)} — click to take";
                    Color tone = allowed && held > 0 ? UiLook.Text : UiLook.Faint;
                    UiLook.Tint(name, tone);
                    UiLook.Tint(amount, tone);
                }

                ShowTheStorageHeads(world, store, c);

                c.LimitRow!.Visible = store.Kind == StoreKind.Market;
                if (store.Kind == StoreKind.Market)
                {
                    WriteTheMarketLimits(
                        c,
                        store.KeptInAll,
                        store.Store.Capacity,
                        world.Config.MarketStartingLimit,
                        goods => new MarketLimitFacts(
                            store.CanEverHold(goods) && GoodKnown(goods),
                            world.MarketStockLimit(store, goods),
                            store.MostItMayKeep(goods),
                            store.Limits.For(goods) is not null));
                }

                break;

            case CardKind.Workplace when world.FindWorkplace(card.Subject.Id) is Workplace place:
            {
                bool built = !place.IsSite;
                c.IdleRow!.Visible = built;
                if (built)
                {
                    // ⭐ THE FOLD SPEAKS OF THE MARKER, NEVER OF THE WORK (the screens review, finding 2, D1286): it read
                    // "chapel 1 is working." under "No priest — the chapel holds no services", and the woodcutter's stop twice.
                    // The card's status line says how the work goes; this row says only what the map's badge will do.
                    c.IdleLabel!.Text = world.IdleReasonOf(place, world.KeptPlan) is not IdleReason why ? "If it stops, the map shows a badge over it while its marker is on."
                        : _map.BadgeTicked(why.Kind) ? "Stopped. The map shows its badge while its marker is on."
                        : "Stopped. Its badge is turned off in Settings.";
                    c.IdleMarker!.Text = _map.IdleMarkerShownFor(place.Id) ? "Marker: ON" : "Marker: off";
                }

                bool keepsGround = built && SimWorld.KeepsWorkGround(place.Kind);
                c.GroundRow!.Visible = keepsGround;
                c.GroundNote!.Visible = false;
                if (keepsGround)
                {
                    int tiles = world.Zones.WorkGroundTiles(place.Id);
                    int allowance = world.WorkGroundAllowanceFor(place);

                    // ⭐ A QUARRY OR A MINE CLAIMS ITS SEAM (D613): nothing to paint, so no brush — the card says what it works.
                    string? claim = world.SayTheClaim(place);
                    c.GiveGround!.Visible = c.TakeBack!.Visible = GroundIsPaintedFor(place.Kind, world);
                    c.GroundLabel!.Text = claim
                        ?? (place.WorkerIds.Count == 0
                            ? $"Ground — {tiles} tiles, nobody working it:"
                            : $"Ground — {tiles} tiles, enough hands for {allowance}:");
                    if (world.OverstretchedNote(place) is string stretched)
                    {
                        c.GroundNote.Text = stretched;
                        c.GroundNote.Visible = true;
                    }

                    c.Mode!.Visible = place.Kind == JobKind.Forester;
                    if (c.Mode.Visible)
                    {
                        c.Mode.Text = place.Mode != WorkMode.FellAndPlant
                            ? "Felling: off"
                            : world.MayFell(place) ? "Felling: ON" : "Felling: ON — held by the log limit";
                    }
                }

                c.ForgeRow!.Visible = built && place.Kind == JobKind.Smith;
                if (c.ForgeRow.Visible)
                {
                    FillForge(world, c, place);
                }

                c.MakeRow!.Visible = built && place.Kind == JobKind.Carpenter;
                if (c.MakeRow.Visible)
                {
                    FillMake(world, c, place);
                }

                c.SewsRow!.Visible = built && world.CoatsSewnAt(place).Count > 1;
                if (c.SewsRow.Visible)
                {
                    FillSews(world, c, place);
                }

                c.BrewsRow!.Visible = built && world.DrinksBrewedAt(place).Count > 1;
                if (c.BrewsRow.Visible)
                {
                    FillBrews(world, c, place);
                }

                c.SmokesRow!.Visible = built && world.GoodsSmokedAt(place).Count > 1;
                if (c.SmokesRow.Visible)
                {
                    FillSmokes(world, c, place);
                }

                c.GrowsRow!.Visible = built && place.Kind == JobKind.Farmer;
                if (c.GrowsRow.Visible)
                {
                    FillGrows(world, c, place);
                }

                MarkTheNewOptions(world, card, place); // D1300: a learned option not yet opened

                c.QueueRow!.Visible = place.IsSite;
                if (place.IsSite)
                {
                    c.QueueLabel!.Text = $"Build queue — {world.QueuePositionOf(place)} of {world.BuildQueue().Count}:";
                }

                c.FenceRow!.Visible = built && place.Kind == JobKind.Herdsman;
                if (c.FenceRow.Visible)
                {
                    WriteTheFenceRow(c, FenceFactsOf(world, place));
                }

                c.HerdKindRow!.Visible = built && place.Kind == JobKind.Herdsman;
                if (c.HerdKindRow.Visible)
                {
                    WriteTheHerdRows(world, c, place);
                }

                c.PostRow!.Visible = built && place.Kind == JobKind.Merchant;
                if (c.PostRow.Visible)
                {
                    c.PostNote!.Text = world.SayWhatThePostWillDo();
                }

                break;
            }

            // A house's own setting, once there is a house above the cabin to keep it from (D723) — and the fold with it.
            case CardKind.Household when world.FindHousehold(card.Subject.Id) is Household home:
            {
                bool shown = home.HasHome && world.CottageLearned;
                c.KeepHouse!.Visible = shown;
                c.KeepHouse.SetPressedNoSignal(home.KeepsItsHouse);
                card.SettingsToggle.Visible = shown;
                card.Settings.Visible = shown && card.SettingsToggle.ButtonPressed;
                break;
            }

            case CardKind.Library:
                c.LettersRow!.Visible = true;
                c.Letters!.Text = world.LettersEnabled ? "Letters to kin: ON" : "Letters to kin: off";
                break;

            default:
                break;
        }

        ShowTheRoof(world, card, RoofSiteOf(world, card)); // 7H
        ShowTheHearth(world, card); // §13.2
    }

    /// <summary>The <i>Hearth:</i> row as the house stands (§13.2): its line, and the button while one may be built; hidden with nothing to say.</summary>
    private static void ShowTheHearth(SimWorld world, Card card)
    {
        CardControls c = card.Controls;
        if (c.HearthRow is null || c.HearthLine is null || c.HearthButton is null)
        {
            return;
        }

        Household? home = world.FindHousehold(card.Subject.Id);
        string? line = home is null ? null : world.HearthLineOf(home);
        c.HearthRow.Visible = line is not null;
        if (line is null)
        {
            return;
        }

        c.HearthLine.Text = line;
        c.HearthButton.Visible = world.HearthOffered(home!);
        card.SettingsToggle.Visible = true;
        card.Settings.Visible = card.SettingsToggle.ButtonPressed;
    }

    /// <summary>The smithy's dropdown: every tool a forge makes, stone first; the item this smithy is set to selected (D446).</summary>
    private static void FillForge(SimWorld world, CardControls c, Workplace smithy)
    {
        AddForgeItems(world, c);
        int selected = c.ForgeGoods.IndexOf(smithy.ForgeGood);
        if (c.Forge!.Selected != selected)
        {
            c.Forge.Select(selected);
        }
    }

    /// <summary>The dropdown's items, once: every tool row with a recipe, worst first so stone (the default) leads.</summary>
    private static void AddForgeItems(SimWorld world, CardControls c)
    {
        if (c.ForgeGoods.Count == 0)
        {
            foreach (Goods tool in ForgedWorstFirst(world)) // the order the new mark reads too (D1306)
            {
                GoodRow row = world.GoodsCatalog[tool];
                c.Forge!.AddItem(Capitalise(row.Name));
                c.Forge.SetItemTooltip(c.Forge.ItemCount - 1, $"{Capitalise(row.Name)}: {row.ToolUses} uses, {WhatAToolIsWorth(row)}.");
                c.ForgeGoods.Add(tool);
            }
        }
    }

    /// <summary>The workshop's dropdown: every good a carpenter has a recipe for, in row order; the item this workshop is set to selected (D678).</summary>
    private static void FillMake(SimWorld world, CardControls c, Workplace workshop)
    {
        AddMakeItems(world, c);
        int selected = c.MakeGoods.IndexOf(workshop.MakeGood);
        if (c.Make!.Selected != selected)
        {
            c.Make.Select(selected);
        }
    }

    /// <summary>
    /// The farm's dropdown (W7): every crop row, the one this farm sows selected, a crop not yet learned greyed with its
    /// sentence as the tooltip; and the note when the field standing is not what the farm will sow next spring.
    /// </summary>
    /// <summary>
    /// ⭐ A crop with its own dry-year rate says so on its row (7D, `fields-garden.md §4`; Joe's call 2, D1241): <i>"It stands a dry
    /// year better: 25% of it beyond water withers, not 50%."</i> Empty for a crop at the field's own rate.
    /// </summary>
    private static string HardierInADryYear(SimWorld world, CropRow row)
    {
        int own = world.WithersPercentOf((byte)row.Id), field = world.Config.DroughtWithersPercent;
        return own == field ? string.Empty
            : own < field ? $" It stands a dry year better: {own}% of it beyond water withers, not {field}%."
            : $" A dry year is harder on it: {own}% of it beyond water withers, not {field}%.";
    }

    private static void FillGrows(SimWorld world, CardControls c, Workplace farm)
    {
        // ⭐ A farm's crops are its fields', an orchard's its trees' (7C): the list is refilled when the card moves from one to the other.
        bool orchard = SimWorld.IsOrchard(farm);
        if (c.GrowsCrops.Count == 0 || c.GrowsOrchard != orchard)
        {
            c.Grows!.Clear();
            c.GrowsCrops.Clear();
            c.GrowsOrchard = orchard;
            for (int id = 1; id < world.Crops.Count; id++)
            {
                if (world.Crops[id] is CropRow row && row.IsTree == orchard)
                {
                    c.Grows.AddItem(Capitalise(row.Name));
                    c.GrowsCrops.Add(id);
                }
            }
        }

        // Greyed while the village cannot sow it — re-asked each fill, since a forager's find lights it mid-game.
        for (int i = 0; i < c.GrowsCrops.Count; i++)
        {
            CropRow row = world.Crops[c.GrowsCrops[i]]!;
            string? why = world.WhyCannotGrow(c.GrowsCrops[i]);
            string text = why is null ? Capitalise(row.Name) : $"{Capitalise(row.Name)} (not known yet)";
            if (c.Grows!.GetItemText(i) != text)
            {
                c.Grows.SetItemText(i, text);
            }

            c.Grows.SetItemDisabled(i, why is not null);
            c.Grows.SetItemTooltip(i, why ?? (row.IsTree
                ? $"{Capitalise(row.Name)}: trees planted once, in spring; they bear from {row.BearsAfterYears} years on and are picked each autumn."
                : $"{Capitalise(row.Name)}: sown in spring, reaped in autumn; it yields {world.GoodsCatalog.NameOf(row.Yields)}."
                  + HardierInADryYear(world, row)));
        }

        int selected = c.GrowsCrops.IndexOf(farm.Grows);
        if (c.Grows!.Selected != selected)
        {
            c.Grows.Select(selected);
        }

        string? note = GrowsNoteFor(world, farm);
        c.GrowsNote!.Visible = note is not null;
        if (note is not null && c.GrowsNote.Text != note)
        {
            c.GrowsNote.Text = note;
        }
    }

    /// <summary>
    /// What the farm's card says while the field standing is not what it will sow next (W7, `barley.md §4`) — and, while a dry year
    /// is foretold or under way, how much of its ground lies beyond a well's reach (W8, `drought.md §5.4`).
    /// </summary>
    private static string? GrowsNoteFor(SimWorld world, Workplace farm)
    {
        string? sows = world.CropStandingAt(farm) is int standing && standing != farm.Grows
            && world.Crops[standing] is CropRow now && world.Crops[farm.Grows] is CropRow next
                ? $"Sows {next.Name} from next spring — this year's {now.Name} is still in the ground."
                : null;
        string? dry = world.DryYearLineFor(farm) ?? world.BlightLineFor(farm); // never both: call 6 (D1016)

        // ⭐ An orchard's trees and when they bear, and the bees' share where they reach (7C, `orchards-bees.md §5.2`, §5.7).
        string? trees = SimWorld.IsOrchard(farm) ? world.SayTheTrees(farm) : null;
        string? bees = world.SayTheBeesOn(farm);
        string[] lines = new[] { trees, sows, dry, bees }.Where(l => l is not null).Select(l => l!).ToArray();
        return lines.Length == 0 ? null : string.Join("\n", lines);
    }

    /// <summary>The brewery's dropdown (7C): the drinks it can be set to, ale first; the one it brews selected. Refilled when the list grows.</summary>
    private static void FillBrews(SimWorld world, CardControls c, Workplace brewery)
    {
        IReadOnlyList<Goods> drinks = world.DrinksBrewedAt(brewery);
        if (!c.BrewsGoods.SequenceEqual(drinks))
        {
            c.Brews!.Clear();
            c.BrewsGoods.Clear();
            foreach (Goods drink in drinks)
            {
                c.Brews.AddItem(Capitalise(world.GoodsCatalog.NameOf(drink)));
                string from = world.GoodsCatalog[drink].BrewedFrom is { Count: > 0 } recipe
                    ? $"{recipe[0].Amount} {world.GoodsCatalog.NameOf(recipe[0].Goods)}"
                    : "its row's own";
                c.Brews.SetItemTooltip(c.Brews.ItemCount - 1,
                    $"{Capitalise(world.GoodsCatalog.NameOf(drink))}: a brew takes {from}. The brewery brews only this, and waits when it has none to hand.");
                c.BrewsGoods.Add(drink);
            }
        }

        int selected = world.DrinkBrewedAt(brewery) is Goods brews ? c.BrewsGoods.IndexOf(brews) : -1;
        if (c.Brews!.Selected != selected)
        {
            c.Brews.Select(selected);
        }
    }

    /// <summary>The smokehouse's dropdown (7G): what it can be set to smoke, fish first; the one it smokes selected. Refilled when it grows.</summary>
    private static void FillSmokes(SimWorld world, CardControls c, Workplace smokehouse)
    {
        IReadOnlyList<Goods> goods = world.GoodsSmokedAt(smokehouse);
        if (!c.SmokesGoods.SequenceEqual(goods))
        {
            c.Smokes!.Clear();
            c.SmokesGoods.Clear();
            foreach (Goods raw in goods)
            {
                c.Smokes.AddItem(Capitalise(world.GoodsCatalog.NameOf(raw)));
                c.Smokes.SetItemTooltip(c.Smokes.ItemCount - 1,
                    $"{Capitalise(world.GoodsCatalog.NameOf(raw))}: the smokehouse smokes only this, and waits when it has none to hand.");
                c.SmokesGoods.Add(raw);
            }
        }

        int selected = world.SmokedAt(smokehouse) is Goods smokes ? c.SmokesGoods.IndexOf(smokes) : -1;
        if (c.Smokes!.Selected != selected)
        {
            c.Smokes.Select(selected);
        }
    }

    /// <summary>The tailor's dropdown (D1057): leather coats, then wool coats; the coat this shop is set to selected.</summary>
    private static void FillSews(SimWorld world, CardControls c, Workplace shop)
    {
        AddSewsItems(world, c);
        int selected = world.CoatSewnAt(shop) is Goods sews ? c.SewsGoods.IndexOf(sews) : -1;
        if (c.Sews!.Selected != selected)
        {
            c.Sews.Select(selected);
        }
    }

    /// <summary>The Sews: dropdown's items, once: the coats least warm first, so the leather (the default) leads — every coat row.</summary>
    private static void AddSewsItems(SimWorld world, CardControls c)
    {
        if (c.SewsGoods.Count == 0)
        {
            IReadOnlyList<Goods> coats = world.GoodsCatalog.CoatsBestFirst;
            for (int i = coats.Count - 1; i >= 0; i--)
            {
                c.Sews!.AddItem(Capitalise(world.GoodsCatalog.ShownNameOf(coats[i])));
                c.Sews.SetItemTooltip(c.Sews.ItemCount - 1,
                    world.GoodsCatalog[coats[i]].SewnFrom is { Count: > 0 } cloth
                        ? $"{Capitalise(world.GoodsCatalog.ShownNameOf(coats[i]))}: {cloth[0].Amount} {world.GoodsCatalog.NameOf(cloth[0].Goods)} each, for the grown. The shop sews only these, and waits when it has none to hand."
                        : $"{Capitalise(world.GoodsCatalog.ShownNameOf(coats[i]))}: for everyone from five — the children's only coat.");
                c.SewsGoods.Add(coats[i]);
            }
        }
    }

    /// <summary>The dropdown's items, once: every good row with a `made_from`, in row order, so the handcart (the default) leads.</summary>
    private static void AddMakeItems(SimWorld world, CardControls c)
    {
        if (c.MakeGoods.Count == 0)
        {
            for (int id = 0; id < world.GoodsCatalog.Count; id++)
            {
                GoodRow row = world.GoodsCatalog[(Goods)id];
                if (row.MadeFrom.Count == 0)
                {
                    continue;
                }

                MaterialCost takes = row.MadeFrom[0];
                c.Make!.AddItem(Capitalise(row.Name));
                c.Make.SetItemTooltip(c.Make.ItemCount - 1, $"{Capitalise(row.Name)}: {takes.Amount} {world.GoodsCatalog.NameOf(takes.Goods)} each.");
                c.MakeGoods.Add((Goods)id);
            }
        }
    }

    /// <summary>
    /// Where a workplace's hands work, as the card's middle number (D404, Joe: *"what does no ground
    /// mean?"*). Only foresters and farms work painted ground (<see cref="SimWorld.KeepsWorkGround"/>);
    /// a forager works a ring round the hut, a hunter the woods within a range, a fisher the water —
    /// and the card said *"no ground"* of all three, which read as a fault.
    /// </summary>
    /// <summary>
    /// Whether a caption fits one of a card's three number cells — the cell derived as the probe
    /// derives it (three ExpandFill cells, six apart, inside the panel's margins), from the card's
    /// fixed width rather than its laid-out size, so the first frame is answered too (D422).
    /// </summary>
    private static bool FitsItsCell(Card card, Label label, string caption)
    {
        float inner = CardWidth - card.Panel.GetThemeStylebox("panel").GetMinimumSize().X;
        float cell = (inner - (2 * 6f)) / 3f;
        float wide = label.GetThemeFont("font").GetStringSize(caption, HorizontalAlignment.Left, -1, label.GetThemeFontSize("font_size")).X;
        return wide <= cell + 1f;
    }

    /// <summary>A workplace's third cell: what its store holds at most — or, with no wall, its seats (D422).</summary>
    private static (string Value, string Key) WallCell(int capacity, int places) =>
        capacity != int.MaxValue
            ? ($"{capacity:N0}", "it holds")
            : ($"{places}", places == 1 ? "seat" : "seats");

    /// <summary>
    /// A buffer's goods for a card cell — <b>as many as fit, largest first</b>, the rest folded into
    /// <em>others</em>, and never less than the largest (D422, Joe: the lodge should say *"10 meat · 8
    /// leather"*). <paramref name="fits"/> measures a caption against the cell, so a long modded name
    /// folds instead of clipping.
    /// </summary>
    internal static (string Amounts, string Names) WhatItHolds(SimWorld world, Stockpile store, Func<string, bool> fits)
    {
        var held = new List<(Goods Goods, int Amount)>();
        for (int g = 0; g < world.GoodsCatalog.Count; g++)
        {
            if (store[(Goods)g] > 0)
            {
                held.Add(((Goods)g, store[(Goods)g]));
            }
        }

        if (held.Count == 0)
        {
            return ("0", "held here");
        }

        // Largest first; a tie keeps catalogue order, so the card never flickers between two.
        held.Sort((a, b) => a.Amount != b.Amount ? b.Amount.CompareTo(a.Amount) : a.Goods.CompareTo(b.Goods));

        // Two names at most — a third of a card holds no more — then one and "others", then the
        // largest alone with a count of the rest.
        for (int named = Math.Min(2, held.Count); named >= 1; named--)
        {
            var amounts = new List<string>();
            var names = new List<string>();
            int rest = 0;
            for (int i = 0; i < held.Count; i++)
            {
                if (i < named)
                {
                    amounts.Add($"{held[i].Amount:N0}");
                    names.Add(world.GoodsCatalog.NameOf(held[i].Goods));
                }
                else
                {
                    rest += held[i].Amount;
                }
            }

            if (rest > 0)
            {
                amounts.Add($"{rest:N0}");
                names.Add("others");
            }

            string caption = string.Join(" · ", names);
            if (fits(caption))
            {
                return (string.Join(" · ", amounts), caption);
            }
        }

        int total = 0;
        foreach ((Goods _, int amount) in held)
        {
            total += amount;
        }

        string first = world.GoodsCatalog.NameOf(held[0].Goods);
        return ($"{total:N0}", held.Count > 1 ? $"{first} +{held.Count - 1}" : first);
    }

    /// <summary>
    /// A farm's trees still to clear — asked of the sim only when the terrain or the zones have
    /// moved since (CLAUDE.md: nothing derivable is rebuilt per frame; the two counters are
    /// the cheapest honest answer to "has this changed?").
    /// </summary>
    private int TreesToClear(SimWorld world, Workplace farm)
    {
        if (_treesToClear.TryGetValue(farm.Id, out (int Terrain, int Zones, int Trees) seen)
            && seen.Terrain == world.TerrainGeneration && seen.Zones == world.Zones.Edits)
        {
            return seen.Trees;
        }

        int trees = world.TreesToClearOn(farm);
        _treesToClear[farm.Id] = (world.TerrainGeneration, world.Zones.Edits, trees);
        return trees;
    }

    /// <summary>Each farm's last count, and the two counters it was counted at.</summary>
    private readonly Dictionary<int, (int Terrain, int Zones, int Trees)> _treesToClear = new();

    private static (string Value, string Key) WhereItWorks(JobKind kind, int ground, int ring, int huntingRange, int toClear)
    {
        if (SimWorld.KeepsWorkGround(kind))
        {
            // ⭐ A farm's trees, said where its ground is (B4, D491): the field outline covers them
            // from the stroke, and this is why some of it is not field yet. ⚠️ Just "3 to clear":
            // measured by the cards probe, "tiles · 999 to clear" clips the 81px cell and of six
            // wordings only this one fits at three digits.
            return ground <= 0 ? ("—", "no ground painted")
                : toClear > 0 ? ($"{ground}", $"{toClear} to clear")
                : ($"{ground}", "tiles of ground");
        }

        if (ring > 0)
        {
            return ($"{ring}", "tiles round it");
        }

        if (kind == JobKind.Hunter)
        {
            return ($"{huntingRange}", "tiles of range");
        }

        return kind == JobKind.Fisher ? ("—", "the water") : ("—", "at the building");
    }

    private bool ShowStore(SimWorld world, Card card, StoreBuilding store)
    {
        Title(card, store.Name, renamable: true);
        Wear(card, world.WearOf(store), world.Config);
        FireOverWear(card, world.FireLineAt(store.Tile));
        if (store.Kind == StoreKind.Cart)
        {
            // ⭐ Never built, so never established (`the-cards.md §6`, D784): it came with them.
            card.Established.Visible = true;
            card.Established.Text = CameWithTheFounders;
        }

        DoorLine(card, world.SayWhereTheDoorIs(world.DoorOf(store)));
        MovingLine(card, world, store.Tile);

        int used = store.Store.Capacity - store.Store.FreeSpace;

        // ⭐ The founders' remedy chest rides in the cart (W6, D990) — its line once health is shown. ⭐ And whenever the cart is
        // closed or emptying, what the chest does to that (D1256): it stays, and goes with the cart if the cart is pulled down.
        string chest = store.Kind != StoreKind.Cart ? string.Empty
            : world.SayTheChestStays(store) is string stays ? " " + stays
            : world.SayTheFoundersChest() is string said ? " " + said
            : string.Empty;
        if (store.Emptying)
        {
            Status(card, working: false, $"Being emptied — {store.Cargo} left to carry out; open again when it is.{chest}");
        }
        else if (store.Stocking == Stocking.Closed)
        {
            Status(card, working: false, $"Closed to deliveries — holds {used.Grouped()}; households still fetch from it.{chest}");
        }
        else if (store.Store.IsFull)
        {
            Status(card, working: false, $"Full — {used.Grouped()} of {store.Store.Capacity.Grouped()}. Nothing more fits until something leaves.{chest}");
        }
        else
        {
            Status(card, working: true, $"{used.Grouped()} of {store.Store.Capacity.Grouped()} used.{chest}"); // grouped, as every count is (finding 24, D1290)
        }

        // ⭐ A market's marketers and a stall's keeper, as the school's teachers (Joe's play note 12, D895).
        card.WorkersRow.Visible = false;
        if (StaffedBy(world, store) is Workplace staffed)
        {
            ShowTheWorkersRow(world, card, staffed, boundedBySeats: true);
        }

        card.PeopleScroll.Visible = false;

        // ⭐ EVERY GOOD IT CAN HOLD, ON ITS OWN LINE (D393) — in place of the three biggest heaps.
        // Joe, at a warehouse reading *714 used* over three numbers that summed to 660: *"I'm not
        // sure where the iron is being stored."* It was there; the card named three of five. The
        // rows are filled with the settings (`ShowSettings`), because the take toggle is theirs.
        card.Numbers.Visible = false;
        card.Storage.Visible = true;

        card.Portrait.Show(
            VillageMap.ColourOf(store.Kind), store.ExtentWidth * 0.8f, store.ExtentHeight * 0.8f, store.Facing.Raw,
            _map.FullBadgeOf(store)?.Badge);
        card.Portrait.Paint(_map, store.Position);
        card.Caption.Text = $"{SimWorld.WithArticle(store.Kind.ToString().ToLowerInvariant())} · badge when full: {(_map.FullMarkerShownFor(store.Id) ? "on" : "off")}";
        return true;
    }

    private bool ShowWorkplace(SimWorld world, Card card, Workplace place)
    {
        Title(card, place.Name, renamable: true);
        card.Numbers.Visible = true;
        card.Storage.Visible = false;

        // A site takes the door of what it raises (`doors.md §4.1`), so it says where that door will be.
        DoorLine(card, world.SayWhereTheDoorIs(world.DoorOf(place)));
        if (!place.IsSite)
        {
            MovingLine(card, world, place.Tile);
            WriteTheMark(world, card, place);
            WriteTheHistory(world, card, place);
        }

        if (place.Construction is { IsFinished: false } site)
        {
            // ⭐ EVERY MATERIAL, NOT JUST THE LOGS (Joe, year 114: a lodge read *40/40 logs* while its
            // builder said *"still wants 5 stone, and nowhere within reach has any"* — the card showed
            // a site fully supplied). The status names what is missing, in the sim's own words
            // (`DescribeWhatIsMissing`), so a clipped number cell can never hide it.
            // ⭐ A repair says it is one (D556): the builders are mending something that stands, not raising it.
            // And a house's rebuild (D721): the family lives in the old house while the new one goes up over it.
            string doing = site.Repairing ? "Being repaired" : site.RebuildsHome || site.RebuildsChapel ? "Being rebuilt" : "Being built";
            string queued = $"{doing} — {Ordinal(world.QueuePositionOf(place))} in the queue";
            Status(card, working: false, site.HasMaterials
                ? queued + "."
                : $"{queued} · still wants {site.DescribeWhatIsMissing(world.GoodsCatalog)}.");
            card.WorkersRow.Visible = false;
            var have = new List<string>();
            var names = new List<string>();
            foreach (MaterialCost material in site.Recipe.Materials)
            {
                have.Add($"{site.Delivered(material.Goods)}/{material.Amount}");
                names.Add(world.GoodsCatalog.NameOf(material.Goods));
            }

            Number(card, 0, string.Join(" · ", have), string.Join(" · ", names));
            Number(card, 1, $"{site.WorkDone}/{site.Recipe.WorkTicks}", "work");
            Number(card, 2, $"{world.BuildQueue().Count}", "sites queued");
        }
        else
        {
            Wear(card, world.WearOf(place), world.Config, isACemetery: place.Kind == JobKind.Groundskeeper);
            FireOverWear(card, world.FireLineAt(place.Tile));

            // ⭐ The market's or the post's handcart (`handcart.md §13.5`): the household card's line, one owner over.
            CartLine(card, place.IsACartOwner ? WorksCartSentence(world, place) : null);

            // ⭐ A BUFFER THE HANDS CANNOT KEEP UP WITH SAYS SO (D394): Joe's lodge held 2,103 meat
            // — a hunt is 900 in fifteen ticks, a carry is forty — and its card read *Working*.
            // ⭐ AND SO DOES A BUILDING NOBODY IS POSTED AT (D683): the same lodge, a year on, read
            // *Working — 2,184 waiting* with nobody seated, because `IdleNote` is silent for an empty
            // building the village has no use for (D147) and the fallback said *Working*. The sim's
            // sentences, both — `SwollenBufferNote` names the met limit that has the hunters carrying.
            // ⭐ AND THE HIDES (D1004, call 8 — Joe's lodge card said *carrying it in rather than hunting* and never why the
            // leather had stopped): under a met meat row the card says whether its hunters hunt on for the hides and leave the
            // meat, or wait with both rows met — ahead of the swollen buffer's sentence, which names only the meat.
            string? nobody = world.NobodyPostedNote(place, world.KeptPlan);
            string? hides = nobody is null ? world.SecondGoodCardNote(place) : null;
            bool forTheHides = hides is not null && world.KeptWorkingForItsSecondGood(place.Kind);
            string? why = forTheHides ? null : hides ?? world.IdleNote(place, world.KeptPlan) ?? nobody;
            bool swollen = why is null && !forTheHides && world.BufferIsSwollen(place);
            // ⭐ 7E (`wild-split.md §4`): a lodge names its game by ground, a forager's hut its autumn — the sim's sentences.
            string? wild = place.Kind switch
            {
                JobKind.Hunter => world.SayTheGame(place),
                JobKind.Forager => world.SayTheForage(place),
                _ => null,
            };
            Status(card, working: why is null && !swollen,
                forTheHides ? hides! : why ?? (swollen
                    ? world.SwollenBufferNote(place)
                    : $"Working — {place.WorkerIds.Count} of {place.Places} at it."
                        + (world.SayWhichCoat(place) is string coat ? $" {Capitalise(coat)}." : string.Empty)
                        + (wild is not null ? $" {wild}" : string.Empty)
                        + (world.WhichOfItsTwo(place) is string which ? $" {which}" : string.Empty) // 7H: the mason's, the potter's
                        + (world.WhatIsHummedAt(place.Kind) is string hummed ? $" {hummed}" : string.Empty))); // D1324: the song that sticks

            ShowTheWorkersRow(world, card, place, boundedBySeats: false);

            // ⭐ WHAT IT HOLDS, GOOD BY GOOD (D422, Joe's D421 note: the lodge read *"18 of 2,700 hel…"*,
            // meat and hides summed and the caption cut off). The site card's shape — amounts over
            // names, *"10 · 8"* over *"meat · leather"* — read from the store and named by the
            // catalogue, so any workplace with a buffer says it the same way. The wall moved to the
            // third cell (`WallCell`).
            (string amounts, string names) = WhatItHolds(world, place.Store, caption => FitsItsCell(card, card.Keys[0], caption));
            Number(card, 0, amounts, names);
            (string value, string key) reach = WhereItWorks(
                place.Kind,
                world.Zones.WorkGroundTiles(place.Id),
                place.GatheringRadius,
                world.BuildingsCatalog[BuildingKind.HunterLodge]?.HuntingRadius ?? 0,
                place.Kind == JobKind.Farmer ? TreesToClear(world, place) : 0);
            Number(card, 1, reach.value, reach.key);

            // ⚠️ A BUFFER WITH NO WALL HAS NO "OF" (Joe: *"what is the 0 of 2,147,483 representative
            // of?"*). A workplace without a store of its own is `int.MaxValue` wide — a sentinel for
            // "no limit", and trap 115's number printed as if it were a size. Seats were here until
            // D422; the Workers row above already says *"1 / 2"*.
            (string wall, string wallKey) = WallCell(place.Store.Capacity, place.Places);
            Number(card, 2, wall, wallKey);

            // ⭐ THE BARN AND THE POST SAY WHAT THEY ARE FOR (D596) — the sim's sentences, never the view's.
            if (place.Kind == JobKind.Herdsman)
            {
                ShowTheBarn(world, card, place);
            }
            else if (place.Kind == JobKind.Merchant && world.PostStoreOf(place) is StoreBuilding post)
            {
                Status(card, working: world.BoatIsDocked || world.TradeKeep.AnySet || world.TradeBuy.AnySet, world.SayWhenTheBoatIsDue());
                (string atPost, string atPostNames) = WhatItHolds(world, post.Store, caption => FitsItsCell(card, card.Keys[0], caption));
                Number(card, 0, atPost, atPostNames == "held here" ? "at the post" : atPostNames);
                Number(card, 1, $"{OrdersSet(world.TradeKeep, world)} · {OrdersSet(world.TradeBuy, world)}", "sell · buy");
                Number(card, 2, $"{world.BoatsEverCame}", "boats came");

                // ⭐ The orders are the post's window (D597, Joe: "way too long… multiple columns"); the hall's records
                // button is the card's one button, so it is this card's too.
                card.Records.Text = "Open the post's window";
                card.OffersRecords = true;
            }
            else if (place.Kind == JobKind.TavernKeeper)
            {
                // ⭐ THE TAVERN SAYS WHETHER IT IS OPEN, AND WHY NOT (W3, `tavern.md §4` item 4) — one sentence, the sim's —
                // and, open, how many homes it reaches (Joe, playing W3: his stood out of every home's reach and said "Open").
                (bool working, string sentence) = world.SayTheTavern(place);
                Status(card, working, world.SayThePot(place) is string pot ? $"{sentence} {pot}" : sentence); // 7G: the pot
                Number(card, 0, $"{world.GoodsCatalog.DrinkIn(place.Store)}", "cups in"); // any drink (7C)
                Number(card, 1, $"{place.EveningsThisSeason}", "evenings this season");
                if (world.HotMealLearned)
                {
                    Number(card, 2, $"{world.FoodIn(place.Store) / System.Math.Max(1, world.Config.FoodPerMeal)}", "hot meals");
                }
            }
            else if (place.Kind == JobKind.Priest)
            {
                // ⭐ THE CHAPEL (7B, `faith-chapel.md §4` item 2): whether it holds its services and how many homes they reach — the
                // sim's sentence — who leads them, and how many came this season. A chapel, the church known: its one button.
                (bool working, string sentence) = world.SayTheChapel(place);
                Status(card, working, world.WhoLeadsTheServices(place) is string leads ? $"{leads} {sentence}" : sentence);
                Number(card, 0, $"{place.EveningsThisSeason}", "came this season");
                Number(card, 1, $"{world.ReachOfTheChapel(place)}", "tiles' reach");
                WriteTheChurchButton(card, world, place);
            }
            else if (place.Kind == JobKind.Beekeeper)
            {
                // ⭐ THE APIARY (7C, `orchards-bees.md §5.6–§5.7`): whether its hives are tended and what the bees are worth — with the
                // number — the sim's sentence; the honey in its store.
                (bool working, string sentence) = world.SayTheApiary(place);
                Status(card, working, sentence);
                Number(card, 0, $"{place.Store[Goods.Honey]}", "honey in");
            }
            else if (place.Kind == JobKind.Herbalist)
            {
                // ⭐ THE HERBALIST'S HUT (W6 piece 2, `health.md §6.3`): who keeps it and who they are with, the homes too far for a
                // fever's crisis (call 11), the shelf — the sim's sentence, never the view's.
                (bool working, string sentence) = world.SayTheHerbalistsHut(place);
                Status(card, working, sentence);
                Number(card, 0, $"{place.Store[Goods.Remedy]}", "remedies");
                Number(card, 1, $"{place.Store[Goods.Herbs]}", "herbs");
                Number(card, 2, $"{world.HomesTooFarFrom(place)}", "homes too far");
            }
            else if (place.Kind == JobKind.Groundskeeper)
            {
                // ⭐ THE CEMETERY (W4, `cemetery.md §5.3`): how many lie there and how many graves are free, who keeps it, who waits; the
                // names, newest first, each with its stone's words.
                WriteCemeteryCard(card, world, place);
            }
            else if (place.Kind == JobKind.Teacher)
            {
                // ⭐ THE SCHOOL SAYS ITS PLACES (D765, §6: *"14 of 20 places taken"*) — and who waits, and its stove (D764).
                WriteSchoolCard(card, new SchoolFacts(
                    world.SayTheSchool(place), world.SchoolPlacesAt(place) > 0, world.SchoolPupilsAt(place),
                    world.SchoolPlacesAt(place), world.ChildrenWaitingForSchool));
            }
        }

        // The cemetery lists its dead (W4); nothing else on this card lists people.
        card.PeopleScroll.Visible = place is { Kind: JobKind.Groundskeeper, IsSite: false };

        card.Portrait.Show(
            TradeGlyph.ColourOf(place.Kind), place.ExtentWidth * 0.8f, place.ExtentHeight * 0.8f, place.Facing.Raw,
            _map.IdleBadgeOf(world, place)?.Badge);
        card.Portrait.Paint(_map, world, place);
        card.Caption.Text = place.Construction is { Repairing: true } ? "the builders mending it"
            : place.IsSite ? "a building site" : Workers(world, place);
        return true;
    }

    /// <summary>The cemetery's card (W4, D912): the sim's sentence, three numbers, and the names on its stones, newest first.</summary>
    private void WriteCemeteryCard(Card card, SimWorld world, Workplace cemetery)
    {
        (bool kept, string sentence) = world.SayTheCemetery(cemetery);
        Status(card, kept, sentence);
        int graves = world.GravesOf(cemetery);
        int free = world.FreeGraves(cemetery);
        Number(card, 0, $"{graves - free}", "lie here");
        Number(card, 1, $"{free}", free == 1 ? "grave free" : "graves free");
        Number(card, 2, $"{world.Unburied.Count}", "waiting");

        ClearThePeople(card);
        List<Villager> buried = world.GravesLaidIn(cemetery).Where(id => id != 0).Select(id => world.FindVillager(id)!)
            .OrderByDescending(v => v.BuriedAtTick).ThenBy(v => v.Id).ToList();
        foreach (Villager dead in buried)
        {
            var row = new HBoxContainer();

            // ⭐ A name opens their page (`chronicle.md §3.3`, D1146) — the stone's words still in its tooltip.
            var who = new Button
            {
                Text = dead.FullName,
                Flat = true,
                Alignment = HorizontalAlignment.Left,
                SizeFlagsHorizontal = SizeFlags.ExpandFill,
                ClipText = true,
                TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
                TooltipText = world.TheStoneSays(dead),
                FocusMode = Control.FocusModeEnum.None,
                MouseDefaultCursorShape = Control.CursorShape.PointingHand,
            };
            int deadId = dead.Id;
            who.Pressed += () => OpenThePersonPage(deadId);
            row.AddChild(who);
            row.AddChild(Muted($"{dead.AgeYears}"));
            card.People.AddChild(row);
        }

        card.PeopleScroll.CustomMinimumSize = new Vector2(0, RowSize * 1.45f * Mathf.Min(PeopleRowsShown, Mathf.Max(1, buried.Count)));
    }

    /// <summary>What the school's card says (D765) — read from the sim once, written by <see cref="WriteSchoolCard"/>.</summary>
    private readonly record struct SchoolFacts(string Sentence, bool Teaching, int Pupils, int Places, int Waiting);

    private static void WriteSchoolCard(Card card, SchoolFacts f)
    {
        Status(card, working: f.Teaching, f.Sentence);
        Number(card, 1, $"{f.Pupils} / {f.Places}", "pupils · places");
        Number(card, 2, $"{f.Waiting}", f.Waiting == 1 ? "child waiting" : "children waiting");
    }

    /// <summary>
    /// <c>school:</c> — the school's card posed through its writer (<i>"14 of 20 places taken"</i>, fits the card), and a
    /// villager's SCHOOL section on the real world: a graduate's says what school gave her in words (fuller loads at the
    /// shipped size — D207's invisible multiplier is why), and one who never went shows none.
    /// </summary>
    private string TheSchoolIsSaid()
    {
        SimWorld world = _loop.World;
        var faults = new List<string>();

        string sentence = "14 of 20 places taken — 3 children of school age wait for a place. The stove is lit.";
        if (WithAPosedCard(card =>
            {
                WriteSchoolCard(card, new SchoolFacts(sentence, true, 14, 20, 3));
                ForceUpdateTransform();
                return card.Status.Text != sentence ? $"its status reads \"{card.Status.Text}\""
                    : card.Values[1].Text != "14 / 20" ? $"its places read \"{card.Values[1].Text}\""
                    : card.Keys[2].Text != "children waiting" ? $"its waiting reads \"{card.Keys[2].Text}\""
                    : card.Panel.GetCombinedMinimumSize().X > CardWidth + 1f ? $"it widens to {card.Panel.GetCombinedMinimumSize().X:F0}"
                    : null;
            }) is string schoolFault)
        {
            faults.Add("the school's card: " + schoolFault);
        }

        // ⭐ A title and a status start with a capital (the screens review, findings 15 and 18, D1290), and the rename field starts
        // from the name as named — clicking away commits it, so a capitalised title there would rename the building.
        if (WithAPosedCard(card =>
            {
                Title(card, "trading post 1", renamable: true); // a town hall has no number since D1296
                Status(card, working: true, "barn 1 is working.");
                return card.Title.Text != "Trading post 1" ? $"a title reads '{card.Title.Text}'"
                    : card.Named != "trading post 1" ? $"the rename would start from '{card.Named}'"
                    : card.Status.Text != "Barn 1 is working." ? $"a status reads '{card.Status.Text}'"
                    : null;
            }) is string capitalFault)
        {
            faults.Add("the capitals: " + capitalFault);
        }

        Villager? adult = world.Villagers.FirstOrDefault(v => v.Alive && v.CanWork && !v.IsPupil);
        if (adult is null)
        {
            return "[widths] school: ⛔ nobody alive to have been to school";
        }

        int before = adult.SchoolTicks;
        string graduate = string.Empty;
        try
        {
            foreach ((int pose, bool shown) in new[] { (world.Config.SchoolTermTicks, true), (0, false) })
            {
                adult.SchoolTicks = pose;
                OpenCard(new CardSubject(CardKind.Villager, adult.Id));
                Card card = _selectedCard!;
                string said = card.Person.SchoolText.Text;
                if (card.Person.SchoolSection.Visible != shown)
                {
                    faults.Add($"with {pose} ticks at school the SCHOOL section is {(shown ? "hidden" : "shown")}");
                }
                else if (shown && (!said.Contains("at the school", StringComparison.Ordinal)
                    || (world.Config.SchoolCarryPercent > 0 && !said.Contains("fuller load", StringComparison.Ordinal))))
                {
                    faults.Add($"a graduate's card says \"{said}\" — not what school gave her");
                }

                graduate = shown ? said : graduate;
                CloseCard(card);
            }
        }
        finally
        {
            adult.SchoolTicks = before;
        }

        return faults.Count == 0
            ? $"[widths] school: ✅ the school's card reads 14 / 20 places and 3 waiting, and fits; a graduate's card says \"{graduate}\"; one who never went shows no SCHOOL; a card's title and status start with a capital, its rename from the name as named"
            : $"[widths] school: ⛔ {string.Join("; ", faults)}";
    }

    /// <summary>What the barn's card says — read from the sim once, written by <see cref="WriteBarnCard"/>.</summary>
    private readonly record struct BarnFacts(string Sentence, bool Well, int Head, int Room, int Tiles, int Hay, int Days);

    /// <summary>The barn's card (D596): the herd and the hay, in the sim's sentence (`SimWorld.SayTheHerd`).</summary>
    private static void ShowTheBarn(SimWorld world, Card card, Workplace barn)
    {
        int days = world.HayDaysFor(barn) ?? 0;
        bool well = barn.HerdHead > 0
            && (world.Clock.IsWinter
                ? days >= world.Config.DaysPerSeason - world.Clock.DayOfSeason + 1
                : world.HayHeldFor(barn) >= world.WinterHayWanted(barn) || barn.WorkerIds.Count > 0);
        WriteBarnCard(card, new BarnFacts(
            world.SayTheHerd(barn), well, barn.HerdHead, world.PastureFor(barn), world.Zones.WorkGroundTiles(barn.Id),
            world.HayHeldFor(barn), days));
    }

    private static void WriteBarnCard(Card card, BarnFacts f)
    {
        Status(card, working: f.Well, f.Sentence);
        Number(card, 1, $"{f.Head} / {f.Room}", $"head · {f.Tiles} tiles");
        Number(card, 2, $"{f.Hay:N0}", f.Head > 0 ? $"hay · {f.Days} winter days" : "hay");
    }

    /// <summary>What the barn card's fence row says — read from the sim once, written by <see cref="WriteTheFenceRow"/>.</summary>
    private readonly record struct FenceFacts(PastureFenceState State, string Sentence, bool Refused);

    private static FenceFacts FenceFactsOf(SimWorld world, Workplace barn)
    {
        PastureFenceState state = world.FenceStateOf(barn);
        return state switch
        {
            PastureFenceState.Site => new FenceFacts(state, world.FenceSiteOf(barn) is Workplace site
                ? $"The fence is being built — {Ordinal(world.QueuePositionOf(site))} in the builders' queue. The pasture is locked until it is up, or cancelled."
                : "The fence is being built.", false),
            PastureFenceState.Standing => new FenceFacts(state,
                $"Fenced — {barn.FencedTiles.Count} tiles and one gate. To change the pasture, take the fence down: the builders do it, half its logs come back, and the ground is unpainted.",
                false),
            PastureFenceState.ComingDown => new FenceFacts(state, world.FenceDemolitionOf(barn) is Workplace coming
                ? $"Being taken down — {Ordinal(world.QueuePositionOf(coming))} in the builders' queue. It stands, and the pasture stays locked, until they finish."
                : "Being taken down.", false),
            _ => world.WhyNotFence(barn) is string why
                ? new FenceFacts(state, why, true)
                : new FenceFacts(state, world.SayWhatFencingWouldDo(barn) ?? string.Empty, false),
        };
    }

    /// <summary>The fence row from its facts — the button's words follow the state (D599).</summary>
    private static void WriteTheFenceRow(CardControls c, FenceFacts f)
    {
        c.FenceLabel!.Text = f.Sentence;
        c.FenceButton!.Text = f.State switch
        {
            PastureFenceState.Site => "Cancel the fence",
            PastureFenceState.Standing => "Take the fence down",
            PastureFenceState.ComingDown => "Keep the fence",
            _ => "Fence the pasture",
        };
        c.FenceButton.Disabled = f.Refused;
        c.FenceButton.TooltipText = f.Refused ? f.Sentence : string.Empty;
    }

    /// <summary>
    /// The barn's <i>Keep:</i> row (W10): the picked kind pressed (an unpicked barn holding head is cattle, and shows so), every
    /// other kind locked while a herd stands. The status line points at the post's order (D1046).
    /// </summary>
    private static void WriteTheHerdRows(SimWorld world, CardControls c, Workplace barn)
    {
        int keeps = barn.HerdKind ?? (barn.HerdHead > 0 ? 0 : -1);
        for (int kind = 0; kind < c.HerdKindButtons.Count; kind++)
        {
            Button keep = c.HerdKindButtons[kind];
            keep.SetPressedNoSignal(kind == keeps);
            keep.Disabled = barn.HerdHead > 0 && kind != keeps;
            keep.TooltipText = keep.Disabled
                ? $"A barn keeps one kind: this one changes only once its herd is gone. Raise a second barn for {world.Config.Animals[kind].Plural}."
                : $"Keep {world.Config.Animals[kind].Plural} at {barn.Name}.";
        }
    }

    /// <summary>A <i>Keep:</i> button pressed: pick the barn's kind — or say why it cannot change while a herd stands.</summary>
    private void PickTheHerd(Card card, int kind)
    {
        SimWorld world = _loop.World;
        if (world.FindWorkplace(card.Subject.Id) is not Workplace barn || card.Controls.HerdKindNote is not Label note)
        {
            return;
        }

        PlacementVerdict verdict = world.SetHerdKind(barn, kind);
        note.Text = verdict.Allowed ? string.Empty : verdict.Reason;
        note.Visible = !verdict.Allowed;
    }

    /// <summary>The fence button pressed: fence the pasture, or cancel or take its fence down — and say a refusal.</summary>
    private void FenceOrTakeDown(Card card)
    {
        SimWorld world = _loop.World;
        if (world.FindWorkplace(card.Subject.Id) is not Workplace barn || card.Controls.FenceNote is not Label note)
        {
            return;
        }

        PlacementVerdict verdict = world.FenceStateOf(barn) switch
        {
            PastureFenceState.None => world.FenceThePasture(barn),
            PastureFenceState.ComingDown => world.KeepTheFence(barn),
            _ => world.TakeTheFenceDown(barn),
        };
        note.Text = verdict.Allowed ? string.Empty : verdict.Reason;
        note.Visible = !verdict.Allowed;
    }

    /// <summary>How many goods carry an order of this kind.</summary>
    private static int OrdersSet(StockLimits orders, SimWorld world)
    {
        int set = 0;
        for (int g = 0; g < world.GoodsCatalog.Count; g++)
        {
            set += orders.For((Goods)g) is null ? 0 : 1;
        }

        return set;
    }

    private static string Workers(SimWorld world, Workplace place)
    {
        if (place.WorkerIds.Count == 0)
        {
            return "nobody posted here";
        }

        var names = new List<string>(place.WorkerIds.Count);
        for (int i = 0; i < place.WorkerIds.Count && names.Count < 3; i++)
        {
            if (world.FindVillager(place.WorkerIds[i]) is Villager v)
            {
                names.Add(v.Name);
            }
        }

        string list = string.Join(", ", names);
        return place.WorkerIds.Count > 3 ? $"{list} and {place.WorkerIds.Count - 3} more" : list;
    }

    private bool ShowHousehold(SimWorld world, Card card, Household home)
    {
        card.Numbers.Visible = true;
        card.Storage.Visible = false;
        Title(card, $"The {home.Name} household", renamable: true);
        Wear(card, world.WearOf(home), world.Config);
        FireOverWear(card, FireLineFor(world, home));
        DoorLine(card, world.SayWhereTheDoorIs(world.DoorOf(home)));
        CartLine(card, CartSentence(world, home));
        WaterLine(card, WaterSentence(world, home), dry: home.Water <= 0);
        LettersLine(card, world.SayTheHouseholdsLetters(home), amber: home.AnswerWaiting && world.LettersEnabled);

        // ⭐ THE HOUSE ITSELF (`house-tiers.md §6`, D722): its tier, what it burns against a cabin, how long it keeps them
        // without a fire — and, while the builders rebuild it, the bridge's sentence (D704) on the status, which wraps.
        BuildingRow houseRow = world.HomeRowOf(home);
        BuildingRow cabin = world.BuildingsCatalog[BuildingKind.Home] ?? houseRow;
        // ⭐ What it burns is the house's, through its hearth (`materials.md §13.2`): "a wooden cabin with a brick hearth — burns 16…".
        HouseLine(card, home.HomePosition is null ? null
            : HouseSentence(TierWordOf(home.HomeKind, houseRow) + (home.BrickHearth ? " with a brick hearth" : string.Empty),
                world.WinterFirewoodOf(home), cabin.WinterFirewood,
                houseRow.ExposureDaysSheltered > 0 ? houseRow.ExposureDaysSheltered : world.Config.ExposureDaysSheltered,
                isTheCabin: home.HomeKind == BuildingKind.Home && !home.BrickHearth));
        string? rebuilding = world.RebuildOf(home) is Workplace site && site.Construction is { IsFinished: false } plan
            ? RebuildSentence(world, site, plan, $"rebuilt as {TierWordOf(plan.Kind, world.BuildingsCatalog[plan.Kind] ?? houseRow)}").Sentence
            : null;

        int living = world.LivingMembersOf(home);
        int food = world.FoodIn(home.Stockpile);
        int foodTarget = world.TargetFoodFor(home);
        int fuel = home.Stockpile.Firewood;

        // The family's own want — a cottage keeps half a cabin's woodpile (`house-tiers.md §4.3`, D720).
        int fuelTarget = world.FirewoodWantedFor(home);

        if (living == 0)
        {
            Status(card, working: false, home.HomePosition is null ? "Nobody lives here." : "Nobody lives here now. The next couple to pair up will move in.");
        }
        else if (home.HomePosition is null)
        {
            Status(card, working: false, world.TheCart is null ? "No house yet — they sleep where the founding cart stood." : "No house yet — they sleep at the founding cart.");
        }
        else
        {
            int share = foodTarget == 0 ? 100 : food * 100 / foodTarget;
            bool cold = fuel == 0 && !SeasonRules.IsGatherable(world.Clock.Season);

            // ⭐ The shop the family walks to and how far (D744, `phase-5-exit-gate.md §4`) — it said "the market" whichever
            // store they used, and never how far it was.
            string? walk = world.SayTheShopWalk(home);
            string shop = walk ?? "the market";
            Status(
                card,
                working: share > world.Config.RestockEmergencyPercent && !cold,
                cold ? $"Cold — no firewood in the house. Larder at {share}%."
                    : share <= world.Config.RestockEmergencyPercent ? $"Nearly out of food — larder at {share}%; somebody is going {(walk is null ? "for more" : $"to {walk}")}."
                    : home.ToppingUpFood ? $"Fed — larder at {share}%, topping it up from {shop}."
                    : $"Fed and warm — larder at {share}%; they shop at {shop}, when it falls to half.");
        }

        if (rebuilding is not null)
        {
            Status(card, working: UiLook.TintOf(card.Status) == UiLook.Text, $"{card.Status.Text} {rebuilding}");
        }

        // ⭐ THE LONGER WAIT FOR A CHILD (W2 step 4): said on the status while it is contentment holding the next one off.
        if (living > 0 && world.ChildNoteFor(home) is string waiting)
        {
            Status(card, working: UiLook.TintOf(card.Status) == UiLook.Text, $"{card.Status.Text} {waiting}");
        }

        // ⭐ THE KITCHEN GARDEN (7D, `fields-garden.md §5.2`): what it grows and how far it is — a spring unsown said plainly.
        if (world.GardenLineFor(home) is string garden)
        {
            Status(card, working: UiLook.TintOf(card.Status) == UiLook.Text, $"{card.Status.Text} {garden}");
        }

        // ⭐ THE FOUNDERS' CHEST, WHERE IT IS KEPT (D1385, `health.md §7.11e`): the cart down, until a herbalist's hut takes it.
        if (world.SayTheChestIsKeptAt(home) is string chest)
        {
            Status(card, working: UiLook.TintOf(card.Status) == UiLook.Text, $"{card.Status.Text} {chest}");
        }

        // ⭐ ONE OF THEIRS WAITING FOR A GRAVE (W4, `cemetery.md §6.3`): said on the status, once, the oldest of them.
        if (world.WhoOfTheirsWaits(home) is string unburied)
        {
            Status(card, working: UiLook.TintOf(card.Status) == UiLook.Text, $"{card.Status.Text} {unburied}");
        }

        card.WorkersRow.Visible = false;
        Number(card, 0, $"{food}/{foodTarget}", "food");
        Number(card, 1, $"{fuel}/{fuelTarget}", "firewood");
        Number(card, 2, $"{living}", living == 1 ? "person" : "people");

        // The people, scrolling past four (Joe).
        card.PeopleScroll.Visible = true;
        ClearThePeople(card);

        int shown = 0;
        for (int i = 0; i < home.MemberIds.Count; i++)
        {
            if (world.FindVillager(home.MemberIds[i]) is not { Alive: true } member)
            {
                continue;
            }

            shown++;

            var row = new HBoxContainer();
            Label who = Body($"{member.Name}, {member.AgeYears}");
            who.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            who.ClipText = true;
            who.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            Label what = Muted(TradeWordFor(world, member));
            row.AddChild(who);
            row.AddChild(what);
            card.People.AddChild(row);
        }

        // Room for the rows it has, up to four; past four it scrolls (Joe).
        card.PeopleScroll.CustomMinimumSize = new Vector2(0, RowSize * 1.45f * Mathf.Min(PeopleRowsShown, Mathf.Max(1, shown)));

        // ⭐ Each tier its own picture (D722): the map's walls and roof marks, the manor drawn bigger.
        float drawn = VillageMap.DrawnShareOf(home.HomeKind);
        card.Portrait.Show(VillageMap.DwellingColourOf(home.HomeKind), houseRow.ExtentWidth * drawn, houseRow.ExtentHeight * drawn,
            home.HomeFacing.Raw, null, home.HomeKind);
        card.Portrait.Paint(_map, home.HomePosition);

        // ⭐ WHY THE HOUSE IS WHERE IT IS (D386): the chooser's own sentence, in the currency it
        // scored — *"10 tiles to work and 3 to the granary, facing the lane to the south, beside
        // the Ashfords."* Held on the household from the day the site was chosen.
        // ⭐ And a stone house by the family's name (`house-tiers.md §4.8`, D722): *"Ashford Manor — 10 tiles to work…"*.
        string named = world.HouseNameOf(home) ?? "a wooden cabin";
        card.Caption.Text = home.HomePosition is null
            ? "no house"
            : home.WhyHere.Length > 0 ? $"{named} — its plot picked for {home.WhyHere}" : named; // the day it was sited (D1286)
        card.Caption.TooltipText = home.HomePosition is null ? string.Empty : card.Caption.Text;
        return true;
    }

    /// <summary>
    /// A house's tier in words, with its article — <i>"a wooden cabin"</i> for the cabin row (whose own word is "house",
    /// D719), <i>"a stone cottage"</i>, <i>"an insulated manor"</i> off the others' rows.
    /// </summary>
    private static string TierWordOf(BuildingKind kind, BuildingRow row) =>
        kind == BuildingKind.Home ? "a wooden cabin" : SimWorld.WithArticle(row.Name);

    /// <summary>Write the household's house line — or hide it, for a family with no house (D722).</summary>
    private static void HouseLine(Card card, string? said)
    {
        card.House.Visible = said is not null;
        card.House.Text = said ?? string.Empty;
    }

    /// <summary>
    /// <i>"A stone cottage — burns 12 firewood a winter (a cabin burns 24), and keeps them 30 days without a fire."</i>
    /// (`house-tiers.md §6`, §4.8's <i>keeps its warmth</i>, D722). From plain facts, so the probe can pose every tier.
    /// </summary>
    private static string HouseSentence(string tier, int burns, int cabinBurns, int shelteredDays, bool isTheCabin) =>
        $"{Capitalise(tier)} — burns {burns:N0} firewood a winter{(isTheCabin ? string.Empty : $" (a cabin burns {cabinBurns:N0})")}, "
        + $"and keeps them {shelteredDays:N0} days without a fire.";

    /// <summary>
    /// A person's card (D431): who they are, what they are doing now, then WORK · TOOL · NEEDS ·
    /// SKILLS and three jumps — Joe, with Foundation's villager panel: <i>"a UX nightmare. copy off
    /// screen, no real hierarchy of information. nothing about tools."</i>
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>The banner is the person, now; the workplace's reason sits under WORK.</b> The status
    /// line used to be <see cref="Villager.WorkNote"/> — a building's sentence (<i>"forester's hut 1
    /// has stopped felling…"</i>) in the person's headline. It is <see cref="Villager.DescribeState"/>
    /// now, amber while hungry or while there is a note, and the note is read beside the job.
    /// </para>
    /// <para>
    /// ⛔ <b>Nothing here clips</b>: every sentence wraps, and the probe's <c>villager card:</c> line
    /// fails if a label on this card is set to trim.
    /// </para>
    /// </remarks>
    /// <summary>The card's <i>"everyone free to pair is kin"</i>, by villager, for the tick it was asked on.</summary>
    private readonly Dictionary<int, string?> _partnerNotes = new();

    private ulong _partnerNotesTick = ulong.MaxValue;

    /// <summary>
    /// ⛔ ASKED ONCE A TICK, NOT ONCE A FRAME (CLAUDE.md's rule): the answer walks the village's free villagers and their
    /// grandparents, and it can only change when the sim steps — so it is kept for the tick, a card's every frame reading it.
    /// </summary>
    private string? PartnerNoteFor(SimWorld world, Villager villager)
    {
        if (_partnerNotesTick != world.Tick)
        {
            _partnerNotes.Clear();
            _partnerNotesTick = world.Tick;
        }

        if (!_partnerNotes.TryGetValue(villager.Id, out string? note))
        {
            note = world.PartnerNoteFor(villager);
            _partnerNotes[villager.Id] = note;
        }

        return note;
    }

    private bool ShowVillager(SimWorld world, Card card, Villager villager)
    {
        if (!villager.Alive)
        {
            return false;
        }

        Title(card, villager.FullName, renamable: false);
        card.Numbers.Visible = false;
        card.Storage.Visible = false;
        card.WorkersRow.Visible = false;
        card.PeopleScroll.Visible = false;

        VillagerParts p = card.Person;
        Workplace? job = world.FindWorkplace(villager.WorkplaceId);
        Household home = world.HouseholdOf(villager);
        // ⭐ And their birthday, on its own line (D468) — the day they turn a year older.
        card.Subtitle.Text = $"{Capitalise(TradeWordFor(world, villager))} · {villager.AgeYears} · {home.Name} household"
            + $"\nBorn {world.BirthdayOf(villager)}"
            // ⭐ The family tree the house tiers are learned on (`house-tiers.md §4.4`, D718): "Third generation in the valley".
            + $"\n{Capitalise(GenerationInTheValley(villager.Generation))}"
            // ⭐ Kin come by letter say whose (§5.3a, Joe's addition 1): *"Came up the valley in Year 43, at a letter from …"*.
            + (world.SayWhoseKin(villager) is string kin ? $"\n{kin}" : string.Empty)
            // ⭐ The founders' chest with the healer, no home to put it in (D1385).
            + (world.SayTheChestIsWith(villager) is string chest ? $"\n{chest}" : string.Empty)
            // ⭐ Why a grown villager waits, when everyone free is kin (`chronicle.md §6`, call 2, D1141) — said, not silent (§1.1).
            + (PartnerNoteFor(world, villager) is string waits ? $"\n{waits}" : string.Empty);

        bool hungry = villager.Hunger >= world.Config.EatThreshold;
        bool noted = !string.IsNullOrWhiteSpace(villager.WorkNote);
        // ⭐ "resting at Eastfield", not "resting at home", for a farmhand out at the steading (D511).
        // ⭐ 7E (`wild-split.md §4`): a hunter's or a forager's errand named by its ground — the sim's words — before the general ones.
        string doing = world.SayTheTagAlong(villager) // ⭐ a child out with a parent (`family.md §5.1`, D1373)
            ?? world.SayTheWildWork(villager, job?.Name)
            ?? world.SayTheFarmyardWork(villager, job?.Name) // ⭐ 7F (`farmyard.md §4`): the slaughter, the eggs
            ?? villager.DescribeState(job?.Name, world.RestsAtTheSteading(villager), unhoused: !world.HouseholdOf(villager).HasHome);

        // ⭐ "climbing home", not "walking home", while the leg crosses steep ground (D735, `heights.md §6`).
        if (world.IsClimbing(villager) && doing.StartsWith("walking", StringComparison.Ordinal))
        {
            doing = "climbing" + doing["walking".Length..];
        }

        Status(card, working: !hungry && !noted, hungry ? $"Hungry — {doing}." : Capitalise(doing) + ".");

        // ⭐ A PROBLEM WITH THEIR WORK TURNS THE BANNER AMBER, AND THE REASON IS ITS TOOLTIP (D432,
        // Joe: "way too wordy and crowded"). The note is the workplace's sentence and runs to three
        // lines; printed, it pushed everything else down the card. It is one hover away, on the
        // banner and on the job — ⛔ never dropped: why somebody is not working is §1.1's question.
        card.Status.TooltipText = noted ? villager.WorkNote : string.Empty;

        // ---- WORK ----
        // ⛔ No distances and no runner-up (D432, Joe: "remove all of the information about tiles …
        // all of that needs to be removed from villager cards"). `JobReason` and `CommuteNote` still
        // go to the audit log where they are written (`LabourAllocator.Assign`), which is where
        // §2.2's "why this job, and who else" stays traceable.
        FillKeep(world, p, villager);
        p.Job.Text = job is not null ? $"{ProfessionName(world, job.Kind)} at {job.Name}"
            : villager.CanWork ? "Laborer — goes where the village needs hands"
            : "A child — too young to work";
        UiLook.Tint(p.Job, noted ? LightStopped : UiLook.Text);
        UiIcons.Show(p.JobIcon, "trades", job is not null ? world.JobsCatalog.NameOf(job.Kind) : null);
        p.Job.TooltipText = card.Status.TooltipText;

        // ---- TOOL (D391, D430) ----
        bool usesTool = job is not null && world.JobsCatalog.UsesTool(job.Kind);
        p.ToolSection.Visible = usesTool;
        if (usesTool)
        {
            // ⭐ WHICH KIND, off the held good's row (`tools-and-the-smith.md §9.2`): "Iron tools — 212 / 250".
            int uses = villager.ToolUses;
            GoodRow held = world.GoodsCatalog[villager.ToolGood];
            p.ToolBar.MaxValue = Mathf.Max(1, Mathf.Max(held.ToolUses, uses));
            p.ToolBar.Value = uses;
            p.ToolBar.Visible = uses > 0;
            p.ToolUses.Text = uses > 0 ? $"{Capitalise(held.Name)} — {uses} / {held.ToolUses}" : "No tool — works slower";
            UiLook.Tint(p.ToolUses, uses > 0 ? UiLook.Soft : LightStopped);

            // What a tool does is one hover away (D432): the section says how much is left.
            p.ToolSection.TooltipText = uses > 0
                ? $"{uses} of {held.ToolUses} uses left. {Capitalise(held.Name)} make them {WhatAToolIsWorth(held)}."
                : $"No tool in hand or on a shelf they can reach. {WhatEachToolIsWorth(world)}";
        }

        // ---- COAT (D659, `clothing.md §3.3`): a roof you wear, and the winters left in it — every adult's, a child's never ----
        bool wearsOne = villager.AgeYears >= world.Config.CoatAge; // from coat_from_age (D767), not only adults (D659)
        p.CoatSection.Visible = wearsOne;
        if (wearsOne)
        {
            int days = villager.CoatDays;
            int aNewCoat = CoatDaysOfANewCoat(world);
            p.CoatBar.MaxValue = Mathf.Max(1, Mathf.Max(aNewCoat, days));
            p.CoatBar.Value = days;
            p.CoatBar.Visible = days > 0;
            // W10 (call 8): the coat is named only once the village knows of wool — before then there is one coat, and it says "Coat".
            string? coatName = world.WoolIsKnown() ? world.CoatNameOf(villager.CoatGood) : null;
            bool warm = world.CoatWarmthOf(villager) >= GoodRow.KeepsTheColdOut;
            p.CoatText.Text = CoatLine(days, world.Config.DaysPerSeason, coatName);
            UiLook.Tint(p.CoatText, days > 0 ? UiLook.Soft : LightStopped);
            p.CoatSection.TooltipText = warm
                ? $"A wool coat keeps the cold out: open ground and a fireless roof chill {villager.Name} not at all. {days} winter days left — it wears a day every winter day."
                : days > 0
                ? $"A roof you wear: open ground chills {villager.Name} only as a roof does. {days} winter days left — it wears a day every winter day."
                : $"No coat: open ground chills {villager.Name} at the open's rate, a roof at the roof's.{world.WhereACoatComesFrom}";
        }

        // ---- SCHOOL (D765, `school-and-education.md §6`): *"Spent two years at the school — carries a fuller load…"* ----
        // ⛔ The sentence is what keeps fuller loads from being an invisible multiplier (D207): what school gave, in words.
        string? schooling = world.SayTheSchooling(villager);
        p.SchoolSection.Visible = schooling is not null;
        p.SchoolText.Text = schooling ?? string.Empty;

        // ---- NEEDS: what the sim already knows, read out (D431 — no new mechanics) ----
        // ⭐ FULL, AND JOE'S SENTENCE IS ITS TOOLTIP (D522, `food-chain.md §9` call 5): a meal of bread holds
        // hunger off, and the card says what filled them and for how long — one hover away, as the work
        // note is (D432: the card is not to grow wordy).
        string? full = world.FullNote(villager);
        SetNeed(p.Needs[0], !hungry, hungry ? "Hungry" : full is null ? "Fed" : "Full",
            (hungry ? $"{villager.Name} is hungry and will stop to eat." : full ?? $"{villager.Name} has eaten.")
                + (world.SpringNote(villager) is string springy ? $"\n{springy}" : string.Empty));
        int threshold = world.Config.ExposureThreshold;
        int cold = threshold > 0 ? villager.Cold * 100 / threshold : 0;
        // ⭐ THE CHIP SAYS THE STATE (the screens review, finding 3, D1286): a villager a tenth of the way to freezing read
        // "Cold", amber — the need's name, not how they are. Chilled below half the way, plain; Cold, amber, from half.
        bool chilled = villager.Cold > 0 && cold < 50;
        SetNeed(p.Needs[1], villager.Cold == 0 || chilled, villager.Cold == 0 ? "Warm" : chilled ? "Chilled" : "Cold",
            villager.Cold == 0 ? $"{villager.Name} is warm." : $"{cold}% of the way to freezing — a hearth warms them, a roof slows the cold.");
        bool housed = home.HomePosition is not null;
        SetNeed(p.Needs[2], housed, housed ? "Housed" : "No roof",
            housed ? $"Lives with the {home.Name} household." : $"The {home.Name} household has no home yet.");

        // ⭐ WATER (`water-need.md §5` step 6): the household's jar, the household card's own sentence as the tooltip. Amber
        // while it is dry — a want, said (Joe, D780: "Say it, don't rush"); nobody is harmed by it (call 3A).
        bool watered = home.Water > 0;
        SetNeed(p.Needs[3], watered, watered ? "Watered" : "No water", WaterSentence(world, home) ?? string.Empty);

        // ⭐ CONTENTMENT (W2, `morale.md §6`, step 3): the last season's read, an adult's only (a child is never read, D798).
        // Amber past the line; the sim's sentence is the tooltip — what is wearing on them, never the number.
        bool unsettled = villager.IsUnsettled;
        p.Needs[4].Pill.Visible = villager.CanWork;
        SetNeed(p.Needs[4], !unsettled, unsettled ? "Unsettled" : "Content",
            world.ContentmentNoteFor(villager) ?? $"{villager.Name} is content here.");

        // ⭐ HEALTH (W6, `health.md §5.4`): the body's word, everybody's (a child eats too), amber from a plain diet on; the sim's
        // sentence is the tooltip — the food named, never a number.
        HealthState health = world.HealthOf(villager);
        // ⭐ Hidden until the first fever, where fever comes from outside (Joe: "hide the health badge until the first fever", D990).
        p.Needs[5].Pill.Visible = world.Config.HealthOn && world.HealthShown;
        SetNeed(p.Needs[5], health == HealthState.Well, health switch
        {
            HealthState.PlainDiet => "Plain diet",
            HealthState.RunDown => "Run down",
            HealthState.Sick => "Sick",
            HealthState.Fever => "Fever",  // W6 piece 2 (call 12): its own word, the fevered face below
            _ => "Well",
        }, world.HealthNoteFor(villager) ?? $"{villager.Name} is well.");

        // A314 (Joe's "pill 2"): a plain diet is a warning that does nothing yet — the amber pill and ochre words between the
        // working and the stopped; run down and sick keep the unmet look. Beside it, the state's face; none while well.
        if (health == HealthState.PlainDiet)
        {
            p.Needs[5].Pill.AddThemeStyleboxOverride("panel", UiLook.PillWarned());
            UiLook.Tint(p.Needs[5].Text, UiLook.Warned);
        }

        UiIcons.Show(p.HealthFace, "health", world.Config.HealthOn ? health switch
        {
            HealthState.PlainDiet => "plain-diet",
            HealthState.RunDown => "run-down",
            HealthState.Sick or HealthState.Fever => "sick",
            _ => null,
        } : null);

        // ---- SKILLS: every trade given a year, longest first; the bar is the way to mastery ----
        var trades = TheirTrades(world, villager);
        p.SkillsSection.Visible = trades.Count > 0;
        while (p.Skills.Count < trades.Count)
        {
            AddSkillRow(p);
        }

        for (int i = 0; i < p.Skills.Count; i++)
        {
            (VBoxContainer row, Label name, Label years, ProgressBar bar) = p.Skills[i];
            row.Visible = i < trades.Count;
            if (!row.Visible)
            {
                continue;
            }

            (SkillRow skill, SkillProgress progress, int held, string sentence) = trades[i];
            int mastery = world.Config.MasteryWorkFor(skill);
            name.Text = Capitalise(skill.Name);
            years.Text = progress.Mastered ? "master" : Years(held).ToLowerInvariant();
            bar.MaxValue = Mathf.Max(1, mastery);
            bar.Value = Mathf.Min(progress.Work, mastery);
            row.TooltipText = sentence;
        }

        p.Work.Disabled = job is null;

        // ⭐ A GREYED BUTTON SAYS WHY (the screens review, finding 10, D1286): it said "Open their workplace's card" for a
        // child at school.
        p.Work.TooltipText = job is not null
            ? "Open their workplace's card"
            : !villager.CanWork ? $"{villager.Name} is too young to work"
            : villager.IsPupil ? $"{villager.Name} is at school"
            : $"{villager.Name} has no workplace — a laborer goes where the village needs hands";
        return true;
    }

    /// <summary>Every kind, best first, in one sentence each — <i>"Iron tools would make them 50% quicker…"</i>.</summary>
    private static string WhatEachToolIsWorth(SimWorld world)
    {
        var sentences = new List<string>();
        foreach (Goods tool in world.GoodsCatalog.ToolsBestFirst)
        {
            GoodRow row = world.GoodsCatalog[tool];
            sentences.Add($"{Capitalise(row.Name)} would make them {WhatAToolIsWorth(row)}.");
        }

        return string.Join(" ", sentences);
    }

    /// <summary>What a tool does, from its row's two numbers — <i>"34% quicker at each action and 25% more from it"</i>.</summary>
    private static string WhatAToolIsWorth(GoodRow tool)
    {
        int speed = tool.ToolSpeedBonusPercent;
        int yield = tool.ToolYieldBonusPercent;
        string quicker = speed > 0 ? $"{speed}% quicker at each action" : string.Empty;
        string more = yield > 0 ? $"{yield}% more from it" : string.Empty;
        return quicker.Length > 0 && more.Length > 0 ? $"{quicker} and {more}" : quicker + more;
    }

    /// <summary>The Kept-on dropdown: the village decides, or one trade (Joe, 2026-08-22; a dropdown since D431).</summary>
    /// <remarks>
    /// ⭐ <b>Only the trades the village has learned</b> (D502, Joe: <i>"villager work dropdown shouldn't
    /// spoil unlockable professions"</i>) — the Professions panel's own question, <see cref="TradeKnown"/>.
    /// A trade the villager is already kept on is always listed: a pin is never hidden from the person it
    /// binds. ⛔ Refilled only when what is known or the pin has changed, never per frame.
    /// </remarks>
    private void FillKeep(SimWorld world, VillagerParts p, Villager villager)
    {
        if (p.KeepFilledFor != (_knownGeneration, villager.PinnedTrade))
        {
            p.KeepFilledFor = (_knownGeneration, villager.PinnedTrade);
            p.Keep.Clear();
            p.KeepTrades.Clear();
            p.Keep.AddItem("The village decides");
            foreach (JobKind trade in System.Enum.GetValues<JobKind>())
            {
                if (TradeKnown(trade) || villager.PinnedTrade == trade)
                {
                    p.Keep.AddItem($"Always {world.JobsCatalog.NameOf(trade)}");
                    p.KeepTrades.Add(trade);
                }
            }
        }

        int selected = villager.PinnedTrade is JobKind kept ? p.KeepTrades.IndexOf(kept) + 1 : 0;
        if (p.Keep.Selected != selected)
        {
            p.Keep.Select(selected);
        }

        // ⭐ NO TRADE TO KEEP A CHILD ON (the screens review, finding 10, D1286): the card said "too young to work" over a
        // dropdown offering one, greyed. Hidden under working age; it comes back the day they grow up.
        p.Keep.Visible = villager.CanWork;
        p.Keep.TooltipText = villager.PinnedTrade is null
            ? $"The village decides where {villager.Name} works — pick a trade to keep them on it."
            : $"{villager.Name} is kept on {world.JobsCatalog.NameOf(villager.PinnedTrade.Value)} — pick \"The village decides\" to hand them back.";
    }

    /// <summary>The player chose from the dropdown: keep them on a trade, or hand them back. The sim owns the decision.</summary>
    private void KeepFromTheCard(Card card, int index)
    {
        if (_loop.World.FindVillager(card.Subject.Id) is not Villager villager)
        {
            return;
        }

        JobKind? wanted = index >= 1 && index <= card.Person.KeepTrades.Count ? card.Person.KeepTrades[index - 1] : null;
        Act(card, () =>
        {
            _loop.World.SetPinnedTrade(villager, wanted);
            RefreshInspector(_loop.World);
        });
    }

    private enum PersonJump
    {
        Find,
        Home,
        Work,
    }

    /// <summary>The card's three jumps: the camera to them, their home's card, their workplace's card.</summary>
    private void JumpFromThePerson(Card card, PersonJump jump)
    {
        SimWorld world = _loop.World;
        if (world.FindVillager(card.Subject.Id) is not Villager villager)
        {
            return;
        }

        switch (jump)
        {
            case PersonJump.Find:
                _map.CentreOn(new Vector2(villager.Tile.X + 0.5f, villager.Tile.Y + 0.5f));
                break;
            case PersonJump.Home:
                OpenCard(new CardSubject(CardKind.Household, world.HouseholdOf(villager).Id));
                break;
            case PersonJump.Work when world.FindWorkplace(villager.WorkplaceId) is Workplace job:
                OpenCard(new CardSubject(CardKind.Workplace, job.Id));
                break;
        }
    }

    /// <summary>The card's coat line (`clothing.md §3.3`): the winters left, rounded up — a day left is still its last winter.</summary>
    internal static string CoatLine(int coatDays, int daysPerSeason, string? coatName = null)
    {
        if (coatDays <= 0)
        {
            return "No coat — the cold bites outdoors";
        }

        string coat = coatName is null ? "Coat" : Capitalise(coatName);
        int winters = daysPerSeason <= 0 ? 1 : (coatDays + daysPerSeason - 1) / daysPerSeason;
        return winters <= 1 ? $"{coat} — its last winter" : $"{coat} — {winters} winters left";
    }

    /// <summary>The winter days a coat fresh off the shelf holds — the longest-lasting row's, for the bar's full mark.</summary>
    private static int CoatDaysOfANewCoat(SimWorld world)
    {
        int most = 0;
        foreach (Goods coat in world.GoodsCatalog.CoatsBestFirst)
        {
            most = Math.Max(most, world.GoodsCatalog[coat].CoatWinters * world.Config.DaysPerSeason);
        }

        return most;
    }

    private static void SetNeed((PanelContainer Pill, Label Text) need, bool fine, string text, string why)
    {
        need.Text.Text = text;
        UiLook.Tint(need.Text, fine ? LightWorking : LightStopped);
        need.Pill.TooltipText = why;
        need.Pill.AddThemeStyleboxOverride("panel", UiLook.Pill(met: fine));
    }

    /// <summary>A section's head: a small caps word and a rule (D431).</summary>
    private static HBoxContainer SectionHeader(string text)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 6);
        Label head = Muted(text);
        UiLook.Header(head);
        row.AddChild(head);
        row.AddChild(new HSeparator { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter });
        return row;
    }

    /// <summary>A share: green paint in an inked trough (A643; the fill was painted white to be tinted, and never was).</summary>
    private static ProgressBar Bar()
    {
        var bar = new ProgressBar
        {
            MinValue = 0,
            ShowPercentage = false,
            CustomMinimumSize = new Vector2(0, OakLook.ShareBarTall),
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ShrinkCenter,
        };
        bar.AddThemeStyleboxOverride("background", UiLook.Bar(fill: false));
        bar.AddThemeStyleboxOverride("fill", UiLook.Bar(fill: true));
        return bar;
    }

    /// <summary>A section: its head and a column under it (D432's rhythm — 4 inside, 14 between).</summary>
    private static VBoxContainer Section(string title)
    {
        var section = new VBoxContainer();
        section.AddThemeConstantOverride("separation", 4);
        section.AddChild(SectionHeader(title));
        return section;
    }

    /// <summary>A control's text at the card's own size, not the theme's larger default (D432).</summary>
    private static T AtRowSize<T>(T control) where T : Control
    {
        control.AddThemeFontSizeOverride("font_size", RowSize);
        return control;
    }

    /// <summary>One skill row, made when a person first needs it and reused after — never rebuilt per frame.</summary>
    private static void AddSkillRow(VillagerParts p)
    {
        var row = new VBoxContainer { MouseFilter = MouseFilterEnum.Stop };
        row.AddThemeConstantOverride("separation", 1);
        var line = new HBoxContainer();
        line.AddThemeConstantOverride("separation", 6);
        Label name = Wrapped(Body(string.Empty));
        Label years = Muted(string.Empty);
        years.SizeFlagsHorizontal = SizeFlags.ShrinkEnd;
        line.AddChild(name);
        line.AddChild(years);
        row.AddChild(line);
        ProgressBar bar = Bar();
        row.AddChild(bar);
        p.SkillsSection.AddChild(row);
        p.Skills.Add((row, name, years, bar));
    }

    /// <summary>A person's sections, built once with the card and hidden until it shows a villager (D431, D432).</summary>
    private static VillagerParts BuildPersonParts()
    {
        var box = new VBoxContainer { Visible = false };
        box.AddThemeConstantOverride("separation", 14);

        VBoxContainer work = Section("WORK");
        Label job = Wrapped(Body(string.Empty));
        job.MouseFilter = MouseFilterEnum.Stop;
        job.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        TextureRect jobIcon = UiIcons.Slot();
        var jobRow = new HBoxContainer();
        jobRow.AddThemeConstantOverride("separation", 6);
        jobRow.AddChild(jobIcon);
        jobRow.AddChild(job);
        work.AddChild(jobRow);
        OptionButton keep = AtRowSize(new OptionButton { SizeFlagsHorizontal = SizeFlags.ExpandFill, FitToLongestItem = false });
        keep.GetPopup().AddThemeFontSizeOverride("font_size", RowSize);
        work.AddChild(keep);
        box.AddChild(work);

        VBoxContainer toolSection = Section("TOOL");
        toolSection.MouseFilter = MouseFilterEnum.Stop;
        var toolRow = new HBoxContainer();
        toolRow.AddThemeConstantOverride("separation", 8);
        ProgressBar toolBar = Bar();
        toolRow.AddChild(toolBar);
        Label toolUses = Body(string.Empty);
        toolRow.AddChild(toolUses);
        toolSection.AddChild(toolRow);
        box.AddChild(toolSection);

        VBoxContainer coatSection = Section("COAT");
        coatSection.MouseFilter = MouseFilterEnum.Stop;
        var coatRow = new HBoxContainer();
        coatRow.AddThemeConstantOverride("separation", 8);
        ProgressBar coatBar = Bar();
        coatRow.AddChild(coatBar);
        Label coatText = Body(string.Empty);
        coatRow.AddChild(coatText);
        coatSection.AddChild(coatRow);
        box.AddChild(coatSection);

        // ⭐ SCHOOL (D765): a pupil's year, or a graduate's years and what they gave — the sim's sentence, wrapped.
        VBoxContainer schoolSection = Section("SCHOOL");
        Label schoolText = Wrapped(Body(string.Empty));
        schoolSection.AddChild(schoolText);
        box.AddChild(schoolSection);

        VBoxContainer needsSection = Section("NEEDS");
        var needsRow = new HFlowContainer();
        needsRow.AddThemeConstantOverride("h_separation", 6);
        needsRow.AddThemeConstantOverride("v_separation", 4);
        var needs = new (PanelContainer, Label)[6]; // fed, warm, housed, water (`water-need.md §5` step 6), content (W2 step 3), health (W6)
        for (int i = 0; i < needs.Length; i++)
        {
            var pill = new PanelContainer { MouseFilter = MouseFilterEnum.Stop };
            Label text = Body(string.Empty);
            pill.AddChild(text);
            needsRow.AddChild(pill);
            needs[i] = (pill, text);
        }

        // ⭐ The health pill's face (A314, Joe: "beside the pill on the card"), after the sixth pill, hidden while well.
        TextureRect healthFace = UiIcons.Slot();
        healthFace.Visible = false;
        needsRow.AddChild(healthFace);

        needsSection.AddChild(needsRow);
        box.AddChild(needsSection);

        VBoxContainer skillsSection = Section("SKILLS");
        skillsSection.AddThemeConstantOverride("separation", 6);
        box.AddChild(skillsSection);

        var footer = new HBoxContainer();
        footer.AddThemeConstantOverride("separation", 6);
        Button find = AtRowSize(new Button { Text = "Find", SizeFlagsHorizontal = SizeFlags.ExpandFill, TooltipText = "Centre the view on them" });
        Button home = AtRowSize(new Button { Text = "Home", SizeFlagsHorizontal = SizeFlags.ExpandFill, TooltipText = "Open their household's card" });
        Button work2 = AtRowSize(new Button { Text = "Workplace", SizeFlagsHorizontal = SizeFlags.ExpandFill, TooltipText = "Open their workplace's card" });
        footer.AddChild(find);
        footer.AddChild(home);
        footer.AddChild(work2);
        box.AddChild(footer);

        // ⭐ Their life (`chronicle.md §3.5`, D1146): the person's page — their life in a few lines and their family around them.
        Button life = AtRowSize(new Button { Text = "Their life", SizeFlagsHorizontal = SizeFlags.ExpandFill, TooltipText = "Their life in a few lines, and their family" });
        box.AddChild(life);

        return new VillagerParts
        {
            Box = box,
            Keep = keep,
            Job = job,
            JobIcon = jobIcon,
            ToolSection = toolSection,
            ToolBar = toolBar,
            ToolUses = toolUses,
            CoatSection = coatSection,
            CoatBar = coatBar,
            CoatText = coatText,
            SchoolSection = schoolSection,
            SchoolText = schoolText,
            Needs = needs,
            HealthFace = healthFace,
            SkillsSection = skillsSection,
            Skills = new(),
            Find = find,
            Life = life,
            Home = home,
            Work = work2,
        };
    }

    /// <summary>What a library says when you click it — its shelves, and what is on them (D396, a card since).</summary>
    /// <remarks>
    /// <b>⭐ THE SHELVES ARE THE WHOLE CARD, because they are the whole decision.</b> The player is
    /// choosing which techniques outlive the people who worked them out, and *"two of three shelves
    /// used"* is the sentence that makes the choice visible before it bites rather than afterwards.
    /// The shelf says who worked it out (Joe, 2026-08-29) — the name is on the record rather than
    /// looked up, because by the time anybody reads this shelf that person has usually been dead
    /// for decades, which is what the library is FOR.
    /// </remarks>
    private bool ShowLibrary(SimWorld world, Card card, Library library)
    {
        var records = new List<(string What, string FoundBy)>(library.Records.Count);
        for (int i = 0; i < library.Records.Count; i++)
        {
            LibraryRecord record = library.Records[i];
            TechniqueRow row = world.TechniquesCatalog[record.TechniqueId];
            records.Add((row.Name, world.ShelfLine(row, record)));
        }

        WriteLibraryCard(card, library.Name, library.Shelves, records, library.ExtentWidth, library.ExtentHeight, library.Facing.Raw);
        card.Portrait.Paint(_map, library.Position);
        Wear(card, world.WearOf(library), world.Config);
        FireOverWear(card, world.FireLineAt(library.Tile, isALibrary: true));
        DoorLine(card, world.SayWhereTheDoorIs(world.DoorOf(library)));
        MovingLine(card, world, library.Tile);

        // ⭐ AND WHO BORROWS (`library-borrowing.md §5.4`, D843's lesson, Joe's addition): the homes in reach, the letters out
        // and the answers waiting — amber when nobody can borrow, but not when the player turned letters off (that is a choice).
        (bool lends, string borrowing) = world.SayTheLibrary(library);
        LettersLine(card, borrowing, amber: !lends && world.LettersEnabled);
        return true;
    }

    /// <summary>The library card from plain facts — so the probe can pose a full one where none stands.</summary>
    private void WriteLibraryCard(Card card, string name, int shelves, IReadOnlyList<(string What, string FoundBy)> records, int wide, int deep, ushort facing)
    {
        Title(card, name, renamable: false);
        card.Numbers.Visible = true;
        card.Storage.Visible = false;
        card.WorkersRow.Visible = false;

        bool full = records.Count >= shelves;
        Status(
            card,
            working: !full,
            full ? "Full. The next technique anybody works out has nowhere to go, and will die with them unless another library stands."
                : records.Count == 0 ? "Nothing written yet. A master who has worked a trade for twenty years works something out, and it is recorded here."
                : $"Shelves: {records.Count} of {shelves} used — where the village writes things down.");

        Number(card, 0, $"{records.Count}/{shelves}", "shelves used");
        Number(card, 1, $"{records.Count}", records.Count == 1 ? "technique kept" : "techniques kept");
        Number(card, 2, $"{shelves - records.Count}", "free");

        // Two lines a shelf (D397): the technique, then what it is worth and who wrote it —
        // *"+10 % to foraging · Amos, Year 58"* — wrapped, never clipped, so the card holds 268.
        card.PeopleScroll.Visible = true;
        ClearThePeople(card);
        for (int i = 0; i < records.Count; i++)
        {
            var shelf = new VBoxContainer();
            shelf.AddThemeConstantOverride("separation", 0);
            Label what = Body(Capitalise(records[i].What));
            what.ClipText = true;
            what.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            Label worth = Wrapped(Muted(records[i].FoundBy));
            shelf.AddChild(what);
            shelf.AddChild(worth);
            card.People.AddChild(shelf);
        }

        // Two lines a shelf, so the window is twice the height a row of people gets, and it
        // still scrolls past four.
        card.PeopleScroll.CustomMinimumSize = new Vector2(0, RowSize * 2.9f * Mathf.Min(PeopleRowsShown, Mathf.Max(1, records.Count)));
        card.Portrait.Show(VillageMap.LibraryColour, wide * 0.8f, deep * 0.8f, facing, null);
        card.Caption.Text = "where the village writes things down";
        card.Caption.TooltipText = card.Caption.Text;
    }

    /// <summary>What the town hall says when you click it — <b>who it is for</b> (D396, a card since).</summary>
    /// <remarks>
    /// <para>
    /// <b>⭐⭐ THE FOUNDERS ARE THE WHOLE CARD, AND THAT IS SLICE 1's ENTIRE CLAIM</b>
    /// (`specs/town-hall.md §6`): <em>standing in the village, it says what it is and who it is
    /// for.</em> The collections, the charts and the knowledge roster are slices 2–4 and none of
    /// them is here — but the tribute is, because the tribute is the reason the building exists.
    /// </para>
    /// <para>
    /// <b>⛔ THE ORDERING OF THE SLICES IS A DEFENCE, NOT AN ACCIDENT.</b> `DESIGN.md §1`'s
    /// non-negotiable most at risk in this building is <em>people, not a spreadsheet</em> — charts
    /// and itemised collections are literally a spreadsheet. **Building the Founders panel first
    /// means the first thing anybody ever sees inside a town hall is four people.**
    /// </para>
    /// </remarks>
    private bool ShowTownHall(SimWorld world, Card card, TownHall hall)
    {
        var founders = new List<(string Name, string Life)>();
        for (int i = 0; i < world.Villagers.Count; i++)
        {
            Villager founder = world.Villagers[i];
            if (!founder.Founder)
            {
                continue;
            }

            // ⚠️ A founder is dead by the time this building can stand — the hall's own trigger is
            // the last of them dying — so this reads their age at death, which `AgeYears` stops
            // advancing at. **Written as a life rather than as a row**: the register that keeps
            // this card from being a stat block is the same one D195's at-risk line uses.
            // Short numerals on the card (D397, Joe: *"inscrutable. word wrap and use less words"*);
            // the spelled-out register stays in the log, where it has the room.
            founders.Add((founder.FullName, $"{founder.AgeYears} · {founder.WintersSurvived} winters"));
        }

        int raised = (int)(hall.RaisedAtTick / (ulong)world.Config.TicksPerYear) + 1;
        WriteTownHallCard(card, hall.Name, founders, raised, SimClock.FromTick(world.RecordsKeptSinceTick, world.Config).Year, hall.ExtentWidth, hall.ExtentHeight, hall.Facing.Raw);
        card.Portrait.Paint(_map, hall.Position);
        Wear(card, world.WearOf(hall), world.Config);
        DoorLine(card, world.SayWhereTheDoorIs(world.DoorOf(hall)));
        MovingLine(card, world, hall.Tile);
        return true;
    }

    /// <summary>How many households draw at each well, counted once a tick — the card refreshes every frame.</summary>
    private readonly Dictionary<Well, int> _drawingAt = new();
    private ulong _drawingAtTick = ulong.MaxValue;

    /// <summary>How many households keep midsummer at the fountain (W12), counted with <see cref="_drawingAt"/>.</summary>
    private int _gatheringAtTheFountain;

    /// <summary>The well card (D427): who walks here for water, and how often they have.</summary>
    private bool ShowWell(SimWorld world, Card card, Well well)
    {
        if (_drawingAtTick != world.Tick)
        {
            _drawingAtTick = world.Tick;
            _drawingAt.Clear();
            for (int i = 0; i < world.Households.Count; i++)
            {
                if (world.Households[i].HomeTile is GridPos home && world.NearestWell(home, out _) is Well theirs)
                {
                    _drawingAt[theirs] = _drawingAt.GetValueOrDefault(theirs) + 1;
                }
            }

            _gatheringAtTheFountain = 0;
            for (int i = 0; i < world.Households.Count; i++)
            {
                if (world.LivingMembersOf(world.Households[i]) > 0 && world.FountainWithinMidsummerReachOf(world.Households[i]) is not null)
                {
                    _gatheringAtTheFountain++;
                }
            }
        }

        WriteWellCard(card, well.Name, _drawingAt.GetValueOrDefault(well), well.Draws,
            world.Config.HomeWellReachTiles, well.ExtentWidth, well.ExtentHeight, well.Facing.Raw);

        // ⭐ The fountain is a well first (W12, `gifts.md §5.1`) and the village's middle: its card says who keeps midsummer here.
        if (well == world.TheFountain)
        {
            int households = _gatheringAtTheFountain;
            Status(card, working: true, households == 0
                ? $"The village's middle. No home is within {world.Config.MidsummerReachTiles} tiles to keep midsummer here."
                : $"The village's middle. At midsummer {households} {(households == 1 ? "household" : "households")} within {world.Config.MidsummerReachTiles} tiles gather here.");
            Number(card, 2, $"{households}", "at midsummer");
        }
        card.Portrait.Paint(_map, well.Position);
        Wear(card, world.WearOf(well), world.Config);
        return true;
    }

    /// <summary>
    /// ⭐ The Shining Rock's card (W12, `gifts.md §5.2`): who struck it and when, and what its word brings — the bands down
    /// the road sooner, the carter told. It does not wear, so it has no wear line.
    /// </summary>
    private bool ShowMonument(SimWorld world, Card card, Monument monument)
    {
        Title(card, Titled(monument.Name), renamable: false);
        card.Numbers.Visible = true;
        card.Storage.Visible = false;
        card.WorkersRow.Visible = false;
        card.PeopleScroll.Visible = false;

        string finder = world.ShiningRockFinderId is int id && world.FindVillager(id) is Villager v ? v.Name : "a master miner";
        string when = SimClock.FromTick(world.ShiningRockFoundAtTick, world.Config).ToString();
        Status(card, working: true,
            $"Struck by {finder} at the face, {when}. Word of it travels the roads: bands come every {world.Config.NomadsRockYearsBetweenFloor} years or more while it stands.");
        int years = (int)((world.Tick - monument.RaisedAtTick) / (ulong)(world.Config.TicksPerSeason * 4));
        Number(card, 0, $"{years}", years == 1 ? "year standing" : "years standing");
        Number(card, 1, $"{world.Config.NomadsRockYearsBetweenFloor}", "years between bands, at least");
        Number(card, 2, $"{world.IronEverMined:N0}", "iron out of the ground");
        card.Portrait.Show(VillageMap.StoneTone, monument.ExtentWidth * 0.7f, monument.ExtentHeight * 0.7f, monument.Facing.Raw, null);
        card.Portrait.Paint(_map, monument.Position);
        return true;
    }

    /// <summary>The well card from plain facts — so the probe can pose one where none stands.</summary>
    private void WriteWellCard(Card card, string name, int households, int draws, int reach, int wide, int deep, ushort facing)
    {
        Title(card, name, renamable: false);
        card.Numbers.Visible = true;
        card.Storage.Visible = false;
        card.WorkersRow.Visible = false;
        card.PeopleScroll.Visible = false;

        Status(
            card,
            working: households > 0,
            households > 0
                ? $"Where {households} {(households == 1 ? "household draws its" : "households draw their")} water."
                : $"Nobody draws here yet — no house within {reach} tiles.");

        Number(card, 0, $"{households}", households == 1 ? "household" : "households");
        Number(card, 1, $"{draws:N0}", "trips made");
        Number(card, 2, $"{reach}", "tiles it reaches");
        card.Portrait.Show(VillageMap.WellColour, wide * 0.7f, deep * 0.7f, facing, null);
    }

    /// <summary>The bridge card (D546): what it is made of, how much water it spans, how often it is crossed.</summary>
    private bool ShowBridge(SimWorld world, Card card, Bridge bridge)
    {
        bool stone = bridge.Kind == BuildingKind.StoneBridge;

        // ⭐ A REBUILD IN THE QUEUE SAYS SO ON THE BRIDGE ITSELF (Joe, 2026-11-07, after playing: *"there should be
        // note of the transition and its progress"*). The card used to go on saying *"It can be rebuilt in stone where
        // it stands"* while the stone site already stood at the near bank; the site's own card and the map's band along
        // the span knew, the bridge's card did not. One sentence in words, the site card's shape, and the SAME fraction
        // the map's band fills by, so the card and the band agree.
        (string Sentence, string Caption)? rebuild =
            world.BridgeSiteAt(bridge.Near.ToTile()) is Workplace site
            && site.Construction is { IsFinished: false, RebuildsBridge: true } plan
                ? RebuildSentence(world, site, plan, BridgeSetting(world, plan))
                : null;
        // ⭐⭐ AND ONCE STONE IS LEARNED, A BUTTON IN PLACE OF THE SENTENCE (Joe, 2026-12-12: *"wooden bridge should have an
        // 'upgrade to stone' button once stone bridge becomes available"*; his calls, D1197: *Rebuild in stone*, the cost in its
        // tooltip and the question). The sentence it replaces sat in the one-line caption and was cut off on his screen. The
        // card's one button, the post's way (D597); offered only when the sim would mark the click, else the sim's reason.
        PlacementVerdict canRebuild = !stone && rebuild is null && world.IsUnlocked(BuildingKind.StoneBridge)
            ? world.CanBridge(BuildingKind.StoneBridge, bridge.Near, bridge.Near)
            : PlacementVerdict.No(string.Empty);
        card.RebuildsAt = canRebuild.Allowed ? bridge.Near : null;
        string next = rebuild is { } queued
            ? queued.Caption
            : stone
                ? "Set in stone — the quicker crossing."
                : world.IsUnlocked(BuildingKind.StoneBridge)
                    ? canRebuild.Allowed ? string.Empty : canRebuild.Reason
                    : $"The village learns stone after {world.Config.StoneBridgeUnlockCrossings:N0} crossings "
                        + $"({world.BridgeCrossings:N0} so far).";
        int water = bridge.Tiles().Count(t => world.Map.TerrainAt(t) == Terrain.Water);
        WriteBridgeCard(card, bridge.Name, world.BuildingsCatalog.NameOf(bridge.Kind), bridge.Length, water,
            bridge.CrossingsThisYear, bridge.Crossings, next, stone, rebuild?.Sentence, world.WhatShuts(bridge));
        Wear(card, world.WearOf(bridge), world.Config, isABridge: true, bridge.Closed, bridge.KeptOpenBecause);
        if (canRebuild.Allowed)
        {
            card.Records.Text = "Rebuild in stone";
            card.RecordsTip = $"{VillageMap.RebuildCostInWords(world, BuildingKind.StoneBridge, bridge)} — it stays open meanwhile. "
                + "You are asked before anything is marked.";
            card.OffersRecords = true;
        }

        return true;
    }

    /// <summary>
    /// ⭐ A chapel's card offers <i>Rebuild as a church</i> once the church is known (7B, `faith-chapel.md §5.6`; Joe: <i>"later the
    /// chapel can be rebuilt as a church that reaches further"</i>) — the card's one button, the bridge's shape (D1197), its cost
    /// in the tooltip. Not offered before the church is learned, nor on a church, nor while one is going up over it.
    /// </summary>
    private static void WriteTheChurchButton(Card card, SimWorld world, Workplace chapel)
    {
        if (world.WhyNoChurchRebuild(chapel) is not null)
        {
            return;
        }

        BuildingRecipe recipe = BuildingRecipe.For(BuildingKind.Church, world.Config);
        string cost = string.Join(" and ", recipe.Materials.Select(m => $"{m.Amount:N0} {world.GoodsCatalog.NameOf(m.Goods)}"));
        card.Records.Text = "Rebuild as a church";
        card.RecordsTip = $"{cost}. The church stands where the chapel does, its priest and its name kept, and its services reach "
            + $"homes {world.Config.ChurchReachTiles} tiles off where the chapel's reach {world.Config.ChapelReachTiles}. The "
            + "chapel holds its services meanwhile.";
        card.OffersRecords = true;
    }

    /// <summary>"Being set in stone" for the stone row; any other rebuilding row (none ships) is named off the catalogue.</summary>
    private static string BridgeSetting(SimWorld world, ConstructionSite plan) =>
        plan.Kind == BuildingKind.StoneBridge
            ? "set in stone"
            : $"rebuilt as {SimWorld.WithArticle(world.BuildingsCatalog.NameOf(plan.Kind))}";

    /// <summary>
    /// A rebuild's progress in words — <i>"Being set in stone — 2nd in the queue, 12 of 36 logs and 0 of 12 stone
    /// delivered, 31 % done."</i>, a bridge's (D704) or a house's (<i>"Being rebuilt as a stone cottage — …"</i>, D722) —
    /// and the short caption under the picture. The fraction is the map band's (<c>VillageMap</c>: delivered plus work
    /// over materials plus work), so the two never disagree.
    /// </summary>
    private (string Sentence, string Caption) RebuildSentence(SimWorld world, Workplace site, ConstructionSite plan, string setting)
    {
        var parts = new List<string>();
        foreach (MaterialCost material in plan.Recipe.Materials)
        {
            parts.Add($"{plan.Delivered(material.Goods):N0} of {material.Amount:N0} {world.GoodsCatalog.NameOf(material.Goods)}");
        }

        string delivered = parts.Count switch
        {
            0 => "nothing to carry",
            1 => $"{parts[0]} delivered",
            _ => $"{string.Join(", ", parts.Take(parts.Count - 1))} and {parts[^1]} delivered",
        };

        int total = System.Math.Max(1, plan.Recipe.TotalMaterials + plan.Recipe.WorkTicks);
        int percent = (plan.TotalDelivered + plan.WorkDone) * 100 / total;
        return (
            $"Being {setting} — {Ordinal(world.QueuePositionOf(site))} in the queue, {delivered}, {percent}% done.",
            $"being {setting} — {percent}% done");
    }

    /// <summary>The bridge card from plain facts — so the probe can pose one where none stands.</summary>
    /// <remarks>
    /// ⚠️ <paramref name="rebuilding"/> — the queued rebuild's progress — goes on the <b>status</b> line, which wraps,
    /// not the caption, which is one clipped line with an ellipsis (about forty-five characters at its font): a sentence
    /// naming two materials would have been cut off at *"12 of 36 lo…"*. The caption carries the short form and the
    /// whole sentence as its tooltip.
    /// </remarks>
    private void WriteBridgeCard(
        Card card, string name, string kind, int length, int water, int thisYear, int crossings, string next, bool stone,
        string? rebuilding = null, string? shut = null)
    {
        Title(card, name, renamable: false);
        card.Numbers.Visible = true;
        card.Storage.Visible = false;
        card.WorkersRow.Visible = false;
        card.PeopleScroll.Visible = false;

        string crossed = thisYear > 0
            ? $"{SimWorld.WithArticleFirst(kind)} over {water} {(water == 1 ? "tile" : "tiles")} of water, crossed {thisYear:N0} "
                + $"{(thisYear == 1 ? "time" : "times")} this year."
            : $"{SimWorld.WithArticleFirst(kind)} over {water} {(water == 1 ? "tile" : "tiles")} of water. Nobody has crossed it this year.";
        // ⭐ An end something stands across is said first (D1312): it is why nobody has crossed.
        string said = rebuilding is null ? crossed : $"{crossed} {rebuilding}";
        Status(card, working: thisYear > 0 && shut is null, shut is null ? said : $"{shut} {said}");

        Number(card, 0, $"{length}", length == 1 ? "tile long" : "tiles long");
        Number(card, 1, $"{thisYear:N0}", "crossings this year");
        Number(card, 2, $"{crossings:N0}", "crossings in all");
        card.Caption.Text = next;
        card.Caption.TooltipText = rebuilding ?? string.Empty;
        card.Portrait.Show(stone ? VillageMap.StoneBridgeColour : VillageMap.BridgeColour,
            VillageMap.BridgeWidth, Mathf.Min(length, 4) * 0.8f, 0, null);
    }

    /// <summary>The town hall card from plain facts — so the probe can pose one where none stands.</summary>
    private void WriteTownHallCard(Card card, string name, IReadOnlyList<(string Name, string Life)> founders, int raisedInYear, int recordsFromYear, int wide, int deep, ushort facing)
    {
        Title(card, name, renamable: false);
        card.Numbers.Visible = true;
        card.Storage.Visible = false;
        card.WorkersRow.Visible = false;

        Status(
            card,
            working: founders.Count > 0,
            founders.Count > 0 ? "Raised to the people who founded this village."
                : "Nobody's names are cut into the lintel, which should not be possible.");

        Number(card, 0, $"{founders.Count}", "founders");
        Number(card, 1, $"Year {raisedInYear}", "raised");
        // ⭐ W13: the records are kept from the founding — or, on a village older than them, from the day it was loaded (§12.6).
        Number(card, 2, $"Year {recordsFromYear}", "records from");

        card.PeopleScroll.Visible = true;
        ClearThePeople(card);
        for (int i = 0; i < founders.Count; i++)
        {
            // The name gives way, the numerals never do — a 40-letter name clips, *77 · 57 winters* reads.
            var row = new HBoxContainer();
            Label who = Body(founders[i].Name);
            who.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            who.ClipText = true;
            who.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            Label life = Muted(founders[i].Life);
            row.AddChild(who);
            row.AddChild(life);
            card.People.AddChild(row);
        }

        card.PeopleScroll.CustomMinimumSize = new Vector2(0, RowSize * 1.45f * Mathf.Min(PeopleRowsShown, Mathf.Max(1, founders.Count)));
        card.Portrait.Show(VillageMap.TownHallColour, wide * 0.8f, deep * 0.8f, facing, null);

        // The caption's sentence became the button (D397): the records are what it opens.
        card.Caption.Text = string.Empty;
        card.Caption.TooltipText = string.Empty;
        card.Records.Text = "View records";
        card.OffersRecords = true;
    }

    /// <summary>
    /// ⭐ A workplace's history (`building-history.md §4`, D1172): the toggle's gist, and — when open — what it made and its roll,
    /// the longest-serving first, every name a link to their page (drawn from the roll's id, never matched by spelling).
    /// </summary>
    private void WriteTheHistory(SimWorld world, Card card, Workplace place)
    {
        BuildingHistory history = world.TheHistoryOf(place);
        card.ShowsHistory = true;
        bool open = card.HistoryToggle.ButtonPressed;
        card.HistoryToggle.Text = open ? "History ▾" : $"History — {history.Summary} ▸";
        card.HistoryToggle.TooltipText = history.Made;
        if (!open)
        {
            return;
        }

        card.HistoryMade.Text = history.Made + (history.Roll.Count > 0 ? " Worked by, longest first:" : string.Empty);
        string rollFor = $"{place.Id}|" + string.Join(";", history.Roll.Select(r => $"{r.VillagerId},{r.Served},{r.HereNow},{r.Alive}"));
        if (rollFor == card.HistoryRollFor)
        {
            return;
        }

        card.HistoryRollFor = rollFor;
        while (card.HistoryRoll.GetChildCount() > 0)
        {
            Node child = card.HistoryRoll.GetChild(0);
            card.HistoryRoll.RemoveChild(child);
            child.QueueFree();
        }

        foreach (RollLine line in history.Roll)
        {
            var row = new HBoxContainer();
            var who = new Button
            {
                Text = line.Name,
                Flat = true,
                Alignment = HorizontalAlignment.Left,
                SizeFlagsHorizontal = SizeFlags.ExpandFill,
                ClipText = true,
                TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
                TooltipText = $"{line.Name} — {line.Since}. Click for their life.",
                FocusMode = Control.FocusModeEnum.None,
                MouseDefaultCursorShape = Control.CursorShape.PointingHand,
            };
            int id = line.VillagerId;
            who.Pressed += () => OpenThePersonPage(id);
            row.AddChild(who);
            row.AddChild(Muted(line.Served + (line.HereNow ? " · now" : line.Alive ? string.Empty : " · died")));
            card.HistoryRoll.AddChild(row);
        }

        card.HistoryScroll.CustomMinimumSize = new Vector2(0, RollWindowHeight(card, history.Roll.Count));
    }

    /// <summary>
    /// The roll's window, four whole rows at most — measured off a row, never a label's line: a name is a button, taller than
    /// a line of text, and the people list's <c>RowSize * 1.45</c> cut the mill's one row in half in Joe's Year-55 village (D1174).
    /// </summary>
    private float RollWindowHeight(Card card, int rows)
    {
        int shown = Mathf.Min(PeopleRowsShown, Mathf.Max(1, rows));
        float rowHigh = card.HistoryRoll.GetChildCount() > 0 && card.HistoryRoll.GetChild(0) is Control row
            ? row.GetCombinedMinimumSize().Y
            : RowSize * 1.45f;
        return (rowHigh * shown) + (card.HistoryRoll.GetThemeConstant("separation") * (shown - 1));
    }

    /// <summary>
    /// The mark's line (`building-history.md §8.4`, D1179): who first worked what out here, and when — the sim's sentences, one a
    /// technique; shown only on a building that carries the mark (the refresh hid it before this).
    /// </summary>
    private static void WriteTheMark(SimWorld world, Card card, Workplace place)
    {
        IReadOnlyList<string> lines = world.FirstWorkedOutHere(place);
        if (lines.Count == 0)
        {
            return;
        }

        string text = string.Join("\n", lines);
        if (card.FirstWorkedOut.Text != text)
        {
            card.FirstWorkedOut.Text = text;
        }

        card.FirstWorkedOut.Visible = true;
        card.FirstWorkedOutPlaque.Visible = card.FirstWorkedOutPlaque.Texture is not null;
    }

    /// <summary>The plaque's painting (A468): <c>textures/ui/icons/marks/historic-plaque.png</c>, a moment's size beside body text.</summary>
    private const string PlaqueSet = "marks", PlaqueName = "historic-plaque";

    /// <summary>The History fold's visibility, set once per refresh and only when it changes (D947: a button hidden and shown again loses its click).</summary>
    private static void SettleTheHistory(Card card, bool shown)
    {
        if (card.HistoryToggle.Visible != shown)
        {
            card.HistoryToggle.Visible = shown;
        }

        bool open = shown && card.HistoryToggle.ButtonPressed;
        if (card.History.Visible != open)
        {
            card.History.Visible = open;
        }

        if (!shown)
        {
            card.HistoryRollFor = string.Empty;
        }
    }

    private static void ClearThePeople(Card card)
    {
        while (card.People.GetChildCount() > 0)
        {
            Node child = card.People.GetChild(0);
            card.People.RemoveChild(child);
            child.QueueFree();
        }
    }

    // ---- the small writers ----

    /// <summary>The shield on a card: the person's family's, or the household's — faded on a house nobody is left in.</summary>
    private static void TheFamilysShield(SimWorld world, Card card)
    {
        (string? OfPerson, string? OfHouse, bool Gone) wanted = card.Subject.Kind switch
        {
            CardKind.Villager => (world.FindVillager(card.Subject.Id)?.Surname, null, false),
            CardKind.Household when world.FindHousehold(card.Subject.Id) is Household home => (null, home.Surname, world.LivingMembersOf(home) == 0),
            _ => (null, null, false),
        };
        if (wanted != card.ShieldFor)
        {
            card.ShieldFor = wanted;
            FamilyShields.Put(card.PersonShield, wanted.OfPerson);
            FamilyShields.Put(card.HouseShield, wanted.OfHouse, wanted.Gone);
        }
    }

    /// <summary>The portrait on a person's card: put there when it is another person's, or they are older or in another trade — never made again while they are the same.</summary>
    private void ThePersonsPortrait(SimWorld world, Card card)
    {
        PortraitKey? wanted = card.Subject.Kind == CardKind.Villager && world.FindVillager(card.Subject.Id) is Villager who ? _map.PortraitKeyOf(world, who) : null;
        if (wanted != card.LikenessOf)
        {
            card.LikenessOf = wanted;
            card.Likeness.Texture = wanted is PortraitKey key ? VillagerPortraits.Of(key) : null;
            card.Likeness.Visible = wanted is not null;
        }
    }

    private static void Title(Card card, string text, bool renamable)
    {
        // ⭐ A TITLE STARTS WITH A CAPITAL (the screens review, findings 15 and 18, D1290): "town hall 1", "trading post 1" — a
        // building's name is lowercase inside a sentence and capitalised at a window's head, as the Menu's windows are.
        card.Named = text;
        card.Title.Text = Capitalise(text);
        card.Title.TooltipText = renamable ? "The quill renames it" : card.Title.Text;
    }

    private static void Status(Card card, bool working, string sentence)
    {
        card.Light.Texture = UiLook.Mark(working ? "light_working" : "light_stopped");
        card.Status.Text = Capitalise(sentence); // every status sentence starts with a capital, here, once (the screens review, finding 18, D1290)
        UiLook.Tint(card.Status, working ? UiLook.Text : LightStopped);
    }

    private static void Number(Card card, int slot, string value, string key)
    {
        card.Values[slot].Text = value;
        card.Keys[slot].Text = key;
    }

    /// <summary>Write where the door is when it is not on the front — or hide the line (`doors.md §12.4`).</summary>
    private static void DoorLine(Card card, string? said)
    {
        card.Door.Visible = said is not null;
        card.Door.Text = said ?? string.Empty;
    }

    /// <summary>Write the household's handcart line — or hide it, for a household with no cart (Slice H, `handcart.md §8`).</summary>
    private static void CartLine(Card card, string? said)
    {
        card.Cart.Visible = said is not null;
        card.Cart.Text = said ?? string.Empty;
    }

    /// <summary>Write the household's water line — amber while the jar is dry — or hide it (`water-need.md §5` step 6).</summary>
    /// <summary>The letters line (D868) — the sim's sentence, or hidden; amber while something waits on the village.</summary>
    private static void LettersLine(Card card, string? said, bool amber)
    {
        card.Letters.Visible = said is not null;
        card.Letters.Text = said ?? string.Empty;
        UiLook.Tint(card.Letters, amber ? LightStopped : UiLook.Faint);
    }

    private static void WaterLine(Card card, string? said, bool dry)
    {
        card.Water.Visible = said is not null;
        card.Water.Text = said ?? string.Empty;
        UiLook.Tint(card.Water, dry ? LightStopped : UiLook.Faint);
    }

    /// <summary>
    /// <i>"A jar of water, 87 of 120 — enough for 29 days."</i> while it lasts; <i>"… less than a day's; somebody will fill it at
    /// their next rest at home."</i> when it is low; the sim's own sentence once it is dry (D780,
    /// <see cref="SimWorld.WaterNoteFor"/>); null for a household nobody lives in. One copy for both cards and the probe.
    /// </summary>
    private static string? WaterSentence(SimWorld world, Household home)
    {
        int living = world.LivingMembersOf(home);
        if (living == 0)
        {
            return null;
        }

        if (world.WaterNoteFor(home) is string dry)
        {
            return dry + ".";
        }

        string jar = $"A jar of water, {home.Water:N0} of {world.Config.WaterJar:N0}";
        int aDay = world.Config.WaterPerPersonPerDay * living;
        if (aDay == 0)
        {
            return jar + ".";
        }

        int days = home.Water / aDay;
        if (home.Water > aDay * world.Config.WaterLowDays)
        {
            return $"{jar} — enough for {days:N0} {(days == 1 ? "day" : "days")}.";
        }

        // ⭐ Low enough to send somebody (`water_low_days`, D782): said, with when.
        string left = days == 0 ? "less than a day's" : $"{days:N0} {(days == 1 ? "day's" : "days'")}";
        return home.HasHome
            ? $"{jar} — {left} left; somebody will fetch more the next time one of them is home."
            : $"{jar} — {left} left; nobody can fetch more until they have a house.";
    }

    /// <summary>
    /// <i>"a handcart, 37 trips left"</i> — and who has it when it is out — or null for a household with none. One copy
    /// for the card and its probe.
    /// </summary>
    private static string? CartSentence(SimWorld world, Household home)
    {
        string? own = null;
        if (home.HandcartUses > 0)
        {
            string trips = home.HandcartUses == 1 ? "its last trip left" : $"{home.HandcartUses} trips left";
            own = $"a handcart, {trips}";
            for (int i = 0; i < home.MemberIds.Count; i++)
            {
                // The household's pushers only: a member out with the market's cart has not got this one (`handcart.md §13.5`).
                if (world.FindVillager(home.MemberIds[i]) is { Alive: true, PushingACart: true, CartForTheWorks: false } pusher)
                {
                    own = $"a handcart, {trips} — out with {pusher.Name}";
                    break;
                }
            }
        }

        // ⭐ A works' cart sleeping at this door (`handcart.md §13.2b`), named by its building, beside the household's own line.
        string? night = null;
        for (int i = 0; i < home.MemberIds.Count; i++)
        {
            if (world.FindVillager(home.MemberIds[i]) is { Alive: true } member
                && world.TheWorksCartSleepsWith(member)
                && world.FindWorkplace(member.WorkplaceId) is Workplace works)
            {
                night = $"the {works.Name} handcart stands here for the night";
                break;
            }
        }

        return own is null ? night : night is null ? own : $"{own}; {night}";
    }

    /// <summary>
    /// <i>"a handcart, 37 trips left"</i> for a market or a post — and which worker has it out — or null for one with none
    /// (`handcart.md §13.5`). One copy for the card and its probe; the household's is <see cref="CartSentence"/>.
    /// </summary>
    private static string? WorksCartSentence(SimWorld world, Workplace works)
    {
        if (works.HandcartUses <= 0)
        {
            return null;
        }

        string trips = works.HandcartUses == 1 ? "its last trip left" : $"{works.HandcartUses} trips left";
        for (int i = 0; i < works.WorkerIds.Count; i++)
        {
            if (world.FindVillager(works.WorkerIds[i]) is { Alive: true, CartForTheWorks: true, PushingACart: true } pusher)
            {
                // Out on the road, or sleeping at the holder's door for the night (`handcart.md §13.2b`).
                return world.TheWorksCartSleepsWith(pusher)
                    ? $"a handcart, {trips} — at {pusher.Name}'s door for the night"
                    : $"a handcart, {trips} — out with {pusher.Name}";
            }
        }

        return $"a handcart, {trips}";
    }

    /// <summary>Write the condition line and weather the portrait — or hide the line, for a thing with no row.</summary>
    private static void Wear(
        Card card, WearReport? report, SimConfig config, bool isABridge = false, bool closed = false, string? keptOpenBecause = null,
        bool isACemetery = false)
    {
        (string Text, bool Warn)? line = isACemetery ? CemeteryWearLine(report) : WearLine(report, config, isABridge, closed, keptOpenBecause);
        card.Established.Visible = report is not null;
        card.Established.Text = report is WearReport r ? EstablishedLine(r.Raised, config) : string.Empty;
        card.Wear.Visible = line is not null;
        card.Portrait.Wear = report?.State ?? Condition.Sound;
        if (line is { } said)
        {
            card.Wear.Text = said.Text;
            UiLook.Tint(card.Wear, said.Warn ? LightStopped : UiLook.Soft);
        }
    }

    /// <summary>
    /// ⭐ W8's fire (`fire-and-blight.md §5.2.3`, D1021): burnt down, scorched, at risk in a dry summer, or a family taken in — said
    /// in the wear line's place, amber, while it is true; the wear comes back when it is mended or the summer ends.
    /// </summary>
    private static void FireOverWear(Card card, string? fire)
    {
        if (fire is null)
        {
            return;
        }

        card.Wear.Visible = true;
        card.Wear.Text = fire;
        UiLook.Tint(card.Wear, LightStopped);
    }

    /// <summary>The household card's fire line: where a burnt-out family sleeps, or what the fire did or may do to its house.</summary>
    internal static string? FireLineFor(SimWorld world, Household home) =>
        world.IsTakenIn(home)
            ? $"Burnt out of their house — taken in by the {world.HouseKeptBy(home).Name} household until it is raised again."
            : world.FireSiteOf(home) is GridPos at ? world.FireLineAt(at) : null;

    /// <summary>
    /// ⭐ THE DAY IT WAS ESTABLISHED (`the-cards.md §6`, D784, Joe: <i>"every building should have an 'Established: Spring 23,
    /// year 16' type of date in its card"</i>) — the day the building now standing was finished, in the calendar a birthday
    /// is written in; the founding said as the founding.
    /// </summary>
    private const string CameWithTheFounders = "Came with the founders.";

    internal static string EstablishedLine(ulong raised, SimConfig config) =>
        raised == 0 ? $"Established at the founding — {SimClock.FromTick(0, config)}." : $"Established {SimClock.FromTick(raised, config)}.";

    /// <summary>
    /// A building's condition in a sentence (`building-condition.md §4.2, §6`; Joe, D556: <i>"described state + % wear"</i>)
    /// — the state, its share of the way to fallen in, and what comes next and when. Null for a thing with no row.
    /// </summary>
    /// <remarks>
    /// Amber from <i>worn</i> on: that is the state a repair is raised at, and the one a player might want to look into
    /// (is there timber? are there builders?). A sound building says when it was raised or last mended, so the line is
    /// never empty and a fresh repair can be seen to have happened.
    /// </remarks>
    /// <summary>
    /// A cemetery's condition in its own words (W4, `cemetery.md §5.2`; Joe's call 9): its groundskeeper keeps it, not the builders,
    /// and it never closes — wild, its dead are still there.
    /// </summary>
    internal static (string Text, bool Warn)? CemeteryWearLine(WearReport? report) => report is not WearReport { Percent: int percent } r
        ? null
        : r.State switch
        {
            Condition.Sound => ($"Kept · {percent}% worn.", false),
            Condition.Worn => ($"Untidy · {percent}% — a season's keeping makes it sound again.", true),
            Condition.Failing => ($"Overgrown · {percent}% — a season's keeping makes it sound again.", true),
            _ => ($"Wild · {percent}% — its dead are still there, under the grass; a season's keeping makes it sound again.", true),
        };

    internal static (string Text, bool Warn)? WearLine(
        WearReport? report, SimConfig config, bool isABridge = false, bool closed = false, string? keptOpenBecause = null)
    {
        ArgumentNullException.ThrowIfNull(config);
        if (report is not WearReport r)
        {
            return null;
        }

        if (r.Percent is not int percent)
        {
            return ("Built to last — it does not wear.", false);
        }

        // Seasons when the end is near, years while it is far: "about 27 seasons" is a number, "about 7 years" is a sentence.
        string toRuin = r.SeasonsToRuin is <= 8 ? About(r.SeasonsToRuin, "season") : About(r.YearsToNext, "year");
        return r.State switch
        {
            Condition.Sound => (
                $"Sound · {percent}% worn — {(r.Mended ? "mended" : "raised")} {SimClock.FromTick(r.Since, config).SeasonAndYear()}.",
                false),
            Condition.Worn => (
                $"Worn · {percent}% — the builders will see to it; it fails in {About(r.YearsToNext, "year")} without repair.",
                true),
            Condition.Failing => (
                isABridge
                    ? $"Failing · {percent}% — it slows the crossing, and closes within {toRuin} without repair."
                    : $"Failing · {percent}% — it falls in within {toRuin} without repair.",
                true),
            _ => (
                !isABridge ? $"Fallen in · {percent}% — closed until it is mended or pulled down."
                    : closed ? $"Fallen in · {percent}% — closed to crossing until it is mended."
                    : keptOpenBecause is string why ? $"Fallen in · {percent}% — {why}"
                    : $"Fallen in · {percent}% — it closes at the season's turn unless somebody is on it.",
                true),
        };
    }

    /// <summary>
    /// ⭐ The probe's <c>worn:</c> line (`building-condition.md §6`, D556) — the view has no tests (D11), so the rules the
    /// cards and the map read are posed here at their edges: each state a tick short and on the tick, the percentage at
    /// each threshold, a winter's extra, a repair's reset, a row that never wears, and the map's steps getting darker.
    /// </summary>
    internal static string TheWearReadsTrue(SimConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        var faults = new List<string>();
        var row = new BuildingRow
        {
            Id = 99,
            Name = "a timber thing",
            // 7A (D1228): a timber building's years are its row's — the warehouse's, as every timber row's.
            WearsInYears = config.RowOf(BuildingKind.Warehouse).WearsInYears,
            FailsInYears = config.RowOf(BuildingKind.Warehouse).FailsInYears,
            RuinedInYears = config.RowOf(BuildingKind.Warehouse).RuinedInYears,
        };
        var stone = new BuildingRow { Id = 98, Name = "a stone thing" };
        ulong year = (ulong)config.TicksPerYear;

        foreach ((Condition state, int years) in new[]
        {
            (Condition.Worn, row.WearsInYears), (Condition.Failing, row.FailsInYears), (Condition.Ruin, row.RuinedInYears),
        })
        {
            ulong at = (ulong)years * year;
            if (ConditionRules.Of(at - 1, row, config) >= state || ConditionRules.Of(at, row, config) != state)
            {
                faults.Add($"{state} does not begin on its tick ({years} years)");
            }

            if (ConditionRules.PercentWorn(at, row, config) != years * 100 / row.RuinedInYears)
            {
                faults.Add($"{state} reads {ConditionRules.PercentWorn(at, row, config)}%, not {years * 100 / row.RuinedInYears}");
            }
        }

        ulong firstWinter = 3UL * (ulong)config.TicksPerSeason;
        ulong extra = (ulong)config.TicksPerSeason * (ulong)config.WinterWearExtraPercent / 100UL;
        if (ConditionRules.WearTicks(firstWinter - 1, 0, firstWinter, config) != 1 + extra)
        {
            faults.Add("a winter begun does not add its extra");
        }

        ulong wornAt = (ulong)row.WearsInYears * year;
        if (ConditionRules.Of(0, wornAt - 1, wornAt, row, config) != Condition.Sound)
        {
            faults.Add("a repair does not put the clock back");
        }

        if (ConditionRules.Of(0, 0, 1000UL * year, stone, config) != Condition.Sound
            || ConditionRules.PercentWorn(1000UL * year, stone, config) is not null
            || WearLine(new WearReport(Condition.Sound, null, null, null, 0, false), config)?.Text.Contains("does not wear", StringComparison.Ordinal) != true)
        {
            faults.Add("a row that never wears wears, or says it does");
        }

        float last = float.MaxValue;
        foreach (Condition state in new[] { Condition.Sound, Condition.Worn, Condition.Failing, Condition.Ruin })
        {
            float luminance = VillageMap.Weathered(VillageMap.HomeColour, state).Luminance;
            if (luminance >= last)
            {
                faults.Add($"a {state} house is no darker than the step before");
            }

            last = luminance;
        }

        return faults.Count == 0
            ? $"[widths] worn: ✅ worn / failing / fallen in begin on their tick at {row.WearsInYears} / {row.FailsInYears} / {row.RuinedInYears} years and read {row.WearsInYears * 100 / row.RuinedInYears} / {row.FailsInYears * 100 / row.RuinedInYears} / 100%, a winter adds {extra} ticks, a repair resets, stone never wears, and each state draws darker than the last"
            : $"[widths] worn: ⛔ {string.Join("; ", faults)}";
    }

    /// <summary><i>"about 3 years"</i>, <i>"about 1 season"</i>, or <i>"no time"</i> at zero.</summary>
    private static string About(int? count, string unit) => count switch
    {
        null or <= 0 => "no time",
        1 => $"about 1 {unit}",
        int n => $"about {n} {unit}s",
    };

    private static string TradeWordFor(SimWorld world, Villager villager)
    {
        // A pupil is a student on the card as in the roster (Joe, 2026-11-22) — the same person never two words.
        if (villager.IsPupil)
        {
            return "student";
        }

        if (!villager.CanWork)
        {
            return villager.LifeStage == LifeStage.Child ? "child" : "elder";
        }

        // Lowercase, as the roster says it (`TradeOf`) — the household's list read *Forester* beside *student* (the screens review,
        // finding 17, D1290); the subtitle capitalises it at its head.
        return world.FindWorkplace(villager.WorkplaceId) is Workplace job
            ? ProfessionName(world, job.Kind).ToLowerInvariant()
            : "laborer";
    }

    /// <summary>Which generation in the valley, in words — "first" for the founders and every grown nomad (`house-tiers.md §4.4`).</summary>
    private static string GenerationInTheValley(int generation)
    {
        string[] words = { "first", "second", "third", "fourth", "fifth", "sixth", "seventh", "eighth", "ninth", "tenth" };
        string which = generation >= 1 && generation <= words.Length ? words[generation - 1] : $"{generation}th";
        return $"{which} generation in the valley";
    }

    private static string Capitalise(string text) =>
        text.Length == 0 ? text : char.ToUpperInvariant(text[0]) + text[1..];

    // ---------------------------------------------------------------
    //  The probe line
    // ---------------------------------------------------------------

    /// <summary>
    /// A person's card at its fullest holds 268, clips nothing, and has every section — <b>a probe
    /// line</b> (D431, Joe: <i>"copy off screen, no real hierarchy of information. nothing about tools"</i>).
    /// </summary>
    /// <remarks>
    /// Posed on the labels, as the building cards are, so the sim is not touched: a note three
    /// lines long, a worn tool, all three needs wanting, six skills with forty-letter names. Then
    /// every label on the card is asked whether it may trim — a person's card may not.
    /// </remarks>
    private string ThePersonsCardHoldsItsShape()
    {
        SimWorld world = _loop.World;
        var faults = new List<string>();
        Villager villager = world.Villagers.First(v => v.Alive);
        OpenCard(new CardSubject(CardKind.Villager, villager.Id));
        Card card = _selectedCard!;
        VillagerParts p = card.Person;

        if (!p.Box.Visible || card.Portrait.Visible || card.Numbers.Visible)
        {
            faults.Add("a person's card shows a building's parts, or not its own sections");
        }

        if (card.Subtitle.Text.Length == 0 || card.Status.Text.Length == 0)
        {
            faults.Add("a person's card has no subtitle or no status");
        }

        // Every trade the village knows, and no other (D502 — `spoilers:` checks the hidden ones by name).
        int trades = System.Enum.GetValues<JobKind>().Count(t => TradeKnown(t) || villager.PinnedTrade == t);
        if (p.Keep.ItemCount != trades + 1)
        {
            faults.Add($"the Kept-on dropdown offers {p.Keep.ItemCount} items, not the village plus {trades} known trades");
        }

        int kept = villager.PinnedTrade is JobKind pinned ? p.KeepTrades.IndexOf(pinned) + 1 : 0;
        if (p.Keep.Selected != kept)
        {
            faults.Add($"the dropdown reads item {p.Keep.Selected} for a villager kept on item {kept}");
        }

        // ⭐ THE WIDEST FULL NAME THE LISTS CAN MAKE FITS THE HEAD WITHOUT ITS ELLIPSIS (D467). The
        // head may trim a player's forty-letter rename; it must never trim a person's own name.
        // Widths add, so the widest prefix, suffix and surname make the widest name; asked the way
        // every other label on the card is — untrimmed, does the card widen?
        Font titleFont = card.Title.GetThemeFont("font");
        int titleSize = card.Title.GetThemeFontSize("font_size");
        float Measure(string text) => titleFont.GetStringSize(text, HorizontalAlignment.Left, -1, titleSize).X;
        string widestName = world.Config.FirstNamePrefixes.MaxBy(Measure)
            + world.Config.FirstNameSuffixes.MaxBy(Measure) + " " + world.Config.HouseholdNames.MaxBy(Measure);
        card.Title.Text = widestName;
        card.Title.ClipText = false;
        card.Title.TextOverrunBehavior = TextServer.OverrunBehavior.NoTrimming;
        ForceUpdateTransform();
        float namedWide = card.Panel.GetCombinedMinimumSize().X;
        card.Title.ClipText = true;
        card.Title.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        if (namedWide > CardWidth + 1f)
        {
            faults.Add($"the widest full name, {widestName}, widens the card to {namedWide:F0} — the head would cut it");
        }

        // The fullest a person's card can be.
        string longest = "A status line that runs on for a good deal longer than any the sim writes, to see that it wraps inside the card rather than widening it.";
        card.Title.Text = new string('W', SimWorld.NameLengthLimit);
        card.Subtitle.Text = $"Woodcutter · 88 · {new string('H', SimWorld.NameLengthLimit)} household"
            + "\nBorn Day 30, Summer, 88 years before the founding";
        card.Status.Text = longest;
        p.Job.Text = $"Woodcutter at {new string('W', SimWorld.NameLengthLimit)}";
        p.ToolSection.Visible = true;
        p.ToolBar.Visible = true;
        // ⚠️ The longest the row can read (D446): every kind's name and its full uses, or no tool.
        string longestTool = "No tool — works slower";
        foreach (Goods tool in world.GoodsCatalog.ToolsBestFirst)
        {
            GoodRow row = world.GoodsCatalog[tool];
            string text = $"{Capitalise(row.Name)} — {row.ToolUses} / {row.ToolUses}";
            longestTool = text.Length > longestTool.Length ? text : longestTool;
        }

        p.ToolUses.Text = longestTool;
        foreach ((PanelContainer Pill, Label) need in p.Needs)
        {
            // "Plain diet" is the longest word the row says (W6; "Unsettled" until then); every pill shown, as an adult's are.
            need.Pill.Visible = true;
            SetNeed(need, false, "Plain diet", longest);
        }

        p.SkillsSection.Visible = true;
        while (p.Skills.Count < 6)
        {
            AddSkillRow(p);
        }

        foreach ((VBoxContainer row, Label name, Label years, ProgressBar _) in p.Skills)
        {
            row.Visible = true;
            name.Text = new string('W', SimWorld.NameLengthLimit);
            years.Text = "seventy-seven years";
        }

        ForceUpdateTransform();
        float wide = card.Panel.GetCombinedMinimumSize().X;
        if (wide > CardWidth + 1f)
        {
            faults.Add($"a person's card at its fullest widens to {wide:F0}");
        }

        // ⛔ Nothing on a person's card trims (Joe: "copy off screen").
        var clipping = new List<string>();
        void Look(Node node)
        {
            if (node is Label label && label.IsVisibleInTree()
                && (label.ClipText || label.TextOverrunBehavior != TextServer.OverrunBehavior.NoTrimming)
                && !ReferenceEquals(label, card.Title))
            {
                clipping.Add($"\"{(label.Text.Length > 24 ? label.Text[..24] + "…" : label.Text)}\"");
            }

            foreach (Node child in node.GetChildren())
            {
                Look(child);
            }
        }

        Look(card.Panel);
        if (clipping.Count > 0)
        {
            faults.Add($"{clipping.Count} label(s) on a person's card may trim: {string.Join(", ", clipping)}");
        }

        float tall = card.Panel.GetCombinedMinimumSize().Y;
        CloseCard(card);
        RefreshCards(world);

        return faults.Count == 0
            ? $"[widths] villager card: ✅ subtitle, a banner, WORK with a {p.Keep.ItemCount}-item dropdown, TOOL, NEEDS, six SKILLS and the jumps; at its fullest {wide:F0} wide and {tall:F0} tall; no label trims (the title's ellipsis is the head's); the widest full name, {widestName}, whole in the head ({namedWide:F0} wide)"
            : $"[widths] villager card: ⛔ {string.Join("; ", faults)}";
    }

    /// <summary>
    /// A card of every kind opens, holds its width, drags, pins and is replaced — <b>a probe line</b> (D376).
    /// </summary>
    /// <summary>
    /// ⭐ Nothing the village has not learned is offered — <b>a probe line</b> (D502, Joe's B7 note).
    /// </summary>
    /// <remarks>
    /// At the founding: the cart's card lists no unknown good, the stock limits and the bar's <i>more ▾</i>
    /// hide it whole, and a villager's dropdown offers no trade the Professions panel hides. Then the three
    /// learned-by-doing flags are posed known in the view (never in the sim) and the strip refreshed — the
    /// path every real unlock takes — and each must come back; put back after.
    /// </remarks>
    private string NothingUnlearnedIsOffered()
    {
        SimWorld world = _loop.World;
        var faults = new List<string>();
        var unknownGoods = Enumerable.Range(0, world.GoodsCatalog.Count).Select(g => (Goods)g).Where(g => !GoodKnown(g)).ToList();
        var unknownTrades = System.Enum.GetValues<JobKind>().Where(t => !TradeKnown(t)).ToList();
        if (!unknownGoods.Contains(Goods.IronTools) || !unknownGoods.Contains(Goods.Flour) || !unknownGoods.Contains(Goods.Bread)
            || !unknownGoods.Contains(Goods.Clothing) || !unknownGoods.Contains(Goods.Handcart)
            || !unknownGoods.Contains(Goods.Barley))
        {
            faults.Add($"the founding knows goods it should not: unknown are only {string.Join(", ", unknownGoods)}");
        }

        if (!unknownTrades.Contains(JobKind.Smith) || !unknownTrades.Contains(JobKind.Quarrier) || !unknownTrades.Contains(JobKind.Miner)
            || !unknownTrades.Contains(JobKind.Miller) || !unknownTrades.Contains(JobKind.Baker) || !unknownTrades.Contains(JobKind.Tailor)
            || !unknownTrades.Contains(JobKind.Carpenter) || !unknownTrades.Contains(JobKind.Brewer)
            || !unknownTrades.Contains(JobKind.TavernKeeper) || !unknownTrades.Contains(JobKind.Priest))
        {
            faults.Add($"the founding knows trades it should not: unknown are only {string.Join(", ", unknownTrades)}");
        }

        StoreBuilding cart = world.StoreBuildings[0];
        Villager villager = world.Villagers[0];

        void Ask(string when, bool learned)
        {
            OpenCard(new CardSubject(CardKind.Store, cart.Id));
            foreach ((Goods goods, HBoxContainer row, Label _, Label _, Button _) in _selectedCard!.Controls.Storage)
            {
                bool offered = row.Visible;
                bool should = cart.Store[goods] > 0 || (cart.CanEverHold(goods) && GoodKnown(goods)); // what it holds, always (D1256: the chest)
                if (offered != should)
                {
                    faults.Add($"{when}: the cart's {world.GoodsCatalog.NameOf(goods)} row is {(offered ? "shown" : "hidden")}");
                }

                // Only a good the cart can hold appears on it when learned — hay never does (D590: a barn's alone); the
                // check above already holds every row to `CanEverHold`.
                if (unknownGoods.Contains(goods) && cart.CanEverHold(goods) && offered != learned)
                {
                    faults.Add($"{when}: the cart {(offered ? "offers" : "hides")} {world.GoodsCatalog.NameOf(goods)}");
                }
            }

            foreach ((Goods goods, Control[] cells) in _goodRows)
            {
                if (unknownGoods.Contains(goods) && cells[0].Visible != learned)
                {
                    faults.Add($"{when}: a stock-limit or more ▾ row {(learned ? "hides" : "offers")} {world.GoodsCatalog.NameOf(goods)}");
                }
            }

            OpenCard(new CardSubject(CardKind.Villager, villager.Id));
            List<JobKind> offeredTrades = _selectedCard!.Person.KeepTrades;
            foreach (JobKind trade in unknownTrades)
            {
                if (offeredTrades.Contains(trade) != learned && villager.PinnedTrade != trade)
                {
                    faults.Add($"{when}: the dropdown {(learned ? "lacks" : "offers")} Always {world.JobsCatalog.NameOf(trade)}");
                }
            }

            if (_selectedCard.Person.Keep.ItemCount != offeredTrades.Count + 1)
            {
                faults.Add($"{when}: the dropdown has {_selectedCard.Person.Keep.ItemCount} items for {offeredTrades.Count} trades");
            }
        }

        Ask("at the founding", learned: false);

        (bool quarry, bool mine, bool smithy, bool mill, bool bakery, bool trade, bool tailor, bool workshop) = (_quarryKnown, _mineKnown, _smithyKnown, _millKnown, _bakeryKnown, _hallTradeKnown, _tailorKnown, _workshopKnown);
        (_quarryKnown, _mineKnown, _smithyKnown, _millKnown, _bakeryKnown, _hallTradeKnown, _tailorKnown, _workshopKnown) = (true, true, true, true, true, true, true, true);
        bool school = _schoolKnown;
        _schoolKnown = true;
        bool barn = _barnKnown;
        _barnKnown = true;
        bool barley = _barleyKnown;
        _barleyKnown = true;
        (bool rye, bool garden) = (_ryeKnown, _gardenKnown);
        (_ryeKnown, _gardenKnown) = (true, true); // 7D: rye and the garden's five
        (bool brewery, bool tavern, bool cemetery, bool herbalist, bool infirmary) =
            (_breweryKnown, _tavernKnown, _cemeteryKnown, _herbalistsHutKnown, _infirmaryKnown);
        (_breweryKnown, _tavernKnown, _cemeteryKnown, _herbalistsHutKnown, _infirmaryKnown) = (true, true, true, true, true);
        bool chapel = _chapelKnown;
        _chapelKnown = true; // 7B: the priest is offered once the chapel is known
        (bool orchard, bool apiary) = (_orchardKnown, _apiaryKnown);
        (_orchardKnown, _apiaryKnown) = (true, true); // 7C: the fruit, honey, the three drinks and the beekeeper
        (bool creamery, bool smokehouse) = (_creameryKnown, _smokehouseKnown);
        (_creameryKnown, _smokehouseKnown) = (true, true); // 7G: milk, cheese, the smoked two, the dairy hand and the smoker
        (bool sawpit, bool masonsYard, bool clayPit, bool kiln) = (_sawpitKnown, _masonsYardKnown, _clayPitKnown, _kilnKnown);
        (_sawpitKnown, _masonsYardKnown, _clayPitKnown, _kilnKnown) = (true, true, true, true); // 7H: the six materials and four trades
        HashSet<Goods> wildHad = _wildHad;
        _wildHad = KnownOnceHad(world).ToHashSet(); // 7E and 7F: each kind as if had
        // W10 (call 8): wool is known from the sim's own state, not a flag — three fleeces in a store, taken back after.
        StoreBuilding? woolStore = world.StoreBuildings.FirstOrDefault(s => s.CanEverHold(Goods.Wool));
        int fleeces = woolStore?.Store.Add(Goods.Wool, world.GoodsCatalog[Goods.WoolCoat].SewnFrom.AmountOf(Goods.Wool)) ?? 0;
        RefreshTheStrip();
        Ask("all learned", learned: true);
        if (fleeces > 0)
        {
            woolStore!.Store.TryTake(Goods.Wool, fleeces);
        }

        (_quarryKnown, _mineKnown, _smithyKnown, _millKnown, _bakeryKnown, _hallTradeKnown, _tailorKnown, _workshopKnown) = (quarry, mine, smithy, mill, bakery, trade, tailor, workshop);
        _schoolKnown = school;
        _barnKnown = barn;
        _barleyKnown = barley;
        (_ryeKnown, _gardenKnown) = (rye, garden);
        (_breweryKnown, _tavernKnown, _cemeteryKnown, _herbalistsHutKnown, _infirmaryKnown) = (brewery, tavern, cemetery, herbalist, infirmary);
        _chapelKnown = chapel;
        (_orchardKnown, _apiaryKnown) = (orchard, apiary);
        (_creameryKnown, _smokehouseKnown) = (creamery, smokehouse);
        (_sawpitKnown, _masonsYardKnown, _clayPitKnown, _kilnKnown) = (sawpit, masonsYard, clayPit, kiln);
        _wildHad = wildHad;
        RefreshTheStrip();
        RefreshCards(world);
        bool putBack = !GoodKnown(Goods.IronTools) && !_selectedCard!.Person.KeepTrades.Contains(JobKind.Smith);
        if (!putBack)
        {
            faults.Add("putting the flags back left iron tools or the smith offered");
        }

        while (_cards.Count > 0)
        {
            CloseCard(_cards[0]);
        }

        return faults.Count == 0
            ? $"[widths] spoilers: ✅ at the founding nothing unlearned is offered ({string.Join(", ", unknownGoods.Select(world.GoodsCatalog.NameOf))}; "
                + $"{string.Join(", ", unknownTrades.Select(world.JobsCatalog.NameOf))}) in the cart, the stock limits, the bar's more or the dropdown; "
                + "all appear when learned, and go again when put back"
            : $"[widths] spoilers: ⛔ {string.Join("; ", faults)}";
    }

    /// <summary>The builder's hut site a pose marked, cancelled; nothing if none was marked.</summary>
    private static void CancelTheSite(SimWorld world, Workplace? marked)
    {
        if (marked is not null)
        {
            world.CancelConstruction(marked);
        }
    }

    /// <summary>A workplace posed standing on a copy of the village read back from a save, and the site marked for it, if one was.</summary>
    private readonly record struct PosedWorkplace(SimWorld World, Workplace Place, Workplace Subject, Workplace? Marked);

    /// <summary>
    /// ⭐ The probe's way to a standing workplace (D1173, D1179): the probe's valley has none by its card lines, so its first
    /// workplace — or a builder's hut site marked for the pose — is stood up on a copy read back from a save, with
    /// <paramref name="edit"/> writing what the line wants into the copy (its workplace node, the whole document); the running
    /// village is never touched but for the site, which the caller cancels (<c>CancelTheSite</c>).
    /// </summary>
    private PosedWorkplace? PoseAStandingWorkplace(Action<System.Text.Json.Nodes.JsonObject, System.Text.Json.Nodes.JsonObject, Workplace> edit)
    {
        SimWorld world = _loop.World;
        Workplace? marked = null;
        Workplace? place = world.Workplaces.Count > 0 ? world.Workplaces[0] : null;
        GridPos founding = world.Map.FoundingSite;
        for (int r = 3; r < 20 && place is null; r++)
        {
            for (int dx = -r; dx <= r && place is null; dx++)
            {
                var tile = new GridPos(founding.X + dx, founding.Y + r);
                if (world.CanBuildAt(BuildingKind.BuilderHut, tile).Allowed && world.Mark(BuildingKind.BuilderHut, tile).Allowed)
                {
                    marked = place = world.Workplaces.Find(w => w.Construction is { IsFinished: false } site && site.Kind == BuildingKind.BuilderHut);
                }
            }
        }

        if (place is null)
        {
            return null;
        }

        System.Text.Json.Nodes.JsonObject document = Kith.Sim.Persistence.SaveGame.Capture(_loop, "probe", "probe", "probe");
        foreach (System.Text.Json.Nodes.JsonNode? node in document["world"]!["workplaces"]!.AsArray())
        {
            if (node!["id"]!.GetValue<int>() == place.Id)
            {
                node.AsObject().Remove("construction");
                edit(node.AsObject(), document, place);
            }
        }

        SimWorld copy = Kith.Sim.Persistence.SaveGame.Load(
            System.Text.Json.Nodes.JsonNode.Parse(Kith.Sim.Persistence.SaveFile.TextOf(document))!.AsObject(), world.Config, null).World;
        if (copy.FindWorkplace(place.Id) is not { IsSite: false } subject)
        {
            CancelTheSite(world, marked);
            return null;
        }

        return new PosedWorkplace(copy, place, subject, marked);
    }

    /// <summary>
    /// ⭐ Probe `historic:` (`building-history.md §8.4`, D1179): a building where a technique was first worked out says so on its
    /// card, in the sim's own sentence and inside the card's width, and Remove refuses it with the sim's reason; a building with
    /// no mark shows no line. Posed on a copy read back from a save (`PoseAStandingWorkplace`): the first technique, worked out
    /// in Year 32 by the village's first villager at the posed workplace.
    /// </summary>
    private string TheCardSaysWhereSomethingWasFirstWorkedOut()
    {
        SimWorld world = _loop.World;
        var faults = new List<string>();
        int technique = Enumerable.Range(0, world.TechniquesCatalog.Count).FirstOrDefault(t => world.TechniquesCatalog[t] is not null, -1);
        if (technique < 0 || world.Villagers.Count == 0)
        {
            return "[widths] historic: ⛔ no technique or nobody to pose the mark with";
        }

        int finder = world.Villagers[0].Id;
        ulong when = 31UL * (ulong)world.Config.TicksPerYear;
        PosedWorkplace? posedCopy = PoseAStandingWorkplace((_, document, place) =>
        {
            System.Text.Json.Nodes.JsonArray known = document["world"]!["records"]!["known"]!.AsArray();
            for (int i = known.Count - 1; i >= 0; i--)
            {
                if (known[i]![0]!.GetValue<int>() == technique)
                {
                    known.RemoveAt(i);
                }
            }

            known.Add(new System.Text.Json.Nodes.JsonArray(technique, finder, (int)when, place.Id));
        });
        if (posedCopy is not PosedWorkplace copy)
        {
            return "[widths] historic: ⛔ no workplace to pose the mark on and nowhere to mark one";
        }

        IReadOnlyList<string> lines = copy.World.FirstWorkedOutHere(copy.Subject);
        string said = lines.Count == 1 ? lines[0] : $"{lines.Count} lines";
        float wide = 0f;
        if (lines.Count != 1)
        {
            faults.Add($"the posed copy reads {said}");
        }
        else
        {
            OpenCard(new CardSubject(CardKind.Workplace, copy.Place.Id));
            Card card = _selectedCard!;
            WriteTheMark(copy.World, card, copy.Subject);
            ForceUpdateTransform();
            wide = card.Panel.GetCombinedMinimumSize().X;
            if (!card.FirstWorkedOut.Visible || card.FirstWorkedOut.Text != lines[0])
            {
                faults.Add($"the card reads \"{card.FirstWorkedOut.Text}\"{(card.FirstWorkedOut.Visible ? string.Empty : " (hidden)")}");
            }

            // ⭐ A468: its painted plaque beside the line, the woodcut icon at a moment's master size.
            Texture2D? painted = card.FirstWorkedOutPlaque.Texture;
            if (!card.FirstWorkedOutPlaque.Visible || painted is null || painted != UiIcons.Find(PlaqueSet, PlaqueName) || painted.GetWidth() != 104)
            {
                faults.Add($"the plaque beside it is {(card.FirstWorkedOutPlaque.Visible ? "shown" : "hidden")}, {(painted is null ? "unpainted" : $"{painted.ResourcePath} at {painted.GetWidth()}")} (want shown, {UiIcons.PathOf(PlaqueSet, PlaqueName)} at 104)");
            }

            if (wide > CardWidth + 1f)
            {
                faults.Add($"the line widens the card to {wide:F0}");
            }

            // The same card refreshed from the running village, where this building carries no mark: the line goes.
            RefreshCards(world);
            if (card.FirstWorkedOut.Visible)
            {
                faults.Add($"refreshed on a building with no mark, the card still shows \"{card.FirstWorkedOut.Text}\"");
            }

            if (card.FirstWorkedOutPlaque.Visible)
            {
                faults.Add("refreshed on a building with no mark, the card still shows its plaque");
            }

            CloseCard(card);
        }

        PlacementVerdict refused = copy.World.MarkDemolition(copy.Subject.Tile);
        if (refused.Allowed || refused.Reason != copy.World.WhyItIsKept(copy.Subject))
        {
            faults.Add($"Remove on it: {(refused.Allowed ? "allowed" : $"\"{refused.Reason}\"")}");
        }

        // ⭐ A468: the glint on the map — asked of the posed building, and of the same building stood up plain on a second copy
        // (standing, so the answer is the mark's and not the site's).
        PosedWorkplace? plain = PoseAStandingWorkplace((_, _, _) => { });
        faults.AddRange(VillageMap.TheHistoricTouchHolds(copy.World, copy.Subject, plain?.World, plain?.Subject));
        CancelTheSite(world, plain?.Marked);

        CancelTheSite(world, copy.Marked);
        RefreshCards(world);
        return faults.Count == 0
            ? $"[widths] historic: ✅ \"{said}\" on {copy.Subject.Name}'s card (posed on a copy), {wide:F0} wide, its painted plaque beside it; none on a building with no mark; Remove refuses it — \"{refused.Reason}\"; the glint's two paintings there, its six frames in order in its {VillageMap.GlintLasts:F1} s of every {VillageMap.GlintPeriod:F0}, from the corner toward the light, on the marked building only (A468)"
            : $"[widths] historic: ⛔ {string.Join("; ", faults)}";
    }

    /// <summary>
    /// ⭐ Probe `history:` (`building-history.md §4`, D1172), twelve years in: a workplace's History fold — folded, the sim's gist;
    /// opened, the sim's sentence and a row a name, longest first, within the card's width — and a name opens that person's page.
    /// The workplace with the longest roll when one stands; the probe's unattended village has none by then, so otherwise the
    /// history is posed on a copy of the village read back from a save (the barley line's way: the running village is never
    /// touched) — its first workplace standing, with 1,080 bread made and two of the village's people on its roll (dead or alive: the probe's village has died by then, and the roll keeps the dead).
    /// </summary>
    private string TheCardKeepsTheBuildingsHistory()
    {
        SimWorld world = _loop.World;
        var faults = new List<string>();
        Workplace? place = world.Workplaces.Where(w => !w.IsSite)
            .OrderByDescending(w => w.Roll.Count).ThenBy(w => w.Id).FirstOrDefault();
        SimWorld subjectWorld = world;
        Workplace? subject = place is { Roll.Count: > 0 } ? place : null;
        string posedNote = string.Empty;
        Workplace? marked = null;
        if (subject is null)
        {
            List<Villager> people = world.Villagers.Take(2).ToList(); // the village is dead by now: the roll keeps the dead (§2)
            if (people.Count < 2)
            {
                return $"[widths] history: ⛔ fewer than two people for its roll ({people.Count} villagers)";
            }

            int year = world.Config.TicksPerYear, season = world.Config.TicksPerSeason;
            PosedWorkplace? posedCopy = PoseAStandingWorkplace((node, _, _) =>
            {
                node["made_ever"] = new System.Text.Json.Nodes.JsonArray(new System.Text.Json.Nodes.JsonArray((int)Goods.Bread, 1080));
                node["roll"] = new System.Text.Json.Nodes.JsonArray(
                    new System.Text.Json.Nodes.JsonArray(people[1].Id, 0, 2 * season),
                    new System.Text.Json.Nodes.JsonArray(people[0].Id, 0, (11 * year) + season));
            });
            if (posedCopy is not PosedWorkplace copy)
            {
                return $"[widths] history: ⛔ no workplace to pose the history on and nowhere to mark one ({world.Workplaces.Count} workplaces)";
            }

            (subjectWorld, place, subject, marked) = (copy.World, copy.Place, copy.Subject, copy.Marked);
            posedNote = " (posed on a copy: the probe's village has no workplace standing)";
            if (subject.Roll.Count != 2)
            {
                CancelTheSite(world, marked);
                return "[widths] history: ⛔ the posed copy did not read back the workplace's history";
            }
        }

        bool wasOpen = _historyOpen;
        _historyOpen = false;
        BuildingHistory history = subjectWorld.TheHistoryOf(subject);
        OpenCard(new CardSubject(CardKind.Workplace, place!.Id));
        Card card = _selectedCard!;
        bool posed = !ReferenceEquals(subjectWorld, world);
        if (posed)
        {
            WriteTheHistory(subjectWorld, card, subject);
            SettleTheHistory(card, true);
        }

        if (!card.HistoryToggle.Visible || card.HistoryToggle.Text != $"History — {history.Summary} ▸" || card.History.Visible)
        {
            faults.Add($"folded, the toggle reads \"{card.HistoryToggle.Text}\"{(card.HistoryToggle.Visible ? string.Empty : " (hidden)")}{(card.History.Visible ? ", the fold open" : string.Empty)}");
        }

        card.HistoryToggle.ButtonPressed = true; // emits Toggled, which refreshes
        if (posed)
        {
            WriteTheHistory(subjectWorld, card, subject);
            SettleTheHistory(card, true);
        }

        ForceUpdateTransform();
        float wide = card.Panel.GetCombinedMinimumSize().X;
        int rows = card.HistoryRoll.GetChildCount();
        string firstName = rows > 0 && card.HistoryRoll.GetChild(0).GetChild(0) is Button first ? first.Text : "(none)";
        if (!card.History.Visible || !card.HistoryMade.Text.StartsWith(history.Made, StringComparison.Ordinal))
        {
            faults.Add($"opened, the fold reads \"{card.HistoryMade.Text}\"{(card.History.Visible ? string.Empty : " (hidden)")}");
        }

        if (rows != history.Roll.Count || (rows > 0 && firstName != history.Roll[0].Name))
        {
            faults.Add($"{rows} rows for a roll of {history.Roll.Count}, the first \"{firstName}\"");
        }

        if (wide > CardWidth + 1f)
        {
            faults.Add($"the open fold widens the card to {wide:F0}");
        }

        if (rows > 0 && card.HistoryRoll.GetChild(0) is Control firstRow)
        {
            int shownRows = Mathf.Min(PeopleRowsShown, rows);
            float need = firstRow.GetCombinedMinimumSize().Y * shownRows;
            if (card.HistoryScroll.CustomMinimumSize.Y + 0.5f < need)
            {
                faults.Add($"the roll's window is {card.HistoryScroll.CustomMinimumSize.Y:F0} high for {shownRows} rows of {firstRow.GetCombinedMinimumSize().Y:F0}: it cuts them");
            }
        }

        if (rows > 0 && card.HistoryRoll.GetChild(0).GetChild(0) is Button name)
        {
            name.EmitSignal(BaseButton.SignalName.Pressed);
            if (_personPage is not { Panel.Visible: true } page || page.Showing != history.Roll[0].VillagerId)
            {
                faults.Add($"clicking {name.Text} did not open their page");
            }

            if (_personPage is not null)
            {
                _personPage.Panel.Visible = false;
            }
        }

        card.HistoryToggle.ButtonPressed = false;
        CloseCard(card);
        _historyOpen = wasOpen;
        CancelTheSite(world, marked);

        RefreshCards(world);

        return faults.Count == 0
            ? $"[widths] history: ✅ {subject.Name}'s card{posedNote} — folded, \"History — {history.Summary} ▸\"; opened, \"{history.Made}\" and "
                + $"{rows} names, the longest-serving first ({firstName}, {(rows > 0 ? history.Roll[0].Served : "-")}), {wide:F0} wide; a name opens their page"
            : $"[widths] history: ⛔ {string.Join("; ", faults)}";
    }

    /// <summary>
    /// ⭐ A building whose door is not on its front says where it is, in the sim's sentence; one on its front says nothing —
    /// <b>a probe line</b> (`doors.md §12.6`). A building in the village where one has a moved door; otherwise a hut is marked
    /// facing the water for the asking and taken back.
    /// </summary>
    private string TheCardSaysWhereItsDoorIs()
    {
        SimWorld world = _loop.World;
        var faults = new List<string>();
        Workplace? posed = null;

        Workplace? moved = world.Workplaces.Find(w => world.SayWhereTheDoorIs(world.DoorOf(w)) is not null);
        if (moved is null)
        {
            GridPos site = world.Map.FoundingSite;
            for (int r = 1; r < 40 && posed is null; r++)
            {
                for (int dy = -r; dy <= r && posed is null; dy++)
                {
                    for (int dx = -r; dx <= r && posed is null; dx++)
                    {
                        var tile = new GridPos(site.X + dx, site.Y + dy);
                        var north = new GridPos(tile.X, tile.Y - 1);
                        if (Math.Max(Math.Abs(dx), Math.Abs(dy)) == r && world.Map.Contains(north) && !world.IsWalkable(north)
                            && world.IsWalkable(tile) && !world.StandsOn(tile)
                            && world.Mark(BuildingKind.GathererHut, Point.CentreOf(tile), Angle.Zero).Allowed)
                        {
                            posed = world.Workplaces.Find(w => w.IsSite && w.Tile == tile);
                        }
                    }
                }
            }

            moved = posed;
        }

        Workplace? front = world.Workplaces.Find(w => world.DoorOf(w) is Door d && d.Faces == d.Front && !d.Shut);
        string said = "nothing to read";
        if (moved is null || world.SayWhereTheDoorIs(world.DoorOf(moved)) is not string expected)
        {
            faults.Add("no building with a moved door, and none could be posed");
        }
        else
        {
            OpenCard(new CardSubject(CardKind.Workplace, moved.Id));
            Card card = _selectedCard!;
            said = card.Door.Text;
            if (!card.Door.Visible || said != expected)
            {
                faults.Add($"{moved.Name}'s card says \"{(card.Door.Visible ? said : "nothing")}\" where the sim says \"{expected}\"");
            }

            CloseCard(card);
        }

        if (front is not null)
        {
            OpenCard(new CardSubject(CardKind.Workplace, front.Id));
            Card card = _selectedCard!;
            if (card.Door.Visible)
            {
                faults.Add($"{front.Name}, its door on its front, says \"{card.Door.Text}\"");
            }

            CloseCard(card);
        }

        if (posed is not null)
        {
            world.CancelConstruction(posed);
        }

        return faults.Count == 0
            ? $"[widths] card door: ✅ a moved door is said on its card (\"{said}\"), and a door on its front says nothing"
            : $"[widths] card door: ⛔ {string.Join("; ", faults)}";
    }

    /// <summary>
    /// Probe `coat:` (D662, `clothing.md §8` item 4): the card's COAT line reads the coat — the winters left, its last winter,
    /// none — posed on a living adult's `CoatDays` and put back, so the village is as it was.
    /// </summary>
    /// <summary>
    /// The workshop's card says what it makes, and its idle sentence fits — <b>a probe line</b> (D678,
    /// `workshop-and-the-carpenter.md §6`): the Makes: row posed on a standing workplace's card with <i>Handcarts</i> selected,
    /// the longest of the four idle sentences inside the card's width, and the Works row of the bar no taller with the
    /// workshop's button lit than without it. Posed in the view, never written to the sim; put back after.
    /// </summary>
    private string TheWorkshopSaysWhatItMakes()
    {
        SimWorld world = _loop.World;
        var faults = new List<string>();
        // Any workplace's card carries the rows (a site's too); at the founding there is none, so a builder's hut is marked
        // for the pose, as the `cards:` line marks its site.
        Workplace? place = world.Workplaces.Count > 0 ? world.Workplaces[0] : null;
        GridPos founding = world.Map.FoundingSite;
        for (int r = 3; r < 20 && place is null; r++)
        {
            for (int dx = -r; dx <= r && place is null; dx++)
            {
                var tile = new GridPos(founding.X + dx, founding.Y + r);
                if (world.CanBuildAt(BuildingKind.BuilderHut, tile).Allowed && world.Mark(BuildingKind.BuilderHut, tile).Allowed)
                {
                    place = world.Workplaces.Find(w => w.Construction is { IsFinished: false } site && site.Kind == BuildingKind.BuilderHut);
                }
            }
        }

        if (place is null)
        {
            return "[widths] workshop: ⛔ no workplace to pose the card on, and nowhere to mark one";
        }

        OpenCard(new CardSubject(CardKind.Workplace, place.Id));
        Card card = _selectedCard!;
        CardControls c = card.Controls;
        card.SettingsToggle.ButtonPressed = true;
        card.Settings.Visible = true;
        c.MakeRow!.Visible = true;
        AddMakeItems(world, c);
        int handcarts = c.MakeGoods.IndexOf(Goods.Handcart);
        if (handcarts < 0)
        {
            faults.Add("the Makes: dropdown does not offer handcarts");
        }
        else
        {
            c.Make!.Select(handcarts);
            if (c.Make.GetItemText(c.Make.Selected) != "Handcarts")
            {
                faults.Add($"the Makes: dropdown reads '{c.Make.GetItemText(c.Make.Selected)}' where it should read 'Handcarts'");
            }
        }

        // The four idle sentences (§6), the longest posed: the derived stop names a count, the input refusal a store and the recipe.
        string longest = $"{place.Name}: Nothing to make — every household has a handcart, and the shelves hold one for the next (12 stored).";
        string refusal = $"{place.Name}: Nothing to make — no store within reach of {place.Name} has the {world.GoodsCatalog[Goods.Handcart].MadeFrom.AmountOf(Goods.Logs)} logs a handcart takes.";
        foreach (string sentence in new[] { longest, refusal })
        {
            card.Status.Text = sentence; // the status line says the stop since D1286; the fold no longer repeats it
            ForceUpdateTransform();
            float wants = card.Panel.GetCombinedMinimumSize().X;
            if (wants > CardWidth + 1f)
            {
                faults.Add($"\"{sentence}\" widens the card to {wants:F0}");
            }
        }

        float withinCard = card.Panel.GetCombinedMinimumSize().X;
        CloseCard(card);
        if (_controlBar is null)
        {
            return "[widths] workshop: ⛔ the control bar is not built";
        }

        // The Works row of the bar, with and without the workshop's button (§6: a tenth button may wrap the row, and the
        // probe is what says so — if it wraps, the row is solved, never the number).
        BuildTab wasOn = _tab;
        BuildCategory? filterWas = _filter;
        bool knownWas = _workshopKnown;
        float Works(bool known)
        {
            _workshopKnown = known;
            _tab = BuildTab.Build;
            _filter = BuildCategory.Works;
            RefreshTheStrip();
            _controlBar.QueueSort();
            ForceUpdateTransform();
            return _controlBar.Size.Y;
        }

        float without = Works(false);
        float with = Works(true);
        bool lit = _workshopButton is { Visible: true };
        _tab = wasOn;
        _filter = filterWas;
        _workshopKnown = knownWas;
        RefreshTheStrip();
        _controlBar.QueueSort();
        ForceUpdateTransform();
        if (!lit)
        {
            faults.Add("the Works row does not show the workshop's button once learned");
        }

        if (with > without + 1f)
        {
            faults.Add($"the workshop's button wraps the Works row: the bar is {with:F0} with it and {without:F0} without");
        }

        return faults.Count == 0
            ? $"[widths] workshop: ✅ Makes: reads Handcarts ({c.Make!.ItemCount} item), the idle sentences fit a {withinCard:F0} card, the Works row is {with:F0} with the button and {without:F0} without"
            : $"[widths] workshop: ⛔ {string.Join("; ", faults)}";
    }

    /// <summary>
    /// The probe's <c>barley:</c> line (W7, `barley.md §6`): a farm's card posed with the Grows: row — every crop offered,
    /// <i>Wheat</i> selected, barley greyed with its sentence before the find and lit after it, the "from next spring" note
    /// inside the card's width. Posed in the view: the learned half on a copy of the village read back from a save with
    /// <c>barley_learned</c> set — the view cannot set the sim's latch, and the running village is never touched.
    /// </summary>
    private string TheFarmSaysWhatItGrows()
    {
        SimWorld world = _loop.World;
        var faults = new List<string>();
        Workplace? place = world.Workplaces.Count > 0 ? world.Workplaces[0] : null;
        if (place is null)
        {
            return "barley: ⛔ no workplace to pose the card on";
        }

        OpenCard(new CardSubject(CardKind.Workplace, place.Id));
        Card card = _selectedCard!;
        CardControls c = card.Controls;
        card.SettingsToggle.ButtonPressed = true;
        card.Settings.Visible = true;
        c.GrowsRow!.Visible = true;

        // A workplace that is not a farm still carries the rows; its Grows is the default, so the pose reads wheat.
        if (world.BarleyLearned)
        {
            faults.Add("the probe's village has already learned barley, so the greyed half cannot be posed");
        }

        FillGrows(world, c, place);
        int crops = world.Config.Crops.Count(row => !row.IsTree); // a farm's are its field crops (7C: the trees are an orchard's)
        if (c.Grows!.ItemCount != crops)
        {
            faults.Add($"the Grows: dropdown offers {c.Grows.ItemCount} crops of {crops}");
        }

        if (c.Grows.Selected < 0 || c.Grows.GetItemText(c.Grows.Selected) != "Wheat")
        {
            faults.Add($"the Grows: dropdown reads '{(c.Grows.Selected < 0 ? "" : c.Grows.GetItemText(c.Grows.Selected))}' where it should read 'Wheat'");
        }

        int barley = c.GrowsCrops.FindIndex(id => world.Crops[id]?.Yields == Goods.Barley);
        if (barley < 0)
        {
            faults.Add("the Grows: dropdown does not offer barley");
        }
        else
        {
            if (!c.Grows.IsItemDisabled(barley) || !c.Grows.GetItemTooltip(barley).Contains("from the wild", StringComparison.Ordinal))
            {
                faults.Add($"barley is not greyed with its sentence before the find ('{c.Grows.GetItemTooltip(barley)}')");
            }

            System.Text.Json.Nodes.JsonObject document = Kith.Sim.Persistence.SaveGame.Capture(_loop, "probe", "probe", "probe");
            document["world"]!["barley_learned"] = true;
            SimWorld learned = Kith.Sim.Persistence.SaveGame.Load(
                System.Text.Json.Nodes.JsonNode.Parse(Kith.Sim.Persistence.SaveFile.TextOf(document))!.AsObject(), world.Config, null).World;
            if (!learned.BarleyLearned)
            {
                faults.Add("the posed save did not read barley as learned");
            }

            FillGrows(learned, c, learned.Workplaces.Single(w => w.Id == place.Id));
            if (c.Grows.IsItemDisabled(barley) || c.Grows.GetItemText(barley) != "Barley")
            {
                faults.Add($"barley is still greyed after the find ('{c.Grows.GetItemText(barley)}')");
            }
        }

        // The longest note, posed.
        c.GrowsNote!.Text = "Sows barley from next spring — this year's wheat is still in the ground.";
        c.GrowsNote.Visible = true;
        ForceUpdateTransform();
        float wants = card.Panel.GetCombinedMinimumSize().X;
        if (wants > CardWidth + 1f)
        {
            faults.Add($"the Grows: note widens the card to {wants:F0}");
        }

        int offered = c.Grows.ItemCount;
        CloseCard(card);
        return faults.Count == 0
            ? $"barley: ✅ Grows: reads Wheat ({offered} crops), barley greyed with its sentence until the find and lit after, the note fits a {wants:F0} card"
            : $"barley: ⛔ {string.Join("; ", faults)}";
    }

    /// <summary>
    /// ⭐ The probe's <c>new options:</c> line (<c>hud.md §8.3a</c>, D1300): a farm's card before barley is learned wears no mark on
    /// its Grows: dropdown; on a copy of the village with barley learned (the barley line's pose) it wears the bar's — the red word
    /// over the red stroke, at the plain dropdown's height; opening it clears it; the opened set goes out in the save's view section
    /// and comes back the same; a section without it (every save before D1300) shows the mark again, and a new village shows none.
    /// Every pose is undone.
    /// </summary>
    private string TheDropdownSaysWhatIsNew()
    {
        SimWorld world = _loop.World;
        var faults = new List<string>();
        Workplace? place = world.Workplaces.Count > 0 ? world.Workplaces[0] : null;
        if (place is null)
        {
            return "new options: ⛔ no workplace to pose the card on";
        }

        string[] seenWas = _optionsSeen.ToArray();
        OpenCard(new CardSubject(CardKind.Workplace, place.Id));
        Card card = _selectedCard!;
        CardControls c = card.Controls;
        card.SettingsToggle.ButtonPressed = true;
        card.Settings.Visible = true;
        c.GrowsRow!.Visible = true;
        OptionButton grows = c.Grows!;
        bool Marked() => grows.GetThemeColor("font_color").IsEqualApprox(UiLook.New) && StrokeOn(grows, "normal") && StrokeOn(grows, "hover");
        bool Plain() => !grows.GetThemeColor("font_color").IsEqualApprox(UiLook.New) && !StrokeOn(grows, "normal") && !StrokeOn(grows, "hover");

        _optionsSeen.Clear();
        FillGrows(world, c, place);
        MarkTheNewOptions(world, card, place);
        float plainHeight = grows.GetCombinedMinimumSize().Y;
        if (!Plain())
        {
            faults.Add("the dropdown is marked before anything is learned");
        }

        System.Text.Json.Nodes.JsonObject document = Kith.Sim.Persistence.SaveGame.Capture(_loop, "probe", "probe", "probe");
        document["world"]!["barley_learned"] = true;
        SimWorld learned = Kith.Sim.Persistence.SaveGame.Load(
            System.Text.Json.Nodes.JsonNode.Parse(Kith.Sim.Persistence.SaveFile.TextOf(document))!.AsObject(), world.Config, null).World;
        Workplace there = learned.Workplaces.Single(w => w.Id == place.Id);
        FillGrows(learned, c, there);
        MarkTheNewOptions(learned, card, there);
        float markedHeight = grows.GetCombinedMinimumSize().Y;
        if (!Marked())
        {
            faults.Add("barley learned, the dropdown is not marked");
        }

        if (Math.Abs(markedHeight - plainHeight) > 0.5f)
        {
            faults.Add($"the mark makes the dropdown {markedHeight:F0} tall where it was {plainHeight:F0}");
        }

        // ⭐ Per kind of building (his reading): the key names the kind and the item, never the building.
        string key = OptionKey(learned, there, 7);
        string kindKey = $"option:{(learned.BuildingKindOf(there) is BuildingKind k ? (int)k : -1)}:7";
        if (key != kindKey)
        {
            faults.Add($"an option's key is '{key}', not its kind's '{kindKey}'");
        }

        System.Text.Json.Nodes.JsonObject before = TheViewSection();
        grows.EmitSignal(BaseButton.SignalName.Pressed);
        c.GrowsRow.Visible = true; // the press refreshes the card on the running village, where this workplace is no farm
        FillGrows(learned, c, there);
        MarkTheNewOptions(learned, card, there);
        bool cleared = Plain();
        System.Text.Json.Nodes.JsonObject after = TheViewSection();
        if (!cleared || after["options"] is not System.Text.Json.Nodes.JsonArray { Count: 1 })
        {
            faults.Add($"opening it cleared it {cleared}; the view section holds {after["options"]?.ToJsonString() ?? "no options"}");
        }

        // Through the save: kept; the section before it, new again; a section from before D1300, new; a new village, nothing learned.
        bool MarkedAfter(System.Text.Json.Nodes.JsonObject? view, SimWorld from, Workplace at)
        {
            StartTheOptionsSeen(view, from);
            c.GrowsRow.Visible = true;
            FillGrows(from, c, at);
            MarkTheNewOptions(from, card, at);
            return Marked();
        }

        bool kept = !MarkedAfter(System.Text.Json.Nodes.JsonNode.Parse(after.ToJsonString())!.AsObject(), learned, there);
        bool newKept = MarkedAfter(System.Text.Json.Nodes.JsonNode.Parse(before.ToJsonString())!.AsObject(), learned, there);
        bool olderShows = MarkedAfter(new System.Text.Json.Nodes.JsonObject { ["seen"] = new System.Text.Json.Nodes.JsonArray() }, learned, there);
        bool freshQuiet = !MarkedAfter(null, world, place);
        if (!kept || !newKept || !olderShows || !freshQuiet)
        {
            faults.Add($"through the save: opened kept {kept}, new kept {newKept}; a section from before shows it {olderShows}; a new village shows none {freshQuiet}");
        }

        // ⭐ D1306 (Joe: "From the first smithy"): the smithy's list marks iron tools until it is opened, and a smithy already set to
        // them has seen it — the load's rule, asked of the posed workplace set to iron tools a moment and put back.
        OptionButton forge = c.Forge!;
        bool ForgeMarked() => forge.GetThemeColor("font_color").IsEqualApprox(UiLook.New) && StrokeOn(forge, "normal");
        bool ForgePlain() => !forge.GetThemeColor("font_color").IsEqualApprox(UiLook.New) && !StrokeOn(forge, "normal");
        void PoseTheForge()
        {
            c.GrowsRow.Visible = false;
            c.ForgeRow!.Visible = true;
            FillForge(world, c, place);
            MarkTheNewOptions(world, card, place);
        }

        _optionsSeen.Clear();
        PoseTheForge();
        bool forgeNew = ForgeMarked();
        string ironKey = OptionKey(world, place, (int)Goods.IronTools);
        forge.EmitSignal(BaseButton.SignalName.Pressed);
        PoseTheForge();
        bool forgeOpened = ForgePlain() && _optionsSeen.Contains(ironKey);
        _optionsSeen.Clear();
        Goods setTo = place.ForgeGood;
        place.ForgeGood = Goods.IronTools;
        SeeWhatTheForgesAreSetTo(world, new[] { place });
        place.ForgeGood = setTo;
        PoseTheForge();
        bool setIsSeen = ForgePlain();
        _optionsSeen.Clear();
        SeeWhatTheForgesAreSetTo(world, new[] { place });
        PoseTheForge();
        bool stoneShows = ForgeMarked();
        c.ForgeRow!.Visible = false;
        if (!forgeNew || !forgeOpened || !setIsSeen || !stoneShows)
        {
            faults.Add($"Forges: iron tools marked at first {forgeNew}, cleared and seen when opened {forgeOpened}; a smithy set to them has seen it {setIsSeen}, one on stone still shows it {stoneShows}");
        }

        _optionsSeen.Clear();
        _optionsSeen.UnionWith(seenWas);
        CloseCard(card);
        return faults.Count == 0
            ? $"new options: ✅ Grows: plain before barley, marked after at its plain {plainHeight:F0} px, cleared when opened, kept through the save; an older save shows it; Forges: iron tools marked until opened, a smithy set to them has seen it"
            : $"new options: ⛔ {string.Join("; ", faults)}";
    }

    /// <summary>
    /// ⭐ W10 (`warm-clothing.md §5.6`, call 8; call 10): at the founding the village knows nothing of wool — the coat line says
    /// <i>"Coat"</i> and the goods lists <i>"Leather coats"</i>; posed known (three fleeces in a store), the line names the coat on
    /// the back, leather or wool. Every pose is undone.
    /// </summary>
    private string TheWoolWaitsOnTheFirstSheep()
    {
        SimWorld world = _loop.World;
        var faults = new List<string>();
        Villager? adult = world.Villagers.FirstOrDefault(v => v.Alive && v.CanWork);
        StoreBuilding? store = world.StoreBuildings.FirstOrDefault(s => s.CanEverHold(Goods.Wool));
        if (adult is null || store is null)
        {
            return $"[widths] wool: ⛔ {(adult is null ? "nobody alive to wear a coat" : "no store at the founding can hold wool")}";
        }

        if (world.WoolIsKnown())
        {
            faults.Add("the founding already knows of wool");
        }

        if (GoodsName(world, Goods.Clothing) != "Leather coats")
        {
            faults.Add($"the goods lists call clothing \"{GoodsName(world, Goods.Clothing)}\"");
        }

        int days = world.Config.DaysPerSeason;
        (int daysWas, Goods coatWas) = (adult.CoatDays, adult.CoatGood);
        int added = 0;
        try
        {
            string Says(Goods coat)
            {
                (adult.CoatDays, adult.CoatGood) = ((2 * days) + 1, coat);
                OpenCard(new CardSubject(CardKind.Villager, adult.Id));
                Card card = _selectedCard!;
                string said = card.Person.CoatText.Text;
                CloseCard(card);
                return said;
            }

            string unknown = Says(Goods.Clothing);
            if (unknown != "Coat — 3 winters left")
            {
                faults.Add($"before wool is known the card says \"{unknown}\"");
            }

            added = store.Store.Add(Goods.Wool, world.GoodsCatalog[Goods.WoolCoat].SewnFrom.AmountOf(Goods.Wool));
            if (!world.WoolIsKnown())
            {
                faults.Add("three fleeces in a store do not make wool known");
            }

            // The day's ask (not a building's flag) is what shows the lists' rows: posed as the next day's.
            _woolAskedOn = ulong.MaxValue;
            RefreshTheQuarryButton(world);
            if (!GoodKnown(Goods.Wool) || !GoodKnown(Goods.WoolCoat))
            {
                faults.Add("the day wool is known, the lists still hide wool or the wool coat");
            }

            foreach ((Goods coat, string expected) in new[] { (Goods.Clothing, "Leather coat — 3 winters left"), (Goods.WoolCoat, "Wool coat — 3 winters left") })
            {
                string said = Says(coat);
                if (said != expected)
                {
                    faults.Add($"once wool is known the card says \"{said}\" where it should say \"{expected}\"");
                }
            }
        }
        finally
        {
            (adult.CoatDays, adult.CoatGood) = (daysWas, coatWas);
            if (added > 0)
            {
                store.Store.TryTake(Goods.Wool, added);
            }

            _woolAskedOn = ulong.MaxValue;
            RefreshTheQuarryButton(world);
        }

        if (world.WoolIsKnown() || GoodKnown(Goods.Wool))
        {
            faults.Add("the pose was not undone: the village still knows of wool");
        }

        return faults.Count == 0
            ? "[widths] wool: ✅ hidden at the founding (the coat line says Coat, the lists Leather coats); known, the line names leather and wool"
            : $"[widths] wool: ⛔ {string.Join("; ", faults)}";
    }

    private string TheCardSaysTheCoat()
    {
        SimWorld world = _loop.World;
        var faults = new List<string>();
        Villager? adult = world.Villagers.FirstOrDefault(v => v.Alive && v.CanWork);
        if (adult is null)
        {
            return "[widths] coat: ⛔ nobody alive to wear one";
        }

        int before = adult.CoatDays;
        int days = world.Config.DaysPerSeason;
        try
        {
            foreach ((int pose, string expected) in new[]
            {
                (0, "No coat — the cold bites outdoors"), (1, "Coat — its last winter"), ((2 * days) + 1, "Coat — 3 winters left"),
            })
            {
                adult.CoatDays = pose;
                OpenCard(new CardSubject(CardKind.Villager, adult.Id));
                Card card = _selectedCard!;
                string said = card.Person.CoatText.Text;
                if (!card.Person.CoatSection.Visible || said != expected)
                {
                    faults.Add($"with {pose} days the card says \"{said}\" where it should say \"{expected}\"");
                }

                CloseCard(card);
            }
        }
        finally
        {
            adult.CoatDays = before;
        }

        return faults.Count == 0
            ? "[widths] coat: ✅ the card says the winters left in a coat, its last winter, and no coat"
            : $"[widths] coat: ⛔ {string.Join("; ", faults)}";
    }

    /// <summary>
    /// Probe `cart card:` (Slice H, `handcart.md §8`): the household card's CART line reads the trips left, who has it
    /// out, and nothing with no cart — posed on a household and a member and put back, so the village is as it was.
    /// </summary>
    private string TheCardSaysTheCart()
    {
        SimWorld world = _loop.World;
        var faults = new List<string>();
        Household? home = world.Households.FirstOrDefault(h => world.LivingMembersOf(h) > 0);
        Villager? member = home is null ? null : world.Villagers.FirstOrDefault(v => v.Alive && v.HouseholdId == home.Id);
        if (home is null || member is null)
        {
            return "[widths] cart card: ⛔ no household to pose a cart on";
        }

        int usesBefore = home.HandcartUses;
        bool pushingBefore = member.PushingACart;
        try
        {
            foreach ((int uses, bool pushing, string? expected) in new (int, bool, string?)[]
            {
                (37, false, "a handcart, 37 trips left"),
                (37, true, $"a handcart, 37 trips left — out with {member.Name}"),
                (1, false, "a handcart, its last trip left"),
                (0, false, null),
            })
            {
                home.HandcartUses = uses;
                member.PushingACart = pushing;
                OpenCard(new CardSubject(CardKind.Household, home.Id));
                Card card = _selectedCard!;
                string? said = card.Cart.Visible ? card.Cart.Text : null;
                if (said != expected)
                {
                    faults.Add($"with {uses} trips{(pushing ? ", out" : string.Empty)} the card says \"{said ?? "(hidden)"}\" where it should say \"{expected ?? "(hidden)"}\"");
                }

                CloseCard(card);
            }
        }
        finally
        {
            home.HandcartUses = usesBefore;
            member.PushingACart = pushingBefore;
        }

        // The founders' chest out of the cart (D1385): the healer's household's card says it is there, and their own with no home.
        if (world.TheFoundersHealer is Villager healer)
        {
            int keptBefore = world.FoundersChestKept;
            try
            {
                world.FoundersChestKept = 9;
                Household keeps = world.HouseholdOf(healer);
                OpenCard(new CardSubject(CardKind.Household, keeps.Id));
                Card card = _selectedCard!;
                if (world.SayTheChestIsKeptAt(keeps) is not string kept || !card.Status.Text.EndsWith(kept, StringComparison.Ordinal))
                {
                    faults.Add($"with nine of the founders' remedies kept there the household's card says \"{card.Status.Text}\"");
                }

                CloseCard(card);
                OpenCard(new CardSubject(CardKind.Villager, healer.Id));
                card = _selectedCard!;
                bool says = card.Subtitle.Text.Contains("Keeps the founders' chest by them — 9 remedies.", StringComparison.Ordinal);
                if (says == keeps.HasHome)
                {
                    faults.Add($"with the founders' chest kept, home {keeps.HasHome}, the healer's card says \"{card.Subtitle.Text}\"");
                }

                CloseCard(card);
            }
            finally
            {
                world.FoundersChestKept = keptBefore;
            }
        }
        else
        {
            faults.Add("no founder who knows herbs to pose the chest on");
        }

        // The trades' line (`handcart.md §13.5`): the same four sentences off a workplace — posed on whatever workplace the
        // founding has (the `workshop:` probe has marked a builder's hut by now), with a member posed as its worker and put
        // back. ⚠️ A site is not a cart owner, so its card hides the line; a standing market's card line is Joe's eyes.
        Workplace? works = world.Workplaces.Count > 0 ? world.Workplaces[0] : null;
        if (works is null)
        {
            faults.Add("no workplace to pose a trade's cart on");
        }
        else
        {
            int worksUsesBefore = works.HandcartUses;
            bool worksBefore = member.CartForTheWorks;
            bool pushingWorksBefore = member.PushingACart;
            bool seated = works.WorkerIds.Contains(member.Id);
            try
            {
                if (!seated)
                {
                    works.WorkerIds.Add(member.Id);
                }

                foreach ((int uses, bool pushing, string? expected) in new (int, bool, string?)[]
                {
                    (37, false, "a handcart, 37 trips left"),
                    (37, true, $"a handcart, 37 trips left — out with {member.Name}"),
                    (1, false, "a handcart, its last trip left"),
                    (0, false, null),
                })
                {
                    works.HandcartUses = uses;
                    member.CartForTheWorks = pushing;
                    member.PushingACart = pushing;
                    string? said = WorksCartSentence(world, works);
                    if (said != expected)
                    {
                        faults.Add($"with {uses} trips{(pushing ? ", out" : string.Empty)} the works' sentence reads \"{said ?? "(hidden)"}\" where it should read \"{expected ?? "(hidden)"}\"");
                    }
                }

                works.HandcartUses = 37;
                OpenCard(new CardSubject(CardKind.Workplace, works.Id));
                Card card = _selectedCard!;
                bool shown = card.Cart.Visible;
                CloseCard(card);
                if (shown != works.IsACartOwner)
                {
                    faults.Add(works.IsACartOwner
                        ? "a cart owner's card hides its handcart line"
                        : "a workplace that owns no cart shows a handcart line");
                }

                // The night (`handcart.md §13.2b`): the holder resting at home with the works' cart — the works' sentence names
                // the door, and the household's card names the building beside its own line. Posed and put back.
                VillagerState stateBefore = member.State;
                Point atBefore = member.Position;
                int workplaceBefore = member.WorkplaceId;
                try
                {
                    member.CartForTheWorks = true;
                    member.PushingACart = true;
                    member.State = VillagerState.Resting;
                    member.WorkplaceId = works.Id;
                    member.StandAt(world.RestingPoint(member));
                    string? night = WorksCartSentence(world, works);
                    string expectedNight = $"a handcart, 37 trips left — at {member.Name}'s door for the night";
                    if (night != expectedNight)
                    {
                        faults.Add($"with the holder resting at home the works' sentence reads \"{night ?? "(hidden)"}\" where it should read \"{expectedNight}\"");
                    }

                    home.HandcartUses = 37;
                    OpenCard(new CardSubject(CardKind.Household, home.Id));
                    Card homeCard = _selectedCard!;
                    string said = homeCard.Cart.Visible ? homeCard.Cart.Text : "(hidden)";
                    CloseCard(homeCard);
                    string expectedHome = $"a handcart, 37 trips left; the {works.Name} handcart stands here for the night";
                    if (said != expectedHome)
                    {
                        faults.Add($"with the works' cart sleeping at the door the household's card says \"{said}\" where it should say \"{expectedHome}\"");
                    }
                }
                finally
                {
                    member.State = stateBefore;
                    member.StandAt(atBefore);
                    member.WorkplaceId = workplaceBefore;
                    home.HandcartUses = usesBefore;
                }
            }
            finally
            {
                works.HandcartUses = worksUsesBefore;
                member.CartForTheWorks = worksBefore;
                member.PushingACart = pushingWorksBefore;
                if (!seated)
                {
                    works.WorkerIds.Remove(member.Id);
                }
            }
        }

        return faults.Count == 0
            ? "[widths] cart card: ✅ the household card says the trips left in its handcart, who has it out, and nothing with none; the works' sentence reads the same four ways, and a workplace that owns no cart shows no line"
            : $"[widths] cart card: ⛔ {string.Join("; ", faults)}";
    }

    /// <summary>
    /// Probe `house tiers:` (`house-tiers.md §6`, D722): each house its own look — the three fills apart, the marks apart
    /// (none on the cabin), the manor drawn bigger, the bar's glyph in the map's colour; the three <i>Build homes as</i>
    /// buttons labelled; and the household card saying its house, with every tier's line and the longest rebuild sentence
    /// the sim can say inside the card's width, on the status (which wraps), not the clipped caption.
    /// </summary>
    private string TheHouseTiersReadApart()
    {
        SimWorld world = _loop.World;
        var faults = new List<string>();
        BuildingKind[] tiers = { BuildingKind.Home, BuildingKind.Cottage, BuildingKind.Manor };

        // ---- the looks ----
        var marks = new int[tiers.Length];
        for (int i = 0; i < tiers.Length; i++)
        {
            marks[i] = VillageMap.HouseMarksAt(tiers[i], Vector2.Zero, 1.6f, 0.8f, 0, 32f).Count;
            if (BuildingGlyph.ColourOf(tiers[i]) != VillageMap.DwellingColourOf(tiers[i]))
            {
                faults.Add($"the bar draws a {tiers[i]} in another colour than the map");
            }

            for (int j = 0; j < i; j++)
            {
                if (VillageMap.DwellingColourOf(tiers[i]) == VillageMap.DwellingColourOf(tiers[j]))
                {
                    faults.Add($"a {tiers[i]} and a {tiers[j]} are drawn in one colour");
                }

                if (marks[i] == marks[j])
                {
                    faults.Add($"a {tiers[i]} and a {tiers[j]} wear the same {marks[i]} marks");
                }
            }
        }

        if (marks[0] != 0)
        {
            faults.Add($"the cabin wears {marks[0]} marks — it is drawn as it always was");
        }

        if (VillageMap.DrawnShareOf(BuildingKind.Manor) <= VillageMap.DrawnShareOf(BuildingKind.Home))
        {
            faults.Add("the manor is not drawn bigger than the cabin");
        }

        // ---- the three buttons ----
        string[] labels = _homesAs.Select(b => b.Button.Text).ToArray();
        if (string.Join(" · ", labels) != "Cabins · Cottages · Manors")
        {
            faults.Add($"the Build homes as buttons read \"{string.Join(" · ", labels)}\"");
        }

        // ---- Rebuild older homes (D723): the bar's tickbox is the sim's switch, both ways, put back as it was ----
        if (_rebuildOlder is null || _rebuildOlder.Text != "Rebuild older homes")
        {
            faults.Add("the bar has no Rebuild older homes tickbox");
        }
        else
        {
            bool was = world.RebuildsOlderHomes;
            _rebuildOlder.ButtonPressed = false;
            bool offTakes = !world.RebuildsOlderHomes;
            _rebuildOlder.ButtonPressed = true;
            bool onTakes = world.RebuildsOlderHomes;
            _rebuildOlder.ButtonPressed = was;
            if (!offTakes || !onTakes)
            {
                faults.Add($"ticking Rebuild older homes {(offTakes ? "on" : "off")} does not reach the village");
            }
        }

        // ---- the card ----
        // ⚠️ The probe's founding has painted no housing, so its families are roofless here: the real card is read for that
        // (no house line, "no house"), and a cabin's own line is read if one stands; every tier is posed below.
        Household? home = world.Households.FirstOrDefault(h => h.HasHome && world.LivingMembersOf(h) > 0)
            ?? world.Households.FirstOrDefault(h => world.LivingMembersOf(h) > 0);
        if (home is null)
        {
            return "[widths] house tiers: ⛔ no family to open a card on";
        }

        OpenCard(new CardSubject(CardKind.Household, home.Id));
        Card card = _selectedCard!;
        BuildingRow cabin = world.BuildingsCatalog[BuildingKind.Home]!;
        string cabinSays = HouseSentence("a wooden cabin", cabin.WinterFirewood, cabin.WinterFirewood,
            cabin.ExposureDaysSheltered > 0 ? cabin.ExposureDaysSheltered : world.Config.ExposureDaysSheltered, isTheCabin: true);
        string? expected = home.HasHome ? cabinSays : null;
        string? said = card.House.Visible ? card.House.Text : null;
        if (said != expected)
        {
            faults.Add($"{(home.HasHome ? "a cabin's" : "a roofless family's")} card says \"{said ?? "(hidden)"}\" where it should say \"{expected ?? "(hidden)"}\"");
        }

        if (!card.Caption.Text.StartsWith(home.HasHome ? "a wooden cabin" : "no house", StringComparison.Ordinal))
        {
            faults.Add($"{(home.HasHome ? "a cabin's" : "a roofless family's")} caption reads \"{card.Caption.Text}\"");
        }

        string read = home.HasHome ? "a cabin's card says its house" : "a roofless family's card says no house";

        // Keep this house as it is (D723): on the card, and offered only where there is a house and a stone one to keep it from.
        bool keepOffered = home.HasHome && world.CottageLearned;
        if (card.Controls.KeepHouse is not CheckBox keep)
        {
            faults.Add("a household's card has no Keep this house as it is");
        }
        else if (keep.Visible != keepOffered || card.SettingsToggle.Visible != keepOffered)
        {
            faults.Add($"Keep this house as it is is {(keep.Visible ? "shown" : "hidden")} (its fold {(card.SettingsToggle.Visible ? "shown" : "hidden")}) "
                + $"where it should be {(keepOffered ? "shown" : "hidden")}");
        }

        // Posed: the longest family name, every tier's line, and the longest rebuild — a manor, a queue in the teens, two
        // materials in the thousands.
        Title(card, $"The {new string('N', SimWorld.NameLengthLimit)} household", renamable: true);
        foreach (BuildingKind tier in tiers)
        {
            BuildingRow row = world.BuildingsCatalog[tier]!;
            HouseLine(card, HouseSentence(TierWordOf(tier, row), 1_234, 1_234, 1_234, isTheCabin: tier == BuildingKind.Home));
            if (!card.House.Visible)
            {
                faults.Add($"{TierWordOf(tier, row)}'s house line is hidden");
            }

            ForceUpdateTransform();
            float wide = card.Panel.GetCombinedMinimumSize().X;
            if (wide > CardWidth + 1f)
            {
                faults.Add($"{TierWordOf(tier, row)}'s house line widens the card's minimum to {wide:F0}");
            }
        }

        string longest = $"Being rebuilt as {TierWordOf(BuildingKind.Manor, world.BuildingsCatalog[BuildingKind.Manor]!)} — 12th in "
            + "the queue, 1,234 of 1,440 logs and 1,234 of 4,320 stone delivered, 31% done.";
        // The longest the household line can be since D744: the hungry sentence names the shop and calls the walk long.
        Status(card, working: true, $"Nearly out of food — larder at 12%; somebody is going to Granary 12, 144 tiles away — a long walk. {longest}");
        ForceUpdateTransform();
        float rebuilding = card.Panel.GetCombinedMinimumSize().X;
        if (rebuilding > CardWidth + 1f)
        {
            faults.Add($"a house's rebuild widens the card's minimum to {rebuilding:F0}");
        }

        if (!card.Status.Text.EndsWith(longest, StringComparison.Ordinal) || card.Status.AutowrapMode == TextServer.AutowrapMode.Off)
        {
            faults.Add("a house's rebuild is not on the card's wrapping status line");
        }

        CloseCard(card);
        return faults.Count == 0
            ? $"[widths] house tiers: ✅ three looks apart (marks {string.Join(" / ", marks)}, the manor drawn at "
                + $"{VillageMap.DrawnShareOf(BuildingKind.Manor):F2}), the bar in the map's colours, {string.Join(" · ", labels)}; "
                + $"{read}, Keep this house as it is {(keepOffered ? "offered" : "not offered before a stone house is learned")}, "
                + $"Rebuild older homes reaches the village both ways, and every tier's line and the longest rebuild fit {CardWidth:F0}"
            : $"[widths] house tiers: ⛔ {string.Join("; ", faults)}";
    }

    /// <summary>
    /// ⭐ WATER ON SCREEN (`water-need.md §5` step 6) — <b>a probe line</b>: a household's card reads its jar while there is water
    /// and the sim's sentence, amber, once it is dry; a person's NEEDS reads <i>Water</i> / <i>No water</i> with the same sentence
    /// as its tooltip; the widest of either holds the card's width; and the pail goes out empty, comes home full, and is put down
    /// at home or when nothing was drawn.
    /// </summary>
    private string TheWaterIsOnTheCards()
    {
        SimWorld world = _loop.World;
        var faults = new List<string>();
        Household? home = world.Households.FirstOrDefault(h => world.LivingMembersOf(h) > 0);
        if (home is null)
        {
            return "[widths] water: ⛔ no family to open a card on";
        }

        Villager member = world.Villagers.First(v => v.Alive && v.HouseholdId == home.Id);
        int jar = world.Config.WaterJar;
        int was = home.Water;
        float widest = 0f;
        string? full = null;
        try
        {
            // ---- the household's card: full, then dry ----
            home.Water = jar;
            OpenCard(new CardSubject(CardKind.Household, home.Id));
            Card card = _selectedCard!;
            full = WaterSentence(world, home);
            if (!card.Water.Visible || card.Water.Text != full || full?.StartsWith($"A jar of water, {jar:N0} of {jar:N0} — enough for ", StringComparison.Ordinal) != true)
            {
                faults.Add($"a full jar's card reads \"{(card.Water.Visible ? card.Water.Text : "(hidden)")}\"");
            }

            home.Water = 0;
            RefreshCards(world);
            string dry = world.WaterNoteFor(home) + ".";
            if (card.Water.Text != dry || UiLook.TintOf(card.Water) != LightStopped)
            {
                faults.Add($"a dry jar's card reads \"{card.Water.Text}\"{(UiLook.TintOf(card.Water) == LightStopped ? string.Empty : ", not amber")}, not \"{dry}\"");
            }

            // The widest either line can be: the longest name gone to the river, and a low jar in the thousands.
            foreach (string said in new[]
            {
                $"No water — {new string('W', SimWorld.NameLengthLimit)} has gone to the river.",
                "A jar of water, 9,999 of 9,999 — less than a day's left; somebody will fetch more the next time one of them is home.",
            })
            {
                WaterLine(card, said, dry: true);
                ForceUpdateTransform();
                widest = Mathf.Max(widest, card.Panel.GetCombinedMinimumSize().X);
            }

            if (widest > CardWidth + 1f)
            {
                faults.Add($"the water line widens a household's card to {widest:F0}");
            }

            CloseCard(card);

            // ---- the person's NEEDS ----
            OpenCard(new CardSubject(CardKind.Villager, member.Id));
            Card person = _selectedCard!;
            (PanelContainer pill, Label text) = person.Person.Needs[3];
            if (text.Text != "No water" || pill.TooltipText != dry)
            {
                faults.Add($"a dry household's member reads \"{text.Text}\" — \"{pill.TooltipText}\"");
            }

            home.Water = jar;
            RefreshCards(world);
            if (text.Text != "Watered" || pill.TooltipText != full)
            {
                faults.Add($"a full household's member reads \"{text.Text}\" — \"{pill.TooltipText}\"");
            }

            CloseCard(person);
        }
        finally
        {
            home.Water = was;
            RefreshCards(world);
        }

        // ---- the pail ----
        var none = new Dictionary<int, bool>();
        Dictionary<int, bool> setOff = VillageMap.CarryTheWater(none,
            new[] { (1, VillagerState.WalkingToTheRiver), (2, VillagerState.Resting), (3, VillagerState.TravelingHome), (4, VillagerState.WalkingToTheWell) });
        Dictionary<int, bool> drawn = VillageMap.CarryTheWater(setOff,
            new[] { (1, VillagerState.DrawingAtTheRiver), (3, VillagerState.TravelingHome), (4, VillagerState.TravelingHome) });
        Dictionary<int, bool> homeward = VillageMap.CarryTheWater(drawn, new[] { (1, VillagerState.TravelingHome) });
        Dictionary<int, bool> rested = VillageMap.CarryTheWater(homeward, new[] { (1, VillagerState.Resting) });
        Dictionary<int, bool> died = VillageMap.CarryTheWater(homeward, Array.Empty<(int, VillagerState)>());
        if (setOff.Count != 2 || setOff[1] || setOff[4])
        {
            faults.Add($"setting off carries {string.Join(", ", setOff)} (want 1 and 4, empty)");
        }

        if (drawn.Count != 1 || !drawn[1])
        {
            faults.Add($"after the draw {string.Join(", ", drawn)} (want 1, full; 4 gave up with nothing drawn)");
        }

        if (homeward.Count != 1 || !homeward[1] || rested.Count != 0 || died.Count != 0)
        {
            faults.Add("a full pail was not carried home, or was kept past home or death");
        }

        return faults.Count == 0
            ? $"[widths] water: ✅ a household's card reads its jar ({full}) and, dry, the sim's sentence in amber; a person's NEEDS reads "
                + $"Water / No water with it; the widest line holds {CardWidth:F0} ({widest:F0}); the pail goes out empty, comes home full, "
                + "and is put down at home, on giving up, or with the dead"
            : $"[widths] water: ⛔ {string.Join("; ", faults)}";
    }

    /// <summary>
    /// ⭐ The probe's <c>library:</c> line (`library-borrowing.md §7` step 3, D868): a library posed beside a home, its card
    /// says the sim's borrowing sentence — the letters out, an answer waiting — and its switch turns letters off and on with
    /// the card saying so; the household's card reads its letters line, amber while an answer waits; a relative's card says
    /// whose kin; the widest sentence holds the card's width; and a relative walks in to their household's door, not the camp.
    /// Everything posed is put back.
    /// </summary>
    private string TheLettersAreOnTheCards()
    {
        SimWorld world = _loop.World;
        var faults = new List<string>();
        // A family with a roof — posed if the probe's young village has raised none yet (the contentment line's shape), put back after.
        Household? home = world.Households.FirstOrDefault(h => h.HomeTile is not null && world.LivingMembersOf(h) > 0)
            ?? world.Households.FirstOrDefault(h => world.LivingMembersOf(h) > 0);
        if (home is null)
        {
            return "[widths] library: ⛔ no family to stand a library beside";
        }

        Villager member = world.Villagers.First(v => v.Alive && v.HouseholdId == home.Id);
        Kith.Sim.Core.Point? roofWas = home.HomePosition;
        // ⚠️ Four tiles from the camp, never on it: a roof posed where the founders stand makes "walks to the house" and "walks
        // to the camp" the same tile, and the walk-in's check scored zero against a mutant that sent kin to the camp (D868).
        GridPos camp = world.BandCamp.ToTile();
        home.HomePosition ??= Point.CentreOf(new GridPos(camp.X + 4, camp.Y));
        var library = new Library { Position = Point.CentreOf(home.HomeTile!.Value), Name = "the probe's library", Shelves = 3 };
        (int letters, bool waiting, bool on, int kinOf) = (home.LettersWritten, home.AnswerWaiting, world.LettersEnabled, member.CameByLetterOf);
        string? borrowing = null;
        float widest = 0f;
        world.Libraries.Add(library);
        try
        {
            world.LettersEnabled = true;
            home.LettersWritten = 3;
            home.AnswerWaiting = false;
            OpenCard(new CardSubject(CardKind.Library, world.Libraries.Count - 1));
            Card card = _selectedCard!;
            borrowing = world.SayTheLibrary(library).Sentence;
            if (!card.Letters.Visible || card.Letters.Text != borrowing
                || !borrowing.Contains("writing to kin, 3 letters out, none answered yet", StringComparison.Ordinal))
            {
                faults.Add($"the library's card reads \"{(card.Letters.Visible ? card.Letters.Text : "(hidden)")}\", not \"{borrowing}\"");
            }

            // The switch: off, the card says so (not amber — a choice); on again.
            if (card.Controls.Letters is not Button toggle)
            {
                faults.Add("the library's card has no letters switch");
            }
            else
            {
                // ⛔ ON SCREEN, NOT ONLY PRESSABLE (D870): a signal presses a hidden button too, and D868's line was green
                // while Joe could not see the switch. Every ancestor visible, the card's fold open as the game opens it.
                if (!toggle.IsVisibleInTree())
                {
                    faults.Add("the letters switch is on the library's card but not shown");
                }

                toggle.EmitSignal(BaseButton.SignalName.Pressed);
                RefreshCards(world);
                if (world.LettersEnabled || toggle.Text != "Letters to kin: off"
                    || card.Letters.Text != "Letters to kin are off — nobody writes, and nobody comes."
                    || UiLook.TintOf(card.Letters) == LightStopped)
                {
                    faults.Add($"letters off reads \"{toggle.Text}\" / \"{card.Letters.Text}\" (on: {world.LettersEnabled})");
                }

                toggle.EmitSignal(BaseButton.SignalName.Pressed);
                RefreshCards(world);
                if (!world.LettersEnabled || toggle.Text != "Letters to kin: ON")
                {
                    faults.Add($"letters back on reads \"{toggle.Text}\" (on: {world.LettersEnabled})");
                }
            }

            // An answer standing: counted on the library's card.
            home.AnswerWaiting = true;
            RefreshCards(world);
            if (!card.Letters.Text.Contains("1 answer waits on", StringComparison.Ordinal))
            {
                faults.Add($"an answer standing reads \"{card.Letters.Text}\"");
            }

            foreach (string said in new[]
            {
                "Lends paper to 99 of 99 homes within a 12-tile walk — 99 are writing to kin, 999 letters out, 99 answers wait on "
                    + "a bed, 99 answers wait on food to spare, kin have come to 99 homes.",
                "No home is within a 12-tile walk, so nobody comes to borrow. A library draws the homes around it: build it near them.",
            })
            {
                LettersLine(card, said, amber: true);
                ForceUpdateTransform();
                widest = Mathf.Max(widest, card.Panel.GetCombinedMinimumSize().X);
            }

            CloseCard(card);

            // ---- the household's card ----
            OpenCard(new CardSubject(CardKind.Household, home.Id));
            Card house = _selectedCard!;
            string? line = world.SayTheHouseholdsLetters(home);
            if (line is null || !house.Letters.Visible || house.Letters.Text != line || UiLook.TintOf(house.Letters) != LightStopped)
            {
                faults.Add($"the household's card reads \"{(house.Letters.Visible ? house.Letters.Text : "(hidden)")}\", not \"{line}\" in amber");
            }

            home.AnswerWaiting = false;
            RefreshCards(world);
            if (house.Letters.Text != "Writing to kin in the lowlands — 3 letters so far." || UiLook.TintOf(house.Letters) == LightStopped)
            {
                faults.Add($"a writing household's card reads \"{house.Letters.Text}\"");
            }

            CloseCard(house);

            // ---- the relative's card, and their walk in ----
            member.CameByLetterOf = home.Id;
            OpenCard(new CardSubject(CardKind.Villager, member.Id));
            Card person = _selectedCard!;
            if (world.SayWhoseKin(member) is not string kin || !person.Subtitle.Text.EndsWith(kin, StringComparison.Ordinal))
            {
                faults.Add($"a relative's card reads \"{person.Subtitle.Text}\"");
            }

            CloseCard(person);
            if (home.HomeTile == camp)
            {
                faults.Add("the household's door is the camp, so where a relative walks to proves nothing");
            }

            if (VillageMap.WhereTheyWalkTo(world, member.Id) != home.HomeTile)
            {
                faults.Add($"a relative walks in to {VillageMap.WhereTheyWalkTo(world, member.Id)}, not their household's door {home.HomeTile}");
            }

            // ⭐ And their walk-in holds the village at 1×, as a band's does (Joe, D870: "a relative's arrival should drop the
            // game to 1× like the nomads") — `BeginWalkIn`'s answer is what the shell slows down on.
            if (!_map.BeginWalkIn(world, new List<int> { member.Id }))
            {
                faults.Add("a relative's walk-in does not hold the village at 1×");
            }

            _map.ClearWalkInsForTheProbe();
            member.CameByLetterOf = 0;
            if (VillageMap.WhereTheyWalkTo(world, member.Id) != camp)
            {
                faults.Add("a band's member no longer walks in to the camp");
            }

            if (widest > CardWidth + 1f)
            {
                faults.Add($"the letters line widens a card to {widest:F0}");
            }
        }
        finally
        {
            world.Libraries.Remove(library);
            home.HomePosition = roofWas;
            (home.LettersWritten, home.AnswerWaiting, world.LettersEnabled, member.CameByLetterOf) = (letters, waiting, on, kinOf);
            RefreshCards(world);
        }

        return faults.Count == 0
            ? $"[widths] library: ✅ a library's card says who borrows (\"{borrowing}\"), an answer waiting, and letters off by its "
                + $"switch, not in amber; a household's card reads its letters, amber while an answer waits; a relative's card says whose "
                + $"kin; the widest line holds {CardWidth:F0} ({widest:F0}); a relative walks in to their household's door at 1×, a band to the camp; the switch is on screen"
            : $"[widths] library: ⛔ {string.Join("; ", faults)}";
    }

    /// <summary>
    /// ⭐ CONTENTMENT ON THE CARD (W2, `morale.md §13` step 3): a person's NEEDS reads <i>Content</i> with nothing troubling them,
    /// <i>Content</i> with the sim's sentence for one cause, <i>Unsettled</i> in amber with it for two; a child has no pill.
    /// Posed on the first adult and put back.
    /// </summary>
    private string TheContentmentIsOnTheCard()
    {
        SimWorld world = _loop.World;
        var faults = new List<string>();
        Villager? adult = world.Villagers.FirstOrDefault(v => v.CanWork);
        if (adult is null)
        {
            return "[widths] contentment: ⛔ no adult to open a card on";
        }

        (int causes, int seasons, LifeStage stage) was = (adult.ContentmentCauses, adult.SeasonsUnsettled, adult.LifeStage);
        string? one = null;
        string? two = null;
        string? thinking = null;
        try
        {
            OpenCard(new CardSubject(CardKind.Villager, adult.Id));
            Card card = _selectedCard!;
            (PanelContainer pill, Label text) = card.Person.Needs[4];

            void Pose(int bits, int unsettled)
            {
                adult.ContentmentCauses = bits;
                adult.SeasonsUnsettled = unsettled;
                RefreshCards(world);
            }

            Pose(0, 0);
            if (!pill.Visible || text.Text != "Content" || pill.TooltipText != $"{adult.Name} is content here.")
            {
                faults.Add($"nothing held reads \"{text.Text}\" — \"{pill.TooltipText}\"");
            }

            Pose(1 << (int)ContentmentCause.FarWalk, 0);
            one = world.ContentmentNoteFor(adult);
            if (text.Text != "Content" || one is null || pill.TooltipText != one || UiLook.TintOf(text) == LightStopped)
            {
                faults.Add($"one cause reads \"{text.Text}\" — \"{pill.TooltipText}\"");
            }

            Pose((1 << (int)ContentmentCause.FarWalk) | (1 << (int)ContentmentCause.NoRoof), 1);
            two = world.ContentmentNoteFor(adult);
            if (text.Text != "Unsettled" || two is null || pill.TooltipText != two || UiLook.TintOf(text) != LightStopped)
            {
                faults.Add($"two causes read \"{text.Text}\"{(UiLook.TintOf(text) == LightStopped ? string.Empty : ", not amber")} — \"{pill.TooltipText}\"");
            }

            // A year unsettled (step 5): the same pill, and the sentence says they are thinking of leaving.
            Pose((1 << (int)ContentmentCause.FarWalk) | (1 << (int)ContentmentCause.NoRoof), world.Config.ContentmentThinkingOfLeavingSeasons);
            thinking = world.ContentmentNoteFor(adult);
            if (text.Text != "Unsettled" || thinking is null || pill.TooltipText != thinking
                || !thinking.StartsWith($"{adult.Name} is thinking of leaving — ", StringComparison.Ordinal))
            {
                faults.Add($"a year unsettled reads \"{text.Text}\" — \"{pill.TooltipText}\"");
            }

            adult.LifeStage = LifeStage.Child;
            RefreshCards(world);
            if (pill.Visible)
            {
                faults.Add("a child's card shows the pill");
            }

            CloseCard(card);
        }
        finally
        {
            adult.ContentmentCauses = was.causes;
            adult.SeasonsUnsettled = was.seasons;
            adult.LifeStage = was.stage;
            RefreshCards(world);
        }

        // ---- the household's card: the longer wait for a child (step 4) ----
        string? waiting = null;
        Villager? partner = world.Villagers.FirstOrDefault(v => v.CanWork && v.IsPaired
            && world.FindVillager(v.PartnerId) is { Alive: true } p && p.HouseholdId == v.HouseholdId);
        Household? family = partner is null ? null : world.FindHousehold(partner.HouseholdId);
        if (partner is null || family is null)
        {
            faults.Add("no couple at home to pose the longer wait on");
        }
        else
        {
            (int seasons, int lastBirth, Kith.Sim.Core.Point? roof) kept = (partner.SeasonsUnsettled, family.LastBirthYear, family.HomePosition);
            try
            {
                // A roof too: without one the roof holds the child off, and the card says nothing of contentment (D71).
                family.HomePosition ??= partner.Position;
                partner.SeasonsUnsettled = 1;
                family.LastBirthYear = world.Clock.Year - world.Config.BirthIntervalYears;
                OpenCard(new CardSubject(CardKind.Household, family.Id));
                Card card = _selectedCard!;
                waiting = world.ChildNoteFor(family);
                if (waiting is null || !card.Status.Text.EndsWith(waiting, StringComparison.Ordinal))
                {
                    faults.Add($"an unsettled couple's household reads \"{card.Status.Text}\"{(waiting is null ? " (and the sim said nothing)" : string.Empty)}");
                }

                partner.SeasonsUnsettled = 0;
                RefreshCards(world);
                if (card.Status.Text.Contains("Not ready for another child", StringComparison.Ordinal))
                {
                    faults.Add("a settled couple's household still says it is not ready");
                }

                CloseCard(card);
            }
            finally
            {
                partner.SeasonsUnsettled = kept.seasons;
                family.LastBirthYear = kept.lastBirth;
                family.HomePosition = kept.roof;
                RefreshCards(world);
            }
        }

        return faults.Count == 0
            ? $"[widths] contentment: ✅ a person's NEEDS reads Content, Content with \"{one}\", Unsettled in amber with \"{two}\", a year on \"{thinking}\"; a child has no pill; "
                + $"an unsettled couple's household says \"{waiting}\", a settled one does not"
            : $"[widths] contentment: ⛔ {string.Join("; ", faults)}";
    }

    /// <summary>
    /// ⭐ <c>counter staffing:</c> (Joe's play note 12, D895) — a market's card carries the school's row, − and + change what it
    /// asks for, + stops at its seats and − at nobody; a stall's reads of one; a granary's card has no such row; and the hut's
    /// own card keeps the same row it had, unbounded.
    /// </summary>
    private string ACounterIsStaffedFromItsCard()
    {
        SimWorld world = _loop.World;
        var faults = new List<string>();
        StoreBuilding cart = world.StoreBuildings[0];
        foreach ((string what, int seats) in new[] { ("market", 2), ("stall", 1) })
        {
            var counter = new StoreBuilding
            {
                Catalog = world.GoodsCatalog,
                Id = 990_001,
                Kind = StoreKind.Market,
                Name = "Posed " + what,
                Position = cart.Position,
                Store = new Stockpile(world.GoodsCatalog.Count),
            };
            var keeping = new Workplace
            {
                Store = new Stockpile(world.GoodsCatalog.Count),
                Id = 990_002,
                Kind = JobKind.Marketer,
                Name = "Posed " + what,
                Position = cart.Position,
                Capacity = seats,
            };
            world.StoreBuildings.Add(counter);
            world.Workplaces.Add(keeping);
            try
            {
                OpenCard(new CardSubject(CardKind.Store, counter.Id));
                Card card = _selectedCard!;
                string Row() => $"{card.WorkersRow.Visible} {card.WorkersLabel.Text} {card.Workers.Text} +{(card.More.Disabled ? "off" : "on")} -{(card.Fewer.Disabled ? "off" : "on")}";
                var rows = new List<string> { Row() };
                card.More.EmitSignal(BaseButton.SignalName.Pressed); // past the seats: nothing
                rows.Add(Row());
                for (int i = 0; i <= seats; i++)
                {
                    card.Fewer.EmitSignal(BaseButton.SignalName.Pressed);
                }

                rows.Add(Row());
                card.More.EmitSignal(BaseButton.SignalName.Pressed);
                rows.Add(Row());

                // Written out, never computed from the rule (D419): full, full still, nobody, one.
                string[] wanted = what == "market"
                    ? new[] { "True Marketers 0 / 2 +off -on", "True Marketers 0 / 2 +off -on", "True Marketers 0 / 0 +on -off", "True Marketers 0 / 1 +on -on" }
                    : new[] { "True Marketers 0 / 1 +off -on", "True Marketers 0 / 1 +off -on", "True Marketers 0 / 0 +on -off", "True Marketers 0 / 1 +off -on" };
                if (!rows.SequenceEqual(wanted))
                {
                    faults.Add($"the {what}'s card reads [{string.Join(" | ", rows)}]");
                }

                // The cart stands on the same tile and is no market: no row, with a workplace right there to be mistaken for its own.
                OpenCard(new CardSubject(CardKind.Store, cart.Id));
                if (_selectedCard!.WorkersRow.Visible)
                {
                    faults.Add($"the cart's card has a staffing row beside the {what}'s");
                }

                OpenCard(new CardSubject(CardKind.Store, counter.Id));
                card = _selectedCard!;

                // The row is the card's own width, as the school's.
                ForceUpdateTransform();
                if (card.Panel.Size.X > CardWidth + 1f)
                {
                    faults.Add($"the {what}'s card is {card.Panel.Size.X:F0} wide");
                }

                // The same building's own card, if it were one: unbounded, as every workplace's is.
                card.Subject = new CardSubject(CardKind.Workplace, keeping.Id);
                keeping.StaffingOverride = seats;
                ChangeStaffingOf(card, +1);
                if (keeping.StaffingOverride != seats + 1)
                {
                    faults.Add($"a workplace's own card stops at its seats ({keeping.StaffingOverride})");
                }
            }
            finally
            {
                while (_cards.Count > 0)
                {
                    CloseCard(_cards[0]);
                }

                foreach (int id in keeping.WorkerIds.ToArray())
                {
                    faults.Add($"villager {id} was seated at the posed {what}");
                }

                world.StoreBuildings.Remove(counter);
                world.Workplaces.Remove(keeping);
            }
        }

        return faults.Count == 0
            ? "[widths] counter staffing: ✅ a market's card reads Marketers 0 / 2 and a stall's 0 / 1, − and + move it, + stops at the seats and − at nobody; the cart's has no row; a workplace's own card is as it was"
            : $"[widths] counter staffing: ⛔ {string.Join("; ", faults)}";
    }

    /// <summary>
    /// ⭐ D998 — a probe line, <c>card height:</c> (Joe: <i>"the building description box size and text seem to jump up and
    /// down quite a bit"</i>): a building's card grows for a longer sentence, keeps that height when the sentence shortens,
    /// finds its height again when a row hides, and is never shorter than what it holds.
    /// </summary>
    private string TheCardKeepsItsHeight()
    {
        var faults = new List<string>();

        // A store, because one stands at every founding — the status and door rows are every building card's.
        OpenCard(new CardSubject(CardKind.Store, _loop.World.StoreBuildings[0].Id));
        Card card = _selectedCard!;
        string sentenceWas = card.Status.Text;
        bool doorWas = card.Door.Visible;
        try
        {
            card.Door.Visible = true;
            card.Door.Text = "Its door is on the side.";
            card.Status.Text = "Working.";
            FitTheCardsHeight(card);
            float shortSaid = card.Panel.Size.Y;

            card.Status.Text = string.Concat(Enumerable.Repeat("The village has its meat, so the hunters are carrying it in. ", 4));
            FitTheCardsHeight(card);
            float longSaid = card.Panel.Size.Y;
            if (longSaid <= shortSaid + 1f)
            {
                faults.Add($"a four-sentence status left it {longSaid:F0} tall, {shortSaid:F0} with one word");
            }

            card.Status.Text = "Working.";
            FitTheCardsHeight(card);
            if (Mathf.Abs(card.Panel.Size.Y - longSaid) > 0.5f)
            {
                faults.Add($"the status shortened again and the card went {longSaid:F0} → {card.Panel.Size.Y:F0} (it should hold)");
            }

            card.Door.Visible = false;
            FitTheCardsHeight(card);
            float rowHidden = card.Panel.Size.Y;
            if (rowHidden >= longSaid - 1f)
            {
                faults.Add($"a row hidden left it {rowHidden:F0} tall, as tall as the longest sentence ({longSaid:F0})");
            }

            float holds = card.Panel.GetCombinedMinimumSize().Y;
            if (rowHidden + 0.5f < holds)
            {
                faults.Add($"it stands {rowHidden:F0} tall, shorter than the {holds:F0} it holds");
            }
        }
        finally
        {
            card.Status.Text = sentenceWas;
            card.Door.Visible = doorWas;
            CloseCard(card);
        }

        return faults.Count == 0
            ? "[widths] card height: ✅ a building card grows for a longer status, holds that height when it shortens, finds its height again when a row hides, never shorter than it holds"
            : $"[widths] card height: ⛔ {string.Join("; ", faults)}";
    }

    private string TheCardsHoldTheirShape()
    {
        // ⭐ The picture's own line (A262), printed beside the card's shape it belongs to — `Main.cs`'s list is the systems lane's.
        GD.Print(ThePictureIsTheMaps());

        SimWorld world = _loop.World;
        var faults = new List<string>();

        StoreBuilding store = world.StoreBuildings[0];
        Workplace? place = world.Workplaces.Find(w => !w.IsSite);
        Household home = world.Households[0];
        Villager villager = world.Villagers[0];

        OpenCard(new CardSubject(CardKind.Store, store.Id));
        Card first = _selectedCard!;
        ForceUpdateTransform();
        float width = first.Panel.Size.X;
        if (Mathf.Abs(width - CardWidth) > 1f)
        {
            faults.Add($"a store card is {width:F0} wide, not {CardWidth:F0}");
        }

        // Only a building can be renamed (D380): a store's card offers ✎, a home's and a person's do not.
        if (!first.Edit.Visible)
        {
            faults.Add("a store card offers no ✎");
        }

        // Unpinned: the next click replaces it. Pinned: the next click opens a second.
        OpenCard(new CardSubject(CardKind.Household, home.Id));
        if (_cards.Count != 1 || _cards[0].Subject.Kind != CardKind.Household)
        {
            faults.Add($"a second click left {_cards.Count} cards open instead of replacing the unpinned one");
        }

        if (_cards[0].Edit.Visible)
        {
            faults.Add("a household card offers ✎");
        }

        _cards[0].Pin.ButtonPressed = true;
        _cards[0].Pinned = true;
        OpenCard(new CardSubject(CardKind.Villager, villager.Id));
        if (_cards.Count != 2)
        {
            faults.Add($"a click beside a pinned card left {_cards.Count} cards, not 2");
        }

        if (_selectedCard!.Edit.Visible)
        {
            faults.Add("a villager card offers ✎");
        }

        // ⭐ EVERY WORKPLACE'S NUMBERS MEAN SOMETHING (D404): no raw `int.MaxValue`, and no "no ground"
        // on a trade that never works painted ground. Asked of every catalogue row that employs
        // somebody, with the numbers a finished building of that row would carry (the sim's own
        // rule: no `local_store_cap` is an unbounded store) — the probe's cold start has none built.
        int tradesAsked = 0;
        BuildingsCatalog rows = world.BuildingsCatalog;
        for (int id = 0; id < rows.Count; id++)
        {
            if (rows.EmployedBy(id) is not JobKind trade)
            {
                continue;
            }

            BuildingRow row = rows[id];
            tradesAsked++;
            (string wallValue, string wallKey) = WallCell(row.LocalStoreCap > 0 ? row.LocalStoreCap : int.MaxValue, row.Seats ?? 1);
            string held = $"{wallValue} {wallKey}";
            (string _, string where) = WhereItWorks(trade, 0, row.GatheringRadius, row.HuntingRadius, 0);
            if (held.Contains("2,147", StringComparison.Ordinal))
            {
                faults.Add($"a {row.Name}'s card would print int.MaxValue ({held})");
            }

            if (!SimWorld.KeepsWorkGround(trade) && where.Contains("ground", StringComparison.Ordinal))
            {
                faults.Add($"a {row.Name}'s card would talk about ground it never works ({where})");
            }
        }

        if (tradesAsked == 0)
        {
            faults.Add("no catalogue row employs anybody, so the card's numbers were asked of nothing");
        }

        // ⭐ A SITE SHOWS EVERY MATERIAL AND SAYS WHICH IS SHORT (D404): posed on the first kind whose
        // recipe wants more than one good, marked on the first tile that takes it.
        string siteShape = "no site siteToShow";
        foreach (BuildingKind kind in System.Enum.GetValues<BuildingKind>())
        {
            // A retired id (D571) has no row and no recipe to ask about.
            if (!world.BuildingsCatalog.Has((int)kind) || world.BuildingsCatalog[kind]?.HouseCapacity > 0 || BuildingRecipe.For(kind, world.Config).Materials.Count < 2)
            {
                continue;
            }

            Workplace? siteToShow = null;
            GridPos at = world.Map.FoundingSite;
            for (int r = 3; r < 20 && siteToShow is null; r++)
            {
                for (int dx = -r; dx <= r && siteToShow is null; dx++)
                {
                    var tile = new GridPos(at.X + dx, at.Y + r);
                    if (world.CanBuildAt(kind, tile).Allowed && world.Mark(kind, tile).Allowed)
                    {
                        siteToShow = world.Workplaces.Find(w => w.Construction is { IsFinished: false } c && c.Kind == kind);
                    }
                }
            }

            if (siteToShow is null)
            {
                continue;
            }

            OpenCard(new CardSubject(CardKind.Workplace, siteToShow.Id));
            Card siteCard = _selectedCard!;
            ForceUpdateTransform();
            siteShape = $"{siteCard.Values[0].Text} {siteCard.Keys[0].Text} · \"{siteCard.Status.Text}\" at {siteCard.Panel.Size.X:F0} wide";
            if (!siteCard.Keys[0].Text.Contains(" · ", StringComparison.Ordinal) || !siteCard.Status.Text.Contains("still wants", StringComparison.Ordinal))
            {
                faults.Add($"a site needing {siteToShow.Construction!.Recipe.Describe(world.GoodsCatalog)} reads {siteShape}");
            }

            // ⚠️ The number cells CLIP rather than widen, so a width check alone would pass a cell
            // that shows "0/40 · 0/…". Measured against the text itself.
            for (int i = 0; i < 1; i++)
            {
                Label value = siteCard.Values[i];
                Label key = siteCard.Keys[i];
                float valueWide = value.GetThemeFont("font").GetStringSize(value.Text, HorizontalAlignment.Left, -1, value.GetThemeFontSize("font_size")).X;
                float keyWide = key.GetThemeFont("font").GetStringSize(key.Text, HorizontalAlignment.Left, -1, key.GetThemeFontSize("font_size")).X;
                // The row is three ExpandFill cells, six apart, inside the panel's style margins —
                // laid out on the next frame, so derived here as the container will.
                float inner = siteCard.Panel.Size.X - siteCard.Panel.GetThemeStylebox("panel").GetMinimumSize().X;
                float cell = (inner - (2 * 6f)) / 3f;
                siteShape += $"; the cell {cell:F0} for {valueWide:F0} and {keyWide:F0}";
                if (valueWide > cell + 1f || keyWide > cell + 1f)
                {
                    faults.Add($"a site's materials clip in their cell ({valueWide:F0} and {keyWide:F0} in {cell:F0})");
                }

                // B4 (D491): a farm's trees still to clear, at their widest — three digits.
                string toClear = WhereItWorks(JobKind.Farmer, 999, 0, 0, 999).Key;
                siteShape += $"; a farm's \"{toClear}\" {(FitsItsCell(siteCard, siteCard.Keys[1], toClear) ? "fits" : "CLIPS")}";
                if (!FitsItsCell(siteCard, siteCard.Keys[1], toClear))
                {
                    faults.Add($"a farm's \"{toClear}\" clips in its cell");
                }

                // ⭐ A BUFFER SAYS WHAT IT HOLDS BY GOOD, AND IT FITS (D422): the lodge posed (meat and
                // leather: both named when they fit), then three goods from the catalogue's head with
                // the LAST the largest, so the order is the amount's and not the catalogue's — measured
                // in this same cell, the largest always named first.
                float Wide(Label label, string text) =>
                    label.GetThemeFont("font").GetStringSize(text, HorizontalAlignment.Left, -1, label.GetThemeFontSize("font_size")).X;
                bool Fits(string caption) => Wide(key, caption) <= cell + 1f;
                var lodge = new Stockpile(world.GoodsCatalog.Count);
                lodge.Receive(Goods.Meat, 10);
                lodge.Receive(Goods.Leather, 8);
                (string lodgeAmounts, string lodgeNames) = WhatItHolds(world, lodge, Fits);
                var three = new Stockpile(world.GoodsCatalog.Count);
                three.Receive((Goods)0, 3);
                three.Receive((Goods)1, 8);
                three.Receive((Goods)2, 10);
                (string threeAmounts, string threeNames) = WhatItHolds(world, three, Fits);
                string both = $"{world.GoodsCatalog.NameOf(Goods.Meat)} · {world.GoodsCatalog.NameOf(Goods.Leather)}";
                if (Fits(both) && lodgeNames != both)
                {
                    faults.Add($"a lodge of 10 meat and 8 leather reads \"{lodgeAmounts}\" over \"{lodgeNames}\" though \"{both}\" fits");
                }

                // ⛔ AND BOTH MUST FIT (D432). The line above passes whenever they do not, so a wider
                // margin on every card (twelve, briefly) turned the lodge back into "meat · others"
                // — D423's own complaint — with this line green. The cell is the budget; hold it.
                if (!Fits(both))
                {
                    faults.Add($"a lodge's \"{both}\" no longer fits its {cell:F0}px cell — it reads \"{lodgeNames}\"");
                }

                siteShape += $"; the lodge reads \"{lodgeAmounts}\" over \"{lodgeNames}\", three goods \"{threeAmounts}\" over \"{threeNames}\"";
                foreach ((string a, string n, Goods largest) in new[] { (lodgeAmounts, lodgeNames, Goods.Meat), (threeAmounts, threeNames, (Goods)2) })
                {
                    if (!n.StartsWith(world.GoodsCatalog.NameOf(largest), StringComparison.Ordinal))
                    {
                        faults.Add($"a buffer's largest good is not named first (\"{a}\" over \"{n}\")");
                    }

                    if (Wide(value, a) > cell + 1f || Wide(key, n) > cell + 1f)
                    {
                        faults.Add($"a buffer's goods clip in their cell (\"{a}\" over \"{n}\" in {cell:F0})");
                    }
                }
            }

            if (siteCard.Panel.Size.X > CardWidth + 1f)
            {
                faults.Add($"a site card widened to {siteCard.Panel.Size.X:F0}");
            }

            break;
        }

        if (place is not null)
        {
            OpenCard(new CardSubject(CardKind.Workplace, place.Id));
        }

        ForceUpdateTransform();
        float widest = 0f;
        float tallest = 0f;
        foreach (Card card in _cards)
        {
            widest = Mathf.Max(widest, card.Panel.Size.X);
            tallest = Mathf.Max(tallest, card.Panel.Size.Y);
            // A person's card has no numbers since D431 — its subtitle is the line that must read.
            string firstLine = card.Subject.Kind == CardKind.Villager ? card.Subtitle.Text : card.Values[0].Text;
            if (card.Status.Text.Length == 0 || firstLine.Length == 0)
            {
                faults.Add($"the {card.Subject.Kind} card has an empty status or first line");
            }
        }

        if (widest > CardWidth + 1f)
        {
            faults.Add($"a card widened to {widest:F0}");
        }

        // Every card's Settings fold open, its rows at their longest, and the width unmoved:
        // the rows wrap (HFlowContainer), so a control belongs to its card at any width.
        float widestOpen = 0f;
        foreach (Card card in _cards)
        {
            card.SettingsToggle.ButtonPressed = true;
            card.Settings.Visible = true;
            CardControls c = card.Controls;
            if (c.GroundLabel is not null) c.GroundLabel.Text = "Ground — 128 tiles, enough hands for 26:";
            if (c.GroundNote is not null) { c.GroundNote.Text = "The south-western farmhouse 2 is 128 tiles of field and 2 pairs of hands can sow 26 of them. The other 102 will lie fallow — put another farmer on, or paint a smaller field."; c.GroundNote.Visible = true; c.GroundRow!.Visible = true; }
            if (c.IdleLabel is not null) c.IdleLabel.Text = "Nothing to sow at the south-western farmhouse 2 — you asked the village to keep 2000 food and it has 1834.";
            if (c.QueueLabel is not null) { c.QueueLabel.Text = "3rd in the queue, after a granary and a stockpile:"; c.QueueRow!.Visible = true; }
            // ⚠️ The storage rows (D393) posed at their widest. Red-checked with a plain label for
            // the amount: ZERO — the name label expands to take what the amount gives up, so a row
            // cannot widen a 268 card whatever the amount reads. Kept as a pose, not as proof; the
            // `Amount()` cell is there so the rows line up, not to hold the width.
            foreach ((Goods _, HBoxContainer row, Label _, Label amount, Button take) in c.Storage)
            {
                row.Visible = true;
                amount.Text = "+12,345";
                take.ButtonPressed = true;
            }

            if (c.LimitRow is not null) c.LimitRow.Visible = true;

            // ⭐ The smithy's Forges dropdown (D446), with every kind a forge makes — and its budget
            // asserted (trap 139): the longest item must fit the card, since the button does not
            // widen to it (FitToLongestItem off) and would trim the kind's name instead.
            if (c.ForgeRow is not null)
            {
                c.ForgeRow.Visible = true;
                AddForgeItems(world, c);
                int forgeable = 0;
                foreach (Goods tool in world.GoodsCatalog.ToolsBestFirst)
                {
                    forgeable += world.GoodsCatalog[tool].ForgedFrom.Count > 0 ? 1 : 0;
                }

                if (c.Forge!.ItemCount != forgeable || forgeable < 2)
                {
                    faults.Add($"the smithy's dropdown offers {c.Forge.ItemCount} kinds of {forgeable} a forge makes");
                }

                float inner = CardWidth - card.Panel.GetThemeStylebox("panel").GetMinimumSize().X;
                for (int i = 0; i < c.Forge.ItemCount; i++)
                {
                    float wide = c.Forge.GetThemeFont("font").GetStringSize(c.Forge.GetItemText(i), HorizontalAlignment.Left, -1, c.Forge.GetThemeFontSize("font_size")).X
                        + c.Forge.GetThemeIcon("arrow").GetWidth() + 24f;
                    if (wide > inner)
                    {
                        faults.Add($"the smithy's dropdown item '{c.Forge.GetItemText(i)}' needs {wide:F0} of the card's {inner:F0}");
                    }
                }
            }

            // ⭐ The tailor's Sews: dropdown (D1057), the smithy's check again — every coat, two today, each inside the card.
            if (c.SewsRow is not null)
            {
                c.SewsRow.Visible = true;
                AddSewsItems(world, c);
                int coats = world.GoodsCatalog.CoatsBestFirst.Count;
                if (c.Sews!.ItemCount != coats || coats < 2 || c.SewsGoods[0] != Goods.Clothing)
                {
                    faults.Add($"the tailor's dropdown offers {c.Sews.ItemCount} coats of {coats}, leading with {(c.SewsGoods.Count > 0 ? c.SewsGoods[0] : "nothing")}");
                }

                float inner = CardWidth - card.Panel.GetThemeStylebox("panel").GetMinimumSize().X;
                for (int i = 0; i < c.Sews.ItemCount; i++)
                {
                    float wide = c.Sews.GetThemeFont("font").GetStringSize(c.Sews.GetItemText(i), HorizontalAlignment.Left, -1, c.Sews.GetThemeFontSize("font_size")).X
                        + c.Sews.GetThemeIcon("arrow").GetWidth() + 24f;
                    if (wide > inner)
                    {
                        faults.Add($"the tailor's dropdown item '{c.Sews.GetItemText(i)}' needs {wide:F0} of the card's {inner:F0}");
                    }
                }
            }

            // ⭐ The workshop's Makes: dropdown (D678), the smithy's check one building over — every good with a `made_from`,
            // at least the one (the handcart is the design, so the check is written for one), each inside the card.
            if (c.MakeRow is not null)
            {
                c.MakeRow.Visible = true;
                AddMakeItems(world, c);
                int makeable = 0;
                for (int id = 0; id < world.GoodsCatalog.Count; id++)
                {
                    makeable += world.GoodsCatalog[(Goods)id].MadeFrom.Count > 0 ? 1 : 0;
                }

                if (c.Make!.ItemCount != makeable || makeable < 1)
                {
                    faults.Add($"the workshop's dropdown offers {c.Make.ItemCount} goods of {makeable} a carpenter makes");
                }

                float inner = CardWidth - card.Panel.GetThemeStylebox("panel").GetMinimumSize().X;
                for (int i = 0; i < c.Make.ItemCount; i++)
                {
                    float wide = c.Make.GetThemeFont("font").GetStringSize(c.Make.GetItemText(i), HorizontalAlignment.Left, -1, c.Make.GetThemeFontSize("font_size")).X
                        + c.Make.GetThemeIcon("arrow").GetWidth() + 24f;
                    if (wide > inner)
                    {
                        faults.Add($"the workshop's dropdown item '{c.Make.GetItemText(i)}' needs {wide:F0} of the card's {inner:F0}");
                    }
                }
            }
        }

        ForceUpdateTransform();
        foreach (Card card in _cards)
        {
            widestOpen = Mathf.Max(widestOpen, card.Panel.GetCombinedMinimumSize().X);
        }

        if (widestOpen > CardWidth + 1f)
        {
            faults.Add($"with its settings open a card's minimum is {widestOpen:F0}");
        }

        // A name the player typed at the limit, and a status three lines long: neither may
        // widen the card — the bound is the panel's minimum, not what it happens to hold.
        Card posed = _cards[^1];
        posed.Title.Text = new string('W', SimWorld.NameLengthLimit);
        posed.Status.Text = "A status line that runs on for a good deal longer than any the sim writes, to see that it wraps inside the card rather than widening it.";
        ForceUpdateTransform();
        float posedWidth = posed.Panel.GetCombinedMinimumSize().X;
        if (posedWidth > CardWidth + 1f)
        {
            faults.Add($"a {SimWorld.NameLengthLimit}-letter name or a long status widens a card's minimum to {posedWidth:F0}");
        }

        // ⭐ A LIBRARY AND THE HALL HAVE CARDS (D396). Neither stands at the founding, so the
        // writers are posed with the facts a full one would carry — five shelves, every technique
        // name at the rename limit, four founders — and the width read back. Put back by the
        // refresh at the end, which rewrites the card for its real subject.
        var fullShelves = new List<(string What, string FoundBy)>();
        for (int i = 0; i < 5; i++)
        {
            fullShelves.Add((new string('W', SimWorld.NameLengthLimit), $"+15% to woodcutting · {new string('M', SimWorld.NameLengthLimit)}, Year 158"));
        }

        WriteLibraryCard(posed, new string('L', SimWorld.NameLengthLimit), 5, fullShelves, 1, 1, 0);
        ForceUpdateTransform();
        float libraryWidth = posed.Panel.GetCombinedMinimumSize().X;
        if (libraryWidth > CardWidth + 1f)
        {
            faults.Add($"a full library with 40-letter techniques widens a card's minimum to {libraryWidth:F0}");
        }

        if (posed.Values[0].Text != "5/5" || posed.People.GetChildCount() != 5)
        {
            faults.Add($"a full library card reads {posed.Values[0].Text} with {posed.People.GetChildCount()} rows, not 5/5 with 5");
        }

        var founders = new List<(string Name, string Life)>();
        for (int i = 0; i < 4; i++)
        {
            founders.Add((new string('F', SimWorld.NameLengthLimit), "73 · 71 winters"));
        }

        WriteTownHallCard(posed, new string('H', SimWorld.NameLengthLimit), founders, 58, 1, 3, 2, 0);
        ForceUpdateTransform();
        float hallWidth = posed.Panel.GetCombinedMinimumSize().X;
        if (hallWidth > CardWidth + 1f)
        {
            faults.Add($"a hall with four 40-letter founders widens a card's minimum to {hallWidth:F0}");
        }

        if (posed.Values[0].Text != "4" || posed.People.GetChildCount() != 4)
        {
            faults.Add($"a hall card reads {posed.Values[0].Text} founders with {posed.People.GetChildCount()} rows, not 4 with 4");
        }

        // The numerals beside a 40-letter name are never the part that clips (D397), and the
        // hall's card offers View records.
        foreach (Node row in posed.People.GetChildren())
        {
            if (row.GetChildCount() == 2 && row.GetChild(1) is Label numerals && numerals.Size.X < numerals.GetCombinedMinimumSize().X - 1f)
            {
                faults.Add($"a founder's numerals are squeezed to {numerals.Size.X:F0} of {numerals.GetCombinedMinimumSize().X:F0}");
            }
        }

        if (!posed.OffersRecords)
        {
            faults.Add("the hall's card offers no View records");
        }

        // ⛔ AND A REFRESH NEVER HIDES IT (Joe, playing W13: *"clicking 'view records' doesnt do anything"*) — a button
        // hidden and shown between the press and the release loses the click (D947). A refresh's button steps, on the
        // posed hall: it stays shown and never changes. ⚠️ The probe's village has no hall, so ShowCard's own writer
        // cannot run here — the steps are the ones it calls, in its order.
        SettleTheCardsButton(posed, true);
        int flips = 0;
        void Flipped() => flips++;
        posed.Records.VisibilityChanged += Flipped;
        ForgetTheCardsButton(posed);
        WriteTownHallCard(posed, new string('H', SimWorld.NameLengthLimit), founders, 58, 1, 3, 2, 0);
        SettleTheCardsButton(posed, true);
        posed.Records.VisibilityChanged -= Flipped;
        if (flips != 0 || !posed.Records.Visible)
        {
            faults.Add($"a hall card's refresh changed View records {flips} times, so a click across it is lost");
        }

        // ⭐ AND A WELL (D427), posed the same way — a 40-letter name, a crowd of households and a
        // lifetime of trips — and then the empty one, whose sentence is the longest.
        WriteWellCard(posed, new string('W', SimWorld.NameLengthLimit), 1234, 12_345_678, world.Config.HomeWellReachTiles, 1, 1, 0);
        ForceUpdateTransform();
        float wellWidth = posed.Panel.GetCombinedMinimumSize().X;
        if (wellWidth > CardWidth + 1f)
        {
            faults.Add($"a busy well with a 40-letter name widens a card's minimum to {wellWidth:F0}");
        }

        if (posed.Values[0].Text != "1234" || posed.Values[1].Text != "12,345,678")
        {
            faults.Add($"a well card reads {posed.Values[0].Text} households and {posed.Values[1].Text} trips, not 1234 and 12,345,678");
        }

        WriteWellCard(posed, "well 1", 0, 0, world.Config.HomeWellReachTiles, 1, 1, 0);
        ForceUpdateTransform();
        float emptyWell = posed.Panel.GetCombinedMinimumSize().X;
        if (emptyWell > CardWidth + 1f)
        {
            faults.Add($"a well nobody draws at widens a card's minimum to {emptyWell:F0}");
        }

        // ⭐ AND A BRIDGE (D546), the same two poses — a 40-letter name over the widest span with a lifetime
        // of crossings and the longest caption, then one nobody has crossed this year.
        WriteBridgeCard(posed, new string('B', SimWorld.NameLengthLimit), "wooden bridge", world.Config.BridgeMaxLengthTiles,
            world.Config.BridgeMaxLengthTiles - 2, 12_345, 1_234_567,
            $"The village learns stone after {world.Config.StoneBridgeUnlockCrossings:N0} crossings (1,999 so far).", false);
        ForceUpdateTransform();
        float bridgeWidth = posed.Panel.GetCombinedMinimumSize().X;
        if (bridgeWidth > CardWidth + 1f)
        {
            faults.Add($"a busy bridge with a 40-letter name widens a card's minimum to {bridgeWidth:F0}");
        }

        if (posed.Values[1].Text != "12,345" || posed.Values[2].Text != "1,234,567")
        {
            faults.Add($"a bridge card reads {posed.Values[1].Text} and {posed.Values[2].Text} crossings, not 12,345 and 1,234,567");
        }

        WriteBridgeCard(posed, "stone bridge 1", "stone bridge", 3, 1, 0, 0, "Set in stone — the quicker crossing.", true);
        ForceUpdateTransform();
        float quietBridge = posed.Panel.GetCombinedMinimumSize().X;
        if (quietBridge > CardWidth + 1f)
        {
            faults.Add($"a bridge nobody crossed this year widens a card's minimum to {quietBridge:F0}");
        }

        // ⭐ AND A WOODEN BRIDGE WITH ITS STONE REBUILD QUEUED (2026-11-07, Joe: "note of the transition and its
        // progress"): the longest line the sim can say — a 40-letter name, the widest span, a queue in the teens and two
        // materials in the thousands — inside the width, and the status is where it was put, not the clipped caption.
        const string longestRebuild = "Being set in stone — 12th in the queue, 1,234 of 1,440 logs and 1,234 of 4,320 stone delivered, 31% done.";
        WriteBridgeCard(posed, new string('B', SimWorld.NameLengthLimit), "wooden bridge", world.Config.BridgeMaxLengthTiles,
            world.Config.BridgeMaxLengthTiles - 2, 12_345, 1_234_567, "being set in stone — 31% done", false, longestRebuild);
        ForceUpdateTransform();
        float rebuildingBridge = posed.Panel.GetCombinedMinimumSize().X;
        if (rebuildingBridge > CardWidth + 1f)
        {
            faults.Add($"a wooden bridge with its stone rebuild queued widens a card's minimum to {rebuildingBridge:F0}");
        }

        if (!posed.Status.Text.EndsWith(longestRebuild, StringComparison.Ordinal))
        {
            faults.Add("a queued rebuild's progress is not on the bridge card's status line");
        }

        // ⭐ AND WITH AN END SHUT (D1312), under the longest name a house can have: said, and inside the width.
        string shutEnd = $"Nobody can step off its end — the {new string('W', SimWorld.NameLengthLimit)} house is in the way.";
        WriteBridgeCard(posed, "stone bridge 1", "stone bridge", 8, 4, 0, 0, "Set in stone — the quicker crossing.", true, shut: shutEnd);
        ForceUpdateTransform();
        float shutBridge = posed.Panel.GetCombinedMinimumSize().X;
        if (shutBridge > CardWidth + 1f || !posed.Status.Text.StartsWith(shutEnd, StringComparison.Ordinal))
        {
            faults.Add($"a bridge with an end shut is {shutBridge:F0} wide and reads \"{posed.Status.Text}\"");
        }

        // ⭐ AND EVERY CONDITION (D556), posed on that card: the four states, the bridge's own failing and fallen-in
        // words, and a bridge kept open with the longest reason the sim gives — each visible, said, and inside 268.
        string longName = new('N', SimWorld.NameLengthLimit);
        var conditions = new (string What, WearReport Report, bool Bridge, bool Closed, string? Why)[]
        {
            ("sound", new WearReport(Condition.Sound, 12, 6, 70, 0, false), false, false, null),
            ("worn", new WearReport(Condition.Worn, 45, 3, 30, 0, false), false, false, null),
            ("failing", new WearReport(Condition.Failing, 63, 7, 27, 0, false), false, false, null),
            ("fallen in", new WearReport(Condition.Ruin, 100, 0, 0, 0, false), false, false, null),
            ("a failing deck", new WearReport(Condition.Failing, 63, 7, 27, 0, false), true, false, null),
            ("a closed deck", new WearReport(Condition.Ruin, 100, 0, 0, 0, false), true, true, null),
            ("a deck kept open", new WearReport(Condition.Ruin, 100, 0, 0, 0, false), true, false,
                $"It stays open — closing it would cut off the {longName} household's house."),
            ("stone", new WearReport(Condition.Sound, null, null, null, 0, false), true, false, null),
        };

        foreach ((string what, WearReport report, bool isABridge, bool closed, string? why) in conditions)
        {
            Wear(posed, report, world.Config, isABridge, closed, why);
            ForceUpdateTransform();
            float wornWidth = posed.Panel.GetCombinedMinimumSize().X;
            if (wornWidth > CardWidth + 1f)
            {
                faults.Add($"a card saying {what} widens its minimum to {wornWidth:F0}");
            }

            if (!posed.Wear.Visible || posed.Wear.Text.Length == 0)
            {
                faults.Add($"a card saying {what} shows no condition line");
            }

            bool warns = report.State >= Condition.Worn;
            if (warns != (UiLook.TintOf(posed.Wear) == LightStopped))
            {
                faults.Add($"a card saying {what} is {(warns ? "not amber" : "amber")}");
            }
        }

        // Drag: move the selected card's panel and read it back.
        Card dragged = _cards[^1];
        Vector2 before = dragged.Panel.Position;
        dragged.Panel.Position = before + new Vector2(40f, 30f);
        if (dragged.Panel.Position != before + new Vector2(40f, 30f))
        {
            faults.Add("a card did not stay where it was put");
        }

        // One structure, one panel (D377): with a store's card open the docked "What's here" is
        // hidden; on bare ground, with no card, it shows.
        OnBuildingClicked(store.Tile);
        RefreshInspector(world);
        bool twoPanels = _whatsHerePanel.Visible;
        GridPos bare = world.Map.FoundingSite;
        for (int dx = 0; dx < 12; dx++)
        {
            var candidate = new GridPos(world.Map.FoundingSite.X + dx, world.Map.FoundingSite.Y + 5);
            if (world.StoreAt(candidate) is null && world.WorkplaceCovering(candidate) is null && world.HouseholdAt(candidate) is null)
            {
                bare = candidate;
                break;
            }
        }

        _selectedTile = bare;
        _selectedVillagerId = 0;
        RefreshInspector(world);
        bool groundReads = _whatsHerePanel.Visible;
        if (twoPanels)
        {
            faults.Add("a store showed two panels — its card and the docked one");
        }

        if (!groundReads)
        {
            faults.Add("bare ground, with no card, read nowhere");
        }

        int open = _cards.Count;
        while (_cards.Count > 0)
        {
            CloseCard(_cards[0]);
        }

        return faults.Count == 0
            ? $"[widths] cards: ✅ a card of each of the four kinds opened and a full library, the hall and a well posed, every condition said inside the width, every workplace's numbers honest, a site {siteShape}, the smithy's Forges dropdown offering every kind a forge makes and fitting, all {CardWidth:F0} wide, the tallest {tallest:F0}px closed and {widestOpen:F0} wide with every setting open; an unpinned card is replaced, a pinned one stays ({open} open at the end); one panel per structure"
            : $"[widths] cards: ⛔ {string.Join("; ", faults)}";
    }

    /// <summary>⭐ A card's pin is the painted pushpin (<c>hud.md §8.3</c>, A217): its head lapis when pinned, for pinned is <i>on</i> (§10).</summary>
    private static void WearThePaintedPin(Button pin)
    {
        pin.Text = string.Empty;
        pin.Flat = true;
        ShowThePin(pin, hovered: false);
        pin.MouseEntered += () => ShowThePin(pin, hovered: true);
        pin.MouseExited += () => ShowThePin(pin, hovered: false);
    }

    /// <summary>The painted pin for the state the button is in: pinned, under the pointer, or at rest.</summary>
    private static void ShowThePin(Button pin, bool hovered) =>
        pin.Icon = UiLook.Mark(pin.ButtonPressed ? "pin_pinned" : hovered ? "pin_hover" : "pin");
}
