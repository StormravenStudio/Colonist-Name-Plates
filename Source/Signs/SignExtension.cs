using RimWorld;
using UnityEngine;
using Verse;

namespace ColonistNamePlates
{
    /// <summary>A board inside a sign's picture, in tiles: centre from the picture's centre, and size.</summary>
    public class BoardArea
    {
        public Vector2 center;
        public Vector2 size;
    }

    /// <summary>Where the board is, per direction. A def that can't rotate only needs north.</summary>
    public class SignExtension : DefModExtension
    {
        public BoardArea north;
        public BoardArea south;
        public BoardArea east;
        public BoardArea west;

        public BoardArea For(Rot4 rot)
        {
            if (rot == Rot4.South)
            {
                return south ?? north;
            }

            if (rot == Rot4.East)
            {
                return east ?? north;
            }

            if (rot == Rot4.West)
            {
                return west ?? north;
            }

            return north;
        }

        /// <summary>The board on the map: x and y of the rectangle are map x and z. The picture's own
        /// draw offset is added, so the def holds each offset only once.</summary>
        public static Rect BoardRectFor(Thing thing)
        {
            BoardArea area = thing.def.GetModExtension<SignExtension>().For(thing.Rotation);
            Vector3 picture = thing.TrueCenter() + thing.Graphic.DrawOffset(thing.Rotation);
            Vector2 center = new Vector2(picture.x, picture.z) + area.center;
            return new Rect(center - area.size / 2f, area.size);
        }
    }
}
