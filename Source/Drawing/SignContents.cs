using UnityEngine;
using Verse;

namespace ColonistNamePlates
{
    /// <summary>What was last painted on a sign (contracts/test-hooks.md).</summary>
    public class DrawnContents
    {
        /// <summary>Everything painted, in screen pixels, including any part past the board.</summary>
        public Rect Rect;

        /// <summary>The name as painted.</summary>
        public string Name;
    }

    /// <summary>
    /// A sign's cached values and layout. The layout is measured again only when a value or the zoom
    /// step changes (research R10).
    /// </summary>
    public class SignContents
    {
        private const float SidePadding = 2f;

        private int layoutStep = -1;

        /// <summary>The colonist's short name, or null for a blank sign.</summary>
        public string Name { get; private set; }

        public int FontPixels { get; private set; }

        /// <summary>Size of the contents in screen pixels, at the zoom step last laid out.</summary>
        public Vector2 Size { get; private set; }

        /// <summary>True when the contents are wider than the board and need their own backing.</summary>
        public bool PastBoard { get; private set; }

        public void Update(Pawn colonist)
        {
            string name = colonist?.LabelShort;
            if (name != Name)
            {
                Name = name;
                layoutStep = -1;
            }
        }

        /// <param name="style">The text style; its font size is left set for drawing.</param>
        /// <param name="pixelsPerTile">The zoom step: whole screen pixels per tile.</param>
        /// <param name="board">The board's size in tiles.</param>
        /// <param name="maxWidthTiles">How far the contents may grow past the board.</param>
        public void Layout(GUIStyle style, int pixelsPerTile, Vector2 board, float maxWidthTiles)
        {
            if (pixelsPerTile != layoutStep)
            {
                layoutStep = pixelsPerTile;
                FontPixels = Mathf.Max(SignConstants.SmallestFontPixels,
                    Mathf.RoundToInt(pixelsPerTile * SignConstants.NameFontTiles));
                style.fontSize = FontPixels;

                Vector2 text = style.CalcSize(new GUIContent(Name));
                float boardWidth = board.x * pixelsPerTile;
                float wanted = text.x + SidePadding * 2f;
                PastBoard = wanted > boardWidth;
                float width = PastBoard ? Mathf.Min(wanted, maxWidthTiles * pixelsPerTile) : boardWidth;
                float height = PastBoard ? text.y : Mathf.Max(text.y, board.y * pixelsPerTile);
                Size = new Vector2(width, height);
            }

            style.fontSize = FontPixels;
        }
    }
}
