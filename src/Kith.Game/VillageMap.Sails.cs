using Godot;

namespace Kith.Game;

/// <remarks>
/// ⭐⭐ THE WINDMILL'S SAILS TURN SLOWLY IN THE WIND, AND FASTER WHILE IT IS WORKED (A530, <c>specs/building-roofs.md §6a</c>; Joe:
/// <i>"I wish the windmills turned for longer. they rarely seem to run :("</i>). Until A530 they turned only while it was worked
/// (A145, his rule then: <i>"only when it is being worked"</i>) and stood the rest of the year. The sails are laid with the roof,
/// as a run of their own (<see cref="TurnsWithTheSails"/>), and drawn turned about the hub; the body and cap over them stay
/// still. <b>The quick turn is true to the sim:</b> a miller grinding there this tick (<see cref="NoteTheFires"/>, once a tick, as
/// the forge's fire is read). They pick up and slow over a few seconds — no pop — in real seconds whatever the game's speed, and
/// hold while it is paused. A mill still being built is drawn as a site, with no sails; one fallen in has sails that stand.
/// View only; nothing here is hashed.
/// </remarks>
/// <remarks>
/// <b>It costs the frame nothing more than sails that stand:</b> the map is drawn every frame as it is
/// (<see cref="Present"/>), and the sails' mesh goes out with it under a transform, turned or not. Nothing is laid again.
/// </remarks>
public partial class VillageMap
{
    /// <summary>The sails at speed, radians a second (about one turn in seven seconds: a working mill, not a fan).</summary>
    internal const float SailRadiansASecond = 0.9f;

    /// <summary>The sails' speed in the wind with nobody grinding, of <see cref="SailRadiansASecond"/> (about one turn in 23 seconds).</summary>
    internal const float SailsInTheWind = 0.3f;

    /// <summary>How long the sails take to gather full way from still, and to come to rest from it.</summary>
    internal const float SailSpinUpSeconds = 2.5f, SailSpinDownSeconds = 4f;

    /// <summary>The mills a miller is grinding at this tick — kept once a tick, where the states change.</summary>
    private readonly HashSet<int> _millsWorked = new();

    /// <summary>Pure: the pieces that turn with the sails — the cloth, its lattice and the spar.</summary>
    internal static bool TurnsWithTheSails(RoofPiece piece) => piece.Part is "sail" or "sail lattice" or "spar";

    /// <summary>Pure: a mill's hub, the centre of its <c>hub</c> piece — zero for a roof with none.</summary>
    internal static Vector2 HubOf(List<RoofPiece> pieces)
    {
        foreach (RoofPiece piece in pieces)
        {
            if (piece.Kind == RoofPieceKind.Fill && piece.Part == "hub")
            {
                return CentreOf(piece.Points);
            }
        }

        return Vector2.Zero;
    }

    /// <summary>Pure: the speed the sails make for — full while it is worked, the wind's while it only stands, none fallen in.</summary>
    internal static float SailsMakeFor(bool worked, bool fallenIn) => fallenIn ? 0f : worked ? 1f : SailsInTheWind;

    /// <summary>Pure: the sails' speed after a frame, on its way to <paramref name="wanted"/>; paused (no seconds), held.</summary>
    internal static float SailSpeedOn(float speed, float wanted, double frameSeconds) =>
        Mathf.MoveToward(speed, wanted, (float)frameSeconds / (wanted > speed ? SailSpinUpSeconds : SailSpinDownSeconds));

    /// <summary>Pure: the turn about the hub, in tile space — the sails' run is drawn through it.</summary>
    internal static Transform2D SailsTurned(Vector2 hub, float radians) =>
        new Transform2D(radians, hub) * new Transform2D(0f, -hub);

    private void TurnTheSails(RoofCache held, bool worked) => TurnTheSails(held, worked, _peopleFrameSeconds);

    /// <summary>A frame of one mill's sails. A look it had that is still fading out over it (A388) turns with it, or the mill
    /// would show two sets of sails each time its yard changed.</summary>
    internal static void TurnTheSails(RoofCache held, bool worked, double frameSeconds)
    {
        held.SailSpeed = SailSpeedOn(held.SailSpeed, SailsMakeFor(worked, held.Signature.FallenIn), frameSeconds);
        held.SailsAt = Mathf.Wrap(held.SailsAt - (held.SailSpeed * SailRadiansASecond * (float)frameSeconds), 0f, Mathf.Tau);
        for (RoofCache? was = held.Was; was is not null; was = was.Was)
        {
            was.SailsAt = held.SailsAt;
        }
    }
}
