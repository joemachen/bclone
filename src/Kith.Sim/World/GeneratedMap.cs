using System.Text.Json.Nodes;
using Kith.Sim.Persistence;

namespace Kith.Sim.World;

/// <summary>What a tile is made of.</summary>
/// <remarks>
/// <para>
/// <b>Water is impassable</b> (D40, D41). <see cref="TravelCostField"/> routes round it,
/// and because every system that asks "how far is that?" shares one cost field (§2.6),
/// labour catchment, market errands, household placement and the economy's distance
/// budget all inherited that for free.
/// </para>
/// <para>
/// It was generated-but-unread for one slice on purpose, because landing worldgen and
/// pathfinding together would have meant two hard changes failing at once with no way to
/// tell which. Bridges (D40) still wait on the tech tree.
/// </para>
/// </remarks>
public enum Terrain
{
    /// <summary>Open ground. Walkable, buildable.</summary>
    Grass = 0,

    /// <summary>The river. Impassable — nothing walks it and nothing is built on it.</summary>
    Water = 1,

    /// <summary>Trees. Where a tree stand can go.</summary>
    Forest = 2,

    /// <summary>
    /// Stone lying on the ground — a seam you can see and clear (D84, D90).
    /// </summary>
    /// <remarks>
    /// <b>A deposit, so it is finite</b>: a laborer clears it and the ground is grass
    /// underneath. That is the opposite of a quarry, which is a building the player sites
    /// and which never runs out — the same good from two sources, and the difference is
    /// found-versus-placed rather than surface-versus-subsurface.
    /// </remarks>
    Rock = 3,

    /// <summary>Iron in the ground, visible and finite — the far half of the pair.</summary>
    /// <remarks>
    /// <b>Placed further out than stone on purpose.</b> Reaching it is a decision rather
    /// than a stage you pass: a valley whose iron is in the far woods plays differently
    /// from one where it is on the doorstep, which is the argument D67 makes for visible
    /// seams over a percentage roll — <em>"you can see the seam, so going after it is a
    /// decision"</em>.
    /// </remarks>
    IronDeposit = 4,

    /// <summary>
    /// Young trees — <b>a wood on its way back, and worth nothing yet</b>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>The counterweight the design was missing</b> (D125, Joe: <em>"trees should grow
    /// over time… sapling for the first six months, mature tree after a year"</em>). Until
    /// now the only thing that put trees back was a forester in planting mode, which is a
    /// decision the <em>player</em> makes — so a village nobody was managing felled its own
    /// gatherer's ring and starved beside a valley still 97% wooded.
    /// </para>
    /// <para>
    /// <b>⭐ It is its own terrain rather than a timer on a grass tile, and that is the whole
    /// reason it works.</b> A sapling is <em>visible</em>: the player can see their wood
    /// coming back, see where it has not, and see that the ring they cleared last spring is
    /// half-grown rather than gone. A hidden countdown would restore the food supply without
    /// ever explaining itself, which is §1.1 failing in the player's favour — still failing.
    /// </para>
    /// <para>
    /// <b>Worth nothing to anybody until it matures.</b> A gatherer's ring counts
    /// <see cref="Forest"/>, so half a ring of saplings is half a ring of food — the same
    /// "less trees, less food" rule, with the clock now running the other way as well.
    /// </para>
    /// <para>
    /// <b>Appended, never renumbered</b> — terrain is hashed by value, so a new kind of
    /// ground goes on the end or every seed ever written down changes meaning.
    /// </para>
    /// </remarks>
    Sapling = 5,

    // ---------------------------------------------------------------
    //  The field, in its three states (D161, `crops-and-orchards.md §4`)
    // ---------------------------------------------------------------
    //
    // ⭐ THE SAPLING IS THE PRECEDENT, AND ITS ARGUMENT CARRIES ACROSS WHOLE. A crop is its
    // own ground rather than a timer on a grass tile for exactly the reason above: it is
    // VISIBLE. The player can see the year happen — bare in winter, sown in spring, standing
    // in autumn — and that visibility is the entire case for crops over the seasonal yield
    // curve they replace (`environment-and-seasons.md §5.1`), whose own description of what
    // the player would see was "a villager simply comes home with more in autumn".
    //
    // ⚠️ APPENDED, NEVER RENUMBERED, for the third time and the same reason.
    //
    // ⚠️ AND DELIBERATELY NOT IN `TerrainRules.Yields` — see the note there. A ripe field is
    // not something the harvest brush may take.

    /// <summary>Ploughed and bare. Winter and early spring, and what a reaped field becomes.</summary>
    Field = 6,

    /// <summary>Sown. Nothing to take yet, and a whole year riding on it.</summary>
    Sown = 7,

    /// <summary>Standing crop, ready to reap. Rots back to <see cref="Field"/> if winter finds it.</summary>
    Ripe = 8,

    // ---------------------------------------------------------------
    //  The orchard's tree, in its two states (7C, `orchards-bees.md §5.2`, D1236)
    // ---------------------------------------------------------------
    //
    // ⭐ ITS OWN GROUND, NOT A FIELD'S, AND THAT IS WHAT KEEPS IT OUT OF THE FIELD YEAR. `CropSystem` ripens every Sown
    // tile in the valley and rots every Ripe one; drought and blight sweep Ripe by value, whoever owns the tile. A tree
    // that wore a field's values would be ripened, withered, blighted and rotted with the wheat. Two values of its own
    // and none of those sweeps ever sees it — the dry year cannot touch an orchard because nothing that reads the dry
    // year reads this. ⚠️ Appended, never renumbered, a fourth time.

    /// <summary>A fruit tree standing — planted, growing or bearing, its crop id the fruit (`GeneratedMap.PlantedYearAt`).</summary>
    Orchard = 9,

    /// <summary>A fruit tree in fruit — autumn, until a farmer picks it or winter drops it. Back to <see cref="Orchard"/> either way.</summary>
    Fruiting = 10,
}

/// <summary>What a kind of ground does to somebody trying to cross it.</summary>
public static class TerrainRules
{
    /// <summary>Whether anything can walk over this kind of ground.</summary>
    /// <remarks>
    /// <para>
    /// <b>Asked of the terrain rather than listed at each call site.</b>
    /// <see cref="Terrain.Water"/> was named in two places in
    /// <see cref="TerrainCostField"/>, and mutable terrain wanted to name it a third — which
    /// is the <c>StoreKind</c> seam in a new costume, and that one ran to five instalments
    /// before the question was replaced instead of the call site (D76).
    /// </para>
    /// <para>
    /// <b>It is the question the cache turns on</b>, too: a terrain change matters to a route
    /// exactly when it changes this answer (`specs/mutable-terrain.md §4.2`).
    /// </para>
    /// </remarks>
    public static bool IsPassable(Terrain terrain) => terrain != Terrain.Water;

    /// <summary>What clearing one tile of this ground yields, or null if nothing.</summary>
    /// <remarks>
    /// <b>One question, answered in one place</b>, so a new harvestable kind is a row here
    /// rather than a fifth site to remember — which is the seam D76 spent five instalments
    /// learning to recognise. It is deliberately the terrain that knows, not the harvester.
    /// </remarks>
    /// <remarks>
    /// <b>⛔ `Terrain.Ripe` IS NOT HERE, AND THAT IS THE DESIGN (D161).</b> A ripe field is
    /// full of food and is still not something this answers yes to, because this question is
    /// *"what may the harvest brush take?"* — and it is read by `HasSomethingToHarvest`,
    /// `GroundIsClearAt`, `NearestHarvest` and D157's footprint-clearing pass. Saying yes here
    /// would mean **a laborer clearing painted ground could reap the farm**, which is the seam
    /// `crops-and-orchards.md §6` names as the one that will silently eat a harvest.
    /// <para>
    /// A crop is reaped by a farmer, through the farm's own path. Two verbs that look alike
    /// and must not share a door — D145's rule, stated before the bug rather than after it.
    /// </para>
    /// </remarks>
    public static Goods? Yields(Terrain terrain) => terrain switch
    {
        Terrain.Forest => Goods.Logs,
        Terrain.Rock => Goods.Stone,
        Terrain.IronDeposit => Goods.Iron,
        _ => null,
    };

    /// <summary>Whether this ground is a stone or iron seam — what a field and a house go round.</summary>
    /// <remarks>
    /// One question for the two rules that ask it: a farm's ground refuses a seam (D491) and a
    /// house is never sited on one (B5, D497). A seam is dug or destroyed first; the grass left
    /// behind is ground like any other.
    /// </remarks>
    public static bool IsSeam(Terrain terrain) => terrain is Terrain.Rock or Terrain.IronDeposit;
}

/// <summary>
/// Which standing thing the harvest brush is set to take (D67, D90).
/// </summary>
/// <remarks>
/// <para>
/// <b>Modes of one tool, not a layer per material</b> (Joe: *"you pick trees or stone or all
/// and drag"*). The mode filters <em>which tiles take the paint</em> and is then forgotten —
/// a marked tile is simply marked, and what a laborer gets from it is whatever is standing
/// there.
/// </para>
/// <para>
/// <b>That is what makes it cheap and what makes it right.</b> Nothing new is stored, nothing
/// new is hashed, and <see cref="Everything"/> falls out for free as the absence of a filter.
/// It still answers what D67 asked for — <em>clear the stone and leave the wood</em> — because
/// the wood in the dragged area never takes the paint in the first place. A layer per material
/// would store the same fact three times and let a tile be marked for a good it does not have.
/// </para>
/// </remarks>
public enum HarvestBrush
{
    /// <summary>Everything standing: trees, stone and iron alike.</summary>
    Everything = 0,

    /// <summary>Trees only.</summary>
    Trees = 1,

    /// <summary>Stone seams only.</summary>
    Stone = 2,

    /// <summary>Iron seams only.</summary>
    Iron = 3,
}

/// <summary>
/// A valley, generated from the run's seed.
/// </summary>
/// <remarks>
/// <para>
/// The world used to be a handful of literal coordinates in <c>sim.config.json</c>.
/// This is what replaced them (D18), and the reason it matters is not variety alone:
/// the sim is already fully seeded, so the world belongs to the <em>same</em> seed as
/// everything else. Quoting one number reproduces an entire run, world included, which
/// is what makes a shared seed and a bug report work.
/// </para>
/// <para>
/// The config keys that held those coordinates became generator <em>parameters</em> —
/// how many sites, how far out, how wide the river runs. That is the honest data-driven
/// form: a modder controls the rules rather than the outcomes.
/// </para>
/// </remarks>
public sealed class GeneratedMap
{
    private readonly Terrain[] _terrain;

    // Which crop is sown where (D161). Not a generator output — the valley arrives with none,
    // and it only ever becomes non-zero where a farmer sows. That is what lets it be hashed
    // sparsely and stay invisible to every village that never farms.
    private readonly byte[] _crop;

    /// <summary>Saplings a forester planted that the sweep has not yet passed over (D220).</summary>
    private readonly bool[] _youngSapling;

    /// <summary>Tiles the destroy brush laid bare, which no wood creeps back onto (D493).</summary>
    private readonly bool[] _laidBare;

    /// <summary>
    /// ⭐ The year each fruit tree was planted (7C, `orchards-bees.md §5.2`) — 0 where none stands. The one fact an orchard
    /// keeps that nothing else in the valley does: <b>a tree's age</b>. Sparse in the hash and in the save, the crop byte's
    /// shape, so a valley with no orchard mixes and writes nothing.
    /// </summary>
    private readonly ushort[] _planted;

    public GeneratedMap(
        int width,
        int height,
        int minX,
        int minY,
        Terrain[] terrain,
        GridPos foundingSite,
        byte[]? heights = null)
    {
        ArgumentNullException.ThrowIfNull(terrain);
        if (heights is not null && heights.Length != terrain.Length)
        {
            throw new ArgumentException($"{heights.Length} heights for {terrain.Length} tiles.", nameof(heights));
        }

        Width = width;
        Height = height;
        MinX = minX;
        MinY = minY;
        _terrain = terrain;
        _crop = new byte[terrain.Length];
        _youngSapling = new bool[terrain.Length];
        _laidBare = new bool[terrain.Length];
        _planted = new ushort[terrain.Length];
        FoundingSite = foundingSite;

        // ⭐ THE HEIGHTS (D735, `heights.md §3`): a pure function of the seed, never written after generation, so the
        // steepness beside them is worked out once, here, and never again (CLAUDE.md: kept where the state changes).
        // None given — a posed map, or a save from before heights — is a flat valley.
        _height = heights ?? new byte[terrain.Length];
        _steepness = SteepnessOf(_height, terrain, width, height);

        // The valley's natural woodland, recorded once. Everything the generator painted as
        // forest is ground a wood may return to; everything else is meadow until somebody
        // plants on it.
        _everWooded = new bool[terrain.Length];
        for (int i = 0; i < terrain.Length; i++)
        {
            _everWooded[i] = terrain[i] == Terrain.Forest;
        }
    }

    public int Width { get; }

    public int Height { get; }

    /// <summary>Left edge of the valley in world coordinates.</summary>
    public int MinX { get; }

    /// <summary>Bottom edge of the valley in world coordinates.</summary>
    public int MinY { get; }

    // ⭐ `ForageSites` AND `TreeStands` ARE DELETED (`forests-and-gathering.md` slice 5).
    // The map no longer says where food is gathered or where timber is felled, because
    // **the map is no longer what decides that** — the player sites a gatherer's hut and a
    // forester's hut, and the woodland the generator paints across the whole valley is what
    // makes one spot better than another. A list of six berry patches was the last thing in
    // this game that handed the player an economy instead of asking them to build one.

    /// <summary>Where the first homes and the village's buildings go.</summary>
    public GridPos FoundingSite { get; }

    /// <summary>What a tile is made of. Out-of-bounds reads as <see cref="Terrain.Grass"/>.</summary>
    public Terrain TerrainAt(GridPos position)
    {
        int index = IndexOf(position);
        return index < 0 ? Terrain.Grass : _terrain[index];
    }

    /// <summary>
    /// Which crop is sown on a tile, or <c>0</c> for none (D161).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Separate from <see cref="Terrain"/> because they answer different questions.</b> The
    /// terrain says what *stage* a field is at — bare, sown, ripe — and this says *what is
    /// growing on it*. Folding the two together would mean a terrain value per crop, which is
    /// the combinatorial version of the same table and would put content in an enum.
    /// </para>
    /// <para>
    /// <b>⭐ ONE CROP TO BEGIN WITH, IN A MODEL SHAPED FOR MANY</b> (Joe): *"one for now, but
    /// structured to plan for many."* The crops themselves live in data, not here — CLAUDE.md's
    /// rule, and the assumption that a modder will want to touch them. **The asymmetry is what
    /// decided this**: retrofitting an id onto a shipped terrain triple would mean touching the
    /// hash, both goldens and every call site at once, where adding a row to a data file later
    /// costs nothing at all.
    /// </para>
    /// <para>
    /// <b>Here rather than in a structure of its own</b>, because it is a fact about the ground
    /// — which is the test <see cref="Determinism.StateHash.MixMap"/>'s own comment applies to
    /// terrain — and because the index arithmetic, the bounds handling and the out-of-range
    /// read already exist. A parallel array elsewhere would be a second way to ask where a tile
    /// is, which is D145's *two ways to do the thing*.
    /// </para>
    /// </remarks>
    public byte CropAt(GridPos position)
    {
        int index = IndexOf(position);
        return index < 0 ? (byte)0 : _crop[index];
    }

    /// <summary>Sow, or clear, the crop on a tile. Returns whether it changed anything.</summary>
    /// <remarks>
    /// <b>Its own door, beside <see cref="SetTerrain"/> and for the same reason</b> (D85): one
    /// answer to *"who changed this tile?"*. It is deliberately **not** folded into
    /// <c>SetTerrain</c> — a field is reaped (terrain changes, crop stays, because next spring
    /// it is sown again) and a field is abandoned (crop clears) and those are different events.
    /// </remarks>
    public bool SetCrop(GridPos position, byte crop)
    {
        int index = IndexOf(position);
        if (index < 0 || _crop[index] == crop)
        {
            return false;
        }

        _crop[index] = crop;
        return true;
    }

    /// <summary>
    /// Whether this sapling was <b>planted</b> and has not yet been passed over by the
    /// regrowth sweep.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐⭐ THE ONE BIT THAT MAKES A PLANTED TREE TAKE AS LONG AS A SEEDED ONE</b> (D220, Joe:
    /// *"it feels like the trees are planted by the forester and ready to fell very quickly"* —
    /// and he was right).
    /// </para>
    /// <para>
    /// <b>The asymmetry it fixes:</b> the regrowth sweep visits every tile once per period, and a
    /// sapling it *created itself* is therefore not seen again for a full period. A sapling a
    /// <em>forester</em> plants appears at an arbitrary tick, so the next visit may be one tick
    /// away or a whole period away. Measured against the ladder: a seeded tile takes <b>1–2
    /// periods</b> to become wood and a planted one took <b>0–1</b> — three times faster on
    /// average, and **near-instant if planted just ahead of the sweep.**
    /// </para>
    /// <para>
    /// So a planted sapling is <em>young</em>: the first sweep to reach it clears this bit and
    /// leaves it standing, and the visit after that — a full period later — turns it to wood.
    /// **Planted and seeded now both take one full period as a sapling**, which is the honest
    /// reading of the forester's value: he decides <em>where</em> trees are, not how fast they grow.
    /// </para>
    /// <para>
    /// ⚠️ <b>Cleared through the same door terrain changes by</b> (D85), so a sapling that is
    /// felled, built on or overwritten cannot leave the bit behind for whatever occupies the tile
    /// next.
    /// </para>
    /// </remarks>
    public bool IsYoungSapling(GridPos position)
    {
        int index = IndexOf(position);
        return index >= 0 && _youngSapling[index];
    }

    /// <summary>Mark or clear a sapling as newly planted. True if it changed anything.</summary>
    public bool SetYoungSapling(GridPos position, bool young)
    {
        int index = IndexOf(position);
        if (index < 0 || _youngSapling[index] == young)
        {
            return false;
        }

        _youngSapling[index] = young;
        return true;
    }

    /// <summary>Which tiles hold a newly planted sapling, for the state hash.</summary>
    public IReadOnlyList<bool> YoungSaplings => _youngSapling;

    /// <summary>The year the fruit tree on this tile was planted (7C), or 0 where none stands.</summary>
    public int PlantedYearAt(GridPos position)
    {
        int index = IndexOf(position);
        return index < 0 ? 0 : _planted[index];
    }

    /// <summary>
    /// Set, or clear (0), the year a fruit tree was planted — its own door beside <see cref="SetCrop"/>, for its reason: a
    /// tree picked keeps its year, a tree grubbed up loses it, and those are different events. True if it changed anything.
    /// </summary>
    public bool SetPlantedYear(GridPos position, int year)
    {
        int index = IndexOf(position);
        ushort value = (ushort)Math.Clamp(year, 0, ushort.MaxValue);
        if (index < 0 || _planted[index] == value)
        {
            return false;
        }

        _planted[index] = value;
        return true;
    }

    /// <summary>Every tile's planting year, for the state hash (0 = no tree).</summary>
    public IReadOnlyList<ushort> PlantedYears => _planted;

    /// <summary>
    /// Whether the destroy brush laid this tile bare — <b>no wood grows back onto it</b> until a
    /// tree stands here again (Joe, B4, D493: *"trees do not grow back"* — and only a forester's
    /// planting brings them; `destroy-brush.md §3.2`).
    /// </summary>
    /// <remarks>
    /// State the player chose and the regrowth sweep reads, so it is hashed (sparse — a village
    /// that never destroys anything mixes nothing). ⚠️ <b>Cleared by the same door that sets
    /// <see cref="HasEverBeenWooded"/></b>: any tile becoming Forest or Sapling stops being bare,
    /// and the only thing that can make a laid-bare tile wood is a forester planting it.
    /// </remarks>
    public bool IsLaidBare(GridPos position)
    {
        int index = IndexOf(position);
        return index >= 0 && _laidBare[index];
    }

    /// <summary>Lay a tile bare (the destroy brush's work). True if it changed anything.</summary>
    public bool LayBare(GridPos position)
    {
        int index = IndexOf(position);
        if (index < 0 || _laidBare[index])
        {
            return false;
        }

        _laidBare[index] = true;
        return true;
    }

    /// <summary>Which tiles are laid bare, for the state hash.</summary>
    public IReadOnlyList<bool> LaidBare => _laidBare;

    /// <summary>
    /// Change what a tile is made of. Returns whether it changed anything.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>The one door terrain changes through</b> (`specs/mutable-terrain.md §4.1`), so
    /// <em>"who changed this tile?"</em> has a single answer. Everything else about the map
    /// stays read-only.
    /// </para>
    /// <para>
    /// <b>The valley stopped being immutable here</b>, which D41 predicted a phase early and
    /// which costs one thing: <see cref="TravelCostField"/> caches a flow field per
    /// destination and had no way to drop one. Callers go through
    /// <c>SimWorld.SetTerrain</c>, which owns that. Changing a tile on the map directly is
    /// legal and does not tell anybody — which is fine for the generator, building the world
    /// before anything has cached an opinion about it, and wrong for anything during a run.
    /// </para>
    /// <para>
    /// <b>Out of bounds is refused rather than thrown</b>, matching
    /// <see cref="TerrainAt"/> — a brush dragged off the edge of the valley is an ordinary
    /// thing for a player to do.
    /// </para>
    /// </remarks>
    public bool SetTerrain(GridPos position, Terrain terrain)
    {
        int index = IndexOf(position);
        if (index < 0 || _terrain[index] == terrain)
        {
            return false;
        }

        _terrain[index] = terrain;

        // Ground that has ever held trees remembers it — see `HasEverBeenWooded` — and stops being
        // laid bare (D493): a forester's sapling is the way back the destroy brush leaves.
        if (terrain is Terrain.Forest or Terrain.Sapling)
        {
            _everWooded[index] = true;
            _laidBare[index] = false;
        }

        return true;
    }

    /// <summary>
    /// Whether trees have ever stood here — <b>the bound on where a wood may come back</b>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐ MEASURED INTO EXISTENCE (D126).</b> Regrowth that spread wherever it touched wood
    /// took the valley from 2,600 forest tiles to <b>9,257 of 9,600 in fifteen years</b> —
    /// one solid wood, no meadow left, and <c>forest_coverage_percent</c> meaningless a few
    /// years in. Requiring two wooded neighbours instead of one slowed it and did not stop
    /// it: 85% of the valley, because clumps merge and every merge makes new concavities.
    /// </para>
    /// <para>
    /// <b>The honest bound is not a rate, it is a place.</b> A wood grows back where a wood
    /// was; it does not march across open meadow for ever. So regrowth reclaims only ground
    /// that has held trees at some point — which heals a clearing completely, however big,
    /// and leaves the grass that was always grass alone.
    /// </para>
    /// <para>
    /// <b>Planting extends it deliberately</b>, because a planted tile passes through
    /// <see cref="Terrain.Sapling"/> and is recorded here. That is Joe's *"foresters can plant
    /// trees in a painted area — this will allow the user to sculpt their forests to their own
    /// desires"*: the player may put a wood where there never was one, and once they have, it
    /// comes back like any other.
    /// </para>
    /// <para>
    /// <b>Not hashed, and it does not need to be.</b> It is a pure function of the terrain
    /// history — the initial map plus every <c>SetTerrain</c> — and all of that is hashed
    /// already. Two runs that agree on the terrain agree on this.
    /// </para>
    /// </remarks>
    public bool HasEverBeenWooded(GridPos position)
    {
        int index = IndexOf(position);
        return index >= 0 && _everWooded[index];
    }

    private readonly bool[] _everWooded;

    /// <summary>Whether a tile is inside the valley at all.</summary>
    public bool Contains(GridPos position) =>
        position.X >= MinX && position.X < MinX + Width
        && position.Y >= MinY && position.Y < MinY + Height;

    private int IndexOf(GridPos position) =>
        Contains(position) ? ((position.Y - MinY) * Width) + (position.X - MinX) : -1;

    /// <summary>Every tile, in a fixed order — for hashing and for drawing.</summary>
    public IReadOnlyList<Terrain> Tiles => _terrain;

    // ---------------------------------------------------------------
    //  Heights (D735, `specs/heights.md`)
    // ---------------------------------------------------------------

    /// <summary>A tile's height: a level from 0 (the river's water) up (`heights.md §3`).</summary>
    private readonly byte[] _height;

    /// <summary>Each tile's steepness — the largest step to a four-neighbour — derived once from the heights.</summary>
    private readonly byte[] _steepness;

    /// <summary>Every tile's height, in <see cref="Tiles"/>' order — for hashing, saving and drawing.</summary>
    public IReadOnlyList<byte> Heights => _height;

    /// <summary>A tile's height level. Out-of-bounds reads as 0.</summary>
    public int HeightAt(GridPos position)
    {
        int index = IndexOf(position);
        return index < 0 ? 0 : _height[index];
    }

    /// <summary>
    /// A tile's steepness: the largest height difference between it and any of its four neighbours inside the valley
    /// (`heights.md §3`). <see cref="Slopes.ClassOf"/> turns it into flat, gentle or steep. Out-of-bounds reads as 0.
    /// </summary>
    public int SteepnessAt(GridPos position)
    {
        int index = IndexOf(position);
        return index < 0 ? 0 : _steepness[index];
    }

    /// <summary>A tile's steepness by its index in <see cref="Tiles"/>' order.</summary>
    public int SteepnessAtIndex(int index) => _steepness[index];

    /// <summary>
    /// The largest step from each tile to a four-neighbour <b>on land</b>; diagonals never count, and water is level (0).
    /// </summary>
    /// <remarks>
    /// ⭐ <b>Land to land (D736).</b> Nobody walks into the river, so the drop from a bank to the water is not a slope
    /// anyone crosses: counted, every riverbank read steep and a riverside path was slow. Water never changes in play, so
    /// this is worked out once with the heights and stays true.
    /// </remarks>
    private static byte[] SteepnessOf(byte[] heights, Terrain[] terrain, int width, int height)
    {
        var steepness = new byte[heights.Length];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int i = (y * width) + x;
                if (terrain[i] == Terrain.Water)
                {
                    continue;
                }

                int here = heights[i];
                int most = 0;
                if (x > 0 && terrain[i - 1] != Terrain.Water) { most = Math.Max(most, Math.Abs(here - heights[i - 1])); }
                if (x < width - 1 && terrain[i + 1] != Terrain.Water) { most = Math.Max(most, Math.Abs(here - heights[i + 1])); }
                if (y > 0 && terrain[i - width] != Terrain.Water) { most = Math.Max(most, Math.Abs(here - heights[i - width])); }
                if (y < height - 1 && terrain[i + width] != Terrain.Water) { most = Math.Max(most, Math.Abs(here - heights[i + width])); }
                steepness[i] = (byte)most;
            }
        }

        return steepness;
    }

    /// <summary>Crops, in the same order as <see cref="Tiles"/>. Zero means nothing sown.</summary>
    public IReadOnlyList<byte> Crops => _crop;

    // ---------------------------------------------------------------
    //  Save and load (`specs/save-load.md §5`)
    // ---------------------------------------------------------------
    //
    // ⭐ The valley as it stands — never re-generated on load. ⚠️ `_everWooded` is saved although the hash
    // never mixes it: it is the terrain's HISTORY (§5.2), and today's terrain cannot say which meadow
    // was a wood before the village felled it.

    internal JsonObject ToSave()
    {
        var terrain = new byte[_terrain.Length];
        for (int i = 0; i < _terrain.Length; i++)
        {
            terrain[i] = (byte)_terrain[i];
        }

        return new JsonObject
        {
            ["width"] = Width,
            ["height"] = Height,
            ["min_x"] = MinX,
            ["min_y"] = MinY,
            ["founding_site"] = SaveWriter.GridPos(FoundingSite),
            ["terrain"] = SaveWriter.Bytes(terrain),
            ["crops"] = SaveWriter.Bytes(_crop),
            ["young_saplings"] = SaveWriter.Bools(_youngSapling),
            ["laid_bare"] = SaveWriter.Bools(_laidBare),
            ["ever_wooded"] = SaveWriter.Bools(_everWooded),
            ["heights"] = SaveWriter.Bytes(_height),

            // ⭐ 7C: written only where a tree stands, so a valley with no orchard saves as it did (§7).
            ["planted_years"] = Array.Exists(_planted, y => y != 0) ? SaveWriter.UShorts(_planted) : null,
        };
    }

    internal static GeneratedMap FromSave(SaveReader save)
    {
        int width = save.Int("width");
        int height = save.Int("height");
        if (width < 1 || height < 1 || width > 4096 || height > 4096)
        {
            throw new SaveFormatException($"{save.Path}: a {width} × {height} valley.");
        }

        byte[] bytes = save.Bytes("terrain", width * height);
        var terrain = new Terrain[bytes.Length];
        for (int i = 0; i < bytes.Length; i++)
        {
            terrain[i] = Enum.IsDefined((Terrain)bytes[i])
                ? (Terrain)bytes[i]
                : throw new SaveDataException($"ground {bytes[i]}", $"{save.Path}.terrain: ground {bytes[i]}, which this build does not have.");
        }

        // ⭐ A save from before heights has none, and loads FLAT (D735, `heights.md §9`, Joe's call): the villages he
        // built on flat ground are not re-priced under him. No format bump — a missing layer is a flat one.
        byte[]? heights = save.Has("heights") ? save.Bytes("heights", width * height) : null;
        var map = new GeneratedMap(width, height, save.Int("min_x"), save.Int("min_y"), terrain, save.GridPos("founding_site"), heights);
        save.BytesInto("crops", map._crop);
        save.BoolsInto("young_saplings", map._youngSapling);
        save.BoolsInto("laid_bare", map._laidBare);
        save.BoolsInto("ever_wooded", map._everWooded);

        // ⭐ 7C: a save from before orchards, or one with none, carries no planting years — no tree stands.
        if (save.HasValue("planted_years"))
        {
            save.UShortsInto("planted_years", map._planted);
        }

        return map;
    }
}
