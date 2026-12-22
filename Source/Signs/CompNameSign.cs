using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonistNamePlates
{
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
            base.PostExposeData();
            Scribe_Values.Look(ref skillDefName, "skill");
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
            base.TryAssignPawn(pawn);
            RefreshContents();
        }

        public void Unassign()
        {
            assignedPawns.Clear();
            RefreshContents();
        }

        public override void TryUnassignPawn(Pawn pawn, bool sort = true, bool uninstall = false)
        {
            base.TryUnassignPawn(pawn, sort, uninstall);
            RefreshContents();
        }

        /// <summary>Reads the colonist's current values again. Cheap when nothing changed.</summary>
        public void RefreshContents()
        {
            contents.Update(Colonist, Skill);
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
            return colonist == null
                ? "CNP_InspectBlank".Translate().Resolve()
                : "CNP_InspectAssigned".Translate(colonist.LabelShort).Resolve();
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
