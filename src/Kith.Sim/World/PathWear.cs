using System.Text.Json.Nodes;
using Kith.Sim.Persistence;

namespace Kith.Sim.World;

/// <summary>
/// ⭐⭐ How trodden each tile is — <b>the desire-path substrate</b> (`DESIGN.md §2.6`,
/// `specs/desire-paths.md`, D358).
/// </summary>
/// <remarks>
/// <para>
/// <b>The thesis of §2.6:</b> the player paves what the village already proved matters. Every
/// step a villager takes treads the tile under them; wear fades a little each season; past a
/// threshold the grass reads as a worn path and the tile is <em>cheaper to cross</em>, so routes
/// converge onto it — the reinforcement loop that makes a footpath. Both halves of that loop
/// read <b>one</b> cost field (`CLAUDE.md`), so labour catchment and movement cannot disagree
/// about how far a thing is.
/// </para>
/// <para>
/// <b>⛔ It is SIM STATE and it is hashed</b> — sparsely, the non-zero tiles in index order, so a
/// valley nobody has walked hashes as it did (the `ZoneMap` sub-tile idiom). It is not a view
/// effect: it changes where people go and how long they take.
/// </para>
/// <para>
/// ⛔ <b>Decay is a seasonal sweep, never a per-tick pass</b> (`CLAUDE.md`'s standing rule). And
/// <b>wear reaches the cost field only when the season turns</b>: <see cref="Generation"/> is
/// bumped by <see cref="Decay"/>, and the world forgets its cached flow fields on that bump
/// (`TravelCost.Forget()`), never on a step — every cost change clears every field, and a village
/// that re-Dijkstra'd itself each tick would be the D179 regression on purpose.
/// </para>
/// </remarks>
public sealed class PathWear
{
    private readonly ushort[] _wear;
    private readonly int _width;
    private readonly int _height;
    private readonly int _minX;
    private readonly int _minY;

    public PathWear(GeneratedMap map)
    {
        ArgumentNullException.ThrowIfNull(map);

        _width = map.Width;
        _height = map.Height;
        _minX = map.MinX;
        _minY = map.MinY;
        _wear = new ushort[_width * _height];
        _priceClass = new byte[_width * _height];
        _paved = new byte[_width * _height];
        _staked = new byte[_width * _height];
        _wheeled = new byte[_width * _height];
    }

    /// <summary>Every tile's wear, in map order — the state, hashed and drawn.</summary>
    public IReadOnlyList<ushort> Tiles => _wear;

    /// <summary>
    /// How many times the wear has been <b>applied</b> — decayed and handed to the cost field. For
    /// caches (the flow fields, the view's trails), never hashed.
    /// </summary>
    public int Generation { get; private set; }

    /// <summary>How many tiles carry any wear at all. Derived, never hashed.</summary>
    public int TroddenTiles { get; private set; }

    /// <summary>How many tiles are a path — worn or packed by class — as of the last sweep. Derived, never hashed.</summary>
    public int PathTiles { get; private set; }

    /// <summary>How trodden one tile is; 0 off the map.</summary>
    public int At(GridPos tile)
    {
        int index = IndexOf(tile);
        return index < 0 ? 0 : _wear[index];
    }

    /// <summary>A footstep: add <paramref name="amount"/> to the tile, stopping at the ceiling rather than wrapping.</summary>
    /// <remarks>
    /// <para>
    /// ⛔⛔ <b>THE GROUND'S MEMORY IS BOUNDED (D414).</b> Wear stops at <see cref="CapAt">the
    /// ceiling</see> — `path_wear_ceiling`, a little past packed. Until D414 it ran on to
    /// <see cref="ushort.MaxValue"/>, and measured, the hub tiles of a twenty-five-year village held
    /// 2,000–6,400 wear: at a decay of 4 a season a path abandoned there would have stayed packed
    /// for a century or more, where the spec promised six seasons of grace. A busy tile is no more a
    /// path at 6,000 than at 100 — the class is the whole answer (D362) — so all the excess ever
    /// bought was a path that could not fade.
    /// </para>
    /// <para>
    /// ⛔ And it still never WRAPS — a wrap would turn the most-walked tile in the village back into
    /// fresh grass, identically on both machines, so the determinism suite would stay green while
    /// the main street vanished (the `Fixed` overflow argument, D317). The ceiling is validated to
    /// fit a <see cref="ushort"/>.
    /// </para>
    /// </remarks>
    public void Tread(GridPos tile, int amount)
    {
        int index = IndexOf(tile);
        if (index < 0 || amount <= 0)
        {
            return;
        }

        if (_wear[index] == 0)
        {
            TroddenTiles++;
        }

        int next = _wear[index] + amount;
        if (next > _ceiling)
        {
            next = Math.Max(_ceiling, (int)_wear[index]);
        }

        _wear[index] = (ushort)next;
    }

    /// <summary>
    /// The most wear a tile can hold — `path_wear_ceiling` (D414). A tile at the ceiling that nobody
    /// walks is back under the packed line after <c>(ceiling − (packed − holdsFor)) ⁄ decay</c>
    /// seasons.
    /// </summary>
    public void CapAt(int ceiling)
    {
        if (ceiling < 1 || ceiling > ushort.MaxValue)
        {
            throw new ArgumentOutOfRangeException(
                nameof(ceiling), $"The wear ceiling must run 1..{ushort.MaxValue} (got {ceiling}).");
        }

        _ceiling = ceiling;
    }

    private int _ceiling = ushort.MaxValue;

    /// <summary>
    /// The season turns: every tile fades by <paramref name="amount"/>, floored at nothing, and the
    /// wear is handed to the cost field — <b>but the routes are told only if some tile's PRICE
    /// changed</b>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// ⛔⛔ <b>THE FIRST DRAFT REBUILT EVERY FLOW FIELD EVERY SEASON AND THE SUITE WENT PAST TEN
    /// MINUTES</b> (D358) — the D329 regression by another door. Routes do not care how worn a
    /// tile is; they care which of three prices it carries. So each tile's price class as of the
    /// last hand-over is kept (<c>_priceClass</c>), and <see cref="RoutesGeneration"/> moves only
    /// when the sweep finds a tile whose class differs. A valley whose paths are settled rebuilds
    /// nothing; one whose lanes are wearing in rebuilds when they cross a threshold and not before.
    /// </para>
    /// <para>
    /// <see cref="Generation"/> still moves every sweep — the view's trails redraw on it.
    /// </para>
    /// </remarks>
    /// <param name="amount">How much every tile fades.</param>
    /// <param name="reprice">Whether to hand the new classes to the routes. ⭐ The season's sweep
    /// passes false three times a year and true once (spring): every re-price refills ~a hundred
    /// flow fields, and pricing four times a year cost the suite half again on top of hysteresis.
    /// ⭐ Since D362 the CLASSES move every sweep — a path appears on the map the season it wears
    /// through and holds for its grace — and only the hand-over to the routes waits for spring,
    /// which is when a footpath firms into a way people rely on.</param>
    /// <returns>How many tiles still carry wear.</returns>
    public int Decay(int amount, bool reprice = true)
    {
        int trodden = 0;
        int paths = 0;
        for (int i = 0; i < _wear.Length; i++)
        {
            int next = _wear[i] - amount;
            _wear[i] = next <= 0 ? (ushort)0 : (ushort)next;
            if (_wear[i] > 0)
            {
                trodden++;
            }

            byte price = PriceClassOf(_wear[i], _priceClass[i], _holdsFor);
            if (price != _priceClass[i])
            {
                _priceClass[i] = price;
                _routesDirty = true;
            }

            if (price > 0)
            {
                paths++;
            }

            // ⭐ W11 (`caravan.md §5.4`): the ruts go at the sweep that finds the tile no longer packed — about three and a half
            // years unwalked — so every visit of the carter's lays a fresh track. The path under them fades as any path.
            if (price < 2 && _wheeled[i] != 0)
            {
                _wheeled[i] = 0;
                WheeledTiles--;
            }
        }

        TroddenTiles = trodden;
        PathTiles = paths;
        Generation++;

        // ⭐ PAVING REACHES THE ROUTES AT THE NEXT SEASON'S TURN, WHATEVER THE SEASON (W9, `paving.md §4.3`): a laid road is a
        // deliberate act, a few a year, so it is not held to spring as wear is — and the same hand-over carries wear's classes.
        if ((reprice || _pavingDirty) && (_routesDirty || _pavingDirty))
        {
            RoutesGeneration++;
            _routesDirty = false;
            _pavingDirty = false;
        }

        return trodden;
    }

    // ---------------------------------------------------------------
    //  Paving (W9, `specs/paving.md`) — the player's half of §2.6
    // ---------------------------------------------------------------
    //
    // ⭐ TWO LAYERS BESIDE THE WEAR, NOT A FOURTH AND FIFTH WEAR CLASS (`paving.md §4.1`, S1). Wear keeps counting under the
    // stone and fades as it always did (S6): the stone stops the PATH going, never the measuring — which is what lets the
    // view age a road nobody walks. So a tile carries two facts, how trodden it is and what was laid on it, and the price
    // reads both (`TravelCostField.WearCostToEnter`: the stone first). Both layers are state: hashed, saved.

    /// <summary>What is laid on each tile: 0 nothing, <see cref="Gravel"/>, <see cref="Cobble"/>. State, hashed and saved.</summary>
    private readonly byte[] _paved;

    /// <summary>
    /// What the player has staked out on each tile and not yet had laid: 0 nothing, else the grade wanted (1 gravel, 2 cobble),
    /// with <see cref="Claimed"/> set once a builders' site has taken the tile. State, hashed and saved.
    /// </summary>
    private readonly byte[] _staked;

    /// <summary>The first grade of stone: gravel, the quarry's chippings.</summary>
    public const byte Gravel = 1;

    /// <summary>The second: cobbles, laid by a village with a master builder.</summary>
    public const byte Cobble = 2;

    /// <summary>The bit on a staked tile that says a builders' site has taken it.</summary>
    private const byte Claimed = 0x80;

    private bool _pavingDirty;

    /// <summary>How many tiles are paved. Derived — kept where a tile is laid or lifted — never hashed.</summary>
    public int PavedTiles { get; private set; }

    /// <summary>How many tiles are staked out and not laid. Derived, never hashed.</summary>
    public int StakedTiles { get; private set; }

    /// <summary>How many staked tiles no site has taken yet — the day's grouping looks only when this is not 0. Derived.</summary>
    public int UnclaimedStakes { get; private set; }

    /// <summary>Moves whenever a stake is put down or taken up — for the view's marks, never hashed.</summary>
    public int StakesGeneration { get; private set; }

    /// <summary>What is laid on a tile — 0 off the map or on bare ground.</summary>
    public byte PavedAt(GridPos tile)
    {
        int index = IndexOf(tile);
        return index < 0 ? (byte)0 : _paved[index];
    }

    /// <summary>What is laid on a tile, by map-order index — the view's read (S1).</summary>
    public byte PavedGradeAt(int index) => _paved[index];

    /// <summary>The grade staked out on a tile and not laid, or 0.</summary>
    public byte StakedAt(GridPos tile)
    {
        int index = IndexOf(tile);
        return index < 0 ? (byte)0 : (byte)(_staked[index] & ~Claimed);
    }

    /// <summary>The grade staked on a tile, by map-order index — the view's read (S2).</summary>
    public byte StakedGradeAt(int index) => (byte)(_staked[index] & ~Claimed);

    /// <summary>Whether a builders' site has taken this staked tile.</summary>
    public bool StakeIsClaimed(GridPos tile)
    {
        int index = IndexOf(tile);
        return index >= 0 && (_staked[index] & Claimed) != 0;
    }

    /// <summary>
    /// Lay <paramref name="grade"/> on a tile: the stake on it is taken up, the routes are owed a hand-over at the next season's
    /// turn (or when the stretch's site is finished — <see cref="HandPavingToTheRoutes"/>), and the view's trails redraw.
    /// </summary>
    public void Pave(GridPos tile, byte grade)
    {
        int index = IndexOf(tile);
        if (index < 0 || grade is not (Gravel or Cobble))
        {
            throw new ArgumentOutOfRangeException(nameof(tile), $"Cannot pave {tile} with grade {grade}.");
        }

        Unstake(index);
        if (_paved[index] == grade)
        {
            return;
        }

        if (_paved[index] == 0)
        {
            PavedTiles++;
        }

        _paved[index] = grade;
        _pavingDirty = true;
        Generation++;
    }

    /// <summary>Take the stone up off a tile; it is a worn track again, its own wear deciding which (S7, S8).</summary>
    public void Unpave(GridPos tile)
    {
        int index = IndexOf(tile);
        if (index < 0 || _paved[index] == 0)
        {
            return;
        }

        _paved[index] = 0;
        PavedTiles--;
        _pavingDirty = true;
        Generation++;
    }

    /// <summary>Stake <paramref name="grade"/> out on a tile, unclaimed — the player's brush (`paving.md §4.4`).</summary>
    public void Stake(GridPos tile, byte grade)
    {
        int index = IndexOf(tile);
        if (index < 0 || grade is not (Gravel or Cobble))
        {
            throw new ArgumentOutOfRangeException(nameof(tile), $"Cannot stake {tile} with grade {grade}.");
        }

        if (_staked[index] == grade)
        {
            return;
        }

        Unstake(index);
        _staked[index] = grade;
        StakedTiles++;
        UnclaimedStakes++;
        StakesGeneration++;
    }

    /// <summary>Take a stake up, claimed or not.</summary>
    public void Unstake(GridPos tile)
    {
        int index = IndexOf(tile);
        if (index >= 0)
        {
            Unstake(index);
        }
    }

    private void Unstake(int index)
    {
        if (_staked[index] == 0)
        {
            return;
        }

        if ((_staked[index] & Claimed) == 0)
        {
            UnclaimedStakes--;
        }

        _staked[index] = 0;
        StakedTiles--;
        StakesGeneration++;
    }

    /// <summary>A builders' site takes a staked tile.</summary>
    public void ClaimStake(GridPos tile)
    {
        int index = IndexOf(tile);
        if (index < 0 || _staked[index] == 0 || (_staked[index] & Claimed) != 0)
        {
            throw new InvalidOperationException($"{tile} is not an unclaimed stake.");
        }

        _staked[index] |= Claimed;
        UnclaimedStakes--;
        StakesGeneration++;
    }

    /// <summary>
    /// ⭐ Hand the laid stone to the routes now, rather than at the season's turn — when a stretch's site is finished, so a
    /// road opens the day it is done. Nothing if nothing was laid or lifted since the last hand-over.
    /// </summary>
    public void HandPavingToTheRoutes()
    {
        if (!_pavingDirty)
        {
            return;
        }

        RoutesGeneration++;
        _routesDirty = false;
        _pavingDirty = false;
    }

    /// <summary>The first unclaimed stake at or after <paramref name="from"/> in map order, or −1 — the day's grouping walks this.</summary>
    internal int NextUnclaimedStake(int from)
    {
        if (UnclaimedStakes == 0)
        {
            return -1;
        }

        for (int i = Math.Max(0, from); i < _staked.Length; i++)
        {
            if (_staked[i] != 0 && (_staked[i] & Claimed) == 0)
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>A stake as it is stored — the grade and the claim bit — for the hash.</summary>
    internal byte StakeRawAt(int index) => _staked[index];

    /// <summary>Whether a map-order index is an unclaimed stake of <paramref name="grade"/>.</summary>
    internal bool IsUnclaimedStakeOf(int index, byte grade) => _staked[index] == grade;

    /// <summary>A map-order index, or −1 off the map.</summary>
    internal int IndexOfTile(GridPos tile) => IndexOf(tile);

    /// <summary>A tile's class as of the last sweep — 0 grass, 1 worn, 2 packed — by map-order index. The ONE answer the routes price and the view draws (D362).</summary>
    public byte PriceClassAt(int index) => _priceClass[index];

    /// <summary>A tile's class as of the last sweep; 0 off the map.</summary>
    public byte ClassAt(GridPos tile)
    {
        int index = IndexOf(tile);
        return index < 0 ? (byte)0 : _priceClass[index];
    }

    /// <summary>
    /// How many times the PRICE of some tile changed at a hand-over — what the cost field's cache
    /// keys on. Never hashed.
    /// </summary>
    public int RoutesGeneration { get; private set; }

    private readonly byte[] _priceClass;
    private int _wornAt = int.MaxValue;
    private int _packedAt = int.MaxValue;
    private int _holdsFor;
    private bool _routesDirty;

    /// <summary>
    /// Tell the wear where the price steps are and how far under its line a path may fall before it
    /// stops being one (<paramref name="holdsFor"/>, D362), so the sweep can see a class change.
    /// </summary>
    public void PriceAt(int wornAt, int packedAt, int holdsFor = 0)
    {
        _wornAt = wornAt;
        _packedAt = packedAt;
        _holdsFor = holdsFor;
    }

    /// <summary>
    /// A tile's price class, with HYSTERESIS: a tile that has become a path stays one until its
    /// wear falls <paramref name="band"/> below the threshold — `path_holds_for` (D362) — so a lane
    /// hovering at the line does not flap, and an abandoned lane goes back to grass together, after
    /// its grace, rather than tile by tile.
    /// </summary>
    /// <remarks>
    /// ⛔ Measured before it existed (D358): the shipped valley re-priced its routes in 26 of the
    /// first decade's 40 seasons — every re-price is ~a hundred flow fields refilled — because
    /// well-used tiles sat within one season's decay of a threshold and flapped across it. The band
    /// was the decay itself then; Joe's play (D362) made it a dial: *"once it exists, it should
    /// exist for longer before growing back."*
    /// </remarks>
    private byte PriceClassOf(int wear, byte previous, int band)
    {
        if (wear >= _packedAt || (previous == 2 && wear >= _packedAt - band))
        {
            return 2;
        }

        if (wear >= _wornAt || (previous >= 1 && wear >= _wornAt - band))
        {
            return 1;
        }

        return 0;
    }

    /// <summary>How many tiles are at or past <paramref name="threshold"/> — for the log and the panel.</summary>
    public int TilesAtLeast(int threshold)
    {
        int count = 0;
        for (int i = 0; i < _wear.Length; i++)
        {
            if (_wear[i] >= threshold)
            {
                count++;
            }
        }

        return count;
    }

    private int IndexOf(GridPos tile)
    {
        int x = tile.X - _minX;
        int y = tile.Y - _minY;
        return x < 0 || x >= _width || y < 0 || y >= _height ? -1 : (y * _width) + x;
    }

    /// <summary>Where a map-order index is — the inverse of the indexing, for the hash and the view.</summary>
    public GridPos PositionOf(int index) => new((index % _width) + _minX, (index / _width) + _minY);

    // ---------------------------------------------------------------
    //  The carter's ruts (W11, `specs/caravan.md §5.4`, D1106) — the art lane's seam S4
    // ---------------------------------------------------------------

    /// <summary>Which tiles his cart has marked as made by wheels: 1, else 0. State: hashed (sparse) and saved (only when used).</summary>
    private readonly byte[] _wheeled;

    /// <summary>How many tiles carry the ruts. Derived — kept where a tile is marked or the mark lifted — never hashed.</summary>
    public int WheeledTiles { get; private set; }

    /// <summary>Whether the carter's wheels marked this tile — 0 off the map.</summary>
    public bool WheeledAt(GridPos tile)
    {
        int index = IndexOf(tile);
        return index >= 0 && _wheeled[index] != 0;
    }

    /// <summary>Whether the carter's wheels marked this tile, by map-order index — the view's read (S4).</summary>
    public bool WheeledAt(int index) => _wheeled[index] != 0;

    /// <summary>
    /// ⭐ His cart reaches a tile (§5.4): the ruts are marked. Only his cart marks a tile — the village's handcarts wear ordinary
    /// paths. The mark is lifted by <see cref="Decay"/> once the tile is no longer packed.
    /// ⛔ <b>It moves no <see cref="Generation"/></b> (D1109): that counter is the view's word that the wear was re-applied, and the
    /// trails re-collect the whole network on it — a mark a tile re-collected it a tile a tick and restarted the paths' 60-tick fade
    /// each time, so Joe's replay showed no track at all. The view reads <see cref="WheeledTiles"/> instead.
    /// </summary>
    public void Wheel(GridPos tile)
    {
        int index = IndexOf(tile);
        if (index < 0 || _wheeled[index] != 0)
        {
            return;
        }

        _wheeled[index] = 1;
        WheeledTiles++;
    }

    // ---------------------------------------------------------------
    //  Save and load (`specs/save-load.md §5.2`)
    // ---------------------------------------------------------------
    //
    // ⚠️ The price classes are saved beside the wear: the hysteresis remembers the class each tile had at
    // the last hand-over, and today's wear alone cannot say it. The thresholds and the ceiling are the
    // config's and are set again by `SimWorld` exactly as at a founding. `Generation` starts fresh — it
    // only answers "has this changed since I looked?" and nothing has looked yet.

    internal JsonObject ToSave()
    {
        JsonObject paths = Wear();
        WritePavingInto(paths);

        // ⭐ The ruts' key, written only while any tile carries them (W11) — a valley he never crossed saves as it did.
        if (WheeledTiles > 0)
        {
            paths["wheeled"] = SaveWriter.Bytes(_wheeled);
        }

        return paths;
    }

    private JsonObject Wear() => new()
    {
        ["wear"] = SaveWriter.UShorts(_wear),
        ["price_class"] = SaveWriter.Bytes(_priceClass),
        ["trodden_tiles"] = TroddenTiles,
        ["path_tiles"] = PathTiles,
        ["routes_generation"] = RoutesGeneration,
        ["routes_dirty"] = _routesDirty,
    };

    /// <summary>
    /// ⭐ Paving's keys, written only once anything has been staked or laid (W9) — so a village that never paved saves as it
    /// did, and an old save loads with no stone and no stakes.
    /// </summary>
    internal void WritePavingInto(JsonObject paths)
    {
        if (PavedTiles == 0 && StakedTiles == 0 && !_pavingDirty)
        {
            return;
        }

        paths["paved"] = SaveWriter.Bytes(_paved);
        paths["staked"] = SaveWriter.Bytes(_staked);
        paths["paving_dirty"] = _pavingDirty;
    }

    internal void ReadSave(SaveReader save)
    {
        save.UShortsInto("wear", _wear);
        save.BytesInto("price_class", _priceClass);
        TroddenTiles = save.Int("trodden_tiles");
        PathTiles = save.Int("path_tiles");
        RoutesGeneration = save.Int("routes_generation");
        _routesDirty = save.Bool("routes_dirty");
        if (save.HasValue("wheeled"))
        {
            save.BytesInto("wheeled", _wheeled);
            WheeledTiles = 0;
            for (int i = 0; i < _wheeled.Length; i++)
            {
                WheeledTiles += _wheeled[i] != 0 ? 1 : 0;
            }
        }

        if (!save.HasValue("paved"))
        {
            return;
        }

        save.BytesInto("paved", _paved);
        save.BytesInto("staked", _staked);
        _pavingDirty = save.Bool("paving_dirty");
        PavedTiles = 0;
        StakedTiles = 0;
        UnclaimedStakes = 0;
        for (int i = 0; i < _paved.Length; i++)
        {
            PavedTiles += _paved[i] != 0 ? 1 : 0;
            StakedTiles += _staked[i] != 0 ? 1 : 0;
            UnclaimedStakes += _staked[i] != 0 && (_staked[i] & Claimed) == 0 ? 1 : 0;
        }
    }
}
