using System.Collections.Generic;
using Verse;

namespace ColonistNamePlates
{
    /// <summary>Refuses tiles with a wall, furniture or other building on them, built or ordered
    /// (research R6). The game alone would let a marking go under furniture.</summary>
    public class PlaceWorker_NameMarking : PlaceWorker
    {
        public override AcceptanceReport AllowsPlacing(BuildableDef checkingDef, IntVec3 loc, Rot4 rot, Map map,
            Thing thingToIgnore = null, Thing thing = null)
        {
            foreach (IntVec3 cell in GenAdj.OccupiedRect(loc, rot, checkingDef.Size))
            {
                List<Thing> things = cell.GetThingList(map);
                for (int i = 0; i < things.Count; i++)
                {
                    // A blueprint or frame counts as what it will become.
                    if (things[i] != thingToIgnore
                        && (things[i].def.entityDefToBuild ?? things[i].def) is ThingDef def
                        && Building_NameMarking.IsBuiltOverBy(def))
                    {
                        return new AcceptanceReport("CNP_TileTaken".Translate());
                    }
                }
            }

            return true;
        }
    }
}
