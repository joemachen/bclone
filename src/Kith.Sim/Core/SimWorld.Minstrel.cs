using System.Text.Json.Nodes;
using Kith.Sim.Logging;
using Kith.Sim.Persistence;
using Kith.Sim.World;

namespace Kith.Sim.Core;

/// <summary>
/// ⭐ The minstrel (D1324, `specs/minstrels-and-bonfire.md §3.2, §5, §6`): drawn by <b>the name that fits the work</b> — a Smith who has
/// been five years a smith — and, from the first spring after it with a tavern open, walking in every six to ten years to sing three songs
/// about this village and nobody else's. The player chooses the one that sticks: hummed for a year, and its trade works a tenth faster.
/// And for a season from their first evening nobody needs to eat (§6.2, D1326) and everybody walks twice as fast (§6.3, D1331).
/// </summary>
/// <remarks>
/// <para>
/// One traveller, always the same, <c>minstrel_name</c> in every seed; never counted, never ageing, as the carter is. They ask for nothing
/// and wait for nothing: no tavern open, and they come the first spring there is one.
/// </para>
/// <para>
/// ⛔ <b>Nothing here draws on <c>Rng</c></b>: the years between, the day, the side and the verse are hashes of the seed. With
/// <c>minstrel_comes</c> off nothing here runs, and a village nobody's name has fitted hashes as it did.
/// </para>
/// </remarks>
public sealed partial class SimWorld
{
    /// <summary>The minstrel, or null in a valley whose names have never fitted.</summary>
    public Minstrel? Minstrel { get; set; }

    /// <summary>⭐ Every song sung here, oldest first, in the words it was sung in — the village's own, kept though the village ends.</summary>
    public List<SungSong> Songs { get; } = new();

    /// <summary>The minstrel at the tavern with songs to choose from, and the player yet to choose — what the chip offers.</summary>
    public bool MinstrelWaitsForAChoice => Minstrel?.Visit is { Arrived: true, Leaving: false, Chosen: false, Songs.Count: > 0 };

    /// <summary>⭐ Whether the village is too full of song to be hungry (§6.2, D1326): while it is, nobody's hunger rises.</summary>
    public bool NobodyNeedsToEat => Minstrel is { NotHungryUntil: > 0UL } m && Tick <= m.NotHungryUntil;

    /// <summary><i>"Nobody needs to eat until Day 14, Summer, Year 12: they are too full of Perrin's songs."</i>, or null.</summary>
    public string? WhyNobodyEats => NobodyNeedsToEat
        ? $"Nobody needs to eat until {SimClock.FromTick(Minstrel!.NotHungryUntil, Config)}: they are too full of {Config.MinstrelName}'s songs."
        : null;

    /// <summary>The song being hummed, or null.</summary>
    public SungSong? TheSongHummed =>
        Minstrel is { Humming: >= 0 } m && Tick < m.HummedUntil && m.Humming < Songs.Count ? Songs[m.Humming] : null;

    // ---------------------------------------------------------------
    //  The name that fits (§3.2)
    // ---------------------------------------------------------------

    /// <summary>
    /// Somebody living who has done the work of their name — carried, or born to — for <c>minstrel_name_years</c>: who, which name, which
    /// trade. The longest at it, then the first in the village's list. Null when nobody has. Asked once a season.
    /// </summary>
    public (Villager Who, TradeNameRow Name, SkillRow Skill)? TheNameThatFits()
    {
        (Villager, TradeNameRow, SkillRow)? best = null;
        int longest = (Config.MinstrelNameYears * Config.TicksPerYear) - 1;
        for (int i = 0; i < Villagers.Count; i++)
        {
            Villager v = Villagers[i];
            if (!v.Alive || v.Skills.Count == 0)
            {
                continue;
            }

            string? born = BornTo(v);
            for (int n = 0; n < Config.TradeNames.Count; n++)
            {
                TradeNameRow row = Config.TradeNames[n];
                if (row.Name != v.Surname && row.Name != born)
                {
                    continue;
                }

                for (int j = 0; j < row.Jobs.Count; j++)
                {
                    if (SkillGrownBy(row.Jobs[j]) is SkillRow skill && v.FindProgressIn(skill.Id) is SkillProgress done && done.Ticks > longest)
                    {
                        longest = done.Ticks;
                        best = (v, row, skill);
                    }
                }
            }
        }

        return best;
    }

    /// <summary>Every tick, from <c>RegionSystem</c>, after the carter: asked at a season's turn, or walking, singing, leaving.</summary>
    internal void TendTheMinstrel()
    {
        if (!Config.MinstrelComes)
        {
            return;
        }

        if (Minstrel is not null)
        {
            LetTheSongsWearThin(Minstrel);
        }

        if (Minstrel?.Visit is MinstrelVisit visit)
        {
            WalkTheMinstrel(Minstrel, visit);
            return;
        }

        if (Tick == 0UL || Tick % (ulong)Config.TicksPerDay != 0UL || Population == 0)
        {
            return;
        }

        if (Minstrel is null)
        {
            if (Tick % (ulong)Config.TicksPerSeason == 0UL && TheNameThatFits() is (Villager who, TradeNameRow name, SkillRow skill))
            {
                // The spring after: word has to get about first.
                Minstrel = new Minstrel { DrawnById = who.Id, DrawnByName = name.Name, DrawnBySkill = skill.Id, DrawnYear = Clock.Year, NextYear = Clock.Year + 1 };
                Log(LogLevel.Info, "minstrel", $"{who.FullName}'s name fits the work ({name.Name}, {skill.Name}); the minstrel may come from Year {Clock.Year + 1}.");
            }

            return;
        }

        // A day of the spring's first half by the seed, or the first free one after it; never while the carter is here.
        int day = (int)(NameHash.Mix(Seed, Minstrel.Visits, NameHash.MinstrelSalt, Clock.Year) % (ulong)Math.Max(1, Config.DaysPerSeason / 2));
        if (Clock.Season == Season.Spring && Clock.Year >= Minstrel.NextYear && Clock.DayOfSeason - 1 >= day && Carter is null && TheOpenTavern() is Workplace tavern)
        {
            TheMinstrelComes(Minstrel, tavern);
        }
    }

    /// <summary>Whether any tavern is open now — Lore's hint reads it (§3.4).</summary>
    public bool AnyTavernOpen => TheOpenTavern() is not null;

    /// <summary>The first tavern in the village's list that is open, or null.</summary>
    private Workplace? TheOpenTavern()
    {
        for (int i = 0; i < Workplaces.Count; i++)
        {
            if (Workplaces[i] is { Kind: JobKind.TavernKeeper, IsSite: false } tavern && TavernIsOpen(tavern))
            {
                return tavern;
            }
        }

        return null;
    }

    // ---------------------------------------------------------------
    //  The visit (§5)
    // ---------------------------------------------------------------

    private void TheMinstrelComes(Minstrel minstrel, Workplace tavern)
    {
        GridPos stand = DoorOf(tavern)?.Doorstep ?? tavern.Tile;
        int first = (int)(NameHash.Mix(Seed, minstrel.Visits, NameHash.MinstrelSalt, 2000) % 4UL);
        (int side, GridPos edge) = ASideToWalk(first, stand) ?? (first, stand);
        (List<GridPos> route, List<ulong> reached) = TheRoadBetween(edge, stand);
        minstrel.Visit = new MinstrelVisit { InSide = side, Stand = stand, Tavern = tavern.Id, Route = route, ReachedAt = reached };
        minstrel.Visits++;
        minstrel.LastYear = Clock.Year;
        int spread = (int)(NameHash.Mix(Seed, minstrel.Visits, NameHash.MinstrelSalt, 3000) % (ulong)(Config.MinstrelYearsSpread + 1));
        minstrel.NextYear = Clock.Year + Config.MinstrelYearsFloor + spread;

        if (minstrel.Visits > 1)
        {
            Narrate($"{Config.MinstrelName} the minstrel is on the {SideNames[side]} road again, making for {tavern.Name}. {Clock.SeasonAndYear()}.", LogCategory.Life);
            return;
        }

        RaiseMoment(
            $"A minstrel is on the {SideNames[side]} road",
            $"{Config.MinstrelName} walks from tavern to tavern and sings about whoever lives there. {WhoDrewTheMinstrel(minstrel)} They are making for "
            + $"{tavern.Name}, and will play there {EveningsInWords(Config.MinstrelStaysDays)}. {Clock.SeasonAndYear()}."
            + Moment.ParagraphBreak
            + $"They will sing about {Name}. {NobodyWillNeedToEat()}{EverybodyWillWalkFaster()}Choose the song you like best and the village goes on humming it: for a year, the trade in it works {FasterInWords()} faster.",
            stops: true,
            LogCategory.Discovery,
            new[] { MomentMark.Minstrel });
    }

    /// <summary><i>"They had heard, three villages off, of a Smith who really does work the forge: Eveth Smith, six years as a smith."</i></summary>
    public string WhoDrewTheMinstrel(Minstrel minstrel)
    {
        ArgumentNullException.ThrowIfNull(minstrel);
        TradeNameRow? name = Config.TradeNames.FirstOrDefault(n => n.Name == minstrel.DrawnByName);
        SkillRow? skill = Config.SkillWithId(minstrel.DrawnBySkill);
        if (FindVillager(minstrel.DrawnById) is not Villager who || name is null || skill is null)
        {
            return "They had heard, three villages off, of a name that fits its work.";
        }

        int years = (who.FindProgressIn(skill.Id)?.Ticks ?? 0) / Config.TicksPerYear;
        string born = who.Surname == name.Name ? string.Empty : $", born {WithArticle(name.Name)}";
        string old = name.OldWord.Length == 0 ? string.Empty : $" {name.OldWord}";
        return $"They had heard, three villages off, of {WithArticle(name.Name)} who really does {name.Work}: {who.FullName}{born}, {InWords(years)} years {skill.YearsPhrase}.{old}";
    }

    /// <summary>A side of the valley with a way in, the seed's first choice first, and where on it.</summary>
    private (int Side, GridPos Edge)? ASideToWalk(int first, GridPos goal)
    {
        for (int k = 0; k < 4; k++)
        {
            int side = (first + k) % 4;
            if (CheapestEdgeOn(side, goal) is GridPos edge)
            {
                return (side, edge);
            }
        }

        return null;
    }

    /// <summary>The road between two tiles on the one cost field, with the tick each tile is reached at a tile of plain ground a tick.</summary>
    private (List<GridPos> Route, List<ulong> ReachedAt) TheRoadBetween(GridPos from, GridPos to)
    {
        var route = new List<GridPos> { from };
        if (from != to)
        {
            route.AddRange(TravelCost.RouteFrom(from, to));
        }

        var reached = new List<ulong>(route.Count);
        int cost = 0;
        for (int i = 0; i < route.Count; i++)
        {
            cost += i == 0 ? 0 : TravelCost.CostToEnter(route[i]);
            reached.Add(Tick + (ulong)((cost + TravelCostField.BaseTileCost - 1) / TravelCostField.BaseTileCost));
        }

        return (route, reached);
    }

    private void WalkTheMinstrel(Minstrel minstrel, MinstrelVisit visit)
    {
        // A village that ended while they were in it: nobody to sing to.
        if (Population == 0)
        {
            minstrel.Visit = null;
            return;
        }

        if (Tick < visit.ReachedAt[^1])
        {
            return;
        }

        if (visit.Leaving)
        {
            minstrel.Visit = null;
            return;
        }

        if (!visit.Arrived)
        {
            visit.Arrived = true;
            visit.ArrivedAt = Tick;
            ChooseWhatToSing(minstrel, visit);
            FillTheVillageWithSong(minstrel);
            PutASpringInTheirStep(minstrel);
            string sings = visit.Songs.Count == 0
                ? "There is nothing new to sing about since last time, so they are playing the old ones."
                : $"They are singing {ListOf(visit.Songs.Select(s => $"“{Songs[s].Title}”").ToList())}.";
            Narrate($"{Config.MinstrelName} the minstrel is playing at {FindWorkplace(visit.Tavern)?.Name ?? "the tavern"}. {sings}{(WhatTheSongsDo is string does ? $" {does}" : string.Empty)}", LogCategory.Life);
            return;
        }

        bool itStands = FindWorkplace(visit.Tavern) is { IsSite: false };
        if (itStands && Tick < visit.ArrivedAt + (ulong)(Config.MinstrelStaysDays * Config.TicksPerDay))
        {
            return;
        }

        // ⭐ Nobody chose (§6): the village hums the minstrel's own favourite.
        if (!visit.Chosen && visit.Songs.Count > 0)
        {
            HumFrom(minstrel, visit, 0);
        }

        int first = (int)(NameHash.Mix(Seed, minstrel.Visits, NameHash.MinstrelSalt, 4000) % 4UL);
        (int side, GridPos edge) = ASideToWalk(first, visit.Stand) ?? (visit.InSide, visit.Stand);
        visit.OutSide = side;
        visit.Leaving = true;
        (visit.Route, visit.ReachedAt) = TheRoadBetween(visit.Stand, edge);
        string humming = TheSongHummed is SungSong song
            ? $" The village goes on humming “{song.Title}”: {Config.SkillWithId(song.Skill)?.Name} goes {FasterInWords()} faster until {SimClock.FromTick(minstrel.HummedUntil, Config).SeasonAndYear()}."
            : string.Empty;
        Narrate($"{Config.MinstrelName} the minstrel has gone, by the {SideNames[side]} road.{humming}", LogCategory.Life);
    }

    /// <summary>
    /// ⭐ Nobody needs to eat for <c>song_fills_days</c> from now (§6.2). ⛔ Whoever is hungry at this moment is as if they had just eaten:
    /// hunger that only stopped rising would leave the starving to starve, and a village all set to nought would sit down to eat as one.
    /// </summary>
    private void FillTheVillageWithSong(Minstrel minstrel)
    {
        if (Config.SongFillsDays <= 0)
        {
            return;
        }

        minstrel.NotHungryUntil = Tick + (ulong)(Config.SongFillsDays * Config.TicksPerDay);
        for (int i = 0; i < Villagers.Count; i++)
        {
            Villager v = Villagers[i];
            if (v.Alive && v.Hunger >= Config.EatThreshold)
            {
                v.Hunger = Math.Max(0, v.Hunger - Config.EatReducesHunger);
                v.TicksAtMaxHunger = 0;
            }
        }
    }

    private string NobodyWillNeedToEat() => Config.SongFillsDays <= 0 ? string.Empty
        : $"From the first evening nobody here needs to eat for {ASeasonOrDays(Config.SongFillsDays)}: they are too full of song. ";

    /// <summary><i>"a season"</i>, or the days where the config says another length.</summary>
    public string ASeasonOrDays(int days) => days == Config.DaysPerSeason ? "a season" : days == 1 ? "a day" : $"{InWords(days)} days";

    // ---------------------------------------------------------------
    //  The song that sticks (§6)
    // ---------------------------------------------------------------

    /// <summary>⭐ The player's choice: this visit's <paramref name="which"/>th song is the one the village hums, for a year from now. Once a visit.</summary>
    public bool ChooseTheSong(int which)
    {
        if (!MinstrelWaitsForAChoice || Minstrel!.Visit is not MinstrelVisit visit || which < 0 || which >= visit.Songs.Count)
        {
            return false;
        }

        HumFrom(Minstrel, visit, which);
        SungSong song = Songs[visit.Songs[which]];
        Narrate(
            $"The whole village is humming “{song.Title}”. {Capitalised(Config.SkillWithId(song.Skill)?.Name ?? string.Empty)} goes {FasterInWords()} faster until "
            + $"{SimClock.FromTick(Minstrel.HummedUntil, Config).SeasonAndYear()}.",
            LogCategory.Life);
        return true;
    }

    private void HumFrom(Minstrel minstrel, MinstrelVisit visit, int which)
    {
        visit.Chosen = true;
        Songs[visit.Songs[which]].Hummed = true;
        minstrel.Humming = visit.Songs[which];
        minstrel.HummedUntil = Tick + (ulong)Config.TicksPerYear;
        minstrel.HumCarry = 0;
    }

    /// <summary>Whether a trade's work is of the kind a tune quickens: every one whose work is actions begun, and the builder's.</summary>
    /// <remarks>⛔ The rest — carrying, keeping a post, a tavern, a chapel, the hives — are walks and standing, which nothing quickens; and nobody digs a grave to a tune.</remarks>
    public static bool ATuneQuickens(JobKind trade) =>
        trade is not (JobKind.Marketer or JobKind.Merchant or JobKind.TavernKeeper or JobKind.Groundskeeper or JobKind.Priest or JobKind.Beekeeper);

    private bool IsHummed(JobKind trade) => TheSongHummed is SungSong song && SkillGrownBy(trade)?.Id == song.Skill;

    /// <summary>
    /// ⭐ An action's ticks under the song (§6): each adds its tenth to what is owed, and whole ticks owed come off — so over a year a tenth is
    /// a tenth, however short the actions, and no action takes none. The builder's share is <see cref="HumWorkThisTick"/>'s.
    /// </summary>
    private int HummedAlong(JobKind trade, int ticks)
    {
        if (trade == JobKind.Builder || !IsHummed(trade))
        {
            return ticks;
        }

        Minstrel!.HumCarry += ticks * Config.SongFasterPercent;
        int off = Math.Min(ticks - 1, Minstrel.HumCarry / 100);
        if (off <= 0)
        {
            return ticks;
        }

        Minstrel.HumCarry -= off * 100;
        return ticks - off;
    }

    /// <summary>The extra units of a site's work a hummed tune does this tick — the builder's tool's own shape (<see cref="ToolWorkThisTick"/>).</summary>
    public int HumWorkThisTick()
    {
        int faster = Config.SongFasterPercent;
        if (faster <= 0 || faster >= 100 || !IsHummed(JobKind.Builder))
        {
            return 0;
        }

        long t = (long)Tick;
        return (int)((((t + 1) * faster) / (100 - faster)) - ((t * faster) / (100 - faster)));
    }

    /// <summary>What a trade's card says while its song is hummed, or null: <i>"The village is humming “The Notion”: the work here goes a tenth faster until Spring, Year 12."</i></summary>
    public string? WhatIsHummedAt(JobKind trade) => IsHummed(trade) && ATuneQuickens(trade)
        ? $"The village is humming “{TheSongHummed!.Title}”: the work here goes {FasterInWords()} faster until {SimClock.FromTick(Minstrel!.HummedUntil, Config).SeasonAndYear()}."
        : null;

    /// <summary><i>"a tenth"</i>, or the number where the config says another.</summary>
    public string FasterInWords() => Config.SongFasterPercent switch
    {
        5 => "a twentieth",
        10 => "a tenth",
        20 => "a fifth",
        25 => "a quarter",
        _ => $"{Config.SongFasterPercent}%",
    };

    private static string EveningsInWords(int days) => days == 1 ? "one evening" : $"{InWords(days)} evenings";

    // ---------------------------------------------------------------
    //  Saved
    // ---------------------------------------------------------------

    private JsonArray? SongsToSave() => Songs.Count == 0 ? null : new JsonArray(Songs.Select(s => (JsonNode)new JsonObject
    {
        ["key"] = s.Key,
        ["kind"] = (int)s.Kind,
        ["year"] = s.Year,
        ["skill"] = s.Skill,
        ["title"] = s.Title,
        ["lines"] = string.Join("\n", s.Lines),
        ["hummed"] = s.Hummed,
    }).ToArray());

    private void SongsFromSave(IEnumerable<SaveReader> songs)
    {
        Songs.Clear();
        foreach (SaveReader s in songs)
        {
            Songs.Add(new SungSong
            {
                Key = s.String("key"),
                Kind = (SongKind)s.Int("kind"),
                Year = s.Int("year"),
                Skill = s.Int("skill"),
                Title = s.String("title"),
                Lines = s.String("lines").Split('\n'),
                Hummed = s.Bool("hummed"),
            });
        }
    }

    private JsonObject? MinstrelToSave() => Minstrel is not Minstrel m ? null : new JsonObject
    {
        ["drawn_by"] = m.DrawnById,
        ["drawn_name"] = m.DrawnByName,
        ["drawn_skill"] = m.DrawnBySkill,
        ["drawn_year"] = m.DrawnYear,
        ["next_year"] = m.NextYear,
        ["visits"] = m.Visits,
        ["last_year"] = m.LastYear,
        ["humming"] = m.Humming,
        ["hummed_until"] = SaveWriter.Hex(m.HummedUntil),
        ["hum_carry"] = m.HumCarry,
        ["not_hungry_until"] = SaveWriter.Hex(m.NotHungryUntil),
        ["springy_until"] = SaveWriter.Hex(m.SpringyUntil),
        ["visit"] = m.Visit is not MinstrelVisit v ? null : new JsonObject
        {
            ["in_side"] = v.InSide,
            ["out_side"] = v.OutSide,
            ["stand"] = SaveWriter.GridPos(v.Stand),
            ["tavern"] = v.Tavern,
            ["route"] = SaveWriter.GridPositions(v.Route),
            ["leg_from"] = SaveWriter.Hex(v.ReachedAt[0]),
            ["reached_at"] = SaveWriter.Ints(v.ReachedAt.Select(t => (int)(t - v.ReachedAt[0]))),
            ["arrived"] = v.Arrived,
            ["arrived_at"] = SaveWriter.Hex(v.ArrivedAt),
            ["leaving"] = v.Leaving,
            ["songs"] = SaveWriter.Ints(v.Songs),
            ["chosen"] = v.Chosen,
        },
    };

    private static Minstrel MinstrelFromSave(SaveReader save)
    {
        var minstrel = new Minstrel
        {
            DrawnById = save.Int("drawn_by"),
            DrawnByName = save.String("drawn_name"),
            DrawnBySkill = save.Int("drawn_skill"),
            DrawnYear = save.Int("drawn_year"),
            NextYear = save.Int("next_year"),
            Visits = save.Int("visits"),
            LastYear = save.Int("last_year"),
            Humming = save.Int("humming"),
            HummedUntil = save.ULong("hummed_until"),
            HumCarry = save.Int("hum_carry"),
            NotHungryUntil = save.NullableULong("not_hungry_until") ?? 0UL, // saves from before D1326 have none
            SpringyUntil = save.NullableULong("springy_until") ?? 0UL, // nor from before D1331
        };
        if (save.NullableObject("visit") is SaveReader v)
        {
            minstrel.Visit = new MinstrelVisit
            {
                InSide = v.Int("in_side"),
                OutSide = v.Int("out_side"),
                Stand = v.GridPos("stand"),
                Tavern = v.Int("tavern"),
                Route = v.GridPositions("route"),
                ReachedAt = v.Ints("reached_at").Select(t => v.ULong("leg_from") + (ulong)t).ToList(),
                Arrived = v.Bool("arrived"),
                ArrivedAt = v.ULong("arrived_at"),
                Leaving = v.Bool("leaving"),
                Chosen = v.Bool("chosen"),
            };
            minstrel.Visit.Songs.AddRange(v.Ints("songs"));
        }

        return minstrel;
    }
}
