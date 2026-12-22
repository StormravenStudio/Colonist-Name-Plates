using RimWorld;
using UnityEngine;
using Verse;

namespace ColonistNamePlates
{
    /// <summary>The wall sign.</summary>
    public class Building_NameSign : Building
    {
        private CompNameSign sign;

        /// <summary>The wall tile the sign hangs on.</summary>
        public IntVec3 WallCell => Position + Rotation.FacingCell;

        /// <summary>How far the picture is moved from where the def puts it, to make room for another
        /// sign (research R14). Kept up to date by the map's register, never saved.</summary>
        internal Vector3 SharedShift { get; private set; }

        /// <summary>The board on the map (x and y are map x and z), for drawing and hit tests.</summary>
        public Rect BoardRect => SignExtension.BoardRectFor(this);

        // Puts the selection brackets (and designation icons) round the tile the board is on: the
        // wall tile for a sign facing up or down, the sign's own for one facing sideways. The game
        // adds half a tile towards the wall for attachments, which this adds to or takes back. Not
        // done with CustomRectForSelector, which gets that half tile too.
        public override Vector3 DrawPos =>
            base.DrawPos + Rotation.FacingCell.ToVector3() * (Rotation.IsHorizontal ? -0.5f : 0.5f);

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

        /// <summary>Moves the picture to suit the other signs, and has it printed again if that
        /// moved it.</summary>
        /// <param name="northOpposite">This sign faces south, and one facing north hangs on the same
        /// wall tile.</param>
        /// <param name="sharesTile">This sign faces east or west, and one facing the other way hangs
        /// over the same tile.</param>
        internal void FitBeside(bool northOpposite, bool sharesTile)
        {
            Vector3 shift = Vector3.zero;
            if (northOpposite)
            {
                shift.z = SignConstants.SouthSharedRaiseTiles;
            }
            else if (sharesTile)
            {
                shift.z = Rotation == Rot4.East ? SignConstants.SharedTileShiftTiles : -SignConstants.SharedTileShiftTiles;
            }

            if (shift != SharedShift)
            {
                SharedShift = shift;
                DirtyMapMesh(Map);
            }
        }

        // The game's graphic knows only the def's offset, so a moved picture is printed here, as
        // Graphic.Print does it.
        // Assumes a square picture and all four textures (no turning or flipping of the plane).
        public override void Print(SectionLayer layer)
        {
            if (SharedShift == Vector3.zero)
            {
                base.Print(layer);
                return;
            }

            Graphic graphic = Graphic;
            Graphic.TryGetTextureAtlasReplacementInfo(graphic.MatAt(Rotation, this), def.category.ToAtlasGroup(),
                false, true, out Material material, out Vector2[] uvs, out Color32 colour);
            Printer_Plane.PrintPlane(layer, this.TrueCenter() + graphic.DrawOffset(Rotation) + SharedShift,
                graphic.drawSize, material, 0f, false, uvs, new[] { colour, colour, colour, colour });
            for (int i = 0; i < AllComps.Count; i++)
            {
                AllComps[i].PostPrintOnto(layer);
            }
        }

        public override void DrawGUIOverlay()
        {
            base.DrawGUIOverlay();
            // A sign facing sideways hangs over its own tile, so its writing fades to let a pawn
            // there be seen.
            bool overPawn = Rotation.IsHorizontal && SignPainter.PawnStandsOn(Map, this.OccupiedRect());
            SignPainter.Paint(sign, BoardRect, sign.MaxWidthTiles, overPawn ? SignConstants.PawnFadeAlpha : 1f);
        }
    }
}
