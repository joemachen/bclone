using Godot;
using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

/// <summary>
/// ⭐ The trading boat painted (A439, <c>trade.md §4.4</c>; Joe's B2, <i>"Yes, as recommended"</i>): a broad covered barge in the house
/// watercolour, kin to Tobin's wagon (A433) — oak planking, a pole along its side, a sweep over the stern, and amidships a linen tilt on
/// hoops with the wagon's red stripe at its foot. Sailing, it draws a soft wake and rocks a little; tied up at the post it lies alongside
/// the bank, the tilt rolled back over the stern to show the cargo (casks, bales, hay, hides), as Tobin's is at his stand (K2). Only with
/// the watercolour on; off, or a painting missing, the stand-in hull and sail (<see cref="BoatShape"/>).
/// </summary>
/// <remarks>
/// <para>
/// ⭐ <b>Where it is stays the sim's</b> (<see cref="BoatRoute.Where"/>, derived from its three ticks). The view only turns it in at the
/// end: over the last <see cref="BoatTurnInShare"/> of its sail it eases from the line to its berth — along the river's course at the
/// mooring, <see cref="BoatMooredOff"/> tiles off the post's middle, so it lies beside the bank instead of nosing into the post as the
/// stand-in did — and eases back out the same way as it leaves.
/// </para>
/// <para>
/// ⭐ <b>Meditative pace</b> (Non-Negotiable 2): the rocking and the wake's breathing run on the people's clock — still while paused.
/// The shadows are laid on the screen, to the lower right, whatever the heading (as the fountain's are, A436).
/// </para>
/// </remarks>
public partial class VillageMap
{
    /// <summary>Where the boat's paintings live (A439).</summary>
    internal const string BoatPaintingsAt = "res://textures/buildings/boat/";

    /// <summary>The paintings are 128 px a tile (the hull 2.1 tiles long); the boat is drawn at this share of that.</summary>
    internal const float BoatScale = 0.8f;

    /// <summary>How far the boat lies off the post's middle when tied up, in tiles; and the share of its sail it takes to turn in.</summary>
    internal const float BoatMooredOff = 1.3f, BoatTurnInShare = 0.15f;

    /// <summary>The river's course at the mooring is read this many tiles either side of it.</summary>
    private const float BoatCourseReach = 3f;

    private static readonly Color BoatShadowWash = new(0.1f, 0.13f, 0.2f, 0.22f);

    private readonly Dictionary<string, CanvasTexture?> _boatPaintings = new();

    /// <summary>A boat painting by its name, loaded once; null (and an error logged once) when it is missing.</summary>
    internal CanvasTexture? BoatPainting(string name)
    {
        if (!_boatPaintings.TryGetValue(name, out CanvasTexture? held))
        {
            string path = BoatPaintingsAt + "boat_" + name + ".png";
            Texture2D? painting = ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null;
            if (painting is null)
            {
                GD.PushError($"boat: the painting {path} is missing");
            }

            held = painting is null ? null : new CanvasTexture { DiffuseTexture = painting, TextureFilter = TextureFilterEnum.LinearWithMipmaps };
            _boatPaintings[name] = held;
        }

        return held;
    }

    /// <summary>Pure: the point <paramref name="along"/> tiles down a line of <paramref name="points"/> whose running lengths are <paramref name="lengths"/>.</summary>
    private static Vector2 BoatPointAlong(Vector2[] points, float[] lengths, float along)
    {
        along = Mathf.Clamp(along, 0f, lengths[^1]);
        int k = 1;
        while (k < lengths.Length - 1 && lengths[k] < along)
        {
            k++;
        }

        float span = lengths[k] - lengths[k - 1];
        return points[k - 1].Lerp(points[k], span > 1e-6f ? (along - lengths[k - 1]) / span : 0f);
    }

    /// <summary>
    /// Pure: the boat's berth — the mooring point moved along its normal to lie <see cref="BoatMooredOff"/> tiles off the post's middle,
    /// facing along the river's course there, the way it came in (downriver from upriver, upriver from downriver).
    /// </summary>
    internal static (Vector2 At, Vector2 Heading) BoatBerth(Vector2[] points, float[] lengths, float dockAt, Vector2 post, bool fromUpriver)
    {
        Vector2 at = BoatPointAlong(points, lengths, dockAt);
        Vector2 course = BoatPointAlong(points, lengths, dockAt + BoatCourseReach) - BoatPointAlong(points, lengths, dockAt - BoatCourseReach);
        course = course.LengthSquared() > 1e-8f ? course.Normalized() : Vector2.Right;
        var normal = new Vector2(-course.Y, course.X);
        float off = normal.Dot(at - post);
        if (off < 0f)
        {
            normal = -normal;
            off = -off;
        }

        return (at + (normal * (BoatMooredOff - off)), fromUpriver ? course : -course);
    }

    /// <summary>
    /// Pure: how far the boat has turned in to its berth at <paramref name="now"/> — 0 on the line, 1 tied up; it eases over the last
    /// <see cref="BoatTurnInShare"/> of the sail in, and back over the first of the sail out.
    /// </summary>
    internal static float BoatAtBerth(double now, ulong docks, ulong leaves, ulong sail)
    {
        double w = Math.Max(1.0, sail * BoatTurnInShare);
        double b = now < docks ? 1.0 - ((docks - now) / w) : now <= leaves ? 1.0 : 1.0 - ((now - leaves) / w);
        float x = Mathf.Clamp((float)b, 0f, 1f);
        return x * x * (3f - (2f * x));
    }

    /// <summary>The boat painted — true when drawn; false (draw the stand-in) with the watercolour off or a painting missing.</summary>
    private bool DrawPaintedBoat(SimWorld world, TradeBoat boat, BoatRoute route, bool fromUpriver, Vector2 at, Vector2 heading)
    {
        if (!PaintsBuildings || BoatPainting("hull") is not { } hull || BoatPainting("tilt") is not { } tilt || BoatPainting("open") is not { } open
            || BoatPainting("wake") is not { } wake)
        {
            return false;
        }

        double now = world.Tick + _alpha;
        bool tied = now >= boat.DocksAtTick && now <= boat.LeavesAtTick;
        float berth = BoatAtBerth(now, boat.DocksAtTick, boat.LeavesAtTick, world.BoatSailTicks);
        if (berth > 0f && ThePostStanding(world) is Vector2 post)
        {
            (Vector2 berthAt, Vector2 berthHeading) = BoatBerth(route.Points, route.Along, route.DockAt, post, fromUpriver);
            at = at.Lerp(berthAt, berth);
            heading = heading.Normalized().Slerp(berthHeading, berth);
        }

        float u = _pixelsPerTile * BoatScale;
        double t = _peopleClock;
        float turn = Mathf.Atan2(heading.Y, heading.X) + (float)(tied ? Math.Sin(t * 0.55) * 0.02 : Math.Sin(t * 0.9) * 0.025);
        Vector2 centre = ToScreen(at);
        var picture = new Rect2(-1.25f, -0.5f, 2.5f, 1f);
        var scale = new Vector2(u, u);

        if (berth < 1f)
        {
            // The V behind it, from the stern back two tiles, breathing a little; gone as it comes in to the bank.
            float breathe = 0.85f + (0.15f * (float)Math.Sin(t * 1.3));
            DrawSetTransform(centre, turn, scale);
            DrawTextureRect(wake, new Rect2(-2.95f, -0.5f, 2f, 1f), false, new Color(1f, 1f, 1f, 0.75f * breathe * (1f - berth)));
        }

        // The hull's shadow, then the hull; the tilt's shadow a little further off, then the tilt — rolled back while tied up.
        DrawSetTransform(centre + (new Vector2(0.05f, 0.07f) * u), turn, scale);
        DrawTextureRect(hull, picture, false, BoatShadowWash);
        DrawSetTransform(centre, turn, scale);
        DrawTextureRect(hull, picture, false);
        CanvasTexture over = tied ? open : tilt;
        DrawSetTransform(centre + (new Vector2(0.05f, 0.07f) * u * 1.4f), turn, scale);
        DrawTextureRect(over, picture, false, BoatShadowWash with { A = 0.18f });
        DrawSetTransform(centre, turn, scale);
        DrawTextureRect(over, picture, false);
        DrawSetTransformMatrix(Transform2D.Identity);
        return true;
    }

    /// <summary>The standing trading post's middle, in tiles — the berth is laid off it; null when none stands.</summary>
    private Vector2? ThePostStanding(SimWorld world)
    {
        for (int i = 0; i < world.Workplaces.Count; i++)
        {
            if (world.Workplaces[i] is { Kind: JobKind.Merchant, IsSite: false, Closed: false } post)
            {
                return InViewTiles(post.Position);
            }
        }

        return null;
    }
}
