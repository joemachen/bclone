namespace Kith.Sim.World;

/// <summary>
/// What a paragraph of a <see cref="Moment"/> is about — named by the sim, drawn by the view (D577).
/// </summary>
/// <remarks>
/// <b>The sim says what, never how it looks</b> — <see cref="BuildingKind"/>'s split: the view owns the shapes and
/// draws nothing for a mark it does not know. Saved by number; never renumber, only append.
/// </remarks>
public enum MomentMark
{
    /// <summary>No mark: the paragraph is drawn without one.</summary>
    None = 0,

    /// <summary>Nomads — the chevron that rides over their heads as they walk in.</summary>
    Nomads = 1,

    /// <summary>A bridge learned.</summary>
    Bridge = 2,

    /// <summary>The stone cottage learned (Joe's play note 7, D894) — the view wears its building's own icon.</summary>
    Cottage = 3,

    /// <summary>The insulated manor learned (D894).</summary>
    Manor = 4,

    /// <summary>W6's first warning, a year on one food (`health.md §5.4`) — the art lane's fed-up face (A314).</summary>
    PlainDiet = 5,

    /// <summary>W6's second, three years on one food — the queasy face (A314).</summary>
    RunDown = 6,

    /// <summary>W8's warning, a dry year foretold (`drought.md §5.4`, D1011) — the art lane's face to come; a stand-in until then.</summary>
    DryYear = 7,

    /// <summary>W8's blight foretold (`fire-and-blight.md §5.1`, D1017) — the art lane's face to come; a stand-in until then.</summary>
    Blight = 8,

    /// <summary>W8's fire (`fire-and-blight.md §5.2`, D1021) — burnt down or put out; the art lane's face to come.</summary>
    Fire = 9,

    /// <summary>The wandering carter on the road (Joe, 2026-12-20, A543) — his own face, whatever the config calls him.</summary>
    Carter = 10,

    /// <summary>The minstrel on the road, the first time they come (Joe, 2026-12-20, A543) — their own face.</summary>
    Minstrel = 11,
}
