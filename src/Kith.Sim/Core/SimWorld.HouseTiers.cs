using System.Text.RegularExpressions;
using Kith.Sim.Logging;
using Kith.Sim.World;

namespace Kith.Sim.Core;

/// <summary>
/// House tiers, piece 3 (`specs/house-tiers.md §4.4–§4.5`, §14.3, D721): <b>the family tree learns the stone cottage and the
/// insulated manor</b>, and <b>the player's one choice — <i>Build homes as</i> — says what the village builds</b>; the sim
/// says where and when.
/// </summary>
/// <remarks>
/// <para>
/// ⭐ <b>The gates are two factors each</b> (Joe, D717: <i>"population + ???"</i>; D718: <i>"I love the family tree unlock
/// idea!"</i>): a generation born into the valley, and the most people the village has held. Both are read off the
/// villagers' own history (<see cref="DeepestGenerationBorn"/>, <see cref="MostEverAlive"/>), both are checked where they
/// change — a birth and an arrival — and the latch each sets is the state (D676's shape: the counters are statistics,
/// the learned flag is hashed only when true).
/// </para>
/// <para>
/// ⭐ <b>The choice is Cabin until the player changes it, and stays Cabin after learning</b> (§4.5): learning masonry
/// changes nothing by itself, so a stone spend is always a decision somebody made and an unattended village never rebuilds
/// itself. Above the cabin, new homes are raised at the chosen tier and the standing houses below it are rebuilt where
/// they stand, <b>one at a time, behind every other site</b> (<see cref="Workplace.EffectiveQueueRank"/>).
/// </para>
/// <para>
/// ⛔ <b>Nothing here runs per tick</b> (CLAUDE.md). The next rebuild is raised when the choice is made, when a rebuild
/// finishes, and at the season's walk as the catch-all (a site cancelled, a cabin finished from an older mark, a house
/// that came down).
/// </para>
/// </remarks>
public sealed partial class SimWorld
{
    // ---------------------------------------------------------------
    //  The family tree (§4.4)
    // ---------------------------------------------------------------

    private int _deepestGenerationFor = -1;
    private int _deepestGeneration;

    /// <summary>
    /// The deepest generation ever born into the valley, the dead included — what both house gates read (§4.4). The
    /// founders and every grown nomad are the first.
    /// </summary>
    /// <remarks>
    /// <b>Derived, neither saved nor hashed</b>, as <see cref="MostEverAlive"/> is: a villager's generation never changes
    /// once they exist and the list keeps the dead, so the answer can only move when somebody is added — and it is
    /// recomputed only then.
    /// </remarks>
    public int DeepestGenerationBorn
    {
        get
        {
            if (_deepestGenerationFor == Villagers.Count)
            {
                return _deepestGeneration;
            }

            int deepest = 0;
            for (int i = 0; i < Villagers.Count; i++)
            {
                deepest = Math.Max(deepest, Villagers[i].Generation);
            }

            _deepestGeneration = deepest;
            _deepestGenerationFor = Villagers.Count;
            return deepest;
        }
    }

    /// <summary>
    /// Whether the village has learned to build in stone (§4.4) — latched by <see cref="LatchTheFamilyTree"/> when
    /// <c>cottage_unlock_generation</c> has been born and the village has held <c>cottage_unlock_population</c>.
    /// </summary>
    /// <remarks>
    /// ⛔ <b>State, hashed sparsely</b> (a tag byte when true, <see cref="WorkshopLearned"/>'s shape): it decides what the
    /// player may choose. The two factors beside it stay statistics (D676). Saved as <c>cottage_learned</c>.
    /// </remarks>
    public bool CottageLearned { get; internal set; }

    /// <summary>Whether the village has learned the insulated manor (§4.4) — the cottage first, then the manor's two factors.</summary>
    public bool ManorLearned { get; internal set; }

    /// <summary>
    /// Latch whichever house the family tree has just earned — called where its factors change, a birth or an arrival,
    /// never per tick. Returns which were learned this call, so the caller says it in its own moment.
    /// </summary>
    internal (bool Cottage, bool Manor) LatchTheFamilyTree()
    {
        bool cottage = false;
        bool manor = false;
        if (!CottageLearned && FamilyTreeHolds(Config.CottageUnlockGeneration, Config.CottageUnlockPopulation))
        {
            CottageLearned = true;
            cottage = true;
        }

        // ⭐ The manor waits on the cottage (§4.4): a village that has never built in stone has not learned to build tight.
        if (CottageLearned && !ManorLearned && FamilyTreeHolds(Config.ManorUnlockGeneration, Config.ManorUnlockPopulation))
        {
            ManorLearned = true;
            manor = true;
        }

        return (cottage, manor);
    }

    private bool FamilyTreeHolds(int generation, int people) =>
        DeepestGenerationBorn >= generation && MostEverAlive >= people;

    /// <summary>
    /// A child was born: if it carries the village over a house's two factors, it stops and says so — through
    /// <c>LearnedByDoing</c>, so the first thing a village learns this way introduces the tech-tree map (D440).
    /// </summary>
    internal void NoticeTheFamilyTree(Villager child)
    {
        ArgumentNullException.ThrowIfNull(child);
        (bool cottage, bool manor) = LatchTheFamilyTree();
        if (cottage)
        {
            LearnedByDoing("The village learned to build in stone", WhatTheFamilyTreeTaught(BuildingKind.Cottage, child), MomentMark.Cottage);
        }

        if (manor)
        {
            LearnedByDoing("The village learned to build a manor", WhatTheFamilyTreeTaught(BuildingKind.Manor, child), MomentMark.Manor);
        }
    }

    /// <summary>
    /// What a band's coming taught, as a paragraph for the nomads' own moment — one popup, not two (Joe, D576) — or null.
    /// </summary>
    /// <remarks>
    /// ⚠️ Not <c>LearnedByDoing</c>: the arrival is the village's size, not anybody's hands, so it does not introduce the
    /// tech-tree map — the bridge's rule for the same moment (D576).
    /// </remarks>
    internal (string Said, MomentMark Mark)? WhatTheBandTaughtOfHouses()
    {
        (bool cottage, bool manor) = LatchTheFamilyTree();
        if (!cottage && !manor)
        {
            return null;
        }

        string said = cottage ? WhatTheFamilyTreeTaught(BuildingKind.Cottage, child: null) : string.Empty;
        if (manor)
        {
            said += (said.Length > 0 ? " " : string.Empty) + WhatTheFamilyTreeTaught(BuildingKind.Manor, child: null);
        }

        // Both at once is one paragraph; it wears the house it opens with.
        return (said, cottage ? MomentMark.Cottage : MomentMark.Manor);
    }

    private string WhatTheFamilyTreeTaught(BuildingKind house, Villager? child)
    {
        int deepest = DeepestGenerationBorn;
        string who = child is not null && child.Generation >= deepest
            ? $"{child.FullName} is born — the {GenerationWord(child.Generation)} generation in the valley"
            : $"The village has grown to {MostEverAlive} people, with its {GenerationWord(deepest)} generation born here";
        BuildingRow row = BuildingsCatalog[house] ?? HomeRowOfTheCabin();
        BuildingRow cabin = HomeRowOfTheCabin();
        string why = house == BuildingKind.Cottage
            ? "A village whose grandchildren are born here means to stay, and has learned to build in stone."
            : "A village that has buried generations here builds to last them, and has learned to build tight.";
        string choice = house == BuildingKind.Cottage ? "Cottage" : "Manor";
        return $"{who}. {why} Set the housing brush's Build homes as to {choice}, and new homes are built as {row.Name}s and the "
            + $"{(house == BuildingKind.Manor ? "cabins and cottages" : "cabins")} rebuilt one at a time — {WithArticle(row.Name)} burns {row.WinterFirewood} firewood a winter where a cabin burns "
            + $"{cabin.WinterFirewood}, and keeps a bigger larder. {Clock.SeasonAndYear()}.";
    }

    private BuildingRow HomeRowOfTheCabin() =>
        BuildingsCatalog[BuildingKind.Home] ?? throw new InvalidOperationException("The catalogue has no house row.");

    /// <summary>"third" — the word the villager card and the moment use for a generation.</summary>
    internal static string GenerationWord(int generation)
    {
        string[] words = { "first", "second", "third", "fourth", "fifth", "sixth", "seventh", "eighth", "ninth", "tenth" };
        return generation >= 1 && generation <= words.Length ? words[generation - 1] : $"{generation}th";
    }

    /// <summary>The two houses' locks in words — <see cref="WhyNotYet"/>'s arms for them (§4.4), both numbers each.</summary>
    private string? WhyNoHouseYet(BuildingKind kind) => kind switch
    {
        BuildingKind.Cottage when !CottageLearned =>
            $"Nobody here builds in stone yet — the {GenerationWord(Config.CottageUnlockGeneration)} generation must be born in "
            + $"the valley (the {GenerationWord(DeepestGenerationBorn)} has been) and the village must have held "
            + $"{Config.CottageUnlockPopulation} people ({MostEverAlive} so far).",
        BuildingKind.Manor when !CottageLearned =>
            "Nobody here can build a manor before the village has learned to build in stone.",
        BuildingKind.Manor when !ManorLearned =>
            $"Nobody here builds a manor yet — the {GenerationWord(Config.ManorUnlockGeneration)} generation must be born in "
            + $"the valley (the {GenerationWord(DeepestGenerationBorn)} has been) and the village must have held "
            + $"{Config.ManorUnlockPopulation} people ({MostEverAlive} so far).",
        _ => null,
    };

    // ---------------------------------------------------------------
    //  The choice (§4.5)
    // ---------------------------------------------------------------

    /// <summary>
    /// What the village builds its homes as — the cabin until the player says otherwise (`house-tiers.md §4.5`, Joe:
    /// <i>"agree"</i>). New homes are raised as this row; standing homes of a lower tier are rebuilt as it.
    /// </summary>
    /// <remarks>Saved as <c>homes_built_as</c>; hashed only when it is not the cabin, so a village that never chose hashes as before.</remarks>
    public BuildingKind HomesBuiltAs { get; internal set; } = BuildingKind.Home;

    /// <summary>Why the village cannot build its homes as <paramref name="dwelling"/>, in words — or null when it can.</summary>
    public string? WhyNotBuildHomesAs(BuildingKind dwelling) =>
        !BuildingKinds.IsDwelling(dwelling) || BuildingsCatalog[dwelling] is null
            ? "Only a house can be what the village builds its homes as."
            : WhyNotYet(dwelling);

    /// <summary>
    /// The player's choice on the housing brush: build homes as <paramref name="dwelling"/>. Refused in words above what is
    /// learned (null when done). Raising it starts the rebuilds; lowering it stops them — a rebuild nobody has started is
    /// called off, one already under way is finished, and nothing is pulled back down.
    /// </summary>
    public string? SetHomesBuiltAs(BuildingKind dwelling)
    {
        ChangedOutsideTheTick();
        if (WhyNotBuildHomesAs(dwelling) is string refused)
        {
            return refused;
        }

        if (dwelling == HomesBuiltAs)
        {
            return null;
        }

        HomesBuiltAs = dwelling;

        // ⭐ A rebuild nobody has touched is re-aimed — a cottage site under a fresh Manor would cost the street two lots of
        // stone (§8), and one under Cabin is the rebuild the player just stopped.
        if (StandingRebuild() is Workplace standing && !HasBeenStarted(standing.Construction!))
        {
            RetireWorkplace(standing);
        }

        Narrate(dwelling == BuildingKind.Home
            ? $"New homes are built as wooden cabins again, and no more houses will be rebuilt. {Clock.SeasonAndYear()}."
            : $"New homes are built as {BuildingsCatalog.NameOf(dwelling)}s now, and the builders rebuild the older houses one "
                + $"at a time when nothing else is waiting. {Clock.SeasonAndYear()}.",
            LogCategory.Building);

        RaiseTheNextRebuild();
        return null;
    }

    // ---------------------------------------------------------------
    //  The rebuild (§4.5) — one at a time, behind every other site
    // ---------------------------------------------------------------

    /// <summary>The house rebuild standing, or null — there is never more than one.</summary>
    public Workplace? StandingRebuild()
    {
        for (int i = 0; i < Workplaces.Count; i++)
        {
            if (Workplaces[i].Construction is { RebuildsHome: true })
            {
                return Workplaces[i];
            }
        }

        return null;
    }

    /// <summary>
    /// The rebuild standing on this family's house, or null — what the home card reads its progress from (`house-tiers.md
    /// §6`, D722). A rebuild belongs to no household (<c>ForHouseholdId</c> 0), so it is found by the house's tile.
    /// </summary>
    public Workplace? RebuildOf(Household household) =>
        HomeFootprintOf(household) is Footprint house && StandingRebuild() is Workplace standing
            && standing.Footprint.Covers(house.Origin.ToTile())
            ? standing
            : null;

    /// <summary>
    /// What this family's house is called — <i>"the Ashford cottage"</i>, <i>"Ashford Manor"</i> — or null for a house
    /// whose row bears no name (the cabin) and a family with no house (`house-tiers.md §4.8`, D722). Derived, never stored.
    /// </summary>
    /// <remarks>A family with no house is read as the cabin's by <see cref="HomeRowOf"/>, the one door — so it bears no name
    /// without a second check here (one was written, and its mutant scored zero: it was a copy of that rule).</remarks>
    public string? HouseNameOf(Household household) =>
        HomeRowOf(household).HouseName is string named
            ? named.Replace("{family}", household.Name, StringComparison.Ordinal)
            : null;

    /// <summary>
    /// ⭐ A name with its article — <i>"a stone cottage"</i>, <i>"an insulated manor"</i>. <b>The one place an <i>a</i> or an <i>an</i> is
    /// chosen</b> (D1390): a sentence that puts one before a name asks here, and `ArticleTests` reads the sources for any that does not.
    /// </summary>
    public static string WithArticle(string name) =>
        (name.Length > 0 && "aeiouAEIOU".Contains(name[0], StringComparison.Ordinal) ? "an " : "a ") + name;

    /// <summary><see cref="WithArticle"/> at the head of a sentence — <i>"An iron mine"</i>.</summary>
    public static string WithArticleFirst(string name) => Capitalised(WithArticle(name));

    /// <summary>A slot in the data's words, with the article written before it when there is one.</summary>
    [GeneratedRegex(@"(?<a>(?<![\w'’])[aA]n? )?\{(?<slot>\w+)\}", RegexOptions.CultureInvariant)]
    private static partial Regex Slot();

    /// <summary>
    /// The data's own words with their slots filled — <i>"Before there was a {village}"</i> is <i>"an Ashbourne"</i> or <i>"a Hollowmere"</i>
    /// by the word put in (D1390). A slot <paramref name="wordFor"/> has no word for is left as it is written.
    /// </summary>
    internal static string FillIn(string text, Func<string, string?> wordFor) =>
        !text.Contains('{', StringComparison.Ordinal) ? text : Slot().Replace(text, m =>
            wordFor(m.Groups["slot"].Value) is not string word ? m.Value
            : !m.Groups["a"].Success ? word
            : m.Value[0] == 'A' ? WithArticleFirst(word)
            : WithArticle(word));

    /// <summary>The house in the log's words: its name, or <i>"the Ashford household's house"</i> for one without.</summary>
    private string TheHouseOf(Household household) =>
        HouseNameOf(household) ?? $"the {household.Name} household's {BuildingsCatalog.NameOf(household.HomeKind)}";

    /// <summary>Whether a house stands below the chosen tier — what a rebuild is for.</summary>
    /// <remarks>⭐ And one the player lets the builders take (D723): not kept as it is, and older homes are being rebuilt.
    /// The worn-first search, the season's walk and a fresh choice all ask here, so a kept house is mended as it is.</remarks>
    private bool IsBelowTheChoice(Household household) =>
        household.HasHome && RebuildsOlderHomes && !household.KeepsItsHouse
        && BuildingKinds.TierOf(household.HomeKind) < BuildingKinds.TierOf(HomesBuiltAs);

    /// <summary>
    /// <i>Rebuild older homes</i> — the bar's tickbox beside <i>Cabins · Cottages · Manors</i> (`house-tiers.md §4.5`, D723).
    /// On by default; off, new homes are still raised at the chosen row and nothing standing is touched.
    /// </summary>
    /// <remarks>Saved as <c>rebuilds_older_homes</c> and hashed only when off.</remarks>
    public bool RebuildsOlderHomes { get; internal set; } = true;

    /// <summary>
    /// The player ticks or unticks <i>Rebuild older homes</i>. Off: a rebuild nobody has started is called off, one under way
    /// is finished. On: the next is raised at once.
    /// </summary>
    public void SetRebuildsOlderHomes(bool on)
    {
        ChangedOutsideTheTick();
        if (on == RebuildsOlderHomes)
        {
            return;
        }

        RebuildsOlderHomes = on;
        if (!on && StandingRebuild() is Workplace standing && !HasBeenStarted(standing.Construction!))
        {
            RetireWorkplace(standing);
        }

        Narrate(on
            ? $"The builders will rebuild the older houses again, one at a time. {Clock.SeasonAndYear()}."
            : $"The builders will leave the older houses as they are; new homes are still built as "
                + $"{(HomesBuiltAs == BuildingKind.Home ? "wooden cabins" : BuildingsCatalog.NameOf(HomesBuiltAs) + "s")}. "
                + $"{Clock.SeasonAndYear()}.",
            LogCategory.Building);
        RaiseTheNextRebuild();
    }

    /// <summary>
    /// The player ticks or unticks <i>Keep this house as it is</i> on a home's card (D723). Kept: a rebuild nobody has
    /// started on it is called off and the next house's raised; one under way is finished. Let go: it waits its turn.
    /// </summary>
    public void SetKeepsItsHouse(Household household, bool keep)
    {
        ChangedOutsideTheTick();
        ArgumentNullException.ThrowIfNull(household);
        if (keep == household.KeepsItsHouse)
        {
            return;
        }

        household.KeepsItsHouse = keep;
        if (keep && RebuildOf(household) is Workplace mine && !HasBeenStarted(mine.Construction!))
        {
            RetireWorkplace(mine);
        }

        RaiseTheNextRebuild();
    }

    private static bool HasBeenStarted(ConstructionSite site) => site.WorkDone > 0 || site.TotalDelivered > 0;

    /// <summary>
    /// Raise the next house's rebuild if none stands and a house is below the choice — the worn first (its repair becomes
    /// the rebuild, §4.5), then the nearest the builder's hut, then by household id. Deterministic and legible.
    /// </summary>
    internal void RaiseTheNextRebuild()
    {
        if (BuildingKinds.TierOf(HomesBuiltAs) <= 0 || StandingRebuild() is not null)
        {
            return;
        }

        Point from = BuildersHutPosition() ?? Point.CentreOf(FirstHomeOrFoundingSite());
        Household? best = null;
        bool bestWorn = false;
        Fixed bestDistance = Fixed.Zero;
        for (int i = 0; i < Households.Count; i++)
        {
            Household household = Households[i];
            if (!IsBelowTheChoice(household) || HomeFootprintOf(household) is not Footprint house || !MayRebuild(house))
            {
                continue;
            }

            bool worn = ConditionOf(household) >= Condition.Worn;
            Fixed dx = house.Origin.X - from.X;
            Fixed dy = house.Origin.Y - from.Y;
            Fixed distance = (dx * dx) + (dy * dy);
            if (best is null
                || (worn && !bestWorn)
                || (worn == bestWorn && (distance < bestDistance || (distance == bestDistance && household.Id < best.Id))))
            {
                best = household;
                bestWorn = worn;
                bestDistance = distance;
            }
        }

        if (best is not null)
        {
            RaiseARebuild(best, HomeFootprintOf(best)!.Value);
        }
    }

    /// <summary>
    /// Whether a house may take a rebuild now: not coming down, and not half-mended — a repair nobody has started is
    /// called off for the rebuild, one under way is let finish.
    /// </summary>
    private bool MayRebuild(Footprint house)
    {
        GridPos tile = house.Origin.ToTile();
        if (DemolitionSiteAt(tile) is not null)
        {
            return false;
        }

        return RepairSiteAt(tile) is not Workplace mending || !HasBeenStarted(mending.Construction!);
    }

    /// <summary>The first standing builder's hut, by id — where "nearest" is measured from.</summary>
    private Point? BuildersHutPosition()
    {
        for (int i = 0; i < Workplaces.Count; i++)
        {
            if (Workplaces[i].Kind == JobKind.Builder && !Workplaces[i].IsSite)
            {
                return Workplaces[i].Position;
            }
        }

        return null;
    }

    /// <summary>
    /// Mark the house to be rebuilt as the chosen tier where it stands: the row's whole recipe, no fence (the fence is
    /// kept), on the house's own footprint. An untouched repair on it is called off — the rebuild mends it.
    /// </summary>
    private void RaiseARebuild(Household household, Footprint house)
    {
        if (RepairSiteAt(house.Origin.ToTile()) is Workplace mending)
        {
            RetireWorkplace(mending);
        }

        BuildingKind to = HomesBuiltAs;
        string becomes = WithArticle(BuildingsCatalog.NameOf(to));
        string name = $"the {household.Name} household's house, rebuilt as {becomes}";
        RaiseSiteFor(to, house.Origin, name, PricedForTheVillage(BuildingRecipe.For(to, Config)), forHouseholdId: 0, facing: house.Facing,
            rebuildsHome: true); // 7H (`materials.md` call 6): at what the village can pay today

        // ⭐ The rebuild's start, in the log (§7, D722) — the finish says the rest.
        Narrate($"{Capitalised(TheHouseOf(household))} is to be rebuilt as {becomes} where it stands — the family lives in "
            + $"it until the new one is finished. {Clock.SeasonAndYear()}.", LogCategory.Building);
    }

    /// <summary>
    /// A rebuild finished: the house on its tiles is the new row now — raised now, never mended, open — and the family
    /// that lived in the old one the whole time lives in this. The fence, the door and the plot are untouched.
    /// </summary>
    private void FinishARebuild(Workplace site, ConstructionSite plan)
    {
        GridPos tile = site.Tile;
        RetireWorkplace(site);
        if (HouseholdAt(tile) is not Household family)
        {
            Narrate($"{Capitalised(plan.Name)} was finished, but there was no house left to rebuild. {Clock.SeasonAndYear()}.",
                LogCategory.Warning);
            RaiseTheNextRebuild();
            return;
        }

        int burned = WinterFirewoodOf(family);
        string was = TheHouseOf(family);
        StandingChanged();
        SetHomeKind(family, plan.Kind);
        if (BuiltWithItsHearth(plan.Kind))
        {
            family.BrickHearth = false; // §13.2: a house built of bricks has its own hearth (the manor)
        }
        family.HomeRaisedAtTick = Tick;
        family.HomeRepairedAtTick = 0;
        family.HomeClosed = false;

        // ⭐ By its new name (§4.8, D722): "…is rebuilt as Ashford Manor — it burns 5 firewood a winter where the old one
        // burned 24." A row with no name is said with its article.
        Narrate($"{Capitalised(was)} is rebuilt as {HouseNameOf(family) ?? WithArticle(BuildingsCatalog.NameOf(plan.Kind))} — "
            + $"it burns {WinterFirewoodOf(family)} firewood a winter where the old one burned {burned}. {Clock.SeasonAndYear()}.",
            LogCategory.Building);
        RaiseTheNextRebuild();
    }

    /// <summary>
    /// The season's walk found this house worn: if it stands below the choice and no rebuild is under way elsewhere, it is
    /// rebuilt rather than mended — so a ruin under <i>Cottage</i> comes back a cottage (§4.5). False to mend it as usual.
    /// </summary>
    private bool RebuildsInsteadOfMending(Household household, Footprint house)
    {
        if (!IsBelowTheChoice(household))
        {
            return false;
        }

        if (StandingRebuild() is Workplace standing)
        {
            // Its own rebuild is its mending; somebody else's means this one is mended as it is, and rebuilt in its turn.
            return standing.Footprint.Covers(house.Origin.ToTile());
        }

        if (!_raiseRepairs || !MayRebuild(house))
        {
            return false;
        }

        RaiseARebuild(household, house);
        return true;
    }

    /// <summary>
    /// A site that stands on the building it works on — a repair, a house's rebuild, or a chapel's as a church (7B) — so it waits
    /// on no clearing, is no second shape on the ground and has no door of its own (D555, D721).
    /// </summary>
    internal static bool StandsOnABuilding(Workplace workplace) =>
        workplace.Construction is { Repairing: true } or { RebuildsHome: true } or { RebuildsChapel: true };
}
