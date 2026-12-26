using Kith.Sim.Logging;
using Kith.Sim.World;

namespace Kith.Sim.Core;

/// <summary>
/// ⭐ THE HOLDING PEN (`specs/holding-pen.md`, D1342–D1343; Joe, 2026-12-20: <i>"there needs to be a holding pen for animals that dont yet
/// have a barn"</i>, his calls <i>"All as recommended"</i>). Where beasts with no barn wait, what they eat, and where every beast goes when
/// the place it was in is gone.
/// </summary>
/// <remarks>
/// <para>
/// <b>One door for every beast that needs a place</b> (<see cref="HouseTheBeasts"/>): the boat's, Tobin's, a pulled-down barn's, a pen's,
/// a shrunk pasture's — a barn of their kind with room first, lowest id (W2), then the nearest pen with room, and whatever no place takes
/// is said and gone. Slice A moves them at once; slice B walks them (§5.8).
/// </para>
/// <para>
/// ⛔ <b>Nothing here runs per tick.</b> The pens' winter, the barn taking from a pen and the autumn's word run on the herd's daily beat
/// (<see cref="TendTheHerds"/>); the feed errand's questions are asked when a laborer decides, as <see cref="CarriersAt"/> is.
/// </para>
/// </remarks>
public sealed partial class SimWorld
{
    // ---------------------------------------------------------------
    //  §5.1 — room and head
    // ---------------------------------------------------------------

    /// <summary>Every head in a pen, of every kind.</summary>
    public int HeadIn(Pen pen)
    {
        ArgumentNullException.ThrowIfNull(pen);
        return pen.Head;
    }

    /// <summary>
    /// Room for more in a pen — none while it is fallen in (P1) or nobody can walk to it (W7).
    /// </summary>
    public int RoomIn(Pen pen)
    {
        ArgumentNullException.ThrowIfNull(pen);
        return pen.Closed || !PenIsReachable(pen) ? 0 : Math.Max(0, pen.Holds - pen.Head - WalkingTo(DroveGoal.Pen, pen.Id));
    }

    /// <summary>Whether the village can walk to a pen (W7) — the one field's answer, from the first home.</summary>
    private bool PenIsReachable(Pen pen) => TravelCost.CanReach(FirstHomeOrFoundingSite(), pen.Tile);

    /// <summary>Room for more in every pen together.</summary>
    private int RoomInThePens()
    {
        int room = 0;
        for (int i = 0; i < Pens.Count; i++)
        {
            room += RoomIn(Pens[i]);
        }

        return room;
    }

    /// <summary>What a pen's beasts eat on a winter day — each kind's <c>hay_per_head_per_winter_day</c>.</summary>
    public int PenEatsADay(Pen pen)
    {
        ArgumentNullException.ThrowIfNull(pen);
        int eats = 0;
        for (int k = 0; k < pen.HeadByKind.Count && k < Config.Animals.Count; k++)
        {
            eats += pen.HeadByKind[k] * Config.Animals[k].HayPerHeadPerWinterDay;
        }

        return eats;
    }

    /// <summary>The feed a pen wants for its winter (P4): what its beasts eat a winter day, every day of the winter.</summary>
    public int PenFeedWanted(Pen pen) => PenEatsADay(pen) * Config.DaysPerSeason;

    // ---------------------------------------------------------------
    //  The one door — every beast that needs a place (W2)
    // ---------------------------------------------------------------

    /// <summary>
    /// Room for <paramref name="kind"/> in a barn: a standing, open barn that keeps the kind, or one never picked and empty, which then
    /// takes it (P10) — its pasture's head for that kind, less the head it has.
    /// </summary>
    internal int BarnRoomFor(Workplace barn, int kind)
    {
        if (barn.Kind != JobKind.Herdsman || barn.IsSite || barn.Closed || kind < 0 || kind >= Config.Animals.Count)
        {
            return 0;
        }

        int walking = WalkingTo(DroveGoal.Barn, barn.Id); // §5.8: the head on its way speaks for its room
        if (Keeps(barn, kind) && (barn.HerdHead > 0 || barn.HerdKind is not null || walking > 0))
        {
            return Math.Max(0, PastureFor(barn) - barn.HerdHead - walking);
        }

        if (barn.HerdKind is not null || barn.HerdHead != 0 || walking > 0)
        {
            return 0;
        }

        AnimalRow animal = Config.Animals[kind];
        int tiles = animal.Grazes == Grazing.Wood ? WoodedPastureOf(barn) : Zones.WorkGroundTiles(barn.Id);
        return tiles / animal.PastureTilesPerHead;
    }

    /// <summary>
    /// ⭐ THE ONE DOOR (§5.4–§5.6, W2): <paramref name="head"/> of <paramref name="kind"/> set off, on their own feet (W1, §5.8), for the barns
    /// of their kind with room in id order — a never-picked empty barn taking the kind the moment they set out (P10) — then the pens with room
    /// nearest <paramref name="from"/>; whatever no place takes walks off the valley by its nearest edge (W4). Returns the head no place
    /// could take; <paramref name="went"/> names each place and how many set off for it, for the words.
    /// </summary>
    internal int HouseTheBeasts(int kind, int head, GridPos from, string fromWords, List<(string Name, int Head)> went,
        Workplace? notBarn = null, Pen? notPen = null)
    {
        for (int i = 0; i < Workplaces.Count && head > 0; i++)
        {
            Workplace barn = Workplaces[i];
            if (ReferenceEquals(barn, notBarn))
            {
                continue;
            }

            int room = BarnRoomFor(barn, kind);
            if (room <= 0)
            {
                continue;
            }

            if (barn.HerdKind is null && barn.HerdHead == 0)
            {
                barn.HerdKind = kind == 0 ? null : kind;
            }

            int sent = Math.Min(room, head);
            SetADroveOff(kind, sent, from, fromWords, DroveGoal.Barn, barn.Id, GateOf(barn));
            head -= sent;
            went.Add(($"{barn.Name}'s pasture", sent));
        }

        while (head > 0 && NearestPenWithRoom(from, notPen) is Pen pen)
        {
            int sent = Math.Min(RoomIn(pen), head);
            SetADroveOff(kind, sent, from, fromWords, DroveGoal.Pen, pen.Id, pen.Tile);
            head -= sent;
            went.Add((pen.Name, sent));
        }

        _ = WalkThemOff(kind, head, from, fromWords);
        return head;
    }

    /// <summary>The pen with room nearest <paramref name="from"/> by the one field — the lower id on a tie — or null.</summary>
    private Pen? NearestPenWithRoom(GridPos from, Pen? not)
    {
        Pen? best = null;
        int cheapest = int.MaxValue;
        for (int i = 0; i < Pens.Count; i++)
        {
            Pen pen = Pens[i];
            if (ReferenceEquals(pen, not) || RoomIn(pen) <= 0)
            {
                continue;
            }

            int cost = TravelCost.Cost(from, pen.Tile);
            if (cost == TravelCostField.Unreachable)
            {
                cost = int.MaxValue - 1;
            }

            if (cost < cheapest)
            {
                cheapest = cost;
                best = pen;
            }
        }

        return best;
    }

    /// <summary>"Pen 1", or "barn 2 (4) and pen 1 (8)" — where beasts went, in the order they went there.</summary>
    private static string WentTo(List<(string Name, int Head)> went)
    {
        if (went.Count == 1)
        {
            return went[0].Name;
        }

        var parts = went.Select(w => $"{w.Name} ({w.Head})").ToList();
        return string.Join(", ", parts.Take(parts.Count - 1)) + " and " + parts[^1];
    }

    /// <summary>The plural of an animal row, as the log writes it.</summary>
    private string PluralOf(int kind) => Config.Animals[kind].Plural.ToLowerInvariant();

    // ---------------------------------------------------------------
    //  §5.5 — a barn or a pen pulled down
    // ---------------------------------------------------------------

    /// <summary>
    /// ⛔⛔ THE BUG FOUND DESIGNING THE PEN (D1342, §5.5): <c>RetireWorkplace</c> dropped a barn's fence and workers and never its
    /// <see cref="Workplace.HerdHead"/>, so the herd left the world with the barn's workplace, and the log named only the logs. Now every
    /// beast goes through the one door, and the log says where each went — or that they had nowhere and were driven off the valley.
    /// </summary>
    private void SendTheHerdAway(Workplace barn)
    {
        if (barn.HerdHead <= 0 || AnimalOf(barn) is null)
        {
            barn.HerdHead = 0;
            return;
        }

        int kind = barn.HerdKind ?? 0;
        int head = barn.HerdHead;
        barn.HerdHead = 0;
        var went = new List<(string Name, int Head)>();
        int lost = HouseTheBeasts(kind, head, barn.Tile, barn.Name, went, notBarn: barn);
        Narrate($"{Capitalised(barn.Name)} was pulled down — {WhereTheyWent(kind, head, went, lost)}. {Clock.SeasonAndYear()}.",
            lost > 0 ? LogCategory.Warning : LogCategory.Life);
    }

    /// <summary>"its 12 sheep set off for pen 1, and 2 had nowhere to go and are walking off the valley" — and each shorter case.</summary>
    private string WhereTheyWent(int kind, int head, List<(string Name, int Head)> went, int lost)
    {
        string plural = PluralOf(kind);
        if (went.Count == 0)
        {
            return $"its {head} {plural} had nowhere to go and are walking off the valley";
        }

        string housed = $"its {head} {plural} set off for {WentTo(went)}";
        return lost > 0 ? $"{housed}, and {lost} had nowhere to go and are walking off the valley" : housed;
    }

    /// <summary>
    /// ⭐ The question before pulling down a barn or a pen whose beasts some would be lost (call 6, §5.5; `pull-down-word.md` call 2) —
    /// null when every one has room somewhere, because nothing is lost.
    /// </summary>
    private string? WhatPullingDownLosesOfTheBeasts(GridPos tile)
    {
        if (PenCovering(tile) is Pen pen)
        {
            int room = RoomElsewhere(-1, null, pen);
            return pen.Head > room ? BeastsWithNoRoom($"Its {pen.Head} beasts", pen.Head, room) : null;
        }

        if (StandingWorkplaceCovering(tile) is { Kind: JobKind.Herdsman, HerdHead: > 0 } barn && AnimalOf(barn) is not null)
        {
            int room = RoomElsewhere(barn.HerdKind ?? 0, barn, null);
            return barn.HerdHead > room ? BeastsWithNoRoom($"Its {barn.HerdHead} {PluralOf(barn.HerdKind ?? 0)}", barn.HerdHead, room) : null;
        }

        return null;
    }

    private static string BeastsWithNoRoom(string its, int head, int room) =>
        room == 0
            ? $"{its} have nowhere to go and will wander off the valley — build a pen first to keep them."
            : $"{its} have room for only {room} — {head - room} will wander off the valley. Build a pen first to keep them.";

    /// <summary>Room for <paramref name="kind"/> (−1: a pen's mixed beasts, the pens alone counted) outside one barn or pen.</summary>
    private int RoomElsewhere(int kind, Workplace? notBarn, Pen? notPen)
    {
        int room = 0;
        if (kind >= 0)
        {
            for (int i = 0; i < Workplaces.Count; i++)
            {
                if (!ReferenceEquals(Workplaces[i], notBarn))
                {
                    room += BarnRoomFor(Workplaces[i], kind);
                }
            }
        }

        for (int i = 0; i < Pens.Count; i++)
        {
            if (!ReferenceEquals(Pens[i], notPen))
            {
                room += RoomIn(Pens[i]);
            }
        }

        return room;
    }

    /// <summary>
    /// Pull a pen down (P9): its beasts through the one door, its feed set down where it stood (D162's rule), half its logs back.
    /// </summary>
    public void Demolish(Pen pen)
    {
        ChangedOutsideTheTick();
        ArgumentNullException.ThrowIfNull(pen);
        StandingChanged();
        if (!Pens.Remove(pen))
        {
            throw new ArgumentException($"{pen.Name} is not standing.", nameof(pen));
        }

        var said = new List<string>();
        for (int kind = 0; kind < pen.HeadByKind.Count && kind < Config.Animals.Count; kind++)
        {
            int head = pen.HeadOf(kind);
            if (head <= 0)
            {
                continue;
            }

            pen.TakeHead(kind, head);
            var went = new List<(string Name, int Head)>();
            int lost = HouseTheBeasts(kind, head, pen.Tile, pen.Name, went, notPen: pen);
            said.Add(WhereTheyWent(kind, head, went, lost));
        }

        SetDownFeed(pen.Tile, Goods.Hay, pen.FeedHay);
        SetDownFeed(pen.Tile, Goods.Barley, pen.FeedBarley);
        SetDownFeed(pen.Tile, Goods.Wheat, pen.FeedWheat);
        int feed = pen.FeedHeld;
        pen.FeedHay = 0;
        pen.FeedBarley = 0;
        pen.FeedWheat = 0;

        IReadOnlyList<MaterialCost> back = RefundFor(BuildingRecipe.For(pen.Kind, Config));
        string recovered = ReturnToStore(pen.Tile, back);
        string beasts = said.Count == 0 ? string.Empty : " — " + string.Join("; ", said);
        string down = feed > 0 ? $"; its {feed} feed is on the ground where it stood" : string.Empty;
        Narrate($"{Capitalised(pen.Name)} was pulled down{beasts}{down}. {recovered} recovered. {Clock.SeasonAndYear()}.",
            LogCategory.Building);
    }

    private void SetDownFeed(GridPos at, Goods goods, int amount)
    {
        if (amount > 0)
        {
            SetDown(at, goods, amount);
        }
    }

    // ---------------------------------------------------------------
    //  Raised — and what was waiting for it (call 9)
    // ---------------------------------------------------------------

    /// <summary>A finished pen site becomes a pen — and the first pen built takes an old save's beasts owed by Tobin (call 9, §5.7).</summary>
    private void RaiseAPen(BuildingRow row, BuildingKind kind, Point position, string name, Angle facing)
    {
        StandingChanged();
        var pen = new Pen
        {
            Id = NextPenId++,
            Position = position,
            Name = name,
            Kind = kind,
            Holds = row.HoldsHead,
            RaisedAtTick = Tick,
            Facing = facing,
            ExtentWidth = row.ExtentWidth,
            ExtentHeight = row.ExtentHeight,
        };
        Pens.Add(pen);
        Narrate($"{Capitalised(name)} stands — up to {row.HoldsHead} beasts with no barn to go to can wait in it. {Clock.SeasonAndYear()}.",
            LogCategory.Building);
        LandOwedBeastsWithRoom(); // call 9: an old save's beasts owed by Tobin go to the first pen built (§5.7)
    }

    // ---------------------------------------------------------------
    //  §5.2 — the daily beat: the winter, the word in autumn, a barn taking from a pen
    // ---------------------------------------------------------------

    /// <summary>The pens' day, on the herd's beat — the day's first tick only, from <see cref="TendTheHerds"/>.</summary>
    private void TendThePens()
    {
        if (Pens.Count == 0 || Config.Animals.Count == 0)
        {
            return;
        }

        bool newYear = Clock.Season == Season.Spring && Clock.DayOfSeason == 1;
        bool fallBegins = Clock.Season == Season.Fall && Clock.DayOfSeason == 1;
        for (int i = 0; i < Pens.Count; i++)
        {
            Pen pen = Pens[i];
            if (newYear)
            {
                pen.GrainSaidThisWinter = 0;
            }

            if (pen.Head == 0)
            {
                continue;
            }

            if (fallBegins)
            {
                WarnOfAPensWinter(pen);
            }

            if (Clock.IsWinter)
            {
                FeedThePen(pen);
            }
        }

        LetTheBarnsTakeFromThePens();
    }

    /// <summary>
    /// ⭐ §5.4 (call 5): a barn takes from a pen the day it has room — pens in id order, kinds in id order, through the one door's barns
    /// alone (never pen to pen).
    /// </summary>
    private void LetTheBarnsTakeFromThePens()
    {
        for (int i = 0; i < Pens.Count; i++)
        {
            Pen pen = Pens[i];
            for (int kind = 0; kind < pen.HeadByKind.Count && kind < Config.Animals.Count; kind++)
            {
                int head = pen.HeadOf(kind);
                if (head <= 0)
                {
                    continue;
                }

                for (int b = 0; b < Workplaces.Count && head > 0; b++)
                {
                    Workplace barn = Workplaces[b];
                    int room = BarnRoomFor(barn, kind);
                    if (room <= 0)
                    {
                        continue;
                    }

                    if (barn.HerdKind is null && barn.HerdHead == 0)
                    {
                        barn.HerdKind = kind == 0 ? null : kind;
                    }

                    int moved = Math.Min(room, head);
                    pen.TakeHead(kind, moved);
                    SetADroveOff(kind, moved, pen.Tile, pen.Name, DroveGoal.Barn, barn.Id, GateOf(barn)); // §5.8: they walk there
                    head -= moved;
                    Narrate($"The {moved} {PluralOf(kind)} in {pen.Name} set off for {barn.Name}'s pasture. {Clock.SeasonAndYear()}.",
                        LogCategory.Life);
                }
            }
        }
    }

    /// <summary>"sheep", or "beasts" for a pen of more than one kind — the log's word for what is in it.</summary>
    private string WhatIsIn(Pen pen)
    {
        int kinds = 0;
        int only = 0;
        for (int k = 0; k < pen.HeadByKind.Count && k < Config.Animals.Count; k++)
        {
            if (pen.HeadByKind[k] > 0)
            {
                kinds++;
                only = k;
            }
        }

        return kinds == 1 ? PluralOf(only) : "beasts";
    }

    /// <summary>
    /// A winter day in a pen (§5.2): hay first, then barley, then wheat, the log saying so once a winter; too little, and the beasts eat it
    /// all and one of the kind with the most head starves (P7).
    /// </summary>
    private void FeedThePen(Pen pen)
    {
        int wanted = PenEatsADay(pen);
        int fromHay = Math.Min(wanted, pen.FeedHay);
        pen.FeedHay -= fromHay;
        wanted -= fromHay;
        if (wanted > 0 && pen.FeedBarley > 0)
        {
            int eaten = Math.Min(wanted, pen.FeedBarley);
            pen.FeedBarley -= eaten;
            wanted -= eaten;
            SayTheGrain(pen, 1, "barley", "there was no hay");
        }

        if (wanted > 0 && pen.FeedWheat > 0)
        {
            int eaten = Math.Min(wanted, pen.FeedWheat);
            pen.FeedWheat -= eaten;
            wanted -= eaten;
            SayTheGrain(pen, 2, "wheat", "there was no hay or barley");
        }

        if (wanted <= 0)
        {
            return;
        }

        int most = -1;
        for (int k = 0; k < pen.HeadByKind.Count && k < Config.Animals.Count; k++)
        {
            if (pen.HeadByKind[k] > 0 && (most < 0 || pen.HeadByKind[k] > pen.HeadByKind[most]))
            {
                most = k;
            }
        }

        if (most < 0)
        {
            return;
        }

        pen.TakeHead(most, 1);
        Narrate($"One of the {PluralOf(most)} in {pen.Name} starved — there was no hay, nor barley or wheat to spare. "
            + $"{pen.Head} left. {Clock.SeasonAndYear()}.", LogCategory.Warning);
    }

    private void SayTheGrain(Pen pen, int which, string grain, string why)
    {
        if (pen.GrainSaidThisWinter >= which)
        {
            return;
        }

        pen.GrainSaidThisWinter = which;
        Narrate($"The {WhatIsIn(pen)} in {pen.Name} ate {grain} — {why}. {Clock.SeasonAndYear()}.");
    }

    /// <summary>
    /// ⭐ The autumn's word (P8): at Fall's first day a pen with beasts says what its winter needs — a warning only if it will starve: not
    /// enough in the pen, the village's spare hay and its spare grain together. Grain covering it is news, not a warning.
    /// </summary>
    private void WarnOfAPensWinter(Pen pen)
    {
        int wanted = PenFeedWanted(pen);
        int held = pen.FeedHeld;
        if (wanted <= held)
        {
            return;
        }

        int hay = SpareHayAnywhere();
        int grain = GrainToSpare(Goods.Barley) + GrainToSpare(Goods.Wheat);
        string head = $"The {pen.Head} {WhatIsIn(pen)} in {pen.Name} need {wanted} hay for the winter";
        if (held + hay >= wanted)
        {
            return;
        }

        if (held + hay + grain >= wanted)
        {
            Narrate($"{head} and there is not hay enough to be had — the pen will feed them barley or wheat. {Clock.SeasonAndYear()}.");
            return;
        }

        string short_ = hay + grain == 0
            ? "there is none to be had, nor barley or wheat to spare"
            : $"only {hay + grain} hay or grain to be had";
        string answer = APostCanStand ? "Buy hay at the post, or build a barn with a pasture." : "Build a barn with a pasture.";
        Narrate($"{head} and {short_}. {answer} {Clock.SeasonAndYear()}.", LogCategory.Warning);
    }

    // ---------------------------------------------------------------
    //  §5.3 — what can be carried to a pen (P5, P6)
    // ---------------------------------------------------------------

    /// <summary>The food the village keeps for its own winter — <c>VillageEconomy</c>'s floor, the stock limits' (P6).</summary>
    internal int FoodFloor() => VillageEconomy.SurvivalFloorFor(Config, Goods.Produce, Population, Households.Count);

    /// <summary>
    /// ⭐ P6: barley or wheat a pen may have — what the stores hold of it, never past what the village holds above its own winter's food.
    /// Beasts never eat the people's bread.
    /// </summary>
    internal int GrainToSpare(Goods grain)
    {
        int spare = TotalFood() - FoodFloor();
        return spare <= 0 ? 0 : Math.Min(InStores(grain), spare);
    }

    /// <summary>⭐ P5: the hay a store may give a pen — all a post's, and of a barn's only what it holds above its own herd's winter.</summary>
    internal int SpareHayIn(StoreBuilding store)
    {
        ArgumentNullException.ThrowIfNull(store);
        int hay = store.Store[Goods.Hay];
        if (hay <= 0 || store.Closed)
        {
            return 0;
        }

        if (store.Kind == StoreKind.Barn && StandingWorkplaceCovering(store.Tile) is { Kind: JobKind.Herdsman } barn)
        {
            return Math.Max(0, hay - WinterHayWanted(barn));
        }

        return hay;
    }

    /// <summary>The hay every store could give a pen.</summary>
    private int SpareHayAnywhere()
    {
        int hay = 0;
        for (int i = 0; i < StoreBuildings.Count; i++)
        {
            hay += SpareHayIn(StoreBuildings[i]);
        }

        return hay;
    }

    /// <summary>The feed on its way to a pen — what laborers carry to it, and an armful for each still fetching.</summary>
    internal int FeedOnItsWayTo(Pen pen)
    {
        int coming = 0;
        for (int i = 0; i < Villagers.Count; i++)
        {
            Villager villager = Villagers[i];
            if (villager.Alive && villager.FeedPenId == pen.Id)
            {
                coming += villager.State == VillagerState.CarryingFeed ? FeedIn(villager.Carried) : Config.CarryCapacity;
            }
        }

        return coming;
    }

    /// <summary>The hay, barley and wheat in an armful.</summary>
    internal static int FeedIn(Stockpile carried) => carried[Goods.Hay] + carried[Goods.Barley] + carried[Goods.Wheat];

    /// <summary>Whether the feed is carried now (P4): from the first day of autumn and through the winter.</summary>
    private bool FeedIsCarried => Clock.Season == Season.Fall || Clock.IsWinter;

    /// <summary>What a pen still wants carried — its winter, less what it holds and what is on its way; 0 out of season.</summary>
    internal int FeedStillWanted(Pen pen)
    {
        if (!FeedIsCarried || pen.Head == 0)
        {
            return 0;
        }

        return Math.Max(0, PenFeedWanted(pen) - pen.FeedHeld - FeedOnItsWayTo(pen));
    }

    /// <summary>
    /// ⭐ §5.3: the pen a laborer should carry feed to, the good and the store to fetch it from — the pen with the fewest winter days of
    /// feed that still wants some, and the store nearest the laborer holding that good to spare: hay if any is to be had anywhere (P5),
    /// else barley, else wheat (P6). Null when no pen wants feed or nothing can be spared.
    /// </summary>
    internal (Pen Pen, StoreBuilding From, Goods Good)? FeedErrandFor(GridPos at)
    {
        if (Pens.Count == 0 || !FeedIsCarried)
        {
            return null;
        }

        Pen? neediest = null;
        long fewest = long.MaxValue;
        for (int i = 0; i < Pens.Count; i++)
        {
            Pen pen = Pens[i];
            int eats = PenEatsADay(pen);
            if (eats <= 0 || pen.Closed || FeedStillWanted(pen) <= 0 || !PenIsReachable(pen))
            {
                continue;
            }

            long days = (long)pen.FeedHeld * 1000 / eats;
            if (days < fewest)
            {
                fewest = days;
                neediest = pen;
            }
        }

        if (neediest is null)
        {
            return null;
        }

        Goods? good = SpareHayAnywhere() > 0 ? Goods.Hay
            : GrainToSpare(Goods.Barley) > 0 ? Goods.Barley
            : GrainToSpare(Goods.Wheat) > 0 ? Goods.Wheat
            : null;
        if (good is not Goods feed || NearestStoreSparing(feed, at) is not StoreBuilding from)
        {
            return null;
        }

        return (neediest, from, feed);
    }

    /// <summary>What a store may give of a feed — its spare hay (P5), or the grain it holds while the village has grain to spare (P6).</summary>
    internal int SpareFeedIn(StoreBuilding store, Goods feed) =>
        feed == Goods.Hay ? SpareHayIn(store) : store.Closed ? 0 : Math.Min(store.Store[feed], GrainToSpare(feed));

    private StoreBuilding? NearestStoreSparing(Goods feed, GridPos at)
    {
        StoreBuilding? best = null;
        int cheapest = int.MaxValue;
        for (int i = 0; i < StoreBuildings.Count; i++)
        {
            StoreBuilding store = StoreBuildings[i];
            if (SpareFeedIn(store, feed) <= 0)
            {
                continue;
            }

            int cost = TravelCost.Cost(at, store.Tile);
            if (cost != TravelCostField.Unreachable && cost < cheapest)
            {
                cheapest = cost;
                best = store;
            }
        }

        return best;
    }

    /// <summary>An armful put out in a pen — the laborer's arrival (§5.3).</summary>
    internal void PutOutFeed(Pen pen, Stockpile carried)
    {
        int hay = carried.TakeAll(Goods.Hay);
        int barley = carried.TakeAll(Goods.Barley);
        int wheat = carried.TakeAll(Goods.Wheat);
        pen.FeedHay += hay;
        pen.FeedBarley += barley;
        pen.FeedWheat += wheat;
    }

    // ---------------------------------------------------------------
    //  The card (§5.9)
    // ---------------------------------------------------------------

    /// <summary>What a pen's card says: what is in it, how its winter stands, and which barn will take them.</summary>
    public string SayThePen(Pen pen)
    {
        ArgumentNullException.ThrowIfNull(pen);
        string name = Capitalised(pen.Name);
        if (pen.Closed)
        {
            return $"{name} has fallen in — the builders will mend it; it takes no new beasts till then.";
        }

        if (!PenIsReachable(pen))
        {
            return $"{name} — nobody can walk to it, so no beasts can be brought here.";
        }

        if (pen.Head == 0)
        {
            return $"{name} — empty. Beasts bought with no barn to go to wait here, {pen.Holds} at most.";
        }

        var kinds = new List<string>();
        for (int k = 0; k < pen.HeadByKind.Count && k < Config.Animals.Count; k++)
        {
            if (pen.HeadByKind[k] > 0)
            {
                kinds.Add($"{pen.HeadByKind[k]} {PluralOf(k)}");
            }
        }

        string what = kinds.Count == 1 ? kinds[0] : string.Join(", ", kinds.Take(kinds.Count - 1)) + " and " + kinds[^1];
        string winter = Clock.IsWinter
            ? $" They eat what is put out: {pen.FeedHeld} left, {PenEatsADay(pen)} a day."
            : $" They graze round it till winter. {Math.Min(pen.FeedHeld, PenFeedWanted(pen))} of the {PenFeedWanted(pen)} hay their winter needs put out; barley or wheat will do if there is no hay.";
        return $"{name} — {what}.{winter}{NoBarnKeeps(pen)}";
    }

    /// <summary>
    /// §7: what the card adds when no barn will ever take a kind in the pen — no barn at all, or none keeping it and none never picked
    /// (P10's empty barn takes any kind, so there is nothing to say while one stands).
    /// </summary>
    private string NoBarnKeeps(Pen pen)
    {
        bool anyBarn = false;
        for (int i = 0; i < Workplaces.Count; i++)
        {
            if (Workplaces[i] is { Kind: JobKind.Herdsman, IsSite: false } barn)
            {
                anyBarn = true;
                if (barn.HerdKind is null && barn.HerdHead == 0)
                {
                    return string.Empty;
                }
            }
        }

        if (!anyBarn)
        {
            return " Build a barn with a pasture to take them.";
        }

        for (int k = 0; k < pen.HeadByKind.Count && k < Config.Animals.Count; k++)
        {
            if (pen.HeadByKind[k] > 0 && !Workplaces.Any(w => w is { Kind: JobKind.Herdsman, IsSite: false } && Keeps(w, k)))
            {
                return $" No barn keeps {PluralOf(k)} — pick {PluralOf(k)} on a barn's card.";
            }
        }

        // §5.9: every kind has a barn — the card names the one that will take the first of them.
        for (int k = 0; k < pen.HeadByKind.Count && k < Config.Animals.Count; k++)
        {
            if (pen.HeadByKind[k] > 0
                && Workplaces.FirstOrDefault(w => w is { Kind: JobKind.Herdsman, IsSite: false } && Keeps(w, k)) is Workplace barn)
            {
                return $" {Capitalised(barn.Name)} takes {PluralOf(k)} when its pasture has room.";
            }
        }

        return string.Empty;
    }
}
