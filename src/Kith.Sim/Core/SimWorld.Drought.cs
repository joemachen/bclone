using Kith.Sim.Config;
using Kith.Sim.Logging;
using Kith.Sim.World;

namespace Kith.Sim.Core;

/// <summary>
/// ⭐ DROUGHT — W8 piece 1 (`specs/drought.md`; Joe's ten calls, D1010: <i>"All as recommended"</i>). A dry year is a lesson in
/// where a field goes, never a famine nobody could see: it is foretold (Spring's first day, Winter's with a living graduate), it
/// withers half the ripe tiles out of reach of water at the ripening, and a well standing in the field — or the river beside it —
/// saves the harvest. It touches the fields only. None comes, and nothing of it is shown, until the village's fields have ripened
/// <see cref="SimConfig.DroughtAfterHarvests"/> autumns (W6's lesson, D989–D990).
/// </summary>
/// <remarks>
/// <para>
/// State, saved as optional keys (D1004's shape — no format bump) and hashed behind its own tag only once it exists:
/// <see cref="HarvestsRipened"/> (counted only while drought is on), <see cref="NextDryYear"/>, <see cref="DryYearToldFor"/> and
/// <see cref="WitheredTiles"/>. Which year is dry and which tiles wither are hashes of the seed, never an <c>Rng</c> draw (D18), so
/// a dry year reshuffles nothing else.
/// </para>
/// <para>
/// ⭐ A withered tile is a <c>Field</c> again at once (bare, its crop id kept — what the winter's rot does) and is remembered in
/// <see cref="WitheredTiles"/> until Winter's turn, so the view can draw it brown; every other reader of the field sees bare
/// ground, which is what it is. (Built so rather than as a new <c>Terrain</c> value, which 29 sites read — D1011.)
/// </para>
/// </remarks>
public sealed partial class SimWorld
{
    /// <summary>Autumns in which the village's fields ripened, counted while drought is on — the gate (call 6).</summary>
    public int HarvestsRipened { get; set; }

    /// <summary>The year the next dry year falls in, or 0 before the gate has opened.</summary>
    public int NextDryYear { get; set; }

    /// <summary>The dry year the village was last told of, or 0 — the moment is raised once for each.</summary>
    public int DryYearToldFor { get; set; }

    /// <summary>The tiles a dry autumn withered — drawn brown until Winter's turn clears them.</summary>
    public List<GridPos> WitheredTiles { get; } = new();

    private bool[]? _watered;
    private int _wateredBuiltAt = -1;
    private int _wateredTerrainAt = -1;

    /// <summary>Whether drought is switched on for this village at all (the shipped data's gate is 3; the fixture's 0).</summary>
    public bool DroughtOn => Config.DroughtAfterHarvests > 0;

    /// <summary>Whether anything of drought may be shown — the gate is open (call 6: nothing before).</summary>
    public bool DroughtShown => DroughtOn && NextDryYear > 0;

    /// <summary>A dry year is under way: told, and its year, until Winter's turn.</summary>
    public bool DryYearNow =>
        DroughtShown && NextDryYear == Clock.Year && DryYearToldFor == NextDryYear && Clock.Season != Season.Winter;

    /// <summary>A dry year is told of and still to come — the winter before it, heard from a graduate.</summary>
    public bool DryYearForetold => DroughtShown && DryYearToldFor == NextDryYear && Clock.Year < NextDryYear;

    /// <summary>
    /// Whether a field tile on this ground would ripen whole in a dry year: within <see cref="SimConfig.DroughtWellReachTiles"/>
    /// of a standing well, centre to centre, or <see cref="SimConfig.DroughtRiverReachTiles"/> of the river (call 4). Derived from
    /// an index rebuilt only when the standing or the ground changes (CLAUDE.md: never per tick or frame) — never hashed (D335).
    /// </summary>
    public bool IsWatered(GridPos tile)
    {
        int index = IndexOfTile(tile);
        if (index < 0)
        {
            return false;
        }

        if (_watered is null || _wateredBuiltAt != StandingGeneration || _wateredTerrainAt != TerrainGeneration)
        {
            BuildTheWateredIndex();
        }

        return _watered![index];
    }

    private void BuildTheWateredIndex()
    {
        _watered ??= new bool[Map.Width * Map.Height];
        System.Array.Clear(_watered);
        int well = Config.DroughtWellReachTiles, river = Config.DroughtRiverReachTiles;
        for (int i = 0; i < Wells.Count; i++)
        {
            if (Wells[i].Closed)
            {
                continue;
            }

            GridPos at = Wells[i].Tile;
            for (int dy = -well; dy <= well; dy++)
            {
                for (int dx = -well; dx <= well; dx++)
                {
                    int here = IndexOfTile(new GridPos(at.X + dx, at.Y + dy));
                    if (here >= 0 && (dx * dx) + (dy * dy) <= well * well)
                    {
                        _watered[here] = true;
                    }
                }
            }
        }

        for (int y = Map.MinY; y < Map.MinY + Map.Height; y++)
        {
            for (int x = Map.MinX; x < Map.MinX + Map.Width; x++)
            {
                if (Map.TerrainAt(new GridPos(x, y)) != Terrain.Water)
                {
                    continue;
                }

                for (int dy = -river; dy <= river; dy++)
                {
                    for (int dx = -river; dx <= river; dx++)
                    {
                        int here = IndexOfTile(new GridPos(x + dx, y + dy));
                        if (here >= 0)
                        {
                            _watered[here] = true;
                        }
                    }
                }
            }
        }

        _wateredBuiltAt = StandingGeneration;
        _wateredTerrainAt = TerrainGeneration;
    }

    /// <summary>
    /// The farm card's line while a dry year is foretold or under way (§5.4): <i>"A dry year: 54 of this farm's 86 tiles lie
    /// beyond a well's reach."</i> Null when there is none to say.
    /// </summary>
    public string? DryYearLineFor(Workplace farm)
    {
        ArgumentNullException.ThrowIfNull(farm);
        if (farm.Kind != JobKind.Farmer || farm.IsSite || IsOrchard(farm) || !(DryYearNow || DryYearForetold))
        {
            return null;
        }

        // The farm's own ground, never the valley — the card asks this every refresh (CLAUDE.md: nothing rebuilt per frame).
        int tiles = 0, dry = 0;
        IReadOnlyList<int> ground = Zones.WorkGroundOf(farm.Id);
        for (int i = 0; i < ground.Count; i++)
        {
            if (Map.Tiles[ground[i]] is not (Terrain.Field or Terrain.Sown or Terrain.Ripe))
            {
                continue;
            }

            GridPos at = Zones.PositionOf(ground[i]);
            tiles++;
            dry += IsWatered(at) ? 0 : 1;
        }

        return tiles == 0 ? null
            : dry == 0 ? $"A dry year: every one of this farm's {tiles} tiles is within a well's reach."
            : $"A dry year: {dry} of this farm's {tiles} tiles lie beyond a well's reach{HardierCropsBeyondWater(ground)}.";
    }

    /// <summary>
    /// The Fall turn, after the crops ripen (<c>CropSystem</c>): count the harvest toward the gates (drought's and blight's), then
    /// drought's ripening and blight's.
    /// </summary>
    internal void AtTheRipening(int ripened)
    {
        if (!DroughtOn && !BlightOn)
        {
            return;
        }

        if (ripened > 0)
        {
            HarvestsRipened++;
        }

        DroughtAtTheRipening();
        BlightAtTheRipening();
    }

    /// <summary>Drought's ripening: open its gate, and in a dry year wither the unwatered ripe tiles on their hash, farm by farm.</summary>
    private void DroughtAtTheRipening()
    {
        if (!DroughtOn)
        {
            return;
        }

        if (NextDryYear == 0 && HarvestsRipened >= Config.DroughtAfterHarvests)
        {
            NextDryYear = Clock.Year + 1 + (int)(NameHash.Mix(Seed, 0, NameHash.DrySalt, 0) % (ulong)Config.DroughtFirstWithinYears);
            if (Logs(LogLevel.Debug))
            {
                Log(LogLevel.Debug, "crops", $"The fields have ripened {HarvestsRipened} times; the first dry year is {NextDryYear}.");
            }

            return;
        }

        if (NextDryYear != Clock.Year || DryYearToldFor != NextDryYear)
        {
            return;
        }

        var byFarm = new Dictionary<int, (int Withered, int Ripe, byte Crop)>();
        for (int i = 0; i < Map.Tiles.Count; i++)
        {
            if (Map.Tiles[i] != Terrain.Ripe)
            {
                continue;
            }

            GridPos at = Zones.PositionOf(i);
            int owner = Zones.WorkGroundOwner(at);
            byte crop = Map.CropAt(at);
            (int withered, int ripe, byte _) = byFarm.TryGetValue(owner, out var was) ? was : (0, 0, crop);
            bool withers = !IsWatered(at)
                && (int)(NameHash.Mix(Seed, i, NameHash.WitherSalt, Clock.Year) % 100UL) < WithersPercentOf(crop); // ⭐ the crop's own rate (7D)
            if (withers)
            {
                SetTerrain(at, Terrain.Field);
                WitheredTiles.Add(at);
            }

            byFarm[owner] = (withered + (withers ? 1 : 0), ripe + (withers ? 0 : 1), crop);
        }

        foreach ((int owner, (int withered, int ripe, byte crop)) in byFarm.OrderBy(f => f.Key))
        {
            if (withered == 0)
            {
                continue;
            }

            string farm = Workplaces.FirstOrDefault(w => w.Id == owner)?.Name ?? "a farm";
            string word = Crops[crop]?.Name ?? "crop";
            Narrate(
                $"The dry summer withered {withered} {(withered == 1 ? "tile" : "tiles")} of {word} at {farm}; "
                + (ripe == 0 ? "none ripened." : $"the {ripe} by water ripened whole.")
                + $" {Clock.SeasonAndYear()}.", LogCategory.Season);
        }
    }

    /// <summary>
    /// The Winter turn, after the autumn's lesson and the rot: drought's, then blight's — drought first, so a blight told now is
    /// told against the dry year drought has just set (call 6).
    /// </summary>
    internal void AtTheFrost()
    {
        DroughtAtTheFrost();
        BlightAtTheFrost();
    }

    /// <summary>
    /// Drought's frost: a dry year ends (its withered tiles forgotten, the next set 12–20 years on, D1314), and a village with a living
    /// graduate is told of next year's a season early (call 7).
    /// </summary>
    private void DroughtAtTheFrost()
    {
        if (!DroughtShown)
        {
            return;
        }

        if (NextDryYear == Clock.Year)
        {
            NoteAHardYear(HardYearKind.Dry); // the chronicle's (`chronicle.md §5.3`)
            WitheredTiles.Clear();
            NextDryYear = Clock.Year + Config.DroughtYearsBetweenFloor
                + (int)(NameHash.Mix(Seed, Clock.Year, NameHash.DrySalt, 1) % (ulong)(Config.DroughtYearsBetweenSpread + 1));
        }

        if (NextDryYear == Clock.Year + 1 && DryYearToldFor != NextDryYear && TheGraduateWhoReadsTheYear() is Villager reader)
        {
            DryYearToldFor = NextDryYear;
            RaiseMoment(
                "A dry year coming",
                $"{reader.FullName}, who learned to read the year at school, says the summer coming will be dry — the snows are thin "
                + $"and the springs are low. A field within {CountWord(Config.DroughtWellReachTiles)} tiles of a well will ripen whole; the "
                + "rest will wither in patches." + RyeWithTheWarning() + FireWarningSentence(),
                stops: false,
                LogCategory.Warning,
                new[] { MomentMark.DryYear });
        }
    }

    /// <summary>The Spring turn: told of the dry year now, if no graduate told it in the winter (call 7).</summary>
    internal void AtTheThaw()
    {
        if (!DroughtShown || NextDryYear != Clock.Year || DryYearToldFor == NextDryYear || Population == 0)
        {
            return;
        }

        DryYearToldFor = NextDryYear;
        RaiseMoment(
            "A dry year",
            $"The snows were thin and the springs are low — the old ones say this summer in {Name} will be dry. A field "
            + $"within {CountWord(Config.DroughtWellReachTiles)} "
            + "tiles of a well will ripen whole; the rest will wither in patches." + RyeWithTheWarning() + FireWarningSentence(),
            stops: false,
            LogCategory.Warning,
            new[] { MomentMark.DryYear });
    }

    /// <summary>Whether this autumn's lesson must be skipped — a dry autumn teaches a farm nothing (D1011, §5.2).</summary>
    internal bool ADryAutumn => DroughtShown && NextDryYear == Clock.Year && DryYearToldFor == NextDryYear;

    private Villager? TheGraduateWhoReadsTheYear()
    {
        Villager? eldest = null;
        for (int i = 0; i < Villagers.Count; i++)
        {
            Villager v = Villagers[i];
            if (v.Alive && v.CanWork && Kith.Sim.Systems.BehaviorSystem.ReadsTheYear(Config, v)
                && (eldest is null || v.AgeYears > eldest.AgeYears || (v.AgeYears == eldest.AgeYears && v.Id < eldest.Id)))
            {
                eldest = v;
            }
        }

        return eldest;
    }
}
