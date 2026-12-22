using RimWorld;
using RimWorld.Planet;
using Verse;

namespace ColonistNamePlates
{
    /// <summary>Where a sign's colonist is, as far as the sign is concerned.</summary>
    internal enum Whereabouts
    {
        /// <summary>On the sign's map, or inside something on it.</summary>
        Here,

        /// <summary>Still the colony's, somewhere else.</summary>
        Away,

        /// <summary>No longer the colony's: the sign goes blank.</summary>
        Gone,

        /// <summary>Out in the world with nothing to bring them back. Left behind for good, unless
        /// this is a colonist caught halfway through a move, so it takes two checks to count.</summary>
        Unaccounted,
    }

    /// <summary>Works out from the pawn alone whether they are here, away or gone
    /// (research R4).</summary>
    internal static class ColonistWhereabouts
    {
        public static Whereabouts Of(Pawn pawn, Map signMap)
        {
            // The order matters: each check relies on the ones before it.
            // A ghoul (subhuman) is no longer a colonist, and the assign list leaves them out.
            if (pawn == null || pawn.Destroyed || pawn.Dead || pawn.Faction != Faction.OfPlayer || pawn.IsPrisoner
                || pawn.IsSubhuman)
            {
                return Whereabouts.Gone;
            }

            // Kidnapped colonists stay the player's faction for a while.
            if (PawnUtility.IsKidnappedPawn(pawn))
            {
                return Whereabouts.Gone;
            }

            Map map = pawn.MapHeld;
            if (map != null)
            {
                return map == signMap ? Whereabouts.Here : Whereabouts.Away;
            }

            if (!pawn.IsWorldPawn())
            {
                // On the way somewhere.
                return Whereabouts.Away;
            }

            // Asked first: the game calls a faction leader that wherever they are, travelling too.
            if (pawn.IsCaravanMember() || PawnUtility.IsTravelingInTransportPodWorldObject(pawn))
            {
                return Whereabouts.Away;
            }

            switch (Find.WorldPawns.GetSituation(pawn))
            {
                case WorldPawnSituation.CaravanMember:
                case WorldPawnSituation.InTravelingTransportPod:
                case WorldPawnSituation.ReservedByQuest:
                case WorldPawnSituation.Borrowed:
                case WorldPawnSituation.Teleporting:
                    return Whereabouts.Away;
                default:
                    return Whereabouts.Unaccounted;
            }
        }
    }
}
