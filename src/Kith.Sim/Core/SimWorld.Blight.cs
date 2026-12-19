using Kith.Sim.Config;
using Kith.Sim.Logging;
using Kith.Sim.World;

namespace Kith.Sim.Core;

/// <summary>
/// ⭐ BLIGHT — W8 piece 2, build A (`specs/fire-and-blight.md §5.1`; Joe's twelve calls, D1016: <i>"All as recommended"</i>). A
/// blight is a lesson in not sowing everything to one crop, never a famine: it is foretold at Winter's first day (the Fall turn
/// with a living graduate), a season before the sowing, naming the crop most of the farms are set to grow; at the ripening every
/// ripe tile of that crop blackens and gives nothing — half, where crop rotation is known — and the other crop stands. None comes,
/// and nothing of it is shown, until the village knows barley (`barley.md §9.1`) and its fields have ripened
/// <see cref="SimConfig.BlightAfterHarvests"/> autumns (drought's count, <see cref="HarvestsRipened"/>).
/// </summary>
/// <remarks>
/// <para>
/// Drought's shape a second time (D1011): state saved as optional keys and hashed behind its own tag only once the gate has opened
/// — <see cref="NextBlightYear"/>, <see cref="BlightToldFor"/>, <see cref="BlightCrop"/>, <see cref="BlightedTiles"/>; which year
/// and which tiles rotation holds are hashes of the seed, never an <c>Rng</c> draw (D18). A blackened tile is a bare <c>Field</c>
/// with its crop id kept, listed until Winter's turn for the view to draw.
/// </para>
/// <para>
/// ⛔ <b>Never within <see cref="SimConfig.BadYearsApart"/> years of a dry one, never two running</b> (call 6, widened at D1314): a
/// blight that would is put off before it is told, so a blight once told always comes. Measured on Joe's 44 villages (D1015): the whole of the main crop, once, twice
/// running or on a dry year, starved nobody.
/// </para>
/// </remarks>
public sealed partial class SimWorld
{
    /// <summary>The year the next blight falls in, or 0 before its gate has opened.</summary>
    public int NextBlightYear { get; set; }

    /// <summary>The blight year the village was last told of, or 0 — the moment is raised once for each.</summary>
    public int BlightToldFor { get; set; }

    /// <summary>The crop the blight told of will strike — the one most farms were set to grow when it was told; 0 before any.</summary>
    public int BlightCrop { get; set; }

    /// <summary>The tiles a blighted autumn blackened — drawn until Winter's turn clears them.</summary>
    public List<GridPos> BlightedTiles { get; } = new();

    /// <summary>Whether blight is switched on for this village at all (the shipped data's gate is 3; the fixture's 0).</summary>
    public bool BlightOn => Config.BlightAfterHarvests > 0;

    /// <summary>Whether anything of blight may be shown — its gate is open (call 2: nothing before).</summary>
    public bool BlightShown => BlightOn && NextBlightYear > 0;

    /// <summary>A blight year is under way: told, and its year, until Winter's turn.</summary>
    public bool BlightNow =>
        BlightShown && NextBlightYear == Clock.Year && BlightToldFor == NextBlightYear && Clock.Season != Season.Winter;

    /// <summary>A blight is told of and still to come — from its warning to the turn of its year.</summary>
    public bool BlightForetold => BlightShown && BlightToldFor == NextBlightYear && Clock.Year < NextBlightYear;

    /// <summary>A told blight's autumn, from its ripening to the frost — what the lesson at the turn of winter asks.</summary>
    internal bool ABlightedAutumn => BlightShown && NextBlightYear == Clock.Year && BlightToldFor == NextBlightYear;

    /// <summary>
    /// Whether this farm's autumn lesson must be skipped — a blighted autumn teaches the farm it struck nothing (§5.1.2, drought's
    /// rule). Walks the year's blackened tiles once a farm, once a year.
    /// </summary>
    internal bool ABlightedAutumnAt(Workplace farm)
    {
        if (!ABlightedAutumn)
        {
            return false;
        }

        for (int i = 0; i < BlightedTiles.Count; i++)
        {
            if (Zones.WorkGroundOwner(BlightedTiles[i]) == farm.Id)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// The crop most of the village's farms are set to grow (call 4) — ties to the lower crop id; with no farm standing, the
    /// default (wheat).
    /// </summary>
    internal int TheCropMostFarmsGrow()
    {
        var counts = new int[Crops.Count];
        for (int i = 0; i < Workplaces.Count; i++)
        {
            Workplace farm = Workplaces[i];
            if (farm.Kind == JobKind.Farmer && !farm.IsSite && !IsOrchard(farm) && farm.Grows > 0 && farm.Grows < counts.Length)
            {
                counts[farm.Grows]++;
            }
        }

        int best = Workplace.DefaultGrows, most = 0;
        for (int id = 1; id < counts.Length; id++)
        {
            if (counts[id] > most)
            {
                (best, most) = (id, counts[id]);
            }
        }

        return best;
    }

    /// <summary>The first crop the village can sow that is not the struck one — what the warning names as the answer; null if none.</summary>
    private CropRow? TheOtherCrop(int struck)
    {
        for (int id = 1; id < Crops.Count; id++)
        {
            if (id != struck && Crops[id] is CropRow row && WhyCannotGrow(id) is null)
            {
                return row;
            }
        }

        return null;
    }

    /// <summary>Whether crop rotation is known (call 5) — the farmer's technique, as <see cref="YieldWithTechnique"/> reads it.</summary>
    private bool CropRotationKnown()
    {
        SkillRow? skill = SkillGrownBy(JobKind.Farmer);
        int id = skill is null ? -1 : TechniquesCatalog.FromSkill(skill.Id);
        return id >= 0 && KnowledgeStates[id] != KnowledgeState.Unknown;
    }

    /// <summary>
    /// The farm card's line from the warning until the ripening (§5.1.3). Before the sowing it cannot know how much the farm will
    /// sow, so it does not count: <i>"Blight is coming to the wheat: every tile of wheat this farm sows will blacken at the harvest.
    /// Set this farm to barley before spring and it will stand."</i> Once sown it counts what is in the ground: <i>"Blight is in
    /// the wheat: the 16 tiles of wheat here will blacken at the harvest."</i> A farm of the other crop: that it will stand. Null
    /// when there is none to say.
    /// </summary>
    /// <remarks>
    /// ⚠️ D1017, found on Joe's Millbrook before it went to him: a first draft counted the farm's whole ground (47 tiles) where the
    /// farm sowed 16 — a number the harvest would have made a liar of.
    /// </remarks>
    public string? BlightLineFor(Workplace farm)
    {
        ArgumentNullException.ThrowIfNull(farm);
        if (farm.Kind != JobKind.Farmer || farm.IsSite || IsOrchard(farm) || !(BlightForetold || (BlightNow && Clock.Season != Season.Fall)))
        {
            return null;
        }

        string crop = Crops[BlightCrop]?.Name ?? "crop";
        string half = CropRotationKnown() ? " — about half, with the fields rested in turn" : string.Empty;

        string Stands(int id) => $"Blight is coming to the {crop}; this farm's {Crops[id]?.Name ?? "crop"} will stand.";

        // Before the year turns the farm will sow what its card says.
        if (BlightForetold)
        {
            if (farm.Grows != BlightCrop)
            {
                return Stands(farm.Grows);
            }

            string answer = TheOtherCrop(BlightCrop) is CropRow other ? $" Set this farm to {other.Name} before spring and it will stand." : string.Empty;
            return $"Blight is coming to the {crop}: every tile of {crop} this farm sows will blacken at the harvest{half}.{answer}";
        }

        // Once it has sown, what is in the ground — tile by tile, since a field changed mid-sowing holds both crops (D1017: the
        // farm's first standing tile alone would have called a half-wheat field barley). The farm's own ground, never the valley.
        int struck = 0;
        int? standing = null;
        IReadOnlyList<int> ground = Zones.WorkGroundOf(farm.Id);
        for (int i = 0; i < ground.Count; i++)
        {
            if (Map.Tiles[ground[i]] is not (Terrain.Sown or Terrain.Ripe))
            {
                continue;
            }

            byte here = Map.CropAt(Zones.PositionOf(ground[i]));
            if (here == BlightCrop)
            {
                struck++;
            }
            else
            {
                standing ??= here;
            }
        }

        return struck > 0 ? $"Blight is in the {crop}: the {struck} {(struck == 1 ? "tile" : "tiles")} of {crop} here will blacken at the harvest{half}."
            : standing is int other2 ? Stands(other2)
            : farm.Grows == BlightCrop ? $"Blight is in the {crop}: whatever {crop} this farm sows will blacken at the harvest{half}."
            : Stands(farm.Grows);
    }

    /// <summary>
    /// Blight's ripening (the Fall turn, after drought's): open the gate once barley is known and the harvests counted; in a told
    /// blight year blacken the struck crop; otherwise a village with a living graduate hears of next year's a season early.
    /// </summary>
    private void BlightAtTheRipening()
    {
        if (!BlightOn)
        {
            return;
        }

        if (NextBlightYear == 0)
        {
            if (HarvestsRipened >= Config.BlightAfterHarvests && BarleyLearned)
            {
                NextBlightYear = Clock.Year + Config.BlightFirstFloorYears
                    + (int)(NameHash.Mix(Seed, 0, NameHash.BlightSalt, 0) % (ulong)(Config.BlightFirstSpreadYears + 1));
                if (Logs(LogLevel.Debug))
                {
                    Log(LogLevel.Debug, "crops", $"Barley is known and the fields have ripened {HarvestsRipened} times; the first blight is {NextBlightYear}.");
                }
            }

            return;
        }

        if (ABlightedAutumn)
        {
            BlackenTheStruckCrop();
            NoteAHardYear(HardYearKind.Blight); // the chronicle's (`chronicle.md §5.3`)
        }
        else if (NextBlightYear == Clock.Year + 1 && BlightToldFor != NextBlightYear && !PutOffForADryYear()
            && TheGraduateWhoReadsTheYear() is Villager reader)
        {
            TellTheBlight(reader);
        }
    }

    /// <summary>Every ripe tile of the struck crop blackens — the rested fields' share held where rotation is known — farm by farm.</summary>
    private void BlackenTheStruckCrop()
    {
        bool rotation = CropRotationKnown();
        var struck = new SortedDictionary<int, (int Blackened, int Held)>();
        var stood = new SortedDictionary<int, byte>();
        for (int i = 0; i < Map.Tiles.Count; i++)
        {
            if (Map.Tiles[i] != Terrain.Ripe)
            {
                continue;
            }

            GridPos at = Zones.PositionOf(i);
            int owner = Zones.WorkGroundOwner(at);
            byte crop = Map.CropAt(at);
            if (crop != BlightCrop)
            {
                stood.TryAdd(owner, crop);
                continue;
            }

            (int blackened, int held) = struck.TryGetValue(owner, out var was) ? was : (0, 0);
            if (rotation && (int)(NameHash.Mix(Seed, i, NameHash.BlightSpareSalt, Clock.Year) % 100UL) < Config.BlightRotationSparesPercent)
            {
                struck[owner] = (blackened, held + 1);
                continue;
            }

            SetTerrain(at, Terrain.Field);
            BlightedTiles.Add(at);
            struck[owner] = (blackened + 1, held);
        }

        string word = Crops[BlightCrop]?.Name ?? "crop";
        if (struck.Count == 0)
        {
            Narrate($"The blight came down the valley, but no {word} was ripe in {Name} — nothing blackened. {Clock.SeasonAndYear()}.",
                LogCategory.Season);
        }

        foreach ((int owner, (int blackened, int held)) in struck)
        {
            Narrate(
                $"The blight blackened {blackened} {(blackened == 1 ? "tile" : "tiles")} of {word} at {FarmName(owner)}"
                + (held > 0 ? $"; the rested fields held {held}." : ".")
                + $" {Clock.SeasonAndYear()}.", LogCategory.Season);
        }

        foreach ((int owner, byte crop) in stood)
        {
            Narrate($"The {Crops[crop]?.Name ?? "crop"} at {FarmName(owner)} stood. {Clock.SeasonAndYear()}.", LogCategory.Season);
        }
    }

    private string FarmName(int owner) => Workplaces.FirstOrDefault(w => w.Id == owner)?.Name ?? "a farm";

    /// <summary>
    /// Blight's frost (after drought's): a blight year ends — its blackened tiles forgotten, the next set 16–24 years on (D1314) — and next
    /// year's is told now, at Winter's first day, if no graduate told it at the Fall turn.
    /// </summary>
    private void BlightAtTheFrost()
    {
        if (!BlightShown)
        {
            return;
        }

        if (NextBlightYear == Clock.Year)
        {
            BlightedTiles.Clear();
            NextBlightYear = Clock.Year + Config.BlightYearsBetweenFloor
                + (int)(NameHash.Mix(Seed, Clock.Year, NameHash.BlightSalt, 1) % (ulong)(Config.BlightYearsBetweenSpread + 1));
        }

        if (NextBlightYear == Clock.Year + 1 && BlightToldFor != NextBlightYear && !PutOffForADryYear() && Population > 0)
        {
            TellTheBlight(null);
        }
    }

    /// <summary>
    /// ⛔ Call 6, widened at D1314: a blight about to be told within <see cref="SimConfig.BadYearsApart"/> years of a dry one — the last,
    /// which <see cref="DryYearToldFor"/> still names, or the next — waits until it is that far past it. Before it is told, so a told
    /// blight always comes; and the dry year keeps its place, so nothing already decided about the rain moves.
    /// </summary>
    private bool PutOffForADryYear()
    {
        int was = NextBlightYear;
        KeepClearOf(DryYearToldFor);
        KeepClearOf(NextDryYear); // second: clear of the last may be too near the next
        if (NextBlightYear == was)
        {
            return false;
        }

        if (Logs(LogLevel.Debug))
        {
            Log(LogLevel.Debug, "crops", $"{was} is too near a dry year ({DryYearToldFor}, {NextDryYear}); the blight is put off to {NextBlightYear}.");
        }

        return true;

        void KeepClearOf(int dry)
        {
            if (dry > 0 && Math.Abs(NextBlightYear - dry) < Config.BadYearsApart)
            {
                NextBlightYear = dry + Config.BadYearsApart;
            }
        }
    }

    /// <summary>The warning (§5.1.3): the crop named, the other crop as the answer, and rotation's half where it is known.</summary>
    private void TellTheBlight(Villager? reader)
    {
        BlightToldFor = NextBlightYear;
        BlightCrop = TheCropMostFarmsGrow();
        string crop = Crops[BlightCrop]?.Name ?? "crop";
        string Crop = crop.Length == 0 ? crop : char.ToUpperInvariant(crop[0]) + crop[1..];
        string spring = reader is null ? "this spring" : "next spring";
        string answer = TheOtherCrop(BlightCrop) is CropRow other
            ? $"{Crop} sown {spring} will blacken in the field; {other.Name} will stand."
            : $"{Crop} sown {spring} will blacken in the field.";
        string half = CropRotationKnown() ? " Where the fields are rested in turn, about half will hold." : string.Empty;
        RaiseMoment(
            reader is null ? "Blight coming" : "Blight coming next year",
            reader is null
                ? $"Word has come up the valley: there is rust in the lowland {crop}, and the old ones say it will be in ours by "
                    + $"harvest. {answer}{half}"
                : $"{reader.FullName}, who learned to read the year at school, has heard word from down the valley: there is rust in "
                    + $"the lowland {crop}, and it will be in ours by next year's harvest. {answer}{half}",
            stops: false,
            LogCategory.Warning,
            new[] { MomentMark.Blight },
            key: "Blight coming"); // one warning, whoever reads it (D1223)
    }
}
