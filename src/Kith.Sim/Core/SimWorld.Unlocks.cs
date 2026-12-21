using Kith.Sim.Logging;
using Kith.Sim.World;

namespace Kith.Sim.Core;

public sealed partial class SimWorld
{
    /// <summary>The name of the building a trade works at — "quarry", "iron mine".</summary>
    private string BuildingNameFor(JobKind kind) =>
        JobsCatalog.WorksAt(kind) is BuildingKind building
            ? BuildingsCatalog.NameOf(building)
            : JobsCatalog.NameOf(kind);

    /// <summary>A trade's building with its article — "a quarry", "an iron mine".</summary>
    private string ABuildingFor(JobKind kind)
    {
        string name = BuildingNameFor(kind);
        return ("aeiou".Contains(name[0], StringComparison.Ordinal) ? "an " : "a ") + name;
    }

    /// <summary>Why the player may not mark this building yet — or null when they may (`quarry.md §3.3`).</summary>
    /// <remarks>
    /// <b>One rule in the sim, read by the view's build bar and by <see cref="Mark(BuildingKind, Point, Angle)"/></b>,
    /// so the button and the placement cannot disagree. The quarry waits on stone dug by hand
    /// (D434). ⚠️ The library is still gated in the view (`Main.EarnedYet`) — moving it here is its own change. The town
    /// hall came here with W13 (`town-hall.md §12.7`), so <c>Mark</c> refuses it while a founder lives, as the bar does.
    /// <para>
    /// ⭐ 7H (`materials.md §0` call 6): <b>and on what it is built of</b> — a building priced in a good nobody here makes waits. ⛔ Never
    /// a house: a home is raised by the village (the housing brush, a rebuild), never marked, and is priced for what the village makes
    /// (<see cref="PricedForTheVillage"/>) — gated here, the manor's <i>Build homes as</i> would wait on the kiln for a price it never pays.
    /// </para>
    /// </remarks>
    public string? WhyNotYet(BuildingKind kind) =>
        WhyNotYetLearned(kind) ?? (BuildingKinds.IsDwelling(kind) ? null : WhyTheMaterialsAreNotMade(kind));

    /// <summary>
    /// Why the village has not learned this building yet — <see cref="WhyNotYet"/> before its materials are asked (7H: the
    /// building known, then what it is built of).
    /// </summary>
    private string? WhyNotYetLearned(BuildingKind kind) => kind switch
    {
        // ⭐ A RETIRED ROW IS NEVER PLACED (D1232, the medium cemetery) — first, so no unlock of its own can let it through.
        _ when BuildingsCatalog[kind]?.Retired == true =>
            $"No new {BuildingsCatalog.NameOf(kind)} is laid out any more — one already standing still serves.",

        BuildingKind.Quarry when StoneEverDug < Config.QuarryUnlockStone =>
            $"Nobody knows how to cut a quarry yet — the village has dug {StoneEverDug} of the "
            + $"{Config.QuarryUnlockStone} stone by hand it takes to learn.",

        // ⭐ THE SMITHY IS A GIFT AFTER 50 IRON DUG (Joe, D395; `tools-and-the-smith.md §9.1`).
        BuildingKind.Smithy when IronEverDug < Config.SmithyUnlockIron =>
            $"The smith's craft has not come to the village yet — it has dug {IronEverDug} of the "
            + $"{Config.SmithyUnlockIron} iron by hand it takes.",

        // ⭐ THE MINE WAITS ON THE SMITH'S FIRST IRON TOOL (Joe, D449; `iron-mine.md §3.4`).
        // ⭐ THE MILL AND THE BAKERY ARE LEARNED TOGETHER, ON REAPED WHEAT (Joe, D523: *"the mill and bakery
        // should unlock together. it doesnt make sense to mill something … and then unlock the bakery"*).
        // ⭐ THE BREWERY AND THE TAVERN ARE LEARNED WITH BARLEY, AT THE FORAGER'S FIND (W3, Joe's call 2A, D834) — the latch,
        // never the counter, as the workshop's: it is what is hashed.
        // ⭐ THE GREAT LIBRARY IS LEARNED WHEN THE VILLAGE KNOWS EVERY TECHNIQUE THERE IS (W5, D922) — the latch, never the count.
        BuildingKind.GreatLibrary when !GreatLibraryLearned =>
            $"The great library waits until the village knows every technique there is — it knows {TechniquesKnown()} of "
            + $"{TechniquesCatalog.Count}.",

        // ⭐ THE TIER-2 GIFTS (W12, `specs/gifts.md §5`) — the latch, never the boxes: a checklist, said on Lore and the card.
        BuildingKind.Fountain when !FountainLearned =>
            "The fountain waits until the village finds its middle — the hall, a market and a tavern close together, and a town "
            + $"of {Config.FountainTownPeople} with water at every door.",

        BuildingKind.ShiningRock when !ShiningRockFound =>
            $"The Shining Rock waits to be found — {Config.ShiningRockIron} iron out of the ground, the town hall standing, and a "
            + "master miner's eye.",

        // ⭐ THE ORCHARD IS A FORAGER'S FIND, A LATER ONE (7C, `orchards-bees.md §5.4`; Joe's call 2, D1236) — the latch.
        BuildingKind.Orchard when !OrchardLearned => WhyNoOrchardYet(),

        // ⭐ The apiary is learned with the orchard (7C, `orchards-bees.md §5.4`; Joe's call 2): hives among the blossom.
        BuildingKind.Apiary when !OrchardLearned => $"Hives come with the orchard. {WhyNoOrchardYet()}",

        // ⭐ THE KITCHEN'S TWO FINDS (7G, `kitchen.md §5.5`) — the latches, never the counts.
        BuildingKind.Creamery when !CreameryLearned => WhyNoCreameryYet(),
        BuildingKind.Smokehouse when !SmokehouseLearned => WhyNoSmokehouseYet(),

        // ⭐ THE MATERIALS' THREE FINDS (7H, `materials.md §5.2`) — the latches, never the counts. The clay pit comes with the kiln.
        BuildingKind.Sawpit when !SawpitLearned => WhyNoSawpitYet(),
        BuildingKind.MasonsYard when !MasonsYardLearned => WhyNoMasonsYardYet(),
        BuildingKind.Kiln or BuildingKind.ClayPit when !KilnLearned => WhyNoKilnYet(),

        BuildingKind.Brewery or BuildingKind.Tavern when !BarleyLearned =>
            "Nobody here brews yet — it comes with barley, once the foragers find it growing wild "
            + $"({ForagedEver} of the {Config.BarleyUnlockForage} gathered).",

        BuildingKind.Mill or BuildingKind.Bakery when WheatEverReaped < Config.MillUnlockWheat =>
            $"Nobody here mills or bakes yet — the village has reaped {WheatEverReaped} of the "
            + $"{Config.MillUnlockWheat} wheat it takes to learn.",

        // ⭐ THE TAILOR'S SHOP IS LEARNED AT FIFTY LEATHER HANDLED (Joe, D659; `clothing.md §3.6`), the smithy's shape.
        BuildingKind.TailorShop when LeatherEverHeld < Config.TailorUnlockLeather =>
            $"Nobody here sews yet — the village has handled {LeatherEverHeld} of the "
            + $"{Config.TailorUnlockLeather} leather it takes to learn.",

        // ⭐ THE WORKSHOP IS LEARNED BY FELLING WOOD (Joe, D675–D676; `workshop-and-the-carpenter.md §4.1a`). ⚠️ The gate
        // reads the FLAG, set where the counter crosses (`Felled`), never the counter — the flag is what is hashed; the
        // sentence reads the counter and the knob so the player can see how far.
        // ⭐ THE SCHOOL IS LEARNED ONCE A LIBRARY STANDS (Joe, D754 call 1; `school-and-education.md §11.3`). The flag is
        // the gate, set where a library is raised; no library-in-catchment rule (`tech-tree.md §7e`, withdrawn).
        BuildingKind.School when !SchoolLearned =>
            "Nobody here teaches yet — a school comes once the village has a library.",

        // ⭐ THE MARKET STALL IS LEARNED BY THE LONG WALK (W14, `market-stand.md §5.4`, D839, D852) — the latch, never the count.
        BuildingKind.MarketStall when !MarketStallLearned => WhyNoStallYet(),

        BuildingKind.Workshop when !WorkshopLearned =>
            $"Nobody here builds carts yet — the village has felled {LogsEverFelled} of the "
            + $"{Config.WorkshopUnlockLogs} logs it takes to learn.",

        BuildingKind.Mine when IronToolsEverForged < Config.MineUnlockIronTools =>
            "Nobody knows how to sink a mine yet — the smith has not worked iron. Set a smithy to "
            + $"forge iron tools ({IronToolsEverForged} of {Config.MineUnlockIronTools} forged).",

        // ⭐ TRADE AND THE HERD WAIT FOR THE TOWN HALL (Joe, D587 call 1: *"once the Town Hall is built"*; D590). The
        // hall raised, not owed: a village that has not placed it is not yet a recognised settlement.
        // ⭐ W11 (`caravan.md §5.5`): a village that bought beasts of the carter learned to keep them — its barn waits for no hall.
        // ⭐ THE TOWN HALL IS RAISED FOR THE FOUNDERS, ONCE THE LAST OF THEM IS GONE (D252; W13, `town-hall.md §12.7`) — the
        // latch the bar reads (`_foundersGone`), so the button and the placement cannot disagree.
        BuildingKind.TownHall when !SaidTheFoundersAreGone => WhyNoHallYet(),

        // ⭐ The holding pen is learned with the barn (`holding-pen.md` P2): the hall, or Tobin's beasts.
        BuildingKind.Barn or BuildingKind.Pen or BuildingKind.TradingPost
            when TownHall is null && !(kind is BuildingKind.Barn or BuildingKind.Pen && CarterTaughtTheBarn) =>
            "Strangers do not trade with a homestead — the village needs its town hall standing first.",

        // ⭐ THE HOUSES (`house-tiers.md §4.4`, D721): the family tree, both rungs — read off the latches, never the counters.
        BuildingKind.Cottage or BuildingKind.Manor => WhyNoHouseYet(kind),

        // ⭐ THE CHAPEL AND THE CHURCH (7B, `faith-chapel.md §0`, §5.5; Joe, D1232): the chapel when a small cemetery's worth are
        // buried, the church at the fortieth burial. (Until D1232: the fifth burial, and 80 people.)
        BuildingKind.Chapel or BuildingKind.Church => WhyNoChapelYet(kind),

        // ⭐ THE LARGE CEMETERY (Joe, D1232) — learned with the chapel, when a small cemetery's worth are buried. Before the
        // cemeteries' own arm: the count is the whole gate, since every burial was a death.
        BuildingKind.CemeteryLarge => WhyNoLargeCemeteryYet(),

        // ⭐ THE CEMETERIES (W4, `cemetery.md §5.1`; D395, Joe's): learned at the village's first death — a leaver is not one.
        _ when BuildingsCatalog[kind]?.Graves > 0 => DeathsEver == 0 ? NobodyHasDiedYet : null,

        // ⭐ THE HERBALIST'S HUT IS LEARNED AT THE FIRST ILLNESS (W6 piece 2, `health.md §6.3`; Joe's call 5).
        BuildingKind.HerbalistsHut when FirstIllnessTick is null => FoundersHealerId != 0 ? TheChestWillDo : NobodyHasBeenIllYet,

        // ⭐ THE INFIRMARY IS LEARNED AT THE FIRST OUTBREAK (W6 piece 3, `health.md §7.2`; Joe's call 2, D983).
        BuildingKind.Infirmary when FirstOutbreakTick is null => NoOutbreakYet,

        // ⭐ THE ROADS (W9, `paving.md §4.5`; Joe, A336): gravel while a quarry stands, cobbles while a master builder lives.
        BuildingKind.GravelRoad or BuildingKind.CobbledRoad => WhyNoRoadYet(kind),

        // ⭐ THE BRIDGES (D546): wood by the village's size, stone by the crossings walked.
        _ => WhyNoBridgeYet(kind),
    };

    /// <summary>The hall's line while a founder lives (W13): how many of them still do.</summary>
    private string WhyNoHallYet()
    {
        int living = Villagers.Count(v => v.Founder && v.Alive);
        return "The town hall is raised for the founders, once the last of them is gone — "
            + (living == 1 ? "one of them still lives." : $"{living} of them still live.");
    }

    /// <summary>
    /// Whether the village has been shown the tech-tree map — set by the first building it learns
    /// by doing with its hands (Joe, D440; `tech-tree-map.md §3.5`). Hashed sparsely.
    /// </summary>
    public bool ShownTheTechTree { get; internal set; }

    /// <summary>
    /// ⭐ A building learned by doing stops the village (D442) — and the first such moment introduces
    /// the tech-tree map (D440). The library and the town hall raise their own moments and never
    /// come through here, so they never introduce it (Joe).
    /// </summary>
    private void LearnedByDoing(string title, string body, MomentMark mark = MomentMark.None)
    {
        if (!ShownTheTechTree)
        {
            ShownTheTechTree = true;
            // The player's word is Lore (D815, Joe's play note 6); the flag and the code keep "tech tree".
            body += " It is the first thing this village has learned by doing — Lore shows what "
                + "else it may, and what each will take.";
        }

        RaiseMoment(title, body, marks: mark == MomentMark.None ? null : new[] { mark });
    }

    /// <summary>Whether the player may mark this building — see <see cref="WhyNotYet"/>.</summary>
    public bool IsUnlocked(BuildingKind kind) => WhyNotYet(kind) is null;

    /// <summary>
    /// Whether the village knows this good exists — what the view may list in a store, the stock
    /// limits and the bar (`professions.md §3.0`, D502, Joe: <i>"iron tools are unlocked later, and
    /// shouldn't be storable … yet"</i>).
    /// </summary>
    /// <remarks>
    /// A forged good is unknown until the smithy is, because nothing else makes it — except the tool
    /// the founders' cart carries, which the village holds from the first day. Read off the goods
    /// rows and <see cref="IsUnlocked"/>, so a modded forged good hides with no line here. ⭐ And a
    /// good only a mill or an oven makes — flour, bread — is unknown until that building is (D522).
    /// </remarks>
    public bool KnowsOf(Goods goods) => _knowledgeHolds > 0 ? HeldKnowsOf(goods) : KnowsOf(goods, IsUnlocked);

    /// <summary>
    /// ⭐ What the village knows, held still for one planning pass (D1284, the code review's finding 11, measured): a market's
    /// room for a good (<c>StoreBuilding.Keeps</c>) asks <see cref="KnowsOf(Goods)"/> of every good, and the marketer's restock
    /// asked that room of every good of every market — about 15,000 <see cref="KnowsOf(Goods)"/> a decision, each building its
    /// unlocks' sentences to test them for null. Profiled on the clean playthrough, <b>85 % of the behaviour system's time</b>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Inside a hold each good is asked once and the answer kept until the hold ends; outside one nothing is kept. ⛔ <b>A hold
    /// is only for a pass that changes nothing the village knows</b> — a read-only plan, or a reading loop that writes only
    /// on its way out. It is held where it is taken (<c>using</c>), nested holds share one memory, and the memory is cleared
    /// when the outermost begins. A derived memo, never hashed.
    /// </para>
    /// <para>
    /// ⭐ <see cref="CheckHeldKnowledge"/> asks every held answer afresh and throws on a difference — what
    /// <c>KnowledgeHoldTests</c> runs a village with, so a hold placed around a pass that does change what is known goes red.
    /// </para>
    /// </remarks>
    internal KnowledgeHold HoldWhatTheVillageKnows()
    {
        if (_knowledgeHolds++ == 0)
        {
            if (_knownHeld is null || _knownHeld.Length != GoodsCatalog.Count)
            {
                _knownHeld = new sbyte[GoodsCatalog.Count];
            }
            else
            {
                Array.Clear(_knownHeld);
            }
        }

        return new KnowledgeHold(this);
    }

    /// <summary>Ask every held <see cref="KnowsOf(Goods)"/> afresh and throw on a difference (D1284) — for the hold's guard test.</summary>
    internal bool CheckHeldKnowledge { get; set; }

    /// <summary>How many held answers <see cref="CheckHeldKnowledge"/> has asked afresh — the guard test's proof it looked.</summary>
    internal long HeldAnswersChecked { get; private set; }

    private int _knowledgeHolds;

    /// <summary>Per good: 0 not asked in this hold, 1 known, −1 not.</summary>
    private sbyte[]? _knownHeld;

    private bool HeldKnowsOf(Goods goods)
    {
        int g = (int)goods;
        if (_knownHeld is null || g < 0 || g >= _knownHeld.Length)
        {
            return KnowsOf(goods, IsUnlocked);
        }

        if (_knownHeld[g] == 0)
        {
            _knownHeld[g] = KnowsOf(goods, IsUnlocked) ? (sbyte)1 : (sbyte)-1;
        }
        else if (CheckHeldKnowledge && ++HeldAnswersChecked > 0 && KnowsOf(goods, IsUnlocked) != (_knownHeld[g] > 0))
        {
            throw new InvalidOperationException(
                $"Tick {Tick}: {GoodsCatalog.NameOf(goods)} was held as {(_knownHeld[g] > 0 ? "known" : "unknown")} and is now "
                + $"{(_knownHeld[g] > 0 ? "unknown" : "known")} — a hold of what the village knows was taken round a pass that changes it (D1284).");
        }

        return _knownHeld[g] > 0;
    }

    /// <summary>The end of a <see cref="HoldWhatTheVillageKnows"/>, at the end of its <c>using</c>.</summary>
    internal readonly struct KnowledgeHold : IDisposable
    {
        private readonly SimWorld _world;

        public KnowledgeHold(SimWorld world) => _world = world;

        public void Dispose() => _world._knowledgeHolds--;
    }

    /// <summary>
    /// <see cref="KnowsOf(Goods)"/> with the gates given — the view passes the flags its build bar
    /// latched from <see cref="IsUnlocked"/>, so the bar and its lists cannot disagree.
    /// </summary>
    /// <remarks>
    /// <paramref name="cropKnown"/> answers for a crop's good the way <paramref name="known"/> does for a building's — the
    /// view passes its own latched flag, so its lists cannot disagree with it; null asks the sim (<see cref="WhyCannotGrow"/>).
    /// <paramref name="gardenKnown"/> likewise for a kitchen garden's vegetable (7D); null asks <see cref="GardenLearned"/>.
    /// </remarks>
    public bool KnowsOf(Goods goods, Func<BuildingKind, bool> known, Func<int, bool>? cropKnown = null, Func<bool>? gardenKnown = null)
    {
        ArgumentNullException.ThrowIfNull(known);
        if ((int)goods < 0 || (int)goods >= GoodsCatalog.Count)
        {
            return true;
        }

        if (GoodsCatalog[goods].ForgedFrom.Count > 0)
        {
            return known(BuildingKind.Smithy) || (goods == Goods.Tools && Config.CartTools > 0);
        }

        // ⭐ WOOL AND THE WOOL COAT WAIT ON THE FIRST SHEEP (W10, call 8; W6's lesson, D990): nowhere — no store's row, no limit,
        // no list — until a flock is kept, a fleece has been held, or a boat has brought either.
        if (WaitsOnTheFirstSheep(goods))
        {
            return WoolIsKnown();
        }

        // ⭐ A garden's vegetable waits on the garden (7D, `fields-garden.md §5.2`), learned at the first cottage's spring.
        if (GoodsCatalog[goods].Garden)
        {
            return gardenKnown?.Invoke() ?? GardenLearned;
        }

        // ⭐ The wild's kinds are known once the village has had one (7E, `wild-split.md §5.5`, D1246): the first nuts of the first
        // autumn, the first venison home — the rabbit, so, only after trapping. Until then no store, market or panel sets room aside
        // for a good nobody has seen (a market keeps a share of its room for every known good, `StoreBuilding.Keeps`).
        if (GoodsCatalog[goods].WildGround != WildGround.None)
        {
            return FoodEverProducedOf(goods) > 0;
        }

        // ⭐ A milk waits on its creamery (7G, `kitchen.md §7`): it is laid only while one stands. Before the farmyard's rule, whose
        // count is food's and a milk is not food.
        if (IsAMilk(goods))
        {
            return WhereTheMilkGoes(goods) is BuildingKind creamery && known(creamery);
        }

        // ⭐ And a smoked good on its smokehouse (7G) — smoked meat as well as the row's own smoked fish.
        if (GoodsCatalog[goods].SmokedFrom.Count > 0)
        {
            return known(BuildingKind.Smokehouse);
        }

        // ⭐ And the farmyard's (7F, `farmyard.md §0` call 8): pork, chicken and eggs once a barn keeping the kind has culled or laid one.
        if (IsAFarmyardGood(goods))
        {
            return FoodEverProducedOf(goods) > 0;
        }

        // ⭐ Honey waits on the apiary (7C, `orchards-bees.md §5.6`), learned with the orchard: nothing else makes it.
        if (goods == Goods.Honey)
        {
            return known(BuildingKind.Apiary);
        }

        // A batch trade's good waits on the building that makes it — every batch row (W1), the mill's, the oven's, the
        // tailor's, the carpenter's and a modder's. ⭐ And a good kept at a hut (W6 piece 2) waits on that hut, its input too:
        // the herbalist's herbs as well as the remedy.
        foreach (BatchRow row in Batches.Rows)
        {
            if (row.KeptAtTheHut && row.Input == goods && JobsCatalog.WorksAt(row.Trade) is BuildingKind gatheredAt)
            {
                return known(gatheredAt);
            }

            // The row's own recipe (W10): the tailor's coat choice is not what a village knows of — wool and the wool coat are
            // hidden by their own rule.
            // ⭐ And its second good (7H): the mason's slate, the potter's roof tiles.
            // ⭐ A row's own recipe makes the row's own output (D1284): no batch is built to read it but the carpenter's, whose
            // product is the first workshop's (`BatchFrom`) — 159 million batches built in one playthrough to be read for this.
            if (((row.FromTheProduct ? BatchFrom(row, choose: false) is Batch batch && batch.Output == goods : row.Output == goods)
                    || row.OrOutput == goods)
                && JobsCatalog.WorksAt(row.Trade) is BuildingKind maker)
            {
                return known(maker);
            }
        }

        // ⭐ A drink brewed from something other than its brewery's own (7C, §5.5) — cider, perry, mead — waits on the brewery and on
        // what it is brewed from: no cider is known of before an apple is.
        if (GoodsCatalog[goods] is { Drink: true, BrewedFrom: { Count: > 0 } brewedFrom })
        {
            foreach (BatchRow row in Batches.Rows)
            {
                if (IsBrewing(row) && JobsCatalog.WorksAt(row.Trade) is BuildingKind brewery)
                {
                    return known(brewery) && brewedFrom[0].Goods != goods && KnowsOf(brewedFrom[0].Goods, known, cropKnown, gardenKnown);
                }
            }

            return false;
        }

        // ⭐ A good only a barn keeps waits on the barn (D590): hay, which nothing else may hold. By its row, so a
        // modder's silage stored by barns alone waits too.
        if (GoodsCatalog[goods].StoredBy is [StoreKind.Barn])
        {
            return known(BuildingKind.Barn);
        }

        // ⭐ A good only a crop yields waits on the crop (W7, D825): barley is unknown until a forager finds it, so no store,
        // limit or market sets room aside for it first — its 1,000 at every market would have taken an eighth of the room
        // from the founding. Asked of the rows: known once any crop that yields it may be sown; a good no crop yields is not
        // a crop's to hide.
        bool aCropYieldsIt = false;
        for (int id = 1; id < Crops.Count; id++)
        {
            if (Crops[id] is CropRow crop && crop.Yields == goods)
            {
                aCropYieldsIt = true;
                if (cropKnown?.Invoke(id) ?? WhyCannotGrow(id) is null)
                {
                    return true;
                }
            }
        }

        return !aCropYieldsIt;
    }

    /// <summary>Handcarts ever made at a workshop — a statistic, not hashed, as <see cref="CoatsEverSewn"/> (D678).</summary>
    public int HandcartsEverMade { get; internal set; }

    /// <summary>
    /// Whether the village has learned the workshop (D678, `workshop-and-the-carpenter.md §4.1a`) — set in
    /// <see cref="Felled"/> when <see cref="LogsEverFelled"/> crosses <c>workshop_unlock_logs</c>; what
    /// <see cref="WhyNotYet"/> reads for the workshop.
    /// </summary>
    /// <remarks>
    /// ⛔ <b>State, and hashed sparsely</b> (a tag byte when true, <see cref="ShownTheTechTree"/>'s shape): it decides what
    /// the player may build. The counter beside it stays a statistic — the flag is set from it where it moves, and the
    /// flag is the state (D676). Saved as <c>workshop_learned</c>. Joe's call (D675): *"a larger number than anything else
    /// we currently have in-game"* — 2,500 (D676), then 1,500 once he had played it (D682: *"it took me too long"*).
    /// </remarks>
    public bool WorkshopLearned { get; internal set; }

    /// <summary>
    /// ⭐ Whether the village has learned barley — <b>a forager's find</b> (W7, Joe, D824: *"Yes, the forager's find"*;
    /// `barley.md §9.1`): set where the forage count crosses <c>barley_unlock_forage</c> (<see cref="Foraged"/>), read by
    /// <see cref="WhyCannotGrow"/> and the <c>barley</c> node in Lore.
    /// </summary>
    /// <remarks>
    /// ⛔ <b>State, hashed sparsely</b> (a tag byte when true) — <see cref="WorkshopLearned"/>'s shape exactly (D676): it
    /// decides what a farm may sow. The count beneath it is <see cref="FoodEverProducedOf"/> for produce, a statistic
    /// that every save already carries — so a save from before barley learns it at its next gather if it is past the gate.
    /// Saved as <c>barley_learned</c>; a save without the key reads false.
    /// </remarks>
    public bool BarleyLearned { get; internal set; }

    /// <summary>
    /// A forager has brought <paramref name="amount"/> forage home — counted in the food ledger, and barley learned when
    /// the produce ever gathered crosses <c>barley_unlock_forage</c> (D824): a stop like the workshop's, no gift.
    /// </summary>
    /// <remarks>
    /// ⭐ <b>The one door a forager's load comes through</b>, and the latch is set here and only here — checked where the
    /// counter moves, never per tick (CLAUDE.md's rule).
    /// </remarks>
    internal void Foraged(int amount, Villager? forager = null, Goods kind = Goods.Produce)
    {
        if (amount <= 0)
        {
            return;
        }

        // ⭐ 7E (`wild-split.md §5.3`): what the trip was — forage, nuts or roots — recorded as itself, and the finds read the
        // whole forage row, so no find comes later for the autumn's kinds.
        RecordFoodProduced(kind, amount);
        int gathered = ForagedEver;

        // ⭐ And the orchard, a later find on the same count (7C, `orchards-bees.md §5.4`; Joe's call 2, D1236).
        LearnTheOrchardIfDue(gathered, forager);

        if (!BarleyLearned && gathered >= Config.BarleyUnlockForage)
        {
            BarleyLearned = true;

            // The crop the find unlocks is the node's (data), so the moment names what the data says was found.
            string found = CropFoundWild() ?? "barley";
            LearnedByDoing(
                $"A forager found wild {found}",
                $"The village's foragers have gathered {gathered} from the wild, and one of them has come home with an armful "
                + $"of wild {found}. {WhatTheFindMeansHere(found)} {Clock.SeasonAndYear()}.");
        }
    }

    /// <summary>
    /// ⭐ The find's sentence, by what the village has (Joe, 2026-11-21: <i>"if the player has not already built a farm …
    /// reference that … now you can build a farm, plant barley … if the player already has a farm built … the villagers are
    /// excited for you to plant it at a farm"</i>). A farm marked but not yet raised counts as one: the player has chosen
    /// where the fields go, and "build a farm" would tell them to do what they have done.
    /// </summary>
    /// <remarks>
    /// ⭐ <b>And the brewing clause (W3, `tavern.md §5.5`, D834)</b> — Joe's D826 words, <i>"plant barley, and brew beer"</i> —
    /// said only when the brewery is learned with the find (his call 2A), read off the brewery's gate, so the moment never
    /// promises a building the village cannot yet place (legibility, §1.1: no moment sends the player looking for a building that is not there).
    /// </remarks>
    private string WhatTheFindMeansHere(string found)
    {
        string brew = IsUnlocked(BuildingKind.Brewery)
            ? $" And {found} brews: build a brewery to make ale of it, and a tavern to drink it in."
            : string.Empty;

        Workplace? only = null;
        int farms = 0;
        for (int i = 0; i < Workplaces.Count; i++)
        {
            // An orchard is a farmer's seat, never a field (7C): the find is sown at a farm.
            if (Workplaces[i].Kind == JobKind.Farmer && !IsOrchard(Workplaces[i]))
            {
                farms++;
                only ??= Workplaces[i];
            }
        }

        if (farms == 0)
        {
            return $"The villagers are excited: build a farm, and it can sow {found} as well as wheat — choose it on the "
                + $"farm's card, and it goes in the ground the next spring.{brew}";
        }

        string where = farms == 1 ? only!.Name : "the village's farms";
        return $"The villagers are excited to see it sown at {where} — choose {found} on a farm's card, and it goes in the "
            + $"ground the next spring.{brew}";
    }

    /// <summary>The name of the crop the forager's find unlocks — the first <c>ForageGathered</c> node's — or null.</summary>
    private string? CropFoundWild()
    {
        IReadOnlyList<TechNodeRow> nodes = Config.TechNodeRows;
        for (int i = 0; i < nodes.Count; i++)
        {
            if (nodes[i].Condition == TechCondition.ForageGathered && nodes[i].UnlocksCrop is int crop && Crops[crop] is CropRow row)
            {
                return row.Name;
            }
        }

        return null;
    }

    /// <summary>
    /// Why a farm may not be set to sow this crop — or null when it may (W7, `barley.md §4`). One sentence, read by the
    /// card and by <see cref="SetGrows"/>.
    /// </summary>
    public string? WhyCannotGrow(int cropId)
    {
        if (Crops[cropId] is not CropRow crop)
        {
            return "A farm grows only a crop the village knows of.";
        }

        // ⭐ A TREE CROP WAITS FOR THE ORCHARD (7C, `orchards-bees.md §5.4`): the fruit comes with the graft, so it is known
        // when the orchard is — and until then no store, limit or market sets room aside for it (the barley rule below).
        if (crop.IsTree && WhyNotYet(BuildingKind.Orchard) is string noOrchard)
        {
            return noOrchard;
        }

        // ⭐ A CROP A NODE UNLOCKS WAITS FOR THE NODE (W7, `barley.md §9.1`) — barley's is a forager's find (D824), and the
        // sentence reads the counter and the knob so the player can see how far. Data, not a name: a modder's oats behind a
        // node of their own wait the same way, and a crop no node names is sown from the founding, as wheat is.
        IReadOnlyList<TechNodeRow> nodes = Config.TechNodeRows;
        for (int i = 0; i < nodes.Count; i++)
        {
            if (nodes[i].UnlocksCrop != cropId || TechTree.StateOf(this, nodes[i]).State == TechState.Known)
            {
                continue;
            }

            return nodes[i].Condition switch
            {
                TechCondition.ForageGathered =>
                    $"Nobody here has sown {crop.Name} yet — a forager may find it growing wild once the village has "
                    + $"gathered {Config.BarleyUnlockForage} from the wild ({ForagedEver} so far).",

                // ⭐ 7D (`fields-garden.md §5.1`; Joe's call 1, D1241): remembered when the first dry year is told.
                TechCondition.DryYearTold =>
                    $"Nobody here has sown {crop.Name} yet — the old farmers will remember it the first time a dry year is told.",
                _ => $"Nobody here has sown {crop.Name} yet — Lore shows what it will take ({nodes[i].Name}).",
            };
        }

        return null;
    }

    /// <summary>
    /// ⭐ Set what a farm sows from its next sowing (W7, `barley.md §4`; Joe, call 3, D823) — the workshop's
    /// <see cref="SetMakeGood"/> a third time. Refuses a building that is not a farm and a crop the village cannot sow.
    /// </summary>
    public PlacementVerdict SetGrows(Workplace farm, int cropId)
    {
        ArgumentNullException.ThrowIfNull(farm);

        if (farm.Kind != JobKind.Farmer)
        {
            return PlacementVerdict.No($"{farm.Name} is not a farm; nothing is sown there.");
        }

        if (WhyCannotGrow(cropId) is string why)
        {
            return PlacementVerdict.No(why);
        }

        // ⭐ A FIELD SOWS A FIELD CROP AND AN ORCHARD PLANTS A TREE (7C, `orchards-bees.md §9`).
        bool tree = Crops[cropId]!.IsTree;
        if (IsOrchard(farm) && !tree)
        {
            return PlacementVerdict.No($"{Capitalised(farm.Name)} plants fruit trees — {Crops[cropId]!.Name} is sown at a farm.");
        }

        if (!IsOrchard(farm) && tree)
        {
            return PlacementVerdict.No($"{Capitalised(farm.Name)} sows its fields — {Crops[cropId]!.Name} grow on trees, planted at an orchard.");
        }

        if (farm.Grows != cropId)
        {
            farm.Grows = cropId;
            if (Logs(LogLevel.Info))
            {
                Log(LogLevel.Info, "labour", $"{farm.Name} is set to sow {Crops[cropId]!.Name} from its next spring — {Clock}.");
            }
        }

        return PlacementVerdict.Fine;
    }

    /// <summary>The good a farm's choice of crop yields (W7) — what its limit is read against, and its sentences name.</summary>
    public Goods GoodGrownAt(Workplace farm)
    {
        ArgumentNullException.ThrowIfNull(farm);
        return Crops.GoodOf((byte)farm.Grows);
    }

    /// <summary>
    /// Whether the village has learned the school (D754, `school-and-education.md §11.3` call 1) — <b>a latch, set where a
    /// library is raised</b> (<see cref="LearnTheSchool"/>) and kept if the library later comes down: what was learned is
    /// not unlearned by a building. Saved as <c>school_learned</c>; hashed only when set.
    /// </summary>
    public bool SchoolLearned { get; internal set; }

    /// <summary>A library stands: the school is learned, said once (D754).</summary>
    internal void LearnTheSchool()
    {
        if (SchoolLearned)
        {
            return;
        }

        SchoolLearned = true;
        Narrate(
            "With a library standing, somebody thinks to teach the young. Build a school, and each teacher there takes "
            + $"{Config.SchoolPlacesPerTeacher} of the village's {Config.SchoolStartingAge}- to {Config.SchoolLeavingAge - 1}-year-olds "
            + $"for the years before they work. {Clock.SeasonAndYear()}.",
            LogCategory.Discovery);
    }

    /// <summary>
    /// <paramref name="amount"/> logs have come off a tree — counted at the stump (D382), and the workshop learned when
    /// the count crosses <c>workshop_unlock_logs</c> (D678): a stop like the quarry's, paid for, no gift.
    /// </summary>
    /// <remarks>
    /// ⭐ <b>Checked where the counter moves, never per tick</b> (CLAUDE.md's rule), and <b>the flag is set here and only
    /// here</b>, so a village loaded under a lowered knob learns at its next fell rather than at load — said in
    /// `workshop-and-the-carpenter.md §4.1a`. Both fell paths come through here: the forester's stint
    /// (`BehaviorSystem`) and the brush's clearing (<c>TakeFromTheGround</c>).
    /// </remarks>
    internal void Felled(int amount)
    {
        if (amount <= 0)
        {
            return;
        }

        LogsEverFelled += amount;
        if (!WorkshopLearned && LogsEverFelled >= Config.WorkshopUnlockLogs)
        {
            WorkshopLearned = true;
            LearnedByDoing(
                "The village learned the wheelwright's trade",
                $"The village has felled {LogsEverFelled} logs, and somebody has worked out how to true a wheel and hang "
                + "a bed on it. Build a workshop, and a carpenter there makes a household's handcart from the village's "
                + $"logs. {Clock.SeasonAndYear()}.");
        }

        TheSawpitIsLearnedIfDue(); // 7H (`materials.md §5.2`): the same count, twice as far
    }
}
