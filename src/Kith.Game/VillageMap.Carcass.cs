using Godot;
using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

/// <remarks>
/// ⭐⭐ THE HUNTED ANIMAL'S CARCASS PAINTED (A442; Joe's pick K1 on the small-fixes sheet, <i>"Yes, K1 and S1"</i>). What a hunt for
/// the hide left in the woods (D1004) was a dark disc; with the watercolour on it is the deer where it fell, in the pen and wash of
/// the living game (A298): on its side, its legs out stiff, its neck along the ground, a hart's antlers on one in three. It rots over
/// <c>carcass_rot_days</c> as the sim keeps it (<see cref="Carcass.RotsAtTick"/>): the hide dulls and the body sinks, crows come to
/// it (<see cref="CrowsFrom"/>–<see cref="CrowsUntil"/>), it is bones from <see cref="BonesFrom"/>, and it fades out over its last
/// tenth (<see cref="FadesFrom"/>) — so it never blinks out. A patch of scuffed ground under it reads on snow and grass alike.
/// ⛔ Where it lies and when it goes are the sim's; the view reads the rot and draws. Watercolour off, the disc, to the byte.
/// </remarks>
public partial class VillageMap
{
    /// <summary>The share of its time gone after which crows are at it.</summary>
    internal const float CrowsFrom = 0.3f;

    /// <summary>The share of its time gone after which the crows have left it.</summary>
    internal const float CrowsUntil = 0.78f;

    /// <summary>The share of its time gone after which it is bones.</summary>
    internal const float BonesFrom = 0.72f;

    /// <summary>The share of its time gone after which it fades out, to nothing at its end.</summary>
    internal const float FadesFrom = 0.9f;

    private static readonly Color CarcassHide = new("#a8743c"), CarcassRotten = new("#6a5644"), CarcassBone = new("#ebe3cf"),
        CarcassGround = new("#5e4a36"), CrowInk = new("#1e1a1a"), CrowBeak = new("#4a4038"), CarcassLegs = new("#4a3424");

    /// <summary>
    /// Pure: how far a carcass has rotted, 0 the day it fell to 1 the tick it is gone, from the sim's own numbers — what is left of
    /// its time over its whole life (<c>carcass_rot_days</c> days).
    /// </summary>
    internal static float CarcassRot(ulong tick, ulong rotsAtTick, ulong life) =>
        life == 0 ? 1f : Mathf.Clamp(1f - ((rotsAtTick > tick ? rotsAtTick - tick : 0UL) / (float)life), 0f, 1f);

    /// <summary>Pure: how much of a carcass shows at a rot — whole until <see cref="FadesFrom"/>, then down to nothing.</summary>
    internal static float CarcassShows(float rot) => rot <= FadesFrom ? 1f : Mathf.Clamp((1f - rot) / (1f - FadesFrom), 0f, 1f);

    /// <summary>Every carcass, painted, at its tile's corner (where D1004's disc lay).</summary>
    private void DrawPaintedCarcasses()
    {
        SimWorld world = _world!;
        if (world.Carcasses.Count == 0)
        {
            return;
        }

        ulong life = (ulong)world.Config.CarcassRotDays * (ulong)world.Config.TicksPerDay;
        float u = _pixelsPerTile;
        foreach (Carcass carcass in world.Carcasses)
        {
            float rot = CarcassRot(world.Tick, carcass.RotsAtTick, life);
            float shows = CarcassShows(rot);
            Rect2 tile = TileRect(carcass.Position);
            Vector2 at = tile.Position + (tile.Size * new Vector2(0.55f, 0.66f));
            uint seed = (uint)((carcass.Position.X * 73856093) ^ (carcass.Position.Y * 19349663));
            float facing = (seed & 1) == 0 ? 1f : -1f;

            DrawColoredPolygon(Ellipse(at + new Vector2(0f, 0.02f * u), 0.3f * u, 0.13f * u, 16), AtNight(CarcassGround with { A = 0.28f * shows * (1f - (0.4f * rot)) }));
            if (rot >= BonesFrom)
            {
                DrawTheBones(at, facing, shows, seed);
            }
            else
            {
                DrawTheFallen(at, facing, rot, shows, seed);
            }

            if (rot > CrowsFrom && rot < CrowsUntil)
            {
                DrawACrow(at + new Vector2(-0.26f * u * facing, -0.04f * u), facing, (float)_peopleClock + (seed % 7), shows);
                if ((seed & 2) == 0)
                {
                    DrawACrow(at + new Vector2(0.06f * u * facing, -0.17f * u), -facing, ((float)_peopleClock * 1.3f) + 2f, shows);
                }
            }
        }
    }

    /// <summary>The deer on its side: legs out stiff, the pale belly toward them, the white rump, the neck along the ground.</summary>
    private void DrawTheFallen(Vector2 at, float facing, float rot, float shows, uint seed)
    {
        float u = _pixelsPerTile;
        float line = Mathf.Max(1f, u * 0.025f);
        float dull = Mathf.Clamp(rot / 0.7f, 0f, 1f);
        float sink = 1f - (0.3f * Mathf.Clamp(rot / BonesFrom, 0f, 1f));
        Color ink = AtNight(BeastInk with { A = 0.75f * shows });
        Color hide = AtNight(CarcassHide.Lerp(CarcassRotten, dull) with { A = shows });
        float rx = 0.15f * u, ry = 0.075f * u * sink;
        Vector2 body = at + new Vector2(0f, -0.01f * u);

        DrawColoredPolygon(Ellipse(at + new Vector2(u * 0.02f, u * 0.05f), u * 0.24f, u * 0.05f, 14), AtNight(new Color(0.16f, 0.12f, 0.08f, 0.22f * shows)));
        foreach ((float x, float dx, float dy) in new[] { (-0.6f, -0.13f, 0.035f), (-0.4f, -0.11f, 0.075f), (0.42f, 0.12f, 0.07f), (0.62f, 0.14f, 0.03f) })
        {
            Vector2 top = body + new Vector2(x * rx * facing, ry * 0.6f);
            Vector2 hoof = top + new Vector2(dx * u * facing, dy * u);
            DrawLine(top, hoof, AtNight(CarcassLegs with { A = 0.9f * shows }), line * 1.25f, true);
            DrawCircle(hoof, line * 0.9f, AtNight(BeastInk with { A = shows }));
        }

        Vector2[] torso = Ellipse(body, rx, ry, 16);
        DrawColoredPolygon(torso, hide);
        DrawColoredPolygon(Ellipse(body + new Vector2(0f, ry * 0.45f), rx * 0.7f, ry * 0.4f, 12), AtNight(DeerRump.Lerp(CarcassRotten, rot * 0.7f) with { A = 0.7f * shows }));
        DrawColoredPolygon(Ellipse(body + new Vector2(-rx * 0.86f * facing, -ry * 0.05f), ry * 0.45f, ry * 0.55f, 10), AtNight(DeerRump.Lerp(CarcassRotten, rot * 0.6f) with { A = shows }));
        DrawPolyline(torso.Append(torso[0]).ToArray(), ink, line, true);

        Vector2 shoulder = body + new Vector2(rx * 0.8f * facing, -ry * 0.15f);
        Vector2 head = shoulder + new Vector2(0.12f * u * facing, 0.075f * u);
        DrawLine(shoulder, head, hide, 0.05f * u, true);
        DrawLine(shoulder + new Vector2(0f, -0.025f * u), head + new Vector2(-0.01f * u * facing, -0.02f * u), ink, line * 0.8f, true);
        Vector2[] skull = Ellipse(head + new Vector2(0.02f * u * facing, 0f), 0.05f * u, 0.03f * u, 10);
        DrawColoredPolygon(skull, hide);
        DrawPolyline(skull.Append(skull[0]).ToArray(), ink, line, true);
        Vector2 ear = head + new Vector2(-0.015f * u * facing, -0.025f * u);
        DrawLine(ear, ear + new Vector2(-0.035f * u * facing, -0.03f * u), hide, line * 1.8f, true);
        DrawCircle(head + new Vector2(0.065f * u * facing, 0.005f * u), line * 0.8f, AtNight(BeastInk with { A = shows }));
        if (seed % 3 == 0)
        {
            DrawTheAntlers(head + new Vector2(-0.01f * u * facing, -0.02f * u), facing, shows, line);
        }
    }

    /// <summary>What is left: a spine and its ribs, the skull, the legs' long bones — pale, inked, on the leaf litter.</summary>
    private void DrawTheBones(Vector2 at, float facing, float shows, uint seed)
    {
        float u = _pixelsPerTile;
        float line = Mathf.Max(1f, u * 0.025f);
        Color ink = AtNight(BeastInk with { A = 0.75f * shows });
        Color bone = AtNight(CarcassBone with { A = shows });
        Vector2 a = at + new Vector2(-0.18f * u * facing, 0f), b = at + new Vector2(0.12f * u * facing, -0.01f * u);
        DrawLine(a, b, ink, line * 2.6f, true);
        DrawLine(a, b, bone, line * 1.7f, true);
        for (int i = 0; i < 5; i++)
        {
            Vector2 p = a.Lerp(b, 0.25f + (i * 0.14f));
            DrawLine(p, p + new Vector2(-0.015f * u * facing, 0.085f * u), ink, line * 2.2f, true);
            DrawLine(p, p + new Vector2(-0.015f * u * facing, 0.085f * u), bone, line * 1.3f, true);
            DrawLine(p, p + new Vector2(-0.01f * u * facing, -0.05f * u), bone, line * 1.1f, true);
        }

        Vector2 skullAt = b + new Vector2(0.09f * u * facing, 0.02f * u);
        Vector2[] skull = Ellipse(skullAt, 0.05f * u, 0.03f * u, 10);
        DrawColoredPolygon(skull, bone);
        DrawPolyline(skull.Append(skull[0]).ToArray(), ink, line * 0.8f, true);
        if (seed % 3 == 0)
        {
            DrawTheAntlers(skullAt, facing, shows, line);
        }

        foreach (float x in new[] { -0.2f, -0.14f, 0.1f, 0.16f })
        {
            Vector2 p = at + new Vector2(x * u * facing, 0.04f * u);
            DrawLine(p, p + new Vector2(0.05f * u * facing, 0.035f * u), bone with { A = shows * 0.8f }, line, true);
        }
    }

    private void DrawTheAntlers(Vector2 crown, float facing, float shows, float line)
    {
        float u = _pixelsPerTile;
        Color antler = AtNight(Antler with { A = shows });
        DrawLine(crown, crown + new Vector2(-0.02f * u * facing, -0.09f * u), antler, line, true);
        DrawLine(crown + new Vector2(-0.01f * u * facing, -0.045f * u), crown + new Vector2(0.03f * u * facing, -0.07f * u), antler, line, true);
    }

    /// <summary>A crow at the carcass, pecking on the people's clock.</summary>
    private void DrawACrow(Vector2 at, float facing, float t, float shows)
    {
        float u = _pixelsPerTile;
        float peck = Mathf.Max(0f, Mathf.Sin(t * 3f)) * 0.025f * u;
        Color c = AtNight(CrowInk with { A = shows });
        DrawColoredPolygon(Ellipse(at, 0.065f * u, 0.035f * u, 10), c);
        Vector2 head = at + new Vector2(0.06f * u * facing, (-0.03f * u) + peck);
        DrawCircle(head, 0.024f * u, c);
        DrawLine(head, head + new Vector2(0.035f * u * facing, 0.01f * u), AtNight(CrowBeak with { A = shows }), Mathf.Max(1f, u * 0.012f), true);
        DrawLine(at + new Vector2(-0.05f * u * facing, -0.005f * u), at + new Vector2(-0.1f * u * facing, 0.012f * u), c, Mathf.Max(1f, u * 0.028f), true);
    }
}
