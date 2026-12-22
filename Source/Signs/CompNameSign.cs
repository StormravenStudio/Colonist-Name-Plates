using System.Collections.Generic;
using System.Linq;
using RimWorld;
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
            contents.Update(Colonist);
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
