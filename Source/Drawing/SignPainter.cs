using RimWorld;
using UnityEngine;
using Verse;

namespace ColonistNamePlates
{
    /// <summary>Paints a sign's contents in the game's overlay layer, where text stays sharp at every
    /// zoom (research R7).</summary>
    public static class SignPainter
    {
        private static GUIStyle style;

        /// <param name="sign">The sign, spawned and in view.</param>
        /// <param name="board">Its board on the map (x and y are map x and z).</param>
        /// <param name="maxWidthTiles">How far its contents may grow past the board.</param>
        public static void Paint(CompNameSign sign, Rect board, float maxWidthTiles)
        {
            SignContents contents = sign.Contents;
            // As with the game's own labels, nothing at the two furthest zoom levels.
            if (contents.Name == null || Find.CameraDriver.CurrentZoom >= CameraZoomRange.Far)
            {
                sign.DrawnContents = null;
                return;
            }

            Vector2 low = new Vector3(board.xMin, 0f, board.yMin).MapToUIPosition();
            Vector2 high = new Vector3(board.xMax, 0f, board.yMax).MapToUIPosition();
            int pixelsPerTile = Mathf.RoundToInt((high.x - low.x) / board.width);

            if (style == null)
            {
                style = new GUIStyle(Text.fontStyles[(int)GameFont.Small])
                {
                    alignment = TextAnchor.MiddleCenter,
                    wordWrap = false,
                    clipping = TextClipping.Clip,
                    padding = new RectOffset(),
                    contentOffset = Vector2.zero,
                };
                style.normal.textColor = Color.white;
            }

            contents.Layout(style, pixelsPerTile, board.size, maxWidthTiles);

            Vector2 center = (low + high) / 2f;
            Rect rect = new Rect(Mathf.Round(center.x - contents.Size.x / 2f), Mathf.Round(center.y - contents.Size.y / 2f),
                contents.Size.x, contents.Size.y);

            if (contents.PastBoard)
            {
                GUI.DrawTexture(rect, TexUI.GrayTextBG);
            }

            GUI.Label(rect, contents.ShownName, style);

            DrawnContents drawn = sign.DrawnContents ?? (sign.DrawnContents = new DrawnContents());
            drawn.Rect = rect;
            drawn.Name = contents.ShownName;
        }
    }
}
