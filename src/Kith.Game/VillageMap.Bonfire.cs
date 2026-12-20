using Godot;
using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

/// <remarks>
/// ⭐ THE MIDWINTER FIRE, PAINTED (A537, `specs/minstrels-and-bonfire.md §4.1`; Joe: <i>"Yes, paint them"</i>, then <i>"paint in photoshop and
/// use the watercolor style"</i>, <i>"the medieval watercolor style"</i>). A stack of logs on open ground with the manuscripts' curling flames through it; the light round it,
/// faint by day and strong by night; the scorched ring it leaves until the spring.
/// <para>
/// ⭐ <b>It burns down over its ten nights</b>: the stack tall on the first, settled and charred by the middle, a low heap of embers on the last,
/// the flames sinking with it. Every part is a weight from a pure function (<see cref="BonfireLookOf"/>), so nothing changes at a stroke.
/// </para>
/// <para>
/// <b>Where each part goes.</b> The ring lies with the ground, under the buildings, so whatever is built there covers it. The light is laid
/// over the snow and under the people. The stack and its flames stand among the people, back to front as they do, so whoever is north of the
/// fire stands behind it. ⛔ View only, and nothing rebuilt a frame: the paintings are loaded once and drawn as they are.
/// </para>
/// </remarks>
public partial class VillageMap
{
    /// <summary>Where the fire's paintings live (A537).</summary>
    internal const string BonfirePaintingsAt = "res://textures/buildings/bonfire/";

    /// <summary>The flames' sheet: sixteen frames, four by four, a loop with no seam.</summary>
    internal const int BonfireFrames = 16, BonfireAcross = 4;

    /// <summary>Frames a second, on the people's clock: still while the village is paused, never hurried past half as fast again.</summary>
    internal const double BonfireFramesASecond = 9.0;

    /// <summary>How the fire looks at a moment: the stack's two younger ages over the heap of embers (each an alpha), the flames' height in
    /// tiles, how strong its light is, and the ring with the unburned ends lying in it, once it is out.</summary>
    internal readonly record struct BonfireLook(float Stack, float Settled, float High, float Light, float Out);

    /// <summary>
    /// ⭐ Pure: the fire <paramref name="days"/> after it was lit, of the <paramref name="nights"/> it burns. It catches in a quarter of a day;
    /// the stack settles in the third of its nights and falls in to embers in the seventh of ten; the flames go from a person and a half
    /// tall to under one; over the last half day it dies to nothing. The light keeps two thirds of itself to the last night: it is the old
    /// people's fire as much on the tenth as on the first.
    /// </summary>
    internal static BonfireLook BonfireLookOf(float days, int nights)
    {
        float through = Mathf.Clamp(days / nights, 0f, 1f);
        float caught = FireRamp(days, 0f, 0.25f), left = 1f - FireRamp(days, nights - 0.5f, nights);
        float settled = FireRamp(through, 0.22f, 0.36f), embers = FireRamp(through, 0.58f, 0.74f);
        float high = Mathf.Lerp(Mathf.Lerp(1.32f, 1.02f, settled), 0.62f, embers) * (0.25f + (0.75f * caught)) * left;
        return new BonfireLook(1f - settled, 1f - embers, high, caught * left * Mathf.Lerp(1f, 0.68f, through), 1f - left);
    }

    /// <summary>Pure: how much of the ring is left, by the winter's day — all of it until the last three days, gone as the spring comes.</summary>
    internal static float BonfireRingLeft(float dayOfWinter, int daysInWinter) => 1f - FireRamp(dayOfWinter, daysInWinter - 3f, daysInWinter);

    private readonly Dictionary<string, Texture2D?> _bonfirePaintings = new();

    /// <summary>One of the fire's paintings (<c>pile_0</c>, <c>ring</c>, <c>flames</c>), loaded once.</summary>
    internal Texture2D? BonfirePainting(string name)
    {
        if (!_bonfirePaintings.TryGetValue(name, out Texture2D? painting))
        {
            string path = BonfirePaintingsAt + name + ".png";
            painting = ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null;
            if (painting is null)
            {
                GD.PushError($"bonfire: the painting {path} is missing");
            }

            _bonfirePaintings[name] = painting;
        }

        return painting;
    }

    /// <summary>The winter's day as the view has it, the part of a day gone by with it: 0 at the first hour of winter.</summary>
    private float DayOfTheSeason(SimWorld world) =>
        (float)(((world.Tick % (ulong)world.Config.TicksPerSeason) + (double)_alpha) / world.Config.TicksPerDay);

    /// <summary>How the fire looks now, or null when there is none burning.</summary>
    private BonfireLook? TheBonfireNow(SimWorld world) =>
        world.TheMidwinterFireBurns ? BonfireLookOf(DayOfTheSeason(world) - (world.FirstFireDay - 1), world.Config.MidwinterFireNights) : null;

    /// <summary>The fire's tile, in pixels: the map's, or larger once the people are held at their smallest — it keeps its size beside them.</summary>
    private float BonfireTile => PaintsPeople ? PersonPixels / PersonTiles : _pixelsPerTile;

    /// <summary>The ring on the ground (two tiles across, seen from above): from the first night until the spring.</summary>
    private void DrawTheBonfiresRing()
    {
        SimWorld world = _world!;
        if (!world.TheFiresRingShows || world.MidwinterFire!.PutOut)
        {
            return; // put out early, the ground is a building site's
        }

        float day = DayOfTheSeason(world), nights = world.FirstFireDay - 1 + world.Config.MidwinterFireNights;
        BonfireLook look = TheBonfireNow(world) ?? new BonfireLook(0f, 0f, 0f, 0f, 1f);
        float shown = BonfireRingLeft(day, world.Config.DaysPerSeason) * FireRamp(day, world.FirstFireDay - 1, world.FirstFireDay);
        Vector2 half = new(_pixelsPerTile, _pixelsPerTile), at = ToScreen(new Vector2(world.MidwinterFire.At.X, world.MidwinterFire.At.Y));
        var rect = new Rect2(at - half, half * 2f);
        if (look.Out < 1f && BonfirePainting("ring") is Texture2D ring)
        {
            DrawTextureRect(ring, rect, tile: false, modulate: Colors.White with { A = shown });
        }

        if (look.Out > 0f && day >= nights - 1f && BonfirePainting("ring_out") is Texture2D cold)
        {
            DrawTextureRect(cold, rect, tile: false, modulate: Colors.White with { A = shown * look.Out });
        }
    }

    /// <summary>The light on the ground round the fire: faint by day, strong by night, under whoever stands in it.</summary>
    private void DrawTheBonfiresLight()
    {
        if (TheBonfireNow(_world!) is not BonfireLook look)
        {
            return;
        }

        float r = 3.4f * _pixelsPerTile;
        GridPos tile = _world!.MidwinterFire!.At;
        Vector2 at = ToScreen(new Vector2(tile.X, tile.Y));
        DrawTextureRect(ThePool(), new Rect2(at - new Vector2(r, r), new Vector2(r, r) * 2f), tile: false,
            modulate: Lifted(FireLight, 1f) with { A = (0.16f + (0.60f * _nightLevel)) * look.Light });
        if (!PaintsPeople)
        {
            DrawTheBonfire(); // dots, not people: nobody to stand behind it
        }
    }

    /// <summary>The stack, and the flames behind and through it, standing on the fire's tile.</summary>
    private void DrawTheBonfire()
    {
        if (TheBonfireNow(_world!) is not BonfireLook look)
        {
            return;
        }

        float t = BonfireTile;
        GridPos tile = _world!.MidwinterFire!.At;
        Vector2 foot = ToScreen(new Vector2(tile.X, tile.Y)) + new Vector2(0f, 0.12f * t);
        Color lit = Lifted(Colors.White, 1f), wood = Lifted(Colors.White, 0.8f); // its own light: it never goes dark with the night

        // The stack's foot is at (96, 136) of 192 × 160, 160 px a tile. The older age under the younger, which thins away over it.
        var pile = new Rect2(foot - (new Vector2(0.6f, 0.85f) * t), new Vector2(1.2f, 1f) * t);
        float low = (1f - look.Settled) * 0.10f * t;
        DrawTheBonfiresFlames(foot + new Vector2(0f, low - (0.10f * t)), look.High, 1f, 0, lit);
        if (look.Settled < 1f)
        {
            DrawThePile("pile_2", 1f);
        }

        if (look.Stack < 1f && look.Settled > 0f)
        {
            DrawThePile("pile_1", look.Settled);
        }

        if (look.Stack > 0f)
        {
            DrawThePile("pile_0", look.Stack);
        }

        DrawTheBonfiresFlames(foot + new Vector2(0f, low - (0.06f * t)), look.High * 0.52f, 1.12f, 7, lit);

        void DrawThePile(string name, float alpha)
        {
            if (BonfirePainting(name) is Texture2D painting)
            {
                DrawTextureRect(painting, pile, tile: false, modulate: wood with { A = alpha });
            }
        }
    }

    /// <summary>One frame of the loop, its foot at <paramref name="foot"/>, <paramref name="high"/> tiles tall — never thinner than it is wide by much.</summary>
    private void DrawTheBonfiresFlames(Vector2 foot, float high, float broad, int ahead, Color lit)
    {
        if (high <= 0.02f || BonfirePainting("flames") is not Texture2D sheet)
        {
            return;
        }

        int frame = BonfireFrameAt(_peopleClock, ahead);
        Vector2 cell = sheet.GetSize() / BonfireAcross;
        Vector2 size = new Vector2((0.30f + (0.60f * high)) * broad, high) * BonfireTile;
        DrawTextureRectRegion(sheet, new Rect2(foot - new Vector2(size.X / 2f, size.Y * 0.96f), size),
            new Rect2(new Vector2(frame % BonfireAcross, frame / BonfireAcross) * cell, cell), lit);
    }

    /// <summary>Pure: which frame of the loop is drawn, the flames in front <paramref name="ahead"/> of those behind.</summary>
    internal static int BonfireFrameAt(double clock, int ahead) => (int)(((long)System.Math.Floor(clock * BonfireFramesASecond) + ahead) % BonfireFrames);
}
