using Godot;
using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

/// <remarks>
/// The probe's <c>badges:</c> line (A640, `specs/awaiting-paint.md §7`). The paintings, with one for every kind of reason and an
/// icon for every good; the badge's place; the switches, <i>"enough already"</i> off until ticked; a full store and a fallen-in
/// building posed, on the map's rule and on their cards. ⚠️ No probe draws a frame: that they are seen is the photographs' proof.
/// </remarks>
public partial class Main
{
    private string TheBadgesHold()
    {
        var faults = new List<string>();
        SimWorld world = _loop.World;

        // ---- the paintings ----
        IdleKind[] kinds = Enum.GetValues<IdleKind>();
        string[] pictures = kinds.Select(BuildingBadge.PictureOf).Append(BuildingBadge.FullPicture).Append(BuildingBadge.RedMark)
            .Append(BuildingBadge.OnTheTick("idle_markers")!).Distinct().ToArray();
        foreach (string name in pictures)
        {
            if (UiIcons.Find(BuildingBadge.Set, name) is not Texture2D sheet)
            {
                faults.Add($"badges/{name}.png will not load");
            }
            else if (sheet.GetWidth() != (int)BuildingBadge.Cell || sheet.GetHeight() != (int)BuildingBadge.Cell || !sheet.GetImage().HasMipmaps())
            {
                faults.Add($"badges/{name}.png is {sheet.GetWidth()}×{sheet.GetHeight()}, mipmaps {sheet.GetImage().HasMipmaps()}");
            }
        }

        // The point's tip as painted, not as written down: the lowest solid pixel of the paper.
        if (UiIcons.Find(BuildingBadge.Set, BuildingBadge.MissingPicture)?.GetImage() is { } blank)
        {
            if (blank.IsCompressed())
            {
                blank.Decompress();
            }

            int low = blank.GetHeight() - 1, at = -1;
            for (; low >= 0 && at < 0; low--)
            {
                at = Enumerable.Range(0, blank.GetWidth()).FirstOrDefault(x => blank.GetPixel(x, low).A > 0.5f, -1);
            }

            low++; // the loop steps once past it
            if (Mathf.Abs(low - BuildingBadge.TipY) > 4f || Mathf.Abs(at - BuildingBadge.TipX) > 8f)
            {
                faults.Add($"the paper's point is painted at {at}, {low}, and drawn as if at {BuildingBadge.TipX}, {BuildingBadge.TipY}");
            }
        }

        int goods = 0;
        for (int i = 0; i < world.GoodsCatalog.Count; i++)
        {
            string name = world.GoodsCatalog.NameOf((Goods)i);
            goods++;
            if (UiIcons.Find("goods", name) is null)
            {
                faults.Add($"{name} has no icon for a badge to show");
            }
        }

        foreach (IdleKind kind in new[] { IdleKind.GoodMissing, IdleKind.KeptForTheVillage })
        {
            BuildingBadge firewood = BuildingBadge.Of(world, new IdleReason(kind, "posed", Goods.Firewood));
            if (firewood.Picture != BuildingBadge.MissingPicture || firewood.Good != world.GoodsCatalog.NameOf(Goods.Firewood))
            {
                faults.Add($"{kind} of firewood wears {firewood.Picture} with {firewood.Good ?? "no good"}");
            }
        }

        // ---- its place ----
        var tip = new Vector2(400f, 300f);
        Rect2 one = VillageMap.BadgeRect(tip, 0, 1), left = VillageMap.BadgeRect(tip, 0, 2), right = VillageMap.BadgeRect(tip, 1, 2);
        Vector2 point = one.Position + (new Vector2(BuildingBadge.TipX, BuildingBadge.TipY) * (one.Size.X / BuildingBadge.Cell));
        if (!point.IsEqualApprox(tip) || one.Size.X != VillageMap.BadgePixels)
        {
            faults.Add($"a badge {one.Size.X} wide points at {point}, not {tip}");
        }

        if (left.Position.X >= right.Position.X || Mathf.Abs(left.GetCenter().X + right.GetCenter().X - (2f * one.GetCenter().X)) > 0.01f)
        {
            faults.Add("two badges do not stand either side of the middle, the first on the left");
        }

        if (VillageMap.BadgeRise(2f, 1f, 0) is not (> 0.2f and < 0.4f) || VillageMap.BadgeRise(2f, 1f, 8192) is not (> 0f and < 0.15f))
        {
            faults.Add($"over a 2 × 1 roof the point stands {VillageMap.BadgeRise(2f, 1f, 0):F2} of a tile up, turned an eighth {VillageMap.BadgeRise(2f, 1f, 8192):F2}");
        }

        string wrapped = VillageMap.InShortLines("The smokehouse has nothing to smoke: no store near it has the 20 fish and 3 firewood a smoking takes.");
        if (wrapped.Split('\n').Any(l => l.Length > 56) || !wrapped.Contains('\n'))
        {
            faults.Add($"a long reason is broken as \"{wrapped.Replace("\n", " / ")}\"");
        }

        // ---- the switches ----
        CheckBox? Box(string key) => _viewToggles.Find(t => t.Key == key).Box;
        if (Box("full_markers") is not { } full || Box("idle_markers") is not { } idle || Box(EnoughMarkersToggle) is not { } enough)
        {
            return "[widths] badges: ⛔ Settings is missing one of the three ticks";
        }

        if (TickRow(EnoughMarkersToggle).Default || enough.ButtonPressed || _map.EnoughMarkersShown || !_map.BadgeTicked(IdleKind.NoGround))
        {
            faults.Add($"at a founding: enough already {(enough.ButtonPressed ? "ticked" : "clear")}, on the map {_map.EnoughMarkersShown}; the others {_map.BadgeTicked(IdleKind.NoGround)} (want it off, them on)");
        }

        foreach (CheckBox box in new[] { full, idle, enough })
        {
            if (box.Icon is null)
            {
                faults.Add($"\"{box.Text}\" wears no badge");
            }
        }

        string Shown() => string.Concat(kinds.Select(k => _map.BadgeTicked(k) ? '1' : '0'));
        string allButEnough = string.Concat(kinds.Select(k => k == IdleKind.EnoughAlready ? '0' : '1')), all = new('1', kinds.Length), none = new('0', kinds.Length);
        bool wasFull = full.ButtonPressed, wasIdle = idle.ButtonPressed, wasEnough = enough.ButtonPressed;
        PlayerSettings now = CaptureSettings();
        StoreBuilding store = world.StoreBuildings[0];
        int filled = 0;
        Workplace? place = null;
        try
        {
            idle.ButtonPressed = true;
            enough.ButtonPressed = false;
            string clear = Shown();
            enough.ButtonPressed = true;
            string ticked = Shown();
            idle.ButtonPressed = false;
            string off = Shown();
            if (clear != allButEnough || ticked != all || off != none)
            {
                faults.Add($"the kinds shown: {clear} with it clear, {ticked} ticked, {off} with stopped buildings' off (want {allButEnough}, {all}, {none})");
            }

            idle.ButtonPressed = true;
            enough.ButtonPressed = false;

            // ---- a full store, on the map and its card ----
            filled = store.Store.Receive(Goods.Firewood, store.Store.FreeSpace);
            Card Opened(CardKind kind, int id)
            {
                OpenCard(new CardSubject(kind, id));
                RefreshCards(world);
                return _selectedCard!;
            }

            if (!store.Store.IsFull || _map.FullBadgeOf(store)?.Badge != BuildingBadge.Full)
            {
                faults.Add("a full store has no badge");
            }

            Card card = Opened(CardKind.Store, store.Id);
            if (card.Portrait.Badge != BuildingBadge.Full || !card.Caption.Text.EndsWith("badge when full: on", StringComparison.Ordinal))
            {
                faults.Add($"a full store's card wears {card.Portrait.Badge?.Picture ?? "nothing"}, its caption \"{card.Caption.Text}\"");
            }

            _map.ToggleFullMarker(store.Id);
            RefreshCards(world);
            if (_map.FullBadgeOf(store) is not null || card.Portrait.Badge is not null)
            {
                faults.Add("with its own marker off a full store keeps its badge");
            }

            _map.ToggleFullMarker(store.Id);
            full.ButtonPressed = false;
            if (_map.FullBadgeOf(store) is not null)
            {
                faults.Add("with the stores' tick clear a full store keeps its badge");
            }

            full.ButtonPressed = true;
            store.Store.TryTake(Goods.Firewood, filled);
            filled = 0;
            if (_map.FullBadgeOf(store) is not null)
            {
                faults.Add("a store with room wears a badge");
            }

            CloseCard(card);

            // ---- a stopped building ----
            // ⚠️ Posed, never marked: a marked site takes a building's number, and `building stages:` turns on who gets which.
            Workplace Posed(ConstructionSite? of) => new()
            {
                Store = new Stockpile(world.GoodsCatalog.Count), Id = 990_640, Kind = JobKind.Woodcutter, Name = "Posed hut", Position = store.Position, Capacity = 1, Closed = true, Construction = of,
            };
            if (_map.IdleBadgeOf(world, Posed(new ConstructionSite(world.BuildingsCatalog.RecipeOf(BuildingKind.WoodcutterHut)) { Kind = BuildingKind.WoodcutterHut, Name = "Posed site" })) is not null)
            {
                faults.Add("a building site wears a badge");
            }

            place = Posed(null);
            world.Workplaces.Add(place);
            if (_map.IdleBadgeOf(world, place) is not { } fallen || fallen.Badge.Picture != "fallen-in" || fallen.Says != world.IdleNote(place))
            {
                faults.Add("a building that has fallen in does not wear its badge, or says something other than its card");
            }

            card = Opened(CardKind.Workplace, place.Id);
            if (card.Portrait.Badge?.Picture != "fallen-in" || card.Controls?.IdleLabel?.Text != "Stopped. The map shows its badge while its marker is on.")
            {
                faults.Add($"a stopped building's card wears {card.Portrait.Badge?.Picture ?? "nothing"} and says \"{card.Controls?.IdleLabel?.Text}\"");
            }

            idle.ButtonPressed = false;
            RefreshCards(world);
            if (card.Portrait.Badge is not null || card.Controls?.IdleLabel?.Text != "Stopped. Its badge is turned off in Settings.")
            {
                faults.Add($"with the tick clear its card wears {card.Portrait.Badge?.Picture ?? "nothing"} and says \"{card.Controls?.IdleLabel?.Text}\"");
            }

            idle.ButtonPressed = true;
            _map.ToggleIdleMarker(place.Id);
            if (_map.IdleBadgeOf(world, place) is not null)
            {
                faults.Add("with its own marker off a stopped building keeps its badge");
            }

            _map.ToggleIdleMarker(place.Id);
            CloseCard(card);

            // ---- a settings file from before the tick ----
            var before = new Dictionary<string, bool>(now.Toggles, StringComparer.Ordinal);
            before.Remove(EnoughMarkersToggle);
            ApplySettings(now with { Toggles = before });
            if (_map.EnoughMarkersShown || TickValue(EnoughMarkersToggle))
            {
                faults.Add("a settings file without the tick shows enough already");
            }
        }
        finally
        {
            store.Store.TryTake(Goods.Firewood, filled);
            if (place is not null)
            {
                world.Workplaces.Remove(place);
            }

            full.ButtonPressed = wasFull;
            idle.ButtonPressed = wasIdle;
            enough.ButtonPressed = wasEnough;
            ApplySettings(now);
        }

        return faults.Count == 0
            ? $"[widths] badges: ✅ {pictures.Length} paintings, 256 square, mipmapped, one for each of the {kinds.Length} kinds of reason, and an icon for each of the {goods} goods; "
                + $"{VillageMap.BadgePixels:F0} px with its point on the roof's edge, two side by side; a full store and a fallen-in building wear theirs on the map and the card, "
                + "a site and a store with room none, each marker and each tick turning them off; enough already off until ticked, and off with a settings file from before it"
            : $"[widths] badges: ⛔ {string.Join("; ", faults)}";
    }
}
