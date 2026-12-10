using Godot;
using Kith.Sim.World;

namespace Kith.Game;

/// <summary>
/// ⭐ The fountain on its paved square (W12, D1116) — drawn rather than painted: the map with the watercolour off. With it on, the art
/// lane's painting (A436, `VillageMap.FountainPainted.cs`).
/// </summary>
/// <remarks>
/// <para>
/// <b>Joe, from play: <i>"for midsummer, its a little weird that they center on the fountain. they should gather around it - we may
/// need to make the fountain "space" bigger than the building footprint to allow for a walkable border - lets make it look nice and
/// fancy - a premium fountain gift (as per medieval standards)."</i></b> The sim made the square (a 2×2 basin in a 4×4 footprint,
/// its ring walkable); this draws it: setts laid in rings round the basin inside a dressed kerb, a clipped yew in a stone planter
/// at each corner, an eight-sided basin with a moulded rim, and in the water a column carrying a second, smaller bowl that spills into the first, a
/// gilded knop at the top — the town fountain of a prosperous market town, not a draw-well. In the midsummer days its rim is
/// hung with garlands.
/// </para>
/// <para>
/// ⚠️ <b>Worn</b> dulls the stone as every building's does; <b>fallen in</b> leaves the basin dry and the jets still. View
/// arithmetic only: floats never reach the sim.
/// </para>
/// </remarks>
public partial class VillageMap
{
    private static readonly Color
        FountainSetts = new("#b6ab95"),
        FountainSettsDark = new("#a39782"),
        FountainSettsLine = new("#7d7462", 0.45f),
        FountainYew = new("#3f6437"),
        FountainYewLight = new("#5d8a4e"),
        FountainGarland = new("#4f7a3c"),
        FountainFlower = new("#e8c547"),
        FountainFlowerOther = new("#d9707a"),
        FountainKerb = new("#8a7f6c"),
        FountainPost = new("#8e8473"),
        FountainRim = new("#ddd3bf"),
        FountainRimShade = new("#a69b86"),
        FountainWater = new("#4f86a8"),
        FountainRipple = new("#8fc0da", 0.8f),
        FountainJet = new("#e6f3fb", 0.9f),
        FountainDry = new("#7d6b52"),
        FountainGilt = new("#d9b45a"),
        FountainShadow = new("#000000", 0.18f);

    /// <summary>One fountain and its square, centred on <paramref name="centre"/>, turned as it stands.</summary>
    private void DrawFountain(Well well, Vector2 centre, Condition worn)
    {
        float radians = well.Facing.Raw * Mathf.Tau / 65536f;
        float cos = Mathf.Cos(radians);
        float sin = Mathf.Sin(radians);
        float ppt = _pixelsPerTile;
        Vector2 At(float x, float y) => centre + (new Vector2((x * cos) - (y * sin), (x * sin) + (y * cos)) * ppt);

        Vector2[] Ring(float radius, int sides, float turn)
        {
            var points = new Vector2[sides];
            for (int k = 0; k < sides; k++)
            {
                float a = turn + (k * Mathf.Tau / sides);
                points[k] = At(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius);
            }

            return points;
        }

        Vector2[] Closed(Vector2[] points)
        {
            var closed = new Vector2[points.Length + 1];
            points.CopyTo(closed, 0);
            closed[^1] = points[0];
            return closed;
        }

        float line = Mathf.Max(1f, ppt * 0.035f);
        bool dry = worn == Condition.Ruin;
        float octagon = Mathf.Pi / 8f;

        // The square: a dressed kerb round setts, the width of the footprint.
        float half = well.ExtentWidth / 2f;
        float deep = well.ExtentHeight / 2f;
        var square = new[] { At(-half, -deep), At(half, -deep), At(half, deep), At(-half, deep) };
        DrawColoredPolygon(square, Weathered(FountainKerb, worn));
        float inset = 0.14f;
        var paved = new[] { At(-half + inset, -deep + inset), At(half - inset, -deep + inset), At(half - inset, deep - inset), At(-half + inset, deep - inset) };
        DrawColoredPolygon(paved, Weathered(FountainSetts, worn));

        // ⭐ The setts are laid in rings round the basin, two tones turn about, as a square's are round its fountain — they say
        // "come and stand here". The corners outside the rings keep the plain lay.
        float basinRadius = (Mathf.Min(well.ExtentWidth, well.ExtentHeight) / 2f) - well.Border;
        float outer = (Mathf.Min(half, deep) - inset) / Mathf.Cos(octagon);
        int band = 0;
        for (float r = outer; r > basinRadius; r -= 0.25f, band++)
        {
            DrawColoredPolygon(Ring(r, 8, octagon), Weathered(band % 2 == 0 ? FountainSettsDark : FountainSetts, worn));
        }

        if (ppt >= 10f)
        {
            for (float r = outer; r > basinRadius; r -= 0.25f)
            {
                DrawPolyline(Closed(Ring(r, 8, octagon)), FountainSettsLine, Mathf.Max(1f, ppt * 0.015f));
            }
        }

        DrawPolyline(Closed(paved), Ink with { A = 0.45f }, Mathf.Max(1f, line * 0.7f));
        DrawPolyline(Closed(square), Ink, line);

        // A clipped yew in a stone planter at each corner — the square kept, not just paved.
        float post = half - 0.36f;
        float postDeep = deep - 0.36f;
        float box = 0.2f;
        foreach ((float x, float y) in new[] { (-post, -postDeep), (post, -postDeep), (post, postDeep), (-post, postDeep) })
        {
            var planter = new[] { At(x - box, y - box), At(x + box, y - box), At(x + box, y + box), At(x - box, y + box) };
            DrawColoredPolygon(planter, Weathered(FountainPost, worn));
            DrawPolyline(Closed(planter), Ink, line);
            DrawCircle(At(x, y) + (new Vector2(0.03f, 0.05f) * ppt), box * 0.95f * ppt, FountainShadow);
            DrawCircle(At(x, y), box * 0.85f * ppt, FountainYew);
            DrawCircle(At(x - 0.05f, y - 0.06f), box * 0.45f * ppt, FountainYewLight);
            DrawArc(At(x, y), box * 0.85f * ppt, 0f, Mathf.Tau, 14, Ink with { A = 0.7f }, Mathf.Max(1f, line * 0.7f));
        }

        // The basin: eight-sided, a moulded rim, water — a shadow under it for its height.
        float rim = basinRadius * 0.97f;
        Vector2 drop = new Vector2(0.05f, 0.07f) * ppt;
        Vector2[] shadow = Ring(rim, 8, octagon);
        for (int k = 0; k < shadow.Length; k++)
        {
            shadow[k] += drop;
        }

        DrawColoredPolygon(shadow, FountainShadow);
        DrawColoredPolygon(Ring(rim, 8, octagon), Weathered(FountainRim, worn));
        DrawColoredPolygon(Ring(rim * 0.86f, 8, octagon), Weathered(FountainRimShade, worn));
        DrawColoredPolygon(Ring(rim * 0.8f, 8, octagon), dry ? FountainDry : FountainWater);
        DrawPolyline(Closed(Ring(rim, 8, octagon)), Ink, line);
        foreach (Vector2 point in Ring(rim * 0.93f, 8, octagon))
        {
            DrawCircle(point, Mathf.Max(1f, ppt * 0.045f), Weathered(FountainRimShade, worn));
        }

        // ⭐ In the midsummer days the rim is hung with garlands — the green swags and their flowers say the gathering is on.
        if (!dry && _world is { } world && world.Clock.Season == Kith.Sim.World.Season.Summer && world.Config.IsMidsummerDay(world.Clock.DayOfSeason))
        {
            Vector2[] hooks = Ring(rim * 0.93f, 8, octagon);
            for (int k = 0; k < hooks.Length; k++)
            {
                Vector2 from = hooks[k];
                Vector2 to = hooks[(k + 1) % hooks.Length];
                Vector2 sag = (((from + to) / 2f) - At(0f, 0f)).Normalized() * ppt * 0.12f;
                var swag = new Vector2[7];
                for (int j = 0; j < swag.Length; j++)
                {
                    float u = j / (float)(swag.Length - 1);
                    swag[j] = from.Lerp(to, u) + (sag * 4f * u * (1f - u));
                }

                DrawPolyline(swag, FountainGarland, Mathf.Max(1.5f, ppt * 0.05f));
                DrawCircle(swag[3], Mathf.Max(1f, ppt * 0.04f), k % 2 == 0 ? FountainFlower : FountainFlowerOther);
            }
        }
        DrawPolyline(Closed(Ring(rim * 0.8f, 8, octagon)), Ink with { A = 0.5f }, Mathf.Max(1f, line * 0.7f));
        if (!dry)
        {
            DrawArc(At(0f, 0f), rim * 0.62f * ppt, 0f, Mathf.Tau, 32, FountainRipple, Mathf.Max(1f, ppt * 0.025f));
            DrawArc(At(0f, 0f), rim * 0.47f * ppt, 0f, Mathf.Tau, 28, FountainRipple with { A = 0.5f }, Mathf.Max(1f, ppt * 0.02f));
        }

        // The upper bowl on its column, spilling at four lips into the basin below.
        float bowl = rim * 0.34f;
        if (!dry)
        {
            for (int k = 0; k < 4; k++)
            {
                float a = (k * Mathf.Tau / 4f) + (Mathf.Pi / 4f);
                Vector2 lip = At(Mathf.Cos(a) * bowl, Mathf.Sin(a) * bowl);
                Vector2 falls = At(Mathf.Cos(a) * rim * 0.56f, Mathf.Sin(a) * rim * 0.56f);
                DrawLine(lip, falls, FountainJet, Mathf.Max(1f, ppt * 0.04f));
                DrawCircle(falls, Mathf.Max(1f, ppt * 0.045f), FountainJet with { A = 0.6f });
            }
        }

        DrawCircle(At(0f, 0f) + (drop * 0.6f), bowl * ppt, FountainShadow);
        DrawCircle(At(0f, 0f), bowl * ppt, Weathered(FountainRim, worn));
        DrawCircle(At(0f, 0f), bowl * 0.74f * ppt, dry ? FountainDry : FountainWater);
        DrawArc(At(0f, 0f), bowl * ppt, 0f, Mathf.Tau, 20, Ink, line);

        // ⭐ The gilded knop on the column's head — the gift's own mark, the one bright thing on the square.
        float knop = Mathf.Max(1.5f, rim * 0.1f * ppt);
        DrawCircle(At(0f, 0f), knop, FountainGilt);
        DrawArc(At(0f, 0f), knop, 0f, Mathf.Tau, 12, Ink, Mathf.Max(1f, line * 0.7f));
        if (!dry)
        {
            DrawCircle(At(-0.03f, -0.04f), knop * 0.4f, FountainJet);
        }
    }
}
