using Godot;
using Kith.Sim.Core;
using Kith.Sim.World;

namespace Kith.Game;

/// <summary>
/// ⭐ <c>fire and minstrel:</c> (D1324, `minstrels-and-bonfire.md §5, §6`) — the fire's paintings are there; the minstrel is drawn on the
/// sim's road and at the tavern's door; the chip, the bubble and the click all open the three songs; one is chosen; the chronicle keeps them.
/// </summary>
public partial class Main
{
    private string TheFireBurnsAndTheMinstrelSings()
    {
        SimWorld world = _loop.World;
        var faults = new List<string>();
        Minstrel? was = world.Minstrel;
        var songsWere = world.Songs.ToList();
        world.Minstrel = null;
        world.Songs.Clear();
        Refresh();
        if (_hearTheMinstrel.Visible || _map.WhereTheMinstrelIs(world) is not null)
        {
            faults.Add("the chip or the minstrel shows with no visit");
        }

        var flames = new Vector2(5f, 5f);
        foreach (float off in new[] { 0f, 0.3f, 0.89f, 1f })
        {
            float stood = VillageMap.RoundTheFire(flames + new Vector2(off, 0f), flames).DistanceTo(flames);
            if (stood < 0.749f || (off >= 0.9f && !Mathf.IsEqualApprox(stood, off)))
            {
                faults.Add($"somebody {off:F2} of a tile from the flames is drawn {stood:F2} from them");
            }
        }

        faults.AddRange(_map.TheBonfireAndTheMinstrelArePainted());

        GridPos stand = world.BandCamp.ToTile();
        GridPos edge = world.EdgeNearest(stand) ?? stand;
        var route = new List<GridPos> { edge };
        route.AddRange(world.TravelCost.RouteFrom(edge, stand));
        var visit = new MinstrelVisit
        {
            InSide = 0, Stand = stand, Tavern = 0, Route = route, ReachedAt = route.Select((_, i) => world.Tick + 1UL + (ulong)(i * 2)).ToList(),
        };
        TradeNameRow longest = world.Config.TradeNames.OrderByDescending(n => n.OldWord.Length + n.Work.Length + (2 * n.Name.Length)).First(); // the most their story can say
        SkillRow skill = world.Config.Skills[0];
        Villager anybody = world.Villagers[0];
        MidwinterFire? fireWas = world.MidwinterFire;
        Minstrel posed = world.Minstrel = new Minstrel { DrawnById = anybody.Id, DrawnByName = longest.Name, DrawnBySkill = skill.Id, DrawnYear = 1, Visits = 1, LastYear = 1, Visit = visit };

        // ⭐ The longest there are: the widest verse of each kind, the slots as they are written, for the window's height.
        foreach (SongVerseRow verse in world.Config.SongVerses.OrderByDescending(v => v.Lines.Sum(l => l.Length)).Take(3))
        {
            visit.Songs.Add(world.Songs.Count);
            world.Songs.Add(new SungSong { Key = verse.Title, Kind = verse.Kind, Year = 1, Skill = skill.Id, Title = verse.Title, Lines = verse.Lines });
        }

        try
        {
            Refresh();
            if (_map.WhereTheMinstrelIs(world) is not Vector2 walking || walking.DistanceTo(new Vector2(edge.X, edge.Y)) > 2.01f)
            {
                faults.Add($"setting out the minstrel is drawn at {_map.WhereTheMinstrelIs(world)}, not by the edge {edge}");
            }

            if (_hearTheMinstrel.Visible || _map.TheMinstrelsBubble(world) is not null)
            {
                faults.Add("the chip or the bubble is up while they walk");
            }

            visit.ReachedAt = route.Select(_ => 0UL).ToList();
            visit.Route = route.ToList();
            visit.Arrived = true;
            visit.ArrivedAt = world.Tick;
            posed.NotHungryUntil = world.Tick + (ulong)(world.Config.SongFillsDays * world.Config.TicksPerDay);
            Fixed plain = world.LongestStride;
            posed.SpringyUntil = posed.NotHungryUntil;
            if (world.LongestStride != plain * Fixed.FromInt(world.Config.SongWalkTimes) || _map.PavingGlides().Contains('⛔'))
            {
                faults.Add($"a spring in their step (§6.3): the longest stride {plain} became {world.LongestStride}, and {_map.PavingGlides()}");
            }

            // Two tiles along and one down, a step at a time: the corner is gone round, at one pace.
            Vector2 Round(float alpha) => VillageMap.AlongTheWay(Vector2.Zero, new[] { new Vector2(2f, 0f) }, new Vector2(2f, 1f), alpha);
            if (Round(0f) != Vector2.Zero || !Round(1f / 3f).IsEqualApprox(new Vector2(1f, 0f)) || !Round(2f / 3f).IsEqualApprox(new Vector2(2f, 0f)) || Round(1f) != new Vector2(2f, 1f))
            {
                faults.Add($"a springy stride round a corner is drawn at {Round(1f / 3f)}, {Round(2f / 3f)}, {Round(1f)}");
            }

            Refresh();
            if (_map.WhereTheMinstrelIs(world) is not Vector2 there || there.DistanceTo(new Vector2(stand.X, stand.Y)) > 0.01f)
            {
                faults.Add($"at the tavern the minstrel is drawn at {_map.WhereTheMinstrelIs(world)}, not {stand}");
            }

            if (!_hearTheMinstrel.Visible || !_hearTheMinstrel.Text.EndsWith("choose a song", StringComparison.Ordinal))
            {
                faults.Add($"singing, the chip shows {_hearTheMinstrel.Visible}, \"{_hearTheMinstrel.Text}\"");
            }

            if (_map.TheMinstrelsBubble(world) is not Vector2 bubble || !_map.MinstrelAt(bubble) || _map.MinstrelAt(bubble + new Vector2(400f, 400f)))
            {
                faults.Add("singing there is no bubble, or a click on it would not open the songs, or one far off would");
            }

            HearTheMinstrel();
            if (_minstrelWindow is not { Panel.Visible: true } w)
            {
                faults.Add("heard, the songs did not open");
            }
            else
            {
                // ⭐ Their picture at the window's head (A541), painted, soft when small, beside the words and not over them.
                if (w.Picture.Texture is not { } face || face.GetWidth() != MinstrelPortrait.Painted || face.GetHeight() != MinstrelPortrait.Painted
                    || face.GetImage() is not { } painted || !painted.HasMipmaps() || !w.Picture.IsVisibleInTree() || w.Picture.CustomMinimumSize.Y < 96f
                    || w.Picture.GetCombinedMinimumSize().X + w.Drawn.GetCombinedMinimumSize().X > MinstrelWindowWidth - 40f)
                {
                    faults.Add("the songs' window has no picture of the minstrel, or not the painted one, or no room for it");
                }

                if (w.Songs.Any(s => !s.Name.GetParent<Control>().Visible || s.Name.Text.Length == 0 || s.Words.Text.Split('\n').Length != 4
                        || !s.Does.Text.Contains(skill.Name, StringComparison.Ordinal) || !s.Choose.Visible))
                {
                    faults.Add("a song of the three is untitled, not four lines, says not what it does, or cannot be chosen");
                }

                // ⭐ Nobody needs to eat (§6.2, D1326): said in their window, under the food figure and on a person's card.
                string why = world.WhyNobodyEats ?? "-";
                if (!w.Drawn.Text.EndsWith(world.WhatTheSongsDo ?? "-", StringComparison.Ordinal) || !_foodFigure.TooltipText.EndsWith(why, StringComparison.Ordinal)
                    || world.FullNote(anybody) is not string note || !note.Contains(world.Config.MinstrelName, StringComparison.Ordinal)
                    || world.SpringNote(anybody) is null)
                {
                    faults.Add($"nobody needs to eat, and it is not said in the songs' window, under the food figure or of {anybody.Name}");
                }

                w.Songs[1].Choose.EmitSignal(BaseButton.SignalName.Pressed);
                if (world.TheSongHummed != world.Songs[1] || w.Songs.Any(s => s.Choose.Visible) || _hearTheMinstrel.Visible
                    || _map.TheMinstrelsBubble(world) is not null || w.Songs.Count(s => s.Does.Visible) != 1)
                {
                    faults.Add("the second chosen: not the one hummed, or the choice, the chip or the bubble is still up");
                }
            }

            // ⭐ Lore's band holds the most either can say once it has happened (§3.4).
            world.MidwinterFire = new MidwinterFire
            {
                FoundYear = 100, Family = "Millwright", LastOfThemId = anybody.Id, DarkSince = 1UL, LitById = anybody.Id, Winters = 120,
                NoneInYear = world.Clock.Season == Season.Winter ? world.Clock.Year : world.Clock.Year - 1, NoneBecause = NoFireBecause.NoOpenGround,
            };
            posed.Visits = 12;
            posed.LastYear = 120;
            _treeView.Show(world);
            foreach (string id in new[] { "midwinter-fire", "minstrel" })
            {
                _treeView.Hover(id);
                if (_treeView.BandWants > _treeView.BandRect.Size.Y)
                {
                    faults.Add($"Lore's band needs {_treeView.BandWants:F0} of {_treeView.BandRect.Size.Y:F0} for {id}");
                }

                if (_treeView.BandPictured != (id == "minstrel"))
                {
                    faults.Add($"the minstrel come, their picture is {(_treeView.BandPictured ? "by" : "not by")} Lore's {id}");
                }

                if (id != "minstrel" && _treeView.BandSaysAt != 15)
                {
                    faults.Add($"Lore's words for {id} are set at {_treeView.BandSaysAt}, with no picture beside them");
                }
            }

            // Any other season, a name with a short story: the entry's words are their own size beside the picture.
            string plainest = world.Config.TradeNames.OrderBy(n => n.OldWord.Length).First().Name;
            world.Minstrel = new Minstrel { DrawnById = anybody.Id, DrawnByName = plainest, DrawnBySkill = skill.Id, DrawnYear = 1, Visits = 1, LastYear = 1 };
            _treeView.Show(world);
            _treeView.Hover("minstrel");
            if (!_treeView.BandPictured || _treeView.BandSaysAt != 15 || _treeView.BandWants > _treeView.BandRect.Size.Y)
            {
                faults.Add($"out of the songs' season Lore's words for the minstrel are set at {_treeView.BandSaysAt} and want {_treeView.BandWants:F0}");
            }

            // ⛔ Not come yet, the entry is a riddle and no picture answers it (§3.4).
            foreach (Minstrel? yet in new[] { null, new Minstrel { DrawnById = anybody.Id, DrawnByName = posed.DrawnByName, DrawnBySkill = skill.Id, DrawnYear = 1, Visits = 0 } })
            {
                world.Minstrel = yet;
                _treeView.Show(world);
                _treeView.Hover("minstrel");
                if (_treeView.BandPictured)
                {
                    faults.Add("Lore shows the minstrel's picture before they have ever come");
                }
            }

            world.Minstrel = posed;
            OpenTheChronicle();
            ChronicleWindow c = _chronicle!;
            c.SongsTab.ButtonPressed = true;
            if (!c.SongsTab.Visible || !c.SongsPage.Visible || c.PeoplePage.Visible || c.Songs.GetChildCount() != 3)
            {
                faults.Add($"the chronicle's songs: the tab {c.SongsTab.Visible}, the page {c.SongsPage.Visible}, {c.Songs.GetChildCount()} of 3 written");
            }

            world.Songs.Clear();
            world.Minstrel = null;
            RefreshTheChronicle(world);
            if (c.SongsTab.Visible || c.SongsPage.Visible || !c.PeoplePage.Visible)
            {
                faults.Add("with no songs the chronicle still shows their tab or stands on their page");
            }

            c.Panel.Visible = false;
        }
        finally
        {
            world.Minstrel = was;
            world.MidwinterFire = fireWas;
            _treeView.Show(world);
            world.Songs.Clear();
            world.Songs.AddRange(songsWere);
            if (_minstrelWindow is not null)
            {
                _minstrelWindow.Panel.Visible = false;
            }

            Refresh();
        }

        return faults.Count == 0
            ? "[widths] fire and minstrel: ✅ the fire painted, burning down over its nights with no cut anywhere and its ring gone by the spring; the minstrel painted in ten poses, walking with the lute on their back and playing only at the door; the minstrel at the road's edge setting out with no chip, at the tavern's door with the chip and the bubble; three songs of four lines, each saying what it quickens; one chosen and the choice put away; nobody needing to eat said there, under the food figure and of a person; the chronicle's songs tab there with songs and gone without; their picture at the head of the songs' window, and by their Lore entry only once they have come"
            : $"[widths] fire and minstrel: ⛔ {string.Join("; ", faults)}";
    }
}
