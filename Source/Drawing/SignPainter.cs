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
        /// <param name="alpha">Opacity of everything painted: 1, or less to let something under
        /// it be seen.</param>
        public static void Paint(CompNameSign sign, Rect board, float maxWidthTiles, float alpha)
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

            Color before = GUI.color;
            GUI.color = new Color(before.r, before.g, before.b, before.a * alpha);

            if (contents.PastBoard)
            {
                GUI.DrawTexture(rect, TexUI.GrayTextBG);
            }

            // Away: the backing stays, everything written or drawn on it dims.
            bool grey = sign.State == SignState.Grey;
            if (grey)
            {
                float shade = SignConstants.AwayGrey;
                GUI.color = new Color(GUI.color.r * shade, GUI.color.g * shade, GUI.color.b * shade, GUI.color.a);
            }

            // The name, and under it the skill, as one block in the middle.
            float top = Mathf.Round(rect.y + (rect.height - contents.NameHeight - contents.SkillBlock.y) / 2f);
            style.fontSize = contents.NameFontPixels;
            GUI.Label(new Rect(rect.x, top, rect.width, contents.NameHeight), contents.ShownName, style);

            if (contents.Skill != null)
            {
                PaintSkill(contents, center.x, top + contents.NameHeight, grey);
            }

            GUI.color = before;

            DrawnContents drawn = sign.DrawnContents ?? (sign.DrawnContents = new DrawnContents());
            drawn.Rect = rect;
            drawn.Name = contents.ShownName;
            drawn.Icon = contents.Icon;
            drawn.ShortLabel = contents.Skill == null ? null : contents.ShownShortLabel;
            drawn.Level = contents.Level;
            drawn.Flames = contents.Flames;
            drawn.Grey = grey;
        }

        private static void PaintSkill(SignContents contents, float centerX, float top, bool grey)
        {
            style.fontSize = contents.SkillFontPixels;

            if (contents.Icon != null)
            {
                GUI.DrawTexture(Square(contents.SymbolRect, centerX, top), contents.Icon, ScaleMode.ScaleToFit);
            }
            else
            {
                GUI.Label(At(contents.SymbolRect, centerX, top), contents.ShownShortLabel, style);
            }

            GUI.Label(At(contents.LevelRect, centerX, top), contents.Level, style);

            if (contents.Flames > 0)
            {
                // The flames have colours of their own, which a tint alone would only darken.
                GenUI.DrawTextureWithMaterial(Square(contents.FlamesRect, centerX, top),
                    SkillIcons.Flames(contents.Flames), grey ? TexUI.GrayscaleGUI : null);
            }
        }

        // An item of the skill's block, on the screen.
        private static Rect At(Rect item, float centerX, float top)
        {
            return new Rect(Mathf.Round(centerX + item.x), top + item.y, item.width, item.height);
        }

        // A picture is as wide as its item and sits in the middle of the line's height.
        private static Rect Square(Rect item, float centerX, float top)
        {
            Rect line = At(item, centerX, top);
            return new Rect(line.x, Mathf.Round(line.y + (line.height - line.width) / 2f), line.width, line.width);
        }
    }
}
