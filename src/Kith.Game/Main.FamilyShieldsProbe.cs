using Godot;
using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

/// <remarks>
/// The probe's <c>family shields:</c> line (D1318, <c>specs/family-sigils.md §10</c>). Every shipped surname's shield is made, in its
/// painted frame (A533), with its picture on it and unlike every other; a name with no row has a plain one. Then in the windows: a person's card and a household's wear
/// their family's and a building's none; the person's page wears it, and the line of their birth the one they were born to when a wedding
/// gave them another's name; each family in the chronicle has its own; each banner of the village tree carries its line's.
/// </remarks>
public partial class Main
{
    /// <summary>The cream the pictures are painted in.</summary>
    private const string PictureCream = "#f3e4bf";

    private static bool IsInk(Color at) => IsPaint(at, FamilyShields.Ink);

    private static bool IsPaint(Color at, string paint) => at.A > 0.99f && new Color(paint) is Color want
        && Mathf.Abs(at.R - want.R) + Mathf.Abs(at.G - want.G) + Mathf.Abs(at.B - want.B) < 0.03f;

    private string TheFamiliesHaveTheirShields()
    {
        var faults = new List<string>();
        SimWorld world = _loop.World;
        IReadOnlyList<FamilySigilRow> rows = world.Config.FamilySigils;
        var seen = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (FamilySigilRow row in rows)
        {
            using Image made = FamilyShields.Of(row.Name).GetImage();
            made.ClearMipmaps();
            string pixels = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(made.GetData()));
            if (!seen.TryAdd(pixels, row.Name))
            {
                faults.Add($"{row.Name} and {seen[pixels]} have one shield");
            }

            // Its colours and its picture are all on it, and no second colour on a plain one.
            bool Shows(string paint)
            {
                int pixels = 0;
                for (int y = 0; y < made.GetHeight(); y += 2)
                {
                    for (int x = 0; x < made.GetWidth(); x += 2)
                    {
                        pixels += IsPaint(made.GetPixel(x, y), paint) ? 1 : 0;
                    }
                }

                return pixels >= 12;
            }

            string PaintOf(string id) => world.Config.SigilColours.First(c => c.Id == id).Paint;
            string[] unseen = new[] { PaintOf(row.Field), row.Second is null ? null : PaintOf(row.Second), PictureCream }.OfType<string>().Where(p => !Shows(p)).ToArray();
            if (unseen.Length > 0)
            {
                faults.Add($"{row.Name}'s does not show {string.Join(", ", unseen)}");
            }

            // Inside the painted frame (A533): ink at its head, its sides and its foot, and nothing painted past them.
            string[] frameless = new[] { (80, 13), (11, 80), (149, 80), (80, 183) }.Where(at => !IsInk(made.GetPixel(at.Item1, at.Item2))).Select(at => at.ToString()).ToArray();
            if (frameless.Length > 0 || made.GetPixel(2, 190).A > 0f || made.GetPixel(157, 190).A > 0f)
            {
                faults.Add($"{row.Name}'s frame has no ink at {string.Join(", ", frameless)}, corners {made.GetPixel(2, 190).A:F1} and {made.GetPixel(157, 190).A:F1}");
            }

            // Parted as its row says: which of its two colours has the head's left, the head's right and the foot's left.
            bool SecondHas(int fromX, int toX, int fromY, int toY)
            {
                (int first, int other) = (0, 0);
                for (int y = fromY; y < toY; y++)
                {
                    for (int x = fromX; x < toX; x++)
                    {
                        first += IsPaint(made.GetPixel(x, y), PaintOf(row.Field)) ? 1 : 0;
                        other += row.Second is not null && IsPaint(made.GetPixel(x, y), PaintOf(row.Second)) ? 1 : 0;
                    }
                }

                return other > first;
            }

            (bool, bool, bool) parted = (SecondHas(26, 64, 22, 30), SecondHas(90, 122, 22, 30), SecondHas(24, 42, 118, 150));
            (bool, bool, bool) asked = row.Parting switch
            {
                SigilParting.Halved => (false, true, false),
                SigilParting.Slanted => (false, false, true),
                SigilParting.Band => (true, true, false),
                SigilParting.Foot => (false, false, true),
                SigilParting.Border => (true, true, true),
                _ => (false, false, false),
            };
            if (parted != asked)
            {
                faults.Add($"{row.Name}'s, {row.Parting}, has its second colour at {parted} (want {asked})");
            }

            if (made.GetWidth() != FamilyShields.Wide || made.GetHeight() != FamilyShields.High || made.GetPixel(0, 0).A > 0f
                || !ResourceLoader.Exists($"res://textures/sigils/{row.Picture}.png"))
            {
                faults.Add($"{row.Name}'s is {made.GetWidth()} x {made.GetHeight()}, corner {made.GetPixel(0, 0).A:F1}, its picture '{row.Picture}' "
                    + (ResourceLoader.Exists($"res://textures/sigils/{row.Picture}.png") ? "there" : "missing"));
            }
        }

        // The dead's is the same shape, every pixel as solid, its colours faded (D1321).
        using (Image whole = FamilyShields.Of(rows[0].Name).GetImage())
        using (Image faded = FamilyShields.Of(rows[0].Name, gone: true).GetImage())
        {
            int seeThrough = 0, unfaded = 0;
            for (int y = 2; y < FamilyShields.High; y += 4)
            {
                for (int x = 2; x < FamilyShields.Wide; x += 4)
                {
                    (Color was, Color now) = (whole.GetPixel(x, y), faded.GetPixel(x, y));
                    seeThrough += Mathf.Abs(was.A - now.A) > 0.01f ? 1 : 0;
                    unfaded += was.A > 0.99f && was.Lerp(PersonTree.FadeTo, FamilyShields.Fading) is Color want
                        && Mathf.Abs(now.R - want.R) + Mathf.Abs(now.G - want.G) + Mathf.Abs(now.B - want.B) > 0.03f ? 1 : 0;
                }
            }

            if (seeThrough > 0 || unfaded > 0)
            {
                faults.Add($"the dead's shield has {seeThrough} points not as solid as the living's and {unfaded} not faded");
            }
        }

        if (FamilyShields.Of("Nobody's Name").GetWidth() != FamilyShields.Wide)
        {
            faults.Add("a name with no row has no shield");
        }

        bool Wears(TextureRect slot, string? family, bool gone = false) => family is null
            ? !slot.Visible
            : slot.Visible && slot.Texture == FamilyShields.Of(family, gone) && slot.Modulate == Colors.White;

        PersonPage page = EnsureThePersonPage();
        ChronicleWindow chronicle = EnsureTheChronicle();
        (bool pageWas, int showing, bool chronicleWas) = (page.Panel.Visible, page.Showing, chronicle.Panel.Visible);
        Villager? someone = world.Villagers.FirstOrDefault(v => v.Alive);
        Card? card = null;
        try
        {
            if (someone is null)
            {
                faults.Add("nobody alive to look at");
            }
            else
            {
                Household home = world.HouseholdOf(someone);
                card = BuildCard(new CardSubject(CardKind.Villager, someone.Id));
                foreach ((CardSubject subject, string? onPerson, string? onHouse) in new (CardSubject, string?, string?)[]
                {
                    (new(CardKind.Villager, someone.Id), someone.Surname, null), (new(CardKind.Household, home.Id), null, home.Surname), (new(CardKind.Store, 1), null, null),
                })
                {
                    card.Subject = subject;
                    TheFamilysShield(world, card);
                    if (!Wears(card.PersonShield, onPerson) || !Wears(card.HouseShield, onHouse))
                    {
                        faults.Add($"a {subject.Kind} card wears '{card.PersonShield.TooltipText}' and '{card.HouseShield.TooltipText}' (want {onPerson ?? "none"} and {onHouse ?? "none"})");
                    }
                }

                OpenThePersonPage(someone.Id);
                if (!Wears(page.Shield, someone.Surname))
                {
                    faults.Add($"{someone.FullName}'s page wears '{page.Shield.TooltipText}'");
                }
            }

            foreach (string? born in new[] { rows[0].Name, null })
            {
                HBoxContainer life = LifeLine("Born in Summer.", born);
                if (life.GetChild(0) is not TextureRect before || !Wears(before, born) || life.GetCombinedMinimumSize().X > PersonPageText + 1f)
                {
                    faults.Add($"born to '{born}', the line is {life.GetCombinedMinimumSize().X:F0} wide (of {PersonPageText:F0}), its shield '{(life.GetChild(0) as TextureRect)?.TooltipText}'");
                }

                life.Free();
            }

            // A family with nobody left has its shield faded at its heading; one with somebody has it whole.
            foreach (FamilyLine family in world.TheFamilies().Take(1))
            {
                foreach (bool gone in new[] { true, false })
                {
                    HBoxContainer heading = FamilyHeading(gone
                        ? family with { Living = Array.Empty<Villager>(), Gone = family.Living.Concat(family.Gone).ToList() }
                        : family with { Living = family.Living.Concat(family.Gone).ToList(), Gone = Array.Empty<Villager>() });
                    if (heading.GetChild(0) is not TextureRect slot || !Wears(slot, family.Surname, gone))
                    {
                        faults.Add($"the heading of the family {family.Surname}, {(gone ? "all gone" : "all living")}, is not {(gone ? "faded" : "whole")}");
                    }

                    heading.Free();
                }
            }

            chronicle.Panel.Visible = true;
            WriteTheFamilies(chronicle, world);
            foreach ((Control box, string family) in chronicle.Shown.Select(f => f.Box).Zip(world.TheFamilies().Select(f => f.Surname)))
            {
                TextureRect? slot = box.FindChildren("*", nameof(TextureRect), true, false).OfType<TextureRect>().FirstOrDefault();
                bool gone = !world.Villagers.Any(v => v.Alive && v.Surname == family);
                if (slot is null || !Wears(slot, family.Length == 0 ? null : family, gone))
                {
                    faults.Add($"in the chronicle the family {family} has '{slot?.TooltipText ?? "no slot"}'");
                }
            }

            VillageTree tree = EnsureTheRecordsWindow().Tree;
            List<TreeLine> lines = world.TheVillageTree();
            tree.Lay(lines, world, _ => { });
            string[] banners = tree.BannerShields.Where(f => f.Length > 0).ToArray();
            string[] want = lines.Where(l => l.AnyoneAlive && l.Kind != TreeLineKind.NotRecorded).Select(l => l.Heads[0].Person.Surname).ToArray();
            if (!banners.SequenceEqual(want))
            {
                faults.Add($"the village tree's banners carry [{string.Join(", ", banners)}] (want [{string.Join(", ", want)}])");
            }
        }
        finally
        {
            card?.Panel.QueueFree();
            chronicle.Panel.Visible = chronicleWas;
            page.Panel.Visible = pageWas;
            page.Showing = showing;
        }

        return faults.Count == 0
            ? $"[widths] family shields: ✅ {rows.Count} names, {seen.Count} different shields, a plain one for a name with no row, the dead's faded and solid; on a person's and a household's card, "
                + "the person's page with the family they were born to, the chronicle's families and the village tree's banners; none on a building's card"
            : $"[widths] family shields: ⛔ {string.Join("; ", faults)}";
    }
}
