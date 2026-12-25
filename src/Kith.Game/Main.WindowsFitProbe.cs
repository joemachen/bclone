using Godot;
using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

/// <summary>The probe's <c>windows fit:</c> line (D1262).</summary>
public partial class Main
{
    /// <summary>What a window is posed to hold for its tallest — taller than any screen the game is played on.</summary>
    private const float TallestPosed = 5000f;

    /// <summary>
    /// <c>windows fit:</c> (D1262, Joe: <i>"all windows should never be taller than the game's window"</i>) — every window the
    /// game builds and a card of every kind the village has, each as it is and posed to hold more than any screen, on the
    /// probe's own window at the dial's setting and on the project's 1280 × 800 at the dial's 100 % and its largest: drawn no
    /// taller than the game's window above the tool bar less its two edges (A633), and when it holds more, the bar there to reach its last row.
    /// </summary>
    /// <remarks>
    /// ⛔ <b>Measured, not summed</b>: what the panel wants once fitted, at the scale it is drawn at, against the screen. The
    /// windows built only when first opened are built here (hidden) so they are asked too; a card of each kind is built fresh,
    /// asked, and closed. ⭐ And the card's place: one posed past the screen is put back on it, its foot above the bottom.
    /// Stores and Lore fit themselves and have their own lines (<c>stores:</c>, <c>tech tree:</c>). <b>Where</b> each window stands is
    /// <c>windows stand:</c>'s (A633).
    /// </remarks>
    private string EveryWindowFitsTheGame()
    {
        SimWorld world = _loop.World;
        var faults = new List<string>();

        // The windows built when first opened — and ⛔ every window is fitted: a window left out would pass the rest unasked.
        var ownWindows = new List<(string Name, Control Panel)>
        {
            ("the carter", EnsureTheCartersWindow().Panel),
            ("the minstrel's songs", EnsureTheMinstrelsWindow().Panel),
            ("the chronicle", EnsureTheChronicle().Panel),
            ("a person's page", EnsureThePersonPage().Panel),
            ("the trading post", EnsureThePostsWindow().Panel),
            ("the records", EnsureTheRecordsWindow().Panel),
            ("the region", EnsureTheRegionWindow().Panel),
            ("the moment", _momentPanel!),
            ("the passing moment", _passingPanel!),
        };
        foreach (ShellWindow window in _windows)
        {
            if (window.Panel != _stockLimitsPanel && window.Panel != _treePanel)
            {
                ownWindows.Add((window.Name, window.Panel));
            }
        }

        foreach ((string name, Control panel) in ownWindows)
        {
            if (!_fits.Exists(f => f.Panel == panel))
            {
                faults.Add($"{name} is not fitted");
            }
        }

        var missing = new List<string>();
        List<(string Name, CardSubject Subject)> subjects = ACardOfEachKind(world, missing);
        var opened = new List<Card>();
        foreach ((_, CardSubject subject) in subjects)
        {
            Card card = BuildCard(subject);
            _cards.Add(card);
            PlaceNewCard(card);
            opened.Add(card);
        }

        RefreshCards(world);

        float dial = _uiScale;
        var smallest = new Vector2(
            (int)ProjectSettings.GetSetting("display/window/size/viewport_width"),
            (int)ProjectSettings.GetSetting("display/window/size/viewport_height"));
        var screens = new List<(string Name, Vector2 On, float Scale)>
        {
            ("this window", Size, dial),
            ($"{smallest.X:F0}×{smallest.Y:F0} at {PlayerSettings.DefaultUiScalePercent}%", smallest, DrawnScale(PlayerSettings.DefaultUiScalePercent)),
            ($"{smallest.X:F0}×{smallest.Y:F0} at {PlayerSettings.LargestUiScalePercent}%", smallest, DrawnScale(PlayerSettings.LargestUiScalePercent)),
        };

        int asked = 0;
        float tallestDrawn = 0f;
        foreach (WindowFit fit in _fits.ToList())
        {
            string name = opened.Find(c => c.Panel == fit.Panel) is Card c
                ? subjects[opened.IndexOf(c)].Name
                : fit.Name;
            asked++;
            Vector2 held = fit.Below.CustomMinimumSize;
            foreach (bool posed in new[] { false, true })
            {
                fit.Below.CustomMinimumSize = posed ? new Vector2(held.X, TallestPosed) : held;
                foreach ((string on, Vector2 screen, float scale) in screens)
                {
                    FitTheWindow(fit, screen, scale);
                    float drawnAt = fit.Dialed ? scale : 1f;
                    float drawn = fit.Panel.GetCombinedMinimumSize().Y * drawnAt;
                    // The room is above the tool bar (a card's since D1288, every window's since A633) — worked out here, not by the
                    // game's own `RoomAboveTheBar`, so a window fitted to the whole screen again is caught.
                    float bar = _toolBarPanel is not null ? _toolBarPanel.Size.Y * scale : 0f;
                    float room = screen.Y - bar - (2f * Edge);
                    tallestDrawn = Mathf.Max(tallestDrawn, drawn / room);
                    if (drawn > room + 1f)
                    {
                        faults.Add($"{name}{(posed ? " posed tallest" : string.Empty)} is {drawn:F0} tall on {on}, in {room:F0}");
                    }

                    if (posed && fit.Scroll.VerticalScrollMode != ScrollContainer.ScrollMode.ShowAlways)
                    {
                        faults.Add($"{name} posed tallest on {on} has no bar to reach its last row");
                    }
                }
            }

            fit.Below.CustomMinimumSize = held;
            FitTheWindow(fit, null, null);
        }

        // ⭐ A card posed past the screen keeps its foot on it, at the game's own size: the granary Joe saw.
        foreach (Card card in opened)
        {
            if (_fits.Find(f => f.Panel == card.Panel) is not WindowFit fit)
            {
                faults.Add($"{subjects[opened.IndexOf(card)].Name} has no fit");
                continue;
            }

            card.Panel.Position = new Vector2(card.Panel.Position.X, Size.Y * 0.6f);
            fit.Below.CustomMinimumSize = new Vector2(0f, TallestPosed);
            FitTheWindow(fit, null, null);
            FitTheCardsHeight(card);
            float foot = card.Panel.Position.Y + (card.Panel.Size.Y * _uiScale);
            float barTop = Size.Y - (_toolBarPanel is null ? 0f : _toolBarPanel.Size.Y * _uiScale); // D1288: above the tool bar
            if (foot > barTop - Edge + 1f || card.Panel.Position.Y < Edge - 1f)
            {
                faults.Add($"{subjects[opened.IndexOf(card)].Name} posed tallest runs {card.Panel.Position.Y:F0} to {foot:F0} on a window {Size.Y:F0} high");
            }

            fit.Below.CustomMinimumSize = Vector2.Zero;

            // ⭐ And dragged down, it stays over the bar where it was let go, whole on the screen (D1312) — through the drag's own
            // step, and after the refresh that used to lift it back every frame.
            FitTheWindow(fit, null, null);
            FitTheCardsHeight(card);
            DragPanel(card.Panel, new Vector2(0f, Size.Y));
            RefreshCards(world);
            foot = card.Panel.Position.Y + (card.Panel.Size.Y * _uiScale);
            if (Mathf.Abs(foot - Size.Y) > 1f)
            {
                faults.Add($"{subjects[opened.IndexOf(card)].Name} dragged to the foot of a window {Size.Y:F0} high rests with its foot at {foot:F0}");
            }
        }

        foreach (Card card in opened)
        {
            CloseCard(card);
        }

        _uiScale = dial;
        FitEveryWindow();

        string kinds = $"{subjects.Count} cards ({string.Join(", ", subjects.Select(s => s.Name))})"
            + (missing.Count > 0 ? $"; no {string.Join(", ", missing)} in this village" : string.Empty);
        return faults.Count == 0
            ? $"[widths] windows fit: ✅ {asked} windows and cards, each as it is and posed {TallestPosed:F0} tall, no taller than the room above the tool bar "
                + $"on this window, and on 1280×800 at 100% and 150% (the tallest {tallestDrawn:P0} of its room); a card posed tallest keeps its foot on the screen, and dragged low stays over the tool bar; {kinds}"
            : $"[widths] windows fit: ⛔ {faults.Count} — {string.Join("; ", faults.Take(8))}{(faults.Count > 8 ? " …" : string.Empty)}";
    }

    /// <summary>A card of every kind the village has: each store's kind, each trade's workplace, a home, a person, and the one-offs — those it lacks named in <paramref name="missing"/>.</summary>
    private static List<(string Name, CardSubject Subject)> ACardOfEachKind(SimWorld world, List<string> missing)
    {
        var subjects = new List<(string Name, CardSubject Subject)>();
        foreach (StoreBuilding store in world.StoreBuildings.GroupBy(s => s.Kind).Select(g => g.First()))
        {
            subjects.Add(($"{store.Kind} card", new CardSubject(CardKind.Store, store.Id)));
        }

        foreach (Workplace place in world.Workplaces.Where(w => !w.IsSite).GroupBy(w => w.Kind).Select(g => g.First()))
        {
            subjects.Add(($"{place.Kind} card", new CardSubject(CardKind.Workplace, place.Id)));
        }

        if (world.Households.Count > 0)
        {
            subjects.Add(("home card", new CardSubject(CardKind.Household, world.Households[0].Id)));
        }

        if (world.Villagers.Exists(v => v.Alive))
        {
            subjects.Add(("person card", new CardSubject(CardKind.Villager, world.Villagers.First(v => v.Alive).Id)));
        }

        AddIf(world.Libraries.Count > 0, "library", CardKind.Library);
        AddIf(world.TownHall is not null, "town hall", CardKind.TownHall);
        AddIf(world.Wells.Count > 0, "well", CardKind.Well);
        AddIf(world.Bridges.Count > 0, "bridge", CardKind.Bridge);
        AddIf(world.Monuments.Count > 0, "monument", CardKind.Monument);
        AddIf(world.Pens.Count > 0, "pen", CardKind.Pen);
        return subjects;

        void AddIf(bool there, string name, CardKind kind)
        {
            if (there)
            {
                subjects.Add(($"{name} card", new CardSubject(kind, 0)));
            }
            else
            {
                missing.Add(name);
            }
        }
    }
}
