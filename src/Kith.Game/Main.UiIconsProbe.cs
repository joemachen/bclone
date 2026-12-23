using Kith.Sim.Core;
using Kith.Sim.World;
using Godot;

namespace Kith.Game;

/// <remarks>The probe's <c>ui icons:</c> line (<c>ui-art.md §9.3</c> step 2, A111).</remarks>
public partial class Main
{
    /// <summary>
    /// ⭐ THE PAINTED ICONS ARE WHERE THE GLYPHS WERE (<c>ui-assets.md §4</c>): every building on the bar, every tool,
    /// every good and every trade finds its file by its own name, and a name with none keeps its glyph. Each file loads at
    /// its master size with mipmaps; the bar's icons sit at 20 logical, over the label and clear of it; an owed building
    /// shows its owed file and goes back; a worker's card and the roster show their trade; the Professions table and the
    /// moments wear the painted marks.
    /// </summary>
    /// <summary>
    /// ⏳ <b>Asked of the art lane and not painted yet</b> (`cemetery.md §11`, HANDOFF's 🅿️ ART list): each keeps its glyph, and
    /// the probe names it on its ✅ line rather than failing for it. ⛔ <b>A name here that has its file fails</b> — take it off the
    /// list the day the picture lands, so the list can only ever say what is still owed.
    /// </summary>
    private static readonly string[] ArtAwaited =
    {
        // ✅ W4's cemetery (D908) came off here at A354: the three cemeteries painted as their cards, their owed versions with them,
        // and the groundskeeper's spade in yew.

        // ✅ W6 piece 3's infirmary (D984) came off here at D994: painted (A364), its owed version with it.

        // ✅ W5's great library (D927) came off here at A306: painted, its owed version with it.

        // ✅ W6's two warnings' faces (D942) came off here at D943: painted (A317).

        // ✅ W8's dry year (D1011) came off here at A373: its moment's face painted, and the strip's chip with it.

        // ✅ W8's blight (D1017) came off here at A380: its moment's face painted, and the strip's chip with it.

        // ✅ W8's fire (D1021) came off here at A385: its moment's face painted (`fire-art.md` call 5).

        // ✅ W10's wool and wool coat (D1043) came off here at A400: painted as Joe picked them (A398) — the fleece, and coat B.

        // ✅ W12's two gifts (D1115, `gifts.md §8`) came off here at A439: the fountain's and the Shining Rock's icons painted, their owed
        // versions with them, and their build cards.

        // ✅ 7B's chapel, church and priest (D1231, `faith-chapel.md §8`) came off here at A493: the two buildings' icons painted
        // with their owed versions, the priest's trade (a hand bell), and the two build cards.

        // ✅ 7C's orchard, apiary and beekeeper (D1236, `orchards-bees.md §8`) came off here at A497: the two buildings' icons painted
        // with their owed versions, the beekeeper's trade (the veiled hat), the seven goods, and the two build cards.

        // ✅ 7D's rye and the kitchen garden's five vegetables (D1241–D1243, `fields-garden.md §8`) came off here at A500: the six goods
        // painted (`garden-art.md §3`) — rye's slender sheaf, the cabbage, the onions, the carrots, the turnip and the bean pods.

        // ✅ 7E's wild split (D1245, `wild-split.md §8`) came off here at A503: the six kinds' icons painted (`wild-art.md §2.1`) — the
        // hazelnuts, the dug roots, the leg of venison, the boar's head, the rabbit hung by its legs, the mallard. The animals by kind and
        // the trapper are checked on `wild game:`.

        // ✅ 7F's farmyard (D1249, `farmyard.md §8`) came off here at A506: the three goods' icons painted (`farmyard-art.md §5`) — the ham
        // with its rind, the dressed bird, the eggs in straw — and the Beasts tab's pig, hen and goat. The beasts on the pasture, the sty and
        // the coop, the herdsman's two works, carried and piled are checked on `farmyard:`.

        // ✅ 7G's kitchen (D1253, `kitchen.md §8`) came off here at A509: the creamery and the smokehouse with their owed versions, the
        // dairy hand's plunger churn and the smoker's kippers over smoke, and the four goods (`kitchen-art.md §4`) — the pail of milk, the
        // cut cheese, the flitch on its hook, the kippers on a string. The buildings, the milking, carried and piled are checked on `kitchen:`.

        // ✅ 7H's materials (D1255, `materials.md §8`) came off here at A512: the sawpit, the mason's yard, the clay pit and the kiln with
        // their owed versions, the four trades (the pit saw, the mallet and chisel, the clay spade, the brick mould), and the six goods
        // (`materials-art.md §5`) — the boards, the dressed block, the wet lump, the brick stack, the tiles in courses, the fan of slates.
        // The yards, the two-good yards, the re-roofs, carried and piled are checked on `materials:`.

        // ✅ The holding pen (D1344, `holding-pen.md`) came off here at A568, the art merge: its icon and its owed version painted
        // (A564, `larkspur-art.md §5`) with the pen's hurdles and its build card. It had gone into `main` without them, and was put here at
        // D1347 so `ui icons:` stayed green until the painting came.
    };

    private string TheIconsArePainted()
    {
        SimWorld world = _loop.World;
        var faults = new List<string>();
        var missing = new List<string>();
        int found = 0;

        void Check(string set, string name, int side)
        {
            if (UiIcons.Find(set, name) is not { } texture)
            {
                missing.Add($"{set}/{UiIcons.Slug(name)}");
                return;
            }

            found++;
            if (texture.GetWidth() != side || texture.GetHeight() != side)
            {
                faults.Add($"{set}/{UiIcons.Slug(name)} is {texture.GetWidth()}x{texture.GetHeight()}, not {side}");
            }
            else if (texture.GetImage() is not { } image || !image.HasMipmaps())
            {
                faults.Add($"{set}/{UiIcons.Slug(name)} has no mipmaps");
            }
        }

        // ---- every row finds its file by its name ----
        BuildingsCatalog buildings = world.BuildingsCatalog;
        for (int id = 0; id < buildings.Count; id++)
        {
            if (buildings.Has(id) && buildings[(BuildingKind)id]?.EnclosesPasture != true)
            {
                Check("buildings", buildings.NameOf((BuildingKind)id), 80);
                if (UiIcons.Find("buildings", buildings.NameOf((BuildingKind)id), "owed") is null)
                {
                    missing.Add($"buildings/{UiIcons.Slug(buildings.NameOf((BuildingKind)id))}-owed");
                }
            }
        }

        for (int g = 0; g < world.GoodsCatalog.Count; g++)
        {
            Check("goods", world.GoodsCatalog.NameOf((Goods)g), 80);
        }

        foreach (JobKind kind in JobLimits.Kinds)
        {
            Check("trades", world.JobsCatalog.NameOf(kind), 80);
        }

        foreach (ToolMark mark in System.Enum.GetValues<ToolMark>())
        {
            Check("tools", mark.ToString(), 80);
        }

        // ⭐ The beasts' pictures (A418, `trade-window-art.md` T5; Joe: "include beast pictures"): every kind of animal by its
        // name, for the trading post's Beasts tab.
        foreach (AnimalRow animal in world.Config.Animals)
        {
            Check("beasts", animal.Name, 80);
        }

        Check("moments", nameof(MomentMark.Nomads), 104);
        Check("moments", nameof(MomentMark.Bridge), 104);
        Check("moments", nameof(MomentMark.PlainDiet), 104);
        Check("moments", nameof(MomentMark.RunDown), 104);
        Check("moments", nameof(MomentMark.DryYear), 104);
        Check("alerts", "dry-year", 80);
        Check("moments", nameof(MomentMark.Blight), 104);
        Check("alerts", "blight", 80);
        Check("moments", nameof(MomentMark.Fire), 104);
        Check("moments", nameof(MomentMark.Carter), 208);
        Check("moments", nameof(MomentMark.Minstrel), 208);
        Check("moments", "song", 104); // the minstrel's note (A537)
        foreach (string face in new[] { "plain-diet", "run-down", "sick" })
        {
            Check("health", face, 128);
        }

        // ---- the strip's season shows a painted icon in every season (D1374: autumn's vanished, `fall` against `autumn.png`) ----
        Season? wasShown = _seasonShown;
        foreach (Season season in System.Enum.GetValues<Season>())
        {
            _seasonShown = null;
            ShowTheSeason(season);
            if (_seasonIcon.Texture is null || !_seasonIcon.Visible)
            {
                faults.Add($"the strip shows no season icon in {season} (time/{UiIcons.Slug(SeasonIconName(season))}.png)");
            }
        }

        _seasonShown = null;
        ShowTheSeason(wasShown ?? world.Clock.Season);

        // ---- a name with no file keeps its glyph ----
        if (UiIcons.Or("buildings", "a modder's brewery", () => new BuildingGlyph(BuildingKind.Granary, false)) is not BuildingGlyph fallback)
        {
            faults.Add("a building with no file did not keep its glyph");
        }
        else
        {
            fallback.Free();
        }

        if (UiIcons.Slug("woodcutter's hut") != "woodcutters-hut" || UiIcons.Slug("HarvestTrees") != "harvest-trees"
            || UiIcons.Slug("stone tools") != "stone-tools")
        {
            faults.Add($"names slug wrongly: {UiIcons.Slug("woodcutter's hut")}, {UiIcons.Slug("HarvestTrees")}, {UiIcons.Slug("stone tools")}");
        }

        // ---- the bar: a painted icon on every building and tool, the button's own, at 20, above its label ----
        int painted = 0;
        float tallest = 0f;
        foreach ((_, _, Button button, BuildingKind? kind, ToolMark? mark) in _strip)
        {
            if (kind is null && mark is null)
            {
                continue;
            }

            UiIcon? icon = null;
            foreach (Node child in button.GetChildren())
            {
                icon ??= child as UiIcon;
            }

            if (icon is null)
            {
                continue;
            }

            painted++;
            if (!ReferenceEquals(button.Icon, icon.Texture) || button.VerticalIconAlignment != VerticalAlignment.Top
                || button.GetThemeConstant("icon_max_width") != (int)UiIcons.Side)
            {
                faults.Add($"{button.Text}'s icon is not its own, above its label, at 20");
            }

            tallest = Mathf.Max(tallest, button.GetCombinedMinimumSize().Y);
        }

        if (painted == 0)
        {
            faults.Add("no button on the bar wears a painted icon");
        }

        // ---- owed, and back ----
        if (_libraryButton is { } library)
        {
            UiIcon? icon = null;
            foreach (Node child in library.GetChildren())
            {
                icon ??= child as UiIcon;
            }

            // ⭐ A build card shows owed as its medallion (D971) — its face, not an icon file.
            BuildCardFace? face = (library as BuildCardButton)?.Face;
            bool was = world.AFreeLibraryIsOwed;
            UiIcons.MarkOwed(library, true);
            bool showedOwed = icon?.Owed == true || face?.Owed == true;
            UiIcons.MarkOwed(library, false);
            bool wentBack = icon is not null ? !icon.Owed : face?.Owed == false;
            UiIcons.MarkOwed(library, was);
            if (!showedOwed || !wentBack)
            {
                faults.Add($"the library's icon {(showedOwed ? "did not go back from owed" : "did not show owed")}");
            }
        }

        // ---- a worker's card and the roster show their trade; the Professions table wears the painted marks ----
        // Posed: the first adult given the first workplace, put back after — this early, nobody may hold a job yet.
        Villager? worker = world.Villagers.Find(v => v.Alive && v.CanWork);
        Workplace? place = world.Workplaces.Count > 0 ? world.Workplaces[0] : null;
        if (worker is null || place is null)
        {
            faults.Add("no adult and workplace to pose a worker with");
        }
        else
        {
            int heldBefore = worker.WorkplaceId;
            worker.WorkplaceId = place.Id;
            try
            {
                TheWorkerIsShown(worker, faults);
            }
            finally
            {
                worker.WorkplaceId = heldBefore;
                RebuildTheRoster(world);
            }
        }

        int tradeIcons = 0;
        foreach ((_, Control[] cells) in _professionRows)
        {
            tradeIcons += cells[0] is UiIcon ? 1 : 0;
        }

        // The awaited art: a file for one is a list gone stale; the rest are named on the verdict, and their rows keep a glyph.
        List<string> awaited = missing.Where(m => ArtAwaited.Any(a => m == a || m == a + "-owed")).ToList();
        missing.RemoveAll(awaited.Contains);
        foreach (string owed in ArtAwaited)
        {
            if (!awaited.Contains(owed))
            {
                faults.Add($"{owed} has its picture now — take it off ArtAwaited");
            }
        }

        int awaitedTrades = awaited.Count(a => a.StartsWith("trades/", StringComparison.Ordinal));
        if (tradeIcons != _professionRows.Count - awaitedTrades)
        {
            faults.Add($"{_professionRows.Count - tradeIcons} of the Professions table's {_professionRows.Count} rows keep a glyph");
        }

        if (missing.Count > 0)
        {
            faults.Add($"no file for {string.Join(", ", missing)}");
        }

        return faults.Count == 0
            ? $"[widths] ui icons: ✅ {found} painted icons found by name, each at its master size with mipmaps; {painted} bar buttons "
              + $"wear one at 20 above the label, the tallest wanting {tallest:F0}px; the library shows owed and goes back; a "
              + $"worker's card and the roster show the trade; {tradeIcons} Professions rows painted; a name with no file keeps its glyph"
              + (awaited.Count == 0 ? string.Empty : $"; ⏳ awaiting the art lane: {string.Join(", ", awaited)}")
            : $"[widths] ui icons: ⛔ {string.Join("; ", faults)}";
    }

    /// <summary>A worker's card and the roster show their trade's icon.</summary>
    private void TheWorkerIsShown(Villager worker, List<string> faults)
    {
        OpenCard(new CardSubject(CardKind.Villager, worker.Id));
        Card card = _selectedCard!;
        if (!card.Person.JobIcon.Visible || card.Person.JobIcon.Texture is null)
        {
            faults.Add("a worker's card shows no trade icon");
        }

        CloseCard(card);

        RebuildTheRoster(_loop.World);
        bool rosterShows = false;
        foreach ((int id, TreeItem item) in _rosterItems)
        {
            rosterShows |= id == worker.Id && item.GetIcon(2) is not null;
        }

        if (!rosterShows)
        {
            faults.Add("the roster shows no trade icon for a worker");
        }
    }
}
