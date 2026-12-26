using System.Diagnostics;
using Kith.Sim.Core;
using Kith.Sim.World;
using Godot;

namespace Kith.Game;

/// <remarks>
/// ⭐⭐ THE VILLAGERS PAINTED AS PEOPLE (A93, <c>specs/villager-art.md §3b</c>; Joe's pick, <i>"Yes, build E"</i>, of five
/// looks mocked on his own villages). With the watercolour tick on, each villager is a small person standing up on the
/// top-down map in the manner of an illuminated manuscript (<see cref="PersonPainter"/>): their trade in the gown's
/// colour, the hat and the tool, their load, their coat, which way they walk. People indoors — resting at home, at
/// school, teaching — are not drawn. With the tick off, the dots, to the byte.
/// </remarks>
public partial class VillageMap
{
    /// <summary>An adult stands this many tiles tall on screen (a 2 × 1 house is two tiles long).</summary>
    internal const float PersonTiles = 0.72f;

    /// <summary>However far out, a person is never drawn shorter than this many pixels.</summary>
    internal const float PersonMinPixels = 11f;

    /// <summary>The point a person is clicked and glided by sits this far up from their feet, in their height: the belt.</summary>
    internal const float PersonPointUp = 0.40f;

    /// <summary>
    /// At most this many people painted in one frame on the main thread, through <see cref="CachedPerson"/> (a few
    /// milliseconds each). ⭐ Since D1192 only the synchronous callers count against it — a still picture and the probe; the
    /// village's own people are painted off the main thread (<see cref="PaintedOrAsked"/>) and wait in the look they had, or
    /// as their dot, until theirs is ready.
    /// </summary>
    private const int PersonBakesPerFrame = 4;

    /// <summary>The villagers are people only with the tick on, like every painted layer.</summary>
    internal bool PaintsPeople => _watercolour;

    /// <summary>A painted person kept as a texture, and when it was last drawn.</summary>
    private sealed class PersonCache
    {
        public required CanvasTexture Texture { get; init; }

        public required PaintedFigure Figure { get; init; }

        /// <summary>When it was last of use: drawn, or another pose of somebody drawn.</summary>
        public ulong LastSeen { get; set; }

        /// <summary>When it was last drawn itself, by any map that has it.</summary>
        public ulong LastDrawn { get; private set; }

        /// <summary>The map that painted it, which is the one that frees it; a still picture only borrows it (D1402).</summary>
        public VillageMap? PaintedBy { get; init; }

        public bool Freed { get; private set; }

        public void DrawnAt(ulong frame) => LastSeen = LastDrawn = frame;

        /// <summary>Both of its textures freed now, not when .NET next looks: the wrapper, then the picture it holds.</summary>
        public void Free()
        {
            if (Freed)
            {
                return;
            }

            Freed = true;
            Texture2D picture = Texture.DiffuseTexture;
            Texture.Dispose();
            picture.Dispose();
        }
    }

    /// <summary>Every painted person, by everything their picture depends on — painted once, kept until unused a while.</summary>
    private readonly Dictionary<FigureKey, PersonCache> _people = new();

    /// <summary>The look each villager was last drawn in, so a person whose new look waits a frame keeps their old one.</summary>
    private readonly Dictionary<int, FigureKey> _lastPersonKey = new();

    /// <summary>The order people are drawn in this frame, back to front; one list, refilled each frame.</summary>
    private readonly List<(float Y, Villager Who, Vector2 Point)> _peopleThisFrame = new();

    private ulong _peopleSwept;
    private int _personBakes;
    private int _bakesThisFrame;
    private ulong _bakesFrame;
    private double _personBakeMs;

    private static readonly Goods[] CarriedGoods = Enum.GetValues<Goods>().Where(g => g != Goods.Handcart).ToArray();

    /// <summary>The doing of a trade, at its place: the tool out and the person facing us.</summary>
    internal static bool AtWork(VillagerState state) => state is VillagerState.Gathering or VillagerState.Cutting
        or VillagerState.MakingFirewood or VillagerState.Building or VillagerState.Clearing or VillagerState.TidyingGround
        or VillagerState.Sowing or VillagerState.Reaping or VillagerState.Fishing or VillagerState.Hunting
        or VillagerState.Forging or VillagerState.DrawingWater or VillagerState.Quarrying or VillagerState.Mining
        or VillagerState.Tending or VillagerState.WorkingABatch or VillagerState.CuttingHay
        or VillagerState.FeedingTheHerd or VillagerState.Culling or VillagerState.Shearing
        // ⭐ Tending the herd (A409, Joe's H1; the sim's walk-out, D1060): the crook out, beside the beast.
        or VillagerState.TendingTheHerd
        or VillagerState.StockingTheMarket or VillagerState.StockingThePost or VillagerState.ClearingAStore
        or VillagerState.ClearingABuffer

        // ⭐ The herbalist at the herbs (A345, `herbalist-art.md §6.6`): the sickle's cut, stooped.
        or VillagerState.GatheringHerbs

        // ⭐ The groundskeeper (A356, `cemetery-leftovers-art.md` calls 8–9): the spade at the grave, the rake keeping the cemetery.
        or VillagerState.Burying or VillagerState.KeepingTheCemetery

        // ⭐ In the kitchen garden (A500, `garden-art.md §2`): sowing a bed or lifting it, the garden fork in hand.
        or VillagerState.InTheGarden;

    /// <summary>On the way to the work: the tool carried along.</summary>
    internal static bool GoingToWork(VillagerState state) => state is VillagerState.TravelingToFood
        or VillagerState.TravelingToTrees or VillagerState.TravelingToHut or VillagerState.TravelingToField
        or VillagerState.TravelingToWater or VillagerState.TravelingToGame or VillagerState.TravelingToSmithy
        or VillagerState.TravelingToQuarry or VillagerState.TravelingToMine or VillagerState.WalkingOutToTend
        or VillagerState.TravelingToABatch

        // ⭐ Out to the herbs (A345, §6.6): the sickle in hand and the trug on the arm.
        or VillagerState.WalkingToTheHerbs

        // ⭐ Out through the gate to a bed (A500): the garden fork carried.
        or VillagerState.WalkingToTheGarden;

    /// <summary>Whether a state is the kitchen garden's errand (A500, `garden-art.md §2`): the garden fork in hand, whatever the trade.</summary>
    internal static bool InTheGardensWork(VillagerState state) => state is VillagerState.InTheGarden or VillagerState.WalkingToTheGarden;

    /// <summary>
    /// ⭐ Pure (A500, `garden-art.md §2`): what a person at a bed is doing, as the farmer's own work — sowing in spring (the basket and the
    /// seed tossed), lifting in autumn (the fork's stroke). Null for anyone not in the garden: their own trade's phrase.
    /// </summary>
    internal static (JobKind Trade, VillagerState State)? GardenWorkOf(VillagerState state, Season season) =>
        state == VillagerState.InTheGarden ? (JobKind.Farmer, season == Season.Spring ? VillagerState.Sowing : VillagerState.Reaping) : null;

    /// <summary>
    /// ⭐ Pure: a household's cloak dye (A143, <c>villager-art.md §9</c>) — its place in the founding order round the seven, so
    /// households founded one after another never share one. Household ids are handed out in order (one past the highest), so
    /// the id is the founding order; a household keeps its dye for life, whoever else comes and goes.
    /// </summary>
    internal static int CloakDyeOf(int householdId) =>
        (((householdId - 1) % PersonPainter.CloakDyes.Length) + PersonPainter.CloakDyes.Length) % PersonPainter.CloakDyes.Length;

    /// <summary>
    /// What a villager's picture depends on this frame. Pure: it reads the villager and their heading and changes nothing.
    /// ⭐ <paramref name="heading"/> is the way their drawn point is moving, zero when they stand (A132): someone in a work
    /// state who is moving — a labourer clearing tile to tile, a builder round the site — walks, tool in hand; standing
    /// at it, they face us and work.
    /// </summary>
    internal static FigureKey PersonKeyOf(int id, LifeStage stage, JobKind? trade, VillagerState state, Vector2 heading,
        Goods? good, bool coat, bool cart, int dye = 0, bool paper = false, bool wool = false, bool traps = false,
        FarmWork farm = FarmWork.None, int skin = -1, HarvestTool harvest = HarvestTool.None, bool fromWork = false)
    {
        // ⭐ Whose tool (A622): on harvest ground the ground's, never their own; at the village's carrying and the well, nobody's.
        bool harvesting = stage == LifeStage.Adult && harvest != HarvestTool.None && (state == VillagerState.Clearing || fromWork);
        bool toolsWork = (AtWork(state) || GoingToWork(state)) && !NobodysTrade(state);
        bool moving = heading.LengthSquared() > 1e-6f;

        // ⭐ At a face the load is the stack at their side, not in their arms, and the pick stays in hand (A282,
        // `varied-work.md §2`): stone is no shoulder load, and from the second dig on they stood hugging it. ⭐ And a forester
        // felling or planting keeps the axe or the spade (A296): a seam on their ground leaves stone in their load while they
        // plant (his Willowdale's Verren, 24 stone), and they stood hugging it — the load is drawn again when they haul it.
        if (AtAFace(state) || state == VillagerState.Cutting)
        {
            good = null;
        }

        // ⭐ At a bed the lift is set down beside them and the fork stays in hand (A500): they stood hugging the basket between beds.
        bool garden = InTheGardensWork(state) && stage != LifeStage.Child;

        // ⭐ Trapping by the fields (A503, `wild-art.md §2.4`): the snares in the bow's place, out to the run and at it.
        bool snare = traps && trade == JobKind.Hunter && stage != LifeStage.Child && !harvesting && (TrappingWork(state) || (fromWork && WalkingBack(state)));
        if (state == VillagerState.InTheGarden)
        {
            good = null;
        }

        FigurePose pose = FigurePose.Front;
        bool flip = false;
        if (moving)
        {
            if (Mathf.Abs(heading.X) > Mathf.Abs(heading.Y) * 0.8f)
            {
                pose = FigurePose.Side;
                flip = heading.X < 0f;
            }
            else
            {
                pose = heading.Y > 0f ? FigurePose.Front : FigurePose.Back;
            }
        }

        bool cold = state == VillagerState.SeekingShelter;
        bool talking = state == VillagerState.Idle && !moving;

        // ⭐ The family at the grave (A356, call 10 B): standing there, the hands clasped round a posy and the head bowed — an elder too,
        // the stick laid by; the posy in the hand on the way there.
        bool mourning = state == VillagerState.AtTheGrave && !moving;
        bool posy = state is VillagerState.WalkingToTheGrave or VillagerState.AtTheGrave;
        // ⭐ An elder fishing holds the rod (A277): the stick everywhere else (A93), but a cast needs the rod, and an old fisher is
        // the commonest fisher there is.
        bool hasTool = PersonPainter.HasATool(trade, stage) || (stage == LifeStage.Elder && state == VillagerState.Fishing && trade == JobKind.Fisher)
            || garden;

        // ⭐ And the way back from it (A622): the tool still in hand, unless both hands are on the cart.
        bool walkingBack = fromWork && moving && !cart && WalkingBack(state);
        FigureHold hold = cold ? FigureHold.Hug
            : mourning ? FigureHold.Mourn
            : good is Goods g && !PersonPainter.OnTheShoulder(g) ? FigureHold.Front
            : harvesting ? (state == VillagerState.Clearing || walkingBack ? FigureHold.Tool : FigureHold.None)
            : (toolsWork || walkingBack) && hasTool ? FigureHold.Tool
            : talking && pose == FigurePose.Front ? FigureHold.Talk
            : FigureHold.None;
        bool toolOut = (hold == FigureHold.Tool) || (stage == LifeStage.Elder && hold == FigureHold.None);
        return new FigureKey(id, stage, trade, pose, flip, hold, moving, toolOut, good, coat, cart, cold, Dye: dye, Paper: paper, Posy: posy,
            Wool: coat && wool, Garden: garden, Snare: snare, Farm: stage == LifeStage.Child ? FarmWork.None : farm, Skin: skin,
            Harvest: harvesting && hold == FigureHold.Tool ? harvest : HarvestTool.None);
    }

    /// <summary>
    /// ⭐ Pure (A622, Joe: <i>"villagers should only have their tools out when walking to/from/current working a specific job … the
    /// fisherman is going to harvest iron, but has their fishing rod out"</i>): the work states that are nobody's trade — anyone does them,
    /// so their own tool stays away. Harvest ground asks for its own (<see cref="HarvestToolOf(Terrain)"/>); a load off the ground, a hut's or a
    /// store's load and the well ask for free hands.
    /// </summary>
    internal static bool NobodysTrade(VillagerState state) => state is VillagerState.Clearing or VillagerState.TidyingGround
        or VillagerState.ClearingAStore or VillagerState.ClearingABuffer or VillagerState.DrawingWater;

    /// <summary>⭐ Pure (A622): the walks back from work — home, back to the steading, or with what the work gave to a store or the farm.</summary>
    internal static bool WalkingBack(VillagerState state) => state is VillagerState.TravelingHome or VillagerState.HaulingToStore
        or VillagerState.HaulingToFarm or VillagerState.WalkingBackToTheSteading;

    /// <summary>⭐ Pure (A622): what a tile of harvest ground asks for — the axe for a tree or a sapling, the pick for stone or iron.</summary>
    internal static HarvestTool HarvestToolOf(Terrain terrain) => terrain switch
    {
        Terrain.Forest or Terrain.Sapling => HarvestTool.Axe,
        Terrain.Rock or Terrain.IronDeposit => HarvestTool.Pick,
        _ => HarvestTool.None,
    };

    /// <summary>What somebody on harvest ground, or walking to it, needs (A622): their errand's tile, as it stands; nothing once it is bare.</summary>
    private static HarvestTool HarvestToolAt(SimWorld world, Villager villager)
    {
        var tile = new GridPos(villager.ErrandX, villager.ErrandY);
        return villager.State == VillagerState.Clearing && world.Map.Contains(tile) ? HarvestToolOf(world.Map.TerrainAt(tile)) : HarvestTool.None;
    }

    /// <summary>The work somebody was last at (A622): the trade whose tool they had, or the harvest ground's; a hunter's snares, not the bow.</summary>
    internal readonly record struct LastWork(JobKind? Trade, HarvestTool Harvest, bool Snares = false);

    /// <summary>
    /// ⭐ The work each villager is coming back from (A622), noted once a tick with the glide's own bookkeeping, never per frame. The sim
    /// says only that they are going home, not from where; a village just loaded starts with none, and the tools show from the next work on.
    /// </summary>
    private readonly Dictionary<int, LastWork> _lastWork = new();

    /// <summary>Notes the work each villager is at, or coming back from (A622), once a tick.</summary>
    private void NoteTheWork(SimWorld world)
    {
        for (int i = 0; i < world.Villagers.Count; i++)
        {
            Villager v = world.Villagers[i];
            JobKind? trade = v.WorkplaceId != 0 && world.FindWorkplace(v.WorkplaceId) is Workplace w ? w.Kind : null;
            LastWork? was = _lastWork.TryGetValue(v.Id, out LastWork held) ? held : null;
            if (v.Alive && WorkNoted(was, trade, v.State, HarvestToolAt(world, v), trade == JobKind.Hunter && TrapsAt(world, v)) is LastWork now)
            {
                _lastWork[v.Id] = now;
            }
            else
            {
                _lastWork.Remove(v.Id);
            }
        }
    }

    /// <summary>
    /// ⭐ Pure (A622): the work to remember after a tick in <paramref name="state"/> — the one they are at; the one before while they walk
    /// back from it, or stand a moment between the two; none once they are home, or off on any other errand (a fetch, the well, the tavern).
    /// </summary>
    internal static LastWork? WorkNoted(LastWork? was, JobKind? trade, VillagerState state, HarvestTool harvest, bool snares = false)
    {
        if (state == VillagerState.Clearing)
        {
            return harvest != HarvestTool.None ? new LastWork(trade, harvest) : was;
        }

        if (!NobodysTrade(state) && !InTheGardensWork(state) && (AtWork(state) || GoingToWork(state)))
        {
            return new LastWork(trade, HarvestTool.None, snares);
        }

        return WalkingBack(state) || state == VillagerState.Idle ? was : null;
    }

    /// <summary>Pure (A503): the hunter's states the snares are out for — walking out to the run and at it.</summary>
    internal static bool TrappingWork(VillagerState state) => state is VillagerState.Hunting or VillagerState.TravelingToGame;

    /// <summary>
    /// Whether a hunter's errand is a run to snare (A503): the game the sim takes there is a trapped kind (<c>wild-split.md §5.2</c> —
    /// the fields' rabbit, once trapping is known). Asked only of a hunter on the way or at it: nine tiles of terrain.
    /// </summary>
    private static bool TrapsAt(SimWorld world, Villager villager) =>
        TrappingWork(villager.State) && world.GoodsCatalog[world.GameAt(new GridPos(villager.ErrandX, villager.ErrandY))].Trapped;

    /// <summary>
    /// ⭐ Pure (A425, `nomad-wave-art.md`; `nomads.md §4.3c`'s seam): the band's figures, standing facing us while the band waits to
    /// be greeted, wave where anyone idle talks. On the road, or once greeted and settled, their hold is everyone's.
    /// </summary>
    internal static FigureHold WaitingBandHold(FigureHold hold, bool ofTheBand, bool waiting) =>
        ofTheBand && waiting && hold == FigureHold.Talk ? FigureHold.Wave : hold;

    /// <summary>
    /// ⭐ Pure: whether the figure has the library's paper in hand (A246, <c>library-paper-art.md</c>) — from the library's door
    /// to their own, where the letter is written. Not while inside taking it: the paper is theirs in the sim as they reach the
    /// door, and they must not be seen walking in with it.
    /// </summary>
    internal static bool ShowsPaper(bool carryingPaper, VillagerState state) => carryingPaper && state != VillagerState.AtTheLibrary;

    private FigureKey PersonKeyOf(Villager villager, SimWorld world, Vector2 heading)
    {
        JobKind? trade = villager.WorkplaceId != 0 && world.FindWorkplace(villager.WorkplaceId) is Workplace w ? w.Kind : null;
        Goods? most = null;
        int held = 0;
        foreach (Goods g in CarriedGoods)
        {
            int n = villager.Carried[g];
            if (n > held)
            {
                held = n;
                most = g;
            }
        }

        bool cart = villager.PushingACart && !world.TheWorksCartSleepsWith(villager);

        // ⭐ Coming back from work (A622): the harvest ground's tool, or their own if the trade is still the one they worked at.
        LastWork? from = WalkingBack(villager.State) && _lastWork.TryGetValue(villager.Id, out LastWork work)
            && (work.Harvest != HarvestTool.None || work.Trade == trade) ? work : null;
        return PersonKeyOf(villager.Id, villager.LifeStage, trade, villager.State, heading, most, villager.CoatDays > 0, cart,
            CloakDyeOf(villager.HouseholdId), ShowsPaper(villager.CarryingPaper, villager.State),
            wool: villager.CoatGood == Goods.WoolCoat, // W10 (`warm-clothing.md §8` item 5): which coat, not only whether
            traps: trade == JobKind.Hunter && (from?.Snares ?? TrapsAt(world, villager)),
            farm: trade == JobKind.Herdsman ? FarmWorkAt(world, villager) : FarmWork.None,
            skin: _skinTones.Of(world, villager.Id),
            harvest: from?.Harvest ?? HarvestToolAt(world, villager),
            fromWork: from is not null);
    }

    /// <summary>
    /// ⭐ What a person's portrait is made from (A548): their age and trade as the figure has them, and their skin. The dead and the gone
    /// are as they last were — the trade they last held, or, its building long gone, the one they knew best (the town hall's tree's).
    /// </summary>
    internal PortraitKey PortraitKeyOf(SimWorld world, Villager villager, bool close = false)
    {
        int held = villager.Alive || villager.WorkplaceId != 0 ? villager.WorkplaceId : villager.LastWorkplaceId;
        JobKind? trade = held != 0 && world.FindWorkplace(held) is Workplace w ? w.Kind
            : villager.Alive ? null : VillageTree.KnewBest(world, villager);
        return new PortraitKey(villager.Id, villager.LifeStage, trade, _skinTones.Of(world, villager.Id), Gone: !villager.Alive, Close: close);
    }

    /// <summary>Whose skin is which tone (A544), worked out once a person and kept.</summary>
    private readonly SkinTones _skinTones = new();

    /// <summary>
    /// ⭐ Where the cemetery stands a person (A356): the digger beside the open grave, a mourner beside their own one's mound — the
    /// drawn point (the belt) over the feet it gives, by their height. Null for anyone else: the ordinary glide.
    /// </summary>
    private Vector2? CemeteryPointOf(SimWorld world, Villager villager) =>
        villager.Alive && StoodByTheCemetery(villager.State) && CemeteryStandOf(world, villager) is (Vector2 feet, _)
            ? feet - new Vector2(0f, PersonPixels * PersonPainter.HeightOf(villager.LifeStage) * PersonPointUp)
            : null;

    /// <summary>How far to the herdsman's right his beast stands, in tiles (A409): his working hand over its back.</summary>
    internal const float ShepherdBeside = 0.30f;

    /// <summary>
    /// The share of a work's first tick by which the herdsman has come to a stop (A410): he walks the tick's stride over this much of
    /// it, slowing, and stands for the rest — and the first of the next, before he walks on.
    /// </summary>
    internal const float ShepherdArrives = 0.7f;

    /// <summary>A herdsman's beast at hand (A410): the barn and the head.</summary>
    internal readonly record struct AtBeast(int Barn, int Head);

    /// <summary>
    /// Each herdsman's beast at hand (A410), the tick before and this one. ⭐ Noted once a tick with the glide's own bookkeeping
    /// (<see cref="NoteTheShepherds"/>), never per frame.
    /// </summary>
    private readonly Dictionary<int, (AtBeast? Before, AtBeast? Now)> _shepherdStops = new();

    /// <summary>
    /// ⭐ Pure (A410): how far along the tick's stride the herdsman is on the tick he comes to his beast, 0 to 1 — at a walk's pace at
    /// the start, slowing to a stop at <see cref="ShepherdArrives"/>, still after. ⛔ A409 took him off his path to stand beside the
    /// sheep where it is drawn, a tile from the sim's place for him as often as not: a dash there, and a jump back onto the glide when
    /// the work ended — Joe saw him teleport. He keeps his own path now; at the fold (A413) the sheep walks out to him (<see cref="OutToHim"/>).
    /// </summary>
    internal static float ShepherdComes(float alpha)
    {
        const float T = ShepherdArrives;
        if (alpha >= T)
        {
            return 1f;
        }

        float s = Mathf.Max(alpha, 0f) / T;
        return (T * s) + ((3f - (2f * T)) * s * s) + ((T - 2f) * s * s * s);
    }

    /// <summary>
    /// ⭐ Pure (A410): where a herdsman at a beast is drawn along the glide's stride from <paramref name="start"/> to
    /// <paramref name="end"/>, and whether he stands — or null for the ordinary glide. Coming to his beast (<paramref name="now"/>), he
    /// slows to a stop by <see cref="ShepherdComes"/>; leaving it (<paramref name="before"/>), he stands the first of the tick and
    /// walks off by the same curve turned round, at a walk's pace by its end; from one beast to the next, eased. Only the pace along the
    /// stride changes: every tick starts and ends where the glide does. At the fold (A413) he walks in once and stands there.
    /// </summary>
    internal static (Vector2 At, bool Standing)? ShepherdOn(Vector2 start, Vector2 end, bool before, bool now, float alpha)
    {
        if (!before && !now)
        {
            return null;
        }

        if (!before)
        {
            return (start.Lerp(end, ShepherdComes(alpha)), alpha >= ShepherdArrives);
        }

        if (!now)
        {
            return (start.Lerp(end, 1f - ShepherdComes(1f - alpha)), alpha <= 1f - ShepherdArrives);
        }

        float eased = Mathf.Clamp(alpha, 0f, 1f);
        return (start.Lerp(end, eased * eased * (3f - (2f * eased))), start.DistanceSquaredTo(end) < 1e-6f);
    }

    /// <summary>
    /// ⭐ Pure (A410): the share of a shearing's first tick the shears have had — none until the herdsman has stopped
    /// (<see cref="ShepherdArrives"/>), all of it by the tick's end, so the sheep slims while he stands at it.
    /// </summary>
    internal static double SnipsFrom(double alpha) => Math.Clamp((alpha - ShepherdArrives) / (1.0 - ShepherdArrives), 0.0, 1.0);

    /// <summary>Notes each herdsman's beast at hand (A410), once a tick: shearing or tending, his countdown running.</summary>
    private void NoteTheShepherds(SimWorld world)
    {
        for (int i = 0; i < world.Villagers.Count; i++)
        {
            Villager v = world.Villagers[i];
            _shepherdStops.TryGetValue(v.Id, out (AtBeast? Before, AtBeast? Now) was);
            AtBeast? now = BeastOf(world, v, was.Now);
            if (!v.Alive || (was.Now is null && now is null))
            {
                _shepherdStops.Remove(v.Id);
                continue;
            }

            _shepherdStops[v.Id] = (was.Now, now);
        }
    }

    /// <summary>A herdsman's beast at hand (A410): kept while the same work goes on, asked afresh when one begins.</summary>
    private AtBeast? BeastOf(SimWorld world, Villager v, AtBeast? held)
    {
        if (!v.Alive || v.State is not (VillagerState.Shearing or VillagerState.TendingTheHerd) || v.ActionTicksRemaining <= 0
            || world.FindWorkplace(v.WorkplaceId) is not { Kind: JobKind.Herdsman } barn)
        {
            return null;
        }

        int length = v.State == VillagerState.Shearing
            ? world.WorkTicksFor(v, JobKind.Herdsman, world.Config.ShearTicks)
            : world.Config.HerdTendTicks;
        if (held is not null && v.ActionTicksRemaining < length)
        {
            return held;
        }

        return BeastAtHand(world, barn, v) is int head ? new AtBeast(barn.Id, head) : null;
    }

    /// <summary>The herdsman's drawn place at a beast this frame (A410), in tiles — or null for the ordinary glide.</summary>
    private (Vector2 At, bool Standing)? ShepherdAt(Villager v, Vector2 start, Vector2 end) =>
        _shepherdStops.TryGetValue(v.Id, out (AtBeast? Before, AtBeast? Now) beast)
            ? ShepherdOn(start, end, beast.Before is not null, beast.Now is not null, (float)_alpha)
            : null;

    /// <summary>An adult's height on screen at this zoom.</summary>
    private float PersonPixels => Mathf.Max(PersonMinPixels, _pixelsPerTile * PersonTiles);

    /// <summary>The painted person for a key: kept if painted before, else painted now (within the frame's budget).</summary>
    /// <remarks>
    /// The synchronous door — Tobin, the probe and a still picture ask here and want the picture back at once. The village's
    /// own people go through <see cref="PaintedOrAsked"/>, which paints off the main thread (D1192).
    /// </remarks>
    private PersonCache? CachedPerson(FigureKey key, ulong frame, bool mayPaint)
    {
        PersonCache? held = KeptPerson(key);
        if (held is not null)
        {
            return held;
        }

        if (!mayPaint)
        {
            return null;
        }

        var watch = Stopwatch.StartNew();
        held = KeepThePainting(key, PaintOf(key), frame);
        _bakesThisFrame++;
        _personBakeMs += watch.Elapsed.TotalMilliseconds;
        return held;
    }

    /// <summary>A finished painting made a texture (on the main thread: it is the rendering server's) and kept under its key.</summary>
    private PersonCache KeepThePainting(FigureKey key, PaintedFigure figure, ulong frame)
    {
        using Image image = Image.CreateFromData(figure.Width, figure.Height, false, Image.Format.Rgba8, figure.Rgba);
        image.GenerateMipmaps();
        var texture = new CanvasTexture
        {
            DiffuseTexture = ImageTexture.CreateFromImage(image),
            TextureFilter = TextureFilterEnum.LinearWithMipmaps,
        };
        var held = new PersonCache { Texture = texture, Figure = figure, LastSeen = frame, PaintedBy = this };
        _people[key] = held;
        KeepOnlyWhatTheEngineCanHold();
        _personBakes++;
        return held;
    }

    // ---------------------------------------------------------------
    //  ⭐ The people painted off the main thread (D1192)
    // ---------------------------------------------------------------

    /// <summary>
    /// The paintings asked for and not yet kept — <see cref="PersonPainter"/> is Godot-free and pure (every call builds its own
    /// canvas from read-only tables), so it runs on the thread pool; only the texture is made here.
    /// </summary>
    /// <remarks>
    /// ⭐⭐ <b>Why (D1192, measured on Joe's Year 65 Willowdale at 20×):</b> a figure was always painted once and kept (A93), but at
    /// 20× the village keeps turning up looks it has not worn yet — a pose, a beat, a load, a coat, each person their own — so
    /// <see cref="DrawThePeople"/> painted its whole budget of <see cref="PersonBakesPerFrame"/> every frame, about 6.9 ms each in
    /// the Debug build Joe plays, and never caught up: 27 ms of every frame, and people standing in an old pose while they
    /// waited. Off the main thread the frame pays only for the texture, and the queue drains as fast as the machine has cores.
    /// The pictures are the same pictures, byte for byte; a new look shows a frame after it is first asked for.
    /// </remarks>
    private readonly Dictionary<FigureKey, System.Threading.Tasks.Task<PaintedFigure>> _peoplePainting = new();

    /// <summary>A key whose painting threw — logged once and never asked again (the dot stands in for it).</summary>
    private readonly HashSet<FigureKey> _peopleThatFailed = new();

    /// <summary>Paintings running at once: the machine's cores, less the main thread and the rendering thread.</summary>
    private static readonly int MostPaintingAtOnce = Math.Max(1, System.Environment.ProcessorCount - 2);

    /// <summary>Finished paintings turned into textures in one frame — a texture is about a tenth of a millisecond.</summary>
    private const int PersonTexturesPerFrame = 24;

    /// <summary>People drawn last frame in an older look, or as a dot, while their own was painted.</summary>
    private int _peopleWaitingLastFrame;

    /// <summary>The painted person for a key if kept; else its painting is asked for (or already running) and null.</summary>
    private PersonCache? PaintedOrAsked(FigureKey key)
    {
        if (KeptPerson(key) is PersonCache held)
        {
            return held;
        }

        if (!_peoplePainting.ContainsKey(key) && !_peopleThatFailed.Contains(key) && _peoplePainting.Count < MostPaintingAtOnce)
        {
            PeopleKit? kit = KitFor(key); // read on the main thread; the kit never changes after (A569)
            _peoplePainting[key] = System.Threading.Tasks.Task.Run(() => PaintWith(key, kit));
        }

        return null;
    }

    /// <summary>Every painting finished since the last frame, kept — within the frame's texture budget; the rest wait a frame.</summary>
    private void KeepThePaintingsDone(ulong frame)
    {
        if (_peoplePainting.Count == 0)
        {
            return;
        }

        List<FigureKey>? done = null;
        foreach ((FigureKey key, System.Threading.Tasks.Task<PaintedFigure> painting) in _peoplePainting)
        {
            if (painting.IsCompleted)
            {
                (done ??= new()).Add(key);
                if (done.Count >= PersonTexturesPerFrame)
                {
                    break;
                }
            }
        }

        if (done is null)
        {
            return;
        }

        foreach (FigureKey key in done)
        {
            System.Threading.Tasks.Task<PaintedFigure> painting = _peoplePainting[key];
            _peoplePainting.Remove(key);
            if (painting.IsCompletedSuccessfully)
            {
                KeepThePainting(key, painting.Result, frame);
                continue;
            }

            // ⚠️ Never swallowed (METHODOLOGY §4): said once, with the key, and the dot drawn for that look from now on.
            _peopleThatFailed.Add(key);
            GD.PushError($"[Kith] painting a person failed for {key}: {painting.Exception?.GetBaseException()}");
        }
    }

    /// <summary>Lets go of people not drawn for a while — a coat taken off, a load put down, a villager gone. Freed at the next draw (D1402).</summary>
    private void ForgetUnseenPeople(ulong frame)
    {
        FreeThePeopleLetGo(frame);
        if (frame - _peopleSwept < 300)
        {
            return;
        }

        _peopleSwept = frame;
        List<FigureKey>? gone = null;
        foreach ((FigureKey key, PersonCache held) in _people)
        {
            if (frame - held.LastSeen > 600)
            {
                (gone ??= new()).Add(key);
            }
        }

        if (gone is null)
        {
            return;
        }

        foreach (FigureKey key in gone)
        {
            LetThePersonGo(key, _people[key]);
        }
    }

    /// <summary>
    /// ⭐ The villagers as people: back to front, each painted once for their look and kept; the selection a ring on the
    /// ground at their feet, the meal bowl and the arrival chevron over their head.
    /// </summary>
    private void DrawThePeople(SimWorld world, HashSet<int> stillAlive)
    {
        ulong frame = Engine.GetProcessFrames();
        if (_bakesFrame != frame)
        {
            _bakesFrame = frame;
            _bakesThisFrame = 0;
        }

        ForgetUnseenPeople(frame);
        KeepThePaintingsDone(frame);
        int waiting = 0;
        _peopleThisFrame.Clear();
        _sickOverHeads.Clear();
        for (int i = 0; i < world.Villagers.Count; i++)
        {
            Villager villager = world.Villagers[i];
            if (!villager.Alive)
            {
                continue;
            }

            stillAlive.Add(villager.Id);
            if (!ShownOnTheMap(world, villager))
            {
                continue;
            }

            Vector2 point = CemeteryPointOf(world, villager) ?? DrawnCentre(villager);
            _peopleThisFrame.Add((point.Y, villager, point));
        }

        // ⭐ And the band walking in or waiting to be greeted (D1101) — not in the roster yet, so asked of the band.
        foreach (Villager member in BandFigures)
        {
            stillAlive.Add(member.Id);
            Vector2 point = ToScreen(_bandTiles[member.Id]);
            _peopleThisFrame.Add((point.Y, member, point));
        }

        // ⭐ And the minstrel, on the road or at the tavern's door (D1324) — nobody's neighbour, so never in the roster.
        Vector2? minstrel = WhereTheMinstrelIs(world);
        if (minstrel is Vector2 playing)
        {
            stillAlive.Add(MinstrelFigureId);
            Vector2 point = ToScreen(playing);
            _peopleThisFrame.Add((point.Y, TheMinstrelsFigure(world), point));
        }

        // ⭐ The midwinter fire stands among them (A537): drawn when the first of those south of it is reached, or after the last.
        float? fireAt = world.TheMidwinterFireBurns ? ToScreen(new Vector2(world.MidwinterFire!.At.X, world.MidwinterFire.At.Y)).Y - (PersonPixels * PersonPointUp) : null;

        // ⭐ And whoever is walking out (5b) — gone from the sim, so asked of the walk, never the roster.
        if (_walkOuts.Count > 0)
        {
            var leavers = new List<(Villager Who, Vector2 Tile, float Shown)>();
            AddTheLeavers(world, stillAlive, leavers);
            foreach ((Villager who, Vector2 tile, _) in leavers)
            {
                Vector2 point = ToScreen(tile);
                _peopleThisFrame.Add((point.Y, who, point));
            }
        }

        _peopleThisFrame.Sort((a, b) => a.Y != b.Y ? a.Y.CompareTo(b.Y) : a.Who.Id.CompareTo(b.Who.Id));
        float scale = PersonPixels / PersonPainter.BakeHeight;
        bool poses = PersonPixels >= PosesFromPixels;
        PersonCache shadow = TheShadow();

        // ⭐ A321 (`sickbed-art.md §9`): a sick home's straw and herbs, over the houses and under the people.
        DrawTheSickHomes(world);
        foreach ((float back, Villager villager, Vector2 point) in _peopleThisFrame)
        {
            if (back > fireAt)
            {
                DrawTheBonfire();
                fireAt = null;
            }

            // ⭐ The motion (A130): the pose this frame, and how the picture is moved — the step paid for by the distance
            // the drawn point has walked (where it is drawn: the glide, or the road a nomad walks in on).
            // A leaver (5b) walks their road out and fades at its end, `shown` of them left.
            Vector2 live = _bandTiles.TryGetValue(villager.Id, out Vector2 onTheRoad) ? onTheRoad
                : villager.Id == MinstrelFigureId && minstrel is Vector2 there ? there
                : DrawnTile(villager);
            float shown = 1f;
            Vector2 road = villager.Alive
                ? WalkInPlaceOf(villager.Id, live, out _) ?? live
                : WalkOutPlaceOf(villager.Id, out shown) ?? live;
            (float walked, Vector2 heading) = WalkedTo(villager.Id, villager.LifeStage, road);

            // ⭐ The herdsman stopped at his beast (A409, A410) stands and works from the moment he is still.
            if (villager.Alive && ShepherdAt(villager, live, live) is { Standing: true })
            {
                heading = Vector2.Zero;
            }

            FigureKey still = PersonKeyOf(villager, world, heading);
            still = still with { Hold = WaitingBandHold(still.Hold, IsOfTheBand(villager.Id), world.BandWaiting) };

            // ⭐ The minstrel plays at the tavern's door (A537), and otherwise walks with empty hands and the lute on their back.
            bool minstrels = villager.Id == MinstrelFigureId;
            if (minstrels)
            {
                still = still with { Hold = TheMinstrelsHold(world.Minstrel?.Visit, still.Walking) };
            }

            // ⭐ The water pail's handle in the hand (A473, `pail-art.md`): the arm held still for it, the pail drawn below.
            still = WithThePail(still, villager);

            // ⭐ A mourner turned to the stone they stand at (A356, call 10 B); anyone else standing still faces us.
            if (villager.Alive && still.Hold == FigureHold.Mourn && CemeteryStandOf(world, villager) is (Vector2 standing, Vector2 stone))
            {
                (FigurePose turned, bool flip) = FacingToward(standing, stone);
                still = still with { Pose = turned, Flip = flip };
            }

            // ⭐ The digger mirrored at a grave right of the yard's middle (A356): the earth tossed inward, the heap off the hedge.
            if (villager.Alive && villager.State == VillagerState.Burying && DiggerMirrored(world, villager))
            {
                still = still with { Flip = true };
            }

            PersonMotion motion = MotionOf(still, AtWork(villager.State), walked, _peopleClock, poses);
            FigureKey key = still with { Beat = motion.Beat };

            // ⭐ A fisher at the dock's end casts, waits and lands the catch (A277): the beat and the facing are the cast's.
            Cast? cast = villager.Alive && poses ? CastOf(world, villager, still) : null;
            if (cast is Cast c)
            {
                key = still with { Beat = c.Moment.Beat, Flip = c.Flip };
                motion = new PersonMotion(c.Moment.Beat, 0f, 0f, 0f, 1f);
            }

            // ⭐ At a face: the dig's beats, the block lifted onto the stack at its end (A282).
            Dig? dig = villager.Alive && poses && cast is null ? DigOf(world, villager, still) : null;
            if (dig is Dig d)
            {
                (key, motion) = FaceKeyAndMotion(still, d);
            }

            // ⭐ At the block: the split's beats, the round set, struck and split (A292).
            Splitting? split = villager.Alive && poses && cast is null && dig is null ? SplittingOf(world, villager, still) : null;
            if (split is Splitting sp)
            {
                (key, motion) = SplitKeyAndMotion(still, sp.Moment);
            }

            // ⭐ The forester: the axe to fell, the spade to plant (A296).
            if (villager.Alive && poses && cast is null && dig is null && split is null && ForestryOf(world, villager, still) is ForestMoment fm)
            {
                (key, motion) = ForestKeyAndMotion(still, fm);
            }

            // ⭐ The other outdoor trades, in phrases (A297): strokes, a breather, a motion of their own.
            // ⭐ In the kitchen garden (A500): the farmer's sowing in spring, the lift in autumn, whatever their own trade.
            // ⭐ At the farmyard's work (A506): the sower's reach and toss — grain to the hens, salt for the pork.
            (JobKind? phraseTrade, VillagerState phraseState) = GardenWorkOf(villager.State, world.Clock.Season) is (JobKind gt, VillagerState gs)
                ? (gt, gs) : FarmPhraseOf(still.Farm) is (JobKind ft, VillagerState fs) ? (ft, fs) : (still.Trade, villager.State);
            RhythmMoment? rhythm = villager.Alive && poses && still.Hold == FigureHold.Tool && !still.Walking
                ? RhythmAt(phraseTrade, phraseState, villager.Id, _peopleClock, GraveFillingFor(world, villager), still.Snare || still.Farm == FarmWork.Milking) : null;
            if (rhythm is RhythmMoment rm)
            {
                key = still with { Beat = rm.Beat };
                motion = rm.Motion;
            }
            // ⭐ Painted off the main thread (D1192): until this look is ready they keep the last one they were drawn in.
            PersonCache? held = (minstrels ? TheMinstrelPainted(key) : null) ?? PaintedOrAsked(key);
            int drawnBeat = key.Beat;
            FigureKey drawnKey = key;
            if (held is not null)
            {
                _lastPersonKey[villager.Id] = key;
            }
            else
            {
                waiting++;
                if (_lastPersonKey.TryGetValue(villager.Id, out FigureKey before))
                {
                    held = CachedPerson(before, frame, false);
                    drawnBeat = before.Beat;
                    drawnKey = before;
                }
            }

            if (held is null)
            {
                // Over the frame's budget and never painted before: the dot for one frame, in their life stage's colour.
                Color dot = villager.LifeStage switch
                {
                    LifeStage.Child => ChildColour,
                    LifeStage.Elder => ElderColour,
                    _ => AdultColour,
                };
                DrawCircle(point, VillagerRadius, AtNight(new Color(dot, dot.A * shown)));
                continue;
            }

            held.DrawnAt(frame);
            KeepTheOtherPoses(key, frame);
            PaintedFigure f = held.Figure;
            float tall = f.FeetY / PersonPainter.FeetFromTop * scale;
            Vector2 feet = point + new Vector2(0f, tall * PersonPointUp);
            if (villager.Id == _selectedVillagerId && villager.Alive)
            {
                DrawTheSelectionAtTheFeet(feet, tall);
            }

            // The shadow on the ground at their feet, scaled to them and not moved with them (A130).
            PaintedFigure sf = shadow.Figure;
            float ss = f.FeetY / sf.FeetY * scale;
            // ⭐ By night (A249) a person comes most of the way back to daylight, so they are found.
            Color faded = PersonTint(shown);
            DrawTextureRect(shadow.Texture, new Rect2(feet - (new Vector2(sf.FeetX, sf.FeetY) * ss), new Vector2(sf.Width, sf.Height) * ss), tile: false, modulate: new Color(1f, 1f, 1f, shown));
            if (cast is Cast under)
            {
                DrawTheCastOnTheWater(under, feet, tall);
            }

            if (dig is Dig at)
            {
                DrawTheStackAndTheWedge(at, feet, tall);
            }

            if (split is Splitting round)
            {
                DrawTheRound(round, feet, tall);
            }

            // ⭐ The keeper's hand-bier (A356, call 7 B): out empty to fetch, back laden — behind them, or over them walking away.
            BierLoad load = villager.Alive && still.Trade == JobKind.Groundskeeper ? BierOf(villager.State, villager.CarryingTheDead != 0) : BierLoad.None;
            BierShape? bier = BierFor(villager, load, feet, tall, heading);
            if (bier is BierShape behind && behind.Centre.Y <= feet.Y)
            {
                DrawTheBier(behind, load == BierLoad.Laden);
            }

            // The person, lifted, leaned and squashed about their feet as the motion says.
            DrawSetTransform(feet + (new Vector2(motion.Dx, motion.Dy) * tall), Mathf.DegToRad(motion.Turn), new Vector2(1f, motion.Squash));
            var rect = new Rect2(-(new Vector2(f.FeetX, f.FeetY) * scale), new Vector2(f.Width, f.Height) * scale);
            DrawTextureRect(held.Texture, rect, tile: false, modulate: faded);
            DrawSetTransformMatrix(Transform2D.Identity);
            if (bier is BierShape ahead && ahead.Centre.Y > feet.Y)
            {
                DrawTheBier(ahead, load == BierLoad.Laden);
            }
            if (rhythm is RhythmMoment rd)
            {
                DrawTheRhythm(phraseTrade, phraseState, rd, feet, tall, villager.Id);
            }

            if (cast is Cast over)
            {
                DrawTheLineAndTheCatch(over, feet, tall, drawnBeat);
            }

            // ⭐ The water pail (`water-need.md §2e`, D782), painted and in the hand (A473, `pail-art.md`; Joe's pick B).
            if (villager.Alive && _pails.TryGetValue(villager.Id, out bool full))
            {
                DrawThePaintedPail(drawnKey, full, feet, tall, motion, faded);
            }

            Vector2 overHead = feet - new Vector2(0f, tall);
            float r = Mathf.Max(3f, tall * 0.12f);
            if (!villager.Alive)
            {
                DrawTheChevron(overHead, r, shown);
                continue;
            }

            if (WalkInProgressOf(villager.Id) is float walking)
            {
                DrawTheArrivalMark(overHead, r, walking);
            }
            else if (IsOfTheBand(villager.Id))
            {
                DrawTheBandsMark(world, overHead, r);
            }

            // ⭐ A321: ill out of doors (walking home, or in bed with no roof) — Joe's sick face over the head. Anyone drawn is out.
            // Gathered, drawn with the other marks you click: over the leaves when the canopy is drawn (A464).
            if (SickMarkOf(villager.State, villager.SickDays, housed: false) == SickMarkAt.OverTheHead)
            {
                _sickOverHeads.Add((overHead - new Vector2(0f, SickFacePixels * 0.6f), world.IsTended(villager)));
            }

            if (_mealShownUntil.TryGetValue(villager.Id, out double until))
            {
                float left = MealMarkLeft(until, _mealClock);
                if (left > 0f)
                {
                    DrawTheMealMark(overHead, r, left);
                }
                else
                {
                    _mealShownUntil.Remove(villager.Id);
                }
            }
        }

        if (fireAt is not null)
        {
            DrawTheBonfire();
        }

        // ⭐ The sick faces (A321) and the greeting bubbles (A453) — over the people here, or over the leaves after the canopy (A464).
        if (!MarksAfterTheCanopy)
        {
            DrawTheMarksOverTheLeaves(world);
        }

        _peopleWaitingLastFrame = waiting;
        _peopleDrawnAt = frame;
        foreach (int id in _lastPersonKey.Keys.Where(id => !stillAlive.Contains(id)).ToList())
        {
            _lastPersonKey.Remove(id);
        }

        foreach (int id in _walked.Keys.Where(id => !stillAlive.Contains(id)).ToList())
        {
            _walked.Remove(id);
        }
    }

    /// <summary>
    /// A person's other poses are part of their look: kept while any one of them is drawn, so a long pause (one pose shown
    /// for minutes) does not let the others go and leave the village repainting when it runs again (A130, after play).
    /// </summary>
    private void KeepTheOtherPoses(FigureKey key, ulong frame)
    {
        int most = key.Trade is JobKind.Fisher or JobKind.Quarrier or JobKind.Miner or JobKind.Woodcutter or JobKind.Forester
            or JobKind.Farmer or JobKind.Herdsman or JobKind.Groundskeeper or JobKind.Hunter ? PersonPainter.MostBeats : 2;
        for (int b = 0; b <= most; b++)
        {
            if (b != key.Beat && _people.TryGetValue(key with { Beat = b }, out PersonCache? other))
            {
                other.LastSeen = frame;
            }
        }
    }

    /// <summary>The selected person: the violet ring laid on the ground round their feet.</summary>
    private void DrawTheSelectionAtTheFeet(Vector2 feet, float tall)
    {
        const int n = 28;
        var ring = new Vector2[n + 1];
        float rx = tall * 0.30f, ry = tall * 0.11f;
        for (int k = 0; k <= n; k++)
        {
            float t = Mathf.Tau * k / n;
            ring[k] = feet + new Vector2(rx * Mathf.Cos(t), ry * Mathf.Sin(t));
        }

        DrawPolyline(ring, AtNight(SelectedRing), 2f, antialiased: true);
    }

    /// <summary>How far from a person's point a click still takes them: their body, not the dot's radius.</summary>
    private float PersonReach => PaintsPeople ? Mathf.Max(VillagerRadius, PersonPixels * 0.42f) : VillagerRadius;
}
