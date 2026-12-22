using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonistNamePlates
{
    /// <summary>The floor marking.</summary>
    public class Building_NameMarking : Building
    {
        /// <summary>The floor of one tile, as far as laying a new one is concerned.</summary>
        private struct Floor
        {
            private TerrainDef top;
            private TerrainDef under;
            private TerrainDef foundation;
            private TerrainDef temporary;

            public static Floor At(Map map, IntVec3 cell)
            {
                TerrainGrid grid = map.terrainGrid;
                return new Floor
                {
                    top = grid.TopTerrainAt(cell),
                    under = grid.UnderTerrainAt(cell),
                    foundation = grid.FoundationAt(cell),
                    temporary = grid.TempTerrainAt(cell),
                };
            }

            /// <summary>Whether something the player builds was laid. Removing, burning and
            /// flooding leave no such thing behind, and neither does uncovering what was under a
            /// removed floor (research R5).</summary>
            public bool LaidSince(Floor before)
            {
                return (top != before.under && Laid(top, before.top))
                    || Laid(foundation, before.foundation)
                    || Laid(temporary, before.temporary);
            }

            private static bool Laid(TerrainDef now, TerrainDef before)
            {
                return now != before && now != null && now.BuildableByPlayer;
            }
        }

        // Not saved: read again when the marking spawns.
        private readonly Dictionary<IntVec3, Floor> floors = new Dictionary<IntVec3, Floor>();

        private CompNameSign sign;

        /// <summary>The writing area on the map (x and y are map x and z).</summary>
        public Rect BoardRect => SignExtension.BoardRectFor(this);

        /// <summary>Whether a finished building of this kind takes a marking's place. Wall
        /// attachments and conduits don't, and nor does a marking, which only replaces an older
        /// one.</summary>
        internal static bool IsBuiltOverBy(ThingDef def)
        {
            return def.category == ThingCategory.Building
                && def != SignDefOf.CNP_NameMarking
                && def.altitudeLayer != AltitudeLayer.Conduits
                && !(def.building?.isAttachment ?? false)
                && !(def.building?.isPowerConduit ?? false);
        }

        // A gravship that lands turned also turns what it carries, rotatable or not, which would
        // leave the marking one wide and two high under level writing. It goes back to two wide on
        // the first place at or beside its turned tiles that is free. A place holding another
        // marking is never free, as finishing this one there would remove that one. With none free
        // it takes the first of those places without another marking, whatever else is there. Only
        // when every place holds one does it replace a marking, as a newly built one would.
        private void LayLevel(Map map)
        {
            CellRect turned = GenAdj.OccupiedRect(Position, Rotation, def.size);

            // Western tiles to try, best first. Turned right round it still lies on two tiles side
            // by side, and keeps exactly those. Otherwise its own tile, then the other one it was
            // turned onto, each as the western tile of the two and then as the eastern one.
            var origins = new List<IntVec3>();
            if (turned.Width == def.size.x)
            {
                origins.Add(new IntVec3(turned.minX, 0, turned.minZ));
            }

            origins.Add(Position);
            origins.Add(Position + IntVec3.West);
            foreach (IntVec3 cell in turned)
            {
                origins.Add(cell);
                origins.Add(cell + IntVec3.West);
            }

            var placeWorker = new PlaceWorker_NameMarking();
            IntVec3? free = null;
            IntVec3? unmarked = null;
            foreach (IntVec3 origin in origins)
            {
                if (!GenAdj.OccupiedRect(origin, Rot4.North, def.size).InBounds(map)
                    || HoldsOtherMarking(origin, map))
                {
                    continue;
                }

                if (Fits(origin, map, placeWorker))
                {
                    free = origin;
                    break;
                }

                unmarked = unmarked ?? origin;
            }

            IntVec3 chosen = free ?? unmarked ?? origins[0];
            if (!GenAdj.OccupiedRect(chosen, Rot4.North, def.size).InBounds(map))
            {
                chosen += IntVec3.West;
            }

            Rotation = Rot4.North;
            Position = chosen;
        }

        private bool HoldsOtherMarking(IntVec3 origin, Map map)
        {
            foreach (IntVec3 cell in GenAdj.OccupiedRect(origin, Rot4.North, def.size))
            {
                List<Thing> things = map.thingGrid.ThingsListAtFast(cell);
                for (int i = 0; i < things.Count; i++)
                {
                    if (things[i] != this && things[i] is Building_NameMarking)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        // Only asked about places inside the map.
        private bool Fits(IntVec3 origin, Map map, PlaceWorker placeWorker)
        {
            return GenConstruct.CanBuildOnTerrain(def, origin, map, Rot4.North)
                && placeWorker.AllowsPlacing(def, origin, Rot4.North, map, this, this).Accepted;
        }

        public override void SpawnSetup(Map map, bool respawningAfterLoad)
        {
            if (Rotation != Rot4.North)
            {
                LayLevel(map);
            }

            base.SpawnSetup(map, respawningAfterLoad);
            floors.Clear();
            foreach (IntVec3 cell in this.OccupiedRect())
            {
                floors[cell] = Floor.At(map, cell);
            }

            sign = GetComp<CompNameSign>();
            map.GetComponent<MapComponent_NameSigns>().Register(sign);
        }

        public override void DeSpawn(DestroyMode mode = DestroyMode.Vanish)
        {
            Map.GetComponent<MapComponent_NameSigns>().Deregister(sign);
            base.DeSpawn(mode);
        }

        /// <summary>Takes note of a changed tile. True when new flooring was laid on one of the
        /// marking's tiles.</summary>
        internal bool NoteTerrainChange(IntVec3 cell)
        {
            if (!floors.TryGetValue(cell, out Floor before))
            {
                return false;
            }

            Floor now = Floor.At(Map, cell);
            floors[cell] = now;
            return now.LaidSince(before);
        }

        /// <summary>What the delete button does: gone at once, with no work and nothing
        /// returned.</summary>
        public void DeleteNow()
        {
            if (Spawned)
            {
                Destroy(DestroyMode.Vanish);
            }
        }

        public override IEnumerable<Gizmo> GetGizmos()
        {
            foreach (Gizmo gizmo in base.GetGizmos())
            {
                yield return gizmo;
            }

            if (Faction == Faction.OfPlayer)
            {
                yield return new Command_Action
                {
                    defaultLabel = "CNP_Delete".Translate(),
                    defaultDesc = "CNP_DeleteDesc".Translate(),
                    icon = ContentFinder<Texture2D>.Get("UI/Designators/Deconstruct"),
                    action = DeleteNow,
                };
            }
        }

        public override void DrawGUIOverlay()
        {
            base.DrawGUIOverlay();
            SignPainter.Paint(sign, BoardRect, sign.MaxWidthTiles,
                PawnStandsOnIt() ? SignConstants.PawnFadeAlpha : 1f);
        }

        // The overlay is drawn over pawns, so the contents fade to let one be seen (research R7).
        private bool PawnStandsOnIt()
        {
            foreach (IntVec3 cell in this.OccupiedRect())
            {
                List<Thing> things = Map.thingGrid.ThingsListAtFast(cell);
                for (int i = 0; i < things.Count; i++)
                {
                    if (things[i] is Pawn pawn && !pawn.IsHiddenFromPlayer())
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }
}
