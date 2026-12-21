using System.Text.Json.Nodes;
using Kith.Sim.Logging;
using Kith.Sim.Persistence;
using Kith.Sim.World;

namespace Kith.Sim.Core;

/// <summary>
/// ⭐ THE MIDWINTER FIRE (`specs/minstrels-and-bonfire.md §4`, D1323–D1324; Joe: <i>"triggered by novel, innovative things … almost
/// easter egg-y"</i>). A house dark since before the winter with its firewood still stacked in it — <b>the woodpile nobody came back
/// for</b> — and the neighbours carry it out to open ground and light it. From then on, every winter, the middle twenty nights (D1333).
/// </summary>
/// <remarks>
/// <para>
/// <b>No building and no button.</b> The village chooses the ground once a year, on the day; whoever lives near walks over when they
/// would have rested at home, stands a day, and goes home. Anybody of twelve to twenty-four who stands there hears one master talk,
/// and for a year learns that trade as if beside them (<see cref="HeardAtTheFire"/>) — <b>the old tell the young</b> (Joe, D1324: not
/// a comfort, <i>"a different kind of temp benefit"</i>).
/// </para>
/// <para>
/// ⛔ <b>It can never cost a warm home</b>: the dark houses' stacks burn first, and the stores give only what is over once every home
/// has the winter it wants (<see cref="LabourQuota.FirewoodToSpare"/>). ⛔ Asked once a day in winter and once a season beside;
/// nothing here runs per tick but a few comparisons, nothing draws on <c>Rng</c>, and with <c>midwinter_fire</c> off nothing runs.
/// </para>
/// </remarks>
public sealed partial class SimWorld
{
    /// <summary>The fire the village keeps, or null while it has not found it. Saved and hashed.</summary>
    public MidwinterFire? MidwinterFire { get; set; }

    /// <summary>The first day of winter it burns: the middle <c>midwinter_fire_nights</c> of the season — days 6 to 25 of thirty.</summary>
    public int FirstFireDay => ((Config.DaysPerSeason - Config.MidwinterFireNights) / 2) + 1;

    /// <summary>Whether it burns now.</summary>
    public bool TheMidwinterFireBurns =>
        MidwinterFire is { PutOut: false } fire && Clock.Season == Season.Winter && fire.Year == Clock.Year
        && Clock.DayOfSeason >= FirstFireDay && Clock.DayOfSeason < FirstFireDay + Config.MidwinterFireNights;

    /// <summary>⭐ Whether the ring it burned shows on the ground — from its first night until the spring (the view's).</summary>
    public bool TheFiresRingShows => MidwinterFire is MidwinterFire fire && Clock.Season == Season.Winter && fire.Year == Clock.Year
        && Clock.DayOfSeason >= FirstFireDay;

    /// <summary>Whether somebody standing on this tile stands at the fire — a lit hearth to them (<see cref="ShelterAt"/>).</summary>
    public bool WarmedByTheFire(GridPos tile) =>
        MidwinterFire is MidwinterFire fire && Math.Abs(tile.X - fire.At.X) <= 2 && Math.Abs(tile.Y - fire.At.Y) <= 2 && TheMidwinterFireBurns;

    /// <summary>From <c>CivicSystem</c>, after this tick's deaths: the houses noted at a season's turn, the fire on its days.</summary>
    internal void TendTheMidwinterFire()
    {
        if (!Config.MidwinterFire || Tick == 0UL || Tick % (ulong)Config.TicksPerDay != 0UL)
        {
            return;
        }

        if (Tick % (ulong)Config.TicksPerSeason == 0UL)
        {
            NoteTheDarkHouses();
        }

        if (Clock.Season != Season.Winter || Population == 0)
        {
            return;
        }

        int day = Clock.DayOfSeason;
        if (day == FirstFireDay)
        {
            LightTheFire();
        }
        else if (TheMidwinterFireBurns && !IsOpenForAFire(MidwinterFire!.At, TheFencedTiles()))
        {
            MidwinterFire!.PutOut = true;
            Narrate($"The midwinter fire was put out early: the ground it stood on was wanted. {Clock.SeasonAndYear()}.", LogCategory.Life);
        }
    }

    /// <summary>
    /// ⭐ At a season's turn: which houses stand dark, and since when (<see cref="Household.DarkSince"/>). Noted as it happens, because
    /// nothing else says it — a widow who marries again leaves a house as empty as a death does.
    /// </summary>
    private void NoteTheDarkHouses()
    {
        for (int i = 0; i < Households.Count; i++)
        {
            Household house = Households[i];
            if (!house.HasHome || LivingMembersOf(house) > 0)
            {
                house.DarkSince = 0UL;
            }
            else if (house.DarkSince == 0UL)
            {
                house.DarkSince = Tick;
            }
        }
    }

    /// <summary>
    /// ⭐⭐ THE TRIGGER (§3.1): the house that has stood dark longest, since before this winter began, with firewood still stacked in it
    /// and nobody lying there waiting for a grave — or null. Longest by when the last of the family went, where somebody did.
    /// </summary>
    public Household? TheWoodpileNobodyCameBackFor()
    {
        ulong winterBegan = Tick - (Tick % (ulong)Config.TicksPerSeason);
        Household? longest = null;
        ulong since = ulong.MaxValue;
        for (int i = 0; i < Households.Count; i++)
        {
            Household house = Households[i];
            if (!IsADarkWoodpile(house) || house.DarkSince > winterBegan)
            {
                continue;
            }

            ulong went = LastOfTheFamily(house)?.GoneAtTick is ulong gone ? Math.Min(gone, house.DarkSince) : house.DarkSince;
            if (longest is null || went < since)
            {
                longest = house;
                since = went;
            }
        }

        return longest;
    }

    /// <summary>A house noted dark, its wood still in it, and nobody of it waiting for a grave.</summary>
    private bool IsADarkWoodpile(Household house)
    {
        if (house.DarkSince == 0UL || !house.HasHome || house.Stockpile.Firewood <= 0 || LivingMembersOf(house) > 0)
        {
            return false;
        }

        for (int i = 0; i < Unburied.Count; i++)
        {
            if (FindVillager(Unburied[i])?.HouseholdId == house.Id)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>The last of a household to leave the valley or die, or null where nobody did.</summary>
    private Villager? LastOfTheFamily(Household house)
    {
        Villager? last = null;
        for (int i = 0; i < house.MemberIds.Count; i++)
        {
            if (FindVillager(house.MemberIds[i]) is { GoneAtTick: ulong gone } person && (last is null || gone >= last.GoneAtTick))
            {
                last = person;
            }
        }

        return last;
    }

    /// <summary>On the first of its nights: the first ever when the trigger holds, and every winter after.</summary>
    private void LightTheFire()
    {
        Household? gave = null;
        if (MidwinterFire is null)
        {
            gave = TheWoodpileNobodyCameBackFor();
            if (gave is null)
            {
                return;
            }
        }

        if (WhereTheFireStands() is not GridPos at)
        {
            NoFireThisWinter(NoFireBecause.NoOpenGround);
            return;
        }

        (int fromDarkHouses, int fromStores) = CarryOutTheWood(gave);
        if (fromDarkHouses + fromStores == 0)
        {
            NoFireThisWinter(NoFireBecause.TheHomesNeededTheWood);
            return;
        }

        bool first = MidwinterFire is null;
        Villager oldest = TheOldestHere();
        MidwinterFire ??= new MidwinterFire
        {
            FoundYear = Clock.Year,
            Family = gave!.Surname,
            LastOfThemId = LastOfTheFamily(gave)?.Id ?? 0,
            DarkSince = gave.DarkSince,
            LitById = oldest.Id,
        };
        MidwinterFire.Year = Clock.Year;
        MidwinterFire.At = at;
        MidwinterFire.Wood = fromDarkHouses + fromStores;
        MidwinterFire.FromDarkHouses = fromDarkHouses;
        MidwinterFire.PutOut = false;
        MidwinterFire.Winters++;

        if (first)
        {
            RaiseMoment(
                "A fire at midwinter",
                $"{WhatBecameOfThem(MidwinterFire)}, and their wood was still stacked where they left it. Today the neighbours carried it out to "
                + $"the open ground and lit it. {oldest.FullName}, the oldest here at {oldest.AgeYears}, put the first light to it."
                + Moment.ParagraphBreak
                + $"It will burn for {Config.MidwinterFireNights} nights, and whoever lives near will come and stand round it. The old talk "
                + $"there, and the young listen. They mean to do it again next winter. {Clock.SeasonAndYear()}.");
            return;
        }

        Narrate($"The midwinter fire is lit again. {Clock.SeasonAndYear()}.", LogCategory.Life);
    }

    private void NoFireThisWinter(NoFireBecause why)
    {
        if (MidwinterFire is not null)
        {
            MidwinterFire.NoneInYear = Clock.Year;
            MidwinterFire.NoneBecause = why;
        }
    }

    /// <summary>What became of the family whose wood it was — <i>"The Holts left the valley in Year 59"</i>. Read off the one who went last.</summary>
    public string WhatBecameOfThem(MidwinterFire fire)
    {
        ArgumentNullException.ThrowIfNull(fire);
        string them = FamilyWords.TheFamily(fire.Family);
        string They = char.ToUpperInvariant(them[0]) + them[1..];
        Villager? last = FindVillager(fire.LastOfThemId);
        return last?.LeftAtTick is ulong left ? $"{They} left the valley in Year {SimClock.FromTick(left, Config).Year}"
            : last?.DiedAtTick is ulong died ? $"The last of {them}, {last.Name}, died in Year {SimClock.FromTick(died, Config).Year}"
            : $"{FamilyWords.TheFamilys(fire.Family)[..1].ToUpperInvariant()}{FamilyWords.TheFamilys(fire.Family)[1..]} old house has stood dark "
              + $"since Year {SimClock.FromTick(fire.DarkSince, Config).Year}";
    }

    /// <summary>
    /// The wood carried out: the dark houses' stacks first — the one that gave the first fire before any other — then the stores, and
    /// the stores give only what is over once every home has its winter. Taken all at once, on the first night.
    /// </summary>
    private (int FromDarkHouses, int FromStores) CarryOutTheWood(Household? gave)
    {
        int wanted = Config.MidwinterFireFirewood;
        int dark = 0;
        if (gave is not null)
        {
            dark += Take(gave.Stockpile, wanted);
        }

        ulong winterBegan = Tick - (Tick % (ulong)Config.TicksPerSeason);
        for (int i = 0; i < Households.Count && dark < wanted; i++)
        {
            if (IsADarkWoodpile(Households[i]) && Households[i].DarkSince <= winterBegan)
            {
                dark += Take(Households[i].Stockpile, wanted - dark);
            }
        }

        int stores = 0;
        int over = Math.Min(wanted - dark, LabourQuota.FirewoodToSpare(this));
        for (int s = 0; s < StoreBuildings.Count && stores < over; s++)
        {
            if (StoreBuildings[s].Gives(Goods.Firewood))
            {
                stores += Take(StoreBuildings[s].Store, over - stores);
            }
        }

        return (dark, stores);

        static int Take(Stockpile from, int upTo)
        {
            int take = Math.Min(upTo, from.Firewood);
            return take > 0 && from.TryTake(Goods.Firewood, take) ? take : 0;
        }
    }

    /// <summary>The oldest living: the earliest born, the lower id on a tie.</summary>
    private Villager TheOldestHere()
    {
        Villager? oldest = null;
        for (int i = 0; i < Villagers.Count; i++)
        {
            if (Villagers[i].Alive && Villagers[i].LeftAtTick is null && (oldest is null || Villagers[i].BirthTick < oldest.BirthTick))
            {
                oldest = Villagers[i];
            }
        }

        return oldest ?? throw new InvalidOperationException("A fire was lit with nobody alive to light it.");
    }

    // ---------------------------------------------------------------
    //  Where it stands (§4)
    // ---------------------------------------------------------------

    /// <summary>
    /// The middle of the open three by three with the most lived-in homes within the reach — ties to the nearest of them all, then
    /// north, then west — or null where fewer than <c>midwinter_fire_least_homes</c> can walk to any. Looked for once a year.
    /// </summary>
    /// <remarks>
    /// Homes are counted as the crow flies and the winner's count then walked in the one cost field: a patch over the river can count
    /// well and be reached by nobody, so the next best is tried, a few times.
    /// </remarks>
    public GridPos? WhereTheFireStands()
    {
        int reach = Config.MidwinterFireReachTiles;
        var homes = new List<GridPos>();
        for (int i = 0; i < Households.Count; i++)
        {
            if (Households[i].HomeTile is GridPos home && LivingMembersOf(Households[i]) > 0)
            {
                homes.Add(home);
            }
        }

        if (homes.Count < Config.MidwinterFireLeastHomes)
        {
            return null;
        }

        HashSet<GridPos> fenced = TheFencedTiles();
        var open = new List<(int Homes, int Steps, GridPos At)>();
        int minX = Math.Max(Map.MinX + 1, homes.Min(h => h.X) - reach), maxX = Math.Min(Map.MinX + Map.Width - 2, homes.Max(h => h.X) + reach);
        int minY = Math.Max(Map.MinY + 1, homes.Min(h => h.Y) - reach), maxY = Math.Min(Map.MinY + Map.Height - 2, homes.Max(h => h.Y) + reach);
        for (int y = minY; y <= maxY; y++)
        {
            for (int x = minX; x <= maxX; x++)
            {
                var at = new GridPos(x, y);
                int near = 0, steps = 0;
                for (int h = 0; h < homes.Count; h++)
                {
                    int away = Math.Abs(homes[h].X - x) + Math.Abs(homes[h].Y - y);
                    if (away <= reach)
                    {
                        near++;
                        steps += away;
                    }
                }

                if (near >= Config.MidwinterFireLeastHomes && IsOpenForAFire(at, fenced))
                {
                    open.Add((near, steps, at));
                }
            }
        }

        const int Tries = 8;
        foreach ((_, _, GridPos at) in open.OrderByDescending(o => o.Homes).ThenBy(o => o.Steps).ThenBy(o => o.At.Y).ThenBy(o => o.At.X).Take(Tries))
        {
            int walk = 0;
            for (int h = 0; h < homes.Count; h++)
            {
                walk += IsWithinTheFiresReach(homes[h], at) ? 1 : 0;
            }

            if (walk >= Config.MidwinterFireLeastHomes)
            {
                return at;
            }
        }

        return null;
    }

    private bool IsWithinTheFiresReach(GridPos home, GridPos fire)
    {
        int cost = TravelCost.Cost(home, fire);
        return cost != TravelCostField.Unreachable && cost / TravelCostField.BaseTileCost <= Config.MidwinterFireReachTiles;
    }

    private HashSet<GridPos> TheFencedTiles()
    {
        var fenced = new HashSet<GridPos>();
        for (int i = 0; i < Households.Count; i++)
        {
            fenced.UnionWith(Households[i].FencedTiles);
        }

        return fenced;
    }

    /// <summary>Nine tiles of plain grass: nothing standing or sited, no road, no work ground, no yard.</summary>
    private bool IsOpenForAFire(GridPos middle, HashSet<GridPos> fenced)
    {
        for (int dy = -1; dy <= 1; dy++)
        {
            for (int dx = -1; dx <= 1; dx++)
            {
                var tile = new GridPos(middle.X + dx, middle.Y + dy);
                if (!Map.Contains(tile) || Map.TerrainAt(tile) != Terrain.Grass || SomethingStandsAt(tile) || fenced.Contains(tile)
                    || Paths.PavedAt(tile) != 0 || Paths.StakedAt(tile) != 0 || Zones.WorkGroundOwner(tile) != 0)
                {
                    return false;
                }
            }
        }

        return true;
    }

    /// <summary>Where the fire is for somebody of this household to walk to now, or null: it burns, and their home is near enough.</summary>
    public GridPos? TheFireWithinReachOf(Household household)
    {
        ArgumentNullException.ThrowIfNull(household);
        return TheMidwinterFireBurns && household.HomeTile is GridPos home && IsWithinTheFiresReach(home, MidwinterFire!.At) ? MidwinterFire.At : null;
    }

    /// <summary>Where somebody stands round it: the fountain's golden-angle turn (<see cref="PlaceAt"/>), a step or so from the flames.</summary>
    public Point PlaceAtTheFire(GridPos fire, Villager villager)
    {
        ArgumentNullException.ThrowIfNull(villager);
        Fixed away = (villager.Id & 1) == 0 ? Fixed.One : Fixed.FromRatio(7, 5); // both inside the open three by three
        return Point.CentreOf(fire) + new Point(away, Fixed.Zero).RotatedBy(Angle.FromRaw(unchecked((ushort)(villager.Id * GoldenAngleRaw))));
    }

    // ---------------------------------------------------------------
    //  The old tell the young (§6)
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐ Somebody reaches the fire. Of twelve to twenty-four, they hear one master of the neighbourhood talk: of their own trade where
    /// there is one to hear, else of another they have not mastered. Hashed, never drawn, so the same village hears the same stories.
    /// </summary>
    internal void StandAtTheFire(Villager villager)
    {
        villager.LastMidwinterFireDay = Today;
        if (MidwinterFire is null || !villager.CanWork || villager.AgeYears > Config.MidwinterFireTellsUntilAge)
        {
            return;
        }

        SkillRow? own = FindWorkplace(villager.WorkplaceId) is { IsSite: false } work ? SkillGrownBy(work.Kind) : null;
        var ofTheirs = new List<(Villager Master, int Skill)>();
        var ofAnother = new List<(Villager Master, int Skill)>();
        for (int i = 0; i < Villagers.Count; i++)
        {
            Villager master = Villagers[i];
            if (!master.Alive || master.LeftAtTick is not null || master.Id == villager.Id
                || FindHousehold(master.HouseholdId)?.HomeTile is not GridPos home || !IsWithinTheFiresReach(home, MidwinterFire.At))
            {
                continue;
            }

            for (int s = 0; s < master.Skills.Count; s++)
            {
                SkillProgress skill = master.Skills[s];
                if (skill.Mastered && villager.FindProgressIn(skill.SkillId) is not { Mastered: true })
                {
                    (skill.SkillId == own?.Id ? ofTheirs : ofAnother).Add((master, skill.SkillId));
                }
            }
        }

        List<(Villager Master, int Skill)> heard = ofTheirs.Count > 0 ? ofTheirs : ofAnother;
        if (heard.Count == 0)
        {
            return;
        }

        (Villager told, int trade) = heard[(int)(NameHash.Mix(Seed, villager.Id, NameHash.MidwinterFireSalt, Clock.Year) % (ulong)heard.Count)];
        villager.HeardSkill = trade;
        villager.HeardFrom = told.Id;
    }

    /// <summary>Whether what they heard at the fire still helps them at this skill — a year from the day they stood there.</summary>
    public bool HeardAtTheFire(Villager villager, int skill)
    {
        ArgumentNullException.ThrowIfNull(villager);
        return villager.HeardSkill == skill && skill != 0 && Today - villager.LastMidwinterFireDay < (4 * Config.DaysPerSeason);
    }

    /// <summary>⭐ Their page's line while it lasts — whose story, of what, what it does and until when — or null.</summary>
    public string? WhatTheyHeardAtTheFire(Villager villager)
    {
        ArgumentNullException.ThrowIfNull(villager);
        if (!HeardAtTheFire(villager, villager.HeardSkill) || SkillOf(villager.HeardSkill) is not SkillRow skill
            || FindVillager(villager.HeardFrom) is not Villager master)
        {
            return null;
        }

        string until = SimClock.FromTick((ulong)(villager.LastMidwinterFireDay - 1 + (4 * Config.DaysPerSeason)) * (ulong)Config.TicksPerDay, Config).SeasonAndYear();
        return $"Heard {master.Name}, a master of {skill.Name}, talk at the midwinter fire. Learns {skill.Name} "
            + $"{(Config.ApprenticeLearningBonusPercent == 100 ? "twice as fast" : $"{Config.ApprenticeLearningBonusPercent}% faster")} until {until}, "
            + "as if working beside a master.";
    }

    private SkillRow? SkillOf(int id)
    {
        for (int i = 0; i < Config.Skills.Count; i++)
        {
            if (Config.Skills[i].Id == id)
            {
                return Config.Skills[i];
            }
        }

        return null;
    }

    /// <summary>
    /// ⭐ A valley found again (D567) starts with neither custom (§9), and a house already dark when the band arrives is no woodpile
    /// left behind — the people who left it there were not their neighbours. Its wood is simply theirs to find.
    /// </summary>
    private void TheCustomsEndWithTheVillage()
    {
        MidwinterFire = null;
        Minstrel = null;
        for (int i = 0; i < Households.Count; i++)
        {
            Households[i].DarkSince = Households[i].HasHome && Config.MidwinterFire ? ulong.MaxValue : 0UL;
        }
    }

    // ---------------------------------------------------------------
    //  Saved
    // ---------------------------------------------------------------

    private JsonObject? MidwinterFireToSave() => MidwinterFire is not MidwinterFire f ? null : new JsonObject
    {
        ["found"] = f.FoundYear,
        ["family"] = f.Family,
        ["last_of_them"] = f.LastOfThemId,
        ["dark_since"] = SaveWriter.Hex(f.DarkSince),
        ["lit_by"] = f.LitById,
        ["year"] = f.Year,
        ["at"] = SaveWriter.GridPos(f.At),
        ["wood"] = f.Wood,
        ["from_dark_houses"] = f.FromDarkHouses,
        ["put_out"] = f.PutOut,
        ["winters"] = f.Winters,
        ["none_in"] = f.NoneInYear,
        ["none_because"] = (int)f.NoneBecause,
    };

    private static MidwinterFire MidwinterFireFromSave(SaveReader save) => new()
    {
        FoundYear = save.Int("found"),
        Family = save.String("family"),
        LastOfThemId = save.Int("last_of_them"),
        DarkSince = save.ULong("dark_since"),
        LitById = save.Int("lit_by"),
        Year = save.Int("year"),
        At = save.GridPos("at"),
        Wood = save.Int("wood"),
        FromDarkHouses = save.Int("from_dark_houses"),
        PutOut = save.Bool("put_out"),
        Winters = save.Int("winters"),
        NoneInYear = save.Int("none_in"),
        NoneBecause = (NoFireBecause)save.Int("none_because"),
    };
}
