using Kith.Sim.Logging;
using Kith.Sim.World;

namespace Kith.Sim.Core;

public sealed partial class SimWorld
{
    /// <summary>Remember who holds a technique, so the village can name them when it is lost.</summary>
    internal void RememberKnowerOf(int techniqueId, Villager knower)
    {
        ArgumentNullException.ThrowIfNull(knower);
        LastKnowerIds[techniqueId] = knower.Id;
    }

    /// <summary>
    /// The name of the last soul who held a technique, for the sentence about losing it.
    /// </summary>
    /// <remarks>
    /// <b>⚠️ Looked up among the dead as well as the living, on purpose</b> — by the tick this is
    /// asked, the person it names has just died, which is the entire reason the sentence is being
    /// written. Falls back to <em>"somebody"</em> rather than throwing: a village that lost a
    /// technique still has to be able to say so, and a missing name is a worse sentence rather than
    /// a broken run.
    /// </remarks>
    public string LastKnowerOf(int techniqueId)
    {
        int id = LastKnowerIds[techniqueId];
        for (int i = 0; i < Villagers.Count; i++)
        {
            if (Villagers[i].Id == id)
            {
                return Villagers[i].Name;
            }
        }

        return "Somebody";
    }

    /// <summary>
    /// What a trade brings in, once the village's own techniques are counted.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⭐ ONE PLACE, DELIBERATELY — the sibling of <see cref="WorkTicksFor"/>.</b> That method is
    /// the single seam where mastery bites (D187); this is the single seam where a <em>technique</em>
    /// does. Four production sites call it, and a fifth trade added tomorrow gets the behaviour by
    /// calling it rather than by remembering a formula. **Two copies of a multiplier is how a bonus
    /// comes to be applied twice in one place and not at all in another**, which `StoreKind` has
    /// taught this project five times (D76).
    /// </para>
    /// <para>
    /// <b>⭐⭐ IT IS THE VILLAGE'S BONUS, NOT THE WORKER'S, AND IT TAKES NO VILLAGER.</b> That is the
    /// signature saying so. Once anybody has worked a technique out, <em>everyone</em> in that trade
    /// does the job the better way — which is what makes a technique different from proficiency, and
    /// what makes the whole village's output drop when the last knower dies. A per-villager bonus
    /// would be indistinguishable from mastery, which already bites.
    /// </para>
    /// <para>
    /// <b>⚠️ NOTHING HERE REACHES <see cref="VillageEconomy"/>, AND THAT IS THE POINT.</b> The
    /// survival floor is solved against the base config numbers, so **it assumes a village that
    /// knows nothing.** A technique is upside above that line and never a move in the line itself —
    /// so losing one can cost a village its surplus and can never cost it the run. *§0.1's "you lose
    /// villagers, not runs", applied to knowledge.*
    /// </para>
    /// </remarks>
    /// <summary>The techniques this person carries, in catalogue order.</summary>
    /// <remarks>
    /// <para>
    /// <b>⭐ Joe, 2026-08-27:</b> <i>"if a villager has unlocked a technique, it should be
    /// highlighted in their 'inspector' going forward."</i> The sim knew this all along and had
    /// no way to be asked — <c>KnowledgeStates</c> says what the <em>village</em> has and
    /// `SkillProgress` says what a <em>person</em> has mastered, and nothing joined them.
    /// </para>
    /// <para>
    /// <b>The join is the same one <c>KnowledgeSystem</c> makes</b> — a technique is carried by
    /// anyone who has mastered its skill, once the village has the technique at all. Written
    /// here rather than in the view so the villager panel and §8's knowledge screen cannot end
    /// up disagreeing about who knows what, which is D188's lesson one system over.
    /// </para>
    /// <para>
    /// ⚠️ <b>An <c>Established</c> technique still needs a living master to be CARRIED.</b> The
    /// record preserves the method, never the proficiency (§3a) — so somebody learning from a
    /// library holds nothing yet, and this list is honest about that rather than crediting them
    /// with years they have not spent.
    /// </para>
    /// </remarks>
    /// <summary>
    /// Whether this villager carries this technique: a master of its skill — or, for one that cannot be written down, a
    /// villager with <c>technique_carried_after_years</c> beside a master (W5, D922). Not whether the village knows it.
    /// </summary>
    public bool Carries(Villager villager, TechniqueRow technique)
    {
        ArgumentNullException.ThrowIfNull(villager);
        ArgumentNullException.ThrowIfNull(technique);
        if (!villager.Alive || villager.FindProgressIn(technique.Skill) is not { } progress)
        {
            return false;
        }

        return progress.Mastered
            || CarterTaughtThem(technique.Id, villager.Id) // ⭐ W11: the carter taught them (`caravan.md §5.5`)
            || (!technique.Recordable
                && Config.TechniqueCarriedAfterYears > 0
                && progress.BesideAMaster >= Config.TechniqueCarriedAfterYears * Config.TicksPerYear);
    }

    public List<TechniqueRow> TechniquesCarriedBy(Villager villager)
    {
        ArgumentNullException.ThrowIfNull(villager);

        var carried = new List<TechniqueRow>();
        if (!villager.Alive)
        {
            return carried;
        }

        for (int id = 0; id < TechniquesCatalog.Count; id++)
        {
            TechniqueRow row = TechniquesCatalog[id];
            if (KnowledgeStates[id] != KnowledgeState.Unknown && Carries(villager, row))
            {
                carried.Add(row);
            }
        }

        return carried;
    }

    /// <summary>Whether this person is the only living soul carrying that technique.</summary>
    /// <remarks>
    /// <b>What turns a list into a warning.</b> A technique two people know is a fact about the
    /// village; one that rests on a single pair of hands is a decision the player can still act
    /// on — put somebody beside them, or build a library. The same claim
    /// <see cref="KnowledgeAtRiskNote"/> makes about a skill, asked about a technique.
    /// </remarks>
    public bool IsOnlyCarrierOf(Villager villager, TechniqueRow technique)
    {
        ArgumentNullException.ThrowIfNull(villager);
        ArgumentNullException.ThrowIfNull(technique);

        for (int i = 0; i < Villagers.Count; i++)
        {
            Villager other = Villagers[i];
            if (other.Alive && other.Id != villager.Id && Carries(other, technique))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// ⭐⭐ <b>The at-risk sentence, or null</b> — *"Mabel is 68 and the only soul who knows
    /// herbalism."* (`skills-catalog.md §7`, `DESIGN.md §2.1`/§2.7.)
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>§2.1's failure mode is what this exists to answer:</b> *"punishing the player for
    /// losses they couldn't foresee. Knowledge-at-risk must be **visible and actionable**."*
    /// Without it, a village loses its last master farmer and the only evidence is that
    /// everything quietly got slower — <b>which is a funeral surprise, and D103's rule is that a
    /// feature the player cannot reach does not exist.</b>
    /// </para>
    /// <para>
    /// <b>⭐ THE SENTENCE OR NOTHING, FROM ONE PLACE</b> — D147's shape for <c>IdleNote</c>,
    /// taken deliberately. The village log and the villager's own panel both read this, so
    /// <b>they cannot disagree about who is at risk</b>; two copies of one condition is how they
    /// come to (D142's three call sites, D148's two meanings).
    /// </para>
    /// <para>
    /// <b>⭐ BOTH HALVES ARE DERIVED, AND NEITHER IS A NEW NUMBER.</b> *Near the end* is
    /// <see cref="LifeStage.Elder"/>, which the game already derives from vigour and already
    /// calls by that name. *The only soul who knows* is <b>the only living master</b> — and
    /// mastery is the one threshold this design already has, already narrates and already keeps
    /// in <c>data/</c>. A fraction picked here would be a number with no derivation behind it,
    /// which is what D16 refuses.
    /// </para>
    /// <para>
    /// ⚠️ <b>It names the trade a second hand would learn</b>, because the action is the point:
    /// the player's remedy is to staff somebody beside them, and `skills-catalog.md §5.3` is
    /// explicit that this is the lever rather than a pairing screen. **A warning whose remedy is
    /// unstated is an alert, not information.**
    /// </para>
    /// </remarks>
    public string? KnowledgeAtRiskNote(Villager villager)
    {
        ArgumentNullException.ThrowIfNull(villager);

        SkillRow? skill = OnlyLivingMasterOf(villager);
        if (skill is null)
        {
            return null;
        }

        return $"{villager.Name} is {villager.AgeYears} and the only soul in the village who has "
            + $"mastered {skill.Name.ToLowerInvariant()}. Put somebody beside them to learn it, "
            + "or it goes with them.";
    }

    /// <summary>
    /// The skill this elder is the last living master of, or null.
    /// </summary>
    /// <remarks>
    /// <b>The first one in id order where it is true</b>, so a villager who is the last master of
    /// two things is warned about one of them and the sentence stays a sentence. The second is
    /// not lost — it is still true next year, and the village is told then.
    /// </remarks>
    private SkillRow? OnlyLivingMasterOf(Villager villager)
    {
        if (!villager.Alive || villager.LifeStage != LifeStage.Elder)
        {
            return null;
        }

        for (int i = 0; i < Config.Skills.Count; i++)
        {
            SkillRow skill = Config.Skills[i];
            if (villager.FindProgressIn(skill.Id) is not { Mastered: true })
            {
                continue;
            }

            bool anybodyElse = false;
            for (int v = 0; v < Villagers.Count && !anybodyElse; v++)
            {
                Villager other = Villagers[v];
                anybodyElse = other.Alive
                    && other.Id != villager.Id
                    && other.FindProgressIn(skill.Id) is { Mastered: true };
            }

            if (!anybodyElse)
            {
                return skill;
            }
        }

        return null;
    }

    /// <summary>
    /// Tell the village about knowledge that is about to be lost — <b>once, on the edge</b>.
    /// </summary>
    /// <remarks>
    /// <b>Swept rather than triggered, and that is not laziness.</b> The condition turns true for
    /// three different reasons — this villager ages into <see cref="LifeStage.Elder"/>, this
    /// villager masters something, or <em>somebody else dies</em> — and the third has nothing to
    /// do with the person being warned about. **One sweep beats three notifications** (D142), and
    /// a year is the right cadence for a warning about a lifetime.
    /// </remarks>
    public void SayWhatKnowledgeIsAtRisk()
    {
        for (int i = 0; i < Villagers.Count; i++)
        {
            Villager villager = Villagers[i];
            SkillRow? skill = OnlyLivingMasterOf(villager);

            if (skill is null)
            {
                // Not at risk any more — for any reason, including having died. Forgetting is
                // what lets the warning fire again if it becomes true again.
                _saidKnowledgeIsAtRisk.RemoveWhere(said => said.Villager == villager.Id);
                continue;
            }

            if (_saidKnowledgeIsAtRisk.Add((villager.Id, skill.Id)))
            {
                Narrate(KnowledgeAtRiskNote(villager)!, LogCategory.Warning);
            }
        }
    }
}
