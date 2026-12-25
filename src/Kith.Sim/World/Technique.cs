using System.Text.Json.Nodes;
using Kith.Sim.Persistence;
using Kith.Sim.Core;
using System.Text.Json.Serialization;

namespace Kith.Sim.World;

/// <summary>
/// What the village knows about one technique — <b>three states, not two</b>
/// (`specs/tech-tree.md §3`).
/// </summary>
/// <remarks>
/// <b>⭐ THE THIRD STATE IS THE DESIGN.</b> It makes *"make this permanent"* a goal the player
/// works toward over decades, instead of a free consequence of unlocking. Redundancy (more
/// knowers) and durability (a record) become genuinely different mechanisms with different costs,
/// rather than one being a better version of the other.
/// </remarks>
public enum KnowledgeState
{
    /// <summary>Nobody here has ever worked it out.</summary>
    Unknown = 0,

    /// <summary>At least one living person knows it. <b>Lost when the last of them dies.</b></summary>
    Known = 1,

    /// <summary>
    /// Written down, so one funeral cannot erase it.
    /// </summary>
    /// <remarks>
    /// ⛔ <b>UNREACHABLE UNTIL THE LIBRARY LANDS</b> (`phase-4-the-tech-tree.md` slice 2). It is
    /// declared now because the state machine is the slice, and a two-state enum that grows a third
    /// value later would be a migration for no reason. <b>Nothing sets it yet, and that is the
    /// slice's whole point:</b> a technique currently dies with its last knower, every time, so the
    /// loss is real before the remedy exists.
    /// </remarks>
    Established = 2,
}

/// <summary>
/// One technique — <b>a row in a data file</b> (`specs/tech-tree.md`, `phase-4-the-tech-tree.md`).
/// </summary>
/// <remarks>
/// <para>
/// <b>⭐ THE SIXTH APPLICATION OF D168's STANDING DISCIPLINE</b>, after <see cref="SkillRow"/>, the
/// crop id, <see cref="GoodRow"/>, <see cref="JobRow"/> and <see cref="BuildingRow"/>. It does not
/// re-argue the shape: rows at their stated id, ids appended and never renumbered, defaults in code
/// and overridable from config.
/// </para>
/// <para>
/// <b>⛔ A TECHNIQUE IS NOT A NODE THE PLAYER PICKS.</b> `DESIGN.md §2.7` refuses the Civil-style
/// research menu by name. Nobody chooses this: <b>a master works it out because of the years they
/// have already spent</b>, which is §4's PEOPLE mechanism and the only one this slice implements.
/// </para>
/// <para>
/// <b>⭐⭐ AND IT IS THE VILLAGE'S, NOT THE PERSON'S — which is what makes it different from
/// proficiency and what makes losing it hurt.</b> Once anybody has worked it out, <em>every</em>
/// worker of that trade does the job the better way. That is why <see cref="YieldBonusPercent"/>
/// is village-wide, and why the whole village's output drops when the last knower dies. A bonus
/// that applied only to the knower would be indistinguishable from mastery, which already bites
/// (D187).
/// </para>
/// <para>
/// <b>⛔ WHAT THIS ROW DELIBERATELY CANNOT DO: MAKE ANYBODY LEARN FASTER.</b> D196 proposed two
/// effects — more output, and *"+5% mastery gain"* — and <b>Joe held the second back on
/// 2026-08-26.</b> A technique that accelerates proficiency is <b>a soft ratchet on the one rule
/// protecting the late game</b> (`tech-tree.md §3a`): skill is personal and mortal, and a village
/// where each generation learns faster than the last has quietly banked something it can never
/// lose. **It is probably fine at 5%, and "probably fine" is not how this project treats that
/// rule.** It returns with a measurement behind it, not before.
/// </para>
/// </remarks>
public sealed record TechniqueRow
{
    /// <summary>The id this technique is known and hashed under. Appended, never renumbered.</summary>
    [JsonPropertyName("id")]
    public int Id { get; init; }

    /// <summary>What the village calls it — <em>"crop rotation"</em>.</summary>
    [JsonPropertyName("name")]
    public string Name { get; init; } = string.Empty;

    /// <summary>
    /// The id of the <see cref="SkillRow"/> whose masters work this out.
    /// </summary>
    /// <remarks>
    /// <b>⭐ IT ATTACHES TO A SKILL, NOT TO A BUILDING, AND THAT IS WHAT MAKES THIS PHASE
    /// BUILDABLE NOW.</b> `content-inventory.md` finding 5's objection is real — **18 catalogue
    /// rows carry a knowledge flag and none of those 18 buildings exist** — so a tree that gated
    /// buildings would today gate almost nothing. **Skills exist**, all six of them, with a
    /// proficiency substrate Phase 3 built and a mastery event that already fires.
    /// </remarks>
    [JsonPropertyName("skill")]
    public int Skill { get; init; }

    /// <summary>
    /// ⭐ A building the village may build while it knows this — known or written down — or none (D1210, `paving.md §11.2`):
    /// <i>setting cobbles</i> unlocks the cobbled road. At most one technique unlocks a building (<see cref="Config.SimConfig.Validate"/>).
    /// </summary>
    /// <remarks>
    /// Joe's question, <i>"is there a way for a village to know/remember cobblestone permanently?"</i>, and his <i>"Yes, library
    /// keeps it"</i>: a thing the village can build that lives in a person is a technique, so a library can keep it like any other.
    /// </remarks>
    [JsonPropertyName("unlocks")]
    public BuildingKind? Unlocks { get; init; }

    /// <summary>
    /// How much more the trade produces once the village knows it, as a percentage.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⚠️ A PROPOSAL UNTIL A RUN PRODUCES IT.</b> `tech-tree.md §12`'s standing refusal of false
    /// precision, and this project's rule that <em>if a number goes into a document, it comes from
    /// a run</em>. D196's own example is <em>"+15% firewood per log"</em>, and that is where these
    /// start rather than where they end.
    /// </para>
    /// <para>
    /// <b>⭐ IT IS UPSIDE ABOVE THE SURVIVAL FLOOR, NEVER A MOVE IN THE FLOOR ITSELF.</b>
    /// <see cref="VillageEconomy"/> solves what the village must produce not to die against the
    /// <em>base</em> config numbers, and nothing here touches them. **So losing a technique can
    /// never drop a village below the line it was built to survive on** — which is §0.1's *"you
    /// lose villagers, not runs"* applied to knowledge, and it is the reason this bonus lives at
    /// the point of production rather than in the derivation.
    /// </para>
    /// </remarks>
    [JsonPropertyName("yield_bonus_percent")]
    public int YieldBonusPercent { get; init; }

    /// <summary>
    /// How much longer a tool lasts once the village knows this, as a percentage of its uses — <b>tempering</b>
    /// (W5, `skills-for-every-trade.md §4`). Zero: no effect.
    /// </summary>
    /// <remarks>
    /// <b>⭐ Its own column because a forge makes ONE tool</b>, and 15 % of one rounds to nothing: a yield bonus there would be
    /// a technique that fires its discovery line and changes nothing (D56's shape). Uses live on the villager, set when a
    /// tool is taken up (<see cref="Core.SimWorld.ToolUsesWhenTaken"/>), so the village's better way reaches every tool taken
    /// while it is known — the cart's too — and a tool already in hand keeps the uses it was taken with.
    /// </remarks>
    [JsonPropertyName("tool_uses_bonus_percent")]
    public int ToolUsesBonusPercent { get; init; }

    /// <summary>
    /// Whether a library can write this down — <b>false for knowledge only a person can carry</b> (`tech-tree.md §3b`:
    /// *"knowing when the fish run"*; W5, D922).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Refused a shelf, by name</b> (<see cref="Systems.KnowledgeSystem"/>), and so never <see cref="KnowledgeState.Established"/>.
    /// It lives while somebody living carries it: a master of its skill, or — Joe's call, D922 — a villager who has worked
    /// <c>technique_carried_after_years</c> at the same workplace as a master (<see cref="SkillProgress.BesideAMaster"/>,
    /// <see cref="Core.SimWorld.Carries"/>). *"If there are people working alongside the master fisher, do they learn it
    /// from the master?"* — for this kind, yes.
    /// </para>
    /// <para>
    /// On the technique and not the skill: a library writes techniques. <see cref="SkillRow.Recordable"/> stays the inert
    /// column it has always been.
    /// </para>
    /// </remarks>
    [JsonPropertyName("recordable")]
    public bool Recordable { get; init; } = true;

    /// <summary>
    /// Days a crop not reaped by winter's first day stands on, reapable, before the frost takes it — <b>Joe's crop that
    /// stands into winter</b> (DESIGN §5, D300; W5 call 5). Zero: no effect.
    /// </summary>
    /// <remarks>
    /// <b>A buff to the deadline, not the yield</b>: the crop still rots, on the day after its last
    /// (<see cref="Systems.CropSystem"/>), and the turn of winter says which day (<see cref="Core.SimWorld.CropStandsUntilDay"/>).
    /// </remarks>
    [JsonPropertyName("stands_into_winter_days")]
    public int StandsIntoWinterDays { get; init; }

    /// <summary>
    /// ⭐ While known, the share of a fever's days left a tended patient keeps — <b>25</b> for <i>the old remedies</i> (W6 piece 2,
    /// `health.md §6.4`), where untaught tending keeps half (50). 0 = not this technique's.
    /// </summary>
    [JsonPropertyName("tended_days_left_percent")]
    public int TendedDaysLeftPercent { get; init; }

    /// <summary>
    /// ⭐ While known, the hunters set snares — a good marked <c>trapped</c> (the rabbit, by the fields) is hunted (7E, `wild-split.md`
    /// §0 call 5). <i>Trapping</i>, the hunter's second technique. False: not this technique's.
    /// </summary>
    [JsonPropertyName("traps")]
    public bool Traps { get; init; }

    /// <summary>
    /// ⭐ While known, every herd's head-days to a birth are this share fewer — <b>25</b> for <i>selective breeding</i> (7F,
    /// `farmyard.md §0` call 5, §5.6), the herdsman's second technique. 0: not this technique's.
    /// </summary>
    [JsonPropertyName("births_sooner_percent")]
    public int BirthsSoonerPercent { get; init; }

    /// <summary>
    /// Years on the task — the calendar fact, <see cref="SkillProgress.Ticks"/> — before a home-grown master works this out,
    /// or null to work it out at mastery as every other technique does (W5, call 5: farming's second, at thirty).
    /// </summary>
    /// <remarks>
    /// Discovery only: once known, any living master of the skill keeps it, as with every technique. ⚠️ The row's
    /// discovery line says the years in words, so the two move together.
    /// </remarks>
    [JsonPropertyName("after_years")]
    public int? AfterYears { get; init; }

    /// <summary>
    /// What the village log says the first time anybody works it out. <c>{0}</c> is the person.
    /// </summary>
    /// <remarks>
    /// <b>⛔ ONE SENTENCE NAMING THE PERSON, OR IT IS A BUG.</b> `tech-tree.md §11`'s *opaque
    /// discovery* failure mode, which is non-negotiable 1 applied to this system: **an advance the
    /// player cannot account for is a bug**, not a surprise. It fires on the transition into
    /// <see cref="KnowledgeState.Known"/> and never again, so a second master is not news.
    /// </remarks>
    [JsonPropertyName("discovery_line")]
    public string DiscoveryLine { get; init; } = string.Empty;

    /// <summary>
    /// What the log says when the last knower dies unwritten. <c>{0}</c> is the person.
    /// </summary>
    /// <remarks>
    /// <b>⚠️ THIS IS NOT ALLOWED TO BE THE FIRST THE PLAYER HEARS OF IT.</b> The at-risk warning
    /// (<c>SimWorld.KnowledgeAtRiskNote</c>, D195) fires years earlier and names the same person.
    /// **A funeral surprise is `tech-tree.md §11`'s named failure mode** and `DESIGN.md §2.7`'s.
    /// </remarks>
    [JsonPropertyName("lost_line")]
    public string LostLine { get; init; } = string.Empty;
}

/// <summary>
/// The techniques that exist, indexed by id — <b>the one place the sim asks what a technique is</b>.
/// </summary>
/// <remarks>
/// Rows go <b>at their stated id</b> rather than in file order, so reordering a config file cannot
/// silently reinterpret a golden. ⛔ <b>D157's finding has now cost three slices</b> (D218, D222):
/// a catalogue written in id order cannot tell id from position, so the guard for this lives in a
/// fixture that lists the rows <em>backwards</em>.
/// </remarks>
public sealed class TechniquesCatalog
{
    private readonly TechniqueRow[] _rows;
    private readonly int[] _bySkill;
    private readonly bool[] _unwritableBySkill;

    /// <summary>Build the catalogue from config rows, and index them by the skill that yields them.</summary>
    public TechniquesCatalog(IReadOnlyList<TechniqueRow> rows, IReadOnlyList<SkillRow> skills)
    {
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(skills);

        int count = 0;
        for (int i = 0; i < rows.Count; i++)
        {
            count = rows[i].Id + 1 > count ? rows[i].Id + 1 : count;
        }

        _rows = new TechniqueRow[count];
        for (int i = 0; i < rows.Count; i++)
        {
            _rows[rows[i].Id] = rows[i];
        }

        // ⭐ ONE TECHNIQUE PER SKILL TODAY, AND THE INDEX IS SIZED SO THAT STAYS AN ACCIDENT OF
        // CONTENT RATHER THAN A RULE IN THE CODE. `skills-catalog.md §4.3` warns in so many words
        // that the model must not assume one-to-one, and this is the second place that warning
        // applies. A second technique on one skill wins by lowest id, stated so it cannot become
        // an unordered tie (D15) — and the day it matters, this is the line to change.
        int widest = 0;
        for (int i = 0; i < skills.Count; i++)
        {
            widest = skills[i].Id + 1 > widest ? skills[i].Id + 1 : widest;
        }

        _bySkill = new int[widest];
        for (int i = 0; i < _bySkill.Length; i++)
        {
            _bySkill[i] = -1;
        }

        for (int id = 0; id < _rows.Length; id++)
        {
            TechniqueRow? row = _rows[id];
            if (row is null || row.Skill < 0 || row.Skill >= widest)
            {
                continue;
            }

            if (_bySkill[row.Skill] < 0)
            {
                _bySkill[row.Skill] = id;
            }
        }

        // Built once: `SkillSystem` asks it of every worker every tick, so the answer is an index, never a scan.
        _unwritableBySkill = new bool[widest];
        for (int id = 0; id < _rows.Length; id++)
        {
            if (_rows[id] is { Recordable: false } row && row.Skill >= 0 && row.Skill < widest)
            {
                _unwritableBySkill[row.Skill] = true;
            }
        }
    }

    /// <summary>Whether any technique of this skill cannot be written down — and so is carried beside its master (D922).</summary>
    public bool HasUnwritableFor(int skillId) =>
        skillId >= 0 && skillId < _unwritableBySkill.Length && _unwritableBySkill[skillId];

    /// <summary>How many techniques exist.</summary>
    public int Count => _rows.Length;

    /// <summary>The row for one technique by id.</summary>
    public TechniqueRow this[int id] => _rows[id];

    /// <summary>The technique a master of this skill works out, or -1 if the skill yields none.</summary>
    public int FromSkill(int skillId) =>
        skillId >= 0 && skillId < _bySkill.Length ? _bySkill[skillId] : -1;
}

/// <summary>
/// A library — <b>shelves with records on them, and the only thing that outlives a knower</b>
/// (`specs/tech-tree.md §7c`).
/// </summary>
/// <remarks>
/// <para>
/// <b>⭐ IT IS ITS OWN KIND OF THING, AND THAT WAS FORCED RATHER THAN CHOSEN.</b> A finished
/// building becomes a store, a workplace, or a home, and a library is none of the three — it holds
/// no goods, nobody works there yet, and nobody lives in it. <c>SimConfig.ValidateBuildings</c>
/// refuses a row that <em>"stores nothing, employs nobody and houses nobody"</em>, and it was right
/// to: <b>the validator caught that a library needed a reason to exist before the library did.</b>
/// </para>
/// <para>
/// <b>⚠️ NO KEEPER YET, AND THAT IS A DEBT RATHER THAN A DESIGN.</b> §7c says a library
/// <em>"needs a keeper, or records degrade"</em> — and decay is out of this phase
/// (`phase-4-the-tech-tree.md §3`), so a keeper would be a seventh trade competing for hands with
/// nothing to do. **When decay lands, the keeper lands with it**, and this is the type it attaches
/// to.
/// </para>
/// </remarks>
public sealed class Library
{
    private Point _position;

    /// <summary>Where it stands.</summary>
    /// <remarks>
    /// <b>⚠️ <c>init</c> for building it, <see cref="MoveTo"/> for moving it.</b> A library is
    /// worth moving precisely because its records travel with it — the shelves are the building.
    /// </remarks>
    public required Point Position { get => _position; init => _position = value; }

    /// <summary>Which tile this building is filed under — derived, never stored (D329).</summary>
    /// <remarks>
    /// ⛔ <b>Everything that asks the cost field or the map asks THIS.</b> Terrain, zones and
    /// travel cost stay tile-indexed for ever and deliberately (`specs/gridless.md §10.2`, Joe's
    /// call), so the grid did not go away — it stopped being where things ARE and became what the
    /// ground is like. <b>Derived rather than stored, or it is a second copy to keep in step</b>,
    /// which is this project's recurring bug.
    /// </remarks>
    public GridPos Tile => _position.ToTile();

    /// <summary>Which way it is turned, and the ground it stands on (D325).</summary>
    /// <remarks>
    /// ⭐ Given for the same reason a workplace and a store have one: **so a multi-tile row of this
    /// kind works the day a modder types it**, rather than being the one building class that
    /// silently ignores its own `extent` column. One tile and unturned today.
    /// </remarks>
    public Angle Facing { get => _facing; init => _facing = value; }

    private Angle _facing;

    public int ExtentWidth { get; init; } = 1;

    public int ExtentHeight { get; init; } = 1;

    /// <summary>
    /// What was raised — the library, or the great library (W5, D922): the row its wear is read from and the view draws.
    /// Saved only when not the library, so a save from before W5 reads as one.
    /// </summary>
    public BuildingKind Kind { get; init; } = BuildingKind.Library;

    public Footprint Footprint => new()
    {
        Origin = _position,
        Width = ExtentWidth,
        Height = ExtentHeight,
        Facing = Facing,
    };

    /// <summary>Move it. Only a finished relocation may.</summary>
    internal void MoveTo(Point to, Angle facing) => (_position, _facing) = (to, facing);

    /// <summary>
    /// ⭐ The door it had as it was raised, or as it was moved to where it stands (D1392, `doors.md §13`): the view lays it out by this, so a
    /// door that goes to another wall turns no roof round. None for a building with no door.
    /// </summary>
    /// <remarks>⛔ Saved and never hashed: nothing in the sim reads it (`SimWorld.DoorAsRaised.cs`).</remarks>
    public DoorPlace? DoorAsRaised { get; internal set; }

    /// <summary>What the village calls it.</summary>
    public required string Name { get; init; }

    /// <summary>How many records it can hold. Stated by its row, never derived.</summary>
    public required int Shelves { get; init; }

    /// <summary>
    /// The techniques written down here, in the order they were recorded.
    /// </summary>
    /// <remarks>
    /// <b>Order is recording order and it is hashed</b>, so two runs of one seed shelve the same
    /// techniques in the same order. A set would read more naturally and would let two runs that
    /// recorded the same things in different years hash identically — <b>which would be a lie</b>:
    /// they are different villages that made the same choices at different times, and the shelf a
    /// record sits on is what a later slice's fire will take.
    /// </remarks>
    public List<LibraryRecord> Records { get; } = new();

    /// <summary>Whether this library holds a record of a technique.</summary>
    public bool Holds(int techniqueId)
    {
        for (int i = 0; i < Records.Count; i++)
        {
            if (Records[i].TechniqueId == techniqueId)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Whether there is room for one more.</summary>
    public bool HasRoom => Records.Count < Shelves;

    /// <summary>The tick this was finished — what its condition is read from (`building-condition.md §4.1`, D552).</summary>
    public ulong RaisedAtTick { get; set; }

    /// <summary>The tick the builders last mended it, or 0 never — the clock starts over from the later stamp.</summary>
    public ulong RepairedAtTick { get; set; }

    /// <summary>
    /// Whether it has fallen in — closed until the builders mend it (`building-condition.md §4.5`, D555). Set by the
    /// season's walk when its condition turns <em>ruin</em>, cleared by the repair; a decision made at a moment, so a
    /// fact (hashed sparsely, saved), not a per-read derivation.
    /// </summary>
    public bool Closed { get; set; }

    internal JsonObject ToSave()
    {
        var records = new JsonArray();
        foreach (LibraryRecord record in Records)
        {
            records.Add(new JsonObject
            {
                ["technique"] = record.TechniqueId,
                ["found_by"] = record.FoundBy,
                ["found_in_year"] = record.FoundInYear,
            });
        }

        return new JsonObject
        {
            ["at"] = SaveWriter.Point(Position),
            ["facing"] = SaveWriter.Angle(Facing),
            ["width"] = ExtentWidth,
            ["height"] = ExtentHeight,
            ["name"] = Name,
            ["shelves"] = Shelves,
            ["raised_at"] = SaveWriter.Hex(RaisedAtTick),
            ["repaired_at"] = SaveWriter.Hex(RepairedAtTick),
            ["door_as_raised"] = DoorPlace.ToSave(DoorAsRaised), // D1392: optional, so an older save reads none
            ["closed"] = Closed,
            ["records"] = records,
            ["kind"] = Kind == BuildingKind.Library ? null : SaveWriter.Enum(Kind),
        };
    }

    /// <param name="save">The library's object in the save.</param>
    /// <param name="buildings">Today's catalogue — a great library saved as <i>"great library 1"</i> reads <i>"great library"</i> (D1296).</param>
    internal static Library FromSave(SaveReader save, BuildingsCatalog buildings)
    {
        BuildingKind kind = save.HasValue("kind") ? save.Enum<BuildingKind>("kind") : BuildingKind.Library;
        var library = new Library
        {
            Position = save.Point("at"),
            Facing = save.Angle("facing"),
            ExtentWidth = save.Int("width"),
            ExtentHeight = save.Int("height"),
            Name = buildings.NameAsItReadsToday(kind, save.String("name")),
            Shelves = save.Int("shelves"),
            RaisedAtTick = save.ULong("raised_at"),
            RepairedAtTick = save.ULong("repaired_at"),
            DoorAsRaised = DoorPlace.FromSave(save),
            Closed = save.HasValue("closed") && save.Bool("closed"),
            Kind = kind,
        };

        foreach (SaveReader record in save.Objects("records"))
        {
            library.Records.Add(new LibraryRecord(record.Int("technique"), record.String("found_by"), record.Int("found_in_year")));
        }

        return library;
    }
}

/// <summary>
/// One thing written on one shelf — <b>a technique, and the soul who worked it out</b>.
/// </summary>
/// <remarks>
/// <para>
/// <b>⭐⭐ THE NAME IS THE POINT, AND IT WAS MISSING</b> (Joe, 2026-08-29, from play: *"the written
/// technique should source who found the technique. right now it is blank"*). A shelf held a
/// technique id and nothing else, so the library could say *what* the village knew and never
/// *who* it learned it from. **That is the one building in the game whose whole job is
/// remembering, keeping an anonymous record.**
/// </para>
/// <para>
/// <b>⛔ THE NAME IS COPIED, NOT LOOKED UP, AND THAT IS THE WHOLE REASON THIS IS A FIELD.</b> By
/// the time anybody reads the shelf the person is usually **dead for decades** — that is what a
/// library is <em>for</em> (§3a: *a record preserves the method, not the proficiency*). A villager
/// id would go stale the day the roster is trimmed, and <c>LastKnowerOf</c> answers a different
/// question: *who held this most recently*, which is not who found it.
/// </para>
/// <para>
/// ⚠️ <b>It confers nothing and must never confer anything</b> (`tech-tree.md §7f.1`). This is a
/// line of history, exactly like a collections entry — the day it grants a bonus, the library has
/// become the ratchet §11 exists to prevent.
/// </para>
/// <para>
/// ⭐ <b>The year it was written is history too</b> (D397, Joe: *"Tended patches — discovered by
/// Amos in Year 58"*), and it follows <c>FoundBy</c>'s rule (D258): a pure function of when the
/// trade was mastered, which the villagers are already hashed for — so it is <b>not</b> in the
/// hash, and no golden moved for it.
/// </para>
/// </remarks>
public readonly record struct LibraryRecord(int TechniqueId, string FoundBy, int FoundInYear);
