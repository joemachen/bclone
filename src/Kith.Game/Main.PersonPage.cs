using Godot;
using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

/// <summary>
/// ⭐ A person's page (`chronicle.md §3.1`–§3.3, piece 3, D1146): a life in a few lines — the sim's own sentences
/// (<see cref="SimWorld.LifeHeading"/>, <see cref="SimWorld.LifeOf"/>) — and the family drawn around them (<see cref="PersonTree"/>),
/// their siblings and the founders they are descended from; every name a click that moves the page to that person, and ‹ back.
/// </summary>
/// <remarks>
/// Reached from a villager's card (<i>Their life</i>), the cemetery card's names, a stone's click, the Chronicle window's People and a
/// founder's card in Records (piece 4, D1150). Living villagers' pages read to today, so it is written again once a game day while open, and on every click.
/// </remarks>
public partial class Main
{
    private const float PersonPageWidth = 784f;
    private const float PersonPageTallest = 640f;

    /// <summary>Inside the page's skin (its margins are the card skin's), and inside that its own scroll bar's room.</summary>
    private const float PersonPageInside = PersonPageWidth - 48f, PersonPageText = PersonPageInside - 32f;

    /// <summary>Between the portrait and the lines of the life, and how wide the lines are beside it.</summary>
    private const float PersonPageGap = 14f, PersonPageLines = PersonPageText - VillagerPortraits.OnAPage - PersonPageGap;

    private sealed class PersonPage
    {
        public required PanelContainer Panel { get; init; }

        public required Label Title { get; init; }

        /// <summary>The family's shield, at the page's head (`family-sigils.md §6`).</summary>
        public required TextureRect Shield { get; init; }

        public required Button Back { get; init; }

        public required VBoxContainer Life { get; init; }

        /// <summary>Their portrait, beside the lines of their life (A548).</summary>
        public required TextureRect Portrait { get; init; }

        public required PersonTree Tree { get; init; }

        public required ScrollContainer TreeScroll { get; init; }

        public required ScrollContainer Scroll { get; init; }

        public required VBoxContainer Inside { get; init; }

        public required HFlowContainer Siblings { get; init; }

        public required HFlowContainer Founders { get; init; }

        /// <summary><i>"Find in the village tree"</i> (`chronicle.md §3.6`, call 8) — shown once the hall stands, where the Records open.</summary>
        public required LinkButton Find { get; init; }

        public Stack<int> Behind { get; } = new();

        public int Showing { get; set; }

        public ulong WrittenOnDay { get; set; } = ulong.MaxValue;
    }

    private PersonPage? _personPage;

    /// <summary>Open a person's page, from a card, a name or a stone; from within the page, the one it left is kept for ‹ back.</summary>
    private void OpenThePersonPage(int villagerId, bool fromThePage = false)
    {
        if (_loop.World.FindVillager(villagerId) is null)
        {
            return;
        }

        PersonPage page = EnsureThePersonPage();
        bool opens = !page.Panel.Visible;
        if (fromThePage && page.Showing != 0 && page.Showing != villagerId)
        {
            page.Behind.Push(page.Showing);
        }
        else if (!fromThePage)
        {
            page.Behind.Clear();
        }

        page.Showing = villagerId;
        page.Panel.Visible = true;
        RaiseToTheFront(page.Panel);
        page.WrittenOnDay = ulong.MaxValue;
        RefreshThePersonPage(_loop.World);
        if (opens)
        {
            page.Panel.Position = WhollyOnScreen(
                new Vector2(Edge + DefaultPanelWidth + CardWidth + 32f, TopOfTheLeftColumn() + 26f),
                new Vector2(PersonPageWidth + Edge, PersonPageTallest + 60f + Edge),
                Size);
        }
    }

    private PersonPage EnsureThePersonPage()
    {
        if (_personPage is not null)
        {
            return _personPage;
        }

        var panel = new PanelContainer { MouseFilter = MouseFilterEnum.Stop, Visible = false, CustomMinimumSize = new Vector2(PersonPageWidth, 0) };
        panel.AddThemeStyleboxOverride("panel", PanelSkin());
        VBoxContainer column = Down(6);
        panel.AddChild(column);

        HBoxContainer head = Across(6);
        head.MouseFilter = MouseFilterEnum.Stop;
        Label grip = Muted("⋮⋮");
        grip.TooltipText = "Drag to move this window"; // the Menu's grips' words (D1290)
        grip.MouseFilter = MouseFilterEnum.Stop;
        grip.MouseDefaultCursorShape = CursorShape.Move;
        head.AddChild(grip);
        var back = new Button { Text = "‹", Flat = true, TooltipText = "Back to the page before", Disabled = true };
        UiLook.Square(back);
        head.AddChild(back);
        TextureRect shield = FamilyShields.Slot(36f);
        head.AddChild(shield);
        Label title = InTheHeadingFace(string.Empty, 20);
        title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        title.MouseFilter = MouseFilterEnum.Stop;
        title.ClipText = true;
        title.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        head.AddChild(title);
        var close = new Button { Text = "✕", Flat = true, TooltipText = "Close this window" }; // the Menu's windows' words (D1290)
        head.AddChild(close);
        UiLook.WindowHead(head, grip, title, close);
        column.AddChild(head);

        var scroll = new ScrollContainer { CustomMinimumSize = new Vector2(PersonPageInside, PersonPageTallest), HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        VBoxContainer inside = Down(10);
        inside.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        scroll.AddChild(inside);
        column.AddChild(scroll);

        HBoxContainer who = Across((int)PersonPageGap);
        TextureRect portrait = VillagerPortraits.Slot(VillagerPortraits.OnAPage);
        who.AddChild(portrait);
        VBoxContainer life = Down(4);
        life.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        who.AddChild(life);
        inside.AddChild(who);
        var tree = new PersonTree { MouseFilter = MouseFilterEnum.Pass };
        var treeScroll = new ScrollContainer { VerticalScrollMode = ScrollContainer.ScrollMode.Disabled, CustomMinimumSize = new Vector2(PersonPageText, 0) };
        treeScroll.AddChild(tree);
        inside.AddChild(treeScroll);
        var siblings = new HFlowContainer();
        inside.AddChild(siblings);
        var founders = new HFlowContainer();
        inside.AddChild(founders);
        var find = new LinkButton
        {
            Text = "Find in the village tree", Underline = LinkButton.UnderlineMode.OnHover, FocusMode = FocusModeEnum.None, Visible = false,
            TooltipText = "The town hall's records, on the Family tree, opened to this person",
        };
        inside.AddChild(find);

        var page = new PersonPage
        {
            Panel = panel, Title = title, Shield = shield, Back = back, Life = life, Portrait = portrait, Tree = tree, TreeScroll = treeScroll, Siblings = siblings, Founders = founders,
            Scroll = scroll, Inside = inside, Find = find,
        };
        find.Pressed += () => FindInTheVillageTree(page.Showing);
        back.Pressed += () =>
        {
            if (page.Behind.TryPop(out int before) && _loop.World.FindVillager(before) is not null)
            {
                page.Showing = before;
                page.WrittenOnDay = ulong.MaxValue;
                RefreshThePersonPage(_loop.World);
            }
        };
        MakeDraggable(grip, panel);
        MakeDraggable(title, panel);
        close.Pressed += () => panel.Visible = false;
        panel.MouseEntered += () => RaiseToTheFront(panel);
        AddChild(panel);
        FitBelowTheHead(panel, column, "a person's page", dialed: false); // D1262: never taller than the game's window
        _personPage = page;
        return page;
    }

    /// <summary>Write the page as the person stands — once a game day while it is open, on opening, and on every click.</summary>
    private void RefreshThePersonPage(SimWorld world)
    {
        if (_personPage is not { Panel.Visible: true } page)
        {
            return;
        }

        ulong day = world.Tick / (ulong)Mathf.Max(1, world.Config.TicksPerDay);
        if (day == page.WrittenOnDay)
        {
            return;
        }

        if (world.FindVillager(page.Showing) is not Villager v)
        {
            page.Panel.Visible = false;
            return;
        }

        page.WrittenOnDay = day;
        page.Title.Text = world.LifeHeading(v);
        FamilyShields.Put(page.Shield, v.Surname, gone: !v.Alive);
        page.Back.Disabled = page.Behind.Count == 0;
        page.Portrait.Texture = VillagerPortraits.Of(_map.PortraitKeyOf(world, v));
        page.Portrait.Visible = true;
        EmptyOut(page.Life);
        string? born = world.BornTo(v);
        foreach (string line in world.LifeOf(v))
        {
            page.Life.AddChild(LifeLine(line, born));
            born = null; // only the first line says how they came
        }

        FamilyOnThePage family = world.FamilyOf(v);
        page.Tree.Lay(family, world, who => VillagerPortraits.Of(_map.PortraitKeyOf(world, who, close: true)), id => OpenThePersonPage(id, fromThePage: true));
        page.TreeScroll.CustomMinimumSize = new Vector2(PersonPageText, page.Tree.CustomMinimumSize.Y + 12f);

        // ⚠️ Never brother, sister, son or daughter (§3.2): the sim keeps no gender, so siblings are siblings.
        Names(page.Siblings, family.Siblings.Count == 0 ? null : "Siblings: ", family.Siblings, string.Empty, world);
        Names(page.Founders, family.Founders.Count == 0 ? null : "Descended from ", family.Founders,
            family.Founders.Count == 1 ? ", a founder" : ", founders", world);
        page.Find.Visible = world.TownHall is not null;
        Callable.From(() => FitThePersonPage(page)).CallDeferred();
    }

    /// <summary>
    /// A line of their life. ⭐ The first, which names their parents, has the shield of the family they were <paramref name="born"/> to before
    /// it when a wedding gave them another's (`family-sigils.md §3`); null for none.
    /// </summary>
    private static HBoxContainer LifeLine(string line, string? born)
    {
        HBoxContainer row = Across(6);
        row.AddChild(FamilyShields.Put(FamilyShields.Slot(24f), born));
        Label said = Wrapped(Body(line));
        said.CustomMinimumSize = new Vector2(PersonPageLines - (born is null ? 0f : 26f), 0);
        row.AddChild(said);
        return row;
    }

    /// <summary>Once laid out: as tall as the life and the tree need, up to <see cref="PersonPageTallest"/> — a short life is no tall empty page.</summary>
    private static void FitThePersonPage(PersonPage page)
    {
        float high = Mathf.Min(page.Inside.GetCombinedMinimumSize().Y, PersonPageTallest);
        if (!Mathf.IsEqualApprox(page.Scroll.CustomMinimumSize.Y, high))
        {
            page.Scroll.CustomMinimumSize = new Vector2(PersonPageInside, high);
            page.Panel.ResetSize();
        }
    }

    /// <summary>A line of names, each a click: <i>"Siblings: Edda, Will"</i>, <i>"Descended from Otto Ashford and Mira Ashford, founders"</i>.</summary>
    private void Names(HFlowContainer row, string? lead, IReadOnlyList<Villager> names, string tail, SimWorld world)
    {
        EmptyOut(row);
        row.Visible = lead is not null;
        if (lead is null)
        {
            return;
        }

        row.AddChild(Body(lead));
        for (int i = 0; i < names.Count; i++)
        {
            Villager who = names[i];
            var link = new LinkButton { Text = who.FullName, Underline = LinkButton.UnderlineMode.OnHover, TooltipText = world.LifeHeading(who), FocusMode = FocusModeEnum.None };
            int id = who.Id;
            link.Pressed += () => OpenThePersonPage(id, fromThePage: true);
            row.AddChild(link);
            string between = i == names.Count - 1 ? tail : i == names.Count - 2 ? " and " : ", ";
            if (between.Length > 0)
            {
                row.AddChild(Body(between));
            }
        }
    }

    private static void EmptyOut(Node box)
    {
        foreach (Node child in box.GetChildren())
        {
            box.RemoveChild(child);
            child.QueueFree();
        }
    }
}
