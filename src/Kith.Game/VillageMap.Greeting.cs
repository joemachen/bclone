using Godot;
using Kith.Sim.Core;

namespace Kith.Game;

/// <remarks>
/// ⭐⭐ THE GREETING BUBBLE (A453, Joe's note 6 of his Willowdale play: Tobin and the nomads are hard to see waiting — <i>"a bubble
/// above their heads that the player clicks, like a sick villager's"</i>). Until it, the mark over Tobin at his stand and over each of
/// a band waiting at the camp was the walk-in's chevron, two thin strokes about a sixth of a tile across: lost at any zoom past the
/// closest. Now one bubble, a fixed <see cref="GreetingBubblePixels"/> on screen at every zoom as the sick face is
/// (<see cref="SickFacePixels"/>), bobbing over Tobin's head or over the middle of the band's row, with the painted icon of who it
/// is: the merchant's scales for Tobin, the band's own icon for the band. A click on it greets them as a click on the figures does.
/// <para>
/// Three looks were mocked in the game (<c>specs/caravan-art.md §7</c>): <b>B1 the speech bubble</b> (built, the recommendation),
/// B2 a pinned token, B3 a bubble lettered <i>Hail!</i>. The other two stay behind <see cref="GreetingBubbleLook"/> until Joe picks;
/// the two he does not pick go at his word.
/// </para>
/// <para>View only: it reads <see cref="SimWorld.CarterWaiting"/> and <see cref="SimWorld.BandWaiting"/>; nothing kept, nothing hashed.</para>
/// </remarks>
public partial class VillageMap
{
    /// <summary>The bubble's height on screen, in pixels, at every zoom — the sick face's 30 and a little (it carries an icon).</summary>
    internal const float GreetingBubblePixels = 34f;

    /// <summary>The three looks mocked (A453): B1 a speech bubble, B2 a pinned token, B3 a bubble lettered <i>Hail!</i>.</summary>
    internal enum GreetingLook
    {
        Bubble = 1,
        Token = 2,
        Lettered = 3,
    }

    /// <summary>⏸️ Which look is drawn: B1 until Joe picks (A453). One line to change; the look he leaves goes at his word.</summary>
    internal static GreetingLook GreetingBubbleLook = GreetingLook.Bubble;

    private static readonly Color BubblePaper = new("#f4ecd4"), BubbleInk = new("#3a2a1c"), BubbleRed = new("#a83a2c"), BubbleShadow = new(0.16f, 0.12f, 0.08f, 0.28f);

    private FontFile? _bubbleFont;

    /// <summary>The bubble's bob: a few pixels, on the people's clock, so it holds still while the village is paused.</summary>
    private float BubbleBob => Mathf.Sin((float)_peopleClock * 4f) * 2.5f;

    /// <summary>Where the bubble over Tobin is centred this frame — over his head while he waits at his stand — or null.</summary>
    internal Vector2? TobinsBubble(SimWorld world) =>
        world.CarterWaiting && PoseTobin(world) is TobinsPose pose
            ? pose.Tobin - new Vector2(0f, PersonPixels + (GreetingBubblePixels * 0.75f) + BubbleBob)
            : null;

    /// <summary>
    /// Where the bubble over the band is centred this frame — over the middle of the row as it is drawn, above its highest head —
    /// while it waits, or null. Reads what <see cref="PlaceTheBand"/> placed this frame: the figures, not the road's end, so the
    /// bubble is over the people wherever they stand.
    /// </summary>
    internal Vector2? TheBandsBubble(SimWorld world)
    {
        if (!world.BandWaiting || _bandTiles.Count == 0)
        {
            return null;
        }

        float across = 0f, highest = float.MaxValue;
        foreach (Vector2 tile in _bandTiles.Values)
        {
            Vector2 screen = ToScreen(tile);
            across += screen.X;
            highest = Mathf.Min(highest, screen.Y);
        }

        Vector2 feet = new Vector2(across / _bandTiles.Count, highest) + new Vector2(0f, PersonPixels * PersonPointUp);
        return feet - new Vector2(0f, PersonPixels + (GreetingBubblePixels * 0.75f) + BubbleBob);
    }

    /// <summary>Whether <paramref name="screen"/> is on a bubble centred at <paramref name="centre"/> (its body and a little round it).</summary>
    private static bool OnTheBubble(Vector2? centre, Vector2 screen)
    {
        float reach = GreetingBubblePixels * 0.7f;
        return centre is Vector2 c && c.DistanceSquaredTo(screen) < reach * reach;
    }

    /// <summary>
    /// A bubble's paper, ink and red as drawn: × <see cref="MarkTint"/>, so by night it is as bright as a badge (A644, Joe's <i>"yes"</i> to
    /// brightening it too; until then it went dark with the valley).
    /// </summary>
    internal (Color Paper, Color Ink, Color Red) BubbleInks => (BubblePaper * MarkTint, BubbleInk * MarkTint, BubbleRed * MarkTint);

    /// <summary>Both bubbles, over the people — after the sick faces, so nothing walking past hides them.</summary>
    private void DrawTheGreetingBubbles(SimWorld world)
    {
        if (TobinsBubble(world) is Vector2 tobin)
        {
            DrawTheGreetingBubble(tobin, "trades", "merchant");
        }

        if (TheBandsBubble(world) is Vector2 band)
        {
            DrawTheGreetingBubble(band, "moments", "nomads");
        }

        DrawTheMinstrelsNotes(world); // A553: while they play at the door, under the bubble
        DrawTheMinstrelsBubble(world); // D1324: while there is a song to choose
    }

    /// <summary>
    /// One bubble centred at <paramref name="centre"/>, <see cref="GreetingBubblePixels"/> tall, in the look
    /// <see cref="GreetingBubbleLook"/> says: the paper, the ink edge, a soft shadow to the lower right (the sick face's), and the
    /// painted icon of who waits (<paramref name="set"/>/<paramref name="icon"/>), or the word.
    /// </summary>
    private void DrawTheGreetingBubble(Vector2 centre, string set, string icon)
    {
        float s = GreetingBubblePixels;
        Vector2 shade = new(s * 0.08f, s * 0.10f);
        Texture2D? picture = UiIcons.Find(set, icon);
        (Color paper, Color ink, Color red) = BubbleInks;
        switch (GreetingBubbleLook)
        {
            case GreetingLook.Token:
            {
                // B2: a round token in the neighbour's red, pinned over the head — a paper disc inside it carrying the icon.
                Vector2[] pin = { centre + new Vector2(-s * 0.16f, s * 0.36f), centre + new Vector2(s * 0.16f, s * 0.36f), centre + new Vector2(0f, s * 0.66f) };
                DrawColoredPolygon(pin.Select(p => p + shade).ToArray(), BubbleShadow);
                DrawCircle(centre + shade, s * 0.5f, BubbleShadow);
                DrawColoredPolygon(pin, red);
                DrawPolyline(pin.Append(pin[0]).ToArray(), ink, 1.5f, true);
                DrawCircle(centre, s * 0.5f, red);
                DrawCircle(centre, s * 0.4f, paper);
                DrawArc(centre, s * 0.5f, 0f, Mathf.Tau, 32, ink, 2f, true);
                DrawArc(centre, s * 0.4f, 0f, Mathf.Tau, 32, ink with { A = 0.6f }, 1f, true);
                DrawTheBubblesIcon(picture, centre, s * 0.62f);
                break;
            }

            case GreetingLook.Lettered:
            {
                // B3: the speech bubble, wider, lettered in the heading face (hud.md §12).
                Vector2[] body = SpeechBubble(centre, s * 0.95f, s * 0.48f);
                DrawColoredPolygon(body.Select(p => p + shade).ToArray(), BubbleShadow);
                DrawColoredPolygon(body, paper);
                DrawPolyline(body.Append(body[0]).ToArray(), ink, 2f, true);
                _bubbleFont ??= GD.Load<FontFile>("res://fonts/Metamorphous/Metamorphous-Regular.ttf");
                const string word = "Hail!";
                int size = (int)(s * 0.46f);
                Vector2 wide = _bubbleFont.GetStringSize(word, HorizontalAlignment.Left, -1f, size);
                DrawString(_bubbleFont, centre + new Vector2(-wide.X / 2f, size * 0.36f), word, HorizontalAlignment.Left, -1f, size, ink);
                break;
            }

            default:
            {
                // B1: a speech bubble, its tail down to the head, the icon of who waits inside it.
                Vector2[] body = SpeechBubble(centre, s * 0.62f, s * 0.5f);
                DrawColoredPolygon(body.Select(p => p + shade).ToArray(), BubbleShadow);
                DrawColoredPolygon(body, paper);
                DrawPolyline(body.Append(body[0]).ToArray(), ink, 2f, true);
                DrawTheBubblesIcon(picture, centre + new Vector2(0f, -s * 0.02f), s * 0.74f);
                break;
            }
        }
    }

    /// <summary>The painted icon, <paramref name="side"/> across, centred — nothing if it is missing (the probe names a missing one).</summary>
    private void DrawTheBubblesIcon(Texture2D? picture, Vector2 centre, float side)
    {
        if (picture is not null)
        {
            DrawTextureRect(picture, new Rect2(centre - new Vector2(side / 2f, side / 2f), new Vector2(side, side)), tile: false, modulate: MarkTint);
        }
    }

    /// <summary>
    /// Pure: a speech bubble's outline about <paramref name="centre"/> — an ellipse <paramref name="rx"/> by <paramref name="ry"/>
    /// with a tail from its lower left down to a point under it, one closed polygon with no point twice (A433).
    /// </summary>
    internal static Vector2[] SpeechBubble(Vector2 centre, float rx, float ry)
    {
        // Screen y runs down: angle 90° is the bottom. The tail leaves the ellipse between 100° and 128° and points down-left.
        const int n = 30;
        float from = Mathf.DegToRad(128f), to = Mathf.DegToRad(100f) + Mathf.Tau;
        var points = new List<Vector2> { centre + new Vector2(-rx * 0.42f, ry * 1.62f) };
        for (int i = 0; i <= n; i++)
        {
            float a = Mathf.Lerp(from, to, i / (float)n);
            points.Add(centre + new Vector2(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry));
        }

        return points.ToArray();
    }
}
