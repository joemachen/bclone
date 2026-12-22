using Kith.Sim.World;

namespace Kith.Sim.Core;

public sealed partial class SimWorld
{
    // ---------------------------------------------------------------
    //  Work ground, and the first limit in this game that is not distance (D86)
    // ---------------------------------------------------------------

    /// <summary>
    /// How much ground a workplace can keep, given the hands currently assigned to it.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Read off the workers actually assigned, not off the building's capacity</b> —
    /// Joe's wording, and the livelier of the two. A hut whose forester dies becomes
    /// overstretched that moment and can say so, where a capacity-based allowance would go
    /// on claiming the land was fine while nobody worked it.
    /// </para>
    /// <para>
    /// <b>The "to a limit" in D86 needs no number of its own</b>, and that is the whole
    /// reason to state the rule this way: a workplace cannot be staffed past its capacity,
    /// so the largest ground anyone can hold is capacity × per-worker, derived rather than
    /// typed (D16). A second cap would be a number to argue about that says nothing new.
    /// </para>
    /// </remarks>
    public int WorkGroundAllowanceFor(Workplace workplace)
    {
        ArgumentNullException.ThrowIfNull(workplace);
        return workplace.WorkerIds.Count * TilesOneWorkerKeeps(workplace);
    }

    /// <summary>
    /// The ground one worker keeps at this workplace — <see cref="TilesOneWorkerKeeps(JobKind)"/>, except a barn's, which is
    /// its own kind's (W10): the pasture of the herd one herdsman's hay feeds — eight cattle at five tiles, sixteen sheep at two.
    /// </summary>
    public int TilesOneWorkerKeeps(Workplace workplace)
    {
        ArgumentNullException.ThrowIfNull(workplace);
        if (workplace.Kind != JobKind.Herdsman)
        {
            return TilesOneWorkerKeeps(workplace.Kind);
        }

        return AnimalOf(workplace) is AnimalRow animal
            ? VillageEconomy.HeadOneHerdsmanKeeps(Config, animal) * animal.PastureTilesPerHead
            : 0;
    }

    /// <summary>
    /// How much ground one pair of hands can look after, given what they are doing to it.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⚠️ IT USED TO BE ONE NUMBER FOR EVERYTHING, AND THE FARM IS WHERE THAT STOPPED BEING
    /// HONEST.</b> D86 priced work ground in workers — <c>work_ground_tiles_per_worker</c>,
    /// *"how much land one person can look after"* — and D112 reused it for the gatherer's
    /// ring on the stated grounds that <em>one rule serving two buildings beats two numbers
    /// that can drift apart</em>. That argument still holds and this does not break it, because
    /// the second figure is <b>derived rather than typed</b> and therefore cannot drift.
    /// </para>
    /// <para>
    /// <b>The difference is mechanical.</b> A forester visits each of their tiles once, at any
    /// time of year. A farmer must visit each tile <em>twice</em> — sowing it in spring and
    /// reaping it in autumn — and both visits are confined to one season. So the ground one
    /// farmer keeps is what <see cref="VillageEconomy.FieldTilesOneFarmerKeeps"/> says, and
    /// pretending otherwise would have the overstretched warning call a farm comfortable while
    /// most of its field lay fallow every year — a control saying the opposite of what is
    /// happening, which is D148's bug and D139's.
    /// </para>
    /// </remarks>
    public int TilesOneWorkerKeeps(JobKind kind) => kind switch
    {
        JobKind.Farmer => VillageEconomy.FieldTilesOneFarmerKeeps(Config),

        // ⭐ A herd GRAZES its pasture; the herdsman cuts the winter's hay off part of it (D593). So the ground one
        // herdsman keeps is the pasture of the herd his hay feeds (D597; D596 priced it as a farm's thirteen, which is
        // what he cuts, and told Joe 89 of 102 tiles would go untended) — and since W10 that is the barn's own kind's.
        // ⛔ Asked of the trade it has no answer: pass the barn.
        JobKind.Herdsman => throw new ArgumentException(
            "A barn's ground is its kind's (W10): ask TilesOneWorkerKeeps(Workplace) with the barn.", nameof(kind)),

        // A face never empties, so a quarrier needs a few to stand at, not a wood to tend (D434).
        JobKind.Quarrier => Config.QuarryTilesPerWorker,

        // An iron seam is about seven tiles; two miners hold most of one (D449).
        JobKind.Miner => Config.MineTilesPerWorker,
        _ => Config.WorkGroundTilesPerWorker,
    };

    /// <summary>
    /// Whether this kind of work is done on ground the player paints for it.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⛔ THE VIEW ASKED THIS BY NAMING A KIND, AND THE FARM SHIPPED WITH NO BRUSH BECAUSE OF
    /// IT.</b> `Main.cs` read <c>staffable is { Kind: JobKind.Forester }</c> under a comment
    /// promising the opposite — *"shown by whether the building CAN own ground rather than by
    /// what kind it is, so the next one needs no line here"*. The next one was the farmhouse,
    /// and it needed a line: Joe placed a farm, read <em>"give it some with the work-ground
    /// brush"</em> on its own panel, and **there was no brush**. A feature the player cannot
    /// reach does not exist (D103), and a comment describing code that does something else is
    /// D159's finding in miniature.
    /// </para>
    /// <para>
    /// <b>So the question lives here, once, where both the sim and the view can ask it</b> —
    /// and the promise the comment made is now true: the third building that owns ground adds
    /// a value to this line and nothing else anywhere.
    /// </para>
    /// </remarks>
    public static bool KeepsWorkGround(JobKind kind) =>
        kind is JobKind.Forester or JobKind.Farmer or JobKind.Quarrier or JobKind.Miner or JobKind.Herdsman;

    /// <summary>Whether a workplace has been given more ground than it has hands for.</summary>
    /// <remarks>
    /// <b>A state, not just a moment.</b> The warning fires when land is painted, but the
    /// condition outlives the painting — somebody dies, the staffing is turned down, and the
    /// ground is suddenly too much. The panel needs to be able to ask.
    /// </remarks>
    public bool IsOverstretched(Workplace workplace) =>
        Zones.WorkGroundTiles(workplace.Id) > WorkGroundAllowanceFor(workplace);

    /// <summary>
    /// Why this workplace's ground is more than its hands can keep, in a sentence — or
    /// <c>null</c> when it is not.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐ ONE DOOR FOR THE SENTENCE (D147's shape, and D145's rule).</b> The brush says it
    /// once per stroke (D42) and the panel says it for as long as the state lasts, and those
    /// are two places, so the sentence is written here rather than in either of them. A
    /// warning composed twice is a warning that can disagree with itself — which is D148's
    /// bug, one panel over.
    /// </para>
    /// <para>
    /// <b>⭐ AND A FARM SAYS IT DIFFERENTLY, WHICH IS THE POINT</b> (Joe, 2026-08-22:
    /// *"at this size you dont have enough farmers to utilize the land — add more farmers or
    /// make your field smaller"*). The old sentence was written for a forester and a farm
    /// inherited it word for word: *"…and 1 pair of hands to keep them — enough for 24. The
    /// rest will go untended."* **Untended is the wrong word for a field**, and not merely a
    /// stylistic one: since D167 a farm sows only what its hands can bring in
    /// (<see cref="HarvestOneFarmCanBringIn"/>, the same headcount this allowance is read
    /// from), so the surplus is not tended badly — <b>it is never sown at all</b>. Saying
    /// *fallow* is the true word and it is also the one that makes the remedy obvious.
    /// </para>
    /// <para>
    /// <b>⛔ IT NAMES THE TWO REMEDIES AND REFUSES NOTHING</b> (D86, D43, and Joe saying so
    /// outright: *"which the user can choose to ignore and 'waste' land if they want"*).
    /// Painting big and hiring afterwards is an ordinary way to play; wasting land on purpose
    /// is a decision the player is allowed to make. This is a sentence, never a gate.
    /// </para>
    /// </remarks>
    public string? OverstretchedNote(Workplace workplace)
    {
        ArgumentNullException.ThrowIfNull(workplace);

        // ⭐ An orchard is planted once (7C): its hands are not a ceiling on its ground — more ground is planted a spring later.
        if (!IsOverstretched(workplace) || IsOrchard(workplace))
        {
            return null;
        }

        string name = Capitalised(workplace.Name);
        int tiles = Zones.WorkGroundTiles(workplace.Id);
        int allowance = WorkGroundAllowanceFor(workplace);
        int hands = workplace.WorkerIds.Count;

        if (workplace.Kind == JobKind.Farmer)
        {
            return hands == 0
                ? $"{name} is {tiles} tiles of field with nobody farming it, so none of it "
                  + "will be sown. Put a farmer on, or paint a smaller field."
                : $"{name} is {tiles} tiles of field and {Hands(hands)} can sow "
                  + $"{allowance} of them. The other {tiles - allowance} will lie fallow — "
                  + "put another farmer on, or paint a smaller field.";
        }

        // A barn's pasture is said in head, and in the herdsman's trade (D597 — it said "put another forester on").
        if (workplace.Kind == JobKind.Herdsman)
        {
            int perHead = AnimalOf(workplace)?.PastureTilesPerHead ?? 1;
            return hands == 0
                ? $"{name}'s pasture has room for {tiles / perHead} head and no herder, so no hay will be cut for them. "
                  + "Put a herder on, or paint less."
                : $"{name}'s pasture has room for {tiles / perHead} head, and {Hands(hands)} can cut the hay for "
                  + $"{allowance / perHead}. A herd grown past that runs short in winter — put another herder on, "
                  + "or paint less.";
        }

        // ⛔ NEVER FOR A FACE SINCE D613 (Joe's call): a quarry or a mine claims the whole seam it stands by, nobody paints
        // it, and a face never runs out — the tiles past the hands are where a worker stands, not work undone. Staffing is
        // the idle note's to say (`WhyTheFaceIsIdle`).
        if (FaceOf(workplace) is not null)
        {
            return null;
        }

        return hands == 0
            ? $"{name} has {tiles} tiles and nobody working it, so none of it will be kept. "
              + $"Put a forester on, or paint less — one pair of hands keeps "
              + $"{TilesOneWorkerKeeps(workplace)}."
            : $"{name} has {tiles} tiles and {Hands(hands)} to keep them — enough for "
              + $"{allowance}. The other {tiles - allowance} will go untended — put another "
              + "forester on, or paint less.";
    }

    /// <summary>"1 pair of hands" / "2 pairs of hands", so the sentences read as English.</summary>
    private static string Hands(int hands) =>
        hands == 1 ? "1 pair of hands" : $"{hands} pairs of hands";

    /// <summary>
    /// Give one tile of ground to a workplace, and say so if it is now more than its
    /// hands can keep.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>A warning, never a refusal</b> (D86, and D43's rule for a site that is merely
    /// far). Painting big and hiring afterwards is an ordinary way to play, and a brush that
    /// stopped at the current headcount would make the player fight the staffing control
    /// with every stroke.
    /// </para>
    /// <para>
    /// <b>Ground already held by another building is left alone and reported</b>, so a
    /// careless drag across the valley cannot quietly unstaff somebody else's hut. The
    /// caller decides how loudly to say it: this returns a verdict per tile, and D42
    /// settled that a brush speaks <em>once per stroke</em>.
    /// </para>
    /// <para>
    /// <b>Water is never painted</b>, matching <see cref="PaintResidential(GridPos)"/> — the shape
    /// the player gets is the shape they can actually use.
    /// </para>
    /// </remarks>
    /// <summary>Whether this workplace could be given this tile — pure (D198).</summary>
    /// <remarks>
    /// The preview's door and the paint's — see <see cref="CanPaintResidential"/>. <b>The
    /// overstretch warning is deliberately not here</b>: it is about the workplace's total
    /// ground rather than about this tile, so it belongs to the stroke rather than to the ghost,
    /// and <see cref="OverstretchedNote"/> stays its single author.
    /// </remarks>
    public PlacementVerdict CanPaintWorkGround(Workplace workplace, GridPos tile)
    {
        ArgumentNullException.ThrowIfNull(workplace);

        if (!Map.Contains(tile))
        {
            return PlacementVerdict.No("That is outside the valley.");
        }

        if (Map.TerrainAt(tile) == Terrain.Water)
        {
            return PlacementVerdict.No("Nobody can work the water.");
        }

        // ⭐ A QUARRY IS CUT INTO ROCK (Joe, D434), A MINE INTO AN IRON SEAM (D449) — and only its
        // seam takes its paint, said in words so the player learns the rule from the brush rather
        // than from an idle building.
        if (FaceOf(workplace) is Terrain face && Map.TerrainAt(tile) != face)
        {
            string building = ABuildingFor(workplace.Kind);
            return PlacementVerdict.No(
                $"{char.ToUpperInvariant(building[0])}{building[1..]} works {Describe(face)} — this is "
                + $"{Describe(Map.TerrainAt(tile))}.");
        }

        // ⭐ AND ONLY THE SEAM IT STANDS BY (Joe, D540: *"yes"* to Q2; widened in D561). Otherwise the placement rule is a
        // formality — stand beside one stray rock, then paint the big seam across the valley, which is the walk the rule
        // exists to stop. Until D561 this was the placement diamond itself, 2 tiles of the building's one tile (D541): a
        // quarry beside an outcrop of thirty tiles could paint four of them. Joe: *"the volume of give-able ground for iron
        // and stone nodes ... doesn't seem to line up very well with the map and the stone one is very small."* So: the
        // seam with a tile in that diamond, ALL of it (`SimWorld.Seams.cs`), and no other.
        if (BuildingKindOf(workplace) is BuildingKind works
            && BuildingsCatalog[works]?.MustBeNear is NearRule near)
        {
            string bare = WithoutArticle(Describe(near.Terrain));
            if (!IsOnASeamItStandsBy(workplace, near, tile))
            {
                return PlacementVerdict.No(
                    $"Not the seam the {BuildingsCatalog[works]!.Name} stands by — it works the {bare} within {near.Tiles} "
                    + $"tiles of it, and all the {bare} joined to that.");
            }

            if (!TravelCost.CanReach(FirstHomeOrFoundingSite(), tile))
            {
                return PlacementVerdict.No(CutOff(bare, JobsCatalog.PluralOf(workplace.Kind)));
            }
        }

        // ⛔ A FENCED PASTURE IS LOCKED (D598, `livestock.md §0.2.3` rule 3) — take the fence down to change it.
        if (WhyThePastureIsLocked(workplace) is string locked)
        {
            return PlacementVerdict.No(locked);
        }

        // ⛔ A FIELD IS NEVER PAINTED ON A SEAM (Joe, B4, D491): the stroke goes round it. Trees are
        // the laborers' to clear (`AfterGivingGround`); stone and iron are dug or destroyed first,
        // and the cleared ground is grass the brush then takes.
        // ⛔ NOR A FORESTER'S WOOD (D1094, Joe: *"rock seams should only belong to quarries, no?"*) — nor any ground but a
        // quarry's or a mine's, whose face it is (asked above): a seam is a quarry's or a mine's, or nobody's.
        if (FaceOf(workplace) is null && TerrainRules.IsSeam(Map.TerrainAt(tile)))
        {
            return PlacementVerdict.No("Not on a seam — clear it first.");
        }

        // ⛔ NOR A FIELD OR A PASTURE ON STEEP GROUND (D814, Joe: "farm fields or livestock fields"). A quarry, a mine and the
        // woods are worked on any slope, as they were: a face is cut into a hillside.
        // ⭐ 7F (`farmyard.md §5.5`): a barn that keeps goats grazes the hillside — the one pasture steep ground takes.
        if (workplace.Kind is JobKind.Farmer or JobKind.Herdsman && TooSteepToBuild(tile)
            && !(workplace.Kind == JobKind.Herdsman && AnimalOf(workplace) is { GrazesSteep: true }))
        {
            return PlacementVerdict.No(workplace.Kind == JobKind.Herdsman && AGrazerOfSteepGround() is AnimalRow climber
                ? $"{TooSteepSentence[..^1]} — only {climber.Plural} graze steep ground."
                : TooSteepSentence);
        }

        int owner = Zones.WorkGroundOwner(tile);
        if (owner != 0 && owner != workplace.Id)
        {
            Workplace? other = FindWorkplace(owner);
            return PlacementVerdict.No(
                other is null
                    ? "That ground is already spoken for."
                    : $"That ground belongs to {other.Name}.");
        }

        // ⛔ NOT IN SOMEBODY'S YARD (D404). A yard is walled and gated now, and a field painted
        // inside one is ground its farmer reaches only through a family's gate — the fixture's
        // farm was given five of the Fletchers' yard tiles and reaped two tiles in four years.
        if (WhoseYard(tile) is string yard)
        {
            return PlacementVerdict.No($"That is {yard} yard.");
        }

        return PlacementVerdict.Fine;
    }

    /// <summary>
    /// "the Fletchers'" if this tile is in a household's plot, else null (D404) — the one
    /// sentence the yard refusals share.
    /// </summary>
    private string? WhoseYard(GridPos tile)
    {
        int plot = Zones.PlotOwner(tile);
        if (plot == 0)
        {
            return null;
        }

        return FindHousehold(plot) is Household family ? FamilyWords.TheFamilys(family.Name) : "somebody's";
    }

    public PlacementVerdict PaintWorkGround(Workplace workplace, GridPos tile)
    {
        ArgumentNullException.ThrowIfNull(workplace);

        PlacementVerdict verdict = CanPaintWorkGround(workplace, tile);
        if (!verdict.Allowed)
        {
            return verdict;
        }

        Zones.SetWorkGround(tile, workplace.Id);
        Zones.SetResidential(tile, false); // D1365: work paint clears the home paint under it — see the sub-tile overload
        AfterGivingGround(workplace, tile);

        return OverstretchedNote(workplace) is string whole
            ? PlacementVerdict.Yes(whole)
            : PlacementVerdict.Fine;
    }

    /// <summary>
    /// ⭐⭐ The same act, at the resolution the brush now works in (D336).
    /// </summary>
    /// <remarks>
    /// ⛔ <b>The VERDICT is asked of the tile and the PAINT is laid on the sub-tile</b>, and that
    /// split is the whole design. Whether ground may be painted is a question about terrain, and
    /// terrain is tiled — *a quarter of a tile is not under water on its own.* Where the player
    /// chose to paint is finer than that, and it is the only thing that got finer.
    /// </remarks>
    public PlacementVerdict PaintWorkGround(Workplace workplace, SubTile at)
    {
        ArgumentNullException.ThrowIfNull(workplace);

        PlacementVerdict verdict = CanPaintWorkGround(workplace, at.Tile);
        if (!verdict.Allowed)
        {
            return verdict;
        }

        // ⭐ WORK PAINT CLEARS THE HOME PAINT UNDER IT (Joe, 2026-12-22: *"Yes, clear it"*, D1365) — the other half of D1355,
        // where the home brush learned to skip a building's ground, so the two never lie on one sub-tile. Any allowed stroke clears
        // it, the ground already this building's too (paint laid before the rule). A house is never touched: its yard refuses the
        // work brush above (`WhoseYard`), and the paint is taken off with `SetResidential`, never `EraseResidential`'s demolition.
        Zones.SetResidential(at, false);
        if (!Zones.SetWorkGround(at, workplace.Id))
        {
            return verdict;
        }

        // ⛔⛔ ONLY ONCE THE TILE IS HELD (D350). This ploughed on the FIRST quarter while the farm
        // held nothing until the eighth, so every tile a brush grazed became a field the farm did
        // not work — Joe, with a screenshot of furrows a full tile past his paint: *"the farm field
        // is built outside of its painted area."* ⭐ Since D352 the hold IS the first quarter (a
        // farm works every tile it has any paint on, and the harvest is in proportion), so the gate
        // is the same question asked once rather than two thresholds that can drift apart.
        if (Zones.Holds(workplace.Id, at.Tile))
        {
            AfterGivingGround(workplace, at.Tile);
        }

        return OverstretchedNote(workplace) is string note
            ? PlacementVerdict.Yes(note)
            : PlacementVerdict.Fine;
    }

    /// <summary>What giving a farm ground does to the ground itself.</summary>
    private void AfterGivingGround(Workplace workplace, GridPos tile)
    {
        // ⭐ A FARM BREAKS THE GROUND IT IS GIVEN, AND THE PLAYER SEES THE FIELD APPEAR.
        //
        // The one thing a farm's brush does that a forester's does not, and it is here rather
        // than in the farmer's work for a legibility reason (§1.1): paint a field in autumn and
        // nothing would happen until the following spring, so the player would have no way to
        // tell a farm they had given ground from one they had not.
        //
        // ⚠️ It is not load-bearing, deliberately. Sowing takes `Grass` as readily as `Field`
        // (`IsSowable`), so a tile this could not plough joins the field once it is cleared.
        // The plough is what the player can see; the sowing is what is true.
        if (workplace.Kind != JobKind.Farmer)
        {
            return;
        }

        Plough(tile);

        // ⭐ AND THE LABORERS CLEAR ITS TREES (Joe, B4, D491) — D100's rule for a building's site,
        // for a field: the village marks the wood, and the harvest errand it already walks takes
        // it (first after the building sites, `NearestHarvest`). Nothing marked them before; the
        // comment here assumed somebody would, and measured, 11 of 12 trees still stood at year 3.
        if (Map.TerrainAt(tile) == Terrain.Forest)
        {
            Zones.SetHarvest(tile, true);
        }
    }

    /// <summary>
    /// ⭐⭐ What taking a farm's ground back does to the ground itself — <b>the plough, run
    /// backwards</b> (D350).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Joe: *"'removing' farm land leaves a field (right click while painting) that can't be
    /// removed."*</b> Nothing had ever turned a <see cref="Terrain.Field"/> back to grass, so the
    /// brush's take-back and a farmhouse's demolition each left furrows standing on ground nobody
    /// owned, for ever. D84's rule for a dug seam — <em>no scar</em> — applied to a field: ground
    /// the village stops working is ground again.
    /// </para>
    /// <para>
    /// <b>A standing crop goes with it, and the tile forgets what it grew.</b> A sown or ripe tile
    /// the farm no longer holds would never be reaped and would rot to a bare field at winter — a
    /// field that then stands for ever. <c>CropSystem.Rot</c> keeps the crop id so *"a field
    /// remembers what it grows"*; a field that is not there any more has nothing to remember.
    /// The stroke counts what it gave up and says so once (<c>VillageMap.PaintAround</c>).
    /// </para>
    /// <para>
    /// Through <see cref="SetTerrain"/> like every change of ground (D85), so the routes, the hut
    /// rings and the view's bake all hear about it by the one door.
    /// </para>
    /// </remarks>
    private void AfterTakingGround(Workplace workplace, GridPos tile)
    {
        if (workplace.Kind != JobKind.Farmer)
        {
            return;
        }

        Terrain was = Map.TerrainAt(tile);

        // ⭐ A fruit tree is grubbed up with its ground (7C, `orchards-bees.md §9`) — grass, the fruit and the year forgotten
        // (`SetTerrain` clears the year). The stroke says how many and when they were planted (`VillageMap.PaintAround`).
        if (was == Terrain.Field || IsStandingCrop(was) || IsFruitTree(was))
        {
            SetTerrain(tile, Terrain.Grass);
            Map.SetCrop(tile, 0);
        }

        // The clearing mark the giving laid goes with the ground (B4): a wood no farm wants is
        // not the laborers' to fell. ⚠️ A mark the player laid there themselves goes too — the
        // two are one bit, and a field's own wood is the only reason either would be there.
        if (was == Terrain.Forest)
        {
            Zones.SetHarvest(tile, false);
        }
    }

    /// <summary>Take one sub-tile of ground back from a workplace (D336).</summary>
    public bool EraseWorkGround(Workplace workplace, SubTile at)
    {
        ArgumentNullException.ThrowIfNull(workplace);

        if (!CanEraseWorkGround(workplace, at.Tile).Allowed || !Zones.SetWorkGround(at, 0))
        {
            return false;
        }

        // ⭐ The mirror of the plough gate above: the field goes when the HOLD goes — the last
        // quarter rubbed out (D352); a nibbled edge is still a field.
        if (!Zones.Holds(workplace.Id, at.Tile))
        {
            AfterTakingGround(workplace, at.Tile);
        }

        return true;
    }

    /// <summary>Take one tile of ground back from a workplace.</summary>
    public bool EraseWorkGround(Workplace workplace, GridPos tile)
    {
        ArgumentNullException.ThrowIfNull(workplace);

        if (!CanEraseWorkGround(workplace, tile).Allowed || !Zones.SetWorkGround(tile, 0))
        {
            return false;
        }

        AfterTakingGround(workplace, tile);
        return true;
    }
}
