using System.Text.Json.Nodes;
using Kith.Sim.Core;
using Kith.Sim.Persistence;

namespace Kith.Sim.World;

/// <summary>What a store building is for.</summary>
public enum StoreKind
{
    /// <summary>Food, and only food (D32).</summary>
    Granary = 0,

    /// <summary>Materials — logs, firewood, and the stone, lumber and cloth to come.</summary>
    Warehouse = 1,

    /// <summary>
    /// The market — food and firewood, kept near the homes (D14).
    /// </summary>
    /// <remarks>
    /// The one store that is also a <see cref="Workplace"/>, because it is the one
    /// whose contents arrive by somebody's work rather than by producers dropping
    /// things off. It holds both kinds deliberately: the point is to be the short trip
    /// for whatever a household is short of, and sending them to the granary for one
    /// and the warehouse for the other would put the walking back.
    /// </remarks>
    Market = 2,

    /// <summary>
    /// The wagon the founders arrived in — the one building the player did not raise (D64).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>It exists so that D30 survives the cold start.</b> Goods live in buildings, and a
    /// village with nothing built would otherwise have nowhere for the founders' supplies to
    /// be. A cart is the honest answer: it is a place, it arrived with them, and it is the
    /// story §0 already tells about exiles.
    /// </para>
    /// <para>
    /// <b>It holds anything EXCEPT timber</b> (D90 step 4, landed with D96). It used to hold
    /// everything, because the founders' load is not sorted into a granary's worth of food
    /// and a warehouse's worth of timber — it is what they could carry. <b>Logs are the one thing
    /// that plausibly will not fit</b>, and Joe's opening turns on that: you cannot take
    /// timber until you have somewhere to put it, which is what gives the storage pile its
    /// reason back.
    /// </para>
    /// <para>
    /// <b>⭐ It also fixes a village that could be strangled by its own woodpile, in silence
    /// (D89).</b> Measured over forty years on the shipped config, the arm with trees painted
    /// and no store placed ran <b>4 → 6 → 2</b> against 8 or 9 for every other arm: the cart
    /// filled with timber — 677 logs of its 1,200 by year five — and the food it crowded out
    /// never arrived, 164 against 400+. The village then stopped having children and aged out
    /// with <b>zero starved and zero frozen</b>, which is a legibility failure before it is a
    /// balance one and precisely the uncozy death §0.1 rules out. <b>A cart that cannot hold
    /// logs cannot be strangled by them</b> — the constraint is structural rather than a
    /// warning the player has to read.
    /// </para>
    /// <para>
    /// Small, and <b>demolishable once empty</b> (Joe): a wagon standing in the square forever
    /// is a monument to a slice rather than a building.
    /// </para>
    /// <para>
    /// <b>It is not shelter.</b> <c>SimWorld.ShelterAt</c> knows only about homes, so
    /// standing at the cart is standing outdoors and the cold counts it as such.
    /// </para>
    /// </remarks>
    Cart = 3,

    /// <summary>
    /// A storage pile — goods stacked on cleared ground, and the first thing the player
    /// places (D76).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>It costs nothing but the ground it stands on</b>, which is what makes it the right
    /// first move: a village with nowhere to put things cannot begin, and asking it to build
    /// a warehouse out of timber it has nowhere to stack is a circle. Joe's opening starts here
    /// for the same reason Banished's does.
    /// </para>
    /// <para>
    /// <b>It holds anything, like the cart, so only its capacity restrains it.</b> That
    /// capacity is derived rather than typed in — a pile large enough to be the granary
    /// would delete the reason to build one.
    /// </para>
    /// <para>
    /// <b>Not shelter.</b> <c>SimWorld.ShelterAt</c> knows only about homes, so standing at
    /// a pile is standing outdoors and the cold counts it.
    /// </para>
    /// </remarks>
    Pile = 4,

    /// <summary>A barn — where the herd's hay is kept (D590, `livestock.md §0`). Hay is the only good it takes.</summary>
    Barn = 5,


    /// <summary>
    /// A trading post — what the merchant has carried down to sell, and what a boat left (D590, `trade.md §4.5`).
    /// </summary>
    /// <remarks>
    /// ⛔ <b>No good names it in <c>stored_by</c></b>, so no hauler ever carries a load there on the way to the
    /// nearest store; only the merchant's errands fill and empty it.
    /// </remarks>
    TradingPost = 6,

    /// <summary>
    /// ⭐ Kept only at the hut that gathers or makes it, in the workplace's own store (W6 piece 2): no store building is a hut,
    /// so nothing carries such a good away — the herbalist's herbs and remedies stay on the hut's shelf. <b>Appended at 7</b>
    /// (⚠️ D957's first draft put it at 6, which the trading post already held — found by `TradeRowsTests`).
    /// </summary>
    Hut = 7,
}

/// <summary>
/// A building that exists to hold things: a granary, or a materials warehouse.
/// </summary>
/// <remarks>
/// <para>
/// <b>Food and materials are deliberately kept in separate buildings</b> (D32). One
/// undifferentiated village pile would quietly delete the inequality D14 exists to
/// create — "one family starving beside a thriving neighbour" is the story
/// per-household food was introduced for, and a single shared store makes it
/// unexpressible.
/// </para>
/// <para>
/// Two buildings keep it, and change what inequality is <em>made of</em>. It stops
/// being about whose larder it is, which is an accident of which house a forager
/// happened to be born in, and becomes about <b>distance and hands</b>: a household on
/// the wrong end of the valley, or with nobody spare to send, eats worse than its
/// neighbours. That is spatial and watchable, and it feeds straight into catchment
/// (§2.2) and desire paths (§2.6) rather than sitting off to one side.
/// </para>
/// <para>
/// It is also the honest division: no village has ever kept its food and its timber in
/// the same warehouse, because one of them rots.
/// </para>
/// <para>
/// <b>The sim does not model that rot, deliberately</b> (D37). Spoilage was proposed as
/// the counterweight that stops a granary being a bank which permanently solves winter,
/// and it was cut — it is a tax the player takes no decision about, and it punishes a
/// well-run town as hard as a careless one. <see cref="Stockpile.Capacity"/> answers the
/// same danger better: there is no unlimited bank to have, because the building will not
/// hold it.
/// </para>
/// </remarks>
/// <summary>How a store takes deliveries (D389): the one control on every store's card.</summary>
public enum Stocking
{
    /// <summary>Takes what its <i>Takes:</i> row allows.</summary>
    Open,

    /// <summary>Takes nothing and keeps what it has — the player's, until they say otherwise.</summary>
    Closed,

    /// <summary>Takes nothing and is carried out to the other stores; <see cref="Open"/> again once empty.</summary>
    Emptying,
}

public sealed class StoreBuilding
{
    public required int Id { get; init; }

    public required StoreKind Kind { get; init; }


    private string _name = string.Empty;

    /// <summary>
    /// What the village calls it. Born with a place name; the player may give it another
    /// (D376) — ⛔ only through <c>SimWorld.Rename</c>, which validates and logs.
    /// </summary>
    public required string Name
    {
        get => _name;
        init { _name = value; BornAs = value; }
    }

    /// <summary>The name it was founded with — what a blank rename hands back.</summary>
    public string BornAs { get; private set; } = string.Empty;

    /// <summary>The player's name for it, or null while it carries the one it was born with — hashed sparsely.</summary>
    public string? GivenName => _name == BornAs ? null : _name;

    internal void Rename(string? given) => _name = given ?? BornAs;

    private Point _position;

    /// <summary>Where it stands — its true centre, not the tile it is filed under (D329).</summary>
    /// <remarks>
    /// <b>⚠️ <c>init</c> for building it, <see cref="MoveTo"/> for moving it, and nothing else.</b>
    /// Relocation is a builder's job with a construction site behind it, and this is the one door
    /// it comes through.
    /// ⭐⭐ <b>It is a <see cref="Point"/> since gridless 2c</b>, so a building stands where the
    /// player put it rather than in the middle of the nearest square. <see cref="Tile"/> is the
    /// derived index — *"which tile is this?"* rather than *"where is this?"* (`Point.cs`).
    /// </remarks>
    public required Point Position { get => _position; init => _position = value; }

    /// <summary>Which tile this building is filed under — derived, never stored.</summary>
    /// <remarks>
    /// ⛔ <b>Everything that asks the cost field or the map asks THIS.</b> Terrain, zones and
    /// travel cost stay tile-indexed for ever and deliberately (`specs/gridless.md §10.2`, Joe's
    /// call), so the grid did not go away — it stopped being where things ARE and became what the
    /// ground is like. <b>Derived rather than stored, or it is a second copy to keep in step</b>,
    /// which is this project's recurring bug.
    /// </remarks>
    public GridPos Tile => _position.ToTile();

    /// <summary>Move it. Only a finished relocation may.</summary>
    internal void MoveTo(Point to, Angle facing) => (_position, _facing) = (to, facing);

    /// <summary>Which way this store is turned (gridless 2b, D320).</summary>
    public Angle Facing { get => _facing; init => _facing = value; }

    private Angle _facing;

    /// <summary>
    /// The building it was raised as, or null for the founders' stores and the cart (D455).
    /// </summary>
    /// <remarks>
    /// ⛔ <b>A STORE KIND IS NOT A BUILDING.</b> The longhouse (the 3×1 store, retired D571) stored as a
    /// warehouse, and three places asked the catalogue for <em>the</em> building of a store kind — which answers
    /// the first row, the warehouse — so a longhouse being pulled down was a 2×2 warehouse site and a moved one
    /// would have been rebuilt a warehouse. Read through <c>SimWorld.BuildingKindOf</c>; a modder's wide store
    /// keeps the mechanism honest.
    /// </remarks>
    public BuildingKind? RaisedAs { get; init; }

    /// <summary>The tick this was finished — what its condition is read from (`building-condition.md §4.1`, D552).</summary>
    public ulong RaisedAtTick { get; set; }

    /// <summary>
    /// ⭐ The id of the site this was raised from, or last moved to where it stands by — 0 for none: the founders', one laid out free,
    /// and any from a save before D1387. The view lays its ground out by this, so a building stands at the end of its plot it was
    /// watched going up at (`larkspur-art.md`; Joe: <i>"Systems carries it"</i>); 0 is laid out by its own id, as it always was.
    /// </summary>
    /// <remarks>⛔ Saved and never hashed: nothing in the sim reads it (`StateHash`, where the raise is mixed). A sim rule that ever does hashes it first.</remarks>
    public int RaisedFromSiteId { get; internal set; }

    /// <summary>
    /// ⭐ The door it had as it was raised, or as it was moved to where it stands (D1392, `doors.md §13`): the view lays it out by this, so a
    /// door that goes to another wall turns no roof round. None for a building with no door.
    /// </summary>
    /// <remarks>⛔ Saved and never hashed: nothing in the sim reads it (`SimWorld.DoorAsRaised.cs`).</remarks>
    public DoorPlace? DoorAsRaised { get; internal set; }

    /// <summary>The tick the builders last mended it, or 0 never — the clock starts over from the later stamp.</summary>
    public ulong RepairedAtTick { get; set; }

    /// <summary>
    /// Whether it has fallen in — closed until the builders mend it (`building-condition.md §4.5`, D555). Set by the
    /// season's walk when its condition turns <em>ruin</em>, cleared by the repair; a decision made at a moment, so a
    /// fact (hashed sparsely, saved), not a per-read derivation.
    /// </summary>
    public bool Closed { get; set; }

    /// <summary>How many tiles across, before turning — from the building's row.</summary>
    public int ExtentWidth { get; init; } = 1;

    /// <summary>How many tiles deep, before turning — from the building's row.</summary>
    public int ExtentHeight { get; init; } = 1;

    /// <summary>The ground this store stands on.</summary>
    public Footprint Footprint => new()
    {
        Origin = _position,
        Width = ExtentWidth,
        Height = ExtentHeight,
        Facing = Facing,
    };

    /// <summary>Goods held here, and how much of them will fit.</summary>
    /// <remarks>
    /// The capacity is set when the building is founded, from
    /// <see cref="VillageEconomy.GranaryCapacity"/> or
    /// <see cref="VillageEconomy.WarehouseCapacity"/> — never typed in.
    /// </remarks>
    public required Stockpile Store { get; init; }

    /// <summary>
    /// The run's goods catalogue — <b>what this building asks whether it can hold a thing</b>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐ Held here rather than passed to <see cref="Accepts"/></b> (D210, slice 1b), because
    /// <c>Accepts</c> has <b>46 call sites</b> and a store building has eight — the cheaper seam
    /// by a wide margin, and the one that keeps every caller reading the way it did.
    /// </para>
    /// </remarks>
    public required GoodsCatalog Catalog { get; init; }

    /// <summary>
    /// Which goods the player has told this building to take, as a bitmask. Zero means
    /// they have not said, which is every building until somebody says otherwise.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Joe, D141:</b> <i>"user should be able to set which materials are stored in which
    /// buildings — e.g. a given storage pile will only accept logs, another only firewood,
    /// another only iron ore. Set at the building level."</i>
    /// </para>
    /// <para>
    /// <b>⭐ IT CAN ONLY EVER NARROW, NEVER WIDEN, and that is the whole safety of it.</b> The
    /// kind still decides what is possible — a granary holds food because that is what a
    /// granary is (D32), and no amount of clicking makes one hold iron. The mask filters what
    /// the kind already allows. So this control cannot produce a store that breaks the model,
    /// only one that declines part of what it could have held.
    /// </para>
    /// <para>
    /// <b>Player intent, so it is sim state and it is hashed</b> — but <b>sparsely</b>, the
    /// same shape as <see cref="Workplace.QueueRank"/> and <see cref="Workplace.Mode"/>: zero
    /// is "no opinion", zero mixes nothing, and a village where nobody has touched a filter
    /// hashes exactly as it did before filters existed. No golden moves for its existing.
    /// </para>
    /// <para>
    /// <b>⚠️ An all-refusing store is allowed, and is the player's to make.</b> D42's rule is
    /// that the game says so once and then obeys; goods with nowhere to go are set down on the
    /// ground (D96) and now say so in the Overview and on the map (D134, D140), so the mistake
    /// is visible and reversible rather than silent.
    /// </para>
    /// </remarks>
    /// <remarks>
    /// <b>⭐ WIDENED FROM <c>int</c> TO <c>long</c> (D210, slice 1b), AND THE OLD WIDTH WAS A
    /// CEILING NOBODY HAD COUNTED.</b> One bit per good, with <see cref="Spoken"/> formerly at bit
    /// 30 — so **good 30 would have set the sentinel**, and a store the player had never touched
    /// would report that they had. Not a crash: a filter that switches itself on. At 64 bits with
    /// the sentinel at 62, the ceiling is 62 goods, which is comfortably past the ~35 the content
    /// pass needs.
    /// </remarks>
    public long AllowedGoods { get; set; }

    /// <summary>
    /// Set on <see cref="AllowedGoods"/> the moment the player touches the filter, so that
    /// "takes nothing" is a different state from "has not said".
    /// </summary>
    /// <remarks>
    /// <b>⚠️ WITHOUT THIS, SWITCHING OFF THE LAST GOOD SWITCHED EVERYTHING BACK ON.</b> Zero
    /// means no opinion, so clearing the final bit landed straight back on the default and a
    /// warehouse the player had just told to take nothing accepted everything again — while the
    /// game had said out loud that it would take nothing. Caught by
    /// <c>AStoreThatWillTakeNothingSaysSoOnce</c> on its first run, which is what that guard is
    /// for: the empty case is exactly where a bitmask sentinel goes wrong.
    /// </remarks>
    public const long Spoken = 1L << 62;

    /// <summary>
    /// A saved filter, with every good the save never had let in (D827): a player who filtered a granary before barley
    /// existed did not keep barley out of it — they could not have. Untouched (0) stays untouched.
    /// </summary>
    internal static long AllowingGoodsTheSaveNeverHad(long saved, int goodsInTheSave, int goodsInTheData)
    {
        if (saved == 0)
        {
            return 0;
        }

        for (int g = goodsInTheSave; g < goodsInTheData && g < 62; g++)
        {
            saved |= 1L << g;
        }

        return saved;
    }

    /// <summary>Whether the player's filter permits this good. True when they have not said.</summary>
    public bool PlayerAllows(Goods goods) =>
        AllowedGoods == 0 || (AllowedGoods & (1L << (int)goods)) != 0;

    /// <summary>Whether this building will hold a given kind of goods, here and now.</summary>
    /// <remarks>
    /// The whole difference between the buildings, in one method — narrowed by whatever the
    /// player has said (D141). Deliberately a plain question rather than a set of flags: a
    /// modder adding a good should be able to see at a glance where it can go.
    /// </remarks>
    public bool Accepts(Goods goods) => !Closed && Gives(goods);

    /// <summary>Whether this building hands a given kind of goods out — what it would accept, ruin or not.</summary>
    /// <remarks>
    /// ⭐ <b>A store that has fallen in takes nothing in, and what it holds can still be fetched</b> (D553 call 4,
    /// `building-condition.md §4.5`, D555). The fetch paths asked <see cref="Accepts"/> for "who holds this", so closing
    /// a granary hid its food from everyone who would eat it. The player's <see cref="Stocking.Closed"/> still keeps
    /// what it has, as it always did.
    /// </remarks>
    public bool Gives(Goods goods) => Stocking == Stocking.Open && PlayerAllows(goods) && KindAccepts(goods);

    /// <summary>Whether this store will take a load of <paramref name="goods"/> — accepts it, and has room by <see cref="RoomFor"/>.</summary>
    public bool HasRoomFor(Goods goods) => Accepts(goods) && RoomFor(goods) > 0;

    /// <summary>
    /// Room this store has for <paramref name="goods"/> right now — <b>with half of a mixed
    /// store kept for food</b> (D361).
    /// </summary>
    /// <remarks>
    /// <para>
    /// ⛔⛔ <b>A CART FULL OF FIREWOOD STARVED THIRTEEN PEOPLE WITH NOBODY IDLE AND NOTHING
    /// WRONG.</b> Found by clock B on a played opening that had built five houses and never a
    /// granary (`AVillageGivenOnlyAPileOutlivesItsFounders`): laborers tidying the painted wood
    /// hauled firewood into the founding cart until it held 1,591 of its 1,650; the foragers'
    /// note read *"every store that takes food is full — nowhere to put more"*; food went 915 →
    /// 0 over four years and thirteen starved in the spring of year 30, beside a cart of fuel.
    /// Nothing had failed — every rule did what it said — which is exactly the failure §1.1
    /// forbids: a village dying of something it could not have seen coming.
    /// </para>
    /// <para>
    /// So a store that holds BOTH food and other goods keeps half its room for food: a non-food
    /// load sees only the space above what food is still owed. A granary (food only) and a
    /// warehouse (no food) are untouched — the rule is about sharing a roof, and they do not.
    /// One door (D142): <see cref="HasRoomFor"/> is what a hauler asks when choosing where to put a
    /// load down and <see cref="Put"/> clamps to the same number, so a planner and a hauler cannot
    /// disagree. ⚠️ <see cref="Accepts"/> is deliberately NOT room-aware — it also answers "does
    /// this store HOLD this kind of thing?" for fetching, and a full pile still holds its firewood.
    /// </para>
    /// </remarks>
    public int RoomFor(Goods goods) => RoomAsIf(goods, null);

    /// <summary>
    /// Whether every unit of <paramref name="adding"/> would go in once <paramref name="removing"/> has left — a count a good
    /// on each side — asked of <see cref="RoomFor"/>'s own rule, good by good in id order, as <see cref="Put"/> would land them.
    /// Nothing moves. The hand trade asks it before it moves anything (`specs/trade-window.md §5.2` 7, D1076).
    /// </summary>
    public bool WouldHoldAll(int[] removing, int[] adding)
    {
        ArgumentNullException.ThrowIfNull(removing);
        ArgumentNullException.ThrowIfNull(adding);
        var change = new int[Store.Slots];
        for (int g = 0; g < change.Length; g++)
        {
            change[g] = -removing[g];
        }

        for (int g = 0; g < change.Length; g++)
        {
            if (adding[g] > 0)
            {
                if (RoomAsIf((Goods)g, change) < adding[g])
                {
                    return false;
                }

                change[g] += adding[g];
            }
        }

        return true;
    }

    /// <summary><see cref="RoomFor(Goods)"/> as if each good's count were moved by <paramref name="change"/> (null: as it is).</summary>
    private int RoomAsIf(Goods goods, int[]? change)
    {
        int moved = 0;
        for (int g = 0; change is not null && g < change.Length; g++)
        {
            moved += change[g];
        }

        int free = change is null ? Store.FreeSpace : Math.Max(0, Store.Capacity - (Store.Held + moved));

        // ⭐⭐ A MARKET'S ROOM FOR A GOOD IS ITS LIMIT'S (D612, Joe's call: the per-good limits replace the half-for-food
        // rule at a market). They cannot add up past the building (`MostItMayKeep`), so they ARE its split — and asked here,
        // the one door, every load anybody brings is held to them: a forager overflowing a full granary cannot fill the
        // whole 8,000 with forage, which is the D361 failure the half rule stood in for.
        if (Kind == StoreKind.Market)
        {
            int under = KeepsUpTo(goods) - (Store[goods] + (change?[(int)goods] ?? 0));
            return under <= 0 ? 0 : (under < free ? under : free);
        }

        if (!SharesItsRoofWithFood)
        {
            return free;
        }

        int foodHeld = 0;
        int othersHeld = 0;
        for (int id = 0; id < Catalog.Count; id++)
        {
            // ⭐ Food's side includes a good kept with food (ale, D838): it never makes a granary a mixed store.
            int held = Store[(Goods)id] + (change is not null && id < change.Length ? change[id] : 0);
            if (Catalog.FoodSideOfTheRoof(id))
            {
                foodHeld += held;
            }
            else
            {
                othersHeld += held;
            }
        }

        // ⭐ AND HALF FOR EVERYTHING ELSE (D409) — D361 one way round, now both. Food filled a
        // cold start's cart (1,598 of 1,650) the moment forage could be asked for past it, the pile
        // was full of logs, and no store in the village had room for one log of firewood: seed 2
        // froze in year 9 beside 420 split firewood lying on the ground. Whichever side fills a
        // shared roof, the other still has its half.
        int owed = (Store.Capacity / 2) - (Catalog.FoodSideOfTheRoof((int)goods) ? othersHeld : foodHeld);
        int room = owed <= 0 ? free : free - owed;
        return room < 0 ? 0 : room;
    }

    /// <summary>Put goods in, up to the room <see cref="RoomFor"/> allows; how many went in.</summary>
    public int Put(Goods goods, int amount)
    {
        int room = RoomFor(goods);
        return Store.Add(goods, amount < room ? amount : room);
    }

    /// <summary>Whether this kind of store can hold food AND something that is not food.</summary>
    private bool SharesItsRoofWithFood
    {
        get
        {
            bool food = false;
            bool other = false;
            for (int id = 0; id < Catalog.Count; id++)
            {
                if (!Catalog.StoredBy((Goods)id, Kind))
                {
                    continue;
                }

                if (Catalog.FoodSideOfTheRoof(id))
                {
                    food = true;
                }
                else
                {
                    other = true;
                }
            }

            return food && other;
        }
    }

    /// <summary>
    /// Whether this store takes deliveries, keeps what it has, or is being carried out (D389,
    /// `storage-and-distribution.md §14.11`) — <b>one control, three exclusive states</b>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐ THE SECOND HALF OF RELOCATION, AND JOE NAMED IT AS ITS OWN FUNCTION</b> (2026-08-26):
    /// *"storage buildings must be 'emptied' first — another function to build."* A full granary
    /// cannot be carried across the valley, and **demolishing one destroys what is inside** (D221,
    /// his call), so without this the only way to move a store was to throw away its contents.
    /// </para>
    /// <para>
    /// <b>⛔ AN EMPTYING STORE REFUSES EVERYTHING</b>, which is the whole mechanism and not a side
    /// effect: a store that still accepted goods would be filled by the same errands that were
    /// emptying it, and the two would race for ever. *Refusing is what makes the drain monotonic.*
    /// A closed store refuses too, and keeps what it has.
    /// </para>
    /// <para>
    /// ⭐ <b>Emptying ends itself (D389).</b> Joe: *"once it is empty, it should automatically go
    /// back to being able to be stocked. presently the user has to click 'empty' again."* The
    /// errand that carries the last armful out sets the store <see cref="Stocking.Open"/> and says
    /// so. Closed is the player's and stays until they say otherwise. ⛔ Hashed, sparsely: an open
    /// store — every store in every village that never used the control — mixes nothing.
    /// </para>
    /// </remarks>
    public Stocking Stocking { get; set; }

    /// <summary>Whether the village is carrying this store out (see <see cref="Stocking"/>).</summary>
    public bool Emptying => Stocking == Stocking.Emptying;

    /// <summary>
    /// What this kind of building can hold at all, before the player narrows it (D141).
    /// </summary>
    /// <remarks>
    /// Public because two callers need the question asked without the player's filter in the
    /// way: <c>SetStoreAccepts</c>, to refuse widening past what the kind allows, and the view,
    /// to decide which buttons to offer — a filter that hid its own "turn it back on" button
    /// would be a one-way door.
    /// </remarks>
    public bool CanEverHold(Goods goods) => KindAccepts(goods);

    /// <summary>
    /// ⭐ What can be carried out of it: everything it holds of the goods its kind keeps (D1256). The founders' chest rides in the
    /// cart — remedies, which only a herbalist's hut keeps — so no store would ever take it: counted as cargo, it held an emptying
    /// open and a demolition refused for years in Joe's Willowdale (<i>"it says there are 9 items in it so i cant demolish"</i>).
    /// Not a cached count: it is asked when a store is told to empty, when an armful leaves one, and when one is pulled down.
    /// </summary>
    public int Cargo
    {
        get
        {
            int cargo = 0;
            for (int g = 0; g < Store.Slots; g++)
            {
                if (Store[(Goods)g] > 0 && CanEverHold((Goods)g))
                {
                    cargo += Store[(Goods)g];
                }
            }

            return cargo;
        }
    }

    /// <summary>
    /// Whether this building is somewhere the village <b>keeps</b> things, as opposed to
    /// somewhere it <b>hands them out</b> (D199).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Joe's distinction, in his words:</b> *"I want to separate the actual storage buildings
    /// (storage pile, granary, warehouse, warehouse, etc) from the market (distribution building)."*
    /// The market is where goods are put **near the people who need them**; everywhere else is
    /// where the village's production is **kept**.
    /// </para>
    /// <para>
    /// <b>⛔ IT EXISTS BECAUSE THE MARKET WAS QUIETLY BECOMING A SECOND GRANARY.</b>
    /// <c>StoreForTheLoad</c> sends a producer's load to the nearest store of the right kind and
    /// then, if that is full, to <em>anything that accepts it</em> — and the market accepts food
    /// and firewood. Measured over thirty years, it sat **600 above** what the village's homes
    /// need, none of it carried there on purpose. That is exactly what
    /// <c>market_stock_per_household</c>'s own config comment says must not happen: *"a market is
    /// a short trip, not a second granary."*
    /// </para>
    /// <para>
    /// <b>⭐ It does not stop a MARKETER putting things there</b>, which is the whole of the
    /// market's job — including household overflow, because §14.3's *"in"* direction is carried
    /// by a marketer too. *A trader may stock it and empty a family's larder into it; a forager
    /// coming home with berries may not.*
    /// </para>
    /// <para>
    /// <b>Expressed as a property of the building rather than a list at each call site</b>, so a
    /// warehouse — Joe names one — is storage the day it exists, with nothing to remember.
    /// </para>
    /// </remarks>
    public bool IsStorage => Kind != StoreKind.Market;

    private StockLimits? _limits;

    /// <summary>
    /// How much of each good the player wants kept at <b>this</b> counter (D372, Joe:
    /// *"markets have their own individual item storage limit"*) — <c>null</c> per good means
    /// the derived number, <c>VillageEconomy.MarketStockWanted</c>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The village stock limits' shape (<see cref="StockLimits"/>, D62), one building down. Only a
    /// market reads it — <see cref="Core.SimWorld.SetMarketLimit"/> refuses anything else — and a
    /// market nobody has typed at holds nothing here, so it hashes as it did before the control
    /// existed (the same silence as <see cref="AllowedGoods"/>).
    /// </para>
    /// <para>
    /// ⚠️ A ceiling, not an order to clear: a limit below what the counter holds stops the
    /// marketer stocking it and leaves what is there for the households to draw down.
    /// </para>
    /// </remarks>
    public StockLimits Limits => _limits ??= new StockLimits(Catalog.Count);

    /// <summary>
    /// What a market's good keeps before the player says otherwise (D612, <c>market_starting_limit</c>) — handed over by
    /// the sim when it raises or loads a market. Config, so never hashed or saved.
    /// </summary>
    internal int StartingLimit { get; set; }

    /// <summary>
    /// Whether the village knows of a good (<c>SimWorld.KnowsOf</c>), handed over by the sim with
    /// <see cref="StartingLimit"/>. A good it does not know yet keeps nothing and takes none of the room: bread waits for
    /// the oven, as its row on the card does. Derived, so never hashed or saved.
    /// </summary>
    internal Func<Goods, bool>? Knows { get; set; }

    /// <summary>
    /// ⭐ How much of a good this market keeps (D612): the player's limit, or the starting one — and the starting one only
    /// out of what the set limits and the goods before it in the catalogue's order have left of the room, so the limits
    /// <b>never add up past the building</b>. Untouched, six goods at 1,000 keep 6,000 of 8,000 and none is cut; a good
    /// learned late (bread, when the oven comes) into a nearly full market keeps what is left, and its row says so.
    /// </summary>
    /// <remarks>
    /// Asked of a store that is not a market, or of a good it does not count, it is 0. Walked in the catalogue's order, so
    /// the answer is the same every run. ⚠️ A save from before D612 may hold limits that already pass the room; they are
    /// kept as they are (a load changes nothing) and only a lowering is accepted until they fit.
    /// </remarks>
    public int KeepsUpTo(Goods goods) => Keeps(goods, absent: null);

    /// <summary>
    /// The most a market may be told to keep of a good (D612, Joe: <i>"limit the user from setting a total limit for all
    /// items beyond the building's max capacity"</i>) — the room less what every other good it counts keeps.
    /// </summary>
    public int MostItMayKeep(Goods goods)
    {
        int others = 0;
        for (int id = 0; id < Catalog.Count; id++)
        {
            if ((Goods)id != goods)
            {
                others += Keeps((Goods)id, absent: goods);
            }
        }

        int most = Store.Capacity - others;
        return most < 0 ? 0 : most;
    }

    /// <summary>What every good this market counts keeps, together — never more than its room for a market raised since D612.</summary>
    public int KeptInAll
    {
        get
        {
            int all = 0;
            for (int id = 0; id < Catalog.Count; id++)
            {
                all += KeepsUpTo((Goods)id);
            }

            return all;
        }
    }

    /// <summary>A market counts a good it can hold and the village knows; nothing else counts anything.</summary>
    private bool Counts(Goods goods) => Kind == StoreKind.Market && KindAccepts(goods) && (Knows?.Invoke(goods) ?? true);

    /// <summary>The player's set limits on the goods this market counts, but one.</summary>
    private int SetLimitsBut(Goods? but)
    {
        int all = 0;
        for (int id = 0; id < Catalog.Count; id++)
        {
            var goods = (Goods)id;
            if (goods != but && Counts(goods) && _limits?.For(goods) is int set)
            {
                all += set;
            }
        }

        return all;
    }

    /// <summary>
    /// <see cref="KeepsUpTo"/>, as it reads with <paramref name="absent"/> taking none of the room — what the others keep
    /// beside it. The starting limit is shared out in the catalogue's order over what the set limits leave.
    /// </summary>
    private int Keeps(Goods goods, Goods? absent)
    {
        if (goods == absent || !Counts(goods))
        {
            return 0;
        }

        if (_limits?.For(goods) is int set)
        {
            return set;
        }

        int left = Store.Capacity - SetLimitsBut(absent);
        for (int id = 0; id < Catalog.Count; id++)
        {
            var other = (Goods)id;
            if (other == absent || !Counts(other) || _limits?.For(other) is int)
            {
                continue;
            }

            int keeps = left <= 0 ? 0 : (StartingLimit < left ? StartingLimit : left);
            if (other == goods)
            {
                return keeps;
            }

            left -= keeps;
        }

        return 0;
    }

    /// <summary>
    /// What this kind of building holds — <b>read off the good's row, not a switch</b>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐ THIS WAS A SWITCH OVER <see cref="StoreKind"/> NAMING GOODS ON THE RIGHT-HAND
    /// SIDE</b> (D210), so adding a good meant editing a method in the sim — which is precisely
    /// what `goods-catalog.md §2.1` forbids and what made the row decorative until now. Every
    /// rule it encoded is preserved, as <c>stored_by</c> on each row:
    /// </para>
    /// <list type="bullet">
    /// <item><b>Granary</b> — food, and only food (D32).</item>
    /// <item><b>Warehouse</b> — materials, which is what it has always been for: logs, firewood,
    /// stone, tools and iron. The market does not take them, because it exists to be the short
    /// trip for whatever a HOUSEHOLD is short of (D14, D78).</item>
    /// <item><b>Market</b> — food and firewood, near the homes.</item>
    /// <item><b>Cart</b> — <b>everything but timber</b> (D90 step 4). The founders' load was never
    /// sorted; it is what they could carry (D64), and logs are the one thing that plausibly will
    /// not fit in a wagon you arrived in. That single refusal is what makes the storage pile
    /// load-bearing — you cannot take timber until you have somewhere to put it — and what stops
    /// D89's silent strangling, where a cart packed with logs crowded out the food and the village
    /// aged out with nobody starved and nobody frozen.</item>
    /// </list>
    /// <para>
    /// <b>⭐⭐ THE PILE IS A ROW LIKE EVERY OTHER STORE NOW (Joe, 2026-08-25):</b> *"remove 'food'
    /// as an option for stockpiles. It will have to remain on the cart until there is a granary
    /// built."*
    /// </para>
    /// <para>
    /// <b>It used to be a special case here</b> — <c>Kind == StoreKind.Pile || …</c> — on the
    /// reasoning that *a heap does not specialise*, so *"takes everything"* was a statement about
    /// the pile rather than a fact about any good. **That stopped being true the moment one good
    /// was excluded**, and the honest move was to delete the exception rather than grow an
    /// if-not-food inside it: the pile appears in `stored_by` on the five goods it takes, and is
    /// absent from food.
    /// </para>
    /// <para>
    /// ⚠️ <b>So food has nowhere to go until a granary stands</b>, which is the intended pressure:
    /// the founders' cart is the only thing that holds it, and the granary stops being a building
    /// the player gets round to. **The cart already refuses logs** (D90) — between them the two
    /// refusals are what make the opening a sequence rather than a pile of options.
    /// </para>
    /// </remarks>
    private bool KindAccepts(Goods goods) => Catalog.StoredBy(goods, Kind);

    // ---------------------------------------------------------------
    //  Save and load (`specs/save-load.md §5`)
    // ---------------------------------------------------------------

    internal JsonObject ToSave() => new()
    {
        ["id"] = Id,
        ["kind"] = SaveWriter.Enum(Kind),
        ["born_as"] = BornAs,
        ["given_name"] = GivenName,
        ["at"] = SaveWriter.Point(_position),
        ["facing"] = SaveWriter.Angle(Facing),
        ["raised_as"] = SaveWriter.Enum(RaisedAs),
        ["raised_at"] = SaveWriter.Hex(RaisedAtTick),
        ["raised_from_site"] = RaisedFromSiteId != 0 ? RaisedFromSiteId : null, // D1387: optional, so an older save reads none
        ["repaired_at"] = SaveWriter.Hex(RepairedAtTick),
        ["door_as_raised"] = DoorPlace.ToSave(DoorAsRaised), // D1392: optional, so an older save reads none
        ["closed"] = Closed,
        ["width"] = ExtentWidth,
        ["height"] = ExtentHeight,
        ["store"] = Store.ToSave(),
        ["allowed_goods"] = SaveWriter.Hex(AllowedGoods),
        ["stocking"] = SaveWriter.Enum(Stocking),
        ["limits"] = _limits?.ToSave(),
    };

    internal static StoreBuilding FromSave(SaveReader save, GoodsCatalog catalog)
    {
        var store = new StoreBuilding
        {
            Id = save.Int("id"),
            Kind = save.Enum<StoreKind>("kind"),
            Name = save.String("born_as"),
            Position = save.Point("at"),
            Facing = save.Angle("facing"),
            RaisedAs = save.NullableEnum<BuildingKind>("raised_as"),
            RaisedAtTick = save.ULong("raised_at"),
            RaisedFromSiteId = save.HasValue("raised_from_site") ? save.Int("raised_from_site") : 0,
            RepairedAtTick = save.ULong("repaired_at"),
            DoorAsRaised = DoorPlace.FromSave(save),
            Closed = save.HasValue("closed") && save.Bool("closed"),
            ExtentWidth = save.Int("width"),
            ExtentHeight = save.Int("height"),
            Store = Stockpile.FromSave(save.Object("store")),
            Catalog = catalog,
            AllowedGoods = AllowingGoodsTheSaveNeverHad(save.Long("allowed_goods"), save.Object("store").Ints("held").Count, catalog.Count),
            Stocking = save.Enum<Stocking>("stocking"),
        };

        store.Rename(save.NullableString("given_name"));
        if (save.HasValue("limits"))
        {
            store.Limits.ReadSave(save, "limits");
        }

        return store;
    }
}

/// <summary>The kinds of goods a store can hold. Lumber and cloth land here next.</summary>
/// <remarks>
/// <para>
/// <b>The values are hashed by position</b> — <see cref="Stockpile"/> indexes by them and
/// <see cref="StockLimits.Kinds"/> is ordered by them — so a good may be <em>appended</em>
/// but never renumbered. Renumbering would silently reinterpret every saved limit and every
/// golden hash as being about a different good.
/// </para>
/// <para>
/// <b>Stone and tools exist before anything makes or spends them, deliberately.</b> Joe's
/// call: do the indexed-goods refactor when the first new good lands, not before and not
/// after — so the good is what proves the refactor, and the machinery around it (limits,
/// hashing, the panel, what a warehouse will take) lands in one piece rather than being
/// retrofitted per good. <b>Stone gets its source in slice C3</b>, where the map generator
/// places rock and the player paints it to be cleared; <b>tools get their workshop</b> when
/// D17 comes off the shelf. Until then the only tools in the world are the ones the founders
/// arrived with.
/// </para>
/// </remarks>
public enum Goods
{
    /// <summary>
    /// Plant food — <b>berries and mushrooms picked wild, wheat and corn grown</b>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// ⛔⛔ <b>THIS WAS CALLED `Food`, AND THE NAME CAUSED FIVE BUGS.</b> Once fish and meat
    /// existed, *food* became an umbrella over three goods — but the FIRST one kept the word,
    /// so `Stockpile[Goods.Produce]` read as *"the household's food"* while meaning one third of it.
    /// D277, D283, D285 and D298 are all that mistake: a dowry that sent a meat-eating
    /// family's child away with nothing, a hunger line that said *"nothing left to eat"* over
    /// a full larder, a granary of fish nobody could eat. **Each looked perfectly reasonable.**
    /// </para>
    /// <para>
    /// ⭐ <b>`Produce` cannot be misread as "all food"</b> (Joe, 2026-09-05), and the value
    /// stays **0** — ids are hashed by position, so the rename moves no golden.
    /// </para>
    /// </remarks>
    Produce = 0,
    Logs = 1,
    Firewood = 2,

    /// <summary>What a building past a log hut costs (D63). Placed by the map, not grown.</summary>
    Stone = 3,

    /// <summary>
    /// <b>The stone tool</b> — what the founders brought (D17, D64), and since D391 what a smith
    /// makes. Its row has been called <em>"stone tools"</em> since iron tools came (Joe,
    /// 2026-10-01, `tools-and-the-smith.md §9.2`); the enum keeps <c>Tools</c> because id 4 is what
    /// every golden is pinned to and the player never sees this word.
    /// </summary>
    Tools = 4,

    /// <summary>Ore, cleared from a visible seam or mined (D84, D90).</summary>
    Iron = 5,

    /// <summary>
    /// Pulled from the river — <b>the first food that is not foraged or farmed</b> (D19).
    /// </summary>
    /// <remarks>
    /// <para>
    /// ⭐⭐ <b>THE FIRST GOOD ADDED SINCE FOOD BECAME A CAPABILITY</b> (D277), and it is why that
    /// slice was done first: `nutrition` is what makes this edible, and every reader of *"how much
    /// food has the village got"* already asks the catalogue rather than naming <see cref="Produce"/>.
    /// </para>
    /// <para>
    /// ⚠️ <b>Worth exactly what food is worth per unit, and that is enforced at load.</b> A
    /// second edible good is allowed; a second nutritional VALUE is not, until the survival floor
    /// is re-derived against a diet rather than against one food (see <c>GoodRow.Nutrition</c>).
    /// </para>
    /// </remarks>
    Fish = 6,

    /// <summary>
    /// Taken from wild game — <b>the food that is worth the most and costs the most to get</b>
    /// (D19, and D3057's argument for hunting over livestock).
    /// </summary>
    /// <remarks>
    /// ⚠️ <b>Worth exactly what food and fish are worth per unit, and that is enforced at
    /// load.</b> A third edible good is free; a second nutritional VALUE is still refused until the
    /// survival floor is re-derived against a diet rather than against one food. See
    /// <c>GoodRow.Nutrition</c> — the rule that made <see cref="Fish"/> cheap to add is what makes
    /// this one cheap too.
    /// </remarks>
    Meat = 7,

    /// <summary>
    /// Hide off the same animal — <b>the first good with no consumer</b>.
    /// </summary>
    /// <remarks>
    /// ⭐ <b>It accumulates on purpose, and that is not an oversight to be tidied away.</b> The
    /// chain is <em>hunting → leather → tailor → clothing</em> (D2753's build order, in those
    /// words), and `specs/clothing.md` has been blocked partly on *"there is no leather"* since it
    /// was written. **A pile of hides nobody can use yet is the visible half of that dependency**,
    /// and the tailor is what spends it.
    /// </remarks>
    Leather = 8,

    /// <summary>
    /// ⭐⭐ Grain off a farm — <b>the first food that is not the umbrella</b> (D348, Joe's
    /// ruling: *"option 2"*, a real good rather than a rename).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <see cref="Produce"/> was renamed from <c>Food</c> in D299 precisely because it was one
    /// third of the village's food and not the whole; this is the first thing that makes the
    /// distinction matter on the farm side. **A forager still fills <see cref="Produce"/>; a
    /// farm grows this**, and `food-catalog.md`'s chain — wheat → flour → bread,
    /// wheat → beer — hangs off it later.
    /// </para>
    /// <para>
    /// ⚠️ <b>Edible raw, at the same worth as every other food</b>, because the survival
    /// floor is derived on farms feeding the village and the config refuses two nutrition values
    /// until a diet is derived (D277). *The chain is what changes that, not this row.*
    /// </para>
    /// </remarks>
    Wheat = 9,

    /// <summary>
    /// ⭐ <b>The iron tool</b> — quicker, richer and longer-lasting than the stone one, forged from
    /// iron and firewood once the smithy is known (`tools-and-the-smith.md §9`, D434).
    /// </summary>
    /// <remarks>
    /// Appended, never renumbered. Its numbers are its row's (<c>GoodRow.ToolUses</c> and the two
    /// bonuses), priced from <c>iron_tool_*</c> keys — nothing in the sim names it but the default
    /// row and the default forge recipe.
    /// </remarks>
    IronTools = 10,

    /// <summary>
    /// ⭐ <b>Flour</b> — wheat ground at a mill, and what a bakery bakes (`specs/food-chain.md §4`, D522).
    /// </summary>
    /// <remarks>
    /// Not food: nobody eats a sack of flour, which is why the mill never grinds while the village is
    /// hungry. Kept dry — a warehouse, never a granary (the birth gate measures granary room).
    /// </remarks>
    Flour = 11,

    /// <summary>
    /// ⭐ <b>Bread</b> — baked from flour, and the first food worth more than one (`food-chain.md §3`).
    /// </summary>
    /// <remarks>
    /// A meal of bread costs what any meal costs and holds hunger off for longer
    /// (<c>Villager.FullFor</c>); stored where food is stored, because the birth gate reads granaries.
    /// </remarks>
    Bread = 12,

    /// <summary>
    /// ⭐ <b>Hay</b> — cut on a barn's pasture in the growing seasons, fed to the herd in winter (D590,
    /// `specs/livestock.md §0`).
    /// </summary>
    /// <remarks>
    /// Kept only in a barn (D52: a good sharing a room is a shortage nobody can read), never eaten by a villager.
    /// Ships with no starting limit, so no golden moves for it existing (`trade.md §11.1`). <b>Appended at 13.</b>
    /// </remarks>
    Hay = 13,

    /// <summary>
    /// ⭐ A coat — leather sewn at the tailor's shop, worn by an adult: <b>a roof you wear</b> (Joe, D659;
    /// `clothing.md`). Open ground chills whoever wears one at the roof's rate.
    /// </summary>
    /// <remarks>Appended, never renumbered. A material (D107): the warehouse's, never a granary's or the market's.
    /// How many winters it lasts is its row's (<c>GoodRow.CoatWinters</c>). The good D62's list called *"50 clothes"*.</remarks>
    Clothing = 14,

    /// <summary>
    /// ⭐ A handcart — logs made into a cart at the workshop by the carpenter (D678, `workshop-and-the-carpenter.md §5`).
    /// In Slice W a good on a shelf with a name, a colour and a row; what it does for a household is Slice H
    /// (`handcart.md §3`).
    /// </summary>
    /// <remarks>
    /// Appended, never renumbered. Stored where tools are — the warehouse, the founders' cart and the pile — <b>never the
    /// market</b> (Joe, D672 call 1). ⚠️ <i>Handcart</i>, never <i>Cart</i>: <see cref="StoreKind.Cart"/> is the founders'
    /// store, and the two must not be confused in code.
    /// </remarks>
    Handcart = 15,

    /// <summary>
    /// ⭐ <b>Barley</b> — the second crop (W7, `specs/barley.md`, D821–D825): eaten raw like wheat, and the grain W3's
    /// brewery will brew. Learned when the foragers have gathered <c>barley_unlock_forage</c> from the wild (D824).
    /// </summary>
    /// <remarks>
    /// Appended, never renumbered. Food at nutrition 1, stored where wheat is (the birth gate reads granaries). ⚠️ A second
    /// <i>grain</i>, not a second food group: wheat's chain (the mill, bread) stays wheat's (call 5).
    /// </remarks>
    Barley = 16,

    /// <summary>
    /// ⭐ <b>Ale</b> — brewed from barley at a brewery and drunk at a tavern (W3, `specs/tavern.md`, D834). Nobody eats it: a
    /// good, not a food, so it never counts toward a meal, the floor or the birth gate.
    /// </summary>
    /// <remarks>Appended at 17, never renumbered; a save from before it opens with none held anywhere (D827).</remarks>
    Ale = 17,

    /// <summary>
    /// ⭐ Herbs (W6 piece 2, `health.md §6.2`) — gathered by the herbalist in the woods round the hut, spring to autumn, and kept
    /// there (<see cref="StoreKind.Hut"/>). Not food. <b>Appended at 18.</b>
    /// </summary>
    Herbs = 18,

    /// <summary>
    /// ⭐ A remedy (W6 piece 2, `health.md §6.2`) — made at the herbalist's hut from herbs on W1's batch row, kept on its shelf, one
    /// carried to each fevered patient tended. Not food. <b>Appended at 19.</b>
    /// </summary>
    Remedy = 19,

    /// <summary>
    /// ⭐ Wool (W10, `warm-clothing.md §5.3`) — a sheep's fleece, shorn each summer at the barn and off a culled sheep, carried to a
    /// warehouse as the cull's leather is. The fleece <b>is</b> the wool: no weaver, no cloth (call 7). Not food. <b>Appended at 20.</b>
    /// </summary>
    Wool = 20,

    /// <summary>
    /// ⭐ The wool coat (W10, `warm-clothing.md §5.5`) — three fleeces at the tailor's shop, three winters on a back, and <b>it keeps
    /// the cold out</b> (<c>coat_warmth</c> 2): no chill outdoors, none under a fireless roof. Cut for a grown body. <b>Appended at
    /// 21.</b>
    /// </summary>
    WoolCoat = 21,

    /// <summary>
    /// ⭐ Apples (7C, `orchards-bees.md §5.3`) — an orchard's fruit, picked each autumn once its trees bear. Food, the forage
    /// group: fruit is forage grown at home. <b>Appended at 22.</b>
    /// </summary>
    Apples = 22,

    /// <summary>⭐ Pears (7C) — an orchard's fruit, as apples. Food, the forage group. <b>Appended at 23.</b></summary>
    Pears = 23,

    /// <summary>⭐ Cherries (7C) — an orchard's fruit, eaten only (Joe's call 5). Food, the forage group. <b>Appended at 24.</b></summary>
    Cherries = 24,

    /// <summary>⭐ Honey (7C) — the apiary's, a beekeeper's spring and summer. Food, the forage group; brewed as mead. <b>Appended at 25.</b></summary>
    Honey = 25,

    /// <summary>⭐ Cider (7C) — a drink brewed from apples at the brewery, poured at the tavern. Not food. <b>Appended at 26.</b></summary>
    Cider = 26,

    /// <summary>⭐ Perry (7C) — a drink brewed from pears, as cider is. Not food. <b>Appended at 27.</b></summary>
    Perry = 27,

    /// <summary>⭐ Mead (7C) — a drink brewed from honey, as cider is. Not food. <b>Appended at 28.</b></summary>
    Mead = 28,

    /// <summary>
    /// ⭐ Rye (7D, `fields-garden.md §5.1`; Joe's calls 1 and 2, D1241) — the hardy grain: a farm's third field crop, learned when the
    /// first dry year is told, eaten as grain as barley is; a dry year withers half as much of it. <b>Appended at 29.</b>
    /// </summary>
    Rye = 29,

    /// <summary>⭐ Cabbage (7D, `fields-garden.md §5.2`) — a kitchen garden's vegetable, eaten as forage (Joe's call 6, D1241). <b>Appended at 30.</b></summary>
    Cabbage = 30,

    /// <summary>⭐ Onions (7D, `fields-garden.md §5.2`) — a kitchen garden's vegetable, eaten as forage (Joe's call 6, D1241). <b>Appended at 31.</b></summary>
    Onions = 31,

    /// <summary>⭐ Carrots (7D, `fields-garden.md §5.2`) — a kitchen garden's vegetable, eaten as forage (Joe's call 6, D1241). <b>Appended at 32.</b></summary>
    Carrots = 32,

    /// <summary>⭐ Turnips (7D, `fields-garden.md §5.2`) — a kitchen garden's vegetable, eaten as forage (Joe's call 6, D1241). <b>Appended at 33.</b></summary>
    Turnips = 33,

    /// <summary>⭐ Beans (7D, `fields-garden.md §5.2`) — a kitchen garden's vegetable, eaten as forage (Joe's call 6, D1241). <b>Appended at 34.</b></summary>
    Beans = 34,

    /// <summary>⭐ Nuts (7E, `wild-split.md §5.3`) — a forager's autumn from the deep wood, eaten as forage, held against the forage row. <b>Appended at 35.</b></summary>
    Nuts = 35,

    /// <summary>⭐ Roots (7E, `wild-split.md §5.3`) — a forager's autumn from the wood's edge, eaten as forage, held against the forage row. <b>Appended at 36.</b></summary>
    Roots = 36,

    /// <summary>⭐ Venison (7E, `wild-split.md §5.2`) — the deep wood's game, elk and moose too; meat, held against the meat row. <b>Appended at 37.</b></summary>
    Venison = 37,

    /// <summary>⭐ Boar (7E, `wild-split.md §5.2`) — the wood's edge's game; meat, held against the meat row. <b>Appended at 38.</b></summary>
    Boar = 38,

    /// <summary>⭐ Rabbit (7E, `wild-split.md §5.2`) — trapped by the fields once the hunters know how; meat, held against the meat row. <b>Appended at 39.</b></summary>
    Rabbit = 39,

    /// <summary>⭐ Wildfowl (7E, `wild-split.md §5.2`) — the riverbank's, pheasant and grouse too; the poultry group's first food (D935). <b>Appended at 40.</b></summary>
    Wildfowl = 40,

    /// <summary>⭐ Pork (7F, `farmyard.md §5.1`) — a pig barn's cull and its autumn slaughter; meat, held against the meat row. <b>Appended at 41.</b></summary>
    Pork = 41,

    /// <summary>⭐ Chicken (7F, `farmyard.md §5.1`) — a hen barn's cull; poultry, held against the meat row. <b>Appended at 42.</b></summary>
    Chicken = 42,

    /// <summary>⭐ Eggs (7F, `farmyard.md §5.4`) — laid at a hen barn in spring and summer; poultry, a limit row of its own. <b>Appended at 43.</b></summary>
    Eggs = 43,

    /// <summary>
    /// ⭐ Milk (7G, `specs/kitchen.md §5.2`) — laid at a cattle or goat barn in spring and summer while a creamery stands to take it.
    /// <b>Not food</b>: the creamery's, as flour is the oven's; kept in the granary beside the food. <b>Appended at 44.</b>
    /// </summary>
    Milk = 44,

    /// <summary>⭐ Cheese (7G, `specs/kitchen.md §5.1`) — the creamery's, from milk; food worth 2, the meat group (the herd's). <b>Appended at 45.</b></summary>
    Cheese = 45,

    /// <summary>⭐ Smoked meat (7G, `specs/kitchen.md §5.3`) — a smokehouse's, from a meat; food worth 2, the meat group. <b>Appended at 46.</b></summary>
    SmokedMeat = 46,

    /// <summary>⭐ Smoked fish (7G, `specs/kitchen.md §5.3`) — a smokehouse's, from fish; food worth 2, the fish group. <b>Appended at 47.</b></summary>
    SmokedFish = 47,

    /// <summary>⭐ Planks (7H, `specs/materials.md §5.1`) — a sawpit's, sawn from logs. A material. <b>Appended at 48.</b></summary>
    Planks = 48,

    /// <summary>⭐ Cut stone (7H) — a mason's yard's, dressed from stone. A material. <b>Appended at 49.</b></summary>
    CutStone = 49,

    /// <summary>⭐ Clay (7H) — a clay pit's, dug from the bank. A material, fired in a kiln. <b>Appended at 50.</b></summary>
    Clay = 50,

    /// <summary>⭐ Bricks (7H) — a kiln's, fired from clay. A material. <b>Appended at 51.</b></summary>
    Bricks = 51,

    /// <summary>⭐ Roof tiles (7H) — a kiln's, fired from clay; a roof that wears a third as fast (`roof_lasts_percent`, `materials.md §13.1`). <b>Appended at 52.</b></summary>
    RoofTiles = 52,

    /// <summary>⭐ Slate (7H) — a mason's yard's, split from stone; a roof that never burns (`roof_never_burns`). <b>Appended at 53.</b></summary>
    Slate = 53,
}
