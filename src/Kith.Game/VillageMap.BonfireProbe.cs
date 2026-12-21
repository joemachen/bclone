using Godot;
using Kith.Sim.World;

namespace Kith.Game;

/// <summary>The painted half of the probe's <c>fire and minstrel:</c> line (A537, <c>minstrels-and-bonfire.md §4.1, §5.1</c>).</summary>
public partial class VillageMap
{
    /// <summary>
    /// Every expectation from the spec, never read back from the code: the paintings and their sizes, with mipmaps; the fire caught by a
    /// quarter of a day, its stack whole on the second night, settled by the fifth, embers from the ninth, out at the tenth's end — and no
    /// part moving more than a twelfth in a fortieth of a day; the ring whole until winter's last three days and gone at its end; every frame
    /// of the loop reached in turn; the minstrel's ten poses cut out, the two from the side mirrored, each standing on the villagers'
    /// feet; the four of the playing drawn at the door and nowhere else. ⚠️ Nothing is drawn headless (D340): the look is the renders'.
    /// </summary>
    internal List<string> TheBonfireAndTheMinstrelArePainted()
    {
        var faults = new List<string>();
        foreach ((string name, int w, int h) in new[]
        {
            ("pile_0", 192, 160), ("pile_1", 192, 160), ("pile_2", 192, 160), ("flames", 640, 768), ("ring", 256, 256), ("ring_out", 256, 256),
        })
        {
            if (BonfirePainting(name) is not Texture2D painting || painting.GetWidth() != w || painting.GetHeight() != h
                || painting.GetImage() is not Image { } image || !image.HasMipmaps())
            {
                faults.Add($"the fire's painting {name} is missing, not {w} × {h}, or has no mipmaps");
            }
        }

        BonfireLook early = BonfireLookOf(0.3f, 10), second = BonfireLookOf(1.5f, 10), fifth = BonfireLookOf(4.5f, 10), ninth = BonfireLookOf(8.5f, 10), end = BonfireLookOf(10f, 10);
        if (BonfireLookOf(0f, 10).Light != 0f || early.Light < 0.95f || second.Stack != 1f || fifth.Stack != 0f || fifth.Settled != 1f || ninth.Settled != 0f)
        {
            faults.Add($"the fire's ages are off: {early} / {second} / {fifth} / {ninth}");
        }

        if (second.High <= fifth.High || fifth.High <= ninth.High || ninth.High < 0.5f || ninth.Light < 0.6f || end.High != 0f || end.Light != 0f || end.Out != 1f)
        {
            faults.Add($"the flames do not sink night by night, or do not end: {second.High:F2}, {fifth.High:F2}, {ninth.High:F2}, {end}");
        }

        float worst = 0f;
        BonfireLook was = BonfireLookOf(0f, 10);
        for (int i = 1; i <= 400; i++)
        {
            BonfireLook now = BonfireLookOf(i / 40f, 10);
            worst = new[] { worst, Mathf.Abs(now.Stack - was.Stack), Mathf.Abs(now.Settled - was.Settled), Mathf.Abs(now.High - was.High) / 1.4f, Mathf.Abs(now.Light - was.Light), Mathf.Abs(now.Out - was.Out) }.Max();
            was = now;
        }

        if (worst > 0.16f)
        {
            faults.Add($"a part of the fire jumps by {worst:F2} in a fortieth of a day");
        }

        if (BonfireRingLeft(10f, 30) != 1f || BonfireRingLeft(27f, 30) != 1f || BonfireRingLeft(28.5f, 30) is < 0.4f or > 0.6f || BonfireRingLeft(30f, 30) != 0f)
        {
            faults.Add("the ring is not whole until winter's last three days, or not gone by the spring");
        }

        if (Enumerable.Range(0, 64).Select(i => BonfireFrameAt((i + 0.5) / BonfireFramesASecond, 0)).Distinct().Count() != 16 || BonfireFrameAt(0.01, 7) != 7)
        {
            faults.Add("the flames' loop does not show its sixteen frames");
        }

        PersonCache?[] poses = CutOutTheMinstrel();
        if (poses.Length != 12 || poses.Any(p => p is null || p.Figure.FeetY != PersonPainter.FeetFromTop * PersonPainter.BakeHeight || p.Figure.Width != 109 || p.Figure.Height != 100))
        {
            faults.Add($"the minstrel's sheet cuts into {poses.Length} poses, not twelve on the villagers' feet");
        }

        FigureKey door = new(MinstrelFigureId, LifeStage.Adult, null, FigurePose.Front, false, FigureHold.Play, false, false, null, false, false, false);
        FigureKey road = door with { Hold = FigureHold.None, Walking = true };
        int[] playing = Enumerable.Range(0, 28 * 20).Select(i => MinstrelPoseOf(door with { Beat = MotionOf(door, false, 0f, i / 20.0, true).Beat })).Distinct().OrderBy(p => p).ToArray();
        int[] walking = new[] { FigurePose.Front, FigurePose.Back, FigurePose.Side }.SelectMany(p => new[] { 0, 1 }.Select(b => MinstrelPoseOf(road with { Pose = p, Beat = b }))).ToArray();
        if (!playing.SequenceEqual(new[] { 6, 7, 8, 9 }) || !walking.SequenceEqual(new[] { 0, 1, 2, 3, 4, 5 }) || MinstrelPoseOf(road with { Walking = false }) != 1)
        {
            faults.Add($"the minstrel plays in poses {string.Join(",", playing)} and walks in {string.Join(",", walking)}");
        }

        var coming = new MinstrelVisit { InSide = 0, Stand = default, Tavern = 0 };
        var there = new MinstrelVisit { InSide = 0, Stand = default, Tavern = 0, Arrived = true };
        var going = new MinstrelVisit { InSide = 0, Stand = default, Tavern = 0, Arrived = true, Leaving = true };
        if (TheMinstrelsHold(there, false) != FigureHold.Play || TheMinstrelsHold(there, true) != FigureHold.None || TheMinstrelsHold(coming, false) != FigureHold.None
            || TheMinstrelsHold(going, false) != FigureHold.None || TheMinstrelsHold(null, false) != FigureHold.None)
        {
            faults.Add("the minstrel plays on the road, or not at the door");
        }

        if (MinstrelBeatAt(25.0) != 0 || MinstrelBeatAt(27.9) != 0 || ReferenceEquals(TheMinstrelPainted(road with { Pose = FigurePose.Side }), TheMinstrelPainted(road with { Pose = FigurePose.Side, Flip = true })))
        {
            faults.Add("the minstrel has no breath between songs, or walks left as they walk right");
        }

        // §5.1 (A553): the notes painted, 96 square with mipmaps; born only in a song, none in the breath; three in the air, in and out.
        Texture2D[] notes = TheNotesForTheProbe();
        if (notes.Length != 2 || notes.Any(n => (n as CanvasTexture)?.DiffuseTexture is not Texture2D d || d.GetWidth() != 96 || d.GetHeight() != 96
            || d.GetImage() is not Image { } i || !i.HasMipmaps()))
        {
            faults.Add("the minstrel's notes are missing, not 96 square, or have no mipmaps");
        }

        if (!NoteBornInSong(0.5) || !NoteBornInSong(23.9) || NoteBornInSong(24.5) || NoteBornInSong(27.9) || !NoteBornInSong(28.1))
        {
            faults.Add("a note is born in the breath between songs, or none in a song");
        }

        float[] risen = Enumerable.Range(0, NotesAtOnce).Select(n => NoteAt(n, 10.0).Risen).OrderBy(r => r).ToArray();
        if (NotesAtOnce != 3 || Mathf.Abs(risen[1] - risen[0] - (1f / 3f)) > 0.01f || NoteShows(0f) != 0f || NoteShows(1f) != 0f || NoteShows(0.5f) < 0.99f)
        {
            faults.Add("the notes are not three evenly spaced up their rise, or do not fade in and out");
        }

        return faults;
    }
}
