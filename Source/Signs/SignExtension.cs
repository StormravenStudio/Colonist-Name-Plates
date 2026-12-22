using RimWorld;
using UnityEngine;
using Verse;

namespace ColonistNamePlates
{
    /// <summary>Where the board is inside a sign's picture, in tiles: centre from the picture's
    /// centre, and size.</summary>
    public class SignExtension : DefModExtension
    {
        /// <summary>The centre in the pictures facing north and south, and in a marking's.</summary>
        public Vector2 center;

        /// <summary>The centre in a wall sign's picture facing east, where the arm takes one side.</summary>
        public Vector2 centerEast;

        /// <summary>The centre in the picture facing west, the mirror image.</summary>
        public Vector2 centerWest;

        public Vector2 size;

        private Vector2 CenterFor(Rot4 rotation)
        {
            if (rotation == Rot4.East)
            {
                return centerEast;
            }

            return rotation == Rot4.West ? centerWest : center;
        }

        /// <summary>The board on the map: x and y of the rectangle are map x and z. The picture's own
        /// draw offset is added, so the def holds each offset only once, and so is a wall sign's move
        /// to make room for another.</summary>
        public static Rect BoardRectFor(Thing thing)
        {
            SignExtension area = thing.def.GetModExtension<SignExtension>();
            Vector3 picture = thing.TrueCenter() + thing.Graphic.DrawOffset(thing.Rotation);
            if (thing is Building_NameSign wallSign)
            {
                picture += wallSign.SharedShift;
            }

            Vector2 middle = new Vector2(picture.x, picture.z) + area.CenterFor(thing.Rotation);
            return new Rect(middle - area.size / 2f, area.size);
        }

        /// <summary>The part of the sign's picture that is the board, in texture coordinates (from
        /// the bottom left, 0 to 1).</summary>
        public static Rect BoardInPicture(Thing thing)
        {
            SignExtension area = thing.def.GetModExtension<SignExtension>();
            Vector2 picture = thing.Graphic.drawSize;
            Vector2 low = area.CenterFor(thing.Rotation) - area.size / 2f;
            return new Rect(0.5f + low.x / picture.x, 0.5f + low.y / picture.y,
                area.size.x / picture.x, area.size.y / picture.y);
        }
    }
}
