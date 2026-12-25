using Godot;
using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

/// <summary>The probe's <c>windows stand:</c> line (A633).</summary>
public partial class Main
{
    /// <summary>
    /// ⭐ <c>windows stand:</c> (A633, Joe, asked <i>"Fix the windows that run off screen or cover the build bar in the same job?"</i>:
    /// <i>"Yes, fix those too"</i>) — every window, card and box opened the way the game opens it, on the smallest screen (1,280 × 800) and
    /// on Joe's (2,560 × 1,440, which is 1,422 × 800 to the game), at 100 % and at the largest text, laid out by real frames and measured
    /// as it is <b>drawn</b>: wholly on the screen, clear of the build bar, its ✕ in its head and never in what scrolls, one bar to pull and
    /// not two. Each tab in turn; each again holding more than any screen; one remembered over the bar opened clear of it; one dragged over
    /// the bar left there, and clear of it when opened again; the build queue off the village log; the tool options clear of the bar and of
    /// whatever else stands on it; and the heights Joe dragged his again once the text is small.
    /// <para>
    /// ⭐ And off the boards at the top (A636, Joe: <i>"Keep tall windows off the top boards"</i>): over one only where the room under it is
    /// less than the window needs and less than half the screen, the people's before the goods and the speeds; one holding too much as tall
    /// as its room, all of it beside the boards; one remembered over the boards opened clear of them, one dragged there left till closed.
    /// </para>
    /// </summary>
    /// <remarks>
    /// ⛔ <b>The bar is measured where it is drawn, not asked of <see cref="WhereItStands"/> or <see cref="RoomAboveTheBar"/></b>, nor the boards of
    /// <see cref="TheTopFor"/>, or a window placed by a wrong sum would be judged by it. ⚠️ Last but the error boundary: it opens windows, poses visitors and moves the
    /// dial, and puts none of it back — the settings file is shut first, so nothing here is written down. The pause and the new valley's
    /// screen cover everything on purpose and are not asked.
    /// </remarks>
    private async Task<string> EveryWindowStandsClearOfTheBar()
    {
        SimWorld world = _loop.World;
        var faults = new List<string>();
        var asked = new SortedSet<string>(StringComparer.Ordinal);
        var over = new SortedSet<string>(StringComparer.Ordinal);
        int measured = 0;
        SetSpeed(0.0);
        _settingsLive = false;
        PoseTheVisitorsAndAPost(world);

        // The goods' and the people's boards as wide as Joe's Ashbourne has them (103 people, six goods shown): three rows on the small
        // screen at the largest text, where a tall window has to choose.
        _oakBoards!.Value.Goods.CustomMinimumSize = new Vector2(515f, 0f);
        _oakBoards.Value.People.CustomMinimumSize = new Vector2(336f, 0f);

        // People, the queue and the log dragged tall, as Joe has them: at the largest text they are given less, and all of it again after.
        const float People = 738f, Queue = 392f, Log = 263f;
        HoldThePeopleHeight(People);
        HoldTheList("queue", Queue);
        HoldTheList("log", Log);
        var screens = new (string Name, Vector2 On, int Dial)[]
        {
            ("1280×800 at 100%", new Vector2(1280f, 800f), PlayerSettings.DefaultUiScalePercent),
            ("Joe's at 100%", new Vector2(1422f, 800f), PlayerSettings.DefaultUiScalePercent),
            ("1280×800 at 150%", new Vector2(1280f, 800f), PlayerSettings.LargestUiScalePercent),
            ("Joe's at 150%", new Vector2(1422f, 800f), PlayerSettings.LargestUiScalePercent),
        };

        foreach ((string on, Vector2 screen, int dial) in screens)
        {
            CloseEveryWindow();
            Size = screen;
            SetUiScale(dial);
            await SomeFrames(4);
            ResetWindowPositions();
            await SomeFrames(4);

            // ---- each opened the game's way, all at once: none is moved for another but the queue for the log ----
            List<(string Name, PanelContainer Panel)> open = OpenEveryWindow(world);
            await SomeFrames(6);
            open.AddRange(OpenTheAlerts(world));
            await SomeFrames(6);
            Measure(open, on, posed: false);
            QueueAndLogKeepApart(on);

            // ---- the other tabs, the first again among them ----
            for (int tab = 0; tab < 5; tab++)
            {
                List<(string Name, PanelContainer Panel)> turned = TurnToTab(tab);
                await SomeFrames(6);
                Measure(turned, on, posed: false);
            }

            // ---- each holding more than any screen ----
            foreach (WindowFit fit in _fits)
            {
                fit.Below.CustomMinimumSize = new Vector2(0f, TallestPosed);
            }

            FitEveryWindow();
            await SomeFrames(6);
            Measure(open.Where(o => o.Panel != _rosterPanel && _fits.Exists(f => f.Panel == o.Panel)).Append(("Professions", _professionsPanel)), on, posed: true);
            foreach (WindowFit fit in _fits)
            {
                fit.Below.CustomMinimumSize = Vector2.Zero;
            }

            FitEveryWindow();

            // ---- remembered over the bar, or over the boards, each opens clear of it, and the place kept is still the player's ----
            foreach ((string where, Func<TitledPanel, WindowPlace> place) in new (string, Func<TitledPanel, WindowPlace>)[] { ("bar", OverTheBar), ("boards", OverTheBoards) })
            {
                CloseEveryWindow();
                await SomeFrames(2);
                foreach (TitledPanel titled in _titled)
                {
                    _playerPlaces[titled.Panel] = place(titled);
                    _placeWhenShown.Add(titled.Panel);
                }

                open = OpenEveryWindow(world);
                foreach (Card card in _cards.Where(_ => where == "boards"))
                {
                    card.Panel.Position = card.Panel.Position with { Y = 0f }; // as a card left there stands when the boards grow a row over it
                }

                await SomeFrames(6);
                Measure(open, $"{on}, remembered over the {where}", posed: false);
                if (where == "bar")
                {
                    QueueAndLogKeepApart($"{on}, remembered over the bar"); // both sent to the left edge, the boards' pass has room beside neither
                }

                foreach (TitledPanel titled in _titled.Where(t => _playerPlaces[t.Panel] != place(t)))
                {
                    faults.Add($"{titled.Title}'s remembered place over the {where} was rewritten on {on}");
                }
            }

            // ---- dragged over the bar it stays, whole on the screen, till it is closed ----
            PanelContainer dragged = _villageLogPanel;
            DragPanel(dragged, new Vector2((Size.X - (dragged.Size.X * _uiScale)) / 2f, Size.Y) - DrawnTopLeft(dragged));
            await SomeFrames(3);
            float foot = Drawn(dragged).End.Y;
            if (Mathf.Abs(foot - Size.Y) > 1f)
            {
                faults.Add($"the village log dragged to the foot of {on} rests with its foot at {foot:F0}");
            }

            dragged.Visible = false;
            await SomeFrames(2);
            dragged.Visible = true;
            await SomeFrames(3);
            Measure(new[] { ("the village log, dragged low, closed and opened", dragged) }, on, posed: false);

            // ---- and over the top boards ----
            float tallBefore = dragged.Size.Y;
            DragPanel(dragged, new Vector2(60f, 0f) - DrawnTopLeft(dragged));
            await SomeFrames(3);
            if (Drawn(dragged).Position.DistanceTo(new Vector2(60f, 0f)) > 1f || Mathf.Abs(dragged.Size.Y - tallBefore) > 1f)
            {
                faults.Add($"the village log dragged over the boards of {on} rests at {Drawn(dragged).Position}, {dragged.Size.Y:F0} tall from {tallBefore:F0}");
            }

            dragged.Visible = false;
            await SomeFrames(2);
            dragged.Visible = true;
            await SomeFrames(4);
            Measure(new[] { ("the village log, dragged high, closed and opened", dragged) }, on, posed: false);

            // ---- out from under them, its corner dragged down: as tall as the screen has beside the boards ----
            DragPanel(dragged, new Vector2(Size.X - (dragged.Size.X * _uiScale), 0f) - DrawnTopLeft(dragged));
            HoldTheList("log", 900f);
            await SomeFrames(3);
            float beside = Drawn(_toolBarPanel).Position.Y - Edge;
            if (Drawn(dragged).Size.Y < beside - 4f)
            {
                faults.Add($"the village log, moved beside the boards of {on} and its corner dragged, stands {Drawn(dragged).Size.Y:F0} tall of {beside:F0}");
            }

            HoldTheList("log", Log);
            _playerPlaces.Clear();
            _placeWhenShown.Clear();
            CloseEveryWindow();
            await SomeFrames(2);
            await TheToolOptionsStandClear(on);
        }

        SetUiScale(PlayerSettings.DefaultUiScalePercent);
        SetShown(WindowOf(_professionsPanel)!, false);
        SetShown(WindowOf(_rosterPanel)!, true);
        SetShown(WindowOf(_buildQueuePanel)!, true);
        SetShown(WindowOf(_villageLogPanel)!, true);
        await SomeFrames(4);
        foreach ((string name, float stands, float dragged) in new[]
                 {
                     ("People", _rosterPanel.Size.Y, People), ("the build queue's list", _buildQueueScroll.CustomMinimumSize.Y, Queue), ("the village log's", _villageLog.CustomMinimumSize.Y, Log),
                 })
        {
            if (Mathf.Abs(stands - dragged) > 1f)
            {
                faults.Add($"{name}, dragged to {dragged:F0}, stands {stands:F0} once the text is back at 100%");
            }
        }

        _oakBoards.Value.Goods.CustomMinimumSize = Vector2.Zero;
        _oakBoards.Value.People.CustomMinimumSize = Vector2.Zero;
        return faults.Count == 0
            ? $"[widths] windows stand: ✅ {asked.Count} windows, cards and tabs, {measured} times measured as drawn on 1,280 × 800 and Joe's 1,422 × 800, at 100% and 150%: "
                + "on the screen, clear of the build bar, the ✕ in the head, one bar to pull; each holding more than the screen too; remembered over the bar or the boards, opened clear; "
                + $"dragged there, left till closed; the queue off the log; the tool options off the bar and all that stands on it; three heights dragged at 100% given back after 150%; "
                + $"off the top boards, but over them where the room is too small: {(over.Count == 0 ? "none" : string.Join(", ", over))}. Asked: {string.Join(", ", asked)}"
            : $"[widths] windows stand: ⛔ {faults.Count} — {string.Join("; ", faults.Take(12))}{(faults.Count > 12 ? " …" : string.Empty)}";

        async Task SomeFrames(int count)
        {
            for (int i = 0; i < count; i++)
            {
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            }
        }

        Rect2 Drawn(PanelContainer panel) => new(DrawnTopLeft(panel), panel.Size * panel.Scale);

        WindowPlace OverTheBar(TitledPanel titled) =>
            new(titled.Right ? PlayerSettings.RightSide : PlayerSettings.LeftSide, (int)(Size.X / 2f) - 150, (int)Size.Y - 60);

        WindowPlace OverTheBoards(TitledPanel titled) => new(PlayerSettings.LeftSide, 60, 2);

        // The five boards as they are drawn; the people's is the one that may be covered first.
        List<(string Name, Rect2 At, bool People)> TheBoards()
        {
            (OakSign sign, OakDial dial, PanelContainer speeds, PanelContainer goods, PanelContainer people) = _oakBoards!.Value;
            return new List<(string Name, Rect2 At, bool People)>
            {
                ("the sign", At(sign), false), ("the dial", At(dial), false), ("the speeds", At(speeds), false), ("the goods", At(goods), false), ("the people", At(people), true),
            };

            Rect2 At(Control board) => new(board.GlobalPosition, board.Size * _uiScale);
        }

        // Off the boards, or over them for want of room; and one that holds too much as tall as the room it has.
        void OffTheBoards(string what, string named, PanelContainer panel, Rect2 at, bool posed)
        {
            List<(string Name, Rect2 At, bool People)> beneath = TheBoards().Where(b => at.Position.X + 0.6f < b.At.End.X && at.End.X - 0.6f > b.At.Position.X).ToList();
            float barTop = Drawn(_toolBarPanel).Position.Y, half = Size.Y / 2f;
            float UnderAll() => barTop - beneath.Select(b => b.At.End.Y).DefaultIfEmpty(Edge - 8f).Max() - 8f; // the gap under a board, and a pixel's rounding
            float UnderKept() => barTop - beneath.Where(b => !b.People).Select(b => b.At.End.Y).DefaultIfEmpty(Edge - 8f).Max() - 8f;

            // What it cannot do without: half the screen, or all it has if that is less — of a tabbed window, its tallest tab. Lore does not scroll.
            float needs = panel == _treePanel ? OverheadOf(panel).Least : Mathf.Min(half, Mathf.Max(at.Size.Y, OverheadOf(panel).Tallest));
            var covered = new List<string>();
            foreach ((string board, Rect2 drawn, bool people) in beneath.Where(b => at.Grow(-0.6f).Intersects(b.At)))
            {
                float room = people ? UnderAll() : UnderKept();
                if (room >= needs)
                {
                    faults.Add($"{what} covers {board}: {at.Position.X:F0},{at.Position.Y:F0} to {at.End.X:F0},{at.End.Y:F0}, with {room:F0} under it");
                }
                else
                {
                    covered.Add(board);
                }
            }

            if (covered.Count > 0 && !posed)
            {
                over.Add($"{named} ({(covered.Count == 5 ? "all five" : string.Join(" and ", covered))}, {Size.X:F0} wide at {(_uiScalePercent == PlayerSettings.DefaultUiScalePercent ? "100%" : "150%")})");
            }

            float given = UnderAll() >= half ? UnderAll() : UnderKept() >= half ? UnderKept() : barTop - Edge;
            if (posed && at.Size.Y < given - 4f)
            {
                faults.Add($"{what} stands {at.Size.Y:F0} tall in a room of {given:F0}");
            }
        }

        void Measure(IEnumerable<(string Name, PanelContainer Panel)> windows, string on, bool posed)
        {
            Rect2 bar = Drawn(_toolBarPanel);
            foreach ((string name, PanelContainer panel) in windows)
            {
                asked.Add(name);
                measured++;
                string what = $"{name}{(posed ? " holding too much" : string.Empty)} on {on}";
                if (!IsInstanceValid(panel) || !panel.Visible || panel.Size.Y <= 1f)
                {
                    faults.Add($"{what} is not shown");
                    continue;
                }

                Rect2 at = Drawn(panel);
                if (at.Position.X < -0.6f || at.Position.Y < -0.6f || at.End.X > Size.X + 0.6f || at.End.Y > Size.Y + 0.6f)
                {
                    faults.Add($"{what} leaves the screen: {at.Position.X:F0},{at.Position.Y:F0} to {at.End.X:F0},{at.End.Y:F0}");
                }

                if (at.Grow(-0.6f).Intersects(bar))
                {
                    faults.Add($"{what} covers the bar: {at.Position.X:F0},{at.Position.Y:F0} to {at.End.X:F0},{at.End.Y:F0}, the bar's top {bar.Position.Y:F0}");
                }

                OffTheBoards(what, name, panel, at, posed);
                WindowFit? fit = _fits.Find(f => f.Panel == panel);
                Button? close = panel.FindChildren("*", nameof(Button), true, false).OfType<Button>().FirstOrDefault(b => b.Text == "✕" && b.TooltipText.StartsWith("Close"));
                if (close is not null && (!close.IsVisibleInTree() || (fit?.Scroll.IsAncestorOf(close) ?? false) || !at.Grow(1f).Encloses(new Rect2(close.GlobalPosition, close.Size * panel.Scale))))
                {
                    faults.Add($"{what} has its ✕ out of its head");
                }

                if (fit is null)
                {
                    continue;
                }

                bool scrolls = fit.Scroll.VerticalScrollMode == ScrollContainer.ScrollMode.ShowAlways;
                float hidden = fit.Below.GetCombinedMinimumSize().Y - fit.Scroll.Size.Y;
                if (hidden > 1f && !scrolls)
                {
                    faults.Add($"{what} hides {hidden:F0} of itself with no bar to reach it");
                }

                if (!posed && scrolls && fit.Lists.Exists(l => ShownIn(l.List, fit.Below) && l.List.CustomMinimumSize.Y > GivesDownTo + 40f))
                {
                    faults.Add($"{what} has two bars to pull, its list {fit.Lists.First(l => ShownIn(l.List, fit.Below)).List.CustomMinimumSize.Y:F0} tall");
                }
            }
        }

        void QueueAndLogKeepApart(string on)
        {
            Rect2 queue = Drawn(_buildQueuePanel), log = Drawn(_villageLogPanel);
            if (!_buildQueuePanel.Visible || !_villageLogPanel.Visible || queue.Grow(-0.6f).Intersects(log))
            {
                faults.Add($"the build queue {queue} meets the village log {log} on {on}, or one is not shown");
            }
        }

        async Task TheToolOptionsStandClear(string on)
        {
            _map.BeginHarvesting(HarvestBrush.Trees, 1);
            var beside = new List<(string Name, Func<Control?> Open, Action Shut)> { ("alone", () => null, () => { }) };
            foreach ((BuildCategory category, Button button) in _categoryButtons.Where(c => c.Button.Visible).ToList())
            {
                beside.Add(($"beside {category}'s flyout", () => { ToggleTheFlyout(BuildTab.Build, category); return _flyout; }, CloseTheFlyout));
            }

            beside.Add(("beside the menu", () => { ToggleTheMenu(); return _windowsColumn; }, ToggleTheMenu));
            foreach ((string name, Func<Control?> opens, Action shut) in beside)
            {
                Control? other = opens();
                await SomeFrames(3);
                measured++;
                Rect2 at = Drawn(_toolOptions);
                if (!_toolOptions.Visible || at.Position.X < -0.6f || at.Position.Y < -0.6f || at.End.X > Size.X + 0.6f || at.End.Y > Size.Y + 0.6f)
                {
                    faults.Add($"the tool options {name} leave {on}: {at}, shown {_toolOptions.Visible}");
                }

                if (at.Grow(-0.6f).Intersects(Drawn(_toolBarPanel)) || (other is PanelContainer box && at.Grow(-0.6f).Intersects(Drawn(box))))
                {
                    faults.Add($"the tool options {name} cover it or the bar on {on}: {at}");
                }

                shut();
            }

            asked.Add("the tool options");
            _map.PutTheToolDown();
        }
    }

    /// <summary>Every window shut, the alerts and the cards with them, by the panels the game shows and hides.</summary>
    private void CloseEveryWindow()
    {
        foreach (Card card in _cards.ToList())
        {
            CloseCard(card);
        }

        foreach (WindowFit fit in _fits)
        {
            fit.Panel.Visible = false;
        }

        foreach (ShellWindow window in _windows)
        {
            SetShown(window, false);
        }

        CloseTheFlyout();
    }

    /// <summary>
    /// Every window opened by what opens it in play, with the panel to measure. People and Professions are one window's tabs: People is
    /// on first and Professions is <see cref="TurnToTab"/>'s.
    /// </summary>
    private List<(string Name, PanelContainer Panel)> OpenEveryWindow(SimWorld world)
    {
        var open = new List<(string Name, PanelContainer Panel)>();
        foreach (ShellWindow window in _windows)
        {
            if (window.Panel == _professionsPanel || window.Panel == _treePanel || window.Panel == _whatsHerePanel || window.Panel == _settingsPanel)
            {
                continue;
            }

            SetShown(window, true);
            open.Add((window.Name, window.Panel));
        }

        OpenTheTree();
        open.Add((LoreTitle, _treePanel));
        _windows.Find(w => w.Panel == _whatsHerePanel)!.Wanted = true;
        PoseWhatsHere();
        open.Add(("What's here", _whatsHerePanel));
        if (!_settingsPanel.Visible)
        {
            ToggleSettings();
        }

        open.Add(("Settings", _settingsPanel));
        if (_devBar is not null)
        {
            _devBar.Visible = true;
            open.Add(("Dev", _devBar));
        }

        OpenTheChronicle();
        open.Add(("the chronicle", EnsureTheChronicle().Panel));
        OpenTheRecords();
        open.Add(("the records", EnsureTheRecordsWindow().Panel));
        OpenThePersonPage(world.Villagers[0].Id);
        open.Add(("a person's page", EnsureThePersonPage().Panel));
        OpenTheRegionWindow();
        open.Add(("the region", EnsureTheRegionWindow().Panel));
        GreetTheCarter();
        open.Add(("the carter", EnsureTheCartersWindow().Panel));
        HearTheMinstrel();
        open.Add(("the minstrel's songs", EnsureTheMinstrelsWindow().Panel));
        OpenThePostsWindow(world.Workplaces.First(p => p.Kind == JobKind.Merchant).Id);
        open.Add(("the trading post", EnsureThePostsWindow().Panel));
        ShowTheMoveQuestion(new VillageMap.MoveQuestion(
            "Move the granary?", "The builders take it down here and raise it there; what it holds is carried across.", new Vector2(Size.X / 2f, Size.Y - 20f)));
        open.Add(("the move question", _moveBox));

        foreach ((string name, CardSubject subject) in ACardOfEachKind(world, new List<string>()))
        {
            Card card = BuildCard(subject);
            _cards.Add(card);
            PlaceNewCard(card);
            open.Add((name, card.Panel));
        }

        return open;
    }

    /// <summary>Both alerts, by the moments that raise them: a passing one in words long enough for three lines, and one that waits.</summary>
    private List<(string Name, PanelContainer Panel)> OpenTheAlerts(SimWorld world)
    {
        const string Told = "The old people say the well has not stood this low in their time. Water the fields while you can, and lay in what will keep.";
        world.Moments.Clear();
        world.Moments.Add(new Moment { Title = "A dry year coming", Body = Told, WaitsToBeDismissed = false, Tone = MomentTone.Warning });
        world.Moments.Add(new Moment { Title = "A boat from Ashford", Body = $"{Told}\n\n{Told}\n\n{Told}", WaitsToBeDismissed = true, Tone = MomentTone.Tidings });
        return new() { ("the passing moment", _passingPanel!), ("the moment", _momentPanel!) };
    }

    /// <summary>Every window with this many tabs turned to one of them, the first being 0.</summary>
    private List<(string Name, PanelContainer Panel)> TurnToTab(int tab)
    {
        var turned = new List<(string Name, PanelContainer Panel)>();
        if (tab == 1)
        {
            SetShown(WindowOf(_rosterPanel)!, false);
            SetShown(WindowOf(_professionsPanel)!, true);
            turned.Add(("Professions", _professionsPanel));
        }

        ChronicleWindow chronicle = EnsureTheChronicle();
        Turn("the chronicle", chronicle.Panel, new[] { chronicle.PeopleTab, chronicle.ValleyTab, chronicle.SongsTab });
        RecordsWindow records = EnsureTheRecordsWindow();
        Turn("the records", records.Panel, records.Tabs);
        PostWindow post = EnsureThePostsWindow();
        Turn("the trading post", post.Panel, post.Tabs);
        return turned;

        void Turn(string name, PanelContainer panel, IReadOnlyList<Button> tabs)
        {
            if (tab < tabs.Count)
            {
                tabs[tab].ButtonPressed = true;
                tabs[tab].EmitSignal(BaseButton.SignalName.Pressed);
                turned.Add(($"{name}, tab {tab + 1}", panel));
            }
        }
    }

    /// <summary>
    /// The carter at his stand, the minstrel at the door with the three longest songs, a merchant's post: the windows that shut themselves
    /// with nobody to show. Posed on the world the probe is about to leave.
    /// </summary>
    private static void PoseTheVisitorsAndAPost(SimWorld world)
    {
        GridPos stand = world.BandCamp.ToTile();
        GridPos edge = world.EdgeNearest(stand) ?? stand;
        var route = new List<GridPos> { edge };
        route.AddRange(world.TravelCost.RouteFrom(edge, stand));
        List<ulong> reached = route.Select(_ => 0UL).ToList();
        var carter = new CarterVisit
        {
            Call = CarterCall.BlueMoon, CalledFor = -1, InSide = 0, Stand = stand, OnAt = 0, Route = route, ReachedAt = reached, Reached = route.Count, Arrived = true,
        };
        for (int row = 0; row < Math.Min(3, world.Config.CarterWares.Count); row++)
        {
            if (world.Config.CarterWares[row].Kind != CarterWareKind.Technique)
            {
                carter.Wares.Add(new CarterWare(row, -1));
            }
        }

        world.Carter = carter;
        var minstrel = new MinstrelVisit { InSide = 0, Stand = stand, Tavern = 0, Route = route.ToList(), ReachedAt = reached.ToList(), Arrived = true };
        SkillRow skill = world.Config.Skills[0];
        Villager anybody = world.Villagers[0];
        world.Minstrel = new Minstrel { DrawnById = anybody.Id, DrawnByName = anybody.Name, DrawnBySkill = skill.Id, DrawnYear = 1, Visits = 1, LastYear = 1, Visit = minstrel };
        foreach (SongVerseRow verse in world.Config.SongVerses.OrderByDescending(v => v.Lines.Sum(l => l.Length)).Take(3))
        {
            minstrel.Songs.Add(world.Songs.Count);
            world.Songs.Add(new SungSong { Key = verse.Title, Kind = verse.Kind, Year = 1, Skill = skill.Id, Title = verse.Title, Lines = verse.Lines });
        }

        if (!world.Workplaces.Exists(p => p.Kind == JobKind.Merchant))
        {
            world.Workplaces.Add(new Workplace
            {
                Store = new Stockpile(world.GoodsCatalog.Count), Id = 990_003, Kind = JobKind.Merchant, Name = "Posed post", Position = world.Villagers[0].Position, Capacity = 1,
            });
        }
    }
}
