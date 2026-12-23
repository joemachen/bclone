using Godot;

namespace Kith.Game;

/// <summary>
/// ⭐ THE OAK'S WINDOWS TAKE THE HEIGHT THEY ARE DRAGGED TO (pass 7, A596, Joe: <i>"The village log should be able to be increased or
/// decreased height like the population/labor panel. same with the build queue. and stores. and buildings."</i>): each of the four
/// windows' bottom corners drags its list taller or shorter, as People and Professions' do (A590), and the height is kept between
/// games in the oak's own file (<c>look.cfg</c>, as People's is, A591) — never under the probe. The parchment holds none.
/// </summary>
/// <remarks>
/// The log's and the buildings' lists are given their height once, where they are built, so the height is simply theirs to hold. The
/// build queue and the stores fit their own scroll at every refresh: each asks <see cref="OakListHeight"/> first, one line in its own
/// file (<c>Main.BuildQueue.cs</c>, <c>Main.cs</c>), put to Joe as its own commit.
/// </remarks>
public partial class Main
{
    /// <summary>The four windows that take a dragged height, by their key in the look's file.</summary>
    internal static readonly string[] OakSizedLists = { "log", "queue", "stores", "buildings" };

    /// <summary>Each window's list height as held, logical px — only those dragged, or remembered from an earlier game.</summary>
    private readonly Dictionary<string, float> _oakListHeights = new();

    /// <summary>Each list's own height before the oak held any, to put back (the probe's).</summary>
    private readonly Dictionary<string, float> _oakListsAtFirst = new();

    /// <summary>The least a dragged list stands, logical px: a few lines.</summary>
    private const float OakSizedFloor = 60f;

    /// <summary>A window and the list whose height it takes, by its key; null where it is not built.</summary>
    private (PanelContainer Window, Control List)? OakSizedOf(string key) => key switch
    {
        "log" => (_villageLogPanel, _villageLog),
        "queue" => (_buildQueuePanel, _buildQueueScroll),
        "stores" => _stockLimitsScroll is null ? null : (_stockLimitsPanel, _stockLimitsScroll),
        "buildings" => (_buildingsPanel, _buildings),
        _ => null,
    };

    /// <summary>
    /// The height the oak holds for a window's list, logical px — or none (the parchment; a window never dragged), when the window fits
    /// itself as it always did. The build queue's and the stores' fits ask it (their one line each).
    /// </summary>
    private float? OakListHeight(string key) => _oakListHeights.TryGetValue(key, out float held) ? held : null;

    /// <summary>The four windows' corners made to drag, their remembered heights held. Called once, where the alerts and the log are dressed.</summary>
    private void LetTheListsSize()
    {
        if (!UiLook.TopBoards)
        {
            return;
        }

        foreach (string key in OakSizedLists)
        {
            if (OakSizedOf(key) is not { } sized)
            {
                continue;
            }

            _oakListsAtFirst[key] = sized.List.CustomMinimumSize.Y;
            LetTheCornersSize(
                sized.Window,
                () => OakListHeight(key) ?? sized.List.Size.Y,
                tall => HoldTheList(key, tall),
                () =>
                {
                    if (!LookLoader.Probing && OakListHeight(key) is float held)
                    {
                        LookLoader.WriteHeight(LookLoader.File, key + "_height", Mathf.RoundToInt(held));
                    }
                });
            if (!LookLoader.Probing && LookLoader.ReadHeight(LookLoader.File, key + "_height") is int remembered)
            {
                HoldTheList(key, remembered);
            }
        }
    }

    /// <summary>
    /// A window's list <paramref name="tall"/> high, between a few lines and the screen, the window shrunk onto it — by its offsets, as a
    /// fold wants (A581). Called at a corner's drag and once at the dressing — never per frame.
    /// </summary>
    private void HoldTheList(string key, float tall)
    {
        if (OakSizedOf(key) is not { } sized)
        {
            return;
        }

        float chrome = sized.Window.GetCombinedMinimumSize().Y - sized.List.GetCombinedMinimumSize().Y;
        float room = (GetViewportRect().Size.Y / Mathf.Max(0.01f, _uiScale)) - (4f * Edge) - chrome;
        float want = Mathf.Clamp(tall, OakSizedFloor, Mathf.Max(OakSizedFloor, room));
        _oakListHeights[key] = want;
        sized.List.CustomMinimumSize = new Vector2(sized.List.CustomMinimumSize.X, want);
        sized.Window.OffsetBottom = sized.Window.OffsetTop;
    }

    /// <summary>
    /// ⭐ The <c>oak look:</c> line's dragged heights (A596). In the parchment: none held, none asked. Worn in the oak: each of the four
    /// windows built and its list held at 140 and at 220, the window following, and each let go — the queue's and the stores' through
    /// their own fits, which ask the held height first; the floor holds a drag to nothing. Put back as it was.
    /// </summary>
    private string TheListsSize(List<string> faults)
    {
        if (!UiLook.TopBoards)
        {
            if (_oakListHeights.Count != 0 || OakListHeight("queue") is not null)
            {
                faults.Add("the parchment holds a dragged list height");
            }

            return "in the parchment no list height held";
        }

        int held = 0;
        foreach (string key in OakSizedLists)
        {
            if (OakSizedOf(key) is not { } sized || !_oakListsAtFirst.ContainsKey(key))
            {
                faults.Add($"the {key} window is not made to drag");
                continue;
            }

            bool had = _oakListHeights.TryGetValue(key, out float was);
            foreach (float tall in new[] { 140f, 220f })
            {
                HoldTheList(key, tall);
                if (key == "queue" && _loop.World is { } world)
                {
                    // its own fit, as every refresh that finds a change runs it (the refresh itself waits for one): the held height asked first
                    FillTheBuildQueue(world);
                }
                else if (key == "stores")
                {
                    FitTheStoresScroll();
                }

                if (!Mathf.IsEqualApprox(sized.List.CustomMinimumSize.Y, tall) || OakListHeight(key) != tall)
                {
                    faults.Add($"the {key} window's list stands {sized.List.CustomMinimumSize.Y:F0} held at {tall:F0}");
                }
            }

            HoldTheList(key, 0f);
            if (OakListHeight(key) != OakSizedFloor)
            {
                faults.Add($"the {key} window's list dragged to nothing stands {OakListHeight(key)}, not the floor {OakSizedFloor}");
            }

            if (had)
            {
                HoldTheList(key, was);
            }
            else
            {
                _oakListHeights.Remove(key);
                sized.List.CustomMinimumSize = new Vector2(sized.List.CustomMinimumSize.X, _oakListsAtFirst[key]);
                if (key == "queue" && _loop.World is { } world)
                {
                    FillTheBuildQueue(world);
                }
                else if (key == "stores")
                {
                    FitTheStoresScroll();
                }

                sized.Window.OffsetBottom = sized.Window.OffsetTop;
            }

            held++;
        }

        return $"{held} of {OakSizedLists.Length} windows ({string.Join(", ", OakSizedLists)}) held at 140 and 220 by a corner, a drag to nothing at the {OakSizedFloor:F0} floor";
    }
}
