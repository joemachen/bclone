using Godot;
using Kith.Sim.Core;

namespace Kith.Game;

/// <remarks>
/// ⭐ NOTES RISING FROM PERRIN WHILE THEY PLAY (A553, <c>specs/minstrels-and-bonfire.md §5.1</c>; Joe's Stonebridge notes, 2026-12-20: <i>"when
/// perrin comes to town, while he's playing, we should see musical notes coming out of him - not the full speech bubble, but something
/// visible"</i>). Three painted notes, a quaver and a crotchet by turns, in the minstrel's teal, drift up and away from the lute while
/// they play at the tavern's door: each born at the lute, swaying as it rises, turned a little, faded in and out, a pale wash behind it
/// so it reads on grass, snow or a roof. Born only while a song is sung (<see cref="SongSeconds"/>): in the breath between songs none
/// is born, and the last rise and go. On the people's own clock, as the strum is, so a paused or fast game keeps them in step. The bubble
/// still shows over them while there is a song to choose (D1324), and then the notes rise beside it. ⛔ View only.
/// </remarks>
public partial class VillageMap
{
    /// <summary>The two notes' paintings, 96 pixels square.</summary>
    internal const string MinstrelNoteQuaverAt = "res://textures/people/note_quaver.png", MinstrelNoteCrotchetAt = "res://textures/people/note_crotchet.png";

    /// <summary>How long a note takes from the lute to gone, in seconds on the people's clock.</summary>
    internal const float NoteRiseSeconds = 3.6f;

    /// <summary>How many notes are in the air at once while a song is sung.</summary>
    internal const int NotesAtOnce = 3;

    /// <summary>A note's size against a person's height.</summary>
    internal const float NoteSize = 0.44f;

    private static readonly Color NoteWash = new("#f6eedc");

    private Texture2D[]? _minstrelNotes;

    /// <summary>Pure: whether a note born at <paramref name="born"/> (the people's clock, seconds) was born in a song and not in the breath after one.</summary>
    internal static bool NoteBornInSong(double born) => born >= 0.0 && born % (SongSeconds + BreathSeconds) < SongSeconds;

    /// <summary>
    /// Pure: note <paramref name="i"/>'s share of its rise at <paramref name="clock"/> (0 at the lute, 1 gone), and when it was born —
    /// the notes spaced evenly through a rise.
    /// </summary>
    internal static (float Risen, double Born) NoteAt(int i, double clock)
    {
        double t = ((clock / NoteRiseSeconds) + (i / (double)NotesAtOnce)) % 1.0;
        return ((float)t, clock - (t * NoteRiseSeconds));
    }

    /// <summary>Pure: how much of a note shows at a share of its rise — in over its first sixth or so, out over its last third.</summary>
    internal static float NoteShows(float risen) => Mathf.Clamp(risen / 0.15f, 0f, 1f) * Mathf.Clamp((1f - risen) / 0.35f, 0f, 1f);

    /// <summary>The notes over the minstrel at the tavern's door, while they play — drawn over the people, under the bubble.</summary>
    private void DrawTheMinstrelsNotes(SimWorld world)
    {
        if (!PaintsPeople || TheMinstrelsHold(world.Minstrel?.Visit, walking: false) != FigureHold.Play || WhereTheMinstrelIs(world) is not Vector2 at)
        {
            return;
        }

        _minstrelNotes ??= TheNotesPainted();
        if (_minstrelNotes.Length == 0)
        {
            return;
        }

        float pp = PersonPixels, size = Mathf.Max(9f, pp * NoteSize);
        // While the bubble is up over their head (a song to choose), the notes rise beside it, not behind it.
        float beside = TheMinstrelsBubble(world) is null ? 0f : GreetingBubblePixels * 0.45f;
        Vector2 lute = ToScreen(at) + new Vector2((pp * 0.10f) + beside, -pp * 0.42f);
        for (int i = 0; i < NotesAtOnce; i++)
        {
            (float t, double born) = NoteAt(i, _peopleClock);
            if (!NoteBornInSong(born))
            {
                continue;
            }

            float shows = NoteShows(t);
            float sway = Mathf.Sin(((t * 2.2f) + i) * Mathf.Pi) * pp * 0.12f;
            float s = size * (0.85f + (0.25f * t));
            Vector2 centre = lute + new Vector2((pp * 0.16f) + (t * pp * 0.30f) + sway, -t * pp * 1.25f);
            DrawSetTransform(centre, Mathf.Sin(((t * 3f) + i) * Mathf.Pi) * 0.25f, Vector2.One);
            DrawCircle(Vector2.Zero, s * 0.40f, Lifted(NoteWash with { A = 0.30f * shows }, PeopleLift));
            DrawCircle(Vector2.Zero, s * 0.30f, Lifted(NoteWash with { A = 0.35f * shows }, PeopleLift));
            DrawTextureRect(_minstrelNotes[i % 2], new Rect2(-s / 2f, -s / 2f, s, s), tile: false, modulate: PersonTint(shows));
            DrawSetTransformMatrix(Transform2D.Identity);
        }
    }

    /// <summary>The quaver and the crotchet, with mipmaps for the small sizes they are drawn at; none if either is missing.</summary>
    private static Texture2D[] TheNotesPainted()
    {
        var notes = new Texture2D[2];
        string[] at = { MinstrelNoteQuaverAt, MinstrelNoteCrotchetAt };
        for (int i = 0; i < 2; i++)
        {
            if (!ResourceLoader.Exists(at[i]) || GD.Load<Texture2D>(at[i])?.GetImage() is not Image image)
            {
                GD.PushError($"minstrel: the note {at[i]} is missing; no notes are drawn");
                return System.Array.Empty<Texture2D>();
            }

            if (image.IsCompressed())
            {
                image.Decompress();
            }

            if (!image.HasMipmaps())
            {
                image.GenerateMipmaps();
            }

            notes[i] = new CanvasTexture { DiffuseTexture = ImageTexture.CreateFromImage(image), TextureFilter = TextureFilterEnum.LinearWithMipmaps };
        }

        return notes;
    }

    /// <summary>For the probe: the notes' paintings as the map draws them.</summary>
    internal Texture2D[] TheNotesForTheProbe() => _minstrelNotes ??= TheNotesPainted();
}
