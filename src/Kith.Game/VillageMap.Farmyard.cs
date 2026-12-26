using Godot;
using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

/// <remarks>
/// ⭐⭐ 7F'S FARMYARD DRAWN (A505–A506, <c>specs/farmyard-art.md</c>; the request <c>farmyard.md §8</c>, D1248–D1250). Picked under Joe's
/// overnight word (<i>"power through the rest of the content packs with your best judgment"</i>), his to overrule. The pigs, hens and
/// goats were coloured discs; with the watercolour on each is drawn side-on as the cows and sheep are — the pig and the goat as
/// <see cref="BeastLook"/> rows (W10's promise: a kind is a row, not a new painter), the hen a small painter of its own (a bird is not
/// a four-legged frame). ⭐ <b>By age, where the sim tells them apart:</b> a kind slaughtered in autumn keeps its winter stock
/// (<see cref="SimWorld.WinterStock"/>) and every head above it is this year's — born since spring, because the stock is all that
/// wintered and the cull always takes the last head (D1066). So those heads are drawn young: piglets in spring, growers in summer,
/// full grown by the autumn's slaughter; chicks in spring and pullets in summer. ⛔ Where each one stands is untouched — the herd's
/// spots are the sim's (<see cref="SimWorld.HerdHomeTile"/>, D1059). With the watercolour off, 7F's own discs, to the byte.
/// </remarks>
public partial class VillageMap
{
    // ------------------------------------------------------------------ the herdsman's farmyard work (A506)

    /// <summary>
    /// ⭐ Pure: a herdsman's farmyard work, as the sim's own words name it (<see cref="SimWorld.SayTheFarmyardWork"/>, `farmyard.md §4`):
    /// tending a kind that lays in spring or summer is <i>gathering the eggs</i> — drawn feeding the hens; culling a kind slaughtered in
    /// autumn, in autumn or winter, is <i>at the slaughter</i>. Anything else — a cattle barn's cull, a goat's tending — is none.
    /// </summary>
    internal static FarmWork FarmWorkOf(VillagerState state, Season season, AnimalRow? animal, bool milkTaken = false) => animal switch
    {
        // ⭐ 7G (A508, `kitchen-art.md §2.4`): a kind whose laid good is milked, tended in spring or summer while a creamery stands to take
        // it — the card's "the herdsman is milking" — is drawn milking: crouched at the beast with the pail.
        { Lays: not null, LaidWork: not (null or "") } when state == VillagerState.TendingTheHerd && season is Season.Spring or Season.Summer && milkTaken
            => FarmWork.Milking,
        // ⭐ A laid good gathered, not milked (7G: cattle and goats lay milk, `laid_work` "milking") — the hens' feeding alone.
        { Lays: not null, LaidWork: "" } when state == VillagerState.TendingTheHerd && season is Season.Spring or Season.Summer => FarmWork.Hens,
        { SlaughteredInAutumn: true } when state == VillagerState.Culling && season is Season.Fall or Season.Winter => FarmWork.Slaughter,
        _ => FarmWork.None,
    };

    /// <summary>A herdsman's farmyard work now: his barn's kind, the season.</summary>
    private FarmWork FarmWorkAt(SimWorld world, Villager villager) =>
        world.FindWorkplace(villager.WorkplaceId) is { Kind: JobKind.Herdsman } barn
            ? FarmWorkOf(villager.State, world.Clock.Season, world.AnimalOf(barn),
                world.AnimalOf(barn) is { Lays: Goods laid, LaidWork: not (null or "") } && MilkIsTaken(world, laid))
            : FarmWork.None;

    /// <summary>Pure: the phrase the farmyard's work is drawn in — the sower's reach and toss, grain or salt; null for none.</summary>
    /// <remarks>⭐ A508: milking is the herdsman's own phrase at the beast — the two hands drawing down in turn (<see cref="PhraseOf"/>).</remarks>
    internal static (JobKind Trade, VillagerState State)? FarmPhraseOf(FarmWork farm) => farm switch
    {
        FarmWork.None => null,
        FarmWork.Milking => (JobKind.Herdsman, VillagerState.TendingTheHerd),
        _ => (JobKind.Farmer, VillagerState.Sowing),
    };

    // ------------------------------------------------------------------ the beasts (A505)

    /// <summary>The three kinds of 7F, told apart by their row's columns, never their ids (as the stand-in was).</summary>
    internal enum FarmBeast
    {
        None,
        Pig,
        Hen,
        Goat,
    }

    /// <summary>Pure: which of the farmyard's kinds a row is drawn as — a pig is culled for pork, a hen lays, a goat grazes the steep.</summary>
    /// <remarks>⭐ A551: a pig is told by its meat good, not its woods — D1339 lets pigs graze any pasture (Joe: <i>"pigs can graze in
    /// open pastures or woods"</i>), so <c>grazes: Wood</c> is a mod's pannage now, not a pig's mark. Pork is the one column only a pig has.</remarks>
    /// <remarks>⭐ 7G: cattle and goats lay milk now (`laid_work` "milking") — a hen is a kind whose laid good is gathered, not milked.</remarks>
    internal static FarmBeast FarmBeastOf(AnimalRow? animal) => animal switch
    {
        { MeatGood: Goods.Pork } => FarmBeast.Pig,
        { GrazesSteep: true } => FarmBeast.Goat,
        { Lays: not null, LaidWork: "" } => FarmBeast.Hen,
        _ => FarmBeast.None,
    };

    /// <summary>
    /// ⭐ Pure: how grown head <paramref name="head"/> of a herd is drawn (1 is full grown). A kind slaughtered in autumn keeps
    /// <paramref name="stock"/> through winter, so every head from <paramref name="stock"/> on was born this year: half grown in spring,
    /// most of the way in summer, full grown by autumn. A kind kept whole (<paramref name="stock"/> <c>int.MaxValue</c>) is always grown.
    /// </summary>
    internal static float GrownShare(int head, int stock, Season season) => head < stock ? 1f : season switch
    {
        Season.Spring => YoungInSpring,
        Season.Summer => YoungInSummer,
        _ => 1f,
    };

    /// <summary>A piglet's or chick's size in spring, and a grower's or pullet's in summer, as a share of the grown beast.</summary>
    internal const float YoungInSpring = 0.55f, YoungInSummer = 0.8f;

    /// <summary>Under this share a hen is drawn a chick: yellow down, no comb, no tail.</summary>
    internal const float ChickBelow = 0.7f;

    /// <summary>⭐ The pig (A505): pink, round and low on short legs, the snout's disc, a curled tail — one in three dark-spotted.</summary>
    internal static readonly BeastLook Pig = new(0.44f, 0.06f, 0.36f, 0.22f, new Color("#d69a90"), 0f, new Color("#d69a90"), new Color("#b87a72"),
        0.06f, 0.05f, 0.09f, 0.01f, 0f, 1.7f)
    {
        Snout = new Color("#c98a80"),
        CurlTail = new Color("#b87a72"),
    };

    /// <summary>A spotted pig (A505): the pink with a dark patch on its flank.</summary>
    internal static readonly BeastLook SpottedPig = Pig with { Spot = new Color("#3a302a") };

    /// <summary>
    /// ⭐ The goat (A505): lean and long-legged beside the sheep, a smooth coat, horns swept back, a beard, the short tail flicked up — in
    /// white, tan or dark by the head.
    /// </summary>
    internal static readonly BeastLook Goat = new(0.40f, 0.13f, 0.32f, 0.15f, new Color("#9a7048"), 0f, new Color("#9a7048"), new Color("#7a5634"),
        0.045f, 0.035f, 0.045f, -0.10f, -0.7f, 1.0f)
    {
        Horns = new Color("#cdbf9e"),
        Beard = new Color("#3a2e24"),
    };

    private static readonly Color[] GoatCoats = { new("#9a7048"), new("#e8e2d4"), new("#4a3c30") };

    /// <summary>Pure: a goat's coat by its head — tan, white or dark; the legs a shade darker, the beard dark (pale on the dark goat).</summary>
    internal static BeastLook GoatOf(uint seed)
    {
        Color coat = GoatCoats[(seed >> 5) % 3];
        return Goat with { Hide = coat, Face = coat, Legs = coat.Darkened(0.2f), Beard = (seed >> 5) % 3 == 2 ? new Color("#cfc4ad") : Goat.Beard };
    }

    /// <summary>Pure: a pig by its head — one in three spotted.</summary>
    internal static BeastLook PigOf(uint seed) => (seed >> 4) % 3 == 0 ? SpottedPig : Pig;

    /// <summary>Pure: a look drawn smaller, as a young beast (<see cref="GrownShare"/>): the body, legs and head together.</summary>
    internal static BeastLook Young(BeastLook look, float grown) => grown >= 1f ? look : look with
    {
        Len = look.Len * grown, LegH = look.LegH * grown, HeadRx = look.HeadRx * grown, HeadRy = look.HeadRy * grown, NeckW = look.NeckW * grown,
        HeadUp = look.HeadUp * grown,
    };

    private static readonly Color[] HenPlumage = { new("#a0522d"), new("#efe8da"), new("#7a6e64") };
    private static readonly Color HenComb = new("#c0392b"), HenBeak = new("#d8a83a"), ChickDown = new("#f0d468");

    /// <summary>Pure: a hen's plumage by its head — russet, white or speckled grey.</summary>
    internal static Color HenPlumageOf(uint seed) => HenPlumage[(seed >> 5) % 3];

    /// <summary>
    /// A farmyard beast at <paramref name="feet"/> (screen): a pig or a goat from its row, a hen from its own painter; <paramref name="grown"/>
    /// from <see cref="GrownShare"/>.
    /// </summary>
    private void DrawAFarmyardBeast(Vector2 feet, FarmBeast kind, float facing, bool grazing, float step, uint seed, float grown)
    {
        switch (kind)
        {
            case FarmBeast.Pig:
                DrawTheLook(feet, Young(PigOf(seed), grown), facing, grazing, step, seed);
                break;
            case FarmBeast.Goat:
                DrawTheLook(feet, Young(GoatOf(seed), grown), facing, grazing, step, seed);
                break;
            case FarmBeast.Hen:
                DrawAHen(feet, HenPlumageOf(seed), facing, grazing, step, grown);
                break;
        }
    }

    /// <summary>
    /// ⭐ A hen side-on (A505): a plump body on yellow legs, the dark tail fanned up behind, the red comb and wattle, the beak; pecking at
    /// the grass in quick dips while it grazes. Under <see cref="ChickBelow"/> grown, a chick — a ball of yellow down with a small head.
    /// </summary>
    private void DrawAHen(Vector2 feet, Color plumage, float facing, bool grazing, float step, float grown)
    {
        // ⭐ A grown hen painted (A552), and a chick (A639), pecking and stepping as she does.
        if (PaintsPeople && grown < ChickBelow && DrawThePaintedBeast(PaintedChick, feet, facing, PaintedHenPoseOf(grazing, step), SmallGameLength))
        {
            return;
        }

        if (PaintsPeople && grown >= ChickBelow && PaintedHenOf(plumage) is PaintedKind hen
            && DrawThePaintedBeast(hen, feet, facing, PaintedHenPoseOf(grazing, step), SmallGameLength * grown))
        {
            return;
        }

        float u = _pixelsPerTile * Mathf.Max(0.5f, grown);
        bool chick = grown < ChickBelow;
        Color ink = AtNight(BeastInk with { A = 0.75f });
        float line = Mathf.Max(1f, _pixelsPerTile * 0.02f);
        float legH = (chick ? 0.03f : 0.045f) * u;
        float rx = (chick ? 0.05f : 0.075f) * u, ry = (chick ? 0.045f : 0.055f) * u;
        var body = feet + new Vector2(0f, -legH - (ry * 0.8f));
        Color coat = AtNight(chick ? ChickDown : plumage);

        DrawColoredPolygon(Ellipse(feet + new Vector2(0f, u * 0.008f), rx * 1.05f, u * 0.025f, 10), AtNight(new Color(0.16f, 0.12f, 0.08f, 0.22f)));
        float swing = grazing ? 0f : Mathf.Sin(step * Mathf.Tau) * 0.012f * u;
        foreach (float s in new[] { -1f, 1f })
        {
            Vector2 hip = body + new Vector2(s * rx * 0.25f, ry * 0.6f);
            DrawLine(hip, feet + new Vector2((s * rx * 0.25f) + (swing * s), 0f), AtNight(HenBeak), line, true);
        }

        if (!chick)
        {
            // The tail: dark feathers fanned up behind the rump.
            Vector2 rump = body + new Vector2(-rx * 0.75f * facing, -ry * 0.2f);
            Vector2[] tail =
            {
                rump + new Vector2(0.015f * u * facing, ry * 0.4f), rump + new Vector2(-0.045f * u * facing, -0.07f * u),
                rump + new Vector2(-0.015f * u * facing, -0.08f * u), rump + new Vector2(0.025f * u * facing, -0.01f * u),
            };
            DrawColoredPolygon(tail, AtNight(plumage.Darkened(0.55f)));
            DrawPolyline(tail.Append(tail[0]).ToArray(), ink, line, true);
        }

        Vector2[] torso = Ellipse(body, rx, ry, 14);
        DrawColoredPolygon(torso, coat);
        if (!chick)
        {
            DrawColoredPolygon(Ellipse(body + new Vector2(-rx * 0.1f * facing, ry * 0.05f), rx * 0.55f, ry * 0.45f, 10), AtNight(plumage.Darkened(0.18f)));
        }

        DrawPolyline(torso.Append(torso[0]).ToArray(), ink, line, true);

        // The head: up, or down at the grass in quick dips while it grazes (the step's phase, three dips a stride).
        bool down = grazing && Mathf.Sin(step * Mathf.Tau * 3f) > 0f;
        float hr = (chick ? 0.026f : 0.028f) * u;
        Vector2 head = down
            ? feet + new Vector2((rx + (0.015f * u)) * facing, -0.02f * u)
            : body + new Vector2(rx * 0.8f * facing, -ry - (0.025f * u));
        if (!down)
        {
            DrawLine(body + new Vector2(rx * 0.6f * facing, -ry * 0.4f), head, coat, hr * 1.2f, true);
        }

        Vector2[] skull = Ellipse(head, hr, hr * 0.9f, 10);
        DrawColoredPolygon(skull, coat);
        DrawPolyline(skull.Append(skull[0]).ToArray(), ink, line, true);
        Vector2 tip = head + new Vector2(hr * 1.9f * facing, hr * 0.25f);
        DrawColoredPolygon(new[] { head + new Vector2(hr * 0.8f * facing, -hr * 0.25f), tip, head + new Vector2(hr * 0.8f * facing, hr * 0.45f) }, AtNight(HenBeak));
        if (!chick)
        {
            Vector2 crown = head + new Vector2(0f, -hr * 0.85f);
            DrawColoredPolygon(Ellipse(crown, hr * 0.6f, hr * 0.45f, 8), AtNight(HenComb));
            DrawColoredPolygon(Ellipse(head + new Vector2(hr * 0.7f * facing, hr * 0.95f), hr * 0.28f, hr * 0.4f, 6), AtNight(HenComb));
        }
    }
}
