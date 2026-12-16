using Godot;
using Kith.Sim.World;

namespace Kith.Game;

/// <remarks>
/// ⭐⭐ 7D'S KITCHEN GARDEN, DRAWN (A500, <c>specs/garden-art.md §2</c>; the request is <c>fields-garden.md §8</c>). Picked under Joe's
/// overnight word — <i>"power through the rest of the content packs with your best judgment"</i> — his to overrule. Each bed is a square
/// of dug earth a little inside its yard tile, edged in low wattle as a cottage garden's raised beds were, three drills across it;
/// what stands in it is its vegetable's own: cabbages in heads, onions in spikes, carrots in feathery tufts, turnips in broad leaves,
/// beans up canes. Four looks a year (<see cref="GardenBedsOf"/>): bare (dug, the drills dark), sown (a seedling dotted along each
/// drill), growing (the vegetable in leaf) and ready (the crop showing — the hearts pale, the bulbs and shoulders and roots out of the
/// earth, the pods hanging). Laid with the yard into the roof cache (never a frame).
/// </remarks>
public partial class VillageMap
{
    /// <summary>A bed's side, of its tile — a path's width left between beds that touch (§2).</summary>
    internal const float GardenBedSide = 0.72f;

    private static readonly Color GardenEarth = new("#7c5c3e"), GardenDrill = new("#553c26"), GardenRidge = new("#97744e"),
        GardenWattle = new("#8c6c44"), GardenWattleDark = new("#5e4630"), GardenSeedling = new("#93b462");

    /// <summary>The vegetable's colours (§2): its leaf, a second (lit or yellowed) leaf, and the crop itself.</summary>
    internal static (Color Leaf, Color Light, Color Crop) GardenColours(Goods veg) => veg switch
    {
        Goods.Cabbage => (new Color("#5f8a68"), new Color("#9fbf8a"), new Color("#c8dca8")),
        Goods.Onions => (new Color("#6d955a"), new Color("#b4a85e"), new Color("#c88c48")),
        Goods.Carrots => (new Color("#5f9e44"), new Color("#8cc064"), new Color("#e07a32")),
        Goods.Turnips => (new Color("#6e9c4a"), new Color("#98bc6a"), new Color("#ebe0e6")),
        Goods.Beans => (new Color("#557f38"), new Color("#a8a456"), new Color("#a8bc62")),
        _ => (new Color("#6e9a50"), new Color("#93b462"), GoodsPalette.ColourOf(veg)),
    };

    /// <summary>
    /// ⭐ One bed (§2): <paramref name="stage"/> is <c>B</c> bare, <c>S</c> sown, <c>G</c> growing, <c>R</c> ready (<see cref="GardenBedsOf"/>).
    /// Pure: pieces into the kit, the same for the same arguments.
    /// </summary>
    private static void GardenBed(YardKit k, Vector2 at, char stage, Goods veg, int seed)
    {
        float h = GardenBedSide / 2f;
        k.Shade("garden bed shadow", Box(at, GardenBedSide, GardenBedSide, 0f), 0.15f);
        k.Thing("garden bed", Box(at, GardenBedSide, GardenBedSide, 0f), GardenEarth, 0.55f);

        // The wattle edge: a band round the bed, its weave ticked across it.
        var edge = new List<Vector2>();
        var ticks = new List<Vector2>();
        Vector2[] corners = { at + new Vector2(-h, -h), at + new Vector2(h, -h), at + new Vector2(h, h), at + new Vector2(-h, h) };
        for (int s = 0; s < 4; s++)
        {
            Vector2 a = corners[s], b = corners[(s + 1) % 4];
            edge.Add(a);
            edge.Add(b);
            Vector2 inward = (at - ((a + b) / 2f)).Normalized() * 0.025f;
            for (int t = 1; t < 7; t++)
            {
                Vector2 p = a.Lerp(b, t / 7f);
                ticks.Add(p - inward);
                ticks.Add(p + inward);
            }
        }

        k.Strokes("garden wattle", edge, GardenWattle, width: 2.2f);
        k.Strokes("garden wattle weave", ticks, GardenWattleDark with { A = 0.7f }, width: 1f);

        // Three drills across: a dark furrow, its ridge lit up-left beside it.
        float[] rows = { -0.21f, 0f, 0.21f };
        var drills = new List<Vector2>();
        var ridges = new List<Vector2>();
        foreach (float y in rows)
        {
            drills.Add(at + new Vector2(-h + 0.06f, y));
            drills.Add(at + new Vector2(h - 0.06f, y));
            ridges.Add(at + new Vector2(-h + 0.06f, y - 0.04f));
            ridges.Add(at + new Vector2(h - 0.06f, y - 0.04f));
        }

        k.Strokes("garden ridges", ridges, GardenRidge with { A = 0.8f }, width: 1.2f);
        k.Strokes("garden drills", drills, GardenDrill with { A = stage == 'B' ? 0.9f : 0.6f }, width: 1.4f);
        switch (stage)
        {
            case 'S':
                foreach (float y in rows)
                {
                    for (int i = 0; i < 6; i++)
                    {
                        Vector2 p = at + new Vector2(-h + 0.1f + (i * (GardenBedSide - 0.2f) / 5f), y - 0.01f);
                        k.Fill("garden seedling", Oval(p, 0.018f, 0.014f, 0f, 6), GardenSeedling);
                    }
                }

                break;
            case 'G' or 'R':
                foreach (float y in rows)
                {
                    GardenRow(k, at, y, h, stage == 'R', veg, seed + (int)(y * 100f));
                }

                break;
        }
    }

    /// <summary>One drill's plants (§2), growing or ready, by the vegetable.</summary>
    private static void GardenRow(YardKit k, Vector2 at, float y, float h, bool ready, Goods veg, int seed)
    {
        (Color leaf, Color light, Color crop) = GardenColours(veg);
        float x0 = -h + 0.1f, span = (2f * h) - 0.2f;
        switch (veg)
        {
            case Goods.Cabbage:
                // Three heads a drill: the outer leaves a blue-green rosette, the heart pale — fuller and paler when ready.
                for (int i = 0; i < 3; i++)
                {
                    Vector2 p = at + new Vector2(x0 + (i * span / 2f), y);
                    float r = ready ? 0.085f : 0.065f;
                    k.Thing("cabbage", Blob(p, r, r * 0.92f, 0f, seed + i, 0.28f, 12), leaf, 0.6f);
                    k.Fill("cabbage leaf light", Oval(p + new Vector2(-0.02f, -0.02f), r * 0.55f, r * 0.45f, 0.4f, 8), light with { A = 0.7f });
                    k.Thing("cabbage heart", Oval(p + new Vector2(0.004f, 0.006f), r * (ready ? 0.55f : 0.35f), r * (ready ? 0.5f : 0.32f), 0f, 10), ready ? crop : light, 0.4f);
                }

                break;
            case Goods.Onions:
                // A row of spiky upright tufts; ready, the tops flopped and yellowed over a golden bulb.
                for (int i = 0; i < 5; i++)
                {
                    Vector2 p = at + new Vector2(x0 + (i * span / 4f), y);
                    if (ready)
                    {
                        k.Thing("onion bulb", Oval(p, 0.038f, 0.034f, 0f, 9), crop, 0.6f);
                        k.Fill("onion bulb light", Oval(p + new Vector2(-0.012f, -0.012f), 0.014f, 0.01f, 0f, 6), new Color("#e8c890"));
                        k.Strokes("onion tops", new List<Vector2> { p + new Vector2(0.02f, -0.01f), p + new Vector2(0.075f, 0.03f), p + new Vector2(0.015f, 0f), p + new Vector2(0.07f, 0.05f) }, light, width: 1.6f);
                    }
                    else
                    {
                        var spikes = new List<Vector2>();
                        foreach (float a in new[] { -0.5f, -0.15f, 0.2f, 0.55f })
                        {
                            spikes.Add(p);
                            spikes.Add(p + (new Vector2(Mathf.Sin(a), -Mathf.Cos(a)) * 0.075f));
                        }

                        k.Strokes("onion spikes", spikes, leaf, width: 1.4f);
                    }
                }

                break;
            case Goods.Carrots:
                // Feathery tufts close along the drill; ready, an orange shoulder at the foot of each.
                for (int i = 0; i < 5; i++)
                {
                    Vector2 p = at + new Vector2(x0 + (i * span / 4f), y);
                    for (int f = 0; f < 3; f++)
                    {
                        Vector2 q = p + new Vector2((f - 1) * 0.022f, -0.03f - (0.012f * (f & 1)));
                        k.Fill("carrot fern", Blob(q, 0.03f, 0.024f, 0f, seed + (i * 3) + f, 0.45f, 9), f == 1 ? light : leaf);
                    }

                    // ready: the orange shoulder out of the earth below the fern, clear of it
                    if (ready)
                    {
                        k.Thing("carrot shoulder", Oval(p + new Vector2(0f, 0.03f), 0.034f, 0.028f, 0f, 9), crop, 0.6f);
                    }
                }

                break;
            case Goods.Turnips:
                // Broad leaves in a rosette; ready, the white root shouldered out of the earth, purple at its crown.
                for (int i = 0; i < 4; i++)
                {
                    Vector2 p = at + new Vector2(x0 + (i * span / 3f), y);
                    if (ready)
                    {
                        k.Thing("turnip root", Oval(p + new Vector2(0f, 0.02f), 0.04f, 0.036f, 0f, 10), crop, 0.6f);
                        k.Fill("turnip crown", Oval(p + new Vector2(0f, 0.004f), 0.034f, 0.016f, 0f, 8), new Color("#9a5a8a") with { A = 0.85f });
                    }

                    foreach (float a in new[] { -0.9f, 0f, 0.9f })
                    {
                        Vector2 q = p + (new Vector2(Mathf.Sin(a), -Mathf.Cos(a)) * 0.04f) + new Vector2(0f, ready ? -0.02f : 0f);
                        k.Thing("turnip leaf", Oval(q, 0.026f, 0.042f, a, 9), a == 0f ? light : leaf, 0.45f);
                    }
                }

                break;
            case Goods.Beans:
                // Canes up each drill, the leaves climbing them; ready, the leaves yellowing and the pods hanging.
                var canes = new List<Vector2>();
                for (int i = 0; i < 4; i++)
                {
                    Vector2 p = at + new Vector2(x0 + (i * span / 3f), y);
                    canes.Add(p + new Vector2(0f, 0.05f));
                    canes.Add(p + new Vector2(0.015f, -0.09f));
                    for (int l = 0; l < 4; l++)
                    {
                        Vector2 q = p + new Vector2((l & 1) == 0 ? -0.024f : 0.028f, -0.07f + (l * 0.035f));
                        k.Thing("bean leaf", Blob(q, 0.036f, 0.028f, 0f, seed + (i * 5) + l, 0.35f, 9), ready && (l & 1) == 0 ? light : leaf, 0.35f);
                    }

                    if (ready)
                    {
                        k.Thing("bean pod", Oval(p + new Vector2(0.035f, -0.03f), 0.012f, 0.036f, 0.25f, 7), crop, 0.6f);
                        k.Thing("bean pod", Oval(p + new Vector2(-0.03f, 0.005f), 0.012f, 0.034f, -0.2f, 7), crop, 0.6f);
                    }
                }

                k.Strokes("bean canes", canes, TimberDark, width: 1.8f);
                break;
            default:
                for (int i = 0; i < 4; i++)
                {
                    k.Fill("garden plant", Oval(at + new Vector2(x0 + (i * span / 3f), y), 0.04f, 0.035f, 0f, 8), ready ? crop : leaf);
                }

                break;
        }
    }
}
