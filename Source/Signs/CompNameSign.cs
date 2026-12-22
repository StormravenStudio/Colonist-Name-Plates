using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonistNamePlates
{
    /// <summary>How a sign stands (data-model.md).</summary>
    public enum SignState
    {
        /// <summary>No colonist.</summary>
        Blank,

        /// <summary>The colonist is on the sign's map.</summary>
        Normal,

        /// <summary>The colonist is the colony's but elsewhere.</summary>
        Grey,
    }

    /// <summary>
    /// What a sign holds. It is the game's own assign-to-pawn component, so the assign list is the
    /// vanilla dialog (research R3). Unlike a bed it takes no ownership: one colonist can have any
    /// number of signs.
    /// </summary>
    public class CompNameSign : CompAssignableToPawn
    {
        private readonly SignContents contents = new SignContents();

        /// <summary>The assigned colonist, or null for a blank sign.</summary>
        public Pawn Colonist => assignedPawns.Count > 0 ? assignedPawns[0] : null;

        // Saved as a name: a Def reference would log an error once the mod that added it is gone.
        private string skillDefName;

        /// <summary>The chosen skill, or null for none. A blank sign keeps it for the next colonist.
        /// A skill that no longer exists counts as none.</summary>
        public SkillDef Skill => skillDefName == null
            ? null
            : DefDatabase<SkillDef>.GetNamedSilentFail(skillDefName);

        public void SetSkill(SkillDef skill)
        {
            skillDefName = skill?.defName;
            RefreshContents();
        }

        public override void PostExposeData()
        {
            // A discarded pawn is saved nowhere, so a reference to one could never be loaded again.
            if (Scribe.mode == LoadSaveMode.Saving && (Colonist?.Discarded ?? false))
            {
                assignedPawns.Clear();
            }

            // A colonist who no longer exists loads as null, which the base removes.
            base.PostExposeData();
            Scribe_Values.Look(ref skillDefName, "skill");
        }

        // Neither is saved: both are worked out again from the colonist.
        private bool away;
        private bool suspectedGone;

        /// <summary>Blank, normal or grey, as of the last look at the colonist.</summary>
        public SignState State => Colonist == null ? SignState.Blank : away ? SignState.Grey : SignState.Normal;

        /// <summary>Looks where the colonist is and blanks the sign if they are gone.</summary>
        /// <param name="periodic">True for the regular check: a colonist who is nowhere to be found
        /// is only given up on when two of those in a row say so (research R4).</param>
        internal void Check(bool periodic)
        {
            Pawn colonist = Colonist;
            if (colonist != null && parent.Spawned)
            {
                Whereabouts where = ColonistWhereabouts.Of(colonist, parent.Map);
                bool unaccounted = where == Whereabouts.Unaccounted;
                if (where == Whereabouts.Gone || (unaccounted && periodic && suspectedGone))
                {
                    assignedPawns.Clear();
                    suspectedGone = false;
                }
                else if (periodic || !unaccounted)
                {
                    suspectedGone = unaccounted;
                }
            }

            RefreshContents();
        }

        /// <summary>The cached values the sign is drawn from.</summary>
        public SignContents Contents => contents;

        /// <summary>What was last painted, or null when nothing was.</summary>
        public DrawnContents DrawnContents { get; internal set; }

        public override IEnumerable<Pawn> AssigningCandidates
        {
            get
            {
                if (!parent.Spawned)
                {
                    return Enumerable.Empty<Pawn>();
                }

                return PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_OfPlayerFaction
                    .Where(p => p.RaceProps.Humanlike && !p.IsPrisoner && !p.IsSubhuman)
                    .OrderBy(p => p.LabelShort);
            }
        }

        /// <summary>A sign has one slot, so a new colonist replaces the old one.</summary>
        public override void TryAssignPawn(Pawn pawn)
        {
            assignedPawns.Clear();
            suspectedGone = false;
            base.TryAssignPawn(pawn);
            RefreshContents();
        }

        public void Unassign()
        {
            assignedPawns.Clear();
            suspectedGone = false;
            RefreshContents();
        }

        public override void TryUnassignPawn(Pawn pawn, bool sort = true, bool uninstall = false)
        {
            base.TryUnassignPawn(pawn, sort, uninstall);
            RefreshContents();
        }

        /// <summary>Reads the colonist's current values again, and whether they are here. Cheap when
        /// nothing changed. It never blanks the sign; that is <see cref="Check"/>.</summary>
        public void RefreshContents()
        {
            Pawn colonist = Colonist;
            away = colonist != null && parent.Spawned
                && ColonistWhereabouts.Of(colonist, parent.Map) != Whereabouts.Here;
            contents.Update(colonist, Skill);
        }

        /// <summary>The hover tooltip, or null for a blank sign.</summary>
        public string TipText
        {
            get
            {
                Pawn colonist = Colonist;
                if (colonist == null)
                {
                    return null;
                }

                string name = colonist.Name?.ToStringFull ?? colonist.LabelShort;
                SkillDef skill = Skill;
                return skill == null
                    ? "CNP_TipName".Translate(name).Resolve()
                    : "CNP_TipNameSkill".Translate(name, SkillName(skill)).Resolve();
            }
        }

        private static string SkillName(SkillDef skill)
        {
            return skill.skillLabel.CapitalizeFirst();
        }

        private Command_Action SkillButton()
        {
            SkillDef skill = Skill;
            Texture2D icon = skill == null ? null : SkillIcons.IconFor(skill);
            return new Command_Action
            {
                defaultLabel = "CNP_Skill".Translate(skill == null ? "CNP_NoSkill".Translate().Resolve() : SkillName(skill)),
                defaultDesc = "CNP_SkillDesc".Translate(),
                icon = icon ?? ContentFinder<Texture2D>.Get("UI/Icons/PassionMajor"),
                action = OpenSkillList,
            };
        }

        // "No skill", then every skill in the order of the game's own skill list.
        private void OpenSkillList()
        {
            var options = new List<FloatMenuOption>
            {
                new FloatMenuOption("CNP_NoSkill".Translate(), () => SetSkill(null)),
            };

            foreach (SkillDef skill in DefDatabase<SkillDef>.AllDefsListForReading.OrderByDescending(s => s.listOrder))
            {
                SkillDef chosen = skill;
                options.Add(new FloatMenuOption(SkillName(chosen), () => SetSkill(chosen)));
            }

            Find.WindowStack.Add(new FloatMenu(options));
        }

        // Replaces the base buttons, which are worded for beds and thrones.
        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            if (parent.Faction != Faction.OfPlayer)
            {
                yield break;
            }

            yield return new Command_Action
            {
                defaultLabel = "CNP_Assign".Translate(),
                defaultDesc = "CNP_AssignDesc".Translate(),
                icon = ContentFinder<Texture2D>.Get("UI/Commands/AssignOwner"),
                action = () => Find.WindowStack.Add(new Dialog_AssignBuildingOwner(this)),
            };

            yield return SkillButton();

            if (Colonist != null)
            {
                yield return new Command_Action
                {
                    defaultLabel = "CNP_Unassign".Translate(),
                    defaultDesc = "CNP_UnassignDesc".Translate(),
                    icon = ContentFinder<Texture2D>.Get("UI/Designators/Cancel"),
                    action = Unassign,
                };
            }
        }

        public override string CompInspectStringExtra()
        {
            Pawn colonist = Colonist;
            if (colonist == null)
            {
                return "CNP_InspectBlank".Translate().Resolve();
            }

            string key = State == SignState.Grey ? "CNP_InspectAway" : "CNP_InspectAssigned";
            return key.Translate(colonist.LabelShort).Resolve();
        }

        // The base versions unassign, which would clear signs on a gravship or a moved building.
        public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
        {
        }

        public override void PostSwapMap()
        {
        }
    }
}
