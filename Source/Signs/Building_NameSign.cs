using UnityEngine;
using Verse;

namespace ColonistNamePlates
{
    /// <summary>The wall sign.</summary>
    public class Building_NameSign : Building
    {
        private CompNameSign sign;

        /// <summary>The board on the map (x and y are map x and z), for drawing and hit tests.</summary>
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
            SignPainter.Paint(sign, BoardRect, SignConstants.WallSignMaxWidthTiles, 1f);
        }
    }
}
