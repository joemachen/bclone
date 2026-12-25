using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Logging;
using Kith.Sim.World;

namespace Kith.Sim.Systems;

/// <summary>
/// Step 8 of the tick order, and the last: the three ways a life ends.
/// </summary>
/// <remarks>
/// <para>
/// Starvation and old age must read as <em>completely different events</em> — that
/// distinction is the phase's Success Test (spec §9). One is a failure the player
/// should be able to trace back to a thin autumn; the other is a full life. So they
/// get different epitaphs, and the old-age one counts the winters.
/// </para>
/// <para>
/// Old age is checked first. If both would fire on the same tick, dying of old age is
/// the better reading of that life — a villager who reaches their last year and is
/// also hungry died old, not starving.
/// </para>
/// <para>
/// <b>Cold and hunger must never be ambiguous</b> (D17). That is the condition Phase 0
/// attached to ever allowing a second death system, and it is the one thing here that
/// is not merely tidy. Where both counters have crossed, the death names whichever is
/// <em>further past</em> its threshold and reports the other in the same breath, so the
/// player is never left inferring which one actually did it.
/// </para>
/// </remarks>
public sealed class MortalitySystem : ISimSystem
{
    public string Name => "mortality";

    public void Execute(SimWorld world)
    {
        for (int i = 0; i < world.Villagers.Count; i++)
        {
            CheckOne(world, world.Villagers[i]);
        }
    }

    private static void CheckOne(SimWorld world, Villager villager)
    {
        if (!villager.Alive)
        {
            return;
        }

        SimConfig config = world.Config;

        if (villager.AgeYears >= villager.LifespanYears)
        {
            Kill(world, villager, CauseOfDeath.OldAge);
            return;
        }

        // Boundary is >=, decided in spec §11.
        bool starving = villager.TicksAtMaxHunger >= config.StarvationTicks;
        bool freezing = config.ExposureThreshold > 0 && villager.Cold >= config.ExposureThreshold;

        if (!starving && !freezing)
        {
            return;
        }

        // Whichever counter is further past its own threshold, measured as a share of
        // it so the two are comparable despite counting to different numbers. A tie
        // goes to hunger: it is the older system, and "they starved, and were also
        // cold" is the more ordinary reading of a bad winter.
        //
        // Deliberately NOT "whichever system ran first this tick" — that would make
        // the cause of death a fact about the tick order rather than about the
        // villager, which is exactly the ambiguity D17 forbids.
        int hungerOverrun = starving ? villager.TicksAtMaxHunger * 100 / config.StarvationTicks : 0;
        int coldOverrun = freezing ? villager.Cold * 100 / config.ExposureThreshold : 0;

        Kill(world, villager, coldOverrun > hungerOverrun ? CauseOfDeath.Cold : CauseOfDeath.Starvation);
    }

    /// <summary>
    /// A death. ⭐ Every death goes through here — the epitaph, the cemetery's count, the empty valley — so a cause decided
    /// elsewhere (fever, W6 piece 2, decided by <c>HealthSystem</c>) hands in its own epitaph, written while the facts it names
    /// (in bed, run down) are still true.
    /// </summary>
    internal static void Kill(SimWorld world, Villager villager, CauseOfDeath cause, string? epitaphFor = null)
    {
        villager.Alive = false;
        villager.CauseOfDeath = cause;
        villager.State = VillagerState.Dead;
        villager.DiedAtTick = world.Tick;
        villager.ActionTicksRemaining = 0;

        // The household's cart is not buried with them (`handcart.md §3`): it is the household's good, and counts as
        // home from here — the walk that would find it is not stepped (`Villager.PushingACart`). The works' cart the same
        // (`handcart.md §13.2`): it counts as back at its building.
        villager.PushingACart = false;
        villager.CartForTheWorks = false;

        string epitaph = epitaphFor ?? cause switch
        {
            CauseOfDeath.OldAge =>
                $"{villager.FullName} died of old age at {villager.AgeYears}, " +
                $"having survived {villager.WintersSurvived} winters and gathered " +
                $"{world.HouseholdOf(villager).Stockpile.LifetimeFood(world.GoodsCatalog.EdibleGoods).Grouped()} food across a full life.",

            CauseOfDeath.Starvation =>
                $"{villager.FullName} starved to death at {villager.AgeYears}, " +
                $"{world.Clock}. They had survived {villager.WintersSurvived} winters." +
                AndAlso(world, villager, CauseOfDeath.Starvation),

            // A statement about the PERSON, not about their household's shelf (D45).
            // It used to read "the household had been without firewood for N days",
            // which stopped being true the moment cold became positional: they may have
            // frozen on the walk back from a tree stand with a full woodpile at home.
            // Where they were standing when it killed them is the fact that explains it.
            CauseOfDeath.Cold =>
                $"{villager.FullName} froze to death at {villager.AgeYears}, {world.Clock}, " +
                $"{WhereTheyWere(world, villager)}. " +
                $"They had survived {villager.WintersSurvived} winters." +
                AndAlso(world, villager, CauseOfDeath.Cold),

            _ => $"{villager.FullName} died.",
        };

        world.Narrate(epitaph, LogCategory.Death);
        villager.Epitaph = epitaph; // kept on the dead: the log is not saved (`chronicle.md §5.3`)

        // W4 (`cemetery.md §5.1, §8`): the count, the first death's moment, and the wait for a grave — kept here, where a death
        // happens, and nowhere else. After the epitaph, so the log reads the death before the cemetery it asks for.
        world.ADeath(villager);
        world.TheChestMayBeGone(); // the founder who knows herbs may be the one who died (D1384)

        // ⭐⭐ AND IF THAT WAS THE LAST OF THEM, SAY SO (Joe, 2026-09-06). He watched a founding
        // freeze in Winter of Year 1, looked at an overview reading *"0 villagers in 0
        // households"*, and reasonably concluded **the game had started empty** — the clock ran
        // on into Year 2 with nothing anywhere saying the village had died. *An unattended
        // village dying is D143 working exactly as intended; the silence around it was not.*
        //
        // ⛔ IT DOES NOT STOP THE GAME (`stops: false`), and that is his call rather than a
        // default: *"eventually we will add nomads to the game — and after a village dies out
        // nomads can potentially revive a village if it hasn't all crumbled from lack of
        // maintenance. So leaving the game going is perfect for now."* **A modal here would have
        // to be dismissed before the thing it announces could be looked at** — and the nomads have
        // landed (D567): four nomads re-found an empty valley a few years on, through this very door.
        //
        // ⚠️ NO "HAVE WE SAID IT YET" FLAG, BECAUSE THE TRANSITION CANNOT REPEAT. `Population`
        // counts the living, and this runs having just marked one dead — so it reads zero on
        // exactly the tick the last villager dies and never again. *A flag would be state that
        // has to be hashed, or state that quietly desyncs two runs; deriving it is neither.*
        if (world.Population == 0)
        {
            world.RaiseMoment(
                $"{world.Name} is empty",
                $"The last of {world.Name} is gone — {villager.FullName} {LastWords(cause)} {world.Clock}. "
                + "The valley keeps its buildings and its stores for now, and the woods will "
                + "take them back if nobody comes.",
                stops: false,
                LogCategory.Death);
        }
    }

    /// <summary>How the last one went, for the banner that says the village is empty.</summary>
    /// <remarks>
    /// ⚠️ <b>Its own wording rather than the epitaph's.</b> An epitaph is about a person and
    /// reads as one — <i>"they had survived 0 winters"</i> — which is the wrong register for the
    /// sentence that ends a village. This says only how it happened.
    /// </remarks>
    private static string LastWords(CauseOfDeath cause) => cause switch
    {
        CauseOfDeath.Cold => "froze",
        CauseOfDeath.Starvation => "starved",
        CauseOfDeath.OldAge => "died of old age",
        CauseOfDeath.Fever => "died of fever",
        _ => "died",
    };

    /// <summary>Where somebody was when the cold finished them (D45).</summary>
    /// <remarks>
    /// Three sentences for three genuinely different stories, and a player acts on each
    /// differently: out in the open is a walk that was too long, a fireless roof is a
    /// woodpile that ran out, and a house with a fire in it should be impossible — if it
    /// ever prints, the thaw is not being applied and that is a bug, said out loud
    /// rather than swallowed (METHODOLOGY §4).
    /// </remarks>
    private static string WhereTheyWere(SimWorld world, Villager villager) =>
        world.ShelterAt(villager.Tile) switch
        {
            Shelter.Fire => "beside a burning fire, which should not be possible",
            Shelter.Roof => "under a roof with no fire under it",
            _ => "out in the open",
        };

    /// <summary>
    /// Name the other affliction, when there was one.
    /// </summary>
    /// <remarks>
    /// The other half of the promise D17 extracted in exchange for allowing a second
    /// death system. Saying "she froze" when she was also starving is true but
    /// misleading, and a player who acts on it fixes the wrong thing. So the epitaph
    /// reports both and is explicit about which one won.
    /// </remarks>
    private static string AndAlso(SimWorld world, Villager villager, CauseOfDeath cause)
    {
        SimConfig config = world.Config;

        if (cause == CauseOfDeath.Cold && villager.TicksAtMaxHunger > 0)
        {
            return villager.TicksAtMaxHunger >= config.StarvationTicks
                ? " They were starving as well; the cold got there first."
                : " They were going hungry too, but it was the cold that killed them.";
        }

        if (cause == CauseOfDeath.Starvation && villager.Cold > 0)
        {
            return config.ExposureThreshold > 0 && villager.Cold >= config.ExposureThreshold
                ? " They were freezing as well; hunger got there first."
                : " They were cold too, but it was hunger that killed them.";
        }

        return string.Empty;
    }
}
