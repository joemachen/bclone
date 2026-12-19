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
/// ⭐ <b>Where it is stays the sim's</b> (<see cref="BoatRoute.Where"/>, derived from its three ticks), and since A528 its berth is on
/// the line it sails: until then the view moved it to a fixed distance off the post's middle, which in a cove was the grass (Joe:
/// <i>"The boat seems to have docked onm land"</i>). It comes in alongside, slowing, and lies tied to two stakes on the bank.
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

    /// <summary>The share of its sail over which the wake dies away as it comes in to its berth, and gathers again as it leaves.</summary>
    internal const float BoatTurnInShare = 0.15f;

    private static readonly Color RopeColour = new("#cbb287"), RopeEdge = new("#4a3a26"), StakeColour = new("#7a5a38");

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

    /// <summary>
    /// Pure: how far the boat has come to rest at <paramref name="now"/> — 0 under way, 1 tied up; it eases over the last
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
    private bool DrawPaintedBoat(SimWorld world, TradeBoat boat, Vector2 at, Vector2 heading)
    {
        if (!PaintsBuildings || BoatPainting("hull") is not { } hull || BoatPainting("tilt") is not { } tilt || BoatPainting("open") is not { } open
            || BoatPainting("wake") is not { } wake)
        {
            return false;
        }

        double now = world.Tick + _alpha;
        bool tied = now >= boat.DocksAtTick && now <= boat.LeavesAtTick;
        float berth = BoatAtBerth(now, boat.DocksAtTick, boat.LeavesAtTick, world.BoatSailTicks);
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
        if (tied)
        {
            DrawTheBoatsRopes();
        }

        return true;
    }

    /// <summary>The ropes that tie the boat up, each slack in the middle, and the stakes on the bank they are made fast to (A528).</summary>
    private void DrawTheBoatsRopes()
    {
        foreach ((Vector2 from, Vector2 stake) in _boatRopes)
        {
            Vector2 a = ToScreen(from), b = ToScreen(stake);
            Vector2 slack = ((a + b) / 2f) + (new Vector2(0f, 0.12f) * a.DistanceTo(b));
            var rope = new Vector2[7];
            for (int k = 0; k < rope.Length; k++)
            {
                rope[k] = a.Lerp(slack, k / 6f).Lerp(slack.Lerp(b, k / 6f), k / 6f);
            }

            float width = Mathf.Max(1f, 0.035f * _pixelsPerTile);
            DrawPolyline(rope, RopeEdge with { A = 0.75f }, width * 1.9f, true);
            DrawPolyline(rope, RopeColour, width, true);
            DrawCircle(b + (new Vector2(0.03f, 0.04f) * _pixelsPerTile), 0.085f * _pixelsPerTile, BoatShadowWash);
            DrawCircle(b, 0.085f * _pixelsPerTile, RopeEdge);
            DrawCircle(b, 0.06f * _pixelsPerTile, StakeColour);
        }
    }
}
