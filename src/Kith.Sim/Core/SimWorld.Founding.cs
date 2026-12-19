using Kith.Sim.Config;
using Kith.Sim.World;

namespace Kith.Sim.Core;

public sealed partial class SimWorld
{
    /// <summary>
    /// Put what the founders carried into the granary of a village that already has one (D262).
    /// </summary>
    /// <remarks>
    /// <b>⭐ The warm start's half of <c>RaiseTheCart</c>.</b> A cold start gets the wagon and its
    /// <c>cart_food</c>; a warm start got the buildings and, until now, <b>nothing to put in them</b>.
    /// ⚠️ <b>Food and tools only</b> — the same two things the cart carries (D64), for the same
    /// reason: *what the founders arrived with is what they could pull.* No timber, because they
    /// did not drag a woodpile across the map.
    /// </remarks>
    private void StockTheFoundingStores(SimConfig config)
    {
        bool food = false;
        bool tools = false;
        for (int i = 0; i < StoreBuildings.Count && !(food && tools); i++)
        {
            StoreBuilding store = StoreBuildings[i];
            if (!food && store.Kind == StoreKind.Granary)
            {
                store.Store.Receive(Goods.Produce, config.CartFood);
                food = true;
            }

            // ⛔ THE TOOLS WERE NEVER PUT ANYWHERE (found D391). The remark above said *food and
            // tools* and the loop stopped at the granary, which holds no tools — harmless for as
            // long as nothing spent one, and the day a tool meant something every warm village
            // would have started without the twenty the cold one gets. Into the warehouse, which
            // is where the cart's tools go once there is one.
            if (!tools && store.Kind == StoreKind.Warehouse)
            {
                store.Store.Receive(Goods.Tools, config.CartTools);
                tools = true;
            }
        }
    }

    /// <summary>
    /// ⭐ Which way a founding building faces (D623, `doors.md §4.6`, Joe's call 3): its door toward the founding site.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The quarter turn whose front points most nearly at the site — the larger of the two distances decides; a tie
    /// takes the earlier of north, east, south, west, and a building on the site itself faces north.
    /// </para>
    /// <para>
    /// ⚠️ <b>A building that is not square turns only a half</b> (settled without asking, Joe's to overrule): the
    /// founding's layout is laid by hand for each building's tiles, and a 2×1 turned a quarter is a 1×2 that overlaps
    /// its neighbour and, anchored on a tile, covers a third row (D382's even extent). So it faces north or south,
    /// whichever is nearer the site — every founding building covers the tiles it always did, and only its door turns.
    /// </para>
    /// </remarks>
    private Angle FacingTheFoundingSite(BuildingKind kind, Point centre) =>
        FacingToward(kind, centre, Point.CentreOf(Map.FoundingSite));

    /// <summary>
    /// ⭐ Which way a building marked without a facing faces (D623, `doors.md §4.7`, Joe's call 4): its door toward the
    /// nearest store standing — by the straight line, as the player sees it — or toward the founding site while none
    /// does. The ghost's starting facing, asked by the view (commit 5) as well as by every caller that gives none.
    /// </summary>
    public Angle FacingTheNearestStore(BuildingKind kind, Point centre)
    {
        Point target = Point.CentreOf(Map.FoundingSite);
        Fixed nearest = Fixed.Zero;
        bool any = false;
        for (int i = 0; i < StoreBuildings.Count; i++)
        {
            Point at = StoreBuildings[i].Footprint.Origin;
            Fixed distance = centre.DistanceTo(at);
            if (!any || distance < nearest)
            {
                any = true;
                nearest = distance;
                target = at;
            }
        }

        return FacingToward(kind, centre, target);
    }

    /// <summary>The quarter turn whose front points most nearly from <paramref name="centre"/> at <paramref name="target"/> — a half only, for a building that is not square.</summary>
    private Angle FacingToward(BuildingKind kind, Point centre, Point target)
    {
        Fixed dx = target.X - centre.X;
        Fixed dy = target.Y - centre.Y;
        Fixed across = dx < Fixed.Zero ? -dx : dx;
        Fixed down = dy < Fixed.Zero ? -dy : dy;
        (int width, int height) = ExtentOf(kind);

        Compass way;
        if (width != height || down > across)
        {
            way = dy > Fixed.Zero ? Compass.South : Compass.North;
        }
        else if (across > down)
        {
            way = dx > Fixed.Zero ? Compass.East : Compass.West;
        }
        else
        {
            // A tie: north before east before south before west.
            way = dy < Fixed.Zero || dx == Fixed.Zero ? Compass.North : dx > Fixed.Zero ? Compass.East : Compass.South;
        }

        return Angle.FromTurnFraction((int)way, 4);
    }

    /// <summary>
    /// Create the founding households and their adults.
    /// </summary>
    /// <remarks>
    /// Draw order is part of the seed contract: for each villager, <b>name then
    /// lifespan, always</b>, and households in id order. Reordering any of it shifts
    /// every subsequent value in the stream, silently invalidating saved seeds and
    /// every golden test.
    /// </remarks>
    /// <summary>
    /// A founding household's site — and if the starter zone has no room, the founders paint
    /// another ring of it and look again (D383).
    /// </summary>
    /// <remarks>
    /// ⚠️ A warm-start founding lays out six buildings at fixed offsets in the middle of its
    /// starter diamond. With D382's sizes they take a dozen of its tiles, and buildings being
    /// obstacles (D383) closes the odd pocket; on a cramped seed (seed 1's riverbank: twelve
    /// painted tiles) that left no site at all and the world threw at creation. The founders
    /// widen the paint by a ring rather than the fixture dying on a layout question — bounded,
    /// and only ever reached on a seed that would otherwise have no founding.
    /// </remarks>
    private HomeSite SiteAFoundersHome(SimConfig config, GridPos origin, int householdId)
    {
        var near = new GridPos(origin.X + config.HomeX, origin.Y + config.HomeY);
        for (int ring = 1; ; ring++)
        {
            try
            {
                return Household.ChooseSite(this, near, householdId);
            }
            catch (Household.NoRoomToBuildException) when (ring <= 3)
            {
                PaintTheStarterZone(origin, config.StartingResidentialRadius + ring);
            }
        }
    }

    /// <summary>
    /// Where a founding building goes: its offset from the founding site if it may stand there,
    /// else the nearest tile it may (D383).
    /// </summary>
    /// <remarks>
    /// <para>
    /// The warm start laid six buildings out at fixed offsets and raised them blind — D110's
    /// shape one layer down. It held while every building was one tile; with D382's sizes and
    /// buildings as obstacles, seed 1's twelve-tile riverbank had the founders walled in by their
    /// own stores and nothing to paint, and the world threw at creation. Each spot is asked of
    /// <see cref="CanBuildAt(BuildingKind, GridPos, bool, Angle)"/> — overlap, water, reach and
    /// the wall-off sweep — and a refused offset walks outward in rings, nearest first, in a fixed
    /// order. ⭐ On every seed where the offsets already fit (the fixture's 12345 among them)
    /// nothing moves, which is what keeps the goldens where D382 left them.
    /// </para>
    /// <para>
    /// ⚠️ The woodcutter's hut offset feeds <c>FirewoodStintTicks</c>; a seed whose hut has
    /// to move is a seed whose fuel budget is a little off its derivation — a founding on a
    /// cramped bank, said out loud rather than a crash.
    /// </para>
    /// </remarks>
    private GridPos FoundingSpotFor(BuildingKind kind, GridPos wanted)
    {
        if (CanBuildAt(kind, wanted).Allowed)
        {
            return wanted;
        }

        for (int ring = 1; ring <= 8; ring++)
        {
            for (int dy = -ring; dy <= ring; dy++)
            {
                for (int dx = -ring; dx <= ring; dx++)
                {
                    if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != ring)
                    {
                        continue;
                    }

                    var at = new GridPos(wanted.X + dx, wanted.Y + dy);
                    if (CanBuildAt(kind, at).Allowed)
                    {
                        return at;
                    }
                }
            }
        }

        throw new InvalidOperationException(
            $"No ground within eight tiles of {wanted} for the founding's {NameFor(kind)} — this valley cannot be founded here.");
    }

    /// <summary>
    /// Ticks founder <paramref name="id"/>'s hunger is held off before it starts to rise — their place on the
    /// meal's cycle (`skills-catalog.md §3.5a`, D529): the founders spaced evenly over one meal interval from a
    /// hashed start, so no two eat on the same tick for a reason nobody chose. Nought with the rhythm off,
    /// which is how the lockstep is posed.
    /// </summary>
    private int FoundersFirstHungerHeldFor(SimConfig config, int id)
    {
        if (!config.SeededRhythm || config.EatThreshold <= 0)
        {
            return 0;
        }

        int founders = config.StartingHouseholds * config.AdultsPerHousehold;
        int interval = VillageEconomy.MealIntervalTicks(config);
        int start = NameHash.MealPhase(Seed, 1, interval);
        return (start + ((id - 1) * interval / founders)) % interval;
    }

    private void FoundVillage(SimConfig config, GridPos origin)
    {
        int nextVillagerId = 1;

        for (int h = 0; h < config.StartingHouseholds; h++)
        {
            // The same rule the village will use for every home it ever builds: near
            // the work, near the store, never in the water.
            //
            // Or no home at all, if the founders arrived to an empty valley (D70). The
            // household still exists — it is a family, not a building — and it goes on
            // holding a name, a larder and its members. What it does not have is anywhere
            // to put them, which is the whole of the cold start.
            HomeSite? home = config.FoundingBuildings
                ? SiteAFoundersHome(config, origin, h + 1)
                : null;

            var household = new Household
            {
                Stockpile = NewLarder(),
                Id = h + 1,
                Surname = FoundingSurnameFor(h + 1),
                DayForAChild = NameHash.DayForAChild(Seed, h + 1, config.DaysPerSeason * 4),
                HomePosition = home is HomeSite site ? HomeAnchorOn(site.Front, site.Facing) : null,
                HomeFacing = home?.Facing ?? Angle.Zero,
                WhyHere = home?.WhyHere ?? "",

                // ⭐ A full jar (D780), so a new valley does not open with every family running for water; a household
                // formed later (a marriage, a band that knocks) starts empty and fetches its first at once.
                Water = config.WaterJar,
            };

            // The founders' plots are claimed and fenced as everyone else's are (D386, D388) —
            // one rule; theirs cost nothing because the founding raises them (D70's warm start).
            if (home is HomeSite founded)
            {
                PlotShape plot = PlotFor(founded.Front, founded.Facing, household.Id);
                household.FencedTiles = FencedTilesFor(plot);
                ClaimPlotFor(household.Id, household.FencedTiles, plot.Lane, plot.House);
            }

            // Added before its members are drawn, so the next founding household's
            // ChooseSite can see this one and does not build on top of it.
            StandingChanged();
            Households.Add(household);

            // The household's rhythm, drawn once when its first adult is — see below.
            int householdRhythm = 0;

            for (int a = 0; a < config.AdultsPerHousehold; a++)
            {
                // Named by a hash of the seed and their id, not a draw (D465) — so the stream
                // below starts at the lifespan.
                int id = nextVillagerId++;
                string name = NameFor(id);

                int lifespan = config.LifespanYearsBase;
                if (config.LifespanYearsVariance > 0)
                {
                    lifespan += Rng.NextInt(-config.LifespanYearsVariance, config.LifespanYearsVariance + 1);
                }

                // ⭐ AND THEIR RHYTHM (§3.5, D190): DRAWN ONCE A HOUSEHOLD, EACH ADULT A STEP ON
                // FROM IT. `HouseholdSystem.TryBirth` draws lifespan then rhythm in the same order.
                //
                // ⛔⛔ THE STEP IS THE GUARANTEE, AND THE OLD ROTATION WAS NOT ONE (D465). The
                // founding draws small-range numbers at a fixed stride at the very start of the
                // stream, and at that stride they correlate: until D465 the first four came out
                // **1, 1, 2, 2**, so both adults of a household drew alike. The fix then was
                // `(draw + a) % ticks_per_day` — which separates two adults only while their two
                // draws are EQUAL. **D465 took the name's draw out of the stride and the draws came
                // out one apart, so `(r + 0)` and `(r − 1 + 1)` handed household 1 one rhythm**
                // (`TwoAdultsOfOneHouseholdStopMovingInLockstep`: identical hunger 0 % → 50 %).
                //
                // ⚠️ THE RNG IS NOT AT FAULT AND THAT MATTERS. Forty raw `NextInt(0, 4)` draws
                // come out 9/11/8/12 — well distributed. *A generator can be sound and still be the
                // wrong tool for draws that must differ from each other.* So the draw supplies the
                // seeded part and the step supplies the guarantee, whatever the stream does: no two
                // adults of one household share a rhythm while it holds no more people than a day
                // holds ticks.
                int rhythm = 0;
                if (config.SeededRhythm && config.TicksPerDay > 1)
                {
                    if (a == 0)
                    {
                        householdRhythm = Rng.NextInt(0, config.TicksPerDay);
                    }

                    rhythm = (householdRhythm + a) % config.TicksPerDay;
                }

                var villager = new Villager
                {
                    Id = id,
                    Name = name,
                    Surname = household.Surname,
                    LifespanYears = lifespan,
                    Rhythm = rhythm,

                    // Sized from the run's catalogue like every other stockpile (D210) — so a
                    // good a mod adds can be picked up rather than only stored.
                    Carried = NewStockpile(),

                    // ⭐⭐ AND THEIR HUNGER STARTS APART, WHICH IS THE HALF THE STAGGER ALONE COULD
                    // NOT REACH (§3.5, D190). Measured with only the action stagger: two adults of
                    // one household still had **identical hunger 100% of ticks** — hunger is a pure
                    // function of ticks since the last meal, so two people who eat on the same tick
                    // stay in step for ever however differently they walk.
                    //
                    // ⛔⛔ AND IN THE RIGHT UNITS (§3.5a, D529). This was `Hunger = rhythm` — 0..3, a
                    // count of TICKS written as hunger POINTS, under one tick's worth (7): hunger
                    // stopped being identical and the meals still fell on one tick, so every founder
                    // stood still together for a meal on the road and Joe saw them all skip at once.
                    //
                    // ⭐ Now the founders' first meals are spread evenly over a meal's interval — by
                    // HOLDING hunger off, never by starting anybody hungrier. Measured both ways: a
                    // founder started up to 79 hungry starved in the openings with bare stores (a far
                    // farm brought in 98 % → 61 %, villager 0 died in a guard's five years); held off,
                    // every one of those came back. They ate from the cart before they set out, and
                    // the cart carries forage — which is what the card says (`FullNote`).
                    Hunger = 0,
                    FullFor = FoundersFirstHungerHeldFor(config, id),
                    FullFrom = Goods.Produce,

                    // Standing at their house, or at the cart they arrived in (D70). Not
                    // HomePoint — that reads the household, and this villager is not
                    // in it yet.
                    Position = household.HomePosition ?? Point.CentreOf(origin),
                    HouseholdId = household.Id,

                    // ⭐ A BIRTHDAY OF THEIR OWN (D468): `founder_age` years before the first
                    // tick and a hash further into the year before that, so every founder is
                    // `founder_age` on the first tick and turns a year older on their own day in
                    // Year 1 rather than all four together at New Year.
                    BirthTick = -((long)config.FounderAge * config.TicksPerYear)
                        - NameHash.BirthdayOffset(Seed, id, config.TicksPerYear),
                    AgeYears = config.FounderAge,
                    LifeStage = LifeStage.Adult,

                    // ⭐ THE ONLY PLACE THIS IS EVER SET (D252). Everybody else in the game's
                    // history is born here, and `HouseholdSystem` does not write it.
                    Founder = true,
                };

                household.AddMember(villager.Id);
                Villagers.Add(villager);
            }
        }

        GiveTheFoundersTheirTrades(config);
        PairFounders();

        // ⭐ The founders' remedy chest and the founder who knows herbs (W6, call 16, D990) — a cold start's cart only.
        if (TheCart is StoreBuilding cart)
        {
            PackTheFoundersChest(config, cart);
        }
    }

    /// <summary>
    /// ⭐⭐ The founders arrive as a <b>mix of tiers</b> — fixed shape, seeded trades
    /// (`skills-catalog.md §3.2c`, Joe's call 2026-08-23, D190).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Joe, D175: *"Maybe the founders could be a mix of masters, mids — whatever that is —
    /// and novices? Could be a master woodcutter or gatherer or apprentice forester."*</b> It
    /// does three things at once: it makes the four founders **people at tick 0** rather than
    /// four identical units with different names; it gives the opening **a shape to read** — a
    /// party with a master woodcutter and nobody who can farm is a different opening from the
    /// reverse; and it **finishes the lockstep fix**, because founders at different tiers do
    /// different work in different numbers of ticks from the first day.
    /// </para>
    /// <para>
    /// <b>⛔ FIXED COMPOSITION, SEEDED TRADES, AND THE DISTINCTION IS THE WHOLE DESIGN.</b> Every
    /// seed gets the same *strength* of party and a different *speciality*. A fully seeded roll
    /// would make a seed handing you four novices and a seed handing you two masters **a bad run
    /// and a good one rather than two playthroughs** — and §0.1 is that the challenge is in the
    /// planning, never in the punishment. **You never lose before you press play.**
    /// </para>
    /// <para>
    /// <b>⚠️ MEASURED BEFORE IT WAS BUILT, because §11 named this as the unmeasured arm:</b>
    /// *does a master gatherer make the opening trivial?* **It does not — it changes nothing at
    /// all.** Food at the first winter is identical across three seeds with one master forager,
    /// two master foragers, or none, because **nobody forages during the opening**. A master
    /// forester moves it 13% and 9% on two seeds, and population at years 1 and 5 is unchanged
    /// in every arm.
    /// </para>
    /// <para>
    /// <b>Drawn after every founder exists</b>, so the trades are dealt from a settled roster in
    /// villager-id order — an unordered tie is a desync waiting to happen (D15).
    /// </para>
    /// </remarks>
    private void GiveTheFoundersTheirTrades(SimConfig config)
    {
        if (config.Skills.Count == 0 || Villagers.Count == 0)
        {
            return;
        }

        // The trades on offer, one draw each and never the same twice: a master and a
        // journeyman of the same trade is a narrower party than the shape asks for.
        //
        // ⛔ FROM THE STATED LIST, IN ITS ORDER — NOT FROM THE CATALOGUE (D392). This was
        // `new List<SkillRow>(config.Skills)`, so the draw's range was the catalogue's length and
        // a seventh skill row reshuffled every seed's founders (found D391 by adding one). The
        // list's order is the contract: `founding_trades` today's six in today's order is the
        // same draw to the byte.
        var available = new List<SkillRow>(config.FoundingSkills());

        int masters = config.FoundingMasters;
        int journeymen = config.FoundingJourneymen;

        for (int i = 0; i < Villagers.Count && available.Count > 0; i++)
        {
            SkillTier tier = i < masters ? SkillTier.Master
                : i < masters + journeymen ? SkillTier.Journeyman
                : SkillTier.Novice;

            if (tier == SkillTier.Novice)
            {
                // ⛔ A NOVICE IS TODAY'S VILLAGER, TO THE TICK (§3.2) — no entry at all, so
                // they hash exactly as a villager did before any of this existed.
                continue;
            }

            SkillRow trade = available[Rng.NextInt(0, available.Count)];
            available.Remove(trade);

            SkillProgress progress = Villagers[i].ProgressIn(trade.Id);

            if (tier == SkillTier.Master)
            {
                progress.Work = config.MasteryWorkFor(trade);
                progress.Ticks = config.MasteryYearsFor(trade) * config.TicksPerYear;
                progress.Mastered = true;
                continue;
            }

            // ⭐ THREE QUARTERS OF THE WAY, NOT THE MIDDLE OF THE BAND, AND THE REASON IS
            // MEASURED. The journeyman band starts at half of mastery, but the sim's one speed
            // step falls at about 70% (D187) — so a journeyman seeded at the band's midpoint
            // would read as *"Otto knows his trade"* and work at exactly a novice's pace.
            // **A tier the player can see and the sim cannot feel is the invisible number this
            // project keeps refusing**, so they are seeded past the step.
            progress.Work = config.MasteryWorkFor(trade) * 3 / 4;
            progress.Ticks = config.MasteryYearsFor(trade) * config.TicksPerYear * 3 / 4;
        }
    }

    /// <summary>
    /// Founding adults arrive as couples, two to a household.
    /// </summary>
    /// <remarks>
    /// Otherwise the founders are all unpaired and immediately walk out of their own
    /// homes looking for partners, which is a strange way to found a settlement.
    /// </remarks>
    private void PairFounders()
    {
        for (int h = 0; h < Households.Count; h++)
        {
            IReadOnlyList<int> members = Households[h].MemberIds;

            for (int i = 0; i + 1 < members.Count; i += 2)
            {
                Villager a = Villagers[members[i] - 1];
                Villager b = Villagers[members[i + 1] - 1];
                a.PartnerId = b.Id;
                b.PartnerId = a.Id;
            }
        }
    }

    /// <summary>
    /// The first name villager <paramref name="id"/> is given — one nobody living is using.
    /// </summary>
    /// <remarks>
    /// Two villagers called Bess is a small thing that undercuts a large one: this
    /// game is defined against fungible labour units (§1.4), and you cannot tell a
    /// story about someone whose name is not theirs.
    /// <para>
    /// ⛔ <b>A hash, never a draw</b> (D395, D465, <c>specs/names-and-birthdays.md §3</c>): attempt
    /// 0, 1, 2, … of <see cref="NameHash.FirstName"/> until one is free. Until D465 this took an
    /// index from the seeded RNG, so the length of a name list was part of every seed and naming
    /// spent a draw the economy's stream then lacked. If every attempt is taken, the first is
    /// reused rather than failing — a repeated name is a blemish, a crash is a bug.
    /// </para>
    /// <para>
    /// ⭐ A name on <see cref="SimConfig.BlockedFirstNames"/> is skipped as one in use is (D1282: Joe's Ravenscar had a
    /// <i>Penis Weaver</i>).
    /// </para>
    /// </remarks>
    internal string NameFor(int id)
    {
        IReadOnlyList<string> prefixes = Config.FirstNamePrefixes;
        IReadOnlyList<string> suffixes = Config.FirstNameSuffixes;
        int attempts = prefixes.Count * suffixes.Count;

        for (int attempt = 0; attempt < attempts; attempt++)
        {
            string candidate = NameHash.FirstName(Seed, id, attempt, prefixes, suffixes);
            if (!IsNameInUse(candidate) && !Config.IsABlockedFirstName(candidate))
            {
                return candidate;
            }
        }

        return NameHash.FirstName(Seed, id, 0, prefixes, suffixes);
    }

    /// <summary>
    /// The day <paramref name="villager"/> was born, in words: <i>"Day 20, Fall, Year 10"</i> — or,
    /// for a founder born before the valley was, <i>"Day 12, Summer, 20 years before the founding"</i>
    /// (D468), so no negative year ever reaches the screen.
    /// </summary>
    public string BirthdayOf(Villager villager)
    {
        ArgumentNullException.ThrowIfNull(villager);
        if (villager.BirthTick >= 0)
        {
            return SimClock.FromTick((ulong)villager.BirthTick, Config).ToString();
        }

        long ticksPerYear = Config.TicksPerYear;
        long before = -villager.BirthTick;
        long years = before / ticksPerYear;
        SimClock day = SimClock.FromTick((ulong)((ticksPerYear - (before % ticksPerYear)) % ticksPerYear), Config);
        string ago = years == 1 ? "a year" : $"{years} years";
        return $"Day {day.DayOfSeason}, {SeasonRules.Named(day.Season)}, {ago} before the founding";
    }

    /// <summary>
    /// The surname founding household <paramref name="householdId"/> carries — one no other
    /// household with anybody living in it already does (D467).
    /// </summary>
    /// <remarks>
    /// The founding is the only place a surname comes from the list; every later household is a
    /// couple and carries the older partner's (<c>HouseholdSystem</c>). Past every attempt the first
    /// is reused — a blemish, not a crash.
    /// </remarks>
    private string FoundingSurnameFor(int householdId)
    {
        IReadOnlyList<string> surnames = Config.HouseholdNames;

        for (int attempt = 0; attempt < surnames.Count * 4; attempt++)
        {
            string candidate = NameHash.Surname(Seed, householdId, attempt, surnames);
            if (!Households.Exists(h => LivingMembersOf(h) > 0 && h.Surname == candidate))
            {
                return candidate;
            }
        }

        return NameHash.Surname(Seed, householdId, 0, surnames);
    }

    private bool IsNameInUse(string name)
    {
        for (int i = 0; i < Villagers.Count; i++)
        {
            // Only the living hold a name. The dead keep theirs in the log, but a
            // grandchild may carry it again - which is how families actually work.
            if (Villagers[i].Alive
                && string.Equals(Villagers[i].Name, name, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// A place name from a direction, so the log reads as somewhere real.
    /// </summary>
    /// <remarks>
    /// "The western thicket" is a place; "Forage Site 3" is a row in a table. The
    /// same reason villagers are called Mabel (§1.4) applies to where they work — and
    /// it matters more here, because these names end up inside the sentence that
    /// explains why someone walks the way they do.
    /// </remarks>
    /// <summary>
    /// A building's spot, given as an offset from where the village was founded — moved
    /// to dry, reachable ground if the offset lands somewhere nobody can get to.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The offsets are a village <em>layout</em>, drawn up without knowing what the
    /// valley looks like, so on a generated map any of them can land in the river.
    /// Measured on seed 1: the warehouse and the woodcutter's hut both came down in the
    /// water, so no logs could be stored and no firewood made, and all four founders
    /// froze in the first winter. Nothing in the log said "your warehouse is in the river" —
    /// it just said they were cold.
    /// </para>
    /// <para>
    /// <b>Reachable, not merely dry.</b> A building on the far bank is as useless as
    /// one under water, and the difference is invisible on the map. Reachability is
    /// asked against the founding site, and always in that direction, so the cost
    /// field builds one flow field and reuses it for every candidate rather than one
    /// per tile tried.
    /// </para>
    /// </remarks>
    private GridPos Offset(GridPos origin, int dx, int dy)
    {
        var wanted = new GridPos(origin.X + dx, origin.Y + dy);

        // Spiralling outward by Manhattan rings, scanned in a fixed order so two runs
        // never disagree about which equally-near spot the village chose.
        for (int radius = 0; radius < Config.MapWidth; radius++)
        {
            for (int ddy = -radius; ddy <= radius; ddy++)
            {
                for (int ddx = -radius; ddx <= radius; ddx++)
                {
                    if (Math.Abs(ddx) + Math.Abs(ddy) != radius)
                    {
                        continue;
                    }

                    var candidate = new GridPos(wanted.X + ddx, wanted.Y + ddy);
                    if (!Map.Contains(candidate)
                        || Map.TerrainAt(candidate) == Terrain.Water
                        || SomethingStandsAt(candidate))
                    {
                        continue;
                    }

                    if (TravelCost.Cost(candidate, origin) != TravelCostField.Unreachable)
                    {
                        return candidate;
                    }
                }
            }
        }

        throw new InvalidOperationException(
            $"No reachable ground anywhere near {wanted} to put a building on.");
    }

    /// <summary>
    /// Put down the wagon the founders arrived in — the only building of the cold start.
    /// </summary>
    /// <remarks>
    /// <b>It is what keeps D30 true through the founding:</b> goods live in buildings, and a
    /// valley with nothing raised would otherwise have nowhere for the supplies to be. What
    /// it holds is content and lives in config, because it is the difficulty dial for the
    /// opening (<c>specs/cold-start.md §7.2</c>) — the exposure rates are not, and must not
    /// be reached for instead (D53).
    /// </remarks>
    private void RaiseTheCart(SimConfig config, GridPos origin)
    {
        var cart = new StoreBuilding
        {
            Catalog = GoodsCatalog,

            // 1 at the founding, as it always was; a cart raised again for a re-founding (D567) takes the next free id.
            Id = StoreBuildings.Count == 0 ? 1 : NextStoreId(),
            Kind = StoreKind.Cart,
            Name = "the cart",
            Position = Point.CentreOf(origin),
            Store = new Stockpile(GoodsCatalog.Count) { Capacity = config.CartCapacity },
        };

        StandingChanged();
        StoreBuildings.Add(cart);
        // ⭐ And the founders' remedy chest (W6, `health.md §7.11`, D990) — packed once the founders exist (`FoundVillage`).
        // Food first, then the tools they carried — the order capacity binds in, stated
        // rather than implied by an argument list (Stockpile.Receive). Received rather than
        // added: the founders did not make any of it here.
        //
        // NO TIMBER, and it is a wagon that will not take any (D90 step 4). What the cart
        // holds is what you arrived in: your food and your tools.
        cart.Store.Receive(Goods.Produce, config.CartFood);
        cart.Store.Receive(Goods.Tools, config.CartTools);

        // ⛔ AND NOTHING ELSE (Joe, D215). Stone was added here for one commit and taken out
        // again: *"there should already be stone on the map for the user to ask the laborers to
        // harvest."* There is — four seams on a fourteen-tile ring — see `SimConfig`'s note where
        // `cart_stone` used to be for the misread unit that put it here.
    }


    /// <summary>The wagon the founders arrived in, while it still stands (D64).</summary>
    public StoreBuilding? TheCart
    {
        get
        {
            for (int i = 0; i < StoreBuildings.Count; i++)
            {
                if (StoreBuildings[i].Kind == StoreKind.Cart)
                {
                    return StoreBuildings[i];
                }
            }

            return null;
        }
    }
}
