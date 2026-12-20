using Godot;
using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

public partial class Main
{
    /// <summary>The painted part for each thing a figure on the map may have on its head, written out here and not read from the painter; null for a bare head.</summary>
    private static readonly Dictionary<PersonPainter.Head, string?> PaintedOnTheHead = new()
    {
        [PersonPainter.Head.Bare] = null, [PersonPainter.Head.Coif] = "coif_front", [PersonPainter.Head.CoifCap] = "coifcap", [PersonPainter.Head.Liripipe] = "hood_front",
        [PersonPainter.Head.Kerchief] = "kerchief", [PersonPainter.Head.RedCap] = "redcap", [PersonPainter.Head.Straw] = "straw", [PersonPainter.Head.Bucket] = "hat",
        [PersonPainter.Head.Felt] = "hat_felt", [PersonPainter.Head.Chaperon] = "chaperon", [PersonPainter.Head.Scholar] = "scholar", [PersonPainter.Head.Veiled] = "veilhat",
    };

    /// <summary>
    /// <c>villager portraits:</c> (A548, <c>specs/villager-portraits.md</c>) — every portrait a villager may have, of every trade and age,
    /// asks only for parts that are there, and no part ships unused; each is dressed as its person's figure on the map is; the same
    /// person's is the same made again from nothing, and another when they are older or change trade; the darkest old face stands off the
    /// edge of its hood; the dead's is as solid and duller; one is made once, however often the windows are refreshed; and the card, the
    /// page and its tree show the right one, each face clear of the name under it.
    /// </summary>
    private string TheVillagersHaveTheirPortraits()
    {
        SimWorld world = _loop.World;
        var faults = new List<string>();
        void Want(bool so, string fault)
        {
            if (!so)
            {
                faults.Add(fault);
            }
        }

        try
        {
            // ── what each is made of
            const int people = 240;
            var asked = new HashSet<string>(StringComparer.Ordinal) { "frame", "frame_line", "frame_face", "frame_face_line" };
            var looks = new HashSet<string>(StringComparer.Ordinal);
            List<JobKind?> trades = Enum.GetValues<JobKind>().Select(t => (JobKind?)t).Append(null).ToList();
            int strays = 0;
            string stray = string.Empty;
            foreach (JobKind? trade in trades)
            {
                foreach (LifeStage stage in Enum.GetValues<LifeStage>())
                {
                    for (int id = 1; id <= people; id++)
                    {
                        var key = new PortraitKey(id, stage, trade, id % SkinTones.Count);
                        PortraitPainter.Recipe r = PortraitPainter.RecipeOf(key);
                        List<PortraitPainter.Laid> all = r.Body.Concat(r.Head).Concat(r.Arms).ToList();
                        asked.UnionWith(all.Select(l => l.Part));
                        PersonPainter.Dress d = PersonPainter.DressOf(new FigureKey(id, stage, trade, FigurePose.Front, false, FigureHold.None, false, false, null, false, false, false, Skin: key.Skin));
                        string? on = PaintedOnTheHead[d.Head];
                        bool Has(string part) => all.Exists(l => l.Part.StartsWith(part, StringComparison.Ordinal));
                        bool right = all.Exists(l => l.Part.StartsWith("face_", StringComparison.Ordinal) && l.Tint == d.Skin)
                            && all.Exists(l => l.Part.StartsWith("hand", StringComparison.Ordinal) && l.Tint == d.Skin)
                            && all.Exists(l => l.Part.StartsWith("gown", StringComparison.Ordinal) && Near(l.Tint, d.Gown))
                            && all.Exists(l => l.Part.StartsWith("arm", StringComparison.Ordinal) && Near(l.Tint, d.Sleeve))
                            && (on is null ? all.Exists(l => l.Part.StartsWith("hair_front", StringComparison.Ordinal) || l.Part == "hair_child") : Has(on))
                            && PaintedOnTheHead.Values.OfType<string>().Where(o => o != on && !(on == "coifcap" && o == "coif_front")).All(o => !all.Exists(l => l.Part == o || l.Part.StartsWith(o + "_", StringComparison.Ordinal) && o == "hood_front"))
                            && Has("apron") == d.Apron.HasValue && Has("stole") == d.Stoled && Has("cloth") == d.Cloth
                            && (d.Tool == PersonPainter.Tool.None) == !all.Exists(l => l.Part is "mallet" || Enum.GetNames<PersonPainter.Tool>().Any(t => l.Part == t.ToLowerInvariant()));
                        if (!right)
                        {
                            strays++;
                            stray = $"{stage} {trade} {id} ({d.Head}, {d.Tool}): {string.Join(" ", all.Select(l => l.Part))}";
                        }

                        if (trade is null && stage == LifeStage.Adult)
                        {
                            looks.Add(string.Join(" ", r.Head.Select(l => l.Part)));
                        }
                    }
                }
            }

            Want(strays == 0, $"{strays} portraits are not dressed as their figures are, as {stray}");
            const string at = "res://textures/people/portrait/";
            string[] missing = asked.Where(p => !ResourceLoader.Exists($"{at}{p}.png")).Order(StringComparer.Ordinal).ToArray();
            Want(missing.Length == 0, $"no painting of {string.Join(", ", missing)}");
            string[] unused = DirAccess.GetFilesAt(at).Where(f => f.EndsWith(".png", StringComparison.Ordinal)).Select(f => f[..^4]).Where(p => !asked.Contains(p)).ToArray();
            Want(unused.Length == 0, $"shipped and never used: {string.Join(", ", unused)}");
            Want(looks.Count >= 60, $"{people} labourers have only {looks.Count} faces and heads of hair between them");

            // ── the edge of the hood against the darkest old faces: a lining no lighter than the face loses it
            float nearest = 255f;
            for (int id = 1; id <= people; id++)
            {
                foreach (int skin in new[] { SkinTones.Count - 2, SkinTones.Count - 1 })
                {
                    PortraitPainter.Recipe r = PortraitPainter.RecipeOf(new PortraitKey(id, LifeStage.Elder, null, skin));
                    float Light(string part) => r.Head.Find(l => l.Part.StartsWith(part, StringComparison.Ordinal)).Tint is PersonPainter.Rgb c ? (0.299f * c.R) + (0.587f * c.G) + (0.114f * c.B) : 0f;
                    nearest = Mathf.Min(nearest, Light("lining") - Light("face_"));
                }
            }

            Want(nearest > 70f, $"an old face of the two darkest tones is within {nearest:F0} of its hood's lining (want over 70 of 255)");

            // ── the same person, the same portrait; older, or in another trade, another; dead, as solid and duller
            static byte[] Made(PortraitKey key) => new PortraitPainter(VillagerPortraits.ReadPart).Paint(key).Rgba;
            var someone = new PortraitKey(37, LifeStage.Adult, JobKind.Farmer, 6);
            byte[] first = Made(someone);
            Want(first.AsSpan().SequenceEqual(Made(someone)), "one person's portrait, made twice, is two pictures");
            Want(!first.AsSpan().SequenceEqual(Made(someone with { Stage = LifeStage.Elder })), "an elder's portrait is the one they had before");
            Want(!first.AsSpan().SequenceEqual(Made(someone with { Trade = JobKind.Smith })), "a farmer turned smith has the same portrait");
            byte[] gone = Made(someone with { Gone = true });
            (float was, float now, bool solid) = (0f, 0f, true);
            for (int o = 0; o < first.Length; o += 4)
            {
                was += Math.Max(first[o], Math.Max(first[o + 1], first[o + 2])) - Math.Min(first[o], Math.Min(first[o + 1], first[o + 2]));
                now += Math.Max(gone[o], Math.Max(gone[o + 1], gone[o + 2])) - Math.Min(gone[o], Math.Min(gone[o + 1], gone[o + 2]));
                solid &= first[o + 3] == gone[o + 3];
            }

            Want(solid && now < was * 0.55f, $"the dead's portrait keeps {now / was:P0} of its colour{(solid ? string.Empty : ", and is see-through")}");

            // ── in the windows
            Villager living = world.Villagers.FirstOrDefault(v => v.Alive) ?? world.Villagers[0];
            OpenCard(new CardSubject(CardKind.Villager, living.Id));
            Card card = _selectedCard!;
            RefreshCards(world);
            Texture2D want = VillagerPortraits.Of(_map.PortraitKeyOf(world, living));
            Want(card.Likeness.IsVisibleInTree() && ReferenceEquals(card.Likeness.Texture, want), $"{living.FullName}'s card does not show their portrait");
            OpenThePersonPage(living.Id);
            PersonPage page = _personPage!;
            Want(page.Portrait.Visible && ReferenceEquals(page.Portrait.Texture, want), $"{living.FullName}'s page does not show their portrait");
            Want(ReferenceEquals(page.Tree.PortraitOf(living.Id), VillagerPortraits.Of(_map.PortraitKeyOf(world, living, close: true))), $"{living.FullName} has not their face in their own tree");
            Want(page.Tree.FacesClearOfNames, "a face in the tree comes down onto the name under it");
            int made = VillagerPortraits.Painted;
            for (int again = 0; again < 3; again++)
            {
                RefreshCards(world);
                page.WrittenOnDay = ulong.MaxValue;
                RefreshThePersonPage(world);
            }

            Want(VillagerPortraits.Painted == made, $"refreshing the card and the page thrice made {VillagerPortraits.Painted - made} portraits again");
            page.Panel.Visible = false;
            CloseCard(card);

            // ── the cost, and the bound: one more than are kept, the oldest let go
            ulong from = Time.GetTicksUsec();
            for (int id = 1; id <= VillagerPortraits.PortraitsKept + 1; id++)
            {
                VillagerPortraits.Of(new PortraitKey(-id, LifeStage.Adult, trades[id % trades.Count], id % SkinTones.Count));
            }

            float each = (Time.GetTicksUsec() - from) / 1000f / (VillagerPortraits.PortraitsKept + 1);
            from = Time.GetTicksUsec();
            for (int id = 1; id <= 14; id++)
            {
                VillagerPortraits.Of(new PortraitKey(-id, LifeStage.Adult, trades[id % trades.Count], id % SkinTones.Count, Close: true));
            }

            float faces = (Time.GetTicksUsec() - from) / 1000f;
            Want(VillagerPortraits.Kept <= VillagerPortraits.PortraitsKept + VillagerPortraits.FacesKept && VillagerPortraits.KeptWhole == VillagerPortraits.PortraitsKept,
                $"{VillagerPortraits.KeptWhole} portraits are kept (want {VillagerPortraits.PortraitsKept})");
            Want(VillagerPortraits.Missing.Count == 0, $"asked for and not found: {string.Join(", ", VillagerPortraits.Missing)}");

            return faults.Count == 0
                ? $"[widths] villager portraits: ✅ {trades.Count - 1} trades and none, at every age, {people} people each: dressed as their figures on the map, every one of {asked.Count} paintings there and used; {looks.Count} faces and heads of hair among {people} bareheaded or capped; the darkest old faces {nearest:F0} of 255 off their hoods' linings; the same made twice, another when older or in another trade; the dead's {now / was:P0} of its colour; on the card, the page and its tree, none made again by a refresh; {each:F1} ms each, a family of 14 faces {faces:F0} ms"
                : $"[widths] villager portraits: ⛔ {string.Join("; ", faults)}";
        }
        catch (Exception e)
        {
            GD.PushError($"[Kith] the villagers' portraits probe threw: {e}");
            return $"[widths] villager portraits: ⛔ threw {e.GetType().Name}: {e.Message}";
        }

        static bool Near(PersonPainter.Rgb? tint, PersonPainter.Rgb of) =>
            tint is PersonPainter.Rgb t && Math.Abs(t.R - of.R) + Math.Abs(t.G - of.G) + Math.Abs(t.B - of.B) <= 50;
    }
}
