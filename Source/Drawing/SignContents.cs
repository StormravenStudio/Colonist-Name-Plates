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
        private const string Ellipsis = "…";

        // One GUIContent for all measuring, so trying shorter names allocates only the strings.
        private static readonly GUIContent Measured = new GUIContent();

        private int layoutStep = -1;
        private float layoutMaxWidth;

        /// <summary>The colonist's short name, or null for a blank sign.</summary>
        public string Name { get; private set; }

        /// <summary>The name as it fits at the zoom step last laid out: whole, or cut with "…".</summary>
        public string ShownName { get; private set; }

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
            if (pixelsPerTile != layoutStep || maxWidthTiles != layoutMaxWidth)
            {
                layoutStep = pixelsPerTile;
                layoutMaxWidth = maxWidthTiles;

                float boardWidth = board.x * pixelsPerTile;
                float maxWidth = maxWidthTiles * pixelsPerTile;
                Vector2 text = Fit(style, pixelsPerTile, maxWidth - SidePadding * 2f);

                float wanted = text.x + SidePadding * 2f;
                PastBoard = wanted > boardWidth;
                float width = PastBoard ? Mathf.Min(wanted, maxWidth) : boardWidth;
                float height = PastBoard ? text.y : Mathf.Max(text.y, board.y * pixelsPerTile);
                Size = new Vector2(width, height);
            }

            style.fontSize = FontPixels;
        }

        // Sets FontPixels and ShownName for the room there is: the font shrinks first, down to the
        // smallest size, and only then is the name cut. Returns the size of the text.
        private Vector2 Fit(GUIStyle style, int pixelsPerTile, float room)
        {
            FontPixels = Mathf.Max(SignConstants.SmallestFontPixels,
                Mathf.RoundToInt(pixelsPerTile * SignConstants.NameFontTiles));
            ShownName = Name;
            Vector2 text = Measure(style, ShownName);

            while (text.x > room && FontPixels > SignConstants.SmallestFontPixels)
            {
                FontPixels--;
                text = Measure(style, ShownName);
            }

            for (int length = Name.Length - 1; length > 0 && text.x > room; length--)
            {
                // Never between the two halves of one character.
                if (!char.IsHighSurrogate(Name[length - 1]))
                {
                    ShownName = Name.Substring(0, length).TrimEnd() + Ellipsis;
                    text = Measure(style, ShownName);
                }
            }

            return text;
        }

        private Vector2 Measure(GUIStyle style, string value)
        {
            style.fontSize = FontPixels;
            Measured.text = value;
            return style.CalcSize(Measured);
        }
    }
}
