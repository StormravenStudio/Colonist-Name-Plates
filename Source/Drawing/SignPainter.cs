using System.Collections.Generic;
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

        /// <summary>How far below the board's middle the contents' middle goes, in screen pixels.
        /// Writing taller than the board of a sign facing east or west starts at the board's top
        /// edge, so the arm above stays in sight (research R14).</summary>
        internal static float Drop(Thing sign, float contentsHeight, float boardHeight)
        {
            return sign is Building_NameSign && sign.Rotation.IsHorizontal
                ? Mathf.Max(0f, contentsHeight - boardHeight) / 2f
                : 0f;
        }

        // The overlay is drawn over pawns, so contents over a pawn's tile fade to let it be seen
        // (research R7).
        internal static bool PawnStandsOn(Map map, CellRect cells)
        {
            foreach (IntVec3 cell in cells)
            {
                List<Thing> things = map.thingGrid.ThingsListAtFast(cell);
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
            // The same for every sign, so that all are laid out and placed at one zoom step.
            int pixelsPerTile = Mathf.RoundToInt(Find.CameraDriver.CellSizePixels);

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

            // Where this one goes depends on the signs above and below it, so all are placed.
            sign.parent.Map.GetComponent<MapComponent_NameSigns>().PlaceContents(style, pixelsPerTile);
            contents.Layout(style, pixelsPerTile, board.size, maxWidthTiles);

            Vector2 center = (low + high) / 2f;
            // Screen y grows downwards.
            center.y += Drop(sign.parent, contents.Size.y, low.y - high.y) - contents.Shift;
            Rect rect = new Rect(Mathf.Round(center.x - contents.Size.x / 2f), Mathf.Round(center.y - contents.Size.y / 2f),
                contents.Size.x, contents.Size.y);

            Color before = GUI.color;
            GUI.color = new Color(before.r, before.g, before.b, before.a * alpha);

            // Writing moved off its board needs the backing as much as writing grown past it.
            SignBacking backing = SignBacking.None;
            Rect backingUV = default;
            if (contents.PastBoard || Mathf.Abs(contents.Shift) >= 1f)
            {
                backing = PaintBacking(sign.parent, rect, out backingUV);
            }

            // Away: the backing stays, everything written or drawn on it dims.
            bool grey = sign.State == SignState.Grey;
            if (grey)
            {
                float shade = SignConstants.AwayGrey;
                GUI.color = new Color(GUI.color.r * shade, GUI.color.g * shade, GUI.color.b * shade, GUI.color.a);
            }

            // What is painted is recorded where it is painted, so tests see only what really was.
            DrawnContents drawn = sign.DrawnContents ?? (sign.DrawnContents = new DrawnContents());
            drawn.Rect = rect;
            drawn.Icon = null;
            drawn.ShortLabel = null;
            drawn.Level = null;
            drawn.Flames = 0;
            drawn.Grey = grey;
            drawn.Backing = backing;
            drawn.BackingUV = backingUV;
            drawn.Frame = Time.frameCount;

            // The name, and under it the skill, as one block in the middle.
            float top = Mathf.Round(rect.y + (rect.height - contents.NameHeight - contents.SkillBlock.y) / 2f);
            style.fontSize = contents.NameFontPixels;
            GUI.Label(new Rect(rect.x, top, rect.width, contents.NameHeight), contents.ShownName, style);
            drawn.Name = contents.ShownName;

            if (contents.Skill != null)
            {
                PaintSkill(contents, center.x, top + contents.NameHeight, grey, drawn);
            }

            GUI.color = before;
        }

        // A wall sign's board stretched to fit, so it looks like a wooden sign at every zoom; the
        // grey of the game's own labels for a marking.
        private static SignBacking PaintBacking(Thing sign, Rect rect, out Rect uv)
        {
            if (sign is Building_NameSign
                && sign.Graphic.MatAt(sign.Rotation, sign).mainTexture is Texture2D picture)
            {
                // Not Widgets.DrawTexturePart, which takes uv from the top left and would flip it.
                uv = SignExtension.BoardInPicture(sign);
                GUI.DrawTextureWithTexCoords(rect, picture, uv);
                return SignBacking.Wood;
            }

            uv = default;
            GUI.DrawTexture(rect, TexUI.GrayTextBG);
            return SignBacking.Grey;
        }

        private static void PaintSkill(SignContents contents, float centerX, float top, bool grey,
            DrawnContents drawn)
        {
            style.fontSize = contents.SkillFontPixels;

            if (contents.Icon != null)
            {
                GUI.DrawTexture(Square(contents.SymbolRect, centerX, top), contents.Icon, ScaleMode.ScaleToFit);
                drawn.Icon = contents.Icon;
            }
            else
            {
                GUI.Label(At(contents.SymbolRect, centerX, top), contents.ShownShortLabel, style);
                drawn.ShortLabel = contents.ShownShortLabel;
            }

            GUI.Label(At(contents.LevelRect, centerX, top), contents.Level, style);
            drawn.Level = contents.Level;

            if (contents.Flames > 0)
            {
                // The flames have colours of their own, which a tint alone would only darken.
                GenUI.DrawTextureWithMaterial(Square(contents.FlamesRect, centerX, top),
                    SkillIcons.Flames(contents.Flames), grey ? TexUI.GrayscaleGUI : null);
                drawn.Flames = contents.Flames;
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
