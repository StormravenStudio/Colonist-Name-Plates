using RimWorld;
using UnityEngine;
using Verse;

namespace ColonistNamePlates
{
    /// <summary>Where the board is inside a sign's picture, in tiles: centre from the picture's
    /// centre, and size. A wall sign's four pictures have it in the same place.</summary>
    public class SignExtension : DefModExtension
    {
        public Vector2 center;
        public Vector2 size;

        /// <summary>The board on the map: x and y of the rectangle are map x and z. The picture's own
        /// draw offset is added, so the def holds each offset only once, and so is a wall sign's move
        /// on a shared wall tile.</summary>
        public static Rect BoardRectFor(Thing thing)
        {
            SignExtension area = thing.def.GetModExtension<SignExtension>();
            Vector3 picture = thing.TrueCenter() + thing.Graphic.DrawOffset(thing.Rotation);
            if (thing is Building_NameSign wallSign)
            {
                picture += wallSign.SharedShift;
            }

            Vector2 middle = new Vector2(picture.x, picture.z) + area.center;
            return new Rect(middle - area.size / 2f, area.size);
        }
    }
}
