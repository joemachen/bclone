using Kith.Sim.World;

namespace Kith.Sim.Core;

/// <summary>
/// What kind of reason a building has for standing idle — what a badge over it can be chosen by, without reading the words of
/// its sentence (D1396, `specs/the-cards.md §2b`).
/// </summary>
/// <remarks>Starts at one, so a reason nobody gave a kind to is not quietly the first of them.</remarks>
public enum IdleKind
{
    /// <summary>It has fallen in, and waits on the builders.</summary>
    FallenIn = 1,

    /// <summary>The village wants hands here and nobody works it.</summary>
    NobodyWorksHere,

    /// <summary>No ground painted for it, or nothing left on the ground it has.</summary>
    NoGround,

    /// <summary>The village has as much of what it makes as was asked for, or as it can use.</summary>
    EnoughAlready,

    /// <summary>Its ground is frozen until spring.</summary>
    WaitingOutTheWinter,

    /// <summary>A harvest stands and nobody is bringing it in.</summary>
    HarvestStanding,

    /// <summary>It is short of a good it works from — <see cref="IdleReason.Good"/> says which.</summary>
    GoodMissing,

    /// <summary>The village needs the good for itself first — <see cref="IdleReason.Good"/> says which.</summary>
    KeptForTheVillage,
}

/// <summary>
/// Why a building is standing idle: the kind of reason, the sentence its card says, and the good it turns on where there is one.
/// Written together in one place, so the badge and the card cannot disagree. Derived when asked; never hashed or saved.
/// </summary>
/// <param name="Kind">Which kind of reason.</param>
/// <param name="Note">The sentence — what <see cref="SimWorld.IdleNote"/> returns.</param>
/// <param name="Good">The good that is short or kept back: always with those two kinds, never with another.</param>
public readonly record struct IdleReason(IdleKind Kind, string Note, Goods? Good = null);
