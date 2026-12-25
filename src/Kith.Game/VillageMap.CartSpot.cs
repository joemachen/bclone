using Godot;
using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

/// <remarks>
/// ⭐⭐ A PARKED CART STANDS CLEAR OF ITS YARD (Joe: <i>"yes, fix the handcart/washing line overlap"</i>; <c>building-yards.md §4.2</c>).
/// A household's cart was drawn in one place whatever was there — the heap's corner below its house, a chip lower — so beside an
/// L-shaped house it stood on the washing line and the stacked wood. Now, where that place is clear it stands there as it always did;
/// where it is not, it takes the nearest clear place on the family's own plot, and where the plot is full (most are: beds, a privy, a line)
/// the nearest on open ground beside it. The way in at the door is kept open, and where
/// there is no clear place at all the cart is left off the map (the house's card still says the family has one). A works' cart sleeping at the same door does the same, clear of the household's.
/// ⛔ The yard is asked with its woodpile and larder FULL, so a cart does not hop about as they fill and empty. A place is found once and
/// kept until the house, its plot, its door or its garden's beds change, or the ground under it is taken — nothing is searched a frame. The view's only.
/// </remarks>
public partial class VillageMap
{
    /// <summary>The ground a painted cart covers about the middle of its place, in tiles: its bed, its wheels and its shafts.</summary>
    internal static readonly Rect2 CartGround = new(0.1212f - 0.3012f, -0.1694f, 0.6024f, 0.3388f);

    /// <summary>How far a moved cart keeps from everything, how far apart the places tried are, and how far off the last is, in tiles.</summary>
    private const float CartRoom = 0.06f, CartStep = 0.08f, CartReach = 1.6f;

    /// <summary>Every place tried, as moves from where the cart was, the nearest first (ties by position).</summary>
    private static readonly Vector2[] CartMoves = MovesWithin(CartStep, CartReach);

    private static Vector2[] MovesWithin(float step, float reach)
    {
        int n = Mathf.FloorToInt(reach / step);
        return Enumerable.Range(-n, (2 * n) + 1).SelectMany(y => Enumerable.Range(-n, (2 * n) + 1).Select(x => (X: x, Y: y)))
            .Where(m => (m.X * m.X) + (m.Y * m.Y) <= n * n).OrderBy(m => (m.X * m.X) + (m.Y * m.Y)).ThenBy(m => m.Y).ThenBy(m => m.X)
            .Select(m => new Vector2(m.X * step, m.Y * step)).ToArray();
    }

    /// <summary>What stands in a laid yard, as its outlines: every piece but shade, bare ground, lamplight and pen lines.</summary>
    internal static List<Vector2[]> StandingIn(List<RoofPiece> pieces) =>
        pieces.Where(p => p.Kind is RoofPieceKind.Fill or RoofPieceKind.Textured && p.Points.Length >= 3 && !IsLamplight(p)
            && !p.Part.Contains("shadow", StringComparison.Ordinal) && !p.Part.Contains("ground", StringComparison.Ordinal)).Select(p => p.Points).ToList();

    /// <summary>Whether a cart at <paramref name="at"/> touches nothing standing.</summary>
    internal static bool CartClear(Vector2 at, List<Vector2[]> standing, float room = 0f)
    {
        Rect2 box = new Rect2(at + CartGround.Position, CartGround.Size).Grow(room);
        Vector2[] cart = { box.Position, new(box.End.X, box.Position.Y), box.End, new(box.Position.X, box.End.Y) };
        foreach (Vector2[] thing in standing)
        {
            var lo = new Vector2(thing.Min(p => p.X), thing.Min(p => p.Y));
            var hi = new Vector2(thing.Max(p => p.X), thing.Max(p => p.Y));
            if (box.Position.X < hi.X && box.End.X > lo.X && box.Position.Y < hi.Y && box.End.Y > lo.Y && Geometry2D.IntersectPolygons(cart, thing).Count > 0)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Whose a tile is, to a household's cart: the family's own plot, open ground anybody may leave a cart on, dry ground
    /// it would rather not (under trees, on worked ground, by a workplace's yard), or neither.</summary>
    internal enum CartGroundKind
    {
        Own,
        Open,
        Rather,
        Taken,
    }

    /// <summary>The ground all four corners of a cart's place are on, or taken if they are not on one kind (a fence runs between them).</summary>
    private static CartGroundKind GroundUnder(Vector2? place, float room, Func<GridPos, CartGroundKind> ground)
    {
        if (place is not Vector2 at)
        {
            return CartGroundKind.Taken;
        }

        Rect2 box = new Rect2(at + CartGround.Position, CartGround.Size).Grow(room);
        CartGroundKind On(float x, float y) => ground(new GridPos(Mathf.FloorToInt(x + 0.5f), Mathf.FloorToInt(y + 0.5f)));
        CartGroundKind first = On(box.Position.X, box.Position.Y);
        return On(box.End.X, box.Position.Y) == first && On(box.Position.X, box.End.Y) == first && On(box.End.X, box.End.Y) == first ? first : CartGroundKind.Taken;
    }

    /// <summary>
    /// Pure: where a cart that would stand at <paramref name="was"/> stands — there while that is clear, else the nearest clear place on
    /// the family's own plot, else the nearest on open ground, else on any dry ground nobody has, else nowhere (null). View tiles, a tile's centre at its whole coordinates.
    /// </summary>
    internal static Vector2? ClearCartSpot(Vector2 was, List<Vector2[]> standing, Func<GridPos, CartGroundKind> ground)
    {
        if (GroundUnder(was, 0f, ground) != CartGroundKind.Taken && CartClear(was, standing))
        {
            return was;
        }

        foreach (CartGroundKind kind in new[] { CartGroundKind.Own, CartGroundKind.Open, CartGroundKind.Rather })
        {
            foreach (Vector2 move in CartMoves)
            {
                if (GroundUnder(was + move, CartRoom, ground) == kind && CartClear(was + move, standing, CartRoom))
                {
                    return was + move;
                }
            }
        }

        return null;
    }

    /// <summary>A tile to a household's cart. Open: grass on nobody's plot or work ground, nothing built on it and no workplace beside it.</summary>
    internal CartGroundKind CartGroundOn(int household, GridPos tile, SimWorld? of = null)
    {
        SimWorld world = of ?? _world!;
        int owner = world.Zones.PlotOwner(tile);
        if (owner != 0)
        {
            return owner == household ? CartGroundKind.Own : CartGroundKind.Taken;
        }

        // ⭐ A626: nor on the way on and off a bridge, nor on what one going up is built from.
        if (!world.Map.Contains(tile) || world.Map.TerrainAt(tile) == Terrain.Water
            || world.OnABridgesApproach(tile) || ABridgesStackIsOn(world, tile) || WhatIsDrawnOver(tile) is not null)
        {
            return CartGroundKind.Taken;
        }

        if (world.Map.TerrainAt(tile) != Terrain.Grass || world.Zones.WorkGroundOwner(tile) != 0)
        {
            return CartGroundKind.Rather;
        }

        for (int y = -1; y <= 1; y++)
        {
            for (int x = -1; x <= 1; x++)
            {
                if (WhatIsDrawnOver(new GridPos(tile.X + x, tile.Y + y)) is not (null or Household))
                {
                    return CartGroundKind.Rather;
                }
            }
        }

        return CartGroundKind.Open;
    }

    private static Vector2[] CartBoxAt(Vector2 at)
    {
        Rect2 box = new(at + CartGround.Position, CartGround.Size);
        return new[] { box.Position, new Vector2(box.End.X, box.Position.Y), box.End, new Vector2(box.Position.X, box.End.Y) };
    }

    /// <summary>What a household's cart's place depends on; found again only when one of these changes, or the ground under it.</summary>
    private readonly record struct CartSpotKey(Vector2 At, BuildingKind Kind, ushort Facing, int Plot, int Beds, Door? Door);

    /// <summary>
    /// A household's cart's two places, its own and a works' cart's under it, with where each always was. <see cref="Free"/>: whose ground
    /// is under them, as found. <see cref="Tiny"/>: found zoomed so far out that the heap it stands by is drawn larger than it is.
    /// </summary>
    private sealed record CartSpots(CartSpotKey Key, Vector2 Was, Vector2 WasSecond, Vector2? First, Vector2? Second, (CartGroundKind, CartGroundKind) Free, bool Tiny)
    {
        public (int, int, int, int) SeenAt { get; set; }
    }

    private readonly Dictionary<int, CartSpots> _cartSpots = new();

    private SimWorld? _cartSpotsOf;

    /// <summary>
    /// Where a household's cart is drawn, or with <paramref name="second"/> the works' cart sleeping under it — clear of the yard while the
    /// yards are painted (without them there is nothing to stand on, and it stands where it always did). Null: no clear place, not drawn.
    /// </summary>
    private Rect2? HomeCartRectOf(Household household, GridPos door, bool second)
    {
        if (!PaintsBuildings || _world is not SimWorld world || household.HomePosition is not Point site)
        {
            return Always();
        }

        if (_cartSpotsOf != world)
        {
            _cartSpots.Clear();
            _cartSpotsOf = world;
        }

        Vector2 at = RoofRounded(InViewTiles(site));
        float size = Mathf.Max(3f, _pixelsPerTile * HeapSize);
        bool tiny = _pixelsPerTile * HeapSize < 3f;
        var key = new CartSpotKey(at, household.HomeKind, household.HomeFacing.Raw, _plotVersions.GetValueOrDefault(household.Id), household.Garden?.Beds.Count ?? 0, world.DoorOf(household));

        // The ground is looked at again only when something was built, felled, painted or pulled down anywhere (counters, CLAUDE.md).
        (int, int, int, int) now = (world.SettledStandingGeneration, world.BuildingGeneration, world.TerrainGeneration, world.Zones.Edits);
        bool known = _cartSpots.TryGetValue(household.Id, out CartSpots? held) && held.Key == key && (tiny || !held.Tiny);
        if (known && held!.SeenAt != now)
        {
            (Vector2 was, Vector2 wasSecond) = tiny ? (held.Was, held.WasSecond) : AsAlways(door);
            known = was == held.Was && wasSecond == held.WasSecond && GroundOf(household.Id, held.First, held.Second) == held.Free
                // One left off is looked for again when something was built or pulled down, not at every stroke of a brush.
                && ((held.First is not null && held.Second is not null) || (held.SeenAt.Item1, held.SeenAt.Item2) == (now.Item1, now.Item2));
        }

        if (!known)
        {
            // A house nobody is looking at is not searched.
            if (!new Rect2(Vector2.Zero, Size).Grow(_pixelsPerTile * 3f).HasPoint(ToScreen(site)))
            {
                return Always();
            }

            (Vector2 was, Vector2 wasSecond) = AsAlways(door);
            (Vector2? first, Vector2? below) = FindTheCartSpots(household, key, was, wasSecond);
            _cartSpots[household.Id] = held = new CartSpots(key, was, wasSecond, first, below, GroundOf(household.Id, first, below), tiny);
        }

        held!.SeenAt = now;
        if ((second ? held.Second : held.First) is not Vector2 place)
        {
            return null;
        }

        Vector2 centre = ((place - _centreTile) * _pixelsPerTile) + (Size / 2f);
        return new Rect2(centre - (Vector2.One * size / 2f), new Vector2(size, size));

        Rect2 Always() => second ? OvernightCartChipRectOf(door, belowTheHouseholds: true) : CartChipRectOf(door);
    }

    /// <summary>Where the household's cart and the works' cart under it always stood, in view tiles.</summary>
    private (Vector2 First, Vector2 Second) AsAlways(GridPos door) =>
        (RoofRounded(ToTile(CartChipRectOf(door).GetCenter())), RoofRounded(ToTile(OvernightCartChipRectOf(door, belowTheHouseholds: true).GetCenter())));

    private (CartGroundKind, CartGroundKind) GroundOf(int household, Vector2? first, Vector2? second) =>
        (GroundUnder(first, 0f, t => CartGroundOn(household, t)), GroundUnder(second, 0f, t => CartGroundOn(household, t)));

    /// <summary>The two places found: clear of the full yard, the way in at the door, the neighbours' houses and doors, and the carts already placed.</summary>
    private (Vector2? First, Vector2? Second) FindTheCartSpots(Household household, CartSpotKey key, Vector2 was, Vector2 wasSecond)
    {
        List<Vector2[]> standing = StandingIn(FullYardOf(household, key));
        if (key.Door is Door own)
        {
            standing.Add(TheWayIn(own));
        }

        foreach (Household other in _world!.Households)
        {
            if (other.Id == household.Id || other.HomePosition is not Point site || InViewTiles(site).DistanceSquaredTo(was) > 16f)
            {
                continue;
            }

            // A neighbour's house with what leans on its walls: its step, its butt.
            BuildingRow row = _world.HomeRowOf(other);
            float share = DrawnShareOf(other.HomeKind);
            standing.Add(new RoofFrame(InViewTiles(site), other.HomeFacing.Raw, 1f).Box(Vector2.Zero, (row.ExtentWidth * share / 2f) + 0.2f, (row.ExtentHeight * share / 2f) + 0.2f));
            if (_world.DoorOf(other) is Door theirs)
            {
                standing.Add(TheWayIn(theirs));
            }

            if (_cartSpots.TryGetValue(other.Id, out CartSpots? parked) && parked.First is Vector2 theirCart)
            {
                standing.Add(CartBoxAt(theirCart));
            }
        }

        CartGroundKind Ground(GridPos tile) => CartGroundOn(household.Id, tile);
        Vector2? first = ClearCartSpot(was, standing, Ground);
        if (first is Vector2 stands)
        {
            standing.Add(CartBoxAt(stands));
        }

        return (first, ClearCartSpot(wasSecond, standing, Ground));
    }

    /// <summary>The way in at a door, kept open: a strip out from its wall.</summary>
    private static Vector2[] TheWayIn(Door door)
    {
        Vector2 wall = DoorWallOf(door), outward = (new Vector2(door.Doorstep.X, door.Doorstep.Y) - new Vector2(door.Tile.X, door.Tile.Y)).Normalized();
        Vector2 aside = new Vector2(-outward.Y, outward.X) * 0.2f;
        return new[] { wall - aside, wall + aside, wall + aside + (outward * 0.6f), wall - aside + (outward * 0.6f) };
    }

    /// <summary>A household's house and yard as laid with its woodpile and its larder full.</summary>
    private List<RoofPiece> FullYardOf(Household household, CartSpotKey key) => HomeLaidOut(household, key, YardStateOf(household) with { Stock = 4, Stock2 = 4 });

    private List<RoofPiece> HomeLaidOut(Household household, CartSpotKey key, YardState stocked)
    {
        BuildingRow row = _world!.HomeRowOf(household);
        float share = DrawnShareOf(key.Kind), wide = row.ExtentWidth * share, deep = row.ExtentHeight * share;
        Vector2 doorAt = key.Door is Door d ? RoofRounded(new Vector2(d.Tile.X, d.Tile.Y)) : key.At;
        return RoofDrawing(RoofOf(key.Kind), key.At, wide, deep, key.Facing, Colors.White, 1f, key.Door, doorAt, household.Id, false,
            stocked, HomeYardTiles(household, key.At, key.Facing, wide, deep), household.HomePosition?.ToTile());
    }

    /// <summary>
    /// The probe's <c>parked carts:</c> line (<c>building-yards.md §4.2</c>): the rule on made-up ground, then every kind of home's full
    /// yard on three plots, each cart asked by points of its own (not by the search's own test) whether it stands on anything; then a home
    /// posed in the probe's village, its cart and a works' cart clear of its full yard, and not searched for twice.
    /// </summary>
    internal string TheParkedCartsHold()
    {
        try
        {
            var faults = new List<string>();
            void Want(bool held, string fault)
            {
                if (!held)
                {
                    faults.Add(fault);
                }
            }

            Vector2[] Slab(float x, float y, float hw, float hd) => new[] { new Vector2(x - hw, y - hd), new Vector2(x + hw, y - hd), new Vector2(x + hw, y + hd), new Vector2(x - hw, y + hd) };
            CartGroundKind Halves(GridPos t) => t.X <= 0 ? CartGroundKind.Own : CartGroundKind.Open;

            // The cart's own ground is its painting's.
            RoofPiece cart = RoofDrawing(new RoofLook(RoofForm.Cart, RoofMaterial.Boards), Vector2.Zero, 0.34f, 0.22f, 0, Colors.White, 1f, null, Vector2.Zero, 2, false).Single(p => p.Part == "cart");
            Want(cart.Points.All(p => CartGround.Grow(0.001f).HasPoint(p)) && Mathf.Abs(cart.Points.Max(p => p.X) - CartGround.End.X) < 0.001f && Mathf.Abs(cart.Points.Min(p => p.Y) - CartGround.Position.Y) < 0.001f, "the cart's painting is not the ground it is given");

            // The rule. A clear place is kept; a thing on it moves it to its own plot though open ground is nearer; a full plot sends it out;
            // a fence under it moves it; with nowhere to go it is left off.
            var none = new List<Vector2[]>();
            var place = new Vector2(-0.3f, 0f);
            Want(ClearCartSpot(place, none, Halves) == place, "a cart with nothing under it moved");
            Vector2 Placed(Vector2? spot) => spot ?? new Vector2(99f, 99f);
            Vector2 aside = Placed(ClearCartSpot(place, new List<Vector2[]> { Slab(-0.1f, 0f, 0.25f, 0.4f) }, Halves));
            Want(aside != place && aside.X + CartGround.End.X < 0.5f, $"a cart on a thing went to {aside} (want its own plot, x under 0.5, though open ground is nearer)");
            Vector2 outside = Placed(ClearCartSpot(place, new List<Vector2[]> { Slab(-2f, 0f, 2.5f, 3f) }, Halves));
            Want(outside.X + CartGround.Position.X > 0.5f && outside.DistanceTo(place) < 1.3f, $"a cart whose plot is full went to {outside} (want the open ground beside it)");
            var onTheFence = new Vector2(0.4f, 0f);
            Want(ClearCartSpot(onTheFence, none, Halves) is Vector2 off && off != onTheFence && off.X + CartGround.End.X < 0.5f, "a cart across its fence was left there");
            Want(ClearCartSpot(place, new List<Vector2[]> { Slab(0f, 0f, 9f, 9f) }, Halves) is null, "a cart with nowhere clear to go was given a place");
            Want(ClearCartSpot(place, none, _ => CartGroundKind.Taken) is null, "a cart with no ground to stand on was given a place");

            // Every kind of home in every painted shape, eight ways round, its yard full, on a small, a middling and a garden plot.
            var shapes = new HashSet<string>();
            int asked = 0, stoodOnThings = 0, moved = 0;
            foreach (BuildingKind kind in new[] { BuildingKind.Home, BuildingKind.Cottage, BuildingKind.Manor })
            {
                foreach ((int rows, string? garden) in new (int, string?)[] { (1, null), (2, null), (3, $"{(int)Goods.Cabbage}:RRRR") })
                {
                    for (int seed = 0; seed < 24; seed++)
                    {
                        Vector2[] tiles = Enumerable.Range(0, rows * 3).Select(i => new Vector2((i % 3) - 1f, -1f - (i / 3))).Reverse().ToArray();
                        ushort facing = (ushort)((seed % 8) * 8192);
                        Vector2[] turned = tiles.Select(t => t.Rotated(-facing * Mathf.Tau / 65536f)).ToArray();
                        List<RoofPiece> laid = RoofDrawing(RoofOf(kind), Vector2.Zero, 1.6f, 0.8f, facing, Colors.White, 1f, null, Vector2.Zero, seed, false,
                            new YardState(Stock: 4, Stock2: 4, Garden: garden), turned, new GridPos(seed / 8, rows));
                        shapes.UnionWith(laid.Where(p => p.Sheet is not null).Select(p => p.Sheet!));
                        List<Vector2[]> standing = StandingIn(laid);
                        CartGroundKind Plot(GridPos t) => t.Y == 0 && Math.Abs(t.X) <= 1 ? CartGroundKind.Own : tiles.Contains(new Vector2(t.X, t.Y)) ? CartGroundKind.Own : CartGroundKind.Open;
                        bool On(Vector2 at) => Enumerable.Range(0, 45).Any(i => standing.Any(thing => Geometry2D.IsPointInPolygon(at + CartGround.Position + (CartGround.Size * new Vector2((i % 9) / 8f, (i / 9) / 4f)), thing)));
                        foreach (Vector2 was in new[] { new Vector2(0.9f, 0.6f), new Vector2(0.2f, -1.1f), new Vector2(-0.8f, -0.9f) })
                        {
                            Vector2 now = Placed(ClearCartSpot(was, standing, Plot));
                            asked++;
                            stoodOnThings += On(was) ? 1 : 0;
                            moved += now != was ? 1 : 0;
                            Want(!On(now) && GroundUnder(now, 0f, Plot) != CartGroundKind.Taken && now.DistanceTo(was) <= CartReach + 0.001f, $"{kind} {seed} on {rows} rows: a cart from {was} to {now} stands on something, or across a fence, or too far off");
                        }
                    }
                }
            }

            Want(shapes.Count >= 9, $"only {shapes.Count} painted shapes of house were asked (want three kinds in three shapes): {string.Join(", ", shapes)}");
            Want(stoodOnThings > asked / 3 && moved >= stoodOnThings, $"of {asked} carts {stoodOnThings} stood on things and {moved} moved (want a third or more to have, and all of those moved)");

            // A home posed in the village, on open ground in view, its yard to the south where its cart always stood.
            SimWorld world = _world!;
            Household home = world.Households[0];
            var middle = new GridPos(Mathf.RoundToInt(_centreTile.X), Mathf.RoundToInt(_centreTile.Y));
            GridPos? ground = Enumerable.Range(-10, 21).SelectMany(y => Enumerable.Range(-10, 21).Select(x => new GridPos(middle.X + x, middle.Y + y)))
                .OrderBy(t => Math.Abs(t.X - middle.X) + Math.Abs(t.Y - middle.Y)).Cast<GridPos?>()
                .FirstOrDefault(t => Enumerable.Range(0, 49).All(i => CartGroundOn(home.Id, new GridPos(t!.Value.X + (i % 7) - 3, t.Value.Y + (i / 7) - 3)) == CartGroundKind.Open));
            if (ground is not GridPos site || home.HomePosition is not null)
            {
                Want(false, "the probe's village has no open ground, or a home already, to pose one on");
            }
            else
            {
                bool hadPlot = _plotTilesByOwner.TryGetValue(home.Id, out List<GridPos>? plotWas);
                try
                {
                    home.HomePosition = Point.CentreOf(site);
                    Vector2 CartOn(bool second) => HomeCartRectOf(home, site, second) is Rect2 box ? ToTile(box.GetCenter()) : new Vector2(99f, 99f);
                    _plotTilesByOwner[home.Id] = Enumerable.Range(0, 6).Select(i => new GridPos(site.X - 1 + (i % 3), site.Y + 1 + (i / 3))).ToList();
                    _cartSpots.Remove(home.Id);
                    Vector2 always = AsAlways(site).First, shown = CartOn(false), below = CartOn(true);
                    CartSpots? found = _cartSpots.GetValueOrDefault(home.Id);
                    List<Vector2[]> yard = found is null ? none : StandingIn(FullYardOf(home, found.Key));
                    Want(found is not null && !CartClear(always, yard) && CartClear(shown, yard) && CartClear(below, yard) && Geometry2D.IntersectPolygons(CartBoxAt(shown), CartBoxAt(below)).Count == 0,
                        $"a home's cart always at {always} is at {shown}, a works' cart at {below} (want the first on its yard's things, the others clear of them and of each other)");
                    HomeCartRectOf(home, site, second: false);
                    Want(ReferenceEquals(found, _cartSpots.GetValueOrDefault(home.Id)), "a home's cart was searched for again though nothing changed");
                    YardState empty = YardStateOf(home) with { Stock = 0, Stock2 = 0 };
                    Want(FullYardOf(home, found!.Key).Count(p => p.Part == "woodpile") > HomeLaidOut(home, found.Key, empty).Count(p => p.Part == "woodpile"), "a home's cart is not placed by its yard with the woodpile full");
                    _plotVersions[home.Id] = _plotVersions.GetValueOrDefault(home.Id) + 1;
                    HomeCartRectOf(home, site, second: false);
                    Want(!ReferenceEquals(found, _cartSpots.GetValueOrDefault(home.Id)), "a home's cart was not looked for again when its plot changed");

                    // Nowhere to stand: the cart is left off the map, and the card still says the family has it (`cart card:` holds its words).
                    CartSpots placed = _cartSpots[home.Id];
                    _cartSpots[home.Id] = placed with { First = null, Free = GroundOf(home.Id, null, placed.Second) };
                    Want(HomeCartRectOf(home, site, second: false) is null && HomeCartRectOf(home, site, second: true) is not null, "a cart with no clear place is drawn all the same, or takes the works' cart off with it");
                }
                finally
                {
                    home.HomePosition = null;
                    _cartSpots.Remove(home.Id);
                    if (hadPlot)
                    {
                        _plotTilesByOwner[home.Id] = plotWas!;
                    }
                    else
                    {
                        _plotTilesByOwner.Remove(home.Id);
                    }
                }
            }

            return faults.Count == 0
                ? $"[widths] parked carts: ✅ a clear place kept, a thing or a fence under it moving it to the family's own plot first and open ground when the plot is full, nowhere to go leaving it off the map; {asked} carts at every kind of home in its {shapes.Count} painted shapes, eight ways round, its yard full, {stoodOnThings} of them on something before and none after; a home posed in the village, its cart and a works' cart clear of its yard full and of each other, looked for once and again only when its plot changes"
                : $"[widths] parked carts: ⛔ {string.Join("; ", faults)}";
        }
        catch (Exception e)
        {
            return $"[widths] parked carts: ⛔ threw {e.GetType().Name}: {e.Message}";
        }
    }
}
