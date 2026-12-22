using UnityEngine;
using Verse;

namespace ColonistNamePlates
{
    /// <summary>The floor marking.</summary>
    public class Building_NameMarking : Building
    {
        private CompNameSign sign;

        /// <summary>The writing area on the map (x and y are map x and z).</summary>
        public Rect BoardRect => SignExtension.BoardRectFor(this);

        public override void SpawnSetup(Map map, bool respawningAfterLoad)
        {
            base.SpawnSetup(map, respawningAfterLoad);
            sign = GetComp<CompNameSign>();
            map.GetComponent<MapComponent_NameSigns>().Register(sign);
        }

        public override void DeSpawn(DestroyMode mode = DestroyMode.Vanish)
        {
            Map.GetComponent<MapComponent_NameSigns>().Deregister(sign);
            base.DeSpawn(mode);
        }

        public override void DrawGUIOverlay()
        {
            base.DrawGUIOverlay();
            SignPainter.Paint(sign, BoardRect, SignConstants.MarkingMaxWidthTiles);
        }
    }
}
