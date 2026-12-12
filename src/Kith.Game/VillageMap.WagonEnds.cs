using Godot;

namespace Kith.Game;

/// <remarks>
/// ⭐ THE END-ON VIEWS (A459; Joe's pick B of 2026-12-12, <i>"B, front and back"</i>, of his play note <i>"old tobin is walking in
/// sideways from the north"</i>; <c>caravan-art.md §9</c>): Tobin's turnout seen end-on while it drives mostly down or up the map —
/// from the front coming toward us, the two oxen's faces under the yoke; from the back going away, the tail with the load in its
/// opening and the team's backs beyond. Drawn where <see cref="TobinDrawnEndOn"/> says, about the pose
/// <see cref="PoseTobin"/> gives: the wagon's middle, the team, and Tobin beside it.
/// </remarks>
public partial class VillageMap
{
    /// <summary>
    /// The turnout end-on (A459): <paramref name="toward"/> coming down the map at us — the wagon, the pole, the team, Tobin, nearest
    /// last — else going away, the other way about. Mid-turn the team stands off to the side it is still swinging from, the pole
    /// slanting to it.
    /// </summary>
    private void DrawTheCarterEndOn(TobinsPose pose, bool toward, float step)
    {
        float u = _pixelsPerTile, line = Mathf.Max(1f, u * 0.025f);
        Vector2 wagonEnd = pose.Wagon + new Vector2(0f, ((toward ? 0.49f : -0.49f) - 0.30f) * u);
        void Pole() => DrawLine(wagonEnd, pose.NearOx + new Vector2(0f, -0.30f * u), AtNight(WagonDark), line * 1.6f, true);
        if (toward)
        {
            DrawTheWagonEndOn(pose.Wagon, true, line);
            Pole();
            DrawTheTeamEndOn(pose.NearOx, true, step, line);
            DrawTobin(pose);
        }
        else
        {
            DrawTobin(pose);
            Pole();
            DrawTheTeamEndOn(pose.NearOx, false, step, line);
            DrawTheWagonEndOn(pose.Wagon, false, line);
        }
    }

    /// <summary>Two oxen side by side under the yoke, their fore feet on <paramref name="team"/>: faces to us (toward), or rumps and tails (away).</summary>
    private void DrawTheTeamEndOn(Vector2 team, bool toward, float step, float line)
    {
        float u = _pixelsPerTile;
        Color ink = AtNight(BeastInk with { A = 0.75f });
        foreach (float side in new[] { -1f, 1f })
        {
            Vector2 at = team + new Vector2(0.17f * u * side, 0f);
            Color hide = AtNight(side < 0f ? OxHide : OxHide.Darkened(0.12f)), face = AtNight(side < 0f ? OxFace : OxFace.Darkened(0.12f));
            float swing = Mathf.Sin((step + (side * 0.25f)) * Mathf.Tau) * 0.03f * u;

            // Hind legs (further off, higher on the screen when coming toward us), then the body going away up the screen, then the
            // fore legs nearest us.
            Vector2 back = at + new Vector2(0f, (toward ? -0.38f : 0.12f) * u), front = at;
            foreach (float lx in new[] { -0.06f, 0.06f })
            {
                Vector2 top = back + new Vector2(lx * u, -0.16f * u);
                DrawLine(top, top + new Vector2(0f, 0.16f * u + (swing * lx * 10f)), AtNight(OxLegs), line * 1.3f, true);
            }

            Vector2 body = at + new Vector2(0f, (toward ? -0.36f : -0.10f) * u);
            Vector2[] torso = Ellipse(body, 0.11f * u, toward ? 0.18f * u : 0.22f * u, 16);
            DrawColoredPolygon(torso, hide);
            DrawPolyline(torso.Append(torso[0]).ToArray(), ink, line, true);
            foreach (float lx in new[] { -0.06f, 0.06f })
            {
                Vector2 top = front + new Vector2(lx * u, -0.17f * u);
                DrawLine(top, top + new Vector2(0f, 0.17f * u - (swing * lx * 10f)), AtNight(OxLegs), line * 1.3f, true);
            }

            if (toward)
            {
                // The face to us, the horns out to either side, the yoke over the necks.
                Vector2 head = at + new Vector2(0f, -0.16f * u);
                Vector2[] skull = Ellipse(head, 0.07f * u, 0.09f * u, 12);
                DrawColoredPolygon(skull, face);
                DrawColoredPolygon(Ellipse(head + new Vector2(0f, 0.05f * u), 0.045f * u, 0.03f * u, 10), AtNight(OxFace.Lightened(0.2f)));
                DrawPolyline(skull.Append(skull[0]).ToArray(), ink, line, true);
                foreach (float hx in new[] { -1f, 1f })
                {
                    Vector2 root = head + new Vector2(0.045f * u * hx, -0.07f * u);
                    Vector2[] horn = { root, root + new Vector2(0.07f * u * hx, -0.02f * u), root + new Vector2(0.10f * u * hx, -0.07f * u) };
                    DrawPolyline(horn, AtNight(BeastInk with { A = 0.7f }), line * 1.5f, true);
                    DrawPolyline(horn, AtNight(OxHorn), line * 0.8f, true);
                }
            }
            else
            {
                // The rump to us, the tail down it; the horns just over the back.
                Vector2 rump = body + new Vector2(0f, 0.06f * u);
                DrawLine(rump, rump + new Vector2(0.01f * u, 0.14f * u), ink, line, true);
                foreach (float hx in new[] { -1f, 1f })
                {
                    Vector2 root = body + new Vector2(0.04f * u * hx, -0.24f * u);
                    DrawPolyline(new[] { root, root + new Vector2(0.07f * u * hx, -0.03f * u) }, AtNight(OxHorn), line * 1.2f, true);
                }
            }
        }

        // The yoke across both necks.
        Vector2 l = team + new Vector2(-0.30f * u, -0.30f * u), r = team + new Vector2(0.30f * u, -0.30f * u);
        DrawLine(l, r, AtNight(WagonDark), line * 2.6f, true);
    }

    /// <summary>
    /// The covered wagon end-on, its middle on the ground at <paramref name="feet"/>: the linen running away up the screen as
    /// a tunnel, the near end's arch drawn as a face — toward us the driver's end, open to its dark inside; away from us the tail,
    /// the load showing in the opening — the wheels thin uprights at the sides, the near pair over the bed.
    /// </summary>
    private void DrawTheWagonEndOn(Vector2 feet, bool toward, float line)
    {
        float u = _pixelsPerTile;
        Color ink = AtNight(BeastInk with { A = 0.8f });
        float nearY = feet.Y + (0.49f * u), farY = feet.Y - (0.49f * u);
        float bed = 0.30f * u, bedTop = 0.47f * u, rise = 0.34f * u, half = 0.27f * u;

        DrawColoredPolygon(Ellipse(feet + new Vector2(0f, u * 0.01f), 0.34f * u, 0.56f * u, 16), AtNight(new Color(0.16f, 0.12f, 0.08f, 0.24f)));

        // The far wheels, then the bed and the linen tunnel from the far end's arch to the near one's.
        float farAxle = feet.Y - (0.30f * u), nearAxle = feet.Y + (0.30f * u);
        foreach (float sx in new[] { -1f, 1f })
        {
            DrawEndWheel(new Vector2(feet.X + (0.31f * u * sx), farAxle - (0.16f * u)), 0.16f * u, line, dim: true);
        }

        float top = Mathf.Min(farY, nearY) - bedTop, bottom = Mathf.Max(farY, nearY) - bed;
        DrawColoredPolygon(new[] { new Vector2(feet.X - half, top), new Vector2(feet.X + half, top), new Vector2(feet.X + half, bottom), new Vector2(feet.X - half, bottom) }, AtNight(WagonWood));

        var tunnel = new List<Vector2>();
        for (int i = 0; i <= 12; i++)
        {
            float a = Mathf.Pi * i / 12f;
            tunnel.Add(new Vector2(feet.X - (Mathf.Cos(a) * (half + (0.01f * u))), farY - bedTop - (Mathf.Sin(a) * rise)));
        }

        tunnel.Add(new Vector2(feet.X + half + (0.01f * u), nearY - bedTop));
        tunnel.Add(new Vector2(feet.X - half - (0.01f * u), nearY - bedTop));

        DrawColoredPolygon(tunnel.ToArray(), AtNight(WagonTilt));
        DrawColoredPolygon(new[] { new Vector2(feet.X + (half * 0.2f), Mathf.Min(farY, nearY) - bedTop - rise), new Vector2(feet.X + half, Mathf.Min(farY, nearY) - bedTop), new Vector2(feet.X + half, Mathf.Max(farY, nearY) - bedTop), new Vector2(feet.X + (half * 0.4f), Mathf.Max(farY, nearY) - bedTop) }, AtNight(WagonTiltShade with { A = 0.5f }));
        DrawPolyline(tunnel.Append(tunnel[0]).ToArray(), ink, line, true);

        // The near end: its arch on the bed, a hoop of linen round the opening, the stripe at its foot.
        var arch = new Vector2[13];
        for (int i = 0; i <= 12; i++)
        {
            float a = Mathf.Pi * i / 12f;
            arch[i] = new Vector2(feet.X - (Mathf.Cos(a) * half), nearY - bedTop - (Mathf.Sin(a) * rise));
        }

        DrawColoredPolygon(arch, AtNight(WagonTilt));
        Vector2[] opening = arch.Select(p => feet with { Y = nearY - bedTop } + ((p - (feet with { Y = nearY - bedTop })) * 0.72f)).ToArray();
        DrawColoredPolygon(opening, AtNight(toward ? new Color(0.22f, 0.17f, 0.12f) : WagonHay));
        if (!toward)
        {
            // The load in the tail's opening: a cask and a sack against the hay.
            Vector2 c = new(feet.X, nearY - bedTop);
            DrawColoredPolygon(Ellipse(c + new Vector2(-0.07f * u, -0.06f * u), 0.055f * u, 0.065f * u, 10), AtNight(WagonCask));
            DrawColoredPolygon(Ellipse(c + new Vector2(0.08f * u, -0.04f * u), 0.06f * u, 0.045f * u, 10), AtNight(WagonSack));
        }

        DrawPolyline(arch, ink, line, true);
        DrawPolyline(opening, ink with { A = 0.5f }, line * 0.8f, true);
        DrawColoredPolygon(new[] { new Vector2(feet.X - half, nearY - bedTop), new Vector2(feet.X + half, nearY - bedTop), new Vector2(feet.X + half, nearY - bedTop - (0.05f * u)), new Vector2(feet.X - half, nearY - bedTop - (0.05f * u)) }, AtNight(WagonStripe));

        // The near end of the bed — the driver's board, or the tailboard — and the near wheels over it.
        var board = new[] { new Vector2(feet.X - half, nearY - bedTop), new Vector2(feet.X + half, nearY - bedTop), new Vector2(feet.X + half - (0.02f * u), nearY - bed), new Vector2(feet.X - half + (0.02f * u), nearY - bed) };
        DrawColoredPolygon(board, AtNight(toward ? WagonWood : WagonDark));
        DrawPolyline(board.Append(board[0]).ToArray(), ink, line, true);
        foreach (float sx in new[] { -1f, 1f })
        {
            DrawEndWheel(new Vector2(feet.X + (0.31f * u * sx), nearAxle - (0.15f * u)), 0.15f * u, line, dim: false);
        }
    }

    /// <summary>A wheel seen edge-on — a thin iron-shod upright, its hub standing out.</summary>
    private void DrawEndWheel(Vector2 at, float r, float line, bool dim)
    {
        float u = _pixelsPerTile;
        Vector2[] rim = Ellipse(at, 0.03f * u, r, 12);
        DrawColoredPolygon(rim, AtNight(dim ? WagonWood.Darkened(0.1f) : WagonWood));
        DrawPolyline(rim.Append(rim[0]).ToArray(), AtNight(dim ? WagonIron.Lightened(0.25f) : WagonIron), line * 1.4f, true);
        DrawCircle(at, 0.03f * u, AtNight(WagonIron));
    }
}
