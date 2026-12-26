using System.Text.Json.Nodes;
using Kith.Sim.Logging;
using Kith.Sim.Persistence;
using Kith.Sim.World;

namespace Kith.Sim.Core;

/// <summary>
/// The nomads — bands that knock and settle the same tick (`specs/nomads.md`, D563–D564, D572).
/// </summary>
/// <remarks>
/// <para>
/// <b>⭐ A knock is a hash of the seed and the count of bands, never a draw</b> (§4.1): the year of the first
/// knock is <c>nomads_first_year_floor</c> plus a hashed share of its spread, and every later one is the
/// last plus a floor and a spread — a shorter floor once the town hall stands (Joe, D563: <em>the hall widens
/// them</em>). Nothing in this file touches <see cref="SimWorld.Rng"/>, so a village that sends every band
/// away keeps the stream it had.
/// </para>
/// <para>
/// <b>⛔ The switch is the permission (Joe, D572).</b> D565 stored a waiting band with a card and two buttons; the
/// buttons sat in a fold nobody opened and the band moved on unanswered. Now a band that knocks while
/// <see cref="NomadsEnabled"/> is on <b>settles that tick</b>, and the moment that says so is verb-free as every
/// moment is (`Moment.cs`). Nothing waits, nothing is stored: a band is derived at the knock and gone into the
/// roster by the end of it.
/// </para>
/// <para>
/// <b>⭐ Unless they walk in (D1101, <c>nomads_walk_in</c>, on in the shipped data):</b> Joe, 2026-12-06 — <em>"i want them to walk
/// to the center and wave at the camera or something until the player acknowledges their arrival"</em>. Then the band is kept,
/// <see cref="BandComing"/>, from the knock until it settles: walking in from the cheapest edge at a villager's pace, then standing
/// at the camp until greeted (<see cref="WelcomeTheBand"/>) or the season turns. It is saved and hashed while it is kept.
/// </para>
/// </remarks>
public sealed partial class SimWorld
{
    /// <summary>How many bands have ever knocked — the key the next knock's year is hashed on. Hashed sparsely, saved.</summary>
    public int BandsEverKnocked { get; internal set; }

    /// <summary>
    /// ⭐ The Nomads switch (Joe, D568; D570; the permission itself since D572). On: a band that knocks settles that
    /// tick. Off: no band knocks and an empty valley is never found again (<see cref="RefoundIfTheValleyHasWaited"/>).
    /// Back on with a knock year already past, the band comes on the next year's turn — the door was shut, they were on
    /// the road. <b>The village's own</b>, in the share-out switch's shape: hashed only when off, saved, started from
    /// <c>nomads_enabled</c> (the new-game screen's row); a tick on the villagers bar — never a setting
    /// (`settings-persistence.md §3`).
    /// </summary>
    public bool NomadsEnabled { get; set; } = true;

    /// <summary>
    /// The year of the next knock once a band has come and gone, or 0 before the first (whose year is
    /// <see cref="FirstKnockYear"/>, derived — so a village nobody has knocked on hashes as it did). Hashed sparsely, saved.
    /// </summary>
    public int NextKnockYear { get; internal set; }

    /// <summary>
    /// ⭐ The band walking in, or standing at the camp waiting to be greeted (D1101, <c>nomads_walk_in</c>); null while none is.
    /// Saved and hashed. Set by the knock; public so the view's probe can pose one and take it back (the dry year's way).
    /// </summary>
    public BandOnTheRoad? BandComing { get; set; }

    /// <summary>Whether a band stands at the camp now, in and not yet settled — what the view draws waving.</summary>
    public bool BandWaiting => BandComing is BandOnTheRoad band && Tick >= band.InAt;

    /// <summary>
    /// ⭐ The player greets the band (D1101, call N1: a click on one of them, or the strip's chip). They settle on the first tick
    /// they are both greeted and in — so a band greeted on the road settles as it reaches the camp. Returns whether there was a
    /// band not yet greeted. Settled inside the tick, never here, so the roster changes where every other arrival does.
    /// </summary>
    public bool WelcomeTheBand()
    {
        ChangedOutsideTheTick();
        if (BandComing is not BandOnTheRoad band || band.Welcomed)
        {
            return false;
        }

        band.Welcomed = true;
        if (Logs(LogLevel.Info))
        {
            Log(LogLevel.Info, "nomads", $"The player greeted {band.Band.FamilyNames} ({(Tick >= band.InAt ? "at the camp" : "on the road")}).");
        }

        // ⭐ IN AT THE CAMP, THEY SETTLE THE MOMENT THEY ARE GREETED (D1223, Joe's walk: *"the click interaction on the speech
        // bubble seems to lag? and it should also be interactive/accessible when the game is paused"*). The greeting waited for
        // the next tick to settle them — over a second at 1× (0.75 ticks a second), and never while paused, so a click on the
        // bubble did nothing the player could see. Greeted on the road, they still settle as they come in.
        if (Tick >= band.InAt)
        {
            BandComing = null;
            SettleAndTell(band.Band, walkedIn: true);
        }

        return true;
    }

    /// <summary>
    /// The tile on the valley's edge that the one cost field reaches most cheaply from <paramref name="camp"/> — where a band sets
    /// out from (D1101), and where the view walks a re-founding or a household leaving (D573, 5b). Null when no edge tile reaches it
    /// (an island). Ties go to the first in a fixed sweep: the top row, the bottom row, then the two sides. Moved here from the view
    /// (D1101) — the sim's walk and the view's are one rule.
    /// </summary>
    public GridPos? EdgeNearest(GridPos camp)
    {
        int maxX = Map.MinX + Map.Width - 1;
        int maxY = Map.MinY + Map.Height - 1;
        GridPos? best = null;
        int cheapest = TravelCostField.Unreachable;

        for (int x = Map.MinX; x <= maxX; x++)
        {
            Consider(new GridPos(x, Map.MinY));
            Consider(new GridPos(x, maxY));
        }

        for (int y = Map.MinY + 1; y < maxY; y++)
        {
            Consider(new GridPos(Map.MinX, y));
            Consider(new GridPos(maxX, y));
        }

        return best;

        void Consider(GridPos edge)
        {
            if (!TerrainRules.IsPassable(Map.TerrainAt(edge)))
            {
                return;
            }

            int cost = TravelCost.Cost(edge, camp);
            if (cost != TravelCostField.Unreachable && cost < cheapest)
            {
                cheapest = cost;
                best = edge;
            }
        }
    }

    /// <summary>Where a band camps — the cart while it stands, else the founding site's centre.</summary>
    public Point BandCamp => TheCart?.Position ?? Point.CentreOf(Map.FoundingSite);

    /// <summary>
    /// Where the band camps, in the village's own words — <i>by the cart</i> while it stands, else <i>at the founding
    /// site</i> (D569; Joe, D568: <i>"what is 'the pile' in the travellers arrival message?"</i>). Derived from
    /// <see cref="BandCamp"/>'s rule, never stored.
    /// </summary>
    public string WhereTheBandCamps => TheCart is not null ? "by the cart" : "at the founding site";

    /// <summary>The year the first band knocks for this seed — the floor plus a hashed share of the spread; 0 = never.</summary>
    public int FirstKnockYear() =>
        Config.NomadsFirstYearFloor <= 0
            ? 0
            : Config.NomadsFirstYearFloor + NameHash.KnockOffset(Seed, 0, Config.NomadsFirstYearSpread);

    /// <summary>
    /// The year the band after band number <paramref name="bandsSoFar"/> knocks, counted from
    /// <paramref name="fromYear"/>: the between-floor (the hall's shorter one while it stands) plus a hashed share
    /// of the between-spread.
    /// </summary>
    public int NextKnockYearAfter(int fromYear, int bandsSoFar)
    {
        int floor = TownHall is null ? Config.NomadsYearsBetweenFloor : Config.NomadsHallYearsBetweenFloor;

        // ⭐ Word on the roads (W12, `specs/gifts.md §5.2`): while a monument stands, bands come at the Rock's shorter floor.
        if (AMonumentStands)
        {
            floor = Math.Min(floor, Config.NomadsRockYearsBetweenFloor);
        }
        return fromYear + Math.Max(1, floor) + NameHash.KnockOffset(Seed, bandsSoFar, Config.NomadsYearsBetweenSpread);
    }

    /// <summary>
    /// On the spring turn of the knock's year, with somebody alive and the switch on, a band knocks — and settles.
    /// Called by <c>CivicSystem</c> every tick; it returns at once on every tick that is not a spring turn.
    /// </summary>
    internal void KnockIfItIsTime()
    {
        WalkTheBandIn();
        if (BandComing is not null)
        {
            return;
        }

        if (Config.NomadsFirstYearFloor <= 0 || !NomadsEnabled || Tick == 0UL
            || Tick % (ulong)Config.TicksPerYear != 0UL || Population == 0)
        {
            return;
        }

        // The first knock's year is derived, never stored (the hash stays sparse until somebody has knocked);
        // every later one was set when the last band left or settled.
        int due = NextKnockYear == 0 ? FirstKnockYear() : NextKnockYear;
        if (Clock.Year < due)
        {
            return;
        }

        Knock();
    }

    /// <summary>
    /// The band settles: each family becomes a roofless household holding what it carried, and its people are
    /// villagers at the camp from this tick (`nomads.md §4.4`). From here the village does what it already does —
    /// the roofless queue sites their houses, or they sleep in the open. Returns whether their coming taught the
    /// village to bridge water — said in the nomads' moment, not a second one (D576).
    /// </summary>
    private bool Settle(NomadBand band, bool walkedIn)
    {
        bool knewHowToBridge = IsUnlocked(BuildingKind.Bridge);
        int nextVillager = NextVillagerId();
        int nextHousehold = NextHouseholdId();

        foreach (NomadFamily family in band.Families)
        {
            var household = new Household
            {
                Id = nextHousehold++,
                Surname = family.Surname,
                Stockpile = NewLarder(),
                DayForAChild = NameHash.DayForAChild(Seed, nextHousehold - 1, Config.DaysPerSeason * 4),
                HomePosition = null,
            };

            // What they carried, between them: received, not produced here (Stockpile.Receive) — and the village's
            // ledger sees it come in by its own door (`FoodEverBroughtIn`, D572), or the conservation guard would
            // see food appear from nowhere.
            int carried = family.People.Count * Config.NomadsFoodEach;
            household.Stockpile.Receive(Goods.Produce, carried);
            FoodEverBroughtIn += carried;
            Households.Add(household);

            Villager? firstAdult = null;
            foreach (NomadPerson person in family.People)
            {
                int id = nextVillager++;
                var villager = new Villager
                {
                    Id = id,
                    Name = person.Name,
                    Surname = household.Surname,
                    LifespanYears = person.LifespanYears,
                    Rhythm = person.Rhythm,
                    Carried = NewStockpile(),

                    // Their place on the meal's cycle, as a child born here gets one (D529) — never a draw.
                    Hunger = Config.SeededRhythm && Config.EatThreshold > 0 ? NameHash.MealPhase(Seed, id, Config.EatThreshold) : 0,
                    Position = BandCamp,
                    HouseholdId = household.Id,

                    // A birthday of their own, their age back from today (D468's shape for a founder).
                    BirthTick = (long)Tick - ((long)person.AgeYears * Config.TicksPerYear)
                        - NameHash.BirthdayOffset(Seed, id, Config.TicksPerYear),
                    AgeYears = person.AgeYears,
                    LifeStage = person.Adult ? LifeStage.Adult : LifeStage.Child,
                    Founder = false,
                    ArrivedAtTick = Tick,
                    WalkedIn = walkedIn,
                };

                if (person.TradeSkillId != 0)
                {
                    // A journeyman, three quarters of the way, for the founding's reason (`GiveTheFoundersTheirTrades`).
                    SkillRow? row = null;
                    for (int i = 0; i < Config.Skills.Count; i++)
                    {
                        if (Config.Skills[i].Id == person.TradeSkillId)
                        {
                            row = Config.Skills[i];
                        }
                    }

                    if (row is not null)
                    {
                        SkillProgress progress = villager.ProgressIn(row.Id);
                        progress.Work = Config.MasteryWorkFor(row) * 3 / 4;
                        progress.Ticks = Config.MasteryYearsFor(row) * Config.TicksPerYear * 3 / 4;
                    }
                }

                household.AddMember(villager.Id);
                Villagers.Add(villager);

                // ⛔ THE TWO ADULTS ARE A COUPLE, as the founding pairs its founders — unpaired, they would
                // pair across the band on this very tick and take over a dead household whole (D564's trap).
                if (person.Adult)
                {
                    if (firstAdult is null)
                    {
                        firstAdult = villager;
                    }
                    else if (firstAdult.PartnerId == 0)
                    {
                        firstAdult.PartnerId = villager.Id;
                        villager.PartnerId = firstAdult.Id;
                    }
                }
            }
        }

        Narrate(
            $"{Titled(band.FamilyNames)} have settled — {band.People} more souls, and no roof yet. {Clock.SeasonAndYear()}.",
            LogCategory.Life);

        // Arrivals count toward the most the village has ever held, which the wooden bridge is learned by (D546).
        // ⭐ Not `NoticeTheVillageSize`: its stop and the nomads' popped up together (Joe, D576) — and a band is what
        // carries the village past the number in nearly every village that reaches it — so the knock says it.
        return LearnedToBridgeJustNow(knewHowToBridge);
    }

    private void Knock()
    {
        int population = Population;
        bool hall = TownHall is not null;
        var band = new NomadBand();
        int people = NomadBand.PeopleFor(Config, population, hall);
        int families = NomadBand.FamiliesFor(people, hall);
        int knockIndex = BandsEverKnocked;
        BandsEverKnocked++;

        // Two adults a family, the rest children shared round. The hashes are keyed on the band's own
        // numbers — a million past any villager id — so a nomad's name is as fixed as a founder's and as
        // free of the stream (`NameHash`). One journeyman a band, by hash, of a hashed founding trade.
        int adults = families * 2;
        int children = Math.Max(0, people - adults);
        var taken = new HashSet<string>(StringComparer.Ordinal);
        var surnames = new HashSet<string>(StringComparer.Ordinal);
        int journeyman = (int)(NameHash.Mix(Seed, knockIndex, NameHash.NomadTradeSalt, 0) % (ulong)adults);
        IReadOnlyList<SkillRow> trades = Config.FoundingSkills();
        int trade = trades.Count == 0
            ? 0
            : trades[(int)(NameHash.Mix(Seed, knockIndex, NameHash.NomadTradeSalt, 1) % (ulong)trades.Count)].Id;

        int person = 0;
        for (int f = 0; f < families; f++)
        {
            var family = new NomadFamily { Surname = NomadSurnameFor(knockIndex, f, surnames) };
            surnames.Add(family.Surname);
            int ownChildren = (children / families) + (f < children % families ? 1 : 0);
            for (int m = 0; m < 2 + ownChildren; m++, person++)
            {
                bool adult = m < 2;
                int key = 1_000_000 + (knockIndex * 64) + person;
                family.People.Add(new NomadPerson
                {
                    Name = NomadNameFor(key, taken),
                    AgeYears = adult ? NameHash.NomadAge(Seed, key, 18, 40) : NameHash.NomadAge(Seed, key, 2, 11),
                    Adult = adult,
                    LifespanYears = NameHash.NomadLifespan(Seed, key, Config.LifespanYearsBase, Config.LifespanYearsVariance),
                    Rhythm = Config.SeededRhythm ? NameHash.NomadRhythm(Seed, key, Config.TicksPerDay) : 0,
                    TradeSkillId = adult && (f * 2) + m == journeyman ? trade : 0,
                });
            }

            band.Families.Add(family);
        }

        // ⭐ THEY WALK IN AND WAIT TO BE GREETED (D1101, `nomads_walk_in`): the next knock's year is set from this one, as before,
        // and they settle when greeted or when the season turns (`WalkTheBandIn`).
        if (Config.NomadsWalkIn)
        {
            NextKnockYear = NextKnockYearAfter(Clock.Year, BandsEverKnocked);
            SetTheBandWalking(band);
            return;
        }

        SettleAndTell(band, walkedIn: false);
    }

    /// <summary>
    /// ⭐ At the knock (D1101): the band sets out from the cheapest edge along the sim's own route — never a second travel
    /// system — and reaches the camp after the route's cost at a villager's pace (a tile of plain ground a tick, the cost field's
    /// <see cref="TravelCostField.BaseTileCost"/>). The log says they are coming; nothing stops (call N3: neither pause nor slow).
    /// </summary>
    private void SetTheBandWalking(NomadBand band)
    {
        GridPos camp = BandCamp.ToTile();
        GridPos edge = EdgeNearest(camp) ?? camp;
        int cost = 0;
        if (edge != camp)
        {
            List<GridPos> route = TravelCost.RouteFrom(edge, camp);
            for (int i = 0; i < route.Count; i++)
            {
                cost += TravelCost.CostToEnter(route[i]);
            }
        }

        int ticks = (cost + TravelCostField.BaseTileCost - 1) / TravelCostField.BaseTileCost;
        BandComing = new BandOnTheRoad { Band = band, KnockedAt = Tick, InAt = Tick + (ulong)ticks, Edge = edge, Camp = camp };
        Narrate(
            $"{Titled(band.FamilyNames)}, {band.People} souls, are coming up the valley to make a home here. They will make camp "
            + $"{WhereTheBandCamps} and wait to be greeted. {Clock.SeasonAndYear()}.",
            LogCategory.Life);
    }

    /// <summary>
    /// ⭐ Each tick (D1101): a band in at the camp says so once; it settles on the first tick it is in and greeted — or, ungreeted,
    /// at the next season's turn (call N2: the game never punishes stepping away, and an unattended village must take them in),
    /// or at once if nobody is left alive to greet them.
    /// </summary>
    private void WalkTheBandIn()
    {
        if (BandComing is not BandOnTheRoad band || Tick < band.InAt)
        {
            return;
        }

        bool seasonTurned = Tick > band.InAt && Tick % (ulong)Config.TicksPerSeason == 0UL;
        if (!band.Welcomed && !seasonTurned && Population > 0)
        {
            if (Tick == band.InAt)
            {
                Narrate($"{Titled(band.Band.FamilyNames)} have come {WhereTheBandCamps} and stand waiting to be greeted.", LogCategory.Life);
            }

            return;
        }

        BandComing = null;
        if (!band.Welcomed && Population > 0)
        {
            Narrate($"Nobody came to greet {band.Band.FamilyNames}, and they have set about making a home {WhereTheBandCamps}.", LogCategory.Life);
        }

        SettleAndTell(band.Band, walkedIn: true);
    }

    /// <summary>
    /// The band settles and the moment says so — D572's knock, and since D1101 the end of a band's walk in. The moment stops
    /// (D232: at 4× an arrival that adds people must not slide past unread) and carries no verbs (Moment.cs) — there is nothing
    /// to decide, only something to know.
    /// </summary>
    private void SettleAndTell(NomadBand band, bool walkedIn)
    {
        string where = WhereTheBandCamps;
        bool learnedToBridge = Settle(band, walkedIn);

        // A band can carry the village past a house's number too (`house-tiers.md §4.4`, D721) — said here, one popup (D576).
        (string Said, MomentMark Mark)? learnedHouses = WhatTheBandTaughtOfHouses();
        if (!walkedIn)
        {
            NextKnockYear = NextKnockYearAfter(Clock.Year, BandsEverKnocked);
        }

        // ⭐ TWO SHORT PARAGRAPHS, NOT A WALL (Joe, D577, from a screenshot: *"too verbose … 1-2 sentences only"*): who
        // came and where they sleep; then, only when their coming taught it, the bridge — credited to their road.
        // The food a head went with the wall; the bar carries it.
        string body = $"{Titled(band.FamilyNames)}, {band.People} souls, have come up the valley to make a home here. "
            + (AMonumentStands ? $"Word of the {Monuments[0].Name} brought them. " : string.Empty) // W12: word on the roads
            + $"Until a house is raised for them in the painted land, they sleep in the open {where}. {Clock.SeasonAndYear()}.";
        var marks = new List<MomentMark> { MomentMark.Nomads };
        if (learnedToBridge)
        {
            body += Moment.ParagraphBreak + TheyBroughtTheBridge;
            marks.Add(MomentMark.Bridge);
        }

        // ⭐ A mark for every paragraph (Joe's play note 7, D894: "what image is supposed to be on that empty spot"): the house
        // was the one paragraph with none, and the view drew an empty square for it.
        if (learnedHouses is (string ofHouses, MomentMark house))
        {
            body += Moment.ParagraphBreak + ofHouses;
            marks.Add(house);
        }

        RaiseMoment($"Nomads have settled {where}", body, stops: true, LogCategory.Discovery, marks);
    }

    /// <summary>The band on the road, as the save keeps it (D1101): its ticks, its two tiles, the greeting and who they are.</summary>
    private static JsonObject BandToSave(BandOnTheRoad band) => new()
    {
        ["knocked_at"] = SaveWriter.Hex(band.KnockedAt),
        ["in_at"] = SaveWriter.Hex(band.InAt),
        ["edge"] = SaveWriter.GridPos(band.Edge),
        ["camp"] = SaveWriter.GridPos(band.Camp),
        ["welcomed"] = band.Welcomed,
        ["families"] = new JsonArray(band.Band.Families.Select(f => (JsonNode)new JsonObject
        {
            ["surname"] = f.Surname,
            ["people"] = new JsonArray(f.People.Select(p => (JsonNode)new JsonObject
            {
                ["name"] = p.Name,
                ["age"] = p.AgeYears,
                ["adult"] = p.Adult,
                ["lifespan"] = p.LifespanYears,
                ["rhythm"] = p.Rhythm,
                ["trade"] = p.TradeSkillId,
            }).ToArray()),
        }).ToArray()),
    };

    private static BandOnTheRoad BandFromSave(SaveReader save)
    {
        var band = new NomadBand();
        foreach (SaveReader f in save.Objects("families"))
        {
            var family = new NomadFamily { Surname = f.String("surname") };
            foreach (SaveReader p in f.Objects("people"))
            {
                family.People.Add(new NomadPerson
                {
                    Name = p.String("name"),
                    AgeYears = p.Int("age"),
                    Adult = p.Bool("adult"),
                    LifespanYears = p.Int("lifespan"),
                    Rhythm = p.Int("rhythm"),
                    TradeSkillId = p.Int("trade"),
                });
            }

            band.Families.Add(family);
        }

        return new BandOnTheRoad
        {
            Band = band,
            KnockedAt = save.ULong("knocked_at"),
            InAt = save.ULong("in_at"),
            Edge = save.GridPos("edge"),
            Camp = save.GridPos("camp"),
            Welcomed = save.Bool("welcomed"),
        };
    }

    /// <summary>The bridge, when a band's coming is what teaches it (D576) — said as theirs (Joe, D577).</summary>
    private const string TheyBroughtTheBridge = "On the long road here they learned to lay timber across running water. "
        + "The village can build wooden bridges now, and the far bank is within reach.";

    private string NomadNameFor(int key, HashSet<string> taken)
    {
        IReadOnlyList<string> prefixes = Config.FirstNamePrefixes;
        IReadOnlyList<string> suffixes = Config.FirstNameSuffixes;
        int attempts = prefixes.Count * suffixes.Count;
        for (int attempt = 0; attempt < attempts; attempt++)
        {
            string candidate = NameHash.FirstName(Seed, key, attempt, prefixes, suffixes);
            if (!IsNameInUse(candidate) && !Config.IsABlockedFirstName(candidate) && taken.Add(candidate))
            {
                return candidate;
            }
        }

        return NameHash.FirstName(Seed, key, 0, prefixes, suffixes);
    }

    /// <summary>A surname new to the valley that no other family of this band took, keyed on the band.</summary>
    private string NomadSurnameFor(int knockIndex, int family, HashSet<string> surnames)
    {
        return SurnameNobodyCarries(1_000_000 + (knockIndex * 8) + family, surnames);
    }

    /// <summary>
    /// A surname for somebody new to the valley, hashed on <paramref name="key"/> and not in <paramref name="taken"/> — shared by a
    /// band's families and by kin come up the valley at a letter (`library-borrowing.md §5.3`).
    /// </summary>
    /// <remarks>
    /// ⭐ <b>A name nobody here has borne, living or gone, while there is one</b> (D1318, Joe's call 4, `family-sigils.md §4.4`): strangers
    /// came in carrying a dead family's name in 45 of his 54 villages past Year 40, and a name carries a shield now. Then one only
    /// the gone bore; then, with every name in use, the first hashed — a blemish, not a crash. The names borne are read from everybody
    /// on the roster and every house once, when somebody comes, never kept beside them. A younger partner's own name, given up at
    /// the wedding and borne by nobody else, is on neither and may come again: nothing in the valley shows it.
    /// </remarks>
    internal string SurnameNobodyCarries(int key, HashSet<string> taken)
    {
        var living = new HashSet<string>(taken, StringComparer.Ordinal);
        if (BandComing is BandOnTheRoad coming)
        {
            foreach (NomadFamily family in coming.Band.Families)
            {
                living.Add(family.Surname);
            }
        }

        foreach (Villager villager in Villagers)
        {
            if (villager.Alive)
            {
                living.Add(villager.Surname);
            }
        }

        var borne = new HashSet<string>(living, StringComparer.Ordinal);
        foreach (Villager villager in Villagers)
        {
            borne.Add(villager.Surname);
        }

        foreach (Household household in Households)
        {
            borne.Add(household.Surname);
        }

        return FirstSurnameNotIn(borne, key) ?? FirstSurnameNotIn(living, key) ?? NameHash.Surname(Seed, key, 0, Config.HouseholdNames);
    }

    /// <summary>The first surname not in <paramref name="names"/>: the hashed tries, then the list in order, so the last one free is always found.</summary>
    private string? FirstSurnameNotIn(HashSet<string> names, int key)
    {
        IReadOnlyList<string> all = Config.HouseholdNames;
        for (int attempt = 0; attempt < all.Count * 4; attempt++)
        {
            string candidate = NameHash.Surname(Seed, key, attempt, all);
            if (!names.Contains(candidate))
            {
                return candidate;
            }
        }

        return all.FirstOrDefault(n => !names.Contains(n));
    }

    /// <summary>Ids are never reused: one past the highest ever given.</summary>
    internal int NextVillagerId()
    {
        int max = 0;
        for (int i = 0; i < Villagers.Count; i++)
        {
            max = Math.Max(max, Villagers[i].Id);
        }

        return max + 1;
    }

    internal int NextHouseholdId()
    {
        int max = 0;
        for (int i = 0; i < Households.Count; i++)
        {
            max = Math.Max(max, Households[i].Id);
        }

        return max + 1;
    }

    private static string Titled(string names) =>
        names.Length == 0 ? names : char.ToUpperInvariant(names[0]) + names[1..];
}
