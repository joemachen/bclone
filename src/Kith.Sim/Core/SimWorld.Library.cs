using Kith.Sim.Config;
using Kith.Sim.Logging;
using Kith.Sim.World;

namespace Kith.Sim.Core;

/// <summary>
/// ⭐ The library's borrowing (`specs/library-borrowing.md`, D864–D865): which library a home is near enough to, whether a
/// household is writing to kin, and what the library's card says. One copy each, read by the walk's offer and the card —
/// the tavern's shape (`SimWorld.Tavern.cs`, D843).
/// </summary>
public sealed partial class SimWorld
{
    /// <summary>
    /// A library shelf's second line (D397): what the technique is worth to its own trade, who worked it out and when —
    /// <i>"+15 % to hunting · Agward, Year 27"</i>. The trade is the skill the row names, found by id (D966).
    /// </summary>
    /// <remarks>
    /// Joe: <i>"Tended patches — discovered by Amos in Year 58. +15% buff to X."</i> The benefit is the row's own
    /// <c>yield_bonus_percent</c>; the finder and the year are the record's (history, unhashed — D258). Here rather than on the
    /// card so a guard can read it: the card's own copy looked the skill up by place and named the trade next door (D966).
    /// </remarks>
    public string ShelfLine(TechniqueRow row, LibraryRecord record)
    {
        ArgumentNullException.ThrowIfNull(row);
        string trade = Config.SkillWithId(row.Skill)?.Name ?? "its trade";

        // ⭐ AND WHAT IT IS WORTH, WHATEVER IT GIVES (D966): a yield bonus is "+15 % to hunting"; the techniques whose gift is
        // not yield read "+0 %" until D966 — tempering's tools, the standing crop, the old remedies — so each says its own.
        var gifts = new List<string>();
        if (row.YieldBonusPercent != 0)
        {
            gifts.Add($"+{row.YieldBonusPercent}% to {trade}");
        }

        if (row.ToolUsesBonusPercent != 0)
        {
            gifts.Add($"{trade} — tools last {row.ToolUsesBonusPercent}% longer");
        }

        if (row.StandsIntoWinterDays != 0)
        {
            gifts.Add($"{trade} — a crop stands {row.StandsIntoWinterDays} days into winter");
        }

        if (row.TendedDaysLeftPercent != 0)
        {
            gifts.Add($"{trade} — a tended fever keeps {row.TendedDaysLeftPercent}% of its days left");
        }

        // ⭐ AND THE TWO 7E/7F GIFTS (the screens review, finding 13, D1286): Trapping's shelf read "hunting · Holdyl, Year 28"
        // beside "+15 % to hunting" — its gift unsaid.
        if (row.Traps)
        {
            gifts.Add($"{trade} — snares set by the fields");
        }

        if (row.BirthsSoonerPercent != 0)
        {
            gifts.Add($"{trade} — a herd breeds {row.BirthsSoonerPercent}% sooner");
        }

        // ⭐ A technique that teaches a building says which (D1286 — the guard's second silent shelf: *setting cobbles*).
        if (row.Unlocks is BuildingKind taught && BuildingsCatalog[taught] is BuildingRow building)
        {
            gifts.Add($"{trade} — teaches the {building.Name}");
        }

        string worth = gifts.Count == 0 ? trade : string.Join("; ", gifts);
        return record.FoundBy.Length > 0 ? $"{worth} · {record.FoundBy}, Year {record.FoundInYear}" : worth;
    }

    /// <summary>
    /// ⭐ The letters switch (Joe's addition 2, D865) — the Nomads switch's shape: on, households near a library write to kin;
    /// off, nobody fetches paper and no kin come. The village's own, started from <c>letters_enabled</c>, saved, hashed only
    /// when off; a toggle on every library's card.
    /// </summary>
    public bool LettersEnabled { get; set; } = true;

    /// <summary>The library standing on this tile — an errand's fixed destination — or null.</summary>
    public Library? LibraryAt(GridPos tile)
    {
        for (int i = 0; i < Libraries.Count; i++)
        {
            if (Libraries[i].Tile == tile)
            {
                return Libraries[i];
            }
        }

        return null;
    }

    /// <summary>
    /// The nearest open library within <c>library_reach_tiles</c> of this household's home by the one cost field, or null (no
    /// home, no library, none near enough). Ties go to the first in the list (D15).
    /// </summary>
    public Library? LibraryWithinReachOf(Household household)
    {
        ArgumentNullException.ThrowIfNull(household);
        if (household.HomeTile is not GridPos home)
        {
            return null;
        }

        Library? best = null;
        int bestCost = int.MaxValue;
        for (int i = 0; i < Libraries.Count; i++)
        {
            Library library = Libraries[i];
            if (library.Closed)
            {
                continue;
            }

            int cost = WalkToTheLibrary(home, library);
            if (cost < bestCost)
            {
                best = library;
                bestCost = cost;
            }
        }

        return best;
    }

    /// <summary>
    /// The walk from a home to a library in the one cost field, or <see cref="int.MaxValue"/> beyond <c>library_reach_tiles</c> or
    /// not walkable at all — <b>the one copy of "within reach"</b>, asked by the offer and the card alike.
    /// </summary>
    private int WalkToTheLibrary(GridPos home, Library library)
    {
        int cost = TravelCost.Cost(home, library.Tile);
        return cost != TravelCostField.Unreachable && cost <= Config.LibraryReachTiles * TravelCostField.BaseTileCost
            ? cost
            : int.MaxValue;
    }

    /// <summary>
    /// Whether a household is writing to kin (§5.2): letters on, a spare bed (Joe's cap), no answer standing, and its generation
    /// open — no kin come within <c>letters_generation_years</c> (call 2A).
    /// </summary>
    public bool HouseholdIsWriting(Household household)
    {
        ArgumentNullException.ThrowIfNull(household);
        return LettersEnabled && HasASpareBed(household) && !household.AnswerWaiting && TheGenerationIsOpen(household);
    }

    /// <summary>
    /// Whether a lived-in home has a bed nobody sleeps in — Joe's cap, kin need a bed; <c>HouseholdCapacity</c> is the birth
    /// gate's own question.
    /// </summary>
    public bool HasASpareBed(Household household)
    {
        ArgumentNullException.ThrowIfNull(household);
        int living = LivingMembersOf(household);
        return household.HasHome && living > 0 && living < VillageEconomy.HouseholdCapacity(household.HomeKind, Config);
    }

    /// <summary>
    /// ⭐ The birth gate's food half, asked of kin as of a child (Joe's call 4A, D865): the village holds a birth's food and last
    /// year's harvest fed one more. The same two questions `HouseholdSystem`'s birth gate asks, by the same two doors.
    /// </summary>
    public bool TheVillageHasFoodToSpare() =>
        FoodTheVillageHolds() >= FoodABirthNeeds(Population) && TheHarvestFeedsOneMore();

    /// <summary>The year this family may next be answered — <c>letters_generation_years</c> after its kin came — or 0 if none has.</summary>
    public int KinMayComeAgainFrom(Household household)
    {
        ArgumentNullException.ThrowIfNull(household);
        Villager? kin = household.KinId == 0 ? null : FindVillager(household.KinId);
        return kin is null ? 0 : SimClock.FromTick(kin.ArrivedAtTick, Config).Year + Config.LettersGenerationYears;
    }

    private bool TheGenerationIsOpen(Household household) =>
        household.KinId == 0 || Clock.Year >= KinMayComeAgainFrom(household);

    /// <summary>The letter this family's kin answer on (§5.2) — <c>[1, letters_answered_within]</c>, a fresh hash a generation.</summary>
    public int AnsweringLetter(Household household)
    {
        ArgumentNullException.ThrowIfNull(household);
        return NameHash.AnsweringLetter(Seed, household.Id, household.KinAnswered, Config.LettersAnsweredWithin);
    }

    /// <summary>
    /// What a standing answer waits on, in the card's words — <i>a bed</i>, then <i>food to spare</i>, else <i>the season's
    /// turn</i> — or null with none standing. Asked when wanted, never stored (D335).
    /// </summary>
    public string? WhatTheAnswerWaitsOn(Household household)
    {
        ArgumentNullException.ThrowIfNull(household);
        return !household.AnswerWaiting ? null
            : !HasASpareBed(household) ? "a bed"
            : !TheVillageHasFoodToSpare() ? "food to spare"
            : "the season's turn";
    }

    /// <summary>
    /// ⭐ The household card's letters line (§5.4): who came and when kin may come again; an answer standing, and on what; the
    /// letters written so far; letters off — or null when the household has nothing to say of letters. Derived, never stored.
    /// </summary>
    public string? SayTheHouseholdsLetters(Household household)
    {
        ArgumentNullException.ThrowIfNull(household);
        if (household.KinId != 0 && !TheGenerationIsOpen(household) && FindVillager(household.KinId) is Villager kin)
        {
            Villager? writer = household.LetterWriterId == 0 ? null : FindVillager(household.LetterWriterId);
            string at = writer is null ? "at a letter from home" : $"at {writer.Name}'s letter";
            return $"{kin.Name} came up the valley in Year {SimClock.FromTick(kin.ArrivedAtTick, Config).Year}, {at}; kin may "
                + $"come again from Year {KinMayComeAgainFrom(household)}.";
        }

        if (!LettersEnabled)
        {
            return household.LettersWritten > 0 || household.AnswerWaiting
                ? "Letters to kin are off in the village — nobody writes, and nobody comes."
                : null;
        }

        if (household.AnswerWaiting)
        {
            return WhatTheAnswerWaitsOn(household) switch
            {
                "a bed" => "A letter came back from kin in the lowlands — they will come when there is a bed in the house.",
                "food to spare" => "A letter came back from kin in the lowlands — they will come when the village has food to spare.",
                _ => "A letter came back from kin in the lowlands — they come at the season's turn.",
            };
        }

        int letters = household.LettersWritten;
        return letters == 0 ? null : $"Writing to kin in the lowlands — {letters} {(letters == 1 ? "letter" : "letters")} so far.";
    }

    /// <summary>
    /// The person card's line for kin come by letter (§5.3a, Joe's addition 1) — <i>"Came up the valley in Year 43, at a letter
    /// from the Hayward household — kin of theirs."</i> — or null for everybody else. The household's name as it is now.
    /// </summary>
    public string? SayWhoseKin(Villager villager)
    {
        ArgumentNullException.ThrowIfNull(villager);
        return villager.CameByLetterOf == 0 || FindHousehold(villager.CameByLetterOf) is not Household household
            ? null
            : $"Came up the valley in Year {SimClock.FromTick(villager.ArrivedAtTick, Config).Year}, at a letter from the "
                + $"{household.Name} household — kin of theirs.";
    }

    /// <summary>
    /// ⭐ The letter, written at the writer's own door (§5.1–§5.2): the household's count rises, the generation's first is said
    /// once, and on the answering letter kin come — or the answer stands, said once. Paper brought home after the house stopped
    /// writing (letters off, an answer standing, kin come meanwhile) is put away uncounted. ⚠️ The bed is <b>not</b> asked here:
    /// the paper was fetched with one, and a child born before the letter is written is exactly the answer the bed holds.
    /// </summary>
    internal void WriteALetter(Villager writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        writer.CarryingPaper = false;
        Household household = HouseholdOf(writer);
        if (!LettersEnabled || household.AnswerWaiting || !TheGenerationIsOpen(household))
        {
            return;
        }

        household.LettersWritten++;
        if (household.LettersWritten == 1)
        {
            Narrate($"{writer.FullName} wrote to kin in the lowlands. {Clock.SeasonAndYear()}.", LogCategory.Life);
        }

        if (household.LettersWritten < AnsweringLetter(household))
        {
            return;
        }

        household.LetterWriterId = writer.Id;
        if (TryToBringTheKin(household))
        {
            return;
        }

        // ⭐ SAID ONCE (§5.2): the card carries what it waits on from here, and kin come at the first season's turn both hold.
        household.AnswerWaiting = true;
        string when = HasASpareBed(household) ? "the village has food to spare" : "there is a bed in the house";
        Narrate($"A letter came back for the {household.Name} household: kin will come when {when}. {Clock.SeasonAndYear()}.",
            LogCategory.Life);
    }

    /// <summary>On a season's turn, every standing answer is asked again (§5.2). Called by <c>CivicSystem</c> every tick; returns at once off the turn.</summary>
    internal void AnswerTheWaitingLettersAtTheTurn()
    {
        if (Tick == 0UL || Tick % (ulong)Config.TicksPerSeason != 0UL)
        {
            return;
        }

        HonourTheWaitingAnswers();
    }

    /// <summary>Kin come to every household whose answer stands and whose bed and village's food now hold — letters off, none.</summary>
    internal void HonourTheWaitingAnswers()
    {
        if (!LettersEnabled)
        {
            return;
        }

        for (int i = 0; i < Households.Count; i++)
        {
            Household household = Households[i];
            if (household.AnswerWaiting && TryToBringTheKin(household))
            {
                household.AnswerWaiting = false;
            }
        }
    }

    /// <summary>
    /// ⭐ Kin come (§5.3), if there is a bed and the village has food to spare: one unmarried adult of 18–30, a surname of their own
    /// from the lowlands, a first name, lifespan and rhythm by the nomads' hashes keyed clear of theirs, generation 1, new to the
    /// valley, at the door — carrying the nomads' food into the larder by the ledger's own door (<c>FoodEverBroughtIn</c>).
    /// </summary>
    private bool TryToBringTheKin(Household household)
    {
        if (!HasASpareBed(household) || !TheVillageHasFoodToSpare())
        {
            return false;
        }

        SimConfig c = Config;
        int key = 3_000_000 + (household.Id * 64) + (household.KinAnswered % 64);
        int id = NextVillagerId();
        int age = NameHash.NomadAge(Seed, key, 18, 30);
        var kin = new Villager
        {
            Id = id,
            Name = NomadNameFor(key, new HashSet<string>(StringComparer.Ordinal)),
            Surname = SurnameNobodyCarries(key, new HashSet<string>(StringComparer.Ordinal)),
            LifespanYears = NameHash.NomadLifespan(Seed, key, c.LifespanYearsBase, c.LifespanYearsVariance),
            Rhythm = c.SeededRhythm ? NameHash.NomadRhythm(Seed, key, c.TicksPerDay) : 0,
            Carried = NewStockpile(),
            Hunger = c.SeededRhythm && c.EatThreshold > 0 ? NameHash.MealPhase(Seed, id, c.EatThreshold) : 0,
            Position = Point.CentreOf(household.HomeTile!.Value),
            HouseholdId = household.Id,
            BirthTick = (long)Tick - ((long)age * c.TicksPerYear) - NameHash.BirthdayOffset(Seed, id, c.TicksPerYear),
            AgeYears = age,
            LifeStage = LifeStage.Adult,
            Founder = false,
            ArrivedAtTick = Tick,
            CameByLetterOf = household.Id,
        };

        household.AddMember(id);
        Villagers.Add(kin);
        FoodEverBroughtIn += household.Stockpile.Receive(Goods.Produce, c.NomadsFoodEach);
        household.KinId = id;
        household.KinAnswered++;
        household.LettersWritten = 0;

        Villager? writer = household.LetterWriterId == 0 ? null : FindVillager(household.LetterWriterId);
        string whose = writer is null ? "at a letter from home" : $"at {writer.Name}'s letter";
        Narrate($"{kin.FullName} has come up the valley to live with the {household.Name} household, {whose}. "
            + $"{Clock.SeasonAndYear()}.", LogCategory.Life);
        return true;
    }

    /// <summary>
    /// ⭐ The library's card sentence (§5.4, D843's lesson; Joe's addition, D865): whether letters are off, the library fallen in,
    /// how many lived-in homes are within reach, and how many of them are writing with how many letters out. Counted when asked,
    /// never stored (D335). <c>Working</c> is false when nobody can borrow.
    /// </summary>
    public (bool Working, string Sentence) SayTheLibrary(Library library)
    {
        ArgumentNullException.ThrowIfNull(library);
        if (!LettersEnabled)
        {
            return (false, "Letters to kin are off — nobody writes, and nobody comes.");
        }

        if (library.Closed)
        {
            return (false, "It has fallen in — nobody borrows until the builders mend it.");
        }

        int reach = Config.LibraryReachTiles;
        int within = 0, homes = 0, writing = 0, letters = 0, onABed = 0, onFood = 0, came = 0;
        for (int i = 0; i < Households.Count; i++)
        {
            Household household = Households[i];
            if (household.HomeTile is not GridPos home || LivingMembersOf(household) == 0)
            {
                continue;
            }

            homes++;
            if (WalkToTheLibrary(home, library) == int.MaxValue)
            {
                continue;
            }

            within++;
            if (household.KinId != 0)
            {
                came++;
            }

            if (household.AnswerWaiting)
            {
                // ⭐ JOE'S ADDITION (D865): the answers waiting, and on what — a bed first, as the answer asks.
                if (!HasASpareBed(household))
                {
                    onABed++;
                }
                else
                {
                    onFood++;
                }
            }
            else if (household.LettersWritten > 0)
            {
                writing++;
                letters += household.LettersWritten;
            }
        }

        if (within == 0)
        {
            return (false, $"No home is within a {reach}-tile walk, so nobody comes to borrow. A library draws the homes around "
                + "it: build it near them.");
        }

        string lends = within == homes
            ? $"Lends paper to every home — all are within a {reach}-tile walk"
            : $"Lends paper to {within} of {homes} homes within a {reach}-tile walk";
        var parts = new List<string>();
        if (writing > 0)
        {
            parts.Add($"{writing} {(writing == 1 ? "is" : "are")} writing to kin, {letters} {(letters == 1 ? "letter" : "letters")} "
                + (onABed + onFood + came == 0 ? "out, none answered yet" : "out"));
        }

        if (onABed > 0)
        {
            parts.Add($"{onABed} {(onABed == 1 ? "answer waits" : "answers wait")} on a bed");
        }

        if (onFood > 0)
        {
            parts.Add($"{onFood} {(onFood == 1 ? "answer waits" : "answers wait")} on food to spare");
        }

        if (came > 0)
        {
            parts.Add($"kin have come to {came} {(came == 1 ? "home" : "homes")}");
        }

        return (true, parts.Count == 0 ? lends + "." : $"{lends} — {string.Join(", ", parts)}.");
    }

    /// <summary>
    /// Write a technique down, if there is a shelf for it. Returns the library that took it.
    /// </summary>
    /// <remarks>
    /// <b>⭐ THE FIRST LIBRARY WITH ROOM, IN PLACEMENT ORDER</b> — stated so it cannot become an
    /// unordered tie (D15). It matters more than it looks: **which building holds a record is what
    /// a later slice's fire will take**, so *"whichever happened to be first in memory"* would make
    /// a fire's outcome unreproducible from the seed.
    /// </remarks>
    internal Library? WriteDown(int techniqueId, string foundBy)
    {
        for (int i = 0; i < Libraries.Count; i++)
        {
            // A library that has fallen in takes no record and gives none (`building-condition.md §4.5`).
            if (!Libraries[i].Closed && Libraries[i].HasRoom)
            {
                Libraries[i].Records.Add(new LibraryRecord(techniqueId, foundBy, Clock.Year));
                return Libraries[i];
            }
        }

        return null;
    }

    /// <summary>Pull down a library, and lose whatever was written in it.</summary>
    /// <remarks>
    /// <para>
    /// <b>⭐ THIS IS WHAT KEEPS `Established` FROM BEING A RATCHET IN THIS SLICE.</b> Fire is not in
    /// this phase (`phase-4-the-tech-tree.md §3`), so **demolition is the only way a record can be
    /// lost** — and without it, everything written down would be permanent and §11's *"the
    /// collections become a ratchet"* failure mode would arrive by the back door. A technique whose
    /// record is gone falls back to being worth exactly as many living knowers as it has.
    /// </para>
    /// <para>
    /// <b>⛔ It warns by saying what is being destroyed</b>, the way demolishing a full store does
    /// — the player is told what they are about to forget, not merely that a building is going.
    /// </para>
    /// </remarks>
    public void Demolish(Library library)
    {
        ChangedOutsideTheTick();
        ArgumentNullException.ThrowIfNull(library);

        StandingChanged();
        if (!Libraries.Remove(library))
        {
            throw new ArgumentException($"{library.Name} is not standing.", nameof(library));
        }

        ForgetTheRoofAt(library.Position.ToTile()); // 7H: the roof comes down with it

        if (library.Records.Count == 0)
        {
            Narrate($"{Capitalised(library.Name)} was pulled down. Nothing was written in it. "
                + $"{Clock.SeasonAndYear()}.", LogCategory.Discovery);
            return;
        }

        var lost = new System.Text.StringBuilder();
        for (int i = 0; i < library.Records.Count; i++)
        {
            if (i > 0)
            {
                lost.Append(i == library.Records.Count - 1 ? " and " : ", ");
            }

            lost.Append(TechniquesCatalog[library.Records[i].TechniqueId].Name);
        }

        Narrate($"{Capitalised(library.Name)} was pulled down, and with it the village's record "
            + $"of {lost}. {Clock.SeasonAndYear()}.", LogCategory.Discovery);
    }

    /// <summary>Whether a technique is written down anywhere that still stands.</summary>
    public bool IsWrittenDown(int techniqueId)
    {
        for (int i = 0; i < Libraries.Count; i++)
        {
            if (!Libraries[i].Closed && Libraries[i].Holds(techniqueId))
            {
                return true;
            }
        }

        return false;
    }
}
